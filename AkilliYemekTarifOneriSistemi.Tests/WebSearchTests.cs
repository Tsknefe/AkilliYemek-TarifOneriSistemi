using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class WebSearchTests
{
    private const string Grounded = """
{"candidates":[{"content":{"parts":[{"text":"düşünce","thought":true},{"text":"BİM: 35,00 ₺, süt 1 L, 18.12.2026"}]},"groundingMetadata":{
"searchEntryPoint":{"renderedContent":"<div>öneri</div>"},
"groundingChunks":[{"web":{"uri":"https://ornek.com/a","title":"ornek.com"}},{"web":{"uri":"https://ornek.com/a","title":"ornek.com"}},{"web":{"uri":"javascript:alert(1)","title":"kötü"}}]}}]}
""";

    private sealed class Google(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public JsonNode? Sent;
        public string? Path;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Path = request.RequestUri!.AbsolutePath;
            Sent = JsonNode.Parse(await request.Content!.ReadAsStringAsync(ct));
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static GeminiWebSearch Search(HttpMessageHandler google, string key = "k") =>
        new(new HttpClient(google) { BaseAddress = new Uri("http://google.test/v1beta/") }, Options.Create(new GeminiOptions { ApiKey = key, SearchModel = "arama-modeli" }), NullLogger<GeminiWebSearch>.Instance);

    [Fact]
    public async Task Yanit_kaynaklari_ve_arama_onerisiyle_gelir()
    {
        var google = new Google(HttpStatusCode.OK, Grounded);
        var answer = (await Search(google).PricesAsync("Süt")).Answer!;
        Assert.Equal("BİM: 35,00 ₺, süt 1 L, 18.12.2026", answer.Text);
        Assert.Equal(("ornek.com", "https://ornek.com/a"), Assert.Single(answer.Sources));
        Assert.Equal("<div>öneri</div>", answer.Suggestions);
        Assert.Equal("/v1beta/models/arama-modeli:generateContent", google.Path);
        Assert.NotNull(google.Sent!["tools"]![0]!["google_search"]);
    }

    [Fact]
    public async Task Kaynagi_olmayan_yanit_gosterilmez() =>
        Assert.Null((await Search(new Google(HttpStatusCode.OK, """{"candidates":[{"content":{"parts":[{"text":"BİM: 10 ₺"}]}}]}""")).PricesAsync("Süt")).Answer);

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, true)]
    [InlineData(HttpStatusCode.Forbidden, true)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    [InlineData(HttpStatusCode.NotFound, false, "{\"error\":{\"message\":\"model yok\"}}")]
    [InlineData(HttpStatusCode.BadGateway, false, "<html>")]
    public async Task Hata_kodu_kullaniciya_dogru_anlatilir(HttpStatusCode status, bool limited, string body = "{}")
    {
        var result = await Search(new Google(status, body)).PricesAsync("Süt");
        Assert.Null(result.Answer);
        Assert.Equal(limited, result.Limited);
        Assert.True(result.Failed);
    }

    [Fact]
    public async Task Anahtar_yoksa_istek_atilmaz()
    {
        var google = new Google(HttpStatusCode.OK, Grounded);
        Assert.Null((await Search(google, "").PricesAsync("Süt")).Answer);
        Assert.Null(google.Path);
    }
}

public class WebSearchSwitchTests : IClassFixture<AppFactory>
{
    private readonly AppFactory _app;
    public WebSearchSwitchTests(AppFactory app) => _app = app;

    [Fact]
    public async Task Arama_kapali_gelir_ve_ayar_kalici_olarak_degisir()
    {
        using var app = _app.WithWebHostBuilder(b => b.UseSetting("Gemini:ApiKey", "deneme"));
        async Task<T> Run<T>(Func<IWebSearchSwitch, Task<T>> work)
        {
            using var scope = app.Services.CreateScope();
            return await work(scope.ServiceProvider.GetRequiredService<IWebSearchSwitch>());
        }

        Assert.False(await Run(s => s.IsOnAsync()));
        foreach (var on in new[] { true, true, false, true })
        {
            await Run(async s => { await s.SetAsync(on); return 0; });
            Assert.Equal(on, await Run(s => s.IsOnAsync()));
        }

        using var noKey = _app.Services.CreateScope();
        Assert.False(await noKey.ServiceProvider.GetRequiredService<IWebSearchSwitch>().IsOnAsync());
    }

    [Fact]
    public async Task Ayari_yalnizca_yonetici_degistirir()
    {
        var http = _app.CreateClient(new() { AllowAutoRedirect = false });
        var response = await http.PostAsync("/Admin/WebSearch", new FormUrlEncodedContent([new("on", "true")]));
        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
    }
}
