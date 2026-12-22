using System.Globalization;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public static class UnitConverter
    {
        public static readonly string[] CommonUnits =
        {
            "g", "kg", "ml", "l", "adet", "su bardağı", "çay bardağı", "yemek kaşığı", "tatlı kaşığı", "çay kaşığı",
            "diş", "dilim", "demet", "tutam", "avuç"
        };

        private static readonly Dictionary<string, double> Weights = new()
        {
            ["g"] = 1, ["gr"] = 1, ["gram"] = 1, ["kg"] = 1000, ["kilo"] = 1000, ["kilogram"] = 1000,
            ["mg"] = 0.001, ["miligram"] = 0.001, ["tutam"] = 0.5
        };

        private static readonly Dictionary<string, double> Volumes = new()
        {
            ["ml"] = 1, ["mililitre"] = 1, ["l"] = 1000, ["lt"] = 1000, ["litre"] = 1000, ["cl"] = 10,
            ["su bardagi"] = 200, ["cay bardagi"] = 125, ["kahve fincani"] = 75, ["fincan"] = 75, ["kase"] = 250,
            ["yemek kasigi"] = 15, ["yk"] = 15, ["tatli kasigi"] = 10, ["cay kasigi"] = 5, ["ck"] = 5, ["kepce"] = 100
        };

        public static double? ToGrams(double quantity, string? unit, CatalogItem? item)
        {
            if (quantity <= 0) return null;
            var u = TurkishText.Fold(unit);

            if (Weights.TryGetValue(u, out var w)) return quantity * w;
            if (Volumes.TryGetValue(u, out var v)) return quantity * v * (item?.Density ?? 1);

            return u switch
            {
                "adet" or "tane" => quantity * item?.PieceGrams,
                "dis" => quantity * 4,
                "dilim" => quantity * (item?.Aisle == "Fırın" ? 25 : 20),
                "demet" => quantity * (item?.Name is "Ispanak" or "Pazı" or "Semizotu" ? 400 : 60),
                "avuc" => quantity * 30,
                _ => null
            };
        }

        public static (decimal Amount, string Unit) ForShopping(double grams, CatalogItem? item)
        {
            decimal Up(double each) => (decimal)Math.Max(1, Math.Ceiling(grams / each - 0.05));
            switch (item?.Name)
            {
                case "Limon suyu": return (Up(45), "limon");
                case "Sarımsak": return (Up(4), "diş");
                case "Maydanoz" or "Dereotu" or "Taze nane" or "Roka": return (Up(60), "demet");
            }
            if (item?.PieceGrams is >= 15 and <= 1500 && item.Aisle is "Sebze" or "Meyve" || item?.Name == "Yumurta")
                return ((decimal)Math.Ceiling(grams / item!.PieceGrams!.Value - 0.05), "adet");
            if (item is { Aisle: "Süt" or "Temel" } && item.Name is "Süt" or "Ayran" or "Krema" or "Zeytinyağı" or "Ayçiçek yağı")
            {
                var ml = grams / item.Density;
                return ml >= 1000 ? (Round(ml / 1000, 2), "l") : (Round(ml, 0), "ml");
            }
            return grams >= 1000 ? (Round(grams / 1000, 2), "kg") : (Math.Max(1, Round(grams, 0)), "g");
        }

        private static decimal Round(double value, int digits) => Math.Round((decimal)value, digits);

        public static bool TryParseQuantity(string? value, out double quantity)
        {
            quantity = 0;
            var text = value?.Trim().Replace(',', '.');
            if (string.IsNullOrEmpty(text)) return false;

            var slash = text.IndexOf('/');
            if (slash > 0
                && double.TryParse(text[..slash], NumberStyles.Float, CultureInfo.InvariantCulture, out var a)
                && double.TryParse(text[(slash + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out var b)
                && b > 0)
            {
                quantity = a / b;
                return quantity > 0;
            }
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out quantity) && quantity > 0;
        }
    }
}
