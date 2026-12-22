using System.Text.Json;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class NutritionService : INutritionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IFoodDataClient _client;

        public NutritionService(ApplicationDbContext context, IFoodDataClient client)
        {
            _context = context;
            _client = client;
        }

        public async Task<NutritionFacts?> RecalculateAsync(int recipeId)
        {
            var recipe = await _context.Recipes
                .Include(r => r.NutritionFacts)
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(r => r.Id == recipeId);
            if (recipe == null) return null;

            foreach (var ingredient in recipe.RecipeIngredients.Select(ri => ri.Ingredient).Where(i => i.Kcal == null))
            {
                var data = await _client.LookupAsync(ingredient.EnglishName ?? ingredient.Name);
                if (data == null) continue;
                (ingredient.Kcal, ingredient.Protein, ingredient.Fat, ingredient.Carbs, ingredient.Fiber, ingredient.Sugar) =
                    (data.Kcal, data.Protein, data.Fat, data.Carbs, data.Fiber, data.Sugar);
            }

            var facts = recipe.NutritionFacts ??= new NutritionFacts { RecipeId = recipeId };
            Fill(facts, recipe.RecipeIngredients);
            await _context.SaveChangesAsync();
            return facts;
        }

        public static void Fill(NutritionFacts facts, ICollection<RecipeIngredient> items)
        {
            facts.Calories = facts.Protein = facts.Fat = facts.Carbs = facts.Fiber = facts.Sugar = facts.Sodium = 0;
            double known = 0, total = 0;

            foreach (var ri in items)
            {
                var weight = ri.CalculatedGrams > 0 ? ri.CalculatedGrams : 100;
                total += weight;
                var i = ri.Ingredient;
                if (ri.CalculatedGrams <= 0 || i.Kcal == null) continue;

                known += weight;
                var f = ri.CalculatedGrams / 100.0;
                facts.Calories += i.Kcal.Value * f;
                facts.Protein += (i.Protein ?? 0) * f;
                facts.Fat += (i.Fat ?? 0) * f;
                facts.Carbs += (i.Carbs ?? 0) * f;
                facts.Fiber += (i.Fiber ?? 0) * f;
                facts.Sugar += (i.Sugar ?? 0) * f;
            }
            facts.Coverage = total > 0 ? known / total : 0;
        }
    }

    public class OpenFoodFactsClient : IFoodDataClient
    {
        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;
        private readonly ILogger<OpenFoodFactsClient> _logger;

        public OpenFoodFactsClient(HttpClient http, IMemoryCache cache, ILogger<OpenFoodFactsClient> logger)
        {
            _http = http;
            _cache = cache;
            _logger = logger;
        }

        public async Task<FoodData?> LookupAsync(string term, CancellationToken ct = default)
        {
            var key = "off:" + term.Trim().ToLowerInvariant();
            if (_cache.TryGetValue(key, out FoodData? cached)) return cached;

            FoodData? result = null;
            try
            {
                var url = $"cgi/search.pl?search_terms={Uri.EscapeDataString(term)}&search_simple=1&action=process&json=1&page_size=20&fields=nutriments";
                using var doc = JsonDocument.Parse(await _http.GetStringAsync(url, ct));
                var rows = doc.RootElement.GetProperty("products").EnumerateArray()
                    .Where(p => p.TryGetProperty("nutriments", out _))
                    .Select(p => p.GetProperty("nutriments"))
                    .Where(n => Number(n, "energy-kcal_100g") > 0)
                    .ToList();

                if (rows.Count > 0)
                {
                    double Median(string name)
                    {
                        var v = rows.Select(r => Number(r, name)).Where(x => x >= 0).OrderBy(x => x).ToList();
                        return v.Count == 0 ? 0 : v[v.Count / 2];
                    }
                    result = new FoodData(Median("energy-kcal_100g"), Median("proteins_100g"), Median("fat_100g"),
                        Median("carbohydrates_100g"), Median("fiber_100g"), Median("sugars_100g"));
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
            {
                _logger.LogWarning("OpenFoodFacts sorgusu başarısız: {Message}", ex.Message);
                return null;
            }

            _cache.Set(key, result, TimeSpan.FromHours(12));
            return result;
        }

        private static double Number(JsonElement e, string name)
        {
            if (!e.TryGetProperty(name, out var v)) return -1;
            if (v.ValueKind == JsonValueKind.Number) return v.GetDouble();
            return double.TryParse(v.ToString(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : -1;
        }
    }
}
