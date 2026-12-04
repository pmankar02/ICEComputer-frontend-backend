using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.Models;

/// <summary>
/// Stores hashed single-use OTPs and short-lived reset tokens for password recovery.
/// </summary>
public class PasswordResetOtp
{
    public int Id { get; set; }

    [Required]
    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    [MaxLength(128)]
    public string OtpHash { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string OtpSalt { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public bool IsOtpVerified { get; set; }

    public bool IsUsed { get; set; }

    [MaxLength(128)]
    public string? ResetTokenHash { get; set; }

    public DateTime? ResetTokenExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? VerifiedAtUtc { get; set; }

    public DateTime? UsedAtUtc { get; set; }
}
