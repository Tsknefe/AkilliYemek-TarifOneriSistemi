using System.Text;
using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using static AkilliYemekTarifOneriSistemi.Art.Sprites;

namespace AkilliYemekTarifOneriSistemi.Art
{
    /// Tarifin adına ve malzemelerine bakarak tepeden görünen bir tabak çizer. Aynı tarif her zaman aynı çizimi verir.
    public sealed class DishArtist
    {
        public static readonly (string Bg, string Deep)[] Cloths =
        {
            ("#f4b63f", "#d99a22"), ("#e4572e", "#c74320"), ("#1f7a6f", "#176259"), ("#f7a7a0", "#e58a83"),
            ("#8aa83a", "#71902a"), ("#5a3363", "#47264f"), ("#7cc3d3", "#5eaabb"), ("#a3182a", "#86101f")
        };

        public static string Ink(int id) => Cloth(id).Bg is "#1f7a6f" or "#5a3363" or "#a3182a" ? "#ffffff" : "#2a1517";

        public static (string Bg, string Deep) Cloth(int id) => Cloths[(id * 5 + 3) % Cloths.Length];

        private readonly Recipe _recipe;
        private readonly Random _rng;
        private readonly StringBuilder _out = new();
        private readonly string _title;
        private readonly List<(string Key, double Grams)> _items;

        private DishArtist(Recipe recipe)
        {
            _recipe = recipe;
            _rng = new Random(recipe.Id * 7919 + 17);
            _title = TurkishText.Fold(recipe.Title + " " + recipe.Category?.Name);
            _items = recipe.RecipeIngredients
                .Select(ri => (Item: ri.Ingredient.CatalogHead(), ri))
                .Where(x => x.Item?.IsPantry != true)
                .Select(x => (Key(x.Item, x.ri.Ingredient.Aisle), Math.Max(10, x.ri.CalculatedGrams)))
                .ToList();
        }

        public static string Draw(Recipe recipe, bool withCloth = false)
        {
            var artist = new DishArtist(recipe);
            artist.Compose();
            var cloth = withCloth ? $"<rect width='400' height='400' fill='{Cloth(recipe.Id).Bg}'/>" : "";
            return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 400 400'>{cloth}{artist._out}</svg>";
        }

        private bool Has(string key) => _items.Any(i => i.Key == key);
        private bool Named(params string[] words) => words.Any(_title.Contains);
        private void Add(string svg) => _out.Append(svg);
        private double R(double min, double max) => min + _rng.NextDouble() * (max - min);

        private void Put(string key, double x, double y, double scale, double? angle = null) =>
            Add($"<g transform='translate({N(x)} {N(y)})rotate({N(angle ?? R(0, 360))})scale({scale.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)})'>"
                + ShadowOf(key) + Get(key) + "</g>");

        private static string ShadowOf(string key)
        {
            var r = key switch
            {
                "maydanoz" or "dereotu" or "ispanak" or "marul" or "muz" or "yulaf" or "enginar" or "penne" or "tarcin" or "somon" or "but" or "yumurta" or "ekmek" or "elma" => 0,
                "nohut" or "fasulye" or "findik" or "kiraz" => 12,
                "bezelye" => 10,
                "misir" or "camfistigi" => 8,
                "ceviz" or "mantar" or "kiyma" => 14,
                _ => 19
            };
            return r == 0 ? "" : $"<circle cx='2' cy='3.500' r='{r}' fill='#1d0f08' opacity='.2'/>";
        }

        private void Compose()
        {
            if (Named("corba")) Soup();
            else if (Named("omlet")) Omelette();
            else if (Named("menemen")) Menemen();
            else if (Has("sucuk") && Has("yumurta")) EggPan();
            else if (Named("graten", "borek", "lazanya", "firinda sebze")) Gratin();
            else if (Named("sutlac", "puding", "muhallebi")) Pudding();
            else if (Named("cacik", "humus", "cilbir")) Dip();
            else if (Named("helva", "revani", "kek")) Halva();
            else if (Has("ekmek")) Toast();
            else if (Named("yogurt", "yulaf", "kase") && (Has("yogurt") || Has("yulaf"))) BreakfastBowl();
            else if (Has("penne") && Has("kiyma")) Spaghetti();
            else if (Has("penne")) Penne();
            else if (Named("salata")) Salad();
            else if (Named("pilav")) Pilaf();
            else if (Has("enginar")) Artichoke();
            else if (Has("somon") || Has("but")) Roast();
            else if (Named("wok", "sote", "tava", "kavurma")) Skillet();
            else if (Has("nohut") || Has("fasulye") || Named("guvec", "yahni", "yemegi")) Stew();
            else Plated();
        }

        // Kaplar
        private void Ground(double r = 184) => Add($"<circle cx='208' cy='216' r='{N(r)}' fill='#1d0f08' opacity='.2'/>");

        private void Plate(double inner = 132)
        {
            Ground();
            var style = _recipe.Id % 4;
            Add("<circle cx='200' cy='200' r='184' fill='#e9e4da'/><circle cx='200' cy='199' r='181' fill='#fffdf8'/>");
            if (style == 0)
                for (var i = 0; i < 28; i++)
                    Add($"<path transform='rotate({N(i * 360.0 / 28)} 200 200)' d='M200 26C207 34 207 44 200 52C193 44 193 34 200 26Z' fill='{(i % 2 == 0 ? "#2b6f9e" : "#d8432f")}'/>");
            else if (style == 1)
                Add("<circle cx='200' cy='200' r='168' fill='none' stroke='#a3182a' stroke-width='7'/><circle cx='200' cy='200' r='157' fill='none' stroke='#a3182a' stroke-width='2'/>");
            else if (style == 2)
                for (var i = 0; i < 90; i++)
                {
                    double a = R(0, Math.PI * 2), d = R(142, 178);
                    Add($"<circle cx='{N(200 + d * Math.Cos(a))}' cy='{N(200 + d * Math.Sin(a))}' r='{N(R(.8, 2.4))}' fill='#7b6a58' opacity='.55'/>");
                }
            else
                for (var i = 0; i < 20; i++)
                    Add($"<g transform='rotate({i * 18} 200 200)'><path d='M182 34Q200 60 218 34' fill='none' stroke='#2f8f83' stroke-width='5' stroke-linecap='round'/><circle cx='200' cy='33' r='4' fill='#f4b63f'/></g>");
            Add($"<circle cx='200' cy='200' r='{N(inner + 10)}' fill='#e6dfd2'/><circle cx='200' cy='202' r='{N(inner + 8)}' fill='#f8f3e9'/>");
        }

        private void Bowl(string outside, string rim, string inside)
        {
            Ground(178);
            Add($"<circle cx='200' cy='200' r='178' fill='{outside}'/><circle cx='200' cy='198' r='174' fill='{rim}'/><circle cx='200' cy='200' r='156' fill='{inside}'/><path d='M50 150A160 160 0 0 1 150 50' stroke='#fff' stroke-opacity='.45' stroke-width='7' fill='none' stroke-linecap='round'/>");
        }

        private void Pan()
        {
            Add("<g transform='rotate(38 200 200)'><rect x='340' y='184' width='92' height='34' rx='14' fill='#1d0f08' opacity='.2' transform='translate(4 12)'/><rect x='338' y='182' width='92' height='34' rx='14' fill='#33302f'/><rect x='346' y='187' width='74' height='8' rx='4' fill='#6b6664'/></g>");
            Ground(172);
            Add("<circle cx='200' cy='200' r='172' fill='#2b2827'/><circle cx='200' cy='198' r='167' fill='#4c4745'/><circle cx='200' cy='200' r='150' fill='#262322'/><path d='M56 148A154 154 0 0 1 148 56' stroke='#fff' stroke-opacity='.28' stroke-width='6' fill='none' stroke-linecap='round'/>");
        }

        // Yerleşim
        private IEnumerable<(double X, double Y)> Spiral(int count, double radius, double jitter = 6)
        {
            var start = R(0, 360);
            for (var i = 0; i < count; i++)
            {
                var r = radius * Math.Sqrt((i + 0.4) / count);
                var a = (start + i * 137.508) * Math.PI / 180;
                yield return (200 + r * Math.Cos(a) + R(-jitter, jitter), 200 + r * Math.Sin(a) + R(-jitter, jitter));
            }
        }

        private static readonly HashSet<string> NotScattered = new()
        {
            "salca", "yag", "sut", "krema", "un", "seker", "baharat", "tuz", "su", "bal", "soya", "sirke", "genel", "yogurt", "sarimsak", "tereyagi", "tarcin", "yumurta"
        };

        private List<string> Mix(int count, params string[] skip)
        {
            var use = _items.Where(i => !NotScattered.Contains(i.Key) && !skip.Contains(i.Key)).GroupBy(i => i.Key)
                .Select(g => (g.Key, W: Math.Sqrt(g.Sum(x => x.Grams)))).ToList();
            if (use.Count == 0) return Enumerable.Repeat("maydanoz", Math.Min(count, 6)).ToList();

            var total = use.Sum(u => u.W);
            var list = use.SelectMany(u => Enumerable.Repeat(u.Key, Math.Max(2, (int)Math.Round(count * u.W / total)))).ToList();
            return list.OrderBy(_ => _rng.Next()).ToList();
        }

        private void Scatter(List<string> keys, double radius, double min, double max)
        {
            var spots = Spiral(keys.Count, radius).OrderBy(_ => _rng.Next()).ToList();
            for (var i = 0; i < keys.Count; i++)
            {
                var small = keys[i] is "nohut" or "fasulye" or "bezelye" or "misir" or "camfistigi" or "findik" or "maydanoz" or "dereotu";
                Put(keys[i], spots[i].X, spots[i].Y, R(min, max) * (small ? 0.9 : 1));
            }
        }

        private void Blob(double r, string fill, double wobble = 0.05, double opacity = 1)
        {
            const int n = 14;
            var p = Enumerable.Range(0, n).Select(i =>
            {
                var a = i * 2 * Math.PI / n;
                var d = r * (1 + R(-wobble, wobble));
                return (X: 200 + d * Math.Cos(a), Y: 200 + d * Math.Sin(a));
            }).ToArray();
            var sb = new StringBuilder($"M{N((p[^1].X + p[0].X) / 2)} {N((p[^1].Y + p[0].Y) / 2)}");
            for (var i = 0; i < n; i++)
            {
                var next = p[(i + 1) % n];
                sb.Append($"Q{N(p[i].X)} {N(p[i].Y)} {N((p[i].X + next.X) / 2)} {N((p[i].Y + next.Y) / 2)}");
            }
            Add($"<path d='{sb}Z' fill='{fill}' opacity='{opacity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}'/>");
        }

        private void Specks(int count, double radius, double min, double max, params string[] colors)
        {
            for (var i = 0; i < count; i++)
            {
                double a = R(0, Math.PI * 2), d = radius * Math.Sqrt(_rng.NextDouble());
                Add($"<circle cx='{N(200 + d * Math.Cos(a))}' cy='{N(200 + d * Math.Sin(a))}' r='{N(R(min, max))}' fill='{colors[_rng.Next(colors.Length)]}'/>");
            }
        }

        private void Grains(int count, double radius, double rx, double ry, params string[] colors)
        {
            foreach (var (x, y) in Spiral(count, radius, 5))
                Add($"<ellipse cx='{N(x)}' cy='{N(y)}' rx='{N(rx)}' ry='{N(ry)}' transform='rotate({_rng.Next(180)} {N(x)} {N(y)})' fill='{colors[_rng.Next(colors.Length)]}'/>");
        }

        private void Garnish(string key, int count, double radius, double scale)
        {
            for (var i = 0; i < count; i++)
            {
                double a = R(0, Math.PI * 2), d = R(radius * .2, radius);
                Put(key, 200 + d * Math.Cos(a), 200 + d * Math.Sin(a), scale);
            }
        }

        // Yemek türleri
        private void Soup()
        {
            var red = Has("domates");
            Bowl("#24606f", "#2f8090", red ? "#b93a1f" : "#d4811f");
            Add($"<circle cx='200' cy='203' r='150' fill='{(red ? "#dd5a33" : "#f0a436")}'/>");
            Blob(112, red ? "#ea7048" : "#f7b954", .08);
            Add("<path d='M126 214C138 150 232 128 262 178C286 222 226 262 190 240C160 220 184 184 214 194' stroke='#c5281a' stroke-width='11' fill='none' stroke-linecap='round'/><path d='M126 214C138 150 232 128 262 178' stroke='#f0694a' stroke-width='3.500' fill='none' stroke-linecap='round'/>");
            Specks(26, 124, 1.4, 3.4, "#a3301a", "#c5281a", "#7e4a12");
            Garnish("maydanoz", 5, 84, .8);
            Put("limon", 306, 112, 1.35, 20);
        }

        private void Omelette()
        {
            Plate();
            if (Has("marul")) { Put("marul", 270, 128, 2.1, 30); Put("marul", 302, 166, 1.9, 78); }
            else { Put("maydanoz", 280, 130, 1.6, 30); Put("maydanoz", 304, 164, 1.6, 70); }
            Put("domates", 262, 290, 1.25); Put("domates", 296, 262, 1.15);
            Add("<g transform='rotate(-32 200 200)'><path d='M72 212C72 128 128 96 200 96S328 128 328 212C300 236 100 236 72 212Z' fill='#1d0f08' opacity='.18' transform='translate(4 9)'/><path d='M72 212C72 128 128 96 200 96S328 128 328 212C300 236 100 236 72 212Z' fill='#e09a17'/><path d='M80 206C82 134 134 106 200 106S318 134 320 206C292 224 108 224 80 206Z' fill='#ffcf4d'/><path d='M112 160C130 134 160 124 188 122M226 124C252 130 272 142 284 162' stroke='#fff0b5' stroke-width='9' stroke-linecap='round' fill='none'/><path d='M130 186C146 176 160 184 172 178M214 172C230 166 250 176 264 172' stroke='#d98a14' stroke-width='6' stroke-linecap='round' fill='none'/></g>");
            foreach (var (x, y) in new[] { (150.0, 186.0), (190.0, 160.0), (214.0, 200.0), (174.0, 218.0) }) Put(Has("maydanoz") ? "maydanoz" : "dereotu", x, y, .62);
        }

        private void Menemen()
        {
            Pan();
            Add("<circle cx='200' cy='201' r='146' fill='#c23a1c'/>");
            Blob(134, "#e5562f", .07);
            for (var i = 0; i < 20; i++)
            {
                double a = R(0, 6.28), d = 122 * Math.Sqrt(_rng.NextDouble()), x = 200 + d * Math.Cos(a), y = 200 + d * Math.Sin(a), s = R(.7, 1.5);
                Add($"<path transform='translate({N(x)} {N(y)})rotate({_rng.Next(360)})scale({N(s)})' d='M-18-4C-14-15 4-13 9-8C20-6 20 7 9 9C0 16-20 10-18-4Z' fill='{(i % 3 == 0 ? "#fff1cf" : i % 3 == 1 ? "#ffc845" : "#ffd873")}'/>");
            }
            Scatter(Enumerable.Repeat("biber", 8).Concat(Enumerable.Repeat("kiraz", 7)).ToList(), 124, .62, .85);
            Garnish("maydanoz", 5, 104, .7);
        }

        private void EggPan()
        {
            Pan();
            Add("<circle cx='200' cy='201' r='146' fill='#8e2716'/><circle cx='200' cy='201' r='134' fill='#b2391f'/>");
            foreach (var (x, y) in Spiral(13, 122, 4)) Put("sucuk", x, y, 1.15);
            Put("yumurta", 158, 168, 2.5, 10); Put("yumurta", 246, 186, 2.4, 140); Put("yumurta", 188, 258, 2.4, 250);
            Specks(34, 126, 1, 2.6, "#3b1c0e", "#e7a33a");
            Garnish("maydanoz", 4, 110, .7);
        }

        private void Gratin()
        {
            Add("<rect x='34' y='74' width='348' height='276' rx='54' fill='#1d0f08' opacity='.2'/><rect x='8' y='176' width='44' height='58' rx='18' fill='#c9502c'/><rect x='348' y='176' width='44' height='58' rx='18' fill='#c9502c'/><rect x='28' y='62' width='344' height='276' rx='54' fill='#c9502c'/><rect x='40' y='72' width='320' height='254' rx='44' fill='#e8754c'/><rect x='54' y='86' width='292' height='226' rx='34' fill='#f2cf83'/>");
            var keys = Mix(4, "kasar");
            for (var row = 0; row < 4; row++)
                for (var col = 0; col < 7; col++)
                    Put(keys[(row + col) % keys.Count], 86 + col * 38, 116 + row * 55, 1.5, 12);
            for (var i = 0; i < 15; i++)
                Add($"<path transform='translate({N(R(82, 318))} {N(R(112, 288))})rotate({_rng.Next(360)})scale({N(R(.8, 1.5))})' d='M-20-3C-16-14 2-12 8-9C20-9 22 6 10 9C2 15-20 11-20-3Z' fill='{(i % 3 == 0 ? "#c77f1e" : "#ffd873")}' opacity='.9'/>");
            Garnish("maydanoz", 6, 96, .7);
        }

        private void Pudding()
        {
            Bowl("#8f3f1d", "#c4602f", "#8f3f1d");
            Add("<circle cx='200' cy='203' r='148' fill='#fff1cf'/>");
            Blob(134, "#fbdf9d", .05);
            foreach (var (i, (px, py)) in Spiral(12, 122, 10).Index())
            {
                Add($"<path transform='translate({N(px)} {N(py)})rotate({_rng.Next(360)})scale({N(R(1, 2.3))})' d='M-18-4C-14-15 4-13 9-8C20-6 20 7 9 9C0 16-20 10-18-4Z' fill='{(i % 2 == 0 ? "#7a3d14" : "#b56a26")}' opacity='.86'/>");
            }
            var nut = Has("ceviz") ? "ceviz" : Has("badem") ? "badem" : "findik";
            foreach (var (x, y) in Spiral(9, 46, 5)) Put(nut, x, y, 1.05);
        }

        private void Dip()
        {
            Bowl("#2b6f9e", "#fffdf8", "#e6dfd2");
            var tan = Has("nohut");
            Add($"<circle cx='200' cy='202' r='146' fill='{(tan ? "#e3c58e" : "#fffaf0")}'/>");
            Blob(122, tan ? "#edd5a6" : "#f1ece0", .08);
            if (Has("yumurta")) { Put("yumurta", 160, 180, 2.4, 10); Put("yumurta", 244, 222, 2.4, 140); }
            Scatter(Mix(9, "nohut", "yumurta"), 92, .8, 1.05);
            Specks(40, 110, 1.4, 3, "#c5281a", "#d99a22");
            Garnish("dereotu", 5, 100, .8);
        }

        private void Halva()
        {
            Plate();
            Add("<ellipse cx='206' cy='212' rx='116' ry='112' fill='#1d0f08' opacity='.18'/><circle cx='200' cy='200' r='112' fill='#b0702a'/><circle cx='197' cy='195' r='103' fill='#d59545'/><circle cx='190' cy='186' r='78' fill='#e6b064'/>");
            Grains(150, 104, 3.4, 2.4, "#f2cb8a", "#c07f33", "#b06f27");
            foreach (var (x, y) in Spiral(13, 84, 8)) Put("camfistigi", x, y, 1.1);
            Specks(60, 172, .9, 2.2, "#8b4a1f", "#a85f2c");
            Put("tarcin", 296, 290, 1.7, 20);
        }

        private void Toast()
        {
            Plate(140);
            foreach (var (x, y, a) in new[] { (146.0, 158.0, -14.0), (252.0, 172.0, 10.0), (196.0, 268.0, -4.0) })
            {
                Put("ekmek", x, y, 2.5, a);
                Add($"<path transform='translate({N(x)} {N(y)})rotate({N(a)})scale(2.500)' d='M-12-7C-15-13-8-15 0-14S15-13 12-7V11Q12 14 9 14H-9Q-12 14-12 11Z' fill='{(Has("avokado") ? "#b8d35c" : "#fff1cf")}'/>");
                var top = Mix(5, "ekmek");
                for (var i = 0; i < 5; i++) Put(top[i % top.Count], x + (i % 3 - 1) * 23, y - 14 + i / 3 * 32, top[i % top.Count] == "avokado" ? .8 : .72);
            }
            Specks(26, 100, 1.2, 2.4, "#c5281a", "#7e1a12");
            Put("limon", 318, 262, 1.1, 15);
        }

        private void BreakfastBowl()
        {
            Bowl("#b63f3a", "#e4776c", "#fff");
            Add("<circle cx='200' cy='203' r='150' fill='#fffaf0'/>");
            Blob(120, "#f3ead9", .09);
            if (Has("yulaf")) foreach (var (x, y) in Spiral(34, 134)) Put("yulaf", x, y, .62);
            var fruit = _items.Select(i => i.Key).FirstOrDefault(k => k is "muz" or "elma" or "cilek" or "portakal") ?? "muz";
            for (var i = 0; i < 7; i++) { var a = (200 + i * 21) * Math.PI / 180; Put(fruit, 200 + 92 * Math.Cos(a), 200 + 92 * Math.Sin(a), 1.55, i * 21); }
            foreach (var key in _items.Select(i => i.Key).Where(k => k is "ceviz" or "findik" or "badem").Distinct())
                for (var i = 0; i < 8; i++) Put(key, 214 + R(-46, 74), 246 + R(-26, 44), .95);
            if (Has("bal")) Add("<path d='M118 226C160 196 180 262 222 226S286 176 304 214' stroke='#eda11d' stroke-width='8' fill='none' stroke-linecap='round'/>");
            else Specks(46, 120, 1, 2.6, "#a85f2c", "#8b4a1f");
        }

        private void Spaghetti()
        {
            Plate();
            Add("<circle cx='204' cy='208' r='128' fill='#1d0f08' opacity='.14'/><circle cx='200' cy='200' r='124' fill='#d99c35'/>");
            for (var i = 0; i < 64; i++)
            {
                double r = R(18, 116), a = R(0, 360), sweep = R(70, 190) * Math.PI / 180;
                double cx = 200 + R(-9, 9), cy = 200 + R(-9, 9), s = a * Math.PI / 180;
                Add($"<path d='M{N(cx + r * Math.Cos(s))} {N(cy + r * Math.Sin(s))}A{N(r)} {N(r)} 0 {(sweep > Math.PI ? 1 : 0)} 1 {N(cx + r * Math.Cos(s + sweep))} {N(cy + r * Math.Sin(s + sweep))}' stroke='{(i % 3 == 0 ? "#e8b04a" : i % 3 == 1 ? "#fbd987" : "#f4c765")}' stroke-width='7' fill='none' stroke-linecap='round'/>");
            }
            Blob(74, "#a92c18", .13); Blob(62, "#cf4425", .14);
            foreach (var (x, y) in Spiral(13, 58)) Put("kiyma", x, y, .85);
            Garnish("maydanoz", 6, 62, .85);
        }

        private void Penne()
        {
            Plate();
            Blob(124, Has("maydanoz") || Has("ispanak") ? "#6f9a3a" : "#d9622f", .05);
            foreach (var (x, y) in Spiral(38, 114)) Put("penne", x, y, R(1.05, 1.3));
            Specks(90, 118, 1.2, 3, "#3f7d2a", "#5f9c3c", "#8cc152");
            Scatter(Mix(9, "penne", "maydanoz", "kasar"), 90, .8, 1);
            Garnish("maydanoz", 6, 90, .8);
        }

        private void Salad()
        {
            Bowl("#b98a4e", "#dcb277", "#8a5f2c");
            Add("<circle cx='200' cy='202' r='150' fill='#5d8f36'/>");
            if (Has("bulgur")) { Add("<circle cx='200' cy='202' r='146' fill='#dfb565'/>"); Grains(220, 140, 4.2, 3.4, "#f6dda0", "#e8c179", "#c9983f", "#fff0c4"); }
            else foreach (var (x, y) in Spiral(19, 122)) Put("marul", x, y, R(1.5, 2));
            Scatter(Mix(Has("bulgur") ? 34 : 30, "marul", "bulgur", "limon"), 126, .85, 1.2);
            Garnish("maydanoz", 6, 110, .85);
            Put("limon", 112, 100, 1.45, 10); Put("limon", 142, 80, 1.35, 40);
        }

        private void Pilaf()
        {
            Plate();
            var rice = Has("pirinc");
            Add($"<circle cx='206' cy='210' r='120' fill='#1d0f08' opacity='.15'/><circle cx='200' cy='200' r='118' fill='{(rice ? "#efe6cf" : "#c7702c")}'/>");
            if (rice) Grains(260, 114, 6, 2.6, "#fff", "#fffaf0", "#ded2b6"); else Grains(270, 114, 4.6, 3.6, "#e99a4a", "#d57f35", "#f4b56b", "#b8611f");
            Scatter(Mix(15, "bulgur", "pirinc", "domates").Concat(Enumerable.Repeat("kiraz", 4)).ToList(), 100, .62, .85);
            Garnish("maydanoz", 7, 96, .8);
        }

        private void Artichoke()
        {
            Plate();
            Blob(128, "#d9d56a", .04, .55);
            foreach (var (x, y) in new[] { (148.0, 146.0), (254.0, 152.0), (144.0, 252.0), (250.0, 256.0) })
            {
                Put("enginar", x, y, 2.6, R(0, 60));
                Add($"<circle cx='{N(x)}' cy='{N(y)}' r='34' fill='#cdd98d'/>");
                var keys = new[] { "bezelye", "havuc", "bezelye", "patates", "bezelye", "havuc", "bezelye" };
                for (var i = 0; i < 7; i++) { var a = i * 51.4 * Math.PI / 180; Put(keys[i], x + (i == 0 ? 0 : 19 * Math.Cos(a)), y + (i == 0 ? 0 : 19 * Math.Sin(a)), keys[i] == "bezelye" ? .85 : .55); }
                Put("dereotu", x + 26, y - 26, .7);
            }
            Garnish("dereotu", 4, 110, .8);
        }

        private void Roast()
        {
            Plate(138);
            if (Has("somon"))
            {
                Scatter(Mix(13, "somon", "limon"), 120, 1.1, 1.4);
                Put("somon", 178, 174, 4, -24); Put("somon", 226, 246, 3.8, -20);
                Put("limon", 172, 166, 1.15, 0); Put("limon", 204, 154, 1.05, 30); Put("limon", 236, 240, 1.1, 10);
                Garnish("dereotu", 6, 76, .85);
                return;
            }
            Scatter(Mix(24, "but"), 124, 1.05, 1.35);
            Put("but", 168, 146, 3.1, -92); Put("but", 262, 206, 3.1, 28); Put("but", 158, 254, 3, 118);
            Garnish("dereotu", 8, 116, .75);
        }

        private void Skillet()
        {
            Pan();
            var dark = Has("soya");
            var red = Has("domates") || Has("salca");
            Add($"<circle cx='200' cy='201' r='146' fill='{(dark ? "#4c2413" : red ? "#a83a1c" : "#8a5a26")}'/>");
            Blob(134, dark ? "#6b3a20" : red ? "#c9502c" : "#b98240", .06);
            Scatter(Mix(42), 128, 1, 1.35);
            Specks(40, 126, 1.4, 2.4, dark ? "#fff1cf" : "#7e1a12", "#f4d79b");
            Garnish("maydanoz", 5, 112, .75);
        }

        private void Stew()
        {
            var clay = Named("guvec") || _recipe.Id % 2 == 0;
            if (clay) Bowl("#8f3f1d", "#c4602f", "#7a3216"); else Bowl("#24606f", "#e9f1f0", "#cfdedd");
            Add("<circle cx='200' cy='203' r='149' fill='#a92c18'/>");
            Blob(130, "#d04a28", .06);
            var beans = Has("nohut") ? "nohut" : Has("fasulye") ? "fasulye" : null;
            var keys = beans == null ? Mix(38) : Enumerable.Repeat(beans, 46).Concat(Mix(12, beans)).OrderBy(_ => _rng.Next()).ToList();
            Scatter(keys, 130, 1, 1.3);
            Garnish("maydanoz", 6, 104, .8);
        }

        private void Plated()
        {
            Plate();
            if (_items.Count == 0 || _items.All(i => NotScattered.Contains(i.Key)))
            {
                Put("maydanoz", 200, 196, 2.6, -14);
                return;
            }
            Blob(118, "#efe0bd", .06);
            Scatter(Mix(28), 112, 1.05, 1.4);
            Garnish("maydanoz", 5, 96, .8);
        }
    }
}
