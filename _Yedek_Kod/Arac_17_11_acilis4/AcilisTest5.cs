using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): acilis girisi 7. surum "SEBEKE" (VIDEO, 19.5 sn) - video hazirlaniyor / oynuyor mu, kareler siyah degil mi, menuye gecis, atlama, bir kez
// -atOut klasor  -atMod tam|atla|batch   (girisi gostermek icin Unity'ye -acilisGoster ver; batch modunda verilmez)
// kare parlakliklari deneme karelerinden olculdu (0-255 ortalama): perde 0.8 sn'de 4, lambalar yanarken 20-22, projektor titremesi 9, karanlik 0, kivilcim 6, isik 26, kesimden sonra 0
public static class AcilisTest5
{
    static string cikti, mod;
    static int kare, hata, sonraki;
    static readonly StringBuilder sb = new StringBuilder();
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly float[] Tam = { 0.4f, 1.0f, 2.5f, 4.6f, 6.6f, 8.6f, 9.7f, 11.2f, 12.3f, 13.5f, 14.03f, 15.8f, 16.3f, 17.5f, 19.0f };
    static float sonVideoZamani = -1f, basZaman;
    static bool bitti;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/acilis5";
        mod = Arg("-atMod") ?? "tam";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.png")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0]); }
            else if (t == LogType.Warning && m.Contains("Acilis")) L("[uyari] " + m);
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod)
    {
        bitti = true;
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

    static T Al<T>(string ad)
    {
        var e = typeof(AcilisGirisi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        return e == null ? default : (T)typeof(AcilisGirisi).GetField(ad, O).GetValue(e);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || bitti) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 0; return; }   // video gercek zamanda: kare hizi zorlanmaz
            if (kare == 3)
            {
                cam = Camera.main ?? Object.FindObjectsOfType<Camera>().FirstOrDefault();
                rt = new RenderTexture(1920, 1080, 24); tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                cam.targetTexture = rt; cam.cullingMask |= 1 << 5;
                foreach (var c in Object.FindObjectsOfType<Canvas>()) if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 0.3f; }
                if (mod == "batch") { Kontrol(AcilisGirisi.Tuval == null && Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "batch'te giris kendiliginden atlandi, menu basligi hemen kuruldu"); Bitir(hata == 0 ? 0 : 1); return; }
                Kontrol(AcilisGirisi.Tuval != null, "giris kuruldu");
                var vp = Al<VideoPlayer>("video");
                Kontrol(vp != null && File.Exists(vp.url), "video dosyasi var: " + (vp != null ? vp.url : "?"));
                basZaman = Time.time;
                return;
            }
            if (kare < 3) return;
            if (Time.time - basZaman > 45f) { Kontrol(false, "zaman asimi"); Bitir(2); return; }
            float z = AcilisGirisi.Zamani;
            if (mod == "atla") { AtlaModu(z); return; }
            var video = Al<VideoPlayer>("video");
            if (video == null) { Son(); return; }
            if (z >= 0f && sonraki == 0) { Kontrol(Time.time - basZaman < 4.5f, $"video {Time.time - basZaman:F2} sn'de oynamaya basladi (hazirlik)"); L($"video uzunlugu {video.length:F2} sn, {video.width}x{video.height}, kare hizi {video.frameRate:F1}"); }
            if (z >= 0f) sonVideoZamani = z;
            if (sonraki < Tam.Length && z >= Tam[sonraki])
            {
                float t = Tam[sonraki];
                Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(cikti, ("g_" + t.ToString("00.00")).Replace(',', '_').Replace('.', '_') + ".png"), tex.EncodeToPNG());
                var px = tex.GetPixels32(); double top = 0; for (int i = 0; i < px.Length; i += 97) top += px[i].r + px[i].g + px[i].b; float ort = (float)(top / (px.Length / 97.0) / 3.0);
                L($"t={t:F2} videoZamani={z:F2} oynuyor={video.isPlaying} kare={video.frame} ortalama parlaklik {ort:F1}");
                if (Mathf.Abs(t - 0.4f) < 0.01f) Kontrol(ort < 4f, $"basta perde kapali, karanlik ({ort:F1})");
                if (Mathf.Abs(t - 2.5f) < 0.01f || Mathf.Abs(t - 9.7f) < 0.01f) Kontrol(ort > 8f, $"t={t:F1}: sokak aydinlik, goruntu var (parlaklik {ort:F1}, 0-255)");
                if (Mathf.Abs(t - 13.5f) < 0.01f) Kontrol(ort < 1.5f, $"sebeke oldu: zifiri karanlik ({ort:F1})");
                if (Mathf.Abs(t - 15.8f) < 0.01f) Kontrol(ort > 12f, $"isiklar yandi: sokak dolu (parlaklik {ort:F1})");
                if (Mathf.Abs(t - 17.5f) < 0.01f || Mathf.Abs(t - 19.0f) < 0.01f) Kontrol(ort < 1.5f, $"t={t:F1}: kesimden sonra karanlik ({ort:F1})");
                Kontrol(Object.FindObjectsOfType<MenuBasligi>(true).Length == 0, $"t={t:F2}: menu basligi henuz yok");
                sonraki++;
            }
            if (z < 0f && sonVideoZamani > 10f) Son();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static float biterZaman = -1f;
    static void Son()
    {
        if (biterZaman < 0f) { biterZaman = Time.time; Kontrol(sonVideoZamani > 18.5f, $"video sonuna kadar oynadi ({sonVideoZamani:F2} sn, 19.5 sn video)"); Kontrol(Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "menuye gecildi, baslik kuruldu"); return; }
        if (Time.time - biterZaman < 4f) return;
        Kontrol(AcilisGirisi.Tuval == null, "giris bitti, tuval kaldirildi");
        var ms = Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.clip != null && a.clip.name == "menu_muzik");
        if (ms != null) Kontrol(ms.volume > 0.45f, $"menu muzigi sesi geri geldi ({ms.volume:F2})");
        int cb = 0;
        AcilisGirisi.Baslat(null, () => cb++);
        Kontrol(cb == 1 && AcilisGirisi.Tuval == null, "ikinci cagri girisi tekrar oynatmadi (bir oturumda bir kez)");
        Bitir(hata == 0 ? 0 : 1);
    }

    static bool atladi; static float atlaZamani;
    static void AtlaModu(float z)
    {
        if (!atladi)
        {
            if (z < 3.0f) return;
            atladi = true; atlaZamani = Time.time;
            AcilisGirisi.Atla();
            Kontrol(Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "atlayinca menu basligi hemen kuruldu");
            Kontrol(!AcilisGirisi.Calisiyor, "atlayinca giris 'Calisiyor' degil");
            return;
        }
        if (Time.time - atlaZamani > 2.2f)
        {
            Kontrol(AcilisGirisi.Tuval == null, "atlama sonrasi tuval kaldirildi");
            int cb = 0;
            AcilisGirisi.Baslat(null, () => cb++);
            Kontrol(cb == 1 && AcilisGirisi.Tuval == null, "atlamadan sonra ikinci cagri tekrar oynatmadi");
            Bitir(hata == 0 ? 0 : 1);
        }
    }
}
