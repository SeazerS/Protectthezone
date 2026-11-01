using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gelistirme araci (sadece kopyada): Play modunda GameManager.RestartGame() sahneyi yeniden yukleyebiliyor mu?
public static class KarantinaYenidenBaslaTest
{
    static string cikti; static int kare; static int ilkId;

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        string sahne = KarantinaKurulum.Arg("-ksSahne") ?? KarantinaSahne.SahneYolu;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) File.AppendAllText(Path.Combine(cikti, "restart.txt"), "LOG " + t + ": " + m + "\n"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 30)
            {
                ilkId = GameManager.Instance.GetInstanceID();
                File.AppendAllText(Path.Combine(cikti, "restart.txt"), "once: sahne=" + SceneManager.GetActiveScene().name + " buildIndex=" + SceneManager.GetActiveScene().buildIndex + " gm=" + ilkId + "\n");
                GameManager.Instance.RestartGame();
            }
            if (kare == 90)
            {
                var gm = GameManager.Instance;
                File.AppendAllText(Path.Combine(cikti, "restart.txt"), "sonra: sahne=" + SceneManager.GetActiveScene().name + " gm=" + (gm != null ? gm.GetInstanceID().ToString() : "yok") +
                    " yeniden_yuklendi=" + (gm != null && gm.GetInstanceID() != ilkId) + " timeScale=" + Time.timeScale + "\n");
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            File.AppendAllText(Path.Combine(cikti, "restart.txt"), "HATA " + e + "\n");
            EditorApplication.Exit(3);
        }
    }
}
