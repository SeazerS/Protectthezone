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

// GECICI (sadece kopyada, ses kapali): bolum kilidi (menu karti kilitli / acik + YENI, kilitli secim engellenir), menuden Sehir'e gecis,
// Sehir'in 6 dalgasi, KARARTMA dalgasinda sebekenin cokup geri gelmesi. -btOut <klasor>. PlayerPrefs'e yazar (Zafer, SehirKartiGoruldu).
public static class BolumTest
{
    static string cikti;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static AnaMenu menu;
    static GameManager gm;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";
    static int lambaToplam, kBas;
    static bool karartmaBasladi;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);

    public static void Run()
    {
        cikti = Arg("-btOut") ?? "X:/elektrik/bolum";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        foreach (var z in new[] { "Kolay", "Orta", "Zor" }) PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + z, 0);
        PlayerPrefs.SetInt("SehirKartiGoruldu", 0);
        PlayerPrefs.SetInt("Bolum2Duyuruldu", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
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

    static void KatmanlariKameraya()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
    }

    static Transform SehirKarti() => menu != null && menu.haritaPanel != null ? menu.haritaPanel.transform.Find("Kart_Sehir") : null;

    // menü kamerası batch'te siyah veriyor: kendi kameramız, bütün kök tuvaller ona bağlanır
    static Camera menuKam;
    static Camera MenuKamerasi()
    {
        if (menuKam != null) return menuKam;
        var go = new GameObject("BolumTestKamera");
        go.transform.position = new Vector3(0f, 0f, -10f);
        menuKam = go.AddComponent<Camera>();
        menuKam.clearFlags = CameraClearFlags.SolidColor;
        menuKam.backgroundColor = Color.black;
        menuKam.cullingMask = -1;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = menuKam;
            cv.planeDistance = 5f;
        }
        return menuKam;
    }
    static bool SadeceMenu => Array.IndexOf(Environment.GetCommandLineArgs(), "-btSadeceMenu") >= 0;

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                // menü: kilitli kart, kilitli seçim, açılınca YENİ rozeti, Şehir'e giriş
                if (G == 20) { AcilisGirisi.Atla(); menu = Object.FindObjectOfType<AnaMenu>(); }
                if (G == 50) { menu.Oyna(); MenuKamerasi(); }
                if (G == 70)
                {
                    var kart = SehirKarti();
                    bool kilit = kart != null && kart.Find("Resim/Kilit") != null;
                    bool cip1 = menu.haritaPanel.transform.Find("Kart_Karantina/Resim/Bolum") != null, cip2 = kart != null && kart.Find("Resim/Bolum") != null;
                    var ac = kart != null ? kart.Find("Aciklama")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
                    L($"menu kilitli: kilit {kilit} (true), bolum cipleri {cip1}/{cip2}, aciklama '{ac?.text}'");
                    etiket = "menu_kilitli"; Cek(MenuKamerasi());
                    menu.HaritaSec("SampleScene");
                }
                if (G == 90)
                {
                    L($"kilitli secim: sahne hala {SceneManager.GetActiveScene().name} (AnaMenu olmali), yukleme paneli {(menu.yuklemePanel != null && menu.yuklemePanel.activeSelf)} (false)");
                    etiket = "menu_kilit_sarsinti"; Cek(MenuKamerasi());
                    PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Orta", 1);
                    menu.GetType().GetMethod("HaritaKartlari", O).Invoke(menu, null);
                }
                if (G == 100)
                {
                    var kart = SehirKarti();
                    bool kilit = kart != null && kart.Find("Resim/Kilit") != null, yeni = kart != null && kart.Find("Yeni") != null;
                    var ac = kart != null ? kart.Find("Aciklama")?.GetComponent<TMPro.TextMeshProUGUI>() : null;
                    L($"menu acik: kilit {kilit} (false), YENI rozeti {yeni} (true), aciklama '{ac?.text}'");
                    etiket = "menu_acik"; Cek(MenuKamerasi());
                    if (SadeceMenu) { L("BITTI (sadece menu) hata=" + hata); Bitir(); return; }
                    menu.HaritaSec("SampleScene");
                    L($"Sehir secildi, SehirKartiGoruldu {PlayerPrefs.GetInt("SehirKartiGoruldu", 0)} (1)");
                    Sonraki();
                }
                break;
            case 1:
                // büyük sahne batch'te yavaş yüklenir: uzun bekle
                if (GameManager.Instance == null || SceneManager.GetActiveScene().name != "SampleScene") { if (G % 600 == 0) L($"bekleniyor: sahne {SceneManager.GetActiveScene().name}, gm {(GameManager.Instance != null)}"); if (G > 12000) { L("Sehir yuklenmedi?"); Bitir(); } return; }
                if (gm == null) { gm = GameManager.Instance; adimBas = kare; return; }
                if (G == 45)
                {
                    KatmanlariKameraya();
                    L($"Sehir yuklendi, dalga sayisi {gm.Stages.Length} (6), sayac '{gm.StageCounter?.text}'");
                    for (int i = 0; i < gm.Stages.Length; i++)
                    {
                        var s = gm.Stages[i];
                        L($"  {i + 1}. {s.asamaAdi}: zombi {s.ToplamZombi} aralik {s.spawnInterval} grup {s.enemiesPerSpawn} sinir {s.azamiCanli} can x{s.canCarpani} kutu {s.ammoBoxInterval}/{s.healBoxInterval}/{s.granateBoxInterval} karartma {s.karartma} boss {(s.bossPrefab != null)} oran {s.bossSpawnOrani} | {s.duyuru}");
                    }
                    var seb = ElektrikSebekesi.Aktif;
                    lambaToplam = seb != null ? seb.Toplam : -1;
                    L($"sebeke: {seb?.AcikSayisi}/{lambaToplam} acik; giris sinematigi oynuyor {GirisSahnesi.Oynuyor}");
                }
                // yeni oyunda giriş sinematiği oynar (şebeke o sırada kesinti yapmaz): bitmesini bekle
                if (G > 45 && !karartmaBasladi)
                {
                    if (GirisSahnesi.Oynuyor) { if (G % 300 == 0) L("giris oynuyor, bekleniyor"); return; }
                    karartmaBasladi = true; kBas = kare;
                    var seb = ElektrikSebekesi.Aktif;
                    // 3. dalga (KARARTMA) yüklenir, dalga başı gibi şebeke çökertilir
                    gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { 2, 0f, false });
                    gm.GetType().GetField("enemyNumber", O).SetValue(gm, 0);
                    seb.Karartma(gm.Stages[2].karartma);
                    L($"giris bitti; karartma verildi: {seb.KarartmaVar}, acik {seb.AcikSayisi}/{seb.Toplam}");
                }
                if (karartmaBasladi && kare == kBas + 240)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    var hud = F(seb, "hudYazi") as TMPro.TextMeshProUGUI;
                    L($"8 sn sonra: {seb.AcikSayisi}/{seb.Toplam} acik (0 olmali), hud '{hud?.text}'");
                    etiket = "sehir_karartma"; Cek(gm.benimCam);
                    // dalga temizlendi gibi: şebeke geri, sonraki dalga (KAYIP DEVRİYE, karartma yok) yüklenir
                    seb.Karartma(false);
                    gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { 3, 0f, false });
                    gm.GetType().GetField("currentStageIndex", O).SetValue(gm, 3);
                    gm.GetType().GetField("enemyNumber", O).SetValue(gm, 0);
                }
                if (karartmaBasladi && kare == kBas + 240 + 420)
                {
                    var seb = ElektrikSebekesi.Aktif;
                    L($"karartma bitti, 14 sn sonra: {seb.AcikSayisi}/{seb.Toplam} acik ({seb.Toplam} olmali)");
                    etiket = "sehir_geri"; Cek(gm.benimCam);
                    L("BITTI hata=" + hata);
                    Bitir();
                }
                break;
        }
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
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(92));
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
