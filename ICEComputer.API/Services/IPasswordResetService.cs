namespace ICEComputer.API.Services;

public record ServiceActionResult(
    bool Succeeded,
    int StatusCode,
    string Message,
    object? Payload = null);

/// <summary>
/// Handles secure OTP generation, verification, rate limiting, and password reset.
/// </summary>
public interface IPasswordResetService
{
    Task<ServiceActionResult> SendOtpAsync(
        string mobile,
        CancellationToken cancellationToken = default);

    Task<ServiceActionResult> VerifyOtpAsync(
        string mobile,
        string otp,
        CancellationToken cancellationToken = default);

    Task<ServiceActionResult> ResetPasswordAsync(
        string mobile,
        string resetToken,
        string newPassword,
        string confirmPassword,
        CancellationToken cancellationToken = default);
}
