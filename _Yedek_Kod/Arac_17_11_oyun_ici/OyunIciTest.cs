using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 17.11 oyun ici tarama. Karantina + Sehir'de HUD / savunma isaretleri / silah seridi / duraklatma /
// mola / oyun sonu / zafer kartlari kareleri + HUD parcalarinin birbirine binip binmedigi (olculu). -oiOut <klasor>
public static class OyunIciTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static string etiket = "x";
    static int asama, asamaBas, altAsama;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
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
        cikti = Arg("-oiOut") ?? "E:/ptz_out/oyunici";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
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
            if (kare == 1) { Time.captureFramerate = 30; asamaBas = kare; return; }
            Adimlar();
            if (kare > 20000) { L("ZAMAN ASIMI asama " + asama); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int A => kare - asamaBas;
    static void Ilerle() { asama++; asamaBas = kare; altAsama = 0; }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    // ---------------------------------------------------------------- yardimcilar
    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
        if (hedefRt != null) cam.targetTexture = hedefRt;
    }

    // kamera KALICI olarak bu boyuttaki dokuya cizer: tuval dikdortgeni ve isaretler (LateUpdate) gercek ekran gibi o boyuta gore hesaplanir
    static RenderTexture hedefRt;
    static int rw, rh;
    static void Boyut(int w, int h)
    {
        if (hedefRt != null && rw == w && rh == h) return;
        if (hedefRt != null) { cam.targetTexture = null; hedefRt.Release(); }
        hedefRt = new RenderTexture(w, h, 24);
        rw = w; rh = h;
        cam.targetTexture = hedefRt;
    }

    static void Cek()
    {
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = hedefRt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        var kokTuval = Object.FindObjectsOfType<Canvas>().FirstOrDefault(c => c.isRootCanvas);
        var kr = kokTuval != null ? ((RectTransform)kokTuval.transform).rect : default;
        L($"kare: {etiket} ({rw}x{rh}, tuval {kr.width:F0}x{kr.height:F0})");
    }

    static void Bak(float yaw)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
    }

    static Rect Dunya(RectTransform r)
    {
        var k = new Vector3[4];
        r.GetWorldCorners(k);
        return Rect.MinMaxRect(k[0].x, k[0].y, k[2].x, k[2].y);
    }

    static Rect YaziKutusu(TMPro.TMP_Text t)
    {
        t.ForceMeshUpdate();
        var b = t.textBounds;
        Vector3 a = t.transform.TransformPoint(b.min), c = t.transform.TransformPoint(b.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
    }

    static RectTransform Bul(string ad)
    {
        foreach (var r in Object.FindObjectsOfType<RectTransform>()) if (r.name == ad && r.gameObject.activeInHierarchy) return r;
        return null;
    }

    // HUD parcalari (canvas ust duzey cocuklari + Hud altindakiler) ve isaretlerin kutulari; binenleri yazar
    static void CakismaOlc(string ad)
    {
        var kutular = new List<(string ad, Rect r)>();
        foreach (var n in new[] { "AttackBar", "EnemyCountSp", "Panel", "Health_Panel", "Bomb_Panel", "Fener_Panel" })
        {
            var rt = Bul(n);
            if (rt != null) kutular.Add((n, Dunya(rt)));
        }
        var ikmal = Bul("Ikmal");
        if (ikmal != null && ikmal.TryGetComponent(out TMPro.TextMeshProUGUI iy) && iy.enabled && iy.text.Length > 0) kutular.Add(("IkmalYazisi", YaziKutusu(iy)));
        var serit = SilahSeridi.Aktif != null ? Al<RectTransform>(SilahSeridi.Aktif, "kok") : null;
        if (serit != null && Al<float>(SilahSeridi.Aktif, "alfa") > 0.3f) kutular.Add(("SilahSeridi", Dunya(serit)));
        var isaretler = new List<(string ad, Rect r)>();
        foreach (var rt in Object.FindObjectsOfType<RectTransform>())
        {
            if (!rt.name.StartsWith("Isaret_") || !rt.gameObject.activeInHierarchy) continue;
            var govde = rt.Find("Govde") as RectTransform;
            if (govde == null) continue;
            var rozet = govde.Find("Rozet") as RectTransform;
            var yazi = govde.Find("Yazi") != null ? govde.Find("Yazi").GetComponent<TMPro.TextMeshProUGUI>() : null;
            if (rozet != null) isaretler.Add((rt.name + "/rozet", Dunya(rozet)));
            if (yazi != null && yazi.text.Length > 0) isaretler.Add((rt.name + "/yazi", YaziKutusu(yazi)));
            var konum = ((RectTransform)rt).anchoredPosition;
            L($"  {rt.name} konum {konum.x:F0},{konum.y:F0}");
        }
        int binen = 0;
        foreach (var i in isaretler)
            foreach (var k in kutular)
                if (i.r.Overlaps(k.r)) { binen++; L($"  BINIYOR: {i.ad} x {k.ad}"); }
        foreach (var s in kutular.Where(k => k.ad == "SilahSeridi"))
            foreach (var k in kutular.Where(k => k.ad != "SilahSeridi" && k.ad != "AttackBar" && k.ad != "EnemyCountSp"))
                if (s.r.Overlaps(k.r)) { binen++; L($"  BINIYOR: SilahSeridi x {k.ad}"); }
        Kontrol(binen == 0, $"{ad}: HUD / isaret binmesi {binen}");
    }

    static bool SeritOturdu()
    {
        if (SilahSeridi.Aktif == null || SilahDegistirme.Suruyor) return false;
        foreach (var y in Al<System.Collections.IList>(SilahSeridi.Aktif, "yuvalar")) { float v = Al<float>(y, "vurgu"); if (v > 0.01f && v < 0.99f) return false; }
        return Al<float>(SilahSeridi.Aktif, "alfa") >= 0.99f;
    }

    static GameManager oncekiGm;

    static void SahneYukle(string ad)
    {
        oncekiGm = GameManager.Instance;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        SceneManager.LoadScene(ad);
    }

    static bool YeniGm() => GameManager.Instance != null && GameManager.Instance != oncekiGm;

    // ---------------------------------------------------------------- akis
    static readonly (float yaw, int w, int h, string ad)[] Bakislar =
    {
        (0f, 1920, 1080, "on"), (90f, 1920, 1080, "sag"), (180f, 1920, 1080, "arka"), (270f, 1920, 1080, "sol"),
        (0f, 1280, 1024, "on_5x4"), (180f, 1280, 1024, "arka_5x4"),
    };

    // bir bakis: boyutu ayarla, yone don, 10 kare bekle (isaretler LateUpdate'te bu boyuta gore yerlessin), cek + olc
    static bool Bakis(int i, string onek)
    {
        var b = Bakislar[i];
        if (A < 10) { Boyut(b.w, b.h); Bak(b.yaw); return false; }
        etiket = onek + "_" + b.ad; Cek();
        CakismaOlc(onek + " " + b.ad);
        return true;
    }

    static int bpKare = -1;

    static void Adimlar()
    {
        if (GameManager.Instance == null) return;
        switch (asama)
        {
            // ---- Karantina: baslangic
            case 0:
                if (A < 40) return;
                Bagla();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                Cagir(gm, "LoadStage", 0, 0f, false);
                gm.StopAllCoroutines();
                L($"Karantina: ekran {Screen.width}x{Screen.height}, silah sayisi {gm.Weapons.Length}, savunma noktasi {SavunmaNoktasi.Hepsi.Count}");
                Ilerle();
                break;

            // ---- Karantina: alti bakis (4 yon 16:9, on + arka 5:4), isaret konumlari + binme olcumu
            case 1:
                if (altAsama >= Bakislar.Length) { Ilerle(); break; }
                if (Bakis(altAsama, "k")) { altAsama++; asamaBas = kare; }
                break;

            // ---- silah seridi: once 5:4, sonra 16:9
            case 2:
                if (altAsama == 0)
                {
                    if (A == 1) { Boyut(1280, 1024); Bak(0f); Cagir(gm, "WeaponsChanged", 1); }
                    SilahSeridi.Goster();
                    if (A < 12 || !(SeritOturdu() || A > 900)) return;
                    etiket = "k_serit_5x4"; Cek();
                    CakismaOlc("serit 1280x1024");
                    L($"  serit olcek {Al<RectTransform>(SilahSeridi.Aktif, "kok").localScale.x:F2}");
                    altAsama = 1; asamaBas = kare; return;
                }
                if (A == 1) Boyut(1920, 1080);
                SilahSeridi.Goster();
                if (A < 12) return;
                etiket = "k_serit_16x9"; Cek();
                CakismaOlc("serit 1920x1080");
                Ilerle();
                break;

            // ---- duraklatma + ayarlar
            case 3:
                if (A == 1) { Boyut(1920, 1080); Cagir(gm, "PauseGame"); }
                if (A == 15) { etiket = "k_duraklatma"; Cek(); gm.Settings(); }
                if (A == 30) { etiket = "k_ayarlar"; Cek(); gm.CloseSettings(); gm.ResumePanel(); }
                if (A == 40) Ilerle();
                break;

            // ---- dalga molasi
            case 4:
                if (A == 1) DalgaMolasi.Baslat(25f, 2, "SOKAK TEMIZLIGI", false);
                if (A == 25) { etiket = "k_mola"; Cek(); DalgaMolasi.Bitti(); }
                if (A == 30) Ilerle();
                break;

            // ---- oyun sonu (kayip): kart oturunca
            case 5:
                if (A == 1) { Cagir(gm, "GameOver"); }
                if (A == 100)
                {
                    etiket = "k_oyun_sonu"; Cek();
                    var bp = Object.FindObjectOfType<BitisPaneli>();
                    Kontrol(bp != null, "oyun sonu karti acik");
                    oncekiGm = gm;
                    gm.RestartGame();
                    Ilerle();
                }
                break;

            // ---- tekrar oyna sonrasi + zafer
            case 6:
                if (!YeniGm()) { if (A > 900) { L("TEKRAR OYNA yuklenmedi"); Bitir(); } return; }
                if (altAsama == 0) { Bagla(); asamaBas = kare; altAsama = 1; bpKare = -1; return; }
                if (A == 40)
                {
                    foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                    Cagir(gm, "LoadStage", 0, 0f, false);
                    gm.StopAllCoroutines();
                    Kontrol(!GameManager.isGamePaused, "TEKRAR OYNA sonrasi oyun duraklatilmamis");
                    gm.GetType().GetField("currentStageIndex", O).SetValue(gm, gm.Stages.Length - 1);
                    Cagir(gm, "WinGame");
                }
                if (A > 40)
                {
                    var bp = Object.FindObjectOfType<BitisPaneli>();
                    if (bp != null && bpKare < 0) bpKare = kare;
                    if (bp != null && kare - bpKare >= 110)
                    {
                        etiket = "k_zafer"; Cek();
                        L("zafer karti: " + string.Join(" | ", bp.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Where(t => t.text.Length > 0).Select(t => t.text.Replace("\n", " ")).Take(14)));
                        Ilerle();
                    }
                    else if (A > 1500) { L("zafer karti gelmedi"); hata++; Bitir(); }
                }
                break;

            // ---- Sehir
            case 7:
                if (altAsama == 0) { SahneYukle("SampleScene"); altAsama = 1; asamaBas = kare; return; }
                if (!YeniGm() || A < 30) { if (A > 1500) { L("Sehir yuklenmedi"); Bitir(); } return; }
                Bagla();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                Cagir(gm, "LoadStage", 0, 0f, false);
                gm.StopAllCoroutines();
                L($"Sehir: savunma noktasi {SavunmaNoktasi.Hepsi.Count}");
                Ilerle();
                break;

            case 8:
                if (altAsama >= 4) { Ilerle(); break; }
                if (Bakis(altAsama, "s")) { altAsama++; asamaBas = kare; }
                break;

            case 9:
                if (A == 1) { Boyut(1920, 1080); Bak(0f); Cagir(gm, "WeaponsChanged", 3); }
                SilahSeridi.Goster();
                if (A < 12 || !(SeritOturdu() || A > 900)) return;
                etiket = "s_serit"; Cek();
                CakismaOlc("Sehir serit");
                Bitir();
                break;
        }
    }
}