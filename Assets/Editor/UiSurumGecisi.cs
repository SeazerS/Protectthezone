using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// eski ve yeni UI arasında geçiş
public static class UiSurumGecisi
{
    static readonly string[,] Dosyalar =
    {
        { "SampleScene.unity", "Assets/Scenes/SampleScene.unity" },
        { "GameManager.cs", "Assets/Script/GameManager.cs" },
        { "GeriBildirimHUD.cs", "Assets/Script/GeriBildirimHUD.cs" },
    };

    [MenuItem("Oyun/UI/Eski tasarima don")]
    static void EskiMenu() { Gec("Eski", true); }

    [MenuItem("Oyun/UI/Yeni tasarima gec")]
    static void YeniMenu() { Gec("Yeni", true); }

    public static void EskiSormadan() { Gec("Eski", false); }
    public static void YeniSormadan() { Gec("Yeni", false); }

    static void Gec(string surum, bool sor)
    {
        string proje = Directory.GetParent(Application.dataPath).FullName;
        string kaynak = Path.Combine(proje, "_Yedek_UI", surum);
        if (!Directory.Exists(kaynak))
        {
            Mesaj("UI surumu", "'" + kaynak + "' klasoru bulunamadi.", sor);
            return;
        }
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Mesaj("UI surumu", "Once Play modunu durdurun.", sor);
            return;
        }
        if (sor && !EditorUtility.DisplayDialog("UI surumu", surum + " tasarima gecilsin mi?\n\nSahne, GameManager.cs ve GeriBildirimHUD.cs bu surumun kopyasiyla degisir. Acik sahnedeki kaydedilmemis degisiklikler kaybolur.", "Evet, gec", "Vazgec"))
        {
            return;
        }

        string yedekKod = File.ReadAllText(Path.Combine(kaynak, "GameManager.cs"));
        string simdikiKod = File.ReadAllText(Path.Combine(proje, "Assets", "Script", "GameManager.cs"));
        bool derlenmez = simdikiKod.Contains("YeniOyunHazirla") && !yedekKod.Contains("YeniOyunHazirla");
        // yedek projedekinden eskiyse sonradan yapılan her şey silinir
        var eskiler = new System.Collections.Generic.List<string>();
        for (int i = 0; i < Dosyalar.GetLength(0); i++)
        {
            string src = Path.Combine(kaynak, Dosyalar[i, 0]);
            string dst = Path.Combine(proje, Dosyalar[i, 1].Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(src) && File.Exists(dst) && File.GetLastWriteTimeUtc(dst) > File.GetLastWriteTimeUtc(src)
                && !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(src), File.ReadAllBytes(dst))) eskiler.Add(Dosyalar[i, 0]);
        }
        if (derlenmez || eskiler.Count > 0)
        {
            string uyari = "Bu yedekteki " + (eskiler.Count > 0 ? string.Join(", ", eskiler) : "GameManager.cs") + " projedekinden ESKI. " +
                           "Gecersen sonraki turlardaki degisiklikler (dalga dengesi, zombi vurusu, sesler, savunma isaretleri, ana menu, " +
                           "yanki, isabet isareti, SampleScene duzeltmeleri) silinir" +
                           (derlenmez ? " ve proje DERLENMEZ (AnaMenu.cs yeni GameManager'a bagli)" : "") + ". Onerilmez.";
            if (!sor) { Debug.LogError("UiSurumGecisi: " + uyari); return; }
            bool vazgec = EditorUtility.DisplayDialog("UYARI: eski yedek", uyari, "Vazgec", "Yine de gec");
            if (vazgec) return;
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        for (int i = 0; i < Dosyalar.GetLength(0); i++)
        {
            string src = Path.Combine(kaynak, Dosyalar[i, 0]);
            string dst = Path.Combine(proje, Dosyalar[i, 1].Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(src)) { Debug.LogError("UiSurumGecisi: kaynak dosya yok: " + src); continue; }
            File.Copy(src, dst, true);
        }
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        Debug.Log("UiSurumGecisi: '" + surum + "' UI surumu yuklendi.");
    }

    static void Mesaj(string baslik, string metin, bool sor)
    {
        if (sor) EditorUtility.DisplayDialog(baslik, metin, "Tamam");
        else Debug.LogError(baslik + ": " + metin);
    }
}
