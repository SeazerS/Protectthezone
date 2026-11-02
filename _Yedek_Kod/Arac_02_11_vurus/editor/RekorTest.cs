using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): rekor / istatistik akisi + menu ve oyun sonu panelleri.
// PlayerPrefs editorde gercek projeyle ORTAK: test anahtarlari once saklanir, sonunda geri yazilir / silinir.
// -rtOut <klasor>;  RekorTest.Menu  /  RekorTest.Bitis
public static class RekorTest
{
    static readonly string[] Anahtarlar =
    {
        "Toplam_Oldurme", "Toplam_Zafer",
        "Rekor_KarantinaSokagi_Dalga", "Rekor_KarantinaSokagi_Sure", "Rekor_KarantinaSokagi_Zafer",
        "Rekor_SampleScene_Dalga", "Rekor_SampleScene_Sure", "Rekor_SampleScene_Zafer",
    };
    static readonly Dictionary<string, int?> eski = new Dictionary<string, int?>();
    static string cikti;
    static int kare;
    static Camera kam;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "rekor.txt"), sb.ToString()); }

    static void Sakla()
    {
        foreach (var a in Anahtarlar) eski[a] = PlayerPrefs.HasKey(a) ? PlayerPrefs.GetInt(a) : (int?)null;
        L("onceki: " + string.Join(", ", eski.Select(e => e.Key + "=" + (e.Value?.ToString() ?? "yok"))));
        foreach (var a in Anahtarlar) PlayerPrefs.DeleteKey(a);
    }

    static void GeriYaz()
    {
        foreach (var e in eski) { if (e.Value.HasValue) PlayerPrefs.SetInt(e.Key, e.Value.Value); else PlayerPrefs.DeleteKey(e.Key); }
        PlayerPrefs.Save();
        L("anahtarlar geri yazildi: " + string.Join(", ", Anahtarlar.Select(a => a + "=" + (PlayerPrefs.HasKey(a) ? PlayerPrefs.GetInt(a).ToString() : "yok"))));
    }

    static void Durum(string etiket) => L(etiket + ": " + string.Join(", ", Anahtarlar.Select(a => a.Replace("Rekor_", "") + "=" + PlayerPrefs.GetInt(a))));

    static void Basla(string sahne, EditorApplication.CallbackFunction tik, Action hazirlik)
    {
        cikti = Arg("-rtOut") ?? "X:/rekor";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Sakla();
        hazirlik?.Invoke();
        EditorApplication.update += tik;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod) { GeriYaz(); L("bitti " + kod); EditorApplication.Exit(kod); }

    // ------------------------------------------------------------------ menü: örnek değerlerle ana panel + harita kartları
    // -rtBos: hiç rekor yokken (ilk açılış) görünüm
    public static void Menu() => Basla("Assets/Scenes/AnaMenu.unity", MenuTik, () =>
    {
        if (Environment.GetCommandLineArgs().Contains("-rtBos")) return;
        PlayerPrefs.SetInt("Toplam_Oldurme", 1284);
        PlayerPrefs.SetInt("Toplam_Zafer", 3);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Dalga", 5);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer", 2);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure", 761);
        PlayerPrefs.SetInt("Rekor_SampleScene_Dalga", 3);
    });

    static void MenuTik()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 10) { KameraKur(); return; }
            if (kare == 16) { Cek("menu_ana"); Object.FindObjectOfType<AnaMenu>().Oyna(); return; }
            if (kare == 22) { Cek("menu_harita"); Bitir(0); }
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    // ------------------------------------------------------------------ oyun: kayıp -> kaldığı dalgadan devam -> zafer
    static int asama;
    static float asamaKare;

    public static void Bitis() => Basla("Assets/Scenes/KarantinaSokagi.unity", BitisTik, () => Object.FindObjectOfType<GameManager>().girisSahnesi = false);

    static object Al(string ad)
    {
        var f = typeof(GameManager).GetField(ad, BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic);
        return f == null ? "?" : f.GetValue(f.IsStatic ? null : GameManager.Instance);
    }

    static void Ver(string ad, object deger) => typeof(GameManager).GetField(ad, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, deger);

    static void Cagir(string ad) => typeof(GameManager).GetMethod(ad, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(GameManager.Instance, null);

    // ------------------------------------------------------------------ nasıl oynanır > yankı protokolü sayfası
    public static void YankiSayfasi() => Basla("Assets/Scenes/AnaMenu.unity", YankiTik, null);

    static void YankiTik()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 8) { Object.FindObjectOfType<AnaMenu>().NasilOynanir(); return; }
            if (kare == 12)
            {
                var s = Object.FindObjectOfType<YankiMenuSayfasi>(true);
                typeof(YankiMenuSayfasi).GetMethod("Degistir", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, null);
                KameraKur();
                return;
            }
            if (kare == 18) { Cek("yanki_sayfasi"); Bitir(0); }
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    static void BitisTik()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
            var gm = GameManager.Instance;
            if (gm == null) return;
            switch (asama)
            {
                case 0:
                    // 1. deneme: ~3 sn, 7 öldürme, 3. dalgaya geçip kaybetti
                    if (kare < 90) return;
                    for (int i = 0; i < 7; i++) gm.EnemyCounterUpdate();
                    typeof(GameManager).GetMethod("LoadStage", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(gm, new object[] { 2, 2f, true });
                    L("1. deneme: sahne suresi " + Time.timeSinceLevelLoad.ToString("F1") + " sn, kayitli asama " + Al("savedStageIndex"));
                    Ver("savedStageIndex", 2);
                    Cagir("GameOver");
                    asama = 1; asamaKare = kare;
                    return;
                case 1:
                    if (kare == asamaKare + 2) { KameraKur(); return; }
                    if (kare == asamaKare + 6)
                    {
                        Cek("kayip_paneli");
                        Durum("kayiptan sonra");
                        GeriKameraya();
                        gm.RestartGame();
                        asama = 2; asamaKare = kare;
                    }
                    return;
                case 2:
                    // 2. deneme (kaldığı dalgadan): 40 sn sonra 4 öldürme + zafer
                    if (kare == asamaKare + 5) L("devam: onceki denemeler " + Al("oncekiDenemeler") + " sn, onceki oldurme " + Al("oncekiOldurme") + ", asama index " + gm.GetType().GetField("currentStageIndex", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(gm));
                    if (kare < asamaKare + 5 + 40 * 30) return;
                    for (int i = 0; i < 4; i++) gm.EnemyCounterUpdate();
                    L("2. deneme sahne suresi " + Time.timeSinceLevelLoad.ToString("F1"));
                    Cagir("WinGame");
                    asama = 3; asamaKare = kare;
                    return;
                case 3:
                    if (kare == asamaKare + 2) { KameraKur(); return; }
                    if (kare == asamaKare + 6)
                    {
                        Cek("zafer_paneli");
                        Durum("zaferden sonra");
                        GeriKameraya();
                        gm.RestartGame();
                        asama = 4; asamaKare = kare;
                    }
                    return;
                case 4:
                    if (kare == asamaKare + 5)
                    {
                        L("zaferden sonra TEKRAR OYNA: onceki denemeler " + Al("oncekiDenemeler") + ", onceki oldurme " + Al("oncekiOldurme"));
                        Bitir(0);
                    }
                    return;
            }
        }
        catch (Exception e) { L("HATA " + e); Bitir(3); }
    }

    // overlay tuval batchmode'da çizilmiyor: kendi kamerasına bağla
    static readonly List<(Canvas c, RenderMode m)> tuvaller = new List<(Canvas, RenderMode)>();

    static void KameraKur()
    {
        if (kam == null)
        {
            var go = new GameObject("PanelKamerasi");
            kam = go.AddComponent<Camera>();
            kam.clearFlags = CameraClearFlags.SolidColor;
            kam.backgroundColor = new Color(0.05f, 0.06f, 0.07f);
            kam.cullingMask = 1 << 5;
            kam.nearClipPlane = 0.05f;
            kam.targetTexture = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        }
        tuvaller.Clear();
        foreach (var cv in Object.FindObjectsOfType<Canvas>().Where(x => x.isRootCanvas))
        {
            tuvaller.Add((cv, cv.renderMode));
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = kam; cv.planeDistance = 5f;
        }
        Canvas.ForceUpdateCanvases();
    }

    static void GeriKameraya()
    {
        foreach (var (c, m) in tuvaller) if (c != null) c.renderMode = m;
        tuvaller.Clear();
    }

    static void Cek(string ad)
    {
        Canvas.ForceUpdateCanvases();
        var rt = kam.targetTexture;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        L("cekildi " + ad);
    }
}
