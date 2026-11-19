using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): WinterAp marka karti 2. surum (ATESLEME) - kareler, dokular yuklendi mi, sarj / atesleme / gozler / yazi / supurme / SUNAR,
// bitince korku girisine gecis, atlama, batch'te atlanma, video kareleri.  -atOut klasor  -atMod tam|atla|batch|video  (-markaGoster -acilisGoster runner verir)
public static class MarkaTest
{
    static string cikti, mod;
    static int kare, hata, sonraki;
    static readonly StringBuilder sb = new StringBuilder();
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly float[] Tam = { 0.3f, 0.7f, 1.0f, 1.2f, 1.33f, 1.45f, 1.6f, 1.9f, 2.3f, 2.5f, 3.0f, 3.6f, 4.2f, 4.7f, 5.4f, 6.0f };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/marka";
        mod = Arg("-atMod") ?? "tam";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.png").Concat(Directory.GetFiles(cikti, "*.jpg"))) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && (m.Contains("Marka") || m.Contains("Acilis"))) L("[uyari] " + m);
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod) { L("BITTI hata=" + hata); EditorApplication.update -= Tick; EditorApplication.Exit(kod); }

    static T Al<T>(string ad)
    {
        var e = typeof(MarkaGirisi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        return e == null ? default : (T)typeof(MarkaGirisi).GetField(ad, O).GetValue(e);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 3)
            {
                cam = Camera.main ?? Object.FindObjectsOfType<Camera>().FirstOrDefault();
                rt = new RenderTexture(1920, 1080, 24); tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                KanvasCevir();
                if (mod == "batch") { Kontrol(MarkaGirisi.Tuval == null && AcilisGirisi.Tuval == null && Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "batch'te marka karti ve giris kendiliginden atlandi, menu basligi hemen kuruldu"); Bitir(hata == 0 ? 0 : 1); return; }
                Kontrol(MarkaGirisi.Tuval != null && MarkaGirisi.Calisiyor, "marka karti kuruldu");
                Kontrol(AcilisGirisi.Tuval == null, "korku girisi henuz baslamadi");
                string[] adlar = { "amblem", "amblemKoyu", "amblemKenar", "amblemParlama", "gozler", "gozHalo", "yazi", "isinlar", "flareSol", "halka" };
                var eksik = adlar.Where(a => Al<Image>(a).sprite == null).ToList();
                Kontrol(eksik.Count == 0, "dokular yuklendi" + (eksik.Count > 0 ? " EKSIK: " + string.Join(",", eksik) : $" (amblem {Al<Image>("amblem").sprite.rect.width}x{Al<Image>("amblem").sprite.rect.height}, yazi {Al<Image>("yazi").sprite.rect.width}x{Al<Image>("yazi").sprite.rect.height})"));
                Kontrol(Al<AudioSource>("ses").clip != null, "marka sesi yuklendi (" + (Al<AudioSource>("ses").clip != null ? Al<AudioSource>("ses").clip.length.ToString("F1") + " sn" : "-") + ")");
                var mm = Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.clip != null && a.clip.name == "menu_muzik");
                if (mm != null) Kontrol(!mm.isPlaying, "menu muzigi marka kartinda susturuldu");
                return;
            }
            if (kare < 3) return;
            if (kare > 900) { Kontrol(false, "zaman asimi"); Bitir(2); return; }
            float z = MarkaGirisi.Zamani;
            if (mod == "video") { VideoModu(z); return; }
            if (mod == "atla") { AtlaModu(z); return; }
            if (sonraki < Tam.Length && (z >= Tam[sonraki] || (z < 0f && Tam[sonraki] > 5f)))
            {
                float t = Tam[sonraki];
                Ciz(("g_" + t.ToString("00.00")).Replace(',', '_').Replace('.', '_'));
                Olc(t, z);
                sonraki++;
            }
            if (sonraki >= Tam.Length) Son();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void KanvasCevir()
    {
        cam.targetTexture = rt; cam.cullingMask |= 1 << 5;
        foreach (var c in Object.FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.3f;
        }
    }

    static void Ciz(string ad)
    {
        KanvasCevir();
        Canvas.ForceUpdateCanvases(); cam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static float Parlaklik()
    {
        var px = tex.GetPixels32(); double top = 0; for (int i = 0; i < px.Length; i += 97) top += px[i].r + px[i].g + px[i].b;
        return (float)(top / (px.Length / 97.0) / 3.0);
    }

    static void Olc(float t, float z)
    {
        float ort = Parlaklik();
        bool var = MarkaGirisi.Tuval != null && MarkaGirisi.Calisiyor;
        L($"t={t:F2} z={z:F2} marka={var} parlaklik {ort:F1} acilis={(AcilisGirisi.Tuval != null)}");
        bool Yakin(float a) => Mathf.Abs(t - a) < 0.01f;
        if (var)
        {
            var amblem = Al<Image>("amblem"); var koyu = Al<Image>("amblemKoyu"); var gozler = Al<Image>("gozler"); var yazi = Al<Image>("yazi"); var sunar = Al<TextMeshProUGUI>("sunar"); var supur = Al<Image>("supurKopya");
            L($"   koyu {koyu.color.a:F2} amblem {amblem.color.a:F2} gozler {gozler.color.a:F2} yazi {yazi.color.a:F2} supur {supur.color.a:F2} sunar {sunar.color.a:F2}");
            if (Yakin(0.3f)) Kontrol(amblem.color.a < 0.01f && gozler.color.a < 0.01f, $"basta amblem ve gozler kapali ({ort:F1})");
            if (Yakin(1.0f)) Kontrol(koyu.color.a > 0.9f && amblem.color.a < 0.01f && gozler.color.a < 0.01f, $"sarj: enerjisiz amblem gorunur, gozler kapali ({ort:F1})");
            if (Yakin(1.33f)) Kontrol(ort > 10f && gozler.color.a > 0.3f, $"atesleme flasi + gozler ({ort:F1}, goz {gozler.color.a:F2})");
            if (Yakin(1.6f)) Kontrol(amblem.color.a > 0.95f && koyu.color.a < 0.05f && gozler.color.a > 0.95f, "tam amblem ve gozler acik, enerjisiz kapandi");
            if (Yakin(2.3f)) Kontrol(yazi.color.a > 0.95f, "WinterAp yazisi belirdi");
            if (Yakin(2.5f)) Kontrol(supur.color.a > 0.3f, $"isik supurmesi geciyor ({supur.color.a:F2})");
            if (Yakin(3.6f)) Kontrol(sunar.color.a > 0.5f && supur.color.a < 0.01f, "SUNAR belirdi, supurme bitti");
            if (Yakin(4.2f)) Kontrol(ort > 4f, $"marka karti aydinlik ({ort:F1})");
        }
        if (Yakin(5.4f) || Yakin(6.0f)) Kontrol(!MarkaGirisi.Calisiyor && AcilisGirisi.Tuval != null, $"t={t:F1}: marka bitti, korku girisi basladi");
    }

    static void Son()
    {
        var mm = Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.clip != null && a.clip.name == "menu_muzik");
        if (mm != null) Kontrol(!mm.isPlaying, "menu muzigi korku girisinde hala susuyor (girisin sonunda baslar)");
        int cb = 0;
        MarkaGirisi.Baslat(null, () => cb++);
        Kontrol(cb == 1 && (MarkaGirisi.Tuval == null || !MarkaGirisi.Calisiyor), "ikinci cagri marka kartini tekrar oynatmadi (bir oturumda bir kez)");
        Bitir(hata == 0 ? 0 : 1);
    }

    static bool atladi; static float atlaZamani;
    static void AtlaModu(float z)
    {
        if (!atladi)
        {
            if (z < 1.0f) return;
            Ciz("a_oncesi");
            atladi = true; atlaZamani = Time.time;
            MarkaGirisi.Atla();
            Kontrol(!MarkaGirisi.Calisiyor, "atlayinca marka karti 'Calisiyor' degil");
            return;
        }
        float s = Time.time - atlaZamani;
        if (s > 0.8f)
        {
            Ciz("a_sonrasi");
            Kontrol(AcilisGirisi.Tuval != null, "atlamadan sonra korku girisi basladi");
            Kontrol(MarkaGirisi.Tuval == null || !MarkaGirisi.Tuval.enabled, "marka tuvali kapandi");
            Bitir(hata == 0 ? 0 : 1);
        }
    }

    static bool vBasladi; static int vKare, vBitis = -1;
    static readonly List<float> vZ = new List<float>();
    static void VideoModu(float z)
    {
        if (z >= 0f && !vBasladi) { vBasladi = true; L("video basladi z=" + z.ToString("F3")); }
        if (!vBasladi) return;
        if (z < 0f && vBitis < 0) { vBitis = vKare + 12; L("marka bitti, kare " + vKare); }
        Canvas.ForceUpdateCanvases(); cam.Render();
        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{vKare:0000}.jpg"), tex.EncodeToJPG(95));
        vZ.Add(z); vKare++;
        if (vBitis > 0 && vKare >= vBitis)
        {
            File.WriteAllLines(Path.Combine(cikti, "zaman.txt"), vZ.Select(x => x.ToString("F4")));
            L($"video kareleri tamam: {vKare}"); Bitir(hata == 0 ? 0 : 1);
        }
    }
}
