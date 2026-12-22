using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IKitchenAssistant _assistant;

        public AdminController(ApplicationDbContext context, IKitchenAssistant assistant)
        {
            _context = context;
            _assistant = assistant;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.RecipeCount = await _context.Recipes.CountAsync();
            ViewBag.IngredientCount = await _context.Ingredients.CountAsync();
            ViewBag.PendingCount = await _context.Ingredients.CountAsync(i => !i.IsClassified);
            ViewBag.UnreadCount = await _context.SupportThreads.CountAsync(t => t.UnreadByAdminCount > 0);
            ViewBag.NoIngredients = await _context.Recipes.Where(r => !r.RecipeIngredients.Any())
                .OrderBy(r => r.Title).Take(20).ToListAsync();
            ViewBag.LowCoverage = await _context.Recipes.Include(r => r.NutritionFacts)
                .Where(r => r.RecipeIngredients.Any() && (r.NutritionFacts == null || r.NutritionFacts.Coverage < 0.8))
                .OrderBy(r => r.Title).Take(20).ToListAsync();
            ViewBag.AiEnabled = _assistant.AiEnabled;
            return View();
        }
    }
}
