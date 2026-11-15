using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// şehir haritası hep akşam + hep yağmur (YagmurluHava); Sehir Duzenle de en sonda bunu çağırır
public static class YagmurKurulum
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string MatKlasor = "Assets/Material/Sehir";
    const string SesKlasor = "Assets/Audio/Sehir";
    const string ProfilYolu = "Assets/Scenes/SampleScene/Sehir_YagmurAtmosfer.asset";

    [MenuItem("Oyun/Sehir Haritasi/Yagmurlu aksam kur")]
    static void Menu()
    {
        if (!EditorUtility.DisplayDialog("Sehir: yagmurlu aksam",
            "SampleScene'e hep aksam + yagmur kurulacak (YagmurluHava, yagmur goku, islak yollar, simsek, renk ayari).\nTekrar calistirmak guvenli, sadece kendi parcalarini yeniler.",
            "Kur", "Vazgec")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var s = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        Debug.Log(Kur());
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        AssetDatabase.SaveAssets();
    }

    public static void Batch()
    {
        string cikti = KarantinaKurulum.Arg("-yagmurOut") ?? "YagmurRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            var s = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            string rapor = Kur();
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s);
            AssetDatabase.SaveAssets();
            File.WriteAllText(Path.Combine(cikti, "yagmur_log.txt"), rapor, Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString(), Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    // açık sahneye kurar, kaydetmez
    public static string Kur()
    {
        var log = new StringBuilder();
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (gg == null) return "UYARI: GeceGunduzSistemi yok, yagmur kurulmadi";
        KarantinaKurulum.Klasor(MatKlasor);
        KarantinaKurulum.Klasor(SesKlasor);

        // ayarlar koddaki varsayılanlara döner
        var eski = gg.GetComponent<YagmurluHava>();
        if (eski != null) Object.DestroyImmediate(eski);
        var hava = gg.gameObject.AddComponent<YagmurluHava>();
        hava.gokyuzu = GokMalzemesi();

        // yollar ıslak
        var yollar = GameObject.Find("Yollar");
        var atlas = AssetDatabase.LoadAssetAtPath<Material>("Assets/LowpolyStreetPack/Meshes/Materials/Atlas.mat");
        var zemin = AssetDatabase.LoadAssetAtPath<Material>(MatKlasor + "/Sehir_Zemin.mat");
        hava.islakKokler = yollar != null ? new[] { yollar.transform } : new Transform[0];
        hava.kuruMalzemeler = new[] { atlas, zemin };
        hava.islakMalzemeler = new[] { Islak(atlas, "Islak_Atlas", 0.7f, 0.58f), Islak(zemin, "Islak_Sehir_Zemin", 0.68f, 0.66f) };
        log.AppendLine("Islak yollar: " + (yollar != null ? yollar.GetComponentsInChildren<Renderer>(true).Length + " parca" : "Yollar YOK"));

        // sesler
        hava.yagmurSesi = Ses("yagmur_dongu", true);
        hava.gokGurultusu = new[] { Ses("gok_gurultusu_yakin_1", false), Ses("gok_gurultusu_yakin_2", false), Ses("gok_gurultusu_yakin_3", false) };
        EditorUtility.SetDirty(hava);

        // inspector ve sahne görünümü de akşam olsun (oyunda YagmurluHava yine yazar)
        gg.baslangicSaati = hava.saat;
        gg.saatDursun = true;
        gg.aksamSkybox = hava.gokyuzu;
        gg.geceIsigiRengi = hava.isikRengi;
        gg.geceYogunluk = hava.isikYogunlugu;
        gg.geceAmbient = hava.ortamRengi;
        gg.geceFog = hava.sisRengi;
        gg.geceFogYog = hava.sisYogunlugu;
        EditorUtility.SetDirty(gg);

        RenderSettings.skybox = hava.gokyuzu;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = hava.sisRengi;
        RenderSettings.fogDensity = hava.sisYogunlugu;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = hava.ortamRengi * 1.15f;
        RenderSettings.ambientEquatorColor = hava.ortamRengi * 0.85f;
        RenderSettings.ambientGroundColor = hava.ortamRengi * 0.5f;
        var ou = gg.GetComponent<OrtamIsigiUyumu>();
        if (ou != null && ou.geceYansima != null) RenderSettings.customReflectionTexture = ou.geceYansima;
        if (gg.gunes != null)
        {
            gg.gunes.color = hava.isikRengi;
            gg.gunes.intensity = hava.isikYogunlugu;
            gg.gunes.shadows = LightShadows.None;
            gg.gunes.transform.rotation = Quaternion.Euler(22f, 112f, 0f);
            EditorUtility.SetDirty(gg.gunes);
        }

        // renk: yağmurlu akşamın soğuk, soluk, karanlık kenarlı hali (gece profilinin üstünde)
        var profil = Profil();
        var kok = GameObject.Find("Sehir_Yagmur");
        if (kok == null) kok = new GameObject("Sehir_Yagmur");
        Transform vt = kok.transform.Find("Sehir_YagmurAtmosfer");
        if (vt == null)
        {
            vt = new GameObject("Sehir_YagmurAtmosfer").transform;
            vt.SetParent(kok.transform, false);
        }
        var vol = vt.GetComponent<Volume>();
        if (vol == null) vol = vt.gameObject.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 3f;
        vol.weight = 1f;
        vol.sharedProfile = profil;
        EditorUtility.SetDirty(vol);
        log.AppendLine("Yagmur atmosferi: " + ProfilYolu);
        log.AppendLine("YagmurluHava kuruldu: saat " + hava.saat + ", sis " + hava.sisYogunlugu + ", damla " + hava.damlaSayisi);
        return log.ToString();
    }

    static Material GokMalzemesi()
    {
        string yol = MatKlasor + "/Gokyuzu_Yagmur.mat";
        var sh = Shader.Find("Karantina/Gokyuzu Yagmur");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, yol);
        }
        else if (m.shader != sh) m.shader = sh;
        m.SetColor("_UstRenk", new Color(0.11f, 0.13f, 0.175f));
        m.SetColor("_UfukRenk", new Color(0.25f, 0.28f, 0.34f));
        m.SetColor("_BulutAcik", new Color(0.29f, 0.32f, 0.39f));
        m.SetColor("_BulutKoyu", new Color(0.075f, 0.085f, 0.11f));
        m.SetColor("_AksamRengi", new Color(0.5f, 0.15f, 0.06f));
        m.SetFloat("_AksamGucu", 1.2f);
        m.SetFloat("_SisUyumu", 0.6f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ıslak kopya: aynı doku, koyu ve parlak (Lit: yansıma + lamba parlaması)
    static Material Islak(Material kuru, string ad, float parlaklik, float koyuluk)
    {
        if (kuru == null) return null;
        string yol = MatKlasor + "/" + ad + ".mat";
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(lit);
            AssetDatabase.CreateAsset(m, yol);
        }
        if (kuru.shader == lit) m.CopyPropertiesFromMaterial(kuru);
        else m.shader = lit;
        Texture doku = kuru.HasProperty("_BaseMap") ? kuru.GetTexture("_BaseMap") : kuru.mainTexture;
        m.SetTexture("_BaseMap", doku);
        if (kuru.HasProperty("_BaseMap"))
        {
            m.SetTextureScale("_BaseMap", kuru.GetTextureScale("_BaseMap"));
            m.SetTextureOffset("_BaseMap", kuru.GetTextureOffset("_BaseMap"));
        }
        Color c = kuru.HasProperty("_BaseColor") ? kuru.GetColor("_BaseColor") : Color.white;
        m.SetColor("_BaseColor", new Color(c.r * koyuluk, c.g * koyuluk, c.b * koyuluk, 1f));
        // ıslaklık her yerde aynı: parlaklık haritası kalkıyor
        m.SetTexture("_MetallicGlossMap", null);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", parlaklik);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_EnvironmentReflections", 1f);
        m.SetFloat("_SpecularHighlights", 1f);
        m.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        if (kuru.HasProperty("_BumpMap") && kuru.GetTexture("_BumpMap") != null)
        {
            m.SetTexture("_BumpMap", kuru.GetTexture("_BumpMap"));
            m.EnableKeyword("_NORMALMAP");
        }
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static AudioClip Ses(string ad, bool dongu)
    {
        string yol = SesKlasor + "/" + ad + ".wav";
        var imp = AssetImporter.GetAtPath(yol) as AudioImporter;
        if (imp == null) return null;
        var a = imp.defaultSampleSettings;
        a.loadType = dongu ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        a.compressionFormat = AudioCompressionFormat.Vorbis;
        a.quality = dongu ? 0.55f : 0.7f;
        if (imp.defaultSampleSettings.loadType != a.loadType || imp.defaultSampleSettings.quality != a.quality)
        {
            imp.defaultSampleSettings = a;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
    }

    static VolumeProfile Profil()
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilYolu);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, ProfilYolu);
        }
        var ca = Bilesen<ColorAdjustments>(p);
        ca.postExposure.Override(1.1f);
        ca.contrast.Override(16f);
        ca.saturation.Override(-30f);
        ca.colorFilter.Override(new Color(0.86f, 0.95f, 0.98f));
        var wb = Bilesen<WhiteBalance>(p);
        wb.temperature.Override(-12f);
        wb.tint.Override(-6f);
        var vg = Bilesen<Vignette>(p);
        vg.intensity.Override(0.4f);
        vg.smoothness.Override(0.5f);
        vg.color.Override(new Color(0.01f, 0.012f, 0.016f));
        var fg = Bilesen<FilmGrain>(p);
        fg.type.Override(FilmGrainLookup.Medium2);
        fg.intensity.Override(0.28f);
        fg.response.Override(0.75f);
        var bl = Bilesen<Bloom>(p);
        bl.threshold.Override(0.8f);
        bl.intensity.Override(0.75f);
        bl.scatter.Override(0.72f);
        EditorUtility.SetDirty(p);
        return p;
    }

    static T Bilesen<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T b)) return b;
        b = p.Add<T>(true);
        b.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(b, p);
        return b;
    }
}
