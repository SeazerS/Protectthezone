using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// SampleScene (Sehir haritasi) occlusion culling verisini sahnenin SIMDIKI haline gore yeniden hesaplar.
// SORUN (30.10): Assets/Scenes/SampleScene/OcclusionCullingData.asset 4 Eylul'de bake edilmisti; sahne sonradan degisti (eski binalar
// kapatildi, yerlerine cepheler / bloklar / esyalar kuruldu). Eski veri eski binalarin perdeledigi yerleri "gorunmez" saydigi icin Unity
// sokaklari / binalari ciziyormus gibi yapip CIZMIYORDU: bazi bakislarda ekranin %99'u bos, yaklasinca baska hucreye girince duzeliyordu.
// Cephe / blok / esya nesnelerinin static bayraklari da sadece Batching + ReflectionProbe idi (Occluder / Occludee yoktu).
// Bu arac: Sehir_Dolgu altindaki static nesnelere OccludeeStatic, Binalar grubuna ayrica OccluderStatic ekler, sonra veriyi yeniden hesaplar.
// Sehir builder'i (SehirSahne.cs) sonunda bunu kendisi cagirir; sahneyi elle degistirdikten sonra menuden yeniden calistirilir.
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

    // batchmode: -oklusyonOut <klasor>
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

    // Bayraklari duzeltir, veriyi yeniden hesaplar, sahneyi kaydeder. Sehir builder'i da bunu cagirir.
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
                if ((f & StaticEditorFlags.BatchingStatic) == 0) continue;            // devrilen / dinamik esyalar static degil: dokunma
                var yeni = f | StaticEditorFlags.OccludeeStatic;
                // bina cepheleri + bloklar perde olur (ince dekor / yama / bitki degil)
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
