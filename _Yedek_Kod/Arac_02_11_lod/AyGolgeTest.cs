using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): gece ay isiginin golgesi gorunuyor mu, kapatinca ne kazaniliyor (kare + fark olcusu)
// -agOut <klasor> -agSahne <yol> -agNokta "x,y,z,yaw;..."
public static class AyGolgeTest
{
    static string cikti, sahne, noktaArg;
    static int kare;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-agOut") ?? "X:/ay_golge";
        sahne = Arg("-agSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        noktaArg = Arg("-agNokta") ?? "0,0,-54,0;7,0,4,180;-3,0,30,180";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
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
            var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
            if (kare >= 20 && gg != null) { gg.gununSuresi = 100000f; if (kare == 20) gg.Saat = 23.5f; }
            if (kare < 90) return;
            QualitySettings.SetQualityLevel(5, true);
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.CompareTag("MainCamera"));
            var rt = new RenderTexture(1920, 1080, 24);
            var a = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var b = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            var gunes = gg.gunes;
            var sb = new StringBuilder($"== {sahne} gece 23:30 Ultra; ay isigi yogunluk {gunes.intensity:F3} golge {gunes.shadows} guc {gunes.shadowStrength:F2}\n");
            LightShadows eski = gunes.shadows;
            int i = 0;
            foreach (string s in noktaArg.Split(';'))
            {
                var p = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                cam.transform.SetPositionAndRotation(new Vector3(p[0], p[1] + 1.7f, p[2]), Quaternion.Euler(4f, p[3], 0f));
                double Olc(Texture2D t)
                {
                    cam.targetTexture = rt;
                    for (int k = 0; k < 3; k++) cam.Render();
                    var sw = Stopwatch.StartNew();
                    for (int k = 0; k < 8; k++) { cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
                    sw.Stop();
                    RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply(); RenderTexture.active = null;
                    cam.targetTexture = null;
                    return sw.Elapsed.TotalMilliseconds / 8;
                }
                gunes.shadows = eski;
                double msA = Olc(a);
                gunes.shadows = LightShadows.None;
                double msB = Olc(b);
                gunes.shadows = eski;
                var pa = a.GetPixels32(); var pb = b.GetPixels32();
                double fark = 0; int buyuk = 0;
                for (int k = 0; k < pa.Length; k++)
                {
                    int d = Math.Abs(pa[k].r - pb[k].r) + Math.Abs(pa[k].g - pb[k].g) + Math.Abs(pa[k].b - pb[k].b);
                    fark += d;
                    if (d > 12) buyuk++;
                }
                sb.AppendLine($"  nokta {i}: golgeli {msA:F2} ms, golgesiz {msB:F2} ms; ortalama piksel farki {fark / pa.Length / 3:F2} / 255, 4+ seviye fark eden piksel %{100.0 * buyuk / pa.Length:F2}");
                File.WriteAllBytes(Path.Combine(cikti, $"n{i}_golgeli.jpg"), a.EncodeToJPG(90));
                File.WriteAllBytes(Path.Combine(cikti, $"n{i}_golgesiz.jpg"), b.EncodeToJPG(90));
                i++;
            }
            File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); }
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
