using UnityEngine;

// şehir: hep akşam, hep yağmur; ara sıra şimşek çakar, gök gürler.
// 02.12 kış (kullanıcı: "yağmurlu havayı kış havasına çevir, etrafı da ona uygun yap"): kis açıkken yağmur yerine kar yağar
// (KarTaneleri), ıslak yol yerine her yukarı bakan yüzey karla örtülür (KisMalzemeleri + Karantina/Karli Lit), şimşek yerine ara ara
// tipi hamlesi ve ufukta trafo / hat arkı parlaması (boss ve karartma da bunu çaktırır), yağmur sesi yerine rüzgâr. kis kapatılırsa eski yağmur
[DefaultExecutionOrder(100)]
public class YagmurluHava : MonoBehaviour
{
    public static YagmurluHava Aktif { get; private set; }
    public static bool KisAktif => Aktif != null && Aktif.kis;

    [Header("Kis (02.12)")]
    [Tooltip("Acikken yagmur yerine kar, islak yol yerine kar ortusu, simsek yerine tipi + uzak hat arki.")]
    // 03.12: kullanıcı Şehir'in yağmurlu kalmasını istedi; kış sistemi karlı harita (bölüm 3, yakında) için bekliyor
    public bool kis = false;
    [Tooltip("Kar yagisi yogunlugu (Grafik Kalitesi dusukse azalir).")]
    public float karYogunlugu = 1f;
    [Range(0f, 1f)] public float karOrtusu = 1f;
    public Color karRengi = new Color(0.78f, 0.82f, 0.89f);
    public Color karIsikRengi = new Color(0.6f, 0.68f, 0.82f);
    public float karIsikYogunlugu = 0.5f;
    public Color karOrtamRengi = new Color(0.5f, 0.56f, 0.68f);
    public Color karSisRengi = new Color(0.24f, 0.27f, 0.32f);
    public float karSisYogunlugu = 0.024f;
    public Vector2 karRuzgari = new Vector2(-1.1f, 0.35f);
    [Tooltip("Iki tipi hamlesi arasi (sn).")]
    public Vector2 tipiAraligi = new Vector2(28f, 60f);
    [Tooltip("Ufukta iki hat arki parlamasi arasi (sn); karartmada sik.")]
    public Vector2 arkAraligi = new Vector2(70f, 140f);
    public float karLambaCarpani = 1.15f;
    [Range(0f, 1f)] public float ruzgarSes = 0.85f;

    [Header("Saat")]
    [Tooltip("Saat burada durur. 19.6'dan sonrasi gunes ufkun altinda kalir, gunduz hic gelmez.")]
    [Range(19.6f, 23.5f)] public float saat = 20.4f;
    [Tooltip("Zombilerin gece gucu (0 gunduz, 1 tam gece). Eski gun dongusunde ortalama ~0.5 idi; denge degismesin.")]
    [Range(0f, 1f)] public float zombiGeceEtkisi = 0.5f;

    [Header("Isik ve sis (gece ayarlarinin yerine gecer)")]
    public Color isikRengi = new Color(0.52f, 0.6f, 0.74f);
    public float isikYogunlugu = 0.45f;
    public Color ortamRengi = new Color(0.47f, 0.53f, 0.67f);
    public Color sisRengi = new Color(0.15f, 0.175f, 0.22f);
    public float sisYogunlugu = 0.02f;
    [Tooltip("Karantina/Gokyuzu Yagmur malzemesi.")]
    public Material gokyuzu;

    [Header("Yagmur")]
    [Tooltip("Saniyede damla (Grafik Kalitesi dusukse azalir).")]
    // 16.11: kullanici "yagmuru azalt" -> 3200 -> 1900 damla, daha saydam, sicrama 240 -> 140, ses 0.45 -> 0.35 (sahnede de ayni)
    public float damlaSayisi = 1900f;
    public Color damlaRengi = new Color(0.62f, 0.7f, 0.84f, 0.24f);
    [Tooltip("Ruzgarin yatay itisi (x, z) m/sn.")]
    public Vector2 ruzgar = new Vector2(-1.6f, 0.5f);
    [Tooltip("Saniyede kamera cevresinde yere carpan damla halkasi.")]
    public float sicramaSayisi = 140f;
    [Tooltip("Sokak lambalari yagmurda biraz daha guclu (islak yerde isik golu).")]
    public float lambaCarpani = 1.35f;

    [Header("Islak zemin")]
    [Tooltip("Islak yollar yagmurlu gogu yansitir (bir kez cekilen gok yansimasi).")]
    public float yansimaGucu = 1f;
    public Transform[] islakKokler = new Transform[0];
    public Material[] kuruMalzemeler = new Material[0];
    public Material[] islakMalzemeler = new Material[0];

    [Header("Simsek")]
    [Tooltip("Iki simsek arasi (sn).")]
    public Vector2 simsekAraligi = new Vector2(16f, 40f);
    public float simsekGucu = 1.7f;
    public AudioClip[] gokGurultusu = new AudioClip[0];
    [Range(0f, 1f)] public float gokGurultusuSes = 0.8f;

    [Header("Ses")]
    public AudioClip yagmurSesi;
    [Range(0f, 1f)] public float yagmurSes = 0.35f;

    GeceGunduzSistemi gun;
    ReflectionProbe gokYansima;
    int yansimaKare;
    YagmurDamlalari damla;
    ParticleSystem sicrama;
    Material sicramaMat;
    Texture2D halka;
    AudioSource yagmurKaynak;
    bool girisTi = true;
    float an, sicramaBirikimi, kalite = 1f;
    float sonrakiSimsek, simsekAni = -100f, simsekGuc, simsek, gurultuAni = -1f, gurultuSesi;
    bool simsekYakin;
    Vector3 simsekYonu = Vector3.up;
    int maske;

    static readonly int SimsekId = Shader.PropertyToID("_Simsek");
    static readonly int SimsekYonId = Shader.PropertyToID("_SimsekYonu");
    static readonly int ExposureId = Shader.PropertyToID("_Exposure");

    void Awake()
    {
        Aktif = this;
        // kış: ışık, sis, rüzgâr, gök ve şimşek aralığı kış değerlerine (gece-gündüz sistemine geçmeden önce)
        if (kis) KisDegerleri();
        gun = GetComponent<GeceGunduzSistemi>();
        if (gun == null) gun = FindObjectOfType<GeceGunduzSistemi>();
        if (gun != null)
        {
            // gece-gündüz sistemi yine çalışıyor (lambalar, fener, giriş ona bakıyor), sadece saat akşamda duruyor
            gun.baslangicSaati = saat;
            gun.saatDursun = true;
            gun.zombiGecesi = zombiGeceEtkisi;
            gun.geceIsigiRengi = isikRengi;
            gun.geceYogunluk = isikYogunlugu;
            gun.geceAmbient = ortamRengi;
            gun.geceFog = sisRengi;
            gun.geceFogYog = sisYogunlugu;
            if (gokyuzu != null) gun.aksamSkybox = gokyuzu;
            gun.aksamParlaklik = 1f;
        }
        // yağmurda / karda cırcır böceği ötmez; kışın rüzgâr tek başına kalır, biraz kabarır
        var ortam = FindObjectOfType<OrtamSesleri>();
        if (ortam != null)
        {
            ortam.bocekSes = 0f;
            if (kis)
            {
                ortam.geceRuzgarSes = Mathf.Max(ortam.geceRuzgarSes, ruzgarSes);
                ortam.gunduzRuzgarSes = Mathf.Max(ortam.gunduzRuzgarSes, ruzgarSes);
            }
        }
        // yağmur / kar külü yere indirir
        foreach (ParticleSystem p in FindObjectsOfType<ParticleSystem>(true))
            if (p.name == "Kul_Zerrecikleri") p.gameObject.SetActive(false);
        // lambalar Start'ta tam güçlerini okuyor, ondan önce. 24.11: projektörlere (160) binmesin, trafo tepesi patlıyordu
        float lc = kis ? karLambaCarpani : lambaCarpani;
        foreach (SokakLambasi s in FindObjectsOfType<SokakLambasi>())
        {
            if (s.Projektor) continue;
            foreach (Light l in s.isiklar)
                if (l != null) l.intensity *= lc;
        }

        int seviye = QualitySettings.GetQualityLevel(), adet = Mathf.Max(1, QualitySettings.names.Length - 1);
        kalite = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(seviye / (float)adet));
        maske = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9));

        // eski gece yansıması ıslak yolu kar gibi açık gösteriyordu; yağmurlu gök çekilemezse yedek olarak kısık kalsın
        var ou = FindObjectOfType<OrtamIsigiUyumu>();
        if (ou != null) ou.geceYansimaGucu = Mathf.Min(ou.geceYansimaGucu, 0.3f);

        if (kis)
        {
            KarOrtusuUygula();
            kar = KarTaneleri.Kur("Kar", ruzgar, karYogunlugu);
            arkSesleri = new[] { Resources.Load<AudioClip>("Kis/uzak_trafo_1"), Resources.Load<AudioClip>("Kis/uzak_trafo_2") };
            sonrakiTipi = Random.Range(15f, 30f);
            sonrakiSimsek = Random.Range(35f, 70f);
            return;
        }
        Islat();
        YansimaKur();
        YagmurKur();
        SicramaKur();
        if (yagmurSesi != null)
        {
            yagmurKaynak = SesCalar.DonguKaynagi(gameObject, yagmurSesi, yagmurSes, false);
            if (yagmurKaynak != null)
            {
                yagmurKaynak.timeSamples = Random.Range(0, yagmurSesi.samples);
                yagmurKaynak.Play();
            }
        }
        sonrakiSimsek = Random.Range(6f, 14f);
    }

    // ---------------------------------------------------------------- kış
    KarTaneleri kar;
    Material kisGok;
    AudioClip[] arkSesleri = new AudioClip[0];
    float sonrakiTipi, tipiAni = -100f, tipiSure = 1f, tipiTepe, tipi;
    readonly float[] arkZaman = new float[4], arkGuc = new float[4];
    public int KarliCizici { get; private set; }
    public int KarGizlenen { get; private set; }
    public float Tipi => tipi;

    static readonly int KarMiktariId = Shader.PropertyToID("_KarMiktari");

    void KisDegerleri()
    {
        isikRengi = karIsikRengi;
        isikYogunlugu = karIsikYogunlugu;
        ortamRengi = karOrtamRengi;
        sisRengi = karSisRengi;
        sisYogunlugu = karSisYogunlugu;
        ruzgar = karRuzgari;
        // periyodik çakım artık ufukta hat arkı: seyrek
        simsekAraligi = arkAraligi;
        if (gokyuzu != null)
        {
            // kar yüklü alçak bulut, altından şehrin sodyum ışığı vurur; çakım ufukta soğuk beyaz
            kisGok = new Material(gokyuzu) { name = "Gokyuzu_Kar" };
            kisGok.SetColor("_UstRenk", new Color(0.1f, 0.105f, 0.125f));
            kisGok.SetColor("_UfukRenk", new Color(0.26f, 0.27f, 0.3f));
            kisGok.SetColor("_BulutAcik", new Color(0.32f, 0.32f, 0.35f));
            kisGok.SetColor("_BulutKoyu", new Color(0.12f, 0.125f, 0.14f));
            kisGok.SetColor("_AksamRengi", new Color(0.34f, 0.2f, 0.12f));
            kisGok.SetFloat("_AksamGucu", 0.7f);
            kisGok.SetFloat("_BulutHizi", 0.006f);
            kisGok.SetFloat("_BulutOlcek", 0.9f);
            kisGok.SetFloat("_SisUyumu", 0.8f);
            kisGok.SetColor("_SimsekRengi", new Color(0.6f, 0.78f, 0.84f));
            gokyuzu = kisGok;
        }
    }

    // ortam malzemeleri karlı kopyalarıyla değişir (yalnız Şehir'in ortam kökleri; oyuncu, silah, kovan, zombi değişmez)
    void KarOrtusuUygula()
    {
        var h = KisMalzemeleri.Al();
        if (h == null) { Debug.LogWarning("Kis malzemeleri yok: Oyun > Sehir Haritasi > Kis malzemelerini kur"); return; }
        var es = new System.Collections.Generic.Dictionary<Material, Material>();
        int n = Mathf.Min(h.kaynak.Length, h.karli.Length);
        for (int i = 0; i < n; i++) if (h.kaynak[i] != null && h.karli[i] != null) es[h.kaynak[i]] = h.karli[i];
        var gizle = new System.Collections.Generic.HashSet<Material>(h.gizle);
        foreach (GameObject kok in gameObject.scene.GetRootGameObjects())
        {
            if (System.Array.IndexOf(h.kokler, kok.name) < 0) continue;
            foreach (MeshRenderer r in kok.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool degisti = false, gizli = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    if (gizle.Contains(ms[i])) gizli = true;
                    else if (es.TryGetValue(ms[i], out Material k)) { ms[i] = k; degisti = true; }
                }
                if (gizli) { r.enabled = false; KarGizlenen++; continue; }
                if (degisti) { r.sharedMaterials = ms; KarliCizici++; }
            }
        }
        if (h.gurultu != null) Shader.SetGlobalTexture("_KarGurultu", h.gurultu);
        Shader.SetGlobalFloat(KarMiktariId, karOrtusu);
        Shader.SetGlobalVector("_KarRengi", karRengi);
        // eşik / yumuşaklık (normal.y), büyük leke 1/9 m, ince doku 1/0.8 m; dik yüzey kırağısı, kar pürüzsüzlüğü, kenar yumuşaklığı
        Shader.SetGlobalVector("_KarAyar", new Vector4(0.38f, 0.3f, 0.11f, 1.25f));
        Shader.SetGlobalVector("_KarAyar2", new Vector4(0.06f, 0.3f, 0.12f, 0f));
    }

    // tipi hamlesi: rüzgâr kabarır, kar yatar ve sıklaşır, görüş kısalır (ara ara kendiliğinden; dışarıdan da başlatılabilir)
    public void TipiBaslat(float guc, float sure)
    {
        if (!kis) return;
        tipiAni = an;
        tipiSure = sure;
        tipiTepe = Mathf.Clamp01(guc);
    }

    void TipiGuncelle(bool giris)
    {
        if (!giris && an >= sonrakiTipi)
        {
            TipiBaslat(Random.Range(0.55f, 1f), Random.Range(5f, 9f));
            sonrakiTipi = an + tipiSure + Random.Range(tipiAraligi.x, tipiAraligi.y);
        }
        float d = an - tipiAni;
        float zarf = d < 0f || d > tipiSure ? 0f : Mathf.SmoothStep(0f, 1f, d / 1.6f) * Mathf.SmoothStep(0f, 1f, (tipiSure - d) / 2.6f);
        // karartmada (sık çakım) tipi de hiç tam dinmez
        tipi = Mathf.Max(zarf * tipiTepe, sikSimsek ? 0.3f : 0f);
    }

    // hat arkı: birkaç hızlı çakım (ark atlar), sonra kısa, sönük soğuk kor
    float ArkParlamasi(float d)
    {
        if (d < 0f || d > 1.3f) return 0f;
        float f = 0f;
        for (int i = 0; i < arkZaman.Length; i++)
            if (d >= arkZaman[i] && d < arkZaman[i] + 0.045f) f = Mathf.Max(f, arkGuc[i]);
        float son = arkZaman[arkZaman.Length - 1];
        if (d > son) f = Mathf.Max(f, 0.28f * Mathf.Exp(-(d - son) / 0.22f));
        return f;
    }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        if (sicramaMat != null) Destroy(sicramaMat);
        if (halka != null) Destroy(halka);
        if (damla != null) Destroy(damla.gameObject);
        if (sicrama != null) Destroy(sicrama.gameObject);
        if (gokYansima != null) Destroy(gokYansima.gameObject);
        if (kar != null) Destroy(kar.gameObject);
        if (kisGok != null) Destroy(kisGok);
        // başka sahnede karlı malzeme kalmasın
        Shader.SetGlobalFloat(KarMiktariId, 0f);
        OrtamSesleri.TipiCarpani = 1f;
    }

    // yollar ıslak: aynı yolun parlak ve koyu kopyası
    void Islat()
    {
        int n = Mathf.Min(kuruMalzemeler.Length, islakMalzemeler.Length);
        if (n == 0) return;
        foreach (Transform k in islakKokler)
        {
            if (k == null) continue;
            foreach (Renderer r in k.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool degisti = false;
                for (int i = 0; i < ms.Length; i++)
                    for (int j = 0; j < n; j++)
                        if (ms[i] != null && ms[i] == kuruMalzemeler[j] && islakMalzemeler[j] != null)
                        {
                            ms[i] = islakMalzemeler[j];
                            degisti = true;
                            break;
                        }
                if (degisti) r.sharedMaterials = ms;
            }
        }
    }

    // sadece göğü gören yansıma: ıslak yol karanlık göğü yansıtsın
    void YansimaKur()
    {
        var g = new GameObject("Yagmur_GokYansimasi");
        gokYansima = g.AddComponent<ReflectionProbe>();
        gokYansima.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        gokYansima.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        gokYansima.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
        gokYansima.resolution = 64;
        gokYansima.size = new Vector3(4000f, 1200f, 4000f);
        gokYansima.cullingMask = 0;
        gokYansima.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
        gokYansima.hdr = true;
        gokYansima.intensity = yansimaGucu;
    }

    // damlalar dünyada düşer, kaynak kameranın üstünde gezer (YagmurDamlalari: yakın yoğun + uzak perde, çatıya çarpar)
    void YagmurKur()
    {
        // eski alan 3200'e göre ayarlıydı: yoğunluk çarpanı
        damla = YagmurDamlalari.Kur("Yagmur", ruzgar, damlaSayisi / 3200f, new Color(damlaRengi.r, damlaRengi.g, damlaRengi.b));
    }

    // yere düşen damla: yerde açılıp sönen küçük halka
    void SicramaKur()
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/namlu_duman_Saydam");
        if (kaynak == null) return;
        halka = HalkaDokusu(64);
        sicramaMat = new Material(kaynak);
        Renk(sicramaMat, Color.white);
        if (sicramaMat.HasProperty("_BaseMap")) sicramaMat.SetTexture("_BaseMap", halka);
        if (sicramaMat.HasProperty("_MainTex")) sicramaMat.SetTexture("_MainTex", halka);
        if (sicramaMat.HasProperty("_EmissionMap")) sicramaMat.SetTexture("_EmissionMap", halka);

        var g = new GameObject("Yagmur_Sicrama");
        sicrama = g.AddComponent<ParticleSystem>();
        sicrama.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = sicrama.main;
        ana.loop = true;
        ana.startLifetime = 0.3f;
        ana.startSpeed = 0f;
        ana.startSize = 0.12f;
        ana.startColor = new Color(0.7f, 0.76f, 0.85f, 0.4f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 800;
        ana.playOnAwake = false;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var e = sicrama.emission;
        e.enabled = false;
        var sh = sicrama.shape;
        sh.enabled = false;
        var boy = sicrama.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1f));
        var renk = sicrama.colorOverLifetime;
        renk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
        renk.color = gr;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = sicramaMat;
        r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        sicrama.Play();
    }

    static Texture2D HalkaDokusu(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "YagmurHalka" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.11f, 2f)) + 0.35f * Mathf.Exp(-r * r / 0.04f);
                byte b = (byte)(Mathf.Clamp01(a) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, b);
            }
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    static void Renk(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    Transform Kamera()
    {
        // son mermi kamerası hedefe uçarken yağmur onun çevresinde
        var sk = SonVurusKamerasi.Kamera;
        if (sk != null && sk.isActiveAndEnabled) return sk.transform;
        var gm = GameManager.Instance;
        if (gm != null && gm.benimCam != null && gm.benimCam.gameObject.activeInHierarchy) return gm.benimCam.transform;
        Camera c = Camera.main;
        return c != null ? c.transform : null;
    }

    void Update()
    {
        // ağır çekimde (boss girişi) de gerçek hızda, duraklatınca durur
        float dt = Time.timeScale > 0.001f ? Time.deltaTime / Time.timeScale : 0f;
        an += dt;

        if (gurultuAni > 0f && an >= gurultuAni)
        {
            gurultuAni = -1f;
            // kışta gök gürültüsü yok: uzak trafonun patlayıp çıtırdaması; boss girişinde yalnız bossun kendi çaktırdığı gürler
            AudioClip[] sesler = kis ? arkSesleri : gokGurultusu;
            if (sesler.Length > 0 && (!SesKapisi.Kapali || gurultuGiriste))
            {
                AudioClip c = sesler[Random.Range(0, sesler.Length)];
                if (c != null) SesCalar.Cal2B(c, gurultuSesi);
            }
        }

        bool giris = GirisSahnesi.Oynuyor;
        // giriş kendi şimşeklerini çakıyor; bitince hemen değil, biraz sonra
        if (giris) sonrakiSimsek = Mathf.Max(sonrakiSimsek, an + Random.Range(8f, 16f));
        else if (SesKapisi.Kapali) sonrakiSimsek = Mathf.Max(sonrakiSimsek, an + Random.Range(3f, 6f));
        else if (an >= sonrakiSimsek) Cak(Random.Range(0.45f, 1f), Random.value < 0.25f);
        if (kis) TipiGuncelle(giris);

        float d = an - simsekAni;
        simsek = 0f;
        if (kis) simsek = ArkParlamasi(d) * simsekGuc;
        else if (d >= 0f && d < 1.6f)
        {
            // çift çakış: kısa parlama, söner, ikinci uzun çakış
            float f;
            if (d < 0.05f) f = 1f;
            else if (d < 0.11f) f = 0.12f;
            else if (d < 0.19f) f = 0.9f;
            else f = 0.75f * Mathf.Exp(-(d - 0.19f) / 0.22f);
            simsek = f * simsekGuc;
        }
    }

    // karartma dalgasında şimşek sıklaşır: gölgeler bir an görünür (ElektrikSebekesi.Karartma çağırır)
    Vector2 simsekAraligiTaban;
    bool sikSimsek;
    public void SikSimsek(bool ac)
    {
        if (sikSimsek == ac) return;
        sikSimsek = ac;
        if (ac)
        {
            simsekAraligiTaban = simsekAraligi;
            simsekAraligi = new Vector2(4f, 9f);
            sonrakiSimsek = Mathf.Min(sonrakiSimsek, an + Random.Range(2f, 4f));
        }
        else
        {
            simsekAraligi = simsekAraligiTaban;
            sonrakiSimsek = an + Random.Range(simsekAraligi.x, simsekAraligi.y);
        }
    }

    // bu gök gürültüsü boss girişinde mi çaktı (bossun kendi vuruşu): girişten önce çakanın sesi girişte gelmez
    bool gurultuGiriste;

    // dışarıdan da çaktırılabilir (boss yere vurunca)
    public void Cak(float guc, bool yakin)
    {
        simsekAni = an;
        simsekGuc = guc;
        simsekYakin = yakin;
        sonrakiSimsek = an + Random.Range(simsekAraligi.x, simsekAraligi.y);
        float aci = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        simsekYonu = new Vector3(Mathf.Sin(aci), Random.Range(0.35f, 0.8f), Mathf.Cos(aci)).normalized;
        // ışık önce gelir, ses mesafe kadar geç
        gurultuAni = an + (yakin ? Random.Range(0.15f, 0.5f) : Random.Range(1.2f, 3.8f));
        gurultuGiriste = SesKapisi.Kapali;
        gurultuSesi = gokGurultusuSes * (yakin ? 1f : Random.Range(0.5f, 0.8f)) * Mathf.Lerp(0.7f, 1f, guc);
        if (kis)
        {
            // hat arkı ufukta, alçakta çakar; çakım sırası her seferinde başka
            simsekYonu = new Vector3(Mathf.Sin(aci), Random.Range(0.04f, 0.2f), Mathf.Cos(aci)).normalized;
            float t = 0f;
            for (int i = 0; i < arkZaman.Length; i++)
            {
                arkZaman[i] = t;
                arkGuc[i] = i == 0 ? 1f : Random.Range(0.35f, 0.9f);
                t += Random.Range(0.06f, 0.16f);
            }
            gurultuSesi = 0.55f * (yakin ? 1f : Random.Range(0.45f, 0.7f)) * Mathf.Lerp(0.7f, 1f, guc);
        }
    }

    void LateUpdate()
    {
        bool giris = GirisSahnesi.Oynuyor;
        Transform kam = giris ? null : Kamera();

        // giriş kendi yağmurunu yağdırıyor; bitince bizimki hemen yağıyor olsun (ışınlanınca damlalar kendini dolduruyor)
        if (damla != null)
        {
            damla.hedef = kam;
            if (kam != null)
            {

                Vector3 ileri = kam.forward;
                ileri.y = 0f;
                ileri = ileri.sqrMagnitude > 1e-4f ? ileri.normalized : Vector3.forward;
                if (sicrama != null && Time.timeScale > 0f) Sicrat(kam.position, ileri);
            }
        }
        // kar: giriş kendi karını yağdırıyor; tipide rüzgâr kabarır, sis koyulaşır ve açılır (karla dolu hava)
        if (kar != null)
        {
            kar.hedef = kam;
            kar.Hamle(giris ? 0f : tipi);
        }
        if (kis)
        {
            float tp = giris ? 0f : tipi;
            OrtamSesleri.TipiCarpani = 1f + 0.9f * tp;
            if (tp > 0.001f)
            {
                RenderSettings.fogDensity *= 1f + 0.6f * tp;
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, karSisRengi * 1.35f, 0.35f * tp);
            }
        }
        // gök ilk karelerde kuruluyor; giriş bitince de bir kez daha
        yansimaKare++;
        if (gokYansima != null && (yansimaKare == 3 || (girisTi && !giris))) gokYansima.RenderProbe();
        girisTi = giris;

        if (yagmurKaynak != null) yagmurKaynak.volume = yagmurSes;
        SimsekUygula(giris);
    }

    void Sicrat(Vector3 merkez, Vector3 ileri)
    {
        sicramaBirikimi += sicramaSayisi * kalite * Time.deltaTime;
        int n = Mathf.Min((int)sicramaBirikimi, 24);
        sicramaBirikimi -= (int)sicramaBirikimi;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < n; i++)
        {
            Vector2 c = Random.insideUnitCircle * 10f;
            Vector3 o = merkez + ileri * 5f + new Vector3(c.x, 14f, c.y);
            if (!Physics.Raycast(o, Vector3.down, out RaycastHit h, 32f, maske, QueryTriggerInteraction.Ignore)) continue;
            if (h.normal.y < 0.7f) continue;
            p.position = h.point + h.normal * 0.015f;
            p.startSize = Random.Range(0.07f, 0.17f);
            p.startLifetime = Random.Range(0.2f, 0.34f);
            sicrama.Emit(p, 1);
        }
    }

    // GeceGunduzSistemi her Update'te ışığı yeniden yazıyor; şimşek bunun üstüne eklenir
    void SimsekUygula(bool giris)
    {
        Material gok = RenderSettings.skybox;
        float s = giris ? 0f : simsek;
        if (damla != null) damla.Simsek(s);
        if (kar != null) kar.Parlama(s);
        if (gok != null && gok.HasProperty(SimsekId))
        {
            gok.SetFloat(SimsekId, s * (kis ? 1.6f : 2.2f));
            gok.SetVector(SimsekYonId, simsekYonu);
        }
        if (s <= 0.001f) return;
        // kış: ark ışığı şimşekten sönük ve soğuk beyaz (neon mavi değil)
        if (kis) s *= 0.65f;
        if (gun != null && gun.gunes != null)
        {
            Light g = gun.gunes;
            g.color = Color.Lerp(g.color, kis ? new Color(0.78f, 0.9f, 0.95f) : new Color(0.72f, 0.8f, 1f), Mathf.Clamp01(s));
            g.intensity += s * simsekGucu * (simsekYakin ? 1.25f : 1f);
            if (g.shadows != LightShadows.None)
            {
                g.shadows = LightShadows.Soft;
                g.shadowStrength = 0.75f;
            }
            // gece (gölge kapalı): gölge parlamayla birlikte söner; sönüm kuyruğunda (~1 sn) sönük ay ışığı sabit güçte gölge atıp bir karede kayboluyordu
            else if (s > 0.05f)
            {
                g.shadows = LightShadows.Soft;
                g.shadowStrength = 0.75f * Mathf.Clamp01((s - 0.05f) / 0.25f);
            }
        }
        Color ek = new Color(0.3f, 0.36f, 0.5f) * s;
        RenderSettings.ambientSkyColor += ek;
        RenderSettings.ambientEquatorColor += ek * 0.7f;
        RenderSettings.ambientGroundColor += ek * 0.35f;
        RenderSettings.fogColor += new Color(0.1f, 0.12f, 0.17f) * s;
        if (gok != null && gok.HasProperty(ExposureId)) gok.SetFloat(ExposureId, gok.GetFloat(ExposureId) * (1f + 0.6f * s));
    }
}
