using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly IRecipeService _recipes;

        public HomeController(IRecipeService recipes) => _recipes = recipes;

        public async Task<IActionResult> Index() => View(await _recipes.GetAllAsync());

        public IActionResult Sources() => View();
        public IActionResult Privacy() => View();

        [IgnoreAntiforgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Error() => View("Status", 500);

        [IgnoreAntiforgeryToken]
        public IActionResult Status(int id) => View(id);
    }
}
