using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Play modunda yurunebilir noktalardan 8 yone render alir; occlusion culling ACIK ile KAPALI goruntuleri
// karsilastirir. Fark = occlusion verisinin yanlis kestigi yer. (Edit modunda occlusion verisi kullanilmiyor: Play sart.)
// -okOut <klasor> -okSahne <yol> -okNokta <x y z satirli dosya> [-okKaydet 8]
public static class OklusyonTest
{
    static string cikti, sahne, noktaDosya;
    static int kare, kaydetSayi = 8;
    static readonly StringBuilder sb = new StringBuilder();
    static RenderTexture rt; static Texture2D tex;

    public static void Run()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        string Arg(string ad) { int i = System.Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        cikti = Arg("-okOut"); sahne = Arg("-okSahne"); noktaDosya = Arg("-okNokta");
        if (Arg("-okKaydet") != null) kaydetSayi = int.Parse(Arg("-okKaydet"));
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, tur) => { if (tur != LogType.Log) sb.AppendLine($"[{tur}] {m.Split('\n')[0]}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static Color32[] Cek(Camera c)
    {
        c.targetTexture = rt; c.Render(); c.targetTexture = null;
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = null;
        return tex.GetPixels32();
    }

    static float Fark(Color32[] x, Color32[] y)
    {
        int n = 0;
        for (int i = 0; i < x.Length; i++)
            if (Mathf.Abs(x[i].r - y[i].r) + Mathf.Abs(x[i].g - y[i].g) + Mathf.Abs(x[i].b - y[i].b) > 60) n++;
        return n / (float)x.Length;
    }

    static void Kaydet(Color32[] px, string ad)
    {
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        t.SetPixels32(px); t.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), t.EncodeToPNG());
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 60; rt = new RenderTexture(480, 270, 24); tex = new Texture2D(480, 270, TextureFormat.RGB24, false); return; }
            if (kare != 40) return;

            var gm = Object.FindObjectOfType<GameManager>();
            gm.StopAllCoroutines();
            sb.AppendLine($"Sahne {sahne}; kamera far={gm.benimCam.farClipPlane} fov={gm.benimCam.fieldOfView} occlusion={gm.benimCam.useOcclusionCulling}");

            var go = new GameObject("OkKamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(gm.benimCam);
            cam.cullingMask = -1; cam.targetTexture = null;

            var C = CultureInfo.InvariantCulture;
            var noktalar = File.ReadAllLines(noktaDosya).Where(l => l.Trim().Length > 0).Select(l => l.Split(' '))
                .Select(p => new Vector3(float.Parse(p[0], C), float.Parse(p[1], C), float.Parse(p[2], C))).ToList();
            sb.AppendLine($"Olcum noktasi: {noktalar.Count} x 8 yon");

            var kotu = new List<(float oran, string ad)>();
            double msK = 0, msA = 0, toplamFark = 0; int olcum = 0, kayit = 0;
            foreach (var p in noktalar)
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    cam.transform.position = p + Vector3.up * 1.7f; cam.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    cam.useOcclusionCulling = false; var referans = Cek(cam); msK += sw.Elapsed.TotalMilliseconds; sw.Restart();
                    cam.useOcclusionCulling = true; var occ = Cek(cam); msA += sw.Elapsed.TotalMilliseconds;
                    olcum++;
                    float f = Fark(referans, occ); toplamFark += f;
                    if (f > 0.005f)
                    {
                        kotu.Add((f, $"({p.x:F0},{p.z:F0}) yaw {yaw}"));
                        if (kayit++ < kaydetSayi) { Kaydet(referans, $"kapali_{kayit}"); Kaydet(occ, $"acik_{kayit}"); sb.AppendLine($"   kayit {kayit}: ({p.x:F1},{p.z:F1}) yaw {yaw} %{f * 100:F1}"); }
                    }
                }
            sb.AppendLine($"SONUC: bozuk bakis (>%0.5 fark) {kotu.Count}/{olcum}; ortalama fark {toplamFark / olcum * 100:F2}%; render KAPALI {msK / olcum:F2} ms, ACIK {msA / olcum:F2} ms");
            foreach (var k in kotu.OrderByDescending(k => k.oran).Take(12)) sb.AppendLine($"   %{k.oran * 100:F1}  {k.ad}");
            File.WriteAllText(Path.Combine(cikti, "oklusyon.txt"), sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (System.Exception e) { sb.AppendLine("HATA " + e); File.WriteAllText(Path.Combine(cikti, "oklusyon.txt"), sb.ToString()); EditorApplication.Exit(3); }
    }
}
