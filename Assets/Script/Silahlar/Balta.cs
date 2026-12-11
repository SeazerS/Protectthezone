using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// kara balta: sol tık hızlı savurma (sağdan / soldan sırayla), sağ tık iki elle üstten ağır darbe; mermi yok
public class Balta : SilahTemel
{
    public class Darbe
    {
        public string ad;
        public BaltaKollari.Anahtar[] iz;
        public bool agir;
        // zamanlar (sn): savurma sesi, isabet penceresi, sıradaki darbenin en erken başlangıcı, tıklamanın sıraya girdiği an
        public float sure, savurmaAni, vurusBas, vurusSon, zincirAni, girdiAni;
        // isabet yayı kameranın bakışına göre (sapma, eğim derece): görünen savuruşla aynı yönde süpürür
        public Vector2 yayBas, yaySon;
        public float menzil, yaricap, hasar, kafaCarpani;
        public int azamiHedef;
        public float donma;
        public VurusHissi his;
        // savururken bakış (derece): yatay, dikey, yatma
        public Vector3 kamera;
        public float vurusSarsma, vurusFov;
        public Vector2 vurusBakis;
    }

    static readonly VurusHissi HafifHis = new VurusHissi
    {
        savrulma = 9f, kafaSavrulma = 14f, itme = 0.1f, olumItmesi = 0.45f, olumSavrulma = 16f,
        sendeleme = 0.3f, sendelemeHizi = 0.5f, donma = 0.05f, isaretAgirligi = 0.6f
    };

    static readonly VurusHissi AgirHis = new VurusHissi
    {
        savrulma = 16f, kafaSavrulma = 22f, itme = 0.35f, olumItmesi = 0.85f, olumSavrulma = 24f,
        sendeleme = 0.75f, sendelemeHizi = 0.3f, donma = 0.09f, isaretAgirligi = 1f
    };

    public static readonly Darbe Sagdan = new Darbe
    {
        ad = "sagdan", iz = BaltaKollari.Sagdan, sure = 0.60f, savurmaAni = 0.07f, vurusBas = 0.085f, vurusSon = 0.185f,
        zincirAni = 0.31f, girdiAni = 0.12f, yayBas = new Vector2(40f, 15f), yaySon = new Vector2(-60f, -18f),
        menzil = 2.3f, yaricap = 0.2f, hasar = 34f, kafaCarpani = 1.6f, azamiHedef = 3, donma = 0.05f, his = HafifHis,
        kamera = new Vector3(-0.8f, -0.25f, 1.6f), vurusSarsma = 0.12f, vurusFov = -0.6f, vurusBakis = new Vector2(-0.25f, -0.35f),
    };

    public static readonly Darbe Soldan = new Darbe
    {
        ad = "soldan", iz = BaltaKollari.Soldan, sure = 0.58f, savurmaAni = 0.06f, vurusBas = 0.08f, vurusSon = 0.18f,
        zincirAni = 0.30f, girdiAni = 0.11f, yayBas = new Vector2(-35f, 12f), yaySon = new Vector2(55f, -12f),
        menzil = 2.3f, yaricap = 0.2f, hasar = 34f, kafaCarpani = 1.6f, azamiHedef = 3, donma = 0.05f, his = HafifHis,
        kamera = new Vector3(0.8f, -0.2f, -1.6f), vurusSarsma = 0.12f, vurusFov = -0.6f, vurusBakis = new Vector2(-0.25f, 0.35f),
    };

    public static readonly Darbe Ustten = new Darbe
    {
        ad = "ustten", iz = BaltaKollari.Ustten, agir = true, sure = 1.0f, savurmaAni = 0.35f, vurusBas = 0.385f, vurusSon = 0.47f,
        zincirAni = 0.74f, girdiAni = 0.45f, yayBas = new Vector2(16f, 36f), yaySon = new Vector2(-12f, -16f),
        // 18.11: kullanıcı "sağ tıkın gücünü bir tık azalt" -> 110 -> 95 (kafaya 190)
        menzil = 2.6f, yaricap = 0.24f, hasar = 95f, kafaCarpani = 2f, azamiHedef = 2, donma = 0.09f, his = AgirHis,
        kamera = new Vector3(0f, -1.3f, 0.6f), vurusSarsma = 0.32f, vurusFov = -1.4f, vurusBakis = new Vector2(-0.7f, 0f),
    };

    // duvara çarpınca: isabet yok, sadece geri sekip toparlanma
    static readonly Darbe Sekme = new Darbe { ad = "sekme", iz = BaltaKollari.Sekme, sure = 0.42f, zincirAni = 0.3f, girdiAni = 0.12f, vurusBas = 9f, vurusSon = 9f };

    [Header("Balta")]
    [Tooltip("Butun darbelerin hasar carpani (denge: DengeKurulum yazar; zorluk carpani ayrica Zorluk.balta).")]
    public float hasarCarpani = 1f;
    [Tooltip("Bombayla oldurulen iri zombilere (dev, boss) hasar carpani (denge: DengeKurulum yazar).")]
    public float irilereCarpani = 0.6f;

    [Header("Dayaniklilik (can)")]
    [Tooltip("Baltanin cani: her isabette azalir, 0'da kirilir; bu kosuda onarilmaz (denge: DengeKurulum yazar).")]
    public float azamiCan = 100f;
    [Tooltip("Asinma: hafif / agir isabet, ayni savurustaki her ek zombi, duvar / sert yuzey, esya. 19.11: balta hic kirilmiyordu -> sol tik 3.5, sag tik 6 (DengeKurulum yazar). Zorluk carpani Zorluk.baltaAsinma (ZOR 0.75, KABUS 0.65).")]
    public float hafifAsinma = 3.5f, agirAsinma = 6f, ekHedefAsinma = 1.5f, duvarAsinma = 4f, esyaAsinma = 1f;
    [Tooltip("Mermi kutusu alininca onarim (azami canin orani); 14.11: azicik, %5 (denge: DengeKurulum yazar).")]
    public float kutuOnarimi = 0.05f;
    [Tooltip("Yipranmis balta her isabette bu sansla aniden kirilir: sans x (1 - can orani)^2, agir darbe x1.25, zorluk carpani (Zorluk.baltaKirilma).")]
    public float kirilmaSansi = 0.06f;
    [Tooltip("Sesler (SesKutuphanesi'nden de gelir).")]
    [Range(0f, 1f)] public float sesSeviyesi = 0.9f;

    BaltaKollari kollar;
    Darbe darbe;
    float t, oncekiT;
    bool soldanSirada, sesCalindi;
    float donmaBitis;
    enum Istek { Yok, Hafif, Agir }
    Istek istek;
    float istekZamani;
    readonly List<Dusman> vurulanlar = new List<Dusman>();
    readonly List<Rigidbody> itilenler = new List<Rigidbody>();
    bool duvarVurdu;
    readonly RaycastHit[] tampon = new RaycastHit[24];
    static int maske = -1;

    // can: ilk kullanımda doluyor; koşu sürerken (TEKRAR OYNA, kaldığın dalgadan) sahne yeniden yüklense de kaldığı yerden
    // (14.11: her seviyede / denemede yenilenmesin). yeni oyun ve zaferde sıfırlanır (GameManager)
    float can = -1f;
    static float tasinanCan = -1f;
    // 25.11: kaybedip TEKRAR OYNA deyince yıpranmış / kırık balta %50-60'a bilenir (daha iyiyse dokunulmaz); dalga kartında bir kez söylenir
    static float kayipTabani = -1f;
    static int bilendiYuzde = -1;
    bool birakildi;
    float uyariSonra;
    public float Can
    {
        get
        {
            if (can < 0f)
            {
                can = GameManager.KosuSuruyor && tasinanCan >= 0f ? tasinanCan : azamiCan;
                if (kayipTabani > 0f && can < azamiCan * kayipTabani)
                {
                    can = azamiCan * kayipTabani;
                    bilendiYuzde = Mathf.RoundToInt(kayipTabani * 100f);
                }
                kayipTabani = -1f;
            }
            return can;
        }
    }

    public static void CaniSifirla() { tasinanCan = -1f; kayipTabani = -1f; bilendiYuzde = -1; }
    public static void KayiptanDonus() { kayipTabani = Random.Range(0.5f, 0.6f); }

    // bu denemede kayıp yüzünden bilendiyse yeni yüzde (bir kez), yoksa -1
    public int KayiptanBilendi()
    {
        if (Can < 0f) return -1;
        int y = bilendiYuzde;
        bilendiYuzde = -1;
        return y;
    }

    void OnDestroy()
    {
        if (can >= 0f) tasinanCan = can;
    }
    public float CanOrani => azamiCan > 0f ? Mathf.Clamp01(Can / azamiCan) : 0f;
    // mermi paneli ve silah şeridi aynı sayıyı göstersin (biri yuvarlıyor, öbürü tavana çıkarıyordu); kırık değilken %0 olmaz
    public int CanYuzdesi => Mathf.Clamp(Mathf.RoundToInt(CanOrani * 100f), 1, 100);
    public bool Kirik => Can <= 0f;
    public static event System.Action<Balta> Kirildi;

    // ağır darbe parçalanma kuralında (Parcalanma) bakılıyor
    public bool AgirMi { get; private set; }
    public bool Savuruyor => darbe != null;
    public string DarbeAdi => darbe != null ? darbe.ad : "";
    public float DarbeZamani => t;

    public override VurusHissi Vurus => AgirMi ? AgirHis : HafifHis;

    // oyun içinde Resources'tan kuruluyor: ses kaynakları, yazılar, kamera başka silahtan
    public void Bagla(SilahTemel ornek)
    {
        if (ornek == null) return;
        benimCam = ornek.benimCam;
        audioManager = ornek.audioManager;
        ToplamMermi = ornek.ToplamMermi;
        KalanMermi = ornek.KalanMermi;
        MermiAlmaSesi = ornek.MermiAlmaSesi;
        bosSesi = ornek.bosSesi;
        sarjorSesi = ornek.sarjorSesi;
        silahSesi = ornek.silahSesi;
        KanEfekct = ornek.KanEfekct;
        Mermiİzi = ornek.Mermiİzi;
    }

    protected override void Start()
    {
        kollar = GetComponent<BaltaKollari>();
        SilahAdı = "Balta";
        menzil = 3;
        sarjorMermi = 0;
        otomatikSarjor = false;
        base.Start();
        // yankı kaydı silahın sesini çalıyor: baltada savurma
        var k = SesKutuphanesi.Al();
        if (k != null && k.baltaSavur != null && k.baltaSavur.Length > 0)
        {
            var kaynak = gameObject.AddComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
            kaynak.clip = k.baltaSavur[0];
            kaynak.outputAudioMixerGroup = k.efektGrubu;
            silahSesi = kaynak;
        }
        if (maske == -1) maske = Physics.DefaultRaycastLayers & ~(1 << 8) & ~(1 << 2);
    }

    public override void AtesEt() { }

    protected override void YaziGuncelle()
    {
        if (ToplamMermi != null) ToplamMermi.text = "";
        if (KalanMermi != null) KalanMermi.text = "";
    }

    public override void SilahaGec()
    {
        base.SilahaGec();
        Sifirla();
        birakildi = false;
        CanPaneli(true);
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(k.baltaCek, 0.7f * sesSeviyesi);
    }

    public override void SilahiBirak()
    {
        bool eldeydi = silahAktif;
        Sifirla();
        base.SilahiBirak();
        if (eldeydi) CanPaneli(false);
    }

    // ---------------- dayanıklılık ----------------
    void Asin(float miktar, bool agir = false)
    {
        if (miktar <= 0f || Kirik) return;
        // 23.11 akşam: zor seviyelerde her isabet daha az can götürür (Zorluk.baltaAsinma: ZOR 0.75, KÂBUS 0.65); mermi kıtken balta çaresi
        miktar *= Zorluk.Simdiki.baltaAsinma;
        can = Mathf.Max(0f, Can - miktar);
        // yıprandıkça kırılma şansı artar: sıfıra inmeden de kırılabilir
        if (can > 0f && kirilmaSansi > 0f)
        {
            float yipranma = 1f - CanOrani;
            // sağ tık artık canı daha az yiyor, kırılma payı da daha az (16.11)
            if (Random.value < kirilmaSansi * yipranma * yipranma * (agir ? 1.25f : 1f) * Zorluk.Simdiki.baltaKirilma) can = 0f;
        }
        CanYaz();
        if (can > 0f) return;
        // kırıldı: çatırtı, sarsıntı, uyarı; savuruş bitince eldeki silaha dönülür
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            SesCalar.Cal2B(k.baltaKemik, 0.9f * sesSeviyesi);
            SesCalar.Cal2B(SesKutuphanesi.Rastgele(k.baltaDuvar), 0.8f * sesSeviyesi);
        }
        if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.Titret(1.4f, 1.2f);
        GeriBildirimHUD.Bildir(Dil.T("BALTA"), Dil.T("KIRILDI  ·  mermi kutuları azar azar onarır"), 3.5f);
        Kirildi?.Invoke(this);
    }

    // mermi kutusu alınınca
    public void KutuIleOnar() => Onar(kutuOnarimi);

    public void Onar(float oran)
    {
        if (oran <= 0f || Can >= azamiCan) return;
        bool kirikti = Kirik;
        can = Mathf.Min(azamiCan, Can + azamiCan * oran);
        CanYaz();
        GeriBildirimHUD.Bildir(Dil.T("BALTA"), Dil.T(kirikti ? "ONARILDI" : "BİLENDİ") + "  ·  " + Dil.F("%{0}", Mathf.RoundToInt(CanOrani * 100f)), 2.5f);
    }

    // kırıkken seçmeye / savurmaya çalışınca
    public void KirikUyari()
    {
        if (Time.unscaledTime < uyariSonra) return;
        uyariSonra = Time.unscaledTime + 0.6f;
        if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
        GeriBildirimHUD.Bildir(Dil.T("BALTA"), Dil.T("KIRIK  ·  mermi kutuları azar azar onarır"), 2.5f);
    }

    // sağ alttaki mermi kutusunda (Kalan_Mermi / Slash / Toplam_Mermi) balta elindeyken sayılar yerine can çubuğu
    RectTransform canKok;
    Image canDolgu;
    TextMeshProUGUI canYazi;
    readonly List<GameObject> gizlenen = new List<GameObject>();
    static readonly Color CanAmber = new Color32(0xFF, 0xAF, 0x1F, 0xFF), CanKirmizi = new Color32(0xFF, 0x40, 0x33, 0xFF), CanSoluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    void CanPaneli(bool balta)
    {
        Transform panel = KalanMermi != null ? KalanMermi.transform.parent : null;
        if (panel == null || panel.GetComponent<Canvas>() != null) return;
        if (balta)
        {
            if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
            if (canKok == null) CanPaneliKur((RectTransform)panel);
            gizlenen.Clear();
            foreach (Transform c in panel)
            {
                if (c == canKok || c.name == "Cerceve" || !c.gameObject.activeSelf) continue;
                c.gameObject.SetActive(false);
                gizlenen.Add(c.gameObject);
            }
            canKok.gameObject.SetActive(true);
            CanYaz();
        }
        else
        {
            if (canKok != null) canKok.gameObject.SetActive(false);
            foreach (var g in gizlenen) if (g != null) g.SetActive(true);
            gizlenen.Clear();
        }
    }

    void CanPaneliKur(RectTransform panel)
    {
        canKok = new GameObject("BaltaCani", typeof(RectTransform)).GetComponent<RectTransform>();
        canKok.SetParent(panel, false);
        canKok.anchorMin = Vector2.zero; canKok.anchorMax = Vector2.one;
        // soldaki turuncu vurgu çizgisinin sağından başlasın (mermi sayıları gibi)
        canKok.offsetMin = new Vector2(44f, 12f); canKok.offsetMax = new Vector2(-18f, -10f);
        TMP_FontAsset font = KalanMermi.font;
        var etiket = Yazi(canKok, "Etiket", Dil.T("BALTA"), font, 15f, CanSoluk, TextAlignmentOptions.TopLeft);
        etiket.characterSpacing = 6f;
        canYazi = Yazi(canKok, "Yuzde", Dil.F("%{0}", 100), font, Mathf.Max(24f, KalanMermi.fontSize * 0.8f), Color.white, TextAlignmentOptions.TopRight);
        var zemin = new GameObject("Cubuk", typeof(RectTransform)).AddComponent<Image>();
        zemin.rectTransform.SetParent(canKok, false);
        zemin.rectTransform.anchorMin = new Vector2(0f, 0f); zemin.rectTransform.anchorMax = new Vector2(1f, 0f);
        zemin.rectTransform.pivot = new Vector2(0.5f, 0f);
        zemin.rectTransform.sizeDelta = new Vector2(0f, 6f);
        zemin.color = new Color(1f, 1f, 1f, 0.12f);
        zemin.raycastTarget = false;
        canDolgu = new GameObject("Dolgu", typeof(RectTransform)).AddComponent<Image>();
        canDolgu.rectTransform.SetParent(zemin.rectTransform, false);
        canDolgu.rectTransform.anchorMin = Vector2.zero; canDolgu.rectTransform.anchorMax = Vector2.one;
        canDolgu.rectTransform.offsetMin = canDolgu.rectTransform.offsetMax = Vector2.zero;
        canDolgu.rectTransform.pivot = new Vector2(0f, 0.5f);
        canDolgu.raycastTarget = false;
        foreach (var tr in canKok.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = panel.gameObject.layer;
    }

    static TextMeshProUGUI Yazi(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk, TextAlignmentOptions hiza)
    {
        var t = new GameObject(ad, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(ust, false);
        t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(0f, 8f); t.rectTransform.offsetMax = Vector2.zero;
        if (font != null) t.font = font;
        t.text = metin; t.fontSize = boyut; t.color = renk; t.alignment = hiza;
        t.enableWordWrapping = false; t.raycastTarget = false;
        return t;
    }

    void CanYaz()
    {
        if (canKok == null || !canKok.gameObject.activeInHierarchy) return;
        float o = CanOrani;
        Color renk = Kirik ? CanKirmizi : o < 0.25f ? CanKirmizi : o < 0.5f ? Color.Lerp(CanKirmizi, CanAmber, (o - 0.25f) / 0.25f) : CanAmber;
        // kırık değilken %0 görünmesin (0.3f * 100 tavana yuvarlanınca 31 çıkıyordu)
        canYazi.text = Kirik ? Dil.T("KIRIK") : Dil.F("%{0}", CanYuzdesi);
        canYazi.color = Kirik ? CanKirmizi : Color.white;
        canDolgu.rectTransform.anchorMax = new Vector2(Mathf.Max(0.001f, o), 1f);
        canDolgu.color = renk;
    }

    void Sifirla()
    {
        darbe = null;
        istek = Istek.Yok;
        donmaBitis = 0f;
        AgirMi = false;
        if (kollar != null) kollar.Uygula(BaltaKollari.PozAl(BaltaKollari.Bosta));
    }

    protected override void Update()
    {
        if (!silahAktif) return;
        // base.Update çağrılmadığı için Eldeki önceki silahta kalıyordu (nişangâh, jeneratör efekti baltayı görmüyordu)
        Eldeki = this;
        bool durdu = GameManager.isGamePaused;
        // zafer / kayıp sahnesi de kilitler (ZaferSahnesi.Aktif buradan düşmüştü, aşağıdaki kontrol hiç çalışmıyordu)
        bool elMesgul = ElMesgul;
        OrtakGirdi(durdu);
        if (durdu) { istek = Istek.Yok; return; }

        if (elMesgul)
        {
            // bomba / silah değiştirme / onarım başladı: savuruş yarıda kalsın
            if (darbe != null && (BombaAtici.Mesgul || JeneratorOnarim.Mesgul || ZaferSahnesi.Aktif)) darbe = null;
            istek = Istek.Yok;
            return;
        }

        // kırık: süren savuruş biter, sonra baltadan önceki silaha dönülür; tekrar savurmaya çalışırsa uyarı
        if (Kirik && darbe == null)
        {
            istek = Istek.Yok;
            if (!birakildi)
            {
                birakildi = true;
                if (GameManager.Instance != null) GameManager.Instance.KirikBaltayiBirak();
            }
            else if (Input.GetKeyDown(KeyCode.Mouse0) || Input.GetKeyDown(KeyCode.Mouse1)) KirikUyari();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Mouse1)) { istek = Istek.Agir; istekZamani = Time.time; }
        else if (Input.GetKeyDown(KeyCode.Mouse0)) { istek = Istek.Hafif; istekZamani = Time.time; }
        // basılı tutunca sürsün
        if (istek == Istek.Yok)
        {
            if (Input.GetKey(KeyCode.Mouse1)) istek = Istek.Agir;
            else if (Input.GetKey(KeyCode.Mouse0)) istek = Istek.Hafif;
            if (istek != Istek.Yok) istekZamani = Time.time;
        }
        // çok eski tıklama beklemesin
        if (istek != Istek.Yok && Time.time - istekZamani > 0.45f) istek = Istek.Yok;

        if (darbe == null)
        {
            if (istek != Istek.Yok) Baslat();
            return;
        }

        float dt = Time.time < donmaBitis ? 0f : Time.deltaTime;
        oncekiT = t;
        t += dt;

        if (!sesCalindi && t >= darbe.savurmaAni) SavurmaBasladi();
        if (t >= darbe.vurusBas && oncekiT <= darbe.vurusSon && !duvarVurdu) Supur(oncekiT, t);
        if (darbe == null) return;

        // sıradaki tıklama: girdi anından sonra yapıldıysa zincirde başlasın
        if (istek != Istek.Yok && t >= darbe.zincirAni && istekZamani >= Time.time - t + darbe.girdiAni - 0.02f) { Baslat(); return; }
        if (t >= darbe.sure) darbe = null;
    }

    void Baslat()
    {
        Darbe yeni;
        if (istek == Istek.Agir) yeni = Ustten;
        else
        {
            // sol tık sırayla: sağdan, soldan; uzun ara verince yine sağdan
            bool zincir = darbe != null && !darbe.agir;
            yeni = zincir && soldanSirada ? Soldan : Sagdan;
            soldanSirada = yeni == Sagdan;
        }
        if (istek == Istek.Agir) soldanSirada = false;
        istek = Istek.Yok;
        darbe = yeni;
        AgirMi = yeni.agir;
        t = oncekiT = 0f;
        sesCalindi = false;
        duvarVurdu = false;
        donmaBitis = 0f;
        vurulanlar.Clear();
        itilenler.Clear();
        if (kollar != null) kollar.Karistir(yeni.agir ? 0.1f : 0.07f);

        // ağır darbede kaldırırken bakış hafif yukarı
        if (yeni.agir && KameraTepmesi.Instance != null)
            KameraTepmesi.Instance.Tep(0.7f, 0f, 1f, 0.6f, 0.3f, 0.16f, 0.35f, 0.25f);
    }

    void SavurmaBasladi()
    {
        sesCalindi = true;
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            AudioClip klip = darbe.agir && k.baltaAgirSavur != null ? k.baltaAgirSavur : SesKutuphanesi.Rastgele(k.baltaSavur);
            AudioSource s = SesCalar.Cal2B(klip, (darbe.agir ? 0.95f : 0.8f) * sesSeviyesi);
            if (s != null) s.pitch = Random.Range(0.95f, 1.07f);
        }
        var kam = KameraTepmesi.Instance;
        if (kam != null && darbe.kamera != Vector3.zero)
            kam.Tep(darbe.kamera.y, darbe.kamera.x, 1f, Mathf.Abs(darbe.kamera.y) * 0.5f, Mathf.Abs(darbe.kamera.z), 0.07f, 0.28f, 0.08f, Mathf.Sign(darbe.kamera.z));
        // yankı kaydı: savuruş bir "atış" sayılıyor, isabetler buna eklenir
        AtesBildir();
    }

    // isabet penceresinde yay boyunca kameradan küre süpürmesi; kare atlansa da 3 derecede bir ışın
    void Supur(float t0, float t1)
    {
        Darbe d = darbe;
        float s0 = Mathf.Clamp01(Mathf.InverseLerp(d.vurusBas, d.vurusSon, t0));
        float s1 = Mathf.Clamp01(Mathf.InverseLerp(d.vurusBas, d.vurusSon, t1));
        if (s1 <= s0 && !(t0 < d.vurusBas && t1 >= d.vurusBas)) return;
        float aci = Vector2.Distance(d.yayBas, d.yaySon);
        int adim = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) * aci / 3f));
        for (int i = 0; i <= adim; i++)
        {
            if (darbe != d || duvarVurdu) return;
            float s = Mathf.Lerp(s0, s1, i / (float)adim);
            Isin(d, s);
        }
    }

    void Isin(Darbe d, float s)
    {
        Vector2 a = Vector2.Lerp(d.yayBas, d.yaySon, s);
        Transform kam = benimCam.transform;
        Vector3 kaynak = kam.position;
        Vector3 yon = kam.rotation * (Quaternion.Euler(-a.y, a.x, 0f) * Vector3.forward);
        int n = Physics.SphereCastNonAlloc(kaynak, d.yaricap, yon, tampon, d.menzil, maske, QueryTriggerInteraction.Ignore);
        // yakından uzağa
        for (int i = 1; i < n; i++)
        {
            RaycastHit h = tampon[i];
            int j = i - 1;
            while (j >= 0 && tampon[j].distance > h.distance) { tampon[j + 1] = tampon[j]; j--; }
            tampon[j + 1] = h;
        }
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = tampon[i];
            if (h.collider == null) continue;
            Dusman dusman = h.collider.GetComponentInParent<Dusman>();
            if (dusman != null)
            {
                if (dusman.OlduMu) { CesetVur(dusman, h, yon, d); continue; }
                if (vurulanlar.Contains(dusman)) return;
                if (vurulanlar.Count >= d.azamiHedef) return;
                ZombiVur(dusman, h, kaynak, yon, d);
                return;
            }
            // başlangıçta küreyle iç içe olan (oyuncunun yanı vb.) sayılmasın
            if (h.distance <= 0f) continue;
            if (h.rigidbody != null && !h.rigidbody.isKinematic)
            {
                EsyaIt(h, yon, d);
                return;
            }
            // sadece savuruşun ortası ve yakın duvar baltayı sektirir
            if (vurulanlar.Count == 0 && Mathf.Abs(a.x) < 30f && h.distance < (d.agir ? 1.35f : 1.15f)) DuvarVur(h, yon, d);
            return;
        }
    }

    void ZombiVur(Dusman dusman, RaycastHit h, Vector3 kaynak, Vector3 yon, Darbe d)
    {
        vurulanlar.Add(dusman);
        int sira = vurulanlar.Count - 1;
        // her isabette can azalır; aynı savuruştaki ek zombiler daha az
        Asin(sira == 0 ? (d.agir ? agirAsinma : hafifAsinma) : ekHedefAsinma, d.agir);
        float pay = d.agir ? (sira == 0 ? 1f : 0.5f) : (sira == 0 ? 1f : sira == 1 ? 0.75f : 0.55f);
        Vector3 nokta = h.distance > 0f ? h.point : h.collider.ClosestPoint(kaynak);
        Vector3 hedefYon = (nokta - kaynak).sqrMagnitude > 1e-4f ? (nokta - kaynak).normalized : yon;
        float mesafe = Vector3.Distance(kaynak, nokta);

        // görünen gövde: hangi kemik, kafa mı
        Vector3 normal = h.normal;
        if (YuzeyBul(dusman, h, kaynak, hedefYon, mesafe, out Vector3 gn, out Vector3 gnor, out Transform kemik))
        {
            nokta = gn;
            normal = gnor;
        }
        bool? karar = kemik != null && dusman.Tepki != null ? dusman.Tepki.KafaMi(kemik, nokta) : null;
        bool kafa = karar ?? nokta.y >= dusman.GovdeSiniri.max.y - kafaBolgesi;

        // kesik yönü: savuruşun ekrandaki gidişi (yanal) + biraz ileri
        Vector3 kesikYonu = KesikYonu(d, yon);
        bool bagisik = dusman.zararGormezMi;
        // zorluk + iri hedef (dev / boss bomba ister, balta kesmez)
        float denge = hasarCarpani * Zorluk.Simdiki.balta * (dusman.bombaHasari > 0f ? irilereCarpani : 1f);
        float hasar = d.hasar * denge * pay * (kafa ? d.kafaCarpani : 1f);
        hasar = dusman.HasarSuz(hasar, kemik, kafa, nokta, true);
        power = hasar;

        if (!KanEfekti.Isabet(dusman, nokta, normal, kemik, kesikYonu, d.agir ? 160f : 90f, false) && KanEfekct != null)
            EfektHavuzu.Oynat(KanEfekct, nokta, Quaternion.LookRotation(normal), 0.7f, kemik != null ? kemik : h.transform);
        KanEfekti.Fiskir(nokta, (kesikYonu + normal * 0.6f + Vector3.up * 0.25f).normalized);
        if (d.agir) KanEfekti.Fiskir(nokta, (-normal + kesikYonu * 0.5f).normalized);

        dusman.EnemyHeal(hasar);
        bool oldu = dusman.OlduMu;
        if (oldu) KanEfekti.Olum(dusman, nokta, kesikYonu);
        IsabetBildir(dusman, nokta, kafa, oldu, bagisik, mesafe, hasar);
        if (!bagisik)
        {
            if (dusman.Tepki != null && kemik != null) dusman.Tepki.UzuvVur(kemik, kesikYonu, d.agir ? 34f : 24f, dusman);
            Parcalanma.Isabet(dusman, this, kemik, nokta, kesikYonu, hasar, kafa, oldu, mesafe);
            Tepki(dusman, kesikYonu, nokta, kafa, oldu, d.his);
        }

        // ilk isabette balta bir an saplanır gibi durur, kamera vurulur
        var k = SesKutuphanesi.Al();
        if (sira == 0)
        {
            donmaBitis = Time.time + d.donma * (oldu ? 1.3f : 1f);
            var kam = KameraTepmesi.Instance;
            if (kam != null)
            {
                kam.Vur(d.vurusFov, -0.012f, d.vurusSarsma * (oldu ? 1.25f : 1f));
                kam.Tep(d.vurusBakis.x, d.vurusBakis.y, 1f, 0.6f * (d.agir ? 2f : 1f), 0.5f, 0.05f, 0.3f, 0.1f);
            }
            if (d.agir && oldu) ZamanDurdurma.Baslat(0.07f, 0.2f);
            if (k != null)
            {
                SesCalar.Cal2B(SesKutuphanesi.Rastgele(k.baltaEt), sesSeviyesi);
                if (d.agir || kafa) SesCalar.Cal2B(k.baltaKemik, (d.agir ? 0.9f : 0.6f) * sesSeviyesi);
            }
        }
        else if (k != null) SesCalar.Cal(SesKutuphanesi.Rastgele(k.baltaEt), nokta, 0.8f * sesSeviyesi, 0.9f, 1.05f, 2f, 30f);
    }

    // ölmüş zombiye gelen ağır darbe yine uzuv koparabilir; savuruşu durdurmaz
    void CesetVur(Dusman dusman, RaycastHit h, Vector3 yon, Darbe d)
    {
        if (!d.agir || vurulanlar.Contains(dusman)) return;
        vurulanlar.Add(dusman);
        Vector3 kaynak = benimCam.transform.position;
        float mesafe = h.distance;
        bool bulundu = YuzeyBul(dusman, h, kaynak, yon, mesafe, out Vector3 nokta, out _, out Transform kemik);
        if (kemik == null) return;
        if (!bulundu) nokta = h.distance > 0f ? h.point : h.collider.ClosestPoint(kaynak);
        bool kafa = dusman.Tepki != null && dusman.Tepki.KafaMi(kemik, nokta) == true;
        power = d.hasar * hasarCarpani;
        Parcalanma.Isabet(dusman, this, kemik, nokta, KesikYonu(d, yon), power, kafa, true, mesafe);
        KanEfekti.Fiskir(nokta, Vector3.up + KesikYonu(d, yon));
    }

    // küre süpürmesi isabet kutusunun kenarına değiyor: kameradan o noktaya giden ışın deriyi ıskalıyordu (kemik yok -> kafa kesilmiyor,
    // uzuv kopmuyor; 18.11). Önce değdiği nokta, sonra kutunun ortası; ikisi de ıskalarsa kutunun bağlı olduğu kemik (yüzey bulunamadı: false)
    bool YuzeyBul(Dusman dusman, RaycastHit h, Vector3 kaynak, Vector3 yon, float mesafe, out Vector3 nokta, out Vector3 normal, out Transform kemik)
    {
        if (DusmanYuzeyi.Bul(dusman.gameObject, kaynak, yon, Mathf.Max(0f, mesafe - 0.7f), mesafe + 1.5f, out nokta, out normal, out kemik)) return true;
        Vector3 orta = h.collider.bounds.center - kaynak;
        float m = orta.magnitude;
        if (m > 1e-3f && DusmanYuzeyi.Bul(dusman.gameObject, kaynak, orta / m, Mathf.Max(0f, m - 0.7f), m + 1.5f, out nokta, out normal, out kemik)) return true;
        kemik = h.collider.name.StartsWith("IsabetKutusu") ? h.collider.transform.parent : null;
        return false;
    }

    Vector3 KesikYonu(Darbe d, Vector3 yon)
    {
        Transform kam = benimCam.transform;
        Vector2 gidis = (d.yaySon - d.yayBas).normalized;
        Vector3 yanal = kam.right * gidis.x + kam.up * gidis.y;
        return (yanal * 0.85f + yon * 0.5f).normalized;
    }

    // zombi baltanın gittiği yöne savrulur, bir an donar, sendeler; ağırda geri itilir
    void Tepki(Dusman dusman, Vector3 yon, Vector3 nokta, bool kafa, bool oldu, VurusHissi v)
    {
        VurusTepkisi tepki = dusman.Tepki;
        if (tepki == null) return;
        float savrulma = v.savrulma + (oldu ? v.olumSavrulma : 0f);
        float metre = oldu ? v.olumItmesi * (kafa ? 1.2f : 1f) : v.itme;
        tepki.Vur(yon, savrulma, metre, kafa ? v.kafaSavrulma : 0f, nokta);
        if (!tepki.Agir)
        {
            if (v.donma > 0f || oldu) tepki.Dondur(v.donma, oldu);
            if (!oldu && v.sendeleme > 0f) dusman.Sendele(v.sendeleme * (kafa ? 1.3f : 1f), v.sendelemeHizi);
        }
    }

    void EsyaIt(RaycastHit h, Vector3 yon, Darbe d)
    {
        // aynı savuruşta aynı eşya bir kez aşındırır (yay boyunca her ışın adımında çarpıyor)
        if (!itilenler.Contains(h.rigidbody)) { itilenler.Add(h.rigidbody); Asin(esyaAsinma); }
        float itme = d.agir ? 9f : 5f;
        h.rigidbody.AddForceAtPosition((KesikYonu(d, yon) + Vector3.up * 0.2f).normalized * itme, h.point, ForceMode.Impulse);
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(SesKutuphanesi.Rastgele(k.baltaDuvar), h.point, 0.5f * sesSeviyesi, 0.9f, 1.1f, 2f, 30f);
    }

    // sert yüzey: kıvılcım + çın, balta geri seker, darbe orada biter
    void DuvarVur(RaycastHit h, Vector3 yon, Darbe d)
    {
        duvarVurdu = true;
        Asin(duvarAsinma);
        SilahEfektleri.IsabetOynat(h, Quaternion.LookRotation(h.normal), Mermiİzi, 0.2f);
        PatlayanVaril varil = h.collider.GetComponentInParent<PatlayanVaril>();
        if (varil != null) varil.Hasar(d.hasar * 0.5f, h.point);
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(SesKutuphanesi.Rastgele(k.baltaDuvar), 0.85f * sesSeviyesi);
        var kam = KameraTepmesi.Instance;
        if (kam != null)
        {
            kam.Vur(0f, 0.02f, d.agir ? 0.3f : 0.18f);
            kam.Titret(d.agir ? 1.6f : 1.0f, 1.2f);
        }
        darbe = Sekme;
        AgirMi = false;
        t = oncekiT = 0f;
        sesCalindi = true;
        if (kollar != null) kollar.Karistir(0.05f);
    }

    protected override void LateUpdate()
    {
        if (kollar == null || !silahAktif) return;
        // inceleme (G, 23.11): savuruş yokken kollar inceleme izini oynar; iptalde kaldığı pozdan Bosta'ya karışır
        if (darbe == null && SilahInceleme.Instance != null && SilahInceleme.Instance.BaltaPozu(out float izZamani, out float geri))
        {
            var p = BaltaKollari.Ornekle(BaltaKollari.Inceleme, izZamani);
            if (geri > 0f) p = BaltaKollari.Poz.Karistir(p, BaltaKollari.PozAl(BaltaKollari.Bosta), geri);
            kollar.Uygula(p, izZamani, 1f - geri);
            return;
        }
        // isabette balta saplanmış gibi titrer
        Vector3 titreme = Time.time < donmaBitis ? Random.insideUnitSphere * 0.0025f : Vector3.zero;
        kollar.Oynat(darbe != null ? darbe.iz : null, t, titreme);
    }

    // inceleme başlarken süren savuruş yok (SilahInceleme ateş / tuş varken başlamıyor); sayaçlar sıfır
    public void IncelemeBasladi() { istek = Istek.Yok; }
}
