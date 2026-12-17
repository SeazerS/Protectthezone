using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 23.11 akşam (kullanıcı: "her silah için görünüm animasyonu, CS:GO'da F'ye basınca silahı gösteren ufak animasyonlar gibi; magnum için
// çevirmeli"): eldeki silahı inceler. Silah kökü (BombaAtici.SilahKoku) sağ elin tuttuğu noktanın etrafında döner. Magnum: gövde tetik
// korkuluğunun etrafında iki tur çevrilir (öbür parmaklar açılır, işaret parmağı korkulukta kalır). Balta: sap ekseninde çevrilip ağzı gösterilir.
// Ateş / nişan / şarjör / silah değiştirme / bomba / onarım iptal eder (çabucak yerine döner). Hepsi kodla, klip yok. Kurulum GameManager.Start
// 24.11 (kullanıcı: "fener G, silah gösterimi F tuşunda olsun; silah animasyonları birbirinin aynısı olmuş, aralarında belirgin ufak güzel farklar
// olsun; magnumun sonu kötü olmuş, uyum içinde bir kapanış yap"): tuş F (Tuslar.Incele). Her tüfeğin kendi izi ve olayları:
//   keleş  : kısa, asker işi (1.95 sn): yan yüzü gösterir, kurma kolunu çeker (geri teper), döndürüp şarjörü gösterir, şarjöre tık
//   pompalı: ağır (2.5 sn): namlu kalkar, yan plaka, başparmak iki horozu indirir, üstten namlulara bakılır, horozlar tık tık geri kurulur
//   sniper : ağırbaşlı (3.0 sn): dürbün profili yavaş, sürgü gerçekten açılıp kapanır (geri tepme), sağ / alt yüz, yavaşça yerine
// Anahtarlar arası artık durup kalkmıyor: monoton kübik eğri (aşma yok, hareket akar). Magnum kapanışı: çevirme son anda hâlâ dönerken yakalanır,
// ağırlıkla bir iki derece taşıp oturur, el aşağı esner, sonra silah tamburu gösterecek şekilde yana yatırılır ve yumuşakça yerine iner
// (eskiden çevirme tam durunca ters yöne sert bir silkeleme yapıp 0.9 sn boşta kalıyordu)
// 08.12: sniperda sürgü sesle birlikte gerçekten oynuyor; magnum kendi yanal ekseninde, yukarıda / solda dönüyor;
// ateş / nişan / şarjör gövdeyi aynı karede tabana alıyor
// 08.12 gece: sniperda dürbün düğmesi geri geldi (sol el parmak uçlarıyla kıstırıp üç tık çevirir); magnumda çevirmeyi bilek yapar
// 08.12 akşam his: mekanik anlarda (kurma bırakma, şarjör tıkı, horozlar, sürgü, süzme sonu, bitiş) küçük kamera titremesi, sesin tıkıyla
// aynı karede; iptal / devirde bütün inceleme sesleri 0.08 sn'de söner
[DefaultExecutionOrder(-5)]
public class SilahInceleme : MonoBehaviour
{
    public static SilahInceleme Instance { get; private set; }
    public static bool Suruyor => Instance != null && Instance.aktif;

    [Tooltip("Iptalde yerine donus suresi (sn).")]
    public float iptalSuresi = 0.2f;
    [Tooltip("Magnum cevirme: tur sayisi, suresi (sn), baslangic ani (sn).")]
    public float magnumTur = 2f, magnumCevirmeSuresi = 0.9f, magnumCevirmeBasi = 0.4f;
    [Tooltip("Yakalaninca: cevirmenin son hiz payi (0 = tam durarak biter) ve bilekteki sonumun zaman sabiti (sn).")]
    public float magnumSonHiz = 0.22f, magnumTasmaSuresi = 0.11f;
    [Tooltip("Cevirme ekseni korkuluktaki isaret parmagindan bu kadar kayik (silahin kendi uzayi: yukari, ileri; metre).")]
    public float magnumPivotYukari = 0f, magnumPivotIleri = 0f;
    [Tooltip("Cevirme yonu: +1 = namlu once asagi iner, alttan dolanip ustten gelir (klasik; model 180 derece donuk oldugu icin isaret boyle); -1 tersi.")]
    public float magnumYon = 1f;
    [Tooltip("Parmaklarin acilma derecesi (01 / 02 / 03 bogumlari); eksen kemiklerin kendi bukulme yonunden hesaplanir.")]
    public Vector3 parmakAcisi = new Vector3(55f, 60f, 40f);
    public Vector3 basParmakAcisi = new Vector3(25f, 30f, 15f);
    [Tooltip("Cevirmede sag el silah duzleminden avuc tarafina bu kadar kayar (metre; onkol + IK, bilek degil) ve onkol bu kadar doner (derece).")]
    // 11.12 taramasi (kemik K-M1..M12 + 10 derecelik tablo, 20 aday): 3.5 cm yana + 2.0 cm ileri, bas parmak 60, kivrim 18, silah 1.1 cm
    public float magnumElKayma = 0.035f, magnumElDonus = 0f;
    [Tooltip("Cevirmede el namlu yonunde de bu kadar ilerler (metre): isaret parmagi korkuluga yetissin.")]
    public float magnumElIleri = 0.02f;
    public static float TestMagnumElIleri = -1f;
    [Tooltip("Cevirmede bas parmak silah duzleminden disa bu kadar acilir (derece); obur parmaklar bogum basina bu kadar kivrik kalir (derece).")]
    public float basParmakDis = 60f, parmakKivrim = 18f;
    // test: el kayması (metre), önkol dönüşü, baş parmak açılması, parmak kıvrımı taraması
    public static float TestMagnumElKayma = -1f, TestMagnumElDonus = -999f, TestBasParmakDis = -1f, TestParmakKivrim = -1f;

    // test: parmakları hep bu kadar açık tut; 0 = kapalı
    public static float TestParmakAcik;
    // test: incelemenin çaldığı sesler (klip adı, inceleme zamanı); kopyada ses kapalı, olayı buradan ölçeriz
    public static event Action<string, float> SesOlayi;
    // test: incelemenin verdiği titremeler (ad, eğim, yatma, inceleme zamanı)
    public static event Action<string, float, float, float> TitretOlayi;
    // test: inceleme zamanını sabitle (< 0 kapalı)
    public static float TestSabitZaman = -1f;
    // 12.12 nefes sistemi dinler: balta incelemesinde nefes al / tut / ver / bırak (inceleme zamanıyla)
    public enum NefesIstegi { Al, Tut, Ver, Birak }
    public static event Action<NefesIstegi, float> NefesIstekOlayi;
    // test: kök devri sayılsın (havadaki balta 3 kat hızlı yakalanır), ağız parıltısı kapalı
    public static bool TestKokDevri, TestParlitiKapali;
    // balta: atılan baltayı izleyen bakış (derece), gece spot dolgusu ve ağız parıltısı şiddeti
    // 12.12: dolgu / parıltı kapalı (D8: eldiven 0.003 aydınlanıyor, çelik 0.70 parlıyor; ayar turu gerekiyor)
    public static float BaltaBakis = 0.45f, BaltaDolgu = 0f, ParlitiTaban = 0f;

    struct Anahtar { public float t; public Vector3 kayma, aci; public Anahtar(float t, Vector3 k, Vector3 a) { this.t = t; kayma = k; aci = a; } }

    // kamera uzayında kayma (metre) ve dönüş (eğim, yön, yatma; derece); dönüş sağ elin tuttuğu nokta etrafında. Eğim - = namlu kalkar,
    // yön - = namlu sola (ekran ortasına), yatma + = üst / sol yüz kameraya. Büyük sağa dönüş / yatma derili sol kolu ekranın ortasına getirir:
    // açılar 23.11'deki sınırlar içinde (yön -16..-2, yatma -14..28)
    // 24.11 (kullanıcı: "keleş animasyonunda el kameranın içine giriyor"): kameraya doğru kayma (-z 3.5-5 cm) ve 28 derecelik yatma eli
    // 0.2 m'lik yakın kesme düzleminin içine sokuyordu: kayma artık hafif ileri, yatma 22-24, geri tepme 1.4 cm
    static readonly Anahtar[] Keles =
    {
        new Anahtar(0f, Vector3.zero, Vector3.zero),
        new Anahtar(0.3f, new Vector3(-0.035f, 0.04f, 0.012f), new Vector3(-8f, -11f, 22f)),
        new Anahtar(0.6f, new Vector3(-0.035f, 0.044f, 0.012f), new Vector3(-9f, -12f, 24f)),
        // kurma kolu çekilince geri teper
        new Anahtar(0.68f, new Vector3(-0.035f, 0.046f, -0.002f), new Vector3(-11f, -12f, 23f)),
        new Anahtar(0.85f, new Vector3(-0.035f, 0.044f, 0.011f), new Vector3(-9f, -12f, 24f)),
        // çevirip şarjör / alt yüz
        new Anahtar(1.2f, new Vector3(-0.022f, 0.028f, 0.008f), new Vector3(-4f, -6f, -12f)),
        // şarjöre avuçla tık: kısa aşağı vuruş
        new Anahtar(1.36f, new Vector3(-0.022f, 0.028f, 0.008f), new Vector3(-4f, -6f, -11f)),
        new Anahtar(1.42f, new Vector3(-0.022f, 0.017f, 0.006f), new Vector3(-1f, -6f, -10f)),
        new Anahtar(1.52f, new Vector3(-0.022f, 0.027f, 0.008f), new Vector3(-4f, -6f, -11f)),
        new Anahtar(1.95f, Vector3.zero, Vector3.zero),
    };
    static readonly Anahtar[] Pompali =
    {
        new Anahtar(0f, Vector3.zero, Vector3.zero),
        // ağır: namlu kalkar, yan plaka kameraya
        new Anahtar(0.5f, new Vector3(-0.035f, 0.035f, -0.03f), new Vector3(-16f, -10f, 16f)),
        new Anahtar(0.95f, new Vector3(-0.035f, 0.04f, -0.032f), new Vector3(-18f, -12f, 20f)),
        // namlular aşağı, üstten bakış (horozlar ve namlu sırtı)
        new Anahtar(1.4f, new Vector3(-0.03f, 0.05f, -0.02f), new Vector3(6f, -8f, 6f)),
        new Anahtar(1.85f, new Vector3(-0.03f, 0.052f, -0.021f), new Vector3(7f, -9f, 8f)),
        // ağırlık otururken hafif sarkma
        new Anahtar(2.1f, new Vector3(-0.01f, 0.004f, -0.012f), new Vector3(-3f, -2f, -4f)),
        new Anahtar(2.5f, Vector3.zero, Vector3.zero),
    };
    // 08.12: 0.9-1.4 arası eskiden ölü beklemeydi, şimdi sürgü gerçekten açılıp kapanıyor. 08.12 akşam düğme çevirmesi geri geldi (3.55 sn):
    // tüfek düğmenin tepesi kameraya dönecek kadar namluyu kaldırıp sola yatar, sol el gider, üç tık, döner
    static readonly Vector3 DugmeKayma = new Vector3(-0.0359f, 0.003f, -0.0298f), DugmeAci = new Vector3(-20.07f, -13.51f, 16.19f);
    static readonly Anahtar[] Sniper =
    {
        new Anahtar(0f, Vector3.zero, Vector3.zero),
        // yavaşça kalkar, dürbünün profili
        new Anahtar(0.55f, new Vector3(-0.05f, 0.05f, -0.02f), new Vector3(-6f, -15f, 12f)),
        new Anahtar(0.88f, new Vector3(-0.05f, 0.052f, -0.02f), new Vector3(-7f, -16f, 14f)),
        // sürgü geri çekilirken tüfek hafif geri gelir, açık durur, ileri itilip kilitlenince oturur
        new Anahtar(1.0f, new Vector3(-0.05f, 0.053f, -0.03f), new Vector3(-8f, -16f, 15f)),
        new Anahtar(1.24f, new Vector3(-0.05f, 0.053f, -0.028f), new Vector3(-8f, -16f, 15f)),
        new Anahtar(1.38f, new Vector3(-0.05f, 0.052f, -0.017f), new Vector3(-6.5f, -16f, 14f)),
        // sağ / alt yüz
        new Anahtar(1.82f, new Vector3(-0.03f, 0.025f, -0.02f), new Vector3(-12f, -5f, -10f)),
        new Anahtar(2.15f, new Vector3(-0.03f, 0.026f, -0.02f), new Vector3(-13f, -5f, -11f)),
        // düğme pozu: el gelirken oturur, tıklarda hafifçe kıpırdar
        new Anahtar(2.5f, DugmeKayma, DugmeAci),
        new Anahtar(3.15f, DugmeKayma + new Vector3(0f, 0.002f, 0f), DugmeAci + new Vector3(1f, 0f, 1f)),
        new Anahtar(3.55f, Vector3.zero, Vector3.zero),
    };
    // sniper sürgüsü: ateş klibindeki değer (Silah/springfield/bolt yerel z 0 -> 0.118 -> 0); açılış ve kapanış sesle aynı karede başlar
    const float SurguAc = 0.9f, SurguAcSure = 0.15f, SurguKapa = 1.24f, SurguKapaSure = 0.11f, SurguBoyu = 0.118f;
    // dürbün düğmesi: sol elin gidip gelişi (her biri >= 0.3 sn) ve üç tık; tıklar 30 fps kare ızgarasında, her biri 4 kare (0.133 sn) boyunca
    // 7 derece, ses tıkın oturduğu karede
    const float DugmeGit = 2.15f, DugmeVar = 2.55f, DugmeBirak = 3.12f, DugmeDon = 3.55f, TikSure = 4f / 30f, TikAci = 7f, DugmeBurguBas = -15f;
    static readonly float[] DugmeTiklar = { 79f / 30f, 84f / 30f, 89f / 30f };
    // magnum çevirme pozu (0.35 - 1.3) ve yakalama esnemesi (1.44): 08.12 yukarı / sola (dönen silah kadrajdan çıkıyor, yakalama mermi panelinin
    // arkasında kalıyordu; poz araması: çevirmede kutunun 0.84'ü, yakalamada 0.95'i ekranda, panelle kesişmez)
    // 08.12 gece: dönme merkezi işaret parmağına inince (1-2 cm aşağı / geri) tepetaklak anda namlu kadrajdan taşıyordu: poz 2.5 cm ileri
    static readonly Vector3 CevirmeKayma = new Vector3(-0.08f, 0.055f, 0.04f), CevirmeAci = new Vector3(-4f, 0f, 0f);
    // 08.12 esneme biraz sola, daha az aşağı ve 1.56'da toparlanır: yakalama anında silah mermi panelinin üstüne inmesin
    static readonly Vector3 EsnemeKayma = new Vector3(-0.01f, -0.006f, -0.005f), EsnemeAci = new Vector3(3f, 1f, 2f);
    static readonly Anahtar[] MagnumIz =
    {
        new Anahtar(0f, Vector3.zero, Vector3.zero),
        // çevirme pozu (0.4 - 1.3 çevirme)
        new Anahtar(0.35f, CevirmeKayma, CevirmeAci),
        new Anahtar(1.3f, CevirmeKayma, CevirmeAci),
        // yakalayınca ağırlıkla el aşağı esner, sonra toparlanır
        new Anahtar(1.44f, CevirmeKayma + EsnemeKayma, CevirmeAci + EsnemeAci),
        new Anahtar(1.56f, CevirmeKayma + new Vector3(-0.012f, -0.002f, -0.006f), CevirmeAci + new Vector3(1f, 0.5f, 3f)),
        // tamburu gösterir: üst yüz kameraya yatar, hafif kalkar
        new Anahtar(1.85f, new Vector3(-0.045f, 0.03f, -0.03f), new Vector3(-6f, -2f, 22f)),
        new Anahtar(2.2f, new Vector3(-0.045f, 0.032f, -0.03f), new Vector3(-7f, -3f, 24f)),
        new Anahtar(2.65f, Vector3.zero, Vector3.zero),
    };
    // balta: kök döndürülmez (kollar kamera uzayında IK ile kuruluyor), BaltaKollari.Inceleme izi oynar; süresi buradan
    // 24.11 akşam: 3.2 sn (sol elin iki parmağı ağız boyunca süzülür)
    const float BaltaSuresi = BaltaKollari.IncelemeSuresi;

    // silaha özgü anlık olaylar (bir kez): ses, kurma kolu, horozlar, sürgü
    struct Olay { public float t; public Action<SilahInceleme> is_; public Olay(float t, Action<SilahInceleme> a) { this.t = t; is_ = a; } }
    // 08.12 akşam: klip içindeki tık anları (wav'dan ölçüldü, sn): keleş kurma sesinde çekme 0.08 / bırakma 0.275, sürgü açma 0.08,
    // sürgü kapama 0.035, balta süzmesinin son tınısı 0.705
    const float KelesKurmaSesi = 0.54f, KelesCekTik = 0.08f, KelesBirakTik = 0.275f, SurguAcTik = 0.08f, SurguKapaTik = 0.035f, BaltaSonTik = 0.705f;
    // 08.12 kurma sesi 0.54'te: çekme tıkı eski 0.62'de (kök geri tepmesiyle), kol bırakma tıkına kadar geride durur, bırakınca titrer
    static readonly Olay[] KelesOlay =
    {
        new Olay(KelesKurmaSesi, s => { Ses(k => k.silahKaldirKeles, 0.45f, 1f); s.silah.IncelemeKurma(KelesCekTik, 0.02f, KelesBirakTik - KelesCekTik - 0.04f, 0.02f); }),
        new Olay(KelesKurmaSesi + KelesBirakTik, s => Titret("kurma_birak", 0.3f, 0.3f)),
        new Olay(1.4f, s => { Ses(k => k.magnumHoroz, 0.22f, 1.35f); Titret("sarjor_tik", 0.2f, 0.2f); }),
    };
    // 08.12 horoz tıkları kurmanın sonunda (OlaylariIsle bakar), 2.05'teki pompa sesi yerine yalnız ağırlık titremesi
    static readonly Olay[] PompaliOlay =
    {
        new Olay(0.9f, s => { s.silah.IncelemeHorozIndir(0.3f); s.horozInik = true; }),
        new Olay(1.55f, s => { s.silah.IncelemeHorozKur(0.12f, 0.16f); s.horozInik = false; s.horozTik = 3; }),
        new Olay(2.05f, s => Titret("agirlik", -0.25f, 0.2f)),
    };
    // 24.11 akşam 2 (kullanıcı: "yaptığın animasyonların sesini unutma"): balta çekilirken kenar parmak uçlarından geçer (çelik süzülmesi),
    // ikinci yüze çevrilirken kısa, hafif savruluş
    static readonly Olay[] BaltaKistirOlay =
    {
        new Olay(BaltaKollari.KistirBas - 0.03f, s => Ses(k => k.baltaSuzme, 0.55f, 1f)),
        new Olay(BaltaKollari.KistirBas - 0.03f + BaltaSonTik, s => Titret("suzme_sonu", 0.1f, 0.15f)),
        // 10.12: ikinci yüz yok; balta bekleme pozuna inerken hafif savruluş
        new Olay(2.05f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaSavur), 0.16f, 1.35f)),
    };
    // 11.12 gece fırlatma koreografisi: sol el sapı tutunca kavrama sesi + ufak titreme, yatırmada ince çelik, fırlatmada savuruş, yakalamada
    // kavrama + titreme (yalnız var olan kayıtlar)
    static readonly Olay[] BaltaCevirOlay =
    {
        // 12.12 his: kaldırırken eldiven hışırtısı, fiskede ve dönüşün ortasında savruluş, dönerken yakalayınca tık + aşağı titreme, sıkarken
        // ve parmaklar açılırken hışırtı, atışta savruluş, yakalamada tık + aşağı titreme, oturma vuruşu. Nefes: al, tut, ver.
        // Titreme sesin tıkıyla aynı karede (balta_cek tıkı klibin 0.045 sn içinde): ses tıktan önce başlar
        new Olay(0.04f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaEldiven), 0.10f, 1.00f)),
        new Olay(BaltaKollari.SapSavurSesi, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaSavur), 0.16f, 1.5f)),
        new Olay(0.80f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaSavur), 0.10f, 1.35f)),
        new Olay(BaltaKollari.SapCevirSon - 0.045f / 1.1f, s => Ses(k => k.baltaCek, 0.25f, 1.1f)),
        new Olay(BaltaKollari.SapCevirSon, s => Titret("kavrama", -0.10f, 0.06f)),
        new Olay(1.12f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaEldiven), 0.14f, 0.95f)),
        new Olay(1.28f, s => Nefes(NefesIstegi.Al)),
        new Olay(1.38f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaEldiven), 0.10f, 1.08f)),
        new Olay(1.50f, s => Nefes(NefesIstegi.Tut)),
        new Olay(BaltaKollari.CevirBas, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaSavur), 0.3f, 1.2f)),
        new Olay(BaltaKollari.CevirSon - 0.045f, s => Ses(k => k.baltaCek, 0.3f, 1f)),
        new Olay(BaltaKollari.CevirSon, s => Titret("balta_yakalama", -0.30f, 0.15f)),
        new Olay(1.99f, s => { Ses(k => SesKutuphanesi.Rastgele(k.baltaOturma), 0.22f, 1f); Nefes(NefesIstegi.Ver); }),
    };
    static Olay[] BaltaOlay => BaltaKollari.Koreografi == 2 ? BaltaCevirOlay : BaltaKistirOlay;
    // 08.12: sürgü sesleri sürgünün kendi hareketiyle aynı karede; titreme klibin tıkında. 08.12 akşam düğme tıkları geri geldi (kapak
    // tıkın sonunda yerine oturduğu karede)
    static readonly Olay[] SniperOlay =
    {
        new Olay(SurguAc, s => Ses(k => k.surguAc, 0.5f, 1f)),
        new Olay(SurguAc + SurguAcTik, s => Titret("surgu_ac", -0.15f, 0.25f)),
        new Olay(SurguKapa, s => Ses(k => k.surguKapa, 0.5f, 1f)),
        new Olay(SurguKapa + SurguKapaTik, s => Titret("surgu_kapa", 0.25f, 0.25f)),
        new Olay(DugmeTiklar[0] + TikSure - 0.002f, s => Ses(k => k.magnumHoroz, 0.16f, 1.7f)),
        new Olay(DugmeTiklar[1] + TikSure - 0.002f, s => Ses(k => k.magnumHoroz, 0.15f, 1.78f)),
        new Olay(DugmeTiklar[2] + TikSure - 0.002f, s => Ses(k => k.magnumHoroz, 0.17f, 1.66f)),
    };

    GameManager gm;
    bool aktif, iptal, sertIptal, horozYapildi, cevirSesi, tusIpucu, horozInik;
    // balta: iptal kök devriyle mi (havadaki balta 3 kat hızlı yakalanır), iptalden sonra savuruş devraldı mı, nefes tutuluyor mu
    bool iptalHizli, savurmaDevraldi, nefesTutuluyor;
    float t, iptalBas;
    // pompalı: tıkı beklenen horozlar (1 sol, 2 sağ)
    int olaySirasi, horozTik;
    Vector3 pivot, sonKayma;
    Quaternion sonDonus = Quaternion.identity;
    SilahTemel silah;
    Anahtar[] iz;
    Olay[] olaylar;
    // monoton kübik eğrinin teğetleri (iz başına bir kez)
    Vector3[] egimKayma, egimAci;
    // magnum
    Transform govde, tetik, cam, sagEl;
    Vector3 govdeTabanKonum, eksenYerel = Vector3.right, pivotYerel;
    Quaternion govdeTabanDonus;
    float cevirmeAcisi, magnumBilek, bilek0;
    // parmak: üç boğum, her boğumun açılma ekseni kendi üst kemiğinin uzayında (boğum büküldükçe eksen onunla döner)
    class Parmak { public Transform[] kemik; public float[] derece; public Vector3[] eksenYerel; public Transform uc; }
    readonly List<Parmak> parmaklar = new List<Parmak>();
    // sniper sürgüsü
    Transform surgu;
    Vector3 surguTaban;
    float surguZ, iptalSurgu;

    void Awake() { Instance = this; gm = GetComponent<GameManager>(); }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnEnable() { SilahTemel.SarjorBasladi += SarjorBasladi; }
    void OnDisable() { SilahTemel.SarjorBasladi -= SarjorBasladi; }

    public float Zaman => aktif ? t : -1f;
    // silahın çevirme eksenindeki toplam açısı: avuçtaki dönüş + bileğin verdiği (yakalamadaki taşma artık bilekte)
    public float CevirmeAcisi => cevirmeAcisi + magnumBilek * Mathf.Sign(magnumYon);
    // test: eldeki / verilen silahın inceleme süresi
    public static float Sure(SilahTemel s) => s is Balta ? BaltaSuresi : IzSec(s)[IzSec(s).Length - 1].t;
    // test: sürgünün yazılan yerel z'si, iptal türü, magnum ekseni (gövde uzayı), çevirme pozu
    public float SurguZ => surguZ;
    public bool SertIptal => aktif && sertIptal;
    public bool IptalEdildi => aktif && iptal;
    public Vector3 MagnumEksenYerel => eksenYerel;
    // test: magnumda bileğin çevirme ekseninde verdiği açı (derece, + = çevirme yönünde)
    public float MagnumBilek => magnumBilek;
    public static Vector3 MagnumCevirmeKayma => CevirmeKayma;
    public static Vector3 MagnumCevirmeAci => CevirmeAci;

    // balta: Balta.LateUpdate buradan okur (kamera uzayında kol pozu, iz anı, ağırlık, avuç dönüşü iptal süresi)
    // 11.12: balta iptali 0.45 sn (fırlatma koreografisi: omuzdan / iki elden 0.2 sn'de dönüş kolu karede 17-47 derece sıçratıyordu)
    public bool BaltaPozu(BaltaKollari kol, out BaltaKollari.Poz p, out float zaman, out float w, out float iptalGecen)
    {
        p = default; zaman = t; w = 1f; iptalGecen = -1f;
        if (!aktif || !(silah is Balta) || kol == null || savurmaDevraldi) return false;
        if (!iptal) { p = kol.IncelemePozu(t); return true; }
        float yak = BaltaYakalamaAni;
        if (yak > iptalBas)
        {
            // 12.12 his: havadaki balta kesilmez, önce avuca düşer; kök devralındıysa el yakalama pozuna doğrudan gider
            zaman = Mathf.Min(t, yak + BaltaYakalamaOlay);
            p = iptalHizli && t < yak
                ? BaltaKollari.Poz.Karistir(kol.IncelemePozu(iptalBas), kol.IncelemePozu(yak), Mathf.Clamp01((t - iptalBas) / (yak - iptalBas)))
                : kol.IncelemePozu(zaman);
            float g = Yumusak((t - yak) / BaltaIptalDonus);
            if (g > 0f) p = BaltaKollari.Poz.Karistir(p, BaltaKollari.PozAl(BaltaKollari.Bosta), g);
            w = 1f - g;
            return true;
        }
        zaman = iptalBas; iptalGecen = t - iptalBas;
        float gg = Yumusak(iptalGecen / BaltaIptalSuresi);
        p = kol.IncelemePozu(iptalBas);
        if (gg > 0f) p = BaltaKollari.Poz.Karistir(p, BaltaKollari.PozAl(BaltaKollari.Bosta), gg);
        w = 1f - gg;
        return true;
    }
    public const float BaltaIptalSuresi = 0.45f, BaltaIptalDonus = 0.40f, BaltaYakalamaOlay = 0.10f, BaltaHizliSaat = 3f;
    // havadaki baltanın avuca düşeceği an (uçuşta iptal edildiyse CevirSon, yoksa iptal anı)
    float BaltaYakalamaAni => silah is Balta && BaltaKollari.Koreografi == 2 && iptalBas > BaltaKollari.CevirBas && iptalBas < BaltaKollari.CevirSon ? BaltaKollari.CevirSon : iptalBas;
    // test: iptalden sonra savuruş kolları devraldı mı; nefes tutuluyor mu
    public bool SavurmaDevraldi => aktif && savurmaDevraldi;
    public bool NefesTutuluyor => nefesTutuluyor;
    static void Nefes(NefesIstegi n)
    {
        if (Instance == null) return;
        if (n == NefesIstegi.Tut) Instance.nefesTutuluyor = true; else if (n != NefesIstegi.Al) Instance.nefesTutuluyor = false;
        NefesIstekOlayi?.Invoke(n, Instance.t);
    }

    static bool Mesgul => BombaAtici.Mesgul || SilahDegistirme.Suruyor || JeneratorOnarim.Mesgul || ZaferSahnesi.Aktif || GameManager.isGamePaused
                          || GirisSahnesi.Oynuyor || BossGirisi.Oynuyor || Dusman.DunyaDonuk || SilahTemel.SarjorDegisiyorMu;

    static Anahtar[] IzSec(SilahTemel s) => s is Magnum ? MagnumIz : s is Pompalı ? Pompali : s is Sniper ? SniperIzi() : Keles;
    // test: düğme pozu (eğim, yön, yatma, kayma) verilmişse sniper izinin düğme anahtarları onunla
    static float[] sonTestDugme;
    static Anahtar[] SniperIzi()
    {
        if (TestDugme == null || TestDugme.Length < 9) return Sniper;
        var z = (Anahtar[])Sniper.Clone();
        Vector3 a = new Vector3(TestDugme[3], TestDugme[4], TestDugme[5]), k = new Vector3(TestDugme[6], TestDugme[7], TestDugme[8]);
        for (int i = 0; i < z.Length; i++)
        {
            if (Mathf.Abs(z[i].t - 2.5f) < 1e-3f) z[i] = new Anahtar(z[i].t, k, a);
            if (Mathf.Abs(z[i].t - 3.15f) < 1e-3f) z[i] = new Anahtar(z[i].t, k + new Vector3(0f, 0.002f, 0f), a + new Vector3(1f, 0f, 1f));
        }
        return z;
    }
    static Olay[] OlaySec(SilahTemel s) => s is Magnum ? new Olay[0] : s is Balta ? BaltaOlay : s is Pompalı ? PompaliOlay : s is Sniper ? SniperOlay : KelesOlay;
    // 08.12 ateş / nişan / şarjörde aynı karede tabana alma şimdilik sniper ile magnumda (öbür silahlar eski 0.2 sn dönüşüyle)
    static bool AyniKare(SilahTemel s) => s is Sniper || s is Magnum;

    static AudioSource Ses(Func<SesKutuphanesi, AudioClip> sec, float ses, float perde)
    {
        var k = SesKutuphanesi.Al();
        var c = k != null ? sec(k) : null;
        if (c == null) return null;
        SesOlayi?.Invoke(c.name, Instance != null ? Instance.t : -1f);
        // 08.12 perde çalmadan önce (havuzun bitiş süresi de perdeye göre); kaynak iptalde söndürülmek üzere tutulur
        var a = SesCalar.Cal2B(c, ses, false, perde);
        if (a != null && Instance != null) Instance.calanlar.Add((a, c, Time.unscaledTime + c.length / Mathf.Max(0.1f, Mathf.Abs(perde))));
        return a;
    }

    // görüntü hafifçe sarsılır, nişan kaymaz; duraklatmada ve son mermi kamerasında yok
    static void Titret(string ad, float egim, float yatma)
    {
        if (KameraTepmesi.Instance == null || SonVurusKamerasi.Suruyor || GameManager.isGamePaused) return;
        TitretOlayi?.Invoke(ad, egim, yatma, Instance != null ? Instance.t : -1f);
        KameraTepmesi.Instance.Titret(egim, yatma);
    }

    void Update()
    {
        if (gm == null) gm = GameManager.Instance;
        if (kolTaban.Count > 0) KolTabanaDon();
        if (!aktif)
        {
            if (Input.GetKeyDown(Tuslar.Incele)) Baslat();
            // ilk oyunlarda bir kez hatırlat (oyun oturunca)
            else if (!tusIpucu && Time.timeSinceLevelLoad > 30f && !Mesgul && SilahTemel.Eldeki != null)
            {
                tusIpucu = true;
                GeriBildirimHUD.IpucuGoster("Incele", Tuslar.Ad(Tuslar.Eylem.Incele), Dil.T("SİLAHI İNCELE"), 3, 5f);
            }
            return;
        }
        if (sertIptal) return;
        // iptal: ateş / nişan / şarjör / değişim / bomba / onarım / sahne / koşu (24.11 akşam 3: koşu pozu bütün kolları 26 derece yatırıyor,
        // inceleme üstüne binince el ekranın ortasında kalıyordu; koşarken silah incelenmez)
        bool nisanda = silah is Sniper sn && sn.Scope != null && sn.Scope.activeSelf;
        // 08.12 ateş / nişan / şarjör: sniper ve magnumda gövde aynı karede tabana
        if (AyniKare(silah) && (Input.GetKey(KeyCode.Mouse0) || Input.GetKey(KeyCode.Mouse1) || Input.GetKeyDown(Tuslar.Sarjor) || nisanda || SilahTemel.SarjorDegisiyorMu))
        {
            IptalSert();
            return;
        }
        if (!iptal && (Mesgul || SilahTemel.Eldeki != silah || silah == null || !silah.silahAktif || Input.GetKey(KeyCode.Mouse0)
                       || Input.GetKey(KeyCode.Mouse1) || Input.GetKeyDown(Tuslar.Sarjor) || nisanda || SilahSalinim.KosuAgirligi > 0.5f))
            Iptal();
    }

    // şarjör bu karede başladı (R ya da boş şarjörde ateş): sniper / magnumda gövde hemen tabana
    void SarjorBasladi(SilahTemel s)
    {
        if (aktif && s == silah && AyniKare(silah) && !sertIptal) IptalSert();
    }

    // kökü başka hareket devraldı (bomba, silah değişimi, onarım)
    static bool KokDevralindi => BombaAtici.Mesgul || SilahDegistirme.Suruyor || JeneratorOnarim.Mesgul;
    // 12.12 his: iptal anında kök devralındıysa ya da sahne başladıysa havadaki balta hızlı yakalanır
    static bool HizliBitir => KokDevralindi || ZaferSahnesi.Aktif || BossGirisi.Oynuyor || GirisSahnesi.Oynuyor || Dusman.DunyaDonuk || TestKokDevri;

    // 24.11 akşam 3: devralınınca incelemenin 0.2 sn'lik dönüşü yeni hareketle aynı kökü sürüp kolları kameraya sokuyordu (oyun içi test:
    // üst kol 17 cm'ye kadar). Hemen biter, kökün o anki pozu KokDevri'yle yeni hareketin üstünde söner
    void HemenBitir(Transform kok)
    {
        if (kok != null) KokDevri.Baslat(kok, kok.localPosition, kok.localRotation);
        if (silah is Pompalı && horozInik) silah.IncelemeHorozKur(0.08f, 0.04f);
        if (silah != null) silah.IncelemeKurmaKes();
        SesleriKes();
        Bitir(kok);
    }

    // 08.12 yarıda kesilen incelemenin bütün sesleri (eskiden yalnız magnum çevirmesi) 0.08 sn'de söner; havuzdaki kaynak başka sese
    // geçtiyse dokunulmaz
    const float SonmeSuresi = 0.08f;
    readonly List<(AudioSource a, AudioClip c, float bitis)> calanlar = new List<(AudioSource, AudioClip, float)>();
    void SesleriKes()
    {
        foreach (var (a, c, bitis) in calanlar)
            if (a != null && a.clip == c && (a.isPlaying || Time.unscaledTime < bitis)) StartCoroutine(Son(a, c));
        calanlar.Clear();
    }

    static System.Collections.IEnumerator Son(AudioSource a, AudioClip c)
    {
        float v = a.volume;
        for (float x = 0f; x < SonmeSuresi && a != null && a.clip == c; x += Time.unscaledDeltaTime)
        {
            a.volume = v * (1f - x / SonmeSuresi);
            yield return null;
        }
        if (a != null && a.clip == c) { a.Stop(); a.volume = 0f; }
    }

    // test ve tuş: eldeki silahı incelemeye başla (koşullar uygunsa)
    public bool Baslat()
    {
        var s = SilahTemel.Eldeki;
        if (aktif || s == null || !s.silahAktif || Mesgul || Input.GetKey(KeyCode.Mouse1) || SilahSalinim.KosuAgirligi > 0.3f) return false;
        if (s is Sniper sn && sn.Scope != null && sn.Scope.activeSelf) return false;
        if (s is Magnum mg && mg.NisanOrani > 0f) return false;
        cam = gm != null && gm.benimCam != null ? gm.benimCam.transform : (Camera.main != null ? Camera.main.transform : null);
        Transform kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (cam == null || kok == null) return false;
        silah = s;
        iz = IzSec(s);
        olaylar = OlaySec(s);
        olaySirasi = 0;
        Egimler(iz, out egimKayma, out egimAci);
        if (s is Balta b) { b.IncelemeBasladi(); }
        // dönme merkezi: sağ elin tuttuğu yer (kamera uzayı); kemik yoksa silahın tepme merkezi
        Transform el = Bul(s.transform, "hand_r");
        pivot = el != null ? cam.InverseTransformPoint(el.position) : new Vector3(0.2f, -0.2f, 0.4f);
        aktif = true; iptal = false; sertIptal = false; horozYapildi = false; cevirSesi = false; horozInik = false; elSonusSilah = null; ortamTaze = true; dolguYerTaze = true;
        iptalHizli = false; savurmaDevraldi = false; nefesTutuluyor = false; parlitiPencere = -1;
        t = 0f; cevirmeAcisi = 0f; surguZ = 0f; horozTik = 0;
        calanlar.Clear();
        MagnumHazirla(s);
        GovdeHazirla(s);
        DugmeHazirla(s, kok);
        SurguHazirla(s);
        tusIpucu = true;
        return true;
    }

    // dışarıdan da (test): çabucak yerine dön
    public void Iptal()
    {
        if (!aktif || iptal) return;
        iptal = true;
        iptalBas = t;
        iptalHizli = HizliBitir;
        dolguIptal0 = dolguWi;
        iptalSurgu = surguZ;
        bilek0 = magnumBilek;
        solKolW0 = solKolW;
        // pompalının indirilmiş horozları geri kurulsun, keleşin geride bekleyen kolu bırakılsın
        if (silah is Pompalı && horozInik) silah.IncelemeHorozKur(0.08f, 0.04f);
        horozInik = false; horozTik = 0;
        if (silah != null) silah.IncelemeKurmaKes();
        bool ucustaB = BaltaYakalamaAni > iptalBas;   // havadaki baltanın sesleri ve yakalama tıkı sürer
        if (!ucustaB) SesleriKes();
        if (silah is Balta && !ucustaB && nefesTutuluyor) Nefes(NefesIstegi.Birak);
    }

    // 08.12 ateş / nişan / şarjör (sniper, magnum): gövde, parmaklar ve sürgü aynı karede tabana, kök 0.2 sn'de yerine
    public void IptalSert()
    {
        if (!aktif) return;
        if (!iptal) Iptal();
        sertIptal = true;
        cevirmeAcisi = 0f; acik0 = 0f; iptalSurgu = 0f; magnumBilek = bilek0 = 0f;
        if (govde != null) { govde.localPosition = govdeTabanKonum; govde.localRotation = govdeTabanDonus; }
        SurguYaz(0f);
    }

    // 08.12 SilahTemel.AtesBaslat alev ve izin yerini okumadan önce çağırır: incelemedeki sniper / magnum boşta pozunda ateşlesin
    // (alev ve iz dönmüş namludan çıkıyordu); kök, gövde ve sürgü aynı karede tabana, inceleme biter
    public static void AtesOncesi(SilahTemel s)
    {
        var o = Instance;
        if (o == null || !o.aktif || o.silah != s || !AyniKare(s)) return;
        Transform kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        o.SesleriKes();
        // sol el düğmedeyse ateş beklemez, el kundağa 0.26 sn'de döner
        bool elKaldi = s is Sniper && o.DugmeAgirligi > 0f;
        if (elKaldi && !o.iptal) o.iptalBas = o.t;
        o.Bitir(kok);
        if (elKaldi) o.elSonusSilah = s;
    }

    void MagnumHazirla(SilahTemel s)
    {
        govde = null; tetik = null; sagEl = null; mSolUst = mSolAlt = mSolEl = null; solKolW = solKolW0 = 0f; parmaklar.Clear();
        mSagZincir = null; isaretParmak = null; elTaraf = 1f;
        if (!(s is Magnum)) return;
        sagEl = Bul(s.transform, "hand_r");
        mSagZincir = Zincir(s.transform, "r");
        mSolUst = Bul(s.transform, "upperarm_l"); mSolAlt = Bul(s.transform, "lowerarm_l"); mSolEl = Bul(s.transform, "hand_l");
        govde = Bul(s.transform, "gun_complete_v2");
        if (govde == null) govde = Bul(s.transform, "Silah");
        tetik = govde != null ? Bul(govde, "trigger") : null;
        if (cam == null) cam = gm != null && gm.benimCam != null ? gm.benimCam.transform : null;
        if (govde != null)
        {
            govdeTabanKonum = govde.localPosition; govdeTabanDonus = govde.localRotation;
            // 08.12 eksen kameranın sağı değil, silahın kendi yanal ekseni (namluya dik, kamera sağına en yakın yön; modelin ekseni 12 derece içindeyse
            // ona oturur: gövdenin x'i). Kameranın sağıyla dönünce silah yana burkuluyordu (tur ortasında ~28 derece duruş hatası)
            Transform tambur = Bul(govde, "chamber");
            Transform agiz = s.AtesParticle != null ? s.AtesParticle.transform : null;
            Vector3 sag = cam != null ? cam.right : Vector3.right, yukariK = cam != null ? cam.up : Vector3.up;
            Vector3 namlu = tambur != null && agiz != null && (agiz.position - tambur.position).sqrMagnitude > 1e-6f
                ? (agiz.position - tambur.position).normalized : (cam != null ? cam.forward : Vector3.forward);
            Vector3 yanal = Vector3.ProjectOnPlane(sag, namlu);
            yanal = yanal.sqrMagnitude > 1e-6f ? yanal.normalized : sag;
            eksenYerel = EksenOturt(govde.InverseTransformDirection(yanal).normalized);
            yanal = govde.TransformDirection(eksenYerel).normalized;
            Vector3 yukari = Vector3.Cross(namlu, yanal).normalized;
            if (Vector3.Dot(yukari, yukariK) < 0f) yukari = -yukari;
            namluYerel = govde.InverseTransformDirection(namlu).normalized;
            // dönme merkezi: tetik korkuluğu + silahın kendi yukarı / ileri yönünde kayma; gövde uzayında saklanır
            // 08.12 gece: silah korkuluktaki işaret parmağının etrafında döner (parmak mil olur, korkulukta kalır); eskiden merkez parmaktan
            // 2.3 cm uzaktaydı, dönerken korkuluk parmağın içinden geçiyordu
            Vector3 p = tetik != null ? TetikMerkezi() : govde.position;
            p = IsaretNoktasi(s, p);
            p += yukari * magnumPivotYukari + namlu * magnumPivotIleri;
            pivotYerel = govde.InverseTransformPoint(p);
            // dönerken silah eksende işaret parmağının ucuna doğru kayar (avuçtan ve öbür parmaklardan uzaklaşır)
            Transform i1 = Bul(s.transform, "index_01_r"), i4 = Bul(s.transform, "index_03_r_end");
            kaymaIsaret = i1 != null && i4 != null && Vector3.Dot(i4.position - i1.position, yanal) < 0f ? -1f : 1f;
            yanalD = yanal * kaymaIsaret;
            pivotD = p;
            // 11.12: avuç silah düzleminin hangi yanında (işaret parmağı kökü); el o yana kayar
            if (i1 != null && Mathf.Abs(Vector3.Dot(i1.position - p, yanal)) > 1e-4f) elTaraf = Mathf.Sign(Vector3.Dot(i1.position - p, yanal));
        }
        // açılacak parmaklar: orta / yüzük / serçe + baş parmak (işaret parmağı korkulukta kalır). Eksen kemik adlarından değil
        // kavrama pozundaki bükülmeden: boğum yönü ile sonraki boğumun sapması (avuca doğru) -> dik eksen; + yön açılma olacak şekilde işaretlenir
        // 08.12 gece: açılma sabit derece değil, her boğum düze yakın (6 derece) açılır (serçe geri bükülüyordu); parmaklar avucun önünde
        // ileri uzanır. Baş parmak düzleşip silah düzleminden dışa açılır
        Transform el = Bul(s.transform, "hand_r");
        float kivrimAci = TestParmakKivrim >= 0f ? TestParmakKivrim : parmakKivrim, basDis = TestBasParmakDis >= 0f ? TestBasParmakDis : basParmakDis;
        // 11.12: işaret parmağı da düzleşme açılarıyla alınır ama parmaklar listesine girmez (kanca: IsaretKanca)
        foreach (var ad in new[] { "middle", "ring", "pinky", "thumb", "index" })
        {
            Transform k1 = Bul(s.transform, ad + "_01_r"), k2 = Bul(s.transform, ad + "_02_r"), k3 = Bul(s.transform, ad + "_03_r"), k4 = Bul(s.transform, ad + "_03_r_end");
            if (k1 == null || k2 == null || k3 == null || k4 == null || el == null) continue;
            Vector3 d1 = (k2.position - k1.position).normalized, d2 = (k3.position - k2.position).normalized;
            Vector3 d3 = (k4.position - k3.position).normalized;
            Vector3 kivrim = (d2 - Vector3.Project(d2, d1)) + (d3 - Vector3.Project(d3, d1));
            Vector3 eksen = kivrim.sqrMagnitude > 1e-8f ? Vector3.Cross(d1, kivrim.normalized).normalized : Vector3.Cross(d1, cam != null ? cam.up : Vector3.up).normalized;
            Vector3 v = Quaternion.AngleAxis(10f, eksen) * d1;
            if (kivrim.sqrMagnitude > 1e-8f && Vector3.Dot(v - d1, kivrim) > 0f) eksen = -eksen;
            var kemikler = new[] { k1, k2, k3 };
            var p = new Parmak { kemik = kemikler, derece = new float[3], eksenYerel = new Vector3[3] };
            var yer = new[] { (ad == "thumb" ? k1 : el).position, k1.position, k2.position, k3.position, k4.position };
            for (int i = 0; i < 3; i++)
            {
                Vector3 once = yer[i + 1] - yer[i], sonra = yer[i + 2] - yer[i + 1];
                float buk = -Vector3.SignedAngle(Vector3.ProjectOnPlane(once, eksen), Vector3.ProjectOnPlane(sonra, eksen), eksen);
                p.derece[i] = Mathf.Clamp(buk - (ad == "index" ? ParmakDuz : kivrimAci), 0f, 90f);
                p.eksenYerel[i] = kemikler[i].parent.InverseTransformDirection(eksen);
            }
            if (ad == "thumb")
            {
                // baş parmak kökü: ucu silah düzleminden dışa döner. 11.12: avuç tarafına (eskiden ucun bulunduğu yana açılıyordu, uç kabzayı
                // saran yandaydı, açılınca tamburun süpürdüğü dilimin içinde kalıyordu)
                Vector3 dis = yanalD * (kaymaIsaret * elTaraf);
                Vector3 ab = Vector3.Cross(k4.position - k1.position, dis);
                if (ab.sqrMagnitude > 1e-10f) { p.eksenYerel[0] = k1.parent.InverseTransformDirection(ab.normalized); p.derece[0] = basDis; }
            }
            p.uc = k4;
            if (ad == "index") isaretParmak = p; else parmaklar.Add(p);
        }
    }

    const float ParmakDuz = 6f, BasParmakDis = 30f;
    // 11.12: parmaklar açıkken silahın eksende parmak ucuna kayması (metre); kanca mile dizildiğinden artık gerekmiyor olabilir (tarama)
    public float magnumKayma = 0.011f;
    public static float TestMagnumKayma = -1f;
    float kaymaIsaret = 1f;
    Vector3 yanalD = Vector3.right, pivotD;

    // işaret parmağının (sağ) verilen noktaya en yakın yeri; parmak yoksa nokta
    static Vector3 IsaretNoktasi(SilahTemel s, Vector3 c)
    {
        var z = new[] { "index_01_r", "index_02_r", "index_03_r", "index_03_r_end" }.Select(a => Bul(s.transform, a)).ToArray();
        if (z.Any(x => x == null)) return c;
        Vector3 en = c; float enD = float.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            Vector3 a = z[i].position, ab = z[i + 1].position - a;
            Vector3 q = a + ab * Mathf.Clamp01(Vector3.Dot(c - a, ab) / Mathf.Max(1e-9f, ab.sqrMagnitude));
            if ((q - c).sqrMagnitude < enD) { enD = (q - c).sqrMagnitude; en = q; }
        }
        return en;
    }

    // modelin kendi eksenine yakınsa (12 derece) ona otur
    static Vector3 EksenOturt(Vector3 v)
    {
        Vector3 en = v; float enAci = 12f;
        foreach (var e in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
        {
            float a = Vector3.Angle(v, e);
            if (a < enAci) { enAci = a; en = e; }
        }
        return en;
    }

    static Transform Bul(Transform kok, string ad)
    {
        foreach (var tr in kok.GetComponentsInChildren<Transform>(true)) if (tr.name == ad) return tr;
        return null;
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    // baştaki ve sondaki %20'de hızlanıp yavaşlar, arası düz hız
    static float DuzYumusak(float x)
    {
        const float a = 0.2f;
        x = Mathf.Clamp01(x);
        if (x < a) return 0.5f * x * x / (a * (1f - a));
        if (x > 1f - a) return 1f - 0.5f * (1f - x) * (1f - x) / (a * (1f - a));
        return (x - 0.5f * a) / (1f - a);
    }

    // monoton kübik (Fritsch-Butland): uçlarda ve dönüş noktalarında eğim 0, aşma yok; aradaki anahtarlardan durmadan geçer
    static void Egimler(Anahtar[] iz, out Vector3[] mk, out Vector3[] ma)
    {
        int n = iz.Length;
        mk = new Vector3[n]; ma = new Vector3[n];
        for (int i = 1; i < n - 1; i++)
            for (int c = 0; c < 3; c++)
            {
                mk[i][c] = Egim(iz[i - 1].t, iz[i].t, iz[i + 1].t, iz[i - 1].kayma[c], iz[i].kayma[c], iz[i + 1].kayma[c]);
                ma[i][c] = Egim(iz[i - 1].t, iz[i].t, iz[i + 1].t, iz[i - 1].aci[c], iz[i].aci[c], iz[i + 1].aci[c]);
            }
    }

    static float Egim(float t0, float t1, float t2, float y0, float y1, float y2)
    {
        float h0 = t1 - t0, h1 = t2 - t1;
        float d0 = (y1 - y0) / Mathf.Max(1e-4f, h0), d1 = (y2 - y1) / Mathf.Max(1e-4f, h1);
        if (d0 * d1 <= 0f) return 0f;
        return 3f * (h0 + h1) / ((2f * h1 + h0) / d0 + (h1 + 2f * h0) / d1);
    }

    static float Hermite(float y0, float y1, float m0, float m1, float h, float s)
    {
        float s2 = s * s, s3 = s2 * s;
        return (2f * s3 - 3f * s2 + 1f) * y0 + (s3 - 2f * s2 + s) * h * m0 + (-2f * s3 + 3f * s2) * y1 + (s3 - s2) * h * m1;
    }

    void Ornekle(float zaman, out Vector3 kayma, out Vector3 aci)
    {
        if (zaman <= iz[0].t) { kayma = iz[0].kayma; aci = iz[0].aci; return; }
        for (int i = 1; i < iz.Length; i++)
        {
            if (zaman > iz[i].t) continue;
            float h = Mathf.Max(0.001f, iz[i].t - iz[i - 1].t), s = (zaman - iz[i - 1].t) / h;
            kayma = aci = Vector3.zero;
            for (int c = 0; c < 3; c++)
            {
                kayma[c] = Hermite(iz[i - 1].kayma[c], iz[i].kayma[c], egimKayma[i - 1][c], egimKayma[i][c], h, s);
                aci[c] = Hermite(iz[i - 1].aci[c], iz[i].aci[c], egimAci[i - 1][c], egimAci[i][c], h, s);
            }
            return;
        }
        kayma = iz[iz.Length - 1].kayma; aci = iz[iz.Length - 1].aci;
    }

    void LateUpdate()
    {
        LateUpdateIc();
        // dolgu ışığı bu karenin son el pozuna (IK sonrası) oturur
        if (dolgu != null && dolgu.gameObject.activeSelf) DolguKonum();
        BakisYaz(); ParlitiYaz();
    }

    void LateUpdateIc()
    {
        if (TestParmakAcik > 0f && SilahTemel.Eldeki is Magnum && parmaklar.Count == 0) MagnumHazirla(SilahTemel.Eldeki);
        if (!aktif)
        {
            if (dolgu != null && dolgu.gameObject.activeSelf) DolguKapat();
            if (elSonusSilah != null) ElSonusu();
            if (TestParmakAcik > 0f) ParmaklariAc(TestParmakAcik);
            return;
        }
        Transform kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (kok == null) { Bitir(kok); return; }
        // devralındıysa aynı karede (yeni hareketin LateUpdate'inden önce) bırak; balta kökü sürmüyor, o kendi dönüşünü yapar
        if (KokDevralindi && !(silah is Balta)) { HemenBitir(kok); return; }
        // 08.12 nişan / şarjör bu karede başladıysa gövde silahın kendi LateUpdate'inden (nişan hedefi hesabı) önce tabana
        if (!sertIptal && AyniKare(silah) && (SilahTemel.SarjorDegisiyorMu || (silah is Magnum mg && mg.NisanOrani > 0f)
                                              || (silah is Sniper sn && sn.Scope != null && sn.Scope.activeSelf))) IptalSert();
        float dt = Time.deltaTime;
        // 12.12 his: kök devralınınca (bomba / değişim / onarım / sahne) havadaki balta 3 kat hızlı yakalanır
        float hiz = iptal && iptalHizli && t < BaltaYakalamaAni ? BaltaHizliSaat : 1f;
        t = TestSabitZaman >= 0f ? TestSabitZaman : t + dt * hiz;
        // dolgu ışığı girişte 0.25 sn'de yanar, bitişten 0.2 sn önce ya da iptalde 0.2 sn'de söner (havadaki baltada yakalamadan sonra)
        DolguYaz(iptal ? dolguIptal0 * (1f - Mathf.Clamp01((t - BaltaYakalamaAni) / Mathf.Max(0.01f, iptalSuresi)))
                       : Mathf.Clamp01(t / DolguGiris) * Mathf.Clamp01(((silah is Balta ? BaltaSuresi : iz[iz.Length - 1].t) - t) / DolguCikis));
        if (silah is Balta bs)
        {
            // kollar Balta.LateUpdate'te BaltaPozu ile kurulur; burada süre, sesler ve iptal
            float yak = BaltaYakalamaAni;
            bool ucustaIptal = iptal && yak > iptalBas;
            // iptalden sonra savuruş başladıysa inceleme kolları bir daha sürmez (savuruş bitince poza sıçramasın)
            if (iptal && bs.Savuruyor && !savurmaDevraldi) { savurmaDevraldi = true; if (nefesTutuluyor) Nefes(NefesIstegi.Birak); }
            if (iptal && (ucustaIptal ? t >= yak + BaltaIptalDonus : t - iptalBas >= BaltaIptalSuresi)) Bitir(kok);
            else if (!iptal && t >= BaltaSuresi) { Titret("bitis", -0.12f, 0.1f); Bitir(kok); }
            else if (!iptal || (ucustaIptal && !savurmaDevraldi && t <= yak + BaltaYakalamaOlay)) OlaylariIsle();
            return;
        }
        float sure = iz[iz.Length - 1].t;

        Vector3 kayma; Vector3 aci;
        float acik;
        if (iptal)
        {
            // kaldığı pozdan çabucak sıfıra
            float u = Yumusak((t - iptalBas) / Mathf.Max(0.01f, iptalSuresi));
            kayma = Vector3.Lerp(sonKayma, Vector3.zero, u);
            Quaternion q0 = Quaternion.Slerp(sonDonus, Quaternion.identity, u);
            if (sertIptal) { cevirmeAcisi = 0f; acik = 0f; }
            else
            {
                cevirmeAcisi = Mathf.Lerp(cevirmeAcisi, Mathf.Round(cevirmeAcisi / 360f) * 360f, u);
                acik = Mathf.Min(acik0, 1f - u);
            }
            Uygula(kok, kayma, q0);
            GovdeSabitle(kok);
            ElKaydir(acik);
            MagnumUygula(acik);
            BilekUygula(sertIptal ? 0f : bilek0 * (1f - u));
            SolKolIndir(kok, solKolW0 * (1f - u));
            // açık sürgü kökle birlikte kapanır; sol el düğmedeyse kundağa düz hızla döner (yumuşak eğride el bir karede 8.7 cm gidiyordu)
            if (silah is Sniper) { surguZ = iptalSurgu * (1f - u); SurguYaz(surguZ); DugmeCevir(kok, iptalBas, ElSonusCarpani()); }
            if (u >= 1f) { var s0 = silah; bool elKaldi = s0 is Sniper && DugmeAgirligi > 0f; Bitir(kok); if (elKaldi) elSonusSilah = s0; }
            return;
        }

        // test: düğme pozu değiştiyse iz yeniden kurulur
        if (silah is Sniper && TestDugme != sonTestDugme)
        {
            sonTestDugme = TestDugme;
            iz = SniperIzi();
            Egimler(iz, out egimKayma, out egimAci);
        }
        Ornekle(t, out kayma, out aci);
        // tutuşta canlılık: el hiç donmuş durmasın (çok küçük, başta ve sonda sıfır)
        float can = Mathf.Sin(Mathf.Clamp01(t / sure) * Mathf.PI);
        aci += new Vector3(Mathf.PerlinNoise(t * 0.9f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t * 0.8f) - 0.5f, 0f) * (1.4f * can);
        Quaternion q = Quaternion.Euler(aci.x, aci.y, aci.z);
        sonKayma = kayma; sonDonus = q;
        Uygula(kok, kayma, q);
        GovdeSabitle(kok);
        // sürgü sesle aynı karede geri gelir, açık durur, kapanır; sol el düğmeye gidip çevirir
        if (silah is Sniper) { surguZ = SurguEgrisi(t); SurguYaz(surguZ); DugmeCevir(kok, t, 1f); }

        OlaylariIsle();
        acik = 0f;
        if (silah is Magnum)
        {
            float cb = magnumCevirmeBasi, cs = magnumCevirmeSuresi, tc = cb + cs;
            float S = magnumYon * 360f * magnumTur;
            // 26.11: dönüşün sesi (her turda bir hava savruluşu, sonda kabza avuca); süreler 0.9 sn / 2 tura göre kesildi, farklıysa perde uyar
            if (!cevirSesi && t >= cb)
            {
                cevirSesi = true;
                Ses(k => k.magnumCevir, 0.5f, Mathf.Clamp(0.9f / Mathf.Max(0.1f, cs), 0.75f, 1.35f));
            }
            if (t < tc)
            {
                // başta yavaş, ortada hızlı, sonda yavaşlar ama tam durmadan yakalanır
                float u = Mathf.Clamp01((t - cb) / cs);
                cevirmeAcisi = S * ((1f - magnumSonHiz) * u * u * (3f - 2f * u) + magnumSonHiz * u);
            }
            // 08.12 akşam: yakalanınca silah avuçta durur, kalan hız bileğe geçer (BilekEgrisi'nde sönümlü dalış)
            else cevirmeAcisi = S;
            // parmaklar çevirmeden önce açılır, yakalarken kapanır; 08.12 akşam yavaşladı (bir karede 12 dereceden fazla oynamasın)
            acik = t < cb ? Yumusak((t - (cb - ParmakAcma)) / ParmakAcma) : t < tc - ParmakKapamaOnce ? 1f : 1f - Yumusak((t - (tc - ParmakKapamaOnce)) / ParmakKapama);
            if (!horozYapildi && t >= tc)
            {
                horozYapildi = true;
                Ses(k => k.magnumHoroz, 0.5f, 1f);
                Titret("yakalama", 0.2f, 0.35f);
            }
            // 11.12: parmaklar açılırken el silah düzleminden dışarı kayar, işaret parmağı mile dizilir; yakalarken geri gelir
            ElKaydir(acik);
            MagnumUygula(acik);
            BilekUygula(BilekEgrisi(t, cb, tc, Mathf.Abs(S) * magnumSonHiz / cs));
            SolKolIndir(kok, Yumusak(t / SolKolSure) * (1f - Yumusak((t - (sure - SolKolSure)) / SolKolSure)));
        }
        acik0 = acik;
        // 08.12 bitişte silah ele oturur: küçük titreme
        if (t >= sure) { Titret("bitis", -0.12f, 0.1f); Bitir(kok); }
    }

    float acik0;

    // silaha özgü anlık olaylar (ses, kurma, horoz): sırası gelenler bir kez
    void OlaylariIsle()
    {
        while (olaylar != null && olaySirasi < olaylar.Length && t >= olaylar[olaySirasi].t)
        {
            olaylar[olaySirasi].is_(this);
            olaySirasi++;
        }
        // 08.12 pompalı: horoz kurulup yerine oturduğu karede tık; kıpırdamayan (boş namlunun inik) horozda tık yok
        for (int i = 0; i < 2 && horozTik != 0 && silah != null; i++)
            if ((horozTik & (1 << i)) != 0 && silah.IncelemeHorozOturdu(i == 1))
            {
                horozTik &= ~(1 << i);
                Ses(k => k.magnumHoroz, i == 0 ? 0.35f : 0.32f, i == 0 ? 0.9f : 0.86f);
                Titret(i == 0 ? "horoz_sol" : "horoz_sag", 0.12f, 0.15f);
            }
    }

    // ---------------------------------------------------------------- omuzlar gövdede (24.11 akşam)
    // kullanıcı: "keleşte hâlâ el kameranın içine geçiyor": kök dönünce kollar omuzlarıyla birlikte dönüyor, sol kolun açık omuz ucu
    // görüntüye giriyordu (sadece el kemiğine bakan ölçüm bunu kaçırmıştı). Kol kökü her karede kökün dönüşü yokmuş gibi yerine alınır,
    // eller iki kemikli IK ile silahta kalır (bileğin burulmasının yarısını önkol alır)
    public static bool TestGovdeSabitKapali;
    Transform kolKok;
    Transform[] solZincir, sagZincir;

    void GovdeHazirla(SilahTemel s)
    {
        kolKok = null; solZincir = sagZincir = null;
        if (s is Balta || s is Magnum) return;
        Transform ul = Bul(s.transform, "upperarm_l"), ur = Bul(s.transform, "upperarm_r"), model = Bul(s.transform, "Silah");
        if (ul == null || ur == null) return;
        for (var p = ul.parent; p != null && p != s.transform; p = p.parent)
            if (ur.IsChildOf(p)) { if (model == null || !model.IsChildOf(p)) kolKok = p; break; }
        if (kolKok == null) return;
        solZincir = Zincir(s.transform, "l");
        sagZincir = Zincir(s.transform, "r");
        if (solZincir == null || sagZincir == null) kolKok = null;
    }

    static Transform[] Zincir(Transform k, string y)
    {
        Transform u = Bul(k, "upperarm_" + y), a = Bul(k, "lowerarm_" + y), e = Bul(k, "hand_" + y);
        return u != null && a != null && e != null ? new[] { u, a, e } : null;
    }

    public string GovdeKokAdi => kolKok != null ? kolKok.name : "-";

    void GovdeSabitle(Transform kok)
    {
        if (TestGovdeSabitKapali || kolKok == null || kok == null || kok.parent == null) return;
        if (Quaternion.Angle(kok.localRotation, Quaternion.identity) < 0.01f && kok.localPosition.sqrMagnitude < 1e-8f) return;
        // ellerin silahtaki yeri (hedef)
        Vector3 solHedef = solZincir[2].position, sagHedef = sagZincir[2].position;
        Quaternion solDonus = solZincir[2].rotation, sagDonus = sagZincir[2].rotation;
        TabanEkle(kolKok);
        foreach (var z in new[] { solZincir, sagZincir }) foreach (var t in z) { TabanEkle(t); TabanEkle(t.parent); }
        // kol kökü: kökün bu karedeki dönüşü / kayması yokmuş gibi
        Transform ust = kok.parent;
        Quaternion geri = ust.rotation * Quaternion.Inverse(kok.localRotation) * Quaternion.Inverse(ust.rotation);
        Vector3 yerel = ust.InverseTransformPoint(kolKok.position) - kok.localPosition;
        kolKok.position = ust.TransformPoint(Quaternion.Inverse(kok.localRotation) * yerel);
        kolKok.rotation = geri * kolKok.rotation;
        IkCoz(solZincir[0], solZincir[1], solZincir[2], solHedef, solDonus);
        IkCoz(sagZincir[0], sagZincir[1], sagZincir[2], sagHedef, sagDonus);
    }

    // animatör kol kemiklerini her karede yazmıyor: IK dönüşleri birikip kolu patlatıyordu. Yazdığımız kemikler karenin başında
    // IK'dan önceki yerel hallerine döner (Update; animatör yazıyorsa zaten üstüne yazar)
    readonly List<(Transform t, Vector3 p, Quaternion r)> kolTaban = new List<(Transform, Vector3, Quaternion)>();
    void TabanEkle(Transform t)
    {
        if (t == null) return;
        foreach (var k in kolTaban) if (k.t == t) return;
        kolTaban.Add((t, t.localPosition, t.localRotation));
    }
    void KolTabanaDon()
    {
        foreach (var (t, p, r) in kolTaban) if (t != null) { t.localPosition = p; t.localRotation = r; }
        kolTaban.Clear();
    }

    // ---------------------------------------------------------------- sniper sol eli: dürbün düğmesi (taret) ve sürgü
    // 08.12 akşam (kullanıcı: "önceki gösterme animasyonundaki üstündeki vidayı çevirme animasyonunu kaldırmışsın, bu olmamalı; tekrar ekle,
    // eklemler ve görünümü düzgün olsun"): düğme geri geldi. 24.11'deki el kapağı kundak gibi yumrukla kavrıyor, dürbünü kapatıyordu. Şimdi sol
    // el kundaktan sol alttan kalkar, baş parmak ve işaret ucu kapağı iki yanından kıstırır (orta destekler), avuç kapaktan uzak durur. Kapak
    // dürbün örgüsünün parçası (ayrı düğüm değil): tırtıllı ve yuvarlak olduğu için parmaklar kapakla birlikte eksende üç tık döner
    Transform solUst, solAlt, solEl;
    bool dugmeVar;
    Vector3 dugmeTepeKok, dugmeEksenKok;
    float dugmeR, dugmeBoy;
    // kıstırma pozunda (el dönüşü çerçevesi, metre): baş parmak ve işaret ucu, avuç ortası
    Vector3 basUcEl, isaretUcEl, avucEl;
    // parmak boğumu: kıstırma pozundaki yerel dönüşü
    class Bogum { public Transform k; public Quaternion hedef; }
    readonly List<Bogum> bogumlar = new List<Bogum>();
    public float DugmeAgirligi { get; private set; }
    public bool DugmeBulundu => dugmeVar;
    // düğme kapağının ortası ve ekseni (dünya)
    public Vector3 DugmeDunya => dugmeVar && BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku.TransformPoint(dugmeTepeKok - dugmeEksenKok * (dugmeBoy * 0.5f)) : Vector3.zero;
    public Vector3 DugmeEksenDunya => dugmeVar && BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku.TransformDirection(dugmeEksenKok) : Vector3.up;
    public float DugmeYaricap => dugmeR;
    // test: kıstırmada uçların hedefe kalan toplam uzaklığı ve baş - işaret ucu arası (m)
    public float DugmeKapama { get; private set; }
    public float DugmeUcAraligi { get; private set; }
    public Transform SolEl => solEl;
    public Vector3 TutusMerkeziDunya { get; private set; }

    void DugmeHazirla(SilahTemel s, Transform kok)
    {
        dugmeVar = false; DugmeAgirligi = 0f; bogumlar.Clear();
        solEl = s is Sniper ? Bul(s.transform, "hand_l") : null;
        TutusMerkeziDunya = solEl != null ? solEl.position : Vector3.zero;
        if (solEl == null || kok == null) return;
        solUst = Bul(s.transform, "upperarm_l"); solAlt = Bul(s.transform, "lowerarm_l");
        MeshFilter durbun = null;
        foreach (var mf in s.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh != null && mf.sharedMesh.isReadable && mf.sharedMesh.name.ToLowerInvariant().Contains("scope")) { durbun = mf; break; }
        if (solUst == null || solAlt == null || durbun == null) return;
        // eksen: dürbünün kendi eksenlerinden kökün yukarısına en yakını
        Vector3 eksen = Vector3.up; float enA = 999f;
        foreach (var e in new[] { durbun.transform.up, -durbun.transform.up, durbun.transform.right, -durbun.transform.right, durbun.transform.forward, -durbun.transform.forward })
        {
            Vector3 ek = kok.InverseTransformDirection(e).normalized;
            if (Vector3.Angle(ek, Vector3.up) < enA) { enA = Vector3.Angle(ek, Vector3.up); eksen = ek; }
        }
        var v = durbun.sharedMesh.vertices;
        var m = durbun.transform.localToWorldMatrix;
        var p = new Vector3[v.Length];
        float ust = float.MinValue; int tepeI = 0;
        for (int i = 0; i < v.Length; i++)
        {
            p[i] = kok.InverseTransformPoint(m.MultiplyPoint3x4(v[i]));
            float h = Vector3.Dot(p[i], eksen);
            if (h > ust) { ust = h; tepeI = i; }
        }
        Vector3 top = Vector3.zero; int n = 0;
        for (int i = 0; i < p.Length; i++)
            if (Vector3.Dot(p[i], eksen) > ust - 0.003f && Vector3.ProjectOnPlane(p[i] - p[tepeI], eksen).magnitude < 0.035f) { top += p[i]; n++; }
        Vector3 orta = top / Mathf.Max(1, n);
        orta -= eksen * Vector3.Dot(orta, eksen);
        // kapak: tepeden aşağı 1 mm dilimlerde en büyük yarıçap; yan duvarın köşesiz dilimleri atlanır, yarıçap %90'ın altına inince boyun
        var dilim = new float[30];
        for (int i = 0; i < p.Length; i++)
        {
            int k = (int)((ust - Vector3.Dot(p[i], eksen)) / 0.001f);
            if (k < 0 || k >= dilim.Length) continue;
            float r = Vector3.ProjectOnPlane(p[i] - orta, eksen).magnitude;
            if (r < 0.04f && r > dilim[k]) dilim[k] = r;
        }
        float r0 = Mathf.Max(dilim[0], Mathf.Max(dilim[1], dilim[2]));
        int sonGenis = 2;
        for (int k = 3; k < dilim.Length; k++)
        {
            if (dilim[k] <= 0f) continue;
            if (dilim[k] < 0.9f * r0) break;
            r0 = Mathf.Max(r0, dilim[k]); sonGenis = k;
        }
        if (r0 < 0.004f) return;
        dugmeR = r0; dugmeBoy = (sonGenis + 1.5f) * 0.001f;
        dugmeEksenKok = eksen; dugmeTepeKok = orta + eksen * ust;
        if (!ParmakHazirla(s)) return;
        dugmeVar = true;
    }

    // kıstırma pozu: baş parmak ve işaret ucu kapağın çapı + iki parmak yastığı aralıkla karşı karşıya, ikisinin ortası avuçtan kavrayıştakinin
    // %80'i uzaklıkta (avuç kapaktan uzak kalsın). Parmaklar uca doğru bükülerek (yalnız kendi bükülme eksenlerinde, 3-88 derece; geri bükülme
    // yok) hedefe getirilir, baş parmağın kökü serbest döner. 08.12 gece 2. tur (Fable: "diğer üç parmak yarı açık, yumruk değil"): orta /
    // yüzük / serçe kavrayıştan yarı açık duruşa (köke yakın boğum 35-45, ortası 45-50, uç 25-30 derece)
    const float DugmeOrtaPay = 0.8f;
    static readonly Vector3[] YariAcik = { new Vector3(35f, 45f, 25f), new Vector3(40f, 50f, 30f), new Vector3(45f, 50f, 30f) };
    bool ParmakHazirla(SilahTemel s)
    {
        Transform[] Zincir(string ad) { var z = new[] { solEl, Bul(s.transform, ad + "_01_l"), Bul(s.transform, ad + "_02_l"), Bul(s.transform, ad + "_03_l"), Bul(s.transform, ad + "_03_l_end") }; return z.Any(x => x == null) ? null : z; }
        Transform[] bas = Zincir("thumb"), isr = Zincir("index"), orta = Zincir("middle"), yuzuk = Zincir("ring"), serce = Zincir("pinky");
        if (bas == null || isr == null || orta == null || yuzuk == null || serce == null) return false;
        var kemikler = new[] { bas[1], bas[2], bas[3], isr[1], isr[2], isr[3], orta[1], orta[2], orta[3], yuzuk[1], yuzuk[2], yuzuk[3], serce[1], serce[2], serce[3] };
        var taban = kemikler.Select(k => k.localRotation).ToArray();
        // yarı açık üç parmak: her boğum kendi bükülme ekseninde (kemiğin x'i) hedef açıya
        var ucler = new[] { orta, yuzuk, serce };
        for (int f = 0; f < 3; f++)
            for (int j = 1; j <= 3; j++)
            {
                var z = ucler[f];
                Vector3 eks = z[j].right, once = z[j].position - z[j - 1].position, sonra = z[j + 1].position - z[j].position;
                float simdi = Vector3.SignedAngle(Vector3.ProjectOnPlane(once, eks), Vector3.ProjectOnPlane(sonra, eks), eks);
                z[j].rotation = Quaternion.AngleAxis(YariAcik[f][j - 1] - simdi, eks) * z[j].rotation;
            }
        Vector3 avuc = solEl.position;
        foreach (var ad in new[] { "index", "middle", "ring", "pinky" }) { var k1 = Bul(s.transform, ad + "_01_l"); avuc += k1 != null ? k1.position : solEl.position; }
        avuc /= 5f;
        Vector3 t0 = bas[4].position, i0 = isr[4].position, m0 = (t0 + i0) * 0.5f, u = (i0 - t0).normalized;
        float d = 2f * (dugmeR + DugmeYastik);
        Vector3 m = avuc + (m0 - avuc) * DugmeOrtaPay;
        Vector3 tH = m - u * (d * 0.5f), iH = m + u * (d * 0.5f);
        // orta parmak işaretin yanında destekler, ucu kapaktan 1.2 cm açıkta (değmez); yüzük / serçe yarı açık kalır
        Vector3 oH = iH + (orta[1].position - isr[1].position) * 0.9f + (iH - m).normalized * 0.012f;
        for (int n = 0; n < 40; n++)
        {
            ParmakCcd(isr, iH, false);
            ParmakCcd(orta, oH, false);
            ParmakCcd(bas, tH, true);
        }
        DugmeUcAraligi = (isr[4].position - bas[4].position).magnitude;
        DugmeKapama = (isr[4].position - iH).magnitude + (bas[4].position - tH).magnitude;
        Quaternion ters = Quaternion.Inverse(solEl.rotation);
        basUcEl = ters * (bas[4].position - solEl.position);
        isaretUcEl = ters * (isr[4].position - solEl.position);
        avucEl = ters * (avuc - solEl.position);
        for (int i = 0; i < kemikler.Length; i++)
        {
            bogumlar.Add(new Bogum { k = kemikler[i], hedef = kemikler[i].localRotation });
            kemikler[i].localRotation = taban[i];
        }
        return true;
    }

    // bir CCD adımı: uçtan köke her boğum ucu hedefe çevirir; parmaklarda yalnız kemiğin x'i (bükülme) etrafında, 3-88 derece; baş parmağın
    // kökü serbest (adımda en çok 12 derece)
    internal static void ParmakCcd(Transform[] z, Vector3 hedef, bool basParmak)
    {
        for (int j = 3; j >= 1; j--)
        {
            Vector3 v1 = z[4].position - z[j].position, v2 = hedef - z[j].position;
            if (basParmak && j == 1)
            {
                Quaternion q = Quaternion.FromToRotation(v1, v2);
                q.ToAngleAxis(out float a, out Vector3 ek);
                if (a > 180f) a -= 360f;
                if (!float.IsNaN(ek.x)) z[j].rotation = Quaternion.AngleAxis(Mathf.Clamp(a, -12f, 12f), ek) * z[j].rotation;
                continue;
            }
            Vector3 eks = z[j].right;
            if (basParmak)
            {
                Vector3 o = z[j].position - z[j - 1].position, s2 = z[j + 1].position - z[j].position;
                if (Vector3.Angle(o, s2) > 4f) eks = Vector3.Cross(o, s2).normalized;
            }
            Vector3 once = z[j].position - z[j - 1].position, sonra = z[j + 1].position - z[j].position;
            float simdi = Vector3.SignedAngle(Vector3.ProjectOnPlane(once, eks), Vector3.ProjectOnPlane(sonra, eks), eks);
            float delta = Vector3.SignedAngle(Vector3.ProjectOnPlane(v1, eks), Vector3.ProjectOnPlane(v2, eks), eks);
            float yeni = Mathf.Clamp(simdi + delta, Mathf.Min(3f, simdi), Mathf.Max(88f, simdi));
            z[j].rotation = Quaternion.AngleAxis(yeni - simdi, eks) * z[j].rotation;
        }
    }

    // kıstırma yerleşimi: tık çizgisinin (baş -> işaret) eksen etrafındaki açısı, avucun bu çizgi etrafındaki açısı (0 = avuç kapağın altında),
    // kapak ortasına göre yükseklik (m); parmak yastığı payı (kapak yüzünden uç kemiğine)
    // 08.12 gece 2. tur (Fable): el taretin kameraya yakın sol yanında, baş parmak yakın tarafta, işaret üstte / uzak tarafta, avuç dürbün
    // çizgisinin altında, önkol ekranın sol altından gelir (yerleşim araması: InceleKemik0812 -kmAra)
    // dirsek -30'da kıstırma boyunca ekranın alt kenarına 3 cm'den yakındı (InceleTest25 üst kol kapısı): -50 ile kenarın altına iner
    const float DugmeYastik = 0.008f, DugmeAzimut = -101.25f, DugmeAvuc = -119.45f, DugmeYukseklik = 0f, DugmeDirsek = -50f;
    // kundaktan düğmeye giderken elin yayı (kök uzayı, yolun ortasında): tüfeğin solundan dolanır
    static readonly Vector3 DugmeYay = new Vector3(-0.0855f, 0.0158f, -0.01f);
    // test: kıstırma yerleşimi ve düğme pozu (azimut, avuç, yükseklik, eğim, yön, yatma, kayma x / y / z); null = sabitler
    public static float[] TestDugme;

    // kök uzayında elin kıstırma hedefi, burgu derece eksende dönmüş
    void DugmeHedef(float burgu, out Vector3 konum, out Quaternion donus)
    {
        float az = DugmeAzimut, av = DugmeAvuc, yk = DugmeYukseklik;
        if (TestDugme != null && TestDugme.Length >= 3) { az = TestDugme[0]; av = TestDugme[1]; yk = TestDugme[2]; }
        Vector3 a = dugmeEksenKok;
        Vector3 c = dugmeTepeKok - a * (dugmeBoy * 0.5f - yk);
        Vector3 u = Quaternion.AngleAxis(az, a) * Vector3.ProjectOnPlane(Vector3.right, a).normalized;
        Vector3 yon = Quaternion.AngleAxis(av, u) * -a;
        Vector3 uh = (isaretUcEl - basUcEl).normalized, mh = (isaretUcEl + basUcEl) * 0.5f;
        Vector3 vh = Vector3.ProjectOnPlane(avucEl - mh, uh).normalized;
        Quaternion q = Quaternion.LookRotation(u, yon) * Quaternion.Inverse(Quaternion.LookRotation(uh, vh));
        Quaternion r = Quaternion.AngleAxis(burgu, a);
        donus = r * q;
        konum = c - r * (q * mh);
    }

    // 08.12 gece 3. geçiş (Fable): iptalde kök 0.2 sn'de yerinde (ateş beklemez), düğmedeki sol el kundağa 0.26 sn'de döner
    const float ElIptalSuresi = 0.26f;
    SilahTemel elSonusSilah;
    float ElSonusCarpani() => 1f - Mathf.Clamp01((t - iptalBas) / ElIptalSuresi);

    // inceleme bittikten sonra elin kalan dönüşü; silah değişir, bomba ya da onarım başlarsa bırakılır
    void ElSonusu()
    {
        Transform kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (kok == null || SilahTemel.Eldeki != elSonusSilah || BombaAtici.Mesgul || SilahDegistirme.Suruyor || JeneratorOnarim.Mesgul) { elSonusSilah = null; DugmeAgirligi = 0f; return; }
        t = TestSabitZaman >= 0f ? TestSabitZaman : t + Time.deltaTime;
        float f = ElSonusCarpani();
        if (f <= 0f) { elSonusSilah = null; DugmeAgirligi = 0f; return; }
        DugmeCevir(kok, iptalBas, f);
    }

    // carpan: iptalde sönüş
    void DugmeCevir(Transform kok, float zaman, float carpan)
    {
        DugmeAgirligi = 0f;
        if (!dugmeVar || solEl == null) return;
        // gidiş / dönüş: uçları yumuşak, ortası düz hız (tepe hız ortalamanın 1.25 katı; yumuşak eğride 1.5)
        float w = zaman < DugmeGit ? 0f : zaman < DugmeVar ? DuzYumusak((zaman - DugmeGit) / (DugmeVar - DugmeGit))
                : zaman < DugmeBirak ? 1f : zaman < DugmeDon ? 1f - DuzYumusak((zaman - DugmeBirak) / (DugmeDon - DugmeBirak)) : 0f;
        w *= carpan;
        if (w <= 0.0005f) return;
        DugmeAgirligi = w;
        // tıklar -15 dereceden +6 dereceye (bilek yana sapması aralığın ortasında kalsın)
        float burgu = DugmeBurguBas;
        foreach (float tk in DugmeTiklar) burgu += TikAci * Yumusak((zaman - tk) / TikSure);
        DugmeHedef(burgu, out Vector3 hk, out Quaternion dk);
        Vector3 hedef = kok.position + kok.rotation * hk;
        Quaternion hedefDonus = kok.rotation * dk;
        // kundaktan düz değil, tüfeğin solundan yay çizerek
        Vector3 yay = TestDugme != null && TestDugme.Length >= 12 ? new Vector3(TestDugme[10], TestDugme[11], DugmeYay.z) : DugmeYay;
        Vector3 yer = Vector3.Lerp(solEl.position, hedef, w) + kok.rotation * yay * (4f * w * (1f - w));
        Quaternion don = Quaternion.Slerp(solEl.rotation, hedefDonus, w);
        // dirsek: kök uzayında verilen yöne (sol = 0, yukarı = 90 derece) ağırlıkla döner
        float da = TestDugme != null && TestDugme.Length >= 10 ? TestDugme[9] : DugmeDirsek;
        Vector3 dy = Vector3.Slerp((solAlt.position - solUst.position).normalized, kok.rotation * new Vector3(-Mathf.Cos(da * Mathf.Deg2Rad), Mathf.Sin(da * Mathf.Deg2Rad), 0f), w);
        TabanEkle(solUst); TabanEkle(solAlt); TabanEkle(solEl.parent); TabanEkle(solEl);
        IkCoz(solUst, solAlt, solEl, yer, don, dy);
        foreach (var b in bogumlar)
        {
            TabanEkle(b.k);
            b.k.localRotation = Quaternion.Slerp(b.k.localRotation, b.hedef, w);
        }
    }

    // sürgü: Silah/springfield/bolt (animatör ateş ve şarjör kliplerinde yazıyor; Write Defaults ile her kare tabana döner)
    void SurguHazirla(SilahTemel s)
    {
        surgu = null;
        if (!(s is Sniper)) return;
        Transform sp = Bul(s.transform, "springfield");
        surgu = sp != null ? Bul(sp, "bolt") : Bul(s.transform, "bolt");
        if (surgu != null) surguTaban = new Vector3(surgu.localPosition.x, surgu.localPosition.y, 0f);
    }

    // açılış sesle başlar, hızlı çıkıp yavaşlayarak geride durur; kapanış hızlanarak kilide oturur
    static float SurguEgrisi(float zaman)
    {
        if (zaman < SurguAc) return 0f;
        if (zaman < SurguAc + SurguAcSure) { float u = (zaman - SurguAc) / SurguAcSure; return SurguBoyu * (1f - (1f - u) * (1f - u)); }
        if (zaman < SurguKapa) return SurguBoyu;
        if (zaman < SurguKapa + SurguKapaSure) { float u = (zaman - SurguKapa) / SurguKapaSure; return SurguBoyu * (1f - u * u); }
        return 0f;
    }

    void SurguYaz(float z)
    {
        if (surgu == null) return;
        TabanEkle(surgu);
        surgu.localPosition = surguTaban + new Vector3(0f, 0f, z);
    }

    // iki kemikli IK: omuz yerinde, dirsek şimdiki tarafında kalır. Bu kol rigi: el (hand_x) omuz zincirinde değil, ayrı bir önkol
    // kemiğinin (lowerarm_x.001) çocuğu; o kemik önkolu (lowerarm_x) bu karedeki göreli yeriyle izler (yoksa omuz döner, el yerinde kalır,
    // deri gerilir). elDonus verilirse el o dönüşe oturur, burulmasının yarısını önkol alır (bilek derisi bükülmesin)
    static void IkCoz(Transform ust, Transform alt, Transform el, Vector3 hedef, Quaternion? elDonus = null, Vector3? dirsekYonu = null)
    {
        Transform onkol2 = el.parent != null && el.parent != alt && !el.parent.IsChildOf(alt) ? el.parent : null;
        Quaternion farkDonus = Quaternion.identity; Vector3 farkKonum = Vector3.zero;
        if (onkol2 != null)
        {
            farkDonus = Quaternion.Inverse(alt.rotation) * onkol2.rotation;
            farkKonum = Quaternion.Inverse(alt.rotation) * (onkol2.position - alt.position);
        }
        void Izle() { if (onkol2 != null) { onkol2.position = alt.position + alt.rotation * farkKonum; onkol2.rotation = alt.rotation * farkDonus; } }
        Vector3 s = ust.position, e = alt.position, w = el.position;
        float a = (e - s).magnitude, b = (w - e).magnitude;
        if (a < 1e-4f || b < 1e-4f) return;
        Vector3 d = hedef - s;
        float uzun = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.001f, (a + b) * 0.999f);
        Vector3 yon = d.sqrMagnitude > 1e-8f ? d.normalized : (w - s).normalized;
        float cosA = Mathf.Clamp((a * a + uzun * uzun - b * b) / (2f * a * uzun), -1f, 1f);
        float boy = a * cosA, yuk = Mathf.Sqrt(Mathf.Max(0f, a * a - boy * boy));
        Vector3 kutup = Vector3.ProjectOnPlane(dirsekYonu ?? (e - s), yon);
        if (kutup.sqrMagnitude < 1e-8f) kutup = Vector3.ProjectOnPlane(Vector3.down, yon);
        Vector3 yeniDirsek = s + yon * boy + kutup.normalized * yuk;
        ust.rotation = Quaternion.FromToRotation(e - s, yeniDirsek - s) * ust.rotation;
        Izle();
        Vector3 e2 = alt.position, w2 = el.position;
        alt.rotation = Quaternion.FromToRotation(w2 - e2, s + yon * uzun - e2) * alt.rotation;
        Izle();
        if (elDonus == null) return;
        Vector3 f = (el.position - alt.position).normalized;
        Quaternion fark = elDonus.Value * Quaternion.Inverse(el.rotation);
        fark.ToAngleAxis(out float aci, out Vector3 eksen);
        if (aci > 180f) aci -= 360f;
        if (!float.IsNaN(eksen.x) && !float.IsInfinity(eksen.x))
        {
            alt.rotation = Quaternion.AngleAxis(aci * Vector3.Dot(eksen, f) * 0.5f, f) * alt.rotation;
            Izle();
        }
        el.rotation = elDonus.Value;
    }

    // kök: pivot etrafında dönüş + kayma
    void Uygula(Transform kok, Vector3 kayma, Quaternion q)
    {
        kok.localRotation = q;
        kok.localPosition = pivot - q * pivot + kayma;
    }

    // test: magnum poz araması için kök pozu ve çevirme açısı doğrudan (inceleme sürerken)
    public void TestPozUygula(Vector3 kayma, Vector3 aci, float cevirme)
    {
        Transform kok = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        if (!aktif || kok == null) return;
        Uygula(kok, kayma, Quaternion.Euler(aci));
        cevirmeAcisi = cevirme;
        MagnumUygula(0f);
    }

    // 08.12: dönüş gövdenin kendi yanal ekseninde; gövde uzayındaki dönme merkezi ebeveyn uzayında yerinde kalır
    void MagnumUygula(float acik)
    {
        if (govde == null) return;
        govde.localPosition = govdeTabanKonum;
        govde.localRotation = govdeTabanDonus;
        if (Mathf.Abs(cevirmeAcisi) > 0.01f)
        {
            Quaternion r = Quaternion.AngleAxis(cevirmeAcisi, eksenYerel);
            Vector3 m = Vector3.Scale(govde.localScale, pivotYerel);
            govde.localRotation = govdeTabanDonus * r;
            govde.localPosition = govdeTabanKonum + govdeTabanDonus * m - govdeTabanDonus * (r * m);
        }
        // parmaklar açıkken silah eksende parmak ucuna doğru kayık
        if (acik > 0f) govde.position += govde.TransformDirection(eksenYerel).normalized * (kaymaIsaret * (TestMagnumKayma >= 0f ? TestMagnumKayma : magnumKayma) * acik);
        ParmaklariAc(acik);
    }

    // 08.12 akşam (kullanıcı: "magnumu çevirirken tek eliyle çevirip hareketi yapmalı, kemik yapısına ve görünümüne dikkat et"): çevirmeyi
    // bilek yapar. Başta çevirme yönünde itiş, dönerken hafif karşılama, yakalayınca kalan hız bileğe geçer ve parmaklar kapanırken söner
    const float BilekItis = 10f, BilekKarsi = 3f, ParmakAcma = 0.4f, ParmakKapama = 0.4f, ParmakKapamaOnce = 0.1f;
    float BilekEgrisi(float zaman, float cb, float tc, float v0)
    {
        if (zaman >= tc) { float x = zaman - tc; return v0 * x * Mathf.Exp(-x / magnumTasmaSuresi); }
        float b = 0f, u = (zaman - (cb - 0.1f)) / 0.36f;
        if (u > 0f && u < 1f) { float s = Mathf.Sin(Mathf.PI * u); b += BilekItis * s * s; }
        b -= BilekKarsi * Yumusak((zaman - (cb + 0.1f)) / 0.25f) * (1f - Yumusak((zaman - (tc - 0.3f)) / 0.3f));
        return b;
    }

    // tek el: magnum kavrayışında sol el sağı alttan destekliyor; incelemenin başında aşağı çekilip görüntüden çıkar, sonunda geri gelir
    static readonly Vector3 SolKolInis = new Vector3(-0.03f, -0.26f, -0.04f);
    const float SolKolSure = 0.3f;
    Transform mSolUst, mSolAlt, mSolEl;
    float solKolW, solKolW0;
    void SolKolIndir(Transform kok, float w)
    {
        solKolW = w;
        if (mSolUst == null || mSolAlt == null || mSolEl == null || kok == null || w <= 0.0005f) return;
        Vector3 hedef = mSolEl.position + kok.rotation * (SolKolInis * w);
        TabanEkle(mSolUst); TabanEkle(mSolAlt); TabanEkle(mSolEl.parent); TabanEkle(mSolEl);
        IkCoz(mSolUst, mSolAlt, mSolEl, hedef);
    }

    // bilek dönüşü: el ve silah bilek ekleminin etrafında, silahın çevirme ekseninde birlikte döner (işaret parmağı korkulukta kalır)
    void BilekUygula(float b)
    {
        magnumBilek = b;
        if (govde == null || sagEl == null || Mathf.Abs(b) < 0.01f) return;
        Quaternion r = Quaternion.AngleAxis(b * Mathf.Sign(magnumYon), govde.TransformDirection(eksenYerel).normalized);
        Vector3 bilek = sagEl.position;
        govde.SetPositionAndRotation(bilek + r * (govde.position - bilek), r * govde.rotation);
        TabanEkle(sagEl);
        sagEl.rotation = r * sagEl.rotation;
    }

    Vector3 TetikMerkezi()
    {
        var r = tetik.GetComponent<Renderer>();
        return r != null ? r.bounds.center : tetik.position;
    }

    // 11.12 (Fable 10-12c; kullanıcı: çevirirken kabza ve tambur avuca giriyordu): çevirirken sağ el silah düzleminden avuç tarafına kayar
    // (önkol + iki kemikli IK; bilek sapması yok, burulmanın yarısı önkolda) ve işaret parmağı düzleşip korkuluktaki dönme merkezinden geçen
    // mile dizilir: silah parmağın etrafında döner, avuç ve öbür parmaklar tamburun süpürdüğü dilimin dışında kalır. Yakalarken el geri gelir
    Transform[] mSagZincir;
    Parmak isaretParmak;
    float elTaraf = 1f;
    const float IsaretKancaSinir = 110f;
    Vector3 PivotDunya() => govde.parent.TransformPoint(govdeTabanKonum + govdeTabanDonus * Vector3.Scale(govde.localScale, pivotYerel));
    Vector3 YanalDunya() => govde.parent.TransformDirection(govdeTabanDonus * eksenYerel).normalized;
    Vector3 NamluDunya() => govde.parent.TransformDirection(govdeTabanDonus * namluYerel).normalized;
    Vector3 namluYerel = Vector3.forward;

    void ElKaydir(float w)
    {
        if (w <= 0.0005f || govde == null || govde.parent == null || mSagZincir == null) return;
        float kay = TestMagnumElKayma >= 0f ? TestMagnumElKayma : magnumElKayma;
        float don = TestMagnumElDonus > -900f ? TestMagnumElDonus : magnumElDonus;
        float ileriKay = TestMagnumElIleri >= 0f ? TestMagnumElIleri : magnumElIleri;
        float silahKay = TestMagnumKayma >= 0f ? TestMagnumKayma : magnumKayma;
        Transform el = mSagZincir[2];
        Vector3 yanal = YanalDunya() * elTaraf, pivot = PivotDunya();
        // kanca hedefi: silah parmaklar açıkken eksende kaydığı kadar (MagnumUygula) kaymış korkuluk merkezi
        Vector3 pivotKanca = pivot + YanalDunya() * (kaymaIsaret * silahKay * w);
        foreach (var tr in mSagZincir) { TabanEkle(tr); TabanEkle(tr.parent); }
        Vector3 hedef = el.position + yanal * (kay * w) + NamluDunya() * (ileriKay * w);
        Quaternion elDonus = el.rotation;
        if (Mathf.Abs(don) > 0.01f && isaretParmak != null && isaretParmak.kemik[0] != null)
        {
            // önkol ekseninde döner; işaret kökünü silah düzleminden uzaklaştıran yön seçilir
            Vector3 eksen = (el.position - mSagZincir[1].position).normalized, kok = isaretParmak.kemik[0].position;
            float enIyi = float.MinValue; Quaternion secim = elDonus;
            foreach (float isaret in new[] { 1f, -1f })
            {
                Quaternion r = Quaternion.AngleAxis(isaret * don * w, eksen);
                float u = Vector3.Dot(hedef + r * (kok - el.position) - pivot, yanal);
                if (u > enIyi) { enIyi = u; secim = r * el.rotation; }
            }
            elDonus = secim;
        }
        IkCoz(mSagZincir[0], mSagZincir[1], el, hedef, elDonus);
        IsaretKanca(w, pivotKanca);
    }

    // işaret parmağı: boğumlar düzleşir, kök boğum parmağı mile (korkuluktaki dönme merkezi) doğrultur; parmak ucu düzlemin öbür yanına çıkar
    void IsaretKanca(float w, Vector3 pivot)
    {
        if (isaretParmak == null) return;
        for (int i = 0; i < 3; i++)
        {
            var k = isaretParmak.kemik[i];
            if (k == null) continue;
            TabanEkle(k);
            Vector3 e = k.parent.TransformDirection(isaretParmak.eksenYerel[i]);
            k.rotation = Quaternion.AngleAxis(isaretParmak.derece[i] * w, e) * k.rotation;
        }
        Transform k1 = isaretParmak.kemik[0], uc = isaretParmak.uc;
        if (k1 == null || uc == null) return;
        // hedef: kirişin (kök -> uç) mile en yakın noktasıyla milin arası; ağırlık w'nin ilk / son %30'unda girer-çıkar: el geri gelirken
        // parmak korkulukta kalır (halka parmak boyunca kayar), w 0'da dönüş yok (kare sıçraması yok)
        Vector3 c = uc.position - k1.position;
        float s = c.sqrMagnitude > 1e-10f ? Mathf.Clamp01(Vector3.Dot(pivot - k1.position, c) / c.sqrMagnitude) : 0f;
        Vector3 hedef = Vector3.Lerp(k1.position + c * s, pivot, Mathf.Clamp01(w / 0.3f));
        Quaternion q = Quaternion.FromToRotation(c, hedef - k1.position);
        q.ToAngleAxis(out float aci, out Vector3 eksen);
        if (aci > 180f) aci -= 360f;
        if (float.IsNaN(eksen.x) || float.IsInfinity(eksen.x)) return;
        k1.rotation = Quaternion.AngleAxis(Mathf.Clamp(aci, -IsaretKancaSinir, IsaretKancaSinir), eksen) * k1.rotation;
    }

    // 08.12 gece: animatör sağ el parmaklarını her karede yazmıyor, açma her karede üst üste biniyordu (parmaklar dönüp kırık kalıyordu):
    // kemikler karenin başında açılmadan önceki hallerine döner
    void ParmaklariAc(float acik)
    {
        if (acik <= 0f) return;
        foreach (var p in parmaklar)
            for (int i = 0; i < 3; i++)
            {
                var k = p.kemik[i];
                if (k == null) continue;
                TabanEkle(k);
                Vector3 e = k.parent.TransformDirection(p.eksenYerel[i]);
                k.rotation = Quaternion.AngleAxis(p.derece[i] * acik, e) * k.rotation;
            }
    }

    void Bitir(Transform kok)
    {
        bool baltaydi = silah is Balta;
        aktif = false; iptal = false; sertIptal = false;
        if (!baltaydi && kok != null && !BombaAtici.Mesgul && !SilahDegistirme.Suruyor && !JeneratorOnarim.Mesgul)
        {
            kok.localRotation = Quaternion.identity;
            kok.localPosition = Vector3.zero;
        }
        if (govde != null) { govde.localPosition = govdeTabanKonum; govde.localRotation = govdeTabanDonus; }
        if (surgu != null) surgu.localPosition = surguTaban;
        cevirmeAcisi = 0f;
        acik0 = 0f;
        surguZ = 0f;
        magnumBilek = bilek0 = solKolW = solKolW0 = 0f;
        horozTik = 0;
        calanlar.Clear();
        // 12.12: tutulan nefes bırakılır; balta durumları ve parıltı sıfırlanır
        if (nefesTutuluyor) Nefes(NefesIstegi.Birak);
        nefesTutuluyor = false; savurmaDevraldi = false; iptalHizli = false;
        if (parilti != null) parilti.enabled = false;
        parlitiPencere = -1;
        silah = null;
        DolguKapat();
    }

    // ---------------------------------------------------------------- dolgu ışığı (09.12)
    // kullanıcı: "sniper incelemesinde karanlıkta el siyah siluet gibi": incelemede kameranın önünde, ellerin yanında küçük, gölgesiz, soluk
    // sıcak beyaz nokta ışık; şiddeti inceleme ağırlığı x gece ağırlığı, gündüz yanmaz. Menzil kısa: 1.5 m'deki duvara, 2 m'deki zombiye değmez
    public static float TestDolguSiddet = -1f, TestDolguOrtamEsigi = -1f;
    public static bool TestDolguKapali;
    const float DolguMenzil = 0.7f, DolguGiris = 0.25f, DolguCikis = 0.2f, DolguOrtamEsigi = 2f;
    static readonly Vector3 DolguYeri = new Vector3(0f, 0.04f, 0.2f);
    static readonly Color DolguRengi = new Color(1f, 0.88f, 0.74f);
    Light dolgu;
    GeceGunduzSistemi gunSistemi;
    float dolguWi, dolguIptal0;
    public Light DolguIsigi => dolgu;
    public float DolguSiddeti => dolgu != null && dolgu.enabled && dolgu.gameObject.activeInHierarchy ? dolgu.intensity : 0f;
    public float DolguOrtam { get; private set; }
    bool ortamTaze = true;
    Transform dolguSolEl, dolguSagEl;
    SilahTemel dolguSilah;

    // ışık görünen eldivenin yanında: sniper / keleşte sol el, magnum / pompalıda sağ el (pompalının sol eli kırma anında kadraj dışında),
    // baltada iki elin ortası; yer 0.1 sn'de kayar
    bool dolguYerTaze = true;
    void DolguKonum()
    {
        if (silah == null || cam == null) return;
        if (dolguSilah != silah) { dolguSilah = silah; dolguSolEl = Bul(silah.transform, "hand_l"); dolguSagEl = Bul(silah.transform, "hand_r"); dolguYerTaze = true; }
        if (silah is Balta && dolguSagEl != null) { BaltaDolguKonum(); return; }
        // bilek kemiği çoğu zaman kadraj kenarının hemen dışında (eldiven içeride): görünürlüğe bakılmaz, el silaha göre seçilir
        Transform sol = dolguSolEl, sag = dolguSagEl;
        Vector3 el;
        if (silah is Balta && sol != null && sag != null) el = (sol.position + sag.position) * 0.5f;
        else if (silah is Magnum || silah is Pompalı) el = sag != null ? sag.position : cam.TransformPoint(0.1f, -0.12f, 0.45f);
        else el = sol != null ? sol.position : cam.TransformPoint(0f, -0.12f, 0.45f);
        Vector3 k = cam.position - el;
        Vector3? of = TestDolguOfset ?? DolguOfseti(silah);
        Vector3 hedef = of.HasValue ? el + cam.rotation * of.Value : el + k.normalized * Mathf.Min(0.15f, k.magnitude * 0.5f) + cam.up * 0.05f;
        // kamera uzayında kayar (oyuncu dönünce ışık geride kalmasın)
        Vector3 yerel = cam.InverseTransformPoint(hedef);
        dolgu.transform.localPosition = dolguYerTaze ? yerel : Vector3.Lerp(dolgu.transform.localPosition, yerel, 1f - Mathf.Exp(-Time.deltaTime / 0.1f));
        dolguYerTaze = false;
    }

    // test: ışığın ele göre yeri (kamera uzayında); null = sabit
    public static Vector3? TestDolguOfset;
    // silaha göre ışığın ele göre yeri (kamera uzayında); null = kameraya 15 cm, yukarı 5 cm. Keleş / pompalıda sol üstten (önden gelen
    // ışıkta namlu ve gövde parlıyordu)
    static readonly Vector3 DolguSolUst = new Vector3(-0.12f, 0.1f, -0.08f);
    static Vector3? DolguOfseti(SilahTemel s) => s is Sniper ? (Vector3?)null : DolguSolUst;

    // karanlıkta eldiven lumasını 0.06-0.08'e getiren şiddet (10.12 taraması). Magnum (krom gövde) ve baltada (çelik ağız) eldiven 0.05'e
    // çıkmadan silahta 5x5'lik parlak lekeler 0.6'yı geçiyordu: ikisinde dolgu yok. 12.12: baltada dar spot eldivene, çelik başı konide kısılır
    // 17.12: eldiven 15.12'de açıldı, sniperda 0.04 eldiveni 0.205'e, parlak noktayı 0.70'e çıkarıyordu; 0.02 ile 0.12 / 0.52 (taramadan)
    static float DolguTaban(SilahTemel s) => s is Sniper ? 0.02f : s is Pompalı ? 0.07f : s is Balta ? BaltaDolgu : s is Magnum ? 0f : 0.1f;

    // ellerin olduğu yerde sahne ışıklarının (lamba, jeneratör lambası, fener) URP'ye benzer toplamı: aydınlık yerde dolgu kısılır
    Light[] ortamIsiklari;
    float ortamTarama = -9f;
    float OrtamIsigi(Vector3 p)
    {
        if (ortamIsiklari == null || Time.unscaledTime - ortamTarama > 1f || Time.unscaledTime < ortamTarama) { ortamTarama = Time.unscaledTime; ortamIsiklari = FindObjectsOfType<Light>(); }
        float e = 0f;
        foreach (var l in ortamIsiklari)
        {
            if (l == null || l == dolgu || l == parilti || !l.enabled || !l.gameObject.activeInHierarchy || l.intensity <= 0f || l.type == LightType.Directional) continue;
            Vector3 f = p - l.transform.position;
            float d2 = f.sqrMagnitude, r2 = l.range * l.range;
            if (d2 >= r2) continue;
            float pen = 1f - (d2 / r2) * (d2 / r2);
            float a = l.intensity / Mathf.Max(d2, 0.01f) * pen * pen;
            if (l.type == LightType.Spot)
            {
                float aci = Vector3.Angle(l.transform.forward, f), yari = l.spotAngle * 0.5f;
                if (aci > yari) continue;
                a *= Mathf.Clamp01((yari - aci) / Mathf.Max(1f, yari * 0.4f));
            }
            e += a * (0.2126f * l.color.r + 0.7152f * l.color.g + 0.0722f * l.color.b);
        }
        return e;
    }

    void DolguYaz(float wi)
    {
        dolguWi = Mathf.Clamp01(wi);
        if (gunSistemi == null) gunSistemi = FindObjectOfType<GeceGunduzSistemi>();
        float gece = gunSistemi != null ? gunSistemi.GeceAgirligi : 0f;
        float ortam = 0f;
        if (cam != null && dolguWi > 0f && gece > 0f)
        {
            // lamba titremesi dolguyu kırpıştırmasın: 0.3 sn'lik yumuşatma
            float e = OrtamIsigi(dolgu != null && dolgu.gameObject.activeSelf ? dolgu.transform.position : cam.position + cam.forward * 0.45f - cam.up * 0.12f);
            ortam = DolguOrtam = ortamTaze ? e : Mathf.Lerp(DolguOrtam, e, 1f - Mathf.Exp(-Time.deltaTime / 0.3f));
            ortamTaze = false;
        }
        float esik = TestDolguOrtamEsigi > 0f ? TestDolguOrtamEsigi : DolguOrtamEsigi;
        float s = TestDolguKapali ? 0f : (TestDolguSiddet >= 0f ? TestDolguSiddet : DolguTaban(silah) * Mathf.Clamp01(1f - ortam / esik)) * dolguWi * gece;
        if (s <= 0.0005f || cam == null) { DolguKapat(); return; }
        if (dolgu == null)
        {
            var go = new GameObject("IncelemeDolguIsigi");
            dolgu = go.AddComponent<Light>();
            dolgu.type = LightType.Point;
            dolgu.range = DolguMenzil;
            dolgu.shadows = LightShadows.None;
            dolgu.color = DolguRengi;
            dolgu.renderMode = LightRenderMode.ForcePixel;
        }
        if (dolgu.transform.parent != cam) { dolgu.transform.SetParent(cam, false); dolgu.transform.localPosition = DolguYeri; dolguYerTaze = true; }
        // 12.12: baltada dar spot (eldivene), öbür silahlarda nokta ışık
        bool spot = silah is Balta;
        if (spot && dolgu.type != LightType.Spot)
        {
            dolgu.type = LightType.Spot; dolgu.spotAngle = BaltaSpotAci; dolgu.innerSpotAngle = BaltaSpotIc; dolgu.range = BaltaSpotMenzil; dolguYerTaze = true;
        }
        else if (!spot && dolgu.type != LightType.Point)
        {
            dolgu.type = LightType.Point; dolgu.range = DolguMenzil; dolgu.transform.localRotation = Quaternion.identity; dolguYerTaze = true;
        }
        if (!dolgu.gameObject.activeSelf) dolgu.gameObject.SetActive(true);
        dolgu.enabled = true;
        dolguHam = s;
        dolgu.intensity = s * (spot ? celikKisma : 1f);
    }

    void DolguKapat()
    {
        if (dolgu == null) return;
        dolgu.intensity = 0f;
        dolgu.enabled = false;
        if (dolgu.gameObject.activeSelf) dolgu.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- balta: bakış, gece spot dolgusu, ağız parıltısı (12.12 his)
    float bakis;
    // atılan baltayı baş hafifçe izler (yalnız görünen bakış, nişan kaymaz)
    void BakisYaz()
    {
        var kt = KameraTepmesi.Instance; if (kt == null) return;
        float hedef = 0f;
        if (aktif && silah is Balta b && !b.Savuruyor && !savurmaDevraldi && BaltaKollari.Koreografi == 2 && !SonVurusKamerasi.Suruyor && (!iptal || BaltaYakalamaAni > iptalBas))
        { float u = (t - 1.55f) / 0.45f; if (u > 0f && u < 1f) { float s = Mathf.Sin(Mathf.PI * u); hedef = BaltaBakis * s * s; } }
        bakis = hedef >= bakis ? hedef : Mathf.MoveTowards(bakis, hedef, Time.deltaTime * 3f);
        kt.IncelemeBakis = new Vector3(bakis, 0f, 0f);
    }

    BaltaKollari dolguKol; SilahTemel dolguKolSilah;
    Transform BaltaModeli()
    {
        if (silah == null) return null;
        if (dolguKolSilah != silah) { dolguKolSilah = silah; dolguKol = silah.GetComponent<BaltaKollari>(); }
        return dolguKol != null ? dolguKol.balta : null;
    }

    // spot dolgu sağ elin hafif sol üst-gerisinde, ele (biraz altına) bakar; çelik başın merkezi koninin kenarına yaklaşınca kısılır
    // (5x5 çelik parlaması 0.6'yı geçmesin)
    static readonly Vector3 BaltaDolguOfset = new Vector3(-0.02f, 0.07f, -0.16f), BaltaBasMerkez = new Vector3(0f, 0.19f, 0f);
    const float BaltaSpotAci = 34f, BaltaSpotIc = 16f, BaltaSpotMenzil = 0.5f;
    float celikKisma = 1f, dolguHam;
    public float CelikKisma => celikKisma;
    void BaltaDolguKonum()
    {
        Vector3 el = dolguSagEl.position;
        Vector3 hedef = el + cam.rotation * BaltaDolguOfset;
        Vector3 yerel = cam.InverseTransformPoint(hedef);
        Vector3 bak = cam.InverseTransformDirection(el - cam.up * 0.01f - hedef);
        Quaternion yon = bak.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(bak, Vector3.up) : Quaternion.identity;
        float k = 1f - Mathf.Exp(-Time.deltaTime / 0.1f);
        dolgu.transform.localPosition = dolguYerTaze ? yerel : Vector3.Lerp(dolgu.transform.localPosition, yerel, k);
        dolgu.transform.localRotation = dolguYerTaze ? yon : Quaternion.Slerp(dolgu.transform.localRotation, yon, k);
        float hedefK = 1f;
        Transform b = BaltaModeli();
        if (b != null)
        {
            Vector3 bas = b.TransformPoint(BaltaBasMerkez) - dolgu.transform.position;
            hedefK = Mathf.SmoothStep(0f, 1f, (Vector3.Angle(dolgu.transform.forward, bas) - BaltaSpotAci * 0.5f) / 9f);
        }
        celikKisma = dolguYerTaze ? hedefK : Mathf.MoveTowards(celikKisma, hedefK, 20f * Time.deltaTime);
        dolguYerTaze = false;
        if (dolgu.type == LightType.Spot) dolgu.intensity = dolguHam * celikKisma;
    }

    // gece ağız iki anda parlar (yüz kameraya dönünce, dönüş yakalanınca): ışık pencereye girerken aynanın kameraya yansıttığı yerde
    // (kamera uzayında) donar, dönen bıçak parıltıyı üstünden geçirir
    Light parilti;
    int parlitiPencere = -1;
    Vector3 parlitiYer;
    static readonly Vector2[] ParlitiPencereleri = { new Vector2(0.34f, 0.56f), new Vector2(1.00f, 1.22f) };
    static readonly Vector3 BaltaAgizMerkez = new Vector3(0f, 0.19f, 0.045f);
    static readonly Color ParlitiRengi = new Color(0.9f, 0.94f, 1f);
    const float ParlitiMenzil = 0.3f, ParlitiUzak = 0.20f;
    public Light ParlitiIsigi => parilti;
    public float ParlitiSiddeti => parilti != null && parilti.enabled ? parilti.intensity : 0f;
    void ParlitiYaz()
    {
        Transform b = aktif && silah is Balta && !savurmaDevraldi && BaltaKollari.Koreografi == 2 && cam != null && !TestParlitiKapali ? BaltaModeli() : null;
        int pencere = -1;
        if (b != null)
            for (int i = 0; i < ParlitiPencereleri.Length; i++)
                if (t > ParlitiPencereleri[i].x && t < ParlitiPencereleri[i].y) pencere = i;
        if (pencere >= 0 && pencere != parlitiPencere)
        {
            // bıçak ortası + aynanın yansıttığı yönde 20 cm: L = 2(n.V)n - V
            Vector3 c = b.TransformPoint(BaltaAgizMerkez), v = (cam.position - c).normalized, n = b.right;
            if (Vector3.Dot(n, v) < 0f) n = -n;
            Vector3 ayna = 2f * Vector3.Dot(n, v) * n - v;
            parlitiYer = cam.InverseTransformPoint(c + ayna * ParlitiUzak);
        }
        parlitiPencere = pencere;
        float s = 0f;
        if (pencere >= 0)
        {
            if (gunSistemi == null) gunSistemi = FindObjectOfType<GeceGunduzSistemi>();
            float gece = gunSistemi != null ? gunSistemi.GeceAgirligi : 0f;
            Vector2 p = ParlitiPencereleri[pencere];
            float e = Mathf.Sin(Mathf.PI * (t - p.x) / (p.y - p.x));
            s = ParlitiTaban * e * e * gece * Mathf.Clamp01(1f - DolguOrtam * 0.5f) * dolguWi;
        }
        if (s <= 0.0005f) { if (parilti != null && parilti.enabled) parilti.enabled = false; return; }
        if (parilti == null)
        {
            var go = new GameObject("IncelemeParlitiIsigi");
            parilti = go.AddComponent<Light>();
            parilti.type = LightType.Point;
            parilti.range = ParlitiMenzil;
            parilti.shadows = LightShadows.None;
            parilti.color = ParlitiRengi;
            parilti.renderMode = LightRenderMode.ForcePixel;
        }
        if (parilti.transform.parent != cam) parilti.transform.SetParent(cam, false);
        parilti.transform.localPosition = parlitiYer;
        parilti.enabled = true;
        parilti.intensity = s;
    }
}
