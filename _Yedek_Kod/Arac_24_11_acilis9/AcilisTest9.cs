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
using UnityEngine.Video;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): acilis girisi 9. surum cilasi (24.11; 8. surumun testi + tup / arka / kapanis) - kare kare goruntu, yazi ilerleyisi, kamera klipleri, menuye gecis, atlama, bir kez kurali
// -atOut klasor  -atBoyut 1920x1080  -atMod tam|atla|batch|video
public static class AcilisTest9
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
        0.1f, 0.25f, 0.4f, 1.6f, 3.0f, 3.36f, 4.5f, 5.07f, 5.4f, 5.7f, 6.6f, 7.12f, 7.22f, 7.7f, 8.2f, 9.2f, 9.35f, 9.6f, 10.45f, 10.7f, 10.85f, 11.0f, 11.3f, 11.65f, 12.0f, 12.33f,
        12.95f, 13.3f, 14.0f, 14.6f, 15.3f, 15.42f, 15.5f, 15.75f, 16.4f, 17.0f, 18.0f
    };
    static string son5 = "";
    static readonly float[] AtlaAnlar = { 3.2f, 3.5f, 3.9f };

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/acilis9";
        mod = Arg("-atMod") ?? "tam";
        string b = Arg("-atBoyut");
        if (b != null) { var p = b.Split('x'); boyut = new Vector2Int(int.Parse(p[0]), int.Parse(p[1])); }
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.png").Concat(Directory.GetFiles(cikti, "*.jpg"))) File.Delete(f);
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
                var ms = MenuMuzigi();
                L("menu muzigi: " + (ms != null ? $"{ms.clip.name} ses {ms.volume:F2} caliyor={ms.isPlaying}" : "bulunamadi"));
                var vps = Al<VideoPlayer[]>("kamVideo"); var hatalar = Al<bool[]>("kamVideoHata");
                var dokular = Al<Texture2D[]>("kamDokular");
                L("kamera klipleri: " + string.Join(", ", vps.Select((v, i) => (v != null ? Path.GetFileName(v.url) : "yok") + (hatalar[i] ? " HATA" : ""))) + " | resimler: " + string.Join(", ", dokular.Select(d => d != null ? d.width + "x" + d.height : "yok")));
                Kontrol(dokular.All(d => d != null), "uc kamera resmi (fallback) yuklendi");
                Kontrol(Al<UnityEngine.UI.Image>("golge").sprite != null && Al<UnityEngine.UI.Image>("golge").sprite.texture.width > 100, "golge silueti yuklendi (" + Al<UnityEngine.UI.Image>("golge").sprite.texture.width + ")");
                Kontrol(Al<AudioSource>("ses").clip != null, "giris sesi yuklendi");
                var ark = Al<RawImage>("arka");
                Kontrol(ark != null && ark.texture != null, "yayinin arka sokagi yuklendi (" + (ark != null && ark.texture != null ? ark.texture.width + "x" + ark.texture.height : "yok") + ")");
                return;
            }
            if (kare < 3) return;
            if (kare > 1500) { Kontrol(false, "zaman asimi"); Bitir(2); return; }

            float z = AcilisGirisi.Zamani;
            // en uzun hali: citirtida satirin yerine bir an hayalet kelime ("HEPSİ ÖLDÜ") geciyor, son kare ona denk gelirse yanlis HATA
            if (z > 9.7f && z < 10.9f && AcilisGirisi.Tuval != null) { string s5 = Plain(Al<TextMeshProUGUI[]>("satirlar")[4].text); if (s5.Length >= son5.Length) son5 = s5; }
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

    // tuvaller kalici olarak kameraya (RT boyunda) alinir: kod orani / yerlesimi cekilen boya gore hesaplasin (batch ekrani 4:3)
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
        // kare parlakligi (sRGB 0-1): 8. surumde finalde gri tam ekran kare vardi
        var px = tex.GetPixels32();
        double top = 0; for (int i = 0; i < px.Length; i += 7) top += (px[i].r + px[i].g + px[i].b) / 765.0;
        sonParlaklik = (float)(top / (px.Length / 7.0));
        L($"   kare {ad}: ort parlaklik {sonParlaklik:F3}");
    }
    static float sonParlaklik;

    static AudioSource MenuMuzigi() => Object.FindObjectsOfType<AudioSource>(true).FirstOrDefault(a => a.clip != null && a.clip.name == "menu_muzik");

    static T Al<T>(string ad)
    {
        var e = typeof(AcilisGirisi).GetField("etkin", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        return (T)typeof(AcilisGirisi).GetField(ad, O).GetValue(e);
    }

    static void Olc(float t)
    {
        int bas = Object.FindObjectsOfType<MenuBasligi>(true).Length;
        string satir = "";
        if (AcilisGirisi.Tuval != null)
        {
            var s = Al<TextMeshProUGUI[]>("satirlar");
            satir = string.Join(" | ", s.Select(x => Plain(x.text)));
        }
        L($"t={t:F2} giris={(AcilisGirisi.Tuval != null)} calisiyor={AcilisGirisi.Calisiyor} menuBasligi={bas} satirlar: {satir}");
        if (AcilisGirisi.Tuval != null)
        {
            bool Yakin(float a) => Mathf.Abs(t - a) < 0.02f;
            var kamera = Al<RectTransform>("kameraKok").gameObject;
            var takip = Al<RectTransform>("takipKok").gameObject;
            var grup = Al<CanvasGroup>("metinGrubu").gameObject;
            var s = Al<TextMeshProUGUI[]>("satirlar");
            var mesafe = Al<TextMeshProUGUI>("mesafeYazi");
            var kamResim = Al<RawImage>("kamResim");
            L($"   kamera={kamera.activeSelf} yazilar={grup.activeSelf} takip={takip.activeSelf} mesafe='{mesafe.text}' kamDoku={(kamResim.texture != null ? kamResim.texture.GetType().Name : "yok")}");
            var golge = Al<UnityEngine.UI.Image>("golge").gameObject;
            var fisilti = Al<TextMeshProUGUI>("fisilti");
            if (Yakin(4.5f)) Kontrol(satir.Contains("KARANTİNA ÇİTİ YIKILDI"), "1. satir tamamen yazildi");
            if (Yakin(5.4f) || Yakin(9.35f)) Kontrol(kamera.activeSelf && !grup.activeSelf, $"t={t:F2}: kamera goruntusu acik, yazilar gizli");
            if (Yakin(5.4f) || Yakin(9.35f)) Kontrol(kamResim.texture is RenderTexture, $"t={t:F2}: kamera KLIBI oynuyor (RenderTexture)");
            if (Yakin(7.22f)) Kontrol(golge.activeSelf, "onden gecen silüet acik");
            if (Yakin(7.7f)) Kontrol(satir.Contains("KARANLIKTA GÖRÜYORLAR") && !kamera.activeSelf && !golge.activeSelf, "3. satir tamamen yazildi, kamera ve golge kapali");
            if (Yakin(8.2f)) Kontrol(takip.activeSelf && mesafe.text.EndsWith(" M"), "hareket algilayici acik: " + mesafe.text);
            if (Yakin(10.45f)) Kontrol(s[3].text.Contains("FF4033") && Plain(s[4].text).Length >= 22, "4. satir kirmizi, 5. satir yaziliyor: " + Plain(s[4].text));
            if (Yakin(11.0f)) Kontrol(!kamera.activeSelf && !grup.activeSelf, "guc kesildi: ekran bos");
            if (Yakin(11.3f)) Kontrol(fisilti.gameObject.activeSelf && Plain(fisilti.text).StartsWith("BENİ D"), "karanlikta satir yaziliyor: " + Plain(fisilti.text));
            if (Yakin(11.65f)) Kontrol(kamera.activeSelf && !fisilti.gameObject.activeSelf, "karanlikta anlik yuz, satir kayboldu (" + (kamResim.texture != null ? kamResim.texture.GetType().Name : "yok") + ")");
            if (Yakin(12.0f)) Kontrol(!kamera.activeSelf, "anlik kamera kapandi");
            // 24.11 cila: tup, arka sokak, perde, kapanis
            var ark = Al<RawImage>("arka");
            var tup = Al<UnityEngine.UI.Image>("tup");
            var metinRt = Al<RectTransform>("metin");
            if (Yakin(0.25f)) Kontrol(tup.gameObject.activeSelf && tup.rectTransform.sizeDelta.y > 40f, $"tup yaniyor: cizgi ekrana aciliyor ({tup.rectTransform.sizeDelta.x:F0}x{tup.rectTransform.sizeDelta.y:F0})");
            if (Yakin(3.0f))
            {
                Kontrol(ark.gameObject.activeSelf && ark.color.r > 0.3f, $"arka sokak gorunuyor (renk {ark.color.r:F2}, olcek {ark.rectTransform.localScale.x:F3})");
                Kontrol(Al<UnityEngine.UI.Image>("perde").color.a > 0.3f, "yazi perdesi acik");
                Kontrol(!tup.gameObject.activeSelf, "tup cizgisi acilistan sonra kapandi");
                var vps = Al<VideoPlayer[]>("kamVideo");
                L("   klipler: " + string.Join(", ", vps.Select(v => v == null ? "yok" : $"{Path.GetFileName(v.url)} hazir={v.isPrepared} {v.width}x{v.height} {v.frameCount} kare")));
                Kontrol(vps.All(v => v != null && v.isPrepared && v.width == 1280 && v.height == 720), "uc klip hazir ve 1280x720 (9. surum cekimi)");
            }
            if (Yakin(5.4f) || Yakin(9.35f)) Kontrol(!ark.gameObject.activeSelf, $"t={t:F2}: kamera kesitinde arka sokak kapali");
            if (Yakin(11.3f)) Kontrol(!ark.gameObject.activeSelf && !Al<RectTransform>("logKok").gameObject.activeSelf, "guc kesilince arka sokak da sondu");
            if (Yakin(15.3f)) Kontrol(metinRt.localScale.y > 0.9f, $"patlamadan once kelimeler tam boy ({metinRt.localScale.y:F2})");
            if (Yakin(15.5f)) Kontrol(metinRt.localScale.y < 0.5f && tup.gameObject.activeSelf, $"patlamada kelimeler cizgiye eziliyor (olcek y {metinRt.localScale.y:F3}), tup cizgisi acik ({tup.rectTransform.sizeDelta.x:F0}x{tup.rectTransform.sizeDelta.y:F0})");
            if (Yakin(15.42f)) Kontrol(sonParlaklik < 0.12f, $"finalde gri tam ekran parlama yok (ort {sonParlaklik:F3})");
            if (Yakin(15.75f)) Kontrol(!metinGrubuAcik() || metinRt.localScale.y < 0.05f, "kelimeler kapandi, geriye nokta kaldi");
        }
        if (t >= 11.0f && t <= 15.4f) Kontrol(bas == 0, $"t={t:F2}: kelime asamasinda menu basligi hala yok");
        if (t >= 16.4f) Kontrol(bas >= 1 && !AcilisGirisi.Calisiyor, $"t={t:F2}: menuye gecildi (baslik {bas}, giris artik 'Calisiyor' degil)");
    }

    static bool metinGrubuAcik() => Al<CanvasGroup>("metinGrubu").gameObject.activeSelf;

    static string Plain(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var o = new StringBuilder(); bool etiket = false;
        foreach (char c in s) { if (c == '<') etiket = true; else if (c == '>' && etiket) etiket = false; else if (!etiket) o.Append(c); }
        return o.ToString();
    }

    static float biterZaman = -1f;
    static void Son()
    {
        if (biterZaman < 0f) { Ciz("g_menu_son"); biterZaman = Time.time; return; }
        if (Time.time - biterZaman < 4.5f) return;
        Kontrol(AcilisGirisi.Tuval == null, "giris bitti, tuval kaldirildi");
        Kontrol(son5.Length >= 38 && son5.Length <= 47, $"son satir guc kesilince yarida kaldi ({son5.Length} harf): '{son5}'");
        var ms = MenuMuzigi();
        if (ms != null) Kontrol(ms.volume > 0.45f, $"menu muzigi sesi geri geldi ({ms.volume:F2})");
        int cb = 0;
        AcilisGirisi.Baslat(null, () => cb++);
        Kontrol(cb == 1 && AcilisGirisi.Tuval == null, "ikinci cagri girisi tekrar oynatmadi (bir oturumda bir kez)");
        Bitir(hata == 0 ? 0 : 1);
    }

    // video: her kare 30 fps (captureFramerate) JPEG olarak yazilir; giris bitince ~1.8 sn daha menu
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
