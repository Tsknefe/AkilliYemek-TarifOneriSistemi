using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class AssistantTests
{
    [Fact]
    public void Yerel_ayristirici_cumleyi_anlar()
    {
        var i = KitchenAssistant.ParseLocally("Evde domates, yumurta ve sivri biber var, 20 dakikam var, mantar olmasın. Kahvaltı için.");
        Assert.Equal(new[] { "Domates", "Yumurta", "Biber" }, i.Ingredients);
        Assert.Equal(new[] { "Mantar" }, i.Exclude);
        Assert.Equal(20, i.MaxMinutes);
        Assert.Equal("breakfast", i.Meal);
    }

    private sealed class Handler(Func<HttpRequestMessage, string, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(ct));
            return reply(request, Bodies[^1]);
        }
    }

    private static HttpResponseMessage Ok(string text) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(new JsonObject
        {
            ["candidates"] = new JsonArray(new JsonObject { ["content"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = text }) } })
        }.ToJsonString(), Encoding.UTF8, "application/json")
    };

    private static GeminiClient Client(HttpMessageHandler handler, string key = "test") => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://example.test/v1beta/") },
        Options.Create(new GeminiOptions { ApiKey = key }), NullLogger<GeminiClient>.Instance);

    private static readonly JsonNode Schema = JsonNode.Parse("""{"type":"object"}""")!;

    [Fact]
    public async Task Gemini_yaniti_okunur_ve_anahtar_baslikta_gider()
    {
        var handler = new Handler((r, _) =>
        {
            Assert.Equal("test", r.Headers.GetValues("x-goog-api-key").Single());
            Assert.DoesNotContain("test", r.RequestUri!.Query);
            return Ok("""{"ingredients":["domates"],"maxMinutes":15}""");
        });
        var result = await Client(handler).GenerateAsync<AssistantIntent>("sistem", "girdi", Schema);
        Assert.Equal("domates", result!.Ingredients!.Single());
        Assert.Equal(15, result.MaxMinutes);
        Assert.Contains("responseFormat", handler.Bodies[0]);
    }

    [Fact]
    public async Task Yapilandirilmis_istek_reddedilirse_duz_istek_denenir()
    {
        var handler = new Handler((_, body) => body.Contains("responseFormat")
            ? new HttpResponseMessage(HttpStatusCode.BadRequest)
            : Ok("```json\n{\"ingredients\":[\"un\"]}\n```"));
        var result = await Client(handler).GenerateAsync<AssistantIntent>("sistem", "girdi", Schema);
        Assert.Equal("un", result!.Ingredients!.Single());
        Assert.Equal(2, handler.Bodies.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Servis_hatasinda_bos_doner(HttpStatusCode code) =>
        Assert.Null(await Client(new Handler((_, _) => new HttpResponseMessage(code))).GenerateAsync<AssistantIntent>("s", "g", Schema));

    [Fact]
    public async Task Anahtar_yoksa_istek_atilmaz()
    {
        var handler = new Handler((_, _) => throw new InvalidOperationException());
        Assert.Null(await Client(handler, "").GenerateAsync<AssistantIntent>("s", "g", Schema));
        Assert.Empty(handler.Bodies);
    }
}
