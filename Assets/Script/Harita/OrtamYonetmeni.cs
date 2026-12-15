using UnityEngine;
using UnityEngine.Rendering;

// 25.11 (kullanıcı: "oyun atmosferini güzelleştir, tamamen senin hayal gücüne dayalı olsun"): karantina gecesinin canlı ayrıntıları,
// sahnelere dokunmadan çalışma anında. Altı parça:
//  1) Zerre: kameranın çevresinde süzülen kül / toz; ışık alan malzeme, lamba gölünde görünür, karanlıkta kaybolur (yağmurda yok)
//  2) Pervane: yakındaki yanan lambaların ampulü çevresinde dönen güveler; lamba titreyince / sönünce onlar da söner
//  3) Nefes: soğuk gecede ağızdan buhar; koşunca, yorgunken sıklaşır; nişan alırken / dürbünde çıkmaz
//  4) Arama helikopteri: arada bir sahanın üstünden geçer, ksenon ışıldağı sokağı tarar, oyuncuyu birkaç saniye izler, yakından geçerken toz kalkar
//  5) Ufuk çatışması: uzakta turuncu topçu parlamaları, ses mesafeye göre gecikmeli ve boğuk gelir
//  6) Rüzgâr hamlesi: arada bir esinti, gazete / yaprak sokağın bir ucundan öbürüne savrulur, rüzgâr sesi kabarır
// Ölçekli zamanla çalışır (duraklatmada durur); girişte, boss videosunda, bitiş sahnelerinde olay başlamaz. GameManager.Start kurar.
// Sıra -10: ufuk parlaması ortam ışığına OrtamIsigiUyumu üçe bölmeden önce eklensin (ufuk rengi de alsın)
[DefaultExecutionOrder(-10)]
public class OrtamYonetmeni : MonoBehaviour
{
    public static OrtamYonetmeni Aktif { get; private set; }
    public static bool HelikopterUcuyor => Aktif != null && Aktif.heli.aktif;

    [Header("Zerre (kul / toz)")]
    public bool zerre = true;
    public int zerreSayisi = 240;
    [Header("Pervane")]
    public bool pervane = true;
    public int pervaneLambasi = 4;
    public float pervaneMesafesi = 26f;
    [Header("Nefes")]
    public bool nefes = true;
    [Header("Arama helikopteri")]
    public bool helikopter = true;
    public float ilkHelikopter = 75f;
    public Vector2 helikopterAraligi = new Vector2(150f, 240f);
    [Tooltip("Isildagin gucu (60 m'den yere ~ sokak lambasi golunun iki kati).")]
    public float isildakGucu = 5200f;
    [Header("Ufuk catismasi")]
    public bool ufuk = true;
    public Vector2 ufukAraligi = new Vector2(24f, 55f);
    [Header("Ruzgar hamlesi")]
    public bool ruzgarHamlesi = true;
    public Vector2 ruzgarAraligi = new Vector2(55f, 100f);

    GeceGunduzSistemi gun;
    Transform kam;
    float kamAramaZamani;
    CharacterController oyuncuCC;
    Vector2 ruzgar = new Vector2(-1.6f, 0.5f);
    bool yagmur, kis;
    float basla;

    // ---- ortak dokular (sahneler arası paylaşılır, bir kez üretilir)
    static Texture2D noktaDoku, pufDoku, kagitDoku, huzmeDoku, lensDoku;
    static Mesh dortgen;
    readonly System.Collections.Generic.List<Material> malzemeler = new System.Collections.Generic.List<Material>();
    readonly System.Collections.Generic.List<Mesh> meshler = new System.Collections.Generic.List<Mesh>();

    public static void Kur(GameManager gm)
    {
        if (Aktif != null) return;
        new GameObject("OrtamYonetmeni").AddComponent<OrtamYonetmeni>();
    }

    void Awake() { Aktif = this; }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        OrtamSesleri.HamleCarpani = 1f;
        foreach (var m in malzemeler) if (m != null) Destroy(m);
        foreach (var m in meshler) if (m != null) Destroy(m);
    }

    void Start()
    {
        gun = FindObjectOfType<GeceGunduzSistemi>();
        yagmur = YagmurluHava.Aktif != null;
        kis = YagmurluHava.KisAktif;
        if (yagmur) ruzgar = YagmurluHava.Aktif.ruzgar;
        // 02.12 kış: ayazda güve uçmaz (lamba çevresinde kar taneleri döner)
        if (kis) pervane = false;
        basla = Time.time;
        sonrakiHeli = Time.time + ilkHelikopter * Random.Range(0.85f, 1.25f);
        sonrakiUfuk = Time.time + Random.Range(10f, 22f);
        sonrakiHamle = Time.time + Random.Range(25f, 45f);
        DokulariHazirla();
        if (zerre && !yagmur) ZerreKur();
        if (pervane) PervaneKur();
        if (nefes) NefesKur();
        if (helikopter) HeliKur();
        if (ufuk) UfukKur();
        if (ruzgarHamlesi) HamleKur();
    }

    // ================================================================ ortak

    Transform Kamera()
    {
        if (kam != null && kam.gameObject.activeInHierarchy) return kam;
        if (Time.unscaledTime < kamAramaZamani) return null;
        kamAramaZamani = Time.unscaledTime + 0.5f;
        var c = Camera.main;
        kam = c != null ? c.transform : null;
        return kam;
    }

    float Gece => yagmur ? 1f : (gun != null ? gun.GeceAgirligi : 1f);

    static int Kalite => QualitySettings.GetQualityLevel();
    static float Kalite01 => Mathf.Clamp01(Kalite / (float)Mathf.Max(1, QualitySettings.names.Length - 1));

    // olay başlatılabilir mi (gösteri / bitiş / duraklatma yok)
    static bool OlayOlur => !GirisSahnesi.Oynuyor && !BossGirisi.Oynuyor && !ZaferSahnesi.Aktif && !GameManager.isGamePaused && Time.timeScale > 0.5f;

    Vector3 OyuncuHizi()
    {
        if (oyuncuCC == null)
        {
            var f = StarterAssets.FirstPersonController.Aktif;
            if (f != null) oyuncuCC = f.GetComponent<CharacterController>();
        }
        return oyuncuCC != null && oyuncuCC.enabled ? oyuncuCC.velocity : Vector3.zero;
    }

    Vector3 OyuncuKonumu()
    {
        var f = StarterAssets.FirstPersonController.Aktif;
        if (f != null) return f.transform.position;
        var k = Kamera();
        return k != null ? k.position - Vector3.up * 1.6f : Vector3.zero;
    }

    Material Malzeme(string kaynakAd, Texture2D doku, string ad)
    {
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/" + kaynakAd);
        if (kaynak == null) return null;
        var m = new Material(kaynak) { name = ad };
        m.SetTexture("_BaseMap", doku);
        m.SetColor("_BaseColor", Color.white);
        malzemeler.Add(m);
        return m;
    }

    static void KameraSonumu(Material m, float yakin, float uzak)
    {
        if (m == null) return;
        m.SetFloat("_CameraFadingEnabled", 1f);
        m.SetFloat("_CameraNearFadeDistance", yakin);
        m.SetFloat("_CameraFarFadeDistance", uzak);
        m.SetVector("_CameraFadeParams", new Vector4(yakin, 1f / Mathf.Max(0.01f, uzak - yakin), 0f, 0f));
        m.EnableKeyword("_FADING_ON");
    }

    ParticleSystem YeniPs(string ad, Transform ebeveyn, Material m, int azami, bool dunya = true)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ebeveyn, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 5f;
        ana.playOnAwake = false;
        ana.startSpeed = 0f;
        ana.maxParticles = azami;
        ana.simulationSpace = dunya ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        ana.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var e = ps.emission;
        e.rateOverTime = 0f;
        var sh = ps.shape;
        sh.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return ps;
    }

    static Gradient Solma(float giris, float cikis, float tepe = 1f)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(tepe, giris), new GradientAlphaKey(tepe, 1f - cikis), new GradientAlphaKey(0f, 1f) });
        return g;
    }

    void Update()
    {
        Transform k = Kamera();
        if (k == null) return;
        float gece = Gece;
        if (zerreSistem != null) ZerreGuncelle(k);
        if (pervaneler != null) PervaneGuncelle(k);
        if (nefesSistem != null) NefesGuncelle(k, gece);
        if (heliKok != null) HeliGuncelle(k, gece);
        if (ufukIsik != null) UfukGuncelle(k, gece);
        if (copSistem != null) HamleGuncelle(k);
    }

    void LateUpdate()
    {
        Transform k = Kamera();
        if (k == null) return;
        if (heli.aktif) HeliCiz(k);
        UfukOrtam();
    }

    // ================================================================ 1) zerre

    ParticleSystem zerreSistem;
    Vector3 zerreSon;

    void ZerreKur()
    {
        var m = Malzeme("DustPuffParticle_D", noktaDoku, "OrtamZerre");
        if (m == null) return;
        KameraSonumu(m, 0.3f, 1.1f);
        int n = Mathf.RoundToInt(zerreSayisi * Mathf.Lerp(0.4f, 1f, Kalite01));
        zerreSistem = YeniPs("Ortam_Zerre", transform, m, n);
        var ana = zerreSistem.main;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.042f);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.8f, 0.72f, 0.8f), new Color(0.6f, 0.57f, 0.53f, 0.5f));
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        var e = zerreSistem.emission;
        e.rateOverTime = n / 10f;
        var sh = zerreSistem.shape;
        sh.enabled = true;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(18f, 7f, 18f);
        Vector2 r = ruzgar * 0.3f;
        var v = zerreSistem.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(r.x - 0.08f, r.x + 0.08f);
        v.y = new ParticleSystem.MinMaxCurve(-0.09f, -0.015f);
        v.z = new ParticleSystem.MinMaxCurve(r.y - 0.08f, r.y + 0.08f);
        var gur = zerreSistem.noise;
        gur.enabled = true;
        gur.strength = 0.12f;
        gur.frequency = 0.35f;
        gur.scrollSpeed = 0.15f;
        gur.quality = ParticleSystemNoiseQuality.Low;
        gur.damping = true;
        var renk = zerreSistem.colorOverLifetime;
        renk.enabled = true;
        renk.color = Solma(0.15f, 0.2f);
        var rd = zerreSistem.GetComponent<ParticleSystemRenderer>();
        // kameranın dibindeki zerre ekranı kaplamasın
        rd.maxParticleSize = 0.012f;
    }

    void ZerreGuncelle(Transform k)
    {
        Vector3 ileri = k.forward;
        ileri.y = 0f;
        ileri = ileri.sqrMagnitude > 1e-4f ? ileri.normalized : Vector3.forward;
        Vector3 p = k.position + ileri * 3.5f;
        zerreSistem.transform.position = p;
        // kamera ışınlanınca (giriş devri, kesme) yeni yerde hemen dolu olsun
        if (!zerreSistem.isPlaying || (p - zerreSon).sqrMagnitude > 900f)
        {
            zerreSistem.Simulate(10f, true, true, false);
            zerreSistem.Play();
        }
        zerreSon = p;
    }

    // ================================================================ 2) pervane

    class Pervane { public ParticleSystem ps; public Material m; public SokakLambasi lamba; public float sonRenk = -1f; }
    Pervane[] pervaneler;
    SokakLambasi[] lambalar;
    float pervaneSecim;

    void PervaneKur()
    {
        var hepsi = FindObjectsOfType<SokakLambasi>();
        var liste = new System.Collections.Generic.List<SokakLambasi>();
        foreach (var l in hepsi)
        {
            if (l.kablosuz || l.isiklar == null || l.isiklar.Length == 0 || l.isiklar[0] == null) continue;
            if (l.isiklar[0].type == LightType.Spot && l.Projektor) continue;
            liste.Add(l);
        }
        lambalar = liste.ToArray();
        if (lambalar.Length == 0) return;
        int n = Kalite <= 1 ? Mathf.Min(2, pervaneLambasi) : pervaneLambasi;
        pervaneler = new Pervane[n];
        for (int i = 0; i < n; i++)
        {
            var m = Malzeme("namlu_duman_Saydam", noktaDoku, "OrtamPervane");
            if (m == null) { pervaneler = null; return; }
            KameraSonumu(m, 0.4f, 1.2f);
            var ps = YeniPs("Ortam_Pervane" + i, transform, m, 9, false);
            var ana = ps.main;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            ana.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.055f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
            ana.startColor = Color.white;
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.3f;
            var v = ps.velocityOverLifetime;
            v.enabled = true;
            v.space = ParticleSystemSimulationSpace.Local;
            // yörünge eğrileri aynı kipte olmalı (ikisi de iki sabit)
            v.orbitalX = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(2f, 3.6f);
            v.orbitalZ = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            // ampule çekilir: güve ışığın dibinden ayrılmaz
            v.radial = new ParticleSystem.MinMaxCurve(-1.1f, -0.7f);
            v.x = v.y = v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var gur = ps.noise;
            gur.enabled = true;
            gur.strength = 0.7f;
            gur.frequency = 2.4f;
            gur.scrollSpeed = 0.7f;
            gur.quality = ParticleSystemNoiseQuality.Medium;
            gur.damping = true;
            var renk = ps.colorOverLifetime;
            renk.enabled = true;
            renk.color = Solma(0.08f, 0.15f);
            // kanat çırpışı: boy hızla titrer
            var boy = ps.sizeOverLifetime;
            boy.enabled = true;
            var egri = new AnimationCurve();
            for (int j = 0; j <= 24; j++) egri.AddKey(j / 24f, j % 2 == 0 ? 1f : 0.55f);
            boy.size = new ParticleSystem.MinMaxCurve(1f, egri);
            ps.Play();
            pervaneler[i] = new Pervane { ps = ps, m = m };
        }
    }

    void PervaneGuncelle(Transform k)
    {
        if (Time.time >= pervaneSecim)
        {
            pervaneSecim = Time.time + 0.5f;
            PervaneSec(k.position);
        }
        foreach (var p in pervaneler)
        {
            var e = p.ps.emission;
            float g = p.lamba != null ? p.lamba.Parlaklik : 0f;
            e.rateOverTime = g > 0.35f ? 1.3f * g : 0f;
            // lamba titreyince / sönünce güveler de kararır
            float c = Mathf.Clamp01(g);
            if (Mathf.Abs(c - p.sonRenk) > 0.03f)
            {
                p.sonRenk = c;
                Color lr = p.lamba != null ? p.lamba.parlamaRengi : Color.white;
                // ampulün dibinde ışığı alan güve parlar (hafif parlama eşiğini aşar)
                p.m.SetColor("_BaseColor", new Color(Mathf.Lerp(0.15f, lr.r * 1.5f, c), Mathf.Lerp(0.15f, lr.g * 1.4f, c), Mathf.Lerp(0.15f, lr.b * 1.2f, c), 0.15f + 0.8f * c));
            }
        }
    }

    readonly System.Collections.Generic.List<SokakLambasi> enYakin = new System.Collections.Generic.List<SokakLambasi>();

    void PervaneSec(Vector3 kp)
    {
        enYakin.Clear();
        float azami = pervaneMesafesi * pervaneMesafesi;
        foreach (var l in lambalar)
        {
            if (l == null || l.Parlaklik < 0.3f) continue;
            if ((l.isiklar[0].transform.position - kp).sqrMagnitude > azami) continue;
            enYakin.Add(l);
        }
        enYakin.Sort((a, b) => (a.isiklar[0].transform.position - kp).sqrMagnitude.CompareTo((b.isiklar[0].transform.position - kp).sqrMagnitude));
        // zaten atanmış lamba yerinde kalsın (güveler ışınlanmasın)
        for (int i = 0; i < pervaneler.Length; i++)
        {
            var p = pervaneler[i];
            if (p.lamba != null && enYakin.Contains(p.lamba) && enYakin.IndexOf(p.lamba) < pervaneler.Length) continue;
            p.lamba = null;
        }
        foreach (var l in enYakin)
        {
            bool atanmis = false;
            foreach (var p in pervaneler) if (p.lamba == l) { atanmis = true; break; }
            if (atanmis) continue;
            foreach (var p in pervaneler)
            {
                if (p.lamba != null) continue;
                p.lamba = l;
                p.sonRenk = -1f;
                p.ps.Clear();
                p.ps.transform.position = l.isiklar[0].transform.position - Vector3.up * 0.08f;
                break;
            }
        }
    }

    // ================================================================ 3) nefes

    ParticleSystem nefesSistem;
    float nefesSonraki, nefesBitis, nefesHiz, pufBas, pufAlfa = 0.15f;
    int sonVerme;
    bool pufSayildi;
    // test: kaç buhar başladı, sonuncusu ne zaman
    public static int PufSayisi;
    public static float SonPufZamani;
    ParticleSystem.EmitParams nefesParam;

    void NefesKur()
    {
        var m = Malzeme("DustPuffParticle_D", pufDoku, "OrtamNefes");
        if (m == null) return;
        // ağzın dibinde koca bir leke olmasın
        KameraSonumu(m, 0.08f, 0.45f);
        nefesSistem = YeniPs("Ortam_Nefes", transform, m, 80);
        var ana = nefesSistem.main;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.gravityModifier = -0.012f;
        var boy = nefesSistem.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 4.2f));
        var don = nefesSistem.rotationOverLifetime;
        don.enabled = true;
        don.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        var renk = nefesSistem.colorOverLifetime;
        renk.enabled = true;
        renk.color = Solma(0.1f, 0.7f);
        var yav = nefesSistem.limitVelocityOverLifetime;
        yav.enabled = true;
        yav.limit = 0.1f;
        yav.dampen = 0.08f;
        nefesSistem.Play();
        nefesSonraki = Time.time + Random.Range(1f, 3f);
        sonVerme = OyuncuNefesi.VermeSayisi;
    }

    void NefesGuncelle(Transform k, float gece)
    {
        // 02.12 kış: ayaz, buhar koyu ve sık
        float soguk = kis ? 1.3f : yagmur ? 0.85f : Mathf.InverseLerp(0.55f, 0.9f, gece);
        // ağır çekimde / kapalıyken geçen verişler buhar çıkarmaz (sayaç eşitlenir)
        if (soguk <= 0.01f || GirisSahnesi.Oynuyor || ZaferSahnesi.Aktif || Time.timeScale < 0.5f) { sonVerme = OyuncuNefesi.VermeSayisi; return; }
        bool yorgun = StarterAssets.FirstPersonController.YorgunMu;
        float kosu = SilahSalinim.KosuAgirligi;
        if (OyuncuNefesi.Etkin != null)
        {
            // 12.12 buhar duyulan her verişte çıkar: derin verişte koyu ve bol
            if (OyuncuNefesi.VermeSayisi != sonVerme)
            {
                sonVerme = OyuncuNefesi.VermeSayisi;
                float d = OyuncuNefesi.SonVermeDerinlik;
                pufBas = Time.time + 0.05f;
                nefesBitis = pufBas + Mathf.Clamp(OyuncuNefesi.SonVermeSure * 0.55f, 0.28f, 0.70f);
                nefesHiz = Mathf.Lerp(14f, 28f, d);
                pufAlfa = Mathf.Lerp(0.14f, 0.21f, d);
                pufSayildi = false;
            }
            if (Time.time < pufBas) return;
        }
        else if (Time.time >= nefesSonraki)
        {
            float aralik = (yorgun ? 1.15f : (kosu > 0.5f ? 1.6f : 3.4f)) * (kis ? 0.8f : 1f);
            nefesSonraki = Time.time + aralik * Random.Range(0.88f, 1.12f);
            nefesBitis = Time.time + (yorgun ? 0.38f : 0.55f);
            nefesHiz = yorgun ? 26f : 15f;
            pufBas = Time.time;
            pufSayildi = false;
        }
        if (Time.time >= nefesBitis) return;
        // nişan alırken / dürbünde görüşü bulandırmasın
        if (Input.GetKey(KeyCode.Mouse1) || Sniper.ZoomOrani > 1.01f) return;
        if (!pufSayildi) { pufSayildi = true; PufSayisi++; SonPufZamani = Time.time; }
        float alfa = OyuncuNefesi.Etkin != null ? pufAlfa : (yorgun ? 0.2f : 0.15f);
        int adet = Mathf.FloorToInt(nefesHiz * Time.deltaTime + Random.value);
        Vector3 hiz = OyuncuHizi();
        for (int i = 0; i < adet; i++)
        {
            nefesParam.position = k.position + k.forward * 0.2f - k.up * 0.13f + Random.insideUnitSphere * 0.012f;
            nefesParam.velocity = k.forward * Random.Range(0.32f, 0.6f) + Vector3.up * 0.05f + hiz * 0.85f + Random.insideUnitSphere * 0.05f;
            nefesParam.startColor = new Color(0.88f, 0.9f, 0.93f, alfa * soguk);
            nefesParam.applyShapeToPosition = false;
            nefesSistem.Emit(nefesParam, 1);
        }
    }

    // ================================================================ 4) arama helikopteri

    class Heli
    {
        public bool aktif;
        public float t0, sure;
        public Vector3 bas, bit, yon, yan, merkez;
        public Vector3 nisan, nisanHiz;
        public int kilit; // 0 tarıyor, 1 oyuncuya dönüyor, 2 izliyor, 3 bıraktı
        public float kilitT, kilitSure;
        public bool tozKalkti;
        public float zarf;
        public bool gorus;
        public float gorusSonraki, gorusSon = -10f;
    }

    static readonly int GorusMaskesi = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9));

    static bool GorusVar(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float u = d.magnitude;
        return u < 0.1f || !Physics.Raycast(a, d / u, u - 0.5f, GorusMaskesi, QueryTriggerInteraction.Ignore);
    }
    readonly Heli heli = new Heli();
    Transform heliKok;
    Light heliIsik;
    Mesh huzmeMesh;
    MeshRenderer huzmeR, lensR, kirmiziR, beyazR;
    Material huzmeMat, lensMat, kirmiziMat, beyazMat;
    AudioSource heliSes;
    float sonrakiHeli;
    public int HelikopterSayisi { get; private set; }
    public Light HelikopterIsigi => heliIsik;
    public Vector3 HelikopterKonumu => heliKok != null ? heliKok.position : Vector3.zero;
    public int HelikopterKilidi => heli.kilit;
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");

    void HeliKur()
    {
        heliKok = new GameObject("Ortam_Helikopter").transform;
        heliKok.SetParent(transform, false);
        heliIsik = new GameObject("Isildak").AddComponent<Light>();
        heliIsik.transform.SetParent(heliKok, false);
        heliIsik.type = LightType.Spot;
        heliIsik.color = new Color(0.86f, 0.92f, 1f);
        heliIsik.spotAngle = 10f;
        heliIsik.innerSpotAngle = 3.5f;
        heliIsik.shadowStrength = 0.85f;
        heliIsik.shadowBias = 0.02f;
        heliIsik.shadowNearPlane = 3f;
        heliIsik.enabled = false;

        huzmeMat = Malzeme("NamluYildiz_Ek", huzmeDoku, "OrtamHuzme");
        lensMat = Malzeme("NamluYildiz_Ek", lensDoku, "OrtamLens");
        kirmiziMat = Malzeme("NamluYildiz_Ek", lensDoku, "OrtamKirmizi");
        beyazMat = Malzeme("NamluYildiz_Ek", lensDoku, "OrtamBeyaz");
        // ışığın içinde durunca hüzme yüzü kaplamasın
        KameraSonumu(huzmeMat, 6f, 26f);
        huzmeMesh = new Mesh { name = "Huzme" };
        huzmeMesh.MarkDynamic();
        huzmeMesh.vertices = new Vector3[4];
        huzmeMesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        huzmeMesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        meshler.Add(huzmeMesh);
        huzmeR = Parca("Huzme", huzmeMesh, huzmeMat);
        lensR = Parca("Lens", dortgen, lensMat);
        kirmiziR = Parca("KirmiziFener", dortgen, kirmiziMat);
        beyazR = Parca("BeyazCakar", dortgen, beyazMat);

        var olay = SesKaynagi();
        if (olay != null)
        {
            heliSes = heliKok.gameObject.AddComponent<AudioSource>();
            heliSes.clip = olay;
            heliSes.loop = true;
            heliSes.playOnAwake = false;
            heliSes.spatialBlend = 1f;
            heliSes.rolloffMode = AudioRolloffMode.Logarithmic;
            heliSes.minDistance = 35f;
            heliSes.maxDistance = 520f;
            heliSes.dopplerLevel = 0.6f;
            heliSes.priority = 64;
            heliSes.volume = 0f;
            var kt = SesKutuphanesi.Al();
            if (kt != null) heliSes.outputAudioMixerGroup = kt.efektGrubu;
        }
        heliKok.gameObject.SetActive(false);
    }

    MeshRenderer Parca(string ad, Mesh mesh, Material m)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ad == "Huzme" ? transform : heliKok, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        r.enabled = false;
        return r;
    }

    static AudioClip SesKaynagi()
    {
        var o = FindObjectOfType<OrtamSesleri>();
        if (o == null || o.olaylar == null) return null;
        foreach (var olay in o.olaylar)
            if (olay != null && olay.ad != null && olay.ad.Contains("Helikopter") && olay.klipler != null && olay.klipler.Length > 0) return olay.klipler[0];
        return null;
    }

    // test / zorla: yanOfset = rotanın oyuncudan yatay uzaklığı (m)
    public void HelikopterBaslat(float yanOfset = float.NaN)
    {
        if (heliKok == null) return;
        Vector3 merkez = OyuncuKonumu();
        float ofset = float.IsNaN(yanOfset) ? Random.Range(10f, 38f) * (Random.value < 0.5f ? -1f : 1f) : yanOfset;
        float irtifa = Random.Range(56f, 70f);
        // dar sokakta rastgele rota hep bina arkasından geçiyordu: oyuncunun tepesini en çok gören yön seçilir (12 deneme, rotada 5 nokta)
        Vector3 hedefNokta = merkez + Vector3.up * 1.3f;
        float aci = Random.Range(0f, 360f), enIyiAci = aci;
        int enIyi = -1;
        for (int d = 0; d < 12 && enIyi < 5; d++)
        {
            float a = aci + d * 30f;
            Vector3 y = Quaternion.Euler(0f, a, 0f) * Vector3.forward, s = Vector3.Cross(Vector3.up, y);
            int acik = 0;
            for (int i = -2; i <= 2; i++)
                if (GorusVar(merkez + y * (i * 14f) + s * ofset + Vector3.up * irtifa, hedefNokta)) acik++;
            if (acik > enIyi) { enIyi = acik; enIyiAci = a; }
        }
        Vector3 yon = Quaternion.Euler(0f, enIyiAci, 0f) * Vector3.forward;
        Vector3 yan = Vector3.Cross(Vector3.up, yon);
        heli.merkez = merkez;
        heli.yon = yon;
        heli.yan = yan;
        heli.bas = merkez - yon * 280f + yan * ofset + Vector3.up * irtifa;
        heli.bit = merkez + yon * 280f + yan * ofset + Vector3.up * irtifa;
        heli.sure = 560f / Random.Range(22f, 27f);
        heli.t0 = Time.time;
        heli.kilit = 0;
        heli.tozKalkti = false;
        heli.nisan = merkez + yon * -240f;
        heli.nisanHiz = Vector3.zero;
        heli.aktif = true;
        heli.zarf = 0f;
        heliKok.gameObject.SetActive(true);
        heliKok.position = heli.bas;
        // gölge yalnız yüksek kalitede (tek gölgeli spot, geçiş ~22 sn)
        heliIsik.shadows = Kalite >= 3 ? LightShadows.Soft : LightShadows.None;
        heliIsik.enabled = true;
        huzmeR.enabled = lensR.enabled = kirmiziR.enabled = beyazR.enabled = true;
        if (heliSes != null) { heliSes.volume = 0f; heliSes.time = Random.Range(0f, Mathf.Max(0f, heliSes.clip.length - 1f)); heliSes.Play(); }
        HelikopterSayisi++;
    }

    void HeliBitir()
    {
        heli.aktif = false;
        if (heliIsik != null) heliIsik.enabled = false;
        if (huzmeR != null) huzmeR.enabled = lensR.enabled = kirmiziR.enabled = beyazR.enabled = false;
        if (heliSes != null) heliSes.Stop();
        if (heliKok != null) heliKok.gameObject.SetActive(false);
        sonrakiHeli = Time.time + Random.Range(helikopterAraligi.x, helikopterAraligi.y);
    }

    void HeliGuncelle(Transform k, float gece)
    {
        if (!heli.aktif)
        {
            if (Time.time >= sonrakiHeli)
            {
                if (OlayOlur && gece > 0.7f) HelikopterBaslat();
                else sonrakiHeli = Time.time + 12f;
            }
            return;
        }
        float t = (Time.time - heli.t0) / heli.sure;
        // boss videosu / bitiş: hızla uzaklaşıp söner
        if ((BossGirisi.Oynuyor || ZaferSahnesi.Aktif) && t < 0.92f) heli.t0 -= Time.deltaTime * 3f;
        if (t >= 1f) { HeliBitir(); return; }
        heli.zarf = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.12f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / 0.12f));
        Vector3 p = Vector3.Lerp(heli.bas, heli.bit, t) + Vector3.up * Mathf.Sin(Time.time * 0.7f) * 0.8f;
        heliKok.position = p;

        // nişan: önünü tarar; oyuncunun yakınına gelince birkaç saniye onu izler, sonra bırakır
        Vector3 oyuncu = OyuncuKonumu();
        Vector3 yer = new Vector3(p.x, heli.merkez.y, p.z);
        Vector3 tarama = yer + heli.yon * 22f + heli.yan * Mathf.Sin(Time.time * 0.45f) * 18f + heli.yon * Mathf.Sin(Time.time * 0.31f) * 8f;
        float yatayUzak = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(oyuncu.x, oyuncu.z));
        // oyuncuyu yalnız görebildiğinde izler (bina arkasından ışık çatıya çarpıyordu); görüş kesilirse bırakır
        if (Time.time >= heli.gorusSonraki)
        {
            heli.gorusSonraki = Time.time + 0.15f;
            heli.gorus = GorusVar(p, oyuncu + Vector3.up * 1.3f);
            if (heli.gorus) heli.gorusSon = Time.time;
        }
        if (heli.kilit == 0 && yatayUzak < 60f && t > 0.2f && t < 0.7f && heli.gorus)
        {
            heli.kilit = 1;
            heli.kilitT = Time.time;
            heli.kilitSure = Random.Range(2.6f, 3.8f);
        }
        if ((heli.kilit == 1 || heli.kilit == 2) && Time.time - heli.gorusSon > 0.6f) { heli.kilit = 3; heli.kilitT = Time.time; }
        float w = 0f;
        if (heli.kilit == 1)
        {
            w = Mathf.SmoothStep(0f, 1f, (Time.time - heli.kilitT) / 1.1f);
            if (Time.time - heli.kilitT > 1.1f) { heli.kilit = 2; heli.kilitT = Time.time; }
        }
        else if (heli.kilit == 2)
        {
            w = 1f;
            if (Time.time - heli.kilitT > heli.kilitSure) { heli.kilit = 3; heli.kilitT = Time.time; }
        }
        else if (heli.kilit == 3) w = 1f - Mathf.SmoothStep(0f, 1f, (Time.time - heli.kilitT) / 1.3f);
        Vector3 hedef = Vector3.Lerp(tarama, oyuncu + OyuncuHizi() * 0.25f, w);
        heli.nisan = Vector3.SmoothDamp(heli.nisan, hedef, ref heli.nisanHiz, heli.kilit == 2 ? 0.35f : 0.8f);

        Vector3 dir = heli.nisan - p;
        float uz = dir.magnitude;
        if (uz > 0.1f) heliIsik.transform.rotation = Quaternion.LookRotation(dir / uz);
        heliIsik.range = Mathf.Max(60f, uz * 1.5f);
        heliIsik.intensity = isildakGucu * heli.zarf * (yagmur ? 0.85f : 1f);

        if (heliSes != null) heliSes.volume = 0.95f * heli.zarf;

        // yakından geçiş: pervane rüzgârı toz kaldırır, kâğıt savrulur
        if (!heli.tozKalkti && yatayUzak < 30f)
        {
            heli.tozKalkti = true;
            Vector3 ita = oyuncu - yer;
            ita.y = 0f;
            HamleBaslat(true, ita.sqrMagnitude > 0.01f ? ita.normalized : heli.yon);
        }
    }

    // ışıldak hüzmesi kameraya dönük yamuk; ampul / fenerler kameraya bakan kare
    void HeliCiz(Transform k)
    {
        Vector3 p = heliKok.position;
        Vector3 dir = heliIsik.transform.forward;
        float menzil = heliIsik.range * 0.95f;
        Vector3 son = p + dir * menzil;
        if (Physics.Raycast(p + dir * 2f, dir, out RaycastHit hit, menzil, Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore))
            son = hit.point;
        float boy = Vector3.Distance(p, son);
        float r1 = Mathf.Tan(heliIsik.spotAngle * 0.5f * Mathf.Deg2Rad) * boy * 0.95f;
        Vector3 orta = (p + son) * 0.5f;
        Vector3 sag = Vector3.Cross(son - p, k.position - orta);
        sag = sag.sqrMagnitude > 1e-6f ? sag.normalized : k.right;
        var v = new Vector3[4];
        v[0] = p - sag * 0.3f;
        v[1] = p + sag * 0.3f;
        v[2] = son - sag * r1;
        v[3] = son + sag * r1;
        huzmeMesh.vertices = v;
        huzmeMesh.RecalculateBounds();
        // hüzme kameraya doğru (ya da kameradan uzağa) bakarken yamuk düz bir levha gibi görünüyordu: eksene yandan bakılınca tam, boyuna bakılınca söner
        float yanlik = 1f - Mathf.Abs(Vector3.Dot((son - p) / Mathf.Max(0.01f, boy), (k.position - orta).normalized));
        float huzmeGuc = (yagmur ? 0.2f : 0.13f) * heli.zarf * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.4f, yanlik));
        huzmeMat.SetColor(RenkId, new Color(0.78f * huzmeGuc, 0.85f * huzmeGuc, 0.95f * huzmeGuc, 1f));

        // ışık kameraya dönünce mercek parlar
        Vector3 kamaYon = (k.position - p).normalized;
        float bakis = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Mathf.Cos(22f * Mathf.Deg2Rad), Mathf.Cos(4f * Mathf.Deg2Rad), Vector3.Dot(dir, kamaYon)));
        // ışık kameraya dönünce (izlenirken) göz alır
        Billboard(lensR.transform, p, k, Mathf.Lerp(1.4f, 15f, bakis * bakis));
        float lg = (0.4f + 3.2f * bakis) * heli.zarf;
        lensMat.SetColor(RenkId, new Color(0.9f * lg, 0.94f * lg, 1f * lg, 1f));

        // kırmızı çarpışma feneri 1.2 sn'de bir, beyaz çakar çift
        Vector3 ust = p + Vector3.up * 1.6f - heli.yon * 2.5f;
        float kf = Mathf.Repeat(Time.time, 1.2f) < 0.14f ? 1f : 0.06f;
        Billboard(kirmiziR.transform, ust, k, 1.3f);
        kirmiziMat.SetColor(RenkId, new Color(1.6f * kf, 0.12f * kf, 0.08f * kf, 1f) * heli.zarf);
        float bf = Mathf.Repeat(Time.time + 0.4f, 2.1f);
        float bk = (bf < 0.05f || (bf > 0.18f && bf < 0.23f)) ? 1f : 0f;
        Billboard(beyazR.transform, p - Vector3.up * 0.8f + heli.yon * 4f, k, 1.1f);
        beyazMat.SetColor(RenkId, new Color(1.8f * bk, 1.8f * bk, 1.8f * bk, 1f) * heli.zarf);
    }

    static void Billboard(Transform t, Vector3 konum, Transform k, float olcek)
    {
        t.position = konum;
        t.rotation = Quaternion.LookRotation(konum - k.position, k.up);
        t.localScale = Vector3.one * olcek;
    }

    // ================================================================ 5) ufuk çatışması

    Light ufukIsik;
    AudioSource ufukSes;
    AudioLowPassFilter ufukFiltre;
    float sonrakiUfuk, ufukT0 = -100f, ufukGuc, ufukSesZamani = -1f;
    int ufukKalan;
    Vector3 ufukYon;
    public int UfukSayisi { get; private set; }
    public float UfukParlakligi { get; private set; }
    static readonly Color UfukRengi = new Color(1f, 0.56f, 0.28f);

    void UfukKur()
    {
        var g = new GameObject("Ortam_Ufuk");
        g.transform.SetParent(transform, false);
        ufukIsik = g.AddComponent<Light>();
        ufukIsik.type = LightType.Point;
        ufukIsik.color = UfukRengi;
        ufukIsik.range = 420f;
        ufukIsik.shadows = LightShadows.None;
        ufukIsik.enabled = false;
        var sg = new GameObject("Ortam_UfukSes");
        sg.transform.SetParent(transform, false);
        ufukSes = sg.AddComponent<AudioSource>();
        ufukSes.playOnAwake = false;
        ufukSes.spatialBlend = 0.75f;
        ufukSes.rolloffMode = AudioRolloffMode.Linear;
        ufukSes.minDistance = 80f;
        ufukSes.maxDistance = 600f;
        ufukSes.dopplerLevel = 0f;
        ufukSes.priority = 140;
        var kt = SesKutuphanesi.Al();
        if (kt != null) ufukSes.outputAudioMixerGroup = kt.efektGrubu;
        // uzaktan gelen patlama: tizler havada kalır
        ufukFiltre = sg.AddComponent<AudioLowPassFilter>();
        ufukFiltre.cutoffFrequency = 520f;
        ufukFiltre.lowpassResonanceQ = 1f;
    }

    // test / zorla
    public void UfukBaslat()
    {
        if (ufukIsik == null) return;
        Transform k = Kamera();
        if (k == null) return;
        float aci = Random.Range(0f, 360f);
        ufukYon = Quaternion.Euler(0f, aci, 0f) * Vector3.forward;
        ufukKalan = Random.value < 0.45f ? Random.Range(2, 4) : 1;
        UfukCak(k);
        UfukSayisi++;
    }

    void UfukCak(Transform k)
    {
        Vector3 yan = Vector3.Cross(Vector3.up, ufukYon);
        ufukIsik.transform.position = k.position + ufukYon * 170f + yan * Random.Range(-25f, 25f) + Vector3.up * Random.Range(35f, 55f);
        ufukT0 = Time.time;
        ufukGuc = Random.Range(1500f, 2600f) * (yagmur ? 0.7f : 1f);
        ufukIsik.enabled = true;
        ufukKalan--;
        // ses mesafeye göre gecikmeli
        ufukSesZamani = Time.time + Random.Range(1.3f, 3.4f);
    }

    void UfukGuncelle(Transform k, float gece)
    {
        if (ufukT0 < -50f || Time.time - ufukT0 > 1.2f)
        {
            if (ufukKalan > 0 && Time.time - ufukT0 > Random.Range(0.25f, 0.9f)) UfukCak(k);
            else if (Time.time >= sonrakiUfuk)
            {
                sonrakiUfuk = Time.time + Random.Range(ufukAraligi.x, ufukAraligi.y) * (yagmur ? 1.6f : 1f);
                if (OlayOlur && gece > 0.6f) UfukBaslat();
            }
        }
        float u = Time.time - ufukT0;
        // hızlı çakış, titrek sönüş
        float s = u < 0f ? 0f : (u < 0.05f ? u / 0.05f : Mathf.Exp(-(u - 0.05f) / 0.22f) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 30f, 3.3f)));
        if (u > 1.2f) s = 0f;
        UfukParlakligi = s;
        ufukIsik.intensity = ufukGuc * s;
        if (s <= 0.001f && ufukIsik.enabled) ufukIsik.enabled = false;
        if (ufukSesZamani > 0f && Time.time >= ufukSesZamani)
        {
            ufukSesZamani = -1f;
            var kt = SesKutuphanesi.Al();
            var klip = kt != null ? SesKutuphanesi.Rastgele(kt.bombaPatlamasi) : null;
            if (klip != null && ufukSes != null)
            {
                ufukSes.transform.position = k.position + ufukYon * 90f + Vector3.up * 20f;
                ufukSes.pitch = Random.Range(0.62f, 0.8f);
                ufukFiltre.cutoffFrequency = Random.Range(380f, 640f);
                ufukSes.PlayOneShot(klip, Random.Range(0.45f, 0.65f));
            }
        }
    }

    // gök de bir an turuncuya döner (GeceGunduzSistemi ortamı her karede baştan yazıyor: birikmez)
    void UfukOrtam()
    {
        if (UfukParlakligi <= 0.001f || gun == null || !gun.isActiveAndEnabled) return;
        RenderSettings.ambientLight += UfukRengi * (0.05f * UfukParlakligi);
    }

    // ================================================================ 6) rüzgâr hamlesi

    ParticleSystem copSistem, tozSistem;
    float sonrakiHamle, hamleT0 = -100f, hamleSure = 6f, hamleGuc;
    public int HamleSayisi { get; private set; }

    void HamleKur()
    {
        var m = Malzeme("DustPuffParticle_D", kagitDoku, "OrtamKagit");
        var mt = Malzeme("DustPuffParticle_D", pufDoku, "OrtamToz");
        if (m == null || mt == null) return;
        m.SetFloat("_Cull", 0f);
        copSistem = YeniPs("Ortam_Cop", transform, m, 24);
        var ana = copSistem.main;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.32f);
        ana.startRotation3D = true;
        ana.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.gravityModifier = 0.22f;
        var don = copSistem.rotationOverLifetime;
        don.enabled = true;
        don.separateAxes = true;
        don.x = new ParticleSystem.MinMaxCurve(-7f, 7f);
        don.y = new ParticleSystem.MinMaxCurve(-4f, 4f);
        don.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var gur = copSistem.noise;
        gur.enabled = true;
        gur.strength = 1.1f;
        gur.frequency = 0.55f;
        gur.scrollSpeed = 0.4f;
        gur.quality = ParticleSystemNoiseQuality.Low;
        var c = copSistem.collision;
        c.enabled = true;
        c.type = ParticleSystemCollisionType.World;
        c.mode = ParticleSystemCollisionMode.Collision3D;
        c.quality = ParticleSystemCollisionQuality.Low;
        c.collidesWith = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9));
        c.bounce = 0.25f;
        c.dampen = 0.35f;
        c.lifetimeLoss = 0f;
        c.radiusScale = 0.3f;
        c.enableDynamicColliders = false;
        var renk = copSistem.colorOverLifetime;
        renk.enabled = true;
        renk.color = Solma(0.05f, 0.15f);
        var sayfa = copSistem.textureSheetAnimation;
        sayfa.enabled = true;
        sayfa.numTilesX = 2;
        sayfa.numTilesY = 2;
        sayfa.animation = ParticleSystemAnimationType.WholeSheet;
        sayfa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        sayfa.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.999f);
        var r = copSistem.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = dortgen;
        r.alignment = ParticleSystemRenderSpace.World;
        copSistem.Play();

        tozSistem = YeniPs("Ortam_RuzgarTozu", transform, mt, 40);
        var ta = tozSistem.main;
        ta.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        ta.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        ta.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ta.startColor = new Color(0.62f, 0.58f, 0.52f, 0.1f);
        var tb = tozSistem.sizeOverLifetime;
        tb.enabled = true;
        tb.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.8f));
        var tr = tozSistem.colorOverLifetime;
        tr.enabled = true;
        tr.color = Solma(0.2f, 0.5f);
        tozSistem.Play();
    }

    // test / zorla; yerdenGuclu: helikopter pervane rüzgârı (oyuncunun dibinden dışa)
    public void HamleBaslat(bool helikopterden = false, Vector3 yon = default)
    {
        if (copSistem == null) return;
        Transform k = Kamera();
        if (k == null) return;
        Vector3 oyuncu = OyuncuKonumu();
        Vector3 r = new Vector3(ruzgar.x, 0f, ruzgar.y);
        if (yon == default) yon = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * (r.sqrMagnitude > 0.01f ? r.normalized : Vector3.left);
        yon.y = 0f;
        yon.Normalize();
        Vector3 yan = Vector3.Cross(Vector3.up, yon);
        int kagit = Mathf.RoundToInt((helikopterden ? 7 : Random.Range(6, 11)) * Mathf.Lerp(0.6f, 1f, Kalite01));
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < kagit; i++)
        {
            Vector3 cikis = helikopterden
                ? oyuncu + Random.insideUnitSphere * 3f
                : oyuncu - yon * Random.Range(9f, 14f) + yan * Random.Range(-7f, 7f);
            cikis.y = oyuncu.y + Random.Range(0.15f, 1.2f);
            Vector3 dis = helikopterden ? (cikis - oyuncu).normalized : yon;
            dis.y = 0f;
            p.position = cikis;
            p.velocity = dis.normalized * Random.Range(helikopterden ? 6f : 4.5f, helikopterden ? 9f : 7.5f) + Vector3.up * Random.Range(0.5f, helikopterden ? 3f : 1.6f);
            p.startLifetime = Random.Range(4.5f, 6.5f);
            copSistem.Emit(p, 1);
        }
        var tp = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        int toz = helikopterden ? 18 : 8;
        for (int i = 0; i < toz; i++)
        {
            Vector3 dis = helikopterden ? Quaternion.Euler(0f, i * 360f / toz + Random.Range(-10f, 10f), 0f) * Vector3.forward : yon;
            Vector3 cikis = helikopterden ? oyuncu + dis * Random.Range(0.8f, 3f) : oyuncu - yon * Random.Range(4f, 12f) + yan * Random.Range(-6f, 6f);
            cikis.y = oyuncu.y + Random.Range(0.2f, 0.7f);
            tp.position = cikis;
            tp.velocity = dis * Random.Range(helikopterden ? 5f : 3f, helikopterden ? 8f : 5f) + Vector3.up * Random.Range(0.1f, 0.6f);
            tozSistem.Emit(tp, 1);
        }
        hamleT0 = Time.time;
        hamleSure = helikopterden ? 4f : Random.Range(5.5f, 7f);
        hamleGuc = helikopterden ? 1.2f : Random.Range(0.7f, 1f);
        HamleSayisi++;
    }

    void HamleGuncelle(Transform k)
    {
        if (Time.time >= sonrakiHamle)
        {
            sonrakiHamle = Time.time + Random.Range(ruzgarAraligi.x, ruzgarAraligi.y);
            if (OlayOlur) HamleBaslat();
        }
        float u = (Time.time - hamleT0) / hamleSure;
        float z = u < 0f || u > 1f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.25f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) / 0.45f));
        OrtamSesleri.HamleCarpani = 1f + 0.9f * hamleGuc * z;
    }

    // ================================================================ dokular

    static void DokulariHazirla()
    {
        if (noktaDoku == null) noktaDoku = Nokta();
        if (pufDoku == null) pufDoku = Puf();
        if (kagitDoku == null) kagitDoku = Kagit();
        if (huzmeDoku == null) huzmeDoku = Huzme();
        if (lensDoku == null) lensDoku = Lens();
        if (dortgen == null) dortgen = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
    }

    static Texture2D YeniDoku(int g, int y, string ad, TextureWrapMode sar = TextureWrapMode.Clamp)
    {
        return new Texture2D(g, y, TextureFormat.RGBA32, true) { wrapMode = sar, name = ad, filterMode = FilterMode.Bilinear };
    }

    static Texture2D Nokta()
    {
        const int N = 32;
        var t = YeniDoku(N, N, "OrtamNokta");
        var p = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                p[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.SmoothStep(0.25f, 1f, d)));
            }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }

    static float Fbm(float x, float y, float tohum)
    {
        float t = 0f, a = 0.5f, f = 1f;
        for (int i = 0; i < 4; i++) { t += a * Mathf.PerlinNoise(x * f + tohum, y * f + tohum * 1.7f); a *= 0.5f; f *= 2.1f; }
        return t / 0.9375f;
    }

    static Texture2D Puf()
    {
        const int N = 64;
        var t = YeniDoku(N, N, "OrtamPuf");
        var p = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float yuvarlak = Mathf.Clamp01(1f - Mathf.SmoothStep(0.1f, 1f, d));
                float n = Fbm(x * 0.09f, y * 0.09f, 7.3f);
                p[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(yuvarlak * yuvarlak * (0.45f + 0.9f * n)));
            }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }

    // 2x2: gazete, kraft kâğıt, kuru yaprak, el ilanı
    static Texture2D Kagit()
    {
        const int N = 128, H = 64;
        var t = YeniDoku(N, N, "OrtamKagit");
        var p = new Color[N * N];
        var rnd = new System.Random(25);
        for (int ty = 0; ty < 2; ty++)
            for (int tx = 0; tx < 2; tx++)
            {
                int tur = ty * 2 + tx;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < H; x++)
                    {
                        float u = (x + 0.5f) / H, v = (y + 0.5f) / H;
                        float kenarN = Fbm(u * 6f + tur * 3f, v * 6f, 1.1f + tur);
                        Color c = Color.clear;
                        if (tur == 0 || tur == 3)
                        {
                            // yırtık kenarlı kâğıt
                            float m = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                            float a = Mathf.Clamp01((m - 0.06f - 0.05f * kenarN) * 40f);
                            float gri = (tur == 0 ? 0.76f : 0.84f) + 0.06f * (kenarN - 0.5f);
                            c = new Color(gri, gri * 0.98f, gri * 0.92f, a);
                            if (tur == 0)
                            {
                                // başlık + yazı satırları
                                bool baslik = v > 0.72f && v < 0.86f && u > 0.14f && u < 0.86f;
                                bool satir = v < 0.66f && v > 0.14f && (y % 4) < 1 && u > 0.12f && u < 0.88f && Mathf.PerlinNoise(x * 0.3f, y * 0.5f) > 0.3f;
                                if (baslik || satir) { c.r *= 0.45f; c.g *= 0.45f; c.b *= 0.45f; }
                            }
                            else if (u > 0.18f && u < 0.82f && v > 0.5f && v < 0.8f) { c.r *= 0.3f; c.g *= 0.3f; c.b *= 0.3f; }
                        }
                        else if (tur == 1)
                        {
                            // buruşuk ambalaj kâğıdı: köşeli, yırtık kenar (yuvarlak disk gibi duruyordu), açık ton
                            float dx = Mathf.Abs(u * 2f - 1f), dy = Mathf.Abs(v * 2f - 1f);
                            float d = Mathf.Max(dx * 0.95f, dy * 1.1f) + 0.3f * (kenarN - 0.5f);
                            float a = Mathf.Clamp01((0.8f - d) * 16f);
                            float golge = 0.8f + 0.45f * (Fbm(u * 9f, v * 9f, 4.2f) - 0.5f);
                            c = new Color(0.78f * golge, 0.68f * golge, 0.5f * golge, a);
                        }
                        else
                        {
                            // kuru yaprak: sivri elips + orta damar
                            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                            float gen = 0.55f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy));
                            float a = Mathf.Clamp01((gen - Mathf.Abs(dx) - 0.04f * (kenarN - 0.5f)) * 30f);
                            float damar = Mathf.Abs(dx) < 0.03f || Mathf.Abs(Mathf.Repeat(dy * 4f - Mathf.Abs(dx) * 3f, 1f) - 0.5f) < 0.04f ? 0.7f : 1f;
                            float ton = 0.85f + 0.3f * (kenarN - 0.5f);
                            c = new Color(0.46f * ton * damar, 0.3f * ton * damar, 0.13f * ton * damar, a);
                        }
                        p[(ty * H + y) * N + tx * H + x] = c;
                    }
            }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }

    // hüzme: enine yumuşak, boyuna kaynaktan uzaklaştıkça söner
    static Texture2D Huzme()
    {
        const int G = 64, Y = 128;
        var t = YeniDoku(G, Y, "OrtamHuzme");
        var p = new Color[G * Y];
        for (int y = 0; y < Y; y++)
        {
            float v = (y + 0.5f) / Y;
            float boy = Mathf.Clamp01(v / 0.015f) * (0.35f + 0.65f * Mathf.Pow(1f - v, 0.8f));
            for (int x = 0; x < G; x++)
            {
                float u = ((x + 0.5f) / G) * 2f - 1f;
                float en = 0.6f * Mathf.Exp(-(u * u) / (2f * 0.3f * 0.3f)) + 0.4f * Mathf.Exp(-(u * u) / (2f * 0.12f * 0.12f));
                float toz = 0.85f + 0.3f * (Mathf.PerlinNoise(x * 0.12f, y * 0.05f) - 0.5f);
                float a = Mathf.Clamp01(en * boy * toz);
                p[y * G + x] = new Color(a, a, a, a);
            }
        }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }

    // mercek / fener: keskin çekirdek + yumuşak hale
    static Texture2D Lens()
    {
        const int N = 64;
        var t = YeniDoku(N, N, "OrtamLens");
        var p = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d2 = dx * dx + dy * dy;
                float a = Mathf.Clamp01(Mathf.Exp(-d2 / (2f * 0.045f * 0.045f)) + 0.5f * Mathf.Exp(-d2 / (2f * 0.16f * 0.16f)) + 0.22f * Mathf.Exp(-d2 / (2f * 0.38f * 0.38f)));
                if (d2 > 0.98f) a = 0f;
                p[y * N + x] = new Color(a, a, a, a);
            }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }
}
