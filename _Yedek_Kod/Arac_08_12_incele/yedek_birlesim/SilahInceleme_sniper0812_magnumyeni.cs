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
// 08.12 gece Paket 2 yedeği: sniper incelemesi 08-12 hali (eski düğme); magnumda çevirmeyi bilek yapar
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

    // test: parmakları hep bu kadar açık tut; 0 = kapalı
    public static float TestParmakAcik;
    // test: incelemenin çaldığı sesler (klip adı, inceleme zamanı); kopyada ses kapalı, olayı buradan ölçeriz
    public static event Action<string, float> SesOlayi;
    // test: incelemenin verdiği titremeler (ad, eğim, yatma, inceleme zamanı)
    public static event Action<string, float, float, float> TitretOlayi;
    // test: inceleme zamanını sabitle (< 0 kapalı)
    public static float TestSabitZaman = -1f;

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
    // Paket 2 yedek birleşimi: sniper incelemesi 08-12 hali (eski düğme çevirmesi)
    static readonly Anahtar[] Sniper =
    {
        new Anahtar(0f, Vector3.zero, Vector3.zero),
        // yavaşça kalkar, dürbünün profili
        new Anahtar(0.6f, new Vector3(-0.05f, 0.05f, -0.02f), new Vector3(-6f, -15f, 12f)),
        new Anahtar(1.15f, new Vector3(-0.05f, 0.052f, -0.02f), new Vector3(-7f, -16f, 14f)),
        // sürgü açılırken geri teper, kapanınca oturur
        new Anahtar(1.28f, new Vector3(-0.05f, 0.053f, -0.036f), new Vector3(-8f, -16f, 15f)),
        new Anahtar(1.5f, new Vector3(-0.05f, 0.052f, -0.022f), new Vector3(-7f, -16f, 14f)),
        // sağ / alt yüz
        new Anahtar(1.95f, new Vector3(-0.03f, 0.025f, -0.02f), new Vector3(-12f, -5f, -10f)),
        new Anahtar(2.2f, new Vector3(-0.03f, 0.026f, -0.02f), new Vector3(-13f, -5f, -11f)),
        // 24.11 (kullanıcı: "sniper animasyonunda karakter son kısımlarda scope üstündeki yuvarlağı büküyormuş gibi ufak animasyon"):
        // namlu hafif iner, dürbünün üstü kameraya yatar; sol el dürbün düğmesine gidip üç tıkla çevirir (DugmeCevir), sonra yerine
        new Anahtar(2.5f, new Vector3(-0.03f, 0.03f, 0.005f), new Vector3(5f, -10f, 6f)),
        new Anahtar(3.15f, new Vector3(-0.03f, 0.032f, 0.005f), new Vector3(6f, -10f, 7f)),
        new Anahtar(3.55f, Vector3.zero, Vector3.zero),
    };
    // sniper dürbün düğmesi: sol elin gidip gelişi ve üç tık (sn)
    const float DugmeGit = 2.42f, DugmeVar = 2.72f, DugmeBirak = 3.05f, DugmeDon = 3.32f;
    static readonly float[] DugmeTiklar = { 2.8f, 2.91f, 3.02f };
    // sniper sürgüsü: ateş klibindeki değer (Silah/springfield/bolt yerel z 0 -> 0.118 -> 0); açılış ve kapanış sesle aynı karede başlar
    const float SurguAc = 0.9f, SurguAcSure = 0.15f, SurguKapa = 1.24f, SurguKapaSure = 0.11f, SurguBoyu = 0.118f;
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
    static readonly Olay[] BaltaOlay =
    {
        new Olay(BaltaKollari.SuzmeBas - 0.03f, s => Ses(k => k.baltaSuzme, 0.55f, 1f)),
        new Olay(BaltaKollari.SuzmeBas - 0.03f + BaltaSonTik, s => Titret("suzme_sonu", 0.1f, 0.15f)),
        new Olay(1.82f, s => Ses(k => SesKutuphanesi.Rastgele(k.baltaSavur), 0.16f, 1.35f)),
    };
    static readonly Olay[] SniperOlay =
    {
        new Olay(1.18f, s => Ses(k => k.surguAc, 0.5f, 1f)),
        new Olay(1.42f, s => Ses(k => k.surguKapa, 0.5f, 1f)),
        // dürbün düğmesinin tıkları
        new Olay(DugmeTiklar[0], s => Ses(k => k.magnumHoroz, 0.16f, 1.7f)),
        new Olay(DugmeTiklar[1], s => Ses(k => k.magnumHoroz, 0.15f, 1.78f)),
        new Olay(DugmeTiklar[2], s => Ses(k => k.magnumHoroz, 0.17f, 1.66f)),
    };

    GameManager gm;
    bool aktif, iptal, sertIptal, horozYapildi, cevirSesi, tusIpucu, horozInik;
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
    class Parmak { public Transform[] kemik; public float[] derece; public Vector3[] eksenYerel; }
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

    // balta: Balta.LateUpdate buradan okur; geri = iptalde Bosta'ya dönüş payı (0 iz, 1 tam Bosta)
    public bool BaltaPozu(out float zaman, out float geri)
    {
        zaman = t; geri = 0f;
        if (!aktif || !(silah is Balta)) return false;
        if (iptal) { geri = Yumusak((t - iptalBas) / Mathf.Max(0.01f, iptalSuresi)); zaman = iptalBas; }
        return true;
    }

    static bool Mesgul => BombaAtici.Mesgul || SilahDegistirme.Suruyor || JeneratorOnarim.Mesgul || ZaferSahnesi.Aktif || GameManager.isGamePaused
                          || GirisSahnesi.Oynuyor || BossGirisi.Oynuyor || Dusman.DunyaDonuk || SilahTemel.SarjorDegisiyorMu;

    static Anahtar[] IzSec(SilahTemel s) => s is Magnum ? MagnumIz : s is Pompalı ? Pompali : s is Sniper ? Sniper : Keles;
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
        aktif = true; iptal = false; sertIptal = false; horozYapildi = false; cevirSesi = false; horozInik = false;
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
        iptalSurgu = surguZ;
        bilek0 = magnumBilek;
        solKolW0 = solKolW;
        // pompalının indirilmiş horozları geri kurulsun, keleşin geride bekleyen kolu bırakılsın
        if (silah is Pompalı && horozInik) silah.IncelemeHorozKur(0.08f, 0.04f);
        horozInik = false; horozTik = 0;
        if (silah != null) silah.IncelemeKurmaKes();
        SesleriKes();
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
        o.Bitir(kok);
    }

    void MagnumHazirla(SilahTemel s)
    {
        govde = null; tetik = null; sagEl = null; mSolUst = mSolAlt = mSolEl = null; solKolW = solKolW0 = 0f; parmaklar.Clear();
        if (!(s is Magnum)) return;
        sagEl = Bul(s.transform, "hand_r");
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
        }
        // açılacak parmaklar: orta / yüzük / serçe + baş parmak (işaret parmağı korkulukta kalır). Eksen kemik adlarından değil
        // kavrama pozundaki bükülmeden: boğum yönü ile sonraki boğumun sapması (avuca doğru) -> dik eksen; + yön açılma olacak şekilde işaretlenir
        // 08.12 gece: açılma sabit derece değil, her boğum düze yakın (6 derece) açılır (serçe geri bükülüyordu); parmaklar avucun önünde
        // ileri uzanır. Baş parmak düzleşip silah düzleminden dışa açılır
        Transform el = Bul(s.transform, "hand_r");
        foreach (var ad in new[] { "middle", "ring", "pinky", "thumb" })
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
                p.derece[i] = Mathf.Clamp(buk - ParmakDuz, 0f, 90f);
                p.eksenYerel[i] = kemikler[i].parent.InverseTransformDirection(eksen);
            }
            if (ad == "thumb")
            {
                // baş parmak kökü: ucu silah düzleminden dışa (baş parmağın bulunduğu yana) döner
                Vector3 dis = yanalD * (Vector3.Dot(k4.position - pivotD, yanalD) >= 0f ? 1f : -1f);
                Vector3 ab = Vector3.Cross(k4.position - k1.position, dis);
                if (ab.sqrMagnitude > 1e-10f) { p.eksenYerel[0] = k1.parent.InverseTransformDirection(ab.normalized); p.derece[0] = BasParmakDis; }
            }
            parmaklar.Add(p);
        }
    }

    const float ParmakDuz = 6f, BasParmakDis = 30f, MagnumKayma = 0.011f;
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
        if (TestParmakAcik > 0f && SilahTemel.Eldeki is Magnum && parmaklar.Count == 0) MagnumHazirla(SilahTemel.Eldeki);
        if (!aktif)
        {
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
        t = TestSabitZaman >= 0f ? TestSabitZaman : t + dt;
        if (silah is Balta)
        {
            // kollar Balta.LateUpdate'te BaltaPozu ile kurulur; burada süre, sesler ve iptal
            if (iptal && t - iptalBas >= iptalSuresi) Bitir(kok);
            else if (!iptal && t >= BaltaSuresi) { Titret("bitis", -0.12f, 0.1f); Bitir(kok); }
            else if (!iptal) OlaylariIsle();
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
            MagnumUygula(acik);
            BilekUygula(sertIptal ? 0f : bilek0 * (1f - u));
            SolKolIndir(kok, solKolW0 * (1f - u));
            // sol el düğmedeyse yerine kayarak dönsün
            if (silah is Sniper) DugmeCevir(kok, iptalBas, 1f - u);
            if (u >= 1f) Bitir(kok);
            return;
        }

        Ornekle(t, out kayma, out aci);
        // tutuşta canlılık: el hiç donmuş durmasın (çok küçük, başta ve sonda sıfır)
        float can = Mathf.Sin(Mathf.Clamp01(t / sure) * Mathf.PI);
        aci += new Vector3(Mathf.PerlinNoise(t * 0.9f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t * 0.8f) - 0.5f, 0f) * (1.4f * can);
        Quaternion q = Quaternion.Euler(aci.x, aci.y, aci.z);
        sonKayma = kayma; sonDonus = q;
        Uygula(kok, kayma, q);
        GovdeSabitle(kok);
        if (silah is Sniper) DugmeCevir(kok, t, 1f);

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

    // ---------------------------------------------------------------- sniper dürbün düğmesi (24.11)
    // sol el ön kundaktan dürbünün tepesindeki (altın tırtıllı) düğmeye gider, üç tıkla düğme ekseninde çevirir, yay çizerek kundağa döner.
    // 24.11 akşam (kullanıcı: "elle çevirme kısmında sorun var"): el düğmenin 2 cm üstünde havada, avucu ters dönük kıvrılıyordu. Şimdi el
    // kundağı nasıl kavrıyorsa düğmeyi öyle kavrar: kundak kesitinin ortası (tutuş merkezi) düğmenin ortasına, avuç yukarıdan, parmaklar
    // düğmenin öbür yanına kıvrılır, baş parmak bu yanda kalır
    Transform solUst, solAlt, solEl, solOrta, solIsaret, solSerce;
    Vector3 dugmeKok, dugmeEksenKok, elHedefKonumKok;
    Quaternion elHedefDonusKok;
    bool dugmeVar;
    // test
    public float DugmeAgirligi { get; private set; }
    public bool DugmeBulundu => dugmeVar;
    public Vector3 DugmeDunya => dugmeVar && BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku.TransformPoint(dugmeKok) : Vector3.zero;
    public Transform SolEl => solEl;
    public Vector3 TutusMerkeziDunya { get; private set; }

    void DugmeHazirla(SilahTemel s, Transform kok)
    {
        dugmeVar = false; DugmeAgirligi = 0f;
        if (!(s is Sniper)) return;
        solUst = Bul(s.transform, "upperarm_l"); solAlt = Bul(s.transform, "lowerarm_l"); solEl = Bul(s.transform, "hand_l");
        solOrta = Bul(s.transform, "middle_01_l"); solIsaret = Bul(s.transform, "index_01_l"); solSerce = Bul(s.transform, "pinky_01_l");
        if (solUst == null || solAlt == null || solEl == null || solOrta == null || solIsaret == null || solSerce == null) return;
        MeshFilter durbun = null, tufek = null;
        foreach (var mf in s.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            string ad = mf.sharedMesh.name.ToLowerInvariant();
            if (durbun == null && ad.Contains("scope")) durbun = mf;
            if (ad.Contains("rifle") && (tufek == null || mf.sharedMesh.vertexCount > tufek.sharedMesh.vertexCount)) tufek = mf;
        }
        if (durbun == null || tufek == null) return;
        Vector3 yukari = kok.up, ileri = kok.forward, sag = kok.right;
        var v = durbun.sharedMesh.vertices;
        var m = durbun.transform.localToWorldMatrix;
        float enUst = float.MinValue; Vector3 tepe = Vector3.zero;
        for (int i = 0; i < v.Length; i++) { Vector3 w = m.MultiplyPoint3x4(v[i]); float h = Vector3.Dot(w, yukari); if (h > enUst) { enUst = h; tepe = w; } }
        Vector3 top = Vector3.zero; int n = 0;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 w = m.MultiplyPoint3x4(v[i]);
            if (Vector3.Dot(w, yukari) > enUst - 0.012f && Vector3.ProjectOnPlane(w - tepe, yukari).magnitude < 0.03f) { top += w; n++; }
        }
        if (n == 0) return;
        // düğme kapağının ortası (tepenin ~0.5 cm altı)
        Vector3 dugme = top / n - yukari * 0.005f;
        // tutuş merkezi: sol elin boğum hizasında kundak kesitinin ortası (tüfek ağının o dilimi)
        Vector3 bogum = (solIsaret.position + solSerce.position) * 0.5f;
        var tv = tufek.sharedMesh.vertices;
        var tm = tufek.transform.localToWorldMatrix;
        float a1 = float.MaxValue, b1 = float.MinValue, a2 = float.MaxValue, b2 = float.MinValue; int sayi = 0;
        for (int i = 0; i < tv.Length; i++)
        {
            Vector3 d = tm.MultiplyPoint3x4(tv[i]) - bogum;
            if (Mathf.Abs(Vector3.Dot(d, ileri)) > 0.012f) continue;
            Vector3 dz = Vector3.ProjectOnPlane(d, ileri);
            if (dz.magnitude > 0.07f) continue;
            float x = Vector3.Dot(dz, sag), y = Vector3.Dot(dz, yukari);
            a1 = Mathf.Min(a1, x); b1 = Mathf.Max(b1, x); a2 = Mathf.Min(a2, y); b2 = Mathf.Max(b2, y); sayi++;
        }
        if (sayi < 8) return;
        Vector3 G = bogum + sag * (a1 + b1) * 0.5f + yukari * (a2 + b2) * 0.5f;
        TutusMerkeziDunya = G;
        // kundaktaki tutuş çerçevesi (eksen: kundak boyu, yukarı: merkezden boğumlara) -> düğmedeki çerçeve (eksen: sağa / sola,
        // yukarı: avuç yukarıda, hafif bize dönük); iki işaretten parmakları ileri uzatanı
        Vector3 boguma = Vector3.ProjectOnPlane(bogum - G, ileri).normalized;
        Vector3 parmak = (solOrta.position - solEl.position).normalized;
        Quaternion kundak = Quaternion.LookRotation(ileri, boguma);
        // boğumlar düğmenin üstünde ve bize doğru: parmaklar arkadan-üstten kıvrılır (kol aşağıdan geldiği için bilek az bükülür)
        Vector3 avucYukari = (yukari - ileri * 0.75f).normalized;
        Quaternion enIyi = Quaternion.identity; float enIyiSkor = float.MinValue;
        foreach (float isaret in new[] { 1f, -1f })
        {
            Quaternion q = Quaternion.LookRotation(sag * isaret, avucYukari) * Quaternion.Inverse(kundak);
            float skor = Vector3.Dot(q * parmak, ileri);
            if (skor > enIyiSkor) { enIyiSkor = skor; enIyi = q; }
        }
        Vector3 elKonum = dugme + enIyi * (solEl.position - G);
        Quaternion elDonus = enIyi * solEl.rotation;
        dugmeKok = kok.InverseTransformPoint(dugme);
        dugmeEksenKok = kok.InverseTransformDirection(yukari);
        elHedefKonumKok = kok.InverseTransformPoint(elKonum);
        elHedefDonusKok = Quaternion.Inverse(kok.rotation) * elDonus;
        dugmeVar = true;
    }

    // carpan: iptalde sönüş
    void DugmeCevir(Transform kok, float zaman, float carpan)
    {
        DugmeAgirligi = 0f;
        if (!dugmeVar || solEl == null) return;
        float w = zaman < DugmeGit ? 0f : zaman < DugmeVar ? Yumusak((zaman - DugmeGit) / (DugmeVar - DugmeGit))
                : zaman < DugmeBirak ? 1f : zaman < DugmeDon ? 1f - Yumusak((zaman - DugmeBirak) / (DugmeDon - DugmeBirak)) : 0f;
        w *= carpan;
        if (w <= 0.001f) return;
        DugmeAgirligi = w;
        Vector3 dugme = kok.TransformPoint(dugmeKok), eksen = kok.TransformDirection(dugmeEksenKok).normalized;
        // her tık düğmeyi 14 derece çevirir (kısa, sert); el düğmeyle birlikte döner
        float burgu = 0f;
        foreach (float tk in DugmeTiklar) burgu += 14f * Yumusak((zaman - (tk - 0.07f)) / 0.07f);
        Quaternion donus = Quaternion.AngleAxis(burgu, eksen);
        Vector3 elHedef = dugme + donus * (kok.TransformPoint(elHedefKonumKok) - dugme);
        Quaternion elDonusHedef = donus * (kok.rotation * elHedefDonusKok);
        // kundaktan düğmeye düz değil, tüfeğin üstünden yay çizerek
        Vector3 hedef = Vector3.Lerp(solEl.position, elHedef, w) + eksen * (0.05f * 4f * w * (1f - w));
        Quaternion donusAra = Quaternion.Slerp(solEl.rotation, elDonusHedef, w);
        TabanEkle(solUst); TabanEkle(solAlt); TabanEkle(solEl.parent); TabanEkle(solEl);
        IkCoz(solUst, solAlt, solEl, hedef, donusAra);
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
        if (acik > 0f) govde.position += govde.TransformDirection(eksenYerel).normalized * (kaymaIsaret * MagnumKayma * acik);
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
        silah = null;
    }
}
