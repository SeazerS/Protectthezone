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

// GECICI (sadece kopyada, ses kapali): acilis girisi 4. surum (FENER) - kare kare goruntu, durum denetimi, menuye gecis, atlama, bir kez kurali, video
// -atOut klasor  -atBoyut 1920x1080  -atMod tam|atla|batch|video  (girisi gostermek icin Unity'ye -acilisGoster ver)
public static class AcilisTest4
{
    static string cikti, mod;
    static int kare, hata, sonraki;
    static Vector2Int boyut = new Vector2Int(1920, 1080);
    static readonly StringBuilder sb = new StringBuilder();
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    static readonly float[] Tam =
    {
        0.5f, 1.25f, 1.9f, 2.6f, 3.4f, 4.5f, 5.5f, 6.1f, 6.7f, 7.0f, 7.35f, 7.6f, 8.0f, 8.6f, 9.0f, 9.75f, 10.3f, 10.8f, 11.9f, 12.64f, 12.9f, 13.5f,
        14.5f, 15.0f, 15.5f, 16.1f, 16.6f, 17.2f, 18.0f
    };
    static readonly float[] AtlaAnlar = { 3.2f, 3.5f, 3.9f };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/acilis4";
        mod = Arg("-atMod") ?? "tam";
        string b = Arg("-atBoyut");
        if (b != null) { var p = b.Split('x'); boyut = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && m.Contains("Acilis")) L("[uyari] " + m);
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

    static float[] Anlar => mod == "atla" ? AtlaAnlar : Tam;
    static bool atladi;
    static float atlaZamani;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 3)
            {
                Kamera();
                KanvasCevir();
                if (mod == "batch") { Kontrol(AcilisGirisi.Tuval == null && Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "batch'te giris kendiliginden atlandi, menu basligi hemen kuruldu"); Bitir(hata == 0 ? 0 : 1); return; }
                Kontrol(AcilisGirisi.Tuval != null, "giris kuruldu (Tuval var, Calisiyor=" + AcilisGirisi.Calisiyor + ")");
                Kontrol(Object.FindObjectsOfType<MenuBasligi>(true).Length == 0, "giris sirasinda menu basligi henuz kurulmadi");
                foreach (var ad in new[] { "fener_duvar", "fener_son", "fener_yuz", "fener_zombi_uzak", "fener_zombi_orta", "fener_zombi_yakin" })
                    Kontrol(Resources.Load<Texture2D>("Acilis/" + ad) != null, "doku yuklendi: " + ad);
                Kontrol(Resources.Load<AudioClip>("Acilis/acilis_ses") != null, "ses yuklendi");
                var ms = MenuMuzigi();
                L("menu muzigi: " + (ms != null ? $"{ms.clip.name} ses {ms.volume:F2} caliyor={ms.isPlaying}" : "bulunamadi"));
                return;
            }
            if (kare < 3) return;
            if (kare > 1500) { Kontrol(false, "zaman asimi"); Bitir(2); return; }

            float z = AcilisGirisi.Zamani;
            if (mod == "video") { VideoModu(z); return; }
            if (mod == "atla") { AtlaModu(z); return; }

            if (sonraki < Anlar.Length && z >= Anlar[sonraki])
            {
                string ad = $"g_{Anlar[sonraki]:00.00}".Replace(',', '_').Replace('.', '_');
                Ciz(ad);
                Olc(Anlar[sonraki]);
                sonraki++;
            }
            if (sonraki >= Anlar.Length || z < 0f && kare > 60) Son();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Kamera()
    {
        cam = Camera.main;
        if (cam == null) cam = Object.FindObjectsOfType<Camera>().FirstOrDefault();
        if (cam == null) cam = new GameObject("TestKamera").AddComponent<Camera>();
        rt = new RenderTexture(boyut.x, boyut.y, 24);
        tex = new Texture2D(boyut.x, boyut.y, TextureFormat.RGB24, false);
    }

    // tuvaller kalici olarak kameraya (RT boyunda): batch ekrani 4:3, yerlesim cekilen boya gore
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
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static AudioSource MenuMuzigi() => Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.clip != null && a.clip.name == "menu_muzik");

    static T Al<T>(string ad)
    {
        var e = typeof(AcilisGirisi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        return (T)typeof(AcilisGirisi).GetField(ad, O).GetValue(e);
    }

    static void Olc(float t)
    {
        int bas = Object.FindObjectsOfType<MenuBasligi>(true).Length;
        bool var = AcilisGirisi.Tuval != null;
        L($"t={t:F2} giris={var} calisiyor={AcilisGirisi.Calisiyor} menuBasligi={bas}");
        if (var)
        {
            bool Yakin(float a) => Mathf.Abs(t - a) < 0.02f;
            var karartma = Al<Image>("karartma");
            var dunya = Al<RectTransform>("dunya").gameObject;
            var figur = Al<RawImage[]>("figurler");
            var gozler = Al<Image[]>("gozler");
            var yuz = Al<RawImage>("yuz").gameObject;
            var sonKok = Al<RectTransform>("sonKok").gameObject;
            var fisilti = Al<TextMeshProUGUI>("fisilti");
            float L_ = 1f - karartma.color.a;
            L($"   isik={L_:F2} dunya={dunya.activeSelf} figur={figur[0].gameObject.activeSelf}/{figur[1].gameObject.activeSelf}/{figur[2].gameObject.activeSelf} goz={gozler[0].color.a:F2} yuz={yuz.activeSelf} son={sonKok.activeSelf} fisilti='{(fisilti.gameObject.activeSelf ? fisilti.text : "")}'");
            if (Yakin(0.5f)) Kontrol(L_ < 0.01f && !dunya.activeSelf, "basta zifiri karanlik");
            if (Yakin(2.6f)) Kontrol(L_ > 0.9f && dunya.activeSelf, "fener acik, duvar gorunuyor");
            if (Yakin(6.7f)) Kontrol(gozler[0].color.a > 0.3f || gozler[0].color.a == 0f && Mathf.Repeat(t - 6.4f, 2.3f) < 0.12f, "kapi boslugunda gozler");
            if (Yakin(7.35f)) Kontrol(L_ < 0.01f, "1. kirpis: karanlik");
            if (Yakin(7.6f)) Kontrol(L_ > 0.9f && figur[0].gameObject.activeSelf && !figur[1].gameObject.activeSelf, "1. kirpistan sonra uzak figur");
            if (Yakin(8.6f)) Kontrol(figur[1].gameObject.activeSelf && !figur[0].gameObject.activeSelf, "2. kirpistan sonra orta figur");
            if (Yakin(9.75f)) Kontrol(figur[2].gameObject.activeSelf && !figur[1].gameObject.activeSelf, "3. kirpistan sonra yakin figur");
            if (Yakin(10.3f)) Kontrol(L_ > 0.05f && L_ < 0.95f, $"sonme: isik {L_:F2}");
            if (Yakin(10.8f)) Kontrol(L_ < 0.01f && !dunya.activeSelf, "fener oldu: zifiri karanlik");
            if (Yakin(11.9f)) Kontrol(fisilti.gameObject.activeSelf && fisilti.text.StartsWith("SAKIN"), "karanlikta fisilti: " + fisilti.text);
            if (Yakin(12.64f)) Kontrol(yuz.activeSelf, "bir anlik yuz");
            if (Yakin(12.9f)) Kontrol(!yuz.activeSelf && L_ < 0.01f, "yuz gitti, karanlik");
            if (Yakin(14.5f)) Kontrol(sonKok.activeSelf && L_ > 0.2f, $"son duvar fenerle ({L_:F2})");
            if (Yakin(16.1f)) Kontrol(L_ < 0.05f, "son: fener oldu");
        }
        if (t >= 11.0f && t <= 15.5f) Kontrol(bas == 0, $"t={t:F2}: menu basligi hala yok");
        if (t >= 16.6f) Kontrol(bas >= 1 && !AcilisGirisi.Calisiyor, $"t={t:F2}: menuye gecildi (baslik {bas})");
    }

    static float biterZaman = -1f;
    static void Son()
    {
        if (biterZaman < 0f) { Ciz("g_menu_son"); biterZaman = Time.time; return; }
        if (Time.time - biterZaman < 4.5f) return;
        Kontrol(AcilisGirisi.Tuval == null, "giris bitti, tuval kaldirildi");
        var ms = MenuMuzigi();
        if (ms != null) Kontrol(ms.volume > 0.45f, $"menu muzigi sesi geri geldi ({ms.volume:F2})");
        int cb = 0;
        AcilisGirisi.Baslat(null, () => cb++);
        Kontrol(cb == 1 && AcilisGirisi.Tuval == null, "ikinci cagri girisi tekrar oynatmadi (bir oturumda bir kez)");
        Bitir(hata == 0 ? 0 : 1);
    }

    static bool vHazir, vBasladi;
    static int vKare, vBitis = -1;
    static readonly List<float> vZ = new List<float>();
    static void VideoModu(float z)
    {
        if (!vHazir) { vHazir = true; KanvasCevir(); }
        if (z >= 0f && !vBasladi) { vBasladi = true; L("video basladi, ilk z=" + z.ToString("F4")); }
        if (!vBasladi) return;
        if (z < 0f && vBitis < 0) { vBitis = vKare + 54; L("giris bitti, kare " + vKare); }
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{vKare:0000}.jpg"), tex.EncodeToJPG(95));
        vZ.Add(z);
        vKare++;
        if (vBitis > 0 && vKare >= vBitis)
        {
            File.WriteAllLines(Path.Combine(cikti, "zaman.txt"), vZ.Select(x => x.ToString("F4")));
            L($"video kareleri tamam: {vKare}");
            Bitir(hata == 0 ? 0 : 1);
        }
    }

    static void AtlaModu(float z)
    {
        if (!atladi)
        {
            if (z < 3.0f) return;
            Ciz("a_oncesi");
            atladi = true; atlaZamani = Time.time;
            AcilisGirisi.Atla();
            Kontrol(Object.FindObjectsOfType<MenuBasligi>(true).Length >= 1, "atlayinca menu basligi hemen kuruldu");
            Kontrol(!AcilisGirisi.Calisiyor, "atlayinca giris 'Calisiyor' degil");
            return;
        }
        float s = Time.time - atlaZamani;
        if (sonraki < AtlaAnlar.Length && s >= AtlaAnlar[sonraki] - 3.0f)
        {
            Ciz($"a_{s:0.00}".Replace(',', '_').Replace('.', '_'));
            sonraki++;
        }
        if (s > 2.2f)
        {
            Kontrol(AcilisGirisi.Tuval == null, "atlama sonrasi tuval kaldirildi (" + s.ToString("F1") + " sn)");
            var ms = MenuMuzigi();
            L("menu muzigi: " + (ms != null ? $"ses {ms.volume:F2}" : "yok"));
            int cb = 0;
            AcilisGirisi.Baslat(null, () => cb++);
            Kontrol(cb == 1 && AcilisGirisi.Tuval == null, "atlamadan sonra ikinci cagri tekrar oynatmadi");
            Ciz("a_menu");
            Bitir(hata == 0 ? 0 : 1);
        }
    }
}
