using TMPro;
using UnityEngine;

// Dort silahin (Ak47, Pompali, Magnum, Sniper) ortak davranisi. Eskiden ayni
// kod her silaha kopyalanmisti - birinde duzeltilen hata digerlerinde
// kaliyordu (orn. pompali eldeyken bomba kutusu alinamamasi). Silaha ozel
// kisimlar (sekme, sacma, durbun, geri tepme...) alt siniflarda.
//
// NOT: Alan adlari eski scriptlerle BIREBIR ayni birakildi - Unity alanlari
// adla kaydettigi icin Inspector'daki atamalar kaybolmuyor.
public abstract class SilahTemel : MonoBehaviour
{
    // Hitmarker vb. arayuz geri bildirimi icin: (kafaVurusuMu, olduMu)
    public static event System.Action<bool, bool> DusmanaIsabet;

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

    // Silaha ozel geri tepme (kamera + silah/kollar) ve namlu efekti ayarlari; alt sinif kendi varsayilanlariyla verir.
    protected virtual GeriTepme Tepme => null;

    NamluEfekti namlu;
    Transform tepmeKoku;
    Vector3 kokKonum;
    Quaternion kokDonus;
    float tepmeBaslangic = -1f;
    float tabanOteleme, tabanDonme;      // yeni atis geldiginde zarfin o anki degeri (ziplamasin diye)
    float sonOteleme, sonDonme;
    float atisYan, atisYatma;
    float birikim;                       // seri atista silahin geri / yukari kayip kalmasi (0-1)
    float sonAtisZamani = -10f;
    int seriNo, izSayaci;

    protected virtual void Start()
    {
        SilahColliderleriniKapat();

        // Animator'un koku: silah modeli ve kollar bunun cocugu, klipler koku oynatmiyor: dinlenme pozu sabit.
        tepmeKoku = transform;
        kokKonum = tepmeKoku.localPosition;
        kokDonus = tepmeKoku.localRotation;
        NamluHazirla();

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

    // Silah modelleri kameranin altinda ve hic pasiflesmiyor (sadece gorunmez oluyor), yani
    // 4 silahin collider'lari her an oyuncunun yaninda. Pompali modelindeki "Cylinder" parcalari
    // Unity'nin hazir silindirinden kalma, KATI CapsuleCollider tasiyor: asagi bakinca silah
    // oyuncunun CharacterController'inin icine giriyor, CharacterController kendini disari itiyor,
    // silah kamerayla birlikte gittigi icin itme her karede suruyor (oyuncu kendi kendine kayiyor,
    // tusa basinca da hizlaniyor). Silahlar isinla (Raycast) ates ediyor, collider'a ihtiyaclari yok.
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

    // GameManager buradan cagirir: bu silah artik ekranda ve girdiye tepki veriyor.
    // Animator'a KASITLI olarak dokunmuyoruz - obje hic pasiflesmedigi icin
    // Animator arka planda calismaya devam etti, zaten dogru yerde.
    public virtual void SilahaGec()
    {
        silahAktif = true;
        SetGorunurluk(true);

        // Reload devam ediyorsa, klibin sonuna atla - Animator hic durmadigi
        // icin bu guvenli (calisan bir seyi hizlandiriyoruz, donmus bir seyi degil).
        if (Animatorum.isInitialized)
        {
            var state = Animatorum.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("MermiDegistirme") && state.normalizedTime < 1f)
            {
                Animatorum.Play("MermiDegistirme", 0, 0.999f);
            }
        }

        SarjorDoldurupYazdırma("NormalYaz");
    }

    // GameManager buradan cagirir: bu silah artik ekranda degil, girdiyi yok sayar.
    // Animator CALISMAYA DEVAM EDER - reload yarida kesilse bile arka planda biter.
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

    protected virtual void Update()
    {
        if (!silahAktif) return;
        bool durdu = GameManager.isGamePaused;
        // Bomba atilirken silah inik: ates ve sarjor degistirme yok (kutu alma / iyilestirme surer).
        bool elMesgul = BombaAtici.Mesgul;

        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı && !durdu && !elMesgul)
        {
            if (kalanMermi > 0 && sarjorMermi > 0)
            {
                AtesEt();
                SarjorDoldurupYazdırma("NormalYaz");
                AtesSonrasi();
                GeriTep();
                ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;
            }
            else if (otomatikSarjor && toplamMermi > 0)
            {
                SarjorDegistirBaslat();
            }
            else if (Input.GetKeyDown(KeyCode.Mouse0))
            {
                // Eskiden tus basili tutuldukca her karede bastan caliyordu.
                bosSesi.Play();
            }
        }

        if (Input.GetKeyDown(KeyCode.R) && atesEdebilirMi && !durdu && !elMesgul)
        {
            SarjorDegistirBaslat();
        }

        if (Input.GetKeyDown(KeyCode.E) && !durdu)
        {
            if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out RaycastHit hit, 5))
            {
                // E ile bakip alma ve uzerine yuruyerek alma AYNI kodu kullanir.
                KutuTemasi(hit.collider);
            }
        }

        if (Input.GetKeyDown(KeyCode.Y) && !durdu)
        {
            // Iyilestirme miktari asamadan (StageData.saglikKitiOrani); kit yoksa / cubuk doluysa hata sesi.
            if (!gameManager.SaglikKitiKullan())
            {
                audioManager.ErrorSound();
            }
        }

        EkGirdi(durdu);
    }

    // Silaha ozel her-kare isleri (sekme toparlanmasi, durbun...).
    protected virtual void EkGirdi(bool durdu) { }

    // --- Geri tepme ---

    // Her basarili atistan sonra: kameraya nisan kalkisi + darbe, silah + kollara gorsel vurus.
    void GeriTep()
    {
        GeriTepme t = Tepme;
        if (t == null) return;
        // Atis araligindan biraz uzun ara verilmediyse ayni seri (taramalinin deseni bununla ilerler).
        seriNo = Time.time - sonAtisZamani <= dısarıdaAtesSıklıgı * 1.6f + 0.05f ? seriNo + 1 : 0;
        sonAtisZamani = Time.time;

        Vector2 kalkis = TepmeYonu(seriNo, t);
        if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.Tep(kalkis.x, kalkis.y, t.toparlanma, t.darbe, t.darbeYatma);

        tabanOteleme = sonOteleme;
        tabanDonme = sonDonme;
        atisYan = Random.Range(-t.yanAci, t.yanAci);
        atisYatma = Random.Range(-t.yatma, t.yatma);
        tepmeBaslangic = Time.time;
        birikim = Mathf.Min(1f, birikim + t.birikimArtisi);
    }

    // Bu atisin kamera kalkisi (x: yukari, y: saga; derece). Taramali kendi desenini verir.
    protected virtual Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        return new Vector2(t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele), Random.Range(-t.yatay, t.yatay));
    }

    // Animator'dan sonra: silah + kollarin ortak kokunu dinlenme pozuna gore tasir / dondurur (sert govde):
    // once omuza dogru geri vurus, donme merkezi etrafinda namlu kalkisi, sonra asmasiz yumusak donus.
    protected virtual void LateUpdate()
    {
        GeriTepme t = Tepme;
        if (t == null || tepmeKoku == null) return;
        float dt = Time.deltaTime;
        if (birikim > 0f && Time.time - sonAtisZamani > dısarıdaAtesSıklıgı * 1.5f) birikim = Mathf.Max(0f, birikim - dt * 3f);
        if (tepmeBaslangic < 0f && birikim <= 0f) return;

        if (tepmeBaslangic >= 0f)
        {
            float gecen = Time.time - tepmeBaslangic;
            float ta = Mathf.Max(0.005f, t.vurusSuresi);
            float tau = Mathf.Max(0.005f, t.oturmaSuresi / 6f);
            sonOteleme = TepmeZarfi.Deger(gecen, ta * 0.7f, tau * 0.8f, tabanOteleme);
            sonDonme = TepmeZarfi.Deger(gecen, ta, tau, tabanDonme);
            // Zarf ~binde bire inince birak.
            if (gecen > ta + 9.5f * tau)
            {
                sonOteleme = sonDonme = 0f;
                tepmeBaslangic = -1f;
            }
        }

        float b = birikim * birikim * (3f - 2f * birikim);
        // Kamera uzayinda: burun yukari = -x donusu.
        Quaternion q = Quaternion.Euler(-(t.aci * sonDonme + t.birikimAci * b), atisYan * sonDonme, atisYatma * sonDonme);
        Vector3 oteleme = new Vector3(0f, t.yukari * sonOteleme, -(t.geri * sonOteleme + t.birikimGeri * b));
        tepmeKoku.localPosition = t.merkez + q * (kokKonum - t.merkez) + oteleme;
        tepmeKoku.localRotation = q * kokDonus;
    }

    // --- Namlu efekti, iz mermisi ---

    // Eski kucuk ates bulutu (AtesParticle) yerine: alev + kivilcim + duman + isik (Resources/Efektler/NamluAlevi).
    void NamluHazirla()
    {
        if (AtesParticle == null) return;
        var kalip = Resources.Load<NamluEfekti>("Efektler/NamluAlevi");
        if (kalip == null) return;
        namlu = Instantiate(kalip, AtesParticle.transform);
        namlu.name = "NamluAlevi";
        namlu.transform.localPosition = Vector3.zero;
        float olcek = Mathf.Max(0.0001f, Mathf.Abs(AtesParticle.transform.lossyScale.x));
        float boy = Tepme != null ? Tepme.namluBoyu : 1f;
        namlu.transform.localScale = Vector3.one * (boy / olcek);
        foreach (Transform c in namlu.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = AtesParticle.gameObject.layer;
    }

    // Namludan hedefe iz mermisi (GeriTepme.izAraligi'nda bir).
    protected void IzCiz(Vector3 hedef)
    {
        GeriTepme t = Tepme;
        if (t == null || t.izAraligi <= 0) return;
        if (++izSayaci % t.izAraligi != 0) return;
        Vector3 bas = AtesParticle != null ? AtesParticle.transform.position : benimCam.transform.position;
        SilahEfektleri.Iz(bas, hedef);
    }

    // Basarili bir atistan hemen sonra (kovan, ekran sarsintisi...).
    protected virtual void AtesSonrasi() { }

    public abstract void AtesEt();

    protected void SarjorDegistirBaslat()
    {
        if (kalanMermi < sarjorMermi && toplamMermi > 0 && !SarjorDegisiyor)
        {
            Animatorum.Play("MermiDegistirme");
            atesEdebilirMi = false;
        }
    }

    // Sarjor animasyonu hala oynuyor mu. Magnum'un klibinde atesin kilidini acan event (SarjorSoundForMagnum) mermiyi
    // dolduran event'ten (SarjorSound) ONCE geliyor: ates tusu basili tutulursa otomatik sarjor o arada animasyonu bastan
    // baslatiyor, dolum event'ine hic gelinemiyordu (sonsuz sarjor dongusu). Animasyon bitmeden yeniden baslatilmaz.
    protected bool SarjorDegisiyor
    {
        get
        {
            if (Animatorum == null || !Animatorum.isInitialized) return false;
            AnimatorStateInfo simdi = Animatorum.GetCurrentAnimatorStateInfo(0);
            if (simdi.IsName("MermiDegistirme") && simdi.normalizedTime < 1f) return true;
            return Animatorum.IsInTransition(0) && Animatorum.GetNextAnimatorStateInfo(0).IsName("MermiDegistirme");
        }
    }

    // Artik Unity'nin kendi OnTriggerEnter'i degil - Capsule'daki
    // PickupYonlendirici bu silah AKTIFKEN buraya havale ediyor.
    public void KutuTemasi(Collider other)
    {
        // GetComponentInParent - script/tag Collider'in kendi objesinde mi,
        // ust objede mi oldugu onemli degil.
        MermiKutusu kutu = other.GetComponentInParent<MermiKutusu>();
        if (kutu != null)
        {
            MermiAlmaSesi.Play();
            gameManager.MermiEkle(kutu.Olusan_Silah, kutu.Olusan_Mermisi);
            mermiPoint.NoktaSil(kutu.noktasi);
            Topla(kutu.gameObject);
            return;
        }

        if (other.GetComponentInParent<Health>() != null || other.CompareTag("Saglık"))
        {
            // Tasima siniri doluysa kutu yerde kalir (sonra alinir).
            if (Kaynaklar.Al(Kaynaklar.Saglik) >= gameManager.azamiSaglikKiti) return;
            MermiAlmaSesi.Play();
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

        // Atilmis bomba da "Granate" etiketli (Granate scripti var) - o yerden alinan kutu degil.
        if (other.CompareTag("Granate") && other.GetComponentInParent<Granate>() == null)
        {
            if (Kaynaklar.Al(Kaynaklar.Bomba) >= gameManager.azamiBomba) return;
            MermiAlmaSesi.Play();
            gameManager.GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, 1).ToString();
            granatePoint.GranateBoxtaken = false;
            Topla(other.gameObject);
        }
    }

    // Destroy kare sonunda isler; ayni karede ayni kutuya hem OnTriggerEnter hem
    // PickupYonlendirici taramasi ulasirsa ikinci kez sayilmasin diye hemen pasifle.
    static void Topla(GameObject obje)
    {
        obje.SetActive(false);
        Destroy(obje);
    }

    // Sarjor disindaki yedek mermi (mermi kutusu secimi icin).
    public int YedekMermi => toplamMermi;

    // GameManager.MermiEkle buradan cagirir - bu silah elde olmasa bile. azami: yedek ust siniri (fazlasi alinmaz).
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

    // Sarjordaki eksigi yedekten tamamlar. Eski hesapta iki hata vardi:
    // oyun basinda yedek sarjorden azsa mermi CIFTLENIYORDU, sarjor doluyken
    // tekrar cagrilinca ("MermiYok" dali) bir sarjorluk mermi SILINIYORDU.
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

    // Eski cagrilar ("MermiVar", "MermiYok", "NormalYaz") calismaya devam etsin diye imza ayni.
    public void SarjorDoldurupYazdırma(string tur)
    {
        if (tur == "MermiVar" || tur == "MermiYok") SarjorDoldur();
        if (silahAktif) YaziGuncelle();
    }

    void YaziGuncelle()
    {
        ToplamMermi.text = toplamMermi.ToString();
        KalanMermi.text = kalanMermi.ToString();
    }

    // Sarjor degistirme animasyonunun sonundaki Animation Event.
    public virtual void SarjorSound()
    {
        if (SarjorSonundaKilidiAc) atesEdebilirMi = true;

        // Ses sadece aktif silahtan calsin - mermi sayimi arka planda da islesin.
        if (silahAktif && !sarjorSesi.isPlaying)
        {
            sarjorSesi.Play();
        }

        SarjorDoldurupYazdırma("MermiVar");
    }

    // Magnum'da atesin kilidini ayri bir event (SarjorSoundForMagnum) aciyor.
    protected virtual bool SarjorSonundaKilidiAc => true;

    // --- Atis yardimcilari ---

    // Ates efektleri + mermi dusumu. animasyon: "AtesEt" klibi oynatilsin mi.
    protected void AtesBaslat(bool animasyon)
    {
        if (namlu != null) namlu.Oynat(benimCam.transform.rotation);
        else AtesParticle.Play();
        silahSesi.Play();
        if (animasyon) Animatorum.Play("AtesEt");
        kalanMermi--;
    }

    protected Vector3 SapmaliYon(float sapmaAcisi)
    {
        Transform cam = benimCam.transform;
        Vector3 yon = Quaternion.AngleAxis(Random.Range(-sapmaAcisi, sapmaAcisi), cam.up) * cam.forward;
        return Quaternion.AngleAxis(Random.Range(-sapmaAcisi, sapmaAcisi), cam.right) * yon;
    }

    // Tek mermilik atis: isabet + bos kovan (havaya atista da cikar).
    protected void TekAtis(Vector3 yon)
    {
        Vector3 kaynak = benimCam.transform.position;
        // Tetikleyici (trigger) hacimlere (savunma noktasi, kutular...) carpmasin: eskiden mermi
        // izi/kan bu gorunmez hacimlerin yuzeyinde, havada olusabiliyordu.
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
        if (Olu_Kovan_Prefab == null || nokta == null) return;
        Instantiate(Olu_Kovan_Prefab, nokta.transform.position, Quaternion.LookRotation(yon));
    }

    // kaynak/yon: merminin cikis noktasi ve yonu (zombinin gorunen govdesini bulmak icin).
    protected void IsabetIsle(RaycastHit hit, Vector3 kaynak, Vector3 yon)
    {
        Quaternion yuzey = Quaternion.LookRotation(hit.normal);

        if (hit.transform.CompareTag("Dusman"))
        {
            Dusman dusman = hit.transform.GetComponent<Dusman>();

            // Zombinin tek carpistiricisi bir kapsul; hit.point govdenin birkac on cm disinda
            // kaliyordu. Kan efektini gorunen govdenin ustune koyup en yakin kemige bagliyoruz,
            // boylece zombi yururken/olurken kan da onunla gider. Bulunamazsa eski noktaya duser.
            Vector3 kanNoktasi = hit.point;
            Quaternion kanDonus = yuzey;
            Transform kanEbeveyni = hit.transform;
            if (dusman != null &&
                DusmanYuzeyi.Bul(dusman.gameObject, kaynak, yon, Mathf.Max(0f, hit.distance - 0.1f), hit.distance + 2.5f,
                                 out Vector3 govdeNoktasi, out Vector3 govdeNormali, out Transform kemik))
            {
                kanNoktasi = govdeNoktasi;
                kanDonus = Quaternion.LookRotation(govdeNormali);
                kanEbeveyni = kemik;
            }
            EfektHavuzu.Oynat(KanEfekct, kanNoktasi, kanDonus, 0.7f, kanEbeveyni);
            YuzeySesi.MermiIsabeti(hit, true);

            if (dusman != null && !dusman.OlduMu)
            {
                bool kafa = hit.point.y >= hit.collider.bounds.max.y - kafaBolgesi;
                dusman.EnemyHeal(kafa ? power * kafaCarpani : power);
                DusmanaIsabet?.Invoke(kafa, dusman.OlduMu);
            }
            return;
        }

        if (hit.transform.CompareTag("DevrilenObje"))
        {
            Rigidbody rb = hit.rigidbody;
            if (rb != null) rb.AddForce(-hit.normal * 2f, ForceMode.Impulse);
        }

        // Yuzeye gore kivilcim / toz / moloz + kalici kursun izi (Resources/Efektler yoksa silahin kendi efekti).
        SilahEfektleri.IsabetOynat(hit, yuzey, Mermiİzi, Tepme != null ? Tepme.izBoyu : 0.3f);
        YuzeySesi.MermiIsabeti(hit, false);
    }
}
