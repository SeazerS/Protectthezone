using TMPro;
using UnityEngine;

// dört silahın ortak kodu
public abstract class SilahTemel : MonoBehaviour
{
    public static event System.Action<bool, bool> DusmanaIsabet;
    // hud işareti, sesi, öldürme yazısı ve yankı kaydı için: silah, zombi, kafa mı, öldü mü, dokunulmaz mıydı, uzaklık, verilen hasar
    public static event System.Action<SilahTemel, Dusman, bool, bool, bool, float, float> Vuruldu;
    // her tetik çekişinde (yankı kaydı dinliyor)
    public static event System.Action<SilahTemel> AtesEdildi;
    public static event System.Action<SilahTemel> SarjorBasladi;
    // hasar sayıları: zombi, vurulan nokta, hasar, kafa mı, öldü mü
    public static event System.Action<Dusman, Vector3, float, bool, bool> HasarVerildi;

    // bu atışa özel çarpanlar (pompalının çift namlusu): tepme, zombi tepkisi, sonraki atışa kadar bekleme, namlu alevi
    protected float tepmeCarpani = 1f, tepkiCarpani = 1f, atisAraligiCarpani = 1f, alevGucu = 1f;
    float atisGucu = 1f;
    // son mermi kamerası ertelenen isabetleri işlerken tekrar ertelenmesin
    static bool ertelenenIsleniyor;
    // 19.11: eldeki silah; şarjör değişirken koşu yok (FirstPersonController.KosuIstegi buna bakar)
    public static SilahTemel Eldeki { get; protected set; }
    public static bool SarjorDegisiyorMu => Eldeki != null && Eldeki.silahAktif && Eldeki.SarjorDegisiyor;
    // test: bir karelik R isteği (Input taklit edilemiyor)
    public static bool TestSarjorIstegi;
    static float sonKosuUyarisi = -10f;

    protected GameManager gameManager;
    protected MermiPoint mermiPoint;
    protected GranatePoint granatePoint;
    protected Health health;
    protected int toplamMermi;
    protected int kalanMermi;
    protected bool baslatildiMi;
    protected float ıcerideAtesSıklıgı;

    [Header("Silah Secili mi (GameManager kontrol eder)")]
    public bool silahAktif = true;

    [Header("Silah Özellikleri")]
    public bool atesEdebilirMi;
    public float dısarıdaAtesSıklıgı;
    public int menzil;
    [Tooltip("Sarjor bosken ates tusuna basilinca otomatik sarjor degistir.")]
    public bool otomatikSarjor = true;

    [Header("Kafa Vurusu")]
    [Tooltip("Dusman collider'inin en ustundeki bu kadar metrelik kisim kafa sayilir.")]
    public float kafaBolgesi = 0.35f;
    public float kafaCarpani = 2f;

    [Header("Ses Efekctleri")]
    public AudioSource silahSesi;
    public AudioSource sarjorSesi;
    public AudioSource bosSesi;
    public AudioSource MermiAlmaSesi;

    [Header("Particle Efekctler")]
    public ParticleSystem KanEfekct;
    public ParticleSystem Mermiİzi;
    public ParticleSystem AtesParticle;

    [Header("Şarjor")]
    public int sarjorMermi;
    public int eksikMermi;
    public TextMeshProUGUI ToplamMermi;
    public TextMeshProUGUI KalanMermi;

    [Header("Olu_Kovan")]
    public GameObject Olu_Kovan_Point;
    public GameObject Olu_Kovan_Prefab;

    [Header("Diğer")]
    public AudioManager audioManager;
    public Camera benimCam;
    public Animator Animatorum;
    public string SilahAdı;
    public float power;

    protected virtual GeriTepme Tepme => null;
    public virtual VurusHissi Vurus => null;
    // 23.11: nişangâh çizgilerinin açıklığı için silahın o anki gerçek sapması (derece, yarıçap)
    public virtual float GorunenSapma => 0f;
    // 0 = ses aynı kaynaktan baştan çalar (keleş); >0 = ayrı kaynakta, perde bu kadar oynar
    protected virtual float SesPerdeSapmasi => 0f;
    protected virtual float SesPerdesi => 1f;
    // sesin başındaki sessizliği atla (sniper klibi 30 ms sessiz başlıyor)
    protected virtual float SesBaslangici => 0f;
    // en yakın duvardan dönen kısık yansıma (0 = yok)
    protected virtual float YansimaSesi => 0f;
    // 0 = rastgele yatma; +-1 = o yöne (revolver bilekten sağa yatar, pompalıda namluya göre)
    protected virtual float YatmaYonu => 0f;
    protected virtual float IzHizi => 340f;
    // tek atışlık silahta erken tıklama hazır olunca ateşlenir (sn); 0 = yok
    protected virtual float AtesTamponu => 0f;
    // saçmada her tanenin payı (6 saçma = 1/6)
    protected float vurusPayi = 1f;
    float tamponBitis;

    NamluEfekti namlu;
    SilahMekanik mekanik;
    Transform tepmeKoku;
    Vector3 kokKonum;
    Quaternion kokDonus;
    float tepmeBaslangic = -1f;
    float tabanOteleme, tabanDonme;
    float sonOteleme, sonDonme;
    float atisYan, atisYatma;
    float birikim;
    float sonAtisZamani = -10f;
    int seriNo, izSayaci;
    Vector3 sonYazilanKonum;
    Quaternion sonYazilanDonus;
    bool kokYazildi;

    protected virtual void Start()
    {
        SilahColliderleriniKapat();

        tepmeKoku = transform;
        kokKonum = tepmeKoku.localPosition;
        kokDonus = tepmeKoku.localRotation;
        NamluHazirla();
        // sürgü / horoz gibi kodla oynayan parçalar (yeni modellerde var)
        // 25.11: "GetComponent ?? AddComponent" editörde sahte null yüzünden hiç eklemiyordu (sürgü / horoz editörde oynamıyordu)
        if (!TryGetComponent(out mekanik)) mekanik = gameObject.AddComponent<SilahMekanik>();

        atesEdebilirMi = true;
        toplamMermi = Kaynaklar.Al(Kaynaklar.MermiAnahtari(SilahAdı));
        SilahBaşlangıc();

        gameManager = GameManager.Instance != null
            ? GameManager.Instance
            : GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();
        granatePoint = gameManager.GranateBoxSpawner;

        baslatildiMi = true;
        SetGorunurluk(silahAktif);
    }

    // silah collider'ları oyuncuyu itiyordu
    void SilahColliderleriniKapat()
    {
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
        }
    }

    protected virtual void OnEnable()
    {
        if (baslatildiMi) SarjorDoldurupYazdırma("NormalYaz");
    }

    public virtual void SilahaGec()
    {
        silahAktif = true;
        SetGorunurluk(true);
        // şarjör değişiyorsa kaldığı yerden sürsün: sona atlayınca kilidi açan event atlanıyor, silah bir daha ateş etmiyordu
        SarjorDoldurupYazdırma("NormalYaz");
    }

    public virtual void SilahiBirak()
    {
        silahAktif = false;
        SetGorunurluk(false);
    }

    protected void SetGorunurluk(bool gorunur)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = gorunur;
        }
    }

    // eller dolu (bomba / silah değiştirme / onarım / zafer-kayıp sahnesi): sol tık gibi sağ tık da (çift namlu, dürbün, nişan) buna bakar
    protected static bool ElMesgul => BombaAtici.Mesgul || SilahDegistirme.Mesgul || JeneratorOnarim.Mesgul || ZaferSahnesi.Aktif;

    protected virtual void Update()
    {
        if (!silahAktif) return;
        Eldeki = this;
        bool durdu = GameManager.isGamePaused;
        bool elMesgul = ElMesgul;
        // koşarken şarjör değişmez (19.11): ateş tuşu zaten koşuyu kesiyor, boş şarjörde otomatik dolum bir kare sonra başlar
        bool kosuyor = StarterAssets.FirstPersonController.KosuyorMu;

        bool tetik = Input.GetKey(KeyCode.Mouse0);
        if (AtesTamponu > 0f)
        {
            // duraklatma menüsündeki tıklama oyuna dönünce ateşlemesin (duraklatmada zaman da donuk)
            if (durdu || elMesgul) tamponBitis = 0f;
            else if (Input.GetKeyDown(KeyCode.Mouse0)) tamponBitis = Time.time + AtesTamponu;
            if (Time.time < tamponBitis) tetik = true;
        }
        if (tetik && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı && !durdu && !elMesgul)
        {
            if (kalanMermi > 0 && sarjorMermi > 0)
            {
                TetikCek();
            }
            else if (otomatikSarjor && toplamMermi > 0 && !kosuyor)
            {
                SarjorDegistirBaslat();
            }
            else if (Input.GetKeyDown(KeyCode.Mouse0))
            {
                bosSesi.Play();
            }
        }

        bool sarjorIstegi = Input.GetKeyDown(Tuslar.Sarjor) || TestSarjorIstegi;
        TestSarjorIstegi = false;
        if (sarjorIstegi && atesEdebilirMi && !durdu && !elMesgul)
        {
            if (kosuyor)
            {
                // koşuyu bırakınca R: kısa uyarı (sık basınca tekrarlamasın)
                if (Time.time - sonKosuUyarisi > 2f && kalanMermi < sarjorMermi && toplamMermi > 0)
                {
                    sonKosuUyarisi = Time.time;
                    GeriBildirimHUD.Bildir(Tuslar.Ad(Tuslar.Eylem.Sarjor), Dil.T("koşarken şarjör değişmez  ·  shift'i bırak"), 1.6f);
                }
            }
            else SarjorDegistirBaslat();
        }

        OrtakGirdi(durdu);
        EkGirdi(durdu);
    }

    // E kutu: her silahta aynı (balta da kullanıyor). kit artık Y ile değil, jeneratörün yanında E ile (JeneratorOnarim)
    protected void OrtakGirdi(bool durdu)
    {
        if (Input.GetKeyDown(Tuslar.Etkilesim) && !durdu)
        {
            if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out RaycastHit hit, 5))
            {
                KutuTemasi(hit.collider);
            }
        }
    }

    // HUD şarjör pimleri
    public int SarjordakiMermi => kalanMermi;
    public int SarjorKapasitesi => sarjorMermi;

    protected virtual void EkGirdi(bool durdu) { }

    // tek tetik çekişi: ateş, yazı, tepme, sonraki atışa kadar bekleme (pompalının sağ tıkı da buradan)
    protected void TetikCek()
    {
        tamponBitis = 0f;
        tepmeCarpani = tepkiCarpani = atisAraligiCarpani = alevGucu = 1f;
        AtesEt();
        SarjorDoldurupYazdırma("NormalYaz");
        AtesSonrasi();
        GeriTep();
        // silah bu karede hazır olduysa aralık hazır olduğu andan sayılır (kare artığı her atışta kaybolup keleşi saniyede 10'dan 8.5-9.5'e düşürüyordu); hazır bekliyorduysa şimdiden
        float artik = Time.time - ıcerideAtesSıklıgı;
        float aralikBasi = artik > 0f && artik <= Time.deltaTime ? ıcerideAtesSıklıgı : Time.time;
        ıcerideAtesSıklıgı = aralikBasi + dısarıdaAtesSıklıgı * atisAraligiCarpani;
        tepmeCarpani = tepkiCarpani = atisAraligiCarpani = alevGucu = 1f;
    }

    void GeriTep()
    {
        GeriTepme t = Tepme;
        if (t == null) return;
        seriNo = Time.time - sonAtisZamani <= dısarıdaAtesSıklıgı * 1.6f + 0.05f ? seriNo + 1 : 0;
        sonAtisZamani = Time.time;

        float g = tepmeCarpani;
        atisGucu = g;
        Vector2 kalkis = TepmeYonu(seriNo, t) * g;
        float yatmaYonu = YatmaYonu;
        var kamera = KameraTepmesi.Instance;
        if (kamera != null)
        {
            kamera.Tep(kalkis.x, kalkis.y, t.toparlanma, t.darbe * g, t.darbeYatma * g, t.kameraVurusSuresi, t.kameraToparlanmaSuresi, t.kameraGecikme, yatmaYonu);
            kamera.Vur(t.fovVurus * g, t.konumVurus * g, t.sarsinti * g);
        }

        tabanOteleme = sonOteleme;
        tabanDonme = sonDonme;
        atisYan = Random.Range(-t.yanAci, t.yanAci);
        atisYatma = yatmaYonu != 0f ? Mathf.Sign(yatmaYonu) * Random.Range(0.6f, 1f) * t.yatma : Random.Range(-t.yatma, t.yatma);
        tepmeBaslangic = Time.time;
        birikim = Mathf.Min(1f, birikim + t.birikimArtisi);
    }

    protected virtual Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        return new Vector2(t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele), Random.Range(-t.yatay, t.yatay));
    }

    // silahın kendi ek pozu (magnum nişanı): tepmenin üstüne, animatörün yazdığı tabana göre
    protected virtual bool EkPoz(out Vector3 konum, out Quaternion donus) { konum = Vector3.zero; donus = Quaternion.identity; return false; }
    bool ekYazildi;

    // EkPoz içinden çağrılır: animatör yazmadıysa kökte son yazdığım tepmeli poz durur, ölçümden önce kökü tepmesiz tabana alır (LateUpdate ardından yeniden yazıyor)
    protected void KokuTabanaAl()
    {
        if (!kokYazildi || tepmeKoku == null) return;
        if (tepmeKoku.localPosition == sonYazilanKonum) tepmeKoku.localPosition = kokKonum;
        if (tepmeKoku.localRotation == sonYazilanDonus) tepmeKoku.localRotation = kokDonus;
    }

    protected virtual void LateUpdate()
    {
        GeriTepme t = Tepme;
        if (t == null || tepmeKoku == null) return;
        float dt = Time.deltaTime;
        if (birikim > 0f && Time.time - sonAtisZamani > dısarıdaAtesSıklıgı * 1.5f) birikim = Mathf.Max(0f, birikim - dt * 3f);
        bool ek = EkPoz(out Vector3 ekKonum, out Quaternion ekDonus);
        // ek poz bitince bir kez daha yaz ki silah kaymış kalmasın
        if (tepmeBaslangic < 0f && birikim <= 0f && !ek && !ekYazildi) { kokYazildi = false; return; }

        // animatör kökü bu karede yazdıysa (sniper nişan alma klibi sadece konumu yazıyor) taban o;
        // yazmadıysa bizim son yazdığımız tepmeli değer: taban olarak alınırsa tepme birikir
        if (!kokYazildi || tepmeKoku.localPosition != sonYazilanKonum) kokKonum = tepmeKoku.localPosition;
        if (!kokYazildi || tepmeKoku.localRotation != sonYazilanDonus) kokDonus = tepmeKoku.localRotation;

        if (tepmeBaslangic >= 0f)
        {
            float gecen = Time.time - tepmeBaslangic;
            float ta = Mathf.Max(0.005f, t.vurusSuresi);
            float tau = Mathf.Max(0.005f, t.oturmaSuresi / 6f);
            sonOteleme = TepmeZarfi.Deger(gecen, ta * 0.7f, tau * 0.8f, tabanOteleme, t.sekme);
            sonDonme = TepmeZarfi.Deger(gecen, ta, tau, tabanDonme, t.sekme);
            if (gecen > ta + TepmeZarfi.BitisX(t.sekme) * tau)
            {
                sonOteleme = sonDonme = 0f;
                tepmeBaslangic = -1f;
            }
        }

        float b = birikim * birikim * (3f - 2f * birikim);
        float d = sonDonme * atisGucu, o = sonOteleme * atisGucu;
        Quaternion q = Quaternion.Euler(-(t.aci * d + t.birikimAci * b), atisYan * d, atisYatma * d);
        Vector3 oteleme = new Vector3(0f, t.yukari * o, -(t.geri * o + t.birikimGeri * b));
        bool dinlenmede = sonDonme == 0f && sonOteleme == 0f && b == 0f;
        Vector3 konum = dinlenmede ? kokKonum : t.merkez + q * (kokKonum - t.merkez) + oteleme;
        Quaternion donus = dinlenmede ? kokDonus : q * kokDonus;
        if (ek) { konum += ekKonum; donus = ekDonus * donus; }
        tepmeKoku.localPosition = konum;
        tepmeKoku.localRotation = donus;
        sonYazilanKonum = tepmeKoku.localPosition;
        sonYazilanDonus = tepmeKoku.localRotation;
        kokYazildi = true;
        ekYazildi = ek;
    }

    void NamluHazirla()
    {
        if (AtesParticle == null) return;
        // silaha özel alev varsa o (NamluAlevi_Keles vb.), yoksa ortak
        var kalip = Resources.Load<NamluEfekti>("Efektler/NamluAlevi_" + NamluEfektAdi);
        if (kalip == null) kalip = Resources.Load<NamluEfekti>("Efektler/NamluAlevi");
        if (kalip == null) return;
        // silah köküne bağlı (eski efekt düğümü eğik ve eşit olmayan ölçekli: pompalıda alev yana fırlıyordu); her atışta namlu ağzına taşınır
        namlu = Instantiate(kalip, transform);
        namlu.name = "NamluAlevi";
        float olcek = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        float boy = Tepme != null ? Tepme.namluBoyu : 1f;
        namlu.transform.localScale = Vector3.one * (boy / olcek);
        namlu.transform.position = AtesParticle.transform.position;
        foreach (Transform c in namlu.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = AtesParticle.gameObject.layer;
    }

    protected void IzCiz(Vector3 hedef)
    {
        // son mermi kamerası: mermiyi kendisi uçuruyor, donmuş ekranda iz çizgisi kalmasın
        if (SonVurusKamerasi.Suruyor) return;
        GeriTepme t = Tepme;
        if (t == null || t.izAraligi <= 0) return;
        if (++izSayaci % t.izAraligi != 0) return;
        Vector3 bas = AtesParticle != null ? AtesParticle.transform.position : benimCam.transform.position;
        // jeneratör desteğinde iz kızgın sarı-beyaz
        SilahEfektleri.Iz(bas, hedef, IzHizi, JeneratorDestegi.Etkin ? Color.Lerp(JeneratorDestegi.Renk, Color.white, 0.45f) : (Color?)null);
    }

    protected virtual void AtesSonrasi() { }

    public abstract void AtesEt();

    // Resources/Efektler/NamluAlevi_<ad>: keleş Keles, diğerleri sınıf adı
    protected virtual string NamluEfektAdi => GetType().Name == "Ak47" ? "Keles" : GetType().Name == "Pompalı" ? "Pompali" : GetType().Name;

    protected void SarjorDegistirBaslat()
    {
        // kilit açıldıktan sonra klibin kuyruğunda ateş edildiyse R yeniden başlatabilsin (yutuluyordu)
        if (kalanMermi < sarjorMermi && toplamMermi > 0 && (!SarjorDegisiyor || atesEdebilirMi))
        {
            Animatorum.Play("MermiDegistirme", 0, 0f);
            atesEdebilirMi = false;
            if (mekanik != null) mekanik.SarjorBasladi();
            SarjorSesiBaslat();
            SarjorBasladi?.Invoke(this);
            ElTitret(0.25f, 0.35f);
        }
    }

    // şarjör ve kutu anları kuru geçiyordu: görüntü hafifçe sarsılır, nişan kaymaz; son mermi kamerasında ve duraklatmada yok
    protected static void ElTitret(float egim, float yatma)
    {
        if (KameraTepmesi.Instance == null || SonVurusKamerasi.Suruyor || GameManager.isGamePaused) return;
        KameraTepmesi.Instance.Titret(egim, yatma);
    }

    // dolum sesi animasyonun başında çalsın isteyen silah için (sniper)
    protected virtual void SarjorSesiBaslat() { }

    int sonAtisKaresi = -1;

    // magnumda sonsuz şarjör hatası vardı, animasyon bitmeden tekrar başlatma
    protected bool SarjorDegisiyor
    {
        get
        {
            // bu karede ateş edildi: Play("AtesEt") durumu ancak sonraki karede değiştiriyor (magnum horozu / sniper sürgüsü kayboluyordu)
            if (sonAtisKaresi == Time.frameCount) return false;
            if (Animatorum == null || !Animatorum.isInitialized) return false;
            AnimatorStateInfo simdi = Animatorum.GetCurrentAnimatorStateInfo(0);
            if (simdi.IsName("MermiDegistirme") && simdi.normalizedTime < 1f) return true;
            return Animatorum.IsInTransition(0) && Animatorum.GetNextAnimatorStateInfo(0).IsName("MermiDegistirme");
        }
    }

    // kutu alma, PickupYonlendirici buraya yönlendiriyor. 16.11: sesler SesKutuphanesi'nden öncelikli 2B kanalda (eski MermiAlmaSesi
    // kaynağı öncelik 128'di, kalabalıkta yutuluyordu); dolu olduğu için alınamayan kutuda tok "dolu" sesi + alt şeritte nedeni
    public void KutuTemasi(Collider other)
    {
        MermiKutusu kutu = other.GetComponentInParent<MermiKutusu>();
        if (kutu != null)
        {
            // yedeği dolu silahın kutusu yerde kalsın (kit / bomba gibi), boşa gitmesin; kutu az onardığından ancak balta yarıdan azsa onun için alınır
            Balta balta = gameManager.Balta;
            bool baltaYipranmis = balta != null && balta.kutuOnarimi > 0f && balta.CanOrani < 0.5f;
            if (gameManager.MermiDolu(kutu.Olusan_Silah) && !baltaYipranmis)
            {
                DoluUyari(other, Dil.F("{0} MERMİSİ DOLU  ·  {1}", SilahGorunenAdi(kutu.Olusan_Silah), gameManager.AzamiMermiYazisi(kutu.Olusan_Silah)));
                return;
            }
            KutuSesi(0);
            gameManager.MermiEkle(kutu.Olusan_Silah, kutu.Olusan_Mermisi);
            if (balta != null) balta.KutuIleOnar();
            mermiPoint.NoktaSil(kutu.noktasi);
            Topla(kutu.gameObject);
            return;
        }

        if (other.GetComponentInParent<Health>() != null || other.CompareTag("Saglık"))
        {
            if (Kaynaklar.Al(Kaynaklar.Saglik) >= gameManager.azamiSaglikKiti)
            {
                DoluUyari(other, Dil.F("ONARIM KİTİ DOLU  ·  {0} / {1}  ·  jeneratörde {2} ile harca", gameManager.azamiSaglikKiti, gameManager.azamiSaglikKiti, Tuslar.Ad(Tuslar.Eylem.Etkilesim)));
                return;
            }
            KutuSesi(1);
            if (health == null)
            {
                GameObject nokta = GameObject.Find("HealBoxPoint");
                health = nokta != null ? nokta.GetComponent<Health>() : gameManager.HealthBox;
            }
            gameManager.HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, 1).ToString();
            health.healBoxtaken = false;
            Topla(other.gameObject);
            return;
        }

        if (other.CompareTag("Granate") && other.GetComponentInParent<Granate>() == null)
        {
            if (Kaynaklar.Al(Kaynaklar.Bomba) >= gameManager.azamiBomba)
            {
                DoluUyari(other, Dil.F("BOMBA DOLU  ·  {0} / {1}  ·  {2} ile at", gameManager.azamiBomba, gameManager.azamiBomba, Tuslar.Ad(Tuslar.Eylem.Bomba)));
                return;
            }
            KutuSesi(2);
            gameManager.GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, 1).ToString();
            granatePoint.GranateBoxtaken = false;
            Topla(other.gameObject);
        }
    }

    // ekrandaki ad (etkin dilde); ad: kutunun silah kimliği
    static string SilahGorunenAdi(string ad)
    {
        switch (ad)
        {
            case "Keles": return Dil.T("KELEŞ");
            case "Pompali": return Dil.T("POMPALI");
            case "Magnum": return Dil.T("MAGNUM");
            case "Sniper": return Dil.T("SNIPER");
            default: return Dil.T(ad.ToUpperInvariant());
        }
    }

    // 0 mermi, 1 kit, 2 bomba; kütüphanede klip yoksa eski kaynak
    void KutuSesi(int tur)
    {
        var k = SesKutuphanesi.Al();
        AudioClip klip = k == null ? null : tur == 0 ? k.kutuMermiAl : tur == 1 ? k.kutuKitAl : k.kutuBombaAl;
        // 27.11: 0.9'da kutu sesi şarjör sesinden yüksekti
        if (klip != null) SesCalar.Onemli(klip, 0.55f, Random.Range(0.97f, 1.03f));
        else if (MermiAlmaSesi != null) MermiAlmaSesi.Play();
        ElTitret(-0.2f, 0.2f);
    }

    // alınamayan kutu: süpürme her kare değiyor, aynı kutu için 3 sn'de bir; E'ye basınca hemen
    static readonly System.Collections.Generic.Dictionary<int, float> doluUyarilari = new System.Collections.Generic.Dictionary<int, float>();
    static float sonDoluUyari = -10f;

    void DoluUyari(Collider kutu, string metin)
    {
        int id = kutu.transform.root.GetInstanceID();
        bool e = Input.GetKeyDown(Tuslar.Etkilesim);
        if (!e && doluUyarilari.TryGetValue(id, out float son) && Time.time - son < 3f) return;
        if (!e && Time.time - sonDoluUyari < 0.4f) return;
        doluUyarilari[id] = Time.time;
        sonDoluUyari = Time.time;
        var k = SesKutuphanesi.Al();
        if (k != null && k.kutuDolu != null) SesCalar.Onemli(k.kutuDolu, 0.45f, Random.Range(0.96f, 1.02f));
        else if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
        GeriBildirimHUD.Bildir(Dil.T("ALINAMADI"), metin, 2.2f);
    }

    static void Topla(GameObject obje)
    {
        KutuGorseli.Alindi(obje);
        obje.SetActive(false);
        Destroy(obje);
    }

    public int YedekMermi => toplamMermi;

    public void MermiEkle(int mermiSayisi, int azami = int.MaxValue)
    {
        toplamMermi = Mathf.Min(Mathf.Max(toplamMermi, azami), toplamMermi + mermiSayisi);
        Kaydet();
        SarjorDoldurupYazdırma("NormalYaz");
    }

    void Kaydet()
    {
        Kaynaklar.Ayarla(Kaynaklar.MermiAnahtari(SilahAdı), toplamMermi);
    }

    // şarjördeki eksiği yedekten tamamla
    void SarjorDoldur()
    {
        int eksik = sarjorMermi - kalanMermi;
        int alinan = Mathf.Clamp(eksik, 0, toplamMermi);
        toplamMermi -= alinan;
        kalanMermi += alinan;
        Kaydet();
    }

    public void SilahBaşlangıc()
    {
        SarjorDoldur();
        if (silahAktif) YaziGuncelle();
    }

    public void SarjorDoldurupYazdırma(string tur)
    {
        if (tur == "MermiVar" || tur == "MermiYok") SarjorDoldur();
        if (silahAktif) YaziGuncelle();
    }

    protected virtual void YaziGuncelle()
    {
        ToplamMermi.text = toplamMermi.ToString();
        KalanMermi.text = kalanMermi.ToString();
    }

    // yakın dövüş (balta) de aynı olayları yaysın: hud, hasar sayısı, seri, yankı kaydı
    protected void IsabetBildir(Dusman d, Vector3 nokta, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        DusmanaIsabet?.Invoke(kafa, oldu);
        Vuruldu?.Invoke(this, d, kafa, oldu, bagisik, mesafe, bagisik ? 0f : hasar);
        HasarVerildi?.Invoke(d, nokta, bagisik ? 0f : hasar, kafa, oldu);
    }

    protected void AtesBildir() => AtesEdildi?.Invoke(this);

    // şarjör / sürgü kayıtları geldiği gibi çalıyordu: AK'ninki atış kadar yüksek, pompalınınki 2 dB altında, magnumunki 13 dB altında.
    // Hepsi atışın ~7-8 dB altında buluşsun (27.11; magnum ve sniper dolumu zaten kısık)
    public static float SarjorDuzeyi(AudioClip klip)
    {
        if (klip == null) return 1f;
        switch (klip.name)
        {
            case "Sarjordoldurma": return 0.45f;
            case "dragon-studio-gun-reload-2-511308": return 0.52f;
            case "u_azd0z4ksl5-kar98_rechamber-506178": return 0.75f;
            default: return 1f;
        }
    }

    public virtual void SarjorSound()
    {
        if (SarjorSonundaKilidiAc) atesEdebilirMi = true;

        if (silahAktif && !sarjorSesi.isPlaying)
        {
            sarjorSesi.volume = SarjorDuzeyi(sarjorSesi.clip);
            sarjorSesi.Play();
        }
        if (silahAktif) ElTitret(-0.4f, 0.3f);

        if (mekanik != null) mekanik.SarjorBitti();
        SarjorDoldurupYazdırma("MermiVar");
    }

    protected virtual bool SarjorSonundaKilidiAc => true;

    protected void AtesBaslat(bool animasyon)
    {
        // 08.12 inceleme sürüyorsa önce boşta pozuna alınır: alev ve iz dönmüş namludan çıkıyordu
        SilahInceleme.AtesOncesi(this);
        if (namlu != null)
        {
            namlu.transform.position = AtesParticle.transform.position;
            // jeneratör desteğinde alev biraz büyür, namludan ileri kor saçılır
            bool destek = JeneratorDestegi.Etkin;
            namlu.Oynat(benimCam.transform.rotation, destek ? alevGucu * 1.15f : alevGucu, destek ? JeneratorDestegi.Renk : (Color?)null);
            if (destek) SilahGucEfekti.Atis(AtesParticle.transform.position, benimCam.transform.forward);
        }
        else AtesParticle.Play();
        if (mekanik != null) mekanik.Ates(YatmaYonu);
        // 02.12: silah kendi ses düzenini kurduysa (keleş: kaynak sırası + katmanlar) o çalar
        if (!AtesSesiCal())
        {
            // ağır silahta bir sonraki atış öncekinin kuyruğunu kesmesin, perde her atışta biraz değişsin
            float perde = SesPerdeSapmasi;
            AudioSource ayri = perde > 0f && silahSesi.clip != null ? SesCalar.Cal2B(silahSesi.clip, silahSesi.volume) : null;
            if (ayri != null)
            {
                ayri.pitch = SesPerdesi + Random.Range(-perde, perde);
                if (SesBaslangici > 0f) ayri.time = Mathf.Min(SesBaslangici, silahSesi.clip.length * 0.5f);
                YansimaCal(silahSesi.clip, ayri.pitch);
            }
            else silahSesi.Play();
        }
        // baştan oynat: önceki atışın klibi bitmemişse Play("AtesEt") hiç tepki vermiyordu (sniper)
        if (animasyon) Animatorum.Play("AtesEt", 0, 0f);
        if (animasyon) sonAtisKaresi = Time.frameCount;
        kalanMermi--;
        AtesEdildi?.Invoke(this);
    }

    // atış sesini silah kendisi çaldıysa true (keleş, 02.12)
    protected virtual bool AtesSesiCal() => false;

    AudioSource yansima;
    static readonly float[] YansimaAcilari = { 0f, 60f, -60f, 120f, -120f };

    // en yakın cepheden geri dönen kısık ses: dar sokakta çabuk ve belirgin, açık alanda hiç yok
    void YansimaCal(AudioClip klip, float perde)
    {
        float ses = YansimaSesi;
        if (ses <= 0f || klip == null) return;
        Transform kam = benimCam.transform;
        Vector3 ileri = Vector3.ProjectOnPlane(kam.forward, Vector3.up);
        if (ileri.sqrMagnitude < 1e-4f) return;
        ileri.Normalize();
        float enYakin = float.MaxValue;
        foreach (float aci in YansimaAcilari)
        {
            Vector3 yon = Quaternion.Euler(0f, aci, 0f) * ileri;
            if (Physics.Raycast(kam.position, yon, out RaycastHit h, 70f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && h.distance > 2f && h.collider.GetComponentInParent<Dusman>() == null)
                enYakin = Mathf.Min(enYakin, h.distance);
        }
        if (enYakin > 70f) return;
        if (yansima == null)
        {
            var go = new GameObject("SesYansimasi");
            go.transform.SetParent(transform, false);
            yansima = go.AddComponent<AudioSource>();
            yansima.playOnAwake = false;
            yansima.spatialBlend = 0f;
            yansima.priority = 200;
            yansima.outputAudioMixerGroup = silahSesi.outputAudioMixerGroup;
            go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1700f;
        }
        yansima.clip = klip;
        yansima.volume = ses * Mathf.Clamp(Mathf.Sqrt(8f / enYakin), 0.25f, 1f);
        yansima.pitch = perde * 0.95f;
        yansima.PlayDelayed(Mathf.Clamp(2f * enYakin / 343f, 0.05f, 0.4f));
    }

    protected SilahMekanik Mekanik => mekanik;

    // inceleme (G): keleşte kurma kolu bir çekilip bırakılır (23.11); 08.12 kol sesin çekme tıkında gelir, bırakma tıkına kadar geride durur
    public void IncelemeKurma(float gecikme, float cikis, float bekle, float inis) { if (mekanik != null) mekanik.IncelemeKurma(gecikme, cikis, bekle, inis); }
    public void IncelemeKurmaKes() { if (mekanik != null) mekanik.IncelemeKurmaKes(); }
    // inceleme (pompalı, 24.11): horozlar başparmakla indirilip geri kurulur
    public void IncelemeHorozIndir(float sure) { if (mekanik != null) mekanik.IncelemeHorozIndir(sure); }
    public void IncelemeHorozKur(float sure, float arada) { if (mekanik != null) mekanik.IncelemeHorozKur(sure, arada); }
    public bool IncelemeHorozOturdu(bool sag) => mekanik != null && mekanik.IncelemeHorozOturdu(sag);

    protected Vector3 SapmaliYon(float sapmaAcisi)
    {
        // boss kükremesinin korkusu nişanı dağıtır (KorkuEtkisi)
        sapmaAcisi += KorkuEtkisi.EkSapma;
        Transform cam = benimCam.transform;
        Vector3 yon = Quaternion.AngleAxis(Random.Range(-sapmaAcisi, sapmaAcisi), cam.up) * cam.forward;
        return Quaternion.AngleAxis(Random.Range(-sapmaAcisi, sapmaAcisi), cam.right) * yon;
    }

    protected void TekAtis(Vector3 yon)
    {
        Vector3 kaynak = benimCam.transform.position;
        if (Physics.Raycast(kaynak, yon, out RaycastHit hit, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            IsabetIsle(hit, kaynak, yon);
            IzCiz(hit.point);
        }
        else IzCiz(kaynak + yon * menzil);
        KovanCikar(Olu_Kovan_Point, yon);
    }

    protected void KovanCikar(GameObject nokta, Vector3 yon)
    {
        // son mermi kamerasında zaman donuk: kovan namlunun yanında asılı kalıp yakın çekimde iri bir silindir gibi görünüyordu
        if (Olu_Kovan_Prefab == null || nokta == null || SonVurusKamerasi.Suruyor) return;
        Instantiate(Olu_Kovan_Prefab, nokta.transform.position, Quaternion.LookRotation(yon));
    }

    // zombiye geldiyse true (sniper delip geçerken bakıyor); hasarPayi: delip geçen merminin kalan gücü
    protected bool IsabetIsle(RaycastHit hit, Vector3 kaynak, Vector3 yon, float hasarPayi = 1f)
    {
        Quaternion yuzey = Quaternion.LookRotation(hit.normal);

        // kapsül ya da uzuv isabet kutusu (kemiğin çocuğu)
        Dusman isabetDusman = hit.collider.GetComponentInParent<Dusman>();
        if (isabetDusman != null || hit.transform.CompareTag("Dusman"))
        {
            Dusman dusman = isabetDusman;

            Vector3 kanNoktasi = hit.point;
            Quaternion kanDonus = yuzey;
            Transform kanEbeveyni = hit.transform;
            Transform kemik = null;
            if (dusman != null &&
                // öne uzanan kol kapsülün dışında kalıyor: görünen gövdeyi kapsülün 70 cm önünden ara (kol vuruşu gövde sayılmasın)
                DusmanYuzeyi.Bul(dusman.gameObject, kaynak, yon, Mathf.Max(0f, hit.distance - 0.7f), hit.distance + 2.5f,
                                 out Vector3 govdeNoktasi, out Vector3 govdeNormali, out kemik))
            {
                kanNoktasi = govdeNoktasi;
                kanDonus = Quaternion.LookRotation(govdeNormali);
                kanEbeveyni = kemik;
            }
            // son zombiye öldürücü isabet: şimdi işlenmez; son mermi kamerası mermiyi zombiye uçurur, tam girdiği an işler
            if (!ertelenenIsleniyor && dusman != null && !dusman.OlduMu)
            {
                float tahmin = HasarTahmini(dusman, kemik, kanNoktasi, hit, hasarPayi, out bool kafaTahmin);
                bool oldurur = !dusman.zararGormezMi && dusman.heal - tahmin <= 0f;
                if (SonVurusKamerasi.Ertele(this, dusman, hit, kaynak, yon, hasarPayi, vurusPayi, tepkiCarpani, kanNoktasi, kafaTahmin, oldurur, kemik))
                    return true;
            }
            // gövdede kalan yara + fışkırma; yeni efekt yüklenemezse eski kan
            if (!KanEfekti.Isabet(dusman, kanNoktasi, kanDonus * Vector3.forward, kemik, yon, power * hasarPayi, vurusPayi < 0.999f))
                EfektHavuzu.Oynat(KanEfekct, kanNoktasi, kanDonus, 0.7f, kanEbeveyni);
            YuzeySesi.MermiIsabeti(hit, true);

            if (dusman != null && !dusman.OlduMu)
            {
                // kafa: görünen gövdede vurulan kemik; gövde bulunamazsa eski kapsül dilimi
                bool? kemikKarari = kemik != null && dusman.Tepki != null ? dusman.Tepki.KafaMi(kemik, kanNoktasi) : null;
                bool kafa = kemikKarari ?? hit.point.y >= dusman.GovdeSiniri.max.y - kafaBolgesi;
                bool bagisik = dusman.zararGormezMi;
                // jeneratörün dibinde mermi biraz daha sert (JeneratorDestegi), isabette kor saçılır, zombiye akım taşır (24.11)
                float hasar = (kafa ? power * kafaCarpani : power) * hasarPayi * JeneratorDestegi.HasarCarpani;
                // polis yeleği gibi tür süzgeçleri
                hasar = dusman.HasarSuz(hasar, kemik, kafa, kanNoktasi, false);
                dusman.EnemyHeal(hasar);
                bool oldu = dusman.OlduMu;
                if (JeneratorDestegi.Etkin) JeneratorDestegi.Isabet(dusman, kanNoktasi, yon, kafa, oldu || bagisik);
                if (oldu) KanEfekti.Olum(dusman, kanNoktasi, yon);
                AgirKan(kanNoktasi, kanEbeveyni, yon, kafa, oldu, dusman);
                DusmanaIsabet?.Invoke(kafa, oldu);
                Vuruldu?.Invoke(this, dusman, kafa, oldu, bagisik, hit.distance, bagisik ? 0f : hasar);
                HasarVerildi?.Invoke(dusman, kanNoktasi, bagisik ? 0f : hasar, kafa, oldu);
                if (!bagisik)
                {
                    // vurulan kol savrulur, bacakta diz bükülür; kol / bacak / kafa kopabilir
                    if (dusman.Tepki != null && kemik != null) dusman.Tepki.UzuvVur(kemik, yon, UzuvDerecesi(hasarPayi), dusman);
                    Parcalanma.Isabet(dusman, this, kemik, kanNoktasi, yon, hasar, kafa, oldu, hit.distance);
                }
                if (vurusPayi < 0.999f) Topla(dusman, yon, kanNoktasi, kafa, oldu, hit.distance);
                else TepkiUygula(dusman, yon, kanNoktasi, 1, kafa ? 1 : 0, oldu, hit.distance, 1f);
            }
            else if (dusman != null && kemik != null)
            {
                // cesede ağır mermi: uzuv / kafa yine kopabilir
                bool kafa = dusman.Tepki != null && dusman.Tepki.KafaMi(kemik, kanNoktasi) == true;
                Parcalanma.Isabet(dusman, this, kemik, kanNoktasi, yon, (kafa ? power * kafaCarpani : power) * hasarPayi, kafa, true, hit.distance);
            }
            return true;
        }

        if (hit.transform.CompareTag("DevrilenObje"))
        {
            // eşya silahın gücüne göre sarsılır / devrilir
            Rigidbody rb = hit.rigidbody;
            if (rb != null && !rb.isKinematic)
            {
                // saçmanın her tanesi yarım; hafif eşya biraz da zıplasın
                float itme = Mathf.Clamp(power * 0.35f, 3f, 20f) * (vurusPayi < 0.999f ? 0.5f : 1f);
                rb.AddForceAtPosition((yon.normalized + Vector3.up * 0.25f).normalized * itme, hit.point, ForceMode.Impulse);
            }
        }
        // kırmızı varil / gaz tüpü vurulunca alev alır
        PatlayanVaril patlayan = hit.collider.GetComponentInParent<PatlayanVaril>();
        if (patlayan != null) patlayan.Hasar(power * hasarPayi, hit.point);

        SilahEfektleri.IsabetOynat(hit, yuzey, Mermiİzi, Tepme != null ? Tepme.izBoyu : 0.3f);
        YuzeySesi.MermiIsabeti(hit, false);
        // 02.12: sıyırarak gelen mermi sert yüzeyden seker (açıya bağlı; eski rastgele %14 vızıltının yerine)
        if (!SonVurusKamerasi.Suruyor) Sekme.Dene(hit, yon, vurusPayi);
        return false;
    }

    // bu isabet ne kadar hasar verir (kafa kararı + süzgeç tahmini), yan etkisiz
    float HasarTahmini(Dusman d, Transform kemik, Vector3 nokta, RaycastHit hit, float hasarPayi, out bool kafa)
    {
        bool? karar = kemik != null && d.Tepki != null ? d.Tepki.KafaMi(kemik, nokta) : null;
        kafa = karar ?? hit.point.y >= d.GovdeSiniri.max.y - kafaBolgesi;
        float h = (kafa ? power * kafaCarpani : power) * hasarPayi * JeneratorDestegi.HasarCarpani;
        return d.HasarTahmini(h, kemik, kafa);
    }

    // pompalı: saçmaların toplamı son zombiyi öldürüyorsa o zombiye gelen bütün saçmalar birlikte ertelenir (tek tek bakınca hiçbiri öldürmeyebilir)
    protected void SacmaOnKontrol(Vector3 kaynak, Vector3[] yonler, bool[] vurdu, RaycastHit[] isabetler, float hasarPayi)
    {
        var gm = GameManager.Instance;
        if (gm == null || ertelenenIsleniyor) return;
        Dusman hedef = null;
        float toplam = 0f;
        for (int i = 0; i < yonler.Length; i++)
        {
            if (!vurdu[i]) continue;
            Dusman d = isabetler[i].collider.GetComponentInParent<Dusman>();
            if (d == null || !gm.SonDusmanMi(d)) continue;
            hedef = d;
            Vector3 nokta = isabetler[i].point;
            Transform kemik = null;
            if (DusmanYuzeyi.Bul(d.gameObject, kaynak, yonler[i], Mathf.Max(0f, isabetler[i].distance - 0.7f), isabetler[i].distance + 2.5f,
                                 out Vector3 govdeNoktasi, out _, out kemik))
                nokta = govdeNoktasi;
            toplam += HasarTahmini(d, kemik, nokta, isabetler[i], hasarPayi, out _);
        }
        if (hedef != null && !hedef.zararGormezMi && hedef.heal - toplam <= 0f) SonVurusKamerasi.SacmaZorla(hedef);
    }

    // son mermi kamerası, mermi zombiye girdiği an: ertelenen isabetler sırayla işlenir, saçmada sonra tek tepki
    public void ErtelenenleriIsle(System.Collections.Generic.List<SonVurusKamerasi.Isabet> liste)
    {
        float pay0 = vurusPayi, tepki0 = tepkiCarpani;
        bool sacma = false;
        ertelenenIsleniyor = true;
        try
        {
            foreach (var i in liste)
            {
                if (i.silah != this) continue;
                vurusPayi = i.vurusPayi;
                tepkiCarpani = i.tepkiCarpani;
                sacma |= i.vurusPayi < 0.999f;
                IsabetIsle(i.hit, i.kaynak, i.yon, i.pay);
            }
            if (sacma) TopluUygula(Mathf.Max(1, Mathf.RoundToInt(1f / Mathf.Max(0.01f, vurusPayi))));
        }
        finally
        {
            vurusPayi = pay0;
            tepkiCarpani = tepki0;
            ertelenenIsleniyor = false;
        }
    }

    // son mermi kamerası: merminin çıktığı yer
    public Vector3 NamluNoktasi => AtesParticle != null ? AtesParticle.transform.position : benimCam.transform.position;

    // ağır silahta kurşun gövdeden çıkıyor: arkadan da kan; kafadan öldürünce yukarı doğru
    void AgirKan(Vector3 nokta, Transform ebeveyn, Vector3 yon, bool kafa, bool oldu, Dusman d)
    {
        VurusHissi v = Vurus;
        if (v == null || v.isaretAgirligi < 0.7f) return;
        if (vurusPayi < 0.999f && Random.value > 0.35f) return;
        float r = d.GovdeSiniri.extents.x;
        // çıkış yarası, arkadan fışkırma, arkadaki duvara leke
        if (KanEfekti.Cikis(d, nokta, yon, r))
        {
            if (kafa && oldu) KanEfekti.Fiskir(nokta, yon + Vector3.up * 0.4f);
            return;
        }
        if (KanEfekct == null) return;
        EfektHavuzu.Oynat(KanEfekct, nokta + yon * (r * 1.6f), Quaternion.LookRotation(yon), 0.7f, ebeveyn);
        if (kafa && oldu) EfektHavuzu.Oynat(KanEfekct, nokta, Quaternion.LookRotation(yon + Vector3.up * 0.4f), 0.7f, ebeveyn);
    }

    // vurulan uzvun savrulma açısı: keleşte de görünsün diye gövdeninkinden büyük, saçmada tane başına
    float UzuvDerecesi(float hasarPayi)
    {
        float tam = Mathf.Clamp(10f + power * 0.22f, 12f, 34f);
        return tam * (vurusPayi < 0.999f ? Mathf.Max(0.35f, vurusPayi * 2f) : 1f) * hasarPayi * tepkiCarpani;
    }

    // saçmalar bir arada: her zombiye kaç tane geldi, sonra tek tepki
    struct TopluIsabet { public int n, kafa; public bool oldu; public Vector3 yon, nokta; public float mesafe; }
    static readonly System.Collections.Generic.Dictionary<Dusman, TopluIsabet> toplu = new System.Collections.Generic.Dictionary<Dusman, TopluIsabet>();

    void Topla(Dusman d, Vector3 yon, Vector3 nokta, bool kafa, bool oldu, float mesafe)
    {
        toplu.TryGetValue(d, out TopluIsabet t);
        t.mesafe = t.n == 0 ? mesafe : Mathf.Min(t.mesafe, mesafe);
        t.n++;
        if (kafa) t.kafa++;
        t.oldu |= oldu;
        t.yon += yon;
        t.nokta += nokta;
        toplu[d] = t;
    }

    protected void TopluUygula(int taneSayisi)
    {
        foreach (var kv in toplu)
        {
            if (kv.Key == null) continue;
            TopluIsabet t = kv.Value;
            TepkiUygula(kv.Key, t.yon.normalized, t.nokta / t.n, t.n, t.kafa, t.oldu, t.mesafe, t.n / (float)Mathf.Max(1, taneSayisi));
        }
        toplu.Clear();
    }

    // zombi kurşunun yönüne savrulur ve bir an donar; ağır silahta itilip sendeler; sniperla öldürünce zaman ağırlaşır
    void TepkiUygula(Dusman dusman, Vector3 yon, Vector3 nokta, int n, int kafaN, bool oldu, float mesafe, float pay)
    {
        VurusHissi v = Vurus;
        VurusTepkisi tepki = dusman.Tepki;
        if (v == null || tepki == null) return;
        float yakin = v.MesafePayi(mesafe);
        // tek mermi ya da en az 3 saçma: hafif sıyırma sendeletmez; bitirici saçma hep dolu sayılır
        bool dolu = pay >= 0.999f || n >= 3 || oldu;
        float kafaDerece = kafaN > 0 ? v.kafaSavrulma * (pay >= 0.999f ? 1f : Mathf.Min(1f, kafaN * 0.5f)) : 0f;
        float savrulma = (v.savrulma * pay + (oldu ? v.olumSavrulma : 0f)) * yakin * tepkiCarpani;
        float metre = (oldu ? v.olumItmesi * (kafaN > 0 ? 1.2f : 1f) : v.itme * pay) * yakin * tepkiCarpani;
        tepki.Vur(yon, savrulma, metre, kafaDerece * yakin, nokta);
        if (dolu && !tepki.Agir)
        {
            if (v.donma > 0f || oldu) tepki.Dondur(v.donma * Mathf.Min(1.5f, tepkiCarpani), oldu);
            if (!oldu && v.sendeleme > 0f) dusman.Sendele(v.sendeleme * (kafaN > 0 ? 1.4f : 1f) * yakin * tepkiCarpani, v.sendelemeHizi);
        }
        if (!oldu && v.seriEsik > 0 && !tepki.Agir) SeriIsabet(dusman, tepki, v, yon, nokta, yakin);
        if (oldu && (v.durdurma > 0f || v.kafaDurdurma > 0f))
            ZamanDurdurma.Baslat(kafaN > 0 && v.kafaDurdurma > 0f ? v.kafaDurdurma : v.durdurma, 0.1f);
    }

    // 02.12: taramada aynı zombiye arka arkaya gelen mermiler onu sarsar: eşikte iri savrulma + kısa sendeleme, sonra 1.4 sn bekleme
    struct SeriKayit { public int n; public float son, bekle; }
    static readonly System.Collections.Generic.Dictionary<Dusman, SeriKayit> seriIsabet = new System.Collections.Generic.Dictionary<Dusman, SeriKayit>();
    // test için: kaç kez sarstı
    public static int SeriSarsmaSayisi { get; private set; }

    static void SeriIsabet(Dusman d, VurusTepkisi tepki, VurusHissi v, Vector3 yon, Vector3 nokta, float yakin)
    {
        // ölen / silinen zombiler birikmesin
        if (seriIsabet.Count > 64) seriIsabet.Clear();
        seriIsabet.TryGetValue(d, out SeriKayit s);
        if (Time.time - s.son > 0.4f) s.n = 0;
        s.n++;
        s.son = Time.time;
        if (s.n >= v.seriEsik && Time.time >= s.bekle)
        {
            tepki.Vur(yon, v.seriSavrulma * yakin, 0.05f * yakin, 0f, nokta);
            d.Sendele(v.seriSendeleme * yakin, v.seriSendelemeHizi);
            s.n = 0;
            s.bekle = Time.time + 1.4f;
            SeriSarsmaSayisi++;
        }
        seriIsabet[d] = s;
    }
}
