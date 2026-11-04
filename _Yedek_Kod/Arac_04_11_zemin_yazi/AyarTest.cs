using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada, ses kapali): ayar varsayilanlari / bir kerelik gecis
// -ayOut <dosya> -aySahne <yol> [-aySifirla 1]
public static class AyarTest
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    static void Yaz(string etiket)
    {
        sb.AppendLine($"{etiket}: AyarSurumu={PlayerPrefs.GetInt("AyarSurumu", -1)} GenelSes={PlayerPrefs.GetFloat("GenelSes", -1)} Muzik={PlayerPrefs.GetFloat("MuzikSesi", -1)} Efekt={PlayerPrefs.GetFloat("EfektSesi", -1)} Fare={PlayerPrefs.GetFloat("FareHassasiyeti", -1)} Durbun={PlayerPrefs.GetFloat("DurbunHassasiyeti", -1)} TamEkran={PlayerPrefs.GetInt("TamEkran", -1)} Kalite={PlayerPrefs.GetInt("GrafikKalitesi", -1)}");
    }

    public static void Run()
    {
        cikti = Arg("-ayOut") ?? "X:/ayar.txt";
        Yaz("once");
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-aySahne") ?? "Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) sb.AppendLine("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Kaydiricilar(SettingsManager s, string etiket)
    {
        foreach (var ad in new[] { "masterSlider", "musicSlider", "sfxSlider", "sensitivitySlider", "durbunSlider" })
        {
            var sl = typeof(SettingsManager).GetField(ad).GetValue(s) as UnityEngine.UI.Slider;
            sb.AppendLine(sl == null ? $"  {etiket} {ad}: yok" : $"  {etiket} {ad}: deger {sl.value:F3} aralik {sl.minValue:F2}-{sl.maxValue:F2} konum %{100f * (sl.value - sl.minValue) / (sl.maxValue - sl.minValue):F0}");
        }
        sb.AppendLine($"  {etiket} statik: fare {SettingsManager.mouseSensitivity:F3} durbun {SettingsManager.durbunHassasiyeti:F3}");
        if (s.audioMixer != null && s.audioMixer.GetFloat("MasterVolume", out float db)) sb.AppendLine($"  {etiket} mixer MasterVolume {db:F1} dB");
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare < 15) return;
            var s = UnityEngine.Object.FindObjectOfType<SettingsManager>(true);
            if (s == null) { sb.AppendLine("SettingsManager yok"); Bitir(2); return; }
            Yaz("acilistan sonra");
            Kaydiricilar(s, "acilis");
            if (Arg("-aySifirla") == "1")
            {
                s.ResetToDefaults();
                Yaz("VARSAYILAN'dan sonra");
                Kaydiricilar(s, "varsayilan");
            }
            Bitir(0);
        }
        catch (Exception e) { sb.AppendLine("HATA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        File.WriteAllText(cikti, sb.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }
}
