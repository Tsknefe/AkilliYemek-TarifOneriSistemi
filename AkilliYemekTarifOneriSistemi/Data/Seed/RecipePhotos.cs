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
""";

        public static readonly IReadOnlyList<RecipePhoto> All = Data.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('|')).Select(p => new RecipePhoto(p[0], p[1], p[2], p[3], p[4])).ToList();

        private static readonly Dictionary<string, RecipePhoto> ByPath = All.ToDictionary(p => p.Path);

        public static RecipePhoto? Of(string? url) => url != null && ByPath.TryGetValue(url, out var p) ? p : null;
    }
}
