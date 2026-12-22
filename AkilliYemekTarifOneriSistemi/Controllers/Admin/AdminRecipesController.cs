using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Models.ViewModels;
using AkilliYemekTarifOneriSistemi.Services;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminRecipesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRecipeService _recipes;
        private readonly IWebHostEnvironment _env;

        public AdminRecipesController(ApplicationDbContext context, IRecipeService recipes, IWebHostEnvironment env)
        {
            _context = context;
            _recipes = recipes;
            _env = env;
        }

        public async Task<IActionResult> Index(string? search)
        {
            ViewBag.Search = search;
            return View(await _recipes.GetAllAsync(search));
        }

        public Task<IActionResult> Create() => FormAsync(new RecipeFormViewModel());

        [HttpPost]
        public async Task<IActionResult> Create(RecipeFormViewModel form, IFormFile? imageFile)
        {
            form.Id = 0;
            var recipe = await ToRecipeAsync(form, null, imageFile);
            if (recipe == null) return await FormAsync(form);

            await _recipes.CreateAsync(recipe);
            TempData["SuccessMessage"] = "Tarif eklendi. Şimdi malzemelerini gir.";
            return RedirectToAction("Index", "AdminRecipeIngredients", new { recipeId = recipe.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var r = await _recipes.GetByIdAsync(id);
            if (r == null) return NotFound();
            return await FormAsync(new RecipeFormViewModel
            {
                Id = r.Id, Title = r.Title, Description = r.Description, CookingTime = r.CookingTime,
                PreparationTimeMinutes = r.PreparationTimeMinutes, Servings = r.Servings ?? 1, Difficulty = r.Difficulty,
                CategoryId = r.CategoryId, Instructions = r.Instructions, ImageUrl = r.ImageUrl,
                MealTags = (r.MealTags ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(RecipeFormViewModel form, IFormFile? imageFile)
        {
            var existing = await _recipes.GetByIdAsync(form.Id);
            if (existing == null) return NotFound();

            form.ImageUrl = existing.ImageUrl;
            var recipe = await ToRecipeAsync(form, existing, imageFile);
            if (recipe == null) return await FormAsync(form);

            await _recipes.UpdateAsync(recipe);
            TempData["SuccessMessage"] = "Tarif kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _recipes.DeleteAsync(id)) return NotFound();
            TempData["SuccessMessage"] = "Tarif silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> FormAsync(RecipeFormViewModel form)
        {
            ViewBag.Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.Name)
                .Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToListAsync();
            return View("Form", form);
        }

        private async Task<Recipe?> ToRecipeAsync(RecipeFormViewModel form, Recipe? existing, IFormFile? imageFile)
        {
            if (!ModelState.IsValid) return null;

            var imageUrl = existing?.ImageUrl;
            if (imageFile is { Length: > 0 })
            {
                (imageUrl, var error) = await RecipeImages.SaveAsync(imageFile, _env.WebRootPath);
                if (error != null)
                {
                    ModelState.AddModelError("imageFile", error);
                    return null;
                }
            }

            return new Recipe
            {
                Id = form.Id, Title = form.Title.Trim(), Description = form.Description, CookingTime = form.CookingTime,
                PreparationTimeMinutes = form.PreparationTimeMinutes, Servings = form.Servings, Difficulty = form.Difficulty,
                CategoryId = form.CategoryId, Instructions = form.Instructions, ImageUrl = imageUrl,
                ImagePath = existing?.ImagePath, ShortDescription = existing?.ShortDescription,
                DietType = existing?.DietType, MealTags = string.Join(',', form.MealTags)
            };
        }
    }
}
