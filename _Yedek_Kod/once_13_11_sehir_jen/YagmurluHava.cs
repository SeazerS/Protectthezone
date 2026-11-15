using UnityEngine;

// şehir: hep akşam, hep yağmur; ara sıra şimşek çakar, gök gürler
[DefaultExecutionOrder(100)]
public class YagmurluHava : MonoBehaviour
{
    public static YagmurluHava Aktif { get; private set; }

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
    public float damlaSayisi = 3200f;
    public Color damlaRengi = new Color(0.62f, 0.7f, 0.84f, 0.3f);
    [Tooltip("Ruzgarin yatay itisi (x, z) m/sn.")]
    public Vector2 ruzgar = new Vector2(-1.6f, 0.5f);
    [Tooltip("Saniyede kamera cevresinde yere carpan damla halkasi.")]
    public float sicramaSayisi = 240f;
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
    [Range(0f, 1f)] public float yagmurSes = 0.45f;

    GeceGunduzSistemi gun;
    ReflectionProbe gokYansima;
    int yansimaKare;
    ParticleSystem yagmur, sicrama;
    Material yagmurMat, sicramaMat;
    Texture2D halka;
    AudioSource yagmurKaynak;
    Vector3 sonKamera;
    bool girisTi = true, ilk = true;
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
        // yağmurda cırcır böceği ötmez
        var ortam = FindObjectOfType<OrtamSesleri>();
        if (ortam != null) ortam.bocekSes = 0f;
        // yağmur külü yere indirir
        foreach (ParticleSystem p in FindObjectsOfType<ParticleSystem>(true))
            if (p.name == "Kul_Zerrecikleri") p.gameObject.SetActive(false);
        // lambalar Start'ta tam güçlerini okuyor, ondan önce
        foreach (SokakLambasi s in FindObjectsOfType<SokakLambasi>())
            foreach (Light l in s.isiklar)
                if (l != null) l.intensity *= lambaCarpani;

        int seviye = QualitySettings.GetQualityLevel(), adet = Mathf.Max(1, QualitySettings.names.Length - 1);
        kalite = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(seviye / (float)adet));
        maske = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9));

        // eski gece yansıması ıslak yolu kar gibi açık gösteriyordu; yağmurlu gök çekilemezse yedek olarak kısık kalsın
        var ou = FindObjectOfType<OrtamIsigiUyumu>();
        if (ou != null) ou.geceYansimaGucu = Mathf.Min(ou.geceYansimaGucu, 0.3f);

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

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        if (yagmurMat != null) Destroy(yagmurMat);
        if (sicramaMat != null) Destroy(sicramaMat);
        if (halka != null) Destroy(halka);
        if (yagmur != null) Destroy(yagmur.gameObject);
        if (sicrama != null) Destroy(sicrama.gameObject);
        if (gokYansima != null) Destroy(gokYansima.gameObject);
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

    // damlalar dünyada düşer, kaynak kameranın üstünde gezer (kamera dönünce yağmur savrulmasın)
    void YagmurKur()
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        if (kaynak == null) return;
        yagmurMat = new Material(kaynak);
        Renk(yagmurMat, new Color(0.75f, 0.85f, 1f, 1f));

        var g = new GameObject("Yagmur");
        yagmur = g.AddComponent<ParticleSystem>();
        yagmur.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = yagmur.main;
        ana.loop = true;
        ana.duration = 5f;
        ana.startLifetime = 1.05f;
        ana.startSpeed = 0f;
        ana.startSize = new ParticleSystem.MinMaxCurve(0.011f, 0.021f);
        ana.startColor = damlaRengi;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 6000;
        ana.playOnAwake = false;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var e = yagmur.emission;
        e.rateOverTime = damlaSayisi * kalite;
        var sh = yagmur.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(30f, 0.2f, 30f);
        var hiz = yagmur.velocityOverLifetime;
        hiz.enabled = true;
        hiz.space = ParticleSystemSimulationSpace.World;
        hiz.x = new ParticleSystem.MinMaxCurve(ruzgar.x - 0.35f, ruzgar.x + 0.35f);
        hiz.y = new ParticleSystem.MinMaxCurve(-14.5f, -11.5f);
        hiz.z = new ParticleSystem.MinMaxCurve(ruzgar.y - 0.35f, ruzgar.y + 0.35f);
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = yagmurMat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.045f;
        r.lengthScale = 2f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    // yere düşen damla: yerde açılıp sönen küçük halka
    void SicramaKur()
    {
        if (yagmurMat == null) return;
        halka = HalkaDokusu(64);
        sicramaMat = new Material(yagmurMat);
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
        ana.startColor = new Color(0.7f, 0.78f, 0.9f, 0.55f);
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
            if (gokGurultusu.Length > 0)
                SesCalar.Cal2B(gokGurultusu[Random.Range(0, gokGurultusu.Length)], gurultuSesi);
        }

        bool giris = GirisSahnesi.Oynuyor;
        // giriş kendi şimşeklerini çakıyor; bitince hemen değil, biraz sonra
        if (giris) sonrakiSimsek = Mathf.Max(sonrakiSimsek, an + Random.Range(8f, 16f));
        else if (an >= sonrakiSimsek) Cak(Random.Range(0.45f, 1f), Random.value < 0.25f);

        float d = an - simsekAni;
        simsek = 0f;
        if (d >= 0f && d < 1.6f)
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
        gurultuSesi = gokGurultusuSes * (yakin ? 1f : Random.Range(0.5f, 0.8f)) * Mathf.Lerp(0.7f, 1f, guc);
    }

    void LateUpdate()
    {
        bool giris = GirisSahnesi.Oynuyor;
        Transform kam = giris ? null : Kamera();

        // giriş kendi yağmurunu yağdırıyor; bitince bizimki hemen yağıyor olsun
        if (yagmur != null)
        {
            if (kam == null)
            {
                if (yagmur.isPlaying) yagmur.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else
            {
                Vector3 ileri = kam.forward;
                ileri.y = 0f;
                ileri = ileri.sqrMagnitude > 1e-4f ? ileri.normalized : Vector3.forward;
                Vector3 hedef = kam.position + Vector3.up * 9f + ileri * 5f;
                bool sicradi = ilk || (kam.position - sonKamera).sqrMagnitude > 36f;
                yagmur.transform.position = hedef;
                if (!yagmur.isPlaying || sicradi || girisTi)
                {
                    yagmur.Simulate(1.1f, true, false, false);
                    yagmur.Play();
                }
                sonKamera = kam.position;
                ilk = false;
                if (sicrama != null && Time.timeScale > 0f) Sicrat(kam.position, ileri);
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
        if (gok != null && gok.HasProperty(SimsekId))
        {
            gok.SetFloat(SimsekId, s * 2.2f);
            gok.SetVector(SimsekYonId, simsekYonu);
        }
        if (s <= 0.001f) return;
        if (gun != null && gun.gunes != null)
        {
            Light g = gun.gunes;
            g.color = Color.Lerp(g.color, new Color(0.72f, 0.8f, 1f), Mathf.Clamp01(s));
            g.intensity += s * simsekGucu * (simsekYakin ? 1.25f : 1f);
            g.shadows = LightShadows.Soft;
            g.shadowStrength = 0.75f;
        }
        Color ek = new Color(0.3f, 0.36f, 0.5f) * s;
        RenderSettings.ambientSkyColor += ek;
        RenderSettings.ambientEquatorColor += ek * 0.7f;
        RenderSettings.ambientGroundColor += ek * 0.35f;
        RenderSettings.fogColor += new Color(0.1f, 0.12f, 0.17f) * s;
        if (gok != null && gok.HasProperty(ExposureId)) gok.SetFloat(ExposureId, gok.GetFloat(ExposureId) * (1f + 0.6f * s));
    }
}
