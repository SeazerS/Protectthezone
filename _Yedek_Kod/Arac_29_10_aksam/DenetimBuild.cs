using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Build Settings'teki sahnelerle Windows 64 bit build alir, raporu yazar.
public static class DenetimBuild
{
    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dbOut");
        string klasor = i >= 0 && i + 1 < a.Length ? a[i + 1] : "Build";
        string[] sahneler = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var secenek = new BuildPlayerOptions
        {
            scenes = sahneler,
            locationPathName = Path.Combine(klasor, "Protectthezone.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport r = BuildPipeline.BuildPlayer(secenek);
        var s = r.summary;
        string rapor = $"sonuc={s.result} sure={s.totalTime} boyut={s.totalSize / (1024 * 1024)} MB hata={s.totalErrors} uyari={s.totalWarnings}\nsahneler: {string.Join(", ", sahneler)}\n";
        foreach (var adim in r.steps)
            foreach (var m in adim.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Warning)
                    rapor += $"[{m.type}] {adim.name}: {m.content.Split('\n')[0]}\n";
        File.WriteAllText(Path.Combine(klasor, "..", "build_rapor.txt"), rapor);
        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 2);
    }
}
