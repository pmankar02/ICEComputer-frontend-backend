
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace ICEComputer.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GeminiController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public GeminiController(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _configuration = configuration;
            _httpClient = httpClientFactory.CreateClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(45);
        }

        [HttpPost("chat")]
        public async Task<IActionResult> Chat(
            [FromBody] ChatRequest request)
        {
            var apiKey = _configuration["Gemini:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return StatusCode(500, "Gemini API Key is missing.");
            }

            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest("Message cannot be empty.");
            }

            var url =
                $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3.6-flash:generateContent?key={apiKey}";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = request.Message }
                        }
                    }
                },
                generationConfig = new
                {
                    maxOutputTokens = 2048,
                    thinkingConfig = new
                    {
                        thinkingLevel = "LOW"
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    using var content = new StringContent(
                        json,
                        Encoding.UTF8,
                        "application/json");

                    using var response = await _httpClient.PostAsync(
                        url,
                        content,
                        HttpContext.RequestAborted);

                    var result = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        using var document = JsonDocument.Parse(result);

                        var answer = document.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text")
                            .GetString();

                        return Ok(new { reply = answer });
                    }

                    if ((int)response.StatusCode == 429 ||
                        (int)response.StatusCode == 503)
                    {
                        if (attempt < 3)
                        {
                            await Task.Delay(
                                TimeSpan.FromSeconds(
                                    Math.Pow(2, attempt - 1)),
                                HttpContext.RequestAborted);

                            continue;
                        }
                    }

                    return StatusCode(
                        (int)response.StatusCode,
                        result);
                }
                catch (TaskCanceledException)
                    when (!HttpContext.RequestAborted.IsCancellationRequested)
                {
                    return StatusCode(
                        504,
                        "Gemini request timed out. Please try again.");
                }
                catch (HttpRequestException)
                {
                    return StatusCode(
                        502,
                        "Unable to connect to Gemini API. Please try again.");
                }
            }

            return StatusCode(503, "Gemini API is temporarily unavailable.");
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }
}
