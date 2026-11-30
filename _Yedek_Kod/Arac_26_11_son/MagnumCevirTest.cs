using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 26.11 magnum inceleme cevirme sesi. Kutuphanede magnum_cevir (1.0-1.3 sn), inceleme basinda cevirme anina
// (0.4 sn) kadar calmaz, 0.38-0.5 sn arasinda kaynaga verilir, yakalama horozu ~1.3 sn'de; ikinci inceleme yarida kesilir (hata yok).
// Kopyada ses kapali: isPlaying degil klip atamasi olculur.  -mcOut <klasor>
public static class MagnumCevirTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static bool olc;
    static float cevirT = -1f, horozT = -1f;
    static readonly HashSet<int> gorulen = new HashSet<int>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    public static void Run()
    {
        cikti = Arg("-mcOut") ?? "E:/ptz_out/magnum_cevir";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).SetValue(null, true);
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
            if (olc) Olc();
            if (kare == 60) { adimBas = kare; Kur(); return; }
            if (kare < 60) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 4000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Olc()
    {
        if (!SilahInceleme.Suruyor) return;
        float zt = SilahInceleme.Instance.Zaman;
        foreach (var a in Object.FindObjectsOfType<AudioSource>())
        {
            if (a.clip == null || gorulen.Contains(a.GetInstanceID() ^ a.clip.GetInstanceID())) continue;
            if (a.clip.name == "magnum_cevir" && cevirT < 0f) { cevirT = zt; gorulen.Add(a.GetInstanceID() ^ a.clip.GetInstanceID()); }
            if (a.clip.name == "magnum_horoz" && horozT < 0f && zt > 1f) { horozT = zt; gorulen.Add(a.GetInstanceID() ^ a.clip.GetInstanceID()); }
        }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        var k = SesKutuphanesi.Al();
        Kontrol(k != null && k.magnumCevir != null && k.magnumCevir.length > 1f && k.magnumCevir.length < 1.3f,
                "kutuphanede magnumCevir: " + (k != null && k.magnumCevir != null ? k.magnumCevir.name + " " + k.magnumCevir.length.ToString("F2") + " sn" : "-"));
        int yuva = Array.FindIndex(gm.Weapons, w => w != null && w.GetComponent<Magnum>() != null);
        Kontrol(yuva >= 0, "magnum yuvasi " + yuva);
        Sonra(5, () => gm.SilahiAnindaDegistir(yuva));
        Sonra(40, () => { Kontrol(SilahInceleme.Instance.Baslat(), "magnum incelemesi basladi"); olc = true; });
        Sonra(110, () =>
        {
            Kontrol(!SilahInceleme.Suruyor, "inceleme bitti (2.65 sn)");
            Kontrol(cevirT >= 0.38f && cevirT <= 0.5f, $"magnum_cevir cevirme baslarken verildi (t {cevirT:F2}, cevirme 0.40)");
            Kontrol(horozT >= 1.25f && horozT <= 1.4f, $"yakalama horozu (t {horozT:F2}, beklenen 1.30)");
            cevirT = horozT = -1f;
        });
        // yarıda kesme: çevirme sürerken iptal, hata yok, inceleme biter
        Sonra(10, () => SilahInceleme.Instance.Baslat());
        Sonra(20, () => { L($"iptal ani t {SilahInceleme.Instance.Zaman:F2}, cevir sesi verildi {cevirT >= 0f}"); SilahInceleme.Instance.Iptal(); });
        Sonra(15, () => Kontrol(!SilahInceleme.Suruyor, "yarida kesilen inceleme bitti, hata yok"));
    }
}
