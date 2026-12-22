using System.Security.Cryptography;
using System.Text;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Data.Seed
{
    public sealed record SeedRecipe(
        string Title, string Description, string Category, string Meals, int Cooking, int Preparation, int Servings, string Difficulty,
        List<(string Name, double Amount, string Unit)> Ingredients, string Instructions);

    /// Örnek tarifler Data/Seed/Tarifler klasöründeki metin dosyalarındadır:
    /// # başlık / açıklama / kategori | öğünler | pişirme | hazırlık | porsiyon | zorluk / malzemeler / her satırda bir adım / * ipucu
    public static class DemoRecipes
    {
        private static List<SeedRecipe>? _all;
        public static IReadOnlyList<SeedRecipe> All => _all ??= Read();

        // Önceki sürümlerin kısa hazırlanış metinleri. Yönetici metni değiştirdiyse özeti tutmaz ve tarif olduğu gibi kalır.
        private static readonly HashSet<string> ShortTexts = new()
        {
            "8b331b597a41", // Menemen
            "b9b7ca41aa0a", // Sucuklu yumurta
            "5284171842b8", // Peynirli omlet
            "d0e8139db275", // Muzlu yulaf kasesi
            "2be126c15aba", // Avokadolu nohutlu ekmek
            "1343d08a5940", // Lorlu maydanozlu omlet
            "2e9c84111903", // Mercimek çorbası
            "664d35025294", // Sebzeli bulgur pilavı
            "f9020a6492e2", // Zeytinyağlı enginar
            "3b45f73f3bbf", // Etli nohut yemeği
            "4b441915ab82", // Zeytinyağlı kuru fasulye
            "d429c6534ff6", // Tavuk sote
            "39a6d8bdf1bf", // Kıymalı makarna
            "ca56d11d9871", // Pesto soslu makarna
            "837922bd5cfc", // Fırında somon
            "1fe6c556b3ca", // Fırında tavuk but
            "dec8ef31377a", // Etli güveç
            "c0241ed4c585", // Tavuklu wok
            "97d7d9b4266c", // Fırında sebzeli graten
            "6eaf2cbab262", // Tavuk salatası
            "1c9a344e329c", // Kinoalı nohut salatası
            "50754d2c2d2f", // Mantarlı tofu sote
            "6d63a5b25175", // Fırın sütlaç
            "b718262d86e3", // İrmik helvası
            "b3c8f95e436e", // Elmalı cevizli yoğurt
        };

        private static readonly string[] FormerPhotos =
        {
            "/uploads/recipes/3c9fb7cf-f559-4c8e-acef-b0b6b1383276.png",
            "/uploads/recipes/16df7c4d-8617-47f5-947b-ac347a9bbf8b.jfif",
            "/uploads/recipes/83c760e9-0596-4459-bdd0-70641186c727.jfif",
            "/uploads/recipes/063b0917-4058-42dc-91f1-ad7a02ef312c.jfif",
            "/uploads/recipes/10a10816-1c19-4505-85c5-afb46999adc5.jfif",
            "/uploads/recipes/730d1a0d-3c5c-4b28-a684-3a3689916a47.jfif",
            "/uploads/recipes/9aa53800-986b-4721-8fba-0e31dbb5bcb0.jfif",
            "/uploads/recipes/e0b0ef9c-f07a-4d1c-bef6-9106901d8673.jfif",
            "/uploads/recipes/2f805304-8418-409e-b96d-cb7b2b68fada.jfif",
            "/uploads/recipes/afa621c1-7cc9-4f2d-92c4-97082b511e48.jfif",
            "/uploads/recipes/3993b52b-32b5-4758-8a37-ed586f013049.jfif",
            "/uploads/recipes/1ae9b7f5-c09f-40f9-9018-5d9c7404a42a.jfif",
            "/uploads/recipes/d6a6d321-4294-4235-91aa-4d2f7fab9f7d.jfif",
            "/uploads/recipes/7816ecd6-8c09-4971-8463-00777f277599.jfif",
            "/uploads/recipes/7d387ff2-1571-4e42-aa18-e4dad17fa0f9.jfif",
            "/uploads/recipes/486434fc-fac4-4ea8-8594-8beb4df98b0f.jfif",
            "/uploads/recipes/b72af7a4-6d1a-439e-9b21-69b3e99e9f73.jfif",
            "/uploads/recipes/d577e6e9-9369-44c7-942d-2d0ba3cb71ed.jfif",
            "/uploads/recipes/4bac11e3-14e7-4fbe-9a04-0d6641bd49cf.jfif"
        };

        public static Task UseDrawingsAsync(ApplicationDbContext db) =>
            db.Recipes.Where(r => r.ImageUrl != null && FormerPhotos.Contains(r.ImageUrl))
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.ImageUrl, (string?)null));

        private static List<SeedRecipe> Read()
        {
            var assembly = typeof(DemoRecipes).Assembly;
            var list = new List<SeedRecipe>();
            foreach (var file in assembly.GetManifestResourceNames().Where(n => n.Contains(".Tarifler.")).Order())
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(file)!, Encoding.UTF8);
                foreach (var block in ("\n" + reader.ReadToEnd().Replace("\r", "")).Split("\n# ", StringSplitOptions.RemoveEmptyEntries))
                {
                    var lines = block.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (lines.Length < 5) continue;
                    var c = lines[2].Split('|', StringSplitOptions.TrimEntries);
                    var ingredients = lines[3].Split(", ").Select(part =>
                    {
                        var (name, amount) = (part[..part.IndexOf(':')], part[(part.IndexOf(':') + 1)..].Trim().Split(' ', 2));
                        UnitConverter.TryParseQuantity(amount[0], out var q);
                        return (name, q, amount[1]);
                    }).ToList();
                    list.Add(new SeedRecipe(lines[0], lines[1], c[0], c[1], int.Parse(c[2]), int.Parse(c[3]), int.Parse(c[4]), c[5], ingredients,
                        string.Join('\n', lines.Skip(4).Select(l => l.StartsWith("* ") ? Recipe.TipPrefix + l[2..] : l))));
                }
            }
            return list;
        }

        /// Boş veritabanına hepsini ekler. Daha önce kurulmuş olana yalnızca bir kez yeni tarifleri ekler ve kısa hazırlanışları yeniler.
        public static async Task ApplyAsync(ApplicationDbContext db)
        {
            var existing = await db.Recipes.Include(r => r.NutritionFacts).Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient).ToListAsync();
            var ingredients = (await db.Ingredients.ToListAsync())
                .GroupBy(i => TurkishText.Fold(i.Name)).ToDictionary(g => g.Key, g => g.First());

            foreach (var recipe in existing)
            {
                var text = (recipe.Instructions ?? "").Replace("\r", "");
                if (!ShortTexts.Contains(Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(text)))[..12])) continue;
                if (All.FirstOrDefault(s => s.Title == recipe.Title) is not { } seed) continue;

                (recipe.Instructions, recipe.CookingTime, recipe.PreparationTimeMinutes) = (seed.Instructions, seed.Cooking, seed.Preparation);
                var have = recipe.RecipeIngredients.Select(ri => TurkishText.Fold(ri.Ingredient.Name)).ToHashSet();
                AddIngredients(recipe, seed.Ingredients.Where(i => !have.Contains(TurkishText.Fold(i.Name))), ingredients);
                Finish(recipe);
            }

            var titles = existing.Select(r => r.Title).ToHashSet();
            var isDemo = All.Take(ShortTexts.Count).Count(s => titles.Contains(s.Title)) >= 10;
            var hasNewer = All.Skip(ShortTexts.Count).Any(s => titles.Contains(s.Title));
            if (existing.Count == 0 || isDemo && !hasNewer)
            {
                var categories = (await db.Categories.ToListAsync()).GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.First());
                var pending = existing.Count == 0 ? All : All.Skip(ShortTexts.Count).ToList();
                foreach (var seed in pending)
                {
                    if (!categories.TryGetValue(seed.Category, out var category)) categories[seed.Category] = category = new Category { Name = seed.Category };
                    var recipe = new Recipe
                    {
                        Title = seed.Title, Name = seed.Title, Description = seed.Description, Category = category, MealTags = seed.Meals,
                        CookingTime = seed.Cooking, PreparationTimeMinutes = seed.Preparation, Servings = seed.Servings,
                        Difficulty = seed.Difficulty, Instructions = seed.Instructions
                    };
                    AddIngredients(recipe, seed.Ingredients, ingredients);
                    Finish(recipe);
                    db.Recipes.Add(recipe);
                }
            }
            await db.SaveChangesAsync();
        }

        private static void AddIngredients(
            Recipe recipe, IEnumerable<(string Name, double Amount, string Unit)> items, Dictionary<string, Ingredient> known)
        {
            foreach (var (name, amount, unit) in items)
            {
                var key = TurkishText.Fold(name);
                if (!known.TryGetValue(key, out var ingredient))
                {
                    known[key] = ingredient = new Ingredient { Name = name };
                    ingredient.ApplyCatalog();
                }
                var ri = new RecipeIngredient { Ingredient = ingredient };
                ri.SetAmount(amount, unit, ingredient);
                recipe.RecipeIngredients.Add(ri);
            }
        }

        private static void Finish(Recipe recipe)
        {
            recipe.NutritionFacts ??= new NutritionFacts();
            NutritionService.Fill(recipe.NutritionFacts, recipe.RecipeIngredients);
            recipe.DietType = DietRules.BestLabel(recipe);
        }
    }
}
