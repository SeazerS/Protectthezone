using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 17.11 ana menu gorunum turu. Dugmeler (MenuDugmesi: normal / uzerinde / basili), SON OYUN cipi,
// Geri dugmeleri, arka plan katmanlari (sokak lambasi, gozler, duman, gren, simsek zorlanir). -mgOut <klasor>. Kopya PlayerPrefs'i ayri.
public static class MenuGorunumTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags S = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static AnaMenu menu;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);

    public static void Run()
    {
        cikti = Arg("-mgOut") ?? "E:/ptz_out/gorunum";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Kolay", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Kolay", 802);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Orta", 2); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Orta", 741);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Zor", 1203);
        PlayerPrefs.SetInt("Toplam_Oldurme", 1887); PlayerPrefs.SetInt("Toplam_Zafer", 4);
        PlayerPrefs.SetInt("Zorluk", 1); PlayerPrefs.SetInt("ZorlukKurallar", 0);
        PlayerPrefs.SetString("SonHarita", "KarantinaSokagi"); PlayerPrefs.SetInt("SonZorluk", 2); PlayerPrefs.SetInt("SonKurallar", 0);
        PlayerPrefs.SetInt("SehirKartiGoruldu", 1); PlayerPrefs.SetInt("Bolum2Duyuruldu", 1); PlayerPrefs.SetInt("RekorSurumu", 2);
        PlayerPrefs.Save();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", S).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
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
            if (kare > 6000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;

    static Camera menuKam;
    static Camera MenuKamerasi()
    {
        if (menuKam != null) return menuKam;
        var go = new GameObject("MenuTestKamera");
        go.transform.position = new Vector3(0f, 0f, -10f);
        menuKam = go.AddComponent<Camera>();
        menuKam.clearFlags = CameraClearFlags.SolidColor;
        menuKam.backgroundColor = Color.black;
        menuKam.cullingMask = -1;
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = menuKam;
            cv.planeDistance = 5f;
        }
        return menuKam;
    }

    static GameObject Dugme(string ad) => menu.anaPanel.transform.Find(ad)?.gameObject;
    static void Olay<T>(GameObject go, ExecuteEvents.EventFunction<T> f) where T : IEventSystemHandler
    {
        if (go == null) { L("dugme yok: olay atlandi"); return; }
        var ped = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(go, ped, f);
    }

    static string Agac(Transform t, string girinti = "")
    {
        var s = new StringBuilder();
        foreach (Transform c in t)
        {
            var im = c.GetComponent<UnityEngine.UI.Image>();
            s.Append(girinti + c.name + (c.gameObject.activeSelf ? "" : " (kapali)") + (im != null ? $" img a={im.color.a:F2} {(im.sprite != null ? im.sprite.texture.name : "-")}" : "") + "\n");
            s.Append(Agac(c, girinti + "  "));
        }
        return s.ToString();
    }

    static void Adimlar()
    {
        if (G == 20) { AcilisGirisi.Atla(); menu = Object.FindObjectOfType<AnaMenu>(); }
        if (G == 50)
        {
            MenuKamerasi();
            var ana = menu.anaPanel.transform;
            L($"MenuDugmesi sayisi: {Object.FindObjectsOfType<MenuDugmesi>(true).Length} (5 ana + 1 cip + 3 geri = 9)");
            L("Oyna agaci:\n" + Agac(ana.Find("Oyna")));
            L("HizliBasla agaci:\n" + Agac(ana.Find("HizliBasla")));
            var ap = Object.FindObjectOfType<MenuArkaPlan>();
            L($"arka plan katmanlari: {(ap != null ? ap.transform.childCount : -1)} cocuk; gren {ap?.transform.Find("Gren") != null}, koni {ap?.transform.Find("SokakKoni") != null}, goz {ap?.transform.Find("Goz0") != null}");
            etiket = "ana_menu"; Cek(MenuKamerasi());
        }
        if (G == 60) Olay<IPointerEnterHandler>(Dugme("Ayarlar"), ExecuteEvents.pointerEnterHandler);
        if (G == 72) { etiket = "ana_menu_ayarlar_uzerinde"; Cek(MenuKamerasi()); }
        if (G == 74) Olay<IPointerDownHandler>(Dugme("Ayarlar"), ExecuteEvents.pointerDownHandler);
        if (G == 77) { etiket = "ana_menu_ayarlar_basili"; Cek(MenuKamerasi()); }
        if (G == 80) { Olay<IPointerUpHandler>(Dugme("Ayarlar"), ExecuteEvents.pointerUpHandler); Olay<IPointerExitHandler>(Dugme("Ayarlar"), ExecuteEvents.pointerExitHandler); }
        if (G == 95) Olay<IPointerEnterHandler>(Dugme("Oyna"), ExecuteEvents.pointerEnterHandler);
        if (G == 107) { etiket = "ana_menu_oyna_uzerinde"; Cek(MenuKamerasi()); }
        if (G == 110) Olay<IPointerExitHandler>(Dugme("Oyna"), ExecuteEvents.pointerExitHandler);
        if (G == 120) Olay<IPointerEnterHandler>(Dugme("HizliBasla"), ExecuteEvents.pointerEnterHandler);
        if (G == 132) { etiket = "ana_menu_cip_uzerinde"; Cek(MenuKamerasi()); }
        if (G == 134) Olay<IPointerExitHandler>(Dugme("HizliBasla"), ExecuteEvents.pointerExitHandler);
        // simsek zorla: 0.1 sn sonra en parlak
        if (G == 150)
        {
            var ap = Object.FindObjectOfType<MenuArkaPlan>();
            ap.GetType().GetField("sonrakiSimsek", O).SetValue(ap, 0f);
        }
        if (G == 153) { etiket = "ana_menu_simsek"; Cek(MenuKamerasi()); }
        if (G == 400) { etiket = "ana_menu_sonra"; Cek(MenuKamerasi()); }
        if (G == 410) menu.Oyna();
        if (G == 425) { etiket = "bolum_sec"; Cek(MenuKamerasi()); }
        if (G == 430) Olay<IPointerEnterHandler>(menu.haritaPanel.transform.Find("Geri")?.gameObject, ExecuteEvents.pointerEnterHandler);
        if (G == 442) { etiket = "bolum_sec_geri_uzerinde"; Cek(MenuKamerasi()); }
        if (G == 445) menu.Geri();
        if (G == 455) { etiket = "ana_menu_donus"; Cek(MenuKamerasi()); }
        if (G == 460) menu.Sicil();
        if (G == 475) { etiket = "sicil"; Cek(MenuKamerasi()); }
        if (G == 480) menu.Geri();
        if (G == 490) { L("BITTI hata=" + hata); Bitir(); }
    }

    static void Cek(Camera c)
    {
        if (c == null) { L("kamera yok, kare atlandi: " + etiket); return; }
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(94));
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
