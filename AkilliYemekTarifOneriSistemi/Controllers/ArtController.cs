using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers
{
    [Route("gorsel")]
    public class ArtController : Controller
    {
        private readonly IRecipeService _recipes;

        public ArtController(IRecipeService recipes) => _recipes = recipes;

        [HttpGet("tarif/{id:int}.svg")]
        [ResponseCache(Duration = 86400)]
        public async Task<IActionResult> Dish(int id, bool zemin = false) =>
            await _recipes.GetByIdAsync(id) is { } r ? Svg(DishArtist.Draw(r, zemin)) : NotFound();

        [HttpGet("ornek/{index:int}.svg")]
        [ResponseCache(Duration = 86400)]
        public async Task<IActionResult> Sample(int index)
        {
            var all = (await _recipes.GetAllAsync()).OrderBy(r => r.Id).ToList();
            return all.Count == 0 ? Svg(Sprites.Icon("domates")) : Svg(DishArtist.Draw(all[Math.Abs(index * 5 + 1) % all.Count]));
        }

        [HttpGet("malzeme/{key}.svg")]
        [ResponseCache(Duration = 604800)]
        public IActionResult Ingredient(string key) => Sprites.Exists(key) ? Svg(Sprites.Icon(key)) : NotFound();

        private ContentResult Svg(string svg) => Content(svg, "image/svg+xml; charset=utf-8");
    }
}
