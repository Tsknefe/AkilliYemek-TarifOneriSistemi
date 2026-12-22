using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Services.Ai
{
    public sealed record LlmImage(string MimeType, byte[] Bytes);

    public interface ILlmClient
    {
        bool IsConfigured { get; }
        Task<T?> GenerateAsync<T>(string instruction, string input, JsonNode schema, CancellationToken ct = default, LlmImage? image = null) where T : class;
    }

    public class GeminiOptions
    {
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "gemini-3.8-flash";
        public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";
        public int TimeoutSeconds { get; set; } = 20;
    }

    public class GeminiClient : ILlmClient
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _http;
        private readonly GeminiOptions _options;
        private readonly ILogger<GeminiClient> _logger;

        public GeminiClient(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiClient> logger)
        {
            _http = http;
            _options = options.Value;
            _logger = logger;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

        public async Task<T?> GenerateAsync<T>(string instruction, string input, JsonNode schema, CancellationToken ct = default, LlmImage? image = null)
            where T : class
        {
            if (!IsConfigured) return null;

            try
            {
                using var structured = await SendAsync(instruction, input, schema, structured: true, image, ct);
                if (structured.IsSuccessStatusCode) return await ReadAsync<T>(structured, ct);

                if (structured.StatusCode == HttpStatusCode.BadRequest)
                {
                    using var plain = await SendAsync(instruction, input, schema, structured: false, image, ct);
                    if (plain.IsSuccessStatusCode) return await ReadAsync<T>(plain, ct);
                    _logger.LogWarning("Gemini isteği reddedildi: {Status}", (int)plain.StatusCode);
                    return null;
                }

                _logger.LogWarning("Gemini isteği başarısız: {Status}", (int)structured.StatusCode);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException
                                       || ex is OperationCanceledException && !ct.IsCancellationRequested)
            {
                _logger.LogWarning("Gemini yanıtı alınamadı: {Message}", ex.Message);
            }
            return null;
        }

        private Task<HttpResponseMessage> SendAsync(
            string instruction, string input, JsonNode schema, bool structured, LlmImage? image, CancellationToken ct)
        {
            var system = structured
                ? instruction
                : instruction + "\nYalnızca şu JSON şemasına uyan JSON döndür, başka metin yazma:\n" + schema.ToJsonString();

            var parts = new JsonArray(new JsonObject { ["text"] = input });
            if (image != null)
                parts.Add(new JsonObject { ["inlineData"] = new JsonObject { ["mimeType"] = image.MimeType, ["data"] = Convert.ToBase64String(image.Bytes) } });

            var body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = system }) },
                ["contents"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = parts
                })
            };
            if (structured)
                body["generationConfig"] = new JsonObject
                {
                    ["responseFormat"] = new JsonObject
                    {
                        ["text"] = new JsonObject { ["mimeType"] = "APPLICATION_JSON", ["schema"] = schema.DeepClone() }
                    }
                };

            var request = new HttpRequestMessage(HttpMethod.Post, $"models/{Uri.EscapeDataString(_options.Model)}:generateContent")
            {
                Content = JsonContent.Create(body)
            };
            request.Headers.Add("x-goog-api-key", _options.ApiKey);
            return _http.SendAsync(request, ct);
        }

        private static async Task<T?> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct) where T : class
        {
            var root = await response.Content.ReadFromJsonAsync<JsonNode>(ct);
            var parts = root?["candidates"]?[0]?["content"]?["parts"]?.AsArray();
            var text = string.Concat(parts?.Where(p => p?["thought"]?.GetValue<bool>() != true).Select(p => p?["text"]?.GetValue<string>()) ?? []);

            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            return start < 0 || end <= start ? null : JsonSerializer.Deserialize<T>(text[start..(end + 1)], Json);
        }
    }
}
