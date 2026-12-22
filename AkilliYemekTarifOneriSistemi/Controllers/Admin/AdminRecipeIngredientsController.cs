using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminRecipeIngredientsController : Controller
    {
        private readonly IRecipeService _recipes;
        private readonly IIngredientService _ingredients;
        private readonly IRecipeIngredientService _rows;

        public AdminRecipeIngredientsController(
            IRecipeService recipes, IIngredientService ingredients, IRecipeIngredientService rows)
        {
            _recipes = recipes;
            _ingredients = ingredients;
            _rows = rows;
        }

        public async Task<IActionResult> Index(int recipeId)
        {
            var recipe = await _recipes.GetByIdAsync(recipeId);
            if (recipe == null) return NotFound();
            ViewBag.Ingredients = await _ingredients.GetAllAsync();
            return View(recipe);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int recipeId, string? name, string? amount, string? unit)
        {
            var key = TurkishText.Fold(name);
            var match = (await _ingredients.GetAllAsync()).FirstOrDefault(i => TurkishText.Fold(i.Name) == key);

            if (match == null)
                TempData["ErrorMessage"] = $"\"{name}\" malzeme listesinde yok. Önce Malzemeler sayfasından ekle.";
            else if (!UnitConverter.TryParseQuantity(amount, out var quantity) || string.IsNullOrWhiteSpace(unit))
                TempData["ErrorMessage"] = "Miktar ve birim gir. Örnek: 1,5 su bardağı.";
            else
            {
                var row = await _rows.AddAsync(recipeId, match.Id, quantity, unit);
                if (row.CalculatedGrams <= 0)
                    TempData["ErrorMessage"] = $"{match.Name} eklendi ama \"{unit}\" birimi grama çevrilemedi. Besin değeri eksik kalır.";
            }
            return RedirectToAction(nameof(Index), new { recipeId });
        }

        [HttpPost]
        public async Task<IActionResult> Remove(int id, int recipeId)
        {
            await _rows.DeleteAsync(id);
            return RedirectToAction(nameof(Index), new { recipeId });
        }
    }
}
