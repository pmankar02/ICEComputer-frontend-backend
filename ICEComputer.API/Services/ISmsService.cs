namespace ICEComputer.API.Services;

/// <summary>
/// Abstraction for sending transactional SMS messages such as password reset OTPs.
/// </summary>
public interface ISmsService
{
    Task SendPasswordResetOtpAsync(
        string mobile,
        string otp,
        int expiresInMinutes,
        CancellationToken cancellationToken = default);
}
