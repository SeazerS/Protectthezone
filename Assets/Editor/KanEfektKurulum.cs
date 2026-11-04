using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// zombi kanı: yara / leke malzemeleri ve fışkırma prefabı (Resources/Efektler)
public static class KanEfektKurulum
{
    const string Doku = "Assets/Images/Efekt/";
    const string Hedef = "Assets/Resources/Efektler/";

    [MenuItem("Oyun/Silah/Kan efektlerini kur")]
    public static void Kur()
    {
        Directory.CreateDirectory(Hedef + "Malzeme");
        AssetDatabase.Refresh();
        var yara = DokuAl("kan_yara.png", false, 1024);
        var yaraN = DokuAl("kan_yara_n.png", true, 1024);
        var akinti = DokuAl("kan_akinti.png", false, 1024);
        var akintiN = DokuAl("kan_akinti_n.png", true, 1024);
        var leke = DokuAl("kan_leke.png", false, 1024);
        var damla = DokuAl("kan_damla.png", false, 64);
        var sis = DokuAl("kan_sis.png", false, 128);

        YuzeyMalzemesi("Kan_Yara", yara, yaraN, 0.7f, 3001);
        YuzeyMalzemesi("Kan_Akinti", akinti, akintiN, 0.8f, 3002);
        YuzeyMalzemesi("Kan_Leke", leke, null, 0.82f, 3000);
        var mDamla = ParcacikMalzemesi("Kan_Damla", damla);
        var mSis = ParcacikMalzemesi("Kan_Sis", sis);
        Fiskirma(mDamla, mSis);
        AssetDatabase.SaveAssets();
        Debug.Log("[Kan] efektler kuruldu");
    }

    public static void Batch()
    {
        try { Kur(); }
        catch (Exception e) { Debug.LogError(e); }
        EditorApplication.Exit(0);
    }

    static Texture2D DokuAl(string ad, bool normal, int boy)
    {
        string yol = Doku + ad;
        var ti = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (ti == null) throw new Exception("doku yok: " + yol);
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (!normal) { ti.sRGBTexture = true; ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; }
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = true;
        ti.maxTextureSize = boy;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Al(string ad, string shader)
    {
        string yol = Hedef + "Malzeme/" + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find(shader)) { name = ad }; AssetDatabase.CreateAsset(m, yol); }
        m.shader = Shader.Find(shader);
        return m;
    }

    // ıslak, ışık alan saydam yüzey (yara, leke)
    static void YuzeyMalzemesi(string ad, Texture2D d, Texture2D n, float puruz, int sira)
    {
        var m = Al(ad, "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", d);
        m.SetTexture("_MainTex", d);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", n);
        m.SetFloat("_BumpScale", 1f);
        m.SetFloat("_Smoothness", puruz);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        // açık kalırsa saydam kenar beyazlaşıyor
        m.SetFloat("_BlendModePreserveSpecular", 0f);
        m.SetFloat("_ReceiveShadows", 1f);
        BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
        m.renderQueue = sira;
        EditorUtility.SetDirty(m);
    }

    static Material ParcacikMalzemesi(string ad, Texture2D d)
    {
        var m = Al(ad, "Universal Render Pipeline/Particles/Unlit");
        m.SetTexture("_BaseMap", d);
        m.SetTexture("_MainTex", d);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHAMODULATE_ON");
        m.DisableKeyword("_SOFTPARTICLES_ON");
        if (m.HasProperty("_SoftParticlesEnabled")) m.SetFloat("_SoftParticlesEnabled", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3002;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Fiskirma(Material damla, Material sis)
    {
        var kok = new GameObject("KanFiskirma");
        try
        {
            // iri damlalar: yerçekimiyle düşer, hızla uzar, zemine çarpınca kaybolur
            var d = Sistem(kok, 0.45f, new ParticleSystem.MinMaxCurve(0.35f, 0.75f), new ParticleSystem.MinMaxCurve(1.6f, 4.6f),
                new ParticleSystem.MinMaxCurve(0.012f, 0.03f), 1f, 14, 24, 26f, damla,
                new Color(0.42f, 0.025f, 0.02f), new Color(0.26f, 0.01f, 0.01f));
            var dr = d.GetComponent<ParticleSystemRenderer>();
            dr.renderMode = ParticleSystemRenderMode.Stretch;
            dr.velocityScale = 0.035f;
            dr.lengthScale = 1.2f;
            var col = d.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.lifetimeLoss = 1f;
            col.collidesWith = Physics.DefaultRaycastLayers;

            // ince püskürtü: hızlı, kısa
            var go2 = new GameObject("Puskurtu");
            go2.transform.SetParent(kok.transform, false);
            var p = Sistem(go2, 0.2f, new ParticleSystem.MinMaxCurve(0.12f, 0.3f), new ParticleSystem.MinMaxCurve(3f, 7f),
                new ParticleSystem.MinMaxCurve(0.005f, 0.011f), 0.5f, 20, 30, 38f, damla,
                new Color(0.5f, 0.04f, 0.03f), new Color(0.3f, 0.015f, 0.012f));
            var pr = p.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.velocityScale = 0.02f;
            pr.lengthScale = 1f;

            // kan sisi: kısa, yayılan
            var go3 = new GameObject("Sis");
            go3.transform.SetParent(kok.transform, false);
            var s = Sistem(go3, 0.2f, new ParticleSystem.MinMaxCurve(0.25f, 0.45f), new ParticleSystem.MinMaxCurve(0.3f, 0.9f),
                new ParticleSystem.MinMaxCurve(0.1f, 0.22f), 0.04f, 2, 3, 30f, sis,
                new Color(0.38f, 0.03f, 0.03f, 0.55f), new Color(0.28f, 0.02f, 0.02f, 0.4f));
            var boy = s.sizeOverLifetime;
            boy.enabled = true;
            boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.8f));
            var main = s.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);

            PrefabUtility.SaveAsPrefabAsset(kok, Hedef + "KanFiskirma.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(kok); }
    }

    static ParticleSystem Sistem(GameObject go, float sure, ParticleSystem.MinMaxCurve omur, ParticleSystem.MinMaxCurve hiz,
        ParticleSystem.MinMaxCurve boy, float yercekimi, short enAz, short enCok, float aci, Material mat, Color c1, Color c2)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = sure;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = omur;
        main.startSpeed = hiz;
        main.startSize = boy;
        main.gravityModifier = yercekimi;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 64;
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, enAz, enCok) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = aci;
        sh.radius = 0.012f;
        var renk = ps.colorOverLifetime;
        renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
        renk.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }
}
