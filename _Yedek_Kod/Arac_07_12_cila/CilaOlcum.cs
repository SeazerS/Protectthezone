using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (yalniz kopyada, ses kapali): 07-08.12 cila turu, Fable kapilari (08.12 kararlariyla).
// Menu (U1): kilitli KABUS: kilit ile ilk harf arasi >= 6, son harf <= dugme - 13, EN punto >= 17.5, TR 22; kilitsizler 22 punto + kenar 0, 4 oran.
// Oyun: U2 etiket tavani 290 (boss solda / ortada / sagda, omur boyu), U3 mola karnesi kart acikken gizli, U4 varil isaretleri (nisan dali),
// U5 EN ipucu ciftleri ayni satirda (yalniz EN), U6 yildiz buyumesi 30 / 120 fps, F1 sarjor / kutu titresimi, F2 patlama gorus acisi,
// F3 pompali coklu oldurme duraklamasi (08.12 GERI ALINDI: artik yavaslama YOK beklenir), F4 dalga sonu agir cekim + ESC,
// F5 boss sarsintisi dinlenme degeri, F3F4 coklu oldurme dalgayi bitirir (ara dalga: yalniz F4 / son dalga + zafer).
// CilaOlcum.Menu / CilaOlcum.Oyun / CilaOlcum.Sehir (yalniz U2)   -coOut <klasor> [-dil tr|en]
public static class CilaOlcum
{
    static string cikti;
    static int kare, hata, tamam, bekle, jpg;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
    static readonly (int w, int h, string ad)[] Oranlar = { (1920, 1080, "16x9"), (2560, 1080, "21x9"), (1920, 1200, "16x10"), (1280, 1024, "5x4") };
    static readonly Stack<IEnumerator> yigin = new Stack<IEnumerator>();
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static int rw, rh;
    static bool bitti;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.unscaledTime:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (ok) tamam++; else hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad)
    {
        var f = Alan(o.GetType(), ad);
        if (f != null) return (T)f.GetValue(o);
        var p = o.GetType().GetProperty(ad, O);
        if (p != null) return (T)p.GetValue(o);
        throw new Exception("alan yok " + ad);
    }
    static void Yaz(object o, string ad, object v)
    {
        var f = Alan(o.GetType(), ad);
        if (f != null) { f.SetValue(o, v); return; }
        var p = o.GetType().GetProperty(ad, O);
        if (p != null && p.CanWrite) { p.SetValue(o, v); return; }
        throw new Exception("alan yok " + ad);
    }
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O | BindingFlags.DeclaredOnly).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }
    static string F2(float f) => f.ToString("F3", IC);

    // ---------------------------------------------------------------- giris noktalari
    public static void Menu() => Basla("Assets/Scenes/AnaMenu.unity", MenuAkis());
    public static void Oyun() => Basla("Assets/Scenes/KarantinaSokagi.unity", OyunAkis());
    public static void Sehir() => Basla("Assets/Scenes/SampleScene.unity", SehirAkis());

    static void Basla(string sahne, IEnumerator akis)
    {
        cikti = Arg("-coOut") ?? "E:/ptz_out/cila_olcum";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PrefsSakla();
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO)?.SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + (st ?? "").Split('\n').FirstOrDefault()); } };
        yigin.Push(akis);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || bitti) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare > 40000) { L("ZAMAN ASIMI"); Bitir(); return; }
            IzinIzle();
            if (yavasTik) { YavasIzle(); KayipIzle(); }
            if (bekle > 0) { bekle--; return; }
            while (yigin.Count > 0)
            {
                var ust = yigin.Peek();
                if (!ust.MoveNext()) { yigin.Pop(); continue; }
                if (ust.Current is IEnumerator alt) { yigin.Push(alt); continue; }
                if (ust.Current is int n) bekle = Mathf.Max(0, n - 1);
                return;
            }
            Bitir();
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        if (bitti) return;
        bitti = true;
        try { PrefsGeri(); } catch (Exception e) { L("ISTISNA prefs geri " + e.Message); }
        Time.timeScale = 1f;
        L($"BITTI hata={hata} tamam={tamam}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    // ---------------------------------------------------------------- kamera / oran
    static void Boyut(int w, int h)
    {
        if (rt != null && rw == w && rh == h) { cam.targetTexture = rt; return; }
        cam.targetTexture = null;
        if (rt != null) Object.DestroyImmediate(rt);
        rt = new RenderTexture(w, h, 24);
        rw = w; rh = h;
        cam.targetTexture = rt;
        GirisArayuzu.testOrani = w / (float)h;
        Olcekle();
    }

    static void Olcekle()
    {
        var m = typeof(CanvasScaler).GetMethod("Handle", O);
        foreach (var s in Object.FindObjectsOfType<CanvasScaler>(true)) if (s.isActiveAndEnabled) m?.Invoke(s, null);
        Canvas.ForceUpdateCanvases();
    }

    static void TuvalBagla()
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
        {
            if (!cv.isRootCanvas || cv.renderMode == RenderMode.WorldSpace) continue;
            if (cv.renderMode == RenderMode.ScreenSpaceCamera && cv.worldCamera == cam) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
        Olcekle();
    }

    static void Cek(string etiket)
    {
        var tex = new Texture2D(rw, rh, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{jpg++:000}_{etiket}.jpg"), tex.EncodeToJPG(88));
        Object.DestroyImmediate(tex);
        L("kare " + etiket);
    }

    // RectTransform'un tuval uzayindaki dikdortgeni
    static Rect TuvalRect(RectTransform r, RectTransform tuval)
    {
        var k = new Vector3[4]; r.GetWorldCorners(k);
        Vector2 a = tuval.InverseTransformPoint(k[0]), b = tuval.InverseTransformPoint(k[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    static Rect YaziRect(TMP_Text t, RectTransform tuval)
    {
        t.ForceMeshUpdate();
        var b = t.textBounds;
        Vector2 a = tuval.InverseTransformPoint(t.transform.TransformPoint(b.min)), c = tuval.InverseTransformPoint(t.transform.TransformPoint(b.max));
        return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
    }

    // ---------------------------------------------------------------- kopyanin anahtarlari (TasmaTest ile ayni)
    static readonly Dictionary<string, int> eskiPrefs = new Dictionary<string, int>();
    static void PrefsSakla()
    {
        var ad = new List<string> { "Toplam_Oldurme", "Toplam_Zafer", "Zorluk", "ZorlukKurallar" };
        foreach (var h in Rekorlar.Haritalar) for (int z = 0; z < 4; z++) ad.Add("Rekor_" + h + "_Zafer_" + (Zorluk.Seviye)z);
        foreach (var k in ad) eskiPrefs[k] = PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k) : int.MinValue;
    }
    static void PrefsGeri()
    {
        if (eskiPrefs.Count == 0) return;
        foreach (var kv in eskiPrefs) { if (kv.Value == int.MinValue) PlayerPrefs.DeleteKey(kv.Key); else PlayerPrefs.SetInt(kv.Key, kv.Value); }
        PlayerPrefs.Save();
        Zorluk.Yenile();
        L("kopya anahtarlari geri yazildi (" + eskiPrefs.Count + ")");
    }
    static void Zaferler(bool kabusAcik)
    {
        foreach (var h in Rekorlar.Haritalar) for (int z = 0; z < 4; z++) PlayerPrefs.SetInt("Rekor_" + h + "_Zafer_" + (Zorluk.Seviye)z, 0);
        if (kabusAcik) PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + Zorluk.Seviye.Zor, 1);
        PlayerPrefs.Save();
        Zorluk.Yenile();
    }

    // ================================================================ U1 menu
    static IEnumerator MenuAkis()
    {
        yield return 5;
        var go = new GameObject("CilaKamera");
        Object.DontDestroyOnLoad(go);
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.1f);
        go.transform.position = new Vector3(0f, -5000f, 0f);
        cam.cullingMask = ~0; cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f; cam.depth = 100;
        Boyut(1920, 1080);
        L($"dil {(Dil.Ingilizce ? "EN" : "TR")}");
        if (AcilisGirisi.Calisiyor) AcilisGirisi.Atla();
        for (int i = 0; i < 900 && (AcilisGirisi.Calisiyor || Object.FindObjectOfType<AnaMenu>() == null); i++) yield return 1;
        yield return 30;
        var menu = Object.FindObjectOfType<AnaMenu>();
        if (menu == null) { Kontrol(false, "U1: ana menu yok"); yield break; }
        foreach (bool kabusAcik in new[] { false, true })
        {
            Zaferler(kabusAcik);
            Zorluk.Secili = Zorluk.Seviye.Orta;
            menu.ZorlukYenile();
            foreach (var o in Oranlar)
            {
                Boyut(o.w, o.h);
                TuvalBagla();
                menu.Geri(); yield return 2;
                menu.Oyna(); yield return 20;
                Olcekle();
                U1Olc(menu, o.ad, kabusAcik);
                Cek($"U1_{(kabusAcik ? "acik" : "kilitli")}_{o.ad}");
            }
        }
    }

    static void U1Olc(AnaMenu menu, string oran, bool kabusAcik)
    {
        var yazilar = Al<TextMeshProUGUI[]>(menu, "zorlukYazilari");
        var kokler = Al<RectTransform[]>(menu, "zorlukKokleri");
        var kilit = Al<GameObject>(menu, "kabusKilidi");
        bool kilitli = Zorluk.Kilitli(Zorluk.Seviye.Kabus);
        Kontrol(kilitli == !kabusAcik, $"U1 {oran}: KABUS kilidi beklenen durumda (kilitli {kilitli})");
        for (int i = 0; i < yazilar.Length; i++)
        {
            var t = yazilar[i]; var d = kokler[i];
            if (t == null || d == null) continue;
            t.ForceMeshUpdate();
            var ti = t.textInfo;
            int ilk = -1, son = -1;
            for (int c = 0; c < ti.characterCount; c++) if (ti.characterInfo[c].isVisible) { if (ilk < 0) ilk = c; son = c; }
            if (ilk < 0) { Kontrol(false, $"U1 {oran}: dugme {i} yazisi bos"); continue; }
            float sol = d.InverseTransformPoint(t.transform.TransformPoint(ti.characterInfo[ilk].bottomLeft)).x - d.rect.xMin;
            float sag = d.InverseTransformPoint(t.transform.TransformPoint(ti.characterInfo[son].topRight)).x - d.rect.xMin;
            bool kabus = i == (int)Zorluk.Seviye.Kabus;
            string ad = t.text;
            L($"U1 {oran} {ad}: punto {t.fontSize:F1}, harf {sol:F1}..{sag:F1} / dugme {d.rect.width:F0}, kenar bosluk {t.margin.x:F0} / {t.margin.z:F0}");
            Kontrol(sag <= d.rect.width - 4f, $"U1 {oran} {ad}: yazi dugmeye sigiyor (sag {sag:F1} <= {d.rect.width - 4f:F0})");
            if (kabus && kilitli)
            {
                var kr = (RectTransform)kilit.transform;
                float kilitSag = d.InverseTransformPoint(kr.TransformPoint(new Vector3(kr.rect.xMax, 0f, 0f))).x - d.rect.xMin;
                Kontrol(kilit.activeInHierarchy, $"U1 {oran}: kilit gorunur");
                Kontrol(sol - kilitSag >= 6f, $"U1 {oran} {ad}: kilit ile ilk harf arasi {sol - kilitSag:F1} >= 6");
                // Fable 08.12: sagda 14 pay -> son harf cerceveden >= 13 iceride
                Kontrol(sag <= d.rect.width - 13f + 0.01f, $"U1 {oran} {ad}: kilitliyken son harf sag ucu {sag:F1} <= {d.rect.width - 13f:F0}");
                if (Dil.Ingilizce) Kontrol(t.fontSize >= 17.5f - 0.01f, $"U1 {oran} {ad}: kilitli EN punto {t.fontSize:F1} >= 17.5");
                else Kontrol(Mathf.Abs(t.fontSize - 22f) < 0.01f, $"U1 {oran} {ad}: kilitli TR punto {t.fontSize:F1} = 22");
            }
            else
            {
                Kontrol(Mathf.Abs(t.fontSize - 22f) < 0.01f, $"U1 {oran} {ad}: kilitsiz dugme 22 punto ({t.fontSize:F1})");
                Kontrol(t.margin == Vector4.zero, $"U1 {oran} {ad}: kilitsiz dugmede kenar bosluk 0 ({t.margin})");
            }
        }
    }

    // ================================================================ oyun
    static IEnumerator Hazirla()
    {
        for (int i = 0; i < 600 && GameManager.Instance == null; i++) yield return 1;
        yield return 60;
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Boyut(1920, 1080);
        TuvalBagla();
        Yaz(gm, "remainingEnemy", 999);
        L($"dil {(Dil.Ingilizce ? "EN" : "TR")}, sahne {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, dalga {gm.Stages.Length}");
        yield return KartKapansin();
        yield return 10;
    }

    // Sehir: jenerator panelli ust bant (yalniz U2)
    static IEnumerator SehirAkis()
    {
        yield return Hazirla();
        yield return Bolum("U2", U2());
        yield return Bolum("U3c", U3c());
    }

    static IEnumerator OyunAkis()
    {
        yield return Hazirla();

        yield return Bolum("U6", U6(30));
        yield return Bolum("U6", U6(120));
        Time.captureFramerate = 30;
        yield return Bolum("U3", U3());
        yield return Bolum("U3b", U3b());
        yield return Bolum("U3c", U3c());
        yield return Bolum("U4", U4());
        yield return Bolum("U2", U2());
        yield return Bolum("U5", U5());
        yield return Bolum("F1", F1());
        yield return Bolum("F2", F2());
        yield return Bolum("F3", F3());
        yield return Bolum("F4", F4());
        Time.captureFramerate = 30;
        yield return Bolum("F5", F5());
        Time.captureFramerate = 30;
        yield return Bolum("F3F4", F3F4(false));
        // zafer oyunu bitirir: en sonda
        yield return Bolum("F3F4_son", F3F4(true));
        Time.captureFramerate = 30;
    }

    // bir bolum istisna atarsa digerleri yine kosar
    static IEnumerator Bolum(string ad, IEnumerator ic)
    {
        L("---- " + ad);
        while (true)
        {
            object c;
            try { if (!ic.MoveNext()) break; c = ic.Current; }
            catch (Exception e) { hata++; L($"ISTISNA {ad}: {e.GetType().Name} {e.Message} | {e.StackTrace?.Split('\n').FirstOrDefault()}"); break; }
            yield return c;
        }
        Time.timeScale = 1f;
        GameManager.isGamePaused = false;
    }

    static IEnumerator KartKapansin(int azami = 900)
    {
        for (int i = 0; i < azami && GeriBildirimHUD.DuyuruKartiAcik; i++) yield return 1;
        if (GeriBildirimHUD.DuyuruKartiAcik) L("UYARI kart kapanmadi");
    }

    static DuyuruKarti Kart() => Object.FindObjectOfType<DuyuruKarti>(true);
    static void KartAc(float sure) => Kart().Goster(Dil.F("GÖREV  ·  {0}", Dil.T(Zorluk.Simdiki.ad)), Dil.T(gm.gorevMetni), "", "", sure, DuyuruKarti.Tur.Normal);

    static float Pitch() => Al<float>(fpc, "_cinemachineTargetPitch");
    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }
    static Vector3 Ileri { get { var f = cam.transform.forward; f.y = 0f; return f.normalized; } }

    // ---------------------------------------------------------------- U6 yildiz
    static IEnumerator U6(int fps)
    {
        Time.captureFramerate = fps;
        yield return 3;
        var dh = Al<DalgaHedefleri>(gm, "hedefler");
        var liste = Al<IList>(dh, "hedefler");
        for (int i = 0; i < gm.Stages.Length && liste.Count == 0; i++) dh.DalgaKur(i);
        yield return 3;
        var pop = Al<float[]>(dh, "pop");
        var yz = Al<Image[]>(dh, "yildizlar");
        if (yz[0] == null || liste.Count == 0) { Kontrol(false, $"U6 {fps}: yildiz / hedef yok"); yield break; }
        var r = yz[0].rectTransform;
        float bas = r.localScale.x;
        pop[0] = 1f;
        float t0 = Time.unscaledTime, tepe = bas, sicrama = 0f, onceki = bas, sure = -1f;
        int n = 0;
        var iz = new StringBuilder();
        for (int i = 0; i < fps * 2; i++)
        {
            yield return 1;
            float s = r.localScale.x;
            if (n < 24 || i % 6 == 0) iz.Append(s.ToString("F2", IC)).Append(' ');
            tepe = Mathf.Max(tepe, s);
            sicrama = Mathf.Max(sicrama, Mathf.Abs(s - onceki));
            onceki = s; n++;
            if (fps == 30 && Mathf.Abs(pop[0] - 0.5f) < 0.03f) Cek("U6_tepe");
            if (pop[0] <= 0f) { sure = Time.unscaledTime - t0; break; }
        }
        L($"U6 {fps} fps olcek: {iz}");
        Kontrol(Mathf.Abs(bas - 1f) < 1e-4f, $"U6 {fps}: baslangic olcegi {bas:F3} = 1");
        Kontrol(Mathf.Abs(r.localScale.x - 1f) < 1e-4f, $"U6 {fps}: bitis olcegi {r.localScale.x:F3} = 1");
        Kontrol(tepe >= 1.70f && tepe <= 1.76f, $"U6 {fps}: tepe {tepe:F3} (1.70-1.76)");
        if (fps == 30) Kontrol(sicrama <= 0.2f, $"U6 30: kare basina en buyuk sicrama {sicrama:F3} <= 0.2");
        else L($"U6 {fps}: kare basina en buyuk sicrama {sicrama:F3}");
        Kontrol(sure >= 0.55f && sure <= 0.65f, $"U6 {fps}: sure {sure:F3} sn (0.55-0.65)");
    }

    // ---------------------------------------------------------------- U3 mola karnesi
    static IEnumerator U3()
    {
        DalgaMolasi.Baslat(40f, 2, "", false);
        DalgaMolasi.Karne(Dil.F("SÜRE {0}", "1:42") + "  ·  " + Dil.F("{0} KAFA", 7) + "  ·  " + Dil.F("SERİ {0}", 12));
        yield return 20;
        var dm = DalgaMolasi.Aktif;
        var karne = Al<TextMeshProUGUI>(dm, "karne");
        if (karne == null) { Kontrol(false, "U3: karne yazisi yok"); yield break; }
        Kontrol(karne.alpha >= 0.95f, $"U3: kart kapaliyken karne gorunur ({karne.alpha:F2})");
        Cek("U3_mola_kart_kapali");
        KartAc(2.5f);
        yield return 2;
        float enCok = 0f; int n = 0;
        var tuval = (RectTransform)karne.canvas.rootCanvas.transform;
        while (GeriBildirimHUD.DuyuruKartiAcik && n < 600)
        {
            enCok = Mathf.Max(enCok, karne.alpha);
            if (n == 24)
            {
                Cek("U3_mola_kart_acik");
                // 09.12 Fable: kisa (gorev) kartta da panel ile kart yazilari kesismez
                var kartYazi3 = Kart().GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.isActiveAndEnabled && t.alpha > 0.05f && t.textInfo.characterCount > 0).Select(t => YaziRect(t, tuval)).ToList();
                bool kes3 = dm.GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.isActiveAndEnabled && t.alpha > 0.05f && t.textInfo.characterCount > 0).Any(t => kartYazi3.Any(k => k.Overlaps(YaziRect(t, tuval))));
                Kontrol(!kes3, "U3: gorev karti acikken mola paneli ile kart yazilari kesismiyor");
                // nisangah bolgesi (merkez +-48)
                var merkez = Rect.MinMaxRect(-48f, -48f, 48f, 48f);
                foreach (var t in dm.GetComponentsInChildren<TextMeshProUGUI>())
                {
                    if (!t.isActiveAndEnabled || t == karne || t.textInfo.characterCount == 0) continue;
                    var r = YaziRect(t, tuval);
                    L($"U3 kart acik: '{t.name}' y {r.yMin:F0}..{r.yMax:F0}");
                    if (r.Overlaps(merkez)) L($"BULGU U3: '{t.name}' nisangah bolgesine giriyor ({r.yMin:F0}..{r.yMax:F0}) -> Fable'a");
                }
            }
            n++;
            yield return 1;
        }
        float kapanis = Time.unscaledTime, donus = -1f;
        for (int i = 0; i < 60; i++)
        {
            if (karne.alpha >= 0.95f) { donus = Time.unscaledTime - kapanis; break; }
            yield return 1;
        }
        Kontrol(enCok <= 0.02f, $"U3: kart acikken karne alfasi en cok {enCok:F3} <= 0.02 ({n} kare)");
        Kontrol(donus >= 0f && donus <= 0.5f, $"U3: kart kapaninca karne {donus:F2} sn'de geri (<= 0.5)");
        DalgaMolasi.Bitti();
        yield return 40;
    }

    // ---------------------------------------------------------------- U3b uzun dalga karti + mola (09.12 Fable)
    // en kotu kart (uyari + YANKI + HEDEF + BALTA satirlari) acikken: mola panelinin en alt satiri nisangah merkezinin >= 40 birim ustunde,
    // panel ile kart yazilari kesismez; kart kapaninca panel 09-12_tam yerinde (UstY -118) ve baslik geri gelir. 4 oran.
    static IEnumerator U3b()
    {
        var hud = gm.Hud;
        int i2 = Mathf.Min(1, gm.Stages.Length - 1);
        string ad = string.IsNullOrEmpty(gm.Stages[i2].asamaAdi) ? Dil.F("DALGA {0}", i2 + 1) : Dil.T(gm.Stages[i2].asamaAdi);
        string uyari = string.IsNullOrEmpty(gm.Stages[i2].duyuru) ? "" : Dil.T(gm.Stages[i2].duyuru);
        var dh = Al<DalgaHedefleri>(gm, "hedefler");
        if (dh != null) dh.DalgaKur(i2);
        string hedef = dh != null ? dh.KartSatiri() : "";
        // oyundaki satirlarin aynisi (YankiProtokolu.SonOzet, DalgaHedefleri.KartSatiri, Balta bilendi), en uzun hali: ucu birden
        string yankiSatiri = Dil.F("ÖNCEKİ DALGADAKİ SEN YANINDA  ·  {0}", Dil.F("{0} KAYIT", "2:53")) + "  ·  " + Dil.F("{0} İSABET", 0) + "  ·  " + Dil.F("{0} BOMBA", 13);
        string ek = Dil.T("YANKI") + "\t<color=#C4E0E8>" + yankiSatiri + "</color>"
                    + (hedef.Length > 0 ? "\n" + Dil.T("HEDEF") + "\t" + hedef : "")
                    + "\n" + Dil.T("BALTA") + "\t" + Dil.F("<color=#99C794>BİLENDİ  ·  %{0}</color>", 40);
        foreach (var o in Oranlar)
        {
            Boyut(o.w, o.h);
            yield return 4;
            Olcekle();
            DalgaMolasi.Baslat(30f, i2 + 1, gm.Stages[i2].asamaAdi, false);
            hud.Duyur(Dil.F("DALGA {0} / {1}", i2 + 1, gm.Stages.Length), ad, uyari, ek, 2.5f);
            var dm = DalgaMolasi.Aktif;
            var tuval = (RectTransform)dm.GetComponentInParent<Canvas>().rootCanvas.transform;
            var kart = Kart();
            float enAlt = float.MaxValue; bool kesisti = false; int n = 0;
            while (GeriBildirimHUD.DuyuruKartiAcik && n < 600)
            {
                if (n >= 24)
                {
                    var kartYazi = kart.GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.isActiveAndEnabled && t.alpha > 0.05f && t.textInfo.characterCount > 0).Select(t => YaziRect(t, tuval)).ToList();
                    foreach (var t in dm.GetComponentsInChildren<TextMeshProUGUI>())
                    {
                        if (!t.isActiveAndEnabled || t.alpha < 0.05f || t.textInfo.characterCount == 0) continue;
                        var r = YaziRect(t, tuval);
                        enAlt = Mathf.Min(enAlt, r.yMin);
                        if (kartYazi.Any(k => k.Overlaps(r))) kesisti = true;
                    }
                    // ilerleme cizgisi de sayilir (Fable)
                    var cz = Al<Image>(dm, "cizgiZemin");
                    if (cz != null && cz.isActiveAndEnabled) enAlt = Mathf.Min(enAlt, TuvalRect(cz.rectTransform, tuval).yMin);
                    if (n == 24) Cek($"U3b_{o.ad}_uzun_kart_mola");
                }
                n++;
                yield return 1;
            }
            L($"U3b {o.ad}: tuval {tuval.rect.width:F0}x{tuval.rect.height:F0}, kart acikken mola en alt satir {enAlt:F1} (nisangah 0), {n} kare");
            Kontrol(n > 24 && enAlt >= 40f, $"U3b {o.ad}: uzun kart acikken mola en alt satiri nisangahin {enAlt:F1} birim ustunde (>= 40)");
            Kontrol(!kesisti, $"U3b {o.ad}: mola paneli ile kart yazilari kesismiyor");
            var kok = Al<RectTransform>(dm, "kok");
            var baslik = Al<TextMeshProUGUI>(dm, "baslik");
            var altYazi = Al<TextMeshProUGUI>(dm, "alt");
            // kart kapaninca baslik + alt satir 0.25 sn'de geri gelir (unscaled); panel yerine 900 birim / sn kayar: oturana dek en cok 3 sn
            float t0 = Time.unscaledTime, geri = -1f, r0 = Time.realtimeSinceStartup;
            while ((Mathf.Abs(kok.anchoredPosition.y - (-118f)) > 0.5f || baslik.alpha < 0.99f || altYazi.alpha < 0.99f) && Time.realtimeSinceStartup - r0 < 3f)
            {
                if (geri < 0f && baslik.alpha >= 0.99f && altYazi.alpha >= 0.99f) geri = Time.unscaledTime - t0;
                yield return 1;
            }
            if (geri < 0f) geri = Time.unscaledTime - t0;
            Kontrol(geri <= 0.30f, $"U3b {o.ad}: kart kapaninca baslik + alt satir {geri:F2} sn'de geri (<= 0.25 + 1 kare)");
            Kontrol(Mathf.Abs(kok.anchoredPosition.y - (-118f)) < 0.5f && baslik.alpha >= 0.99f, $"U3b {o.ad}: kart kapaninca panel yerinde ({kok.anchoredPosition.y:F1} = -118), baslik alfa {baslik.alpha:F2}");
            DalgaMolasi.Bitti();
            yield return 40;
        }
        Boyut(1920, 1080);
        yield return 4;
    }

    // ---------------------------------------------------------------- U3c haritanin GERCEK dalga kartlari + mola (09.12 Fable dogrulamasi)
    // molanin acik oldugu her dalga gecisi (dalga 2..son; son = boss karti): GameManager'in kurdugu satirlar (uyari, YANKI en uzun ozetle, HEDEF),
    // 16x9 (en dar yukseklik): en alt oge nisangahin >= 40 ustunde; kartin satir sayisi ve ek satirlarin sarip sarmadigi yazilir.
    static IEnumerator U3c()
    {
        var hud = gm.Hud;
        var dh = Al<DalgaHedefleri>(gm, "hedefler");
        Boyut(1920, 1080);
        yield return 4;
        Olcekle();
        float enKotu = float.MaxValue; string enKotuAd = "";
        for (int i = 1; i < gm.Stages.Length; i++)
        {
            var st = gm.Stages[i];
            string ad = string.IsNullOrEmpty(st.asamaAdi) ? Dil.F("DALGA {0}", i + 1) : Dil.T(st.asamaAdi);
            string uyari = string.IsNullOrEmpty(st.duyuru) ? "" : Dil.T(st.duyuru);
            if (dh != null) dh.DalgaKur(i);
            string hedef = dh != null ? dh.KartSatiri() : "";
            string yankiSatiri = Dil.F("ÖNCEKİ DALGADAKİ SEN YANINDA  ·  {0}", Dil.F("{0} KAYIT", "2:53")) + "  ·  " + Dil.F("{0} İSABET", 0) + "  ·  " + Dil.F("{0} BOMBA", 13);
            string ek = Dil.T("YANKI") + "\t<color=#C4E0E8>" + yankiSatiri + "</color>" + (hedef.Length > 0 ? "\n" + Dil.T("HEDEF") + "\t" + hedef : "");
            bool boss = i == gm.Stages.Length - 1;
            DalgaMolasi.Baslat(30f, i + 1, st.asamaAdi, st.bossPrefab != null);
            hud.Duyur(Dil.F("DALGA {0} / {1}", i + 1, gm.Stages.Length), ad, uyari, ek, 2.5f, boss);
            var dm = DalgaMolasi.Aktif;
            var tuval = (RectTransform)dm.GetComponentInParent<Canvas>().rootCanvas.transform;
            var kart = Kart();
            float enAlt = float.MaxValue; int n = 0, satir = 0; string sarma = "";
            while (GeriBildirimHUD.DuyuruKartiAcik && n < 600)
            {
                if (n >= 24)
                {
                    foreach (var t in dm.GetComponentsInChildren<TextMeshProUGUI>())
                    {
                        if (!t.isActiveAndEnabled || t.alpha < 0.05f || t.textInfo.characterCount == 0) continue;
                        enAlt = Mathf.Min(enAlt, YaziRect(t, tuval).yMin);
                    }
                    var cz = Al<Image>(dm, "cizgiZemin");
                    if (cz != null && cz.isActiveAndEnabled) enAlt = Mathf.Min(enAlt, TuvalRect(cz.rectTransform, tuval).yMin);
                    if (n == 24)
                    {
                        satir = 0; var sb2 = new List<string>();
                        foreach (var t in kart.GetComponentsInChildren<TextMeshProUGUI>())
                        {
                            if (!t.isActiveAndEnabled || t.textInfo.characterCount == 0) continue;
                            int mantiksal = t.text.Split('\n').Length;
                            satir += t.textInfo.lineCount;
                            if (t.textInfo.lineCount > mantiksal) sb2.Add($"{t.name} {mantiksal}->{t.textInfo.lineCount}");
                        }
                        sarma = sb2.Count == 0 ? "yok" : string.Join(", ", sb2);
                        Cek($"U3c_dalga{i + 1}");
                    }
                }
                n++;
                yield return 1;
            }
            L($"U3c dalga {i + 1}{(boss ? " (boss)" : "")}: kart {satir} satir, sarma {sarma}, mola en alt oge {enAlt:F1}");
            Kontrol(n > 24 && enAlt >= 40f, $"U3c dalga {i + 1}: mola en alt ogesi nisangahin {enAlt:F1} birim ustunde (>= 40)");
            if (enAlt < enKotu) { enKotu = enAlt; enKotuAd = $"dalga {i + 1}"; }
            DalgaMolasi.Bitti();
            yield return 40;
        }
        L($"U3c en kotu: {enKotuAd} {enKotu:F1}");
    }

    // ---------------------------------------------------------------- U4 varil isaretleri
    static IEnumerator U4()
    {
        var vi = Object.FindObjectOfType<VarilIsaretleri>();
        if (vi == null) { Kontrol(false, "U4: VarilIsaretleri yok"); yield break; }
        Bak(new Vector3(2f, 1f, -20f));
        yield return KartKapansin();
        yield return 20;
        int n0 = vi.GorunenSayisi;
        Kontrol(n0 >= 3, $"U4: kart kapaliyken isaret sayisi {n0} >= 3");
        U4Isaretler(vi, "uzak");
        Cek("U4_kart_kapali");
        // nisanlanan varil: yazi + levha
        var hedef = PatlayanVaril.Hepsi.Where(v => v != null && !v.Patladi).OrderBy(v => Vector3.Distance(v.transform.position, cam.transform.position))
                                .FirstOrDefault(v => Vector3.Distance(v.transform.position, cam.transform.position) > 6f && Vector3.Dot(v.transform.position - cam.transform.position, cam.transform.forward) > 0f);
        if (hedef == null) Kontrol(false, "U4: nisan dali olculemedi (onde 6 m'den uzak varil yok)");
        else
        {
            // oyun "nisanda"yi ucgenin ekran merkezine 70 px yakinligiyla olcer: ucgenin dunya noktasina bak
            var vb = hedef.Sinir();
            Vector3 ucgen = new Vector3(vb.center.x, vb.max.y + 0.35f, vb.center.z);
            Bak(ucgen);
            yield return 15;
            var isr = U4Isaret(vi, hedef);
            if (isr == null) Kontrol(false, "U4: nisanlanan varilin isareti yok");
            else
            {
                var yz = Al<TextMeshProUGUI>(isr, "yazi"); var zm = Al<Image>(isr, "zemin");
                Kontrol(yz.enabled && yz.text.StartsWith(Dil.T("PATLAYICI")) && zm.color.a > 0f, $"U4: nisanda yazi '{(yz.enabled ? yz.text : "")}' + levha alfasi {zm.color.a:F2} > 0");
                U4Isaretler(vi, "nisan");
                Cek("U4_nisan");
                // nisan cekilir ama isaret ekranda kalir (~8 derece yana): yazi kapali, levha 0
                float u = Vector3.Distance(cam.transform.position, ucgen);
                Bak(ucgen + Vector3.Cross(Vector3.up, Ileri) * u * 0.15f);
                yield return 15;
                var kok = Al<RectTransform>(isr, "kok");
                Kontrol(kok.gameObject.activeSelf && !yz.enabled && zm.color.a <= 0.001f,
                        $"U4: nisan cekilince yazi kapali, levha 0 (isaret ekranda {kok.gameObject.activeSelf}, merkeze {kok.anchoredPosition.magnitude:F0} px, yazi {yz.enabled}, levha {zm.color.a:F3})");
            }
            // bilgi (Fable): govde merkezine nisan 5 / 10 / 15 / 25 m
            yield return U4GovdeBilgi(vi, hedef);
            Bak(new Vector3(2f, 1f, -20f));
            yield return 15;
            n0 = vi.GorunenSayisi;
        }
        KartAc(2f);
        yield return 2;
        int acikEnCok = 0, n = 0;
        while (GeriBildirimHUD.DuyuruKartiAcik && n < 600)
        {
            acikEnCok = Mathf.Max(acikEnCok, vi.GorunenSayisi);
            if (n == 20) Cek("U4_kart_acik");
            n++;
            yield return 1;
        }
        float kapanis = Time.unscaledTime, donus = -1f;
        for (int i = 0; i < 60; i++)
        {
            if (vi.GorunenSayisi >= n0) { donus = Time.unscaledTime - kapanis; break; }
            yield return 1;
        }
        Kontrol(acikEnCok == 0, $"U4: kart acikken gorunen isaret {acikEnCok} = 0");
        Kontrol(donus >= 0f && donus <= 0.5f, $"U4: kart kapaninca isaretler {donus:F2} sn'de geri ({vi.GorunenSayisi} / {n0})");
    }

    static object U4Isaret(VarilIsaretleri vi, PatlayanVaril v)
    {
        foreach (var o in Al<IList>(vi, "isaretler")) if (Al<PatlayanVaril>(o, "varil") == v) return o;
        return null;
    }

    // oyuncu varile d m uzaga tasinir, govde merkezine bakar; yalniz bilgi satiri
    static IEnumerator U4GovdeBilgi(VarilIsaretleri vi, PatlayanVaril v)
    {
        var cc = fpc.GetComponent<CharacterController>();
        Vector3 bas = fpc.transform.position;
        Quaternion basDon = fpc.transform.rotation;
        float basPitch = Pitch();
        Vector3 merkez = v.Sinir().center;
        Vector3 yon = bas - merkez; yon.y = 0f;
        yon = yon.sqrMagnitude > 0.01f ? yon.normalized : -Ileri;
        foreach (float d in new[] { 5f, 10f, 15f, 25f })
        {
            Vector3 p = merkez + yon * d;
            p.y = bas.y;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas)) p = h.position;
            if (cc != null) cc.enabled = false;
            fpc.transform.position = p;
            if (cc != null) cc.enabled = true;
            for (int i = 0; i < 20; i++) { Bak(merkez); yield return 1; }
            var isr = U4Isaret(vi, v);
            string durum = "isaret yok";
            if (isr != null)
            {
                var kok = Al<RectTransform>(isr, "kok"); var yz = Al<TextMeshProUGUI>(isr, "yazi");
                durum = kok.gameObject.activeSelf ? $"ucgen merkeze {kok.anchoredPosition.magnitude:F0} px (nisan yaricapi 70), nisanda {(yz.enabled && yz.text.StartsWith(Dil.T("PATLAYICI")))}" : "isaret gizli";
            }
            L($"U4 BILGI govdeye nisan {d:F0} m (kameraya {Vector3.Distance(cam.transform.position, v.transform.position):F1} m): {durum}");
        }
        if (cc != null) cc.enabled = false;
        fpc.transform.position = bas;
        fpc.transform.rotation = basDon;
        if (cc != null) cc.enabled = true;
        Yaz(fpc, "_cinemachineTargetPitch", basPitch);
        yield return 5;
    }

    static void U4Isaretler(VarilIsaretleri vi, string an)
    {
        int yazili = 0, toplam = 0;
        foreach (var o in Al<IList>(vi, "isaretler"))
        {
            var kok = Al<RectTransform>(o, "kok");
            if (!kok.gameObject.activeSelf) continue;
            toplam++;
            var zemin = Al<Image>(o, "zemin"); var ikon = Al<Image>(o, "ikon"); var yazi = Al<TextMeshProUGUI>(o, "yazi");
            float alfa = Al<float>(o, "alfa");
            bool yaziVar = yazi.enabled;
            if (yaziVar) yazili++;
            string m = yaziVar ? yazi.text : "";
            bool anlamli = !yaziVar || !System.Text.RegularExpressions.Regex.IsMatch(m, @"^\d+ m$");
            if ((zemin.color.a > 0.001f) != yaziVar) Kontrol(false, $"U4 {an}: levha yaziyla birlikte degil (yazi {yaziVar}, levha {zemin.color.a:F2}) '{m}'");
            if (!anlamli) Kontrol(false, $"U4 {an}: ise yaramayan uzaklik yazisi '{m}'");
            if (Mathf.Abs(ikon.color.a - alfa) > 0.01f) Kontrol(false, $"U4 {an}: ucgen alfasi degismis ({ikon.color.a:F2} / {alfa:F2})");
        }
        Kontrol(true, $"U4 {an}: {toplam} etkin isaret, {yazili} yazili; levha / yazi / ucgen alfasi kurala uygun");
    }

    // ---------------------------------------------------------------- U2 etiket tavani
    // Fable 08.12: tavan 290 (yildiz paneli ~273'te biter), glif ust kenari tavani 0 px asar
    const float U2Tavan = 290f;

    static IEnumerator U2()
    {
        var hud = gm.Hud;
        hud.BossBariGoster(Dil.T("CELLAT"));
        hud.BossEvre(2);
        var bossKok = Al<GameObject>(hud, "bossKok");
        var katman = Al<RectTransform>(hud, "etiketKatmani");
        var etiketler = Al<Array>(hud, "etiketler");
        // yildiz paneli hedefle gorunur
        var dh = Al<DalgaHedefleri>(gm, "hedefler");
        if (dh != null) { var liste = Al<IList>(dh, "hedefler"); for (int i = 0; i < gm.Stages.Length && liste.Count == 0; i++) dh.DalgaKur(i); }
        Bak(cam.transform.position + Ileri * 10f);
        yield return 30;
        foreach (var o in Oranlar)
        {
            Boyut(o.w, o.h);
            yield return 4;
            Olcekle();
            var tuval = (RectTransform)katman.GetComponentInParent<Canvas>().rootCanvas.transform;
            float H = tuval.rect.height, W = tuval.rect.width;
            float tavan = H * 0.5f - U2Tavan;
            // tavanin altinda doganlar: yeri U2 oncesiyle ayni (ekran ortasi + ustten 420)
            foreach (var (an, ustten) in new[] { ("orta", H * 0.5f), ("ustten420", 420f) })
            {
                float sy = rh - ustten * rh / H;
                Vector3 nokta = cam.ScreenToWorldPoint(new Vector3(rw * 0.5f, sy, 8f));
                GeriBildirimHUD.DunyaYazisi(nokta, "<b>ORTA</b>", Color.white);
                var e1 = EnYeni(etiketler);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(katman, cam.WorldToScreenPoint(nokta), cam, out Vector2 yerel);
                var k1 = Al<RectTransform>(e1, "kok");
                Kontrol((k1.anchoredPosition - (yerel + new Vector2(26f, 20f))).magnitude < 0.5f, $"U2 {o.ad} {an}: tavan altindaki etiket yerinde ({k1.anchoredPosition} / {yerel + new Vector2(26f, 20f)})");
                yield return 2;
            }
            // ust bandin sabit parcalari (boss adi / bari / evre, dalga paneli, yildiz paneli, yanki satiri, jenerator paneli)
            var ustler = new List<(string ad, Rect r)>();
            var aileler = new SortedSet<string>();
            foreach (var g in Object.FindObjectsOfType<Graphic>())
            {
                if (!g.isActiveAndEnabled || g.transform.IsChildOf(katman) || g.canvasRenderer.GetInheritedAlpha() < 0.05f || g.color.a < 0.05f || Dinamik(g.transform)) continue;
                if (g.canvas == null || g.canvas.rootCanvas.transform != tuval) continue;
                if (g is TMP_Text t0 && t0.textInfo != null && t0.textInfo.characterCount == 0) continue;
                var r = g is TMP_Text tt ? YaziRect(tt, tuval) : TuvalRect(g.rectTransform, tuval);
                if (r.width > W * 0.8f || r.height > H * 0.5f || r.yMax < H * 0.5f - 450f) continue;
                string aile = g.transform.IsChildOf(bossKok.transform) ? "boss" : Aile(g.transform);
                aileler.Add(aile);
                ustler.Add((aile + "/" + g.name, r));
            }
            L($"U2 {o.ad}: tuval {W:F0}x{H:F0}, tavan {tavan:F1}, ust bantta {ustler.Count} parca, aileler: {string.Join(" ", aileler)}");
            // boss solda / ortada / sagda: sersem etiketi ust kenarda dogar, 1.4 sn omrunun her karesi
            float vy = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 8f, vx = vy * cam.aspect;
            foreach (var (yer, kx) in new[] { ("solda", -0.8f), ("ortada", 0f), ("sagda", 0.8f) })
            {
                Vector3 ust = cam.transform.position + cam.transform.forward * 8f + cam.transform.up * vy * 0.97f + cam.transform.right * vx * kx;
                GeriBildirimHUD.DunyaYazisi(ust, "<b>SERSEMLEDİ</b>  <size=135%><b>×3</b></size>", new Color(1f, 0.69f, 0.12f));
                var e2 = EnYeni(etiketler);
                var y2 = Al<TextMeshProUGUI>(e2, "yazi");
                var c2 = Al<RectTransform>(e2, "cizgi");
                var k2 = Al<RectTransform>(e2, "kok");
                L($"U2b {o.ad} boss {yer}: dogus x {k2.anchoredPosition.x:F1}, solda {Al<bool>(e2, "solda")}, genislik {Al<float>(e2, "genislik"):F1}, tuval {W:F0}, pivot {k2.pivot.x:F1}");
                float enUst = float.MinValue, dogus = Time.unscaledTime; int kare0 = 0, bosIsaret = 0;
                // 09.12 Fable: yatay tasma (16 birim pay, alt cizgi dahil) ve ilk kareden sonra tek karede > 40 birim yatay sicrama
                float tasma = 0f, sicrama = 0f, oncekiX = float.NaN, sinir = W * 0.5f - 16f;
                var kesisen = new HashSet<string>();
                // omur unscaledTime ile (toplu kipte duvar saati): kapanana dek, en cok 600 kare
                for (int f = 0; f < 600 && Al<bool>(e2, "acik"); f++)
                {
                    if (y2.enabled)
                    {
                        kare0++;
                        var r = YaziRect(y2, tuval);
                        enUst = Mathf.Max(enUst, r.yMax);
                        foreach (var u in ustler) if (u.r.Overlaps(r)) kesisen.Add(u.ad);
                        bosIsaret += BossIsaretiKesisim(r, tuval);
                        var rc = TuvalRect(c2, tuval);
                        float sol = Mathf.Min(r.xMin, rc.width > 0.5f ? rc.xMin : r.xMin), sag = Mathf.Max(r.xMax, rc.width > 0.5f ? rc.xMax : r.xMax);
                        float tk = Mathf.Max(-sinir - sol, sag - sinir);
                        if (tk > tasma && tk > 0.5f) L($"U2b {o.ad} boss {yer} kare {kare0}: tasma {tk:F1} (sol {sol:F1} sag {sag:F1} sinir {sinir:F1}, kok x {k2.anchoredPosition.x:F1} olcek {k2.localScale.x:F2})");
                        tasma = Mathf.Max(tasma, tk);
                        float x = k2.anchoredPosition.x;
                        if (!float.IsNaN(oncekiX) && kare0 > 2) sicrama = Mathf.Max(sicrama, Mathf.Abs(x - oncekiX));
                        oncekiX = x;
                    }
                    if (f == 2 && kx != 0f) Cek($"U2_{o.ad}_{yer}_pop");
                    if (f == 12) Cek($"U2_{o.ad}_{yer}");
                    yield return 1;
                }
                float omur = Time.unscaledTime - dogus;
                L($"U2 {o.ad} boss {yer}: {kare0} kare / {omur:F2} sn, glif ust kenari en cok {enUst:F1} (tavan {tavan:F1}, pay {tavan - enUst:F1})");
                Kontrol(kare0 >= 30 && !Al<bool>(e2, "acik") && omur >= 1.35f, $"U2 {o.ad} boss {yer}: etiket omrunun tamami olculdu ({kare0} kare, {omur:F2} sn, kapandi {!Al<bool>(e2, "acik")})");
                Kontrol(enUst <= tavan + 0.01f, $"U2 {o.ad} boss {yer}: glif ust kenari tavani asmiyor ({enUst:F1} <= {tavan:F1})");
                Kontrol(kesisen.Count == 0, $"U2 {o.ad} boss {yer}: ust panellerle kesisme yok" + (kesisen.Count > 0 ? ": " + string.Join(", ", kesisen) : ""));
                Kontrol(tasma <= 0.5f, $"U2b {o.ad} boss {yer}: yatay tasma {Mathf.Max(0f, tasma):F1} birim (16 pay, alt cizgi dahil; 0)");
                Kontrol(sicrama <= 40f, $"U2b {o.ad} boss {yer}: ilk kareden sonra tek karede en buyuk yatay sicrama {sicrama:F1} (<= 40)");
                if (bosIsaret > 0) L($"BILGI U2 {o.ad} boss {yer}: BossIsareti ile {bosIsaret} karede kesisme (kapi degil)");
                yield return 10;
            }
        }
        hud.BossBariGizle();
        Boyut(1920, 1080);
        yield return 4;
    }

    // ust bant ailesi: ilk taninan ata
    static string Aile(Transform t)
    {
        for (var x = t; x != null; x = x.parent)
        {
            if (x.name == "DalgaHedefleri") return "yildiz";
            if (x.name == "YankiPaneli") return "yanki";
            if (x.name == "Sebeke") return "jenerator";
            if (gm != null && gm.EnemyCounter != null && x == gm.EnemyCounter.transform.parent) return "dalga";
        }
        return "diger";
    }

    static int BossIsaretiKesisim(Rect r, RectTransform tuval)
    {
        int n = 0;
        foreach (var g in Object.FindObjectsOfType<Graphic>())
        {
            if (!g.isActiveAndEnabled || g.color.a < 0.05f || g.canvasRenderer.GetInheritedAlpha() < 0.05f) continue;
            bool bi = false;
            for (var x = g.transform; x != null; x = x.parent) if (x.name == "BossIsareti") { bi = true; break; }
            if (!bi) continue;
            var gr = g is TMP_Text tt ? YaziRect(tt, tuval) : TuvalRect(g.rectTransform, tuval);
            if (gr.Overlaps(r)) n++;
        }
        return n;
    }

    // dunyadaki noktaya bagli isaretler (TasmaYaz.Dinamik ile ayni aile): ust bant paneli sayilmaz
    static readonly HashSet<string> DinamikAdlar = new HashSet<string> { "HasarSayilari", "OldurmeEtiketleri", "KutuIsaretleri", "VarilIsaretleri", "BossIsareti", "YankiIsaretleri", "SavunmaIsaretleri" };
    static bool Dinamik(Transform t)
    {
        for (var x = t; x != null; x = x.parent) if (DinamikAdlar.Contains(x.name) || x.name.StartsWith("Isaret_")) return true;
        return false;
    }

    static object EnYeni(Array etiketler)
    {
        object en = null; float bas = float.MinValue;
        foreach (var e in etiketler) { if (e == null || !Al<bool>(e, "acik")) continue; float b = Al<float>(e, "bas"); if (b >= bas) { bas = b; en = e; } }
        return en;
    }

    // ---------------------------------------------------------------- U5 EN ipucu ciftleri
    static IEnumerator U5()
    {
        if (!Dil.Ingilizce) { L("U5: TR kosusu, atlandi (yalniz EN)"); yield break; }
        var hud = gm.Hud;
        var yazi = Al<TextMeshProUGUI>(hud, "ipucuYazi");
        var kok = Al<RectTransform>(hud, "ipucuKok");
        var grup = Al<CanvasGroup>(hud, "ipucuGrup");
        const string anahtar = "WASD hareket  \u00b7  SHIFT ko\u015f  \u00b7  1-4 silah  \u00b7  5 balta  \u00b7  {0} \u015farj\u00f6r  \u00b7  {1} bomba";
        var tuslar = new[] { (Tuslar.Ad(Tuslar.Eylem.Sarjor), Tuslar.Ad(Tuslar.Eylem.Bomba), "varsayilan"), ("NUM ENTER", "RIGHT CTRL", "uzun") };
        foreach (var (a, b, an) in tuslar)
            foreach (var o in Oranlar)
            {
                Boyut(o.w, o.h);
                yield return 3;
                Olcekle();
                string metin = Dil.F(anahtar, a, b);
                Kontrol(metin.Contains("<nobr>"), $"U5 {an} {o.ad}: EN tabloda <nobr> var");
                Cagir(hud, "IpucuYaz", metin);
                grup.alpha = 1f;
                yazi.ForceMeshUpdate();
                var ti = yazi.textInfo;
                var s = new StringBuilder(); var satir = new List<int>();
                for (int i = 0; i < ti.characterCount; i++) { char c = ti.characterInfo[i].character; s.Append(c == '\u00a0' ? ' ' : c); satir.Add(ti.characterInfo[i].lineNumber); }
                string gor = s.ToString();
                var ciftler = new[] { "WASD move", "SHIFT sprint", "1-4 weapons", "5 axe", a + " reload", b + " grenade" };
                var bolunen = new List<string>();
                foreach (var c in ciftler)
                {
                    int i0 = gor.IndexOf(c, StringComparison.Ordinal);
                    if (i0 < 0) { bolunen.Add(c + "(yok)"); continue; }
                    for (int k = i0; k < i0 + c.Length; k++) if (satir[k] != satir[i0]) { bolunen.Add(c); break; }
                }
                L($"U5 {an} {o.ad}: kutu {kok.sizeDelta.x:F0}x{kok.sizeDelta.y:F0}, {ti.lineCount} satir: '{gor.Replace("\n", " | ")}'");
                Kontrol(bolunen.Count == 0, $"U5 {an} {o.ad}: tus + eylem ciftleri ayni satirda" + (bolunen.Count > 0 ? " BOLUNEN: " + string.Join(", ", bolunen) : ""));
                Kontrol(kok.sizeDelta.x <= 980f + 0.5f, $"U5 {an} {o.ad}: kutu {kok.sizeDelta.x:F0} <= 980");
                Kontrol(ti.lineCount <= 3, $"U5 {an} {o.ad}: {ti.lineCount} satir <= 3");
                Kontrol(!gor.Contains("nobr") && !gor.Contains("<"), $"U5 {an} {o.ad}: yazida etiket gorunmuyor");
                if (an == "varsayilan") Cek("U5_" + o.ad);
            }
        grup.alpha = 0f;
        Boyut(1920, 1080);
        yield return 4;
    }

    // ---------------------------------------------------------------- silah yardimcilari
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static void SilahSec(int i) => Cagir(gm, "WeaponsChanged", i);
    static void SarjorDoldur(int i)
    {
        var s = Silah(i);
        Yaz(s, "kalanMermi", Al<int>(s, "sarjorMermi"));
        Yaz(s, "toplamMermi", 120);
    }
    static float DarbeBuyuk => KameraTepmesi.Instance != null ? KameraTepmesi.Instance.Darbe.magnitude : 0f;
    static IEnumerator Sakin(int azami = 120)
    {
        var fovF = Alan(typeof(KameraTepmesi), "fov");
        for (int i = 0; i < azami; i++)
        {
            float fv = (float)fovF.GetValue(KameraTepmesi.Instance);
            if (DarbeBuyuk < 0.005f && Mathf.Abs(fv) < 0.002f) yield break;
            yield return 1;
        }
    }

    // ---------------------------------------------------------------- F1 sarjor / kutu titresimi
    static IEnumerator F1()
    {
        foreach (int no in new[] { 0, 2 })
        {
            SilahSec(no);
            yield return 30;
            SarjorDoldur(no);
            var s = Silah(no);
            int sarjor = Al<int>(s, "sarjorMermi");
            Yaz(s, "kalanMermi", Mathf.Max(0, sarjor - 3));
            int toplam0 = Al<int>(s, "toplamMermi");
            for (int i = 0; i < 300 && !s.atesEdebilirMi; i++) yield return 1;
            yield return Sakin();
            float yaw0 = fpc.transform.eulerAngles.y, pitch0 = Pitch();
            SilahTemel.TestSarjorIstegi = true;
            float t0 = Time.time, sure = -1f, tepe = 0f;
            bool basladi = false;
            var iz = new StringBuilder();
            for (int f = 0; f < 600; f++)
            {
                yield return 1;
                float d = DarbeBuyuk;
                tepe = Mathf.Max(tepe, d);
                if (d > 0.03f && f % 2 == 0) iz.Append($"{Time.time - t0:F2}:{d:F2} ");
                if (SilahTemel.SarjorDegisiyorMu) basladi = true;
                else if (basladi) { sure = Time.time - t0; break; }
            }
            yield return 18;
            float son = DarbeBuyuk;
            string ad = s.GetType().Name;
            L($"F1 {ad}: sarjor suresi {sure:F2} sn, darbe izi {iz}");
            Kontrol(tepe >= 0.05f && tepe <= 0.8f, $"F1 {ad}: sarjorde darbe tepesi {tepe:F3} (0.05-0.8)");
            Kontrol(son < 0.02f, $"F1 {ad}: 0.6 sn sonra darbe {son:F4} < 0.02");
            Kontrol(Mathf.Abs(Mathf.DeltaAngle(yaw0, fpc.transform.eulerAngles.y)) < 0.01f && Mathf.Abs(Pitch() - pitch0) < 0.01f,
                    $"F1 {ad}: nisan kaymadi (yaw {Mathf.DeltaAngle(yaw0, fpc.transform.eulerAngles.y):F4}, pitch {Pitch() - pitch0:F4})");
            Kontrol(Al<int>(s, "kalanMermi") == sarjor && Al<int>(s, "toplamMermi") == toplam0 - 3, $"F1 {ad}: mermi sayilari dogru ({Al<int>(s, "kalanMermi")} / {Al<int>(s, "toplamMermi")})");
        }
        // kutu alma
        SilahSec(0);
        yield return 30;
        yield return Sakin();
        var k = Silah(0);
        Cagir(k, "KutuSesi", 0);
        float kt = 0f;
        for (int f = 0; f < 20; f++) { yield return 1; kt = Mathf.Max(kt, DarbeBuyuk); }
        Kontrol(kt >= 0.05f && kt <= 0.8f, $"F1 kutu: darbe tepesi {kt:F3} (0.05-0.8)");
        yield return Sakin();
        // duraklatmada yok
        GameManager.isGamePaused = true;
        Cagir(k, "KutuSesi", 0);
        float kp = 0f;
        for (int f = 0; f < 10; f++) { yield return 1; kp = Mathf.Max(kp, DarbeBuyuk); }
        GameManager.isGamePaused = false;
        Kontrol(kp < 0.01f, $"F1 kutu: duraklatmada titresim yok ({kp:F4})");
    }

    // ---------------------------------------------------------------- F2 patlama gorus acisi
    static IEnumerator F2()
    {
        SilahSec(0);
        yield return 20;
        var kt = KameraTepmesi.Instance;
        var fovF = Alan(typeof(KameraTepmesi), "fov");
        var vcam = Object.FindObjectOfType<CinemachineVirtualCamera>();
        var ba = BombaAtici.Instance;
        float yaw0 = fpc.transform.eulerAngles.y, pitch0 = Pitch();
        var tepeler = new Dictionary<string, float>();
        foreach (var (ad, mesafe, adet, zoom) in new[] { ("5m", 5f, 1, 1f), ("10m", 10f, 1, 1f), ("20m", 20f, 1, 1f), ("5m_x5", 5f, 5, 1f), ("5m_durbun", 5f, 1, 4f) })
        {
            yield return Sakin();
            yield return 5;
            float taban = vcam != null ? vcam.m_Lens.FieldOfView : 0f;
            Sniper.ZoomOrani = zoom;
            Vector3 p = cam.transform.position + Ileri * mesafe;
            for (int i = 0; i < adet; i++) ba.PatlamaSarsintisi(p);
            float tepe = 0f, darbe = 0f; bool nan = false;
            for (int f = 0; f < 30; f++)
            {
                yield return 1;
                float fv = (float)fovF.GetValue(kt);
                if (float.IsNaN(fv) || float.IsNaN(kt.Darbe.x) || (vcam != null && float.IsNaN(vcam.m_Lens.FieldOfView))) nan = true;
                tepe = Mathf.Max(tepe, fv);
                darbe = Mathf.Max(darbe, kt.Darbe.magnitude);
            }
            Sniper.ZoomOrani = 1f;
            float sonFov = (float)fovF.GetValue(kt), sonDarbe = kt.Darbe.magnitude;
            float lens = vcam != null ? vcam.m_Lens.FieldOfView - taban : 0f;
            tepeler[ad] = tepe;
            L($"F2 {ad}: gorus acisi tepesi {tepe:F3} derece, darbe tepesi {darbe:F3}, 1 sn sonra fov {sonFov:F4} darbe {sonDarbe:F4} lens farki {lens:F4}");
            Kontrol(!nan, $"F2 {ad}: NaN yok");
            Kontrol(Mathf.Abs(sonFov) < 0.01f && sonDarbe < 0.02f && Mathf.Abs(lens) < 0.01f, $"F2 {ad}: 1 sn'de tam donus");
            if (ad == "5m") Kontrol(tepe >= 1.2f && tepe <= 2.2f, $"F2 5 m: tepe {tepe:F3} (1.2-2.2)");
            if (ad == "20m") Kontrol(tepe < 0.3f, $"F2 20 m: tepe {tepe:F3} < 0.3");
            if (ad == "5m_x5") Kontrol(tepe <= 3f, $"F2 5 ayni anda patlama: tepe {tepe:F3} <= 3");
            if (ad == "5m_durbun" && tepeler.TryGetValue("5m", out float t5)) Kontrol(Mathf.Abs(tepe - t5 / 4f) <= 0.15f * t5 / 4f + 0.01f, $"F2 durbunde: tepe {tepe:F3} ~ {t5 / 4f:F3} (zoom 4)");
        }
        Kontrol(Mathf.Abs(Mathf.DeltaAngle(yaw0, fpc.transform.eulerAngles.y)) < 0.01f && Mathf.Abs(Pitch() - pitch0) < 0.01f,
                $"F2: nisan kaymadi (yaw {Mathf.DeltaAngle(yaw0, fpc.transform.eulerAngles.y):F4}, pitch {Pitch() - pitch0:F4})");
    }

    // ---------------------------------------------------------------- F3 pompali coklu oldurme
    static readonly List<Dusman> zombiler = new List<Dusman>();
    static void Temizle()
    {
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        zombiler.Clear();
    }
    static IEnumerator Zombiler(int adet)
    {
        Temizle();
        yield return 2;
        var prefab = gm.Stages[0].enemyPrefabs[0];
        Vector3 on = cam.transform.position + Ileri * 4f;
        Vector3 sag = Vector3.Cross(Vector3.up, Ileri);
        for (int i = 0; i < adet; i++)
        {
            Cagir(gm, "DusmanOlustur", prefab);
            var d = Dusman.Hepsi.Last();
            Vector3 p = on + sag * (adet == 1 ? 0f : (i == 0 ? -0.35f : 0.35f));
            var ajan = d.GetComponent<NavMeshAgent>();
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) { if (ajan != null) ajan.Warp(h.position); else d.transform.position = h.position; }
            d.transform.rotation = Quaternion.LookRotation(-Ileri);
            if (ajan != null && ajan.isOnNavMesh) ajan.isStopped = true;
            zombiler.Add(d);
        }
        yield return 4;
        foreach (var d in zombiler) { d.heal = 1f; if (d.GetComponent<NavMeshAgent>() is NavMeshAgent a && a.isOnNavMesh) a.isStopped = true; }
        Physics.SyncTransforms();
    }

    static Vector3 PompaliHedef(bool havaya)
    {
        var canli = zombiler.Where(z => z != null).ToList();
        if (havaya || canli.Count == 0) return cam.transform.position + Ileri * 10f + Vector3.up * 8f;
        return canli.Aggregate(Vector3.zero, (a, z) => a + z.GovdeSiniri.center) / canli.Count;
    }

    // oyunun izin verdigi an: pompa bitti (atesEdebilirMi) ve atis araligi doldu
    const string AralikAlani = "ıcerideAtesSıklıgı";
    static bool AtisIzinli() { var p = Silah(1); return p.atesEdebilirMi && Time.time > Al<float>(p, AralikAlani); }

    // nisan her kare sabitlenir (tepme kaldirmasin); izin gelip kamera hedefe 1 dereceden yakin oturunca oyunun kendi TetikCek'i ile ates
    static float BakisAcisi(Vector3 hedef) => Vector3.Angle(cam.transform.forward, hedef - cam.transform.position);
    static IEnumerator PompaliAt(bool cift, bool havaya)
    {
        var p = (Pompalı)Silah(1);
        bool oturdu = false;
        for (int i = 0; i < 900; i++)
        {
            Vector3 h = PompaliHedef(havaya);
            if (AtisIzinli() && BakisAcisi(h) < 1f) { oturdu = true; break; }
            Bak(h);
            YavasIzle();
            yield return 1;
        }
        if (!oturdu) L($"UYARI pompali: kamera / izin 900 karede oturmadi (aci {BakisAcisi(PompaliHedef(havaya)):F2})");
        YavasIzle();
        Physics.SyncTransforms();
        if (Al<int>(p, "kalanMermi") < 2) SarjorDoldur(1);
        Yaz(p, "ciftIstek", cift);
        sonAtis = Time.unscaledTime;
        Cagir(p, "TetikCek");
        Yaz(p, "ciftIstek", false);
        atisKare = kare; izinBekle = true;
        KayipAtis();
    }

    // oyunun kendi ates kadansi: atistan sonra AtisIzinli ilk dogru oldugu an (kurulum / kamera beklemesinden bagimsiz), her tikte
    static bool izinBekle;
    static int atisKare;
    static readonly List<(int kare, float sn)> kadans = new List<(int, float)>();
    static void IzinIzle()
    {
        if (!izinBekle || gm == null) return;
        try { if (!AtisIzinli()) return; } catch { izinBekle = false; return; }
        izinBekle = false;
        kadans.Add((kare - atisKare, Time.unscaledTime - sonAtis));
    }
    static string KadansYaz(List<(int kare, float sn)> k) => k.Count == 0 ? "-" :
        $"ort {k.Average(x => x.kare):F1} kare / {k.Average(x => x.sn):F3} sn (kareler {string.Join(" ", k.Select(x => x.kare))})";

    static float sonAtis, yavasBas = -1f, enUzunYavas;
    static int yavasKare, enUzunYavasKare, yavasSonKare = -1;
    static bool yavasTik;
    static void YavasIzle()
    {
        // karede bir kez (tik de cagirir)
        if (kare == yavasSonKare) return;
        yavasSonKare = kare;
        if (Time.timeScale < 0.999f) { if (yavasBas < 0f) { yavasBas = Time.unscaledTime; yavasKare = 0; } yavasKare++; }
        else if (yavasBas >= 0f) { enUzunYavas = Mathf.Max(enUzunYavas, Time.unscaledTime - yavasBas); enUzunYavasKare = Mathf.Max(enUzunYavasKare, yavasKare); yavasBas = -1f; }
    }

    // atistan sonra her tik (kare sonu) unscaledTime + zaman olcegi; ilk ornek atis anininki
    static IEnumerator ZamanIzi(int kareSayisi, List<(float t, float s)> iz)
    {
        iz.Add((Time.unscaledTime, Time.timeScale));
        for (int f = 0; f < kareSayisi; f++) { yield return 1; iz.Add((Time.unscaledTime, Time.timeScale)); }
    }

    // Fable 08.12: saat unscaledTime (ZamanDurdurma'nin saati), baslangic zamanin 1'in altina indigi ilk kare.
    // her vakada: sure dolmadan onceki her karede < 1, dolduktan sonraki ilk karede tam 1. Isinmis vakada pencere + bitiren kare <= 0.03 sn
    // (gecersizse en cok 3 deneme). Soguk vaka (oturumun ilk cift oldurmesi) ayri satir: pencere uygulanmaz, kare suresi bilgi.
    static IEnumerator F3Vaka(string ad, int adet, bool cift, bool havaya, float dur, bool soguk, float enDusukMin, float enDusukMax, float sureMin, float sureMax)
    {
        int deneme = soguk || dur <= 0f ? 1 : 3;
        for (int d = 1; d <= deneme; d++)
        {
            yield return Zombiler(adet);
            yield return 30;
            yield return PompaliAt(cift, havaya);
            var iz = new List<(float t, float s)>();
            yield return ZamanIzi(60, iz);
            int olen = zombiler.Count(z => z == null || z.OlduMu);
            float enDusuk = iz.Min(x => x.s);
            int i0 = iz.FindIndex(x => x.s < 0.999f);
            float bas = i0 >= 0 ? iz[i0].t : 0f;
            int ilkBir = i0 >= 0 ? iz.FindIndex(i0, x => x.s >= 0.999f) : -1;
            float sure = i0 < 0 ? 0f : ilkBir >= 0 ? iz[ilkBir].t - bas : -1f;
            float bitiren = ilkBir > 0 ? iz[ilkBir].t - iz[ilkBir - 1].t : -1f;
            string tag = deneme > 1 ? $" (deneme {d})" : "";
            L($"F3 {ad}{tag}: olen {olen} / {adet}, en dusuk zaman {enDusuk:F3}, 1'in altinda {sure:F3} sn, yavasligi bitiren kare {bitiren:F3} sn; iz "
              + string.Join(" ", iz.Take(Math.Max(2, (ilkBir >= 0 ? ilkBir : 8) + 2)).Select(x => $"{(x.t - iz[0].t):F3}:{x.s:F2}")));
            if (olen != adet) { Kontrol(false, $"F3 {ad}: OLCULEMEDI, atis beklenen sayida oldurmedi ({olen} / {adet})"); yield break; }
            if (dur <= 0f)
            {
                Kontrol(enDusuk >= enDusukMin - 0.001f && enDusuk <= enDusukMax + 0.001f, $"F3 {ad}: en dusuk zaman olcegi {enDusuk:F3} ({enDusukMin:F2}-{enDusukMax:F2})");
                Kontrol(i0 < 0, $"F3 {ad}: yavaslik yok ({sure:F3} sn)");
                yield break;
            }
            if (i0 < 0 || ilkBir < 0) { Kontrol(false, $"F3 {ad}: yavaslik {(i0 < 0 ? "hic baslamadi" : "bitmedi")}"); yield break; }
            // kare kapisi: sure dolmadan onceki her ornek < 1, dolduktan sonraki ilk ornek tam 1
            int k = iz.FindIndex(i0, x => x.t >= bas + dur);
            bool onceAlt = true;
            for (int i = i0; i < (k < 0 ? iz.Count : k); i++) if (iz[i].s >= 0.999f) onceAlt = false;
            bool sonraBir = k >= 0 && iz[k].s == 1f;
            Kontrol(onceAlt && sonraBir, $"F3 {ad}: {dur:F2} sn dolmadan her karede < 1 ({onceAlt}), dolduktan sonraki ilk karede tam 1.0 ({(k >= 0 ? iz[k].s.ToString("F4", IC) : "-")})");
            Kontrol(enDusuk >= enDusukMin - 0.001f && enDusuk <= enDusukMax + 0.001f, $"F3 {ad}: en dusuk zaman olcegi {enDusuk:F3} ({enDusukMin:F2}-{enDusukMax:F2})");
            if (soguk) { L($"BILGI F3 {ad}: soguk vaka, yavasligi bitiren kare {bitiren:F3} sn (pencere uygulanmaz)"); yield break; }
            if (bitiren > 0.03f)
            {
                L($"GECERSIZ F3 {ad} deneme {d}: yavasligi bitiren kare {bitiren:F3} sn > 0.03, yeniden olculuyor");
                if (d == deneme) Kontrol(false, $"F3 {ad}: {deneme} denemenin ucu de gecersiz (bitiren kare > 0.03 sn)");
                continue;
            }
            Kontrol(sure >= sureMin - 0.001f && sure <= sureMax + 0.009f, $"F3 {ad}: yavas sure {sure:F3} sn ({sureMin:F2}-{sureMax:F2})");
            yield break;
        }
    }

    static IEnumerator F3()
    {
        Time.captureFramerate = 120;
        Yaz(gm, "remainingEnemy", 999);
        SilahSec(1);
        yield return 60;
        SarjorDoldur(1);
        // 08.12: F3 tam kuyrukta cift_namlu_tek'te 3 gecersiz olcum -> Fable kurali, Pompali.cs geri alindi.
        // Simdi beklenti: pompali hicbir vakada zamani yavaslatmaz (geri alma dogrulamasi); 20 atis kadansi iska ile ayni kalir.
        yield return F3Vaka("soguk_iki_oldurme", 2, false, false, 0f, true, 1f, 1f, 0f, 0f);
        foreach (var (ad, adet, cift, havaya, dur, enDusukMin, enDusukMax, sureMin, sureMax) in new[]
                 {
                     ("iki_oldurme", 2, false, false, 0f, 1f, 1f, 0f, 0f),
                     ("tek_oldurme", 1, false, false, 0f, 1f, 1f, 0f, 0f),
                     ("iska", 0, false, true, 0f, 1f, 1f, 0f, 0f),
                     ("cift_namlu_tek", 1, true, false, 0f, 1f, 1f, 0f, 0f),
                     ("cift_namlu_iki", 2, true, false, 0f, 1f, 1f, 0f, 0f),
                 })
            yield return F3Vaka(ad, adet, cift, havaya, dur, false, enDusukMin, enDusukMax, sureMin, sureMax);
        // 20 art arda (tetik basili gibi: oyun izin verdigi an ates): oldurmesiz atis araligi vs iki oldurmeli
        Time.captureFramerate = 60;
        yield return 10;
        Temizle();
        var iskaAra = new List<float>();
        var iskaKare = new List<int>();
        float onceki = -1f; int oncekiKare = -1;
        // onceki vakanin bekleyen kadansi buraya karismasin
        izinBekle = false;
        kadans.Clear();
        for (int i = 0; i < 7; i++)
        {
            yield return PompaliAt(false, true);
            if (onceki >= 0f) { iskaAra.Add(sonAtis - onceki); iskaKare.Add(atisKare - oncekiKare); }
            onceki = sonAtis; oncekiKare = atisKare;
        }
        for (int f = 0; f < 60 && izinBekle; f++) yield return 1;
        var iskaKadans = new List<(int, float)>(kadans);
        // denetim: tek oldurme (F3 yok), ayni kurulum akisi
        kadans.Clear();
        var tekAra = new List<float>(); var tekKare = new List<int>();
        onceki = -1f; oncekiKare = -1;
        for (int i = 0; i < 7; i++)
        {
            yield return Zombiler(1);
            yield return PompaliAt(false, false);
            if (onceki >= 0f) { tekAra.Add(sonAtis - onceki); tekKare.Add(atisKare - oncekiKare); }
            onceki = sonAtis; oncekiKare = atisKare;
            for (int f = 0; f < 4; f++) yield return 1;
        }
        for (int f = 0; f < 60 && izinBekle; f++) yield return 1;
        var tekKadans = new List<(int, float)>(kadans);
        kadans.Clear();
        var oldurmeAra = new List<float>(); var oldurmeKare = new List<int>();
        enUzunYavas = 0f; yavasBas = -1f; enUzunYavasKare = 0; yavasKare = 0; yavasTik = true;
        kayiplar.Clear(); yavasKareSure.Clear(); atisKayip = 0f; kayipAtisVar = false; tikOncekiT = -1f;
        onceki = -1f; oncekiKare = -1;
        int gecerli = 0;
        for (int i = 0; i < 20; i++)
        {
            // zombiler pompa surerken kurulur (6 kare < pompa), atis izin gelince
            yield return Zombiler(2);
            yield return PompaliAt(false, false);
            if (onceki >= 0f) { oldurmeAra.Add(sonAtis - onceki); oldurmeKare.Add(atisKare - oncekiKare); }
            onceki = sonAtis; oncekiKare = atisKare;
            for (int f = 0; f < 4; f++) { YavasIzle(); yield return 1; }
            if (zombiler.Count(z => z == null || z.OlduMu) == 2) gecerli++;
        }
        for (int f = 0; f < 30; f++) { YavasIzle(); yield return 1; }
        yavasTik = false;
        if (kayipAtisVar) kayiplar.Add(atisKayip);
        var oldKadans = new List<(int, float)>(kadans);
        Temizle();
        L($"BILGI F3 kadans (atistan oyunun ates iznine): iska {KadansYaz(iskaKadans)}; tek oldurme {KadansYaz(tekKadans)}; iki oldurme {KadansYaz(oldKadans)}");
        L($"BILGI F3 atislar arasi kare: iska ort {(iskaKare.Count > 0 ? iskaKare.Average() : 0):F1}, tek oldurme ort {(tekKare.Count > 0 ? tekKare.Average() : 0):F1} ({(tekAra.Count > 0 ? tekAra.Average() : 0):F3} sn), iki oldurme ort {(oldurmeKare.Count > 0 ? oldurmeKare.Average() : 0):F1}; en uzun yavaslik {enUzunYavasKare} kare");
        float yavasOrt = yavasKareSure.Count > 0 ? yavasKareSure.Average() : 0f, kayipEnCok = kayiplar.Count > 0 ? kayiplar.Max() : 0f;
        L($"BILGI F3 duraklama kareleri: {yavasKareSure.Count} kare, ort {yavasOrt * 1000f:F1} ms ({string.Join(" ", yavasKareSure.Take(40).Select(x => (x * 1000f).ToString("F0", IC)))} ms); atis basina sigma(1-zaman)*kare en cok {kayipEnCok:F4} sn, ort {(kayiplar.Count > 0 ? kayiplar.Average() : 0f):F4}");
        float iskaOrt = iskaAra.Count > 0 ? iskaAra.Average() : 0f, oldOrt = oldurmeAra.Count > 0 ? oldurmeAra.Average() : 0f;
        L($"F3 20 atis: {gecerli} / 20 iki oldurmeli, atis araligi (duvar saati, bilgi) iskada {iskaOrt:F3} sn ({string.Join(" ", iskaAra.Select(x => x.ToString("F3", IC)))}), oldurmede {oldOrt:F3} sn, en uzun kesintisiz yavaslik {enUzunYavas:F3} sn");
        Kontrol(enUzunYavas <= 0.1f + 0.017f, $"F3 20 atis: en uzun kesintisiz yavaslik {enUzunYavas:F3} <= 0.1 sn");
        Kontrol(gecerli >= 15, $"F3 20 atis: en az 15 atis iki oldurmeli ({gecerli})");
        // Fable 08.12: +-%10 oyunun ates saatiyle (sabit adim 60, kare), taban iska. Duraklama kareleri 10 ms'nin altindaysa kare sayisi siser: o zaman sigma kapisi
        float iskaK = iskaKadans.Count > 0 ? (float)iskaKadans.Average(x => x.Item1) : 0f, oldK = oldKadans.Count > 0 ? (float)oldKadans.Average(x => x.Item1) : 0f;
        bool kareGecti = iskaK > 0f && oldKadans.Count >= 15 && Mathf.Abs(oldK - iskaK) <= 0.1f * iskaK;
        if (kareGecti || yavasOrt >= 0.010f || yavasKareSure.Count == 0)
            Kontrol(kareGecti, $"F3 20 atis: ates kadansi {oldK:F1} / {iskaK:F1} kare ({(iskaK > 0f ? (oldK / iskaK - 1f) * 100f : 0f):+0.0;-0.0}%, +-%10), {oldKadans.Count} olcum");
        else
            Kontrol(kayipEnCok <= 0.06f, $"F3 20 atis: kare kapisi {oldK:F1} / {iskaK:F1} kacti ama duraklama kareleri {yavasOrt * 1000f:F1} ms < 10: atis basina sigma(1-zaman)*kare en cok {kayipEnCok:F4} <= 0.06 sn");
    }

    // 20 atis boyunca her tik: duraklama karelerinin gercek suresi ve atis basina kayip oyun zamani
    static float tikOncekiT = -1f, tikOncekiS = 1f, atisKayip;
    static bool kayipAtisVar;
    static readonly List<float> kayiplar = new List<float>(), yavasKareSure = new List<float>();
    static void KayipIzle()
    {
        float t = Time.unscaledTime;
        if (tikOncekiT >= 0f && tikOncekiS < 0.999f && t > tikOncekiT) { float dt = t - tikOncekiT; atisKayip += (1f - tikOncekiS) * dt; yavasKareSure.Add(dt); }
        tikOncekiT = t; tikOncekiS = Time.timeScale;
    }
    // atis aninda: onceki atisin kaybi kapanir, bu karenin olcegi atistan sonraki deger
    static void KayipAtis()
    {
        if (!yavasTik) return;
        if (kayipAtisVar) kayiplar.Add(atisKayip);
        atisKayip = 0f; kayipAtisVar = true;
        tikOncekiS = Time.timeScale;
    }

    // ---------------------------------------------------------------- F4 dalga sonu agir cekim
    static IEnumerator F4()
    {
        Time.captureFramerate = 120;
        Temizle();
        yield return 10;
        Yaz(gm, "currentStageIndex", 0);
        Yaz(gm, "remainingEnemy", 1);
        gm.EnemyCounterUpdate(false, null);
        var iz = new List<(float t, float s)>();
        for (int f = 0; f < 72; f++) { yield return 1; iz.Add((Time.unscaledTime, Time.timeScale)); }
        gm.StopAllCoroutines();
        float enDusuk = iz.Min(x => x.s);
        int i0 = iz.FindIndex(x => x.s < 0.999f);
        int i1 = i0 < 0 ? -1 : iz.FindIndex(i0, x => x.s >= 0.999f);
        float sure = i0 >= 0 && i1 >= 0 ? iz[i1].t - iz[i0].t + 1f / 120f : -1f;
        L($"F4: dalga {Al<int>(gm, "currentStageIndex")}, en dusuk zaman {enDusuk:F3}, 1'e donus {sure:F3} sn; iz: " + string.Join(" ", iz.Take(48).Select(x => x.s.ToString("F2", IC))));
        Kontrol(enDusuk >= 0.33f && enDusuk <= 0.37f, $"F4: en dusuk zaman olcegi {enDusuk:F3} (0.33-0.37)");
        Kontrol(sure >= 0.28f && sure <= 0.34f + 0.009f, $"F4: {sure:F3} gercek sn'de 1.0'a donus (0.28-0.34)");
        Kontrol(Mathf.Approximately(Time.timeScale, 1f), $"F4: sonunda zaman 1 ({Time.timeScale:F3})");
        DalgaMolasi.Bitti();
        yield return KartKapansin();
        yield return 60;
        // agir cekimde ESC
        Yaz(gm, "remainingEnemy", 1);
        gm.EnemyCounterUpdate(false, null);
        yield return 12;
        float once = Time.timeScale;
        Cagir(gm, "PauseGame");
        yield return 10;
        float duraklat = Time.timeScale;
        gm.ResumePanel();
        float enAz = 1f;
        for (int f = 0; f < 60; f++) { yield return 1; enAz = Mathf.Min(enAz, Time.timeScale); }
        gm.StopAllCoroutines();
        L($"F4 ESC: once {once:F3}, duraklatmada {duraklat:F3}, devam sonrasi en az {enAz:F3}");
        Kontrol(once < 0.999f, "F4 ESC: ESC agir cekimin icinde basildi");
        Kontrol(Mathf.Approximately(enAz, 1f), $"F4 ESC: devam edince zaman 1'de kaldi ({enAz:F3})");
        DalgaMolasi.Bitti();
        Yaz(gm, "remainingEnemy", 999);
        yield return KartKapansin();
    }

    // ---------------------------------------------------------------- F3 + F4 ayni atis
    // coklu oldurme dalgayi da bitirir: pompali 0.06 / 0.12 yazar, ayni karenin dalga sonunda F4 (0.30 / 0.35) devralir.
    // ara dalga: toplam <= 0.30 sn + 2 kare, tek yavaslik parcasi, sonunda 1.0. son dalga: zafer akisi gelir, zaman 1.0'a doner, panel zamani alir
    static IEnumerator F3F4(bool son)
    {
        string ad = son ? "F3F4 son dalga" : "F3F4 ara dalga";
        Time.captureFramerate = 120;
        Temizle();
        DalgaMolasi.Bitti();
        yield return KartKapansin();
        SilahSec(1);
        yield return 40;
        SarjorDoldur(1);
        yield return Zombiler(2);
        int dalga = son ? gm.Stages.Length - 1 : 0;
        // ara dalga bitince dogan yanki kayittaki atislari tekrarlayip test zombilerini vurabilir: sahneden kaldir
        int yankiN = 0;
        foreach (var y in Object.FindObjectsOfType<Yanki>()) { Object.Destroy(y.gameObject); yankiN++; }
        if (yankiN > 0) L($"{ad}: {yankiN} yanki kaldirildi");
        Yaz(gm, "currentStageIndex", dalga);
        Yaz(gm, "remainingEnemy", 2);
        // ZamanDurdurma sogumasi (0.25 sn) gecsin
        for (int i = 0; i < 40; i++) { Bak(PompaliHedef(false)); yield return 1; }
        // on kosul: iki zombi canli, kalan 2, zaman 1, zafer yok
        int canli = zombiler.Count(z => z != null && !z.OlduMu);
        bool hazir = canli == 2 && Al<int>(gm, "remainingEnemy") == 2 && Mathf.Approximately(Time.timeScale, 1f) && !ZaferSahnesi.Aktif && !gm.OyunBitti;
        if (!hazir)
        {
            Kontrol(false, $"{ad}: OLCULEMEDI, atis oncesi on kosul bozuk (canli {canli}, kalan {Al<int>(gm, "remainingEnemy")}, zaman {Time.timeScale:F3}, zafer {ZaferSahnesi.Aktif}, bitti {gm.OyunBitti})");
            yield break;
        }
        yield return PompaliAt(false, false);
        float t0 = sonAtis;
        var iz = new List<(float t, float s)> { (Time.unscaledTime, Time.timeScale) };
        int kareSayisi = son ? 120 * 7 : 120;
        bool zaferGeldi = false; int zaferKare = -1, panelKare = -1, zdKare = -1;
        float panelOncesi = -1f, panelSonraEnCok = 0f;
        var zdAlan = typeof(ZamanDurdurma).GetField("ornek", SO);
        for (int f = 0; f < kareSayisi; f++)
        {
            yield return 1;
            iz.Add((Time.unscaledTime, Time.timeScale));
            if (ZaferSahnesi.Aktif && !zaferGeldi) { zaferGeldi = true; zaferKare = f; }
            var zd = zdAlan != null ? zdAlan.GetValue(null) as ZamanDurdurma : null;
            bool zdAktif = zd != null && Al<bool>(zd, "aktif");
            if (zaferGeldi && zdAktif) zdKare = f;
            if (son)
            {
                bool panel = gm.OyunBitti && GameManager.isGamePaused && !ZaferSahnesi.Aktif;
                if (panel && panelKare < 0) { panelKare = f; panelOncesi = iz[iz.Count - 2].s; }
                if (panelKare >= 0) { panelSonraEnCok = Mathf.Max(panelSonraEnCok, Time.timeScale); if (f - panelKare >= 30) break; }
            }
        }
        int olen = zombiler.Count(z => z == null || z.OlduMu);
        // yavaslik parcalari
        int parca = 0; float ilk = -1f, donus = -1f, enDusuk = 1f;
        bool altta = false;
        int sinir = son && panelKare >= 0 ? panelKare + 1 : iz.Count;
        for (int i = 0; i < sinir && i < iz.Count; i++)
        {
            enDusuk = Mathf.Min(enDusuk, iz[i].s);
            bool a = iz[i].s < 0.999f;
            if (a && !altta) { parca++; if (ilk < 0f) ilk = iz[i].t; }
            if (!a && altta && donus < 0f) donus = iz[i].t;
            altta = a;
        }
        L($"{ad}: olen {olen} / 2, dalga {Al<int>(gm, "currentStageIndex")}, en dusuk zaman {enDusuk:F3}, yavaslik parcasi {parca}, atistan 1.0'a {(donus >= 0f ? donus - t0 : -1f):F3} sn; iz: "
          + string.Join(" ", iz.Take(48).Select(x => x.s.ToString("F2", IC))));
        // Fable 08.12: saat unscaledTime, baslangic zamanin 1'in altina indigi ilk ornek; 0.30 dolduktan sonra en cok 2 (gercek) kare icinde 1.0
        int i0z = iz.FindIndex(x => x.s < 0.999f);
        int k30 = i0z >= 0 ? iz.FindIndex(i0z, x => x.t >= iz[i0z].t + 0.30f) : -1;
        int kD = i0z >= 0 ? iz.FindIndex(i0z, x => x.s >= 0.999f) : -1;
        if (!son && kD >= 0)
            L($"BILGI {ad}: baslangic {i0z}. ornek, 0.30 sn {k30}. ornekte doldu, 1.0 {kD}. ornekte ({kD - k30} kare sonra); kare sureleri " + string.Join(" ", iz.Skip(1).Take(Math.Max(0, kD)).Select((x, i) => (x.t - iz[i].t).ToString("F3", IC))));
        if (olen != 2) { Kontrol(false, $"{ad}: OLCULEMEDI, tek atista iki oldurme olmadi ({olen} / 2)"); }
        else if (!son)
        {
            Kontrol(Al<int>(gm, "currentStageIndex") == 1, $"{ad}: atis dalgayi bitirdi (dalga {Al<int>(gm, "currentStageIndex")})");
            Kontrol(parca == 1, $"{ad}: tek yavaslik parcasi, cift duraklama yok ({parca})");
            Kontrol(k30 >= 0 && kD >= 0 && kD - k30 <= 2, $"{ad}: 0.30 sn dolduktan sonra {(k30 >= 0 && kD >= 0 ? kD - k30 : -1)} kare icinde 1.0 (<= 2 kare; duvar saati {(donus >= 0f ? donus - t0 : -1f):F3} sn)");
            Kontrol(Mathf.Approximately(Time.timeScale, 1f), $"{ad}: sonunda zaman tam 1.0 ({Time.timeScale:F4})");
        }
        else
        {
            Kontrol(zaferGeldi && zaferKare <= 3, $"{ad}: zafer akisi geldi ({zaferKare}. kare)");
            Kontrol(zdKare <= 2, $"{ad}: zafer sahnesi zamani aldi, ZamanDurdurma birakti (son etkin kare {zdKare})");
            Kontrol(panelKare >= 0, $"{ad}: zafer paneli acildi ({panelKare}. kare, {(panelKare >= 0 ? iz[panelKare + 1].t - t0 : -1f):F2} sn)");
            Kontrol(Mathf.Approximately(panelOncesi, 1f), $"{ad}: panelden once zaman 1.0'a dondu ({panelOncesi:F4})");
            Kontrol(panelKare >= 0 && panelSonraEnCok == 0f, $"{ad}: panel acikken zaman 0'da kaldi, arkada oyun akmiyor (en cok {panelSonraEnCok:F3})");
        }
        if (!son)
        {
            gm.StopAllCoroutines();
            DalgaMolasi.Bitti();
            Yaz(gm, "remainingEnemy", 999);
            yield return KartKapansin();
            Temizle();
        }
        Time.captureFramerate = 30;
    }

    // ---------------------------------------------------------------- F5 boss sarsintisi
    static IEnumerator Bekle2(BossZombi bz, BombaAtici ba, int azami = 200)
    {
        for (int i = 0; i < azami && (Al<Coroutine>(bz, "sarsinti") != null || Al<Coroutine>(ba, "sarsinti") != null); i++) yield return 1;
        yield return 2;
    }

    static IEnumerator F5()
    {
        Temizle();
        yield return 10;
        var ba = BombaAtici.Instance;
        var takip = Al<Cinemachine3rdPersonFollow>(ba, "kameraTakip");
        if (takip == null) { Kontrol(false, "F5: kamera takibi yok"); yield break; }
        Vector3 dinlenme = takip.ShoulderOffset;
        Kontrol((ba.KameraDinlenme - dinlenme).magnitude < 1e-6f && ba.KameraDinlenmeVar, $"F5: bombacinin dinlenme degeri sahne basindaki omuz ({ba.KameraDinlenme})");
        var prefab = gm.Stages.Select(s => s.bossPrefab).LastOrDefault(p => p != null);
        if (prefab == null) { Kontrol(false, "F5: boss kalibi yok"); yield break; }
        // patlamanin sarsintisi surerken boss dogar
        ba.PatlamaSarsintisi(cam.transform.position + Ileri * 3f);
        yield return 3;
        Vector3 yer = cam.transform.position + Ileri * 7f;
        if (NavMesh.SamplePosition(yer, out NavMeshHit h, 4f, NavMesh.AllAreas)) yer = h.position;
        var boss = Object.Instantiate(prefab, yer, Quaternion.LookRotation(-Ileri));
        yield return 3;
        var bz = boss.GetComponent<BossZombi>();
        Vector3 yakalanan = Al<Vector3>(bz, "kameraDinlenme");
        L($"F5: boss dogarken yakaladigi omuz farki {(yakalanan - dinlenme).magnitude:F4}");
        foreach (var a in boss.GetComponentsInChildren<NavMeshAgent>()) if (a.isOnNavMesh) a.isStopped = true;
        foreach (var an in boss.GetComponentsInChildren<Animator>()) an.enabled = false;
        foreach (var k in boss.GetComponents<MonoBehaviour>()) if (k is BossKukremesi || k is BossSersemleme) k.enabled = false;
        Cagir(bz, "Sars", 0.12f, 0.6f);
        yield return Bekle2(bz, ba);
        Kontrol((takip.ShoulderOffset - dinlenme).magnitude < 1e-5f, $"F5: patlama ustune dogan boss sonrasi omuz yerinde ({(takip.ShoulderOffset - dinlenme).magnitude:E1})");
        // 20 tekrar: boss sarsilmis omzu yakalamis gibi
        int temiz = 0; float enKotu = 0f;
        for (int r = 0; r < 20; r++)
        {
            ba.PatlamaSarsintisi(cam.transform.position + Ileri * 3f);
            yield return 2 + r % 4;
            Yaz(bz, "kameraDinlenme", takip.ShoulderOffset);
            Cagir(bz, "Sars", 0.12f, 0.6f);
            if (r % 2 == 1) { yield return 3; ba.PatlamaSarsintisi(cam.transform.position + Ileri * 4f); }
            yield return Bekle2(bz, ba);
            float fark = (takip.ShoulderOffset - dinlenme).magnitude;
            enKotu = Mathf.Max(enKotu, fark);
            if (fark < 1e-5f) temiz++;
        }
        Kontrol(temiz == 20, $"F5: 20 tekrarda omuz yerine dondu ({temiz} / 20, en kotu {enKotu:E1})");
        Yaz(bz, "kameraDinlenme", dinlenme);
        // Fable 08.12: gurultu kismi geri alindi (eski Random.Range), RMS / sicrama olcumu yayin sonrasina
        Kontrol((takip.ShoulderOffset - dinlenme).magnitude < 1e-5f, "F5: olcum sonunda omuz yerinde");
        Time.captureFramerate = 30;
        Object.Destroy(boss);
        yield return 5;
        gm.Hud.BossBariGizle();
        Kontrol((takip.ShoulderOffset - dinlenme).magnitude < 1e-5f, "F5: boss silinince omuz yerinde");
    }
}
