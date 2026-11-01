using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): bir sahneyi Play modunda acip oyuncu kamerasinin 1920x1080 cizim suresini olcer
// (her kare GPU ile senkron: 1 piksel geri okunur). Eski ve yeni sahneyi ayni makinede karsilastirmak icin.
public static class KarantinaPerf
{
    static string cikti, sahne;
    static int kare;

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        sahne = KarantinaKurulum.Arg("-ksSahne") ?? KarantinaSahne.SahneYolu;
        Directory.CreateDirectory(cikti);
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
            if (kare < 60) return;
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.CompareTag("MainCamera"));
            var rt = new RenderTexture(1920, 1080, 24);
            var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var bas = cam.transform.rotation;
            string sonuc = Path.GetFileNameWithoutExtension(sahne) + ":";
            foreach (float yaw in new[] { 0f, 90f, 180f })
            {
                cam.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                for (int i = 0; i < 5; i++) Ciz(cam, rt, tex);
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < 30; i++) Ciz(cam, rt, tex);
                sw.Stop();
                sonuc += string.Format(" yon{0}={1:F2}ms", yaw, sw.Elapsed.TotalMilliseconds / 30.0);
            }
            cam.transform.rotation = bas;
            File.AppendAllText(Path.Combine(cikti, "perf.txt"), sonuc + "\n");
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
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
