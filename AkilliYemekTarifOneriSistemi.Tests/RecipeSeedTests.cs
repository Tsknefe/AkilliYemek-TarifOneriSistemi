using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Data.Seed;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class RecipeSeedTests
{
    public static IEnumerable<object[]> Titles => DemoRecipes.All.Select(r => new object[] { r.Title });

    private static async Task<ApplicationDbContext> Seeded()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        await DemoRecipes.ApplyAsync(db);
        return db;
    }

    private static Task<List<Recipe>> Load(ApplicationDbContext db) => db.Recipes.Include(r => r.NutritionFacts)
        .Include(r => r.RecipeIngredients).ThenInclude(i => i.Ingredient).ToListAsync();

    [Fact]
    public void Altmis_bes_tarif_var_ve_adlari_farkli()
    {
        Assert.Equal(65, DemoRecipes.All.Count);
        Assert.Equal(65, DemoRecipes.All.Select(r => r.Title).Distinct().Count());
    }

    [Theory, MemberData(nameof(Titles))]
    public void Hazirlanis_ayrintili_ve_basliklidir(string title)
    {
        var seed = DemoRecipes.All.Single(r => r.Title == title);
        var recipe = new Recipe { Instructions = seed.Instructions };
        var steps = recipe.Steps().ToList();
        Assert.InRange(steps.Count, 5, 12);
        Assert.All(steps, s => Assert.NotNull(Recipe.SplitStep(s).Title));
        Assert.True(steps.Sum(s => s.Split(' ').Length) >= 70, "Hazırlanış çok kısa");
        Assert.NotEmpty(recipe.Tips());
        Assert.True(seed.Instructions.Length <= 4000);
        Assert.All(seed.Ingredients, i => Assert.True(i.Amount > 0, i.Name));
    }

    /// Listede olup adımlarda hiç geçmeyen malzeme, okuyanı ortada bırakır.
    [Theory, MemberData(nameof(Titles))]
    public void Listedeki_her_malzeme_adimlarda_gecer(string title)
    {
        var seed = DemoRecipes.All.Single(r => r.Title == title);
        var words = TurkishText.Tokens(seed.Instructions.Replace(':', ' '));
        bool Said(string name) => TurkishText.Tokens(name).Any(t => words.Any(w => w.StartsWith(t[..Math.Min(4, t.Length)], StringComparison.Ordinal)));
        var missing = seed.Ingredients.Where(i => !Said(i.Name)).Select(i => i.Name).ToList();
        Assert.True(missing.Count == 0, string.Join(", ", missing));
    }

    [Fact]
    public async Task Malzemeler_taninir_ve_kaloriler_makuldur()
    {
        using var db = await Seeded();
        var problems = new List<string>();
        foreach (var r in await Load(db))
        {
            problems.AddRange(r.RecipeIngredients.Where(i => !i.Ingredient.IsClassified || i.CalculatedGrams <= 0).Select(i => $"{r.Title}: {i.Ingredient.Name}"));
            var n = r.PerServing();
            if (n is not { IsReliable: true } || n.Calories is < 60 or > 950) problems.Add($"{r.Title}: {n?.Calories:0} kcal");
        }
        Assert.True(problems.Count == 0, string.Join("; ", problems));
    }

    [Fact]
    public async Task Eski_kurulumda_kisa_metinler_yenilenir_yoneticinin_degisikligi_korunur()
    {
        using var db = await Seeded();
        // v4 kurulumunu taklit et: yalnızca ilk 25 tarif, ikisi eski metinle, biri yöneticinin metniyle.
        var first = DemoRecipes.All.Take(25).Select(r => r.Title).ToHashSet();
        foreach (var r in await Load(db))
        {
            if (!first.Contains(r.Title)) db.Recipes.Remove(r);
            else if (r.Title == "Menemen")
            {
                r.Instructions = "Biberleri doğrayıp zeytinyağında yumuşat.\nRendelenmiş domatesi ekle, suyunu çekene kadar pişir.\nYumurtaları kır, karıştırıp kıvamına gelince ocaktan al.";
                r.RecipeIngredients.Remove(r.RecipeIngredients.First(i => i.Ingredient.Name == "Karabiber"));
            }
            else if (r.Title == "Tavuk sote") r.Instructions = "Annemin tarifi.";
        }
        await db.SaveChangesAsync();

        await DemoRecipes.ApplyAsync(db);
        var all = await Load(db);
        Assert.Equal(65, all.Count);
        var menemen = all.Single(r => r.Title == "Menemen");
        Assert.Equal(8, menemen.Steps().Count());
        Assert.Contains(menemen.RecipeIngredients, i => i.Ingredient.Name == "Karabiber");
        Assert.Equal("Annemin tarifi.", all.Single(r => r.Title == "Tavuk sote").Instructions);

        // Yönetici yeni tariflerden birini silerse sonraki açılışta geri gelmez.
        db.Recipes.Remove(all.Single(r => r.Title == "Falafel"));
        await db.SaveChangesAsync();
        await DemoRecipes.ApplyAsync(db);
        Assert.Equal(64, await db.Recipes.CountAsync());
    }

    [Fact]
    public void Fis_satirlari_malzemeyle_eslesir_bilinmeyen_ayrilir()
    {
        var items = new[] { "Domates", "Süt", "Kırmızı mercimek" }.Select((n, i) => { var x = new Ingredient { Id = i + 1, Name = n }; x.ApplyCatalog(); return x; }).ToList();
        var data = new ReceiptData
        {
            Market = "Uydurma market",
            Items = new()
            {
                new() { Text = "DOMATES", Ingredient = "domates", Price = 45.9, Amount = 1, Unit = "tarti" },
                new() { Text = "UHT SÜT 1L", Ingredient = "Süt", Price = 39.5, Amount = 0, Unit = "g" },
                new() { Text = "ÇAMAŞIR SUYU", Ingredient = "", Price = 60, Amount = 1, Unit = "l" },
                new() { Text = "SAKIZ", Ingredient = "sakız", Price = 15, Amount = 1, Unit = "adet" },
                new() { Text = "DOMATES", Ingredient = "Domates", Price = -3, Amount = 1, Unit = "tarti" }
            }
        };
        var result = ReceiptReader.Match(data, items);
        Assert.Null(result.Market);
        Assert.Equal(new ReceiptMatch(1, 45.9, 1, "tarti"), result.Items[0]);
        Assert.Equal(new ReceiptMatch(2, 39.5, 1, "l"), result.Items[1]);
        Assert.Equal(new[] { "SAKIZ" }, result.Unknown);
    }

    [Fact]
    public void Market_siralamasi_yalnizca_ortak_urunlere_bakar()
    {
        Offer O(int id, string market, decimal price) => new(id, market, price, 1000, true, DateTime.UtcNow);
        var ranks = PriceService.Rank(new[] { O(1, "BİM", 10), O(1, "Migros", 12), O(2, "BİM", 22), O(2, "Migros", 20), O(3, "Migros", 500), O(4, "ŞOK", 1) });
        Assert.Equal(new[] { "BİM", "Migros", "ŞOK" }, ranks.Select(r => r.Market));
        Assert.Equal(0.05, ranks[0].Extra!.Value, 3);
        Assert.Equal((3, 2, 1), (ranks[1].Items, ranks[1].Compared, ranks[1].Cheapest));
        Assert.Null(ranks[2].Extra);
    }
}
