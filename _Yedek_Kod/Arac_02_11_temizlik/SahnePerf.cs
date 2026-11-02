using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// GECICI (sadece kopyada): sahnelerdeki performans fazlaliklarini say (isik/golge, prob, parcacik, ses, renderer, tuval, kapali nesne)
// -spOut <dosya>
public static class SahnePerf
{
    public static void Run()
    {
        string cikti = "X:/sahne_perf.txt";
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-spOut");
        if (i0 >= 0 && i0 + 1 < a.Length) cikti = a[i0 + 1];
        var sb = new StringBuilder();
        try
        {
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                var sahne = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
                sb.AppendLine("== " + s.path);
                var kokler = sahne.GetRootGameObjects();
                var hepsi = kokler.SelectMany(k => k.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
                int aktif = hepsi.Count(g => g.activeInHierarchy);
                sb.AppendLine($"  nesne {hepsi.Count} (aktif {aktif}, kapali {hepsi.Count - aktif})");
                var kapaliKok = hepsi.Where(g => !g.activeSelf && (g.transform.parent == null || g.transform.parent.gameObject.activeInHierarchy)).ToList();
                sb.AppendLine("  kapali dallar (" + kapaliKok.Count + "): " + string.Join(", ", kapaliKok.Take(40).Select(g => g.name + "[" + g.GetComponentsInChildren<Transform>(true).Length + "]")));

                var isiklar = hepsi.SelectMany(g => g.GetComponents<Light>()).Where(l => l.enabled && l.gameObject.activeInHierarchy).ToList();
                sb.AppendLine($"  isik {isiklar.Count}: " + string.Join(", ", isiklar.GroupBy(l => l.type + (l.shadows != LightShadows.None ? "+golge" : "") + (l.lightmapBakeType == LightmapBakeType.Baked ? "(baked)" : l.lightmapBakeType == LightmapBakeType.Mixed ? "(mixed)" : "(realtime)")).Select(g => g.Key + " x" + g.Count())));
                foreach (var l in isiklar.Where(l => l.shadows != LightShadows.None && l.lightmapBakeType != LightmapBakeType.Baked))
                    sb.AppendLine($"    golgeli: {Yol(l.transform)} {l.type} menzil {l.range:F0} yogunluk {l.intensity:F1}");
                var problar = hepsi.SelectMany(g => g.GetComponents<ReflectionProbe>()).Where(p => p.enabled).ToList();
                sb.AppendLine($"  yansima probu {problar.Count}: " + string.Join(", ", problar.Select(p => p.name + " " + p.mode + " " + p.resolution)));
                var kameralar = hepsi.SelectMany(g => g.GetComponents<Camera>()).Where(c => c.enabled && c.gameObject.activeInHierarchy).ToList();
                sb.AppendLine($"  kamera {kameralar.Count}: " + string.Join(", ", kameralar.Select(c => Yol(c.transform) + " derinlik " + c.depth)));
                var ps = hepsi.SelectMany(g => g.GetComponents<ParticleSystem>()).Where(p => p.gameObject.activeInHierarchy).ToList();
                var psAwake = ps.Where(p => p.main.playOnAwake).ToList();
                sb.AppendLine($"  parcacik sistemi {ps.Count} (playOnAwake {psAwake.Count}, toplam maxParticles {psAwake.Sum(p => p.main.maxParticles)})");
                foreach (var p in psAwake.OrderByDescending(p => p.main.maxParticles).Take(12))
                    sb.AppendLine($"    {Yol(p.transform)} max {p.main.maxParticles} loop {p.main.loop} rate {p.emission.rateOverTime.constant:F0}");
                var sesler = hepsi.SelectMany(g => g.GetComponents<AudioSource>()).Where(x => x.enabled && x.gameObject.activeInHierarchy).ToList();
                sb.AppendLine($"  ses kaynagi {sesler.Count} (playOnAwake+loop {sesler.Count(x => x.playOnAwake && x.loop)}, klipsiz {sesler.Count(x => x.clip == null)})");
                var rend = hepsi.SelectMany(g => g.GetComponents<Renderer>()).Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
                sb.AppendLine($"  renderer {rend.Count}: " + string.Join(", ", rend.GroupBy(r => r.GetType().Name).Select(g => g.Key + " x" + g.Count())) + $"; golge atan {rend.Count(r => r.shadowCastingMode != ShadowCastingMode.Off)}; statik {rend.Count(r => r.gameObject.isStatic)}");
                var mats = rend.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToList();
                sb.AppendLine($"  farkli malzeme {mats.Count}, farkli shader {mats.Select(m => m.shader).Distinct().Count()}");
                var tuvaller = hepsi.SelectMany(g => g.GetComponents<Canvas>()).Where(c => c.enabled && c.gameObject.activeInHierarchy).ToList();
                sb.AppendLine($"  tuval {tuvaller.Count}: " + string.Join(", ", tuvaller.Select(c => Yol(c.transform) + "(" + c.renderMode + ", " + c.GetComponentsInChildren<RectTransform>(true).Length + " elem)")));
                var tf = hepsi.SelectMany(g => g.GetComponents<Terrain>()).ToList();
                if (tf.Count > 0) sb.AppendLine($"  terrain {tf.Count}");
                var mb = hepsi.SelectMany(g => g.GetComponents<MonoBehaviour>()).Where(m => m != null && m.enabled && m.gameObject.activeInHierarchy).GroupBy(m => m.GetType().Name).OrderByDescending(g => g.Count()).Take(25);
                sb.AppendLine("  script (etkin, en cok): " + string.Join(", ", mb.Select(g => g.Key + " x" + g.Count())));
                var lod = hepsi.SelectMany(g => g.GetComponents<LODGroup>()).Count();
                sb.AppendLine($"  LODGroup {lod}; occlusion verisi {(StaticOcclusionCulling.umbraDataSize > 0 ? StaticOcclusionCulling.umbraDataSize / 1024 + " KB" : "yok")}; lightmap {LightmapSettings.lightmaps.Length} adet");
                sb.AppendLine();
            }
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); }
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorApplication.Exit(0);
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;
}
