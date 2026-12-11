using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// GECICI (sadece kopyada, ses kapali): 01.12 GirisArayuzu.Vurgu denetimi. (1) uzun boss sozu tuval genisliginin %80'ine sigar (kenarlardan kesilmez),
// (2) sonra gelen kisa vurgu yine tam boyutta cikar (kucultme onceki sozden kalmaz), (3) cok dar tuvalde alt sinir 30 pt'te durur, bos soz sorun cikarmaz.
// Tuval genisligi ScaleFactor ile 1920 / 1440 / 1280 / 1100'e getirilir. -vgOut <klasor>
public static class VurguTest
{
    static string cikti;
    static int kare, hata, tamam;
    static readonly StringBuilder sb = new StringBuilder();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (ok) tamam++; else hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-vgOut") ?? "E:/ptz_out/vurgu";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static object Al(object o, string ad)
    {
        var t = o.GetType();
        var f = t.GetField(ad, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return f != null ? f.GetValue(o) : null;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare < 3) return;
            Sina();
            L($"BITTI hata={hata} tamam={tamam}");
            EditorApplication.Exit(hata > 0 ? 1 : 0);
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.Exit(3); }
    }

    static void Sina()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        Kontrol(font != null, "TMP varsayilan yazi tipi var");
        var ar = new GirisArayuzu(font);
        var olcek = ar.tuval.GetComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        var yazi = Al(ar, "vurguYazi");
        var tmp = (TextMeshProUGUI)Al(yazi, "y");
        var kok = (RectTransform)ar.tuval.transform;
        const string BOSS = "KARANTİNA BİTTİ... İNFAZ BAŞLIYOR.", KISA = "ONLAR DURMUYOR.", COK = "BU CÜMLE ÇOK ÇOK UZUN BİR BOSS SÖZÜ OLARAK YAZILDI VE EKRANA ASLA SIĞMAZ.";
        float taban = -1f;

        foreach (int tuvalGen in new[] { 1920, 1440, 1280, 1100 })
        {
            olcek.scaleFactor = Screen.width / (float)tuvalGen;
            Canvas.ForceUpdateCanvases();
            float cg = kok.rect.width;
            Kontrol(Mathf.Abs(cg - tuvalGen) < 2f, $"[{tuvalGen}] tuval genisligi {cg:F0}");

            ar.Vurgu(KISA, 2f, 4f);
            if (taban < 0f) taban = tmp.fontSize;
            float w1 = Genislik(tmp);
            Kontrol(w1 <= cg * 0.8f * 1.02f, $"[{tuvalGen}] kisa soz sigdi: {w1:F0} <= {cg * 0.8f:F0} (font {tmp.fontSize:F1})");

            ar.Vurgu(BOSS, 2f, 6f);
            float w2 = Genislik(tmp);
            bool kucuk = tmp.fontSize < taban - 0.5f;
            Kontrol(w2 <= cg * 0.8f * 1.06f, $"[{tuvalGen}] boss sozu sigdi: {w2:F0} <= {cg * 0.8f:F0} (font {tmp.fontSize:F1}{(kucuk ? ", kuculdu" : "")})");

            ar.Vurgu(KISA, 2f, 4f);
            Kontrol(Mathf.Abs(tmp.fontSize - taban) < 0.01f, $"[{tuvalGen}] sonraki kisa soz tam boyutta: font {tmp.fontSize:F1} (taban {taban:F1})");
            float w3 = Genislik(tmp);
            Kontrol(Mathf.Abs(w3 - w1) < 2f, $"[{tuvalGen}] kisa soz ayni genislikte geri geldi: {w3:F0} (ilk {w1:F0})");

            ar.Vurgu(COK, 2f, 6f);
            Kontrol(tmp.fontSize >= 29.5f, $"[{tuvalGen}] cok uzun soz alt sinirda: font {tmp.fontSize:F1}");

            ar.Vurgu(null, -1f, 1f);
            ar.Vurgu(KISA, 2f, 4f);
            Kontrol(Mathf.Abs(tmp.fontSize - taban) < 0.01f, $"[{tuvalGen}] bos sozden sonra kisa soz tam boyutta: font {tmp.fontSize:F1}");
        }

        // 07.12: DevAd (boss adi karti) - Ingilizce "THE EXECUTIONER" sigar, sonra gelen kisa ad tam boyuta doner
        var devYazi = Al(ar, "devAd");
        var dtmp = (TextMeshProUGUI)Al(devYazi, "y");
        float devTaban = -1f;
        foreach (int tuvalGen in new[] { 1920, 1440, 1280, 1100 })
        {
            olcek.scaleFactor = Screen.width / (float)tuvalGen;
            Canvas.ForceUpdateCanvases();
            float cg = kok.rect.width;
            ar.DevAd("FINAL WAVE", "CELLAT", "UNVAN", 1.5f, 5f);
            if (devTaban < 0f) devTaban = dtmp.fontSize;
            float k1 = Genislik(dtmp);
            Kontrol(k1 <= cg * 0.8f * 1.02f, $"[{tuvalGen}] DevAd CELLAT sigdi: {k1:F0} <= {cg * 0.8f:F0} (font {dtmp.fontSize:F1})");
            ar.DevAd("FINAL WAVE", "THE EXECUTIONER", "UNVAN", 1.5f, 5f);
            float k2 = Genislik(dtmp);
            Kontrol(k2 <= cg * 0.8f * 1.03f && k2 > 0f, $"[{tuvalGen}] DevAd THE EXECUTIONER sigdi: {k2:F0} <= {cg * 0.8f:F0} (font {dtmp.fontSize:F1})");
            ar.DevAd("FINAL WAVE", "CELLAT", "UNVAN", 1.5f, 5f);
            bool sigarsaTam = k1 <= cg * 0.8f;
            Kontrol(!sigarsaTam || Mathf.Abs(dtmp.fontSize - devTaban) < 0.01f, $"[{tuvalGen}] DevAd kisa ad tam boyuta dondu: font {dtmp.fontSize:F1} (taban {devTaban:F1})");
            ar.DevAd(null, null, null, -1f, 1f);
        }
    }

    // Harfli.Genislik(-1) ile ayni olcu: son gorunur harfin sag ucu x2 (merkezli yazi)
    static float Genislik(TextMeshProUGUI t)
    {
        t.ForceMeshUpdate();
        var ti = t.textInfo;
        float x = 0f;
        for (int i = 0; i < ti.characterCount; i++) if (ti.characterInfo[i].isVisible) x = ti.characterInfo[i].topRight.x;
        return x * 2f;
    }
}
