using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// UI tasarimi iki surum arasinda tek tikla gecilebilir:
//   Oyun > UI > Eski tasarima don   (_Yedek_UI\Eski : orijinal UI, kod ve sahne)
//   Oyun > UI > Yeni tasarima gec   (_Yedek_UI\Yeni : "taktik minimal" UI)
// Her surum 3 dosyadan olusur: SampleScene.unity, GameManager.cs, GeriBildirimHUD.cs (proje kokundeki _Yedek_UI altinda).
// Gecis bu uc dosyayi Assets altina kopyalar. Oyunun baslangic yuksekligi duzeltmesi iki surumde de vardir.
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

    // Komut satirindan (-executeMethod) sormadan gecis: dogrulama/test icin.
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

        // Yedek, projedeki koddan eskiyse (26.10'dan sonra eklenen dalga dengesi, zombi vurusu, sesler, ana menu...)
        // gecis bunlari siler ve proje derlenmez (AnaMenu.cs yeni GameManager'a bagli). Varsayilan: vazgec.
        string yedekKod = File.ReadAllText(Path.Combine(kaynak, "GameManager.cs"));
        string simdikiKod = File.ReadAllText(Path.Combine(proje, "Assets", "Script", "GameManager.cs"));
        if (simdikiKod.Contains("YeniOyunHazirla") && !yedekKod.Contains("YeniOyunHazirla"))
        {
            const string uyari = "Bu yedek 26.10 tarihli ve projedeki koddan ESKI. Gecersen sonraki turlardaki degisiklikler " +
                                 "(dalga dengesi, zombi vurusu, sesler, savunma isaretleri, ana menu, SampleScene duzeltmeleri) silinir ve " +
                                 "proje DERLENMEZ (AnaMenu.cs yeni GameManager'a bagli). Onerilmez.";
            if (!sor) { Debug.LogError("UiSurumGecisi: " + uyari); return; }
            bool vazgec = EditorUtility.DisplayDialog("UYARI: eski yedek", uyari, "Vazgec", "Yine de gec");
            if (vazgec) return;
        }

        // Acik sahneyi birak (dosya ustune yazilacak), dosyalari kopyala, sahneyi yeniden ac.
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
