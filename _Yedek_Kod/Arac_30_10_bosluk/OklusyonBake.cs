using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): verilen ayarlarla occlusion verisini bake eder, sahneyi kaydeder.
// -obAyar "occluder,hole,backface"
public static class OklusyonBake
{
    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        var C = CultureInfo.InvariantCulture;
        string[] p = Arg("-obAyar").Split(',');
        var sahne = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        StaticOcclusionCulling.smallestOccluder = float.Parse(p[0], C);
        StaticOcclusionCulling.smallestHole = float.Parse(p[1], C);
        StaticOcclusionCulling.backfaceThreshold = float.Parse(p[2], C);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool ok = StaticOcclusionCulling.Compute();
        Debug.Log($"[OklusyonBake] occluder={p[0]} hole={p[1]} backface={p[2]} -> {ok}, {sw.Elapsed.TotalSeconds:F0} sn");
        EditorSceneManager.MarkSceneDirty(sahne);
        EditorSceneManager.SaveScene(sahne);
        AssetDatabase.SaveAssets();
        EditorApplication.Exit(ok ? 0 : 2);
    }
}
