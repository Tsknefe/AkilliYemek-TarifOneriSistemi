# Porsiyon

Evdeki malzemelere, beslenme hedefine ve alerjilere göre tarif öneren, haftalık yemek planı ve alışveriş listesi çıkaran uygulama. ASP.NET Core 10 (MVC ve API), EF Core, SQL Server ve Flutter ile yazıldı.

## Neler yapıyor

- **Tarif önerisi:** Eldeki malzeme, süre, porsiyon kalorisi, makrolar ve kullanıcının beğenilerine göre puanlar, puanın nedenini ve eksik malzemeleri gösterir.
- **Alerji ve beslenme kontrolü:** 12 alerjen grubu; vejetaryen, vegan, pesketaryen, glutensiz ve ketojenik beslenme. İçeriği doğrulanamayan tarifi önermez.
- **Haftalık plan:** 7 günü birlikte optimize eder. Günlük kaloriyi hedefe yaklaştırır, tekrarı azaltır, porsiyonu ayarlar. Haftada 2 balık, 3 kurubaklagil ve günde 25 g lif hedefler. İstenirse ucuz tarifleri öne alır.
- **Alışveriş listesi:** Malzemeleri kişi sayısına göre toplar, reyona göre sıralar. CSV ve PDF çıktısı verir.
- **Tarifler:** Türk ve dünya mutfağından 65 örnek tarif. Her birinde başlıklı ayrıntılı adımlar, süre sayaçları ve püf noktaları var. Metinler `Data/Seed/Tarifler` klasöründe.
- **Market fiyatları:** Kendi modülümüz (`MarketFiyatlari/`) market sayfalarını düzenli okur, elle giriş yoktur. Sepet tutarını, birden çok market varsa en ucuzunu ve iki markete bölmenin kazancını hesaplar. Sebze ve meyvede günlük hal fiyatını gösterir.
- **Gemini asistanı (isteğe bağlı):** "Domates ve yumurta var, 20 dakikam var" cümlesini aramaya çevirir, malzeme yerine ne kullanılacağını önerir. Her öneri kural motorundan geçer. Anahtar yoksa yerel ayrıştırıcı ve hazır ikame listesi çalışır.
- **İnternette fiyat arama (Gemini anahtarıyla):** Fiyat penceresindeki "İnternette ara" düğmesi, Google Arama destekli Gemini ile altı zincirin fiyatını kaynaklarıyla getirir. Google'ın koşulları gereği yanıt yalnızca arayan kullanıcıya gösterilir, kaydedilmez ve sepet hesabına girmez. Gemini 3 modellerinde bu özellik ücretli plan ister. **Kapalı gelir**, Yönetim sayfasındaki anahtarla açılır. Ayrı model seçmek için `Gemini:SearchModel` ayarını kullan.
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
MarketFiyatlari/                      Market sayfalarını okuyan bağımsız modül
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
- **Market fiyatları:** ŞOK'un herkese açık reyon sayfaları. Ayrıntısı aşağıda.
- **Besin değerleri:** USDA SR28. Kemik, kabuk ve çekirdek payı aynı veritabanındaki "refuse" alanından düşülür.

### Market fiyat modülü

`MarketFiyatlari` ayrı bir sınıf kitaplığıdır ve web projesinden bağımsızdır. Uygulama onu arka planda çalıştırır, okunan ürün adını `ProductMatcher` ile malzemeye ve pakete çevirir, emin olmadığı ürünü atlar.

- Kendini `PorsiyonBot` adıyla tanıtır, her okumadan önce `robots.txt` dosyasına bakar, sayfalar arasında 3 saniye bekler. Site reddederse durur ve bir gün denemez.
- Varsayılan olarak yalnızca ŞOK okunur. Aralık 2026'da bakıldığında Migros, A101 ve CarrefourSA kullanım koşulları otomatik veri toplamayı veya içeriğin izinsiz kullanılmasını yasaklıyordu, bu yüzden siteleri okunmaz.
- A101, BİM, CarrefourSA, Migros ve Tarım Kredi için `HepsiHalCrawler` hazırdır, [hepsihal.com](https://hepsihal.com/api-policy) açık API'sinden günlük fiyat alır. **Kapalı gelir:** satırların çoğu TÜBİTAK'ın marketfiyati.org.tr verisidir, orası yazılı izin ister ve HepsiHal kaynağın şartlarının ayrıca geçerli olduğunu belirtir. İzin alındıktan sonra `Prices:Market:HepsiHal=true` ile açılır.
- Yeni market eklemek için `IMarketCrawler` arayüzünü uygulayan bir sınıf yaz ve `Program.cs` içinde kaydet. Önce o sitenin koşullarının izin verdiğinden emin ol.

| Ayar (`Prices:Market:`) | Anlamı | Varsayılan |
| --- | --- | --- |
| `Enabled` | `false` okumayı kapatır | `true` |
| `RefreshHours` | Okumalar arası süre | 6 |
| `PauseSeconds` | Sayfalar arası bekleme | 3 |
| `MaxPagesPerAisle` | Reyon başına en çok sayfa | 25 |
| `HepsiHal` | Diğer zincirler, yazılı izin alındıktan sonra açılır | `false` |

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
