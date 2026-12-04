using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ICEComputer.API.Services;

/// <summary>
/// Sends SMS messages using provider credentials configured via environment variables.
/// Supports Twilio, Fast2SMS, Webhook, and DevLogger (Development environment only).
/// </summary>
public class SmsService : ISmsService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SmsService> _logger;

    public SmsService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<SmsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendPasswordResetOtpAsync(
        string mobile,
        string otp,
        int expiresInMinutes,
        CancellationToken cancellationToken = default)
    {
        var provider = _configuration["Sms:Provider"]?.Trim();
        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException(
                "SMS provider is not configured. Set the Sms__Provider environment variable.");
        }

        var message =
            $"Your ICE Computer password reset OTP is {otp}. It expires in {expiresInMinutes} minutes. Do not share this code with anyone.";

        switch (provider.ToLowerInvariant())
        {
            case "twilio":
                await SendViaTwilioAsync(mobile, message, cancellationToken);
                break;

            case "fast2sms":
                await SendViaFast2SmsAsync(mobile, otp, cancellationToken);
                break;

            case "webhook":
                await SendViaWebhookAsync(mobile, message, cancellationToken);
                break;

            case "devlogger":
                if (!_environment.IsDevelopment())
                {
                    throw new InvalidOperationException(
                        "DevLogger SMS provider is only permitted in Development environment.");
                }

                _logger.LogWarning(
                    "[DEV SMS] To: {Mobile} | Message: {Message}",
                    FormatE164Mobile(mobile),
                    message);
                break;

            default:
                throw new InvalidOperationException(
                    $"Unsupported SMS provider '{provider}'. Supported values: Twilio, Fast2SMS, Webhook.");
        }
    }

    private async Task SendViaTwilioAsync(
        string mobile,
        string message,
        CancellationToken cancellationToken)
    {
        var accountSid = _configuration["Sms:Twilio:AccountSid"];
        var authToken = _configuration["Sms:Twilio:AuthToken"];
        var fromNumber = _configuration["Sms:Twilio:FromNumber"];

        if (string.IsNullOrWhiteSpace(accountSid) ||
            string.IsNullOrWhiteSpace(authToken) ||
            string.IsNullOrWhiteSpace(fromNumber))
        {
            throw new InvalidOperationException(
                "Twilio SMS credentials are missing. Configure Sms__Twilio__AccountSid, Sms__Twilio__AuthToken, and Sms__Twilio__FromNumber.");
        }

        var client = _httpClientFactory.CreateClient();
        var endpoint = $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(accountSid)}/Messages.json";

        var authBytes = Encoding.ASCII.GetBytes($"{accountSid}:{authToken}");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(authBytes));

        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["To"] = FormatE164Mobile(mobile),
            ["From"] = fromNumber,
            ["Body"] = message
        });

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Twilio SMS failed with status {StatusCode}: {ResponseBody}",
                (int)response.StatusCode,
                body);
            throw new HttpRequestException("Failed to send OTP SMS via Twilio.");
        }
    }

    private async Task SendViaFast2SmsAsync(
        string mobile,
        string otp,
        CancellationToken cancellationToken)
    {
        var apiKey = _configuration["Sms:Fast2Sms:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Fast2SMS API key is missing. Configure Sms__Fast2Sms__ApiKey.");
        }

        var route = _configuration["Sms:Fast2Sms:Route"];
        if (string.IsNullOrWhiteSpace(route))
        {
            route = "otp";
        }

        var client = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.fast2sms.com/dev/bulkV2");
        request.Headers.TryAddWithoutValidation("authorization", apiKey);

        var payload = new Dictionary<string, string>
        {
            ["route"] = route,
            ["variables_values"] = otp,
            ["numbers"] = mobile
        };

        var senderId = _configuration["Sms:Fast2Sms:SenderId"];
        if (!string.IsNullOrWhiteSpace(senderId))
        {
            payload["sender_id"] = senderId;
        }

        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Fast2SMS failed with status {StatusCode}: {ResponseBody}",
                (int)response.StatusCode,
                body);
            throw new HttpRequestException("Failed to send OTP SMS via Fast2SMS.");
        }
    }

    private async Task SendViaWebhookAsync(
        string mobile,
        string message,
        CancellationToken cancellationToken)
    {
        var webhookUrl = _configuration["Sms:Webhook:Url"];
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            throw new InvalidOperationException(
                "Webhook SMS URL is missing. Configure Sms__Webhook__Url.");
        }

        var client = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, webhookUrl);

        var apiKey = _configuration["Sms:Webhook:ApiKey"];
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.TryAddWithoutValidation("X-Api-Key", apiKey);
        }

        request.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                mobile = FormatE164Mobile(mobile),
                message
            }),
            Encoding.UTF8,
            "application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Webhook SMS failed with status {StatusCode}: {ResponseBody}",
                (int)response.StatusCode,
                body);
            throw new HttpRequestException("Failed to send OTP SMS via Webhook.");
        }
    }

    private string FormatE164Mobile(string mobile)
    {
        var trimmed = mobile.Trim();
        if (trimmed.StartsWith('+'))
        {
            return trimmed;
        }

        var countryCode = _configuration["Sms:DefaultCountryCode"];
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            countryCode = "+91";
        }

        return $"{countryCode.Trim()}{trimmed}";
    }
}
