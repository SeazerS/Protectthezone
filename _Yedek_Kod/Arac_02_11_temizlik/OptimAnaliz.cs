using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): optimizasyon analizi - Play modunda olcum noktalarinda batch / draw call / ucgen; dokular ve mesh'ler
// -oaOut <dosya> -oaSahne <yol> -oaNokta "x,y,z;..."
public static class OptimAnaliz
{
    static string cikti, sahne, noktaArg;
    static int kare;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-oaOut") ?? "X:/optim_analiz.txt";
        sahne = Arg("-oaSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        noktaArg = Arg("-oaNokta") ?? "0,0,-54;2,0,-22;7,0,4;-3,0,30;-30,0,40";
        var sb = new StringBuilder();
        try { StatikAnaliz(sb); } catch (Exception e) { sb.AppendLine("statik analiz hata " + e); }
        File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    // sahnedeki mesh/doku envanteri (edit modunda, sahne acikken)
    static void StatikAnaliz(StringBuilder sb)
    {
        var s = EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        sb.AppendLine("== " + sahne + " envanter");
        var rend = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(false)).Where(r => r.enabled).ToList();
        var meshSayac = new Dictionary<Mesh, int>();
        long toplamUcgen = 0;
        int cokMalzemeli = 0;
        foreach (var r in rend)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            meshSayac[mf.sharedMesh] = meshSayac.TryGetValue(mf.sharedMesh, out int n) ? n + 1 : 1;
            toplamUcgen += mf.sharedMesh.triangles.Length / 3;
            if (r.sharedMaterials.Length > 2) cokMalzemeli++;
        }
        sb.AppendLine($"  MeshRenderer {rend.Count}, farkli mesh {meshSayac.Count}, sahnedeki toplam ucgen {toplamUcgen / 1000} K, 3+ malzemeli renderer {cokMalzemeli}");
        sb.AppendLine("  en agir mesh'ler (ucgen x adet):");
        foreach (var kv in meshSayac.OrderByDescending(kv => (long)kv.Key.triangles.Length / 3 * kv.Value).Take(15))
            sb.AppendLine($"    {kv.Key.triangles.Length / 3,8} ucgen x {kv.Value,4} = {(long)kv.Key.triangles.Length / 3 * kv.Value / 1000,7} K  {kv.Key.name}  ({AssetDatabase.GetAssetPath(kv.Key)})");
        var okunabilir = meshSayac.Keys.Count(m => m.isReadable);
        sb.AppendLine($"  CPU'da okunabilir (Read/Write) mesh: {okunabilir} / {meshSayac.Count}");

        // dokular: sahnedeki malzemelerin dokulari
        var dokular = new HashSet<Texture>();
        foreach (var r in rend)
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                foreach (int id in m.GetTexturePropertyNameIDs()) { var t = m.GetTexture(id); if (t != null) dokular.Add(t); }
            }
        long vram = 0;
        var satirlar = new List<(long, string)>();
        int sikistirmasiz = 0, buyuk = 0, okunabilirDoku = 0;
        foreach (var t in dokular)
        {
            string p = AssetDatabase.GetAssetPath(t);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            long bayt = (long)UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
            vram += bayt;
            string fmt = t is Texture2D t2 ? t2.format.ToString() : t is Cubemap c ? c.format.ToString() : t.GetType().Name;
            bool skz = fmt.Contains("RGBA32") || fmt.Contains("RGB24") || fmt.Contains("ARGB32") || fmt.Contains("RGBAHalf") || fmt.Contains("RGBAFloat");
            if (skz) sikistirmasiz++;
            if (t.width > 2048 || t.height > 2048) buyuk++;
            if (t.isReadable) okunabilirDoku++;
            satirlar.Add((bayt, $"{bayt / 1048576f,7:F1} MB  {t.width}x{t.height} {fmt,-12} maks {(imp != null ? imp.maxTextureSize : 0),5} mip {(imp != null && imp.mipmapEnabled)} okunabilir {t.isReadable}  {p}"));
        }
        sb.AppendLine($"  doku {dokular.Count}, bellek {vram / 1048576} MB, sikistirmasiz {sikistirmasiz}, 2048 ustu {buyuk}, CPU'da okunabilir {okunabilirDoku}");
        foreach (var (b, l) in satirlar.OrderByDescending(x => x.Item1).Take(30)) sb.AppendLine("    " + l);
        sb.AppendLine("  sikistirmasiz olanlar:");
        foreach (var (b, l) in satirlar.Where(x => x.Item2.Contains("RGBA32") || x.Item2.Contains("RGB24") || x.Item2.Contains("ARGB32")).OrderByDescending(x => x.Item1).Take(30)) sb.AppendLine("    " + l);
        sb.AppendLine();
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 90) return;
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.CompareTag("MainCamera"));
            var rt = new RenderTexture(1920, 1080, 24);
            var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var noktalar = noktaArg.Split(';').Select(s => { var p = s.Split(','); return new Vector3(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); }).ToArray();
            QualitySettings.SetQualityLevel(5, true);
            var sb = new StringBuilder(File.ReadAllText(cikti));
            sb.AppendLine("== Play modu, Ultra: nokta/yon -> batches / drawCalls / setPass / ucgen K / golge atan / gorunen skinned");
            foreach (var nokta in noktalar)
            {
                string satir = "   " + nokta.ToString("F0") + ":";
                foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                {
                    cam.transform.SetPositionAndRotation(nokta + Vector3.up * 1.7f, Quaternion.Euler(0f, yaw, 0f));
                    cam.targetTexture = rt;
                    for (int i = 0; i < 3; i++) cam.Render();
                    cam.targetTexture = null;
                    satir += $"  [{UnityStats.batches}/{UnityStats.drawCalls}/{UnityStats.setPassCalls}/{UnityStats.triangles / 1000}K/{UnityStats.shadowCasters}]";
                }
                sb.AppendLine(satir);
            }
            sb.AppendLine($"  occlusion verisi: {(StaticOcclusionCulling.umbraDataSize > 0 ? StaticOcclusionCulling.umbraDataSize / 1024 + " KB" : "yok")}; SRP batcher: {(UnityEngine.Rendering.GraphicsSettings.useScriptableRenderPipelineBatching)}");
            File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false));
        }
        catch (Exception e) { File.AppendAllText(cikti, "\nHATA " + e); }
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
