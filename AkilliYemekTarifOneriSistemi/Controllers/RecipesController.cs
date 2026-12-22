using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    public class RecipesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRecipeService _recipes;
        private readonly IUserFoodService _food;

        public RecipesController(ApplicationDbContext context, IRecipeService recipes, IUserFoodService food)
        {
            _context = context;
            _recipes = recipes;
            _food = food;
        }

        private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index(string? q, string? meal, string? diet, int? minutes)
        {
            var tag = Meals.FromTag(meal) is { } m ? Meals.Tag(m) : null;
            var restriction = FoodRestrictions.None with { Diet = DietRules.Normalize(diet) };

            var recipes = (await _recipes.GetAllAsync(q))
                .Where(r => tag == null || r.HasMealTag(tag))
                .Where(r => minutes is not > 0 || r.TotalMinutes <= minutes)
                .Where(r => DietRules.Check(r, restriction).IsAllowed)
                .ToList();
            return View(new RecipeListViewModel { Recipes = recipes, Query = q, Meal = tag, Diet = diet, Minutes = minutes });
        }

        public async Task<IActionResult> Details(int id)
        {
            var recipe = await _recipes.GetByIdAsync(id);
            if (recipe == null) return NotFound();

            var ratings = await _context.RecipeRatings.AsNoTracking().Where(r => r.RecipeId == id).ToListAsync();
            var vm = new RecipeDetailsViewModel
            {
                Recipe = recipe,
                RatingCount = ratings.Count,
                AverageRating = ratings.Count > 0 ? ratings.Average(r => r.Score) : null,
                Allergens = recipe.RecipeIngredients.Aggregate(Allergen.None, (a, ri) => a | ri.Ingredient.Allergens),
                AllergensComplete = recipe.RecipeIngredients.Count > 0 && recipe.RecipeIngredients.All(ri => ri.Ingredient.IsClassified)
            };
            if (UserId is { } userId)
            {
                vm.IsFavorite = await _context.FavoriteRecipes.AnyAsync(f => f.UserId == userId && f.RecipeId == id);
                vm.MyRating = ratings.FirstOrDefault(r => r.UserId == userId)?.Score;
                vm.Safety = DietRules.Check(recipe, await _food.GetRestrictionsAsync(userId));
            }
            return View(vm);
        }

        [Authorize, HttpPost]
        public async Task<IActionResult> Favorite(int id, bool on)
        {
            if (!await _food.SetFavoriteAsync(UserId!, id, on)) return NotFound();
            TempData["SuccessMessage"] = on ? "Tarif favorilerine eklendi." : "Tarif favorilerinden çıkarıldı.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize, HttpPost]
        public async Task<IActionResult> Rate(int id, int score)
        {
            if (!await _food.RateAsync(UserId!, id, score)) return NotFound();
            TempData["SuccessMessage"] = $"{score} yıldız kaydedildi. Önerilerin buna göre güncellenecek.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize]
        public async Task<IActionResult> Favorites()
        {
            var ids = (await _context.FavoriteRecipes.Where(f => f.UserId == UserId).Select(f => f.RecipeId).ToListAsync()).ToHashSet();
            return View((await _recipes.GetAllAsync()).Where(r => ids.Contains(r.Id)).ToList());
        }
    }
}
