using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Optimizasyon: cevre normal/mask/AO dokulari 1024, buyuk atlas 2048 + mipmap, statik paket mesh'lerinde Read/Write kapali,
// Ultra / Very High ek isik golge atlasi 2048.  Oyun > Optimizasyon > Uygula  (batch: OptimUygula.Batch -ouOut <dosya>)
public static class OptimUygula
{
    // normal / mask / AO / roughness / metallic: 1024 yeter (diffuse 2048 kalir)
    static readonly Regex YardimciDoku = new Regex(@"(_nor_gl|_nor_dx|_normal|_nrm|_ms|_ao|_rough|_metal|_mask|_arm|_spec|_gloss|_height|_disp)", RegexOptions.IgnoreCase);
    static readonly string[] DokuKlasorleri = { "Assets/Material/Texture/Karantina", "Assets/Material/Texture", "Assets/LowpolyStreetPack", "Assets/POLYGON city pack", "Assets/Houses_Pack", "Assets/Simple Vehicle Pack", "Assets/electrical-box-free" };
    // statik cevre paketleri: mesh'ler CPU'da okunmuyor
    static readonly string[] MeshKlasorleri = { "Assets/Prefab/Harita/Karantina", "Assets/LowpolyStreetPack", "Assets/POLYGON city pack", "Assets/Houses_Pack", "Assets/Simple Vehicle Pack", "Assets/electrical-box-free" };

    [MenuItem("Oyun/Optimizasyon/Uygula (doku boyutu, mesh Read-Write, golge atlasi)")]
    public static void Menu()
    {
        string rapor = Uygula();
        Debug.Log("[Optimizasyon]\n" + rapor);
        EditorUtility.DisplayDialog("Optimizasyon", rapor, "Tamam");
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-ouOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "optim_uygula.txt";
        string rapor;
        try { rapor = Uygula(); } catch (Exception e) { rapor = "HATA " + e; }
        File.WriteAllText(cikti, rapor, new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }

    static string Uygula()
    {
        var sb = new StringBuilder();
        int doku1024 = 0, atlas = 0, mesh = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string g in AssetDatabase.FindAssets("t:Texture2D", DokuKlasorleri))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                bool degisti = false;
                string ad = Path.GetFileNameWithoutExtension(p);
                if (YardimciDoku.IsMatch(ad) && imp.maxTextureSize > 1024) { imp.maxTextureSize = 1024; doku1024++; degisti = true; }
                if (imp.maxTextureSize > 2048) { imp.maxTextureSize = 2048; atlas++; degisti = true; }
                if (!imp.mipmapEnabled && imp.textureType == TextureImporterType.Default) { imp.mipmapEnabled = true; atlas++; degisti = true; }
                if (degisti) imp.SaveAndReimport();
            }
            foreach (string g in AssetDatabase.FindAssets("t:Model", MeshKlasorleri))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var imp = AssetImporter.GetAtPath(p) as ModelImporter;
                if (imp == null || !imp.isReadable) continue;
                imp.isReadable = false;
                imp.SaveAndReimport();
                mesh++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        int urp = 0;
        foreach (string ad in new[] { "Ultra", "Very High" })
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/" + ad + "_PipelineAsset.asset");
            if (asset == null) continue;
            var so = new SerializedObject(asset);
            var prop = so.FindProperty("m_AdditionalLightsShadowmapResolution");
            if (prop != null && prop.intValue > 2048) { prop.intValue = 2048; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); urp++; }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        sb.AppendLine($"yardimci doku 2048 -> 1024: {doku1024}");
        sb.AppendLine($"buyuk atlas 2048 / mipmap acildi: {atlas}");
        sb.AppendLine($"mesh Read/Write kapatildi: {mesh}");
        sb.AppendLine($"URP ek isik golge atlasi 2048: {urp} asset");
        return sb.ToString();
    }
}
