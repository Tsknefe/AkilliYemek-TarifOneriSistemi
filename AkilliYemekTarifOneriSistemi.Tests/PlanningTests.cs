using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;

namespace AkilliYemekTarifOneriSistemi.Tests;

public class PlanningTests
{
    private static int _id;

    private static Recipe Dish(string title, double servingKcal, string tag, params string[] ingredients)
    {
        var r = new Recipe
        {
            Id = ++_id, Title = title, Servings = 4, CookingTime = 20, MealTags = tag,
            NutritionFacts = new NutritionFacts
            {
                Calories = servingKcal * 4, Protein = servingKcal * 4 * 0.2 / 4, Fat = servingKcal * 4 * 0.32 / 9,
                Carbs = servingKcal * 4 * 0.48 / 4, Coverage = 1
            }
        };
        foreach (var name in ingredients)
        {
            var i = new Ingredient { Id = Math.Abs(name.GetHashCode()), Name = name };
            i.ApplyCatalog();
            var ri = new RecipeIngredient { IngredientId = i.Id, Ingredient = i, Recipe = r };
            ri.SetAmount(400, "g", i);
            r.RecipeIngredients.Add(ri);
        }
        return r;
    }

    private static int IdOf(string name) => Math.Abs(name.GetHashCode());

    [Fact]
    public void Eslesmeyen_tarif_onerilmez()
    {
        var request = new ScoringRequest { AvailableIngredientIds = new HashSet<int> { IdOf("Domates") } };
        Assert.Null(RecipeScorer.Score(Dish("Pilav", 300, "lunch", "Pirinç"), request));
    }

    [Fact]
    public void Temel_malzemeler_eksik_sayilmaz()
    {
        var request = new ScoringRequest { AvailableIngredientIds = new HashSet<int> { IdOf("Domates") } };
        var s = RecipeScorer.Score(Dish("Sos", 100, "lunch", "Domates", "Tuz", "Zeytinyağı"), request)!;
        Assert.Equal(1, s.IngredientMatch);
        Assert.Empty(s.Missing);
    }

    [Fact]
    public void Kalori_porsiyon_basina_karsilastirilir()
    {
        var request = new ScoringRequest { ServingCalories = 600 };
        var near = RecipeScorer.Score(Dish("Yakın", 600, "lunch", "Pirinç"), request)!;
        var far = RecipeScorer.Score(Dish("Uzak", 2000, "lunch", "Pirinç"), request)!;
        Assert.True(near.Score > 0.99);
        Assert.True(near.Score > far.Score + 0.5);
    }

    [Theory]
    [InlineData(1500)]
    [InlineData(2000)]
    [InlineData(2800)]
    public void Plan_gunluk_hedefe_yakin_ve_tekrarsiz_gun_uretir(double target)
    {
        var rng = new Random(3);
        var candidates = Meals.Main.ToDictionary(m => m, m => (IReadOnlyList<PlanCandidate>)Enumerable.Range(0, 12).Select(i =>
        {
            var r = Dish($"{m}-{i}", 250 + rng.Next(550), Meals.Tag(m), "Pirinç");
            var n = r.PerServing()!;
            return new PlanCandidate(r, 0.5 + rng.NextDouble() / 2, n.Calories, n.Protein, n.Fat, n.Carbs, new[] { i });
        }).ToList());

        var input = new PlannerInput
        {
            DailyCalories = target,
            DailyMacros = new MacroTarget(target * 0.2 / 4, target * 0.32 / 9, target * 0.48 / 4),
            Candidates = candidates,
            Seed = 42
        };
        var plan = WeeklyPlanner.Build(input);

        Assert.Equal(21, plan.Count);
        foreach (var day in plan.GroupBy(p => p.Day))
        {
            Assert.InRange(day.Sum(m => m.Calories), target * 0.9, target * 1.1);
            Assert.Equal(3, day.Select(m => m.Candidate.Recipe.Id).Distinct().Count());
        }
        Assert.True(plan.GroupBy(p => p.Candidate.Recipe.Id).All(g => g.Count() <= 2));
        Assert.Equal(plan.Select(p => p.Candidate.Recipe.Id), WeeklyPlanner.Build(input).Select(p => p.Candidate.Recipe.Id));
    }

    [Fact]
    public void Alisveris_listesi_porsiyon_ve_kisiye_gore_olceklenir()
    {
        var r = Dish("Pilav", 300, "lunch", "Pirinç");
        var plan = new WeeklyPlan
        {
            StartDate = new DateTime(2026, 12, 22), Persons = 2,
            Items = { new WeeklyPlanItem { Recipe = r, Portions = 1.5m }, new WeeklyPlanItem { Recipe = r, Portions = 0.5m } }
        };
        var row = Assert.Single(ShoppingListBuilder.Build(plan));
        Assert.Equal(400, row.TotalGrams, 3);
        Assert.Equal("400 g", row.DisplayText);
    }

    [Fact]
    public void Hafta_hangi_gun_baslarsa_baslasin_tarihler_dogru()
    {
        var plan = new WeeklyPlan { StartDate = new DateTime(2026, 12, 22) };
        Assert.Equal(new DateTime(2026, 12, 27), plan.DateOf(DayOfWeek.Sunday));
        Assert.Equal(new DateTime(2026, 12, 28), plan.DateOf(DayOfWeek.Monday));
    }

    [Theory]
    [InlineData(16, 60, "lose")]
    [InlineData(25, 45, "lose")]
    public void Riskli_durumda_kalori_acigi_verilmez(int age, double weight, string goal)
    {
        var s = new HealthProfileService(null!).Summarize(new UserProfile { Age = age, WeightKg = weight, HeightCm = 170, Gender = "Female", Goal = goal });
        Assert.Equal(s.Maintenance, s.Target);
        Assert.NotNull(s.Note);
    }

    [Fact]
    public void Plan_balik_ve_baklagil_hedefini_tutturur_ucuz_secenek_ucuzlatir()
    {
        var groups = new[] { ProteinGroup.RedMeat, ProteinGroup.Poultry, ProteinGroup.Fish, ProteinGroup.Legume, ProteinGroup.Egg, ProteinGroup.Other };
        var candidates = Meals.Main.ToDictionary(m => m, m => (IReadOnlyList<PlanCandidate>)Enumerable.Range(0, 18).Select(i =>
        {
            var n = Dish($"{m}/{i}", 500 + i * 10, Meals.Tag(m), "Pirinç");
            var s = n.PerServing()!;
            var g = groups[i % 6];
            return new PlanCandidate(n, 0.7 + (g == ProteinGroup.RedMeat ? 0.2 : 0), s.Calories, s.Protein, s.Fat, s.Carbs, new[] { i }, 9, g, 20 + i % 6 * 5 + (g == ProteinGroup.RedMeat ? 90 : 0));
        }).ToList());
        PlannerInput Input(bool economy) => new()
        {
            DailyCalories = 2000, DailyMacros = new MacroTarget(100, 71, 240), Candidates = candidates, Seed = 7, Economy = economy
        };

        var normal = WeeklyPlanner.Build(Input(false));
        var cheap = WeeklyPlanner.Build(Input(true));
        Assert.True(WeeklyPlanner.Balance(normal).Fish >= PlanBalance.FishTarget);
        Assert.True(WeeklyPlanner.Balance(normal).Legume >= PlanBalance.LegumeTarget);
        double Cost(List<PlannedMeal> p) => p.Sum(m => m.Candidate.Cost!.Value * m.Portions);
        Assert.True(Cost(cheap) < Cost(normal) * 0.8, $"{Cost(cheap)} / {Cost(normal)}");
    }

    [Fact]
    public void Benzer_malzeme_eksigi_kapatir_ve_atlanan_tarif_geriler()
    {
        var dish = Dish("Biberli", 600, "lunch", "Kapya biber", "Pirinç");
        var request = new ScoringRequest { AvailableIngredientIds = new HashSet<int> { IdOf("Biber"), IdOf("Pirinç") }, AvailableNames = new[] { "Biber", "Pirinç" } };
        var s = RecipeScorer.Score(dish, request)!;
        Assert.Empty(s.Missing);
        Assert.Contains(s.Reasons, r => r == "Kapya biber yerine elindeki biber olur");
        Assert.True(s.IngredientMatch < 1);

        UserTaste Taste(int skips) => new() { Skips = new Dictionary<int, int> { [dish.Id] = skips, [-1] = 1 } };
        var before = RecipeScorer.Score(dish, new ScoringRequest { ServingCalories = 600, Taste = Taste(0) })!;
        var after = RecipeScorer.Score(dish, new ScoringRequest { ServingCalories = 600, Taste = Taste(2) })!;
        Assert.True(after.Score < before.Score);
    }
}
