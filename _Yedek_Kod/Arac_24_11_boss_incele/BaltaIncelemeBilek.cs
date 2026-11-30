using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 24.11 balta INCELEME izinde iki bilegin bukulmesi + eniyileme (18.11 BaltaBilekTest'in uyarlamasi).
// Kullanici: "balta animasyonunda bilek tamamen kirilmis gibi". -biOpt 1: Inceleme anahtarlari 1..4; bicagin gosterdigi yuz korunur.
// -bbOut <klasor> [-bbSahne <sahne>] [-bbKareler 1]
public static class BaltaIncelemeBilek
{
    static string cikti, sahne;
    static int kare, adimBas, hata;
    static bool kareler;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static Balta balta;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-biOut") ?? "E:/ptz_out/balta_inceleme_bilek";
        sahne = Arg("-biSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        kareler = Arg("-biKareler") != "0";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) { isler.Add((bekle, null, a)); }
    static void Kosulla(int bekle, Func<bool> k, Action a) { isler.Add((bekle, k, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { adimBas = 40; Kur(); return; }
            if (kare < 40) return;
            if (isler.Count == 0) { Bitir(hata == 0 ? 0 : 1); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 300) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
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
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        Cagir(gm, "LoadStage", 0, 2f, false);
        gm.StopAllCoroutines();
        balta = gm.Weapons.Last().GetComponent<Balta>();
        // önü açık yön
        float enIyi = -1f, yaw = 0f;
        for (int i = 0; i < 24; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward;
            float m = Physics.Raycast(cam.transform.position, d, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore) ? h.distance : 12f;
            if (m > enIyi) { enIyi = m; yaw = i * 15f; }
        }
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Yaz(fpc, "_cinemachineTargetPitch", 0f);
        Sonra(10, () => Cagir(gm, "WeaponsChanged", 4));
        Kosulla(5, () => !SilahDegistirme.Suruyor && balta.silahAktif, Olc);
    }

    static Vector3 IcYon(BaltaKollari kl, Vector3 d) => kl.transform.parent != null ? kl.transform.parent.InverseTransformDirection(d) : d;
    static Quaternion IcDon(BaltaKollari kl, Quaternion q) => kl.transform.parent != null ? Quaternion.Inverse(kl.transform.parent.rotation) * q : q;

    // anatomik bilek açısı: el ekseni (hand -> orta parmak kökü) önkol eksenine (dirsek -> hand) göre; bükülme (+ avuca), sapma (+ başparmak yanı)
    static readonly Dictionary<Transform, Transform[]> elKemikleri = new Dictionary<Transform, Transform[]>();

    public static float Bukulme(BaltaKollari kl, BaltaKollari.Kol k, Vector3 kullanilmaz, out Vector3 ayrinti)
    {
        if (!elKemikleri.TryGetValue(k.bilek, out var kemik))
        {
            string sn = k.bilek.name.Contains("_l") ? "_l" : "_r";
            kemik = new[] { Bul(k.bilek, "hand" + sn), Bul(k.bilek, "middle_01" + sn), Bul(k.bilek, "index_01" + sn), Bul(k.bilek, "pinky_01" + sn), Bul(k.bilek, "middle_03" + sn + "_end") };
            elKemikleri[k.bilek] = kemik;
        }
        Transform el = kemik[0], orta = kemik[1], isaret = kemik[2], serce = kemik[3], uc = kemik[4];
        if (el == null || orta == null || isaret == null || serce == null) { ayrinti = Vector3.zero; return -1f; }
        Vector3 f = (el.position - k.altKol.position).normalized;
        Vector3 ileri = (orta.position - el.position).normalized;
        Vector3 lF = Vector3.ProjectOnPlane(isaret.position - serce.position, f).normalized;
        Vector3 nF = Vector3.Cross(f, lF);
        // avuç tarafı: parmak ucu avuca kıvrılır
        if (uc != null && Vector3.Dot(uc.position - orta.position, nF) < 0f) nF = -nF;
        float x = Vector3.Dot(ileri, f);
        float bukul = Mathf.Atan2(Vector3.Dot(ileri, nF), x) * Mathf.Rad2Deg;
        float sapma = Mathf.Atan2(Vector3.Dot(ileri, lF), x) * Mathf.Rad2Deg;
        ayrinti = new Vector3(bukul, sapma, 0f);
        return Vector3.Angle(f, ileri);
    }

    static Transform Bul(Transform kok, string ad)
    {
        foreach (Transform t in kok.GetComponentsInChildren<Transform>(true)) if (t.name == ad) return t;
        return null;
    }

    static void Dok(Transform t, Transform el, int derin, StringBuilder s)
    {
        Vector3 y = el.InverseTransformPoint(t.position);
        s.AppendLine(new string(' ', derin * 2) + t.name + "  el uzayi " + y.ToString("F4"));
        foreach (Transform c in t) Dok(c, el, derin + 1, s);
    }

    static void Olc()
    {
        var kl = balta.GetComponent<BaltaKollari>();
        kl.Hazirla();
        // ekran ölçüleri oyundaki gibi 16:9
        cam.targetTexture = rt;
        var s = new StringBuilder();
        s.AppendLine("sag bilek kemigi " + kl.sag.bilek.name + " ebeveyn " + kl.sag.bilek.parent.name + ", altKol " + kl.sag.altKol.name + ", altKolUc " + kl.sag.altKolUc.name);
        Dok(kl.sag.bilek, kl.sag.bilek, 0, s);
        File.WriteAllText(Path.Combine(cikti, "kemikler.txt"), s.ToString());

        // el ileri ekseni: bilek ekleminden (altKolUc) parmak köklerinin ortasına, el uzayında; dinlenmede önkol ekseni de
        Vector3 ElIleri(BaltaKollari.Kol k)
        {
            var kokler = new List<Vector3>();
            foreach (Transform c in k.bilek) if (c.childCount > 0) kokler.Add(c.position);
            Vector3 orta = kokler.Count > 0 ? kokler.Aggregate(Vector3.zero, (a, b) => a + b) / kokler.Count : k.bilek.position + k.bilek.up * 0.08f;
            return Quaternion.Inverse(k.bilek.rotation) * (orta - k.altKolUc.position).normalized;
        }
        kl.Uygula(BaltaKollari.PozAl(BaltaKollari.Bosta));
        Vector3 sagIleri = ElIleri(kl.sag), solIleri = ElIleri(kl.sol);
        L($"el ileri ekseni (el uzayi) sag {sagIleri:F3} sol {solIleri:F3}");
        // bağlama (dinlenme) pozunda önkol / el
        {
            Vector3 f0 = kl.sag.f0;
            Vector3 ileri0 = Quaternion.Inverse(kl.sag.bilekDinlenme) * f0;
            L($"dinlenmede onkol el uzayinda {ileri0:F3}, el ekseniyle aci {Vector3.Angle(ileri0, sagIleri):F1}");
        }

        var izler = new (string ad, BaltaKollari.Anahtar[] iz, float sure)[]
        {
            ("bosta", null, 0f), ("inceleme", BaltaKollari.Inceleme, 2.4f),
        };
        foreach (var (ad, iz, sure) in izler)
        {
            float enCok = 0f, enCokT = 0f;
            for (float t = 0f; t <= sure + 1e-4f; t += 0.01f)
            {
                kl.Oynat(iz, t, Vector3.zero);
                float b = Bukulme(kl, kl.sag, sagIleri, out Vector3 fe);
                float bs = Bukulme(kl, kl.sol, solIleri, out Vector3 fs);
                Vector3 vp = cam.WorldToViewportPoint(kl.balta.TransformPoint(new Vector3(0f, 0.405f, 0.045f)));
                Vector3 kp = cam.WorldToViewportPoint(kl.balta.position);
                Transform se = Bul(kl.sol.bilek, "hand_l"), sge = Bul(kl.sag.bilek, "hand_r");
                Vector3 sl = se != null ? cam.transform.InverseTransformPoint(se.position) : Vector3.zero;
                Vector3 sr = sge != null ? cam.transform.InverseTransformPoint(sge.position) : Vector3.zero;
                Vector3 dr = cam.transform.InverseTransformPoint(kl.sag.altKol.position), dl = cam.transform.InverseTransformPoint(kl.sol.altKol.position);
                L($"{ad} t={t:F2} sag toplam {b,5:F1} bukulme(+avuc) {fe.x,6:F1} sapma(+basparmak) {fe.y,6:F1}  sol toplam {bs,5:F1} ({fs.x,6:F1},{fs.y,6:F1})  kafa ({vp.x:F2},{1f - vp.y:F2},{vp.z:F2}) kavrama ({kp.x:F2},{1f - kp.y:F2}) | kamera uzayi sag el {sr:F2} dirsek {dr:F2} sol el {sl:F2} dirsek {dl:F2}");
                if (b > enCok) { enCok = b; enCokT = t; }
                if (iz == null) break;
            }
            L($"OZET {ad}: en cok sag bukulme {enCok:F1} derece, t={enCokT:F2}");
            if (iz != null) { float sc = 0f, sct = 0f; for (float t = 0f; t <= sure + 1e-4f; t += 0.01f) { kl.Oynat(iz, t, Vector3.zero); if (BaltaKollari.Ornekle(iz, t).sol < 0.3f) continue; float bs = Bukulme(kl, kl.sol, solIleri, out _); if (bs > sc) { sc = bs; sct = t; } } L($"OZET {ad}: en cok sol bukulme (iki elle tutarken) {sc:F1} derece, t={sct:F2}"); }
        }

        solIleriS = solIleri;
        var yeni = Arg("-biOpt") == "1" ? Eniyile(kl, sagIleri) : null;

        if (!kareler) return;
        // derili kol karesinin sonunda derileniyor: poz bu karede verilir, görüntü sonraki karede alınır (balta kendi pozunu basmasın)
        balta.enabled = false;
        cam.targetTexture = rt;
        void Kare(string ad, BaltaKollari.Anahtar[] iz, float t)
        {
            Sonra(0, () => kl.Oynat(iz, t, Vector3.zero));
            Sonra(2, () =>
            {
                kl.Oynat(iz, t, Vector3.zero);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
            });
        }
        Kare("bosta", null, 0f);
        float[] anlar = { 0.3f, 0.5f, 0.75f, 0.95f, 1.1f, 1.2f, 1.3f, 1.45f, 1.65f, 1.85f, 2.1f };
        foreach (float t in anlar) Kare($"inceleme_{Mathf.RoundToInt(t * 1000):0000}", BaltaKollari.Inceleme, t);
        if (yeni != null) foreach (float t in anlar) Kare($"yeni_{Mathf.RoundToInt(t * 1000):0000}", yeni, t);
    }

    // ---------------- anahtar pozları bilek doğal kalacak şekilde ara ----------------
    static readonly Vector3 KafaYerel = new Vector3(0f, 0.405f, 0.045f);
    static float hedefBukulme = 30f;

    static Vector3 Ekran(Vector3 dunya) { Vector3 v = cam.WorldToViewportPoint(dunya); return new Vector3(v.x, 1f - v.y, v.z); }

    struct Olcu { public float bukulme, solBukulme, ulasma; public Vector3 kafa, kavrama; }
    static Vector3 solIleriS;

    static Olcu PozOlc(BaltaKollari kl, Vector3 sagIleri, BaltaKollari.Anahtar a)
    {
        var p = BaltaKollari.PozAl(a);
        kl.Uygula(p);
        var o = new Olcu();
        o.bukulme = Bukulme(kl, kl.sag, sagIleri, out _);
        o.solBukulme = a.sol > 0.3f ? Bukulme(kl, kl.sol, solIleriS, out _) : 0f;
        o.ulasma = (kl.balta.position - cam.transform.TransformPoint(a.konum)).magnitude;
        o.kafa = Ekran(kl.balta.TransformPoint(KafaYerel));
        o.kavrama = Ekran(kl.balta.position);
        return o;
    }

    static BaltaKollari.Anahtar Uygula(BaltaKollari.Anahtar a0, float[] x)
    {
        // x: kavrama kayması (3, m), dönüş (3, derece; kamera uzayında), dirsek yönü dönüşü (2, derece)
        Quaternion q0 = Quaternion.LookRotation(a0.agiz.normalized, a0.sap.normalized);
        Quaternion d = Quaternion.Euler(x[3], x[4], x[5]);
        Quaternion q = d * q0;
        Vector3 dir = Quaternion.Euler(x[6], x[7], 0f) * a0.dirsek.normalized;
        return new BaltaKollari.Anahtar(a0.t, a0.konum + new Vector3(x[0], x[1], x[2]), q * Vector3.up, q * Vector3.forward, dir, a0.sol, a0.dur);
    }

    // anahtar + komşularıyla arasındaki bütün kareler: tek pozda iyi ama geçişte dirseği ters çeviren (kararsız) çözüm seçilmesin
    static float Maliyet(BaltaKollari kl, Vector3 sagIleri, BaltaKollari.Anahtar[] iz, int i, BaltaKollari.Anahtar a0, Olcu o0, float[] x, float ekranAgirligi, float hedef, out Olcu o)
    {
        var a = Uygula(a0, x);
        var eskiA = iz[i];
        iz[i] = a;
        o = PozOlc(kl, sagIleri, a);
        float b = Mathf.Max(0f, o.bukulme - hedef);
        float ekran = new Vector2(o.kafa.x - o0.kafa.x, o.kafa.y - o0.kafa.y).magnitude;
        float agiz = Vector3.Angle(a.agiz, a0.agiz), sap = Vector3.Angle(a.sap, a0.sap);
        float konum = (a.konum - a0.konum).magnitude;
        float dirsek = Vector3.Angle(a.dirsek, a0.dirsek);
        float kavramaEkran = new Vector2(o.kavrama.x - o0.kavrama.x, o.kavrama.y - o0.kavrama.y).magnitude;
        // incelemede bicagin hangi yuzu kameraya donukse o korunur (yuz normali = sap x agiz, kamera uzayi); agiz yonu serbest
        Vector3 n0 = Vector3.Cross(a0.sap.normalized, a0.agiz.normalized).normalized, n1 = Vector3.Cross(a.sap.normalized, a.agiz.normalized).normalized;
        float yuz = Vector3.Dot(n0, n1);
        float sbk = Mathf.Max(0f, o.solBukulme - hedef);
        float m = b * b + sbk * sbk
            + ekranAgirligi * Sq(ekran / 0.05f)
            + ekranAgirligi * Sq(kavramaEkran / 0.1f)
            + Sq(agiz / 60f) + Sq(sap / 45f)
            + Sq(Mathf.Max(0f, 0.75f - yuz) / 0.08f)
            // yuz kameraya bakmaya devam etsin (kamera uzayinda -z)
            + Sq(Mathf.Max(0f, Mathf.Abs(n0.z) * 0.8f - Mathf.Abs(n1.z)) / 0.08f)
            + Sq(konum / 0.08f)
            + Sq(dirsek / 70f)
            + 200f * Sq(Mathf.Max(0f, o.ulasma - 0.004f) / 0.01f)
            + 0.3f * Sq(Mathf.Max(0f, 0.1f - a.dirsek.normalized.x) / 0.1f);
        // dirsek ipucu biraz oynayınca da iyi kalmalı
        float enKotu = 0f;
        foreach (var e in new[] { new Vector2(12f, 0f), new Vector2(-12f, 0f), new Vector2(0f, 12f), new Vector2(0f, -12f) })
        {
            var ap = a; ap.dirsek = Quaternion.Euler(e.x, e.y, 0f) * a.dirsek;
            enKotu = Mathf.Max(enKotu, PozOlc(kl, sagIleri, ap).bukulme);
        }
        m += Sq(Mathf.Max(0f, enKotu - hedef - 12f));
        // komşu anahtarlara kadar geçiş: açı sınırı + ani sıçrama (dirsek dönmesi)
        float t0 = iz[Mathf.Max(0, i - 1)].t, t1 = iz[Mathf.Min(iz.Length - 1, i + 1)].t;
        float onceki = -1f, gecis = 0f; int n = 0;
        for (float t = t0 + 0.01f; t < t1 - 0.001f; t += 0.01f)
        {
            kl.Oynat(iz, t, Vector3.zero);
            float bt = Bukulme(kl, kl.sag, sagIleri, out _);
            gecis += Sq(Mathf.Max(0f, bt - hedef - 10f));
            if (onceki >= 0f) gecis += Sq(Mathf.Max(0f, Mathf.Abs(bt - onceki) - 12f));
            onceki = bt; n++;
        }
        if (n > 0) m += 2f * gecis / n;
        iz[i] = eskiA;
        return m;
    }
    static float Sq(float v) => v * v;

    static BaltaKollari.Anahtar[] Eniyile(BaltaKollari kl, Vector3 sagIleri)
    {
        float.TryParse(Arg("-bbHedef") ?? "30", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out hedefBukulme);
        var eski = BaltaKollari.Inceleme;
        var yeni = (BaltaKollari.Anahtar[])eski.Clone();
        var rnd = new System.Random(18);
        var kod = new StringBuilder();
        var cozum = new float[eski.Length][];
        for (int i = 0; i < eski.Length; i++) cozum[i] = new float[8];
        // iki tur: ikinci turda komşular da yeni halinde
        for (int tur = 0; tur < 2; tur++)
        for (int i = 1; i < eski.Length - 1; i++)
        {
            var a0 = eski[i];
            Olcu o0 = PozOlc(kl, sagIleri, a0);
            // kafa görüş dışındaysa (kalkış) ekrandaki yeri pek önemli değil
            bool gorunur = o0.kafa.z > 0f && o0.kafa.x > -0.2f && o0.kafa.x < 1.2f && o0.kafa.y > -0.2f && o0.kafa.y < 1.2f;
            float ea = gorunur ? 1f : 0.1f;
            float[] enIyi = (float[])cozum[i].Clone();
            float enIyiM = Maliyet(kl, sagIleri, yeni, i, a0, o0, enIyi, ea, hedefBukulme, out Olcu oe);
            float[] adim = { 0.04f, 0.04f, 0.04f, 20f, 20f, 20f, 25f, 25f };
            // birkaç yeniden başlamalı (1+1) evrim
            for (int bas = 0; bas < (tur == 0 ? 5 : 3); bas++)
            {
                float[] x = bas == 0 ? (float[])enIyi.Clone() : enIyi.Select((v, k) => v + (float)(rnd.NextDouble() * 2 - 1) * adim[k] * 1.5f).ToArray();
                float m = Maliyet(kl, sagIleri, yeni, i, a0, o0, x, ea, hedefBukulme, out _);
                float s = 1f;
                for (int it = 0; it < 700; it++)
                {
                    float[] y = x.Select((v, k) => v + (float)Gauss(rnd) * adim[k] * s).ToArray();
                    float my = Maliyet(kl, sagIleri, yeni, i, a0, o0, y, ea, hedefBukulme, out _);
                    if (my < m) { x = y; m = my; s *= 1.25f; } else s *= 0.94f;
                    s = Mathf.Clamp(s, 0.01f, 3f);
                }
                if (m < enIyiM) { enIyiM = m; enIyi = x; }
            }
            cozum[i] = enIyi;
            var an = Uygula(a0, enIyi);
            Olcu on = PozOlc(kl, sagIleri, an);
            yeni[i] = an;
            if (tur == 0) continue;
            L($"ANAHTAR {i} t={a0.t:F3}: bukulme {o0.bukulme:F1} -> {on.bukulme:F1}, kafa ekran ({o0.kafa.x:F2},{o0.kafa.y:F2}) -> ({on.kafa.x:F2},{on.kafa.y:F2}), " +
              $"sol {o0.solBukulme:F1} -> {on.solBukulme:F1}, kavrama {(an.konum - a0.konum).magnitude * 100f:F1} cm, agiz {Vector3.Angle(an.agiz, a0.agiz):F0} sap {Vector3.Angle(an.sap, a0.sap):F0} dirsek {Vector3.Angle(an.dirsek, a0.dirsek):F0} derece, ulasma {on.ulasma * 1000f:F1} mm, maliyet {enIyiM:F1}");
            kod.AppendLine($"        new Anahtar({F(a0.t)}, new Vector3({F(an.konum.x)}, {F(an.konum.y)}, {F(an.konum.z)}), new Vector3({F(an.sap.x)}, {F(an.sap.y)}, {F(an.sap.z)}), " +
                           $"new Vector3({F(an.agiz.x)}, {F(an.agiz.y)}, {F(an.agiz.z)}), new Vector3({F(an.dirsek.x)}, {F(an.dirsek.y)}, {F(an.dirsek.z)}), {F(an.sol)}{(an.dur ? ", true" : "")}),");
        }
        File.WriteAllText(Path.Combine(cikti, "yeni_anahtarlar.txt"), kod.ToString());
        float enCok = 0f, enCokT = 0f;
        for (float t = 0f; t <= 2.4001f; t += 0.01f)
        {
            kl.Oynat(yeni, t, Vector3.zero);
            float b = Bukulme(kl, kl.sag, sagIleri, out Vector3 fe);
            Vector3 vp = Ekran(kl.balta.TransformPoint(KafaYerel));
            float bsl = BaltaKollari.Ornekle(yeni, t).sol > 0.3f ? Bukulme(kl, kl.sol, solIleriS, out _) : 0f;
            L($"yeni t={t:F2} sag toplam {b,5:F1} bukulme(+avuc) {fe.x,6:F1} sapma(+basparmak) {fe.y,6:F1} sol {bsl,5:F1} kafa ({vp.x:F2},{vp.y:F2},{vp.z:F2})");
            if (b > enCok) { enCok = b; enCokT = t; }
        }
        L($"OZET yeni inceleme: en cok sag bukulme {enCok:F1} derece, t={enCokT:F2}");
        return yeni;
    }

    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "f";
    static double Gauss(System.Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2); }
}
