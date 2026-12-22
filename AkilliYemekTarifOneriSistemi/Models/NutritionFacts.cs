namespace AkilliYemekTarifOneriSistemi.Models
{
    public class NutritionFacts
    {
        public const double ReliableCoverage = 0.8;

        public int Id { get; set; }
        public int RecipeId { get; set; }
        public Recipe Recipe { get; set; } = null!;

        public double Calories { get; set; }
        public double Protein { get; set; }
        public double Fat { get; set; }
        public double Carbs { get; set; }
        public double Fiber { get; set; }
        public double Sugar { get; set; }
        public double Sodium { get; set; }

        public double Coverage { get; set; }
    }

    public sealed record ServingNutrition(
        double Calories, double Protein, double Fat, double Carbs, double Fiber, double Sugar, bool IsReliable);
}
