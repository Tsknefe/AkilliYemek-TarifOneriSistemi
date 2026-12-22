using System.Globalization;

namespace AkilliYemekTarifOneriSistemi.Domain
{
    public sealed record CatalogItem(
        string Name,
        IReadOnlyList<string[]> Aliases,
        string English,
        string Aisle,
        FoodSource Source,
        Allergen Allergens,
        double Kcal,
        double Protein,
        double Fat,
        double Carbs,
        double Fiber,
        double Sugar,
        double Density,
        double? PieceGrams,
        double Edible = 1)
    {
        public bool IsPantry =>
            Aisle == "Baharat" || Name is "Tuz" or "Su" or "Zeytinyağı" or "Ayçiçek yağı";
    }

    public sealed record ClassifiedIngredient(
        CatalogItem? Head,
        IReadOnlyList<CatalogItem> Matches,
        FoodSource Source,
        Allergen Allergens,
        bool IsCertain);

    public static class IngredientCatalog
    {
        // ad;takma adlar;ingilizce;reyon;kaynak;alerjen;kcal;protein;yağ;karb;lif;şeker;yoğunluk;adet gramı (yenen kısmın 100 gramı; çoğu USDA SR28 ile karşılaştırıldı)
        private const string Data = """
Domates;;tomato;Sebze;Plant;;18;0.9;0.2;3.9;1.2;2.6;1;130
Cherry domates;çeri domates;cherry tomato;Sebze;Plant;;18;0.9;0.2;3.9;1.2;2.6;1;17
Salatalık;hıyar;cucumber;Sebze;Plant;;15;0.7;0.1;3.6;0.5;1.7;1;120
Soğan;kuru soğan;onion;Sebze;Plant;;40;1.1;0.1;9.3;1.7;4.2;1;120
Taze soğan;yeşil soğan;spring onion;Sebze;Plant;;32;1.8;0.2;7.3;2.6;2.3;1;15
Sarımsak;;garlic;Sebze;Plant;;149;6.4;0.5;33;2.1;1;1;4
Patates;;potato;Sebze;Plant;;77;2;0.1;17;2.2;0.8;1;170
Tatlı patates;;sweet potato;Sebze;Plant;;86;1.6;0.1;20;3;4.2;1;200
Havuç;;carrot;Sebze;Plant;;41;0.9;0.2;9.6;2.8;4.7;1;70
Biber;yeşil biber,sivri biber,çarliston biber;green pepper;Sebze;Plant;;20;0.9;0.2;4.6;1.7;2.4;1;30
Kapya biber;kırmızı biber,köz biber;red pepper;Sebze;Plant;;31;1;0.3;6;2.1;4.2;1;110
Dolmalık biber;;bell pepper;Sebze;Plant;;20;0.9;0.2;4.6;1.7;2.4;1;90
Patlıcan;;eggplant;Sebze;Plant;;25;1;0.2;5.9;3;3.5;1;250
Kabak;sakız kabağı;zucchini;Sebze;Plant;;17;1.2;0.3;3.1;1;2.5;1;200
Balkabağı;bal kabağı;pumpkin;Sebze;Plant;;26;1;0.1;6.5;0.5;2.8;1;
Ispanak;;spinach;Sebze;Plant;;23;2.9;0.4;3.6;2.2;0.4;1;
Pazı;;chard;Sebze;Plant;;19;1.8;0.2;3.7;1.6;1.1;1;
Semizotu;;purslane;Sebze;Plant;;20;2;0.4;3.4;1.5;0;1;
Marul;kıvırcık,göbek marul;lettuce;Sebze;Plant;;15;1.4;0.2;2.9;1.3;0.8;1;300
Roka;;arugula;Sebze;Plant;;25;2.6;0.7;3.7;1.6;2;1;
Maydanoz;;parsley;Sebze;Plant;;36;3;0.8;6.3;3.3;0.9;1;
Dereotu;;dill;Sebze;Plant;;43;3.5;1.1;7;2.1;0;1;
Taze nane;;fresh mint;Sebze;Plant;;44;3.3;0.7;8.4;6.8;0;1;
Brokoli;;broccoli;Sebze;Plant;;34;2.8;0.4;6.6;2.6;1.7;1;400
Karnabahar;;cauliflower;Sebze;Plant;;25;1.9;0.3;5;2;1.9;1;600
Lahana;beyaz lahana,kırmızı lahana;cabbage;Sebze;Plant;;25;1.3;0.1;5.8;2.5;3.2;1;900
Pırasa;;leek;Sebze;Plant;;61;1.5;0.3;14;1.8;3.9;1;120
Kereviz;;celeriac;Sebze;Plant;Celery;42;1.5;0.3;9.2;1.8;1.6;1;400
Enginar;;artichoke;Sebze;Plant;;47;3.3;0.2;10.5;5.4;1;1;120
Bamya;;okra;Sebze;Plant;;33;1.9;0.2;7.5;3.2;1.5;1;
Bezelye;;peas;Sebze;Plant;;81;5.4;0.4;14.5;5.7;5.7;1;
Taze fasulye;yeşil fasulye;green beans;Sebze;Plant;;31;1.8;0.2;7;2.7;3.3;1;
Barbunya;;borlotti beans;Bakliyat;Plant;;335;23;1.2;60;25;2;0.8;
Mantar;;mushroom;Sebze;Plant;;22;3.1;0.3;3.3;1;2;1;18
Mısır;;corn;Sebze;Plant;;86;3.3;1.4;19;2.7;6.3;1;
Turp;;radish;Sebze;Plant;;16;0.7;0.1;3.4;1.6;1.9;1;30
Pancar;;beet;Sebze;Plant;;43;1.6;0.2;9.6;2.8;6.8;1;120
Zeytin;siyah zeytin,yeşil zeytin;olive;Kahvaltılık;Plant;;145;1;15;4;3.3;0.5;1;4
Asma yaprağı;yaprak;vine leaves;Sebze;Plant;;93;5.6;2.1;17;11;6.3;1;4
Avokado;;avocado;Meyve;Plant;;160;2;14.7;8.5;6.7;0.7;1;200
Limon;;lemon;Meyve;Plant;;29;1.1;0.3;9.3;2.8;2.5;1;100
Limon suyu;;lemon juice;Meyve;Plant;;22;0.4;0.2;6.9;0.3;2.5;1.02;
Elma;;apple;Meyve;Plant;;52;0.3;0.2;14;2.4;10;1;190
Muz;;banana;Meyve;Plant;;89;1.1;0.3;23;2.6;12;1;180
Portakal;;orange;Meyve;Plant;;47;0.9;0.1;12;2.4;9.4;1;180
Portakal suyu;;orange juice;Meyve;Plant;;45;0.7;0.2;10.4;0.2;8.4;1.04;
Çilek;;strawberry;Meyve;Plant;;32;0.7;0.3;7.7;2;4.9;1;15
Üzüm;;grape;Meyve;Plant;;69;0.7;0.2;18;0.9;15;1;5
Kuru üzüm;kuş üzümü;raisin;Kuruyemiş;Plant;Sulphite;299;3.1;0.5;79;3.7;59;0.65;
Kuru kayısı;gün kurusu;dried apricot;Kuruyemiş;Plant;Sulphite;241;3.4;0.5;63;7.3;53;0.7;8
Kayısı;;apricot;Meyve;Plant;;48;1.4;0.4;11;2;9.2;1;35
Şeftali;;peach;Meyve;Plant;;39;0.9;0.3;9.5;1.5;8.4;1;150
Armut;;pear;Meyve;Plant;;57;0.4;0.1;15;3.1;9.8;1;195
Ayva;;quince;Meyve;Plant;;57;0.4;0.1;15;1.9;12;1;250
Kavun;;melon;Meyve;Plant;;34;0.8;0.2;8.2;0.9;7.9;1;
Karpuz;;watermelon;Meyve;Plant;;30;0.6;0.2;7.6;0.4;6.2;1;
Nar;;pomegranate;Meyve;Plant;;83;1.7;1.2;19;4;14;1;250
Hurma;;date;Kuruyemiş;Plant;;282;2.5;0.4;75;8;63.4;1;12
Ananas;;pineapple;Meyve;Plant;;50;0.5;0.1;13;1.4;9.9;1;
Dana kıyma;kıyma,köftelik kıyma;ground beef;Et;Meat;;254;17;20;0;0;0;1;
Dana eti;dana,et,kuşbaşı et,kuşbaşı,biftek,bonfile,antrikot;beef;Et;Meat;;128;21.8;4.5;0.2;0;0;1;
Kuzu eti;kuzu,kuzu kuşbaşı,pirzola;lamb;Et;Meat;;230;17.9;17.1;0;0;0;1;
Tavuk göğsü;tavuk göğüs;chicken breast;Et;Meat;;120;22.5;2.6;0;0;0;1;200
Tavuk but;tavuk baget,tavuk budu;chicken thigh;Et;Meat;;214;16.4;15.9;0.2;0;0;1;150
Tavuk;piliç,bütün tavuk;chicken;Et;Meat;;215;18.6;15.1;0;0;0;1;1300
Hindi eti;hindi,hindi göğsü;turkey;Et;Meat;;125;22;3.5;0;0;0;1;
Sucuk;;turkish sausage;Et;Meat;;420;20;37;2;0;0;1;
Pastırma;;pastrami;Et;Meat;;240;30;12;2;0;0;1;
Sosis;;sausage;Et;Meat;Gluten+Milk+Soy;290;12;25;4;0;1;1;45
Salam;;salami;Et;Meat;Gluten+Milk+Soy;250;14;20;3;0;1;1;
Jambon;;ham;Et;Meat;Gluten+Milk+Soy;145;21;6;1.5;0;1;1;
Ciğer;;liver;Et;Meat;;135;20;3.6;3.9;0;0;1;
Tavuk suyu;et suyu,kemik suyu;broth;Temel;Meat;;7;1.1;0.2;0;0;0;1;
Bulyon;et bulyon,tavuk bulyon;bouillon;Temel;Meat;Gluten+Celery;200;10;12;15;0;3;1;10
Somon;;salmon;Balık;Seafood;Fish;208;20;13;0;0;0;1;
Ton balığı;;tuna;Balık;Seafood;Fish;198;29.1;8.2;0;0;0;1;
Hamsi;;anchovy;Balık;Seafood;Fish;131;20;4.8;0;0;0;1;10
Levrek;;sea bass;Balık;Seafood;Fish;97;18.4;2;0;0;0;1;300
Çipura;;sea bream;Balık;Seafood;Fish;115;19;4;0;0;0;1;300
Balık;palamut,uskumru,istavrit,mezgit,sardalya,alabalık,lüfer,ançüez;fish;Balık;Seafood;Fish;130;20;5;0;0;0;1;
Karides;;shrimp;Balık;Seafood;Shellfish;71;13.6;1;0.9;0;0;1;8
Kalamar;;squid;Balık;Seafood;Shellfish;92;15.6;1.4;3.1;0;0;1;
Midye;ahtapot,istiridye,yengeç,ıstakoz;mussel;Balık;Seafood;Shellfish;86;12;2.2;3.7;0;0;1;
Yumurta;;egg;Kahvaltılık;Egg;Egg;143;12.6;9.5;0.7;0;0.4;1.03;58
Yumurta akı;;egg white;Kahvaltılık;Egg;Egg;52;11;0.2;0.7;0;0.7;1.03;33
Yumurta sarısı;;egg yolk;Kahvaltılık;Egg;Egg;322;16;27;3.6;0;0.6;1.03;18
Süt;inek sütü,keçi sütü;milk;Süt;Dairy;Milk;61;3.2;3.3;4.8;0;5;1.03;
Süt tozu;;milk powder;Süt;Dairy;Milk;496;26;27;38;0;38;0.5;
Yoğurt;süzme yoğurt;yogurt;Süt;Dairy;Milk;61;3.5;3.3;4.7;0;4.7;1.03;
Ayran;kefir;ayran;Süt;Dairy;Milk;37;1.8;2;2.8;0;2.8;1.03;
Beyaz peynir;peynir,feta peyniri,ezine peyniri;white cheese;Süt;Dairy;Milk;264;14;21;4;0;4;1;
Kaşar peyniri;kaşar,rendelenmiş kaşar,cheddar;kashar cheese;Süt;Dairy;Milk;370;25;29;1.5;0;0.5;1;
Mozzarella;dil peyniri,örgü peyniri,çeçil peyniri;mozzarella;Süt;Dairy;Milk;300;22.2;22.4;2.2;0;1;1;
Parmesan;;parmesan;Süt;Dairy;Milk;420;36;28;4;0;1;1;
Lor peyniri;lor,çökelek;curd cheese;Süt;Dairy;Milk;110;12;5;4;0;3;1;
Krem peynir;;cream cheese;Süt;Dairy;Milk;350;6.2;34.4;5.5;0;3.8;1;
Labne;;labneh;Süt;Dairy;Milk;200;6;18;4;0;4;1;
Tulum peyniri;hellim,otlu peynir,rokfor;tulum cheese;Süt;Dairy;Milk;350;23;28;2;0;1;1;
Tereyağı;;butter;Süt;Dairy;Milk;717;0.9;81;0.1;0;0.1;0.95;
Krema;sıvı krema,süt kreması;cream;Süt;Dairy;Milk;340;2.8;36.1;2.7;0;2.9;1;
Kaymak;;clotted cream;Süt;Dairy;Milk;580;2;63;3;0;3;1;
Dondurma;;ice cream;Süt;Dairy;Milk+Egg;207;3.5;11;24;0.7;21;0.6;
Badem sütü;;almond milk;Diğer;Plant;TreeNut;15;0.6;1.2;0.3;0.2;0;1;
Soya sütü;;soy milk;Diğer;Plant;Soy;43;3.3;1.8;4;0.5;3;1.03;
Yulaf sütü;;oat milk;Diğer;Plant;Gluten;46;1;1.5;7;0.8;4;1.03;
Hindistan cevizi sütü;;coconut milk;Diğer;Plant;;197;2;21;3;0;2;1;
Pirinç;baldo pirinç;rice;Bakliyat;Plant;;360;6.6;0.6;79;1;0.1;0.85;
Bulgur;köftelik bulgur,pilavlık bulgur;bulgur;Bakliyat;Plant;Gluten;342;12;1.3;76;12.5;0.4;0.75;
Kinoa;;quinoa;Bakliyat;Plant;;368;14;6;64;7;0;0.75;
Karabuğday;;buckwheat;Bakliyat;Plant;;343;13;3.4;72;10;0;0.75;
Mercimek;kırmızı mercimek,yeşil mercimek,sarı mercimek;lentil;Bakliyat;Plant;;352;25;1.1;63;11;2;0.85;
Nohut;;chickpea;Bakliyat;Plant;;378;20.5;6;63;12.2;10.7;0.8;
Haşlanmış nohut;konserve nohut;cooked chickpea;Bakliyat;Plant;;164;8.9;2.6;27;7.6;4.8;0.75;
Kuru fasulye;fasulye;white beans;Bakliyat;Plant;;333;23;0.9;60;15;2.1;0.8;
Börülce;;black eyed peas;Bakliyat;Plant;;336;24;1.3;60;11;7;0.8;
Makarna;spagetti,penne,lazanya,fettuccine,noodle;pasta;Bakliyat;Plant;Gluten;371;13;1.5;75;3.2;2.7;0.45;
Şehriye;arpa şehriye,tel şehriye;vermicelli;Bakliyat;Plant;Gluten;371;13;1.5;75;3.2;2.7;0.75;
Erişte;;noodles with egg;Bakliyat;Egg;Gluten+Egg;384;14;4.4;71;3.3;1.9;0.45;
Kuskus;;couscous;Bakliyat;Plant;Gluten;376;13;0.6;77;5;0;0.8;
İrmik;;semolina;Bakliyat;Plant;Gluten;360;13;1;73;3.9;0;0.75;
Yulaf;yulaf ezmesi;oat;Kahvaltılık;Plant;Gluten;379;13;6.5;68;10;1;0.4;
Un;buğday unu,tam buğday unu;wheat flour;Temel;Plant;Gluten;364;10;1;76;2.7;0.3;0.55;
Buğday;aşurelik buğday,arpa,çavdar,siyez;wheat;Bakliyat;Plant;Gluten;340;12;2;72;12;0.4;0.8;
Gluten;;gluten;Diğer;Plant;Gluten;370;75;1.9;14;0.6;0;0.6;
Mısır unu;;corn flour;Temel;Plant;;362;8.1;3.6;76.9;7.3;0.6;0.55;
Pirinç unu;;rice flour;Temel;Plant;;366;6;1.4;80;2.4;0.1;0.6;
Nohut unu;;chickpea flour;Temel;Plant;;387;22;6.7;58;11;11;0.45;
Badem unu;;almond flour;Temel;Plant;TreeNut;600;21;53;20;11;4;0.45;
Karabuğday unu;;buckwheat flour;Temel;Plant;;335;13;3.1;71;10;2.6;0.55;
Mısır nişastası;patates nişastası;corn starch;Temel;Plant;;381;0.3;0.1;91;0.9;0;0.6;
Nişasta;buğday nişastası;starch;Temel;Plant;Gluten;381;0.3;0.1;91;0.9;0;0.6;
Galeta unu;;breadcrumbs;Temel;Plant;Gluten;395;13;5;72;4.5;6;0.45;
Ekmek;tam buğday ekmeği,somun,bazlama,lavaş,pide,simit;bread;Fırın;Plant;Gluten;272;10.8;2.4;51.9;2.2;4.6;0.3;250
Yufka;;phyllo;Fırın;Plant;Gluten;299;7.1;6;52.6;1.9;0.2;0.5;150
Milföy hamuru;milföy;puff pastry;Fırın;Plant;Gluten+Milk;551;7.3;38.1;45.1;1.5;0.7;1;50
Tarhana;;tarhana;Bakliyat;Dairy;Gluten+Milk;340;13;4;62;4;5;0.6;
Bisküvi;;biscuit;Fırın;Plant;Gluten+Milk+Egg+Soy;450;7;16;70;2;22;0.5;6
Kabartma tozu;karbonat;baking powder;Temel;Plant;;53;0;0;28;0.2;0;0.9;10
Maya;kuru maya,yaş maya;yeast;Temel;Plant;;325;40;7.6;41;27;0;0.6;
Zeytinyağı;zeytin yağı;olive oil;Temel;Plant;;884;0;100;0;0;0;0.91;
Ayçiçek yağı;sıvı yağ,sıvıyağ,yağ,mısır yağı,kanola yağı;sunflower oil;Temel;Plant;;884;0;100;0;0;0;0.92;
Hindistan cevizi yağı;;coconut oil;Temel;Plant;;892;0;99;0;0;0;0.92;
Margarin;;margarine;Süt;Plant;Milk;717;0.2;80;0.7;0;0;0.95;
Domates salçası;salça;tomato paste;Temel;Plant;;82;4.3;0.5;19;4.1;12;1.1;
Biber salçası;;pepper paste;Temel;Plant;;95;4;1.5;18;4;10;1.1;
Domates püresi;domates sosu,rendelenmiş domates;tomato puree;Temel;Plant;;38;1.6;0.2;9;1.9;4.8;1.03;
Şeker;toz şeker,esmer şeker,pudra şekeri;sugar;Temel;Plant;;387;0;0;100;0;100;0.85;4
Bal;;honey;Kahvaltılık;Honey;;304;0.3;0;82;0.2;82;1.42;
Pekmez;;molasses;Kahvaltılık;Plant;;290;1;0.1;72;0;65;1.35;
Reçel;;jam;Kahvaltılık;Plant;;278;0.4;0.1;68.9;1.1;48.5;1.3;
Tahin;;tahini;Kahvaltılık;Plant;Sesame;595;17;54;21;9;0.5;1;
Susam;;sesame;Kuruyemiş;Plant;Sesame;573;18;50;23;12;0.3;0.6;
Ceviz;ceviz içi;walnut;Kuruyemiş;Plant;TreeNut;654;15;65;14;6.7;2.6;0.5;5
Fındık;;hazelnut;Kuruyemiş;Plant;TreeNut;628;15;61;17;9.7;4.3;0.6;1
Badem;;almond;Kuruyemiş;Plant;TreeNut;579;21;50;22;12.5;4.4;0.6;1
Antep fıstığı;;pistachio;Kuruyemiş;Plant;TreeNut;560;20;45;28;10;7.7;0.6;
Yer fıstığı;fıstık ezmesi;peanut;Kuruyemiş;Plant;Peanut;567;26;49;16;8.5;4.7;0.6;
Fıstık;;nut;Kuruyemiş;Plant;Peanut+TreeNut;565;23;47;22;9;6;0.6;
Kaju;;cashew;Kuruyemiş;Plant;TreeNut;553;18;44;30;3.3;5.9;0.6;
Çam fıstığı;dolmalık fıstık;pine nut;Kuruyemiş;Plant;TreeNut;673;14;68;13;3.7;3.6;0.6;
Hindistan cevizi;;coconut;Kuruyemiş;Plant;;660;6.9;65;24;16;7;0.35;
Chia tohumu;chia;chia seed;Kuruyemiş;Plant;;486;17;31;42;34;0;0.7;
Çikolata;bitter çikolata,sütlü çikolata,damla çikolata;chocolate;Diğer;Dairy;Milk+Soy;546;5;31;61;7;48;0.7;
Kakao;;cocoa;Temel;Plant;;228;20;14;58;37;2;0.45;
Vanilya;vanilin;vanilla;Baharat;Plant;;387;0;0;99;0;97;0.8;5
Jelatin;;gelatin;Diğer;Gelatin;;335;85;0.1;0;0;0;0.7;
Tofu;;tofu;Diğer;Plant;Soy;76;8;4.8;1.9;0.3;0.6;1;
Soya sosu;;soy sauce;Diğer;Plant;Soy+Gluten;53;8;0.6;4.9;0.8;0.4;1.15;
Mayonez;;mayonnaise;Diğer;Egg;Egg+Mustard;680;1;75;0.6;0;0.6;0.95;
Ketçap;;ketchup;Diğer;Plant;;101;1;0.1;27;0.3;21;1.1;
Hardal;;mustard;Diğer;Plant;Mustard;60;3.7;3.3;5.8;4;0.9;1;
Sirke;elma sirkesi,üzüm sirkesi;vinegar;Temel;Plant;Sulphite;18;0;0;0;0;0;1;
Nar ekşisi;;pomegranate molasses;Temel;Plant;Sulphite;280;0;0;70;0;50;1.3;
Turşu;kornişon;pickle;Diğer;Plant;Sulphite;11;0.3;0.2;2.3;1.2;1;1;
Tuz;kaya tuzu;salt;Temel;Plant;;0;0;0;0;0;0;1.2;
Su;;water;Temel;Plant;;0;0;0;0;0;0;1;
Karabiber;;black pepper;Baharat;Plant;;251;10;3.3;64;25;0.6;0.5;
Pul biber;;chili flakes;Baharat;Plant;;318;12;17.3;56.6;27.2;10.3;0.45;
Toz biber;kırmızı toz biber,tatlı toz biber;paprika;Baharat;Plant;;282;14;13;54;35;10;0.45;
Kimyon;;cumin;Baharat;Plant;;375;18;22;44;11;2.3;0.45;
Kekik;;thyme;Baharat;Plant;;276;9;7.4;64;37;1.7;0.3;
Nane;kuru nane;dried mint;Baharat;Plant;;285;20;6;52;30;0;0.3;
Tarçın;;cinnamon;Baharat;Plant;;247;4;1.2;81;53;2.2;0.5;3
Zerdeçal;;turmeric;Baharat;Plant;;312;9.7;3.3;67;23;3.2;0.5;
Zencefil;;ginger;Baharat;Plant;;80;1.8;0.8;18;2;1.7;0.7;15
Defne yaprağı;;bay leaf;Baharat;Plant;;313;7.6;8.4;75;26;0;0.3;0.2
Sumak;;sumac;Baharat;Plant;;240;5;10;60;30;0;0.45;
Yenibahar;karanfil,muskat,köri,biberiye,fesleğen,safran,çörek otu,sarımsak tozu,baharat;allspice;Baharat;Plant;;300;8;9;65;25;2;0.4;
""";

        // Satın alınan ağırlığın yenen kısmı: kabuk, kemik, çekirdek ve sap çıkınca kalan oran (USDA SR28 "refuse" alanı)
        private const string EdibleShares = """
Domates .91,Cherry domates .98,Salatalık .97,Soğan .90,Taze soğan .96,Sarımsak .87,Patates .75,Tatlı patates .72,Havuç .89,
Biber .82,Kapya biber .82,Dolmalık biber .82,Patlıcan .81,Kabak .95,Balkabağı .70,Ispanak .72,Pazı .92,Semizotu .76,Marul .64,Roka .60,
Maydanoz .95,Dereotu .59,Taze nane .41,Brokoli .61,Lahana .80,Kereviz .86,Bamya .86,Taze fasulye .88,Mantar .97,Turp .90,Pancar .67,
Avokado .74,Limon .53,Elma .90,Muz .64,Portakal .73,Çilek .94,Üzüm .96,Kayısı .93,Şeftali .96,Armut .90,Ayva .61,Kavun .51,Karpuz .52,
Nar .56,Ananas .51,Hurma .90,Tavuk but .73,Tavuk .68,Yumurta .88,Zencefil .93
""";

        private static readonly Dictionary<string, double> Edible = EdibleShares.Replace("\r", "").Replace("\n", "").Split(',')
            .Select(x => x.Trim()).ToDictionary(x => x[..x.LastIndexOf(' ')], x => double.Parse(x[(x.LastIndexOf(' ') + 1)..], CultureInfo.InvariantCulture));

        private static readonly HashSet<string> Descriptors = new()
        {
            "taze", "kuru", "kurutulmus", "dogranmis", "rendelenmis", "rende", "orta", "boy", "buyuk", "kucuk", "yesil", "kirmizi",
            "siyah", "beyaz", "sari", "mor", "organik", "toz", "tane", "ince", "kalin", "haslanmis", "konserve", "tam", "yagli", "yagsiz",
            "yarim", "light", "ev", "yapimi", "iri", "ufak", "ezilmis", "cekilmis", "dilim", "dilimlenmis", "kemiksiz", "derisiz", "ile", "ve",
            "veya", "sade", "suzme", "koy", "donmus", "kaynar", "ilik", "soguk", "sicak", "file", "yari", "olgun", "az", "tuzlu", "tuzsuz",
            "laktozsuz", "sekersiz", "glutensiz", "demet", "dis", "adet", "eti", "suzulmus", "pismis", "cig", "kup", "jullyen", "kiyilmis",
            "ayiklanmis", "yikanmis", "dovulmus", "kavrulmus", "taneleri", "ici", "kabugu", "bebek", "gobek", "tatli", "aci"
        };

        public static readonly IReadOnlyList<CatalogItem> Items = Parse();

        private static readonly List<(string[] Tokens, CatalogItem Item)> Index = Items
            .SelectMany(i => i.Aliases.Select(a => (Tokens: a, Item: i)))
            .OrderByDescending(x => x.Tokens.Length)
            .ThenByDescending(x => x.Tokens.Sum(t => t.Length))
            .ToList();

        private static List<CatalogItem> Parse()
        {
            var list = new List<CatalogItem>();
            foreach (var raw in Data.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var c = raw.TrimEnd('\r').Split(';');
                double N(int i) => double.Parse(c[i], CultureInfo.InvariantCulture);

                var allergens = c[5].Split('+', StringSplitOptions.RemoveEmptyEntries)
                    .Aggregate(Allergen.None, (acc, x) => acc | Enum.Parse<Allergen>(x));
                var aliases = c[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Prepend(c[0])
                    .Select(a => TurkishText.Tokens(a).ToArray())
                    .ToList();

                list.Add(new CatalogItem(c[0], aliases, c[2], c[3], Enum.Parse<FoodSource>(c[4]), allergens,
                    N(6), N(7), N(8), N(9), N(10), N(11), N(12),
                    c.Length > 13 && c[13].Trim().Length > 0 ? N(13) : null, Edible.GetValueOrDefault(c[0], 1)));
            }
            return list;
        }

        public static ClassifiedIngredient Classify(string? name)
        {
            var tokens = TurkishText.Tokens(name);
            var found = MatchTokens(tokens, out var used);

            var leftovers = tokens.Where((t, i) => !used[i] && !Descriptors.Contains(t)).ToList();
            var allergens = found.Aggregate(Allergen.None, (acc, x) => acc | x.Item.Allergens);
            if (tokens.Contains("glutensiz")) allergens &= ~Allergen.Gluten;

            var source = found.Count == 0 ? FoodSource.Unknown : found.Max(x => x.Item.Source);
            var ordered = found.OrderBy(x => x.Position).Select(x => x.Item).ToList();

            return new ClassifiedIngredient(
                ordered.LastOrDefault(),
                ordered,
                source,
                allergens,
                found.Count > 0 && leftovers.Count == 0);
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ClassifiedIngredient> Cache = new();

        public static ClassifiedIngredient ClassifyCached(string? name)
        {
            var key = name ?? "";
            if (Cache.TryGetValue(key, out var hit)) return hit;
            var result = Classify(key);
            if (Cache.Count < 5000) Cache[key] = result;
            return result;
        }

        public static List<CatalogItem> FindInText(string? text)
        {
            var tokens = TurkishText.Tokens(text);
            return MatchTokens(tokens, out _).OrderBy(x => x.Position).Select(x => x.Item).Distinct().ToList();
        }

        public static CatalogItem? FindByEnglish(string? english)
        {
            var key = TurkishText.Fold(english);
            return key.Length == 0 ? null : Items.FirstOrDefault(i => i.English == key);
        }

        private static List<(int Position, CatalogItem Item)> MatchTokens(List<string> tokens, out bool[] used)
        {
            used = new bool[tokens.Count];
            var found = new List<(int, CatalogItem)>();

            foreach (var (alias, item) in Index)
            {
                for (var start = 0; start + alias.Length <= tokens.Count; start++)
                {
                    var ok = true;
                    for (var k = 0; k < alias.Length && ok; k++)
                        ok = !used[start + k] && TurkishText.SameWord(tokens[start + k], alias[k]);
                    if (!ok) continue;

                    for (var k = 0; k < alias.Length; k++) used[start + k] = true;
                    found.Add((start, item));
                }
            }
            return found;
        }
    }
}
