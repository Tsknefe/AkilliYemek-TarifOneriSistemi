using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class UserFoodService : IUserFoodService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHealthProfileService _health;

        public UserFoodService(ApplicationDbContext context, IHealthProfileService health)
        {
            _context = context;
            _health = health;
        }

        public Task<List<UserAllergy>> GetAllergiesAsync(string userId) =>
            _context.UserAllergies.AsNoTracking().Include(x => x.Ingredient).Where(x => x.UserId == userId).ToListAsync();

        public Task<List<UserDislike>> GetDislikesAsync(string userId) =>
            _context.UserDislikes.AsNoTracking().Include(x => x.Ingredient).Where(x => x.UserId == userId).ToListAsync();

        public async Task AddAllergyAsync(string userId, int ingredientId)
        {
            if (!await _context.Ingredients.AnyAsync(i => i.Id == ingredientId)) return;
            if (await _context.UserAllergies.AnyAsync(x => x.UserId == userId && x.IngredientId == ingredientId)) return;
            _context.UserAllergies.Add(new UserAllergy { UserId = userId, IngredientId = ingredientId });
            await _context.SaveChangesAsync();
        }

        public Task RemoveAllergyAsync(string userId, int ingredientId) =>
            _context.UserAllergies.Where(x => x.UserId == userId && x.IngredientId == ingredientId).ExecuteDeleteAsync();

        public async Task AddDislikeAsync(string userId, int ingredientId)
        {
            if (!await _context.Ingredients.AnyAsync(i => i.Id == ingredientId)) return;
            if (await _context.UserDislikes.AnyAsync(x => x.UserId == userId && x.IngredientId == ingredientId)) return;
            _context.UserDislikes.Add(new UserDislike { UserId = userId, IngredientId = ingredientId });
            await _context.SaveChangesAsync();
        }

        public Task RemoveDislikeAsync(string userId, int ingredientId) =>
            _context.UserDislikes.Where(x => x.UserId == userId && x.IngredientId == ingredientId).ExecuteDeleteAsync();

        public async Task SetAllergenGroupsAsync(string userId, Allergen groups)
        {
            var profile = await _health.GetOrCreateProfileAsync(userId);
            profile.AllergenGroups = groups;
            await _context.SaveChangesAsync();
        }

        public async Task<FoodRestrictions> GetRestrictionsAsync(string userId, string? dietOverride = null)
        {
            var profile = await _health.GetProfileAsync(userId);
            var allergies = await GetAllergiesAsync(userId);

            var groups = allergies.Aggregate(profile?.AllergenGroups ?? Allergen.None, (acc, a) => acc | a.Ingredient.Allergens);
            var names = allergies
                .Select(a => a.Ingredient.CatalogHead()?.Name)
                .OfType<string>()
                .ToHashSet();

            return new FoodRestrictions(
                DietRules.Normalize(string.IsNullOrWhiteSpace(dietOverride) ? profile?.DietType : dietOverride),
                groups,
                allergies.Select(a => a.IngredientId).ToHashSet(),
                names);
        }

        public async Task<UserTaste> GetTasteAsync(string userId)
        {
            var favorites = await _context.FavoriteRecipes.Where(f => f.UserId == userId).Select(f => f.RecipeId).ToListAsync();
            var ratings = await _context.RecipeRatings.Where(r => r.UserId == userId).ToDictionaryAsync(r => r.RecipeId, r => r.Score);
            var dislikes = await _context.UserDislikes.Where(d => d.UserId == userId).Select(d => d.IngredientId).ToListAsync();

            var skips = await _context.MealSkips.Where(s => s.UserId == userId).ToDictionaryAsync(s => s.RecipeId, s => s.Count);

            var ids = favorites.Union(ratings.Keys).ToList();
            var recipes = await _context.Recipes.AsNoTracking()
                .Include(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .Where(r => ids.Contains(r.Id))
                .ToListAsync();

            return new UserTaste
            {
                FavoriteRecipeIds = favorites.ToHashSet(),
                Ratings = ratings,
                Skips = skips,
                DislikedIngredientIds = dislikes.ToHashSet(),
                IngredientAffinity = UserTaste.BuildAffinity(recipes.Select(r =>
                    (r, (favorites.Contains(r.Id) ? 1.0 : 0) + (ratings.TryGetValue(r.Id, out var s) ? (s - 3) / 2.0 : 0))))
            };
        }

        public async Task<bool> SetFavoriteAsync(string userId, int recipeId, bool favorite)
        {
            if (!await _context.Recipes.AnyAsync(r => r.Id == recipeId)) return false;
            var existing = await _context.FavoriteRecipes.FirstOrDefaultAsync(f => f.UserId == userId && f.RecipeId == recipeId);

            if (favorite && existing == null)
                _context.FavoriteRecipes.Add(new FavoriteRecipe { UserId = userId, RecipeId = recipeId, CreatedAt = DateTime.UtcNow });
            else if (!favorite && existing != null)
                _context.FavoriteRecipes.Remove(existing);

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RateAsync(string userId, int recipeId, int score)
        {
            if (score is < 1 or > 5 || !await _context.Recipes.AnyAsync(r => r.Id == recipeId)) return false;
            var existing = await _context.RecipeRatings.FirstOrDefaultAsync(r => r.UserId == userId && r.RecipeId == recipeId);
            if (existing == null)
            {
                existing = new RecipeRating { UserId = userId, RecipeId = recipeId };
                _context.RecipeRatings.Add(existing);
            }
            existing.Score = score;
            existing.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
