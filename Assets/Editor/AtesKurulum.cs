using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering.Universal.ShaderGUI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// ateş prefabları (varil, küçük, zemin, araba) + sahnelerdeki eski paket alevlerini bunlarla değiştirme
// Oyun > Ateş > Ateş prefablarını kur / Bu sahnedeki ateşleri yenile
public static class AtesKurulum
{
    const string Klasor = "Assets/Prefab/Ates";
    const string MatKlasor = "Assets/Material/Ates";
    const string DokuKlasor = "Assets/Images/Efekt";
    const string Paket = "Assets/UnityTechnologies/ParticlePack/EffectExamples/";

    public const string Varil = Klasor + "/Ates_Varil.prefab";
    public const string Kucuk = Klasor + "/Ates_Kucuk.prefab";
    public const string Zemin = Klasor + "/Ates_Zemin.prefab";
    public const string Arac = Klasor + "/Ates_Arac.prefab";

    class Ayar
    {
        public string yol;
        // alevin çıktığı daire yarıçapı; kutu > 0 ise dikdörtgen (x genişlik, y boy)
        public float yaricap;
        public Vector2 kutu;
        public float boy;
        public float alev, taban, kivilcim, duman;
        public float dumanBoy = 1f, dumanOmur = 4.5f;
        // taban alevi: kendi yüksekliği, boy ve alan çarpanı (varilde kor yatağından, duvarın dışına taşmayacak kadar küçük)
        public float tabanY, tabanBoy = 1f, tabanAlan = 0.75f;
        // kor yatağı: yarıçap (0 = yok), kökten aşağı derinlik
        public float yatak, yatakDerinlik;
        // yanık izi yarıçapı (0 = yok)
        public float yanik;
    }

    static readonly Ayar[] Ayarlar =
    {
        new Ayar { yol = Varil, yaricap = 0.1f, boy = 0.72f, alev = 16f, taban = 9f, kivilcim = 5f, duman = 3.2f, dumanBoy = 0.8f,
                   tabanY = -0.17f, tabanBoy = 0.5f, tabanAlan = 0.6f, yatak = 0.255f, yatakDerinlik = 0.2f },
        new Ayar { yol = Kucuk, yaricap = 0.1f, boy = 0.5f, alev = 12f, taban = 6f, kivilcim = 3f, duman = 2.4f, dumanBoy = 0.7f },
        new Ayar { yol = Zemin, yaricap = 0.65f, boy = 1.2f, alev = 24f, taban = 14f, kivilcim = 12f, duman = 5f, dumanBoy = 1.4f, dumanOmur = 5.5f,
                   yanik = 1.5f },
        new Ayar { yol = Arac, kutu = new Vector2(0.9f, 2.4f), boy = 1.9f, alev = 24f, taban = 14f, kivilcim = 16f, duman = 6f, dumanBoy = 1.8f, dumanOmur = 6.5f },
    };

    static Material mAlev, mTaban, mKivilcim, mDuman, mKor, mYanik;
    static Mesh yatakMesh;
    static ParticleSystem dumanOrnegi;

    [MenuItem("Oyun/Ateş/Ateş prefablarını kur")]
    public static void Kur()
    {
        Klasorler();
        Dokular();
        Malzemeler();
        yatakMesh = YatakMesh();
        foreach (var a in Ayarlar) Prefab(a);
        GirisVarliklariniBagla();
        AssetDatabase.SaveAssets();
        Debug.Log("Ateş prefabları kuruldu: " + Klasor);
    }

    // giriş sahnesi de aynı ateşleri kullanır: araba / patlama sonrası zemin / fişek
    static void GirisVarliklariniBagla()
    {
        var v = AssetDatabase.LoadAssetAtPath<GirisVarliklari>("Assets/Resources/Giris/GirisVarliklari.asset");
        if (v == null) { Debug.LogWarning("GirisVarliklari yok"); return; }
        v.buyukAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Arac);
        v.ortaAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Zemin);
        v.kucukAlev = AssetDatabase.LoadAssetAtPath<GameObject>(Kucuk);
        EditorUtility.SetDirty(v);
    }

    static void Klasorler()
    {
        foreach (var k in new[] { Klasor, MatKlasor, DokuKlasor })
            if (!AssetDatabase.IsValidFolder(k))
            {
                string ust = Path.GetDirectoryName(k).Replace('\\', '/');
                AssetDatabase.CreateFolder(ust, Path.GetFileName(k));
            }
    }

    // ------------------------------------------------------------------ dokular
    // pngler python betiğiyle üretildi (alev karelerinin altı yumuşatılmış paket dokusu, kor, yanık izi): sadece içe aktarma ayarı
    static void Dokular()
    {
        DokuAyarla("ates_alev.png", 2048, true);
        DokuAyarla("ates_alev_taban.png", 2048, true);
        DokuAyarla("ates_kor_renk.png", 512, false);
        DokuAyarla("ates_kor_isima.png", 512, false);
        DokuAyarla("ates_yanik.png", 256, true);
        DokuAyarla("ates_kivilcim.png", 32, true);
    }

    static void DokuAyarla(string ad, int boyut, bool saydam)
    {
        string yol = DokuKlasor + "/" + ad;
        if (!(AssetImporter.GetAtPath(yol) is TextureImporter ti)) { Debug.LogWarning("doku yok: " + yol); return; }
        if (ti.maxTextureSize == boyut && ti.alphaIsTransparency == saydam && ti.wrapMode == TextureWrapMode.Clamp && ti.textureCompression == TextureImporterCompression.CompressedHQ) return;
        ti.textureType = TextureImporterType.Default;
        ti.alphaSource = saydam ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.alphaIsTransparency = saydam;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = true;
        ti.maxTextureSize = boyut;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
    }

    static Texture2D Doku(string yol) => AssetDatabase.LoadAssetAtPath<Texture2D>(yol);

    // ------------------------------------------------------------------ malzemeler
    static void Malzemeler()
    {
        var alevDoku = Doku(DokuKlasor + "/ates_alev.png");
        var tabanDoku = Doku(DokuKlasor + "/ates_alev_taban.png");
        var dumanDoku = Doku(Paket + "Fire & Explosion Effects/Textures/SmokePuff01.tif");
        mAlev = Parcacik("Ates_Alev", "Universal Render Pipeline/Particles/Unlit", alevDoku, 0, new Color(1.45f, 1.45f, 1.45f, 1f), true);
        mTaban = Parcacik("Ates_AlevTaban", "Universal Render Pipeline/Particles/Unlit", tabanDoku, 0, new Color(1.35f, 1.35f, 1.35f, 1f), true);
        mKivilcim = Parcacik("Ates_Kivilcim", "Universal Render Pipeline/Particles/Unlit", Doku(DokuKlasor + "/ates_kivilcim.png"), 2, new Color(2.2f, 2.2f, 2.2f, 1f), false);
        mDuman = Parcacik("Ates_Duman", "Universal Render Pipeline/Particles/Lit", dumanDoku, 0, new Color(0.62f, 0.6f, 0.57f, 1f), false);

        mKor = Malzeme(MatKlasor + "/Ates_Kor.mat", "Universal Render Pipeline/Lit");
        mKor.SetTexture("_BaseMap", Doku(DokuKlasor + "/ates_kor_renk.png"));
        mKor.SetColor("_BaseColor", Color.white);
        mKor.SetFloat("_Smoothness", 0.1f);
        mKor.SetFloat("_Metallic", 0f);
        mKor.SetTexture("_EmissionMap", Doku(DokuKlasor + "/ates_kor_isima.png"));
        // gece renk ayarı soğutup soldurur: ışıma kırmızıya kaydırıldı ki turuncu kalsın
        mKor.SetColor("_EmissionColor", new Color(1.7f, 1.1f, 0.75f, 1f));
        mKor.EnableKeyword("_EMISSION");
        mKor.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(mKor);

        mYanik = Malzeme(MatKlasor + "/Ates_YanikIzi.mat", "Universal Render Pipeline/Lit");
        mYanik.SetTexture("_BaseMap", Doku(DokuKlasor + "/ates_yanik.png"));
        mYanik.SetColor("_BaseColor", Color.white);
        mYanik.SetFloat("_Smoothness", 0.05f);
        mYanik.SetFloat("_Metallic", 0f);
        mYanik.SetFloat("_Surface", 1f);
        mYanik.SetFloat("_Blend", 0f);
        mYanik.SetFloat("_BlendModePreserveSpecular", 0f);
        mYanik.SetFloat("_ReceiveShadows", 1f);
        BaseShaderGUI.SetMaterialKeywords(mYanik, LitGUI.SetMaterialKeywords);
        mYanik.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        EditorUtility.SetDirty(mYanik);

        var bp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Other/BigExplosion.prefab");
        dumanOrnegi = bp == null ? null : bp.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name.Contains("Smoke") && p.textureSheetAnimation.enabled);
    }

    static Material Malzeme(string yol, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(Shader.Find(shader)) { name = Path.GetFileNameWithoutExtension(yol) };
            AssetDatabase.CreateAsset(m, yol);
        }
        else if (m.shader.name != shader) m.shader = Shader.Find(shader);
        return m;
    }

    // blend: 0 alfa, 2 eklemeli
    static Material Parcacik(string ad, string shader, Texture2D doku, int blend, Color renk, bool sayfaKarisim)
    {
        var m = Malzeme(MatKlasor + "/" + ad + ".mat", shader);
        m.SetTexture("_BaseMap", doku);
        m.SetTexture("_MainTex", doku);
        m.SetColor("_BaseColor", renk);
        m.SetColor("_Color", renk);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", blend);
        // açıksa önceden çarpılmış alfaya zorlar: kenarlarda beyaz çerçeve
        m.SetFloat("_BlendModePreserveSpecular", 0f);
        m.SetFloat("_FlipbookBlending", sayfaKarisim ? 1f : 0f);
        m.SetFloat("_SoftParticlesEnabled", 0f);
        m.SetFloat("_CameraFadingEnabled", 0f);
        m.SetFloat("_DistortionEnabled", 0f);
        m.SetFloat("_ReceiveShadows", 0f);
        m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        m.DisableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        BaseShaderGUI.SetMaterialKeywords(m, null, ParticleGUI.SetMaterialKeywords);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_SOFTPARTICLES_ON");
        if (shader.EndsWith("Lit")) m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ kor yatağı: ortası kabarık, pürüzlü yassı disk (yarıçap 1)
    static Mesh YatakMesh()
    {
        string yol = Klasor + "/Ates_KorYatak.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(yol);
        bool yeni = m == null;
        if (yeni) m = new Mesh { name = "Ates_KorYatak" };
        m.Clear();
        const int halka = 8, dilim = 36;
        var v = new List<Vector3> { new Vector3(0f, 0.16f, 0f) };
        var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        for (int h = 1; h <= halka; h++)
        {
            float r = h / (float)halka;
            for (int d = 0; d < dilim; d++)
            {
                float a = d * Mathf.PI * 2f / dilim;
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float tepe = 0.16f * (1f - r * r);
                float puruz = h == halka ? 0f : (Mathf.PerlinNoise(x * 3.1f + 5f, z * 3.1f + 9f) - 0.5f) * 0.1f;
                v.Add(new Vector3(x, tepe + puruz, z));
                uv.Add(new Vector2(x * 0.5f + 0.5f, z * 0.5f + 0.5f));
            }
        }
        var t = new List<int>();
        for (int d = 0; d < dilim; d++) { t.Add(0); t.Add(1 + (d + 1) % dilim); t.Add(1 + d); }
        for (int h = 1; h < halka; h++)
        {
            int i0 = 1 + (h - 1) * dilim, i1 = 1 + h * dilim;
            for (int d = 0; d < dilim; d++)
            {
                int d1 = (d + 1) % dilim;
                t.Add(i0 + d); t.Add(i0 + d1); t.Add(i1 + d);
                t.Add(i0 + d1); t.Add(i1 + d1); t.Add(i1 + d);
            }
        }
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        if (yeni) AssetDatabase.CreateAsset(m, yol);
        else EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ prefab
    static void Prefab(Ayar a)
    {
        var kok = new GameObject(Path.GetFileNameWithoutExtension(a.yol));
        float k = a.boy;
        if (a.yatak > 0f)
        {
            var y = new GameObject("KorYatagi");
            y.transform.SetParent(kok.transform, false);
            y.transform.localPosition = new Vector3(0f, -a.yatakDerinlik, 0f);
            y.transform.localScale = Vector3.one * a.yatak;
            y.AddComponent<MeshFilter>().sharedMesh = yatakMesh;
            var r = y.AddComponent<MeshRenderer>();
            r.sharedMaterial = mKor;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        if (a.yanik > 0f)
        {
            var y = new GameObject("YanikIzi");
            y.transform.SetParent(kok.transform, false);
            y.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            y.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            y.transform.localScale = Vector3.one * a.yanik * 2f;
            y.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var r = y.AddComponent<MeshRenderer>();
            r.sharedMaterial = mYanik;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ana alevler: dik duran, ayağı kökte, aşağıdan yukarı yalayan
        var alev = Sistem(kok.transform, "Alev", mAlev, a.yatak > 0f ? -0.05f : 0f, a, 1f);
        {
            var ana = alev.main;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.05f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.3f * Mathf.Sqrt(k), 0.75f * Mathf.Sqrt(k));
            // boylar geniş aralıkta: tepeler düz bir şerit değil, dalgalı dil dil olsun
            ana.startSize = new ParticleSystem.MinMaxCurve(0.55f * k, 1.25f * k);
            ana.startRotation = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.7f), new Color(1f, 0.72f, 0.54f));
            ana.maxParticles = 80;
            var em = alev.emission; em.rateOverTime = a.alev;
            Boy(alev, new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.7f));
            Renk(alev, new[] { (new Color(1f, 1f, 1f), 0f), (new Color(1f, 0.85f, 0.72f), 0.6f), (new Color(0.85f, 0.5f, 0.35f), 1f) },
                       new[] { (0f, 0f), (1f, 0.12f), (0.9f, 0.55f), (0f, 1f) });
            Sayfa(alev, 8, 8, 0.5f);
            Gurultu(alev, 0.08f * k, 1.6f, 0.8f);
            var r = alev.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            // artı: görüntü parçacığın üstüne kalkar, alevin ayağı çıkış noktasında durur
            r.pivot = new Vector3(0f, 0.4f, 0f);
            r.flip = new Vector3(0.5f, 0f, 0f);
            r.sortingFudge = -4f;
            Akis(r, true);
        }

        // geniş taban alevi: ağzı / yatağı doldurur
        var tb = Sistem(kok.transform, "AlevTaban", mTaban, a.tabanY, a, a.tabanAlan);
        {
            var ana = tb.main;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.18f * Mathf.Sqrt(k));
            ana.startSize = new ParticleSystem.MinMaxCurve(0.8f * k * a.tabanBoy, 1.05f * k * a.tabanBoy);
            ana.startRotation = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.86f, 0.72f), new Color(1f, 0.76f, 0.58f));
            ana.maxParticles = 40;
            var em = tb.emission; em.rateOverTime = a.taban;
            Boy(tb, new Keyframe(0f, 0.7f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0.8f));
            Renk(tb, new[] { (new Color(1f, 1f, 1f), 0f), (new Color(1f, 0.8f, 0.65f), 1f) },
                     new[] { (0f, 0f), (0.85f, 0.15f), (0.75f, 0.6f), (0f, 1f) });
            Sayfa(tb, 8, 8, 0.5f);
            var r = tb.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            r.pivot = new Vector3(0f, 0.35f, 0f);
            r.flip = new Vector3(0.5f, 0f, 0f);
            r.sortingFudge = -3f;
            Akis(r, true);
        }
        float taban = 0f;

        // ayrı ışıltı katmanı yok: uzaktan alevin üstünde havada duran turuncu top gibi görünüyordu (haleyi bloom veriyor)

        // kıvılcımlar: yükselip savrulur, kızarıp söner
        var kv = Sistem(kok.transform, "Kivilcim", mKivilcim, taban + 0.1f, a, 0.8f);
        {
            var ana = kv.main;
            ana.simulationSpace = ParticleSystemSimulationSpace.World;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.2f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.9f * Mathf.Sqrt(k), 2.2f * Mathf.Sqrt(k));
            ana.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.016f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.25f), new Color(1f, 0.42f, 0.15f));
            ana.gravityModifier = -0.06f;
            ana.maxParticles = 120;
            var em = kv.emission;
            em.rateOverTime = a.kivilcim;
            var p = new ParticleSystem.Burst(0.4f, (short)Mathf.Max(2, a.kivilcim * 0.4f), (short)Mathf.Max(4, a.kivilcim), 6, 0.85f) { probability = 0.6f };
            em.SetBursts(new[] { p });
            var sh = kv.shape; sh.angle = 18f;
            Boy(kv, new Keyframe(0f, 1f), new Keyframe(1f, 0.35f));
            Renk(kv, new[] { (new Color(1f, 0.8f, 0.55f), 0f), (new Color(1f, 0.38f, 0.1f), 0.35f), (new Color(0.6f, 0.08f, 0.02f), 1f) },
                     new[] { (1f, 0f), (1f, 0.65f), (0f, 1f) });
            Gurultu(kv, 0.7f, 0.9f, 0.6f);
            var r = kv.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.018f;
            r.lengthScale = 1f;
            r.sortingFudge = -6f;
            Akis(r, false);
        }

        // duman: alevin (ve ışığın) üstünden yükselir, rüzgârla kayar; ateşin ışığını alır
        var dm = Sistem(kok.transform, "Duman", mDuman, taban + 0.95f * k, a, 0.6f);
        {
            var ana = dm.main;
            ana.simulationSpace = ParticleSystemSimulationSpace.World;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(a.dumanOmur * 0.8f, a.dumanOmur * 1.2f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * Mathf.Sqrt(k), 0.9f * Mathf.Sqrt(k));
            ana.startSize = new ParticleSystem.MinMaxCurve(0.5f * a.dumanBoy, 0.85f * a.dumanBoy);
            ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.185f, 0.17f), new Color(0.3f, 0.285f, 0.27f));
            ana.maxParticles = 80;
            var em = dm.emission; em.rateOverTime = a.duman;
            var sh = dm.shape; sh.angle = 10f;
            Boy(dm, new Keyframe(0f, 0.45f), new Keyframe(1f, 2.8f));
            Renk(dm, new[] { (Color.white, 0f), (Color.white, 1f) }, new[] { (0f, 0f), (0.42f, 0.15f), (0.26f, 0.5f), (0f, 1f) });
            var rol = dm.rotationOverLifetime; rol.enabled = true; rol.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
            var vol = dm.velocityOverLifetime;
            vol.enabled = true;
            vol.space = ParticleSystemSimulationSpace.World;
            vol.x = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
            vol.y = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            vol.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            Gurultu(dm, 0.25f, 0.45f, 0.25f);
            if (dumanOrnegi != null)
            {
                var o = dumanOrnegi.textureSheetAnimation;
                var s = dm.textureSheetAnimation;
                s.enabled = true;
                s.mode = o.mode; s.numTilesX = o.numTilesX; s.numTilesY = o.numTilesY;
                s.animation = o.animation; s.frameOverTime = o.frameOverTime; s.startFrame = o.startFrame; s.cycleCount = o.cycleCount;
            }
            var r = dm.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingFudge = 4f;
            Akis(r, false, true);
        }

        PrefabUtility.SaveAsPrefabAsset(kok, a.yol);
        Object.DestroyImmediate(kok);
    }

    // yerel +Z yukarı bakan, döngülü, önceden ısınmış sistem
    static ParticleSystem Sistem(Transform ust, string ad, Material m, float y, Ayar a, float alanCarpani)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(ust, false);
        g.transform.localPosition = new Vector3(0f, y, 0f);
        g.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.prewarm = true;
        ana.playOnAwake = true;
        ana.scalingMode = ParticleSystemScalingMode.Hierarchy;
        ana.simulationSpace = ParticleSystemSimulationSpace.Local;
        var sh = ps.shape;
        sh.enabled = true;
        if (a.kutu.x > 0f)
        {
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(a.kutu.x * alanCarpani, a.kutu.y * alanCarpani, 0.05f);
        }
        else
        {
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 4f;
            sh.radius = Mathf.Max(0.01f, a.yaricap * alanCarpani);
            sh.radiusThickness = 1f;
        }
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.maxParticleSize = 3f;
        return ps;
    }

    static void Boy(ParticleSystem ps, params Keyframe[] k)
    {
        var s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(k));
    }

    static void Renk(ParticleSystem ps, (Color c, float t)[] renk, (float a, float t)[] alfa)
    {
        var g = new Gradient();
        g.SetKeys(renk.Select(x => new GradientColorKey(x.c, x.t)).ToArray(), alfa.Select(x => new GradientAlphaKey(x.a, x.t)).ToArray());
        var c = ps.colorOverLifetime;
        c.enabled = true;
        c.color = new ParticleSystem.MinMaxGradient(g);
    }

    // kare dizisi: ömür boyunca sayfanın 'oran'ı kadarı oynar, rastgele kareden başlar
    static void Sayfa(ParticleSystem ps, int x, int y, float oran)
    {
        var s = ps.textureSheetAnimation;
        s.enabled = true;
        s.mode = ParticleSystemAnimationMode.Grid;
        s.numTilesX = x;
        s.numTilesY = y;
        s.animation = ParticleSystemAnimationType.WholeSheet;
        s.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, oran));
        s.startFrame = new ParticleSystem.MinMaxCurve(0f, x * y - 1);
        s.cycleCount = 1;
    }

    static void Gurultu(ParticleSystem ps, float guc, float frekans, float kayma)
    {
        var n = ps.noise;
        n.enabled = true;
        n.strength = guc;
        n.frequency = frekans;
        n.scrollSpeed = kayma;
        n.damping = true;
        n.octaveCount = 1;
        n.quality = ParticleSystemNoiseQuality.Medium;
    }

    static void Akis(ParticleSystemRenderer r, bool sayfaKarisim, bool normal = false)
    {
        var s = new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position };
        if (normal || sayfaKarisim) s.Add(ParticleSystemVertexStream.Normal);
        s.Add(ParticleSystemVertexStream.Color);
        s.Add(ParticleSystemVertexStream.UV);
        if (sayfaKarisim) { s.Add(ParticleSystemVertexStream.UV2); s.Add(ParticleSystemVertexStream.AnimBlend); }
        r.SetActiveVertexStreams(s);
    }

    // ------------------------------------------------------------------ sahneye koyma
    public static GameObject Koy(string prefab, Vector3 p, Transform ust, float yon = 0f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        if (pf == null) { Debug.LogWarning("ateş prefabı yok: " + prefab); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, ust != null ? ust.gameObject.scene : EditorSceneManager.GetActiveScene());
        if (ust != null) g.transform.SetParent(ust, false);
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yon, 0f));
        return g;
    }

    // varilin ağzının ortası
    public static Vector3 VarilAgzi(GameObject varil)
    {
        var rs = varil.GetComponentsInChildren<MeshRenderer>();
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return new Vector3(b.center.x, b.max.y, b.center.z);
    }

    // yanmış arabanın üstünde (kaput ve kabin) yüzeye oturan iki nokta
    public static List<Vector3> AracNoktalari(GameObject arac)
    {
        var sonuc = new List<Vector3>();
        var mf = arac.GetComponentsInChildren<MeshFilter>().OrderByDescending(m => m.sharedMesh != null ? m.sharedMesh.bounds.size.sqrMagnitude : 0f).FirstOrDefault();
        if (mf == null || mf.sharedMesh == null) return sonuc;
        var mc = mf.gameObject.AddComponent<MeshCollider>();
        mc.sharedMesh = mf.sharedMesh;
        // oyun modunda yeni çarpıştırıcı fizik sahnesine ancak eşitlenince girer
        Physics.SyncTransforms();
        Bounds yb = mf.sharedMesh.bounds;
        // fbx kökü döndürülmüş olabilir: dünyada yatayda en uzun olan yerel ekseni al
        Vector3 eksen = Vector3.forward;
        float uzun = 0f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 d = Vector3.zero;
            d[i] = yb.size[i];
            Vector3 w = mf.transform.TransformVector(d);
            w.y = 0f;
            if (w.magnitude > uzun) { uzun = w.magnitude; eksen = w.normalized; }
        }
        Vector3 merkez = mf.transform.TransformPoint(yb.center);
        foreach (float o in new[] { 0.3f, -0.08f })
        {
            Vector3 q = merkez + eksen * (o * uzun);
            if (mc.Raycast(new Ray(new Vector3(q.x, merkez.y + 5f, q.z), Vector3.down), out RaycastHit h, 12f))
                sonuc.Add(h.point - Vector3.up * 0.03f);
        }
        Object.DestroyImmediate(mc);
        return sonuc;
    }

    // sahnedeki eski paket alevlerini (varil: MediumFlames, yanmış araba: TinyFlames) yenileriyle değiştirir
    [MenuItem("Oyun/Ateş/Bu sahnedeki ateşleri yenile")]
    public static void SahneMenu() => Debug.Log(SahneyiYenile());

    // batch: prefabları kur, iki haritadaki eski alevleri değiştir, kaydet. -atesLog <dosya>
    public static void Batch()
    {
        var sb = new StringBuilder();
        try
        {
            Kur();
            foreach (var s in new[] { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" })
            {
                var sahne = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                sb.AppendLine("== " + s);
                sb.Append(SahneyiYenile());
                EditorSceneManager.MarkSceneDirty(sahne);
                EditorSceneManager.SaveScene(sahne);
            }
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); }
        var arg = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(arg, "-atesLog");
        if (i >= 0 && i + 1 < arg.Length) File.WriteAllText(arg[i + 1], sb.ToString());
        EditorApplication.Exit(sb.ToString().Contains("HATA") ? 1 : 0);
    }

    public static string SahneyiYenile()
    {
        var sb = new StringBuilder();
        var eskiler = Object.FindObjectsOfType<ParticleSystem>(true)
            .Where(p => (p.name == "MediumFlames" || p.name == "TinyFlames") && (p.transform.parent == null || p.transform.parent.GetComponent<ParticleSystem>() == null))
            .Select(p => p.gameObject).Distinct().ToList();
        var variller = Object.FindObjectsOfType<Transform>(true).Where(t => t.name == "barrel_stove" && t.GetComponent<MeshRenderer>() == null).ToList();
        var araclar = Object.FindObjectsOfType<Transform>(true).Where(t => t.name == "covered_car" && t.GetComponent<MeshRenderer>() == null).ToList();
        foreach (var e in eskiler)
        {
            Transform ust = e.transform.parent;
            Vector3 p = e.transform.position;
            if (e.name == "MediumFlames")
            {
                var v = variller.OrderBy(t => Duz(t.position - p)).FirstOrDefault();
                if (v == null || Duz(v.position - p) > 0.6f) { sb.AppendLine("UYARI varil bulunamadi " + p.ToString("F2")); continue; }
                Vector3 agiz = VarilAgzi(v.gameObject);
                Koy(Varil, agiz, ust, Random.Range(0f, 360f));
                sb.AppendLine("varil ates " + agiz.ToString("F2") + " (eski " + p.ToString("F2") + ")");
            }
            else
            {
                var arac = araclar.OrderBy(t => Duz(t.position - p)).FirstOrDefault();
                if (arac == null || Duz(arac.position - p) > 3f) { sb.AppendLine("UYARI araba bulunamadi " + p.ToString("F2")); continue; }
                var noktalar = AracNoktalari(arac.gameObject);
                if (noktalar.Count == 0) { sb.AppendLine("UYARI araba yuzeyi bulunamadi " + arac.position.ToString("F2")); continue; }
                foreach (var n in noktalar)
                {
                    Koy(Kucuk, n, ust, Random.Range(0f, 360f));
                    sb.AppendLine("araba ates " + n.ToString("F2") + " (eski " + p.ToString("F2") + ")");
                }
            }
            Object.DestroyImmediate(e);
        }
        return sb.ToString();
    }

    static float Duz(Vector3 d) => new Vector2(d.x, d.z).magnitude;
}
