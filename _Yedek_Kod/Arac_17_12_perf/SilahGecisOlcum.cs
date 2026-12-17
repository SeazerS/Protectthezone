using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali) 17.12 optimizasyon: silah degisiminin kare maliyeti nerede. Oyunda 3 tur, her turda her silaha
// gecis: butun (GameManager.SilahiAnindaDegistir) ve parca parca (her silahin SilahiBirak / SilahaGec, SetGorunurluk, SesKaldir) kronometre.
// -executeMethod SilahGecisOlcum.Run -sgoOut <klasor> [-sgoSahne <sahne>]
public static class SilahGecisOlcum
{
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static string cikti;
    static int kare, adimBas, bekleme = 60, tur, hedef, evre;
    static GameManager gm;
    static readonly StringBuilder sb = new StringBuilder();
    static int hata;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-sgoOut") ?? "E:/ptz_out/silah_gecis";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-sgoSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, lt) => { if (lt == LogType.Error || lt == LogType.Exception) { hata++; L("[" + lt + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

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

    static SilahTemel S(int i) => gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
    static double Olc(Action a) { var w = Stopwatch.StartNew(); a(); return w.Elapsed.TotalMilliseconds; }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 40) return;
            if (kare == 40)
            {
                gm = Object.FindObjectOfType<GameManager>();
                gm.StopAllCoroutines();
                Cagir(gm, "LoadStage", 0, 2f, false);
                gm.StopAllCoroutines();
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                adimBas = kare;
                L($"silahlar: {string.Join(", ", Enumerable.Range(0, gm.Weapons.Length).Select(i => $"{i} {(S(i) != null ? S(i).GetType().Name : "-")} ({gm.Weapons[i].GetComponentsInChildren<Renderer>(true).Length} renderer)"))}");
                return;
            }
            if (kare - adimBas < bekleme || SilahDegistirme.Suruyor) return;
            int n = gm.Weapons.Length;
            int h = (hedef + 1) % n;
            if (evre == 0)
            {
                // butun: oyundaki gibi
                double t = Olc(() => gm.SilahiAnindaDegistir(h));
                L($"tur {tur} -> {h} {S(h).GetType().Name}: SilahiAnindaDegistir {t:F2} ms");
                evre = 1; adimBas = kare; bekleme = 6; return;
            }
            // parca parca: ayni gecisi geri alip tekrarla (onceki silaha don, sonra hedefe)
            int once = hedef;
            for (int i = 0; i < n; i++) if (i != once) S(i).SilahiBirak();
            S(once).SilahaGec();
            var parca = new StringBuilder();
            for (int i = 0; i < n; i++)
            {
                if (i == h) continue;
                var s = S(i);
                parca.Append($" birak{i} {Olc(() => s.SilahiBirak()):F2}");
            }
            var sh = S(h);
            parca.Append($" | gec{h} {Olc(() => sh.SilahaGec()):F2}");
            var gor = typeof(SilahTemel).GetMethod("SetGorunurluk", O);
            parca.Append($" (ayrica gorunurluk {Olc(() => gor.Invoke(sh, new object[] { true })):F2}, kaldirma sesi {Olc(() => SilahDegistirme.SesKaldir(sh)):F2})");
            L($"tur {tur} -> {h} parca:{parca}");
            hedef = h; evre = 0; adimBas = kare; bekleme = 10;
            if (h == 0 && ++tur >= 3) { L("BITTI hata=" + hata); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.Exit(3); }
    }
}
