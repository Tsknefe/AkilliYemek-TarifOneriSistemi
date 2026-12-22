using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminIngredientsController : Controller
    {
        private const string Fields =
            "Id,Name,EnglishName,DefaultUnit,Aisle,Source,Kcal,Protein,Fat,Carbs,Fiber,Sugar,PieceGrams";

        private readonly ApplicationDbContext _context;
        private readonly IIngredientService _ingredients;
        private readonly INutritionService _nutrition;

        public AdminIngredientsController(ApplicationDbContext context, IIngredientService ingredients, INutritionService nutrition)
        {
            _context = context;
            _ingredients = ingredients;
            _nutrition = nutrition;
        }

        public async Task<IActionResult> Index(string? search, bool pending = false)
        {
            var list = await _ingredients.GetAllAsync(search);
            ViewBag.Search = search;
            ViewBag.Pending = pending;
            ViewBag.PendingCount = list.Count(i => !i.IsClassified);
            return View(pending ? list.Where(i => !i.IsClassified).ToList() : list);
        }

        public IActionResult Create(string? name) => View("Form", new Ingredient { Name = name ?? "" });

        [HttpPost]
        public async Task<IActionResult> Create([Bind("Name")] Ingredient ingredient)
        {
            if (!ModelState.IsValid) return View("Form", ingredient);

            var key = TurkishText.Fold(ingredient.Name);
            var duplicate = (await _ingredients.GetAllAsync()).FirstOrDefault(i => TurkishText.Fold(i.Name) == key);
            if (duplicate != null) return RedirectToAction(nameof(Edit), new { id = duplicate.Id });

            await _ingredients.CreateAsync(ingredient);
            TempData["SuccessMessage"] = ingredient.IsClassified
                ? "Malzeme eklendi. Bilgileri katalogdan dolduruldu, kontrol et."
                : "Malzeme eklendi. Katalogda bulunamadı, alerjen ve kaynak bilgisini sen gir.";
            return RedirectToAction(nameof(Edit), new { id = ingredient.Id });
        }

        public async Task<IActionResult> Edit(int id) =>
            await _ingredients.GetByIdAsync(id) is { } i ? View("Form", i) : NotFound();

        [HttpPost]
        public async Task<IActionResult> Edit([Bind(Fields)] Ingredient form, Allergen[] allergens)
        {
            var e = await _context.Ingredients.FindAsync(form.Id);
            if (e == null) return NotFound();

            if (form.Source == FoodSource.Unknown) ModelState.AddModelError(nameof(form.Source), "Kaynağı seç");
            if (!ModelState.IsValid) return View("Form", form);

            (e.Name, e.EnglishName, e.DefaultUnit, e.Aisle, e.Source) =
                (form.Name.Trim(), form.EnglishName, form.DefaultUnit, form.Aisle, form.Source);
            (e.Kcal, e.Protein, e.Fat, e.Carbs, e.Fiber, e.Sugar, e.PieceGrams) =
                (form.Kcal, form.Protein, form.Fat, form.Carbs, form.Fiber, form.Sugar, form.PieceGrams);
            e.Allergens = allergens.Where(FoodLabels.Allergens.ContainsKey).Aggregate(Allergen.None, (a, b) => a | b);
            e.IsClassified = true;
            e.IsReviewed = true;
            await _context.SaveChangesAsync();

            var affected = await _context.RecipeIngredients.Where(ri => ri.IngredientId == e.Id).Select(ri => ri.RecipeId).ToListAsync();
            foreach (var recipeId in affected) await _nutrition.RecalculateAsync(recipeId);

            TempData["SuccessMessage"] = $"{e.Name} onaylandı. {affected.Count} tarifin besin değeri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var used = await _context.RecipeIngredients.CountAsync(ri => ri.IngredientId == id);
            if (used > 0) TempData["ErrorMessage"] = $"Bu malzeme {used} tarifte kullanılıyor. Önce tariflerden çıkar.";
            else
            {
                await _ingredients.DeleteAsync(id);
                TempData["SuccessMessage"] = "Malzeme silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
