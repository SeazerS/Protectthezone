using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): menu akisi Play modunda - AnaMenu -> OYNA -> Karantina Sokagi yuklenir ->
// ESC paneli -> ANA MENU -> Sehir (SampleScene) -> TEKRAR OYNA -> CIKIS (editorde Play durur). Her adimda zaman
// olcegi, duraklatma bayragi, savunma noktasi sayisi, gorev metni; tum hata / istisna loglari sayilir.
public static class KarantinaMenuTest
{
    static string cikti;
    static int kare, adim, bekle;
    static readonly StringBuilder log = new StringBuilder();
    static int hata;

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-kmOut") ?? "MenuTest";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                hata++;
                if (hata <= 15) log.AppendLine("   !! " + t + ": " + m.Split('\n')[0]);
            }
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) { log.AppendLine($"[{kare} / {Time.realtimeSinceStartup:F1} sn] {s}"); }
    static void Yaz() => File.WriteAllText(Path.Combine(cikti, "menu_test.txt"), log + $"\nTOPLAM HATA: {hata}\n", Encoding.UTF8);

    static string Durum()
    {
        var gm = GameManager.Instance;
        return $"sahne={SceneManager.GetActiveScene().name} timeScale={Time.timeScale} durakli={GameManager.isGamePaused} imlec={Cursor.lockState}" +
               (gm != null ? $" savunma={SavunmaNoktasi.Hepsi.Count} ({string.Join(",", SavunmaNoktasi.Hepsi.Select(s => s.ad))}) gorev='{gm.gorevMetni}' cubuk={gm.HealtBar.fillAmount:F2}" : "");
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying)
            {
                if (adim == 9)
                {
                    L("CIKIS sonrasi Play durdu (beklenen)");
                    Yaz();
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                }
                return;
            }
            kare++;
            if (kare == 1) Time.captureFramerate = 30;
            if (bekle > 0) { bekle--; return; }
            var menu = Object.FindObjectOfType<AnaMenu>();
            switch (adim)
            {
                case 0:
                    if (kare < 20) return;
                    L("menu acildi: " + (menu != null) + " " + Durum());
                    menu.Oyna();
                    L("OYNA -> harita paneli acik: " + menu.haritaPanel.activeSelf);
                    menu.HaritaSec("KarantinaSokagi");
                    adim = 1;
                    break;
                case 1:
                    if (SceneManager.GetActiveScene().name != "KarantinaSokagi" || GameManager.Instance == null) return;
                    L("Karantina Sokagi yuklendi");
                    bekle = 60; adim = 2;
                    break;
                case 2:
                    L("2 sn sonra: " + Durum());
                    typeof(GameManager).GetMethod("PauseGame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(GameManager.Instance, null);
                    L("ESC paneli: " + GameManager.Instance.PausePanel.activeSelf + " ANA MENU dugmesi: " + (GameManager.Instance.PausePanel.transform.Find("AnaMenu") != null) + " " + Durum());
                    GameManager.Instance.AnaMenuyeDon();
                    adim = 3;
                    break;
                case 3:
                    if (SceneManager.GetActiveScene().name != "AnaMenu" || menu == null) return;
                    bekle = 10; adim = 4;
                    break;
                case 4:
                    L("ANA MENU'ye donuldu: " + Durum() + " ana panel: " + menu.anaPanel.activeSelf);
                    menu.HaritaSec("SampleScene");
                    adim = 5;
                    break;
                case 5:
                    if (SceneManager.GetActiveScene().name != "SampleScene" || GameManager.Instance == null) return;
                    bekle = 60; adim = 6;
                    break;
                case 6:
                    L("Sehir (SampleScene) 2 sn sonra: " + Durum());
                    GameManager.Instance.AttackHealtBar(0.3f);
                    L("hasar sonrasi cubuk " + GameManager.Instance.HealtBar.fillAmount.ToString("F2") + "; TEKRAR OYNA");
                    GameManager.Instance.RestartGame();
                    adim = 7;
                    bekle = 5;
                    break;
                case 7:
                    if (SceneManager.GetActiveScene().name != "SampleScene" || GameManager.Instance == null || GameManager.Instance.HealtBar.fillAmount < 0.99f) return;
                    bekle = 30; adim = 8;
                    break;
                case 8:
                    L("TEKRAR OYNA sonrasi: " + Durum());
                    L("CIKIS cagriliyor");
                    adim = 9;
                    GameManager.Instance.ExitGame();
                    break;
            }
            if (kare > 120000) { L("ZAMAN ASIMI adim " + adim); Yaz(); EditorApplication.Exit(4); }
        }
        catch (Exception e)
        {
            L("HATA " + e);
            Yaz();
            EditorApplication.Exit(3);
        }
    }
}
