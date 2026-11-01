using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): yanki anlatim kartlari ve menu sayfasi
// -yaOut <klasor> -yaSahne <yol> [-yaMenu 1] [-yaG 1920 -yaY 1080]
public static class YankiAnlatimTest
{
    static string cikti, sahne;
    static bool menu;
    static int kare, gen = 1920, yuk = 1080, asama, asamaKaresi;
    static RenderTexture rt;
    static Texture2D tex;
    static Camera arayuzKam;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-yaOut") ?? "X:/giris/yanki";
        sahne = Arg("-yaSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        menu = Arg("-yaMenu") == "1";
        if (Arg("-yaG") != null) gen = int.Parse(Arg("-yaG"));
        if (Arg("-yaY") != null) yuk = int.Parse(Arg("-yaY"));
        Directory.CreateDirectory(cikti);
        PlayerPrefs.DeleteKey(YankiAnlatimi.Anahtar);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Warning) L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault());
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                rt = new RenderTexture(gen, yuk, 24);
                tex = new Texture2D(gen, yuk, TextureFormat.RGB24, false);
                return;
            }
            if (menu) MenuAdim(); else OyunAdim();
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    // ------------------------------------------------------------ oyun ici kartlar
    static void OyunAdim()
    {
        var g = GirisSahnesi.Aktif;
        if (g != null)
        {
            if (g.Zaman >= 1.05f && !(bool)typeof(GirisSahnesi).GetField("atlandi", Ozel).GetValue(g))
            {
                typeof(GirisSahnesi).GetField("atlandi", Ozel).SetValue(g, true);
                typeof(GirisSahnesi).GetField("atlaZamani", Ozel).SetValue(g, g.Zaman);
            }
            return;
        }
        if (GameManager.Instance == null || GirisSahnesi.Oynuyor) return;
        if (asama == 0) { asama = 1; asamaKaresi = kare; L("giris atlandi, 1. dalga"); }
        int k = kare - asamaKaresi;
        switch (asama)
        {
            case 1:   // KAYIT karti
                if (k == 90 || k == 210 || k == 330 || k == 540) Cek("1_kayit_" + k / 30);
                if (k == 600) { L("1. dalgada kaybediliyor"); GameManager.Instance.AttackHealtBar(5f); }
                if (k == 615) { Kart("kaybedince (duraklatma)"); Cek("2_oyun_sonu"); GameManager.Instance.RestartGame(); asama = 2; asamaKaresi = kare; }
                break;
            case 2:   // tekrar: kirmizi yanki karti
                if (k == 30) L("yeniden yuklendi, Aktif giris=" + (GirisSahnesi.Aktif != null));
                if (k == 120 || k == 240 || k == 390) Cek("3_kayip_" + k / 30);
                if (k == 450)
                {
                    var gm = GameManager.Instance;
                    var alan = typeof(GameManager).GetField("currentStageIndex", Ozel);
                    int n = 0;
                    while ((int)alan.GetValue(gm) == 0 && n++ < 200) gm.EnemyCounterUpdate();
                    L("2. dalgaya gecildi (" + n + " oldurme sayildi)");
                    asama = 3; asamaKaresi = kare;
                }
                break;
            case 3:   // mavi klon karti
                if (k == 45 || k == 120 || k == 270 || k == 480) Cek("4_klon_" + k / 30);
                if (k == 500) { L("bitti"); Bitir(0); }
                break;
        }
    }

    static void Kart(string etiket)
    {
        var k = GameObject.Find("YankiAnlatimi");
        if (k == null) { L($"kart {etiket}: yok"); return; }
        var cg = k.GetComponent<CanvasGroup>();
        var y = k.GetComponentsInChildren<TextMeshProUGUI>(true);
        string tasan = string.Join(",", y.Where(t => t.isTextOverflowing).Select(t => t.name));
        L($"kart {etiket}: aktif={k.activeSelf} alfa={(cg != null ? cg.alpha : -1f):F2} baslik='{y.FirstOrDefault(t => t.name == "Baslik")?.text}' boy={((RectTransform)k.transform).sizeDelta} tasan=[{tasan}] paused={GameManager.isGamePaused}");
    }

    static void Cek(string ad)
    {
        Kart(ad);
        var gm = GameManager.Instance;
        var cam = Camera.main;
        Canvas tuval = gm != null && gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas : null;
        RenderMode eski = RenderMode.ScreenSpaceOverlay;
        if (tuval != null)
        {
            eski = tuval.renderMode;
            tuval.renderMode = RenderMode.ScreenSpaceCamera;
            tuval.worldCamera = cam;
            tuval.planeDistance = 0.5f;
            Canvas.ForceUpdateCanvases();
        }
        int maske = cam.cullingMask;
        cam.cullingMask |= 1 << 5;
        var eskiHedef = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.cullingMask = maske;
        Oku(ad);
        cam.targetTexture = eskiHedef;
        if (tuval != null) tuval.renderMode = eski;
    }

    static void Oku(string ad)
    {
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }

    // ------------------------------------------------------------ menu sayfasi
    static void MenuAdim()
    {
        var anaMenu = Object.FindObjectOfType<AnaMenu>();
        if (anaMenu == null) return;
        if (kare == 20) anaMenu.NasilOynanir();
        if (kare == 30) MenuCek("m1_kontroller");
        if (kare == 35)
        {
            var d = GameObject.Find("YankiSayfasiDugmesi");
            L("sayfa dugmesi: " + (d != null));
            if (d != null) d.GetComponent<Button>().onClick.Invoke();
        }
        if (kare == 45)
        {
            MenuCek("m2_yanki");
            var sayfa = GameObject.Find("YankiSayfasi");
            foreach (var t in Object.FindObjectsOfType<TextMeshProUGUI>())
            {
                if (!t.isActiveAndEnabled) continue;
                t.ForceMeshUpdate();
                var r = t.rectTransform.rect;
                if (t.isTextOverflowing || t.preferredWidth > r.width + 1f) L($"TASMA: {t.name} '{t.text}' tercih={t.preferredWidth:F0} alan={r.width:F0}");
            }
            L("yanki sayfasi aktif=" + (sayfa != null && sayfa.activeInHierarchy));
        }
        if (kare == 50) { GameObject.Find("YankiSayfasiDugmesi").GetComponent<Button>().onClick.Invoke(); }
        if (kare == 58)
        {
            MenuCek("m3_geri_kontroller");
            anaMenu.Geri();
            anaMenu.NasilOynanir();
        }
        if (kare == 66) { MenuCek("m4_yeniden_acilis"); Bitir(0); }
    }

    static void MenuCek(string ad)
    {
        if (arayuzKam == null)
        {
            arayuzKam = new GameObject("TestArayuzKamerasi").AddComponent<Camera>();
            arayuzKam.clearFlags = CameraClearFlags.SolidColor;
            arayuzKam.backgroundColor = new Color(0.05f, 0.06f, 0.07f);
            arayuzKam.cullingMask = ~0;
            arayuzKam.enabled = false;
        }
        arayuzKam.targetTexture = rt;
        var tuvaller = Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
        foreach (var c in tuvaller) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = arayuzKam; c.planeDistance = 1f; c.gameObject.layer = 5; }
        Canvas.ForceUpdateCanvases();
        arayuzKam.Render();
        Oku(ad);
        foreach (var c in tuvaller) c.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    static void Bitir(int kod)
    {
        // test sayaci kullanicinin editor ayarina kalmasin
        PlayerPrefs.DeleteKey(YankiAnlatimi.Anahtar);
        PlayerPrefs.Save();
        L("bitti kod=" + kod);
        EditorApplication.Exit(kod);
    }
}
