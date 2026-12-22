using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Services.Interfaces
{
    public interface IRecipeIngredientService
    {
        Task<List<RecipeIngredient>> GetByRecipeIdAsync(int recipeId);
        Task<RecipeIngredient> AddAsync(int recipeId, int ingredientId, double quantity, string unit);
        Task<bool> DeleteAsync(int id);
    }
}
