using UnityEngine;

// yerdeki ikmal kutusu (mermi / kit / bomba): doğarken biraz yukarıdan düşüp oturur (toz + tok ses), işaret ışığı nabız atar,
// alınınca kendi renginde kıvılcım ve parlama. Model ve efektleri KutuGorselKurulum (Oyun > Kutular) prefaba kuruyor
public class KutuGorseli : MonoBehaviour
{
    public enum Tur { Mermi, Saglik, Bomba }
    public Tur tur;
    public Color renk = Color.white;
    public Transform model;
    public Light isik;
    public float isikGucu = 1.4f;
    public ParticleSystem toz;
    [Tooltip("Dogarken dusus yuksekligi (m).")]
    public float dususYuksekligi = 0.9f;

    const float DususSuresi = 0.42f;
    Vector3 modelYer;
    float dogus, olcek = 1f;
    bool indi;
    float tohum;

    void Start()
    {
        dogus = Time.time;
        tohum = Random.value * 10f;
        // kutu hep dik, her seferinde başka yöne bakar
        transform.rotation = Quaternion.Euler(0f, tohum * 36f, 0f);
        ZemineOtur();
        if (model != null)
        {
            modelYer = model.localPosition;
            olcek = Mathf.Max(1e-4f, Mathf.Abs(model.parent != null ? model.parent.lossyScale.y : 1f));
            model.localPosition = modelYer + Vector3.up * dususYuksekligi / olcek;
        }
        else indi = true;
        // uzaktan seçilsin: kendi renginde ışık sütunu, ışık biraz daha geniş
        Sutun();
        if (isik != null) isik.range = Mathf.Max(isik.range, 4.5f);
    }

    static Material sutunMat;

    void Sutun()
    {
        if (sutunMat == null)
        {
            var kaynak = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
            if (kaynak == null) return;
            sutunMat = new Material(kaynak) { name = "KutuIsikSutunu" };
            sutunMat.SetTexture("_BaseMap", SutunDokusu());
            // dibindeyken sönük: 3 m'de görünmez, 9 m'de tam
            sutunMat.SetFloat("_CameraFadingEnabled", 1f);
            sutunMat.SetFloat("_CameraNearFadeDistance", 3f);
            sutunMat.SetFloat("_CameraFarFadeDistance", 9f);
            sutunMat.SetVector("_CameraFadeParams", new Vector4(3f, 1f / 6f, 0f, 0f));
            sutunMat.EnableKeyword("_FADING_ON");
        }
        var go = new GameObject("IsikSutunu");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 3.6f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.duration = 4f;
        ana.prewarm = true;
        ana.startLifetime = 3.6f;
        ana.startSpeed = 0f;
        ana.startSize3D = true;
        ana.startSizeX = new ParticleSystem.MinMaxCurve(0.95f, 1.35f);
        ana.startSizeY = new ParticleSystem.MinMaxCurve(7.5f, 8.5f);
        ana.startSizeZ = 1f;
        ana.startColor = new Color(renk.r, renk.g, renk.b, 0.62f);
        ana.simulationSpace = ParticleSystemSimulationSpace.Local;
        ana.maxParticles = 6;
        ana.cullingMode = ParticleSystemCullingMode.Pause;
        var em = ps.emission;
        em.rateOverTime = 0.85f;
        var sh = ps.shape;
        sh.enabled = false;
        var rk = ps.colorOverLifetime;
        rk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        rk.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = sutunMat;
        r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
    }

    // dipte parlak, yukarı doğru sönen ince ışık; kenarları yumuşak
    static Texture2D SutunDokusu()
    {
        const int G = 32, Y = 128;
        var t = new Texture2D(G, Y, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "KutuSutunDokusu" };
        var p = new Color[G * Y];
        for (int y = 0; y < Y; y++)
        {
            float v = (y + 0.5f) / Y;
            float dikey = Mathf.Clamp01(v / 0.03f) * Mathf.Pow(1f - v, 1.4f);
            for (int x = 0; x < G; x++)
            {
                float u = ((x + 0.5f) / G) * 2f - 1f;
                float yatay = 0.7f * Mathf.Exp(-(u * u) / (2f * 0.15f * 0.15f)) + 0.45f * Mathf.Exp(-(u * u) / (2f * 0.42f * 0.42f));
                float a = Mathf.Clamp01(yatay * dikey);
                p[y * G + x] = new Color(a, a, a, a);
            }
        }
        t.SetPixels(p);
        t.Apply(false, true);
        return t;
    }

    void Update()
    {
        float t = Time.time - dogus;
        if (!indi && model != null)
        {
            if (t < DususSuresi)
            {
                float u = t / DususSuresi;
                model.localPosition = modelYer + Vector3.up * (dususYuksekligi * (1f - u * u)) / olcek;
            }
            else
            {
                indi = true;
                Indi();
            }
        }
        // oturunca küçük sekme
        if (indi && model != null && t < DususSuresi + 0.22f)
        {
            float u = (t - DususSuresi) / 0.22f;
            model.localPosition = modelYer + Vector3.up * (0.035f * Mathf.Sin(u * Mathf.PI)) / olcek;
        }
        if (isik != null)
        {
            // yavaş nabız + ara ara kısa parıltı
            float n = 0.75f + 0.25f * Mathf.Sin((Time.time + tohum) * Mathf.PI * 2f * 0.6f);
            float parilti = Mathf.Repeat(Time.time + tohum, 2.4f) < 0.08f ? 0.6f : 0f;
            float acilis = Mathf.Clamp01(t / 0.5f);
            isik.intensity = 1.5f * isikGucu * (n + parilti) * acilis;
        }
    }

    // kutu noktaları eski modellere göre konmuştu: yeni model gömülmesin / havada kalmasın, altındaki zemine otursun
    void ZemineOtur()
    {
        Transform kok = transform.root;
        // fizikle düşen kutu kendi oturur
        var rb = GetComponentInParent<Rigidbody>();
        if (rb != null && !rb.isKinematic) return;
        float enYuksek = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(transform.position + Vector3.up * 0.8f, Vector3.down, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(kok) || h.collider.attachedRigidbody != null || h.collider is CharacterController) continue;
            if (h.point.y > enYuksek) enYuksek = h.point.y;
        }
        if (float.IsNegativeInfinity(enYuksek)) return;
        Vector3 p = transform.position;
        if (Mathf.Abs(enYuksek - p.y) < 0.4f) transform.position = new Vector3(p.x, enYuksek + 0.004f, p.z);
    }

    void Indi()
    {
        if (model != null) model.localPosition = modelYer;
        // 02.12 kış: karlı yere inen kutu gri toz değil kar kaldırır
        if (YagmurluHava.KisAktif) KarEfektleri.Puf(transform.position + Vector3.up * 0.05f, Vector3.up, 1.6f);
        else if (toz != null) toz.Play(true);
        var kut = SesKutuphanesi.Al();
        if (kut != null)
        {
            var klipler = tur == Tur.Saglik ? kut.carpmaPlastik : tur == Tur.Bomba ? kut.carpmaAhsap : kut.carpmaMetal;
            SesCalar.Cal(klipler, transform.position, 0.45f, 0.85f, 1f, 2f, 30f);
        }
    }

    // SilahTemel kutuyu alınca çağırıyor
    public static void Alindi(GameObject kutu)
    {
        if (kutu == null) return;
        var g = kutu.GetComponentInParent<KutuGorseli>();
        if (g == null) g = kutu.GetComponentInChildren<KutuGorseli>();
        if (g == null) return;
        Vector3 p = g.model != null ? g.model.position + Vector3.up * 0.2f : g.transform.position + Vector3.up * 0.3f;
        Patlama(p, g.renk);
    }

    static Material kivilcimMat, flasMat;

    static void Patlama(Vector3 p, Color renk)
    {
        if (kivilcimMat == null) kivilcimMat = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        if (flasMat == null) flasMat = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
        var kok = new GameObject("KutuAlindi");
        kok.transform.position = p;
        Object.Destroy(kok, 1.6f);

        if (kivilcimMat != null)
        {
            var ps = YeniPs(kok.transform, "Kivilcim", kivilcimMat, ParticleSystemRenderMode.Stretch);
            var ana = ps.main;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
            ana.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.045f);
            ana.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(renk, Color.white, 0.45f), renk);
            ana.gravityModifier = 0.9f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Hemisphere;
            sh.radius = 0.15f;
            ps.GetComponent<ParticleSystemRenderer>().velocityScale = 0.05f;
            ps.Emit(28);
        }
        if (flasMat != null)
        {
            var ps = YeniPs(kok.transform, "Flas", flasMat, ParticleSystemRenderMode.Billboard);
            var ana = ps.main;
            ana.startLifetime = 0.22f;
            ana.startSpeed = 0f;
            ana.startSize = 1.1f;
            ana.startColor = Color.Lerp(renk, Color.white, 0.3f);
            var bo = ps.sizeOverLifetime;
            bo.enabled = true;
            bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.3f)));
            var rk = ps.colorOverLifetime;
            rk.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            rk.color = gr;
            ps.Emit(1);
        }
        var l = new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(kok.transform, false);
        l.type = LightType.Point;
        l.color = renk;
        l.range = 4f;
        l.shadows = LightShadows.None;
        kok.AddComponent<IsikSonumu>().isik = l;
    }

    static ParticleSystem YeniPs(Transform ust, string ad, Material m, ParticleSystemRenderMode mod)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ust, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.duration = 1f;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var em = ps.emission;
        em.enabled = false;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = mod;
        return ps;
    }

    // alma parlaması: hızlı sönen ışık
    sealed class IsikSonumu : MonoBehaviour
    {
        public Light isik;
        float bas;
        void Start() { bas = Time.time; }
        void Update()
        {
            if (isik == null) return;
            float t = Time.time - bas;
            isik.intensity = 7f * Mathf.Exp(-t / 0.09f);
        }
    }
}
