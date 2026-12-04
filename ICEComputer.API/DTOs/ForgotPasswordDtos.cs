using System.ComponentModel.DataAnnotations;

namespace ICEComputer.API.DTOs;

public class SendPasswordResetOtpRequest
{
    [Required]
    public string Mobile { get; set; } = string.Empty;
}

public class VerifyPasswordResetOtpRequest
{
    [Required]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    public string Otp { get; set; } = string.Empty;
}

public class ResetPasswordWithOtpRequest
{
    [Required]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    public string ResetToken { get; set; } = string.Empty;

    [Required]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    public string ConfirmPassword { get; set; } = string.Empty;
}
