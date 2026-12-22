using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Authorize]
    public class UserAllergiesController : Controller
    {
        private readonly IUserFoodService _food;
        private readonly IHealthProfileService _health;
        private readonly IIngredientService _ingredients;

        public UserAllergiesController(IUserFoodService food, IHealthProfileService health, IIngredientService ingredients)
        {
            _food = food;
            _health = health;
            _ingredients = ingredients;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index() => View(new FoodPreferencesViewModel
        {
            Groups = (await _health.GetOrCreateProfileAsync(UserId)).AllergenGroups,
            Allergies = await _food.GetAllergiesAsync(UserId),
            Dislikes = await _food.GetDislikesAsync(UserId),
            Ingredients = await _ingredients.GetAllAsync()
        });

        [HttpPost]
        public async Task<IActionResult> Groups(Allergen[] groups)
        {
            await _food.SetAllergenGroupsAsync(UserId, groups.Where(FoodLabels.Allergens.ContainsKey).Aggregate(Allergen.None, (a, b) => a | b));
            TempData["SuccessMessage"] = "Alerjen grupların kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Add(string kind, string name)
        {
            var match = (await _ingredients.GetAllAsync()).FirstOrDefault(i => TurkishText.Fold(i.Name) == TurkishText.Fold(name));
            if (match == null)
            {
                TempData["ErrorMessage"] = "Bu malzeme listede yok. Önerilen adlardan birini seç.";
                return RedirectToAction(nameof(Index));
            }
            if (kind == "dislike") await _food.AddDislikeAsync(UserId, match.Id);
            else await _food.AddAllergyAsync(UserId, match.Id);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Remove(string kind, int ingredientId)
        {
            if (kind == "dislike") await _food.RemoveDislikeAsync(UserId, ingredientId);
            else await _food.RemoveAllergyAsync(UserId, ingredientId);
            return RedirectToAction(nameof(Index));
        }
    }
}
