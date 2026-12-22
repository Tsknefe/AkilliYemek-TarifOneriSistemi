using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class RecipeService : IRecipeService
    {
        private readonly ApplicationDbContext _context;

        public RecipeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<List<Recipe>> GetAllAsync(string? search = null) => GetAllWithCategoryAsync(search);

        public async Task<List<Recipe>> GetAllWithCategoryAsync(string? search = null)
        {
            var recipes = await _context.Recipes
                .AsNoTracking()
                .AsSplitQuery()
                .Include(r => r.Category)
                .Include(r => r.NutritionFacts)
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .OrderByDescending(r => r.Id)
                .ToListAsync();

            return Search(recipes, search);
        }

        public static List<Recipe> Search(List<Recipe> recipes, string? search)
        {
            var words = TurkishText.Tokens(search);
            if (words.Count == 0) return recipes;

            return recipes.Where(r =>
            {
                var haystack = TurkishText.Fold(string.Join(' ',
                    new[] { r.Title, r.Name, r.Description, r.Category?.Name }
                        .Concat(r.RecipeIngredients.Select(i => i.Ingredient?.Name))));
                return words.All(haystack.Contains);
            }).ToList();
        }

        public async Task<Recipe?> GetByIdAsync(int id)
        {
            return await _context.Recipes
                .Include(r => r.Category)
                .Include(r => r.NutritionFacts)
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<Recipe> CreateAsync(Recipe recipe)
        {
            if (recipe.CategoryId.HasValue)
            {
                recipe.Category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == recipe.CategoryId.Value);
            }
            recipe.DietType = DietRules.Normalize(recipe.DietType);

            recipe.MealTags = PrepareMealTags(recipe.MealTags, recipe);

            recipe.Name = recipe.Title;
            _context.Recipes.Add(recipe);
            await _context.SaveChangesAsync();
            return recipe;
        }

        public async Task<Recipe?> UpdateAsync(Recipe recipe)
        {
            var existing = await _context.Recipes
                .Include(r => r.Category)
                .FirstOrDefaultAsync(r => r.Id == recipe.Id);

            if (existing == null)
                return null;

            existing.Name = recipe.Title;
            existing.Description = recipe.Description;
            existing.CookingTime = recipe.CookingTime;
            existing.Servings = recipe.Servings;
            existing.Instructions = recipe.Instructions;
            existing.ImagePath = recipe.ImagePath;
            existing.Title = recipe.Title;
            existing.ShortDescription = recipe.ShortDescription;
            existing.ImageUrl = recipe.ImageUrl;
            existing.PreparationTimeMinutes = recipe.PreparationTimeMinutes;
            existing.Difficulty = recipe.Difficulty;
            existing.CategoryId = recipe.CategoryId;

            if (recipe.CategoryId.HasValue)
            {
                existing.Category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == recipe.CategoryId.Value);
            }
            else
            {
                existing.Category = null;
            }

            existing.MealTags = PrepareMealTags(recipe.MealTags, existing);

            await _context.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var recipe = await _context.Recipes.FindAsync(id);
            if (recipe == null)
                return false;

            _context.Recipes.Remove(recipe);
            await _context.SaveChangesAsync();
            return true;
        }

        private static string PrepareMealTags(string? incomingMealTags, Recipe recipeForCategory)
        {
            if (!string.IsNullOrWhiteSpace(incomingMealTags))
                return NormalizeMealTags(incomingMealTags);

            return AutoAssignMealTagsByCategory(recipeForCategory);
        }

        private static string AutoAssignMealTagsByCategory(Recipe recipe)
        {
            if (recipe.Category == null || string.IsNullOrWhiteSpace(recipe.Category.Name))
                return "";

            var category = recipe.Category.Name.Trim().ToLower();

            return category switch
            {
                "kahvaltı" => "breakfast",

                "çorba" => "lunch",
                "salata" => "lunch",

                "ana yemek" => "dinner",
                "makarna" => "dinner",

                "vejetaryen" => "lunch,dinner",

                "tatlı" => "snack",
                "atıştırmalık" => "snack",

                _ => ""
            };
        }

        private static string NormalizeMealTags(string tags)
        {
            var allowed = new HashSet<string> { "breakfast", "lunch", "dinner", "snack" };

            var cleaned = tags
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.Trim().ToLower())
                .Where(x => allowed.Contains(x))
                .Distinct();

            return string.Join(",", cleaned);
        }
    }
}
