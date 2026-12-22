using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class FoodRulesTests
{
    private static Ingredient Ing(string name, int id = 0)
    {
        var i = new Ingredient { Id = id, Name = name };
        i.ApplyCatalog();
        return i;
    }

    private static Recipe Dish(string title, params string[] ingredients) => new()
    {
        Title = title,
        Servings = 1,
        RecipeIngredients = ingredients.Select((n, i) => new RecipeIngredient { IngredientId = i + 1, Ingredient = Ing(n, i + 1) }).ToList()
    };

    private static bool Allowed(string diet, Recipe r) => DietRules.Check(r, FoodRestrictions.None with { Diet = diet }).IsAllowed;

    [Theory]
    [InlineData("vegan", "Mercimek", true)]
    [InlineData("vegan", "Balkabağı", true)]
    [InlineData("vegan", "Tereyağı", false)]
    [InlineData("vegan", "Ayran", false)]
    [InlineData("vegan", "Bal", false)]
    [InlineData("vegan", "Karides", false)]
    [InlineData("vegan", "Badem sütü", true)]
    [InlineData("vegan", "Hindistan cevizi sütü", true)]
    [InlineData("vejetaryen", "Ton balığı", false)]
    [InlineData("vejetaryen", "Karides", false)]
    [InlineData("vejetaryen", "Tavuk suyu", false)]
    [InlineData("vejetaryen", "Jelatin", false)]
    [InlineData("vejetaryen", "Rendelenmiş kaşar peyniri", true)]
    [InlineData("pesketaryen", "Somon", true)]
    [InlineData("pesketaryen", "Dana kıyma", false)]
    [InlineData("glutensiz", "Kavun", true)]
    [InlineData("glutensiz", "Yufka", false)]
    [InlineData("glutensiz", "Mısır unu", true)]
    [InlineData("glutensiz", "Tam buğday unu", false)]
    [InlineData("glutensiz", "Soya sosu", false)]
    [InlineData("glutensiz", "Glutensiz un", true)]
    public void Diyet_kurali_malzemeye_gore_calisir(string diet, string ingredient, bool expected) =>
        Assert.Equal(expected, Allowed(diet, Dish("Yemek", ingredient)));

    [Fact]
    public void Aciklamadaki_kelimeler_diyeti_etkilemez()
    {
        var r = Dish("Mercimek çorbası", "Kırmızı mercimek", "Soğan", "Zeytinyağı");
        r.Description = "Lezzetli, etli tadında bir çorba. Yoğun ve unutulmaz.";
        Assert.True(Allowed("vegan", r));
        Assert.True(Allowed("glutensiz", r));
    }

    [Theory]
    [InlineData("Peynir")]
    [InlineData("Tereyağı")]
    [InlineData("Yoğurdu süzülmüş ayran")]
    public void Sut_alerjisi_sut_urunlerini_engeller(string ingredient)
    {
        var restrictions = FoodRestrictions.None with { Allergens = Ing("Süt").Allergens };
        Assert.False(DietRules.Check(Dish("Yemek", ingredient), restrictions).IsAllowed);
    }

    [Fact]
    public void Gruba_girmeyen_alerji_turevleri_de_engeller()
    {
        var restrictions = FoodRestrictions.None with { BlockedIngredientIds = new HashSet<int> { 99 }, BlockedNames = new HashSet<string> { "Domates" } };
        Assert.False(DietRules.Check(Dish("Yemek", "Doğranmış domates"), restrictions).IsAllowed);
        Assert.True(DietRules.Check(Dish("Yemek", "Kabak"), restrictions).IsAllowed);
    }

    [Theory]
    [InlineData("vegan")]
    [InlineData("glutensiz")]
    public void Bilinmeyen_malzeme_guvenli_sayilmaz(string diet) =>
        Assert.False(Allowed(diet, Dish("Yemek", "Hazır köfte harcı")));

    [Fact]
    public void Malzemesiz_tarif_kisitli_kullaniciya_onerilmez()
    {
        Assert.False(Allowed("vegan", Dish("Boş")));
        Assert.True(Allowed("normal", Dish("Boş")));
    }

    [Theory]
    [InlineData("Ketojenik", "keto")]
    [InlineData("Vejeteryan", "vejetaryen")]
    [InlineData("GlutenFree", "glutensiz")]
    [InlineData(null, "normal")]
    public void Diyet_adlari_normallesir(string? input, string expected) => Assert.Equal(expected, DietRules.Normalize(input));

    [Fact]
    public void Katalogdaki_her_ad_kendisiyle_eslesir()
    {
        var wrong = IngredientCatalog.Items.Where(i => IngredientCatalog.Classify(i.Name).Head?.Name != i.Name || !IngredientCatalog.Classify(i.Name).IsCertain)
            .Select(i => i.Name).ToList();
        Assert.Empty(wrong);
    }

    [Theory]
    [InlineData(1, "su bardağı", "Un", 110)]
    [InlineData(2, "yemek kaşığı", "Zeytinyağı", 27.3)]
    [InlineData(2, "diş", "Sarımsak", 8)]
    [InlineData(2, "dilim", "Ekmek", 50)]
    [InlineData(3, "adet", "Yumurta", 174)]
    [InlineData(1.5, "kg", "Patates", 1500)]
    public void Birimler_grama_cevrilir(double q, string unit, string name, double grams) =>
        Assert.Equal(grams, UnitConverter.ToGrams(q, unit, Ing(name).CatalogHead())!.Value, 1);

    [Fact]
    public void Bilinmeyen_birim_sifir_degil_bos_doner() => Assert.Null(UnitConverter.ToGrams(1, "koli", Ing("Un").CatalogHead()));

    [Theory]
    [InlineData("1,5", 1.5)]
    [InlineData("1.5", 1.5)]
    [InlineData("1/2", 0.5)]
    public void Miktar_virgul_nokta_ve_kesir_kabul_eder(string text, double expected)
    {
        Assert.True(UnitConverter.TryParseQuantity(text, out var q));
        Assert.Equal(expected, q);
    }
}
