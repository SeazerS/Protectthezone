using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (kopyada denendi): Karantina'nin hic occlusion verisi yoktu; statik buyuk parcalar occluder, hepsi occludee -> Compute
// -koOut <dosya>
public static class KarantinaOklusyon
{
    public static void Run()
    {
        string cikti = "X:/karantina_oklusyon.txt";
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-koOut");
        if (i0 >= 0 && i0 + 1 < a.Length) cikti = a[i0 + 1];
        var sb = new StringBuilder();
        try
        {
            var sahne = EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int occludee = 0, occluder = 0, statik = 0;
            foreach (var kok in sahne.GetRootGameObjects())
            {
                foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var go = r.gameObject;
                    var f = GameObjectUtility.GetStaticEditorFlags(go);
                    if ((f & StaticEditorFlags.BatchingStatic) == 0) continue;
                    statik++;
                    var yeni = f | StaticEditorFlags.OccludeeStatic;
                    var b = r.bounds.size;
                    bool buyuk = Mathf.Max(b.x, b.y, b.z) >= 3f && b.y >= 2f;
                    bool saydam = r.sharedMaterials.Any(m => m != null && (m.renderQueue >= 2450 || m.name.ToLowerInvariant().Contains("cam") || m.name.ToLowerInvariant().Contains("glass")));
                    if (buyuk && !saydam) yeni |= StaticEditorFlags.OccluderStatic;
                    if (yeni == f) continue;
                    GameObjectUtility.SetStaticEditorFlags(go, yeni);
                    occludee++;
                    if ((yeni & StaticEditorFlags.OccluderStatic) != 0 && (f & StaticEditorFlags.OccluderStatic) == 0) occluder++;
                }
            }
            sb.AppendLine($"statik renderer {statik}, +occludee {occludee}, +occluder {occluder}");
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            bool tamam = StaticOcclusionCulling.Compute();
            sb.AppendLine($"Compute -> {tamam}, {sw.Elapsed.TotalSeconds:F0} sn, umbra {StaticOcclusionCulling.umbraDataSize / 1024} KB");
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
            AssetDatabase.SaveAssets();
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }
}
