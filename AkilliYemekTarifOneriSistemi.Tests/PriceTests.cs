using System.Globalization;
using AkilliYemekTarifOneriSistemi.Data.Seed;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class PriceTests
{
    private sealed class SlowHal(TimeSpan delay) : HttpMessageHandler
    {
        public int Calls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            await Task.Delay(delay, ct);
            return new HttpResponseMessage { Content = new StringContent("""{"BultenTarihi":"2026-12-22T00:00:00","HalFiyatListesi":[{"OrtalamaUcret":30,"MalAdi":"PORTAKAL ","Birim":"KG"}]}""") };
        }
    }

    [Fact]
    public async Task Hal_servisi_yavassa_sayfa_beklemez_fiyat_sonra_gelir()
    {
        var handler = new SlowHal(TimeSpan.FromSeconds(5));
        var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());
        HalPriceClient Client() => new(new HttpClient(handler) { BaseAddress = new Uri("http://hal.test/") }, cache,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<HalPriceClient>.Instance);

        Assert.Empty((await Client().GetAsync()).PerKg);
        Assert.Equal(30, (await Client().GetAsync()).PerKg["Portakal"]);
        Assert.Equal(30, (await Client().GetAsync()).PerKg["Portakal"]);
        Assert.Equal(1, handler.Calls);
    }

    private static Offer Kilo(int id, string market, decimal price) => new(id, market, price, 1000, true, DateTime.UtcNow);
    private static Offer Pack(int id, string market, decimal price, double grams) => new(id, market, price, grams, false, DateTime.UtcNow);

    [Fact]
    public void Tartili_urun_gerektigi_kadar_paketli_urun_tam_paket_hesaplanir()
    {
        Assert.Equal((25m, 0), Kilo(1, "ŞOK", 50).CostOf(500));
        Assert.Equal((80m, 2), Pack(1, "ŞOK", 40, 500).CostOf(600));
        Assert.Equal((40m, 1), Pack(1, "ŞOK", 40, 500).CostOf(510));
    }

    [Fact]
    public void Tek_market_once_kapsama_sonra_tutara_gore_secilir()
    {
        var needs = new[] { new Need(1, 1000), new Need(2, 1000) };
        var offers = new[] { Kilo(1, "BİM", 10), Kilo(1, "ŞOK", 20), Kilo(2, "ŞOK", 30), Kilo(1, "A101", 25), Kilo(2, "A101", 24) };
        var one = Baskets.Best(needs, offers, 1)!;
        Assert.Equal(new[] { "A101" }, one.Markets);
        Assert.Equal(49, one.Total);

        var two = Baskets.Best(needs, offers, 2)!;
        Assert.Equal(new[] { "A101", "BİM" }, two.Markets);
        Assert.Equal(34, two.Total);
        Assert.Null(Baskets.Best(needs, Array.Empty<Offer>(), 2));
    }

    [Fact]
    public void Hal_bulteni_kilograma_cevrilir()
    {
        var b = HalPriceClient.Parse("""
        {"BultenTarihi":"2026-12-22T00:00:00","HalFiyatListesi":[
          {"OrtalamaUcret":65,"MalAdi":"DOMATES SALKIM","Birim":"KG"},{"OrtalamaUcret":75,"MalAdi":"DOMATES SERA","Birim":"KG"},
          {"OrtalamaUcret":65,"MalAdi":"MARUL","Birim":"ADET"},{"OrtalamaUcret":20,"MalAdi":"LİMON DİĞER ","Birim":"KG"},
          {"OrtalamaUcret":8,"MalAdi":"Y.MAYDONOZ","Birim":"BAĞ"},{"OrtalamaUcret":62.5,"MalAdi":"BİBER SİVRİ","Birim":"KG"}]}
        """);
        Assert.Equal(new DateTime(2026, 12, 22), b.Date);
        Assert.Equal(70, b.PerKg["Domates"]);
        Assert.Equal(20, b.PerKg["Limon"]);
        Assert.Equal(62.5, b.PerKg["Biber"]);
        Assert.Equal(217, b.PerKg["Marul"], 0);
        Assert.Equal(133, b.PerKg["Maydanoz"], 0);
        Assert.False(b.PerKg.ContainsKey("Dolmalık biber"));
        Assert.Empty(HalPriceClient.Parse("[]").PerKg);
    }

    [Fact]
    public void Porsiyon_tutari_fiyatlarin_cogu_bilinmiyorsa_hesaplanmaz()
    {
        var r = new Recipe { Servings = 2 };
        foreach (var (id, name, g) in new[] { (1, "Domates", 600.0), (2, "Yumurta", 400.0) })
        {
            var i = new Ingredient { Id = id, Name = name };
            i.ApplyCatalog();
            r.RecipeIngredients.Add(new RecipeIngredient { IngredientId = id, Ingredient = i, CalculatedGrams = g });
        }
        Assert.Null(WeeklyPlanService.ServingCost(r, new Dictionary<int, double> { [2] = 100 }));
        Assert.Equal(25, WeeklyPlanService.ServingCost(r, new Dictionary<int, double> { [1] = 50 })!.Value, 3);
    }
}

public class NutritionTests
{
    /// USDA SR28'den alınan 100 gramlık değerler; katalog bunlardan en çok %15 sapabilir.
    [Fact]
    public void Katalog_usda_degerleriyle_uyumlu()
    {
        var wrong = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "usda-sr28.csv")).Skip(1))
        {
            var c = line.Split(';');
            double N(int i) => double.Parse(c[i], CultureInfo.InvariantCulture);
            var item = IngredientCatalog.Items.Single(i => i.Name == c[0]);
            void Check(string what, double ours, double usda, double floor)
            {
                if (Math.Abs(ours - usda) > Math.Max(floor, usda * 0.15)) wrong.Add($"{c[0]} {what}: {ours} / {usda}");
            }
            Check("kcal", item.Kcal, N(2), 6);
            Check("protein", item.Protein, N(3), 1.5);
            Check("yağ", item.Fat, N(4), 1.5);
            Check("karbonhidrat", item.Carbs, N(5), 3);
        }
        Assert.Empty(wrong);
    }

    [Fact]
    public void Kalori_makrolarla_tutarli()
    {
        // Baharat ve kakaoda lif yüksek, sirke ve vanilyada enerji asit veya alkolden gelir.
        var odd = IngredientCatalog.Items.Where(i => i.Aisle != "Baharat" && i.Kcal > 60 && i.Name is not ("Kakao" or "Maya"))
            .Where(i => Math.Abs(4 * i.Protein + 9 * i.Fat + 4 * (i.Carbs - i.Fiber) + 2 * i.Fiber - i.Kcal) > i.Kcal * 0.15)
            .Select(i => i.Name).ToList();
        Assert.Empty(odd);
    }

    [Theory]
    [InlineData("Tavuk but", 1000, "g", 0.73)]
    [InlineData("Muz", 1, "adet", 0.64)]
    [InlineData("Somon", 400, "g", 1)]
    [InlineData("Soğan", 1, "su bardağı", 1)]
    public void Yenmeyen_kisim_agirliktan_dusulur(string name, double q, string unit, double share)
    {
        var i = new Ingredient { Name = name };
        i.ApplyCatalog();
        var ri = new RecipeIngredient { Ingredient = i };
        ri.SetAmount(q, unit, i);
        Assert.True(ri.CalculatedGrams > 0);
        Assert.Equal(ri.CalculatedGrams * share, ri.EdibleGrams, 3);
    }

    [Fact]
    public void Fotograf_kunyeleri_eksiksiz()
    {
        Assert.Equal(65, RecipePhotos.All.Count);
        Assert.Equal(65, RecipePhotos.All.Select(p => p.Path).Distinct().Count());
        Assert.Equal(DemoRecipes.All.Select(r => r.Title).Order(), RecipePhotos.All.Select(p => p.Recipe).Order());
        Assert.All(RecipePhotos.All, p => Assert.True(p.Author.Length > 1 && p.License.StartsWith("CC") && p.LicenseUrl.StartsWith("https://creativecommons.org/")));
        var menemen = RecipePhotos.All.First(p => p.Recipe == "Menemen");
        Assert.Equal("wikipedia/commons/thumb/d/dd/Menemen_in_a_sahan.jpg/960px-Menemen_in_a_sahan.jpg", menemen.DownloadPath);
        Assert.Equal("/images/tarif/menemen.jpg", menemen.Path);
    }
}
