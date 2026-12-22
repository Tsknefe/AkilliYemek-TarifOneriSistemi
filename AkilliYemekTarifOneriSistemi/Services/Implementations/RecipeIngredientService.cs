using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class RecipeIngredientService : IRecipeIngredientService
    {
        private readonly ApplicationDbContext _context;
        private readonly INutritionService _nutritionService;

        public RecipeIngredientService(ApplicationDbContext context, INutritionService nutritionService)
        {
            _context = context;
            _nutritionService = nutritionService;
        }

        public Task<List<RecipeIngredient>> GetByRecipeIdAsync(int recipeId) =>
            _context.RecipeIngredients
                .AsNoTracking()
                .Include(ri => ri.Ingredient)
                .Where(ri => ri.RecipeId == recipeId)
                .ToListAsync();

        public async Task<RecipeIngredient> AddAsync(int recipeId, int ingredientId, double quantity, string unit)
        {
            var ingredient = await _context.Ingredients.FindAsync(ingredientId)
                ?? throw new InvalidOperationException("Malzeme bulunamadı");

            var entity = await _context.RecipeIngredients
                .FirstOrDefaultAsync(ri => ri.RecipeId == recipeId && ri.IngredientId == ingredientId);

            if (entity == null)
            {
                entity = new RecipeIngredient { RecipeId = recipeId, IngredientId = ingredientId };
                _context.RecipeIngredients.Add(entity);
            }

            entity.SetAmount(quantity, unit, ingredient);
            await _context.SaveChangesAsync();
            await _nutritionService.RecalculateAsync(recipeId);
            return entity;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.RecipeIngredients.FindAsync(id);
            if (entity == null) return false;

            var recipeId = entity.RecipeId;
            _context.RecipeIngredients.Remove(entity);
            await _context.SaveChangesAsync();
            await _nutritionService.RecalculateAsync(recipeId);
            return true;
        }
    }
}
