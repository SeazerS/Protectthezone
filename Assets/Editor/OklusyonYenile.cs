using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Şehir'in occlusion verisini yeniden hesapla, sahne değişince eskiyor
public static class OklusyonYenile
{
    const string SahneYolu = "Assets/Scenes/SampleScene.unity";
    const string SehirKokAdi = "Sehir_Dolgu";
    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Oklusyon] " + s); }

    [MenuItem("Oyun/Sehir Haritasi/Oklusyon verisini yeniden hesapla")]
    public static void Menu()
    {
        if (!EditorUtility.DisplayDialog("Occlusion culling verisi",
            "SampleScene (Sehir) icin occlusion culling verisi sahnenin simdiki haline gore yeniden hesaplanacak (birkac dakika surebilir, " +
            "Unity bu sirada donar). Sahne kaydedilir. Eski veri sahneyle uyusmadigi icin binalar / sokaklar bazen cizilmiyordu.",
            "Hesapla", "Vazgec")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
        Yenile(sahne);
        Debug.Log("[Oklusyon] bitti:\n" + log);
    }

    public static void Batch()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-oklusyonOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "OklusyonRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            var sahne = EditorSceneManager.OpenScene(SahneYolu, OpenSceneMode.Single);
            Yenile(sahne);
            File.WriteAllText(Path.Combine(cikti, "oklusyon_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    public static void Yenile(Scene sahne)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int occludee = 0, occluder = 0;
        foreach (var kok in sahne.GetRootGameObjects())
        {
            if (kok.name != SehirKokAdi) continue;
            var binalar = kok.transform.Find("Binalar");
            foreach (var r in kok.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = r.gameObject;
                var f = GameObjectUtility.GetStaticEditorFlags(go);
                if ((f & StaticEditorFlags.BatchingStatic) == 0) continue;
                var yeni = f | StaticEditorFlags.OccludeeStatic;
                if (binalar != null && go.transform.IsChildOf(binalar)) yeni |= StaticEditorFlags.OccluderStatic;
                if (yeni == f) continue;
                GameObjectUtility.SetStaticEditorFlags(go, yeni);
                occludee += (f & StaticEditorFlags.OccludeeStatic) == 0 ? 1 : 0;
                occluder += (f & StaticEditorFlags.OccluderStatic) == 0 && (yeni & StaticEditorFlags.OccluderStatic) != 0 ? 1 : 0;
            }
        }
        L($"static bayrak: +OccludeeStatic {occludee}, +OccluderStatic {occluder} nesne");

        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        bool tamam = StaticOcclusionCulling.Compute();
        L($"StaticOcclusionCulling.Compute -> {tamam}, {sw.Elapsed.TotalSeconds:F0} sn");
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();
    }
}
