namespace AkilliYemekTarifOneriSistemi.Domain
{
    [Flags]
    public enum Allergen
    {
        None = 0,
        Gluten = 1,
        Milk = 2,
        Egg = 4,
        Fish = 8,
        Shellfish = 16,
        Peanut = 32,
        TreeNut = 64,
        Soy = 128,
        Sesame = 256,
        Mustard = 512,
        Celery = 1024,
        Sulphite = 2048
    }

    public enum FoodSource
    {
        Unknown = 0,
        Plant = 1,
        Honey = 2,
        Dairy = 3,
        Egg = 4,
        Gelatin = 5,
        Seafood = 6,
        Meat = 7
    }

    public static class FoodLabels
    {
        public static readonly IReadOnlyDictionary<Allergen, string> Allergens = new Dictionary<Allergen, string>
        {
            [Allergen.Gluten] = "Gluten",
            [Allergen.Milk] = "Süt ve süt ürünleri",
            [Allergen.Egg] = "Yumurta",
            [Allergen.Fish] = "Balık",
            [Allergen.Shellfish] = "Kabuklu deniz ürünleri",
            [Allergen.Peanut] = "Yer fıstığı",
            [Allergen.TreeNut] = "Sert kabuklu yemişler",
            [Allergen.Soy] = "Soya",
            [Allergen.Sesame] = "Susam",
            [Allergen.Mustard] = "Hardal",
            [Allergen.Celery] = "Kereviz",
            [Allergen.Sulphite] = "Sülfit"
        };

        public static readonly IReadOnlyDictionary<FoodSource, string> Sources = new Dictionary<FoodSource, string>
        {
            [FoodSource.Unknown] = "Bilinmiyor",
            [FoodSource.Plant] = "Bitkisel",
            [FoodSource.Honey] = "Bal",
            [FoodSource.Dairy] = "Süt ürünü",
            [FoodSource.Egg] = "Yumurta",
            [FoodSource.Gelatin] = "Jelatin",
            [FoodSource.Seafood] = "Balık ve deniz ürünü",
            [FoodSource.Meat] = "Et"
        };

        public static IEnumerable<string> Describe(Allergen value) =>
            Allergens.Where(x => value.HasFlag(x.Key)).Select(x => x.Value);
    }

    public static class Meals
    {
        public const string Breakfast = "Kahvaltı";
        public const string Lunch = "Öğle";
        public const string Dinner = "Akşam";
        public const string Snack = "Ara Öğün";

        public static readonly string[] Main = { Breakfast, Lunch, Dinner };
        public static readonly string[] All = { Breakfast, Lunch, Dinner, Snack };

        public static double Share(string meal) => meal switch
        {
            Breakfast => 0.25,
            Lunch => 0.40,
            Dinner => 0.35,
            Snack => 0.10,
            _ => 1.0 / 3
        };

        public static string Tag(string meal) => meal switch
        {
            Breakfast => "breakfast",
            Lunch => "lunch",
            Dinner => "dinner",
            Snack => "snack",
            _ => ""
        };

        public static string? FromTag(string? tag) => tag?.Trim().ToLowerInvariant() switch
        {
            "breakfast" => Breakfast,
            "lunch" => Lunch,
            "dinner" => Dinner,
            "snack" => Snack,
            _ => All.FirstOrDefault(m => TurkishText.Fold(m) == TurkishText.Fold(tag))
        };
    }
}
