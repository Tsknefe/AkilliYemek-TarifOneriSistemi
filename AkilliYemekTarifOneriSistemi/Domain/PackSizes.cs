namespace AkilliYemekTarifOneriSistemi.Domain
{
    /// Fiyat girerken formu dolduran, marketlerde en sık görülen satış şekli. Kullanıcı değiştirebilir.
    public static class PackSizes
    {
        public static readonly (string Unit, string Label)[] Units =
        {
            ("tarti", "kg fiyatı (tartıyla)"), ("g", "gram, paket"), ("kg", "kilogram, paket"), ("ml", "mililitre, şişe"), ("l", "litre, şişe"),
            ("adet", "adet"), ("demet", "demet")
        };

        private static readonly Dictionary<string, (double, string)> Known = new()
        {
            ["Yumurta"] = (15, "adet"), ["Marul"] = (1, "adet"), ["Avokado"] = (1, "adet"), ["Brokoli"] = (1, "tarti"),
            ["Maydanoz"] = (1, "demet"), ["Dereotu"] = (1, "demet"), ["Taze nane"] = (1, "demet"), ["Roka"] = (1, "demet"), ["Taze soğan"] = (1, "demet"),
            ["Süt"] = (1, "l"), ["Ayran"] = (1, "l"), ["Yoğurt"] = (1, "kg"), ["Krema"] = (200, "ml"), ["Tereyağı"] = (500, "g"),
            ["Beyaz peynir"] = (500, "g"), ["Kaşar peyniri"] = (400, "g"), ["Mozzarella"] = (200, "g"), ["Parmesan"] = (100, "g"), ["Lor peyniri"] = (500, "g"),
            ["Zeytinyağı"] = (1, "l"), ["Ayçiçek yağı"] = (1, "l"), ["Un"] = (2, "kg"), ["Şeker"] = (1, "kg"), ["Tuz"] = (750, "g"),
            ["Domates salçası"] = (830, "g"), ["Biber salçası"] = (650, "g"), ["Domates püresi"] = (400, "g"), ["Limon suyu"] = (1, "tarti"),
            ["Pirinç"] = (1, "kg"), ["Bulgur"] = (1, "kg"), ["Mercimek"] = (1, "kg"), ["Nohut"] = (1, "kg"), ["Kuru fasulye"] = (1, "kg"), ["Barbunya"] = (1, "kg"),
            ["Ton balığı"] = (160, "g"), ["Ekmek"] = (1, "adet"), ["Bal"] = (450, "g"), ["Tahin"] = (300, "g"), ["Mısır"] = (220, "g"),
            ["Zeytin"] = (400, "g"), ["Asma yaprağı"] = (400, "g"), ["Yulaf"] = (500, "g"), ["Kabartma tozu"] = (10, "g"), ["Vanilya"] = (5, "g"), ["Maya"] = (10, "g"),
            ["Kakao"] = (100, "g"), ["Mısır nişastası"] = (200, "g"), ["Hindistan cevizi"] = (50, "g"), ["Hindistan cevizi sütü"] = (400, "ml"),
            ["Soya sosu"] = (150, "ml"), ["Sirke"] = (500, "ml"), ["Nar ekşisi"] = (340, "ml"), ["Hardal"] = (200, "g"), ["Sucuk"] = (250, "g"), ["Tofu"] = (300, "g"),
            ["Yufka"] = (400, "g")
        };

        /// Kilogram fiyatını insanların karşılaştırdığı birime çevirir: yumurtada adet, yağda litre, maydanozda demet.
        public static (double Price, string Unit) PerUnit(CatalogItem? item, double perKg) => item?.Name switch
        {
            "Yumurta" or "Marul" or "Avokado" => (perKg * item.PieceGrams!.Value / 1000, "adet"),
            "Maydanoz" or "Dereotu" or "Taze nane" or "Roka" => (perKg * 0.06, "demet"),
            "Süt" or "Ayran" or "Krema" or "Zeytinyağı" or "Ayçiçek yağı" or "Sirke" => (perKg * item.Density, "l"),
            _ => (perKg, "kg")
        };

        public static (double Amount, string Unit) For(CatalogItem? item) =>
            item == null ? (500, "g")
            : Known.TryGetValue(item.Name, out var pack) ? pack
            : item.Aisle switch
            {
                "Sebze" or "Meyve" or "Et" or "Balık" => (1, "tarti"),
                "Baharat" => (50, "g"),
                "Kuruyemiş" => (150, "g"),
                _ => (500, "g")
            };
    }
}
