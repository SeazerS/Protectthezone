using UnityEngine;
using UnityEngine.Rendering;

// yağmur: kameranın çevresinde yoğun ince damlalar (çatıya / yere çarpınca biter), uzakta soluk yağmur perdesi.
// eskisi kıvılcım malzemesiyle parlak çizik gibi duruyordu. hem oyunda (YagmurluHava) hem girişte kullanılıyor
public class YagmurDamlalari : MonoBehaviour
{
    // kamera; null ise yağmur durur
    public Transform hedef;
    public Vector2 ruzgar = new Vector2(-1.6f, 0.5f);

    ParticleSystem yakin, uzak;
    Material yakinMat, uzakMat;
    Color yakinRenk, uzakRenk;
    Vector3 son;
    bool doldu;
    float simsek = -1f;

    static Texture2D doku;
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");

    public static YagmurDamlalari Kur(string ad, Vector2 ruzgar, float yogunluk, Color renk)
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/namlu_duman_Saydam");
        if (kaynak == null) return null;
        var y = new GameObject(ad).AddComponent<YagmurDamlalari>();
        y.ruzgar = ruzgar;
        // düşük grafik kalitesinde damla az
        int seviye = QualitySettings.GetQualityLevel(), adet = Mathf.Max(1, QualitySettings.names.Length - 1);
        float kalite = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(seviye / (float)adet)) * yogunluk;

        y.yakinRenk = new Color(renk.r, renk.g, renk.b, 0.3f);
        y.yakinMat = Malzeme(kaynak, y.yakinRenk, 0.35f, 1.6f);
        y.yakin = Katman(y, "Yagmur_Yakin", y.yakinMat, 5200f * kalite, 1.45f, new Vector3(28f, 0.2f, 28f),
                         new Vector2(0.013f, 0.022f), 0.045f, -15.5f, -12.5f, 9000, true);

        y.uzakRenk = new Color(renk.r, renk.g, renk.b, 0.15f);
        y.uzakMat = Malzeme(kaynak, y.uzakRenk, 7f, 16f);
        y.uzak = Katman(y, "Yagmur_Uzak", y.uzakMat, 3600f * kalite, 1.2f, new Vector3(100f, 0.2f, 100f),
                        new Vector2(0.04f, 0.07f), 0.07f, -14f, -12f, 6000, false);
        return y;
    }

    static Material Malzeme(Material kaynak, Color renk, float yakin, float uzak)
    {
        var m = new Material(kaynak) { name = "YagmurDamlasi" };
        if (doku == null) doku = Doku();
        m.SetTexture("_BaseMap", doku);
        m.SetColor(RenkId, renk);
        // kameranın dibindeki damla koca bir çizgi olmasın
        m.SetFloat("_CameraFadingEnabled", 1f);
        m.SetFloat("_CameraNearFadeDistance", yakin);
        m.SetFloat("_CameraFarFadeDistance", uzak);
        m.SetVector("_CameraFadeParams", new Vector4(yakin, 1f / Mathf.Max(0.01f, uzak - yakin), 0f, 0f));
        m.EnableKeyword("_FADING_ON");
        return m;
    }

    static ParticleSystem Katman(YagmurDamlalari y, string ad, Material m, float hiz, float omur, Vector3 kutu, Vector2 en,
                                 float uzama, float dusMin, float dusMax, int azami, bool carpar)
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
        ana.startSize = new ParticleSystem.MinMaxCurve(en.x, en.y);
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
        v.x = new ParticleSystem.MinMaxCurve(y.ruzgar.x - 0.4f, y.ruzgar.x + 0.4f);
        v.y = new ParticleSystem.MinMaxCurve(dusMin, dusMax);
        v.z = new ParticleSystem.MinMaxCurve(y.ruzgar.y - 0.4f, y.ruzgar.y + 0.4f);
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
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 1.2f;
        r.velocityScale = uzama;
        r.cameraVelocityScale = 0f;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return ps;
    }

    // ince, uçları sönen damla izi
    static Texture2D Doku()
    {
        const int G = 16, Y = 128;
        var t = new Texture2D(G, Y, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "YagmurDamlasi" };
        var p = new Color[G * Y];
        for (int y = 0; y < Y; y++)
        {
            float v = (y + 0.5f) / Y;
            float boy = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 0.7f);
            for (int x = 0; x < G; x++)
            {
                float u = ((x + 0.5f) / G) * 2f - 1f;
                float a = boy * Mathf.Exp(-(u * u) / (2f * 0.3f * 0.3f));
                p[y * G + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(p);
        t.Apply(false, true);
        return t;
    }

    // şimşekte damlalar bir an parlar
    public void Simsek(float s)
    {
        if (Mathf.Approximately(s, simsek)) return;
        simsek = s;
        float k = 1f + 1.8f * s, a = 1f + 0.8f * s;
        yakinMat.SetColor(RenkId, new Color(yakinRenk.r * k, yakinRenk.g * k, yakinRenk.b * k, Mathf.Clamp01(yakinRenk.a * a)));
        uzakMat.SetColor(RenkId, new Color(uzakRenk.r * k, uzakRenk.g * k, uzakRenk.b * k, Mathf.Clamp01(uzakRenk.a * a)));
    }

    // kamera ışınlanınca / kesmede yeni yerde hemen yağıyor olsun
    public void Doldur()
    {
        foreach (var ps in new[] { yakin, uzak })
        {
            if (ps == null) continue;
            ps.Simulate(1.4f, true, true, false);
            ps.Play();
        }
        doldu = true;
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
        yakin.transform.SetPositionAndRotation(k + Vector3.up * 11f + ileri * 4f, Quaternion.identity);
        uzak.transform.SetPositionAndRotation(k + Vector3.up * 15f, Quaternion.identity);
        if (!doldu || !yakin.isPlaying || (k - son).sqrMagnitude > 36f) Doldur();
        son = k;
    }

    void OnDestroy()
    {
        if (yakinMat != null) Destroy(yakinMat);
        if (uzakMat != null) Destroy(uzakMat);
    }
}
