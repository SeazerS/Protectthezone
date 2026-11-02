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

// GECICI (sadece kopyada, ses kapali): sarjor degistirirken silaha tekrar gecince kilitleniyor mu, magnum erken ates sarjoru yutuyor mu
// -skOut <dosya> [-skSahne <yol>]
public static class SilahKilitTest
{
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    static string cikti;
    static readonly StringBuilder sb = new StringBuilder();
    static int kare;
    static GameManager gm;
    static int adim;
    static float adimBas;
    static int durum;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[t{Time.time:F2}] {s}"); File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false)); }

    static object Al(object o, string ad) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, Ozel); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
    static object Cagir(object o, string ad, params object[] p)
    {
        var t = o.GetType(); MethodInfo m = null;
        while (t != null && m == null) { m = t.GetMethod(ad, Ozel); t = t.BaseType; }
        return m.Invoke(o, p);
    }

    public static void Run()
    {
        cikti = Arg("-skOut") ?? "X:/silah_kilit.txt";
        string sahne = Arg("-skSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        // giris oynamasin
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, tur) => { if (tur == LogType.Error || tur == LogType.Exception) L($"[{tur}] {m}\n{st}"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static SilahTemel S(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static string Durum(SilahTemel s)
    {
        var st = s.Animatorum.GetCurrentAnimatorStateInfo(0);
        string ad = st.IsName("MermiDegistirme") ? "MermiDegistirme" : st.IsName("AtesEt") ? "AtesEt" : st.shortNameHash.ToString();
        return $"{s.GetType().Name}: atesEdebilir {s.atesEdebilirMi} sarjor {Al(s, "kalanMermi")} yedek {s.YedekMermi} durum {ad} norm {st.normalizedTime:F2} gecis {s.Animatorum.IsInTransition(0)} aktif {s.silahAktif}";
    }

    static void Ates(SilahTemel s)
    {
        if (!s.atesEdebilirMi || (int)Al(s, "kalanMermi") <= 0) { L("  ates edilemedi: " + Durum(s)); return; }
        s.AtesEt();
        s.SarjorDoldurupYazdırma("NormalYaz");
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
    }

    static void Gec(int yeni) { adim = yeni; adimBas = Time.time; durum = 0; }
    static float T => Time.time - adimBas;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (gm == null)
            {
                if (kare < 40 || GameManager.Instance == null) return;
                gm = GameManager.Instance;
                foreach (var w in gm.Weapons) foreach (var an in w.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                L("basladi");
                Gec(1);
                return;
            }
            // zombiler karismasin
            foreach (var d in Dusman.Hepsi.ToList()) if (d != null && !d.OlduMu) Object.Destroy(d.gameObject);

            switch (adim)
            {
                // A: kontrol - normal sarjor degistirme
                case 1: Durumlu("A kontrol (AK, R, bekle)", 0, -1, -1f, 2); break;
                // B: ayni silahin tusu (1) sarjor degisirken
                case 2: Durumlu("B ayni tus (AK, R, 0.3 sn sonra 1)", 0, 0, 0.3f, 3); break;
                // C: baska silaha gec, geri don
                case 3: Durumlu("C gec-don (AK, R, 0.3 sn 2, 0.5 sn 1)", 0, 1, 0.3f, 4); break;
                // D: pompali ayni
                case 4: Durumlu("D gec-don (Pompali, R, 0.4 sn 1, 0.6 sn 2)", 1, 0, 0.4f, 5); break;
                // E: magnum erken ates
                case 5: MagnumErken(6); break;
                // F: sniper gec-don
                case 6: Durumlu("F gec-don (Sniper, R, 0.5 sn 1, 0.8 sn 4)", 3, 0, 0.5f, 7); break;
                default:
                    L("BITTI");
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                    break;
            }
        }
        catch (Exception e) { L("TEST HATASI " + e); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
    }

    // silahi sec, 3 atis, R; araSilah >= 0 ise araZaman'da ona gec, araZaman+0.2'de geri (araSilah == silah ise ayni tus)
    static void Durumlu(string ad, int silah, int araSilah, float araZaman, int sonraki)
    {
        var s = S(silah);
        if (durum == 0) { L("== " + ad); Cagir(gm, "WeaponsChanged", silah); durum = 1; return; }
        if (durum == 1 && T > 0.8f) { for (int i = 0; i < 3; i++) { Ates(s); } L("  3 atis sonra: " + Durum(s)); durum = 2; return; }
        if (durum == 2 && T > 2.6f)
        {
            if (!s.atesEdebilirMi) { L("  atis animasyonu bitmedi: " + Durum(s)); }
            Cagir(s, "SarjorDegistirBaslat"); L("  R: " + Durum(s)); adimBas = Time.time; durum = 3; return;
        }
        if (durum == 3 && araSilah >= 0 && T >= araZaman)
        {
            Cagir(gm, "WeaponsChanged", araSilah); L($"  -> silah {araSilah + 1}: " + Durum(s));
            durum = araSilah == silah ? 5 : 4; return;
        }
        if (durum == 4 && T >= araZaman + 0.2f) { Cagir(gm, "WeaponsChanged", silah); L($"  -> geri silah {silah + 1}: " + Durum(s)); durum = 5; return; }
        if ((durum == 3 && araSilah < 0) || durum == 5)
        {
            if (T >= 6f)
            {
                L("  6 sn sonra: " + Durum(s));
                bool tamam = s.atesEdebilirMi && (int)Al(s, "kalanMermi") > 0;
                L(tamam ? "  SONUC: tamam" : "  SONUC: !!! SILAH KILITLI / SARJOR DOLMADI");
                Ates(s);
                L("  ates denemesi sonrasi: " + Durum(s));
                Gec(sonraki);
            }
        }
    }

    static void MagnumErken(int sonraki)
    {
        var s = S(2);
        if (durum == 0) { L("== E magnum: 4 atis, R, 1.2 sn'de ates"); Cagir(gm, "WeaponsChanged", 2); durum = 1; return; }
        if (durum == 1 && T > 0.8f) { Ates(s); durum = 2; return; }
        if (durum == 2 && T > 2.0f) { Ates(s); durum = 3; return; }
        if (durum == 3 && T > 3.2f) { Ates(s); durum = 4; return; }
        if (durum == 4 && T > 4.4f) { Ates(s); L("  4 atis sonra: " + Durum(s)); durum = 5; return; }
        if (durum == 5 && T > 5.8f) { Cagir(s, "SarjorDegistirBaslat"); L("  R: " + Durum(s)); adimBas = Time.time; durum = 6; return; }
        if (durum == 6)
        {
            if (Mathf.Abs(T % 0.2f) < 0.034f) L($"  +{T:F2}: " + Durum(s));
            if (T >= 1.2f) { L("  1.2 sn: " + Durum(s)); Ates(s); L("  ates sonrasi: " + Durum(s)); durum = 7; }
            return;
        }
        if (durum == 7 && T >= 5f)
        {
            L("  5 sn sonra: " + Durum(s));
            int sarjor = (int)Al(s, "kalanMermi");
            L(sarjor >= 5 ? "  SONUC: sarjor doldu" : "  SONUC: !!! erken ates sarjoru yuttu (sarjor " + sarjor + ")");
            Gec(sonraki);
        }
    }
}
