using System.Security.Cryptography;
using System.Text;
using ICEComputer.API.Data;
using ICEComputer.API.Identity;
using ICEComputer.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ICEComputer.API.Services;

public class PasswordResetService : IPasswordResetService
{
    private const int OtpExpiryMinutes = 5;
    private const int ResendCooldownSeconds = 60;
    private const int MaxSendRequestsPerWindow = 5;
    private static readonly TimeSpan SendRateWindow = TimeSpan.FromMinutes(15);
    private const int MaxVerifyAttempts = 5;
    private const int ResetTokenExpiryMinutes = 10;

    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ISmsService _smsService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ISmsService smsService,
        IMemoryCache cache,
        ILogger<PasswordResetService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _smsService = smsService;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ServiceActionResult> SendOtpAsync(
        string mobile,
        CancellationToken cancellationToken = default)
    {
        var normalizedMobile = mobile?.Trim() ?? string.Empty;
        if (!IsValidMobile(normalizedMobile))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Enter a valid 10-digit mobile number.");
        }

        var now = DateTime.UtcNow;

        // Enforce cooldown and window rate limits uniformly (before user lookup) to prevent enumeration.
        var cooldownKey = $"pwd_otp_cooldown:{normalizedMobile}";
        if (_cache.TryGetValue<DateTime>(cooldownKey, out var cooldownUntil) && cooldownUntil > now)
        {
            var retryAfter = Math.Max(1, (int)Math.Ceiling((cooldownUntil - now).TotalSeconds));
            return new ServiceActionResult(
                false,
                StatusCodes.Status429TooManyRequests,
                $"Please wait {retryAfter} seconds before requesting another OTP.",
                new { message = $"Please wait {retryAfter} seconds before requesting another OTP.", retryAfterSeconds = retryAfter });
        }

        var windowKey = $"pwd_otp_window:{normalizedMobile}";
        var windowTimestamps = _cache.GetOrCreate(windowKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = SendRateWindow;
            return new List<DateTime>();
        })!;

        windowTimestamps.RemoveAll(t => t <= now - SendRateWindow);
        if (windowTimestamps.Count >= MaxSendRequestsPerWindow)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status429TooManyRequests,
                "Too many OTP requests. Please try again after 15 minutes.");
        }

        windowTimestamps.Add(now);
        _cache.Set(windowKey, windowTimestamps, SendRateWindow);
        _cache.Set(cooldownKey, now.AddSeconds(ResendCooldownSeconds), TimeSpan.FromSeconds(ResendCooldownSeconds));

        var user = await FindActiveUserByMobileAsync(normalizedMobile);
        if (user != null)
        {
            // Invalidate any previous unused OTPs for this mobile number.
            var previousOtps = await _dbContext.PasswordResetOtps
                .Where(o => o.Mobile == normalizedMobile && !o.IsUsed)
                .ToListAsync(cancellationToken);

            foreach (var oldOtp in previousOtps)
            {
                oldOtp.IsUsed = true;
                oldOtp.UsedAtUtc = now;
            }

            var otp = RandomNumberGenerator.GetInt32(100000, 1_000_000).ToString("D6");
            var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var otpHash = ComputeSha256Hex($"{salt}:{otp}");

            var otpEntity = new PasswordResetOtp
            {
                UserId = user.Id,
                Mobile = normalizedMobile,
                OtpHash = otpHash,
                OtpSalt = salt,
                ExpiresAtUtc = now.AddMinutes(OtpExpiryMinutes),
                CreatedAtUtc = now
            };

            _dbContext.PasswordResetOtps.Add(otpEntity);
            await _dbContext.SaveChangesAsync(cancellationToken);

            try
            {
                await _smsService.SendPasswordResetOtpAsync(
                    normalizedMobile,
                    otp,
                    OtpExpiryMinutes,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deliver password reset OTP SMS.");
                otpEntity.IsUsed = true;
                otpEntity.UsedAtUtc = DateTime.UtcNow;
                await _dbContext.SaveChangesAsync(cancellationToken);

                return new ServiceActionResult(
                    false,
                    StatusCodes.Status503ServiceUnavailable,
                    "Unable to send OTP SMS right now. Please check SMS configuration and try again.");
            }
        }

        return new ServiceActionResult(
            true,
            StatusCodes.Status200OK,
            "If this mobile number is registered, a 6-digit OTP has been sent via SMS.",
            new
            {
                message = "If this mobile number is registered, a 6-digit OTP has been sent via SMS.",
                expiresInSeconds = OtpExpiryMinutes * 60,
                resendCooldownSeconds = ResendCooldownSeconds
            });
    }

    public async Task<ServiceActionResult> VerifyOtpAsync(
        string mobile,
        string otp,
        CancellationToken cancellationToken = default)
    {
        var normalizedMobile = mobile?.Trim() ?? string.Empty;
        var normalizedOtp = otp?.Trim() ?? string.Empty;

        if (!IsValidMobile(normalizedMobile))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Enter a valid 10-digit mobile number.");
        }

        if (normalizedOtp.Length != 6 || !normalizedOtp.All(char.IsDigit))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Enter a valid 6-digit OTP.");
        }

        var now = DateTime.UtcNow;

        var record = await _dbContext.PasswordResetOtps
            .Where(o => o.Mobile == normalizedMobile && !o.IsUsed && !o.IsOtpVerified)
            .OrderByDescending(o => o.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (record == null || record.ExpiresAtUtc <= now)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Invalid or expired OTP. Please request a new OTP.");
        }

        if (record.AttemptCount >= MaxVerifyAttempts)
        {
            record.IsUsed = true;
            record.UsedAtUtc = now;
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new ServiceActionResult(
                false,
                StatusCodes.Status429TooManyRequests,
                "Maximum OTP verification attempts exceeded. Please request a new OTP.");
        }

        var expectedHashBytes = Convert.FromHexString(record.OtpHash);
        var actualHashBytes = Convert.FromHexString(ComputeSha256Hex($"{record.OtpSalt}:{normalizedOtp}"));

        if (!CryptographicOperations.FixedTimeEquals(expectedHashBytes, actualHashBytes))
        {
            record.AttemptCount += 1;
            var remainingAttempts = MaxVerifyAttempts - record.AttemptCount;

            if (remainingAttempts <= 0)
            {
                record.IsUsed = true;
                record.UsedAtUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            var errorMsg = remainingAttempts > 0
                ? $"Invalid OTP. {remainingAttempts} attempt(s) remaining."
                : "Maximum OTP verification attempts exceeded. Please request a new OTP.";

            return new ServiceActionResult(
                false,
                remainingAttempts > 0 ? StatusCodes.Status400BadRequest : StatusCodes.Status429TooManyRequests,
                errorMsg);
        }

        // OTP verified: issue short-lived, single-use reset token.
        var resetToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        record.IsOtpVerified = true;
        record.VerifiedAtUtc = now;
        record.ResetTokenHash = ComputeSha256Hex(resetToken);
        record.ResetTokenExpiresAtUtc = now.AddMinutes(ResetTokenExpiryMinutes);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ServiceActionResult(
            true,
            StatusCodes.Status200OK,
            "OTP verified successfully.",
            new
            {
                message = "OTP verified successfully.",
                resetToken,
                expiresInSeconds = ResetTokenExpiryMinutes * 60
            });
    }

    public async Task<ServiceActionResult> ResetPasswordAsync(
        string mobile,
        string resetToken,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default)
    {
        var normalizedMobile = mobile?.Trim() ?? string.Empty;
        var trimmedToken = resetToken?.Trim() ?? string.Empty;

        if (!IsValidMobile(normalizedMobile))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Enter a valid 10-digit mobile number.");
        }

        if (string.IsNullOrWhiteSpace(trimmedToken))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Reset token is required.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "New password and confirm password are required.");
        }

        if (newPassword != confirmPassword)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "New password and confirm password do not match.");
        }

        var now = DateTime.UtcNow;
        var tokenHash = ComputeSha256Hex(trimmedToken);

        var record = await _dbContext.PasswordResetOtps
            .Where(o =>
                o.Mobile == normalizedMobile &&
                o.IsOtpVerified &&
                !o.IsUsed &&
                o.ResetTokenHash == tokenHash &&
                o.ResetTokenExpiresAtUtc > now)
            .OrderByDescending(o => o.VerifiedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (record == null)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Invalid or expired password reset session. Please verify OTP again.");
        }

        var user = await _userManager.FindByIdAsync(record.UserId);
        if (user == null || !user.IsActive)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                "Unable to reset password for this account.");
        }

        var identityResetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await _userManager.ResetPasswordAsync(user, identityResetToken, newPassword);

        if (!resetResult.Succeeded)
        {
            return new ServiceActionResult(
                false,
                StatusCodes.Status400BadRequest,
                string.Join(" ", resetResult.Errors.Select(e => e.Description)));
        }

        if (user.MustChangePassword)
        {
            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);
        }

        record.IsUsed = true;
        record.UsedAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ServiceActionResult(
            true,
            StatusCodes.Status200OK,
            "Password reset successfully.");
    }

    private async Task<ApplicationUser?> FindActiveUserByMobileAsync(string mobile)
    {
        var user = await _userManager.FindByNameAsync(mobile);
        if (user == null)
        {
            user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.PhoneNumber == mobile);
        }

        return user != null && user.IsActive ? user : null;
    }

    private static bool IsValidMobile(string mobile) =>
        mobile.Length == 10 && mobile.All(char.IsDigit);

    private static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
