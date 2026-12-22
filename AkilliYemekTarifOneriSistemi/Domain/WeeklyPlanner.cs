using AkilliYemekTarifOneriSistemi.Models;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public sealed record PlanCandidate(
        Recipe Recipe, double Score, double Calories, double Protein, double Fat, double Carbs, int[] MainIngredients);

    public sealed record PlannedMeal(int Day, string Meal, PlanCandidate Candidate, double Portions)
    {
        public double Calories => Candidate.Calories * Portions;
    }

    public sealed class PlannerInput
    {
        public required double DailyCalories { get; init; }
        public required MacroTarget DailyMacros { get; init; }
        public required IReadOnlyDictionary<string, IReadOnlyList<PlanCandidate>> Candidates { get; init; }
        public int Days { get; init; } = 7;
        public int Seed { get; init; } = 1;
        public int Iterations { get; init; } = 30000;
    }

    public static class WeeklyPlanner
    {
        public static readonly double[] PortionSteps = { 0.5, 1, 1.5, 2 };

        public static List<PlannedMeal> Build(PlannerInput input)
        {
            var meals = Meals.All.Where(m => input.Candidates.TryGetValue(m, out var c) && c.Count > 0).ToArray();
            if (meals.Length == 0) return new List<PlannedMeal>();

            var rng = new Random(input.Seed);
            var plan = new PlannedMeal[input.Days, meals.Length];
            var shareTotal = meals.Sum(Meals.Share);

            for (var d = 0; d < input.Days; d++)
                for (var m = 0; m < meals.Length; m++)
                {
                    var list = input.Candidates[meals[m]];
                    var c = list[(d + rng.Next(Math.Min(3, list.Count))) % list.Count];
                    var target = input.DailyCalories * Meals.Share(meals[m]) / shareTotal;
                    plan[d, m] = new PlannedMeal(d, meals[m], c, NearestPortion(c, target));
                }

            var current = Cost(plan, input, meals, shareTotal);
            var best = (PlannedMeal[,])plan.Clone();
            var bestCost = current;

            for (var i = 0; i < input.Iterations; i++)
            {
                var temperature = 0.6 * Math.Pow(0.002, (double)i / input.Iterations);
                var d = rng.Next(input.Days);
                var m = rng.Next(meals.Length);
                var old = plan[d, m];
                var d2 = -1;
                PlannedMeal old2 = old;

                switch (rng.Next(10))
                {
                    case < 5:
                        var list = input.Candidates[meals[m]];
                        var c = list[(int)(rng.NextDouble() * rng.NextDouble() * list.Count)];
                        var target = input.DailyCalories * Meals.Share(meals[m]) / shareTotal;
                        plan[d, m] = old with { Candidate = c, Portions = NearestPortion(c, target) };
                        break;
                    case < 8:
                        plan[d, m] = old with { Portions = PortionSteps[rng.Next(PortionSteps.Length)] };
                        break;
                    default:
                        d2 = rng.Next(input.Days);
                        old2 = plan[d2, m];
                        plan[d, m] = old2 with { Day = d };
                        plan[d2, m] = old with { Day = d2 };
                        break;
                }

                var next = Cost(plan, input, meals, shareTotal);
                if (next <= current || rng.NextDouble() < Math.Exp((current - next) / temperature))
                {
                    current = next;
                    if (current < bestCost)
                    {
                        bestCost = current;
                        best = (PlannedMeal[,])plan.Clone();
                    }
                }
                else
                {
                    if (d2 >= 0) plan[d2, m] = old2;
                    plan[d, m] = old;
                }
            }

            return best.Cast<PlannedMeal>().ToList();
        }

        public static double NearestPortion(PlanCandidate c, double target) =>
            c.Calories <= 0 ? 1 : PortionSteps.MinBy(p => Math.Abs(c.Calories * p - target) + (p == 1 ? 0 : target * 0.05));

        private static double Cost(PlannedMeal[,] plan, PlannerInput input, string[] meals, double shareTotal)
        {
            double cost = 0;
            var lastDay = new Dictionary<int, List<int>>();
            var weekIngredients = new HashSet<int>();

            for (var d = 0; d < input.Days; d++)
            {
                double kcal = 0, protein = 0, fat = 0, carbs = 0;

                for (var m = 0; m < meals.Length; m++)
                {
                    var p = plan[d, m];
                    var c = p.Candidate;
                    cost += 1 - c.Score;
                    if (p.Portions != 1) cost += 0.15;

                    kcal += p.Calories;
                    protein += c.Protein * p.Portions;
                    fat += c.Fat * p.Portions;
                    carbs += c.Carbs * p.Portions;

                    var target = input.DailyCalories * Meals.Share(meals[m]) / shareTotal;
                    var mealGap = Math.Max(0, Math.Abs(p.Calories - target) / target - 0.3);
                    cost += 1.5 * mealGap * mealGap;

                    if (!lastDay.TryGetValue(c.Recipe.Id, out var seen)) lastDay[c.Recipe.Id] = seen = new List<int>();
                    foreach (var earlier in seen) cost += earlier == d ? 6 : 1.2 + 2.0 / (d - earlier);
                    seen.Add(d);

                    foreach (var id in c.MainIngredients) weekIngredients.Add(id);
                }

                var gap = (kcal - input.DailyCalories) / input.DailyCalories;
                cost += 60 * gap * gap;
                cost += 2 * Square(Math.Min(0, (protein - input.DailyMacros.Protein) / input.DailyMacros.Protein));
                cost += 0.7 * Square((fat - input.DailyMacros.Fat) / input.DailyMacros.Fat);
                cost += 0.7 * Square((carbs - input.DailyMacros.Carbs) / input.DailyMacros.Carbs);
            }

            return cost + 0.04 * weekIngredients.Count;
        }

        private static double Square(double x) => x * x;
    }
}
