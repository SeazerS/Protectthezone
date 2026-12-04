using UnityEngine;
using UnityEngine.Rendering;

// 02.12 kış: karla ilgili küçük efekt ve sesler. Mermi kara gömülünce beyaz toz kalkar (beton tozu / delik yerine), patlamada
// çevreye kar savrulur; karda ayak ve isabet sesleri (Resources/Kis, gerçek kayıtlardan). Yalnız YagmurluHava kış modundayken
public static class KarEfektleri
{
    // yukarı bakan yüzey karlı sayılır (shader'daki örtüyle aynı eşik civarı)
    public const float KarliNormal = 0.55f;

    static AudioClip[] adimlar, isabet;
    static ParticleSystem toz;
    static Material tozMat;
    static Texture2D doku;

    public static bool Karli(Vector3 normal) => YagmurluHava.KisAktif && normal.y > KarliNormal;

    public static AudioClip[] Adimlar => adimlar != null && adimlar.Length > 0 ? adimlar : (adimlar = Yukle("karda_adim_", 4));
    public static AudioClip[] Isabet => isabet != null && isabet.Length > 0 ? isabet : (isabet = Yukle("kar_isabet_", 3));

    static AudioClip[] Yukle(string on, int n)
    {
        var l = new System.Collections.Generic.List<AudioClip>();
        for (int i = 1; i <= n; i++)
        {
            var c = Resources.Load<AudioClip>("Kis/" + on + i);
            if (c != null) l.Add(c);
        }
        return l.ToArray();
    }

    // mermi / şarapnel kara gömülür: ince beyaz toz bulutu, birkaç iri topak
    public static void Puf(Vector3 nokta, Vector3 normal, float guc = 1f)
    {
        var ps = Sistem();
        if (ps == null) return;
        // ilk ölçüde 12 m'de birkaç piksel kalıyordu: iri, sık, yukarı fışkırır
        int n = Mathf.RoundToInt(14 * guc);
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < n; i++)
        {
            Vector3 yon = (normal * 1.2f + Random.insideUnitSphere * 0.7f + Vector3.up * 0.5f).normalized;
            p.position = nokta + normal * 0.03f + Random.insideUnitSphere * 0.05f * guc;
            p.velocity = yon * Random.Range(0.8f, 2.8f) * Mathf.Sqrt(guc);
            p.startSize = Random.Range(0.1f, 0.24f) * Mathf.Lerp(1f, 1.8f, Mathf.Clamp01(guc - 1f));
            p.startLifetime = Random.Range(0.55f, 1.2f);
            p.startColor = new Color(1f, 1f, 1f, Random.Range(0.55f, 0.85f));
            p.rotation = Random.Range(0f, 360f);
            ps.Emit(p, 1);
        }
    }

    // patlama: çevreye halka gibi kar savrulur
    public static void Patlama(Vector3 merkez, float yaricap)
    {
        if (!YagmurluHava.KisAktif) return;
        int n = 12;
        for (int i = 0; i < n; i++)
        {
            float a = (i + Random.value * 0.5f) / n * Mathf.PI * 2f;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 p = merkez + d * Random.Range(0.4f, 0.9f) * Mathf.Min(yaricap, 4f);
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 4f, Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)
                && h.normal.y > KarliNormal)
                Puf(h.point, (h.normal + d * 0.8f + Vector3.up * 0.6f).normalized, 2.2f);
        }
    }

    static ParticleSystem Sistem()
    {
        if (toz != null) return toz;
        // ışıksız: karanlıkta da soluk beyaz seçilsin (ışık alan malzemede gece hiç görünmüyordu)
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/namlu_duman_Saydam");
        if (kaynak == null) return null;
        tozMat = new Material(kaynak) { name = "KarTozu" };
        if (doku == null) doku = Doku();
        tozMat.SetTexture("_BaseMap", doku);
        tozMat.SetColor("_BaseColor", new Color(0.84f, 0.87f, 0.93f, 1f));
        var g = new GameObject("KarTozu");
        Object.DontDestroyOnLoad(g);
        toz = g.AddComponent<ParticleSystem>();
        toz.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = toz.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.duration = 1f;
        ana.maxParticles = 600;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.gravityModifier = 0.35f;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var e = toz.emission;
        e.enabled = false;
        var sh = toz.shape;
        sh.enabled = false;
        var boy = toz.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 2.2f));
        var renk = toz.colorOverLifetime;
        renk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.35f), new GradientAlphaKey(0f, 1f) });
        renk.color = gr;
        var yav = toz.limitVelocityOverLifetime;
        yav.enabled = true;
        yav.limit = 0.4f;
        yav.dampen = 0.12f;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = tozMat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        toz.Play();
        return toz;
    }

    // yumuşak, kenarı dalgalı toz bulutu
    static Texture2D Doku()
    {
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "KarTozu" };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float kenar = 0.75f + 0.25f * Mathf.PerlinNoise(x * 0.18f, y * 0.18f);
                float a = Mathf.Clamp01(1f - d / kenar);
                px[y * N + x] = new Color(1f, 1f, 1f, a * a * (0.7f + 0.3f * Mathf.PerlinNoise(x * 0.35f + 7f, y * 0.35f)));
            }
        t.SetPixels(px);
        t.Apply(true, true);
        return t;
    }
}
