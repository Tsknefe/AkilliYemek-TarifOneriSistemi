using Microsoft.EntityFrameworkCore;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class IngredientService : IIngredientService
    {
        private readonly ApplicationDbContext _context;

        public IngredientService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Ingredient>> GetAllAsync(string? search = null)
        {
            var all = await _context.Ingredients.AsNoTracking().OrderBy(i => i.Name).ToListAsync();
            var key = TurkishText.Fold(search);
            return key.Length == 0 ? all : all.Where(i => TurkishText.Fold(i.Name).Contains(key)).ToList();
        }

        public async Task<Ingredient?> GetByIdAsync(int id)
        {
            return await _context.Ingredients.FindAsync(id);
        }

        public async Task<Ingredient> CreateAsync(Ingredient ingredient)
        {
            ingredient.ApplyCatalog();
            _context.Ingredients.Add(ingredient);
            await _context.SaveChangesAsync();
            return ingredient;
        }

        public async Task DeleteAsync(int id)
        {
            var ingredient = await GetByIdAsync(id);
            if (ingredient is null) return;

            _context.Ingredients.Remove(ingredient);
            await _context.SaveChangesAsync();
        }
    }
}
