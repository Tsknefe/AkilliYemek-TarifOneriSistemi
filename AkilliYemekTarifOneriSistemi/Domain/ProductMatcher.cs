using System.Globalization;
using System.Text.RegularExpressions;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    /// Markette satılan paket. Tartıyla satılanda Grams 1000'dir.
    public sealed record Pack(double Grams, bool ByWeight);

    public sealed record StoreProduct(string Name, string Market, decimal Price, DateTime SeenAt);

    /// "Pınar Yarım Yağlı Süt 1 L" gibi ürün adlarını tarif malzemesiyle eşleştirir. Emin olunmayan ürün atlanır.
    public static class ProductMatcher
    {
        // malzeme=aranan adlar;izin verilen sözcükler. Listede olmayan malzeme kendi adıyla aranır. İlk ad kaynağa sorulan addır.
        private const string Names = """
Asma yaprağı=asma yaprağı,salamura yaprak,bağ yaprağı
Ayçiçek yağı=ayçiçek yağı,ayçiçekyağı
Zeytinyağı=zeytinyağı,zeytin yağı
Biber=sivri biber,çarliston biber,yeşil biber,köy biberi
Kapya biber=kapya biber,kırmızı biber
Cherry domates=çeri domates,cherry domates,kokteyl domates
Dana eti=dana kuşbaşı,dana eti,dana biftek
Kuşbaşı et=dana kuşbaşı
Kuzu eti=kuzu kuşbaşı,kuzu eti
Domates püresi=domates püresi,domates rendesi,rendelenmiş domates;rendesi
Haşlanmış nohut=haşlanmış nohut,nohut haşlanmış,konserve nohut;konserve,haşlanmış
Hindistan cevizi=hindistan cevizi,rendelenmiş hindistan cevizi
Kaşar peyniri=kaşar peyniri,taze kaşar,kaşar
Dil peyniri=dil peyniri
Krema=krema,sıvı krema
Kuş üzümü=kuş üzümü
Mısır=konserve mısır,mısır konservesi,tatlı mısır,süt mısır;konserve,konservesi
Bezelye=bezelye;konserve,dondurulmuş,donuk
Barbunya=barbunya
Enginar=enginar;dondurulmuş,donuk
Karides=karides;dondurulmuş,donuk
Makarna=makarna,spagetti
Nane=kuru nane,nane
Taze nane=taze nane
Pirinç=pirinç
Süt=süt
Şeker=toz şeker
Tarhana=tarhana;çorbası
Tavuk göğsü=tavuk göğüs,tavuk göğüs bonfile,piliç göğüs bonfile,piliç göğüs,tavuk göğsü,piliç göğsü,tavuk bonfile,piliç bonfile
Tavuk but=tavuk but,piliç but,tavuk baget,piliç baget
Toz biber=toz biber,kırmızı toz biber,tatlı toz biber
Un=un,buğday unu
Vanilya=vanilin,vanilya;şekerli
Yulaf ezmesi=yulaf ezmesi,yulaf;ezmesi
Tahin=tahin
Yumurta=yumurta,tavuk yumurtası
Yumurta sarısı=
Su=
""";

        private const string Blocked = """
galeta,aromalı,çikolatalı,çikolata,meyveli,çilekli,muzlu,kakaolu,ballı,fındıklı,bebek,mama,maması,kedi,köpek,kuş,şampuan,sabun,sabunu,duş,krem,kremi,cips,cipsi,kraker,krakeri,
bisküvi,bisküvisi,kek,keki,gofret,şekerleme,şekeri,lokum,helva,helvası,çorba,çorbası,harcı,harç,çeşni,çeşnisi,çeşnili,sos,sosu,soslu,ezme,ezmesi,reçel,reçeli,marmelat,
turşu,turşusu,konserve,konservesi,közlenmiş,kızartmalık,kızartma,kroket,pane,nugget,şnitzel,döner,köfte,köftesi,sandviç,pizza,börek,böreği,mantı,puding,dondurma,içecek,içeceği,
nektar,nektarı,suyu,suda,çay,çayı,tozu,deterjan,deterjanı,kolonya,losyon,vitamin,kapsül,tohumu,fide,fidesi,saksı,oyuncak,kalıbı,marine,salata,salatası,karışık,karışım,karışımı,
mix,hazır,yemek,yemeği,dondurulmuş,donuk,haşlanmış,rendesi,kurusu,kurutulmuş,dolması,sarması,pilavı,pilavlık,patlağı,gevreği,unu,yağı,yağlı,kreması,bar,barı,badem,yulaf,soya,kokulu,mendil,organik
""";

        // Ürün adında geçen ama başka bir malzeme sayılmaması gereken sözler
        private static readonly Regex Noise = new(@"%\s*\d+([.,]\d+)?|\b(tam|yarim|az|yari)\s+yagli\b|\b(yagsiz|yagli|tuzsuz|tuzlu|laktozsuz|sekersiz|glutensiz)\b", RegexOptions.Compiled);
        private const string Size = @"(\d+(?:\.\d+)?)\s*(kg|kilogram|gram|gr|g|mililitre|ml|cl|litre|lt|l)\b";
        private static readonly Regex Multi = new(@"\b(\d+)\s*(?:'?\s*l[iu])?\s*[x*×]\s*" + Size, RegexOptions.Compiled);
        private static readonly Regex MultiReverse = new(Size + @"\s*[x*×]\s*(\d+)\b", RegexOptions.Compiled);
        private static readonly Regex Single = new(@"(?<![\d.])" + Size, RegexOptions.Compiled);
        private static readonly Regex Count = new(@"\b(\d+)\s*(?:['’]?\s*l[iu]k?|adet|ad)\b", RegexOptions.Compiled);
        private static readonly Regex Bare = new(@"\b(kg|kilogram|adet|demet|bag)\b", RegexOptions.Compiled);

        private sealed record Rule(string Query, List<string[]> Phrases, HashSet<string> Blocked);

        private static readonly HashSet<string> BlockedWords = Blocked.Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(TurkishText.Fold).ToHashSet();
        private static readonly Dictionary<string, (string[] Names, string[] Allowed)> Table = Names.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim().Split('=')).ToDictionary(p => TurkishText.Fold(p[0]), p =>
            {
                var parts = p[1].Split(';');
                string[] Words(int i) => i < parts.Length ? parts[i].Split(',', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                return (Words(0), Words(1));
            });
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Rule?> Rules = new();

        private static Rule? RuleFor(string ingredient) => Rules.GetOrAdd(TurkishText.Fold(ingredient), key =>
        {
            var (names, allowed) = Table.TryGetValue(key, out var row) ? row : (new[] { ingredient }, Array.Empty<string>());
            if (names.Length == 0) return null;
            var phrases = names.Select(n => TurkishText.Tokens(n).ToArray()).OrderByDescending(p => p.Length).ToList();
            var free = allowed.Select(TurkishText.Fold).ToHashSet();
            return new Rule(names[0], phrases, BlockedWords.Where(b => !free.Contains(b)).ToHashSet());
        });

        /// Kaynağa sorulacak ürün adı. Yalnızca başka bir malzemeden elde edilenlerde (yumurta sarısı) boştur.
        public static string? QueryFor(string ingredient) => RuleFor(ingredient)?.Query;

        /// Ürün bu malzemeyse paketini verir.
        public static Pack? Match(string ingredient, string product)
        {
            if (RuleFor(ingredient) is not { } rule || IngredientCatalog.ClassifyCached(ingredient).Head is not { } head) return null;
            var tokens = TurkishText.Tokens(Noise.Replace(TurkishText.Fold(product), " "));

            foreach (var phrase in rule.Phrases)
            {
                for (var at = 0; at + phrase.Length <= tokens.Count; at++)
                {
                    if (!phrase.Select((w, k) => TurkishText.SameWord(tokens[at + k], w)).All(x => x)) continue;
                    var rest = tokens.Take(at).Concat(tokens.Skip(at + phrase.Length)).ToList();
                    if (rest.Any(rule.Blocked.Contains)) return null;

                    // Adında başka bir malzeme geçen ürün (domates salçası, limon suyu, cherry domates) bu malzeme değildir.
                    var own = IngredientCatalog.FindInText(string.Join(' ', phrase)).Append(head).Select(i => i.Name).ToHashSet();
                    if (IngredientCatalog.FindInText(string.Join(' ', tokens)).Any(i => !own.Contains(i.Name))) return null;
                    return PackOf(product, head);
                }
            }
            return null;
        }

        public static Pack? PackOf(string product, CatalogItem head)
        {
            var text = Regex.Replace(TurkishText.Fold(product), @"(?<=\d),(?=\d)", ".");
            double N(Group g) => double.Parse(g.Value, CultureInfo.InvariantCulture);
            Pack? Of(double amount, string unit) => UnitConverter.ToGrams(amount, unit, head) is { } g and >= 1 and <= 30_000 ? new Pack(g, false) : null;

            var count = Count.Match(text);
            if (head.Name == "Yumurta") return count.Success ? Of(N(count.Groups[1]), "adet") : null;
            if (Multi.Match(text) is { Success: true } m) return Of(N(m.Groups[1]) * N(m.Groups[2]), m.Groups[3].Value);
            if (MultiReverse.Match(text) is { Success: true } r) return Of(N(r.Groups[1]) * N(r.Groups[3]), r.Groups[2].Value);

            var sizes = Single.Matches(text);
            // "4'lü 200 ml" toplam mı, tek kutu mu belli değildir.
            if (sizes.Count > 1 || sizes.Count == 1 && count.Success) return null;
            if (sizes.Count == 1) return Of(N(sizes[0].Groups[1]), sizes[0].Groups[2].Value) is { } p
                ? p with { ByWeight = p.Grams == 1000 && head.Aisle is "Sebze" or "Meyve" && PackSizes.For(head).Unit == "tarti" } : null;
            if (count.Success) return head.PieceGrams > 0 ? Of(N(count.Groups[1]), "adet") : null;

            return Bare.Match(text).Value switch
            {
                "kg" or "kilogram" => new Pack(1000, true),
                "adet" when head.PieceGrams > 0 => Of(1, "adet"),
                "demet" or "bag" => Of(1, "demet"),
                "" when head.Aisle is "Sebze" or "Meyve" && !text.Any(char.IsDigit) => PackSizes.For(head) switch
                {
                    (_, "tarti") => new Pack(1000, true),
                    var (amount, unit) => Of(amount, unit)
                },
                _ => null
            };
        }

        /// Her markette bu malzeme için tek ürün seçer: alışılmış pakete yakın olanların kilosu en ucuz olanı.
        public static List<(StoreProduct Product, Pack Pack)> Pick(string ingredient, IEnumerable<StoreProduct> products)
        {
            var found = products.Where(p => p.Price > 0).Select(p => (Product: p, Pack: Match(ingredient, p.Name)!)).Where(x => x.Pack != null).ToList();
            if (found.Count == 0) return found;

            decimal PerKg((StoreProduct Product, Pack Pack) x) => x.Product.Price / (decimal)x.Pack.Grams * 1000;
            var middle = found.Select(PerKg).Order().ElementAt(found.Count / 2);
            var head = IngredientCatalog.ClassifyCached(ingredient).Head!;
            var (amount, unit) = PackSizes.For(head);
            var usual = unit == "tarti" ? 1000 : UnitConverter.ToGrams(amount, unit, head) ?? 1000;

            return found.Where(x => PerKg(x) >= middle / 3 && PerKg(x) <= middle * 3).GroupBy(x => x.Product.Market)
                .Select(g => g.OrderBy(x => x.Pack.ByWeight || x.Pack.Grams >= usual * 0.4 && x.Pack.Grams <= usual * 2 ? 0 : 1).ThenBy(PerKg).First())
                .ToList();
        }
    }

    public static class MarketNames
    {
        private static readonly (string Key, string Name)[] Known =
        {
            ("a101", "A101"), ("bim", "BİM"), ("carrefour", "CarrefourSA"), ("hakmar", "Hakmar"), ("migros", "Migros"), ("sok", "ŞOK"),
            ("tarimkredi", "Tarım Kredi"), ("koop", "Tarım Kredi")
        };

        /// "BIM", "sok_market", "Tarım Kredi Koop." gibi yazımları tek ada çevirir. Tanınmayan satıcı alınmaz.
        public static string? Of(string? value)
        {
            var words = Regex.Split(TurkishText.Fold(value?.Replace('I', 'i')), @"[^a-z0-9]+").Where(w => w.Length > 0).ToList();
            var joined = string.Concat(words);
            foreach (var (key, name) in Known)
                if (joined == key || words.Contains(key) || key.Length > 4 && joined.Contains(key) || key == "a101" && joined.StartsWith(key)) return name;
            return null;
        }
    }
}
