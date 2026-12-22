using System.Net;
using System.Text;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class MarketFeedTests
{
    [Theory]
    [InlineData("Süt", "Pınar Yarım Yağlı Süt 1 L", 1030)]
    [InlineData("Süt", "İçim UHT Süt %3,1 Yağlı 1 Lt", 1030)]
    [InlineData("Süt", "Sek Süt Tam Yağlı 4x1 L", 4120)]
    [InlineData("Domates", "Domates Salkım Kg", 1000)]
    [InlineData("Domates", "DOMATES", 1000)]
    [InlineData("Yumurta", "Keskinoğlu Gezen Tavuk Yumurtası 15'li 53-62 G", 870)]
    [InlineData("Yumurta", "Yumurta M 30'lu", 1740)]
    [InlineData("Kırmızı mercimek", "Reis Kırmızı Mercimek 1 Kg", 1000)]
    [InlineData("Beyaz peynir", "Sütaş Tam Yağlı Beyaz Peynir 500 G", 500)]
    [InlineData("Zeytinyağı", "Komili Riviera Zeytinyağı 1 L", 910)]
    [InlineData("Zeytinyağı", "Naturel Sızma Zeytin Yağı 2 L", 1820)]
    [InlineData("Ayçiçek yağı", "Yudum Ayçiçek Yağı 5 L", 4600)]
    [InlineData("Un", "Söke Buğday Unu 2 Kg", 2000)]
    [InlineData("Un", "Sinangil Un 5 kg", 5000)]
    [InlineData("Tavuk göğsü", "Banvit Piliç Göğüs Bonfile Kg", 1000)]
    [InlineData("Domates salçası", "Tat Domates Salçası 830 g", 830)]
    [InlineData("Makarna", "Barilla Spagetti Makarna 500 g", 500)]
    [InlineData("Yoğurt", "Eker Kaymaksız Yoğurt 1,5 Kg", 1500)]
    [InlineData("Maydanoz", "Maydanoz Adet", 0)]
    [InlineData("Maydanoz", "Maydanoz Demet", 60)]
    [InlineData("Marul", "Marul Kıvırcık Adet", 300)]
    [InlineData("Kabartma tozu", "Dr. Oetker Kabartma Tozu 5x10 G", 50)]
    [InlineData("Bezelye", "Superfresh Dondurulmuş Bezelye 450 G", 450)]
    [InlineData("Şeker", "Balküpü Toz Şeker 1 Kg", 1000)]
    [InlineData("Ton balığı", "Dardanel Ton Balığı 2x140 G", 280)]
    [InlineData("Dana kıyma", "Dana Kıyma 400 g", 400)]
    public void Urun_adi_malzeme_ve_paketle_eslesir(string ingredient, string product, double grams)
    {
        var pack = ProductMatcher.Match(ingredient, product);
        if (grams == 0) Assert.Null(pack);
        else Assert.Equal(grams, pack!.Grams, 0);
    }

    [Theory]
    [InlineData("Süt", "Ülker Çikolatalı Süt 200 ml")]
    [InlineData("Süt", "Muzlu Süt 180 ml")]
    [InlineData("Süt", "Eti Süt Burger 35 g Kakaolu")]
    [InlineData("Süt", "Bebek Sütü 1 L Devam Sütü Bebek")]
    [InlineData("Süt", "Hindistan Cevizi Sütü 400 ml")]
    [InlineData("Süt", "Pınar Süt 4'lü 200 ml")]
    [InlineData("Domates", "Tat Domates Salçası 830 G")]
    [InlineData("Domates", "Domates Çorbası 65 g")]
    [InlineData("Domates", "Cherry Domates 250 g")]
    [InlineData("Un", "Galeta Unu 250 g")]
    [InlineData("Un", "Mısır Unu 500 g")]
    [InlineData("Un", "Pirinç Unu 250 g")]
    [InlineData("Limon", "Limon Suyu 1 L")]
    [InlineData("Limon", "Limon Kolonyası 400 ml Kolonya")]
    [InlineData("Biber", "Pul Biber 100 g")]
    [InlineData("Elma", "Elma Sirkesi 500 ml")]
    [InlineData("Patates", "Patates Cipsi 150 g")]
    [InlineData("Kırmızı mercimek", "Yeşil Mercimek 1 kg")]
    [InlineData("Yoğurt", "Meyveli Yoğurt 100 g")]
    [InlineData("Zeytin", "Zeytin Ezmesi 180 g")]
    [InlineData("Zeytin", "Zeytinyağı 1 L")]
    [InlineData("Pirinç", "Pirinç Patlağı 100 g")]
    [InlineData("Şeker", "Şekerli Vanilin 5 g")]
    [InlineData("Yumurta sarısı", "Yumurta 15'li")]
    [InlineData("Dana kıyma", "Dana Kıyma")]
    public void Baska_urun_malzeme_sayilmaz(string ingredient, string product) => Assert.Null(ProductMatcher.Match(ingredient, product));

    [Fact]
    public void Butun_tarif_malzemelerinin_arama_adi_kendisiyle_eslesir()
    {
        var names = AkilliYemekTarifOneriSistemi.Data.Seed.DemoRecipes.All.SelectMany(r => r.Ingredients).Select(i => i.Name).Distinct()
            .Where(n => ProductMatcher.QueryFor(n) != null).ToList();
        Assert.True(names.Count > 90);
        Assert.All(names, n => Assert.NotNull(ProductMatcher.Match(n, ProductMatcher.QueryFor(n) + (IngredientCatalog.Classify(n).Head!.Name == "Yumurta" ? " 10'lu" : " 500 g"))));
    }

    private static StoreProduct P(string name, string market, decimal price) => new(name, market, price, DateTime.UtcNow);

    [Fact]
    public void Her_marketten_benzer_paketin_ucuzu_secilir_aykiri_fiyat_elenir()
    {
        var picked = ProductMatcher.Pick("Pirinç", new[]
        {
            P("Baldo Pirinç 1 kg", "BİM", 80), P("Osmancık Pirinç 1 kg", "BİM", 70), P("Pirinç 5 kg", "BİM", 300),
            P("Pirinç 1 kg", "ŞOK", 6), P("Yerli Pirinç 1 kg", "ŞOK", 75), P("Pirinç Unu 1 kg", "A101", 20)
        });
        Assert.Equal(new[] { ("BİM", 70m), ("ŞOK", 75m) }, picked.Select(p => (p.Product.Market, p.Product.Price)).Order());
    }

    [Theory]
    [InlineData("BIM", "BİM")]
    [InlineData("bim", "BİM")]
    [InlineData("sok_market", "ŞOK")]
    [InlineData("ŞOK", "ŞOK")]
    [InlineData("A-101", "A101")]
    [InlineData("a101", "A101")]
    [InlineData("CARREFOURSA", "CarrefourSA")]
    [InlineData("Migros Sanal Market", "Migros")]
    [InlineData("tarim_kredi", "Tarım Kredi")]
    [InlineData("Trendyol", null)]
    [InlineData("", null)]
    public void Market_adlari_tek_yazima_cevrilir(string raw, string? expected) => Assert.Equal(expected, MarketNames.Of(raw));

    [Theory]
    [InlineData("42.5", 42.5)]
    [InlineData("42,50 ₺", 42.5)]
    [InlineData("1.249,90", 1249.9)]
    public void Fiyat_yazimlari_okunur(string text, double expected) => Assert.Equal((decimal)expected, JsonMarketSource.Money(text));

    [Fact]
    public void Duz_ve_ic_ice_yanitlar_okunur()
    {
        var now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        var nested = JsonMarketSource.Read("""{"data":{"items":[{"title":"Süt","size":"1 L","shops":[{"m":"bim","p":"39,50 ₺","t":"2026-12-21T08:00:00Z"},{"m":"Bilinmeyen","p":1}]}]}}""",
            new() { Items = "data.items", Name = "title, size", Offers = "shops", Market = "m", Price = "p", Date = "t" }, now, out var rows);
        Assert.Equal(1, rows);
        Assert.Equal(new StoreProduct("Süt 1 L", "BİM", 39.5m, new DateTime(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc)), nested.Single());

        var flat = JsonMarketSource.Read("""[{"name":"Un 2 kg","market":"ŞOK","price":45.9},{"name":"Un","market":"ŞOK"}]""", new(), now, out rows);
        Assert.Equal((2, 45.9m, now), (rows, flat.Single().Price, flat.Single().SeenAt));
        Assert.Empty(JsonMarketSource.Read("""{"error":"x"}""", new() { Items = "data" }, now, out rows));
    }

    private sealed class Shop : HttpMessageHandler
    {
        public readonly System.Collections.Concurrent.ConcurrentBag<string> Asked = new();
        public string? Key;
        public HttpStatusCode Status = HttpStatusCode.OK;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var q = Uri.UnescapeDataString(request.RequestUri!.Query[3..]);
            Asked.Add(q);
            Key = request.Headers.GetValues("X-Anahtar").Single();
            var body = $$"""[{"name":"{{q}} 500 g","market":"BIM","price":40},{"name":"{{q}} 500 g","market":"sok","price":45}]""";
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> With(AppFactory app, Shop shop) => app.WithWebHostBuilder(b =>
    {
        b.UseSetting("Prices:Market:Url", "http://kaynak.test/ara?q={q}");
        b.UseSetting("Prices:Market:KeyHeader", "X-Anahtar");
        b.UseSetting("Prices:Market:Key", "gizli");
        b.UseSetting("Prices:Market:PauseSeconds", "0");
        b.ConfigureTestServices(s => s.Configure<HttpClientFactoryOptions>(nameof(IMarketSource), o => o.HttpMessageHandlerBuilderActions.Add(x => x.PrimaryHandler = shop)));
    });

    private static async Task<bool> Until(Func<bool> done)
    {
        for (var i = 0; i < 300 && !done(); i++) await Task.Delay(100);
        return done();
    }

    [Fact]
    public async Task Fiyatlar_elle_giris_olmadan_kaynaktan_gelir()
    {
        await using var app = new AppFactory();
        var shop = new Shop();
        await using var web = With(app, shop);
        _ = web.CreateClient();
        List<Models.MarketPrice> Rows()
        {
            using var scope = web.Services.CreateScope();
            return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices.Include(p => p.Ingredient).ToList();
        }
        Assert.True(await Until(() => Rows().Select(r => r.IngredientId).Distinct().Count() > 90));
        Assert.Equal("gizli", shop.Key);
        var salt = Rows().Where(r => r.Ingredient.Name == "Tuz").OrderBy(r => r.Price).ToList();
        Assert.Equal(new[] { ("BİM", 40m, 500d), ("ŞOK", 45m, 500d) }, salt.Select(r => (r.Market, r.Price, r.PackGrams)));

        // Yeni çekilen fiyat, süresi dolmadan bir daha sorulmaz.
        var feed = web.Services.GetRequiredService<IMarketPriceFeed>();
        Assert.True(await Until(() => feed.Request(Rows().Select(r => r.IngredientId)) == 0));
        Assert.Single(shop.Asked, q => q == "Tuz");
    }

    [Fact]
    public async Task Anahtar_reddedilirse_kaynaga_yuklenilmez()
    {
        await using var app = new AppFactory();
        var shop = new Shop { Status = HttpStatusCode.Unauthorized };
        await using var web = With(app, shop);
        _ = web.CreateClient();
        Assert.True(await Until(() => !shop.Asked.IsEmpty));
        await Task.Delay(500);
        Assert.Single(shop.Asked);
        Assert.Equal(0, web.Services.GetRequiredService<IMarketPriceFeed>().Request(Enumerable.Range(1, 200)));
    }
}
