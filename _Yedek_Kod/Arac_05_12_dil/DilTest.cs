using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): dil secenegi. Menu ayarlarinda Dil satiri var / tam ekran yok; ok -> Ingilizce onizleme (etiketler doner),
// KAPAT -> geri Turkce; ok + KAYDET -> menu yeniden kurulur, ayarlar acik gelir, her sey Ingilizce; menu sayfalari, oyun girisi, HUD, duraklatma,
// oyun ici ayarlarda canli Turkceye donus. Sonda Dil.Eksikler. -dtOut <klasor>
public static class DilTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static AnaMenu menu;
    static GameManager gm;
    static SettingsManager sm;
    static Camera menuKam;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string ne) { L((ok ? "TAMAM " : "HATA ") + ne); }

    public static void Run()
    {
        cikti = Arg("-dtOut") ?? "E:/ptz_out/dil_test";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        // kopyanin kendi PlayerPrefs'i (urun adi KopyaN): baslangic dili sistem dilinden
        PlayerPrefs.DeleteKey("Dil"); PlayerPrefs.Save();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, true);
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
            if (kare > 20000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int G => kare - adimBas;
    static void Sonraki() { adim++; adimBas = kare; }

    static Camera MenuKamerasi()
    {
        if (menuKam != null) return menuKam;
        var go = new GameObject("DilTestKamera");
        go.transform.position = new Vector3(0f, 0f, -10f);
        menuKam = go.AddComponent<Camera>();
        menuKam.clearFlags = CameraClearFlags.SolidColor;
        menuKam.backgroundColor = Color.black;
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

    static string Yazi(GameObject kok, string yol)
    {
        if (kok == null) return null;
        var t = kok.transform.Find(yol);
        var tm = t != null ? t.GetComponent<TMP_Text>() : null;
        return tm != null ? tm.text : null;
    }

    static string Dugme(GameObject panel, string ad)
    {
        var t = panel != null ? panel.transform.Find(ad) : null;
        var tm = t != null ? t.GetComponentInChildren<TMP_Text>(true) : null;
        return tm != null ? tm.text : null;
    }

    // panelde Turkce harfli gorunur yazi kaldi mi (Ingilizcede olmamali; dil satirindaki TURKCE haric)
    static void TurkceKalan(GameObject kok, string ad)
    {
        if (kok == null) { L("BULGU " + ad + ": panel yok"); return; }
        int n = 0;
        foreach (var t in kok.GetComponentsInChildren<TMP_Text>(false))
        {
            if (string.IsNullOrEmpty(t.text) || t.text == "TÜRKÇE" || t.text.Contains("Dil / Language")) continue;
            if (t.text.IndexOfAny("ÇĞİÖŞÜçğıöşü".ToCharArray()) >= 0) { n++; L($"  BULGU turkce kaldi [{ad}] {t.name}: '{t.text.Replace("\n", " / ")}'"); }
        }
        L($"[{ad}] turkce harfli yazi: {n}");
    }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 20) { AcilisGirisi.Atla(); menu = Object.FindObjectOfType<AnaMenu>(); L("baslangic dili " + Dil.Aktif + " (sistem " + Application.systemLanguage + "), tablo " + Dil.TabloBoyu); }
                if (G == 30 && Dil.Ingilizce) { Dil.Ayarla(Dil.Kod.TR, true); SceneManager.LoadScene("AnaMenu"); L("Turkceden baslamak icin menu yeniden"); adimBas = kare - 5; menu = null; return; }
                if (G == 40) { if (menu == null) menu = Object.FindObjectOfType<AnaMenu>(); MenuKamerasi(); menu.Ayarlar(); }
                if (G == 60)
                {
                    sm = Object.FindObjectOfType<SettingsManager>();
                    var p = menu.ayarlarPanel;
                    Kontrol(p.transform.Find("Dil") != null, "ayarlarda Dil satiri var");
                    Kontrol(p.transform.Find("FullScreen") == null, "tam ekran satiri yok");
                    Kontrol(Yazi(p, "Dil/Deger") == "TÜRKÇE", "dil degeri TÜRKÇE: " + Yazi(p, "Dil/Deger"));
                    Kontrol(Yazi(p, "General_Audio/Text (TMP)") == "Genel Ses", "Turkce etiket: " + Yazi(p, "General_Audio/Text (TMP)"));
                    Cek(MenuKamerasi(), "menu_ayar_tr");
                }
                if (G == 70) sm.DilDegistir();
                if (G == 80)
                {
                    var p = menu.ayarlarPanel;
                    Kontrol(Dil.Ingilizce, "ok -> Ingilizce onizleme");
                    Kontrol(Yazi(p, "General_Audio/Text (TMP)") == "Master Volume", "etiket canli dondu: " + Yazi(p, "General_Audio/Text (TMP)"));
                    Kontrol(Yazi(p, "Bolum_SES") == "AUDIO", "bolum basligi: " + Yazi(p, "Bolum_SES"));
                    Kontrol(Dugme(p, "Save") == "SAVE", "kaydet dugmesi: " + Dugme(p, "Save"));
                    Kontrol(Yazi(p, "Dil/Deger") == "ENGLISH", "dil degeri: " + Yazi(p, "Dil/Deger"));
                    Cek(MenuKamerasi(), "menu_ayar_en_onizleme");
                }
                if (G == 90) sm.RevertToSaved();
                if (G == 100)
                {
                    var p = menu.ayarlarPanel;
                    Kontrol(!Dil.Ingilizce, "KAPAT -> Turkce geri");
                    Kontrol(Yazi(p, "General_Audio/Text (TMP)") == "Genel Ses", "etiket geri: " + Yazi(p, "General_Audio/Text (TMP)"));
                    Kontrol(!PlayerPrefs.HasKey("Dil") || PlayerPrefs.GetInt("Dil") == 0, "kaydedilmedi");
                }
                if (G == 110) { sm.DilDegistir(); sm.SaveSettings(); L("ok + KAYDET"); Sonraki(); }
                break;
            case 1:
                // menu yeni dille yeniden kurulur
                if (G == 3) { menu = null; menuKam = null; }
                if (G < 40) return;
                if (menu == null) { menu = Object.FindObjectOfType<AnaMenu>(); if (menu == null) { if (G > 400) { L("HATA menu yeniden yuklenmedi"); Bitir(); } return; } adimBas = kare - 40; return; }
                if (G == 60)
                {
                    MenuKamerasi();
                    Kontrol(PlayerPrefs.GetInt("Dil", -1) == 1, "Dil kaydedildi (1)");
                    Kontrol(!SettingsManager.DilYenilemesi, "yenileme bayragi tuketildi");
                    Kontrol(menu.ayarlarPanel != null && menu.ayarlarPanel.activeInHierarchy, "ayarlar paneli acik geldi");
                    Kontrol(Yazi(menu.ayarlarPanel, "General_Audio/Text (TMP)") == "Master Volume", "kayitli Ingilizce etiket");
                    TurkceKalan(menu.ayarlarPanel, "menu ayarlar EN");
                    Cek(MenuKamerasi(), "menu_ayar_en");
                }
                if (G == 70) { menu.Geri(); }
                if (G == 80) { TurkceKalan(menu.anaPanel, "ana panel EN"); Cek(MenuKamerasi(), "menu_ana_en"); }
                if (G == 90) { menu.NasilOynanir(); }
                if (G == 100) { TurkceKalan(menu.nasilPanel, "nasil oynanir EN"); Cek(MenuKamerasi(), "menu_nasil_en"); }
                if (G == 105) { SonrakiSayfa(menu.nasilPanel); }
                if (G == 115) { TurkceKalan(menu.nasilPanel, "nasil oynanir 2 EN"); Cek(MenuKamerasi(), "menu_nasil2_en"); }
                if (G == 120) { menu.Geri(); menu.Oyna(); }
                if (G == 130) { TurkceKalan(menu.haritaPanel, "harita EN"); Cek(MenuKamerasi(), "menu_harita_en"); }
                if (G == 140) { menu.Geri(); menu.Sicil(); }
                if (G == 150)
                {
                    var sicil = typeof(AnaMenu).GetField("sicilPanel", O)?.GetValue(menu) as GameObject;
                    TurkceKalan(sicil, "sicil EN"); Cek(MenuKamerasi(), "menu_sicil_en");
                }
                if (G == 160) { menu.Geri(); menu.HaritaSec("KarantinaSokagi"); Sonraki(); }
                break;
            case 2:
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != "KarantinaSokagi") { if (G > 9000) { L("HATA oyun yuklenmedi"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                if (G == 20 && GirisSahnesi.Oynuyor) { Bagla(gm.benimCam, gm.benimCam.nearClipPlane * 1.5f); Cek(gm.benimCam, "oyun_giris_en"); }
                if (G == 45 && GirisSahnesi.Oynuyor) { Cek(gm.benimCam, "oyun_giris2_en"); }
                if (G == 70 && GirisSahnesi.Oynuyor && GirisSahnesi.Aktif != null) GirisSahnesi.Aktif.GetType().GetMethod("Sonlandir", O)?.Invoke(GirisSahnesi.Aktif, null);
                if (GirisSahnesi.Oynuyor) return;
                if (G == 200) { Bagla(gm.benimCam, gm.benimCam.nearClipPlane * 1.5f); Cek(gm.benimCam, "oyun_hud_en"); }
                if (G == 400) { Cek(gm.benimCam, "oyun_hud2_en"); }
                if (G == 420) { gm.GetType().GetMethod("PauseGame", O).Invoke(gm, null); }
                if (G == 435) { TurkceKalan(gm.PausePanel, "duraklatma EN"); Cek(gm.benimCam, "oyun_duraklat_en"); }
                if (G == 440) { gm.Settings(); }
                if (G == 455)
                {
                    sm = gm.SettingsPanel.GetComponentInParent<SettingsManager>(true) ?? Object.FindObjectOfType<SettingsManager>();
                    Kontrol(gm.SettingsPanel.transform.Find("Dil") != null, "oyun ici ayarlarda Dil satiri");
                    Kontrol(gm.SettingsPanel.transform.Find("FullScreen") == null, "oyun ici tam ekran yok");
                    TurkceKalan(gm.SettingsPanel, "oyun ayarlar EN");
                    Cek(gm.benimCam, "oyun_ayar_en");
                }
                if (G == 460) sm.DilDegistir();
                if (G == 470)
                {
                    Kontrol(!Dil.Ingilizce, "oyun icinde canli Turkce");
                    Kontrol(Yazi(gm.SettingsPanel, "General_Audio/Text (TMP)") == "Genel Ses", "oyun ici etiket dondu: " + Yazi(gm.SettingsPanel, "General_Audio/Text (TMP)"));
                    Cek(gm.benimCam, "oyun_ayar_tr_canli");
                }
                if (G == 480) { sm.RevertToSaved(); }
                if (G == 490)
                {
                    Kontrol(Dil.Ingilizce, "KAPAT -> Ingilizce geri");
                    gm.CloseSettings();
                    L("EKSIK CEVIRI (Dil.Eksikler): " + Dil.Eksikler.Count());
                    foreach (var s in Dil.Eksikler.OrderBy(s => s)) L("  EKSIK '" + s.Replace("\n", "\\n") + "'");
                    PlayerPrefs.DeleteKey("Dil"); PlayerPrefs.Save();
                    L("BITTI hata=" + hata); Bitir();
                }
                break;
        }
    }

    // nasil oynanir'in ikinci sayfasi (yanki protokolu): sayfa dugmesi varsa tikla
    static void SonrakiSayfa(GameObject panel)
    {
        if (panel == null) return;
        foreach (var b in panel.GetComponentsInChildren<UnityEngine.UI.Button>(false))
        {
            string n = b.name.ToLowerInvariant();
            if (n.Contains("sonraki") || n.Contains("sayfa") || n.Contains("ileri")) { b.onClick.Invoke(); L("sayfa dugmesi: " + b.name); return; }
        }
        L("sayfa dugmesi bulunamadi");
    }

    static void Cek(Camera c, string etiket, int w = 1600, int h = 900)
    {
        var rt = new RenderTexture(w, h, 24);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(88));
        Object.Destroy(tex); rt.Release();
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
