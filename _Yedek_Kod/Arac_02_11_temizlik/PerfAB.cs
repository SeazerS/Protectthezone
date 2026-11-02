using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// GECICI (sadece kopyada): kare suresini neyin yedigini bul - kategorileri tek tek kapatip olc (Play modu, 1080p, GPU senkron)
// -abOut <dosya> -abSahne <yol> -abNokta "x,y,z;..."
public static class PerfAB
{
    static string cikti, sahne, noktaArg;
    static int kare;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-abOut") ?? "X:/perf_ab.txt";
        sahne = Arg("-abSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        noktaArg = Arg("-abNokta") ?? "0,0,-54;2,0,-22;7,0,4;-3,0,30;-30,0,40";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Ciz(Camera cam, RenderTexture rt, Texture2D tex)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
    }

    static double Olc(Camera cam, RenderTexture rt, Texture2D tex, Vector3[] noktalar, out double enKotu)
    {
        double toplam = 0; int n = 0; enKotu = 0;
        foreach (var nokta in noktalar)
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
            {
                cam.transform.SetPositionAndRotation(nokta + Vector3.up * 1.7f, Quaternion.Euler(0f, yaw, 0f));
                for (int i = 0; i < 3; i++) Ciz(cam, rt, tex);
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < 8; i++) Ciz(cam, rt, tex);
                sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds / 8;
                toplam += ms; n++; enKotu = Math.Max(enKotu, ms);
            }
        return toplam / n;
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
            var sb = new StringBuilder();
            sb.AppendLine("== " + sahne + "  Ultra, ms/kare ortalama (5 nokta x 4 yon) ve en kotu");
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) sb.AppendLine($"  URP: renderScale {urp.renderScale} msaa {urp.msaaSampleCount} anaGolge {urp.mainLightShadowmapResolution} kaskad {urp.shadowCascadeCount} ekGolge {urp.additionalLightsShadowmapResolution} golgeMesafe {urp.shadowDistance} ekIsikSayisi {urp.maxAdditionalLightsCount} hdr {urp.supportsHDR}");

            var isiklar = UnityEngine.Object.FindObjectsOfType<Light>().Where(l => l.enabled).ToList();
            var noktaIsik = isiklar.Where(l => l.type == LightType.Point).ToList();
            var spotGolge = isiklar.Where(l => l.type == LightType.Spot && l.shadows != LightShadows.None).ToList();
            var yonlu = isiklar.Where(l => l.type == LightType.Directional).ToList();
            var parcaciklar = UnityEngine.Object.FindObjectsOfType<ParticleSystemRenderer>().Where(p => p.enabled).ToList();
            var hacimler = UnityEngine.Object.FindObjectsOfType<Volume>().Where(v => v.enabled).ToList();
            var kamVeri = cam.GetUniversalAdditionalCameraData();

            void Satir(string ad, Action ac, Action geri)
            {
                ac();
                for (int i = 0; i < 4; i++) Ciz(cam, rt, tex);
                double ort = Olc(cam, rt, tex, noktalar, out double kotu);
                geri();
                sb.AppendLine($"  {ad,-44} {ort,6:F2} ms   en kotu {kotu,6:F1}");
                File.WriteAllText(cikti, sb.ToString());
            }

            Satir("TABAN (her sey acik)", () => { }, () => { });
            Satir("TABAN tekrar", () => { }, () => { });
            Satir($"parcacik sistemleri kapali ({parcaciklar.Count})", () => parcaciklar.ForEach(p => p.enabled = false), () => parcaciklar.ForEach(p => p.enabled = true));
            Satir($"nokta isiklar kapali ({noktaIsik.Count})", () => noktaIsik.ForEach(l => l.enabled = false), () => noktaIsik.ForEach(l => l.enabled = true));
            var spotGolgeEski = spotGolge.Select(l => l.shadows).ToList();
            Satir($"spot golgeleri kapali ({spotGolge.Count})", () => spotGolge.ForEach(l => l.shadows = LightShadows.None), () => { for (int i = 0; i < spotGolge.Count; i++) spotGolge[i].shadows = spotGolgeEski[i]; });
            var yonluEski = yonlu.Select(l => l.shadows).ToList();
            Satir("yonlu isik golgesi kapali", () => yonlu.ForEach(l => l.shadows = LightShadows.None), () => { for (int i = 0; i < yonlu.Count; i++) yonlu[i].shadows = yonluEski[i]; });
            Satir($"post-process hacimleri kapali ({hacimler.Count})", () => { hacimler.ForEach(v => v.enabled = false); if (kamVeri != null) kamVeri.renderPostProcessing = false; }, () => { hacimler.ForEach(v => v.enabled = true); if (kamVeri != null) kamVeri.renderPostProcessing = true; });
            Satir("butun ek isiklar kapali (yonlu haric)", () => isiklar.Where(l => l.type != LightType.Directional).ToList().ForEach(l => l.enabled = false), () => isiklar.ForEach(l => l.enabled = true));
            if (kamVeri != null)
            {
                var eskiSSAO = kamVeri.renderPostProcessing;
                Satir("fog kapali", () => RenderSettings.fog = false, () => RenderSettings.fog = true);
            }
            Satir("kalite High (3)", () => QualitySettings.SetQualityLevel(3, true), () => QualitySettings.SetQualityLevel(5, true));
            Satir("kalite Medium (2)", () => QualitySettings.SetQualityLevel(2, true), () => QualitySettings.SetQualityLevel(5, true));
            sb.AppendLine("  spot golgeli: " + string.Join(" | ", spotGolge.Select(l => l.name + " coz " + l.shadowResolution + " yogunluk " + l.intensity)));
            File.WriteAllText(cikti, sb.ToString());
        }
        catch (Exception e) { File.WriteAllText(cikti, "HATA " + e); }
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
