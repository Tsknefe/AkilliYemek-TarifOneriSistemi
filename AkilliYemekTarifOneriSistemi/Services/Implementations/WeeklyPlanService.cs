using AkilliYemekTarifOneriSistemi.Art;
using AkilliYemekTarifOneriSistemi.Data;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Services.Implementations
{
    public class WeeklyPlanService : IWeeklyPlanService
    {
        private const int MinCandidatesPerMeal = 3;

        private readonly ApplicationDbContext _context;
        private readonly IRecipeService _recipes;
        private readonly IUserFoodService _food;
        private readonly IHealthProfileService _health;
        private readonly IPriceService _prices;

        public WeeklyPlanService(
            ApplicationDbContext context, IRecipeService recipes, IUserFoodService food, IHealthProfileService health, IPriceService prices)
        {
            _context = context;
            _recipes = recipes;
            _food = food;
            _health = health;
            _prices = prices;
        }

        public async Task<PlanPreview?> PreviewAsync(string userId, DateTime start, int seed, int? persons = null, bool withSnack = false, bool economy = false)
        {
            var profile = await _health.GetOrCreateProfileAsync(userId);
            var health = _health.Summarize(profile);
            var candidates = await GetCandidatesAsync(userId, health, start, withSnack, economy);
            if (candidates.Values.All(c => c.Count == 0)) return null;

            var meals = WeeklyPlanner.Build(new PlannerInput
            {
                DailyCalories = health.Target,
                DailyMacros = health.Macros,
                Candidates = candidates,
                Seed = seed,
                Economy = economy
            });

            var days = meals.GroupBy(m => m.Day).OrderBy(g => g.Key).Select(g => new PlanDay(
                start.Date.AddDays(g.Key),
                g.Select(m => new PlanMeal(0, m.Meal, m.Candidate.Recipe.Id, m.Candidate.Recipe.Title, RecipeVisual.Of(m.Candidate.Recipe),
                    m.Candidate.Recipe.TotalMinutes, m.Portions, m.Calories)).ToList())).ToList();

            return new PlanPreview(start.Date, seed, Math.Clamp(persons ?? profile.HouseholdSize, 1, 12), withSnack, economy, health, days,
                WeeklyPlanner.Balance(meals), PriceCoverage(candidates));
        }

        public async Task<int?> SaveAsync(string userId, DateTime start, int seed, int? persons = null, bool withSnack = false, bool economy = false)
        {
            var preview = await PreviewAsync(userId, start, seed, persons, withSnack, economy);
            if (preview == null) return null;

            var profile = await _health.GetOrCreateProfileAsync(userId);
            var from = start.Date;
            var to = from.AddDays(1);
            var existing = await _context.WeeklyPlans.Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.UserId == userId && p.StartDate >= from && p.StartDate < to);

            var plan = existing ?? new WeeklyPlan { UserId = userId, StartDate = from };
            plan.Title ??= "Haftalık plan";
            plan.DietTypeSnapshot = DietRules.Normalize(profile.DietType);
            plan.TargetCaloriesSnapshot = preview.Health.Target;
            plan.Persons = preview.Persons;

            await using var tx = _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null;

            if (existing == null) _context.WeeklyPlans.Add(plan);
            else
            {
                _context.WeeklyPlanItems.RemoveRange(existing.Items);
                await _context.SaveChangesAsync();
            }

            foreach (var day in preview.Days)
                foreach (var meal in day.Meals)
                    plan.Items.Add(new WeeklyPlanItem
                    {
                        DayOfWeek = day.Date.DayOfWeek,
                        MealType = meal.Meal,
                        RecipeId = meal.RecipeId,
                        Portions = (decimal)meal.Portions
                    });

            await _context.SaveChangesAsync();
            if (tx != null) await tx.CommitAsync();
            return plan.Id;
        }

        public Task<WeeklyPlan?> GetAsync(string userId, int planId) =>
            _context.WeeklyPlans.AsNoTracking().AsSplitQuery()
                .Include(p => p.Items).ThenInclude(i => i.Recipe).ThenInclude(r => r.NutritionFacts)
                .Include(p => p.Items).ThenInclude(i => i.Recipe).ThenInclude(r => r.RecipeIngredients).ThenInclude(ri => ri.Ingredient)
                .FirstOrDefaultAsync(p => p.Id == planId && p.UserId == userId);

        public async Task<bool> SwapMealAsync(string userId, int itemId)
        {
            var item = await _context.WeeklyPlanItems
                .Include(i => i.WeeklyPlan).ThenInclude(p => p.Items)
                .FirstOrDefaultAsync(i => i.Id == itemId && i.WeeklyPlan.UserId == userId);
            if (item == null) return false;

            var health = _health.Summarize(await _health.GetOrCreateProfileAsync(userId));
            var candidates = await GetCandidatesAsync(userId, health, item.WeeklyPlan.StartDate, item.MealType == Meals.Snack);
            if (!candidates.TryGetValue(item.MealType, out var list)) return false;

            var yesterday = DateTime.UtcNow.AddDays(-1);
            var justSkipped = await _context.MealSkips.Where(s => s.UserId == userId && s.LastAt > yesterday).Select(s => s.RecipeId).ToListAsync();

            var sameDay = item.WeeklyPlan.Items.Where(i => i.DayOfWeek == item.DayOfWeek).Select(i => i.RecipeId).ToHashSet();
            var others = list.Where(c => !sameDay.Contains(c.Recipe.Id)).ToList();
            var used = item.WeeklyPlan.Items.Select(i => i.RecipeId).ToHashSet();
            var fresh = others.Where(c => !used.Contains(c.Recipe.Id)).ToList();
            var unseen = fresh.Where(c => !justSkipped.Contains(c.Recipe.Id)).ToList();
            var pool = unseen.Count > 0 ? unseen : fresh.Count > 0 ? fresh : others;
            if (pool.Count == 0) return false;

            // Günün kalan kalorisini en iyi dolduran ve puanı yüksek olan tarif gelir.
            var perServing = (await _recipes.GetAllAsync()).ToDictionary(r => r.Id, r => r.PerServing()?.Calories ?? 0);
            var rest = item.WeeklyPlan.Items.Where(i => i.DayOfWeek == item.DayOfWeek && i.Id != item.Id)
                .Sum(i => perServing.GetValueOrDefault(i.RecipeId) * (double)i.Portions);
            var room = Math.Clamp(health.Target - rest, health.Target * 0.1, health.Target * 0.6);
            var (pick, portions) = pool.Select(c => (c, Portions: WeeklyPlanner.NearestPortion(c, room)))
                .MinBy(x => 1 - x.c.Score + 1.5 * Math.Abs(x.c.Calories * x.Portions - room) / room);

            await SkipAsync(userId, item.RecipeId);
            item.RecipeId = pick.Recipe.Id;
            item.Portions = (decimal)portions;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task RemoveMealAsync(string userId, int itemId)
        {
            var item = await _context.WeeklyPlanItems.FirstOrDefaultAsync(i => i.Id == itemId && i.WeeklyPlan.UserId == userId);
            if (item == null) return;
            await SkipAsync(userId, item.RecipeId);
            _context.WeeklyPlanItems.Remove(item);
            await _context.SaveChangesAsync();
        }

        private async Task SkipAsync(string userId, int recipeId)
        {
            var skip = await _context.MealSkips.FirstOrDefaultAsync(s => s.UserId == userId && s.RecipeId == recipeId);
            if (skip == null) _context.MealSkips.Add(skip = new MealSkip { UserId = userId, RecipeId = recipeId });
            skip.Count++;
            skip.LastAt = DateTime.UtcNow;
        }

        /// Adayların kaçta kaçının tutarı biliniyor.
        private static double PriceCoverage(Dictionary<string, IReadOnlyList<PlanCandidate>> candidates)
        {
            var all = candidates.Values.SelectMany(c => c).DistinctBy(c => c.Recipe.Id).ToList();
            return all.Count == 0 ? 0 : (double)all.Count(c => c.Cost > 0) / all.Count;
        }

        /// Porsiyon tutarı. Malzeme ağırlığının en az %60'ının fiyatı bilinmiyorsa hesaplanmaz.
        public static double? ServingCost(Recipe recipe, IReadOnlyDictionary<int, double> perKg)
        {
            var main = recipe.RecipeIngredients.Where(ri => !RecipeScorer.IsPantry(ri) && ri.CalculatedGrams > 0).ToList();
            var total = main.Sum(ri => ri.CalculatedGrams);
            var known = main.Where(ri => perKg.ContainsKey(ri.IngredientId)).ToList();
            var share = total > 0 ? known.Sum(ri => ri.CalculatedGrams) / total : 0;
            return share < 0.6 ? null
                : known.Sum(ri => ri.CalculatedGrams / 1000 * perKg[ri.IngredientId]) / share / Math.Max(1, recipe.Servings ?? 1);
        }

        private async Task<Dictionary<string, IReadOnlyList<PlanCandidate>>> GetCandidatesAsync(
            string userId, HealthSummary health, DateTime start, bool withSnack, bool economy = false)
        {
            var restrictions = await _food.GetRestrictionsAsync(userId);
            var taste = await _food.GetTasteAsync(userId);
            var recent = await RecentlyEatenAsync(userId, start);

            var allowed = (await _recipes.GetAllAsync())
                .Where(r => DietRules.Check(r, restrictions).IsAllowed)
                .Where(r => r.PerServing() is { Calories: > 0 })
                .ToList();

            var perKg = economy
                ? await _prices.PerKgAsync(allowed.SelectMany(r => r.RecipeIngredients).Select(ri => ri.Ingredient).DistinctBy(i => i.Id).ToList())
                : new Dictionary<int, double>();

            var result = new Dictionary<string, IReadOnlyList<PlanCandidate>>();
            foreach (var meal in withSnack ? Meals.All : Meals.Main)
            {
                var share = Meals.Share(meal);
                var tagged = allowed.Where(r => r.HasMealTag(Meals.Tag(meal))).ToList();
                if (tagged.Count < MinCandidatesPerMeal && meal != Meals.Snack)
                    tagged = tagged.Union(meal == Meals.Breakfast
                        ? allowed.Where(r => string.IsNullOrWhiteSpace(r.MealTags))
                        : allowed.Where(r => !r.HasMealTag("breakfast") && !r.HasMealTag("snack"))).ToList();
                if (tagged.Count == 0 && meal != Meals.Snack) tagged = allowed;

                var request = new ScoringRequest
                {
                    ServingCalories = health.Target * share,
                    ServingMacros = new MacroTarget(health.Macros.Protein * share, health.Macros.Fat * share, health.Macros.Carbs * share),
                    Taste = taste,
                    DaysSinceEaten = recent
                };

                result[meal] = tagged
                    .Select(r => RecipeScorer.Score(r, request)!)
                    .OrderByDescending(s => s.Score).ThenBy(s => s.Recipe.Id)
                    .Take(40)
                    .Select(s =>
                    {
                        var n = s.Recipe.PerServing()!;
                        return new PlanCandidate(s.Recipe, s.Score, n.Calories, n.Protein, n.Fat, n.Carbs,
                            s.Recipe.RecipeIngredients.Where(ri => !RecipeScorer.IsPantry(ri)).Select(ri => ri.IngredientId).ToArray(),
                            n.Fiber, FoodGroups.Of(s.Recipe), ServingCost(s.Recipe, perKg));
                    })
                    .ToList();
            }
            return result;
        }

        private async Task<Dictionary<int, int>> RecentlyEatenAsync(string userId, DateTime start)
        {
            var from = start.Date.AddDays(-14);
            var plans = await _context.WeeklyPlans.AsNoTracking().Include(p => p.Items)
                .Where(p => p.UserId == userId && p.StartDate >= from && p.StartDate < start.Date)
                .ToListAsync();

            return plans.SelectMany(p => p.Items.Select(i => (i.RecipeId, Days: (start.Date - p.DateOf(i.DayOfWeek)).Days)))
                .Where(x => x.Days > 0)
                .GroupBy(x => x.RecipeId)
                .ToDictionary(g => g.Key, g => g.Min(x => x.Days));
        }
    }
}
