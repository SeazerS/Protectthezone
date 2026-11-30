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
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 23.11 canli nisangah (NisangahHissi). -ntOut <klasor>
// dururken / yururken / atistan hemen sonra / oldurme renginde acikligi olcer, baltada gizlendigini kontrol eder, ekran ortasini buyuterek kaydeder
public static class NisangahTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static NisangahHissi nh;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static float dururken, yururken, atista;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static float Alan(string ad) => (float)typeof(NisangahHissi).GetField(ad, O).GetValue(nh);

    public static void Run()
    {
        cikti = Arg("-ntOut") ?? "E:/ptz_out/nisangah_23_11";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    // tam kare + ortadan 240x240 kesit (x4 buyutulmus): nisangah secilsin
    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
        const int n = 240;
        var kesit = new Texture2D(n * 4, n * 4, TextureFormat.RGB24, false);
        int x0 = rt.width / 2 - n / 2, y0 = rt.height / 2 - n / 2;
        var p = tex.GetPixels(x0, y0, n, n);
        var buyuk = new Color[n * 4 * n * 4];
        for (int y = 0; y < n * 4; y++) for (int x = 0; x < n * 4; x++) buyuk[y * n * 4 + x] = p[(y / 4) * n + x / 4];
        kesit.SetPixels(buyuk); kesit.Apply();
        File.WriteAllBytes(Path.Combine(cikti, ad + "_orta.png"), kesit.EncodeToPNG());
        Object.Destroy(kesit);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc.GetComponent<StarterAssetsInputs>();
        cam = gm.benimCam;
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        var cr = GameObject.Find("Crosshair");
        nh = cr != null ? cr.GetComponent<NisangahHissi>() : null;
        Kontrol(cr != null, "Crosshair nesnesi var");
        Kontrol(nh != null, "NisangahHissi Crosshair'e eklenmis");
        if (nh == null) { Bitir(); return; }
        Kontrol(cr.transform.childCount >= 4 && cr.transform.Find("Cizgi3") != null, $"4 cizgi cocugu ({cr.transform.childCount})");
        Kontrol(cr.GetComponent<UnityEngine.UI.Image>() != null && cr.GetComponent<UnityEngine.UI.Image>().enabled, "ortadaki arti resmi duruyor");
        gm.SilahiAnindaDegistir(0);
        L($"eldeki {(SilahTemel.Eldeki != null ? SilahTemel.Eldeki.SilahAdı : "-")}, piksel/derece {(float)typeof(NisangahHissi).GetMethod("PikselBasinaDerece", O).Invoke(nh, null):F1}");

        Sonra(40, () =>
        {
            dururken = Alan("bosluk");
            L($"dururken bosluk {dururken:F1} px (keles sapma {SilahTemel.Eldeki.GorunenSapma:F2} derece), alfa {Alan("alfa"):F2}");
            Kontrol(Alan("alfa") > 0.9f, "dururken cizgiler gorunur");
            Cek("1_dururken");
            girdi.move = new Vector2(0f, 1f);
        });
        Sonra(30, () =>
        {
            yururken = Alan("bosluk");
            Kontrol(yururken > dururken + 6f, $"yururken acildi: {dururken:F1} -> {yururken:F1} px (sapma {SilahTemel.Eldeki.GorunenSapma:F2} derece)");
            Cek("2_yururken");
            girdi.move = Vector2.zero;
        });
        Sonra(40, () =>
        {
            float t = Alan("bosluk");
            Kontrol(t < dururken + 3f, $"durunca toplandi: {t:F1} px");
            var keles = SilahTemel.Eldeki;
            keles.AtesEt();
        });
        Sonra(1, () =>
        {
            atista = Alan("bosluk");
            Kontrol(Alan("tepme") > 0f || atista > dururken + 2f, $"atista tepti: bosluk {atista:F1} px, tepme {Alan("tepme"):F1}");
            Cek("3_atista");
        });
        Sonra(20, () =>
        {
            // isabet + olum olayi: cizgiler kizarir
            typeof(NisangahHissi).GetMethod("Isabet", O).Invoke(nh, new object[] { true, true });
        });
        Sonra(2, () =>
        {
            Kontrol(Alan("olum") > 0.5f, $"olumde kizarma {Alan("olum"):F2}");
            Cek("4_oldurme");
        });
        Sonra(20, () => { gm.SilahiAnindaDegistir(4); });
        Sonra(30, () =>
        {
            Kontrol(SilahTemel.Eldeki is Balta, "balta elde");
            Kontrol(Alan("alfa") < 0.05f, $"baltada cizgiler gizli (alfa {Alan("alfa"):F2})");
            Cek("5_balta");
            gm.SilahiAnindaDegistir(1);
        });
        Sonra(30, () =>
        {
            L($"pompali bosluk {Alan("bosluk"):F1} px (sapma {SilahTemel.Eldeki.GorunenSapma:F2} derece)");
            Cek("6_pompali");
            gm.SilahiAnindaDegistir(2);
        });
        Sonra(30, () =>
        {
            L($"magnum bosluk {Alan("bosluk"):F1} px (sapma {SilahTemel.Eldeki.GorunenSapma:F2} derece)");
            Cek("7_magnum");
        });
    }
}
