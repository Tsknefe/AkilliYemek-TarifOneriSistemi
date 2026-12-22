using System.ComponentModel.DataAnnotations;

namespace AkilliYemekTarifOneriSistemi.Models
{
    public class Recipe
    {
        public int Id { get; set; }

        [StringLength(100, ErrorMessage = "Tarif adı en fazla 100 karakter olabilir")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "Tarif başlığı zorunludur")]
        [StringLength(100, ErrorMessage = "Tarif başlığı en fazla 100 karakter olabilir")]
        public string Title { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir")]
        public string? Description { get; set; }

        public string? ShortDescription { get; set; }

        [Range(1, 300, ErrorMessage = "Pişirme süresi 1-300 dakika arasında olmalıdır")]
        public int CookingTime { get; set; }

        public int? PreparationTimeMinutes { get; set; }

        [Range(1, 20, ErrorMessage = "Porsiyon sayısı 1-20 arasında olmalıdır")]
        public int? Servings { get; set; }

        public string? DietType { get; set; }

        [StringLength(4000, ErrorMessage = "Hazırlanışı en fazla 4000 karakter olabilir")]
        public string? Instructions { get; set; }

        public string? ImagePath { get; set; }
        public string? ImageUrl { get; set; }
        public string? Difficulty { get; set; }
        public string? MealTags { get; set; }

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }
        public NutritionFacts? NutritionFacts { get; set; }

        public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
        public ICollection<RecipeTag> RecipeTags { get; set; } = new List<RecipeTag>();
        public ICollection<FavoriteRecipe> FavoriteRecipes { get; set; } = new List<FavoriteRecipe>();
        public ICollection<RecipeRating> Ratings { get; set; } = new List<RecipeRating>();

        public int TotalMinutes => CookingTime + (PreparationTimeMinutes ?? 0);

        public ServingNutrition? PerServing()
        {
            if (NutritionFacts is not { Calories: > 0 } n) return null;
            double s = Math.Max(1, Servings ?? 1);
            return new ServingNutrition(n.Calories / s, n.Protein / s, n.Fat / s, n.Carbs / s, n.Fiber / s, n.Sugar / s,
                n.Coverage >= Models.NutritionFacts.ReliableCoverage);
        }

        public bool HasMealTag(string tag) => (MealTags ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(tag, StringComparer.OrdinalIgnoreCase);

        public const string TipPrefix = "İpucu: ";

        private string[] Lines() => (Instructions ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        public IEnumerable<string> Steps() => Lines().Where(l => !l.StartsWith(TipPrefix, StringComparison.Ordinal));

        public IEnumerable<string> Tips() => Lines().Where(l => l.StartsWith(TipPrefix, StringComparison.Ordinal)).Select(l => l[TipPrefix.Length..]);

        /// "Soğanı kavur: Orta ateşte..." satırını başlık ve açıklamaya ayırır.
        public static (string? Title, string Text) SplitStep(string step)
        {
            var colon = step.IndexOf(": ", StringComparison.Ordinal);
            return colon is >= 3 and <= 45 && step.AsSpan(0, colon).IndexOfAny(".!?,") < 0 ? (step[..colon], step[(colon + 2)..]) : (null, step);
        }
    }
}
