using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    public class RecommendationsController : Controller
    {
        private readonly IRecommendationService _recommendations;
        private readonly IIngredientService _ingredients;
        private readonly IKitchenAssistant _assistant;

        public RecommendationsController(
            IRecommendationService recommendations, IIngredientService ingredients, IKitchenAssistant assistant)
        {
            _recommendations = recommendations;
            _ingredients = ingredients;
            _assistant = assistant;
        }

        private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] int[] i, [FromQuery] int[] x, int? minutes, string? meal, string? diet, double? kcal)
        {
            var vm = new RecommendationPageViewModel
            {
                Ingredients = await _ingredients.GetAllAsync(),
                Selected = i.ToHashSet(),
                Excluded = x.ToHashSet(),
                Minutes = minutes is > 0 and <= 600 ? minutes : null,
                Meal = meal,
                Diet = diet,
                Kcal = kcal is >= 50 and <= 3000 ? kcal : null,
                AiEnabled = _assistant.AiEnabled,
                HasQuery = Request.Query.Count > 0
            };
            if (vm.HasQuery || UserId != null)
                vm.Result = await _recommendations.RecommendAsync(UserId, new RecommendationQuery
                {
                    IngredientIds = i.ToList(),
                    ExcludeIds = x.ToList(),
                    MaxMinutes = vm.Minutes,
                    ServingCalories = vm.Kcal,
                    Meal = meal,
                    Diet = diet
                });
            return View(vm);
        }

        [HttpPost]
        [EnableRateLimiting("ai")]
        public async Task<IActionResult> Ask(string text, CancellationToken ct)
        {
            var r = await _assistant.UnderstandAsync(text, ct);
            if (r.Unknown.Count > 0) TempData["InfoMessage"] = "Listede bulunamadı: " + string.Join(", ", r.Unknown);
            else if (r.Ingredients.Count == 0 && r.MaxMinutes == null && r.Meal == null && r.Diet == null && r.CaloriesPerServing == null && r.Excluded.Count == 0)
                TempData["InfoMessage"] = "Cümleden bir malzeme veya ölçüt çıkaramadım. Örnek: \"Evde domates, yumurta ve biber var, 20 dakikam var.\"";

            return RedirectToAction(nameof(Index), new
            {
                i = r.Ingredients.Select(a => a.Id).ToArray(),
                x = r.Excluded.Select(a => a.Id).ToArray(),
                minutes = r.MaxMinutes,
                meal = r.Meal is { } m ? Domain.Meals.Tag(m) : null,
                diet = r.Diet,
                kcal = r.CaloriesPerServing
            });
        }

        [HttpGet]
        [EnableRateLimiting("ai")]
        public async Task<IActionResult> Substitutes(int recipeId, int ingredientId, CancellationToken ct) =>
            await _assistant.SubstitutesAsync(UserId, recipeId, ingredientId, ct) is { } r ? PartialView("_Substitutes", r) : NotFound();
    }
}
