using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (yalniz kopyada, ses kapali): 07.12 gece Fable B2 / B3a kapisi. Iki haritada jeneratorlerin ortasindan ~20 m'de
// 0-360 derece (2 derece adim) x egim -20 / 0 / +20 bakis. Her bakista: ayni kenarda disaridaki iki savunma isaretinin araligi
// (yan kenar 120, ust / alt 150; 2 birim pay), yakinken sira degisimi, iki isaret halkasinin ust uste binmesi (bilgi), kutu isareti
// yazisinin ekran disina tasmasi (kutu isaretleri hep "yeni" tutulur: uzun ad). Sonda arka / sol / sag kareleri. -ksOut <klasor> [-dil tr|en]
public static class KenarSupurmeTest
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float YanAralik = 120f, UstAralik = 150f, SavunmaKenar = 72f, UstBosluk = 210f, AltBosluk = 395f;
    static GameManager gm, oncekiGm;
    static Camera cam;
    static FirstPersonController fpc;
    static int asama, asamaBas, ornek;
    static Vector3 merkez, konum;

    // olcumler (harita basina)
    static int bakis, ayniKenar, aralikHata, siraDegisimi, halkaBinme, kutuTasma, kutuOlcum;
    static float enAzAralik;
    // cift basina onceki bakistaki kenar + fark (sira degisimi icin)
    static readonly System.Collections.Generic.Dictionary<(int, int), (int kenar, float fark)> onceki = new System.Collections.Generic.Dictionary<(int, int), (int, float)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object F(object o, string ad) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, O); if (f != null) return f.GetValue(o); t = t.BaseType; } return null; }
    static void FY(object o, string ad, object v) { var t = o.GetType(); while (t != null) { var f = t.GetField(ad, O); if (f != null) { f.SetValue(o, v); return; } t = t.BaseType; } }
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
        cikti = Arg("-ksOut") ?? "E:/ptz_out/kenar_supurme";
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
            if (kare > 30000) { L("ZAMAN ASIMI asama " + asama); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static int A => kare - asamaBas;
    static int alt, enCokEtkin;
    static void Ilerle() { asama++; asamaBas = kare; ornek = 0; alt = 0; }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    static RenderTexture hedefRt;
    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = 0.5f;
        }
        cam.cullingMask |= 1 << 5;
        if (hedefRt == null) hedefRt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = hedefRt;
    }

    static void Cek(string etiket)
    {
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = hedefRt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, etiket + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare: " + etiket);
    }

    // oyuncu jeneratorlerin ortasindan 20 m uzaga (dogus yonunde)
    static void Yerles()
    {
        merkez = Vector3.zero;
        int n = 0;
        foreach (var s in SavunmaNoktasi.Hepsi) if (s != null) { merkez += s.transform.position; n++; }
        if (n > 0) merkez /= n;
        Vector3 p = fpc.transform.position, yon = p - merkez; yon.y = 0f;
        if (yon.sqrMagnitude < 0.01f) yon = Vector3.forward;
        konum = merkez + yon.normalized * 20f; konum.y = p.y;
        var cc = fpc.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        fpc.transform.position = konum;
        if (cc != null) cc.enabled = true;
        L($"savunma noktasi {n}, merkez {merkez}, oyuncu {konum} (uzaklik {Vector3.Distance(new Vector3(merkez.x, konum.y, merkez.z), konum):F1} m)");
    }

    static void Bak(float yaw, float egim)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, egim);
    }

    static float MerkezYaw() { Vector3 d = merkez - konum; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

    static void Sifirla() { bakis = ayniKenar = aralikHata = siraDegisimi = halkaBinme = kutuTasma = kutuOlcum = enCokEtkin = 0; enAzAralik = float.MaxValue; onceki.Clear(); }

    // 3 egim x 180 yon; her bakis 3 kare (kamera + isaret LateUpdate'i otursun), 3. karede olc
    static readonly float[] Egimler = { -20f, 0f, 20f };
    static bool Supur(string onek)
    {
        int toplam = Egimler.Length * 180;
        if (ornek >= toplam)
        {
            L($"{onek}: bakis {bakis}, ayni kenarda cift {ayniKenar}, en az aralik {(enAzAralik == float.MaxValue ? 0f : enAzAralik):F1}, aralik hatasi {aralikHata}, " +
              $"yakinken sira degisimi {siraDegisimi}, halka binmesi (bilgi) {halkaBinme}, kutu yazisi olcum {kutuOlcum} / ekrandan tasan {kutuTasma}");
            // tek isaretli haritada cift olmaz; iki isaret varsa supurme en az bir kez ayni kenara dusurmeli (yoksa test bos gecer)
            if (enCokEtkin >= 2) Kontrol(ayniKenar > 0, $"{onek}: supurmede iki isaret ayni kenara dustu ({ayniKenar} olcum)");
            else L($"{onek}: ayni anda en cok {enCokEtkin} savunma isareti etkin, cift olcumu yok");
            Kontrol(aralikHata == 0, $"{onek}: ayni kenarda disaridaki iki savunma isareti en az hedef - 2 aralikli (en az {(enAzAralik == float.MaxValue ? 0f : enAzAralik):F1})");
            Kontrol(siraDegisimi == 0, $"{onek}: yakinken sira degisimi 0 ({siraDegisimi})");
            Kontrol(kutuOlcum > 0 && kutuTasma == 0, $"{onek}: kutu isareti yazisi ekran icinde ({kutuOlcum} olcum, tasan {kutuTasma})");
            return true;
        }
        int adim = alt++ % 3;
        float egim = Egimler[ornek / 180], yaw = MerkezYaw() + (ornek % 180) * 2f;
        // egim degisince bakis 358 dereceden geri sicrar: sira karsilastirmasi bastan
        if (adim == 0 && ornek % 180 == 0) onceki.Clear();
        if (adim == 0) { Bak(yaw, egim); KutulariYenile(); return false; }
        if (adim == 1) { KutulariYenile(); return false; }
        Olc(onek, yaw, egim);
        ornek++;
        return false;
    }

    // kutu isaretleri "yeni" kalsin: yazi uzun ad ("ONARIM KITI · 47 m")
    static void KutulariYenile()
    {
        var ki = Object.FindObjectOfType<KutuIsaretleri>();
        if (ki == null) return;
        foreach (var i in (IList)F(ki, "isaretler")) FY(i, "dogus", Time.unscaledTime - 1f);
    }

    static void Olc(string onek, float yaw, float egim)
    {
        bakis++;
        var si = Object.FindObjectOfType<SavunmaIsaretleri>();
        if (si == null) return;
        var alan = (RectTransform)si.transform;
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(SavunmaKenar, SavunmaKenar);
        var liste = ((IList)F(si, "isaretler")).Cast<object>().ToList();
        var etkin = liste.Where(i => ((RectTransform)F(i, "kok")).gameObject.activeSelf).ToList();
        enCokEtkin = Mathf.Max(enCokEtkin, etkin.Count);
        // kenar: ok acikken (disarida) yan / ust / alt; isaret ekranda ise 0 (eski kodda alan yok, konumdan bulunur)
        int Kenar(object i)
        {
            var kok = (RectTransform)F(i, "kok"); var ok = (RectTransform)F(i, "ok");
            if (ok == null || !ok.gameObject.activeSelf) return 0;
            Vector2 p = kok.anchoredPosition;
            return Mathf.Abs(p.x) >= yari.x - 1f ? (p.x < 0f ? 1 : 2) : p.y > 0f ? 3 : 4;
        }
        for (int a = 0; a < etkin.Count; a++)
            for (int b = a + 1; b < etkin.Count; b++)
            {
                var anahtar = (liste.IndexOf(etkin[a]), liste.IndexOf(etkin[b]));
                Vector2 p = ((RectTransform)F(etkin[a], "kok")).anchoredPosition, q = ((RectTransform)F(etkin[b], "kok")).anchoredPosition;
                if (Mathf.Abs(p.x - q.x) < 58f && Mathf.Abs(p.y - q.y) < 58f) halkaBinme++;
                int ka = Kenar(etkin[a]), kb = Kenar(etkin[b]);
                if (ka == 0 || ka != kb) { onceki.Remove(anahtar); continue; }
                ayniKenar++;
                bool yan = ka <= 2;
                float hedef = yan ? YanAralik : UstAralik;
                float fark = yan ? p.y - q.y : q.x - p.x;
                enAzAralik = Mathf.Min(enAzAralik, Mathf.Abs(fark));
                if (Mathf.Abs(fark) < hedef - 2f)
                {
                    aralikHata++;
                    if (aralikHata <= 12) L($"  ARALIK {onek} yaw {yaw:F0} egim {egim:F0}: kenar {ka} fark {fark:F1} (hedef {hedef}) {p} / {q}");
                }
                if (onceki.TryGetValue(anahtar, out var o) && o.kenar == ka && Mathf.Abs(o.fark) < hedef + 20f && Mathf.Abs(fark) < hedef + 20f && Mathf.Sign(o.fark) != Mathf.Sign(fark))
                {
                    siraDegisimi++;
                    if (siraDegisimi <= 12) L($"  SIRA {onek} yaw {yaw:F0} egim {egim:F0}: kenar {ka} {o.fark:F1} -> {fark:F1}");
                }
                onceki[anahtar] = (ka, fark);
            }
        // bu bakista hic etkin olmayan ciftler unutulur
        foreach (var k in onceki.Keys.ToList())
            if (k.Item1 < 0 || k.Item2 < 0 || !etkin.Contains(liste[k.Item1]) || !etkin.Contains(liste[k.Item2])) onceki.Remove(k);

        // kutu isareti yazisi ekran icinde mi (yalniz gorunen, yazili isaretler)
        var ki = Object.FindObjectOfType<KutuIsaretleri>();
        if (ki == null) return;
        var kokTuval = alan.GetComponentInParent<Canvas>().rootCanvas;
        var tuval = (RectTransform)kokTuval.transform;
        foreach (var i in (IList)F(ki, "isaretler"))
        {
            var kok = (RectTransform)F(i, "kok");
            var yazi = (TMPro.TextMeshProUGUI)F(i, "yazi");
            if (kok == null || !kok.gameObject.activeInHierarchy || yazi == null || yazi.text.Length == 0 || yazi.color.a < 0.05f) continue;
            yazi.ForceMeshUpdate();
            var b = yazi.textBounds;
            Vector3 w0 = yazi.transform.TransformPoint(b.min), w1 = yazi.transform.TransformPoint(b.max);
            Vector3 l0 = tuval.InverseTransformPoint(w0), l1 = tuval.InverseTransformPoint(w1);
            Rect r = tuval.rect;
            float tas = Mathf.Max(Mathf.Max(r.xMin - Mathf.Min(l0.x, l1.x), Mathf.Max(l0.x, l1.x) - r.xMax), Mathf.Max(r.yMin - Mathf.Min(l0.y, l1.y), Mathf.Max(l0.y, l1.y) - r.yMax));
            kutuOlcum++;
            if (tas > 2f)
            {
                kutuTasma++;
                if (kutuTasma <= 12) L($"  KUTU {onek} yaw {yaw:F0} egim {egim:F0}: '{yazi.text}' ekrandan {tas:F1} tasiyor (konum {kok.anchoredPosition})");
            }
        }
    }

    static void SahneYukle(string ad)
    {
        oncekiGm = GameManager.Instance;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        SceneManager.LoadScene(ad);
    }

    static bool YeniGm() => GameManager.Instance != null && GameManager.Instance != oncekiGm;

    static void Hazirla(string harita)
    {
        Bagla();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        Yerles();
        KutulariDogur();
        Sifirla();
        L($"{harita}: ekran {Screen.width}x{Screen.height}, dil {Dil.Aktif}");
    }

    // kit + bomba kutusu bekleme suresini beklemeden hemen dogsun (kenarda uzun adli kutu yazisi olculsun)
    static void KutulariDogur()
    {
        if (gm.HealthBox != null && gm.HealthBox.AktifKutu == null)
        {
            gm.HealthBox.StopAllCoroutines();
            FY(gm.HealthBox, "waitingToSpawn", false);
            gm.HealthBox.HealtBoxTime = 0;
            gm.HealthBox.healBoxtaken = false;
        }
        if (gm.GranateBoxSpawner != null && gm.GranateBoxSpawner.AktifKutu == null)
        {
            gm.GranateBoxSpawner.StopAllCoroutines();
            FY(gm.GranateBoxSpawner, "waitingToSpawn", false);
            gm.GranateBoxSpawner.GranatetBoxTime = 0;
            gm.GranateBoxSpawner.GranateBoxtaken = false;
        }
        L($"kutular: mermi {MermiKutusu.Hepsi.Count}, kit {(gm.HealthBox != null ? "var" : "yok")}, bomba {(gm.GranateBoxSpawner != null ? "var" : "yok")}");
    }

    // arka / sol / sag (+ cift oldugu ilk bakis) kareleri
    static readonly (float yaw, string ad)[] Kareler = { (180f, "arka"), (90f, "sag"), (-90f, "sol"), (150f, "arka_sag"), (210f, "arka_sol") };
    static bool KareCek(string onek)
    {
        if (ornek >= Kareler.Length) return true;
        var k = Kareler[ornek];
        int adim = alt++ % 12;
        if (adim == 0) { Bak(MerkezYaw() + k.yaw, 0f); return false; }
        KutulariYenile();
        if (adim < 11) return false;
        Cek(onek + "_" + k.ad);
        ornek++;
        return false;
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
                if (A < 20) return;
                if (Supur("k")) Ilerle();
                break;
            case 2:
                if (KareCek("k")) { SahneYukle("SampleScene"); Ilerle(); }
                break;
            case 3:
                if (!YeniGm() || A < 60) return;
                Hazirla("Sehir");
                Ilerle();
                break;
            case 4:
                if (A < 20) return;
                if (Supur("s")) Ilerle();
                break;
            case 5:
                if (KareCek("s")) Bitir();
                break;
        }
    }
}
