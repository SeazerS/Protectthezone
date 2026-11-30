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

// GECICI (kopyada, sessiz): 25.11 gorev karti brifing tablosu + kaybedip TEKRAR OYNA'da balta %50-60.
// 1) Karantina 1. dalga gorev karti: DALGA / YANKI / HEDEF satirlari, etiket sutunu sag kenarda hizali, degerler sol kenarda hizali,
//    ayni taban cizgisi, satirlar ust uste binmiyor, aciklamanin altinda, tablo ortada, zemin tabloyu kapliyor; 2. dalga karti.
// 2) balta %10 -> 3. dalgada kayip -> TEKRAR OYNA: %50-60 + kartta BALTA satiri; %80 -> dokunulmaz; kirik -> %50-60 secilebilir;
//    1. dalgada kayip (bastan) -> dolu.  -kbOut <klasor>
public static class KartBaltaTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm, oncekiGm;
    static Camera cam;
    static RenderTexture rt;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-kbOut") ?? "E:/ptz_out/kart_balta";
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
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { adimBas = kare; Kur(); Plan(); return; }
            if (kare < 40) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 600) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        if (rt == null) rt = new RenderTexture(1920, 1080, 24);
        // hedef doku kalıcı: çekimde geçici takılırsa tuval boyu değişir, harf harf çizilen başlık o karede silinir
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
    }

    // kartın zamanı ve başlık harflerinin görünürlüğü (batch'te kart gerçek saatle ilerler: kareler erken düşer)
    static int KartDurum(string ad)
    {
        var k = Kart;
        if (k == null) return -1;
        var b = Alan<TextMeshProUGUI>(k, "baslik");
        var ti = b.textInfo;
        int gorunen = 0, opak = 0;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            gorunen++;
            var c = ti.meshInfo[ci.materialReferenceIndex].colors32;
            if (ci.vertexIndex < c.Length && c[ci.vertexIndex].a > 200) opak++;
        }
        L($"  kart {ad}: t {Alan<float>(k, "t"):F2} / {Alan<float>(k, "sure"):F2}, baslik '{b.text}' harf {gorunen}, opak {opak}, renk a {b.color.a:F2}, grup a {k.GetComponent<CanvasGroup>().alpha:F2}, unscaledDt {Time.unscaledDeltaTime * 1000f:F1} ms");
        return gorunen - opak;
    }

    // kartı oturmuş hâline getir (t = 2 sn) ve çiz: kare sonu görünüşü
    static void KartiOturt()
    {
        var k = Kart;
        if (k == null) return;
        typeof(DuyuruKarti).GetField("t", O).SetValue(k, 2.2f);
        typeof(DuyuruKarti).GetMethod("Ciz", O).Invoke(k, null);
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        KartDurum(ad + " once");
        Canvas.ForceUpdateCanvases();
        int eksik = KartDurum(ad + " ForceUpdateCanvases sonrasi");
        if (ad.EndsWith("_oturmus")) Kontrol(eksik == 0, ad + ": oturmus kartta basligin butun harfleri gorunur (eksik " + eksik + ")");
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static DuyuruKarti Kart => Object.FindObjectOfType<DuyuruKarti>();
    static T Alan<T>(object o, string ad) => (T)o.GetType().GetField(ad, O).GetValue(o);

    // yazının kart içindeki görünen sınırları (yerel konum + metin sınırı)
    static Rect Sinir(TMP_Text t)
    {
        t.ForceMeshUpdate();
        var b = t.textBounds;
        Vector2 p = t.rectTransform.localPosition;
        return Rect.MinMaxRect(p.x + b.min.x, p.y + b.min.y, p.x + b.max.x, p.y + b.max.y);
    }

    static float Taban(TMP_Text t)
    {
        t.ForceMeshUpdate();
        return t.rectTransform.localPosition.y + (t.textInfo.lineCount > 0 ? t.textInfo.lineInfo[0].baseline : 0f);
    }

    static void TabloyuDenetle(string ad, string[] beklenen)
    {
        var k = Kart;
        Kontrol(k != null && k.Acik, ad + ": kart acik");
        if (k == null) return;
        string ek = k.EkMetni ?? "";
        L(ad + " ek: " + ek.Replace("\n", " | ").Replace("\t", " > "));
        foreach (var b in beklenen) Kontrol(ek.Contains(b), ad + ": satir '" + b.Replace("\t", " > ") + "'");
        int n = Alan<int>(k, "satirSayisi");
        var et = Alan<TextMeshProUGUI[]>(k, "ekEtiket");
        var de = Alan<TextMeshProUGUI[]>(k, "ekDeger");
        var alt = Alan<TextMeshProUGUI>(k, "alt");
        var zemin = Alan<Image>(k, "zemin");
        Kontrol(n == ek.Split('\n').Length, ad + ": satir sayisi " + n);
        if (n == 0) return;
        var sag = new List<float>(); var sol = new List<float>(); var tabanFark = new List<float>();
        float minX = float.MaxValue, maxX = float.MinValue;
        Rect? onceki = null;
        bool binme = false;
        for (int i = 0; i < n; i++)
        {
            Rect e = Sinir(et[i]), d = Sinir(de[i]);
            sag.Add(e.xMax); sol.Add(d.xMin);
            tabanFark.Add(Mathf.Abs(Taban(et[i]) - Taban(de[i])));
            minX = Mathf.Min(minX, e.xMin); maxX = Mathf.Max(maxX, d.xMax);
            Rect satir = Rect.MinMaxRect(Mathf.Min(e.xMin, d.xMin), Mathf.Min(e.yMin, d.yMin), Mathf.Max(e.xMax, d.xMax), Mathf.Max(e.yMax, d.yMax));
            if (onceki.HasValue && onceki.Value.yMin < satir.yMax + 2f) binme = true;
            L($"  satir {i}: etiket '{et[i].text}' x {e.xMin:F0}..{e.xMax:F0} | deger x {d.xMin:F0}..{d.xMax:F0} y {satir.yMin:F0}..{satir.yMax:F0}");
            onceki = satir;
        }
        Kontrol(sag.Max() - sag.Min() < 1.5f, ad + $": etiket sutunu sag kenarda hizali (fark {sag.Max() - sag.Min():F1})");
        Kontrol(sol.Max() - sol.Min() < 1.5f, ad + $": deger sutunu sol kenarda hizali (fark {sol.Max() - sol.Min():F1})");
        Kontrol(sol.Min() - sag.Max() > 10f, ad + $": sutun arasi {sol.Min() - sag.Max():F0}");
        Kontrol(tabanFark.Max() < 1.5f, ad + $": etiket ve deger ayni taban cizgisinde (en buyuk fark {tabanFark.Max():F1})");
        Kontrol(!binme, ad + ": satirlar ust uste binmiyor");
        Kontrol(Mathf.Abs((minX + maxX) * 0.5f) < 3f, ad + $": tablo ortada (merkez {(minX + maxX) * 0.5f:F1}, genislik {maxX - minX:F0})");
        Kontrol(maxX - minX < 1400f, ad + ": tablo ekrana sigiyor");
        Rect ilk = Rect.MinMaxRect(Mathf.Min(Sinir(et[0]).xMin, Sinir(de[0]).xMin), Mathf.Min(Sinir(et[0]).yMin, Sinir(de[0]).yMin), 0f, Mathf.Max(Sinir(et[0]).yMax, Sinir(de[0]).yMax));
        if (alt.text.Length > 0) Kontrol(Sinir(alt).yMin > ilk.yMax + 4f, ad + $": aciklama tablonun ustunde (aciklama alt {Sinir(alt).yMin:F0}, ilk satir ust {ilk.yMax:F0})");
        var z = zemin.rectTransform;
        float zAlt = z.localPosition.y - z.rect.height * 0.5f;
        Kontrol(zAlt < onceki.Value.yMin - 10f, ad + $": zemin tabloyu kapliyor (zemin alt {zAlt:F0}, son satir alt {onceki.Value.yMin:F0}); kart Alt {k.Alt:F0}");
    }

    static Balta Bal => gm.Balta;
    static float Can => Bal.Can;
    static void CanYaz(float v) => typeof(Balta).GetField("can", O).SetValue(Bal, v);

    // dalgada kaybet: gerçek GameOver (kayıp sahnesi + bitiş kartı), kart açılınca TEKRAR OYNA
    static void Kaybet(int dalga, float baltaCani, string ad)
    {
        Sonra(5, () =>
        {
            typeof(GameManager).GetField("savedStageIndex", SO).SetValue(null, dalga);
            typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, dalga);
            CanYaz(baltaCani);
            L($"{ad}: dalga {dalga + 1}, balta {Can:F1} -> GameOver");
            Cagir(gm, "GameOver");
        });
        Kosulla(30, () => Time.timeScale == 0f, () =>
        {
            L($"{ad}: bitis karti (timeScale {Time.timeScale}) -> TEKRAR OYNA");
            oncekiGm = gm;
            gm.RestartGame();
        });
        Kosulla(20, () => GameManager.Instance != null && GameManager.Instance != oncekiGm, () => { });
        Sonra(40, () => { Kur(); });
    }

    static void Plan()
    {
        // ---- 1. dalga görev kartı
        Sonra(40, () =>
        {
            TabloyuDenetle("gorev", new[] { "DALGA\t1 / ", "YANKI\t", "HEDEF\t", "8 KAFA VURUŞU" });
            var k = Kart;
            Kontrol(k != null && !k.EkMetni.Contains("BALTA\t"), "yeni oyunda BALTA satiri yok");
            Kontrol(k != null && !k.EkMetni.Contains("#6FE3FF"), "neon mavi yanki rengi gitti");
            Cek("01_gorev_karti"); KartiOturt(); Cek("01_gorev_karti_oturmus");
        });
        // ---- 2. dalga kartı (görev değil)
        Sonra(10, () =>
        {
            typeof(GameManager).GetMethod("LoadStage", O).Invoke(gm, new object[] { 1, 3f, true });
        });
        Sonra(40, () =>
        {
            TabloyuDenetle("dalga2", new[] { "HEDEF\t" });
            Kontrol(!Kart.EkMetni.Contains("DALGA\t"), "dalga 2 kartinda DALGA satiri yok (etikette)");
            Cek("02_dalga2_karti"); KartiOturt(); Cek("02_dalga2_karti_oturmus");
        });

        // ---- kaybedip TEKRAR OYNA: %10 -> %50-60
        Kaybet(2, 10f, "yipranmis");
        Sonra(1, () =>
        {
            Kontrol(Can >= 49.9f && Can <= 60.1f, $"yipranmis balta (%10) tekrar oynada %50-60: {Can:F1}");
            Kontrol(!Bal.Kirik, "balta kirik degil");
            TabloyuDenetle("tekrar", new[] { "DALGA\t3 / ", "BALTA\t", "BİLENDİ" });
            Kontrol(Kart.EkMetni.Contains("%" + Mathf.RoundToInt(Can)), "kartta yazan yuzde baltanin cani ile ayni");
        });
        Sonra(25, () => { Cek("03_tekrar_karti"); KartiOturt(); Cek("03_tekrar_karti_oturmus"); });

        // ---- %80 -> dokunulmaz
        Kaybet(2, 80f, "saglam");
        Sonra(1, () =>
        {
            Kontrol(Mathf.Abs(Can - 80f) < 0.01f, $"saglam balta (%80) aynen kaldi: {Can:F1}");
            Kontrol(!Kart.EkMetni.Contains("BALTA\t"), "saglam baltada kartta BALTA satiri yok");
        });

        // ---- kırık -> %50-60, seçilebilir
        Kaybet(2, 0f, "kirik");
        Sonra(1, () =>
        {
            Kontrol(Can >= 49.9f && Can <= 60.1f && !Bal.Kirik, $"kirik balta tekrar oynada %50-60 ve secilebilir: {Can:F1}, kirik {Bal.Kirik}");
            int yuva = Array.FindIndex(gm.Weapons, w => w != null && w.GetComponent<Balta>() != null);
            bool kirikMi = (bool)Cagir(gm, "KirikBaltaMi", yuva);
            Kontrol(yuva >= 0 && !kirikMi, "silah yuvasinda balta kirik sayilmiyor (yuva " + yuva + ")");
            Kontrol(Kart.EkMetni.Contains("BALTA\t"), "kirik baltada kartta BALTA satiri");
        });
        Sonra(25, () => { Cek("04_kirik_bilendi"); KartiOturt(); Cek("04_kirik_bilendi_oturmus"); });

        // ---- 1. dalgada kayıp: baştan, balta dolu
        Kaybet(0, 10f, "bastan");
        Sonra(1, () =>
        {
            Kontrol(Mathf.Abs(Can - Bal.azamiCan) < 0.01f, $"1. dalgada kaybedip bastan: balta dolu {Can:F1}");
            Kontrol(!Kart.EkMetni.Contains("BALTA\t") && Kart.EkMetni.Contains("DALGA\t1 / "), "bastan kartinda DALGA 1, BALTA satiri yok");
        });
    }
}
