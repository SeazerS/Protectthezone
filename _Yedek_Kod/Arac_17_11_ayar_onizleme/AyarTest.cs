using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): ayarlar panelinin menude ve oyunda (ESC > AYARLAR) uc ekran oraninda kareleri + yazi kutulari
// panelden tasiyor mu (her TMP yazinin govde dikdortgenine gore konumu). -atOut <klasor>
public static class AyarTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static AnaMenu menu;
    static GameManager gm;
    static readonly (int w, int h)[] Boyutlar = { (1920, 1080), (1600, 900), (1366, 768), (1280, 720), (1024, 768), (1280, 1024), (2560, 1080) };
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/ayar";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; adimBas = kare; return; }
            Adimlar();
            if (kare > 15000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;

    static Camera menuKam;
    static Camera MenuKamerasi()
    {
        if (menuKam != null) return menuKam;
        var go = new GameObject("AyarTestKamera");
        go.transform.position = new Vector3(0f, 0f, -10f);
        menuKam = go.AddComponent<Camera>();
        menuKam.clearFlags = CameraClearFlags.SolidColor;
        menuKam.backgroundColor = Color.black;
        menuKam.cullingMask = -1;
        Bagla(menuKam, 5f);
        return menuKam;
    }

    static void Bagla(Camera cam, float mesafe)
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = mesafe;
        }
    }

    // panelin govdesine gore tasan yazilar: her TMP'nin dunya koseleri govde dikdortgeninin disinda mi
    static void Tasma(GameObject panel, string ad)
    {
        var govde = panel.transform.Find("Govde") as RectTransform;
        RectTransform sinir = govde != null ? govde : (RectTransform)panel.transform;
        var sk = new Vector3[4]; sinir.GetWorldCorners(sk);
        Rect sr = Rect.MinMaxRect(sk[0].x, sk[0].y, sk[2].x, sk[2].y);
        int tasan = 0;
        foreach (var t in panel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(false))
        {
            if (string.IsNullOrWhiteSpace(t.text)) continue;
            t.ForceMeshUpdate();
            var b = t.textBounds;
            Vector3 d0 = t.transform.TransformPoint(b.min), d1 = t.transform.TransformPoint(b.max);
            // yazinin kendi kutusundan tasma (sigmayan yazi) ve govdeden tasma
            var k = new Vector3[4]; t.rectTransform.GetWorldCorners(k);
            bool kutudan = d0.x < k[0].x - 0.5f || d1.x > k[2].x + 0.5f || d0.y < k[0].y - 0.5f || d1.y > k[2].y + 0.5f;
            bool govdeden = d0.x < sr.xMin || d1.x > sr.xMax || d0.y < sr.yMin || d1.y > sr.yMax;
            if (kutudan || govdeden)
            {
                tasan++;
                L($"  TASMA [{ad}] {Yol(t.transform, panel.transform)} '{t.text.Replace("\n", " / ")}' boyut {t.fontSize} kutu {t.rectTransform.rect.size} yazi {b.size.x:F0}x{b.size.y:F0} {(kutudan ? "KUTUDAN " : "")}{(govdeden ? "GOVDEDEN" : "")}");
            }
        }
        L($"[{ad}] tasan yazi: {tasan}");
    }

    static string Yol(Transform t, Transform kok)
    {
        string s = t.name;
        while (t.parent != null && t.parent != kok) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }

    static void Hiyerarsi(GameObject panel)
    {
        foreach (var rt in panel.GetComponentsInChildren<RectTransform>(true))
        {
            var t = rt.GetComponent<TMPro.TextMeshProUGUI>();
            L($"    {Yol(rt, panel.transform),-48} pos {rt.anchoredPosition} boy {rt.sizeDelta} anc {rt.anchorMin}-{rt.anchorMax}{(t != null ? " yazi '" + t.text + "' " + t.fontSize + (t.enableAutoSizing ? " auto" : "") : "")}");
        }
    }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 20) { AcilisGirisi.Atla(); menu = Object.FindObjectOfType<AnaMenu>(); }
                if (G == 40) { MenuKamerasi(); menu.Ayarlar(); }
                if (G == 60)
                {
                    L("MENU AYARLAR PANELI hiyerarsi:");
                    Hiyerarsi(menu.ayarlarPanel);
                }
                if (G >= 70 && G < 70 + Boyutlar.Length * 10 && (G - 70) % 10 == 0)
                {
                    int i = (G - 70) / 10;
                    etiket = $"menu_ayar_{Boyutlar[i].w}x{Boyutlar[i].h}";
                    Cek(MenuKamerasi(), Boyutlar[i].w, Boyutlar[i].h, () => Tasma(menu.ayarlarPanel, etiket));
                }
                if (G == 70 + Boyutlar.Length * 10 + 5) { menu.Geri(); menu.HaritaSec("KarantinaSokagi"); adim++; adimBas = kare; }
                break;
            case 1:
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != "KarantinaSokagi") { if (G > 9000) { L("yuklenmedi?"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                if (G == 30 && GirisSahnesi.Oynuyor && GirisSahnesi.Aktif != null) GirisSahnesi.Aktif.GetType().GetMethod("Sonlandir", O).Invoke(GirisSahnesi.Aktif, null);
                if (GirisSahnesi.Oynuyor) return;
                if (G == 60) { gm.GetType().GetMethod("PauseGame", O).Invoke(gm, null); }
                if (G == 75) { gm.Settings(); }
                if (G == 90)
                {
                    Bagla(gm.benimCam, gm.benimCam.nearClipPlane * 1.5f);
                    L("OYUN AYARLAR PANELI hiyerarsi:");
                    Hiyerarsi(gm.SettingsPanel);
                }
                if (G >= 100 && G < 100 + Boyutlar.Length * 10 && (G - 100) % 10 == 0)
                {
                    int i = (G - 100) / 10;
                    etiket = $"oyun_ayar_{Boyutlar[i].w}x{Boyutlar[i].h}";
                    Cek(gm.benimCam, Boyutlar[i].w, Boyutlar[i].h, () => Tasma(gm.SettingsPanel, etiket));
                }
                if (G == 100 + Boyutlar.Length * 10 + 5)
                {
                    // ESC paneli de (AYARLAR / ANA MENU dugmeleri eklenmis panel)
                    gm.CloseSettings();
                    etiket = "oyun_esc_1600x900"; Cek(gm.benimCam, 1600, 900, () => Tasma(gm.PausePanel, etiket));
                    // Sehir'in kendi ayarlar paneli (ayri sahne kopyasi)
                    gm.ResumePanel();
                    GameManager.YeniOyunHazirla();
                    gm = null;
                    SceneManager.LoadScene("SampleScene");
                    adim++; adimBas = kare;
                }
                break;
            case 2:
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != "SampleScene") { if (G > 12000) { L("Sehir yuklenmedi?"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                if (G == 30 && GirisSahnesi.Oynuyor && GirisSahnesi.Aktif != null) GirisSahnesi.Aktif.GetType().GetMethod("Sonlandir", O).Invoke(GirisSahnesi.Aktif, null);
                if (GirisSahnesi.Oynuyor) return;
                if (G == 60) { gm.GetType().GetMethod("PauseGame", O).Invoke(gm, null); }
                if (G == 75) { gm.Settings(); }
                if (G == 90)
                {
                    Bagla(gm.benimCam, gm.benimCam.nearClipPlane * 1.5f);
                    L("SEHIR AYARLAR PANELI:");
                    Hiyerarsi(gm.SettingsPanel);
                }
                if (G >= 100 && G < 100 + Boyutlar.Length * 10 && (G - 100) % 10 == 0)
                {
                    int i = (G - 100) / 10;
                    etiket = $"sehir_ayar_{Boyutlar[i].w}x{Boyutlar[i].h}";
                    Cek(gm.benimCam, Boyutlar[i].w, Boyutlar[i].h, () => Tasma(gm.SettingsPanel, etiket));
                }
                if (G == 100 + Boyutlar.Length * 10 + 5)
                {
                    gm.CloseSettings();
                    etiket = "sehir_esc_1600x900"; Cek(gm.benimCam, 1600, 900, () => Tasma(gm.PausePanel, etiket));
                    L("BITTI hata=" + hata); Bitir();
                }
                break;
        }
    }

    static void Cek(Camera c, int w, int h, Action olc)
    {
        var rt = new RenderTexture(w, h, 24);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        olc?.Invoke();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(90));
        Object.Destroy(tex); rt.Release();
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
