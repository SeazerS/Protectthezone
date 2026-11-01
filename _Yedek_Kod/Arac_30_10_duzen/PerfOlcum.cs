using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): sahneyi Play modunda acip belirli noktalardan / yonlerden oyuncu kamerasinin 1920x1080 cizim suresini
// (GPU ile senkron: 1 piksel geri okunur) kalite seviyesi basina olcer.
// -pfOut <dosya> -pfSahne <yol> -pfKalite 5,4,3 -pfNokta "x,y,z;x,y,z" -pfAdet 12
public static class PerfOlcum
{
    static string cikti, sahne, noktaArg, kaliteArg;
    static int kare, adet = 12;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-pfOut") ?? "X:/perf.txt";
        sahne = Arg("-pfSahne") ?? "Assets/Scenes/SampleScene.unity";
        noktaArg = Arg("-pfNokta");
        kaliteArg = Arg("-pfKalite") ?? "5,4,3";
        if (Arg("-pfAdet") != null) adet = int.Parse(Arg("-pfAdet"));
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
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
            var sb = new StringBuilder();
            sb.AppendLine("== " + sahne + "  (ms / kare, 1920x1080, GPU senkron; satir = nokta, sutun = yon 0/90/180/270)");
            foreach (string qs in kaliteArg.Split(','))
            {
                int q = int.Parse(qs);
                QualitySettings.SetQualityLevel(q, true);
                for (int i = 0; i < 6; i++) Ciz(cam, rt, tex);
                double toplam = 0; int n = 0;
                sb.AppendLine("-- kalite " + q + " " + QualitySettings.names[q]);
                foreach (var nokta in noktalar)
                {
                    string satir = "   " + nokta.ToString("F0") + ":";
                    foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                    {
                        cam.transform.SetPositionAndRotation(nokta + Vector3.up * 1.7f, Quaternion.Euler(0f, yaw, 0f));
                        for (int i = 0; i < 4; i++) Ciz(cam, rt, tex);
                        var sw = Stopwatch.StartNew();
                        for (int i = 0; i < adet; i++) Ciz(cam, rt, tex);
                        sw.Stop();
                        double ms = sw.Elapsed.TotalMilliseconds / adet;
                        toplam += ms; n++;
                        satir += " " + ms.ToString("F1");
                    }
                    sb.AppendLine(satir);
                }
                sb.AppendLine("   ORTALAMA " + (toplam / n).ToString("F2") + " ms");
            }
            File.WriteAllText(cikti, sb.ToString());
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(cikti + ".hata.txt", e.ToString());
            EditorApplication.Exit(3);
        }
    }

    static void Ciz(Camera cam, RenderTexture rt, Texture2D tex)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
    }
}
