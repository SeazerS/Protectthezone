using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada, ses kapali): 23.11 aksam balta asinmasi zorluga gore (Zorluk.baltaAsinma). -baOut <klasor>
// 1) duzenleme modunda tablo: KOLAY / ORTA 1.0, ZOR 0.75, KABUS 0.65; ani kirilma ZOR 1.0, KABUS 1.2
// 2) oyunda (Karantina): her seviyede Balta.Asin(hafif) ve Asin(agir) cagrilir, can farki beklenen carpanla karsilastirilir, kirilana kadar isabet sayisi
public static class BaltaAsinmaTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-baOut") ?? "E:/ptz_out/balta_asinma_23_11";
        Directory.CreateDirectory(cikti);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        // KABUS kilidi: ZOR zaferi
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Zor", 1);

        var beklenen = new[] { (Zorluk.Seviye.Kolay, 1f, 0.6f), (Zorluk.Seviye.Orta, 1f, 1f), (Zorluk.Seviye.Zor, 0.75f, 1f), (Zorluk.Seviye.Kabus, 0.65f, 1.2f) };
        foreach (var (s, asinma, kirilma) in beklenen)
        {
            var z = Zorluk.Al(s);
            Kontrol(Mathf.Approximately(z.baltaAsinma, asinma) && Mathf.Approximately(z.baltaKirilma, kirilma),
                    $"{z.ad}: balta hasar x{z.balta}, asinma x{z.baltaAsinma} (beklenen {asinma}), ani kirilma x{z.baltaKirilma} (beklenen {kirilma})");
        }

        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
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
            if (kare < 50) return;
            Oyunda();
            Bitir();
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

    static void Oyunda()
    {
        var gm = GameManager.Instance;
        Kontrol(gm != null, "GameManager var");
        if (gm == null) return;
        var balta = gm.Balta;
        if (balta == null) balta = UnityEngine.Object.FindObjectOfType<Balta>(true);
        Kontrol(balta != null, "Balta var");
        if (balta == null) return;
        var canAlani = typeof(Balta).GetField("can", O);
        var asin = typeof(Balta).GetMethod("Asin", O);
        // ani kirilma sansini kapat: olcum deterministik
        float eskiSans = balta.kirilmaSansi;
        balta.kirilmaSansi = 0f;
        foreach (var s in new[] { Zorluk.Seviye.Orta, Zorluk.Seviye.Zor, Zorluk.Seviye.Kabus })
        {
            Zorluk.Secili = s;
            Zorluk.Yenile();
            var z = Zorluk.Simdiki;
            Kontrol(z.ad == Zorluk.Al(s).ad, $"seviye uygulandi: {z.ad}");
            canAlani.SetValue(balta, balta.azamiCan);
            float once = balta.Can;
            asin.Invoke(balta, new object[] { balta.hafifAsinma, false });
            float hafif = once - balta.Can;
            float o2 = balta.Can;
            asin.Invoke(balta, new object[] { balta.agirAsinma, true });
            float agir = o2 - balta.Can;
            float bh = balta.hafifAsinma * z.baltaAsinma, ba = balta.agirAsinma * z.baltaAsinma;
            Kontrol(Mathf.Abs(hafif - bh) < 0.01f && Mathf.Abs(agir - ba) < 0.01f,
                    $"{z.ad}: hafif isabet -{hafif:F2} (beklenen {bh:F2}), agir -{agir:F2} (beklenen {ba:F2}); kirilana kadar ~{Mathf.FloorToInt(balta.azamiCan / bh)} sol / {Mathf.FloorToInt(balta.azamiCan / ba)} sag tik");
            // sifira kadar say
            canAlani.SetValue(balta, balta.azamiCan);
            int n = 0;
            while (!balta.Kirik && n < 500) { asin.Invoke(balta, new object[] { balta.hafifAsinma, false }); n++; }
            L($"{z.ad}: hafif isabetle kirilma {n} vurusta (ani kirilma kapali)");
        }
        balta.kirilmaSansi = eskiSans;
        canAlani.SetValue(balta, balta.azamiCan);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        Zorluk.Yenile();
    }
}
