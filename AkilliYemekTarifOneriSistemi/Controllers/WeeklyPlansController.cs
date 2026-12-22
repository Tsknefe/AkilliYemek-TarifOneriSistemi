using System.Security.Claims;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Authorize]
    public class WeeklyPlansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWeeklyPlanService _plans;
        private readonly IUserFoodService _food;
        private readonly IRecipeService _recipes;
        private readonly IPriceService _prices;

        public WeeklyPlansController(
            ApplicationDbContext context, IWeeklyPlanService plans, IUserFoodService food, IRecipeService recipes, IPriceService prices)
        {
            _context = context;
            _plans = plans;
            _food = food;
            _recipes = recipes;
            _prices = prices;
        }

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        public async Task<IActionResult> Index() => View(await _context.WeeklyPlans.AsNoTracking()
            .Include(p => p.Items).ThenInclude(i => i.Recipe).ThenInclude(r => r.RecipeIngredients)
            .Where(p => p.UserId == UserId).OrderByDescending(p => p.StartDate).ToListAsync());

        public async Task<IActionResult> Preview(DateTime? start, int? seed, int? persons, bool snack = false, bool shuffle = false, bool economy = false)
        {
            var preview = await _plans.PreviewAsync(UserId, start ?? DateTime.Today, (seed ?? 1) + (shuffle ? 1 : 0), persons, snack, economy);
            ModelState.Clear();
            return View(preview);
        }

        [HttpPost]
        public async Task<IActionResult> Save(string start, int seed, int persons, bool snack, bool economy)
        {
            if (!DateTime.TryParseExact(start, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var date)) return BadRequest();
            var id = await _plans.SaveAsync(UserId, date, seed, persons, snack, economy);
            if (id == null) return RedirectToAction(nameof(Preview));
            TempData["SuccessMessage"] = "Plan kaydedildi.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> CreateEmpty()
        {
            var plan = new WeeklyPlan { UserId = UserId, StartDate = DateTime.Today, Title = "Kendi planım" };
            _context.WeeklyPlans.Add(plan);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = plan.Id });
        }

        public async Task<IActionResult> Details(int id)
        {
            var plan = await _plans.GetAsync(UserId, id);
            if (plan == null) return NotFound();

            var restrictions = await _food.GetRestrictionsAsync(UserId);
            ViewBag.Recipes = (await _recipes.GetAllAsync())
                .Where(r => DietRules.Check(r, restrictions).IsAllowed)
                .OrderBy(r => r.Title)
                .Select(r => new SelectListItem(r.Title, r.Id.ToString())).ToList();
            return View(plan);
        }

        [HttpPost]
        public async Task<IActionResult> AddMeal(int planId, int recipeId, DayOfWeek day, string meal)
        {
            var plan = await _context.WeeklyPlans.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == planId && p.UserId == UserId);
            if (plan == null || !Meals.All.Contains(meal) || !Enum.IsDefined(day)) return NotFound();

            var recipe = await _recipes.GetByIdAsync(recipeId);
            if (recipe == null) return NotFound();

            var check = DietRules.Check(recipe, await _food.GetRestrictionsAsync(UserId));
            if (!check.IsAllowed)
            {
                TempData["ErrorMessage"] = $"{recipe.Title} plana eklenmedi: {check.Reason}.";
                return RedirectToAction(nameof(Details), new { id = planId });
            }

            var item = plan.Items.FirstOrDefault(i => i.DayOfWeek == day && i.MealType == meal);
            if (item == null) plan.Items.Add(item = new WeeklyPlanItem { DayOfWeek = day, MealType = meal });
            item.RecipeId = recipeId;
            item.Portions = 1;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = planId });
        }

        [HttpPost]
        public async Task<IActionResult> SwapMeal(int itemId, int planId)
        {
            if (!await _plans.SwapMealAsync(UserId, itemId))
                TempData["ErrorMessage"] = "Bu öğün için uygun başka tarif bulunamadı.";
            return RedirectToAction(nameof(Details), new { id = planId });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveMeal(int itemId, int planId)
        {
            await _plans.RemoveMealAsync(UserId, itemId);
            return RedirectToAction(nameof(Details), new { id = planId });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _context.WeeklyPlans.Where(p => p.Id == id && p.UserId == UserId).ExecuteDeleteAsync();
            TempData["SuccessMessage"] = "Plan silindi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> ShoppingList(int id)
        {
            var plan = await _plans.GetAsync(UserId, id);
            if (plan == null) return NotFound();
            var items = ShoppingListBuilder.Build(plan);
            ViewBag.Plan = plan;
            ViewBag.Prices = await _prices.ForShoppingAsync(items);
            return View(items);
        }

        public async Task<IActionResult> Prices(int ingredientId, int planId)
        {
            var ingredient = await _context.Ingredients.AsNoTracking().FirstOrDefaultAsync(i => i.Id == ingredientId);
            if (ingredient == null) return NotFound();
            ViewBag.PlanId = planId;
            ViewBag.Ingredient = ingredient;
            ViewBag.UserId = UserId;
            return PartialView("_Prices", await _prices.HistoryAsync(ingredientId));
        }

        [HttpPost]
        public async Task<IActionResult> AddPrice(int planId, int ingredientId, string? market, string? price, string? amount, string? unit)
        {
            UnitConverter.TryParseQuantity(price, out var lira);
            UnitConverter.TryParseQuantity(amount, out var quantity);
            var error = await _prices.AddAsync(UserId, ingredientId, market, (decimal)Math.Min(lira, 1_000_000), quantity, unit);
            if (error != null) TempData["ErrorMessage"] = "Fiyat kaydedilmedi. " + error;
            return RedirectToAction(nameof(ShoppingList), new { id = planId });
        }

        [HttpPost]
        public async Task<IActionResult> RemovePrice(int id, int planId)
        {
            await _prices.RemoveAsync(UserId, id);
            return RedirectToAction(nameof(ShoppingList), new { id = planId });
        }

        public async Task<IActionResult> ExportCSV(int id)
        {
            var plan = await _plans.GetAsync(UserId, id);
            if (plan == null) return NotFound();
            return File(ShoppingListBuilder.ToCsv(ShoppingListBuilder.Build(plan)), "text/csv", $"Alisveris_Listesi_{plan.StartDate:yyyyMMdd}.csv");
        }

        public async Task<IActionResult> ExportPdf(int id)
        {
            var plan = await _plans.GetAsync(UserId, id);
            if (plan == null) return NotFound();
            return File(PlanPdf.Render(plan, ShoppingListBuilder.Build(plan)), "application/pdf", $"Haftalik_Plan_{plan.StartDate:yyyyMMdd}.pdf");
        }
    }
}
