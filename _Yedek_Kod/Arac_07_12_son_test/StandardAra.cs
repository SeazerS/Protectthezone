using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (kopyada, sessiz): test build'inde "Shader Standard ... pass 2 variant <no keywords> not found" hatasi cikti. Sahneyi oynatir,
// 4 / 10 / 20. saniyede Standard (yerlesik boru hatti) gölgelendiricili butun Renderer'lari (etkin / etkin degil) ve yuklu Standard
// malzemeleri yazar. -saOut <klasor> -saSahne <sahne yolu>
public static class StandardAra
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-saOut") ?? "E:/ptz_out/standard";
        sahne = Arg("-saSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static string Yol(Transform t) { var p = new System.Collections.Generic.List<string>(); for (int i = 0; t != null && i < 7; i++, t = t.parent) p.Insert(0, t.name); return string.Join("/", p); }

    static void Tara(string ne)
    {
        int n = 0;
        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (r == null || string.IsNullOrEmpty(r.gameObject.scene.name)) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) continue;
                if (m.shader.name != "Standard" && m.shader.name != "Standard (Specular setup)" && !m.shader.name.StartsWith("Legacy")) continue;
                n++;
                L($"  STANDARD [{ne}] {Yol(r.transform)} | etkin={r.gameObject.activeInHierarchy} renderer={r.enabled} golge={r.shadowCastingMode} malzeme='{m.name}' ({m.shader.name}) yol={AssetDatabase.GetAssetPath(m)}");
            }
        }
        var yuklu = Resources.FindObjectsOfTypeAll<Material>().Where(m => m != null && m.shader != null && m.shader.name == "Standard").Select(m => m.name + (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m)) ? "(calisma ani)" : "")).Distinct().ToList();
        L($"[{ne}] Standard renderer {n}; yuklu Standard malzeme {yuklu.Count}: {string.Join(", ", yuklu.Take(20))}");
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 120) Tara("4 sn");
            if (kare == 300) Tara("10 sn");
            if (kare == 600) { Tara("20 sn"); L("BITTI"); EditorApplication.Exit(0); }
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.Exit(3); }
    }
}
