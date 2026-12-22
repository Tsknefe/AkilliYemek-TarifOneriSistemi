using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Services.Ai
{
    /// Suggestions: Google'ın yanıtla birlikte gösterilmesini istediği arama önerileri (HTML).
    public sealed record WebAnswer(string Text, IReadOnlyList<(string Title, string Url)> Sources, string? Suggestions);

    /// Limited: anahtarın arama kotası bitmiş veya anahtarda arama açık değil. Failed: arama hiç yapılamadı.
    public sealed record WebSearchResult(WebAnswer? Answer, bool Limited = false, bool Failed = false);

    public interface IWebSearch
    {
        bool IsConfigured { get; }
        Task<WebSearchResult> PricesAsync(string ingredient, CancellationToken ct = default);
    }

    /// Google Arama destekli Gemini yanıtı. Google'ın koşulları gereği yalnızca soruyu soran kullanıcıya olduğu gibi gösterilir; kaydedilmez, önbelleğe alınmaz, sepet hesabına katılmaz.
    public class GeminiWebSearch(HttpClient http, IOptions<GeminiOptions> options, ILogger<GeminiWebSearch> logger) : IWebSearch
    {
        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
        private readonly GeminiOptions _options = options.Value;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

        private static string Instruction(DateTime today) => $"""
Türkiye'deki zincir marketlerin güncel raf fiyatlarını Google'da arayıp özetliyorsun. Bugün {today:dd.MM.yyyy}.
Şu marketlere bak: BİM, A101, ŞOK, Migros, CarrefourSA, Tarım Kredi.
Her market için tek satır yaz: Market: fiyat ₺, ürün adı ve gramaj, fiyatın tarihi.
Her markette ürünün sade ve standart çeşitleri içinden en ucuzunu seç. Organik, bakraçlık, laktozsuz, salkım gibi özel çeşidi yalnızca sadesi yoksa yaz.
Yağ oranı veya çeşit fiyatı değiştiriyorsa (yağsız, yarım yağlı, tam yağlı gibi) ürün adında belirt.
Paket 1 kg veya 1 litre değilse parantez içinde kilo veya litre fiyatını da yaz.
Yalnızca arama sonuçlarında açıkça yazan fiyatı yaz. Tahmin etme, ortalama alma, fiyat uydurma.
Son 30 günde yayımlanmamış fiyatı yazma. Tarihi belli değilse "tarihi belirsiz" yaz.
Fiyatını bulamadığın marketleri en sonda tek satırda "Bulunamadı:" diye say.
Düz metin yaz; başlık, tablo, yıldız, giriş veya kapanış cümlesi kullanma.
""";

        public async Task<WebSearchResult> PricesAsync(string ingredient, CancellationToken ct = default)
        {
            if (!IsConfigured) return new(null);
            var today = DateTime.UtcNow.AddHours(3);
            var body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = Instruction(today) }) },
                ["contents"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = $"{ingredient} market fiyatı {today.ToString("MMMM yyyy", Tr)}" })
                }),
                ["tools"] = new JsonArray(new JsonObject { ["google_search"] = new JsonObject() })
            };
            var model = string.IsNullOrWhiteSpace(_options.SearchModel) ? _options.Model : _options.SearchModel;
            using var request = new HttpRequestMessage(HttpMethod.Post, $"models/{Uri.EscapeDataString(model)}:generateContent") { Content = JsonContent.Create(body) };
            request.Headers.Add("x-goog-api-key", _options.ApiKey);
            try
            {
                using var response = await http.SendAsync(request, ct);
                if (response.IsSuccessStatusCode) return new(Read(await response.Content.ReadFromJsonAsync<JsonNode>(ct)));
                logger.LogWarning("Gemini araması başarısız: {Status} {Message}", (int)response.StatusCode, await ErrorAsync(response, ct));
                return new(null, response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden, true);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException || ex is OperationCanceledException && !ct.IsCancellationRequested)
            {
                logger.LogWarning("Gemini araması yanıt vermedi: {Message}", ex.Message);
                return new(null, Failed: true);
            }
        }

        /// Google'ın hata açıklaması, örneğin modelin yeni hesaplara kapalı olduğu.
        private static async Task<string> ErrorAsync(HttpResponseMessage response, CancellationToken ct)
        {
            try
            {
                var text = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))?["error"]?["message"]?.GetValue<string>() ?? "";
                return text.Length > 300 ? text[..300] : text;
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return ""; }
        }

        /// Arama yapılmadan yazılmış yanıtın kaynağı olmaz, o yanıt gösterilmez.
        public static WebAnswer? Read(JsonNode? root)
        {
            var candidate = root?["candidates"]?[0];
            var text = string.Concat(candidate?["content"]?["parts"]?.AsArray().Where(p => p?["thought"]?.GetValue<bool>() != true).Select(p => p?["text"]?.GetValue<string>()) ?? []).Trim();
            var grounding = candidate?["groundingMetadata"];
            var sources = grounding?["groundingChunks"]?.AsArray().Select(c => c?["web"])
                .Select(w => (Title: w?["title"]?.GetValue<string>() ?? "Kaynak", Url: w?["uri"]?.GetValue<string>() ?? ""))
                .Where(s => Uri.TryCreate(s.Url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps).DistinctBy(s => s.Url).ToList() ?? [];
            return text.Length == 0 || sources.Count == 0 ? null : new WebAnswer(text, sources, grounding?["searchEntryPoint"]?["renderedContent"]?.GetValue<string>());
        }
    }
}
