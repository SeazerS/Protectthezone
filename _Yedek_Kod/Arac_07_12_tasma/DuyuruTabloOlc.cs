using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (yalniz kopyada, ses kapali): 07.12 gece Fable B1 kapisi. Gorev / dalga kartinin brifing tablosu her dalganin gercek
// DALGA + HEDEF satirlari, uc YANKI satiri (kayit basliyor / onceki dalgadaki sen 9:59 238 isabet 12 bomba / kaybettigin deneme)
// ve BALTA satiriyla dolar; tablonun sag ucu tuval merkezine gore 16:9, 16:10, 5:4'te <= +410 olmali (Yanki karti +446'da).
// Iki harita, en genis bilesim her oranda karelenir. -dtOut <klasor> [-dil tr|en]
public static class DuyuruTabloOlc
{
    static string cikti;
    static int kare, hata, asama, asamaBas, alt;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float Sinir = 410f;
    static GameManager gm, oncekiGm;
    static Camera cam;
    static RenderTexture rt;
    static readonly (int w, int h, string ad)[] Oranlar = { (1920, 1080, "16x9"), (1920, 1200, "16x10"), (1280, 1024, "5x4") };
    static int oranNo;
    static string enGenisEk;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object F(object o, string ad) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, O); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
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

    public static void Run()
    {
        cikti = Arg("-dtOut") ?? "E:/ptz_out/duyuru_tablo";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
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
            if (kare == 1) { Time.captureFramerate = 30; asamaBas = kare; return; }
            Adimlar();
            if (kare > 6000) { L("ZAMAN ASIMI asama " + asama); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static int A => kare - asamaBas;
    static void Ilerle() { asama++; asamaBas = kare; alt = 0; oranNo = 0; }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
    }

    static void Boyut(int w, int h)
    {
        // sahne degisince kamera yeni: ayni boydaki dokuyu ona da bagla
        if (rt != null && rt.width == w && rt.height == h) { cam.targetTexture = rt; return; }
        cam.targetTexture = null;
        if (rt != null) Object.DestroyImmediate(rt);
        rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
    }

    static void Cek(string etiket)
    {
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare: " + etiket);
    }

    // GameManager.LoadStage'deki satirlarin aynisi (25.11 brifing tablosu)
    static string[] YankiSatirlari()
    {
        string sure = Dil.F("{0} KAYIT", "9:59");
        return new[]
        {
            "<color=#C4E0E8>" + Dil.T("BU DALGA KAYDEDİLİYOR  ·  SONRAKİ DALGADA YANINDA") + "</color>",
            "<color=#C4E0E8>" + Dil.F("ÖNCEKİ DALGADAKİ SEN YANINDA  ·  {0}", sure) + "  ·  " + Dil.F("{0} İSABET", 238) + "  ·  " + Dil.F("{0} BOMBA", 12) + "</color>",
            "<color=#DE4838>" + Dil.F("KAYBETTİĞİN DENEME KIRMIZI YANKI OLARAK YANINDA  ·  {0}", sure) + "</color>",
        };
    }

    // her dalga x her yanki satiri; en genis bilesim + sag uc
    static void Olc(string harita)
    {
        var o = Oranlar[oranNo];
        var kart = Object.FindObjectOfType<DuyuruKarti>(true);
        if (kart == null) { Kontrol(false, $"{harita} {o.ad}: DuyuruKarti yok"); return; }
        var hedefler = F(gm, "hedefler") as DalgaHedefleri;
        var ekDeger = (TextMeshProUGUI[])F(kart, "ekDeger");
        var tuval = (RectTransform)kart.GetComponentInParent<Canvas>().rootCanvas.transform;
        string baslikEt = Dil.F("GÖREV  ·  {0}", Dil.T(Zorluk.Simdiki.ad));
        string balta = Dil.T("BALTA") + "\t" + Dil.F("<color=#99C794>BİLENDİ  ·  %{0}</color>", 100);
        float enSag = float.MinValue, enSol = float.MaxValue, enKucukPunto = float.MaxValue;
        string enSagEk = "";
        int n = gm.Stages.Length, bilesim = 0;
        for (int i = 0; i < n; i++)
        {
            var stage = gm.Stages[i];
            string ad = string.IsNullOrEmpty(stage.asamaAdi) ? Dil.F("DALGA {0}", i + 1) : Dil.T(stage.asamaAdi);
            string dalga = Dil.T("DALGA") + "\t" + (i + 1) + " / " + n + "  ·  " + ad;
            string hedef = "";
            if (hedefler != null) { hedefler.DalgaKur(i); string h = hedefler.KartSatiri(); if (h.Length > 0) hedef = Dil.T("HEDEF") + "\t" + h; }
            foreach (var y in YankiSatirlari())
            {
                var ek = new StringBuilder(dalga).Append('\n').Append(Dil.T("YANKI")).Append('\t').Append(y);
                if (hedef.Length > 0) ek.Append('\n').Append(hedef);
                ek.Append('\n').Append(balta);
                kart.Goster(baslikEt, Dil.T(gm.gorevMetni), "", ek.ToString(), 6f, DuyuruKarti.Tur.Normal);
                bilesim++;
                float sag = float.MinValue, sol = float.MaxValue;
                foreach (var d in ekDeger)
                {
                    if (d == null || !d.gameObject.activeSelf) continue;
                    d.ForceMeshUpdate();
                    if (d.textInfo.characterCount == 0) continue;
                    var b = d.textBounds;
                    float x0 = tuval.InverseTransformPoint(d.transform.TransformPoint(b.min)).x, x1 = tuval.InverseTransformPoint(d.transform.TransformPoint(b.max)).x;
                    sag = Mathf.Max(sag, Mathf.Max(x0, x1)); sol = Mathf.Min(sol, Mathf.Min(x0, x1));
                    enKucukPunto = Mathf.Min(enKucukPunto, d.fontSize);
                }
                if (sag > enSag) { enSag = sag; enSagEk = ek.ToString(); }
                enSol = Mathf.Min(enSol, sol);
            }
        }
        enGenisEk = enSagEk;
        L($"{harita} {o.ad}: tuval {tuval.rect.width:F0}x{tuval.rect.height:F0}, {bilesim} bilesim, sag uc {enSag:F1}, sol uc {enSol:F1}, en kucuk deger puntosu {enKucukPunto:F1}");
        L($"  en genis: {enSagEk.Replace("\n", " | ").Replace("\t", " > ")}");
        // Yanki kartinin sol kenari (varsa; ilk dalgada kart kapali olabilir)
        foreach (var r in Object.FindObjectsOfType<RectTransform>(true).Where(r => r.name == "YankiPaneli"))
        {
            var k = new Vector3[4]; r.GetWorldCorners(k);
            L($"  YankiPaneli sol kenar {tuval.InverseTransformPoint(k[0]).x:F1} (etkin {r.gameObject.activeInHierarchy})");
        }
        Kontrol(enSag <= Sinir, $"{harita} {o.ad}: tablonun sag ucu {enSag:F1} <= +{Sinir}");
        Kontrol(enKucukPunto >= 21f * 0.72f - 0.01f, $"{harita} {o.ad}: deger puntosu tabanin ustunde ({enKucukPunto:F1} >= 15.1)");
    }

    // oran basina: boyutu kur, 4 kare bekle (CanvasScaler otursun), olc, en genisi goster, 30 kare sonra cek
    static bool Oranlar_(string harita, string onek)
    {
        if (oranNo >= Oranlar.Length) return true;
        var o = Oranlar[oranNo];
        int adim = alt++;
        if (adim == 0) { Boyut(o.w, o.h); return false; }
        if (adim < 4) return false;
        if (adim == 4)
        {
            Olc(harita);
            var kart = Object.FindObjectOfType<DuyuruKarti>(true);
            if (kart != null && !string.IsNullOrEmpty(enGenisEk))
                kart.Goster(Dil.F("GÖREV  ·  {0}", Dil.T(Zorluk.Simdiki.ad)), Dil.T(gm.gorevMetni), "", enGenisEk, 6f, DuyuruKarti.Tur.Normal);
            return false;
        }
        if (adim < 34) return false;
        Cek(onek + "_" + o.ad);
        oranNo++; alt = 0;
        return false;
    }

    static void Hazirla(string harita)
    {
        Bagla();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        L($"{harita}: dil {Dil.Aktif}, dalga {gm.Stages.Length}");
    }

    static void Adimlar()
    {
        if (GameManager.Instance == null) return;
        switch (asama)
        {
            case 0:
                if (A < 40) return;
                Hazirla("Karantina");
                Ilerle();
                break;
            case 1:
                if (A < 10) return;
                if (Oranlar_("Karantina", "k"))
                {
                    oncekiGm = GameManager.Instance;
                    GameManager.YeniOyunHazirla();
                    typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
                    SceneManager.LoadScene("SampleScene");
                    Ilerle();
                }
                break;
            case 2:
                if (GameManager.Instance == oncekiGm || A < 60) return;
                Hazirla("Sehir");
                Ilerle();
                break;
            case 3:
                if (A < 10) return;
                if (Oranlar_("Sehir", "s")) Bitir();
                break;
        }
    }
}
