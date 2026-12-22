using AkilliYemekTarifOneriSistemi.Domain;
using AkilliYemekTarifOneriSistemi.Models;
using AkilliYemekTarifOneriSistemi.Services.Implementations;
using Microsoft.EntityFrameworkCore;

namespace AkilliYemekTarifOneriSistemi.Data.Seed
{
    public static class DemoRecipes
    {
        // başlık|açıklama|kategori|öğünler|pişirme|hazırlık|porsiyon|zorluk|görsel|malzemeler|adımlar
        private const string Data = """
Menemen|Bol domatesli, yumurtası akışkan kalan klasik menemen.|Kahvaltı|breakfast|15|5|2|Kolay||Domates:3 adet,Biber:4 adet,Yumurta:3 adet,Zeytinyağı:1 yemek kaşığı,Tuz:0.5 çay kaşığı|Biberleri doğrayıp zeytinyağında yumuşat.>Rendelenmiş domatesi ekle, suyunu çekene kadar pişir.>Yumurtaları kır, karıştırıp kıvamına gelince ocaktan al.
Sucuklu yumurta|Tavada kızaran sucuğun üstüne göz yumurta.|Kahvaltı|breakfast|10|3|2|Kolay||Sucuk:100 g,Yumurta:3 adet,Domates:1 adet|Dilimlenmiş sucuğu yağsız tavada arkalı önlü kızart.>Yumurtaları kır, kapağı kapatıp beyazı pişene kadar beklet.>Domatesle servis et.
Peynirli omlet|Kaşarlı, yumuşak omlet ve yanında yeşillik.|Kahvaltı|breakfast|10|5|1|Kolay||Yumurta:3 adet,Kaşar peyniri:30 g,Süt:2 yemek kaşığı,Tereyağı:1 tatlı kaşığı,Marul:50 g,Domates:0.5 adet|Yumurta ve sütü çırp.>Tereyağını erit, karışımı dök ve kenarları toplanınca kaşarı serp.>Katlayıp yeşillikle servis et.
Muzlu yulaf kasesi|Sabaha hazır, pişirme istemeyen yulaf.|Kahvaltı|breakfast,snack|1|5|1|Kolay||Yulaf ezmesi:50 g,Süt:200 ml,Muz:1 adet,Ceviz:15 g,Bal:1 tatlı kaşığı|Yulafı sütle karıştırıp en az 15 dakika beklet.>Üzerine muz, ceviz ve bal ekle.
Avokadolu nohutlu ekmek|Nohut ezmeli, limonlu ve doyurucu.|Kahvaltı|breakfast,lunch|5|10|2|Kolay||Ekmek:4 dilim,Avokado:1 adet,Haşlanmış nohut:120 g,Limon suyu:1 yemek kaşığı,Zeytinyağı:1 yemek kaşığı,Pul biber:1 tutam|Nohutu limon suyu ve zeytinyağıyla ez.>Ekmekleri kızart, ezmeyi ve avokadoyu üzerine yay.>Pul biber serp.
Lorlu maydanozlu omlet|Protein oranı yüksek, glutensiz kahvaltı.|Kahvaltı|breakfast|10|5|1|Kolay||Yumurta:2 adet,Lor peyniri:80 g,Maydanoz:15 g,Zeytinyağı:1 tatlı kaşığı,Domates:1 adet|Yumurtaları lor ve maydanozla karıştır.>Zeytinyağında arkalı önlü pişir.>Domatesle servis et.
Mercimek çorbası|Süzme kırmızı mercimek, üzerine salçalı yağ.|Çorba|lunch,dinner|30|10|4|Kolay||Kırmızı mercimek:250 g,Soğan:1 adet,Havuç:1 adet,Domates salçası:1 yemek kaşığı,Zeytinyağı:2 yemek kaşığı,Kimyon:1 çay kaşığı,Tuz:1 çay kaşığı,Su:1500 ml|Soğan ve havucu zeytinyağında kavur, salçayı ekle.>Mercimek ve suyu ekleyip yumuşayana kadar pişir.>Blenderdan geçir, tuz ve kimyonla tatlandır.
Sebzeli bulgur pilavı|Domatesli, biberli tane tane bulgur.|Ana yemek|lunch,dinner|20|10|4|Kolay||Bulgur:300 g,Soğan:1 adet,Biber:3 adet,Domates:2 adet,Domates salçası:1 yemek kaşığı,Zeytinyağı:3 yemek kaşığı,Tuz:1 çay kaşığı,Su:600 ml|Soğan ve biberi zeytinyağında kavur.>Salça ve domatesi ekle, ardından bulguru karıştır.>Suyu ekle, kısık ateşte suyunu çekince dinlendir.
Zeytinyağlı enginar|Bezelye ve havuçlu, soğuk servis edilen zeytinyağlı.|Zeytinyağlı|lunch|35|15|4|Orta||Enginar:4 adet,Bezelye:200 g,Havuç:2 adet,Patates:1 adet,Limon suyu:3 yemek kaşığı,Zeytinyağı:5 yemek kaşığı,Dereotu:10 g|Enginarları limonlu suda beklet.>Doğranmış sebzeleri enginarların içine yerleştir.>Zeytinyağı ve bir bardak suyla kısık ateşte pişir, dereotuyla soğuk servis et.
Etli nohut yemeği|Uzun pişmiş, salçalı nohut ve kuşbaşı.|Ana yemek|lunch,dinner|60|15|4|Orta||Nohut:250 g,Kuşbaşı et:250 g,Soğan:1 adet,Domates salçası:1 yemek kaşığı,Ayçiçek yağı:2 yemek kaşığı,Tuz:1 çay kaşığı|Nohutu bir gece suda beklet.>Eti ve soğanı kavur, salçayı ekle.>Nohut ve sıcak suyla düdüklüde yumuşayana kadar pişir.
Zeytinyağlı kuru fasulye|Etsiz, domatesli kuru fasulye.|Ana yemek|lunch,dinner|60|10|4|Orta||Kuru fasulye:300 g,Soğan:1 adet,Domates salçası:2 yemek kaşığı,Biber:2 adet,Zeytinyağı:3 yemek kaşığı,Tuz:1 çay kaşığı|Fasulyeyi bir gece suda beklet, haşla.>Soğan ve biberi zeytinyağında kavur, salçayı ekle.>Fasulyeyi ekleyip kısık ateşte pişir.
Tavuk sote|Biberli, domatesli, tavada hızlı tavuk.|Ana yemek|lunch,dinner|25|10|3|Kolay||Tavuk göğsü:500 g,Kapya biber:1 adet,Biber:3 adet,Domates:2 adet,Soğan:1 adet,Zeytinyağı:2 yemek kaşığı,Kekik:1 çay kaşığı|Tavuğu yüksek ateşte suyunu çekene kadar sotele.>Soğan ve biberleri ekle.>Domatesi ve kekiği ekleyip 10 dakika daha pişir.
Kıymalı makarna|Domates soslu, bol kıymalı makarna.|Makarna|lunch,dinner|25|10|4|Kolay||Makarna:400 g,Dana kıyma:300 g,Soğan:1 adet,Domates püresi:300 g,Sarımsak:2 diş,Zeytinyağı:1 yemek kaşığı|Makarnayı tuzlu suda haşla.>Kıymayı soğan ve sarımsakla kavur, domates püresini ekle.>Sosu 10 dakika kaynatıp makarnayla karıştır.
Pesto soslu makarna|Maydanozlu, cevizli ev yapımı pesto.|Makarna|lunch,dinner|15|10|3|Kolay||Makarna:300 g,Maydanoz:50 g,Ceviz:40 g,Parmesan:30 g,Sarımsak:1 diş,Zeytinyağı:4 yemek kaşığı|Makarnayı haşla.>Maydanoz, ceviz, parmesan, sarımsak ve zeytinyağını blenderdan geçir.>Sıcak makarnayla karıştır.
Fırında somon|Brokoli yatağında limonlu somon.|Ana yemek|dinner,lunch|20|10|2|Kolay||Somon:400 g,Brokoli:300 g,Limon:1 adet,Zeytinyağı:2 yemek kaşığı,Tuz:0.5 çay kaşığı,Karabiber:0.5 çay kaşığı|Fırını 200 dereceye ısıt.>Brokoliyi tepsiye yay, somonu üzerine koy, yağ ve limon gezdir.>20 dakika pişir.
Fırında tavuk but|Patatesli, kekikli fırın tavuk.|Ana yemek|dinner|50|15|4|Kolay||Tavuk but:800 g,Patates:4 adet,Havuç:2 adet,Zeytinyağı:3 yemek kaşığı,Kekik:2 çay kaşığı,Tuz:1 çay kaşığı|Sebzeleri iri doğra.>Tavuk ve sebzeleri yağ ve baharatla harmanla.>200 derecede üzeri kızarana kadar 50 dakika pişir.
Etli güveç|Sebzeli, ağır ateşte pişmiş dana eti.|Ana yemek|dinner|75|20|4|Orta||Dana eti:500 g,Patlıcan:1 adet,Patates:2 adet,Domates:3 adet,Biber:3 adet,Soğan:1 adet,Zeytinyağı:3 yemek kaşığı|Eti mühürle.>Sebzeleri iri doğrayıp etle güvece yerleştir.>Bir bardak suyla 180 derecede et yumuşayana kadar pişir.
Tavuklu wok|Renkli biberler ve soya soslu tavuk.|Ana yemek|dinner,lunch|15|15|3|Kolay||Tavuk göğsü:400 g,Kapya biber:2 adet,Dolmalık biber:1 adet,Soğan:1 adet,Mantar:150 g,Soya sosu:3 yemek kaşığı,Ayçiçek yağı:2 yemek kaşığı|Tavuğu ince şerit kesip yüksek ateşte pişir.>Sebzeleri ekle, diri kalacak şekilde sotele.>Soya sosunu ekleyip bir dakika çevir.
Fırında sebzeli graten|Kabak ve patatesli, üzeri kızarmış kaşar.|Ana yemek|dinner|40|15|4|Orta||Kabak:2 adet,Patates:3 adet,Krema:200 ml,Kaşar peyniri:120 g,Sarımsak:2 diş,Tuz:1 çay kaşığı|Sebzeleri ince dilimle ve kaba diz.>Krema ve sarımsağı karıştırıp üzerine dök.>Kaşarı serp, 190 derecede 40 dakika pişir.
Tavuk salatası|Izgara tavuklu, limonlu doyurucu salata.|Salata|lunch,dinner|15|10|2|Kolay||Tavuk göğsü:300 g,Marul:150 g,Kapya biber:1 adet,Salatalık:1 adet,Mısır:80 g,Zeytinyağı:2 yemek kaşığı,Limon suyu:2 yemek kaşığı|Tavuğu ızgarada pişirip doğra.>Sebzeleri doğrayıp tavukla karıştır.>Zeytinyağı ve limonla tatlandır.
Kinoalı nohut salatası|Vegan ve glutensiz, öğle için pratik.|Salata|lunch,dinner|15|10|3|Kolay||Kinoa:150 g,Haşlanmış nohut:250 g,Salatalık:1 adet,Domates:2 adet,Maydanoz:30 g,Zeytinyağı:3 yemek kaşığı,Limon suyu:3 yemek kaşığı|Kinoayı yıkayıp haşla ve soğut.>Sebzeleri doğra, nohutla karıştır.>Zeytinyağı ve limonla tatlandır.
Mantarlı tofu sote|Etsiz, protein ağırlıklı hızlı akşam yemeği.|Ana yemek|dinner,lunch|15|10|2|Kolay||Tofu:300 g,Mantar:250 g,Ispanak:150 g,Sarımsak:2 diş,Zeytinyağı:2 yemek kaşığı,Tuz:0.5 çay kaşığı|Tofuyu küp kesip kızart.>Mantarı ve sarımsağı ekle.>Son dakikada ıspanağı katıp sönünce ocaktan al.
Fırın sütlaç|Üzeri nar gibi kızarmış, fındıklı sütlaç.|Tatlı|snack|45|10|6|Orta||Süt:1000 ml,Pirinç:100 g,Şeker:120 g,Mısır nişastası:20 g,Yumurta sarısı:1 adet,Fındık:30 g|Pirinci haşla, sütü ekleyip kaynat.>Şeker ve nişastayı ekle, koyulaşınca kaselere paylaştır.>Yumurta sarısı sürüp fırında üzerini kızart, fındık serp.
İrmik helvası|Çam fıstıklı, tarçınlı irmik helvası.|Tatlı|snack|25|5|6|Kolay||İrmik:250 g,Tereyağı:100 g,Çam fıstığı:30 g,Şeker:200 g,Süt:500 ml,Tarçın:1 çay kaşığı|İrmiği tereyağı ve fıstıkla rengi dönene kadar kavur.>Şekerli sıcak sütü dikkatle ekle.>Demlendirip tarçınla servis et.
Elmalı cevizli yoğurt|Beş dakikalık ara öğün.|Atıştırmalık|snack,breakfast|1|5|1|Kolay||Yoğurt:200 g,Elma:1 adet,Ceviz:15 g,Tarçın:0.5 çay kaşığı|Elmayı küp doğra.>Yoğurt, ceviz ve tarçınla karıştır.
""";

        private static readonly string[] FormerPhotos =
        {
            "/uploads/recipes/3c9fb7cf-f559-4c8e-acef-b0b6b1383276.png",
            "/uploads/recipes/16df7c4d-8617-47f5-947b-ac347a9bbf8b.jfif",
            "/uploads/recipes/83c760e9-0596-4459-bdd0-70641186c727.jfif",
            "/uploads/recipes/063b0917-4058-42dc-91f1-ad7a02ef312c.jfif",
            "/uploads/recipes/10a10816-1c19-4505-85c5-afb46999adc5.jfif",
            "/uploads/recipes/730d1a0d-3c5c-4b28-a684-3a3689916a47.jfif",
            "/uploads/recipes/9aa53800-986b-4721-8fba-0e31dbb5bcb0.jfif",
            "/uploads/recipes/e0b0ef9c-f07a-4d1c-bef6-9106901d8673.jfif",
            "/uploads/recipes/2f805304-8418-409e-b96d-cb7b2b68fada.jfif",
            "/uploads/recipes/afa621c1-7cc9-4f2d-92c4-97082b511e48.jfif",
            "/uploads/recipes/3993b52b-32b5-4758-8a37-ed586f013049.jfif",
            "/uploads/recipes/1ae9b7f5-c09f-40f9-9018-5d9c7404a42a.jfif",
            "/uploads/recipes/d6a6d321-4294-4235-91aa-4d2f7fab9f7d.jfif",
            "/uploads/recipes/7816ecd6-8c09-4971-8463-00777f277599.jfif",
            "/uploads/recipes/7d387ff2-1571-4e42-aa18-e4dad17fa0f9.jfif",
            "/uploads/recipes/486434fc-fac4-4ea8-8594-8beb4df98b0f.jfif",
            "/uploads/recipes/b72af7a4-6d1a-439e-9b21-69b3e99e9f73.jfif",
            "/uploads/recipes/d577e6e9-9369-44c7-942d-2d0ba3cb71ed.jfif",
            "/uploads/recipes/4bac11e3-14e7-4fbe-9a04-0d6641bd49cf.jfif"
        };

        public static Task UseDrawingsAsync(ApplicationDbContext db) =>
            db.Recipes.Where(r => r.ImageUrl != null && FormerPhotos.Contains(r.ImageUrl))
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.ImageUrl, (string?)null));

        public static async Task AddAsync(ApplicationDbContext db)
        {
            var ingredients = (await db.Ingredients.ToListAsync())
                .GroupBy(i => TurkishText.Fold(i.Name)).ToDictionary(g => g.Key, g => g.First());
            var categories = (await db.Categories.ToListAsync()).GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.First());

            foreach (var line in Data.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var c = line.TrimEnd('\r').Split('|');
                if (!categories.TryGetValue(c[2], out var category)) categories[c[2]] = category = new Category { Name = c[2] };

                var recipe = new Recipe
                {
                    Title = c[0],
                    Name = c[0],
                    Description = c[1],
                    Category = category,
                    MealTags = c[3],
                    CookingTime = int.Parse(c[4]),
                    PreparationTimeMinutes = int.Parse(c[5]),
                    Servings = int.Parse(c[6]),
                    Difficulty = c[7],
                    ImageUrl = c[8].Length == 0 ? null : "/uploads/recipes/" + c[8],
                    Instructions = string.Join('\n', c[10].Split('>'))
                };

                foreach (var part in c[9].Split(','))
                {
                    var name = part[..part.IndexOf(':')];
                    var amount = part[(name.Length + 1)..].Split(' ', 2);
                    var key = TurkishText.Fold(name);
                    if (!ingredients.TryGetValue(key, out var ingredient))
                    {
                        ingredients[key] = ingredient = new Ingredient { Name = name };
                        ingredient.ApplyCatalog();
                    }
                    var ri = new RecipeIngredient { Ingredient = ingredient };
                    UnitConverter.TryParseQuantity(amount[0], out var q);
                    ri.SetAmount(q, amount[1], ingredient);
                    recipe.RecipeIngredients.Add(ri);
                }

                recipe.NutritionFacts = new NutritionFacts();
                NutritionService.Fill(recipe.NutritionFacts, recipe.RecipeIngredients);
                recipe.DietType = DietRules.BestLabel(recipe);
                db.Recipes.Add(recipe);
            }
            await db.SaveChangesAsync();
        }
    }
}
