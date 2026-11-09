using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Windows 64 bit derleme: Oyun > Derle > Windows (64) ya da batch: -executeMethod OyunDerle.Batch -derleCikti <klasor>
public static class OyunDerle
{
    [MenuItem("Oyun/Derle/Windows (64)")]
    public static void Menu()
    {
        string klasor = EditorUtility.SaveFolderPanel("Derleme klasoru", Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Derleme")), "");
        if (!string.IsNullOrEmpty(klasor)) Derle(klasor);
    }

    public static void Batch()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-derleCikti");
        string klasor = i >= 0 && i + 1 < a.Length ? a[i + 1] : Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Derleme"));
        bool ok = false;
        try { ok = Derle(klasor); }
        catch (Exception e) { Debug.LogError(e); }
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool Derle(string klasor)
    {
        Directory.CreateDirectory(klasor);
        string[] sahneler = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var secenek = new BuildPlayerOptions
        {
            scenes = sahneler,
            locationPathName = Path.Combine(klasor, PlayerSettings.productName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            // itch.io yüklemesi küçük olsun: LZ4HC sıkıştırma (açılış hızını bozmaz)
            options = BuildOptions.CompressWithLz4HC,
        };
        BuildReport r = BuildPipeline.BuildPlayer(secenek);
        var s = r.summary;
        Debug.Log($"[Derle] {s.result}: {s.outputPath}, {s.totalSize / (1024f * 1024f):F0} MB, {s.totalTime.TotalMinutes:F1} dk, hata {s.totalErrors}, uyari {s.totalWarnings}, sahneler: {string.Join(", ", sahneler)}");
        return s.result == BuildResult.Succeeded;
    }
}
