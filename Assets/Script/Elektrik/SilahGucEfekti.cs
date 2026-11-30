using System.Collections.Generic;
using UnityEngine;

// 21.11 (kullanıcı: "jeneratöre gidince silahların güçlendiğini anlamak için silahların üstünde bir efekt lazım").
// 23.11 (kullanıcı: "güçlenen silahlardaki efektleri beğenmedim, bu atmosfere uygun olmalı"): neon mavi arklar kalktı, yerine KISA DEVRE dili:
// silahın metalinde düzensiz aralıklarla küçük bir "çıt" (bir iki karelik soğuk beyaz çakım) ve yere dökülüp sönen turuncu korlar; şarj doluyken
// sıklaşır, uzaklaşınca seyrelip biter. Ateş edince namludan ileri kor saçılır, şarjla birlikte kısık bir trafo uğultusu açılır.
// Silahın çocuğu DEĞİL: SilahTemel.SetGorunurluk çocuk renderer'ları kapattığı için ilk silah değişiminde efekt kalıcı görünmez oluyordu;
// artık silahı izler, korlar dünyada kalır. JeneratorDestegi kurar ve her kare günceller
public class SilahGucEfekti : MonoBehaviour
{
    static readonly Color Cakim = new Color(0.86f, 0.93f, 1f);
    static readonly Color Kor = new Color(1f, 0.6f, 0.2f);

    public static SilahGucEfekti Ornek { get; private set; }

    Transform silah;
    Bounds yerel;
    bool yerelVar, icerde;
    float sonSinir = -10f, guc, hedefGuc, sonrakiCit, isikGucu, sonSes;
    int patlamaKalan;
    Vector3 oncekiKonum, hiz;
    ParticleSystem kor, cakim;
    Light isik;
    AudioSource ugultu;
    readonly List<Renderer> parcalar = new List<Renderer>();

    public static SilahGucEfekti Kur()
    {
        var go = new GameObject("SilahGucEfekti");
        return go.AddComponent<SilahGucEfekti>();
    }

    void Awake()
    {
        Ornek = this;
        KorKur();
        CakimKur();
        var ig = new GameObject("Isik");
        ig.transform.SetParent(transform, false);
        isik = ig.AddComponent<Light>();
        isik.type = LightType.Point;
        isik.color = Cakim;
        isik.range = 1.4f;
        isik.intensity = 0f;
        isik.shadows = LightShadows.None;
        ugultu = SesCalar.DonguKaynagi(gameObject, Resources.Load<AudioClip>("Elektrik/destek_akim"), 0f, false);
    }

    void OnDestroy() { if (Ornek == this) Ornek = null; }

    static Material korMat;

    // kıvılcım malzemesinin sabit sarı-beyaz ışıması parçacık rengini eziyordu (korlar yağmur gibi beyaz çizgi çıkıyordu):
    // ışıması kapalı kopya, renk ömür boyunca beyaz sıcaktan turuncuya, kızıla döner
    public static Material KorMalzemesi()
    {
        if (korMat == null)
        {
            var kaynak = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
            if (kaynak == null) return null;
            korMat = new Material(kaynak) { name = "Kor" };
            korMat.DisableKeyword("_EMISSION");
            if (korMat.HasProperty("_EmissionColor")) korMat.SetColor("_EmissionColor", Color.black);
            var parlak = new Color(2.6f, 2.6f, 2.6f, 1f);
            if (korMat.HasProperty("_BaseColor")) korMat.SetColor("_BaseColor", parlak);
            if (korMat.HasProperty("_Color")) korMat.SetColor("_Color", parlak);
        }
        return korMat;
    }

    // korlar: beyaz sıcak çıkar, turuncuya döner, kızarıp söner; yere düşer, bir kez seker
    void KorKur()
    {
        var go = new GameObject("Kor");
        go.transform.SetParent(transform, false);
        kor = go.AddComponent<ParticleSystem>();
        kor.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = kor.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 180;
        ana.gravityModifier = 1.1f;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var em = kor.emission;
        em.enabled = false;
        var sh = kor.shape;
        sh.enabled = false;
        var rk = kor.colorOverLifetime;
        rk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0f), new GradientColorKey(Kor, 0.12f), new GradientColorKey(new Color(0.75f, 0.16f, 0.04f), 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
        rk.color = gr;
        var cr = kor.collision;
        cr.enabled = true;
        cr.type = ParticleSystemCollisionType.World;
        cr.mode = ParticleSystemCollisionMode.Collision3D;
        cr.quality = ParticleSystemCollisionQuality.Medium;
        cr.collidesWith = 1;
        cr.bounce = 0.3f;
        cr.dampen = 0.45f;
        cr.lifetimeLoss = 0.35f;
        cr.radiusScale = 0.5f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = KorMalzemesi();
        if (mat != null) r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.022f;
        r.lengthScale = 1f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        kor.Play();
    }

    void CakimKur()
    {
        var go = new GameObject("Cakim");
        go.transform.SetParent(transform, false);
        cakim = go.AddComponent<ParticleSystem>();
        cakim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = cakim.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 12;
        ana.startSpeed = 0f;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var em = cakim.emission;
        em.enabled = false;
        var sh = cakim.shape;
        sh.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
        if (mat != null) r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cakim.Play();
    }

    // JeneratorDestegi her kare: eldeki silah, şarj (0-1), jeneratörün dibinde mi
    public void Guncelle(SilahTemel eldeki, float sarj, bool dipte)
    {
        // destek yalnız mermiye işler: baltada efekt yok
        Transform yeni = eldeki != null && !(eldeki is Balta) ? eldeki.transform : null;
        if (yeni != silah) Bagla(yeni);
        hedefGuc = silah != null ? Mathf.Clamp01(sarj) : 0f;
        icerde = dipte;
    }

    // ilk dolum: art arda üç sert çıt
    public void Patla()
    {
        patlamaKalan = 3;
        sonrakiCit = Time.time;
    }

    void Bagla(Transform yeni)
    {
        silah = yeni;
        yerelVar = false;
        if (silah == null) return;
        int katman = silah.gameObject.layer;
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = katman;
        oncekiKonum = silah.position;
        hiz = Vector3.zero;
        SinirHesapla();
    }

    // silahın görünen parçalarının yerel kutusu (namlu alevi, kovan, iz gibi efekt parçaları hariç); silah modeli değişebilir diye ara ara yenilenir
    void SinirHesapla()
    {
        sonSinir = Time.time;
        parcalar.Clear();
        bool var = false;
        var b = new Bounds();
        var koseler = new Vector3[8];
        foreach (var r in silah.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r is SkinnedMeshRenderer) continue;
            string ad = r.name.ToLowerInvariant();
            if (ad.Contains("kovan") || ad.Contains("ates") || ad.Contains("alev") || ad.Contains("iz") || ad.Contains("yildiz") || ad.Contains("flash")) continue;
            Bounds w = r.bounds;
            // kollar / eldiven (deri kemikli) ve metrelerce sınırı olan efekt parçaları dışarıda: çıtlar silahın kendisinde çaksın
            if (w.size.sqrMagnitude < 1e-8f || w.size.magnitude > 1.6f) continue;
            parcalar.Add(r);
            Vector3 mn = w.min, mx = w.max;
            koseler[0] = mn; koseler[1] = new Vector3(mx.x, mn.y, mn.z); koseler[2] = new Vector3(mn.x, mx.y, mn.z); koseler[3] = new Vector3(mn.x, mn.y, mx.z);
            koseler[4] = new Vector3(mx.x, mx.y, mn.z); koseler[5] = new Vector3(mx.x, mn.y, mx.z); koseler[6] = new Vector3(mn.x, mx.y, mx.z); koseler[7] = mx;
            for (int i = 0; i < 8; i++)
            {
                Vector3 l = silah.InverseTransformPoint(koseler[i]);
                if (!var) { b = new Bounds(l, Vector3.zero); var = true; } else b.Encapsulate(l);
            }
        }
        yerelVar = var && b.size.magnitude > 0.02f;
        if (yerelVar) yerel = b;
    }

    bool SilahGorunur()
    {
        if (silah == null || !silah.gameObject.activeInHierarchy) return false;
        foreach (var r in parcalar) if (r != null && r.enabled) return true;
        return false;
    }

    // şarjlı silahla her atış: namludan ileri kor saçılır (SilahTemel.AtesBaslat çağırır)
    public static void Atis(Vector3 namlu, Vector3 ileri)
    {
        var o = Ornek;
        if (o == null || o.guc < 0.05f || o.kor == null) return;
        int n = Random.Range(4, 8);
        for (int i = 0; i < n; i++)
        {
            var e = new ParticleSystem.EmitParams
            {
                // namlunun biraz önünden: kameranın dibinde iri leke olmasın
                position = namlu + ileri * 0.12f,
                velocity = o.hiz + ileri * Random.Range(2.2f, 5.5f) + Random.insideUnitSphere * 1.1f,
                startLifetime = Random.Range(0.25f, 0.55f),
                startSize = Random.Range(0.012f, 0.024f),
                startColor = Color.white
            };
            o.kor.Emit(e, 1);
        }
        o.isikGucu = Mathf.Max(o.isikGucu, 0.8f);
    }

    CharacterController oyuncu;
    float oyuncuArama;

    void LateUpdate()
    {
        if (silah == null) return;
        transform.SetPositionAndRotation(silah.position, silah.rotation);
        // korlar oyuncunun gövde hızını alır: silah transformunun hızı tepmede sıçrıyor, korları kameraya / göğe savuruyordu
        if (oyuncu == null && Time.unscaledTime >= oyuncuArama)
        {
            oyuncuArama = Time.unscaledTime + 1f;
            var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
            if (fpc != null) oyuncu = fpc.GetComponent<CharacterController>();
        }
        float dt = Time.deltaTime;
        if (oyuncu != null) hiz = oyuncu.velocity;
        else if (dt > 1e-5f) hiz = Vector3.Lerp(hiz, Vector3.ClampMagnitude((silah.position - oncekiKonum) / dt, 11f), 0.2f);
        oncekiKonum = silah.position;
    }

    void Update()
    {
        if (silah == null || GameManager.isGamePaused)
        {
            if (ugultu != null && silah == null) ugultu.volume = 0f;
            return;
        }
        // 25.11: destek yokken silah taranmaz (bütün oyun boyunca yarım saniyede bir renderer / ad taraması yapıyordu)
        if (Time.time - sonSinir > 0.5f && (hedefGuc > 0f || guc > 0f)) SinirHesapla();
        bool gorunur = yerelVar && SilahGorunur();
        float dt = Time.deltaTime;
        // şarj dolarken hızlı açılır, uzaklaşınca kalan süreyle söner
        guc = Mathf.MoveTowards(guc, gorunur ? hedefGuc : 0f, dt * 3f);
        float etkin = guc * (icerde ? 1f : 0.7f);
        // çakımın ışığı birkaç karede söner
        isikGucu *= Mathf.Exp(-dt / 0.07f);
        if (etkin > 0.03f && gorunur && Time.time >= sonrakiCit)
        {
            if (patlamaKalan > 0)
            {
                patlamaKalan--;
                Cit(1.3f);
                sonrakiCit = Time.time + Random.Range(0.06f, 0.14f);
            }
            else
            {
                Cit(Mathf.Lerp(0.6f, 1f, etkin));
                // dolu şarjda ortalama yarım saniyede bir, sönerken seyrek; düzensiz olsun diye geniş aralık
                sonrakiCit = Time.time + Random.Range(0.2f, 0.85f) / Mathf.Lerp(0.4f, 1f, etkin);
            }
        }
        if (hedefGuc <= 0f && etkin <= 0.03f) patlamaKalan = 0;
        // silah akım altındayken sokak lambası gibi titreyen sıcak bir ışık alır (ara ara kısa kesilir), çıt anında soğuk beyaza çakar
        float titreme = 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 13f, 0.31f);
        if (Mathf.PerlinNoise(Time.time * 3.1f, 7.7f) > 0.74f) titreme *= 0.35f;
        float sicak = gorunur ? etkin * 0.55f * titreme : 0f;
        float cak = gorunur ? isikGucu : 0f;
        isik.intensity = sicak + cak;
        isik.color = Color.Lerp(JeneratorDestegi.Renk, Cakim, cak / Mathf.Max(0.001f, sicak + cak));
        // sıcak ışık silahın ortasından, çakım çıtın olduğu yerden
        if (cak < 0.05f && yerelVar) isik.transform.position = silah.TransformPoint(yerel.center + Vector3.up * 0.05f);
        if (ugultu != null)
        {
            float hedef = gorunur ? etkin * 0.1f : 0f;
            ugultu.volume = Mathf.MoveTowards(ugultu.volume, hedef, dt * 0.35f);
            if (ugultu.volume > 0.001f && !ugultu.isPlaying) ugultu.Play();
            else if (ugultu.volume <= 0.001f && ugultu.isPlaying) ugultu.Stop();
        }
    }

    // silahın rastgele bir yüzünde küçük kısa devre: çakım + dökülen korlar + bazen cızırtı
    void Cit(float siddet)
    {
        Vector3 p = silah.TransformPoint(YuzeyNoktasi());
        Vector3 disari = p - silah.TransformPoint(yerel.center);
        disari = disari.sqrMagnitude > 1e-6f ? disari.normalized : Vector3.up;
        var c = new ParticleSystem.EmitParams
        {
            position = p,
            velocity = hiz,
            startLifetime = Random.Range(0.05f, 0.09f),
            startSize = Random.Range(0.06f, 0.11f) * siddet,
            startColor = Cakim,
            rotation = Random.Range(0f, 360f)
        };
        cakim.Emit(c, 1);
        int n = Mathf.RoundToInt(Random.Range(6, 12) * siddet);
        for (int i = 0; i < n; i++)
        {
            var e = new ParticleSystem.EmitParams
            {
                position = p,
                velocity = hiz * 0.85f + disari * Random.Range(0.4f, 1.4f) + Random.insideUnitSphere * 0.9f + Vector3.up * Random.Range(0.3f, 1.1f),
                startLifetime = Random.Range(0.4f, 0.95f),
                startSize = Random.Range(0.009f, 0.02f),
                startColor = Color.white
            };
            kor.Emit(e, 1);
        }
        isik.transform.position = p;
        isikGucu = Mathf.Max(isikGucu, Random.Range(0.9f, 1.5f) * siddet);
        if (Time.time - sonSes > 0.25f && (siddet > 1.2f || Random.value < 0.55f))
        {
            sonSes = Time.time;
            var k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal(k.elektrikCarpmasi, p, 0.1f * siddet, 1.5f, 2f, 1f, 8f);
        }
    }

    Vector3 YuzeyNoktasi()
    {
        Vector3 mn = yerel.min, mx = yerel.max;
        Vector3 p = new Vector3(Random.Range(mn.x, mx.x), Random.Range(mn.y, mx.y), Random.Range(mn.z, mx.z));
        // bir ekseni yüzeye bas
        int eksen = Random.Range(0, 3);
        bool ust = Random.value > 0.5f;
        if (eksen == 0) p.x = ust ? mx.x : mn.x;
        else if (eksen == 1) p.y = ust ? mx.y : mn.y;
        else p.z = ust ? mx.z : mn.z;
        return p;
    }
}
