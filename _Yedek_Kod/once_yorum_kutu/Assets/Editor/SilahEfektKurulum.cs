using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

// Silah efektlerini uretir (Assets/Resources/Efektler): namlu alevi, iz mermisi, yuzeye gore isabetler.
// Kaynak: Unity Particle Pack (URP'ye cevrilmis) silah efektleri; parcacik sistemleri demo duzeninden (hedef kure
// icinde, kaydirilmis cocuklar) temiz, sifir konumlu kopyalara alinir ve oyunun olcegine gore ayarlanir.
// Menu: Oyun > Silah > Efektleri kur  (tekrar calistirilabilir)
public static class SilahEfektKurulum
{
    const string Paket = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Weapon Effects/Prefabs/";
    const string Hedef = "Assets/Resources/Efektler/";

    [MenuItem("Oyun/Silah/Efektleri kur")]
    public static void Kur()
    {
        Directory.CreateDirectory(Hedef);
        NamluAlevi();
        IzliMermi();
        Isabet("Isabet_Beton", "StoneImpacts", 1f);
        Isabet("Isabet_Metal", "MetalImpacts", 1f);
        Isabet("Isabet_Ahsap", "WoodImpacts", 1f);
        AssetDatabase.SaveAssets();
        Debug.Log("SilahEfektKurulum: efektler kuruldu (" + Hedef + ")");
    }

    public static void KurBatch()
    {
        Kur();
        EditorApplication.Exit(0);
    }

    // Kalici kursun izi malzemeleri (Assets/Images/Efekt/iz_*.png, _Yedek_Kod\Arac_30_10\iz_doku.py) ve isabet prefablarindan
    // eski parcacik "Decal"in kaldirilmasi. Tekrar calistirilabilir.
    [MenuItem("Oyun/Silah/Kursun izlerini kur")]
    public static void KursunIzleriKur()
    {
        Directory.CreateDirectory(Hedef + "Malzeme/");
        foreach (var (ad, doku) in new[] { ("KursunIzi_Beton", "iz_beton"), ("KursunIzi_Metal", "iz_metal"), ("KursunIzi_Ahsap", "iz_ahsap") })
        {
            string tYol = "Assets/Images/Efekt/" + doku + ".png";
            if (AssetImporter.GetAtPath(tYol) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tYol);
            if (tex == null) { Debug.LogError("[KursunIzi] doku yok: " + tYol); continue; }
            string yol = Hedef + "Malzeme/" + ad + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, yol); }
            m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);                   // saydam, normal alfa karisimi
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_BlendModePreserveSpecular", 0f);   // saydam kisimda parlak dikdortgen olmasin
            m.SetFloat("_Smoothness", 0.15f);
            m.SetFloat("_Metallic", ad.EndsWith("Metal") ? 0.4f : 0f);
            m.SetFloat("_Cull", 2f);
            m.SetFloat("_ReceiveShadows", 1f);
            BaseShaderGUI.SetMaterialKeywords(m, UnityEditor.Rendering.Universal.ShaderGUI.LitGUI.SetMaterialKeywords);
            m.renderQueue = 3004;
            EditorUtility.SetDirty(m);
        }
        foreach (string ad in new[] { "Isabet_Beton", "Isabet_Metal", "Isabet_Ahsap" })
        {
            string yol = Hedef + ad + ".prefab";
            if (!File.Exists(yol)) continue;
            var kok = PrefabUtility.LoadPrefabContents(yol);
            foreach (var ps in kok.GetComponentsInChildren<ParticleSystem>(true).Where(p => p.name == "Decal").ToArray()) Object.DestroyImmediate(ps.gameObject);
            PrefabUtility.SaveAsPrefabAsset(kok, yol);
            PrefabUtility.UnloadPrefabContents(kok);
        }
        foreach (string eski in new[] { "BulletDecalMetal_D", "BulletDecalStone_D", "BulletDecalWood_D" })
            AssetDatabase.DeleteAsset(Hedef + "Malzeme/" + eski + ".mat");
        AssetDatabase.SaveAssets();
        Debug.Log("SilahEfektKurulum: kursun izi malzemeleri kuruldu, isabet prefablarindan Decal cikarildi");
    }

    public static void KursunIzleriKurBatch()
    {
        KursunIzleriKur();
        EditorApplication.Exit(0);
    }

    static GameObject Kaynak(string ad) => AssetDatabase.LoadAssetAtPath<GameObject>(Paket + ad + ".prefab");

    static ParticleSystem Bul(GameObject kok, string ad) =>
        kok.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault(p => p.name == ad);

    // Parcacik sistemini + renderer'ini yeni bir objeye kopyalar (alt yayici baglantilari kopardilir).
    static ParticleSystem Kopya(ParticleSystem kaynak, Transform ust, string ad)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(ust, false);
        go.transform.localScale = kaynak.transform.localScale;
        var ps = go.AddComponent<ParticleSystem>();
        ComponentUtility.CopyComponent(kaynak);
        ComponentUtility.PasteComponentValues(ps);
        var r = go.GetComponent<ParticleSystemRenderer>();
        ComponentUtility.CopyComponent(kaynak.GetComponent<ParticleSystemRenderer>());
        ComponentUtility.PasteComponentValues(r);
        var se = ps.subEmitters;
        se.enabled = false;
        var ana = ps.main;
        ana.playOnAwake = false;
        ana.loop = false;
        ana.scalingMode = ParticleSystemScalingMode.Hierarchy;
        return ps;
    }

    static ParticleSystem.MinMaxCurve Aralik(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);

    static void Patlama(ParticleSystem ps, int adet)
    {
        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 0f;
        em.rateOverDistance = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)adet) });
    }

    // ---- namlu alevi: on alev (uzatilmis) + karsidan alev yildizi + kivilcim + duman + isik
    static void NamluAlevi()
    {
        var kok = new GameObject("NamluAlevi");
        var efekt = kok.AddComponent<NamluEfekti>();
        var mf = Kaynak("MuzzleFlash01");
        var metal = Kaynak("MetalImpacts");
        var tas = Kaynak("StoneImpacts");

        var alev = Kopya(mf.GetComponent<ParticleSystem>(), kok.transform, "Alev");
        {
            var m = alev.main;
            m.duration = 0.1f;
            m.startLifetime = Aralik(0.035f, 0.055f);
            m.startSize = Aralik(0.18f, 0.27f);
            m.startSpeed = 0f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startRotation = Aralik(0f, Mathf.PI * 2f);
            m.startColor = new Color(1f, 0.74f, 0.42f, 1f);
            Patlama(alev, 1);
        }
        var bas = Kopya(Bul(mf, "FlashHeadon"), kok.transform, "Bas");
        {
            var m = bas.main;
            m.duration = 0.1f;
            m.startLifetime = Aralik(0.03f, 0.05f);
            m.startSize = Aralik(0.12f, 0.2f);
            m.startSpeed = 0f;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            m.startRotation = Aralik(0f, Mathf.PI * 2f);
            m.startColor = new Color(1f, 0.82f, 0.55f, 0.9f);
            Patlama(bas, 1);
        }
        var kivilcim = Kopya(Bul(metal, "Sparks"), kok.transform, "Kivilcim");
        {
            var m = kivilcim.main;
            m.duration = 0.1f;
            m.startLifetime = Aralik(0.05f, 0.14f);
            m.startSpeed = Aralik(5f, 13f);
            m.startSize = Aralik(0.006f, 0.014f);
            m.startColor = new Color(1f, 0.62f, 0.28f, 1f);
            m.gravityModifier = 0.6f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            Patlama(kivilcim, 9);
            EklemeliYap(kivilcim);
            var sh = kivilcim.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 14f;
            sh.radius = 0.01f;
            sh.rotation = Vector3.zero;
            sh.position = Vector3.zero;
        }
        var duman = Kopya(Bul(tas, "Dust"), kok.transform, "Duman");
        {
            var m = duman.main;
            m.duration = 0.2f;
            m.startLifetime = Aralik(0.8f, 1.4f);
            m.startSpeed = Aralik(0.3f, 1.3f);
            m.startSize = Aralik(0.1f, 0.2f);
            m.startColor = new Color(0.62f, 0.6f, 0.58f, 0.22f);
            m.gravityModifier = -0.02f;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            Patlama(duman, 3);
            var sh = duman.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 12f;
            sh.radius = 0.02f;
            sh.rotation = Vector3.zero;
            sh.position = Vector3.zero;
            var boy = duman.sizeOverLifetime;
            boy.enabled = true;
            boy.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1f)));
            var hiz = duman.limitVelocityOverLifetime;
            hiz.enabled = true;
            hiz.limit = 0.25f;
            hiz.dampen = 0.15f;
            var renk = duman.colorOverLifetime;
            renk.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            renk.color = g;
        }
        var isikGo = new GameObject("Isik");
        isikGo.transform.SetParent(kok.transform, false);
        isikGo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        var isik = isikGo.AddComponent<Light>();
        isik.type = LightType.Point;
        isik.color = new Color(1f, 0.72f, 0.42f);
        isik.range = 6f;
        isik.intensity = 0f;
        isik.shadows = LightShadows.None;
        isik.enabled = false;

        // Paketin alev dokusu ozel bir renk esleme shader'i icin kodlanmis (URP'de yesil hale): kendi dokumuz
        // (Assets/Images/Efekt/namlu_yildiz.png, _Yedek_Kod\Arac_30_10\namlu_doku.py). Alev: genis yumusak parlama, bas: keskin yildiz.
        var yildiz = YildizMalzemesi();
        foreach (var p in new[] { alev, bas })
        {
            var r = p.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sharedMaterials = new[] { yildiz };
            // paket dokusu 2x2 kare sayfasiydi; bizimki tek kare (acik kalirsa yildizin ceyregi "V" gibi gorunuyor)
            var sayfa = p.textureSheetAnimation;
            sayfa.enabled = false;
        }
        {
            var m = alev.main;
            m.startSize = Aralik(0.3f, 0.42f);
            m.startColor = new Color(1f, 0.7f, 0.4f, 0.45f);
        }

        efekt.parcaciklar = new[] { alev, bas, kivilcim, duman };
        efekt.isik = isik;
        Kaydet(kok, "NamluAlevi");
    }

    // ---- iz mermisi: tek parcacik sistemi, her mermi Emit ile (hiz + omur kodla)
    static void IzliMermi()
    {
        var kok = new GameObject("IzliMermi");
        var ps = kok.AddComponent<ParticleSystem>();
        var m = ps.main;
        m.playOnAwake = false;
        m.loop = false;
        m.duration = 1f;
        m.startLifetime = 0.1f;
        m.startSpeed = 0f;
        m.startSize = 0.028f;
        m.startColor = new Color(1f, 0.86f, 0.6f, 0.9f);
        m.simulationSpace = ParticleSystemSimulationSpace.World;
        m.maxParticles = 96;
        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.enabled = false;
        var r = kok.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.006f;
        r.lengthScale = 1f;
        r.sharedMaterial = Eklemeli(AssetDatabase.LoadAssetAtPath<Material>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Weapon Effects/Materials/MetalSparks.mat"));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        Kaydet(kok, "IzliMermi");
    }

    // ---- isabet: paketin HitEffect sistemi ve cocuklari (toz, kivilcim / moloz / kiymik, kursun izi), sifir konumda.
    // +z yuzey normali (SilahTemel LookRotation(hit.normal) ile dondurur).
    static void Isabet(string ad, string kaynakAd, float olcek)
    {
        var kaynak = Kaynak(kaynakAd);
        var hit = Bul(kaynak, "HitEffect");
        var kok = new GameObject(ad);
        var ps = kok.AddComponent<ParticleSystem>();
        ComponentUtility.CopyComponent(hit);
        ComponentUtility.PasteComponentValues(ps);
        ComponentUtility.CopyComponent(hit.GetComponent<ParticleSystemRenderer>());
        ComponentUtility.PasteComponentValues(kok.GetComponent<ParticleSystemRenderer>());
        var se = ps.subEmitters;
        se.enabled = false;
        var m = ps.main;
        m.playOnAwake = false;
        m.loop = false;
        m.scalingMode = ParticleSystemScalingMode.Hierarchy;
        kok.transform.localScale = Vector3.one * olcek;
        foreach (Transform c in hit.transform)
        {
            var cps = c.GetComponent<ParticleSystem>();
            if (cps == null) continue;
            // paketin parcacik "Decal"i (3-5 sn, yuzeye gore donusu hatali) kullanilmaz: kalici iz KursunIzi.cs
            if (c.name == "Decal") continue;
            var k = Kopya(cps, kok.transform, c.name);
            k.transform.localPosition = Vector3.zero;
            k.transform.localRotation = c.localRotation;
            // moloz / kiymiklar paketteki demo boyunda iri (yakindan ~10 cm'lik taslar): yarisi
            if (c.name == "ImpactDebris" || c.name == "WoodSplinters")
            {
                var km = k.main;
                km.startSizeMultiplier *= 0.5f;
            }
            // toz: bembeyaz degil, yuzeyin rengine yakin gri-kahve ve biraz daha saydam
            if (c.name == "Dust")
            {
                var km = k.main;
                Color r0 = km.startColor.color;
                km.startColor = new Color(0.62f, 0.58f, 0.52f, r0.a * 0.75f);
            }
            if (c.name == "Sparks") EklemeliYap(k);
        }
        Kaydet(kok, ad);
    }

    static void Kaydet(GameObject kok, string ad)
    {
        foreach (var r in kok.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            if (r.sharedMaterial != null && r.sharedMaterial.name.EndsWith("_Ek")) continue;   // toplamali, hazir
            r.sharedMaterials = r.sharedMaterials.Select(Duzelt).ToArray();
            if (r.trailMaterial != null) r.trailMaterial = Duzelt(r.trailMaterial);
        }
        PrefabUtility.SaveAsPrefabAsset(kok, Hedef + ad + ".prefab");
        Object.DestroyImmediate(kok);
    }

    // Paketin bazi saydam malzemeleri "onceden carpilmis alfa" (premultiply) + yumusak parcacik kullaniyor: dokulari buna
    // gore hazirlanmadigi icin saydam kenarlar BEYAZ KARE gorunuyor (toz, duman, kursun izi); yumusak parcacik da derinlik
    // dokusu olmayan kalitelerde kenari keser. Duzeltilmis kopyasi: normal alfa karisimi, yumusak parcacik kapali.
    static Material Duzelt(Material m)
    {
        if (m == null) return null;
        // Duz "Lit" (parcacik olmayan) shader'li parcacik malzemesi (moloz): dokunun saydam arka plani kesilmiyor, her
        // tas kare gorunuyor. Parcacik Lit + alfa kesme (cutout) kopyasi.
        if (m.shader != null && m.shader.name == "Universal Render Pipeline/Lit")
        {
            string kyol = Hedef + "Malzeme/" + m.name + "_D.mat";
            Directory.CreateDirectory(Hedef + "Malzeme/");
            var c = AssetDatabase.LoadAssetAtPath<Material>(kyol);
            if (c == null)
            {
                c = new Material(Shader.Find("Universal Render Pipeline/Particles/Lit")) { name = m.name + "_D" };
                AssetDatabase.CreateAsset(c, kyol);
            }
            Texture ana = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
            c.SetTexture("_BaseMap", ana);
            c.SetTexture("_MainTex", ana);
            if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null)
            {
                c.SetTexture("_BumpMap", m.GetTexture("_BumpMap"));
                c.EnableKeyword("_NORMALMAP");
            }
            c.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
            c.SetFloat("_Surface", 0f);
            c.SetFloat("_AlphaClip", 1f);
            c.SetFloat("_Cutoff", 0.45f);
            c.EnableKeyword("_ALPHATEST_ON");
            c.SetFloat("_ZWrite", 1f);
            c.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            c.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
            c.SetOverrideTag("RenderType", "TransparentCutout");
            c.renderQueue = 2450;
            EditorUtility.SetDirty(c);
            return c;
        }
        bool onceden = m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON") || (m.HasProperty("_Blend") && m.GetFloat("_Blend") == 1f && m.GetFloat("_Surface") == 1f);
        bool yumusak = m.IsKeywordEnabled("_SOFTPARTICLES_ON");
        if (!onceden && !yumusak) return m;
        string klasor = Hedef + "Malzeme/";
        Directory.CreateDirectory(klasor);
        string yol = klasor + m.name + "_D.mat";
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null)
        {
            k = new Material(m) { name = m.name + "_D" };
            AssetDatabase.CreateAsset(k, yol);
        }
        else k.CopyPropertiesFromMaterial(m);
        if (onceden)
        {
            k.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            k.SetFloat("_Blend", 0f);
            k.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            k.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (k.HasProperty("_SrcBlendAlpha")) k.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (k.HasProperty("_DstBlendAlpha")) k.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (k.HasProperty("_BlendModePreserveSpecular")) k.SetFloat("_BlendModePreserveSpecular", 0f);
        }
        k.DisableKeyword("_SOFTPARTICLES_ON");
        if (k.HasProperty("_SoftParticlesEnabled")) k.SetFloat("_SoftParticlesEnabled", 0f);
        // Isikli parcacik (toz, kursun izi): kendi kendine parlamasin, sahnenin isigiyla aydinlansin (gece kararir).
        if (k.shader.name == "Universal Render Pipeline/Particles/Lit")
        {
            k.DisableKeyword("_EMISSION");
            if (k.HasProperty("_EmissionColor")) k.SetColor("_EmissionColor", Color.black);
        }
        k.renderQueue = 3000;
        EditorUtility.SetDirty(k);
        return k;
    }

    // Alev / kivilcim / iz mermisi: toplamali (additive) karisim. Dokular siyah zeminli parlak sekiller; normal alfa
    // karisimiyla kenarlarda koyu-yesil hale kaliyordu.
    static Material Eklemeli(Material m)
    {
        string yol = Hedef + "Malzeme/" + m.name + "_Ek.mat";
        Directory.CreateDirectory(Hedef + "Malzeme/");
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null)
        {
            k = new Material(m) { name = m.name + "_Ek" };
            AssetDatabase.CreateAsset(k, yol);
        }
        else k.CopyPropertiesFromMaterial(m);
        k.SetFloat("_Surface", 1f);
        k.SetFloat("_Blend", 2f);
        k.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        k.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (k.HasProperty("_SrcBlendAlpha")) k.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (k.HasProperty("_DstBlendAlpha")) k.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (k.HasProperty("_BlendModePreserveSpecular")) k.SetFloat("_BlendModePreserveSpecular", 0f);
        k.SetFloat("_ZWrite", 0f);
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

    static Material YildizMalzemesi()
    {
        const string doku = "Assets/Images/Efekt/namlu_yildiz.png";
        if (AssetImporter.GetAtPath(doku) is TextureImporter ti && ti.wrapMode != TextureWrapMode.Clamp)
        {
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        string yol = Hedef + "Malzeme/NamluYildiz.mat";
        Directory.CreateDirectory(Hedef + "Malzeme/");
        var k = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (k == null)
        {
            k = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "NamluYildiz" };
            AssetDatabase.CreateAsset(k, yol);
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(doku);
        k.SetTexture("_BaseMap", tex);
        k.SetTexture("_MainTex", tex);
        k.SetColor("_BaseColor", Color.white);
        k = Eklemeli(k);
        return k;
    }

    static void EklemeliYap(ParticleSystem ps)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        if (r.sharedMaterial != null) r.sharedMaterials = new[] { Eklemeli(r.sharedMaterial) };
    }
}
