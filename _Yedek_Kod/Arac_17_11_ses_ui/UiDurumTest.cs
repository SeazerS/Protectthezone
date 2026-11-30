using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 17.11 oyun ici arayuz durumlari kareleri. Karantina, ORTA, giris atlanir.
// normal / kritik savunma (iki nabiz anı) / hasar flasi / boss bari (3 ekran orani + HUD'a binme olcumu) / dalga duyurusu / duraklatma / KAYIP sahnesi (zaman cizelgesi).
// -udOut <klasor> [-udSahne <yol>]
public static class UiDurumTest
{
    static string cikti;
    static int kare, hata, adim, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static int rw = 1920, rh = 1080;
    static string etiket;
    static float kayipBas;
    static int kayipIndeks;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2} u{Time.unscaledTime:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    public static void Run()
    {
        cikti = Arg("-udOut") ?? "E:/ptz_out/uidurum";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-udSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 60) return;
            if (gm == null) { Bagla(); adimBas = kare; return; }
            Adimlar();
            if (kare > 9000) { L("ZAMAN ASIMI adim " + adim); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int A => kare - adimBas;
    static void Ilerle() { adim++; adimBas = kare; }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        Boyut(1920, 1080);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
    }

    static void Boyut(int w, int h)
    {
        if (rt != null && rw == w && rh == h) return;
        if (rt != null) { cam.targetTexture = null; rt.Release(); }
        rt = new RenderTexture(w, h, 24); rw = w; rh = h;
        cam.targetTexture = rt;
        BaglaTuvalleri();
    }

    static void BaglaTuvalleri()
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
    }

    static void Cek()
    {
        BaglaTuvalleri();
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{adim:00}_{etiket}.jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare: " + etiket);
    }

    static RectTransform Bul(string ad)
    {
        foreach (var r in Object.FindObjectsOfType<RectTransform>()) if (r.name == ad && r.gameObject.activeInHierarchy) return r;
        return null;
    }

    static Rect Dunya(RectTransform r)
    {
        var k = new Vector3[4];
        r.GetWorldCorners(k);
        return Rect.MinMaxRect(k[0].x, k[0].y, k[2].x, k[2].y);
    }

    // boss bari sol (jenerator) ve sag (dalga) panele biniyor mu
    static void BossOlc(string ad)
    {
        var bar = Bul("BossBari");
        var sol = Bul("AttackBar"); var sag = Bul("EnemyCountSp");
        if (bar == null) { Kontrol(false, ad + ": boss bari yok"); return; }
        Rect b = Dunya(bar);
        bool solBin = sol != null && b.Overlaps(Dunya(sol)), sagBin = sag != null && b.Overlaps(Dunya(sag));
        Kontrol(!solBin && !sagBin, $"{ad}: boss bari sol panele {(solBin ? "BINIYOR" : "binmiyor")}, sag panele {(sagBin ? "BINIYOR" : "binmiyor")} (bar {b.width:F2} genis)");
        // yazilar bar kutusunun disina tasmasin
        var yazi = bar.GetComponentsInChildren<TMPro.TextMeshProUGUI>(false).Where(t => t.text.Length > 0).ToList();
        int tasan = 0;
        foreach (var t in yazi)
        {
            t.ForceMeshUpdate();
            var bb = t.textBounds;
            Vector3 d0 = t.transform.TransformPoint(bb.min), d1 = t.transform.TransformPoint(bb.max);
            if (d0.x < b.xMin - 0.001f || d1.x > b.xMax + 0.001f) { tasan++; L($"  TASMA '{t.text}'"); }
        }
        // ad ile evre yazisi birbirine binmesin
        var adT = yazi.FirstOrDefault(t => t.name == "BossAdi"); var evT = yazi.FirstOrDefault(t => t.name == "Evre");
        bool adEvre = false;
        if (adT != null && evT != null)
        {
            adT.ForceMeshUpdate(); evT.ForceMeshUpdate();
            var a1 = adT.textBounds; var a2 = evT.textBounds;
            Rect ra = Rect.MinMaxRect(adT.transform.TransformPoint(a1.min).x, adT.transform.TransformPoint(a1.min).y, adT.transform.TransformPoint(a1.max).x, adT.transform.TransformPoint(a1.max).y);
            Rect re = Rect.MinMaxRect(evT.transform.TransformPoint(a2.min).x, evT.transform.TransformPoint(a2.min).y, evT.transform.TransformPoint(a2.max).x, evT.transform.TransformPoint(a2.max).y);
            adEvre = ra.Overlaps(re);
        }
        Kontrol(tasan == 0 && !adEvre, $"{ad}: boss bari yazilari tasan {tasan}, ad / evre binmesi {adEvre}");
    }

    // savunma cubugunu verilen orana indir (iki jeneratore esit hasar)
    static void BarAyarla(float oran)
    {
        SavunmaNoktasi.HasarSifirla();
        float hasar = (1f - oran) / Mathf.Max(1, SavunmaNoktasi.Hepsi.Count);
        foreach (var n in SavunmaNoktasi.Hepsi) n.HasarEkle(hasar);
        Cagir(gm, "BarYenile");
        Cagir(gm, "AlarmGuncelle");
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static readonly float[] KayipAnlari = { 0.1f, 0.45f, 1.0f, 1.8f, 2.55f, 3.2f, 4.2f };

    static void Adimlar()
    {
        var hud = Al<GeriBildirimHUD>(gm, "hud");
        switch (adim)
        {
            case 0: // normal HUD
                if (A == 12) { etiket = "normal"; Cek(); Ilerle(); }
                break;
            case 1: // kritik savunma: nabiz suresince 6 kare (alarm fazi 0..1)
                if (A == 1) BarAyarla(0.18f);
                if (A >= 30 && (A - 30) % 5 == 0 && (A - 30) / 5 < 6) { etiket = "kritik_" + (A - 30) / 5; Cek(); L($"  alarm fazi {gm.AlarmFazi:F2}"); }
                if (A > 62) Ilerle();
                break;
            case 2: // kritik nabiz seviyesi: dusuk bar guclu, yuksek bar yok
                if (A == 1) BarAyarla(0.5f);
                if (A == 20) { }
                if (A == 40) { var kf = Al<UnityEngine.UI.Image>(hud, "kritikFlasi"); Kontrol(kf.color.a <= 0.001f, $"bar %50: kritik nabiz kapali (alfa {kf.color.a:F3})"); BarAyarla(0.04f); }
                // 23.11: nabiz gercek zamanla (unscaledDeltaTime) yukselir; batch'te kareler hizli akinca 30 kare yetmiyordu: 0.9'u ya da 400. kareyi bekle
                if (A >= 70 && (Al<float>(hud, "kritikSeviye") > 0.9f || A >= 400)) { var kf = Al<UnityEngine.UI.Image>(hud, "kritikFlasi"); Kontrol(Al<float>(hud, "kritikSeviye") > 0.9f, $"bar %4: kritik seviye {Al<float>(hud, "kritikSeviye"):F2} (>0.9 olmali), alfa {kf.color.a:F2}"); etiket = "kritik_yuzde4"; Cek(); BarAyarla(0.6f); Ilerle(); }
                break;
            case 3: // hasar flasi (savunmaya vurus), bar normal
                if (A == 6) hud.HasarAl();
                if (A == 8) { etiket = "hasar_flasi"; Cek(); Ilerle(); }
                break;
            case 4: // boss bari 1920x1080
                if (A == 1) { hud.BossBariGoster("CELLAT"); hud.BossCanGuncelle(0.62f); hud.BossEvre(3); }
                if (A == 15) { etiket = "boss_16x9"; Cek(); BossOlc("1920x1080"); Boyut(1280, 1024); Ilerle(); }
                break;
            case 5: // 5:4
                if (A == 12) { etiket = "boss_5x4"; Cek(); BossOlc("1280x1024"); Boyut(2560, 1080); Ilerle(); }
                break;
            case 6: // 21:9
                if (A == 12) { etiket = "boss_21x9"; Cek(); BossOlc("2560x1080"); Boyut(1920, 1080); hud.BossBariGizle(); Ilerle(); }
                break;
            case 7: // dalga duyurusu
                if (A == 12) hud.Duyur("DALGA 3 / 5", "PARAZİT SALGINI", "Yeni tehdit: Parazitler - çok hızlı koşarlar", "", 8f, false);
                if (A == 50) { etiket = "duyuru"; Cek(); Ilerle(); }
                break;
            case 8: // duraklatma + arayuz sesi yolu
                if (A == 1)
                {
                    Cagir(gm, "PauseGame");
                    var klip = SesKutuphanesi.Al() != null ? SesKutuphanesi.Al().uiUzerine : null;
                    SesCalar.Arayuz(klip, 0.3f);
                    var go = GameObject.Find("SesArayuz");
                    var src = go != null ? go.GetComponent<AudioSource>() : null;
                    Kontrol(src != null && src.ignoreListenerPause, $"duraklatmada arayuz sesi: kaynak var, ignoreListenerPause={(src != null && src.ignoreListenerPause)}, AudioListener.pause={AudioListener.pause}");
                }
                if (A == 20) { etiket = "duraklat"; Cek(); Ilerle(); }
                break;
            case 9: // KAYIP sahnesi
                if (A == 1)
                {
                    Cagir(gm, "ResumePanel");
                    BarAyarla(0.03f);
                    Kontrol(Resources.Load<AudioClip>("Kayip/savunma_coktu") != null, "savunma_coktu klibi Resources'tan yuklendi");
                    Cagir(gm, "GameOver");
                    kayipBas = Time.unscaledTime; kayipIndeks = 0;
                    Kontrol(KayipSahnesi.Aktif && ZaferSahnesi.Aktif, $"kayip sahnesi basladi: Aktif {KayipSahnesi.Aktif}, oyuncu kilidi (ZaferSahnesi.Aktif) {ZaferSahnesi.Aktif}, timeScale {Time.timeScale:F2}");
                }
                if (A > 1 && kayipIndeks < KayipAnlari.Length && Time.unscaledTime - kayipBas >= KayipAnlari[kayipIndeks])
                {
                    etiket = "kayip_" + KayipAnlari[kayipIndeks].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_');
                    Cek();
                    L($"  kayip t={Time.unscaledTime - kayipBas:F2} timeScale {Time.timeScale:F2} Aktif {KayipSahnesi.Aktif}");
                    kayipIndeks++;
                }
                if (kayipIndeks >= KayipAnlari.Length) Ilerle();
                break;
            case 10:
                if (A == 5)
                {
                    Kontrol(!KayipSahnesi.Aktif && !ZaferSahnesi.Aktif, $"sahne bitti: kilit kalkti (Aktif {KayipSahnesi.Aktif})");
                    Kontrol(Time.timeScale == 0f, $"panel acik, zaman durdu (timeScale {Time.timeScale:F2})");
                    Kontrol(GameManager.isGamePaused, "isGamePaused true");
                    var bp = Object.FindObjectsOfType<RectTransform>().Any(c => c.name == "BitisPaneli" && c.gameObject.activeInHierarchy);
                    Kontrol(bp, "bitis paneli tuvali var");
                    Bitir();
                }
                break;
        }
    }
}
