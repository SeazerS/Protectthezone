using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 17.11 giris sinematigi gorunum turu. Secilen sahne + zorluk + ek kurallarla giris 30 fps sabit adimla oynar,
// verilen saniyelerde arayuz dahil 1920x1080 (ya da -ggG / -ggY) kare alir. Kamera hedef dokusu KALICI (tuval olculeri gercek ekran gibi).
// -ggOut <klasor> -ggSahne <yol> -ggZorluk 0..3 -ggKural <bayrak> -ggZamanlar "1.2,2.8,..." [-ggG 1920 -ggY 1080] [-ggAtla sn]
public static class GirisGorunumTest
{
    static string cikti, sahne, etiket;
    static int kare, gen = 1920, yuk = 1080, sira;
    static float[] zamanlar;
    static float atlaAni = -1f;
    static RenderTexture rt;
    static Texture2D tex;
    static bool girisGordu, bitisOlcu;
    static int bitisKaresi, hata;
    static readonly StringBuilder sb = new StringBuilder();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static float F(string s, float yoksa) => s != null ? float.Parse(s, CultureInfo.InvariantCulture) : yoksa;
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-ggOut") ?? "E:/ptz_out/giris";
        sahne = Arg("-ggSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        etiket = Arg("-ggEtiket") ?? "g";
        gen = (int)F(Arg("-ggG"), 1920f);
        yuk = (int)F(Arg("-ggY"), 1080f);
        atlaAni = F(Arg("-ggAtla"), -1f);
        zamanlar = (Arg("-ggZamanlar") ?? "1.2,2.8,4.0,6.0,7.6,9.0,11.0,13.4,14.8,17.0,18.6,20.4,21.3")
            .Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        GirisArayuzu.testOrani = gen / (float)yuk;
        Directory.CreateDirectory(cikti);

        // kopyanin ayri PlayerPrefs'i: kabus acik, rutbe + sicil dolu
        foreach (var d in new[] { "Kolay", "Orta", "Zor", "Kabus" })
            foreach (var n in new[] { "Zafer", "Sure", "Dalga" }) PlayerPrefs.DeleteKey("Rekor_KarantinaSokagi_" + n + "_" + d);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Kolay", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Kolay", 802);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Orta", 2); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Orta", 741);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Zor", 1203);
        PlayerPrefs.SetInt("Toplam_Oldurme", 1887); PlayerPrefs.SetInt("Toplam_Zafer", 4);
        PlayerPrefs.SetInt("RekorSurumu", 2);
        Zorluk.Secili = (Zorluk.Seviye)(int)F(Arg("-ggZorluk"), 1f);
        Zorluk.SeciliKurallar = (Zorluk.Kural)(int)F(Arg("-ggKural"), 0f);
        PlayerPrefs.Save();

        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Warning) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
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
            var g = GirisSahnesi.Aktif;
            if (g != null)
            {
                girisGordu = true;
                var cam = Camera.main;
                if (cam.targetTexture != rt) cam.targetTexture = rt;
                var tuval = g.ArayuzTuvali;
                if (tuval != null && tuval.renderMode != RenderMode.ScreenSpaceCamera)
                {
                    tuval.renderMode = RenderMode.ScreenSpaceCamera;
                    tuval.worldCamera = cam;
                    tuval.planeDistance = 0.5f;
                }
                if (atlaAni >= 0f && g.Zaman >= atlaAni)
                {
                    typeof(GirisSahnesi).GetField("atlandi", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, true);
                    typeof(GirisSahnesi).GetField("atlaZamani", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, g.Zaman);
                    L("ATLA istendi t=" + g.Zaman.ToString("F2"));
                    atlaAni = -1f;
                }
                if (sira < zamanlar.Length && g.Zaman >= zamanlar[sira])
                {
                    Cek(etiket + "_" + zamanlar[sira].ToString("00.0", CultureInfo.InvariantCulture).Replace('.', '_'));
                    sira++;
                }
                return;
            }
            if (!girisGordu && kare > 90) { L("giris hic baslamadi"); Bitir(2); return; }
            if (!girisGordu) return;
            if (!bitisOlcu)
            {
                bitisOlcu = true;
                bitisKaresi = kare;
                L($"giris bitti: Oynuyor={GirisSahnesi.Oynuyor} paused={GameManager.isGamePaused} timeScale={Time.timeScale} tuvaller=[{string.Join(", ", Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas).Select(c => c.name))}]");
            }
            if (kare - bitisKaresi > 60) Bitir(hata > 0 ? 1 : 0);
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Cek(string ad)
    {
        var cam = Camera.main;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(92));
        L("kare " + ad);
    }

    static void Bitir(int kod)
    {
        L("BITTI kod=" + kod + " uyari/hata=" + hata);
        EditorApplication.Exit(kod);
    }
}
