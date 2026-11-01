using TMPro;
using UnityEngine;

// dört silahın ortak kodu
public abstract class SilahTemel : MonoBehaviour
{
    public static event System.Action<bool, bool> DusmanaIsabet;
    // her tetik çekişinde (yankı kaydı dinliyor)
    public static event System.Action<SilahTemel> AtesEdildi;
    public static event System.Action<SilahTemel> SarjorBasladi;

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

    NamluEfekti namlu;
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

    protected virtual void Start()
    {
        SilahColliderleriniKapat();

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
                KutuTemasi(hit.collider);
            }
        }

        if (Input.GetKeyDown(KeyCode.Y) && !durdu)
        {
            if (!gameManager.SaglikKitiKullan())
            {
                audioManager.ErrorSound();
            }
        }

        EkGirdi(durdu);
    }

    protected virtual void EkGirdi(bool durdu) { }

    void GeriTep()
    {
        GeriTepme t = Tepme;
        if (t == null) return;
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

    protected virtual Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        return new Vector2(t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele), Random.Range(-t.yatay, t.yatay));
    }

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
            if (gecen > ta + 9.5f * tau)
            {
                sonOteleme = sonDonme = 0f;
                tepmeBaslangic = -1f;
            }
        }

        float b = birikim * birikim * (3f - 2f * birikim);
        Quaternion q = Quaternion.Euler(-(t.aci * sonDonme + t.birikimAci * b), atisYan * sonDonme, atisYatma * sonDonme);
        Vector3 oteleme = new Vector3(0f, t.yukari * sonOteleme, -(t.geri * sonOteleme + t.birikimGeri * b));
        tepmeKoku.localPosition = t.merkez + q * (kokKonum - t.merkez) + oteleme;
        tepmeKoku.localRotation = q * kokDonus;
    }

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

    protected void IzCiz(Vector3 hedef)
    {
        GeriTepme t = Tepme;
        if (t == null || t.izAraligi <= 0) return;
        if (++izSayaci % t.izAraligi != 0) return;
        Vector3 bas = AtesParticle != null ? AtesParticle.transform.position : benimCam.transform.position;
        SilahEfektleri.Iz(bas, hedef);
    }

    protected virtual void AtesSonrasi() { }

    public abstract void AtesEt();

    protected void SarjorDegistirBaslat()
    {
        if (kalanMermi < sarjorMermi && toplamMermi > 0 && !SarjorDegisiyor)
        {
            Animatorum.Play("MermiDegistirme");
            atesEdebilirMi = false;
            SarjorBasladi?.Invoke(this);
        }
    }

    // magnumda sonsuz şarjör hatası vardı, animasyon bitmeden tekrar başlatma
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

    // kutu alma, PickupYonlendirici buraya yönlendiriyor
    public void KutuTemasi(Collider other)
    {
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

        if (other.CompareTag("Granate") && other.GetComponentInParent<Granate>() == null)
        {
            if (Kaynaklar.Al(Kaynaklar.Bomba) >= gameManager.azamiBomba) return;
            MermiAlmaSesi.Play();
            gameManager.GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, 1).ToString();
            granatePoint.GranateBoxtaken = false;
            Topla(other.gameObject);
        }
    }

    static void Topla(GameObject obje)
    {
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

    void YaziGuncelle()
    {
        ToplamMermi.text = toplamMermi.ToString();
        KalanMermi.text = kalanMermi.ToString();
    }

    public virtual void SarjorSound()
    {
        if (SarjorSonundaKilidiAc) atesEdebilirMi = true;

        if (silahAktif && !sarjorSesi.isPlaying)
        {
            sarjorSesi.Play();
        }

        SarjorDoldurupYazdırma("MermiVar");
    }

    protected virtual bool SarjorSonundaKilidiAc => true;

    protected void AtesBaslat(bool animasyon)
    {
        if (namlu != null) namlu.Oynat(benimCam.transform.rotation);
        else AtesParticle.Play();
        silahSesi.Play();
        if (animasyon) Animatorum.Play("AtesEt");
        kalanMermi--;
        AtesEdildi?.Invoke(this);
    }

    protected Vector3 SapmaliYon(float sapmaAcisi)
    {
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
        if (Olu_Kovan_Prefab == null || nokta == null) return;
        Instantiate(Olu_Kovan_Prefab, nokta.transform.position, Quaternion.LookRotation(yon));
    }

    protected void IsabetIsle(RaycastHit hit, Vector3 kaynak, Vector3 yon)
    {
        Quaternion yuzey = Quaternion.LookRotation(hit.normal);

        if (hit.transform.CompareTag("Dusman"))
        {
            Dusman dusman = hit.transform.GetComponent<Dusman>();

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

        SilahEfektleri.IsabetOynat(hit, yuzey, Mermiİzi, Tepme != null ? Tepme.izBoyu : 0.3f);
        YuzeySesi.MermiIsabeti(hit, false);
    }
}
