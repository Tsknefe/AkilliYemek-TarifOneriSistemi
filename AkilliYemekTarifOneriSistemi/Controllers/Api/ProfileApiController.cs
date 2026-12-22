using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AkilliYemekTarifOneriSistemi.Controllers.Api
{
    [Route("api/v1/profile")]
    public class ProfileApiController : ApiBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHealthProfileService _health;
        private readonly IUserFoodService _food;

        public ProfileApiController(ApplicationDbContext context, IHealthProfileService health, IUserFoodService food)
        {
            _context = context;
            _health = health;
            _food = food;
        }

        [HttpGet("options")]
        public object Options() => new
        {
            diets = DietRules.Labels.Select(x => new OptionDto(x.Key, x.Value)),
            allergens = FoodLabels.Allergens.Select(x => new OptionDto(x.Key.ToString(), x.Value))
        };

        [HttpGet]
        public async Task<ProfileResponse> Get()
        {
            var p = await _health.GetOrCreateProfileAsync(UserId);
            var h = _health.Summarize(p);
            return new ProfileResponse(new ProfileDto
                {
                    Age = p.Age, HeightCm = p.HeightCm, WeightKg = p.WeightKg, Gender = p.Gender, ActivityLevel = p.ActivityLevel,
                    Goal = p.Goal, Diet = DietRules.Normalize(p.DietType), HouseholdSize = p.HouseholdSize,
                    AllergenGroups = FoodLabels.Allergens.Keys.Where(a => p.AllergenGroups.HasFlag(a)).Select(a => a.ToString()).ToList()
                },
                h.Bmi, h.BmiCategory, (int)h.Maintenance, (int)h.Target, h.Note,
                (await _food.GetAllergiesAsync(UserId)).Select(a => ApiMap.Ingredient(a.Ingredient)).ToList(),
                (await _food.GetDislikesAsync(UserId)).Select(d => ApiMap.Ingredient(d.Ingredient)).ToList());
        }

        [HttpPut]
        public async Task<ActionResult<ProfileResponse>> Put(ProfileDto body)
        {
            var groups = Allergen.None;
            foreach (var name in body.AllergenGroups)
            {
                if (!Enum.TryParse<Allergen>(name, out var a) || !FoodLabels.Allergens.ContainsKey(a))
                    return BadRequest($"Bilinmeyen alerjen: {name}");
                groups |= a;
            }

            var p = await _health.GetOrCreateProfileAsync(UserId);
            (p.Age, p.HeightCm, p.WeightKg, p.Gender, p.ActivityLevel, p.Goal) =
                (body.Age, body.HeightCm, body.WeightKg, body.Gender, body.ActivityLevel, body.Goal);
            p.DietType = DietRules.Normalize(body.Diet);
            p.HouseholdSize = body.HouseholdSize;
            p.AllergenGroups = groups;
            await _context.SaveChangesAsync();
            return await Get();
        }

        [HttpPut("allergies/{ingredientId:int}")]
        public async Task<IActionResult> AddAllergy(int ingredientId) { await _food.AddAllergyAsync(UserId, ingredientId); return NoContent(); }

        [HttpDelete("allergies/{ingredientId:int}")]
        public async Task<IActionResult> RemoveAllergy(int ingredientId) { await _food.RemoveAllergyAsync(UserId, ingredientId); return NoContent(); }

        [HttpPut("dislikes/{ingredientId:int}")]
        public async Task<IActionResult> AddDislike(int ingredientId) { await _food.AddDislikeAsync(UserId, ingredientId); return NoContent(); }

        [HttpDelete("dislikes/{ingredientId:int}")]
        public async Task<IActionResult> RemoveDislike(int ingredientId) { await _food.RemoveDislikeAsync(UserId, ingredientId); return NoContent(); }
    }
}
