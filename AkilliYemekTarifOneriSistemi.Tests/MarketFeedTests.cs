using System.Net;
using System.Text;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services;
using MarketFiyatlari;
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
    [InlineData("Soğan", "Kuru Soğan Kg", 1000)]
    [InlineData("Bulgur", "Duru Pilavlık Bulgur 1 kg", 1000)]
    [InlineData("Sucuk", "Sultan Etçi Premıum Dana Kangal Sucuk 200 G", 200)]
    [InlineData("Vanilya", "Şekerli Vanilin 5x5 g", 25)]
    [InlineData("Marul", "Salata Kıvırcık", 300)]
    [InlineData("Muz", "Yerli Muz Kg", 1000)]
    [InlineData("Domates", "Salkım Domates Kg", 1000)]
    [InlineData("Patlıcan", "Patlıcan Kemer Kg", 1000)]
    [InlineData("Kabak", "Kabak Sakız Kg", 1000)]
    [InlineData("Kapya biber", "Kırmızı Biber Kg", 1000)]
    [InlineData("Mantar", "Mantar 300 g Paket", 300)]
    [InlineData("Asma yaprağı", "Salamura Asma Yaprak 500 G Paket", 500)]
    [InlineData("Zeytin", "Lio Salamura Siyah Zeytin (201-260) 500 g", 500)]
    [InlineData("Yumurta", "Anadolu Çiftliği M Yumurta 30'lu (53-63 g)", 1740)]
    [InlineData("Süt", "Mis Pastörize Doğal İçme Sütü 1 L", 1030)]
    [InlineData("Yoğurt", "Mis Yoğurt Tam Yağlı Homojenize 3000 g", 3000)]
    [InlineData("Ayçiçek yağı", "Evin Ayçiçek Yağı Pet 5 L", 4600)]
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
    [InlineData("Pirinç", "Ovadan Kırık Pirinç 1 Kg")]
    [InlineData("Kuru fasulye", "Bizim Vatan Haşlanmış Kuru Fasulye 800 Gr")]
    [InlineData("Şeker", "Şekerli Vanilin 5 g")]
    [InlineData("Yumurta sarısı", "Yumurta 15'li")]
    [InlineData("Dana kıyma", "Dana Kıyma")]
    [InlineData("Avokado", "Yemeye Hazır Avokado 2'li Paket")]
    [InlineData("Biber", "Kırmızı Biber Kg")]
    [InlineData("Beyaz peynir", "Mis Tam Yağlı Tost Peyniri 1 kg")]
    public void Baska_urun_malzeme_sayilmaz(string ingredient, string product) => Assert.Null(ProductMatcher.Match(ingredient, product));

    [Fact]
    public void Benzer_paketin_ucuzu_secilir_aykiri_fiyat_elenir()
    {
        MarketProduct P(string name, decimal price) => new(name, "ŞOK", price, DateTime.UtcNow);
        var shelf = new Shelf(new[] { P("Baldo Pirinç 1 kg", 80), P("Osmancık Pirinç 1 kg", 70), P("Pirinç 5 kg", 300), P("Pirinç 1 kg", 6), P("Pirinç Unu 1 kg", 20) });
        Assert.Equal((70m, 1000d), (ProductMatcher.Pick("Pirinç", shelf)!.Value.Product.Price, ProductMatcher.Pick("Pirinç", shelf)!.Value.Pack.Grams));
        Assert.Null(ProductMatcher.Pick("Süt", shelf));
    }

    [Fact]
    public void Robots_kurallari_uygulanir()
    {
        var r = RobotsRules.Parse("User-agent: *\nDisallow: /arama\nDisallow: /*?sort\nAllow: /arama/yardim # açık\n\nUser-agent: BLEXBot\nUser-agent: MJ12bot\nDisallow: /", "PorsiyonBot");
        Assert.True(r.Allows("/sebze-c-40?page=2"));
        Assert.False(r.Allows("/arama?q=sut"));
        Assert.True(r.Allows("/arama/yardim"));
        Assert.False(r.Allows("/sebze-c-40?sort=ucuz"));
        Assert.False(RobotsRules.Parse("User-agent: *\nAllow: /\n\nUser-agent: porsiyonbot\nDisallow: /", "PorsiyonBot").Allows("/sebze-c-40"));
        Assert.True(RobotsRules.Parse("", "PorsiyonBot").Allows("/"));
    }

    private static string Card(int id, string name, params string[] prices) =>
        $"""<div><a class="x" href="/urun-p-{id}"><button></button><img alt="product-thumb"/><h2 class="t">{WebUtility.HtmlEncode(name)}</h2><div>{string.Concat(prices.Select(p => $"<span>{p.Split(',')[0]}<!-- --><i>,{p.Split(',')[1]}</i>₺</span>"))}</div><b>50 TL üzeri</b><b>9,00 TL</b></a></div>""";

    private static string Page(int total, IEnumerable<string> cards) => $"<html><script>\"1,00₺\"</script><p>{total}<!-- --> adet ürün listelendi</p><a href=\"/sebze-c-40\">Sebze</a>{string.Concat(cards)}</html>";

    [Fact]
    public void Urun_kartindan_ad_ve_gecerli_fiyat_okunur()
    {
        var now = DateTime.UtcNow;
        var (products, total) = SokCrawler.Parse(Page(46, new[] { Card(1, "Patates Kg", "39,50"), Card(2, "Riviera Zeytinyağı 1 L", "1.329,00", "265,90"), Card(3, "Anadolu M Yumurta 30'lu", "179,00") }), now);
        Assert.Equal(46, total);
        Assert.Equal(new[] { new MarketProduct("Patates Kg", "ŞOK", 39.5m, now), new MarketProduct("Riviera Zeytinyağı 1 L", "ŞOK", 265.9m, now), new MarketProduct("Anadolu M Yumurta 30'lu", "ŞOK", 179m, now) }, products.Select(p => p.Product));
    }

    /// Her reyonda 45 ürün, sayfada 20 tane.
    private sealed class Shop : HttpMessageHandler
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Asked = new();
        public string Robots = "User-agent: *\nDisallow: /arama";
        public HttpStatusCode Status = HttpStatusCode.OK;
        public string? Agent;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.PathAndQuery;
            Asked.Enqueue(path);
            Agent = request.Headers.UserAgent.ToString();
            if (path == "/robots.txt") return Task.FromResult(new HttpResponseMessage { Content = new StringContent(Robots) });
            var page = path.Contains("page=") ? int.Parse(path[(path.IndexOf("page=") + 5)..]) : 1;
            var all = Enumerable.Range(1, 45).Select(i => Card(i, path.StartsWith("/meyve") && i == 44 ? "Domates Kg" : path.StartsWith("/sut") && i == 2 ? "Mis Süt 1 L" : "Bardak " + i, "42,50"));
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Page(45, all.Skip((page - 1) * 20).Take(20)), Encoding.UTF8, "text/html") });
        }
    }

    private static Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> With(AppFactory app, Shop shop) => app.WithWebHostBuilder(b =>
    {
        b.UseSetting("Prices:Market:Enabled", "true");
        b.UseSetting("Prices:Market:SokUrl", "http://market.test/");
        b.UseSetting("Prices:Market:PauseSeconds", "0");
        b.ConfigureTestServices(s => s.Configure<HttpClientFactoryOptions>("market", o => o.HttpMessageHandlerBuilderActions.Add(x => x.PrimaryHandler = shop)));
    });

    private static async Task<List<Models.MarketPrice>> RowsAfter(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> web, Func<IMarketPriceFeed, bool> done)
    {
        _ = web.CreateClient();
        var feed = web.Services.GetRequiredService<IMarketPriceFeed>();
        for (var i = 0; i < 300 && !done(feed); i++) await Task.Delay(100);
        Assert.True(done(feed));
        using var scope = web.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().MarketPrices.Include(p => p.Ingredient).ToListAsync();
    }

    [Fact]
    public async Task Fiyatlar_elle_giris_olmadan_market_sayfalarindan_gelir()
    {
        await using var app = new AppFactory();
        var shop = new Shop();
        await using (var web = With(app, shop))
        {
            var rows = await RowsAfter(web, f => !f.Status.Working && f.Status.Done == f.Status.Total && f.Status.Total > 0);
            Assert.Equal(new[] { ("Domates", "ŞOK", 42.5m), ("Süt", "ŞOK", 42.5m) }, rows.Select(r => (r.Ingredient.Name, r.Market, r.Price)).Order());
            Assert.StartsWith("PorsiyonBot/", shop.Agent);
            Assert.Equal("/robots.txt", shop.Asked.First());
            Assert.Equal(1 + 7 * 3, shop.Asked.Count);
            Assert.False(web.Services.GetRequiredService<IMarketPriceFeed>().Status.Failed);
        }
    }

    [Fact]
    public async Task Site_reddederse_veya_robots_kapatirsa_okuma_durur()
    {
        await using var app = new AppFactory();
        var refused = new Shop { Status = HttpStatusCode.Forbidden };
        await using (var web = With(app, refused)) Assert.Empty(await RowsAfter(web, f => f.Status.Failed && !f.Status.Working));
        Assert.Equal(2, refused.Asked.Count);

        await using var second = new AppFactory();
        var closed = new Shop { Robots = "User-agent: *\nDisallow: /" };
        await using (var web = With(second, closed)) Assert.Empty(await RowsAfter(web, f => f.Status.Failed && !f.Status.Working));
        Assert.Single(closed.Asked);
    }

    private static string Row(string chain, string name, string price, string unit, string date, string amount = "null", string packUnit = "null") =>
        $$"""{"productSlug":"x","chainSlug":"{{chain}}","price":"{{price}}","unit":"{{unit}}","recordedDate":"{{date}}","productNameRaw":"{{name}}","productUrl":"https://marketfiyati.org.tr/","variant":{"fat":null,"kind":null,"packageAmount":{{amount}},"packageUnit":{{packUnit}} } }""";

    private static string Board(params string[] rows) => $$"""{"items":[{"productSlug":"x","productName":"X","unit":"kg","chains":[{{string.Join(",", rows)}}]}]}""";

    [Theory]
    [InlineData("Safya Ayçiçek Yağı Pet 5 Lt", "85.80", "litre", "5", "\"litre\"", 429)]
    [InlineData("Emin %20 Yağlı Dana Kıyma 400 Gr", "825.00", "kg", "0.4", "\"kg\"", 330)]
    [InlineData("Tarım Kredi Fasulye 8 Mm 2.5 Kg", "139.60", "kg", "2.5", "\"kg\"", 349)]
    [InlineData("Domates Kg", "62.95", "kg", "null", "null", 62.95)]
    [InlineData("Yumurta M Boy 53-62 Gr 30 Adet", "5.97", "adet", "0.062", "\"kg\"", 179.1)]
    [InlineData("Süt 4x200 Ml", "50.00", "litre", "0.2", "\"litre\"", 0)]
    [InlineData("Süt 6'lı 200 Ml", "50.00", "litre", "0.2", "\"litre\"", 0)]
    [InlineData("Peynir 500 Gr", "200.00", "kg", "1", "\"kg\"", 0)]
    [InlineData("Yumurta Organik", "9.00", "adet", "null", "null", 0)]
    public void Birim_fiyat_paket_fiyatina_cevrilir(string name, string price, string unit, string amount, string packUnit, double expected)
    {
        var found = HepsiHalBoard.Parse(Board(Row("bim", name, price, unit, "2026-12-22", amount, packUnit)), DateTime.UtcNow)["bim"].ToList();
        if (expected == 0) Assert.Empty(found);
        else Assert.Equal((decimal)expected, Assert.Single(found).Price);
    }

    [Fact]
    public void Fiyatin_tarihi_kaynaktaki_gundur()
    {
        var now = new DateTime(2026, 12, 22, 22, 30, 0, DateTimeKind.Utc);
        var rows = HepsiHalBoard.Parse(Board(Row("a101", "Domates Kg", "89.50", "kg", "2026-12-23"), Row("bim", "Domates Kg", "89.00", "kg", "2026-12-21")), now);
        Assert.Equal(now, rows["a101"].Single().SeenAt);
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0), rows["bim"].Single().SeenAt);
    }

    private sealed class Api(string body) : HttpMessageHandler
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Asked = new();
        private readonly Shop _shop = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.Host != "hal.test") return new HttpMessageInvoker(_shop, false).SendAsync(request, ct);
            Asked.Enqueue(request.RequestUri.PathAndQuery);
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    [Fact]
    public async Task Izinli_kaynak_acilinca_butun_zincirler_tek_istekle_gelir_kapaninca_silinir()
    {
        await using var app = new AppFactory();
        var today = DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd");
        var api = new Api(Board(new[] { "a101", "bim", "carrefour", "migros", "tarim_kredi", "sok" }.Select((c, i) => Row(c, "Domates 1 Kg", $"{60 + i}.50", "kg", today, "1", "\"kg\"")).ToArray()));
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> Web(bool open) => app.WithWebHostBuilder(b =>
        {
            b.UseSetting("Prices:Market:Enabled", "true");
            b.UseSetting("Prices:Market:SokUrl", "http://market.test/");
            b.UseSetting("Prices:Market:PauseSeconds", "0");
            b.UseSetting("Prices:Market:HepsiHalUrl", "http://hal.test/");
            if (open) b.UseSetting("Prices:Market:HepsiHal", "true");
            b.ConfigureTestServices(s => s.Configure<HttpClientFactoryOptions>("market", o => o.HttpMessageHandlerBuilderActions.Add(x => x.PrimaryHandler = api)));
        });

        await using (var web = Web(true))
        {
            var rows = await RowsAfter(web, f => !f.Status.Working && f.Status.Total == 12 && f.Status.Done == 12);
            Assert.Equal(new[] { "A101", "BİM", "CarrefourSA", "Migros", "Tarım Kredi", "ŞOK" }.Order(), rows.Where(r => r.Ingredient.Name == "Domates").Select(r => r.Market).Order());
            Assert.Equal("/api/v1/prices/retail-board", Assert.Single(api.Asked));
            var page = WebUtility.HtmlDecode(await web.CreateClient().GetStringAsync("/Home/Sources"));
            Assert.Contains("HepsiHal", page);
            Assert.Contains("marketfiyati.org.tr", page);
        }
        await using (var web = Web(false))
        {
            _ = web.CreateClient();
            using var scope = web.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            for (var i = 0; i < 100 && await db.MarketPrices.AnyAsync(p => p.Market != "ŞOK"); i++) await Task.Delay(100);
            Assert.All(await db.MarketPrices.Select(p => p.Market).ToListAsync(), m => Assert.Equal("ŞOK", m));
            Assert.Single(api.Asked);
        }
    }
}
