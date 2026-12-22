# Porsiyon

Evdeki malzemelere, beslenme hedefine ve alerjilere göre tarif öneren, haftalık yemek planı ve alışveriş listesi çıkaran uygulama. ASP.NET Core 10 (MVC ve API), EF Core, SQL Server ve Flutter ile yazıldı.

## Neler yapıyor

- **Tarif önerisi:** Eldeki malzeme, süre, porsiyon kalorisi, makrolar ve kullanıcının beğenilerine göre puanlar, puanın nedenini ve eksik malzemeleri gösterir.
- **Alerji ve beslenme kontrolü:** 12 alerjen grubu; vejetaryen, vegan, pesketaryen, glutensiz ve ketojenik beslenme. İçeriği doğrulanamayan tarifi önermez.
- **Haftalık plan:** 7 günü birlikte optimize eder. Günlük kaloriyi hedefe yaklaştırır, tekrarı azaltır, porsiyonu ayarlar. Haftada 2 balık, 3 kurubaklagil ve günde 25 g lif hedefler. İstenirse ucuz tarifleri öne alır.
- **Alışveriş listesi:** Malzemeleri kişi sayısına göre toplar, reyona göre sıralar. CSV ve PDF çıktısı verir.
- **Tarifler:** Türk ve dünya mutfağından 65 örnek tarif. Her birinde başlıklı ayrıntılı adımlar, süre sayaçları ve püf noktaları var. Metinler `Data/Seed/Tarifler` klasöründe.
- **Market fiyatları:** Tanımlanan kaynaktan kendiliğinden çekilir, elle giriş yoktur. En ucuz marketi ve iki markete bölmenin kazancını hesaplar. Sebze ve meyvede günlük hal fiyatını gösterir.
- **Gemini asistanı (isteğe bağlı):** "Domates ve yumurta var, 20 dakikam var" cümlesini aramaya çevirir, malzeme yerine ne kullanılacağını önerir. Her öneri kural motorundan geçer. Anahtar yoksa yerel ayrıştırıcı ve hazır ikame listesi çalışır.
- **Yönetim paneli:** Tarif, malzeme, alerjen onayı ve destek mesajları.
- **Mobil uygulama:** Aynı API'yi kullanan Flutter uygulaması (`mobile/`).

## Çalıştırma

### Visual Studio veya dotnet CLI

.NET 10 SDK ve SQL Server LocalDB gerekir.

```bash
cd AkilliYemekTarifOneriSistemi
dotnet user-secrets set "Admin:Email" "sen@ornek.com"
dotnet user-secrets set "Admin:Password" "GucluBirSifre1"
dotnet user-secrets set "Gemini:ApiKey" "ANAHTARIN"
dotnet run --launch-profile http
```

Site `http://localhost:5065`, API belgesi `http://localhost:5065/swagger` adresinde açılır. Geliştirme ortamında migration'lar otomatik uygulanır. Var olan veritabanını yükseltmeden önce yedek al.

SQL Server olmadan denemek için:

```bash
dotnet run --launch-profile http -- --Database:Provider=Sqlite --ConnectionStrings:DefaultConnection="Data Source=porsiyon.db"
```

SQLite seçeneği yalnızca deneme içindir, migration kullanmaz.

### Docker

```bash
cp .env.example .env   # değerleri doldur
docker compose up --build
```

### Mobil

Flutter 3.35 veya üstü gerekir. İlk kurulumda platform klasörlerini üreten betiği çalıştır:

```powershell
cd mobile
./kur.ps1        # macOS ve Linux: ./kur.sh
flutter run
```

Android emülatörü bilgisayardaki sunucuya `10.0.2.2:5065` üzerinden kendiliğinden bağlanır. Gerçek telefon için sunucuyu ağa aç ve adresi ver:

```bash
dotnet run --launch-profile http -- --urls http://0.0.0.0:5065
flutter run --dart-define=API_URL=http://BILGISAYARIN_IP_ADRESI:5065
```

Yayına çıkarken API'yi HTTPS üzerinden sun.

## Yapı

```text
AkilliYemekTarifOneriSistemi/
  Domain/        Saf kurallar: malzeme kataloğu, alerji ve diyet, birim, puanlama, planlayıcı
  Services/      Veritabanı ve dış servisler (Ai/ altında Gemini)
  Controllers/   Web, Admin ve Api (api/v1)
  Views/         Razor sayfaları
AkilliYemekTarifOneriSistemi.Tests/   Birim ve uçtan uca API testleri
mobile/                               Flutter uygulaması
```

## Öneri nasıl hesaplanıyor

1. Alerjisi veya beslenme biçimi nedeniyle uygun olmayan ve doğrulanamayan tarifler elenir.
2. Malzeme seçildiyse en az biri eşleşmeyen tarifler elenir. Tuz, yağ ve baharat eksik sayılmaz.
3. Kalan ölçütlerin ağırlıklı ortalaması alınır: malzeme 0,60, kalori 0,20, makro 0,15, beğeni 0,15, süre 0,10. Kullanılmayan ölçütün ağırlığı diğerlerine dağılır. Ana malzemenin eksiği küçük malzemenin eksiğinden ağırdır; kapya yerine yeşil biber gibi yakın malzeme kısmen sayılır.
4. Birbirine çok benzeyen tarifler listede seyreltilir.

Haftalık planda aynı puanlar benzetimli tavlama ile kullanılır; günlük kalori sapması, tekrar, porsiyon değişikliği, eksik balık ve baklagil, düşük lif ve tek öğünde kullanılan malzeme cezalandırılır. Plandan değiştirilen veya çıkarılan tarif sonraki planlarda geriler.

## Dış kaynaklar

- **Fotoğraflar:** İlk açılışta 65 örnek tarifin fotoğrafı Wikimedia Commons'tan `wwwroot/images/tarif` klasörüne iner. Yazar ve lisans bilgisi `RecipePhotos.cs` dosyasında ve sitedeki Kaynaklar sayfasındadır. `Photos:Download=false` indirmeyi kapatır.
- **Hal fiyatları:** İzmir Büyükşehir Belediyesi açık veri servisi, CC BY 4.0.
- **Market fiyatları:** `Prices:Market` altında tanımlanan servis. Ayrıntısı aşağıda.
- **Besin değerleri:** USDA SR28. Kemik, kabuk ve çekirdek payı aynı veritabanındaki "refuse" alanından düşülür.

### Market fiyat kaynağını bağlama

JSON yanıt veren herhangi bir ürün arama servisi kod değiştirmeden bağlanır. Anahtarı ve adresi `dotnet user-secrets` ile ver, depoya yazma. Kullanacağın servisin verisini uygulamanda göstermene izin verdiğinden emin ol.

| Ayar (`Prices:Market:`) | Anlamı | Varsayılan |
| --- | --- | --- |
| `Url` | Arama adresi. `{q}` yerine malzeme adı gelir | boş (kapalı) |
| `Body` | POST isteyen servislerde JSON gövde, içinde `{q}` | boş |
| `KeyHeader`, `Key` | Anahtarın başlığı ve değeri | `Authorization`, boş |
| `Items` | Ürün listesinin yanıttaki yeri, örneğin `data.items` | yanıtın kendisi |
| `Name` | Ürün adı. Paket ayrı alandaysa `name,size` | `name` |
| `Offers` | Ürünün içinde market market fiyat listesi varsa onun yeri | boş |
| `Market`, `Price`, `Date` | Market adı, fiyat ve fiyat tarihi | `market`, `price`, boş |
| `Label`, `Link` | Sayfada görünecek kaynak adı ve bağlantısı | boş |
| `RefreshHours`, `PauseSeconds`, `DailyLimit` | Yenileme aralığı, istekler arası bekleme, günlük istek sınırı | 6, 1, 600 |

Arka plan görevi tariflerde geçen bütün malzemeleri bu aralıkla yeniler. Alışveriş listesi açıldığında o listedeki süresi geçmiş fiyatlar öne alınır. Ürün adından malzemeyi ve paketi `ProductMatcher` çözer, emin olmadığı ürünü atlar. 14 günden eski fiyat kullanılmaz.

## Sınırlar

- Besin değerleri yaklaşıktır. Sucuk, kaşar, yufka gibi USDA'da karşılığı olmayan yerel ürünlerin değeri tahminidir. Pişirme kaybı ve marka farkı hesaba katılmaz.
- Alerjen bilgisi malzeme adına dayanır. Paketli ürünlerde etiketi kontrol etmek gerekir.
- Uygulama tıbbi tavsiye vermez.

## Test

```bash
dotnet test
cd mobile && flutter test
```

## Lisans

MIT. Sofia Sans ve Bricolage Grotesque yazı tipleri SIL Open Font License ile dağıtılır.
