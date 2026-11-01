using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Ayarlar panelindeki kaydiricilar surukleniyordu ama olay almiyordu: UI yenilemesi (UiYenile) slider'in zemin / tutamac
// gorsellerinin "Raycast Target" kutusunu kapatmisti, kok nesnede de Graphic yoktu -> imlecin altinda hicbir UI nesnesi
// bulunmuyor, slider tiklama / surukleme almiyordu (ESC menusundeki ayarlar dahil: hepsi ayni panel).
// Her slider'a: tutamac + zemin tiklanabilir, kok nesneye gorunmez tam boy tiklama alani (zemin sadece 8 px yuksekti).
// Tekrar calistirilabilir. AnaMenu paneli SampleScene'den kopyalandigi icin OyunMenuKurulumu da PaneliOnar'i cagirir.
public static class KaydiriciOnarim
{
    static readonly string[] Sahneler =
    {
        "Assets/Scenes/SampleScene.unity",
        "Assets/Scenes/AnaMenu.unity",
        "Assets/KarantinaSokagi/KarantinaSokagi.unity",
    };

    static readonly StringBuilder log = new StringBuilder();
    static void L(string s) { log.AppendLine(s); Debug.Log("[Kaydirici] " + s); }

    [MenuItem("Oyun/Menu ve Savunma/Kaydiricilari onar")]
    public static void MenuOnar()
    {
        if (!EditorUtility.DisplayDialog("Kaydiricilari onar",
            "SampleScene, AnaMenu ve KarantinaSokagi sahnelerindeki ayarlar kaydiricilarina tiklama alani eklenecek (sahneler kaydedilir).",
            "Onar", "Vazgec")) return;
        HepsiniOnar();
        Debug.Log("[Kaydirici] bitti:\n" + log);
    }

    public static void HepsiniOnarBatch()
    {
        string cikti = Arg("-kaydiriciOut") ?? "KaydiriciRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            HepsiniOnar();
            File.WriteAllText(Path.Combine(cikti, "kaydirici_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + log, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static string Arg(string ad)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, ad);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    static void HepsiniOnar()
    {
        foreach (var yol in Sahneler)
        {
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            int sayi = 0, degisen = 0;
            foreach (var s in UnityEngine.Object.FindObjectsOfType<Slider>(true))
            {
                sayi++;
                degisen += Onar(s);
            }
            if (degisen > 0)
            {
                EditorSceneManager.MarkSceneDirty(sahne);
                EditorSceneManager.SaveScene(sahne);
            }
            L($"{yol}: {sayi} kaydirici, {degisen} degisiklik");
        }
    }

    // Bir panelin altindaki tum kaydiricilari onarir (OyunMenuKurulumu kopyalanan paneli icin).
    public static int PaneliOnar(GameObject panel)
    {
        int degisen = 0;
        foreach (var s in panel.GetComponentsInChildren<Slider>(true)) degisen += Onar(s);
        return degisen;
    }

    // Donen deger: yapilan degisiklik sayisi (0 = zaten dogru).
    public static int Onar(Slider s)
    {
        int degisen = 0;

        void Hedef(Graphic g, bool acik)
        {
            if (g == null || g.raycastTarget == acik) return;
            g.raycastTarget = acik;
            EditorUtility.SetDirty(g);
            degisen++;
        }

        // Kok: gorunmez ama tiklanabilir (alpha 0 olsa da raycast alir).
        var kok = s.GetComponent<Image>();
        if (kok == null)
        {
            kok = s.gameObject.AddComponent<Image>();
            kok.color = new Color(1f, 1f, 1f, 0f);
            degisen++;
        }
        Hedef(kok, true);

        if (s.handleRect != null)
        {
            var tutamac = s.handleRect.GetComponent<Graphic>();
            Hedef(tutamac, true);
            if (s.targetGraphic == null && tutamac != null) { s.targetGraphic = tutamac; EditorUtility.SetDirty(s); degisen++; }
        }
        var zemin = s.transform.Find("Background");
        if (zemin != null) Hedef(zemin.GetComponent<Graphic>(), true);
        // Dolgu olay almasin: tiklama zemin / kokte yakalanir, dolgu uzerinde bos nokta kalmaz.
        if (s.fillRect != null) Hedef(s.fillRect.GetComponent<Graphic>(), false);
        return degisen;
    }
}
