using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Ayarlar panelinin yerleşimi (dürbün satırı, kalite satırı, alt düğmeler, yazı küçültme) SettingsManager'da çalışma anında yapılıyordu:
// düzenleyicide (Game / Scene görünümü) panel eski haliyle, taşan yazı ve panelin kenarına yapışan düğmelerle görünüyordu.
// Burada aynı kod düzenleyicide bir kez çalıştırılıp üç sahneye kaydedilir; oyunda tekrar çalışması bir şeyi değiştirmez.
public static class AyarPaneliIsle
{
    static readonly string[] Sahneler =
    {
        "Assets/Scenes/AnaMenu.unity",
        "Assets/Scenes/KarantinaSokagi.unity",
        "Assets/Scenes/SampleScene.unity",
    };

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[AyarPaneli] " + s); }

    [MenuItem("Oyun/Menu ve Savunma/Ayar panelini sahneye isle (3 sahne)")]
    public static void MenuIsle()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string ilk = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        log.Clear();
        Isle();
        if (!string.IsNullOrEmpty(ilk)) EditorSceneManager.OpenScene(ilk, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Ayar paneli", log.ToString(), "Tamam");
    }

    // batch: -apOut <klasor>
    public static void Batch()
    {
        string a = Environment.GetCommandLineArgs().SkipWhile(x => x != "-apOut").Skip(1).FirstOrDefault() ?? "AyarPaneliRapor";
        Directory.CreateDirectory(a);
        try
        {
            log.Clear();
            Isle();
            File.WriteAllText(Path.Combine(a, "ayar_paneli_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(a, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static void Isle()
    {
        foreach (var yol in Sahneler)
        {
            if (!File.Exists(yol)) { L(yol + ": yok, atlandi"); continue; }
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            var yoneticiler = Object.FindObjectsOfType<SettingsManager>(true);
            if (yoneticiler.Length == 0) { L(yol + ": SettingsManager yok"); continue; }
            foreach (var sm in yoneticiler)
            {
                Transform panel = Panel(sm);
                if (panel == null) { L(yol + ": panel bulunamadi"); continue; }
                string once = Imza(panel);
                Vector2 once_boy = ((RectTransform)panel).sizeDelta;
                int satirOnce = SatirSayisi(panel);
                sm.DuzeniKur();
                sm.VarsayilanlariGoster();
                string birinci = Imza(panel);
                // ikinci çağrı (oyun başlarken olacağı gibi) hiçbir şeyi değiştirmemeli
                sm.DuzeniKur();
                sm.VarsayilanlariGoster();
                string ikinci = Imza(panel);
                EditorUtility.SetDirty(sm);
                L($"{yol}: panel {panel.name} {once_boy} -> {((RectTransform)panel).sizeDelta}, kaydirici satiri {satirOnce} -> {SatirSayisi(panel)}, " +
                  $"degisti={(once != birinci)}, ikinci cagrida degisen={(birinci != ikinci ? "EVET (SORUN)" : "yok")}");
            }
            EditorSceneManager.MarkSceneDirty(sahne);
            EditorSceneManager.SaveScene(sahne);
        }
    }

    // masterSlider -> satır -> panel
    static Transform Panel(SettingsManager sm)
    {
        return sm.masterSlider != null && sm.masterSlider.transform.parent != null ? sm.masterSlider.transform.parent.parent : null;
    }

    static int SatirSayisi(Transform panel) => panel.GetComponentsInChildren<UnityEngine.UI.Slider>(true).Length;

    // panelin altındaki her RectTransform'un konumu / boyu ve yazı ayarları
    static string Imza(Transform panel)
    {
        var sb = new StringBuilder();
        foreach (var rt in panel.GetComponentsInChildren<RectTransform>(true))
        {
            sb.Append(rt.name).Append('|').Append(rt.anchoredPosition.ToString("F2")).Append('|').Append(rt.sizeDelta.ToString("F2")).Append('|')
              .Append(rt.anchorMin.ToString("F2")).Append(rt.anchorMax.ToString("F2"));
            var t = rt.GetComponent<TextMeshProUGUI>();
            if (t != null) sb.Append('|').Append(t.enableAutoSizing).Append(t.fontSizeMin.ToString("F1")).Append('-').Append(t.fontSizeMax.ToString("F1")).Append('|').Append(t.text);
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
