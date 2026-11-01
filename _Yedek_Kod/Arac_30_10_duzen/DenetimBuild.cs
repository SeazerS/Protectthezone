using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Build Settings'teki sahnelerle Windows 64 bit build alir; rapor: sonuc, boyut, hata / uyari,
// en buyuk varliklar ve turlere gore dagilim.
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
        var sb = new StringBuilder();
        sb.AppendLine($"sonuc={s.result} sure={s.totalTime} boyut={s.totalSize / (1024 * 1024)} MB hata={s.totalErrors} uyari={s.totalWarnings}");
        sb.AppendLine("sahneler: " + string.Join(", ", sahneler));
        foreach (var adim in r.steps)
            foreach (var m in adim.messages)
                if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Warning)
                    sb.AppendLine($"[{m.type}] {adim.name}: {m.content.Split('\n')[0]}");
        try
        {
            var icerik = r.packedAssets.SelectMany(p => p.contents).ToList();
            sb.AppendLine();
            sb.AppendLine("== TURE GORE (build'e giren, MB)");
            foreach (var g in icerik.GroupBy(c => c.type.Name).OrderByDescending(g => g.Sum(c => (long)c.packedSize)).Take(12))
                sb.AppendLine($"  {g.Key,-22} {g.Count(),6} adet  {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB");
            sb.AppendLine("== EN BUYUK 30 VARLIK");
            foreach (var c in icerik.OrderByDescending(c => (long)c.packedSize).Take(30))
                sb.AppendLine($"  {c.packedSize / 1048576f,7:F1} MB  {c.type.Name,-14} {c.sourceAssetPath}");
            sb.AppendLine("== ASSETS KLASORUNE GORE (ust klasor, MB)");
            foreach (var g in icerik.Where(c => !string.IsNullOrEmpty(c.sourceAssetPath)).GroupBy(c => { var p = c.sourceAssetPath.Split('/'); return p.Length > 1 ? p[0] + "/" + p[1] : p[0]; })
                         .OrderByDescending(g => g.Sum(c => (long)c.packedSize)).Take(20))
                sb.AppendLine($"  {g.Key,-40} {g.Sum(c => (long)c.packedSize) / 1048576f,8:F1} MB");
        }
        catch (Exception e) { sb.AppendLine("packedAssets okunamadi: " + e.Message); }
        File.WriteAllText(Path.Combine(klasor, "..", "build_rapor.txt"), sb.ToString());
        EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 2);
    }
}
