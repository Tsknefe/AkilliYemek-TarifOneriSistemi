using System.Security.Cryptography;
using System.Text;
using AkilliYemekTarifOneriSistemi.Domain;

namespace AkilliYemekTarifOneriSistemi.Data.Seed
{
    /// Örnek tariflerin Wikimedia Commons fotoğrafları. Lisanslar yazar adının gösterilmesini ister, bu yüzden tarif sayfasında adı ve bağlantısı yazar.
    public sealed record RecipePhoto(string Recipe, string File, string Author, string License, string Focus)
    {
        public string Path => $"/images/tarif/{TurkishText.Fold(Recipe).Replace(' ', '-')}.jpg";
        public string Page => "https://commons.wikimedia.org/wiki/File:" + Uri.EscapeDataString(File.Replace(' ', '_'));

        public string LicenseUrl
        {
            get
            {
                if (License == "CC0") return "https://creativecommons.org/publicdomain/zero/1.0/deed.tr";
                var p = License.Split(' ');
                return $"https://creativecommons.org/licenses/{p[1].ToLowerInvariant()}/{p[2]}/deed.tr";
            }
        }

        /// Commons küçük resimleri dosya adının MD5 özetine göre klasörler.
        public string DownloadPath
        {
            get
            {
                var name = File.Replace(' ', '_');
                var hash = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(name)));
                var q = Uri.EscapeDataString(name);
                return $"wikipedia/commons/thumb/{hash[0]}/{hash[..2]}/{q}/960px-{q}";
            }
        }
    }

    public static class RecipePhotos
    {
        // tarif|Commons dosyası|yazar|lisans|kırpma odağı
        private const string Data = """
Menemen|Menemen in a sahan.jpg|E4024|CC BY-SA 4.0|50% 55%
Sucuklu yumurta|Pan with sucuklu yumurta.jpg|E4024|CC BY-SA 4.0|42% 50%
Peynirli omlet|Omelet With Fixings.jpg|Stripey the crab|CC BY-SA 3.0|55% 50%
Muzlu yulaf kasesi|Banana Oatmeal Breakfast Bowl (44302857265).jpg|Ella Olsson|CC BY 2.0|10% 50%
Avokadolu nohutlu ekmek|Avocado toast with sesame seeds.jpg|Jami430|CC BY-SA 4.0|50% 50%
Lorlu maydanozlu omlet|Omelette on a plate.jpg|Infrogmation of New Orleans|CC BY 2.0|50% 50%
Mercimek çorbası|Mercimek çorbası in Ankara, Turkey.jpg|E4024|CC BY-SA 4.0|50% 50%
Sebzeli bulgur pilavı|Bulgur pilavı (tel sehriyeli).jpg|E4024|CC BY-SA 4.0|50% 50%
Zeytinyağlı enginar|Zeytinyağlı enginar.jpg|E4024|CC BY-SA 4.0|50% 50%
Etli nohut yemeği|Nohut yahni.jpg|E4024|CC BY-SA 4.0|45% 50%
Zeytinyağlı kuru fasulye|Kuru fasulye plate.jpg|E4024|CC BY-SA 4.0|52% 50%
Tavuk sote|Healthy Chicken and Vegetables Stir Fry.jpg|FitTasteTic|CC BY-SA 2.0|48% 50%
Kıymalı makarna|Tagliatelle ragù bolognese 01.jpg|wordridden|CC BY 2.0|50% 50%
Pesto soslu makarna|Pesto Pasta (Unsplash).jpg|Eaters Collective|CC0|85% 50%
Fırında somon|Baked salmon with dill and lemon.jpg|MOs810|CC BY-SA 3.0|40% 60%
Fırında tavuk but|Roast Chicken Legs and Thighs (31196736704).jpg|Willis Lam|CC BY-SA 2.0|50% 60%
Etli güveç|Eggplant güveç (with veal).jpg|E4024|CC BY-SA 4.0|55% 30%
Tavuklu wok|Chicken and Vegetable Stir-Fry (15914100572).jpg|Yummy O Yummy|CC BY 2.0|50% 50%
Fırında sebzeli graten|Potato gratin (7620845914).jpg|pelican|CC BY-SA 2.0|50% 50%
Tavuk salatası|Grilled Chicken Fattoush Salad.jpg|TheCulinaryGeek|CC BY 2.0|50% 55%
Kinoalı nohut salatası|Summer Quinoa Salad (Vegan) (7475479352).jpg|Jennifer|CC BY 2.0|45% 50%
Mantarlı tofu sote|Tofu with spinach and mushrooms.JPG|BrokenSphere|CC BY-SA 3.0|50% 50%
Fırın sütlaç|Firinda sütlaç.jpg|Sandstein|CC BY-SA 3.0|50% 50%
İrmik helvası|Irmik helvasi.jpg|E4024|CC BY-SA 4.0|52% 45%
Elmalı cevizli yoğurt|Yoghurt met appelmoes en walnoten 2025.jpg|JopkeB|CC BY-SA 4.0|50% 40%
Çılbır|Çılbır - Cafe Rust 2025-03-31.jpg|Andy Li|CC0|36% 55%
Mıhlama|Muhlama.jpg|E4024|CC BY-SA 4.0|50% 50%
Ispanaklı gözleme|Gözleme.JPG|Maderibeyza|CC BY-SA 3.0|52% 50%
Sigara böreği|Sigara Böreği.JPG|CMoi|CC BY-SA 3.0|50% 50%
Ezogelin çorbası|20230430 Ezogelin çorbası.jpg|Basak|CC BY-SA 4.0|50% 50%
Yayla çorbası|Yayla çorbası.jpg|E4024|CC BY-SA 4.0|48% 50%
Domates çorbası|Domates çorbası.jpg|E4024|CC BY-SA 4.0|52% 50%
Tarhana çorbası|RK 1905 1680846 Tarhana-Suppe.jpg|Reinhard Kraasch|CC BY-SA 4.0|50% 50%
Şehriyeli tavuk çorbası|Tavuk + sehriye.jpg|E4024|CC BY-SA 4.0|40% 50%
Karnıyarık|Karnıyarık - Lunch at Yanyali Fehmi Lokantasi (6421044715).jpg|William Neuheisel|CC BY 2.0|55% 50%
İmam bayıldı|İmam bayıldı AvL.JPG|AlexanderVanLoon|CC BY-SA 4.0|48% 50%
Izgara köfte|Izgara köfte.jpg|E4024|CC BY-SA 4.0|75% 50%
Etli biber dolması|Etli biber dolması in a white plate.jpg|E4024|CC BY-SA 4.0|50% 50%
Hünkâr beğendi|Hunkarbegendi.jpg|Dogayali|CC BY-SA 3.0|48% 50%
Patlıcan musakka|Patatesli patlıcan oturtma.jpg|E4024|CC BY-SA 4.0|52% 50%
Lahmacun|Lahmacun.jpg|Rainer Zenz|CC BY-SA 3.0|50% 50%
Hamsi tava|Hamsi tava, roka, lemon and red onions.jpg|E4024|CC BY-SA 4.0|78% 50%
Fırında levrek|-2015-10-04 Oven Baked Sea Bass, Trimingham.JPG|Kolforn|CC BY-SA 4.0|48% 50%
Karides güveç|Karides güveç -2.jpg|E4024|CC BY-SA 4.0|52% 40%
Zeytinyağlı taze fasulye|Zeytinyağlı taze fasulye from Turkey.jpg|E4024|CC BY-SA 4.0|50% 50%
Barbunya pilaki|Barbunya pilaki from Turkey.jpg|E4024|CC BY-SA 4.0|50% 50%
Mücver|Mücver - Etci Kitchen 2025-09-22.jpg|Andy Li|CC0|52% 50%
Kısır|Kisir.jpg|Noumenon|CC BY-SA 3.0|50% 50%
Mercimek köftesi|Mercimekkoftesi.jpg|Ahzaryamed|CC BY-SA 4.0|50% 50%
Çoban salatası|Çoban Salad is a traditional Turkish salad 09.11.2026.jpg|Wiki leylek|CC BY 4.0|50% 65%
Cacık|Cacik-1.jpg|Rainer Zenz|CC BY-SA 3.0|50% 50%
Nohutlu pirinç pilavı|Cholay Chawal (Channa Biryani).JPG|Miansari66|CC0|38% 50%
Zeytinyağlı yaprak sarma|Vişneli Yaprak Sarma.jpg|Garrett Ziegler|CC BY-SA 4.0|42% 50%
Revani|Revani is a Turkish dessert.jpg|Wiki leylek|CC BY 4.0|50% 58%
Kabak tatlısı|Kabak dessert.jpg|E4024|CC BY-SA 4.0|50% 45%
Muzlu pankek|Homemade Banana Pancakes (Unsplash).jpg|Elli O.|CC0|48% 50%
Humus|Lebanon, Baalbek, Lebanese Hummus.jpg|Vyacheslav Argenberg|CC BY 4.0|52% 50%
Falafel|Falafel 3.JPG|Dr. Bernd Gross|CC BY-SA 3.0|58% 50%
Chili con carne|Chili con carne (4431800858).jpg|cyclonebill|CC BY-SA 2.0|50% 50%
Tavuklu köri|Chicken curry and rice in Turkey.jpg|E4024|CC BY-SA 4.0|50% 50%
Mantarlı risotto|Mushroom Risotto (4790048026).jpg|Katrin Gilger|CC BY-SA 2.0|50% 50%
Yunan salatası|Greece Food Horiatiki.JPG|Jpatokal|CC BY-SA 4.0|45% 50%
Ton balıklı salata|Tuna & Boiled Egg Caesar Salad.jpg|Sannidhishetty|CC BY-SA 4.0|50% 50%
Fırında makarna|Baked macaroni and cheese.jpg|Scott Veg|CC BY 2.0|46% 50%
Islak kek|Brownies stacked on a plate.jpg|Steph Laing|CC BY 2.0|50% 50%
""";

        public static readonly IReadOnlyList<RecipePhoto> All = Data.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('|')).Select(p => new RecipePhoto(p[0], p[1], p[2], p[3], p[4])).ToList();

        private static readonly Dictionary<string, RecipePhoto> ByPath = All.ToDictionary(p => p.Path);

        public static RecipePhoto? Of(string? url) => url != null && ByPath.TryGetValue(url, out var p) ? p : null;
    }
}
