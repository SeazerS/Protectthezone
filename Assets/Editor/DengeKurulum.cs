using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// oyun dengesi tek yerden: burayı değiştir, Oyun > Denge > Uygula. Buradaki sayılar ORTA; kolay / zor çarpanları Script/Zorluk.cs
public static class DengeKurulum
{
    public const float ZorlukSabiti = 1.0f;

    const string ZombiKlasoru = "Assets/Prefab/Zombies/";
    const string TabloYolu = "Assets/Data/Denge_Tablosu.txt";
    static readonly string[] Sahneler = { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" };
    // Şehir: zombi üç yönden (batı, kuzey, doğu) tek kapıya geliyor, Karantina'da tek yönden. 13.11 gece jeneratörler 11 m'ye yaklaştı;
    // bu çarpanlarla bot iki haritada aynı dalgaya ulaşıyor (ORTA usta Şehir 4 / Karantina 3-5, ZOR usta 3 / 2-3), değiştirilmedi
    static readonly float[] SahneDogumCarpani = { 1.1f, 1f };
    // 20.11: Şehir 0.6 -> 0.5 (ORTA üçüncü kez bitirilemedi)
    static readonly float[] SahneHasarCarpani = { 0.5f, 1f };

    class Zombi { public string prefab, ad; public float can, hasar, bomba; public float enErken; public Zombi(string p, string a, float c, float h, float b = 0f, float e = 0f) { prefab = p; ad = a; can = c; hasar = h; bomba = b; enErken = e; } }
    // hasar: savunmaya HER VURUŞTA (04.11 akşam: zombi savunmaya varınca ölmüyor, öldürülene kadar ~1.8 sn'de bir vuruyor; dalga çarpanı ~0.5)
    static readonly Zombi[] Zombiler =
    {
        new Zombi("Girlscout T Masuyama",   "Izci kiz (ciglik + kosu)", 80,   0.06f),
        new Zombi("Zombiegirl W Kurniawan", "Kadin (hizli yurur)",      100,  0.08f),
        new Zombi("copzombie_l_actisdato",  "Polis",                    120,  0.08f),
        new Zombi("Warzombie F Pedroso",    "Asker (dayanikli, bombaci)", 160,  0.10f),
        new Zombi("Parasite L Starkie",     "Parazit (kosucu)",         300,  0.12f, 0f, 0.2f),
        // dev tek bombada ölmesin: 5. dalgada ~2170 can, iki bomba + ateş; savunmaya ulaşırsa %15 (%25'te 4-5. dalga duvardı)
        new Zombi("Pumpkinhulk L Shaw",     "Balkabagi dev",            1500, 0.15f, 850f, 0.4f),
    };
    const string BossAdi = "CELLAT";
    // 14.11 gece: kullanıcı "boss çok kolay ölüyor" -> can 6000 -> 12000, yumruk 0.05 -> 0.035 (iki kat uzun yaşıyor), bomba 450 -> 600;
    // dört evre (%75 yaralanır + sürü, %50 öfke, %25 son güç) ve yaralandıktan sonra düzenli çağrı (BossZombi, sayılar Zorluk.cs)
    // 14.11 sabah: 12000 ile ORTA bitirilemedi (5. dalgada mermi / bomba bitti) -> 11000, duzenli cagri 30 -> 35 sn
    static readonly Zombi Boss = new Zombi("enes_baba", "CELLAT (boss, 1.6 sn'de bir yumruk)", 11000, 0.035f, 600f);
    // bu kadar hasar birikince üst gövde savrulur (eskiden 350: 12000 canda 34 kez duraksıyordu)
    const float BossDarbeEsigi = 800f;
    // asker (bombacı) ve izci kız (çığlık + koşu): 14.11 gece biraz güçlendi
    const float AskerEsik = 0.6f, AskerKosu = 2.6f, IzciEsik = 0.65f, IzciKosu = 2.7f;

    class Silah { public string ad; public float guc; public int sarjor, baslangic, kutu, azami; public Silah(string a, float g, int s, int b, int k, int z) { ad = a; guc = g; sarjor = s; baslangic = b; kutu = k; azami = z; } }
    static readonly Silah[] Silahlar =
    {
        new Silah("Keles",   20f,  30, 150, 60, 300),
        new Silah("Pompali", 25f,  6,  18,  6,  36),
        new Silah("Magnum",  60f,  6,  18,  15, 48),
        new Silah("Sniper",  160f, 5,  10,  5,  25),
    };
    const int BaslangicSaglikKiti = 1, BaslangicBomba = 2, AzamiSaglikKiti = 3, AzamiBomba = 5;
    const float GeceCan = 1.15f, GeceHiz = 1.10f;

    // balta (5. silah, mermisiz): darbe hasarları Script/Silahlar/Balta.cs'te (sol tık 34, sağ tık 95 (18.11'e kadar 110), kafa x1.6 / x2); buradaki çarpan hepsine,
    // iri çarpanı bombayla ölen dev + bossa; zorluk çarpanı Script/Zorluk.cs. 11.11 sim: balta ateşli silahlardan zayıf, geç dalgayı tek başına taşımıyor
    const string BaltaYolu = "Assets/Resources/Balta.prefab";
    const float BaltaHasarCarpani = 1.0f, BaltaIriCarpani = 0.6f;
    // balta canı: her isabette azalır, 0'da kırılır (seçilemez); 14.11 gece: ONARIM YOK (kutu onarımı 0), can TEKRAR OYNA'da taşınır,
    // yıprandıkça her isabette kırılma şansı (kirilmaSansi x (1 - can)^2, ağır darbe x1.25, zorluk çarpanı Zorluk.baltaKirilma)
    // 14.11 sabah: kullanıcı "kutu alırken balta azıcık can alsın" -> %5
    // 16.11: kullanıcı "sağ tık vuruşunda giden can azalsın, sol tık da ona göre" -> ağır 4 -> 2.5, hafif 2 -> 1.5
    // 19.11: kullanıcı "balta oyunda hiç kırılmayacak": aşınma hafif 1.5 -> 3.5, ağır 2.5 -> 6, ek zombi 1 -> 1.5, duvar 3 -> 4, kırılma şansı 0.06 -> 0.08
    // (~28 sol tık / 16 sağ tık; önce 66 / 40)
    const float BaltaCan = 100f, BaltaHafifAsinma = 3.5f, BaltaAgirAsinma = 6f, BaltaEkHedefAsinma = 1.5f, BaltaDuvarAsinma = 4f, BaltaEsyaAsinma = 1f, BaltaKutuOnarimi = 0.05f, BaltaKirilmaSansi = 0.08f;
    // haritada aynı anda en fazla bu kadar mermi kutusu (MermiPoint.maxBoxCount; eskiden Şehir 3 / Karantina 4: mermi hiç bitmiyordu;
    // 14.11 gece 2 ile ORTA bitirilemedi -> 3)
    const int MermiKutuSayisi = 3;

    class Asama
    {
        public int[] adet;
        public float aralik;
        public int grup, sinir;
        public float can, hiz, hasar;
        public float mermiAralik, kutuCarpani; public int saglikAralik; public float iyilesme; public int bombaAralik;
        public bool boss; public float bossOran = 1f; public string ad, duyuru;
        // bu dalgadaki bossun canı / savunmaya yumruk hasarı çarpanı (zorluk çarpanları ayrıca)
        public float bossCan = 1f, bossHasar = 1f;
        public bool karartma;
    }
    // dalgalar: adı, zombi sayıları, kit oranı, kutu aralıkları. 04.11 akşam: ZOR bile rahat geçildi -> bu ORTA eski ZOR'dan ağır;
    // hasar çarpanı artık VURUŞ BAŞINA (zombi savunmada kalıp öldürülene kadar vuruyor), o yüzden ~0.5
    static readonly Asama[] Asamalar =
    {
        // 14.11: kutu araliklari ~2 kat (mermi 14-10 -> 26-18, kit 27-20 -> 45-32, bomba 31-17 -> 48-28): kullanici "alinca hemen cikiyor" dedi;
        // sure alindiktan sonra baslar, ikmal hatti (B) hasarliysa yavas akar (SavunmaNoktasi.IkmalHizi)
        // 14.11 gece: kullanici ORTA Karantina'yi "cok kolay" bitirdi -> zombi 18/26/29/35/34 -> 20/28/34/43/47, dogum daha sik, ayni anda
        // daha cok; mermi kutusu 2'ye indi (MermiKutuSayisi) ve araliklar 32-24 sn, kutu icerigi 0.85-1.25, kit 56-40, bomba 60-36
        // 14.11 sabah: 2 kutu / 32-22 sn ile ORTA bitirilemedi (5. dalgada pompali ve bomba bitti) -> 3 kutu, mermi 30-20 sn, icerik
        // 0.9-1.45, son dalga 47 -> 46, boss 11000; kaba butce (Arac_14_11_zorlastirma\butce.py) ikmal / can 1.5 -> 2.2, son dalga 1.2 -> 1.8
        new Asama { ad = "İLK TEMAS", adet = new[] { 10, 4, 5, 1, 0, 0 }, aralik = 3.6f, grup = 1, sinir = 14, can = 1.10f, hiz = 1.04f, hasar = 0.47f,
                    mermiAralik = 30f, kutuCarpani = 0.90f, saglikAralik = 56, iyilesme = 0.14f, bombaAralik = 60,
                    duyuru = "Sürü yaklaşıyor - savunma hattını tut" },
        new Asama { ad = "KARANTİNA İHLALİ", adet = new[] { 9, 7, 7, 4, 1, 0 }, aralik = 3.0f, grup = 1, sinir = 17, can = 1.20f, hiz = 1.08f, hasar = 0.50f,
                    mermiAralik = 28f, kutuCarpani = 1.00f, saglikAralik = 52, iyilesme = 0.14f, bombaAralik = 54,
                    duyuru = "Daha kalabalıklar ve daha hızlılar" },
        new Asama { ad = "PARAZİT SALGINI", adet = new[] { 9, 8, 8, 6, 3, 0 }, aralik = 4.4f, grup = 2, sinir = 20, can = 1.30f, hiz = 1.11f, hasar = 0.53f,
                    mermiAralik = 26f, kutuCarpani = 1.10f, saglikAralik = 48, iyilesme = 0.15f, bombaAralik = 48,
                    duyuru = "Yeni tehdit: Parazitler - çok hızlı koşarlar" },
        new Asama { ad = "KIZIL ALARM", adet = new[] { 9, 10, 9, 8, 5, 2 }, aralik = 3.8f, grup = 2, sinir = 23, can = 1.38f, hiz = 1.14f, hasar = 0.56f,
                    mermiAralik = 24f, kutuCarpani = 1.30f, saglikAralik = 44, iyilesme = 0.15f, bombaAralik = 42,
                    duyuru = "Yeni tehdit: Balkabağı dev - el bombası kullan" },
        // 23.11: son dalga her seviyede duvardi (sim: 1-4. dalga %100, 5. dalga ORTA beceri 1.4'te %26); boss cani x0.9, sinir 26 -> 24
        new Asama { ad = "SON SAVUNMA", adet = new[] { 10, 10, 9, 8, 6, 3 }, aralik = 3.2f, grup = 2, sinir = 24, can = 1.45f, hiz = 1.17f, hasar = 0.60f,
                    mermiAralik = 20f, kutuCarpani = 1.45f, saglikAralik = 40, iyilesme = 0.17f, bombaAralik = 32,
                    boss = true, bossOran = 1f, bossCan = 0.9f, duyuru = "SON DALGA: " + BossAdi + " geliyor!" },
    };
    // ŞEHİR MERKEZİ = BÖLÜM 2 (14.11 sabah): Karantina temizlenince açılır, kendi kurgusu: 6 dalga, polis / gölge / asker / dev temalı,
    // 3. dalga KARARTMA (şebeke çöker, fener), son dalgada boss sürünün yarısı doğunca gelir (sürüyle birlikte). Dosyalar Assets/Data/Sehir_1..6
    // 17.11 (kullanıcı: "ORTA'yı bitirmekte zorlandım; 6 aşama ve zorluk dereceleri çok ince tasarlanmalı"): kayıtta Şehir ORTA en ileri dalga 5
    // (6. dalgaya hiç girilmedi), Karantina ORTA 3 zafer, Karantina ZOR 1 zafer. Bütçe modeli (Arac_17_11_denge\butce2.py) iki haritayı yaklaşık
    // eşit gösteriyor, yani Şehir'in ek sürtünmesi (üç yön, yağmur / karartma, polis yeleği, bombacı askerler, dev jeneratör çubuğunu en hızlı eritir)
    // sayılarda görünmüyor -> Şehir ORTA'nın 4-6. dalgası hafifletildi, ikmal eğrisi yükseltildi, boss sürünün %80'i doğunca geliyor.
    // Her dalganın görevi (ORTA, tasarım hedefi: ilk denemede geçme şansı yaklaşık 95 / 90 / 80 / 70 / 55 / 40, bir dalga en çok 3 denemede):
    //   1 KARŞILAMA   alışma: az zombi, bol mermi        2 ÇEVİK KUVVET  yelekli polis: kafaya vur (12 -> 10 polis, yelek ek can sayılır)
    //   3 KARARTMA    görüş sınavı: fener, gölge kadın   4 KAYIP DEVRİYE bombacı askerler: pimi çekeni uzaktan vur (12 -> 10 asker, parazit 4 -> 3)
    //   5 KIZIL YAĞMUR ilk devler (3 -> 2 dev, parazit 5 -> 4, ikmal x1.45): bomba ve nişan kararı
    //   6 SON DURAK   boss + sürü: boss sürünün %50'si yerine %80'i doğunca (kalan 9 zombi), dev 3, ikmal en yüksek (18.11: 38 zombi, dev 2, yumruk x0.75, boss kuzeyin ortasından 145 m)
    // ORTA ikmal / can oranı (butce2.py): eski 4.9 / 2.5 / 2.8 / 2.6 / 2.0 / 2.0 -> yeni 4.9 / 2.6 / 2.8 / 2.7 / 2.5 / 2.3 (Karantina ORTA 5.3 / 2.6 / 2.5 / 2.2 / 2.0)
    static readonly Asama[] SehirAsamalari =
    {
        new Asama { ad = "KARŞILAMA", adet = new[] { 8, 5, 6, 2, 0, 0 }, aralik = 3.4f, grup = 1, sinir = 14, can = 1.10f, hiz = 1.04f, hasar = 0.47f,
                    mermiAralik = 30f, kutuCarpani = 0.90f, saglikAralik = 56, iyilesme = 0.14f, bombaAralik = 60,
                    duyuru = "Şehir sessiz değil - üç yönden geliyorlar" },
        new Asama { ad = "ÇEVİK KUVVET", adet = new[] { 4, 8, 10, 4, 0, 0 }, aralik = 3.0f, grup = 1, sinir = 17, can = 1.18f, hiz = 1.07f, hasar = 0.50f,
                    mermiAralik = 28f, kutuCarpani = 1.00f, saglikAralik = 52, iyilesme = 0.14f, bombaAralik = 54,
                    duyuru = "Zırhlı polisler: kafaya ya da kol / bacağa vur" },
        new Asama { ad = "KARARTMA", adet = new[] { 6, 12, 6, 4, 2, 0 }, aralik = 4.2f, grup = 2, sinir = 19, can = 1.26f, hiz = 1.10f, hasar = 0.53f,
                    mermiAralik = 26f, kutuCarpani = 1.10f, saglikAralik = 48, iyilesme = 0.15f, bombaAralik = 48, karartma = true,
                    duyuru = "Şebeke çöktü - gölgeler karanlıkta, fenerle ara" },
        // 20.11: kullanıcı ORTA'yı yine bitiremedi (6. dalga, keleş / kit / bomba bitmiş). sim8 (Arac_20_11_denge) Şehir kaydıyla ayarlandı:
        // kullanıcı Şehir'de Karantina'dakinden belirgin zayıf oynuyor (karanlık, yağmur, üç yön) -> 4-6. dalga seyreldi, ikmal arttı
        new Asama { ad = "KAYIP DEVRİYE", adet = new[] { 6, 7, 7, 9, 3, 0 }, aralik = 4.0f, grup = 2, sinir = 19, can = 1.32f, hiz = 1.13f, hasar = 0.55f,
                    mermiAralik = 22f, kutuCarpani = 1.30f, saglikAralik = 40, iyilesme = 0.15f, bombaAralik = 42,
                    duyuru = "Bombacı askerler: pimi çekeni uzaktan vur" },
        new Asama { ad = "KIZIL YAĞMUR", adet = new[] { 7, 8, 7, 6, 3, 2 }, aralik = 4.2f, grup = 2, sinir = 18, can = 1.40f, hiz = 1.16f, hasar = 0.57f,
                    mermiAralik = 18f, kutuCarpani = 1.60f, saglikAralik = 32, iyilesme = 0.16f, bombaAralik = 26,
                    duyuru = "Devler yağmurda geliyor - bombaları sakla" },
        // 18.11: kullanıcı yine 6. dalgada kaldı (elinde mermi vardı, jeneratör düştü). Harita 16.11'de küçülünce yollar 76-117 m (Karantina 146-163):
        // boss jeneratöre yarı sürede varıp canının çoğuyla vuruyordu. Zaman simülasyonu (Arac_18_11_denge\sim7.py): TEKRAR OYNA ile geçme %0-8
        // (Karantina son dalga %83-95) -> 43 -> 38 zombi (dev 3 -> 2), aralık 3.6, sınır 21, kutular sıklaştı, yumruğu x0.75.
        // Aynı akşam boss kuzeyin ortasından, 145 m'den gelmeye başladı (GameManager.bossDogmaNoktasi): uzun yürüyüş dalgayı %96-98'e çıkardı ->
        // boss canı yine 11000, sürünün %80'i doğunca -> %90 / 92 / 96 (Karantina %83 / 91 / 95). Ara deneme: boss %90 + can x0.8 (eski yolda %77-89).
        // 20.11: 38 -> 31 zombi, aralık 4.0, sınır 18, boss %85'te, canı 8800, yumruk x0.6, ikmal en yüksek
        new Asama { ad = "SON DURAK", adet = new[] { 7, 7, 6, 6, 3, 2 }, aralik = 4.0f, grup = 2, sinir = 18, can = 1.48f, hiz = 1.18f, hasar = 0.58f,
                    mermiAralik = 14f, kutuCarpani = 1.80f, saglikAralik = 26, iyilesme = 0.18f, bombaAralik = 18,
                    boss = true, bossOran = 0.85f, bossCan = 0.8f, bossHasar = 0.6f, duyuru = "SON DALGA: " + BossAdi + " şehre indi - sürüyle birlikte" },
    };
    const string KarantinaAsamaOneki = "Assets/Data/Stage_", SehirAsamaOneki = "Assets/Data/Sehir_";


    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Denge] " + s); }
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    [MenuItem("Oyun/Denge/Uygula (asamalar + zombiler + silahlar + sahneler)")]
    public static void UygulaMenu()
    {
        // Play modunda sahne acilamiyor: prefablar yeni, sahneler eski kaliyordu
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Denge", "Once Play modundan cik.", "Tamam"); return; }
        if (!EditorUtility.DisplayDialog("Denge",
            "Stage_1..5, Sehir_1..6, zombi / silah / balta prefablari, SampleScene ve KarantinaSokagi sahneleri (silah degerleri, GameManager) " +
            "DengeKurulum.cs tablolarindan yeniden yazilacak. Acik sahnedeki kaydedilmemis degisiklikler kaybolur.\n" +
            "Arac yedek almaz.", "Uygula", "Vazgec")) return;
        Uygula();
        EditorUtility.DisplayDialog("Denge", "Uygulandi. Ozet: " + TabloYolu, "Tamam");
    }

    [MenuItem("Oyun/Denge/Sadece tabloyu yaz (Denge_Tablosu.txt)")]
    public static void TabloMenu()
    {
        TabloyuYaz();
        AssetDatabase.Refresh();
    }

    [MenuItem("Oyun/Denge/Sadece balta + tablo (sahnelere dokunmaz)")]
    public static void SadeceBaltaMenu()
    {
        SadeceBalta();
    }

    // sahnelere / zombilere / dalgalara dokunmadan: balta prefabı + tablo
    public static void SadeceBalta()
    {
        log.Clear();
        BaltaPrefabi();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Oyun/Denge/Sadece dalgalar + tablo (sahnelere ve prefablara dokunmaz)")]
    public static void SadeceAsamalarMenu()
    {
        SadeceAsamalar();
    }

    // sadece dalga dosyaları (Stage_1..5, Sehir_1..6) + Denge_Tablosu.txt: sahne / prefab dosyaları yeniden yazılmaz (17.11)
    public static void SadeceAsamalar()
    {
        log.Clear();
        Asamalari();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static void UygulaBatch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dengeOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "DengeRapor";
        bool sadeceBalta = Array.IndexOf(a, "-dengeSadeceBalta") >= 0;
        bool sadeceAsamalar = Array.IndexOf(a, "-dengeSadeceAsamalar") >= 0;
        Directory.CreateDirectory(cikti);
        try
        {
            if (sadeceBalta) SadeceBalta(); else if (sadeceAsamalar) SadeceAsamalar(); else Uygula();
            File.WriteAllText(Path.Combine(cikti, "denge_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    public static void Uygula()
    {
        log.Clear();
        ZombiPrefablari();
        Asamalari();
        SilahPrefablari();
        BaltaPrefabi();
        // sahneler açılırken bellekteki kirli prefablar boşaltılıyor (balta prefabı kaydedilmiyordu): önce kaydet
        AssetDatabase.SaveAssets();
        Sahneleri();
        TabloyuYaz();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void BaltaPrefabi()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(BaltaYolu);
        var b = p != null ? p.GetComponent<Balta>() : null;
        if (b == null) { L("balta prefabi yok, atlandi: " + BaltaYolu); return; }
        var so = new SerializedObject(b);
        so.FindProperty("hasarCarpani").floatValue = BaltaHasarCarpani;
        so.FindProperty("irilereCarpani").floatValue = BaltaIriCarpani;
        so.FindProperty("azamiCan").floatValue = BaltaCan;
        so.FindProperty("hafifAsinma").floatValue = BaltaHafifAsinma;
        so.FindProperty("agirAsinma").floatValue = BaltaAgirAsinma;
        so.FindProperty("ekHedefAsinma").floatValue = BaltaEkHedefAsinma;
        so.FindProperty("duvarAsinma").floatValue = BaltaDuvarAsinma;
        so.FindProperty("esyaAsinma").floatValue = BaltaEsyaAsinma;
        so.FindProperty("kutuOnarimi").floatValue = BaltaKutuOnarimi;
        so.FindProperty("kirilmaSansi").floatValue = BaltaKirilmaSansi;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(p);
        L($"balta: hasar x{BaltaHasarCarpani.ToString(C)} (hafif {Balta.Sagdan.hasar}, agir {Balta.Ustten.hasar}), iri hedef x{BaltaIriCarpani.ToString(C)}, " +
          $"can {BaltaCan:0} (hafif -{BaltaHafifAsinma.ToString(C)}, agir -{BaltaAgirAsinma.ToString(C)}, ek zombi -{BaltaEkHedefAsinma.ToString(C)}, duvar -{BaltaDuvarAsinma.ToString(C)}), kutu +%{BaltaKutuOnarimi * 100f:0}, kirilma sansi {BaltaKirilmaSansi.ToString(C)}");
    }

    static GameObject Prefab(string ad)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(ZombiKlasoru + ad + ".prefab");
        if (p == null) throw new Exception("Zombi prefabi yok: " + ad);
        return p;
    }

    static void ZombiPrefablari()
    {
        foreach (Zombi z in Zombiler.Concat(new[] { Boss }))
        {
            var p = Prefab(z.prefab);
            var d = p.GetComponent<Dusman>();
            if (d == null) throw new Exception("Dusman bileseni yok: " + z.prefab);
            var so = new SerializedObject(d);
            so.FindProperty("heal").floatValue = z.can;
            so.FindProperty("dusmanPower").floatValue = z.hasar;
            so.FindProperty("bombaHasari").floatValue = z.bomba;
            so.ApplyModifiedPropertiesWithoutUndo();
            string ek = "";
            if (z == Boss)
            {
                var boss = p.GetComponent<BossZombi>();
                if (boss != null)
                {
                    var bso = new SerializedObject(boss);
                    bso.FindProperty("bossAdi").stringValue = BossAdi;
                    bso.FindProperty("darbeEsigi").floatValue = BossDarbeEsigi;
                    bso.ApplyModifiedPropertiesWithoutUndo();
                    ek = $" darbe esigi {BossDarbeEsigi}";
                }
            }
            else
            {
                // bombacı asker: pim çekme eşiği + koşu; izci kız: çığlık eşiği + koşu (boss'un kendi kükremesi ayrı, dokunulmaz)
                var asker = p.GetComponent<BombaciAsker>();
                if (asker != null)
                {
                    var aso = new SerializedObject(asker);
                    aso.FindProperty("esikYuzde").floatValue = AskerEsik;
                    aso.FindProperty("kosmaHizCarpani").floatValue = AskerKosu;
                    aso.ApplyModifiedPropertiesWithoutUndo();
                    ek += $" bombaci esik {AskerEsik} kosu x{AskerKosu}";
                }
                var kosucu = p.GetComponent<CiglikliKosucu>();
                if (kosucu != null)
                {
                    var kso = new SerializedObject(kosucu);
                    kso.FindProperty("esikYuzde").floatValue = IzciEsik;
                    kso.FindProperty("kosmaHizCarpani").floatValue = IzciKosu;
                    kso.ApplyModifiedPropertiesWithoutUndo();
                    ek += $" ciglik esik {IzciEsik} kosu x{IzciKosu}";
                }
            }
            EditorUtility.SetDirty(p);
            L($"zombi {z.prefab}: can {z.can} hasar {z.hasar} bomba {z.bomba}{ek}");
        }
    }

    static void Asamalari()
    {
        AsamalariYaz(Asamalar, KarantinaAsamaOneki, "karantina");
        AsamalariYaz(SehirAsamalari, SehirAsamaOneki, "sehir");
    }

    static void AsamalariYaz(Asama[] asamalar, string onek, string etiket)
    {
        for (int i = 0; i < asamalar.Length; i++)
        {
            string yol = onek + (i + 1) + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<StageData>(yol);
            if (s == null)
            {
                // Şehir dalgaları ilk kez: dosya yoksa yaratılır
                s = ScriptableObject.CreateInstance<StageData>();
                AssetDatabase.CreateAsset(s, yol);
                L("yeni asama dosyasi: " + yol);
            }
            Asama a = asamalar[i];

            var turler = new List<StageData.TurSayisi>();
            var liste = new List<GameObject>();
            for (int k = 0; k < Zombiler.Length; k++)
            {
                if (a.adet[k] <= 0) continue;
                var p = Prefab(Zombiler[k].prefab);
                turler.Add(new StageData.TurSayisi { prefab = p, adet = a.adet[k], enErkenOran = Zombiler[k].enErken, guclu = Zombiler[k].enErken > 0f });
                liste.Add(p);
            }
            s.turler = turler.ToArray();
            s.enemyPrefabs = liste.ToArray();
            s.totalEnemyCount = a.adet.Sum();
            s.spawnInterval = a.aralik;
            s.enemiesPerSpawn = a.grup;
            s.azamiCanli = a.sinir;
            s.canCarpani = Yuvarla(a.can * ZorlukSabiti);
            s.hizCarpani = a.hiz;
            s.hasarCarpani = Yuvarla(a.hasar * ZorlukSabiti);
            s.bossPrefab = a.boss ? Prefab(Boss.prefab) : null;
            s.bossSpawnOrani = a.bossOran;
            s.bossCanCarpani = a.bossCan;
            s.bossHasarCarpani = a.bossHasar;
            s.asamaAdi = a.ad;
            s.duyuru = a.duyuru;
            s.healBoxInterval = a.saglikAralik;
            s.ammoBoxInterval = a.mermiAralik;
            s.granateBoxInterval = a.bombaAralik;
            s.kutuMermi = Silahlar.Select(w => Mathf.Max(1, Mathf.RoundToInt(w.kutu * a.kutuCarpani))).ToArray();

            s.karartma = a.karartma;
            EditorUtility.SetDirty(s);
            L($"{etiket} asama {i + 1}: {s.totalEnemyCount} zombi [{string.Join(",", a.adet)}] aralik {a.aralik} grup {a.grup} sinir {a.sinir} " +
              $"can x{s.canCarpani} hiz x{a.hiz} hasar x{s.hasarCarpani} kutu [{string.Join(",", s.kutuMermi)}] boss {a.boss} (oran {a.bossOran}, can x{a.bossCan}, yumruk x{a.bossHasar}) karartma {a.karartma}");
        }
    }

    static float Yuvarla(float f) => Mathf.Round(f * 100f) / 100f;

    // ORTA'da bir zombiyi kaç balta vuruşu (gövde, tek hedef) öldürür
    static int BaltaVurus(float can, bool iri, bool agir) =>
        Mathf.CeilToInt(can / ((agir ? Balta.Ustten.hasar : Balta.Sagdan.hasar) * BaltaHasarCarpani * (iri ? BaltaIriCarpani : 1f)));

    static void SilahPrefablari()
    {
        var rehber = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Weapons" });
        foreach (string guid in rehber)
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            var silah = p != null ? p.GetComponent<SilahTemel>() : null;
            if (silah == null) continue;
            int i = SilahIndeksi(silah);
            if (i < 0) continue;
            SilahYaz(silah, Silahlar[i]);
            EditorUtility.SetDirty(p);
            L($"silah prefabi {yol}: {Silahlar[i].ad} guc {Silahlar[i].guc} sarjor {Silahlar[i].sarjor}");
        }
    }

    static int SilahIndeksi(SilahTemel s)
    {
        if (s is Ak47) return 0;
        if (s is Pompalı) return 1;
        if (s is Magnum) return 2;
        if (s is Sniper) return 3;
        return -1;
    }

    static void SilahYaz(SilahTemel s, Silah d)
    {
        var so = new SerializedObject(s);
        so.FindProperty("power").floatValue = d.guc;
        so.FindProperty("sarjorMermi").intValue = d.sarjor;
        if (s is Pompalı) so.FindProperty("pelletCount").intValue = 6;
        if (s is Ak47)
        {
            so.FindProperty("maxSpread").floatValue = 3f;
            so.FindProperty("spreadPerShot").floatValue = 0.45f;
            so.FindProperty("spreadRecoverySpeed").floatValue = 4f;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Sahneleri()
    {
        string acik = SceneManager_AktifYol();
        for (int si = 0; si < Sahneler.Length; si++)
        {
            string yol = Sahneler[si];
            if (!File.Exists(yol)) { L("sahne yok, atlandi: " + yol); continue; }
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>(true);
            if (gm == null) { L("GameManager yok: " + yol); continue; }

            var so = new SerializedObject(gm);
            so.FindProperty("geceCanCarpani").floatValue = GeceCan;
            so.FindProperty("geceHizCarpani").floatValue = GeceHiz;
            so.FindProperty("dogumAralikCarpani").floatValue = SahneDogumCarpani[si];
            so.FindProperty("savunmaHasarCarpani").floatValue = SahneHasarCarpani[si];
            DiziYaz(so.FindProperty("baslangicMermi"), Silahlar.Select(w => w.baslangic).ToArray());
            DiziYaz(so.FindProperty("azamiMermi"), Silahlar.Select(w => w.azami).ToArray());
            so.FindProperty("baslangicSaglikKiti").intValue = BaslangicSaglikKiti;
            so.FindProperty("baslangicBomba").intValue = BaslangicBomba;
            so.FindProperty("azamiSaglikKiti").intValue = AzamiSaglikKiti;
            so.FindProperty("azamiBomba").intValue = AzamiBomba;

            // Şehir (si 0) kendi dalgalarını kullanır (Bölüm 2), Karantina Stage_1..5
            if (si == 0)
            {
                var dizi = so.FindProperty("Stages");
                dizi.arraySize = SehirAsamalari.Length;
                for (int i = 0; i < SehirAsamalari.Length; i++)
                    dizi.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<StageData>(SehirAsamaOneki + (i + 1) + ".asset");
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // aynı anda en fazla kaç mermi kutusu
            if (gm.AmmoBox != null)
            {
                var mso = new SerializedObject(gm.AmmoBox);
                mso.FindProperty("maxBoxCount").intValue = MermiKutuSayisi;
                mso.ApplyModifiedPropertiesWithoutUndo();
            }

            int yazilan = 0;
            for (int i = 0; i < gm.Weapons.Length && i < Silahlar.Length; i++)
            {
                var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
                if (s == null) continue;
                int k = SilahIndeksi(s);
                if (k < 0) k = i;
                SilahYaz(s, Silahlar[k]);
                yazilan++;
            }
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            L($"sahne {yol}: {yazilan} silah, gece can x{GeceCan} hiz x{GeceHiz}, dogum araligi x{SahneDogumCarpani[si]}, savunma hasari x{SahneHasarCarpani[si]}, mermi kutusu {MermiKutuSayisi}");
        }
        if (!string.IsNullOrEmpty(acik) && acik != Sahneler.Last() && File.Exists(acik)) EditorSceneManager.OpenScene(acik, OpenSceneMode.Single);
    }

    static string SceneManager_AktifYol()
    {
        var s = EditorSceneManager.GetActiveScene();
        return s.IsValid() ? s.path : null;
    }

    static void DiziYaz(SerializedProperty p, int[] degerler)
    {
        p.arraySize = degerler.Length;
        for (int i = 0; i < degerler.Length; i++) p.GetArrayElementAtIndex(i).intValue = degerler[i];
    }

    static void TabloyuYaz()
    {
        var sb = new StringBuilder();
        sb.AppendLine("PROTECT THE ZONE - DENGE TABLOSU (DengeKurulum.cs ile uretildi, " + DateTime.Now.ToString("dd.MM.yyyy HH:mm") + ")");
        sb.AppendLine("Zorluk sabiti: " + ZorlukSabiti.ToString(C) + "  (zombi can ve hasar carpanlariyla carpilir)");
        sb.AppendLine();
        sb.AppendLine("SILAHLAR (dalgadan bagimsiz)");
        sb.AppendLine("  silah     hasar   sarjor  baslangic  kutu  azami yedek   not");
        string[] notlar = { "10 atis/sn, kafa x2", "6 sacma x 25 = 150 (yakinda)", "2 atis / kafadan 1", "siradan zombi tek atis" };
        for (int i = 0; i < Silahlar.Length; i++)
        {
            var w = Silahlar[i];
            sb.AppendLine($"  {w.ad,-9} {w.guc,5}   {w.sarjor,4}   {w.baslangic,6}     {w.kutu,4}   {w.azami,5}         {notlar[i]}");
        }
        sb.AppendLine($"  Balta      sol tik {Balta.Sagdan.hasar * BaltaHasarCarpani:0} / sag tik {Balta.Ustten.hasar * BaltaHasarCarpani:0} (kafa x{Balta.Sagdan.kafaCarpani.ToString(C)} / x{Balta.Ustten.kafaCarpani.ToString(C)}), " +
                      $"mermisiz, menzil {Balta.Sagdan.menzil.ToString(C)} / {Balta.Ustten.menzil.ToString(C)} m, bir savurusta {Balta.Sagdan.azamiHedef} / {Balta.Ustten.azamiHedef} zombi (ikincisi daha az hasar);");
        sb.AppendLine($"             dev + boss x{BaltaIriCarpani.ToString(C)} (bomba ister); zorluk KOLAY x{Zorluk.Al(Zorluk.Seviye.Kolay).balta.ToString(C)} / ORTA x{Zorluk.Al(Zorluk.Seviye.Orta).balta.ToString(C)} / ZOR x{Zorluk.Al(Zorluk.Seviye.Zor).balta.ToString(C)};");
        sb.AppendLine($"             can {BaltaCan:0}: her isabet -{BaltaHafifAsinma.ToString(C)} (sag tik -{BaltaAgirAsinma.ToString(C)}, ayni savurustaki ek zombi -{BaltaEkHedefAsinma.ToString(C)}, duvar -{BaltaDuvarAsinma.ToString(C)}), " +
                      $"~{Mathf.FloorToInt(BaltaCan / BaltaHafifAsinma)} sol tik / {Mathf.FloorToInt(BaltaCan / BaltaAgirAsinma)} sag tik isabette kirilir (yiprandikca ani kirilma sansi {BaltaKirilmaSansi.ToString(C)} x (1 - can)^2); her mermi kutusu +%{BaltaKutuOnarimi * 100f:0} onarir.");
        sb.AppendLine("             19.11: kullanici 'balta oyunda hic kirilmayacak' -> asinma sol tik 1.5 -> 3.5, sag tik 2.5 -> 6 (eskiden ~66 / 40 isabet).");
        sb.AppendLine($"             23.11: zor seviyelerde isabet basina asinma carpani ZOR x{Zorluk.Al(Zorluk.Seviye.Zor).baltaAsinma.ToString(C)} (~{Mathf.FloorToInt(BaltaCan / (BaltaHafifAsinma * Zorluk.Al(Zorluk.Seviye.Zor).baltaAsinma))} sol tik) / KABUS x{Zorluk.Al(Zorluk.Seviye.Kabus).baltaAsinma.ToString(C)} (~{Mathf.FloorToInt(BaltaCan / (BaltaHafifAsinma * Zorluk.Al(Zorluk.Seviye.Kabus).baltaAsinma))} sol tik); ani kirilma carpani ZOR x{Zorluk.Al(Zorluk.Seviye.Zor).baltaKirilma.ToString(C)} / KABUS x{Zorluk.Al(Zorluk.Seviye.Kabus).baltaKirilma.ToString(C)} (kullanici: mermi kitken balta caresi, vurunca az can gitsin).");
        sb.AppendLine("             11.11 simulasyonu: balta ates silahlarindan zayif; tek basina ORTA / ZOR'da 1-2. dalgayi gecmez, ates silahlariyla birlikte sonucu pek degistirmez");
        sb.AppendLine("             (orta dalgalarda biraz yardim, dev / boss dalgasinda yuk) -> dalga, mermi ve kutu sayilari bu yuzden degismedi.");
        sb.AppendLine($"  Bomba: baslangic {BaslangicBomba}, elde en fazla {AzamiBomba}; 5 m icindeki normal zombileri oldurur, balkabagi deve {Zombiler[5].bomba}, bossa {Boss.bomba} hasar verir.");
        sb.AppendLine($"  Onarim kiti: baslangic {BaslangicSaglikKiti}, elde en fazla {AzamiSaglikKiti}; jeneratorun dibinde E ile harcanir, bir kit cubugun en cok %{Zorluk.Al(Zorluk.Seviye.Orta).onarimMiktari * 100f:0}'unu doldurur (ORTA; Zorluk.onarimMiktari).");
        sb.AppendLine("  Dalga gecisi: savunma cubugu oldugu gibi kalir (14.11), onarim yalniz E + kit ile (ilk dalgada ve kaybedince tekrar oynarken dolu baslar).");
        sb.AppendLine($"  Gece dogan zombi: can x{GeceCan.ToString(C)}, hiz x{GeceHiz.ToString(C)} (boss haric).");
        sb.AppendLine();
        sb.AppendLine("ZOMBILER (prefab taban degerleri; dalgada can x canCarpani, hasar x hasarCarpani)");
        sb.AppendLine("  Savunmaya varan zombi OLMEZ: oldurulene kadar ~1.8 sn'de bir vurur, her vurus 'savunma hasari x dalga carpani'.");
        sb.AppendLine("  zombi                         can   savunma hasari   keles mermisi (govde/kafa)   en erken");
        foreach (var z in Zombiler.Concat(new[] { Boss }))
            sb.AppendLine($"  {z.ad,-28} {z.can,5}      %{z.hasar * 100f,4:0}           {Mathf.CeilToInt(z.can / 20f),3} / {Mathf.CeilToInt(z.can / 40f),-3}              {(z.enErken > 0 ? "dalganin %" + (z.enErken * 100f).ToString("0") + "'inden sonra" : "-")}");
        sb.AppendLine();
        sb.AppendLine("DALGALAR");
        for (int i = 0; i < Asamalar.Length; i++)
        {
            var a = Asamalar[i];
            float can = Yuvarla(a.can * ZorlukSabiti), hasar = Yuvarla(a.hasar * ZorlukSabiti);
            int toplam = a.adet.Sum();
            sb.AppendLine($"  DALGA {i + 1} - {a.ad}: {toplam} zombi{(a.boss ? " + BOSS " + BossAdi + " (son zombiyle birlikte)" : "")}; her {a.aralik.ToString(C)} sn {a.grup} zombi, ayni anda en fazla {a.sinir}; " +
                          $"can x{can.ToString(C)} hiz x{a.hiz.ToString(C)} hasar x{hasar.ToString(C)}");
            float toplamCan = 0f, toplamHasar = 0f;
            for (int k = 0; k < Zombiler.Length; k++)
            {
                if (a.adet[k] <= 0) continue;
                var z = Zombiler[k];
                float c = z.can * can, h = z.hasar * hasar;
                toplamCan += a.adet[k] * c; toplamHasar += a.adet[k] * h;
                sb.AppendLine($"      {a.adet[k],2} x {z.ad,-28} can {c,6:0}  hasar %{h * 100f,4:0.0}  (keles {Mathf.CeilToInt(c / 20f)} mermi, balta {BaltaVurus(c, z.bomba > 0f, false)} / {BaltaVurus(c, z.bomba > 0f, true)} vurus)");
            }
            if (a.boss) { sb.AppendLine($"       1 x {Boss.ad,-28} can {Boss.can,6:0}  hasar %{Boss.hasar * 100f,4:0.0} / yumruk (1.6 sn)  bomba {Boss.bomba}  (balta {BaltaVurus(Boss.can, true, false)} / {BaltaVurus(Boss.can, true, true)} vurus)"); toplamCan += Boss.can; }
            sb.AppendLine($"      toplam can {toplamCan:0} (~{toplamCan / 20f:0} keles mermisi isabet); savunmaya varan ortalama zombi her vurusta %{toplamHasar / toplam * 100f:0.0} " +
                          $"-> 10 sn basibos kalan zombi ~%{toplamHasar / toplam * 100f * 6f:0} dusurur");
            sb.AppendLine($"      dogum suresi ~{Mathf.CeilToInt((float)toplam / a.grup) * a.aralik:0} sn; mermi kutusu {a.mermiAralik.ToString(C)} sn, miktar x{a.kutuCarpani.ToString(C)} " +
                          $"[{string.Join(", ", Silahlar.Select(w => w.ad + " " + Mathf.Max(1, Mathf.RoundToInt(w.kutu * a.kutuCarpani))))}]; " +
                          $"onarim kiti {a.saglikAralik} sn; bomba kutusu {a.bombaAralik} sn");
        }
        sb.AppendLine();
        sb.AppendLine("HARITA: dogum araligi carpani Sehir (SampleScene) x" + SahneDogumCarpani[0].ToString(C) + ", Karantina Sokagi x" + SahneDogumCarpani[1].ToString(C) + " (GameManager.dogumAralikCarpani).");
        sb.AppendLine("HARITA: savunmaya vurus hasari Sehir x" + SahneHasarCarpani[0].ToString(C) + " (uc yonden tek kapiya), Karantina x" + SahneHasarCarpani[1].ToString(C) + " (GameManager.savunmaHasarCarpani).");
        sb.AppendLine("Oyun kaybedilince ayni dalga, kaynaklar bastan (baslangic degerleri) ile tekrar oynanir.");
        var zo = Zorluk.Al(Zorluk.Seviye.Orta); var zz = Zorluk.Al(Zorluk.Seviye.Zor);
        sb.AppendLine($"BOSS: 4 evre (can %75 / %50 / %25'te evre atlar, her evrede suru cagirir: ORTA {zo.bossCagri[0]} / {zo.bossCagri[1]} / {zo.bossCagri[2]}, ZOR {zz.bossCagri[0]} / {zz.bossCagri[1]} / {zz.bossCagri[2]} zombi); " +
                      $"ayrica duzenli cagri: ORTA {zo.bossCagriAraligi.ToString(C)} sn'de {zo.bossCagri[3]}, ZOR {zz.bossCagriAraligi.ToString(C)} sn'de {zz.bossCagri[3]} zombi (Zorluk.bossCagri / bossCagriAraligi).");
        sb.AppendLine("YANKI: kayittaki atis isabet ettiyse o hasarin payini vurur, iskaladiysa o da iskalar.");
        sb.AppendLine();
        // kolay / zor: yukaridaki her sey ORTA, digerleri bu carpanlarla (Script/Zorluk.cs)
        sb.AppendLine("ZORLUK (menude Harita Sec ekraninda; carpanlar ORTA'ya gore, Script/Zorluk.cs)");
        var sv = new[] { Zorluk.Seviye.Kolay, Zorluk.Seviye.Orta, Zorluk.Seviye.Zor, Zorluk.Seviye.Kabus };
        string S(Func<Zorluk.Ayar, string> f) => string.Join("", sv.Select(s => $"{f(Zorluk.Al(s)),12}"));
        string X(float f) => "x" + f.ToString("0.##", C);
        sb.AppendLine($"  {"",-34}{S(z => z.ad)}");
        sb.AppendLine($"  {"siradan zombi sayisi",-34}{S(z => X(z.adet))}");
        sb.AppendLine($"  {"parazit / dev sayisi",-34}{S(z => X(z.gucluAdet))}");
        sb.AppendLine($"  {"dogum araligi",-34}{S(z => X(z.dogumAraligi))}");
        sb.AppendLine($"  {"ayni anda en fazla",-34}{S(z => X(z.azamiCanli))}");
        sb.AppendLine($"  {"zombi cani / hizi",-34}{S(z => X(z.can) + "/" + X(z.hiz))}");
        sb.AppendLine($"  {"savunmaya hasar",-34}{S(z => X(z.hasar))}");
        sb.AppendLine($"  {"mermi kutusu miktar / aralik",-34}{S(z => X(z.kutuMermi) + "/" + X(z.kutuAraligi))}");
        sb.AppendLine($"  {"onarim kiti araligi",-34}{S(z => X(z.kitAraligi))}");
        sb.AppendLine($"  {"bomba kutusu araligi",-34}{S(z => X(z.bombaAraligi))}");
        sb.AppendLine($"  {"baslangic mermi / bomba",-34}{S(z => X(z.baslangicMermi) + "/" + (BaslangicBomba + z.baslangicBomba))}");
        sb.AppendLine($"  {"boss cani",-34}{S(z => (Boss.can * z.bossCan).ToString("0", C))}");
        sb.AppendLine($"  {"bombanin bossa / deve hasari",-34}{S(z => (Boss.bomba * z.bossBomba).ToString("0", C) + "/" + (Zombiler[5].bomba * z.devBomba).ToString("0", C))}");
        sb.AppendLine($"  {"boss cagrisi (%75 / %50 / %25)",-34}{S(z => z.bossCagri[0] + " / " + z.bossCagri[1] + " / " + (z.bossCagri.Length > 2 ? z.bossCagri[2] : 0))}");
        sb.AppendLine($"  {"boss duzenli cagri (adet / sn)",-34}{S(z => (z.bossCagri.Length > 3 ? z.bossCagri[3] : 0) + " / " + z.bossCagriAraligi.ToString("0", C) + "s")}");
        sb.AppendLine($"  {"yanki gucu",-34}{S(z => "%" + (z.yanki * 100f).ToString("0", C))}");
        sb.AppendLine($"  {"balta hasar / kirilma carpani",-34}{S(z => X(z.balta) + "/" + X(z.baltaKirilma))}");
        sb.AppendLine($"  {"balta asinma carpani (isabet)",-34}{S(z => X(z.baltaAsinma))}");
        // 14.11 gece: tür yetenekleri (Zombiler/ZombiOzellikleri.cs)
        sb.AppendLine($"  {"polis yelegi (puan)",-34}{S(z => (ZirhliZombi.VarsayilanZirh * z.can).ToString("0", C))}");
        sb.AppendLine($"  {"golge zombi en az gorunurluk",-34}{S(z => z.golge.ToString("0.##", C))}");
        // 13.11 gece: dalga arasi mola + jenerator onarimi (E, jeneratorun yaninda; ElektrikSebekesi / JeneratorOnarim)
        sb.AppendLine($"  {"dalga arasi mola (sn)",-34}{S(z => z.dalgaArasi.ToString("0", C))}");
        sb.AppendLine($"  {"onarim: +cubuk / sure / bekleme",-34}{S(z => "%" + (z.onarimMiktari * 100f).ToString("0", C) + "/" + z.onarimSuresi.ToString("0.#", C) + "s/" + z.onarimBeklemesi.ToString("0", C) + "s")}");
        sb.AppendLine($"  {"jenerator destegi / sure",-34}{S(z => X(z.jeneratorDestek) + "/" + z.jeneratorDestekSuresi.ToString("0", C) + "s")}");
        sb.AppendLine($"  {"sebeke egrisi (lamba = guc^egri)",-34}{S(z => z.sebekeEgrisi.ToString("0.##", C))}");
        sb.AppendLine($"  {"kafa avi (kafadan olduren atis)",-34}{S(z => z.kafaAvi > 0 ? "+" + z.kafaAvi + " mermi" : "-")}");
        sb.AppendLine("  KABUS: ZOR herhangi bir haritada temizlenince acilir (16.11 gece). EK KURALLAR (menude, seviyenin ustune): " +
                      string.Join("; ", Zorluk.Kurallar.Select(k => k.ad + " = " + k.aciklama + " [nisan: " + k.nisan + "]")));
        sb.AppendLine("  KABUS ikmal / can butcesi ZOR'un ~%83'u (Arac_16_11_menu\\butce_zorluk.py; iki haritali model Arac_17_11_denge\\butce2.py); KAFA AVI kafadan olduren atisa mermi iade eder (keles 3, digerleri 1).");
        sb.AppendLine("  ONARIM: Y ile her yerden kit yok (13.11 gece 3); jeneratorun yaninda E basili = 1 onarim kiti, az az dolar, sadece o jeneratorun hasari kadar.");
        sb.AppendLine("  SEBEKE: lambalar / projektorler jeneratore bagli; jenerator hasar aldikca onun lambalari uzaktan yakina sirayla soner (projektorler en son), onarilinca geri gelir.");
        sb.AppendLine();
        sb.AppendLine("SEHIR MERKEZI = BOLUM 2 (Karantina temizlenince acilir; Sehir_1..6, ORTA; Sehir sahnesinde dogum araligi x" + SahneDogumCarpani[0].ToString(C) + ", savunma hasari x" + SahneHasarCarpani[0].ToString(C) + ")");
        for (int i = 0; i < SehirAsamalari.Length; i++)
        {
            var a = SehirAsamalari[i];
            sb.AppendLine($"  {i + 1}. {a.ad,-14} zombi {a.adet.Sum(),3} [{string.Join(",", a.adet)}] aralik {a.aralik.ToString(C)} grup {a.grup} sinir {a.sinir} " +
                          $"can x{a.can.ToString(C)} hiz x{a.hiz.ToString(C)} hasar x{a.hasar.ToString(C)} kutu {a.mermiAralik.ToString("0", C)} / {a.saglikAralik} / {a.bombaAralik} sn " +
                          $"icerik x{a.kutuCarpani.ToString(C)}{(a.karartma ? "  KARARTMA (sebeke coker)" : "")}" +
                          $"{(a.boss ? "  BOSS (surunun %" + (a.bossOran * 100f).ToString("0", C) + "'i dogunca; can " + (Boss.can * a.bossCan).ToString("0", C) + ", yumruk x" + a.bossHasar.ToString(C) + ")" : "")}");
        }
        sb.AppendLine("  17.11 ayari: kayitta Sehir ORTA en ileri dalga 5 (6. dalgaya girilmedi) -> 4-6. dalga hafifletildi (polis 12->10, asker 12->10, parazit 5->4, dev 3->2 (5. dalga)),");
        sb.AppendLine("  ikmal artti, boss surunun %50'si yerine %80'i dogunca gelir. ORTA ikmal / can orani (kaba butce, Arac_17_11_denge\\butce2.py): eski 4.9 / 2.5 / 2.8 / 2.6 / 2.0 / 2.0 -> yeni 4.9 / 2.6 / 2.8 / 2.7 / 2.5 / 2.3 (Karantina ORTA 5.3 / 2.6 / 2.5 / 2.2 / 2.0).");
        sb.AppendLine("  18.11 ayari: kullanici Sehir ORTA'da 6. dalgaya kadar gelip bitiremedi (kayipta elinde 138 keles / 38 magnum / 17 sniper vardi, bomba ve kit 0: mermiden degil jenerator baskisindan).");
        sb.AppendLine("  16.11'de harita kuculunce yollar 76-117 m oldu (Karantina 146-163): boss jeneratore yari surede variyor. Zaman simulasyonu (Arac_18_11_denge\\sim7.py, beceri kullanicinin");
        sb.AppendLine("  Karantina kaydina gore): 6. dalgayi TEKRAR OYNA ile gecme %0-8 (Karantina 5. dalga %83-95). Yeni 6. dalga: 43 -> 38 zombi (dev 3 -> 2), aralik 3.4 -> 3.6, sinir 23 -> 21,");
        sb.AppendLine("  kutu 18 / 34 / 26 -> 16 / 30 / 22 sn, boss yumrugu x0.75. Boss artik kuzeyin ortasindan, 145 m'den gelir (GameManager.bossDogmaNoktasi; eskiden");
        sb.AppendLine("  76-117 m): uzun yuruyus icin boss cani 11000 ve surunun %80'i dogunca -> gecme %90 / 92 / 96 (Karantina %83 / 91 / 95).");
        File.WriteAllText(TabloYolu, sb.ToString(), new UTF8Encoding(false));
        L("tablo yazildi: " + TabloYolu);
    }
}
