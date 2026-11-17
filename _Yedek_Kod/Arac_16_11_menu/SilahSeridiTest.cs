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

// GECICI (sadece kopyada, ses kapali): 17.11 silah seridi. Karantina'da silah degistirip alt ortadaki yuva seridinin karelerini ceker:
// kapali / degisirken / pompali / balta / kirik balta / sonmus / duraklatmada gizli. -ssOut <klasor>.
public static class SilahSeridiTest
{
    static string cikti;
    static int kare, adimBas, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";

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
        cikti = Arg("-ssOut") ?? "E:/ptz_out/serit";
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

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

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
    }

    static void Cek()
    {
        var hedef = cam.targetTexture;
        cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        cam.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(92));
        L("kare: " + etiket + " | " + Durum());
    }

    static SilahSeridi Serit => SilahSeridi.Aktif;
    static string Durum()
    {
        if (Serit == null) return "serit YOK";
        float alfa = Al<float>(Serit, "alfa");
        int hedef = Al<int>(Serit, "sonHedef");
        var kok = Al<RectTransform>(Serit, "kok");
        return $"alfa {alfa:F2} hedef {hedef} y {kok.anchoredPosition.y:F1} SilahDegistirme.Suruyor {SilahDegistirme.Suruyor}";
    }

    // serit gercek (olceksiz) zamanla soner, batch kareleri gercek zamandan hizli: asamalar kosul bekler, kare saymaz
    static int asama, asamaBas;
    static int A => kare - asamaBas;
    static void Ilerle() { asama++; asamaBas = kare; }
    static float Alfa => Al<float>(Serit, "alfa");
    static bool VurguOturdu()
    {
        foreach (var y in Al<System.Collections.IList>(Serit, "yuvalar")) { float v = Al<float>(y, "vurgu"); if (v > 0.01f && v < 0.99f) return false; }
        return true;
    }
    static bool Oturdu => !SilahDegistirme.Suruyor && A > 5 && VurguOturdu() && Alfa >= 0.99f;

    static void Adimlar()
    {
        if (GameManager.Instance == null) return;
        switch (asama)
        {
            case 0:
                if (G < 40) return;
                Bagla();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                Cagir(gm, "LoadStage", 0, 0f, false);
                gm.StopAllCoroutines();
                Kontrol(Serit != null, "SilahSeridi kuruldu");
                var yuvalar = Al<System.Collections.IList>(Serit, "yuvalar");
                Kontrol(yuvalar.Count == gm.Weapons.Length, $"yuva sayisi {yuvalar.Count} = silah sayisi {gm.Weapons.Length}");
                L("silahlar: " + string.Join(", ", gm.Weapons.Select((w, i) => (i + 1) + " " + (w != null ? w.name : "-"))));
                Ilerle();
                break;
            case 1:
                if (A < 5) return;
                Kontrol(Alfa <= 0.01f, "baslangicta serit gorunmez: " + Durum());
                etiket = "00_kapali"; Cek();
                Cagir(gm, "WeaponsChanged", 1);
                Ilerle();
                break;
            case 2:
                if (A < 3) return;
                Kontrol(Al<int>(Serit, "sonHedef") == 1 && Alfa > 0.01f, "tusa basinca hedef yuva 2 (pompali), serit beliriyor: " + Durum());
                etiket = "01_degisirken"; Cek();
                Ilerle();
                break;
            case 3:
                if (!(Oturdu || A > 900)) return;
                Kontrol(Alfa >= 0.99f, "degisimden sonra serit tam gorunur (A " + A + ")");
                etiket = "02_pompali"; Cek();
                Cagir(gm, "WeaponsChanged", 4);
                Ilerle();
                break;
            case 4:
                if (!(Oturdu || A > 900)) return;
                Kontrol(Al<int>(Serit, "sonHedef") == 4, "hedef yuva 5 (balta)");
                etiket = "03_balta"; Cek();
                Yaz(gm.Balta, "can", 0f);
                Kontrol(gm.Balta.Kirik, "balta kirildi (can 0)");
                gm.KirikBaltayiBirak();
                Ilerle();
                break;
            case 5:
                if (!(Oturdu || A > 900)) return;
                Kontrol(Al<int>(Serit, "sonHedef") == 1, "kirik balta birakilinca onceki silaha (pompali) donuldu");
                etiket = "04_kirik"; Cek();
                Ilerle();
                break;
            case 6:
                if (!(Alfa <= 0.01f || A > 4000)) return;
                Kontrol(Alfa <= 0.01f, $"serit kendiliginden sondu (A {A} kare, olceksiz {Time.unscaledTime:F1} sn)");
                etiket = "05_sonmus"; Cek();
                Cagir(gm, "WeaponsChanged", 2);
                Ilerle();
                break;
            case 7:
                if (!(Oturdu || A > 900)) return;
                Kontrol(Alfa >= 0.99f && Al<int>(Serit, "sonHedef") == 2, "magnum secilince yeniden gorundu");
                etiket = "06_magnum"; Cek();
                Cagir(gm, "PauseGame");
                Ilerle();
                break;
            case 8:
                if (!(Alfa <= 0.01f || A > 900)) return;
                Kontrol(Alfa <= 0.01f, "duraklatmada gizli (A " + A + ")");
                etiket = "07_duraklatma"; Cek();
                Bitir();
                break;
        }
    }
}
