using UnityEngine;
using UnityEngine.Rendering;

// 02.12 kış: kar taneleri. Kameranın çevresinde süzülen yumuşak taneler (çatıya / yere değince biter), uzakta seyrek kar perdesi.
// Işıksız malzeme (ilk denemede ışık alan malzeme karanlıkta hiç seçilmiyordu): gece göğünün grisinde soluk beyaz, ark parlamasında
// aydınlanır. Tipi hamlesinde rüzgâr kabarır, taneler yatıp sıklaşır. Oyunda (YagmurluHava kış modu) ve Şehir girişinde kullanılıyor
public class KarTaneleri : MonoBehaviour
{
    // kamera; null ise kar durur
    public Transform hedef;
    public Vector2 ruzgar = new Vector2(-1.1f, 0.35f);

    ParticleSystem yakin, uzak;
    Material yakinMat, uzakMat;
    Color yakinRenk, uzakRenk;
    float yakinHiz, uzakHiz, hamle = -1f, parlama = -1f;
    Vector3 son;
    bool doldu;

    static Texture2D doku;
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");
    const float YakinYukseklik = 11f, UzakYukseklik = 15f;

    public static KarTaneleri Kur(string ad, Vector2 ruzgar, float yogunluk)
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/namlu_duman_Saydam");
        if (kaynak == null) return null;
        var y = new GameObject(ad).AddComponent<KarTaneleri>();
        y.ruzgar = ruzgar;
        // düşük grafik kalitesinde tane az
        int seviye = QualitySettings.GetQualityLevel(), adet = Mathf.Max(1, QualitySettings.names.Length - 1);
        float kalite = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(seviye / (float)adet)) * yogunluk;

        y.yakinRenk = new Color(0.66f, 0.69f, 0.76f, 0.85f);
        y.yakinMat = Malzeme(kaynak, y.yakinRenk, 0.25f, 0.9f, "KarTanesi");
        y.yakinHiz = 1100f * kalite;
        y.yakin = Katman(y, "Kar_Yakin", y.yakinMat, y.yakinHiz, 11f, new Vector3(22f, 0.2f, 22f),
                         new Vector2(0.022f, 0.045f), -1.7f, -0.8f, 13000, true, 0.45f);

        y.uzakRenk = new Color(0.58f, 0.61f, 0.68f, 0.34f);
        y.uzakMat = Malzeme(kaynak, y.uzakRenk, 5f, 12f, "KarPerdesi");
        y.uzakHiz = 420f * kalite;
        y.uzak = Katman(y, "Kar_Uzak", y.uzakMat, y.uzakHiz, 12f, new Vector3(80f, 0.2f, 80f),
                        new Vector2(0.05f, 0.1f), -1.9f, -1.1f, 7500, false, 0.3f);
        y.Hamle(0f);
        return y;
    }

    static Material Malzeme(Material kaynak, Color renk, float yakin, float uzak, string ad)
    {
        var m = new Material(kaynak) { name = ad };
        if (doku == null) doku = Doku();
        m.SetTexture("_BaseMap", doku);
        m.SetColor(RenkId, renk);
        // kameranın dibindeki tane koca bir leke olmasın
        m.SetFloat("_CameraFadingEnabled", 1f);
        m.SetFloat("_CameraNearFadeDistance", yakin);
        m.SetFloat("_CameraFarFadeDistance", uzak);
        m.SetVector("_CameraFadeParams", new Vector4(yakin, 1f / Mathf.Max(0.01f, uzak - yakin), 0f, 0f));
        m.EnableKeyword("_FADING_ON");
        return m;
    }

    static ParticleSystem Katman(KarTaneleri y, string ad, Material m, float hiz, float omur, Vector3 kutu, Vector2 boy,
                                 float dusMin, float dusMax, int azami, bool carpar, float savrulma)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(y.transform, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 5f;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(omur * 0.9f, omur * 1.1f);
        ana.startSpeed = 0f;
        ana.startSize = new ParticleSystem.MinMaxCurve(boy.x, boy.y);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.startColor = Color.white;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = azami;
        ana.playOnAwake = false;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var e = ps.emission;
        e.rateOverTime = hiz;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = kutu;
        var v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.y = new ParticleSystem.MinMaxCurve(dusMin, dusMax);
        // taneler süzülür: yavaş, yumuşak savrulma
        var n = ps.noise;
        n.enabled = true;
        n.strength = savrulma;
        n.frequency = 0.45f;
        n.scrollSpeed = 0.25f;
        n.quality = ParticleSystemNoiseQuality.Low;
        n.damping = true;
        if (carpar)
        {
            // çatı altında, tentede yağmasın; yere değince biter (oyuncu, uzuv kutuları, tel çit hariç)
            var c = ps.collision;
            c.enabled = true;
            c.type = ParticleSystemCollisionType.World;
            c.mode = ParticleSystemCollisionMode.Collision3D;
            c.quality = ParticleSystemCollisionQuality.Low;
            c.collidesWith = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 5) | (1 << 8) | (1 << 9));
            c.lifetimeLoss = 1f;
            c.bounce = 0f;
            c.dampen = 1f;
            c.radiusScale = 0.1f;
            c.enableDynamicColliders = false;
            c.sendCollisionMessages = false;
        }
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        // dibe gelen tane ekranı kaplamasın
        r.maxParticleSize = carpar ? 0.015f : 0.02f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return ps;
    }

    // yumuşak kenarlı tane: parlak çekirdek, sönen hale
    static Texture2D Doku()
    {
        const int N = 32;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "KarTanesi" };
        var p = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = 0.65f * a * a + 0.35f * Mathf.Exp(-d * d / 0.08f);
                p[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        t.SetPixels(p);
        t.Apply(true, true);
        return t;
    }

    // tipi hamlesi: 0 sakin, 1 tam tipi (rüzgâr ~3 katı, taneler sıklaşır)
    public void Hamle(float g)
    {
        if (Mathf.Abs(g - hamle) < 0.01f) return;
        hamle = g;
        float k = 1f + 2.2f * g;
        foreach (var (ps, hiz) in new[] { (yakin, yakinHiz), (uzak, uzakHiz) })
        {
            if (ps == null) continue;
            var v = ps.velocityOverLifetime;
            v.x = new ParticleSystem.MinMaxCurve(ruzgar.x * k - 0.35f, ruzgar.x * k + 0.35f);
            v.z = new ParticleSystem.MinMaxCurve(ruzgar.y * k - 0.35f, ruzgar.y * k + 0.35f);
            var e = ps.emission;
            e.rateOverTime = hiz * (1f + 1.1f * g);
        }
    }

    // uzak hat arkında taneler bir an aydınlanır
    public void Parlama(float s)
    {
        if (Mathf.Abs(s - parlama) < 0.005f) return;
        parlama = s;
        float k = 1f + 1.4f * s;
        yakinMat.SetColor(RenkId, new Color(yakinRenk.r * k, yakinRenk.g * k, yakinRenk.b * k, yakinRenk.a));
        uzakMat.SetColor(RenkId, new Color(uzakRenk.r * k, uzakRenk.g * k, uzakRenk.b * k, Mathf.Clamp01(uzakRenk.a * (1f + 0.6f * s))));
    }

    // kamera ışınlanınca / kesmede yeni yerde hemen yağıyor olsun: tanelerle sütunu doldur (kar yavaş düşer, ön ısıtma yetmez)
    public void Doldur()
    {
        if (hedef == null) return;
        Vector3 k = hedef.position;
        Doldur(yakin, k + Vector3.up * YakinYukseklik, 11f, 22f, yakinHiz * 0.6f);
        Doldur(uzak, k + Vector3.up * UzakYukseklik, 15f, 80f, uzakHiz * 0.7f);
        doldu = true;
    }

    static void Doldur(ParticleSystem ps, Vector3 tepe, float derinlik, float en, float sayi)
    {
        if (ps == null) return;
        ps.Clear(false);
        ps.Play(false);
        var ana = ps.main;
        float omur = ana.startLifetime.constantMax;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        int n = Mathf.Min((int)(sayi * omur), ana.maxParticles - 200);
        for (int i = 0; i < n; i++)
        {
            float u = Random.value;
            p.position = tepe + new Vector3((Random.value - 0.5f) * en, -u * derinlik, (Random.value - 0.5f) * en);
            p.startLifetime = omur * Random.Range(0.9f, 1.1f);
            ps.Emit(p, 1);
        }
    }

    void LateUpdate()
    {
        if (hedef == null)
        {
            if (yakin.isPlaying) { yakin.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); uzak.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
            doldu = false;
            return;
        }
        Vector3 ileri = hedef.forward;
        ileri.y = 0f;
        ileri = ileri.sqrMagnitude > 1e-4f ? ileri.normalized : Vector3.forward;
        Vector3 k = hedef.position;
        // rüzgâr yönünün tersine biraz kaydır: savrulan taneler kameranın önüne gelsin
        Vector3 ruzgarArkasi = new Vector3(-ruzgar.x, 0f, -ruzgar.y) * 3f;
        yakin.transform.SetPositionAndRotation(k + Vector3.up * YakinYukseklik + ileri * 3f + ruzgarArkasi, Quaternion.identity);
        uzak.transform.SetPositionAndRotation(k + Vector3.up * UzakYukseklik + ruzgarArkasi * 2f, Quaternion.identity);
        if (!doldu || !yakin.isPlaying || (k - son).sqrMagnitude > 36f) Doldur();
        son = k;
    }

    void OnDestroy()
    {
        if (yakinMat != null) Destroy(yakinMat);
        if (uzakMat != null) Destroy(uzakMat);
    }
}
