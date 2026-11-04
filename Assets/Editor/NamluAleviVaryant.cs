using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// silaha özel namlu alevleri: Resources/Efektler/NamluAlevi_<Keles|Magnum|Sniper|Pompali>
// (SilahTemel.NamluHazirla önce bunu arar, yoksa ortak NamluAlevi). Dokular Assets/Images/Efekt/namlu_*.png (numpy ile üretildi)
public static class NamluAleviVaryant
{
    const string Hedef = "Assets/Resources/Efektler/";
    const string Doku = "Assets/Images/Efekt/";

    class Ayar
    {
        public string ad;
        public float cekirdek = 0.3f;        // yıldız billboard boyu
        public float yanBoy = 0.35f, yanEn = 0.14f;   // yan alev (iki çapraz dörtgen)
        public float halka = 0.3f;           // şok halkası azami çapı (0 = yok)
        public int kivilcim = 8;
        public float kivilcimHiz = 10f;
        public int duman = 3;
        public float dumanBoy = 0.16f;
        public float isik = 3.5f, isikMenzil = 6f;
        public Color renk = new Color(1f, 0.72f, 0.4f);
        public float sure = 0.05f;           // alev ömrü
        public bool yanAlev = false;         // keleş kompansatörü: yana iki küçük jet
    }

    static readonly Ayar[] Ayarlar =
    {
        new Ayar { ad = "Keles", cekirdek = 0.26f, yanBoy = 0.34f, yanEn = 0.13f, halka = 0.22f, kivilcim = 8, kivilcimHiz = 11f, duman = 3, dumanBoy = 0.14f, isik = 3.2f, isikMenzil = 6f, sure = 0.045f, yanAlev = true },
        new Ayar { ad = "Magnum", cekirdek = 0.36f, yanBoy = 0.42f, yanEn = 0.2f, halka = 0.4f, kivilcim = 14, kivilcimHiz = 13f, duman = 5, dumanBoy = 0.2f, isik = 5f, isikMenzil = 8f, sure = 0.06f, renk = new Color(1f, 0.7f, 0.38f) },
        new Ayar { ad = "Sniper", cekirdek = 0.3f, yanBoy = 0.62f, yanEn = 0.16f, halka = 0.34f, kivilcim = 7, kivilcimHiz = 16f, duman = 4, dumanBoy = 0.2f, isik = 4.2f, isikMenzil = 7f, sure = 0.055f },
        new Ayar { ad = "Pompali", cekirdek = 0.44f, yanBoy = 0.48f, yanEn = 0.26f, halka = 0.5f, kivilcim = 18, kivilcimHiz = 12f, duman = 7, dumanBoy = 0.26f, isik = 6f, isikMenzil = 9f, sure = 0.07f, renk = new Color(1f, 0.66f, 0.35f) },
    };

    [MenuItem("Oyun/Silah/Namlu alevi varyantlarini kur")]
    public static void Kur()
    {
        Directory.CreateDirectory(Hedef);
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>(Hedef + "NamluAlevi.prefab");
        if (kalip == null) { Debug.LogError("NamluAleviVaryant: once Oyun > Silah > Efektleri kur (NamluAlevi.prefab yok)"); return; }
        foreach (string d in new[] { "namlu_alev_yan", "namlu_halka", "namlu_duman", "namlu_kivilcim" }) DokuAyarla(Doku + d + ".png");
        foreach (var a in Ayarlar) Varyant(kalip, a);
        AssetDatabase.SaveAssets();
        Debug.Log("NamluAleviVaryant: 4 varyant kuruldu");
    }

    public static void KurBatch()
    {
        Kur();
        EditorApplication.Exit(0);
    }

    static void DokuAyarla(string yol)
    {
        if (AssetImporter.GetAtPath(yol) is TextureImporter ti)
        {
            bool degisti = ti.wrapMode != TextureWrapMode.Clamp || !ti.alphaIsTransparency;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.sRGBTexture = true;
            if (degisti) ti.SaveAndReimport();
        }
    }

    static void Varyant(GameObject kalip, Ayar a)
    {
        var kok = (GameObject)PrefabUtility.InstantiatePrefab(kalip);
        PrefabUtility.UnpackPrefabInstance(kok, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        kok.name = "NamluAlevi_" + a.ad;
        var efekt = kok.GetComponent<NamluEfekti>();
        var sistemler = kok.GetComponentsInChildren<ParticleSystem>(true).ToList();
        ParticleSystem Bul(string ad) => sistemler.FirstOrDefault(p => p.name == ad);

        var alev = Bul("Alev");
        if (alev != null)
        {
            var m = alev.main;
            m.startSize = new ParticleSystem.MinMaxCurve(a.cekirdek * 0.85f, a.cekirdek * 1.15f);
            m.startLifetime = new ParticleSystem.MinMaxCurve(a.sure * 0.8f, a.sure * 1.1f);
            m.startColor = new Color(a.renk.r, a.renk.g, a.renk.b, 0.5f);
        }
        var bas = Bul("Bas");
        if (bas != null)
        {
            var m = bas.main;
            m.startSize = new ParticleSystem.MinMaxCurve(a.cekirdek * 0.4f, a.cekirdek * 0.6f);
            m.startLifetime = new ParticleSystem.MinMaxCurve(a.sure * 0.6f, a.sure * 0.9f);
        }
        var kivilcim = Bul("Kivilcim");
        if (kivilcim != null)
        {
            var m = kivilcim.main;
            m.startSpeed = new ParticleSystem.MinMaxCurve(a.kivilcimHiz * 0.5f, a.kivilcimHiz * 1.3f);
            var em = kivilcim.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)a.kivilcim) });
        }
        var duman = Bul("Duman");
        if (duman != null)
        {
            var m = duman.main;
            m.startSize = new ParticleSystem.MinMaxCurve(a.dumanBoy * 0.7f, a.dumanBoy * 1.3f);
            var em = duman.emission;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)a.duman) });
            var r = duman.GetComponent<ParticleSystemRenderer>();
            var dm = Malzeme("namlu_duman", false);
            if (dm != null) r.sharedMaterial = dm;
        }
        // yan alev: iki çapraz dörtgen, namlu ekseni boyunca
        var yanlar = new System.Collections.Generic.List<ParticleSystem>();
        for (int i = 0; i < 2; i++) yanlar.Add(YanAlev(kok.transform, "YanAlev" + i, a, i * 90f, 0f));
        if (a.yanAlev)
        {
            // kompansatör jetleri: ±70 derece yana, kısa
            yanlar.Add(YanAlev(kok.transform, "Jet0", a, 0f, 70f, 0.45f));
            yanlar.Add(YanAlev(kok.transform, "Jet1", a, 0f, -70f, 0.45f));
        }
        var halka = a.halka > 0f ? Halka(kok.transform, a) : null;
        var liste = kok.GetComponentsInChildren<ParticleSystem>(true).ToList();
        efekt.parcaciklar = liste.ToArray();
        if (efekt.isik != null)
        {
            efekt.isik.range = a.isikMenzil;
            efekt.isik.color = new Color(1f, 0.74f, 0.45f);
        }
        efekt.isikSiddeti = a.isik;
        efekt.isikSuresi = a.sure * 1.3f;
        PrefabUtility.SaveAsPrefabAsset(kok, Hedef + kok.name + ".prefab");
        Object.DestroyImmediate(kok);
    }

    // dörtgen ağ: genişliği (x) namlu boyunca, yüksekliği (y) enine; sistem yerel hizalı, dönüşü ile yönlendirilir
    static ParticleSystem YanAlev(Transform ust, string ad, Ayar a, float yatma, float yanaAci, float boyCarpani = 1f)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ust, false);
        // dörtgenin +x'i ileriye (+z) baksın; sonra namlu ekseni etrafında yatma; jetlerde yana açı
        go.transform.localRotation = Quaternion.Euler(0f, yanaAci, 0f) * Quaternion.Euler(0f, 0f, yatma) * Quaternion.Euler(0f, -90f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.playOnAwake = false;
        m.loop = false;
        m.duration = 0.1f;
        m.startLifetime = new ParticleSystem.MinMaxCurve(a.sure * 0.9f, a.sure * 1.2f);
        m.startSpeed = 0f;
        m.startSize3D = true;
        float boy = a.yanBoy * boyCarpani;
        m.startSizeX = new ParticleSystem.MinMaxCurve(boy * 0.85f, boy * 1.15f);
        m.startSizeY = new ParticleSystem.MinMaxCurve(a.yanEn * 0.8f * boyCarpani, a.yanEn * 1.2f * boyCarpani);
        m.startSizeZ = 1f;
        m.startColor = new Color(a.renk.r, a.renk.g, a.renk.b, 0.7f);
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        m.maxParticles = 4;
        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var sh = ps.shape;
        sh.enabled = false;
        // boy: hızla büyüyüp sönüyor
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.separateAxes = true;
        sol.x = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.7f)));
        sol.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.6f)));
        sol.z = new ParticleSystem.MinMaxCurve(1f);
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 0.5f), new GradientColorKey(new Color(1f, 0.5f, 0.25f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = DortgenAgi();
        r.alignment = ParticleSystemRenderSpace.Local;
        r.pivot = new Vector3(0.5f, 0f, 0f);  // namlu agzindan ileri uzasin (-0.5 geriye, elin ustune uzaniyordu)
        r.sharedMaterial = Malzeme("namlu_alev_yan", true);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortingFudge = -5f;
        return ps;
    }

    static ParticleSystem Halka(Transform ust, Ayar a)
    {
        var go = new GameObject("Halka");
        go.transform.SetParent(ust, false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.03f);
        var ps = go.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.playOnAwake = false;
        m.loop = false;
        m.duration = 0.1f;
        m.startLifetime = a.sure * 1.2f;
        m.startSpeed = 0f;
        m.startSize = a.halka * 0.45f;
        m.startColor = new Color(1f, 0.85f, 0.65f, 0.3f);
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        m.maxParticles = 2;
        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var sh = ps.shape;
        sh.enabled = false;
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(1f, 1f)));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = DortgenAgi();
        r.alignment = ParticleSystemRenderSpace.Local;
        r.sharedMaterial = Malzeme("namlu_halka", true);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    static Mesh dortgen;
    static Mesh DortgenAgi()
    {
        if (dortgen != null) return dortgen;
        string yol = Hedef + "Malzeme/NamluDortgen.asset";
        dortgen = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        if (dortgen != null) return dortgen;
        dortgen = new Mesh { name = "NamluDortgen" };
        dortgen.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
        dortgen.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
        dortgen.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }; // iki yüz
        dortgen.RecalculateNormals();
        dortgen.RecalculateBounds();
        Directory.CreateDirectory(Hedef + "Malzeme/");
        AssetDatabase.CreateAsset(dortgen, yol);
        return dortgen;
    }

    static Material Malzeme(string doku, bool eklemeli)
    {
        string dYol = Doku + doku + ".png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dYol);
        if (tex == null) { Debug.LogError("NamluAleviVaryant: doku yok " + dYol); return null; }
        string yol = Hedef + "Malzeme/" + doku + (eklemeli ? "_Ek" : "_Saydam") + ".mat";
        Directory.CreateDirectory(Hedef + "Malzeme/");
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null)
        {
            k = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = Path.GetFileNameWithoutExtension(yol) };
            AssetDatabase.CreateAsset(k, yol);
        }
        k.SetTexture("_BaseMap", tex);
        k.SetTexture("_MainTex", tex);
        k.SetColor("_BaseColor", Color.white);
        k.SetFloat("_Surface", 1f);
        k.SetFloat("_Blend", eklemeli ? 2f : 0f);
        k.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        k.SetFloat("_DstBlend", eklemeli ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (k.HasProperty("_SrcBlendAlpha")) k.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (k.HasProperty("_DstBlendAlpha")) k.SetFloat("_DstBlendAlpha", eklemeli ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (k.HasProperty("_BlendModePreserveSpecular")) k.SetFloat("_BlendModePreserveSpecular", 0f);
        k.SetFloat("_ZWrite", 0f);
        k.SetFloat("_Cull", 0f);
        k.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        k.DisableKeyword("_ALPHAMODULATE_ON");
        k.DisableKeyword("_SOFTPARTICLES_ON");
        if (k.HasProperty("_SoftParticlesEnabled")) k.SetFloat("_SoftParticlesEnabled", 0f);
        k.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        k.SetOverrideTag("RenderType", "Transparent");
        k.renderQueue = 3000;
        EditorUtility.SetDirty(k);
        return k;
    }
}
