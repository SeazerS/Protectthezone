using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using StarterAssets;
using UnityEngine;

// 12.12 oyuncunun nefesi: yorulunca nefes nefese kalır, dinlenince düzelir. Koşu yorgunluğunu yalnız okur (oyun değişmez).
// Sürüş modeli (NefesModeli) her kare ses saatiyle ilerler; nefesler adıma kilitlenir (yürürken / koşarken), dururken serbest akar.
// Özel anlar (tükeniş hırıltısı, kükreme, sersemlik, dürbün, bomba, balta eforu, inceleme) öncelikle sırayla çalar.
// Kamera göğsü, silah nefesi, soğuk buhar ve HUD koşu kartı bu nefesin göğsünden (Gogus) beslenir. Klipler Resources/Nefes (nefes_tablo.txt).
// Klip ya da tablo yoksa yalnız uyarı yazar, sessiz (sanal sürelerle) çalışmaya devam eder. GameManager.Start oyuncuya ekler
[DefaultExecutionOrder(-4)]
public class OyuncuNefesi : MonoBehaviour
{
    public enum Durum { Sessiz, Sakin, Yuruyus, Kosu, Tukenme, Toparlanma, Tutma, Korku }
    public enum Tur { Al, Ver, Ozel, Efor }

    public struct Kayit
    {
        public Tur tur;
        public string klip, kova;
        public float ses, perde, sure, cekirdek, saat, oyunZamani;
        public Durum durum;
        public int seviye, oran, adimSayisi, kare, oncelik;
        public bool adimda, verme;
    }

    // ---------------------------------------------------------------- yayın (test ve görseller okur)
    public static event Action<Kayit> NefesOlayi;
    public static OyuncuNefesi Etkin { get; private set; }
    public static Durum SimdikiDurum { get; private set; }
    public static float Siddet { get; private set; }
    public static float Borc { get; private set; }
    public static float Hafiza { get; private set; }
    public static float Efor { get; private set; }
    public static float Agiz { get; private set; }
    public static float Gogus { get; private set; } = 0.5f;
    public static float Genlik { get; private set; }
    public static float Tempo { get; private set; }
    public static float Kazanc { get; private set; } = 1f;
    public static float SesSaati { get; private set; }
    public static float SonVermeDerinlik { get; private set; }
    public static float SonVermeSure { get; private set; }
    // balta incelemesinde göğüs / kol nefes salınımı 0.15 sn'de söner (0-1); kamera ve silah bununla çarpar
    public static float GorselCarpan { get; private set; } = 1f;
    public static bool Tutuyor { get; private set; }
    public static bool Duraklatildi { get; private set; }
    public static int VermeSayisi { get; private set; }
    public static int KaymaSayisi { get; private set; }
    public static int CakismaSayisi { get; private set; }
    public static int KesmeSayisi { get; private set; }

    // ayar ve test zorlamaları (Sifirla / Awake dokunmaz; testler geri koyar)
    public static float NefesSesCarpani = 1f, TestSiddet = -1f;
    // yürüyüşte veriş sesi en az bu (alış x0.8): adımların ~5 dB altı
    public static float YurumeSesi = 0.16f;
    public static int TestTohum = -1, TestSniperDurum = -1, TestYakin = -1;
    // 15.12 test: dürbün açık (1) / kapalı (0) zorlaması, -1 eldeki sniper
    public static int TestDurbun = -1;
    // 15.12 nefesin tonu: alçak geçiren kesim (Hz), burundan boğuk, ağızdan açık
    public static float TonKesim { get; private set; } = 22000f;
    public static bool TestKapali;

    // test: modelin kendisi (TepeB vb.)
    public NefesModeli Model => model;

    // ---------------------------------------------------------------- sabitler
    const int EFOR = 3;
    const float GENEL_SES = 0.71f;
    // 15.12 kullanıcı "nefeste takılma ve geri tepme": nefesin kesildiği yerlerde 50 ms'lik kopma 150 ms'lik sönüşe döndü
    const float KES = 0.15f;
    const float TUT = -1f, SONRAKI = -2f;
    const int P_SON = 6, P_KORKU = 5, P_KUKREME = 4, P_SERSEM = 4, P_TUT = 3, P_TUKENIS = 2, P_EFOR = 1;
    const int I_AL = 1, I_TUT = 2, I_VER = 3, I_BIRAK = 4, I_ZAMAN = 5;
    static readonly string[] AlKova = { "", "l1_al", "l2_al", "l3_al" };
    static readonly string[] VerKova = { "", "l1_ver", "l2_ver", "l3_ver" };
    static readonly int[] Oran34 = { 3, 4 }, Oran68 = { 6, 8 }, Oran468 = { 4, 6, 8 };
    static readonly HashSet<string> IceKova = new HashSet<string> { "l1_al", "l2_al", "l3_al", "yakala", "tukenis", "irkilme", "tut", "efor_al" };
    static readonly HashSet<string> DisaKova = new HashSet<string> { "l1_ver", "l2_ver", "l3_ver", "titrek", "birak", "of", "efor_hafif", "efor_agir" };
    // klip yokken sanal çekirdek aralıkları (sn, nefes_uret.py ile aynı)
    static readonly Dictionary<string, Vector2> Aralik = new Dictionary<string, Vector2>
    {
        { "l1_al", new Vector2(0.60f, 1.20f) }, { "l1_ver", new Vector2(0.80f, 1.60f) },
        { "l2_al", new Vector2(0.40f, 0.80f) }, { "l2_ver", new Vector2(0.45f, 0.95f) },
        { "l3_al", new Vector2(0.26f, 0.48f) }, { "l3_ver", new Vector2(0.30f, 0.58f) },
        { "yakala", new Vector2(0.36f, 0.52f) }, { "tukenis", new Vector2(0.32f, 0.46f) }, { "irkilme", new Vector2(0.22f, 0.34f) },
        { "of", new Vector2(0.14f, 0.24f) }, { "rahatlama", new Vector2(2.2f, 2.9f) }, { "titrek", new Vector2(0.90f, 1.50f) },
        { "tut", new Vector2(0.17f, 0.38f) }, { "birak", new Vector2(0.50f, 1.05f) }, { "efor_al", new Vector2(0.16f, 0.26f) },
        { "efor_hafif", new Vector2(0.10f, 0.18f) }, { "efor_agir", new Vector2(0.20f, 0.32f) },
    };

    enum Faz { Bos, Al, Ver, Bekle, Tut, Ozel }
    enum Tercih { Yok, Uzun, EnUzun }

    sealed class Satir
    {
        public string ad, kova;
        public AudioClip c;
        public float uzunluk, on, tepe, son10, ver = -1f, ikinci = -1f;
        public int kullanim;
        public float Cekirdek => son10 - on;
    }

    sealed class Vurus
    {
        public string ad;
        public int oncelik, olay, sonuc, bekleKare;
        public IEnumerator<float> adim;
        public float bas, bekle, tutBas, tutBitis, tutToplam;
        public bool tutuyor, sonraki;
    }

    struct Istek
    {
        public int oncelik;
        public string ad;
        public Func<Vurus, IEnumerator<float>> uret;
    }

    // ---------------------------------------------------------------- durum
    FirstPersonController fpc;
    HareketHissi hh;
    Transform cam;
    NefesModeli model = new NefesModeli();
    System.Random rnd = new System.Random(1);
    bool abone, sessizdi;
    float saat, yenidenBasla = 0.4f;
    Durum durum = Durum.Sakin;
    bool toparlanma;
    float gogusIc = 0.5f, genlikIc, gorsel = 1f, stres;

    // sesler: 0-2 nefes, 3 efor
    readonly AudioSource[] k = new AudioSource[4];
    readonly AudioLowPassFilter[] ton = new AudioLowPassFilter[4];
    float tonKesim = 22000f;
    readonly float[] taban = new float[4], fade = { 1f, 1f, 1f, 1f }, fadeHiz = new float[4], bitis = new float[4], cekSonu = new float[4];
    readonly float[] verAni = { -1f, -1f, -1f, -1f }, verSure = new float[4];
    readonly bool[] sesIce = new bool[4], sesDisa = new bool[4];

    // klip tablosu
    readonly Dictionary<string, List<Satir>> kovalar = new Dictionary<string, List<Satir>>();
    readonly Dictionary<string, Satir[]> sonKullanilan = new Dictionary<string, Satir[]>();
    readonly List<AudioClip> isitilecek = new List<AudioClip>();
    readonly List<Satir> aday = new List<Satir>();
    int kullanimSayaci;

    // göğüs: son göğüs süren klip (dosya zamanı, perde), 0 iç / 1 dış / 2 bileşik
    float gBas, gOn, gCek = 1f, gVer = -1f, gP = 1f, gG0;
    int gTip = -1;

    // ritim
    Faz faz = Faz.Bos;
    float fazBitis, tIn = 1f, tOut = 1.5f, tPause, perdeNefes = 1f, ozelBitis;
    int N = 8, adimSayac, seviye = 1, yakalaSayac = 3;
    bool kenetli, l3Durum, enUzunSonraki, kalkisBekliyor, kalkisSonra, kalkisSiradaki, armed;
    float kalkisBas, sonRahatlama = -99f, sonIcCekis = -99f, alBeklemeBas = -1f, sonAtesSaat = -99f;
    int sonAdimSayisi, adimGorulen;
    float sonAdim = -99f, adimAraligi, ritimAraligi;

    // vuruşlar
    Vurus vurus;
    Istek istek;
    bool istekVar;

    // kenarlar
    bool oY, oKosuyor, oKorku, oMesgul, oSav, oZafer, oKayip, oDurbun, durbunAcik, oYerde = true;
    float sonDurbunSaat = -99f, durbunKis = 1f;
    CharacterController cc;
    float oD = 1f, oDarbe, oHavada;
    int oSersem, oSniper;
    float tukenisSaat = -99f, korkuGmax, korkuTaban, sersemTaban, sersemTabanBitis = -99f, cezaBitis = -99f;
    bool korkuOlcuyor, korkuTabanAktif;
    BossKukremesi sonKukremeBoss;
    float sonKukremeSaat = -99f, sonKukremeGuc = -1f;
    int salinimNo, vurulanSalinim = -1;
    readonly List<float> hafifSalinimlar = new List<float>();
    float sonEforSaat = -99f;
    bool yakin;
    float yakinSonraki;

    // kısmalar
    float adimKis = 1f, adimKisTaban = 0.89f, adimKisTut, atesKis = 1f, atesKisTut, darbeKis = 1f, darbeKisTut, incKis = 1f;
    float gerginlik = 1f, gerginlikHedef = 1f, kazanc = 1f, kazancEfor = 1f;

    // bitiş vuruşları (zafer / kayıp; kapalıyken çalar)
    int sonTur, sonAsama;
    float sonBekle;
    bool sonVurusSuruyor;

    // olay bayrakları (işleyiciler yalnız bayrak kurar)
    bool bAtesBalta, bAtesBaltaAgir, bAtesSilah, bAtesSniper, bVurulduBalta, bKirildi, bAtildi, bKukredi, bKukrediSus, bDalga, testKukreme;
    BossKukremesi kukremeBoss;
    Vector3 testKonum;
    float testMenzil, testGuc;
    readonly List<SilahInceleme.NefesIstegi> incelemeKuyruk = new List<SilahInceleme.NefesIstegi>();
    bool incelemeIlkAl;

    // ================================================================ yaşam döngüsü
    // alan yeniden yüklemesi kapalıyken (SesTest27) değer durağanları sıfırlanır; olaylar, Test* ve NefesSesCarpani dokunulmaz
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla()
    {
        Etkin = null;
        SimdikiDurum = Durum.Sessiz;
        Siddet = 0f; Borc = 0f; Hafiza = 0f; Efor = 0f; Agiz = 0f; TonKesim = 22000f;
        Gogus = 0.5f; Genlik = 0f; Tempo = 0f; Kazanc = 1f; SesSaati = 0f;
        SonVermeDerinlik = 0f; SonVermeSure = 0f; GorselCarpan = 1f;
        Tutuyor = false; Duraklatildi = false;
        VermeSayisi = 0; KaymaSayisi = 0; CakismaSayisi = 0; KesmeSayisi = 0;
    }

    void Awake()
    {
        Sifirla();
        // yalnız System.Random: UnityEngine.Random dizisini kaydırmasın
        rnd = new System.Random(TestTohum >= 0 ? TestTohum : Environment.TickCount);
        model = new NefesModeli();
    }

    void OnEnable()
    {
        if (TestKapali) return;
        Ac();
    }

    void OnDisable() { Kapat(); }

    void Ac()
    {
        if (!abone)
        {
            SilahTemel.AtesEdildi += AtesEdildi;
            SilahTemel.Vuruldu += Vuruldu;
            Balta.Kirildi += BaltaKirildi;
            BombaAtici.Atildi += BombaAtildi;
            BossKukremesi.KukremeBasladi += KukremeBasladi;
            BossKukremesi.Kukredi += Kukredi;
            GameManager.DalgaYuklendi += DalgaYuklendi;
            SilahInceleme.NefesIstekOlayi += IncelemeNefesi;
            abone = true;
        }
        Etkin = this;
    }

    void Kapat()
    {
        if (abone)
        {
            SilahTemel.AtesEdildi -= AtesEdildi;
            SilahTemel.Vuruldu -= Vuruldu;
            Balta.Kirildi -= BaltaKirildi;
            BombaAtici.Atildi -= BombaAtildi;
            BossKukremesi.KukremeBasladi -= KukremeBasladi;
            BossKukremesi.Kukredi -= Kukredi;
            GameManager.DalgaYuklendi -= DalgaYuklendi;
            SilahInceleme.NefesIstekOlayi -= IncelemeNefesi;
            abone = false;
        }
        if (Etkin == this)
        {
            Etkin = null;
            Tutuyor = false;
            Genlik = 0f;
            Gogus = 0.5f;
            GorselCarpan = 1f;
        }
        for (int i = 0; i < k.Length; i++) if (k[i] != null) k[i].Stop();
        vurus = null;
        sessizdi = true;
    }

    void Start()
    {
        fpc = GetComponent<FirstPersonController>();
        hh = GetComponent<HareketHissi>();
        cam = Camera.main != null ? Camera.main.transform
            : fpc != null && fpc.CinemachineCameraTarget != null ? fpc.CinemachineCameraTarget.transform : transform;
        KaynaklariKur();
        TabloYukle();
        StartCoroutine(Isit());
        if (fpc != null && hh != null) KenarTabani();
    }

    void KaynaklariKur()
    {
        string[] adlar = { "SesNefes0", "SesNefes1", "SesNefes2", "SesNefesEfor" };
        var kut = SesKutuphanesi.Al();
        for (int i = 0; i < 4; i++)
        {
            var go = new GameObject(adlar[i]);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.panStereo = 0f;
            s.bypassReverbZones = true;
            s.reverbZoneMix = 0f;
            s.ignoreListenerPause = false;
            s.priority = i < EFOR ? 80 : 72;
            s.volume = 0f;
            if (kut != null) s.outputAudioMixerGroup = kut.efektGrubu;
            k[i] = s;
            // 15.12 nefes kaynaklarında ton süzgeci (efor açık kalır)
            if (i < EFOR)
            {
                var lp = go.AddComponent<AudioLowPassFilter>();
                lp.cutoffFrequency = tonKesim;
                lp.lowpassResonanceQ = 1f;
                ton[i] = lp;
            }
        }
    }

    // nefes_tablo.txt (TSV): ad kova uzunluk on tepe son10 ver ikinci ...; eksik klip satırı atlanır, yalnız uyarı
    void TabloYukle()
    {
        var ta = Resources.Load<TextAsset>("Nefes/nefes_tablo");
        if (ta == null)
        {
            Debug.LogWarning("OyuncuNefesi: Resources/Nefes/nefes_tablo yok; nefes sessiz (sanal sürelerle) çalışır.");
            return;
        }
        string[] satirlar = ta.text.Replace("\r", "").Split('\n');
        if (satirlar.Length < 2) { Debug.LogWarning("OyuncuNefesi: nefes_tablo boş."); return; }
        string[] bas = satirlar[0].Split('\t');
        int iAd = Sutun(bas, "ad"), iKova = Sutun(bas, "kova"), iUz = Sutun(bas, "uzunluk"), iOn = Sutun(bas, "on"), iTepe = Sutun(bas, "tepe"),
            iSon = Sutun(bas, "son10"), iVer = Sutun(bas, "ver"), iIk = Sutun(bas, "ikinci");
        if (iAd < 0 || iKova < 0 || iOn < 0 || iSon < 0)
        {
            Debug.LogWarning("OyuncuNefesi: nefes_tablo başlığı tanınmadı; nefes sessiz çalışır.");
            return;
        }
        int eksik = 0, yuklu = 0;
        string eksikler = "";
        for (int s = 1; s < satirlar.Length; s++)
        {
            if (string.IsNullOrWhiteSpace(satirlar[s])) continue;
            string[] h = satirlar[s].Split('\t');
            string ad = Hucre(h, iAd);
            string kova = Hucre(h, iKova);
            if (ad.Length == 0 || kova.Length == 0) continue;
            var c = Resources.Load<AudioClip>("Nefes/" + ad);
            if (c == null)
            {
                eksik++;
                if (eksik <= 5) eksikler += (eksik > 1 ? ", " : "") + ad;
                continue;
            }
            var r = new Satir
            {
                ad = ad, kova = kova, c = c,
                uzunluk = Sayi(Hucre(h, iUz), c.length), on = Sayi(Hucre(h, iOn), 0f), tepe = Sayi(Hucre(h, iTepe), 0f),
                son10 = Sayi(Hucre(h, iSon), 0f), ver = Sayi(Hucre(h, iVer), -1f), ikinci = Sayi(Hucre(h, iIk), -1f),
            };
            if (r.ver <= 0f) r.ver = -1f;
            if (r.ikinci <= 0f) r.ikinci = -1f;
            if (r.son10 <= r.on) r.son10 = r.on + Mathf.Max(0.05f, (c.length > 0.01f ? c.length : r.uzunluk) * 0.8f);
            if (!kovalar.TryGetValue(kova, out var liste)) { liste = new List<Satir>(); kovalar[kova] = liste; }
            liste.Add(r);
            isitilecek.Add(c);
            yuklu++;
        }
        if (eksik > 0) Debug.LogWarning("OyuncuNefesi: " + eksik + " nefes klibi bulunamadı (" + eksikler + (eksik > 5 ? ", ..." : "") + "); o kovalar sessiz çalışır.");
        if (yuklu == 0 && eksik == 0) Debug.LogWarning("OyuncuNefesi: nefes_tablo satırsız; nefes sessiz çalışır.");
    }

    static int Sutun(string[] bas, string ad)
    {
        for (int i = 0; i < bas.Length; i++) if (bas[i].Trim() == ad) return i;
        return -1;
    }

    static string Hucre(string[] h, int i) => i >= 0 && i < h.Length ? h[i].Trim() : "";

    // "ikinci=0.123" biçimi de okunur; boş / bozuk değer = yedek
    static float Sayi(string s, float yedek)
    {
        if (string.IsNullOrEmpty(s)) return yedek;
        int e = s.IndexOf('=');
        if (e >= 0) s = s.Substring(e + 1);
        return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : yedek;
    }

    // Resources klipleri SesKutuphanesi.Isit'e girmiyor: karede dörder belleğe alınır
    IEnumerator Isit()
    {
        int n = 0;
        for (int i = 0; i < isitilecek.Count; i++)
        {
            var c = isitilecek[i];
            if (c == null || c.loadState != AudioDataLoadState.Unloaded) continue;
            c.LoadAudioData();
            if (++n % 4 == 0) yield return null;
        }
    }

    // ================================================================ olay işleyicileri (yalnız bayrak; sahte null tuzağı)
    void AtesEdildi(SilahTemel s)
    {
        if (s is Balta bb) { bAtesBalta = true; bAtesBaltaAgir = bb.AgirMi; }
        else { bAtesSilah = true; if (s is Sniper) bAtesSniper = true; }
    }

    // test: sniper (ya da başka silah) atışı, AtesEdildi ile aynı yol
    public static void TestAtes(bool sniper)
    {
        var e = Etkin;
        if (e == null) return;
        e.bAtesSilah = true;
        e.bAtesSniper = sniper;
    }

    void Vuruldu(SilahTemel s, Dusman d, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        if (s is Balta) bVurulduBalta = true;
    }

    void BaltaKirildi(Balta b) { bKirildi = true; }
    void BombaAtildi(Vector3 a, Vector3 b) { bAtildi = true; }
    void KukremeBasladi(BossKukremesi b) { kukremeBoss = b; }
    void Kukredi(BossKukremesi b, bool susturuldu) { bKukredi = true; bKukrediSus = susturuldu; }
    void DalgaYuklendi(int i, bool gecis) { if (gecis) bDalga = true; }
    void IncelemeNefesi(SilahInceleme.NefesIstegi n, float t) { incelemeKuyruk.Add(n); }

    // test: kükreme başlangıcı / bitişi, KukremeBasladi ve Kukredi ile aynı yol
    public static void TestKukreme(Vector3 konum, float menzil, float guc)
    {
        var e = Etkin;
        if (e == null) return;
        e.testKukreme = true;
        e.testKonum = konum;
        e.testMenzil = menzil;
        e.testGuc = guc;
    }

    public static void TestKukremeBitti(bool susturuldu)
    {
        var e = Etkin;
        if (e == null) return;
        e.bKukredi = true;
        e.bKukrediSus = susturuldu;
    }

    void BayrakTemizle()
    {
        bAtesBalta = bAtesBaltaAgir = bAtesSilah = bAtesSniper = bVurulduBalta = bKirildi = bAtildi = bKukredi = bKukrediSus = bDalga = testKukreme = false;
        kukremeBoss = null;
        incelemeKuyruk.Clear();
        istekVar = false;
    }

    // ================================================================ kare
    void LateUpdate()
    {
        if (TestKapali) { if (Etkin == this) Kapat(); return; }
        if (Etkin != this) Ac();
        if (fpc == null) fpc = GetComponent<FirstPersonController>();
        if (hh == null) hh = GetComponent<HareketHissi>();
        if (fpc == null || hh == null) return;
        var gm = GameManager.Instance;
        // ses saati: ağır çekimde de gerçek hızda (SesKapisi.Dt); zaman ölçeği kapısı yok
        // ses saati oyun hızından bağımsız: sabit kare süresi varsa o, yoksa gerçek zaman (deltaTime / timeScale, hız kare içinde değişince sapıyordu)
        float gdt = Mathf.Min(Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime, 0.1f);

        if (Kapali(gm))
        {
            if (Duraklatildi) Duraklat(false);
            SessizeGec();
            saat += gdt;
            SonVuruslar();
            VerIsaretleri();
            Sondur(Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime));
            GorselYaz(gdt);
            KenarTabani();
            BayrakTemizle();
            Yayinla();
            return;
        }
        oZafer = false;
        oKayip = KayipSahnesi.Aktif;
        sonTur = 0;
        sonVurusSuruyor = false;

        // duraklatma ve ayarlar paneli: sesler bekler, model ve saat donar
        if (GameManager.isGamePaused || Time.timeScale <= 0f)
        {
            if (!Duraklatildi) Duraklat(true);
            KenarTabani();
            BayrakTemizle();
            return;
        }
        if (Duraklatildi) Duraklat(false);
        if (sessizdi)
        {
            sessizdi = false;
            faz = Faz.Bos;
            fazBitis = 0f;
            yenidenBasla = saat + 0.4f;
            KenarTabani();
        }

        saat += gdt;
        var g = GirdiTopla(gm, gdt);
        bool adim = AdimOku();
        float dD = g.D - oD;
        oD = g.D;
        Kenarlar(gm, g, dD);
        // uzun tutulan nefes borç biriktirir
        if (vurus != null && vurus.tutuyor && saat - vurus.tutBas > 0.5f) model.Ekle(0f, (vurus.ad == "sniper" ? 0.04f : 0.02f) * gdt);
        toparlanma = model.Adim(g);
        if (TestSiddet >= 0f) model.I = TestSiddet;
        durum = DurumSec(g);
        Vuruslar();
        if (vurus == null) Ritim(adim, g);
        VerIsaretleri();
        GogusYaz(gdt);
        GenlikYaz(g, gdt);
        Kisiklar(gdt);
        GorselYaz(gdt);
        SesYaz(gdt, g);
        Yayinla();
        BayrakTemizle();
    }

    bool Kapali(GameManager gm)
    {
        return !fpc.isActiveAndEnabled || BossGirisi.Oynuyor || GirisSahnesi.Oynuyor || ZaferSahnesi.Aktif || Dusman.DunyaDonuk
               || (gm != null && gm.OyunBitti);
    }

    void SessizeGec()
    {
        if (sessizdi) return;
        sessizdi = true;
        vurus = null;
        faz = Faz.Bos;
        kalkisBekliyor = false;
        kalkisSonra = false;
        kalkisSiradaki = false;
        armed = false;
        durum = Durum.Sessiz;
    }

    void Duraklat(bool dur)
    {
        for (int i = 0; i < k.Length; i++)
        {
            if (k[i] == null) continue;
            if (dur) k[i].Pause();
            else k[i].UnPause();
        }
        Duraklatildi = dur;
    }

    // kapalı / duraklatılmışken kaçan kenarlar açılışta vuruş başlatmasın
    void KenarTabani()
    {
        oY = fpc.Yorgun;
        oKosuyor = fpc.Kosuyor;
        oD = fpc.Dayaniklilik;
        oKorku = KorkuEtkisi.Siddet > 0.001f;
        oMesgul = BombaAtici.Mesgul;
        oSersem = SersemEtkisi.Sayac;
        oSniper = SniperDurumu();
        oHavada = hh.SonHavadaSure;
        sonAdimSayisi = hh.AdimSayisi;
        var gm = GameManager.Instance;
        Balta b = gm != null ? gm.Balta : null;
        if (b != null) { oSav = b.Savuruyor; oDarbe = b.DarbeZamani; }
        model.Esitle(oD, oY);
    }

    NefesModeli.Girdi GirdiTopla(GameManager gm, float gdt)
    {
        var g = new NefesModeli.Girdi();
        g.saat = saat;
        g.dt = gdt;
        g.D = fpc.Dayaniklilik;
        g.Y = fpc.Yorgun;
        g.kosuyor = fpc.Kosuyor;
        g.hareket = hh.Hareket;
        g.F = KorkuEtkisi.Siddet;
        // savunma kritikken gerginlik (alarm eşiğinden 0.04'e)
        stres = gm != null && gm.AttackHeal > 0f && !gm.OyunBitti ? Mathf.Clamp01(Mathf.InverseLerp(gm.alarmEsigi, 0.04f, gm.AttackHeal)) : 0f;
        g.S = stres;
        g.onarim = JeneratorOnarim.Mesgul;
        g.yakin = YakinOku();
        g.korkuDurum = durum == Durum.Korku;
        g.taban = Taban();
        return g;
    }

    float Taban()
    {
        float t = 0f;
        if (korkuTabanAktif) t = Mathf.Max(t, korkuTaban);
        if (saat < sersemTabanBitis) t = Mathf.Max(t, sersemTaban);
        if (saat < cezaBitis) t = Mathf.Max(t, 0.70f);
        return t;
    }

    // ritimde kullanılan sürüş: zorunlu taban hemen etkisini göstersin
    float Ietkin => Mathf.Max(model.I, Taban());

    bool YakinOku()
    {
        if (TestYakin >= 0) { yakin = TestYakin == 1; return yakin; }
        if (saat < yakinSonraki) return yakin;
        yakinSonraki = saat + 0.25f;
        yakin = false;
        Transform c = cam != null ? cam : transform;
        Vector3 ileri = c.forward;
        ileri.y = 0f;
        if (ileri.sqrMagnitude < 1e-4f) return yakin;
        ileri.Normalize();
        Vector3 p = transform.position;
        var liste = Dusman.Hepsi;
        for (int i = 0; i < liste.Count; i++)
        {
            var d = liste[i];
            if (d == null || d.OlduMu) continue;
            Vector3 fark = d.transform.position - p;
            fark.y = 0f;
            float m = fark.magnitude;
            if (m > 4f) continue;
            if (m < 0.01f || Vector3.Dot(ileri, fark / m) > 0.3f) { yakin = true; break; }
        }
        return yakin;
    }

    bool AdimOku()
    {
        int n = hh.AdimSayisi;
        if (n == sonAdimSayisi) return false;
        sonAdimSayisi = n;
        float ara = saat - sonAdim;
        if (ara < 1f)
        {
            if (ara > 0.05f)
            {
                adimAraligi = adimAraligi <= 0f ? ara : 0.5f * adimAraligi + 0.5f * ara;
                // oran seçimi için daha sakin ortalama: 7 / 8 karelik adımlar aralığı 0.244-0.256 arasında sallayıp kararı sınırda bırakıyordu
                ritimAraligi = ritimAraligi <= 0f ? ara : 0.75f * ritimAraligi + 0.25f * ara;
            }
            adimGorulen++;
        }
        else adimGorulen = 1;
        sonAdim = saat;
        // adım sesi çıkarken nefes bir an çekilir (15.12: -1 / -1.5 dB uzun verişte adım adım pompalıyordu, yarısına indi)
        float t = fpc.Kosuyor ? 0.92f : 0.95f;
        adimKis = Mathf.Min(adimKis, t);
        adimKisTaban = t;
        adimKisTut = saat + 0.02f;
        return true;
    }

    int SniperDurumu()
    {
        if (TestSniperDurum >= 0) return TestSniperDurum;
        var sn = SilahTemel.Eldeki as Sniper;
        if (sn == null) return 0;
        return sn.NefesCezada ? 2 : sn.NefesTutuluyor ? 1 : 0;
    }

    bool DurbunAcik()
    {
        if (TestDurbun >= 0) return TestDurbun == 1;
        var sn = SilahTemel.Eldeki as Sniper;
        return sn != null && sn.DurbunIstendi;
    }

    Durum DurumSec(in NefesModeli.Girdi g)
    {
        if (vurus != null && vurus.ad == "korku") return Durum.Korku;
        if (g.F >= 0.15f && !g.Y) return Durum.Korku;
        if (vurus != null && vurus.tutuyor) return Durum.Tutma;
        if (g.Y) return Durum.Tukenme;
        if (toparlanma) return Durum.Toparlanma;
        if (model.Kosu) return Durum.Kosu;
        if (g.hareket > 0.3f && fpc.Grounded) return Durum.Yuruyus;
        return Durum.Sakin;
    }

    // ================================================================ kenarlar -> itkiler + vuruş istekleri
    void Kenarlar(GameManager gm, in NefesModeli.Girdi g, float dD)
    {
        bool korkuBasi = g.F > 0.001f && !oKorku;
        if (korkuBasi)
        {
            // kükreme nefesi kesip tükeniş sanıldıysa yazılan borç geri alınır (kükreme kendi borcunu yazar)
            if (saat - tukenisSaat <= 0.15f) { model.Ekle(0f, -0.35f, -0.35f); tukenisSaat = -99f; }
            korkuGmax = g.F;
            korkuTabanAktif = false;
            Iste(P_KORKU, "korku", KorkuVurusu);
        }
        if (korkuOlcuyor) korkuGmax = Mathf.Max(korkuGmax, g.F);
        if (korkuTabanAktif && g.F < 0.15f) korkuTabanAktif = false;

        // tükeniş: HUD kartının patladığı karede hırıltı
        if (g.Y && !oY && dD >= -0.05f)
        {
            tukenisSaat = saat;
            bool kukremeTutusu = vurus != null && vurus.ad == "kukreme" && vurus.tutuyor;
            if (!korkuBasi && !kukremeTutusu) Iste(P_TUKENIS, "tukenis", TukenisVurusu);
        }
        if (!g.Y && oY) enUzunSonraki = true;
        if (g.kosuyor && !oKosuyor) Kalkis();
        if (!g.kosuyor) { kalkisSonra = false; kalkisSiradaki = false; }

        // sersemlik
        if (SersemEtkisi.Sayac != oSersem)
        {
            oSersem = SersemEtkisi.Sayac;
            float ss = Mathf.Clamp01(SersemEtkisi.SonSiddet);
            sersemTaban = 0.25f + 0.35f * ss;
            sersemTabanBitis = saat + SersemEtkisi.SonSure + 0.5f;
            if (!(vurus != null && vurus.ad == "korku")) Iste(P_SERSEM, "sersem", SersemVurusu);
        }

        // kükreme açılıyor: menzildeyse nefes tutulur
        if (kukremeBoss != null || testKukreme)
        {
            Vector3 kp;
            float menzil;
            if (testKukreme)
            {
                kp = testKonum; menzil = testMenzil;
                sonKukremeBoss = null; sonKukremeGuc = testGuc;
            }
            else
            {
                kp = kukremeBoss.transform.position; menzil = kukremeBoss.korkuMenzili;
                sonKukremeBoss = kukremeBoss; sonKukremeGuc = -1f;
            }
            sonKukremeSaat = saat;
            if ((transform.position - kp).magnitude <= menzil) Iste(P_KUKREME, "kukreme", KukremeVurusu);
        }
        if (bKukredi && vurus != null && vurus.ad == "kukreme") vurus.olay = bKukrediSus ? 1 : 2;

        // dürbün: tutma / bırakma / ceza
        int sd = SniperDurumu();
        if (sd != oSniper)
        {
            if (sd == 2)
            {
                cezaBitis = saat + 1.5f;
                if (vurus != null && vurus.ad == "sniper") vurus.olay = 2;
                else Iste(P_TUT, "sniper", CezaVurusu);
            }
            else if (sd == 1 && oSniper == 0)
            {
                // dürbünün kendi tutuşu sürüyorsa Shift onu devralır: yeni iç çekiş yok, tutuş Shift bırakılana dek
                if (vurus != null && vurus.ad == "durbun") { vurus.ad = "sniper"; vurus.tutBitis = saat + 60f; }
                else Iste(P_TUT, "sniper", SniperVurusu);
            }
            else if (sd == 0 && oSniper == 1 && vurus != null && vurus.ad == "sniper") vurus.olay = 1;
            oSniper = sd;
        }

        // 15.12 dürbün açılınca nefes yerleşir: kısa, sessiz iç çekiş ve tutuş; atışta mermiden sonra, kapanınca ya da ~2 sn sonra bırakılır.
        // Yalnız ses (nişan sallantısı yine Shift'le azalır). Koşarken, tükenmişken, korkuda ya da soluk soluğayken tutulmaz
        durbunAcik = DurbunAcik();
        if (durbunAcik && !oDurbun && sd == 0 && saat - sonDurbunSaat > 1.5f && (vurus == null || vurus.oncelik < P_TUT)
            && durum != Durum.Kosu && durum != Durum.Tukenme && durum != Durum.Korku && model.I < 0.55f)
        {
            sonDurbunSaat = saat;
            Iste(P_TUT, "durbun", DurbunVurusu);
        }
        if (vurus != null && vurus.ad == "durbun" && vurus.olay == 0)
        {
            if (!durbunAcik) vurus.olay = 1;
            else if (bAtesSniper) vurus.olay = 3;
        }
        oDurbun = durbunAcik;

        // balta incelemesi: SilahInceleme'nin nefes istekleri (al / tut / ver / bırak)
        for (int i = 0; i < incelemeKuyruk.Count; i++) IncelemeIstegi(incelemeKuyruk[i]);
        Balta b = gm != null ? gm.Balta : null;
        bool baltaSavuruyor = b != null && b.Savuruyor;
        if (vurus != null && vurus.ad == "inceleme" && vurus.olay == 0 && (!SilahInceleme.Suruyor || baltaSavuruyor)) vurus.olay = I_BIRAK;

        // bomba: pişirirken nefes tutulur, atışta efor
        bool mesgul = BombaAtici.Mesgul;
        if (mesgul && !oMesgul) Iste(P_TUT, "bomba", BombaVurusu);
        if (bAtildi)
        {
            model.Ekle(0.06f, 0.04f);
            if (vurus != null && vurus.ad == "bomba") vurus.olay = 1;
        }
        else if (!mesgul && oMesgul && vurus != null && vurus.ad == "bomba" && vurus.olay == 0) vurus.olay = 2;
        oMesgul = mesgul;

        // balta: yeni savuruş (zincirdeki de: darbe zamanı geri sarar)
        bool eldeBalta = b != null && SilahTemel.Eldeki == b;
        if (b != null)
        {
            bool sav = b.Savuruyor;
            float dz = b.DarbeZamani;
            if (sav && (!oSav || dz < oDarbe - 0.001f))
            {
                salinimNo++;
                if (eldeBalta)
                {
                    if (b.DarbeAdi == "sekme")
                    {
                        model.Ekle(0.03f, 0f);
                        if (Zar() < 0.6f && saat - sonEforSaat >= 0.35f) Iste(P_EFOR, "efor", v => EforVurusu(v, "efor_hafif", 0.18f));
                    }
                    else if (b.AgirMi && Zar() < 0.85f) Iste(P_EFOR, "kurma", KurmaVurusu);
                }
            }
            oSav = sav;
            oDarbe = dz;
        }
        if (bAtesBalta)
        {
            float I = model.I;
            if (bAtesBaltaAgir)
            {
                model.Ekle(0.12f, 0.06f);
                Iste(P_EFOR, "efor", v => EforVurusu(v, "efor_agir", 0.32f + 0.08f * I));
            }
            else
            {
                model.Ekle(0.06f, 0.03f);
                for (int i = hafifSalinimlar.Count - 1; i >= 0; i--) if (saat - hafifSalinimlar[i] > 0.7f) hafifSalinimlar.RemoveAt(i);
                int zincir = hafifSalinimlar.Count;
                hafifSalinimlar.Add(saat);
                float olasilik = Mathf.Min(0.9f, 0.35f + 0.15f * zincir + 0.30f * I);
                if (Zar() < olasilik && saat - sonEforSaat >= 0.35f) Iste(P_EFOR, "efor", v => EforVurusu(v, "efor_hafif", 0.20f + 0.06f * I));
            }
        }
        // baltanın ilk isabeti: efor sıkışır, nefes çekilir
        if (bVurulduBalta && vurulanSalinim != salinimNo)
        {
            vurulanSalinim = salinimNo;
            gerginlikHedef = 0.55f;
            darbeKis = 0.63f;
            darbeKisTut = saat + 0.08f;
        }
        // kendi ateşimiz (balta dışı): nefes çekilir
        if (bAtesSilah)
        {
            sonAtesSaat = saat;
            atesKis = 0.5f;
            atesKisTut = saat + 0.12f;
        }
        if (bKirildi) Iste(P_EFOR, "kirilma", KirilmaVurusu);

        // 15.12 zıplama: kalkış karesinde kısa efor soluğu ("hıh"), yorgunken daha belirgin; tutuşta / üst üste zıplamada yok
        if (cc == null) cc = GetComponent<CharacterController>();
        bool yerde = fpc.Grounded;
        if (oYerde && !yerde && cc != null && cc.velocity.y > 2f)
        {
            model.Ekle(0.03f, 0.01f);
            bool tutus = vurus != null && vurus.oncelik >= P_TUT;
            if (!tutus && saat - sonEforSaat >= 0.5f && Zar() < 0.85f) Iste(P_EFOR, "efor", v => EforVurusu(v, "efor_hafif", 0.13f + 0.10f * model.I));
        }
        oYerde = yerde;

        // sert iniş
        if (hh.SonHavadaSure != oHavada)
        {
            oHavada = hh.SonHavadaSure;
            if (hh.SonInisGucu >= 0.7f)
            {
                model.Ekle(0.05f, 0f);
                if (Zar() < 0.6f && saat - sonEforSaat >= 0.35f) Iste(P_EFOR, "efor", v => EforVurusu(v, "efor_hafif", 0.15f));
            }
        }

        // dalga temizlendi: "bir nefeslik" ağır çekimde iç çekiş (bayrak GameManager.LateUpdate'ten sonraki karede okunur)
        if (bDalga && !model.Kosu && durum != Durum.Tukenme && durum != Durum.Korku && durum != Durum.Tutma && saat - sonIcCekis > 10f)
            Iste(P_EFOR, "dalga", DalgaVurusu);

        oY = g.Y;
        oKosuyor = g.kosuyor;
        oKorku = g.F > 0.001f;
    }

    void IncelemeIstegi(SilahInceleme.NefesIstegi n)
    {
        int kod = n == SilahInceleme.NefesIstegi.Al ? I_AL : n == SilahInceleme.NefesIstegi.Tut ? I_TUT
                : n == SilahInceleme.NefesIstegi.Ver ? I_VER : I_BIRAK;
        if (vurus != null && vurus.ad == "inceleme")
        {
            if (kod != I_AL) vurus.olay = kod;
            return;
        }
        // 12.12 Al ile Tut / Ver / Bırak aynı karede gelirse (sabit zamanlı inceleme) Al vuruşu kurulur, sonraki istek ona yazılır
        if (kod != I_AL && istekVar && istek.ad == "inceleme" && incelemeIlkAl)
        {
            Iste(P_TUT, "inceleme", v => { v.olay = kod; return IncelemeVurusu(v, I_AL); });
            return;
        }
        if (kod == I_BIRAK) return;
        incelemeIlkAl = kod == I_AL;
        Iste(P_TUT, "inceleme", v => IncelemeVurusu(v, kod));
    }

    // kalkış: koşuya basınca sıradaki nefes ilk adımda ağızdan alınır
    void Kalkis()
    {
        if (vurus != null || faz == Faz.Ozel || faz == Faz.Bos) return;
        // iç çekiş kesilmez; ardından kısa ağız verişi, kalkış nefesi onun arkasındaki ilk adımda
        if (faz == Faz.Al) { kalkisSonra = true; return; }
        float sonrakiAl = kenetli ? saat + Mathf.Max(0, N - adimSayac) * adimAraligi : (faz == Faz.Ver ? fazBitis + tPause : fazBitis);
        // sıradaki iç çekiş zaten yakınsa kalkış nefesi o olur (ağızdan)
        if (sonrakiAl - saat <= 0.35f) { kalkisSiradaki = true; return; }
        // 15.12 kullanıcı "takılma, geri tepme": veriş 80 ms'de kopuyordu. Bitmek üzereyse (0.3 sn) kendi biter, değilse 0.2 sn'de söner
        for (int i = 0; i < EFOR; i++)
            if (sesDisa[i] && fadeHiz[i] <= 0f && saat < cekSonu[i] - 0.3f) Sustur(i, 0.2f);
        faz = Faz.Bekle;
        adimSayac = N;
        kalkisBekliyor = true;
        kalkisBas = saat;
    }

    void Iste(int oncelik, string ad, Func<Vurus, IEnumerator<float>> uret)
    {
        if (istekVar && oncelik < istek.oncelik) return;
        istek = new Istek { oncelik = oncelik, ad = ad, uret = uret };
        istekVar = true;
    }

    // ================================================================ vuruş koşucusu (ses saatiyle)
    void Vuruslar()
    {
        if (istekVar)
        {
            istekVar = false;
            if (vurus == null || istek.oncelik >= vurus.oncelik)
            {
                if (vurus != null)
                {
                    // öndeki vuruş kesilir: efor 80 ms, çekirdeğindeki nefes 120 ms (15.12: 40 / 50 ms kopma gibi duyuluyordu)
                    KesEfor(0.08f);
                    KesNefesler(KES);
                    VurusuKapat();
                }
                var yeni = new Vurus { ad = istek.ad, oncelik = istek.oncelik, bas = saat, bekle = saat };
                yeni.adim = istek.uret(yeni);
                vurus = yeni;
            }
        }
        for (int koruma = 0; koruma < 8 && vurus != null; koruma++)
        {
            var v = vurus;
            if (v.tutuyor)
            {
                if (v.olay == 0 && saat < v.tutBitis) break;
                v.tutuyor = false;
                v.sonuc = v.olay != 0 ? 1 : 2;
                v.tutToplam = saat - v.tutBas;
            }
            else if (v.sonraki)
            {
                if (Time.frameCount == v.bekleKare && v.olay == 0) break;
                v.sonraki = false;
            }
            else if (saat < v.bekle && v.olay == 0) break;
            if (!v.adim.MoveNext())
            {
                if (vurus == v) VurusuKapat();
                break;
            }
            if (vurus != v) break;
            float y = v.adim.Current;
            if (y == TUT) { v.tutuyor = true; v.tutBas = saat; }
            else if (y == SONRAKI) { v.sonraki = true; v.bekleKare = Time.frameCount; }
            else v.bekle = saat + y;
        }
    }

    // vuruş bitti: ritim 0.15-0.30 sn sonra Al ile döner (kenetliyse ondan sonraki ilk adımda)
    void VurusuKapat()
    {
        var v = vurus;
        vurus = null;
        if (v == null) return;
        float tut = v.tutuyor ? saat - v.tutBas : v.tutToplam;
        if (tut > 1f) enUzunSonraki = true;
        if (v.ad == "korku") korkuOlcuyor = false;
        float r = Aralikta(0.15f, 0.30f);
        kalkisSonra = false;
        faz = Faz.Bekle;
        fazBitis = saat + r;
        yenidenBasla = Mathf.Max(yenidenBasla, saat + r);
        adimSayac = N;
    }

    float Kalan(float zaman) => zaman - saat;

    // tükeniş: hırıltılı iç çekiş, sonra serbest tükenme verişi
    IEnumerator<float> TukenisVurusu(Vurus v)
    {
        KesNefesler(KES);
        yakalaSayac = rnd.Next(2, 5);
        int i = Cal(SecHerhangi("tukenis"), 0.34f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
        yield return Kalan(cekSonu[i] - 0.06f);
        int j = VerSerbest(3, v.oncelik);
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    // kükreme açılırken: nefes tutulur (en çok 2 sn), susturulunca ya da sürede bırakılır
    IEnumerator<float> KukremeVurusu(Vurus v)
    {
        int ic = AlinanNefes();
        if (ic < 0)
        {
            KesNefesler(KES);
            int i = Cal(SecHerhangi("tut"), 0.10f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
            yield return Kalan(cekSonu[i]);
        }
        else yield return Kalan(cekSonu[ic]);
        if (v.olay == 0)
        {
            v.tutBitis = v.bas + 2.0f;
            yield return TUT;
        }
        float s = v.olay == 1 ? 0.16f : 0.10f;
        v.olay = 0;
        int j = Cal(SecBirak(true), s, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    // kükreme çarptı: irkilme, göğüs dolu donar, titrek veriş
    IEnumerator<float> KorkuVurusu(Vurus v)
    {
        KesNefesler(KES);
        KesEfor(0.08f);
        float gh = 1f;
        if (saat - sonKukremeSaat <= 5f)
        {
            if (sonKukremeBoss != null) gh = sonKukremeBoss.SonKorku;
            else if (sonKukremeGuc >= 0f) gh = sonKukremeGuc;
        }
        gh = Mathf.Clamp01(gh);
        korkuOlcuyor = true;
        int i = Cal(SecHerhangi("irkilme"), 0.30f * (0.6f + 0.4f * gh), PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
        float irkSon = cekSonu[i];
        yield return Kalan(irkSon);
        korkuOlcuyor = false;
        float gk = korkuGmax;
        model.Ekle(0f, 0.15f * gk, 0.10f * gk);
        korkuTaban = 0.55f * gk;
        korkuTabanAktif = true;
        gogusIc = 1f;
        // tutuş irkilmenin çekirdek sonundan sayılır (kare kayması birikmesin)
        v.tutBitis = irkSon + 0.8f + 0.6f * gk;
        yield return TUT;
        int j = Cal(SecHerhangi("titrek"), 0.22f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    // sersemlik: hava kesilir (of), kısa tutuş, toparlanma soluğu
    IEnumerator<float> SersemVurusu(Vurus v)
    {
        float s = Mathf.Clamp01(SersemEtkisi.SonSiddet);
        KesNefesler(KES);
        KesEfor(0.08f);
        int i = Cal(SecHerhangi("of"), 0.38f * (0.6f + 0.4f * s), PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
        float ofSon = cekSonu[i];
        yield return Kalan(ofSon);
        // tutuş "of"un çekirdek sonundan sayılır
        v.tutBitis = ofSon + 0.4f + 0.3f * s;
        yield return TUT;
        int j = Cal(SecUc("l3_al", true, 0.5f), 0.30f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
        enUzunSonraki = true;
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    // dürbün: nefes tutulur, bırakınca veriş; ceza gelirse tükeniş + kısa soluma
    IEnumerator<float> SniperVurusu(Vurus v)
    {
        int ic = AlinanNefes();
        if (ic < 0)
        {
            KesNefesler(KES);
            int i = Cal(SecHerhangi("tut"), 0.12f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
            yield return Kalan(cekSonu[i]);
        }
        else yield return Kalan(cekSonu[ic]);
        if (v.olay == 0)
        {
            v.tutBitis = saat + 60f;
            yield return TUT;
        }
        int olay = v.olay;
        v.olay = 0;
        if (olay == 2)
        {
            var alt = CezaAdimlari(v);
            while (alt.MoveNext()) yield return alt.Current;
        }
        else
        {
            int j = Cal(SecBirak(v.tutToplam < 1.5f), 0.12f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
            yield return Kalan(cekSonu[j] - 0.06f);
        }
    }

    // 15.12 dürbün yerleşmesi: sessiz iç çekiş, ~2 sn tutuş; olay 1 dürbün kapandı / Shift bıraktı, 2 ceza, 3 atış (veriş tepmeden sonra).
    // Shift gelirse ad "sniper" olur ve tutuş Shift'e kadar sürer (SniperVurusu gibi biter)
    IEnumerator<float> DurbunVurusu(Vurus v)
    {
        int ic = AlinanNefes();
        if (ic < 0)
        {
            KesNefesler(KES);
            int i = Cal(SecHerhangi("tut"), 0.09f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
            yield return Kalan(cekSonu[i]);
        }
        else yield return Kalan(cekSonu[ic]);
        if (v.olay == 0)
        {
            v.tutBitis = v.ad == "sniper" ? saat + 60f : saat + Aralikta(1.8f, 2.4f);
            yield return TUT;
        }
        int olay = v.olay;
        v.olay = 0;
        if (olay == 2)
        {
            var alt = CezaAdimlari(v);
            while (alt.MoveNext()) yield return alt.Current;
            yield break;
        }
        if (olay == 3) yield return 0.22f;
        bool elle = v.ad == "sniper";
        // süre dolunca uzun, sakin veriş; atış / kapanışta kısa; Shift'le uzun tutulduysa uzun
        bool kisa = elle ? v.tutToplam < 1.5f : olay != 0;
        int j = Cal(SecBirak(kisa), elle ? 0.12f : olay == 3 ? 0.11f : 0.09f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    IEnumerator<float> CezaVurusu(Vurus v) => CezaAdimlari(v);

    IEnumerator<float> CezaAdimlari(Vurus v)
    {
        KesNefesler(KES);
        int i = Cal(SecHerhangi("tukenis"), 0.22f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
        yield return Kalan(cekSonu[i] - 0.06f);
        int j = VerSerbest(3, v.oncelik);
        yield return Kalan(cekSonu[j] - 0.06f);
    }

    // bomba: pim çekilirken efor soluğu, pişirirken tutuş (en çok 3 sn), atışta efor
    IEnumerator<float> BombaVurusu(Vurus v)
    {
        yield return 0.10f;
        if (v.olay == 0)
        {
            KesNefesler(KES);
            int i = Cal(SecHerhangi("efor_al"), 0.18f, PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
            yield return Kalan(cekSonu[i]);
            if (v.olay == 0)
            {
                v.tutBitis = v.bas + 3.0f;
                yield return TUT;
            }
        }
        int olay = v.olay;
        v.olay = 0;
        if (olay == 1)
        {
            int j = Cal(SecHerhangi("efor_agir"), 0.26f, PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
            sonEforSaat = saat;
            yield return Kalan(bitis[j] + 0.15f);
        }
        else
        {
            int j = Cal(SecBirak(true), 0.12f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
            yield return Kalan(cekSonu[j] - 0.06f);
        }
    }

    // ağır savuruşun kalkışı: kısa sert iç çekiş, darbeye kadar tutuş
    IEnumerator<float> KurmaVurusu(Vurus v)
    {
        KesNefesler(KES);
        int i = Cal(SecHerhangi("efor_al"), 0.16f, PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
        yield return Kalan(cekSonu[i]);
        if (v.olay == 0)
        {
            v.tutBitis = saat + 0.6f;
            yield return TUT;
        }
    }

    IEnumerator<float> EforVurusu(Vurus v, string kova, float ses)
    {
        KesNefesler(KES);
        int i = Cal(SecHerhangi(kova), ses, PerdeCiz(), EFOR, Tur.Efor, v.oncelik, false);
        sonEforSaat = saat;
        yield return Kalan(bitis[i] + 0.15f);
    }

    IEnumerator<float> KirilmaVurusu(Vurus v)
    {
        yield return 0.25f;
        int i = Cal(SecBirak(true), 0.16f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
        yield return Kalan(cekSonu[i] - 0.06f);
    }

    IEnumerator<float> DalgaVurusu(Vurus v)
    {
        // iç çekiş hemen gelir, çalan nefes sert kesilmez, yumuşakça söner
        KesNefesler(0.14f);
        int i = Cal(SecUc("rahatlama", false, 99f), 0.22f, PerdeCiz(), -1, Tur.Ozel, v.oncelik, false);
        model.Ekle(0f, -0.06f);
        if (model.TepeB >= 0.45f && fpc.Dayaniklilik >= 0.80f)
        {
            model.Rahatla();
            armed = false;
            sonRahatlama = saat;
        }
        sonIcCekis = saat;
        yield return Kalan(cekSonu[i] - 0.06f);
    }

    // balta incelemesi (SilahInceleme isteğiyle): Al = hazırlık iç çekişi, Tut = sessiz tutuş (0.9 sn), Ver = rahat veriş, Bırak = kısa veriş
    IEnumerator<float> IncelemeVurusu(Vurus v, int ilk)
    {
        int ist = ilk;
        float tutSure = 0f;
        bool tutuldu = false;
        if (ist == I_AL)
        {
            KesNefesler(KES);
            Cal(SecUc("tut", false, 99f), 0.10f, PerdeCiz(), -1, Tur.Al, v.oncelik, false);
            float sinir = saat + 0.9f;
            ist = 0;
            while (ist == 0)
            {
                yield return SONRAKI;
                if (v.olay != 0) { ist = v.olay; v.olay = 0; }
                else if (saat >= sinir) ist = I_ZAMAN;
            }
            // tutulmadan biten / iptal edilen incelemede veriş yok, ritim kendiliğinden döner
            if (ist == I_ZAMAN || ist == I_BIRAK) yield break;
        }
        if (ist == I_TUT)
        {
            tutuldu = true;
            v.tutBitis = saat + 0.9f;
            yield return TUT;
            tutSure = v.tutToplam;
            ist = v.olay != 0 ? v.olay : I_ZAMAN;
            v.olay = 0;
        }
        if (ist == I_VER)
        {
            int j = Cal(SecBirak(false), Mathf.Min(0.18f, 0.14f + 0.06f * model.I), PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
            yield return Kalan(cekSonu[j] - 0.06f);
        }
        else if (tutuldu && (ist == I_ZAMAN || (ist == I_BIRAK && tutSure > 0.3f)))
        {
            int j = Cal(SecBirak(true), ist == I_ZAMAN ? 0.10f : 0.12f, PerdeCiz(), -1, Tur.Ver, v.oncelik, false);
            yield return Kalan(cekSonu[j] - 0.06f);
        }
    }

    // ================================================================ bitiş vuruşları (kapalıyken, efor sesinde)
    void SonVuruslar()
    {
        bool zafer = ZaferSahnesi.Aktif && !KayipSahnesi.Aktif && !SonVurusKamerasi.Suruyor;
        bool kayip = KayipSahnesi.Aktif;
        if (kayip && !oKayip)
        {
            sonTur = 2;
            sonAsama = 0;
            int i = Cal(SecHerhangi("irkilme"), 0.40f, PerdeCiz(), EFOR, Tur.Efor, P_SON, false);
            sonBekle = cekSonu[i] + 0.35f;
        }
        else if (zafer && !oZafer)
        {
            sonTur = 1;
            sonAsama = 1;
            Cal(SecUc("rahatlama", true, 99f), 0.30f, PerdeCiz(), EFOR, Tur.Ozel, P_SON, false);
        }
        oZafer = zafer;
        oKayip = kayip;
        if (sonTur == 2 && sonAsama == 0 && saat >= sonBekle)
        {
            sonAsama = 1;
            Cal(SecHerhangi("titrek"), 0.25f, PerdeCiz(), EFOR, Tur.Efor, P_SON, false);
        }
        sonVurusSuruyor = sonTur != 0 && (sonAsama == 0 || saat < bitis[EFOR]);
        if (!sonVurusSuruyor) sonTur = 0;
    }

    // kapalıyken tüm sesler 0.15 sn'de söner (süren bitiş vuruşu hariç)
    void Sondur(float dt)
    {
        for (int i = 0; i < k.Length; i++)
        {
            if (k[i] == null) continue;
            if (i == EFOR && sonVurusSuruyor)
            {
                k[i].volume = taban[i] * fade[i] * NefesSesCarpani;
                continue;
            }
            if (fade[i] > 0f)
            {
                fade[i] = Mathf.MoveTowards(fade[i], 0f, dt / 0.15f);
                if (fade[i] <= 0f) { k[i].Stop(); SesBitti(i); }
            }
            k[i].volume = taban[i] * fade[i] * NefesSesCarpani;
        }
    }

    // ================================================================ ritim (vuruş yokken)
    void Ritim(bool adim, in NefesModeli.Girdi g)
    {
        if (armed && (model.Kosu || g.Y)) armed = false;
        if (!armed && model.RahatlamaHakki(saat, g.D, g.Y, sonRahatlama, sonIcCekis, false)) armed = true;

        bool kenet = KenetliMi(g);
        if (kenet && !kenetli) adimSayac = faz == Faz.Al ? 0 : NIn(N);
        kenetli = kenet;
        if (saat < yenidenBasla) return;

        if (kalkisBekliyor)
        {
            if (((adim && kenet) || saat - kalkisBas > 0.3f) && CekirdekBitti())
            {
                kalkisBekliyor = false;
                AlBaslat(adim && kenet, true);
                adimSayac = 0;
            }
            return;
        }
        if (faz == Faz.Ozel)
        {
            if (saat < ozelBitis) return;
            faz = Faz.Bekle;
            fazBitis = saat;
            adimSayac = N;
        }
        if (armed && (faz == Faz.Bekle || faz == Faz.Bos) && CekirdekBitti()) { RahatlamaBaslat(adim && kenet); return; }

        if (kenet)
        {
            if (!adim) return;
            adimSayac++;
            if (faz == Faz.Al)
            {
                if (adimSayac >= NIn(N) || kalkisSonra)
                {
                    if (CekirdekBitti())
                    {
                        if (armed) RahatlamaBaslat(true);
                        else VerBaslat(true);
                    }
                    else if (adimSayac >= NIn(N)) KaymaSayisi++;
                }
            }
            else if (adimSayac >= N && CekirdekBitti() && !AlEngelli())
            {
                // adımdayken rahatlama yalnız verişin yerine geçer (nefes_ref.py gibi), iç çekişin yerine değil
                OranSec();
                AlBaslat(true, false);
                adimSayac = 0;
            }
            return;
        }

        switch (faz)
        {
            case Faz.Bos:
            case Faz.Bekle:
            case Faz.Tut:
                if (saat >= fazBitis && CekirdekBitti() && !AlEngelli()) AlBaslat(false, false);
                break;
            case Faz.Al:
                if ((saat >= fazBitis || kalkisSonra) && CekirdekBitti())
                {
                    if (armed) RahatlamaBaslat(false);
                    else VerBaslat(false);
                }
                break;
            case Faz.Ver:
                if (saat >= fazBitis && CekirdekBitti())
                {
                    if (tPause > 0.05f) { faz = Faz.Bekle; fazBitis = saat + tPause; }
                    else if (!AlEngelli()) AlBaslat(false, false);
                }
                break;
        }
    }

    bool KenetliMi(in NefesModeli.Girdi g)
    {
        bool d = durum == Durum.Yuruyus || durum == Durum.Kosu || ((durum == Durum.Toparlanma || durum == Durum.Tukenme) && g.hareket > 0.3f);
        return d && fpc.Grounded && adimGorulen >= 2 && adimAraligi > 0f && saat - sonAdim < 1.5f * adimAraligi + 0.1f && saat >= cezaBitis;
    }

    static int NIn(int n) => n == 3 ? 1 : n == 4 ? 2 : 3;

    void OranSec()
    {
        int[] secenek = durum == Durum.Tukenme ? Oran34 : durum == Durum.Yuruyus ? Oran68 : Oran468;
        float P = 60f / NefesModeli.Hiz(Ietkin);
        float a = ritimAraligi > 0f ? ritimAraligi : adimAraligi;
        N = OranKarari(N, secenek, a, P);
    }

    // oran kararı (nefes_ref.py oran_sec ile aynı): en yakın oran; soluk hızlanırken beklemez (2:2 nefes nefese tükenişten önce gelsin),
    // yavaşlarken 0.88 payla geç döner
    public static int OranKarari(int N, int[] secenek, float a, float P)
    {
        int enIyi = secenek[0];
        float enHata = Mathf.Abs(enIyi * a - P);
        for (int i = 1; i < secenek.Length; i++)
        {
            float h = Mathf.Abs(secenek[i] * a - P);
            if (h < enHata) { enHata = h; enIyi = secenek[i]; }
        }
        bool icinde = Array.IndexOf(secenek, N) >= 0;
        float esik = enIyi < N ? 1f : 0.88f;
        return !icinde || enHata < esik * Mathf.Abs(N * a - P) ? enIyi : N;
    }

    // ateşin altında sessiz nefes kaybolmasın: 0.6 sn'ye kadar ertelenir
    bool AlEngelli()
    {
        if (model.I < 0.30f && saat - sonAtesSaat < 0.15f)
        {
            if (alBeklemeBas < 0f) alBeklemeBas = saat;
            if (saat - alBeklemeBas < 0.6f) return true;
        }
        return false;
    }

    bool CekirdekBitti()
    {
        for (int i = 0; i < k.Length; i++)
            if (fadeHiz[i] <= 0f && saat < cekSonu[i] - 0.06f) return false;
        return true;
    }

    // serbest nefeste süre bir kez çekilir (iç / dış / bekleme payları)
    void NefesCiz()
    {
        float I = Ietkin;
        float P = 60f / NefesModeli.Hiz(I);
        float j = durum == Durum.Tukenme ? 0.15f : durum == Durum.Korku ? 0.20f : 0.08f;
        j += 0.08f * stres;
        float Pc = P * (1f + Aralikta(-j, j));
        // 15.12 dürbünde sakin nişancı nefesi: dururken soluk %20 yavaş
        if (durbunAcik && durum == Durum.Sakin) Pc *= 1.2f;
        float u = Mathf.Clamp01((I - 0.10f) / 0.30f);
        float pf = 0.22f * (1f - u * u * (3f - 2f * u));
        float q = 0.40f + 0.08f * I;
        tIn = q * Pc * (1f - pf);
        tOut = (1f - q) * Pc * (1f - pf);
        tPause = Pc * pf;
        Tempo = 60f / Pc;
    }

    int SeviyeSec(bool kalkis)
    {
        float I = Ietkin;
        if (I >= 0.68f) l3Durum = true;
        else if (I < 0.62f) l3Durum = false;
        if (durum == Durum.Tukenme || saat < cezaBitis) return 3;
        int s = model.A < 0.5f ? 1 : (l3Durum ? 3 : 2);
        if (s < 2 && (durum == Durum.Korku || stres > 0.5f || kalkis)) s = 2;
        return s;
    }

    float NefesSesi(bool ice)
    {
        float I = Ietkin;
        float v = 0.05f + 0.295f * Mathf.Pow(I, 1.1f);
        if (durum == Durum.Toparlanma) v += 0.10f * (1f - Mathf.Clamp01((fpc.Dayaniklilik - 0.35f) / 0.45f));
        if (durum == Durum.Tukenme) v *= 1.08f;
        if (durum == Durum.Korku) v *= 0.8f;
        v *= 1f + 0.26f * stres;
        // 14.12 (kullanıcı: "normal yürürken de belli bir nefes sesi olmalı"): yürüyüşte adımların ~5 dB altı (0.106'da ~10 dB altıydı, yağmurda kayboluyordu)
        if (durum == Durum.Yuruyus) v = Mathf.Max(v, YurumeSesi);
        v = Mathf.Min(v, 0.345f);
        v *= Mathf.Pow(10f, Aralikta(-1.5f, 1.5f) / 20f);
        v = Mathf.Max(v, 0.05f);
        if (ice) v *= 0.80f;
        return Mathf.Min(v, 0.40f);
    }

    void AlBaslat(bool adimda, bool kalkis)
    {
        if (kenetli) Tempo = 60f / Mathf.Max(0.05f, N * adimAraligi);
        else NefesCiz();
        kalkis |= kalkisSiradaki;
        kalkisSiradaki = false;
        int lvl = SeviyeSec(kalkis);
        seviye = lvl;
        float slot = kenetli ? NIn(N) * adimAraligi : tIn;
        string kova = AlKova[lvl];
        if (durum == Durum.Tukenme)
        {
            // tükenmede arada bir hıçkırır gibi yakalanan nefes
            yakalaSayac--;
            // 15.12 takılan soluk ara ara (6-9 alışta bir; 4-7'de sık geliyordu)
            if (yakalaSayac <= 0 && slot >= 0.38f) { kova = "yakala"; yakalaSayac = rnd.Next(6, 10); }
        }
        Tercih t = enUzunSonraki ? Tercih.EnUzun : durum == Durum.Sakin ? Tercih.Uzun : Tercih.Yok;
        enUzunSonraki = false;
        perdeNefes = PerdeCiz();
        Cal(Sec(kova, slot, t), NefesSesi(true), perdeNefes, -1, Tur.Al, 0, adimda);
        faz = Faz.Al;
        fazBitis = saat + slot;
        alBeklemeBas = -1f;
    }

    void VerBaslat(bool adimda)
    {
        float slot = kenetli ? (N - NIn(N)) * adimAraligi : tOut;
        if (kalkisSonra)
        {
            // koşu iç çekişin ortasında başladı: kısa ağız verişi, sonra kalkış nefesi
            kalkisSonra = false;
            seviye = Mathf.Max(seviye, 2);
            slot = kenetli ? 2f * adimAraligi : 0.5f;
            int i = Cal(Sec(VerKova[seviye], slot, Tercih.Yok), NefesSesi(false), perdeNefes, -1, Tur.Ver, 0, adimda);
            faz = Faz.Bekle;
            fazBitis = saat + slot;
            adimSayac = N;
            kalkisBekliyor = true;
            kalkisBas = cekSonu[i] - 0.06f;
            return;
        }
        Cal(Sec(VerKova[seviye], slot, Tercih.Yok), NefesSesi(false), perdeNefes, -1, Tur.Ver, 0, adimda);
        faz = Faz.Ver;
        fazBitis = saat + slot;
    }

    // vuruşlardan sonra serbest veriş (tükeniş hırıltısının ardı)
    int VerSerbest(int lvl, int oncelik)
    {
        NefesCiz();
        seviye = lvl;
        return Cal(Sec(VerKova[lvl], tOut, Tercih.Yok), NefesSesi(false), perdeNefes, -1, Tur.Ver, oncelik, false);
    }

    // kazanılmış rahatlama: derin iç çekiş + tepe + burna dönen uzun veriş; HUD kartı sönerken
    void RahatlamaBaslat(bool adimda)
    {
        int i = Cal(SecHerhangi("rahatlama"), 0.20f, PerdeCiz(), -1, Tur.Ozel, 0, adimda);
        model.Rahatla();
        armed = false;
        sonRahatlama = saat;
        sonIcCekis = saat;
        faz = Faz.Ozel;
        ozelBitis = cekSonu[i] + 0.6f;
    }

    // ================================================================ klip seçimi
    Satir Sec(string kova, float slot, Tercih t)
    {
        if (!kovalar.TryGetValue(kova, out var liste) || liste.Count == 0) return Sanal(kova, slot, t == Tercih.EnUzun ? 1 : 0);
        aday.Clear();
        if (slot > 0f)
        {
            float alt = 0.55f * slot, ust = slot + 0.06f;
            for (int i = 0; i < liste.Count; i++)
            {
                float c = liste[i].Cekirdek;
                if (c >= alt && c <= ust) aday.Add(liste[i]);
            }
            // 14.12 yuvaya üçten az klip girince aynıları dönüp duruyordu (yürürken her veriş l1_ver_5): 0.2 sn kısalar da girsin, arada kısa duraklama olur
            if (aday.Count < 3)
                for (int i = 0; i < liste.Count; i++)
                {
                    float c = liste[i].Cekirdek;
                    if (c >= alt - 0.2f && c < alt) aday.Add(liste[i]);
                }
            if (aday.Count == 0)
            {
                Satir en = liste[0];
                for (int i = 1; i < liste.Count; i++)
                    if (Mathf.Abs(liste[i].Cekirdek - slot) < Mathf.Abs(en.Cekirdek - slot)) en = liste[i];
                return Kullan(en);
            }
        }
        else aday.AddRange(liste);
        SonIkiyiAt(kova);
        if (t == Tercih.EnUzun)
        {
            Satir en = aday[0];
            for (int i = 1; i < aday.Count; i++) if (aday[i].Cekirdek > en.Cekirdek) en = aday[i];
            return Kullan(en);
        }
        if (t == Tercih.Uzun && slot > 0f)
        {
            int uzunVar = 0;
            for (int i = 0; i < aday.Count; i++) if (aday[i].Cekirdek >= 0.6f * slot) uzunVar++;
            if (uzunVar > 0) aday.RemoveAll(x => x.Cekirdek < 0.6f * slot);
        }
        return Kullan(EnAzKullanilan());
    }

    Satir SecHerhangi(string kova) => Sec(kova, 0f, Tercih.Yok);

    // en uzun / en kısa (çekirdek sınırıyla)
    Satir SecUc(string kova, bool enUzun, float azamiCek)
    {
        if (!kovalar.TryGetValue(kova, out var liste) || liste.Count == 0) return Sanal(kova, enUzun ? Mathf.Min(azamiCek, 99f) : 0f, enUzun ? 1 : -1);
        Satir en = null;
        for (int i = 0; i < liste.Count; i++)
        {
            var r = liste[i];
            if (r.Cekirdek > azamiCek) continue;
            if (en == null || (enUzun ? r.Cekirdek > en.Cekirdek : r.Cekirdek < en.Cekirdek)) en = r;
        }
        if (en == null)
        {
            en = liste[0];
            for (int i = 1; i < liste.Count; i++) if (liste[i].Cekirdek < en.Cekirdek) en = liste[i];
        }
        return Kullan(en);
    }

    // bırak kovası: kısa (çekirdek < 0.75) ya da uzun
    Satir SecBirak(bool kisa)
    {
        if (!kovalar.TryGetValue("birak", out var liste) || liste.Count == 0) return Sanal("birak", kisa ? 0.57f : 0.95f, 0);
        aday.Clear();
        for (int i = 0; i < liste.Count; i++) if ((liste[i].Cekirdek < 0.75f) == kisa) aday.Add(liste[i]);
        if (aday.Count == 0) aday.AddRange(liste);
        SonIkiyiAt("birak");
        return Kullan(EnAzKullanilan());
    }

    void SonIkiyiAt(string kova)
    {
        if (aday.Count <= 1 || !sonKullanilan.TryGetValue(kova, out var son)) return;
        // 15.12 iki aday kalınca da son çalan seçilmesin (duruştan yürümeye geçişte aynı veriş arka arkaya geliyordu)
        int sinir = aday.Count > 2 ? son.Length : 1;
        for (int j = 0; j < sinir && aday.Count > 1; j++) if (son[j] != null) aday.Remove(son[j]);
    }

    // 0.6 olasılıkla en az kullanılan, yoksa düz rastgele
    Satir EnAzKullanilan()
    {
        if (rnd.NextDouble() < 0.6)
        {
            Satir en = aday[0];
            for (int i = 1; i < aday.Count; i++) if (aday[i].kullanim < en.kullanim) en = aday[i];
            return en;
        }
        return aday[rnd.Next(aday.Count)];
    }

    Satir Kullan(Satir r)
    {
        r.kullanim = ++kullanimSayaci;
        if (r.c == null) return r;
        if (!sonKullanilan.TryGetValue(r.kova, out var son)) { son = new Satir[2]; sonKullanilan[r.kova] = son; }
        if (son[0] != r) { son[1] = son[0]; son[0] = r; }
        return r;
    }

    // klip yokken sanal satır: ritim, göğüs ve olaylar yine akar (ses çıkmaz)
    static Satir Sanal(string kova, float slot, int mod)
    {
        Vector2 a = Aralik.TryGetValue(kova, out var ar) ? ar : new Vector2(0.3f, 0.6f);
        float c = slot > 0f ? Mathf.Clamp(slot, a.x, a.y) : mod > 0 ? a.y : mod < 0 ? a.x : 0.5f * (a.x + a.y);
        var r = new Satir { ad = "", kova = kova, on = 0.03f };
        r.son10 = r.on + c;
        r.uzunluk = r.son10 + 0.12f;
        r.tepe = r.on + 0.45f * c;
        if (kova == "rahatlama") r.ver = r.on + 0.40f * c;
        if (kova == "yakala") r.ikinci = r.on + 0.35f * c;
        return r;
    }

    // ================================================================ çalma
    // nefes sesi: en erken biten nefes kaynağı (hâlâ çalıyorsa çakışma sayılır)
    int NefesKaynagi()
    {
        int en = 0;
        for (int i = 1; i < EFOR; i++) if (bitis[i] < bitis[en]) en = i;
        if (bitis[en] > saat) CakismaSayisi++;
        return en;
    }

    // klibi çalar; kaynak indisini döner (çekirdek sonu cekSonu[i])
    int Cal(Satir r, float ses, float perde, int kaynak, Tur tur, int oncelik, bool adimda)
    {
        int i = kaynak >= 0 ? kaynak : NefesKaynagi();
        float L = r.c != null && r.c.length > 0.01f ? r.c.length : Mathf.Max(r.uzunluk, r.son10);
        bool bilesik = r.kova == "rahatlama";
        bool disa = DisaKova.Contains(r.kova);
        float v = Mathf.Min(ses, 0.40f);
        var kayit = new Kayit
        {
            tur = tur, klip = r.c != null ? r.c.name : "", kova = r.kova, ses = v, perde = perde, sure = L / perde,
            cekirdek = r.Cekirdek / perde, saat = saat, oyunZamani = Time.time, durum = durum, seviye = SeviyeAdi(r.kova),
            oran = kenetli ? N : 0, adimSayisi = hh != null ? hh.AdimSayisi : 0, kare = Time.frameCount, oncelik = oncelik,
            adimda = adimda, verme = disa,
        };
        NefesOlayi?.Invoke(kayit);
        var s = k[i];
        if (s != null)
        {
            s.Stop();
            s.clip = r.c;
            s.pitch = perde;
        }
        taban[i] = v;
        fade[i] = 1f;
        fadeHiz[i] = 0f;
        if (s != null)
        {
            s.volume = v * (i == EFOR ? kazancEfor : kazanc) * NefesSesCarpani;
            if (r.c != null) s.Play();
        }
        bitis[i] = saat + L / perde;
        cekSonu[i] = saat + r.son10 / perde;
        sesIce[i] = IceKova.Contains(r.kova);
        sesDisa[i] = disa;
        verAni[i] = bilesik && r.ver > 0f ? saat + r.ver / perde : -1f;
        verSure[i] = bilesik && r.ver > 0f ? Mathf.Max(0.05f, (r.son10 - r.ver) / perde) : 0f;
        if (i == EFOR) { gerginlik = 1f; gerginlikHedef = 1f; }

        // göğüs bu klibi izler
        gBas = saat;
        gOn = r.on;
        gCek = Mathf.Max(0.01f, r.Cekirdek);
        gVer = r.ver;
        gP = perde;
        gTip = bilesik ? 2 : disa ? 1 : 0;
        gG0 = gogusIc;
        // her duyulan veriş buhar sayılır (bileşikte "ver" işaretinde)
        if (disa) VermeSay(r.Cekirdek / perde);
        return i;
    }

    static int SeviyeAdi(string kova)
    {
        if (kova.Length > 2 && kova[0] == 'l' && kova[2] == '_') return kova[1] - '0';
        return kova == "yakala" || kova == "tukenis" ? 3 : 0;
    }

    void VermeSay(float sure)
    {
        VermeSayisi++;
        SonVermeDerinlik = genlikIc;
        SonVermeSure = sure;
    }

    void VerIsaretleri()
    {
        for (int i = 0; i < k.Length; i++)
        {
            if (verAni[i] < 0f || saat < verAni[i]) continue;
            verAni[i] = -1f;
            VermeSay(verSure[i]);
        }
    }

    // sesi kıs ve durdur (çekirdeğindeyse kesme sayılır)
    void Sustur(int i, float sure)
    {
        if (saat >= bitis[i]) return;
        if (saat < cekSonu[i]) KesmeSayisi++;
        float h = 1f / Mathf.Max(0.005f, sure);
        if (h > fadeHiz[i]) fadeHiz[i] = h;
        bitis[i] = Mathf.Min(bitis[i], saat + sure);
        cekSonu[i] = Mathf.Min(cekSonu[i], saat);
        verAni[i] = -1f;
    }

    void KesNefesler(float sure)
    {
        for (int i = 0; i < EFOR; i++) if (fadeHiz[i] <= 0f && saat < cekSonu[i]) Sustur(i, sure);
    }

    void KesEfor(float sure)
    {
        if (fadeHiz[EFOR] <= 0f && saat < bitis[EFOR]) Sustur(EFOR, sure);
    }

    void SesBitti(int i)
    {
        fadeHiz[i] = 0f;
        bitis[i] = Mathf.Min(bitis[i], saat);
        cekSonu[i] = Mathf.Min(cekSonu[i], saat);
        verAni[i] = -1f;
    }

    // çekirdeğinde iç çekiş çalan nefes kaynağı (yoksa -1)
    int AlinanNefes()
    {
        for (int i = 0; i < EFOR; i++) if (sesIce[i] && fadeHiz[i] <= 0f && saat < cekSonu[i]) return i;
        return -1;
    }

    // ================================================================ göğüs, derinlik, kısma, ses
    void GogusYaz(float dt)
    {
        if (vurus != null && vurus.tutuyor) return;
        if (gTip < 0) { gogusIc = Mathf.MoveTowards(gogusIc, 0f, 0.2f * dt); return; }
        float t = saat - gBas;
        float onP = gOn / gP, cekP = gCek / gP;
        if (vurus == null && faz == Faz.Bekle && t >= onP + cekP) { gogusIc = Mathf.MoveTowards(gogusIc, 0f, 0.2f * dt); return; }
        if (gTip == 0)
        {
            float u = Mathf.Clamp01((t - onP) / cekP);
            gogusIc = gG0 + (1f - gG0) * u * u * (3f - 2f * u);
        }
        else if (gTip == 1)
        {
            float u = Mathf.Clamp01((t - onP) / cekP);
            gogusIc = gG0 * Mathf.Pow(1f - u, 1.6f);
        }
        else
        {
            // bileşik: [on, ver-0.10] iç çekiş, ver'e kadar dolu, [ver, son10] veriş
            float verP = (gVer > 0f ? gVer : gOn + 0.4f * gCek) / gP;
            float icSon = Mathf.Max(onP + 0.01f, verP - 0.10f / gP);
            float sonP = onP + cekP;
            if (t < verP)
            {
                float u = Mathf.Clamp01((t - onP) / (icSon - onP));
                gogusIc = gG0 + (1f - gG0) * u * u * (3f - 2f * u);
            }
            else
            {
                float u = Mathf.Clamp01((t - verP) / Mathf.Max(0.01f, sonP - verP));
                gogusIc = Mathf.Pow(1f - u, 1.6f);
            }
        }
    }

    void GenlikYaz(in NefesModeli.Girdi g, float dt)
    {
        float d;
        if (g.Y) d = 1f;
        else d = Mathf.Clamp01((model.I - 0.06f) / 0.86f + (toparlanma ? 0.30f * (1f - Mathf.Clamp01((g.D - 0.35f) / 0.45f)) : 0f));
        genlikIc = Mathf.MoveTowards(genlikIc, d, 1.2f * dt);
    }

    void Kisiklar(float dt)
    {
        if (saat >= adimKisTut) adimKis = Mathf.MoveTowards(adimKis, 1f, dt * (1f - adimKisTaban) / 0.12f);
        if (saat >= atesKisTut) atesKis = Mathf.MoveTowards(atesKis, 1f, dt * 0.50f / 0.13f);
        if (saat >= darbeKisTut) darbeKis = Mathf.MoveTowards(darbeKis, 1f, dt * 0.37f / 0.12f);
        incKis = Mathf.MoveTowards(incKis, SilahInceleme.Suruyor ? 0.5f : 1f, dt * 0.5f / 0.15f);
        gerginlik = Mathf.MoveTowards(gerginlik, gerginlikHedef, dt * 0.45f / 0.08f);
        // sersemlikte dinleyici boğulur (1100 Hz): nefes biraz yükselir
        float sersem = 1f + 0.4f * SersemEtkisi.Siddet;
        // 15.12 dürbün açıkken (tutuş bittikten sonra) nefes sakin ve 3 dB kısık
        durbunKis = Mathf.MoveTowards(durbunKis, durbunAcik && vurus == null ? 0.71f : 1f, dt / 0.4f);
        kazanc = adimKis * atesKis * darbeKis * incKis * sersem * durbunKis;
        kazancEfor = adimKis * atesKis * incKis * sersem * gerginlik;
    }

    // balta incelemesinde göğüs / kol nefes oynaması söner (atış-yakalama karesi temiz kalsın)
    void GorselYaz(float dt)
    {
        bool baltaInc = SilahInceleme.Suruyor && SilahTemel.Eldeki is Balta;
        gorsel = Mathf.MoveTowards(gorsel, baltaInc ? 0f : 1f, dt / 0.15f);
    }

    void SesYaz(float dt, in NefesModeli.Girdi g)
    {
        // zombi dibinde çene kenetli: burundan, 3 dB kısık
        // 15.12 kullanıcı: nefesin yoğunluğu düşsün: bütün nefes ve efor 3 dB kısık (GENEL_SES)
        float ortak = NefesSesCarpani * GENEL_SES * (g.yakin && model.I < 0.75f && !g.Y && durum != Durum.Korku ? 0.71f : 1f);
        bool inc = SilahInceleme.Suruyor;
        // 15.12 ton: burundan (A 0) boğuk 6.5 kHz, ağızdan (A 1) açık 14 kHz; ağır solukta (I 0.5 üstü) biraz daha parlak. Yumuşak geçiş
        float hedefKesim = Mathf.Lerp(6500f, 14000f, model.A) * (1f + 0.25f * Mathf.Clamp01((model.I - 0.5f) / 0.4f));
        tonKesim = Mathf.Lerp(tonKesim, hedefKesim, 1f - Mathf.Exp(-dt / 0.25f));
        for (int i = 0; i < EFOR; i++) if (ton[i] != null) ton[i].cutoffFrequency = tonKesim;
        TonKesim = tonKesim;
        for (int i = 0; i < k.Length; i++)
        {
            if (fadeHiz[i] > 0f)
            {
                fade[i] = Mathf.MoveTowards(fade[i], 0f, fadeHiz[i] * dt);
                if (fade[i] <= 0f)
                {
                    if (k[i] != null) k[i].Stop();
                    SesBitti(i);
                }
            }
            if (k[i] == null) continue;
            float v = taban[i] * fade[i] * (i == EFOR ? kazancEfor : kazanc) * ortak;
            if (inc) v = Mathf.Min(v, 0.12f);
            k[i].volume = v;
        }
    }

    void Yayinla()
    {
        Siddet = model.I;
        Borc = model.B;
        Hafiza = model.M;
        Efor = model.E;
        Agiz = model.A;
        Gogus = gogusIc;
        Genlik = genlikIc * (SilahInceleme.Suruyor ? 0.5f : 1f);
        Kazanc = kazanc;
        SesSaati = saat;
        Tutuyor = vurus != null && vurus.tutuyor;
        SimdikiDurum = durum;
        GorselCarpan = gorsel;
    }

    // ================================================================ yardımcılar
    float Zar() => (float)rnd.NextDouble();
    float Aralikta(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
    float PerdeCiz() => Aralikta(0.97f, 1.03f);
}
