using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 10.12 Fable - inceleme dolgu isigi kapilari. Karantina gece (saat 23).
// D0 inceleme yokken isik kapali (kare ayni), D1 giris 0.25 sn / iptal ve bitis <= 0.2 sn, D2 lambasiz karanlikta eldiven luma 0.05-0.15 (bes silah),
// D3 silahta isiktan gelen en yuksek luma <= 0.6 ve patlama yok, D4 1.5 m duvar ve 2 m zombi farki <= 1/255, D5 destek bolgesinde ek parlama <= 0.05,
// D6 gunduz 0, D7 Low kalitede hata yok. Onay kareleri (oyuncu kamerasi, HUD'lu). -diOut <klasor> [-diTara] (siddet taramasi)
// 12.12 D8: balta gece spot dolgusu + agiz parlitisi (eldiven, celik, parlti gorunurlugu, duvar, gunduz; -diTara ile BaltaDolgu x ParlitiTaban)
public static class DolguIsik1012
{
    static string cikti;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly System.Globalization.CultureInfo IC = System.Globalization.CultureInfo.InvariantCulture;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D okuma;
    static int tamMaske;
    static bool tara;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time.ToString("F2", IC)}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float v, string f = "F3") => v.ToString(f, IC);
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-diOut") ?? "E:/ptz_out/a1b_10_12/dolgu";
        tara = Environment.GetCommandLineArgs().Contains("-diTara");
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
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
            if (kare < 45) return;
            if (akis == null) { Kur(); akis = Akis(); }
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        SilahInceleme.TestSabitZaman = -1f; SilahInceleme.TestDolguSiddet = -1f; SilahInceleme.TestDolguKapali = false; SilahInceleme.TestDolguOfset = null;
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        okuma = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        tamMaske = cam.cullingMask | (1 << 5);
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.205f;
        }
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        var g = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (g != null) { g.saatDursun = true; g.Saat = 23f; }
        L($"kamera fov {F(cam.fieldOfView, "F1")}, saat sabit 23, kalite {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
    }

    // ---------------------------------------------------------------- cizim / olcu
    static Color32[] Ciz(bool hud)
    {
        int eskiMaske = cam.cullingMask;
        cam.cullingMask = hud ? tamMaske : (tamMaske & ~(1 << 5));
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        okuma.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        okuma.Apply();
        RenderTexture.active = null;
        cam.cullingMask = eskiMaske;
        return okuma.GetPixels32();
    }
    static void Kaydet(string ad, bool hud = true) { Ciz(hud); File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), okuma.EncodeToJPG(90)); }
    static float Luma(Color32 c) => (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;

    static Material beyaz;
    // verilen orgulari duz beyazla cizip maske cikar (luma > 0.5)
    static bool[] Maske(IEnumerable<Renderer> rs)
    {
        if (beyaz == null) { beyaz = new Material(Shader.Find("Universal Render Pipeline/Unlit")); beyaz.SetColor("_BaseColor", Color.white); }
        var liste = rs.Where(r => r != null && r.enabled).ToList();
        var eski = liste.Select(r => r.sharedMaterials).ToList();
        foreach (var r in liste) r.sharedMaterials = Enumerable.Repeat(beyaz, r.sharedMaterials.Length).ToArray();
        // geri kalan her sey gorunmesin: yalniz bu orgular
        var digerleri = Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && !liste.Contains(r)).ToList();
        foreach (var r in digerleri) r.enabled = false;
        var p = Ciz(false);
        foreach (var r in digerleri) r.enabled = true;
        for (int i = 0; i < liste.Count; i++) liste[i].sharedMaterials = eski[i];
        var m = new bool[p.Length];
        for (int i = 0; i < p.Length; i++) m[i] = Luma(p[i]) > 0.5f;
        return m;
    }

    static SilahTemel S => SilahTemel.Eldeki;
    static Transform Bul(Transform k, string ad) => k == null ? null : k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static List<Renderer> KolOrguleri() => S.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(r => r.bones != null && r.bones.Any(b => b != null && (b.name == "hand_l" || b.name == "hand_r"))).Cast<Renderer>().ToList();
    static List<Renderer> SilahOrguleri() { var kol = KolOrguleri(); return S.GetComponentsInChildren<Renderer>(false).Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && !kol.Contains(r)).ToList(); }

    // eldiven bolgesi: kol orgusu ve el kemiginin cevresi (9 cm)
    static bool[] EldivenMaskesi()
    {
        var kol = Maske(KolOrguleri());
        int W = rt.width, H = rt.height;
        var daireler = new List<(float x, float y, float r)>();
        foreach (var ad in new[] { "hand_l", "hand_r" })
        {
            var el = Bul(S.transform, ad); if (el == null) continue;
            var orta = Bul(S.transform, ad == "hand_l" ? "middle_02_l" : "middle_02_r");
            Vector3 mrk = orta != null ? (el.position + orta.position) * 0.5f : el.position;
            Vector3 v = cam.WorldToScreenPoint(mrk), v2 = cam.WorldToScreenPoint(mrk + cam.transform.right * 0.09f);
            if (v.z <= 0f) continue;
            daireler.Add((v.x * W / cam.pixelWidth, v.y * H / cam.pixelHeight, Mathf.Abs(v2.x - v.x) * W / cam.pixelWidth));
        }
        var m = new bool[kol.Length];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!kol[i]) continue;
                foreach (var d in daireler) if ((x - d.x) * (x - d.x) + (y - d.y) * (y - d.y) <= d.r * d.r) { m[i] = true; break; }
            }
        return m;
    }

    static (float acik, float kapali, int n) Ortalama(Color32[] a, Color32[] k, bool[] m)
    {
        double sa = 0, sk = 0; int n = 0;
        for (int i = 0; i < m.Length; i++) if (m[i]) { sa += Luma(a[i]); sk += Luma(k[i]); n++; }
        return n == 0 ? (0f, 0f, 0) : ((float)(sa / n), (float)(sk / n), n);
    }

    // isik acik / kapali ayni karede (poz ayni)
    static (Color32[] acik, Color32[] kapali) Cift(bool hud = false)
    {
        var l = SilahInceleme.Instance.DolguIsigi;
        var a = Ciz(hud);
        bool e = l != null && l.enabled;
        if (l != null) l.enabled = false;
        var k = Ciz(hud);
        if (l != null) l.enabled = e;
        return (a, k);
    }

    // ---------------------------------------------------------------- akis
    static IEnumerable Sec(int w, int bekleKare = 40) { gm.SilahiAnindaDegistir(w); yield return bekleKare; }
    static readonly string[] Adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
    static readonly float[] Anlar = { 1.0f, 1.2f, 0.85f, 2.9f, 1.0f };

    static IEnumerator Dondur(int w)
    {
        foreach (var x in Sec(w)) yield return x;
        foreach (var an in S.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
        var si = SilahInceleme.Instance;
        Kontrol(si.Baslat(), $"{Adlar[w]} inceleme basladi");
        int guv = 0;
        while (SilahInceleme.Suruyor && si.Zaman < Anlar[w] && guv++ < 300) yield return 1;
        SilahInceleme.TestSabitZaman = si.Zaman;
        yield return 4;
    }
    static IEnumerator Birak()
    {
        SilahInceleme.TestSabitZaman = -1f;
        int guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 300) yield return 1;
        yield return 5;
    }

    static string Olc(string ad, out float eldiven, out float silahEnCok) => Olc(ad, EldivenMaskesi(), Maske(SilahOrguleri()), out eldiven, out silahEnCok);
    static string Olc(string ad, bool[] em, bool[] sm, out float eldiven, out float silahEnCok)
    {
        var (a, k) = Cift();
        var (ea, ek, en) = Ortalama(a, k, em);
        float enCok = 0f, artisEnCok = 0f; int isikli = 0, patlamaA = 0, patlamaK = 0, ustu = 0;
        int W = rt.width, H = rt.height;
        var artis = new float[sm.Length];
        for (int i = 0; i < sm.Length; i++)
        {
            if (!sm[i]) continue;
            float la = Luma(a[i]), lk = Luma(k[i]);
            if (la >= 0.98f) patlamaA++;
            if (lk >= 0.98f) patlamaK++;
            artis[i] = Mathf.Max(0f, la - lk);
            if (artis[i] > 0.6f) ustu++;
            if (la - lk > 1f / 255f) { isikli++; enCok = Mathf.Max(enCok, la); artisEnCok = Mathf.Max(artisEnCok, la - lk); }
        }
        // 5x5 piksellik alan ortalamasinin en buyugu (tek piksellik parilti degil, gorunen parlak leke)
        var ig = new double[(W + 1) * (H + 1)];
        for (int y = 0; y < H; y++) { double satir = 0; for (int x = 0; x < W; x++) { satir += artis[y * W + x]; ig[(y + 1) * (W + 1) + x + 1] = ig[y * (W + 1) + x + 1] + satir; } }
        float alanEnCok = 0f;
        for (int y = 0; y + 5 <= H; y++)
            for (int x = 0; x + 5 <= W; x++)
            {
                double s = ig[(y + 5) * (W + 1) + x + 5] - ig[y * (W + 1) + x + 5] - ig[(y + 5) * (W + 1) + x] + ig[y * (W + 1) + x];
                if (s > alanEnCok * 25.0) alanEnCok = (float)(s / 25.0);
            }
        double fa = 0, fk = 0;
        for (int i = 0; i < a.Length; i++) { fa += Luma(a[i]); fk += Luma(k[i]); }
        eldiven = ea; silahEnCok = patlamaA > patlamaK ? 1f : alanEnCok;
        return $"{ad}: eldiven luma acik {F(ea)} / kapali {F(ek)} ({en} px), silahta isikli {isikli} px, isiktan gelen en yuksek luma 5x5 alan {F(alanEnCok)} / tek piksel {F(artisEnCok)} (0.6'yi gecen {ustu} px; isikli piksellerin en parlagi {F(enCok)}), patlama (>= 0.98) {patlamaA} / {patlamaK} px, kare ortalamasi {F((float)(fa / a.Length))} / {F((float)(fk / a.Length))}, siddet {F(SilahInceleme.Instance.DolguSiddeti)}, ortam {F(SilahInceleme.Instance.DolguOrtam, "F2")}";
    }

    static Vector3 karanlikYer, destekYer;

    // ---------------------------------------------------------------- D8 (12.12): balta gece spot dolgusu + agiz parlitisi
    // D2 eldiven luma 0.05-0.15 (0.40 / 1.05 / 1.45 / 2.00), D3 celik (dolgu + parlti) 5x5 <= 0.6 ve patlama yok (0.40 0.48 1.05 1.12 1.45
    // 1.75 1.95 2.00), parlti gorunur: agiz maskesinde 5x5 artis >= 0.12 (0.45 / 1.11; acik - parlti kapali, ayni poz), D4 1.5 m duvar <= 1/255
    // (0.45), D6 gunduz iki isik da 0. -diTara: 0.45 / 1.05'te BaltaDolgu x ParlitiTaban taramasi
    static bool Icinde(float an, params float[] l) => l.Any(x => Mathf.Abs(x - an) < 1e-3f);
    // ayni pozda uc cizim: hepsi acik, parlti kapali, iki isik da kapali
    static (Color32[] acik, Color32[] parlitisiz, Color32[] karanlik) Uclu()
    {
        var si = SilahInceleme.Instance;
        Light dl = si.DolguIsigi, pl = si.ParlitiIsigi;
        bool de = dl != null && dl.enabled, pe = pl != null && pl.enabled;
        var a = Ciz(false);
        if (pl != null) pl.enabled = false;
        var b = Ciz(false);
        if (dl != null) dl.enabled = false;
        var c = Ciz(false);
        if (dl != null) dl.enabled = de;
        if (pl != null) pl.enabled = pe;
        return (a, b, c);
    }
    // maskede isiktan gelen luma artisinin en buyuk 5x5 alan ortalamasi; tek piksel en cok ve yeni patlayan (>= 0.98) piksel sayisi
    static float Alan5(Color32[] a, Color32[] k, bool[] m, out float tek, out int patlama)
    {
        int W = rt.width, H = rt.height;
        var artis = new float[m.Length];
        tek = 0f; patlama = 0;
        for (int i = 0; i < m.Length; i++)
        {
            if (!m[i]) continue;
            float la = Luma(a[i]), lk = Luma(k[i]);
            artis[i] = Mathf.Max(0f, la - lk);
            tek = Mathf.Max(tek, artis[i]);
            if (la >= 0.98f && lk < 0.98f) patlama++;
        }
        var ig = new double[(W + 1) * (H + 1)];
        for (int y = 0; y < H; y++) { double satir = 0; for (int x = 0; x < W; x++) { satir += artis[y * W + x]; ig[(y + 1) * (W + 1) + x + 1] = ig[y * (W + 1) + x + 1] + satir; } }
        float en = 0f;
        for (int y = 0; y + 5 <= H; y++)
            for (int x = 0; x + 5 <= W; x++)
            {
                double s = ig[(y + 5) * (W + 1) + x + 5] - ig[y * (W + 1) + x + 5] - ig[(y + 5) * (W + 1) + x] + ig[y * (W + 1) + x];
                if (s > en * 25.0) en = (float)(s / 25.0);
            }
        return en;
    }

    static IEnumerator D8()
    {
        var si = SilahInceleme.Instance;
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        L($"==== D8 balta gece: BaltaDolgu {F(SilahInceleme.BaltaDolgu)}, ParlitiTaban {F(SilahInceleme.ParlitiTaban)}, gece agirligi {F(gun != null ? gun.GeceAgirligi : -1f)}");
        // 12.12: ilk olcumde eldiven aydinlanmadi, celik parladi; dolgu ve parlti kapatildi (yedek plan R9). Kapaliyken D8 atlanir (-diTara haric)
        if (SilahInceleme.BaltaDolgu <= 0f && SilahInceleme.ParlitiTaban <= 0f && Arg("-diTara") == null) { L("BILGI D8 atlandi: balta dolgu ve parlti kapali (BaltaDolgu = ParlitiTaban = 0)"); yield break; }
        foreach (var x in Sec(4)) yield return x;
        foreach (var anm in S.GetComponentsInChildren<Animator>(true)) anm.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
        var bkol = S.GetComponent<BaltaKollari>();
        Kontrol(si.Baslat(), "D8 balta incelemesi basladi");
        foreach (float an in new[] { 0.40f, 0.45f, 0.48f, 1.05f, 1.11f, 1.12f, 1.45f, 1.75f, 1.95f, 2.00f })
        {
            int guv = 0;
            while (SilahInceleme.Suruyor && si.Zaman < an - 1e-3f && guv++ < 300) yield return 1;
            if (!SilahInceleme.Suruyor) { Kontrol(false, $"D8 {F(an, "F2")}: inceleme erken bitti"); break; }
            SilahInceleme.TestSabitZaman = si.Zaman;
            yield return 4;
            float z = si.Zaman;
            var em = EldivenMaskesi(); var sm = Maske(SilahOrguleri());
            var bm = bkol != null && bkol.balta != null ? Maske(bkol.balta.GetComponentsInChildren<Renderer>(false)) : sm;
            var (acik, parlitisiz, karanlik) = Uclu();
            var (ea, ek, en) = Ortalama(acik, karanlik, em);
            float celik = Alan5(acik, karanlik, sm, out float celikTek, out int patlama);
            float par = Alan5(acik, parlitisiz, bm, out float parTek, out _);
            string bilgi = $"t {F(z)}: dolgu {F(si.DolguSiddeti, "F4")} (celik kisma {F(si.CelikKisma, "F2")}), parlti {F(si.ParlitiSiddeti, "F4")}, ortam {F(si.DolguOrtam, "F2")}; eldiven acik {F(ea)} / karanlik {F(ek)} ({en} px), celik 5x5 {F(celik)} / tek piksel {F(celikTek)} (yeni patlayan {patlama}), parlti 5x5 {F(par)} / tek piksel {F(parTek)}";
            if (Icinde(an, 0.40f, 1.05f, 1.45f, 2.00f)) Kontrol(ea >= 0.05f && ea <= 0.15f, $"D8 D2 balta eldiven luma {F(ea)} (kapi 0.05-0.15); {bilgi}");
            if (Icinde(an, 0.40f, 0.48f, 1.05f, 1.12f, 1.45f, 1.75f, 1.95f, 2.00f)) Kontrol(patlama == 0 && celik <= 0.6f, $"D8 D3 balta celik (dolgu + parlti) 5x5 {F(celik)} (kapi <= 0.6, yeni patlayan yok); {bilgi}");
            if (Icinde(an, 0.45f, 1.11f)) Kontrol(par >= 0.12f, $"D8 parlti gorunur: agiz maskesinde 5x5 artis {F(par)} (kapi >= 0.12; acik / parlti kapali ayni poz); {bilgi}");
            if (!Icinde(an, 0.40f, 0.48f, 1.05f, 1.12f, 1.45f, 1.75f, 1.95f, 2.00f, 0.45f, 1.11f)) L("BILGI D8 " + bilgi);
            Kaydet($"balta_d8_{an:0.00}".Replace('.', '_').Replace(',', '_'));
            if (Icinde(an, 0.45f))
            {
                // D4: 1.5 m duvar, balta isiklari (dolgu + parlti) acik / kapali
                var duvar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(duvar.GetComponent<Collider>());
                duvar.transform.position = cam.transform.position + cam.transform.forward * 1.5f;
                duvar.transform.rotation = cam.transform.rotation;
                duvar.transform.localScale = new Vector3(4f, 3f, 0.05f);
                yield return 2;
                var dm = Maske(new[] { duvar.GetComponent<Renderer>() });
                var km = Maske(KolOrguleri().Concat(SilahOrguleri()));
                var tut = new HashSet<Renderer>(KolOrguleri().Concat(SilahOrguleri())) { duvar.GetComponent<Renderer>() };
                var kapat = Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && !tut.Contains(r)).ToList();
                foreach (var r in kapat) r.enabled = false;
                var (wa, _, wk) = Uclu();
                foreach (var r in kapat) r.enabled = true;
                int farkUzak = 0, W = rt.width, H = rt.height;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x; if (!dm[i] || km[i]) continue;
                        bool yakin = false;
                        for (int dy = -24; dy <= 24 && !yakin; dy += 6) for (int dx = -24; dx <= 24 && !yakin; dx += 6)
                        { int xx = x + dx, yy2 = y + dy; if (xx >= 0 && xx < W && yy2 >= 0 && yy2 < H && km[yy2 * W + xx]) yakin = true; }
                        if (!yakin) farkUzak = Math.Max(farkUzak, Math.Max(Math.Abs(wa[i].r - wk[i].r), Math.Max(Math.Abs(wa[i].g - wk[i].g), Math.Abs(wa[i].b - wk[i].b))));
                    }
                Kontrol(farkUzak <= 1, $"D8 D4 1.5 m duvar (balta dolgu + parlti): acik / kapali en buyuk fark {farkUzak}/255 (silah / kol kenarindan 24 px uzakta; kapi <= 1)");
                Object.Destroy(duvar);
                yield return 2;
            }
            if (tara && Icinde(an, 0.45f, 1.05f))
            {
                float d0 = SilahInceleme.BaltaDolgu, p0 = SilahInceleme.ParlitiTaban;
                foreach (float bd in new[] { 0.03f, 0.045f, 0.06f, 0.08f, 0.10f })
                    foreach (float pt in new[] { 0.01f, 0.02f, 0.03f, 0.05f })
                    {
                        SilahInceleme.BaltaDolgu = bd; SilahInceleme.ParlitiTaban = pt;
                        yield return 2;
                        var (a2, p2, k2) = Uclu();
                        var (e2, _, _) = Ortalama(a2, k2, em);
                        float c2 = Alan5(a2, k2, sm, out _, out int pat2);
                        float g2 = Alan5(a2, p2, bm, out _, out _);
                        L($"TARA D8 t {F(an, "F2")} BaltaDolgu {F(bd)} ParlitiTaban {F(pt, "F2")}: eldiven {F(e2)}, celik 5x5 {F(c2)} (yeni patlayan {pat2}), parlti 5x5 {F(g2)}, dolgu {F(si.DolguSiddeti, "F4")}, parlti {F(si.ParlitiSiddeti, "F4")}");
                    }
                SilahInceleme.BaltaDolgu = d0; SilahInceleme.ParlitiTaban = p0;
                yield return 2;
            }
            SilahInceleme.TestSabitZaman = -1f;
        }
        SilahInceleme.TestSabitZaman = -1f;
        var eb = Birak(); while (eb.MoveNext()) yield return eb.Current;
        // D6 balta: gunduz iki isik da yanmaz
        if (gun != null)
        {
            gun.Saat = 12f;
            yield return 10;
            Kontrol(si.Baslat(), "D8 gunduz balta incelemesi basladi");
            int guv = 0;
            while (SilahInceleme.Suruyor && si.Zaman < 0.45f && guv++ < 300) yield return 1;
            Kontrol(si.DolguSiddeti == 0f && si.ParlitiSiddeti == 0f, $"D8 D6 gunduz (gece agirligi {F(gun.GeceAgirligi)}): balta dolgu {F(si.DolguSiddeti, "F4")}, parlti {F(si.ParlitiSiddeti, "F4")} (kapi 0)");
            eb = Birak(); while (eb.MoveNext()) yield return eb.Current;
            gun.Saat = 23f;
            yield return 10;
        }
    }

    static IEnumerator Akis()
    {
        var si = SilahInceleme.Instance;
        Kontrol(si != null, "SilahInceleme var");
        var gun = Object.FindObjectOfType<GeceGunduzSistemi>();
        L($"gece agirligi {F(gun != null ? gun.GeceAgirligi : -1f)}");
        destekYer = fpc.transform.position;

        // D0: inceleme yokken isik yok
        int acikIsik = Object.FindObjectsOfType<Light>().Count(l => l.name == "IncelemeDolguIsigi");
        Kontrol(acikIsik == 0 && si.DolguSiddeti == 0f, $"D0 inceleme oncesi dolgu isigi sahnede yok / kapali ({acikIsik} etkin)");

        // D5: destek bolgesinde (baslangic yeri) sniper kistirma
        var e = Dondur(3); while (e.MoveNext()) yield return e.Current;
        L($"BILGI destek bolgesinde: etkin {JeneratorDestegi.Etkin}, sarj {F(JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.Sarj : -1f)}");
        string s5 = Olc("destek_sniper", out float ed, out _);
        var (da, dk) = Cift();
        var em5 = EldivenMaskesi();
        var (d5a, d5k, _) = Ortalama(da, dk, em5);
        Kontrol(d5a - d5k <= 0.05f, $"D5 destek bolgesinde eldiven ek parlama {F(d5a - d5k)} (kapi <= 0.05); {s5}");
        Kaydet("destek_sniper_isikli");
        if (tara)
        {
            foreach (float sd in new[] { 0.1f, 0.2f, 0.3f, 0.48f })
            {
                SilahInceleme.TestDolguSiddet = sd;
                yield return 2;
                L("TARA destek siddet " + F(sd, "F2") + " " + Olc("destek_sniper", out _, out _));
            }
            SilahInceleme.TestDolguSiddet = -1f;
            yield return 2;
        }
        e = Birak(); while (e.MoveNext()) yield return e.Current;

        // karanlik yer: jeneratorlerden 9 m'den uzak, lamba isigi en az
        var cc = fpc.GetComponent<CharacterController>();
        Vector3 p0 = fpc.transform.position; float enAz = float.MaxValue; karanlikYer = p0;
        var isiklar = Object.FindObjectsOfType<Light>();
        foreach (float aci in new[] { 180f, 0f, 90f, -90f, 135f, -135f, 45f, -45f })
            foreach (float m in new[] { 10f, 13f, 16f, 20f, 24f })
            {
                Vector3 p = p0 + Quaternion.Euler(0f, aci, 0f) * Vector3.forward * m;
                if (!NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas)) continue;
                p = h.position;
                float d = float.MaxValue;
                foreach (var sn in SavunmaNoktasi.Hepsi) { if (sn == null) continue; Vector3 yy = sn.YuzeyNoktasi(p + Vector3.up * 0.9f); d = Mathf.Min(d, new Vector2(yy.x - p.x, yy.z - p.z).magnitude); }
                if (d < 9f || Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.5f, 0.4f, ~(1 << 8), QueryTriggerInteraction.Ignore)) continue;
                float isik = 0f;
                foreach (var l in isiklar)
                {
                    if (l == null || !l.enabled || l.type == LightType.Directional) continue;
                    float u = Vector3.Distance(l.transform.position, p + Vector3.up * 1.4f);
                    if (u < l.range) { float at = 1f - u / l.range; isik += l.intensity * at * at; }
                }
                if (isik < enAz) { enAz = isik; karanlikYer = p; }
            }
        if (cc != null) cc.enabled = false;
        fpc.transform.position = karanlikYer + Vector3.up * 0.1f;
        if (cc != null) cc.enabled = true;
        int guv = 0;
        while (JeneratorDestegi.Instance != null && (JeneratorDestegi.Instance.Sarj > 0f || JeneratorDestegi.Etkin) && guv++ < 600) yield return 1;
        var fe = Object.FindObjectOfType<ElFeneri>();
        if (fe != null) fe.TestAc(false);
        yield return 30;
        L($"BILGI karanlik yer {karanlikYer} (lamba isigi {F(enAz)}), destek etkin {JeneratorDestegi.Etkin}, fener {(fe != null && fe.Acik ? "acik" : "kapali")}");

        // D1: giris / bitis / iptal zamanlari (sniper)
        foreach (var x in Sec(3)) yield return x;
        si.Baslat();
        var giris = new List<float>();
        for (int j = 0; j < 12; j++) { yield return 1; giris.Add(si.DolguSiddeti); }
        float tam = giris.Max();
        int tamKare = giris.FindIndex(v => v >= tam * 0.999f) + 1;
        Kontrol(tam > 0f && tamKare >= 6 && tamKare <= 9, $"D1 giris: {tamKare}. karede tam siddet {F(tam)} (0.25 sn = 7-8 kare; kareler {string.Join(" ", giris.Select(v => F(v, "F2")))})");
        guv = 0; while (SilahInceleme.Suruyor && si.Zaman < 1.5f && guv++ < 200) yield return 1;
        si.Iptal();
        int sonme = -1;
        for (int j = 1; j <= 12; j++) { yield return 1; if (sonme < 0 && si.DolguSiddeti == 0f && (si.DolguIsigi == null || !si.DolguIsigi.gameObject.activeInHierarchy)) sonme = j; }
        Kontrol(sonme >= 0 && sonme <= 7, $"D1 iptal: dolgu isigi {sonme} karede sondu (kapi <= 0.2 sn: 6 kare + olcum karesi)");
        guv = 0; while (SilahInceleme.Suruyor && guv++ < 200) yield return 1;
        yield return 5;
        si.Baslat();
        float sure = 3.55f, sonDeger = -1f; guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 300) { sonDeger = si.DolguSiddeti; yield return 1; }
        float bitti = si.DolguSiddeti;
        Kontrol(bitti == 0f && (si.DolguIsigi == null || !si.DolguIsigi.gameObject.activeInHierarchy) && sonDeger < tam * 0.5f, $"D1 bitis: inceleme bitince isik kapali ({F(bitti)}), son incelemeli karede {F(sonDeger)} (sure {F(sure, "F2")} sn; son 0.2 sn'de soner)");
        yield return 3;
        acikIsik = Object.FindObjectsOfType<Light>().Count(l => l.name == "IncelemeDolguIsigi");
        Kontrol(acikIsik == 0, $"D0 inceleme sonrasi dolgu isigi etkin degil ({acikIsik}) -> inceleme yokken kare 09-12 ile ayni");

        // D2 / D3: bes silah, karanlik
        if (tara)
        {
            // isik yeri (ele gore, kamera uzayi) x siddet; null = koddaki sabit yer
            var yerler = new Vector3?[] { null, new Vector3(0f, 0.15f, -0.05f), new Vector3(-0.12f, 0.1f, -0.08f), new Vector3(0.12f, 0.1f, -0.08f) };
            foreach (int w in new[] { 3, 2, 0, 1, 4 })
            {
                e = Dondur(w); while (e.MoveNext()) yield return e.Current;
                var em = EldivenMaskesi(); var sm = Maske(SilahOrguleri());
                for (int yi = 0; yi < yerler.Length; yi++)
                {
                    SilahInceleme.TestDolguOfset = yerler[yi];
                    yield return 10;
                    foreach (float sd in new[] { 0.02f, 0.035f, 0.05f, 0.07f, 0.1f, 0.14f })
                    {
                        SilahInceleme.TestDolguSiddet = sd;
                        yield return 2;
                        L($"TARA yer {yi} siddet {F(sd, "F3")} " + Olc(Adlar[w], em, sm, out _, out _));
                    }
                }
                SilahInceleme.TestDolguSiddet = -1f; SilahInceleme.TestDolguOfset = null;
                e = Birak(); while (e.MoveNext()) yield return e.Current;
            }
        }
        foreach (int w in new[] { 0, 1, 2, 3, 4 })
        {
            e = Dondur(w); while (e.MoveNext()) yield return e.Current;
            if (si.DolguSiddeti <= 0f && (w == 2 || w == 4))
            {
                // magnum / baltada dolgu kapali (D3 tutmadi): bilgi icin deneme karesi
                Kontrol(si.DolguIsigi == null || !si.DolguIsigi.gameObject.activeInHierarchy, $"D2/D3 {Adlar[w]}: dolgu bu silahta kapali (krom / celik parilti 5x5 > 0.6), isik etkin degil");
                Kaydet($"{Adlar[w]}_karanlik_isiksiz");
                SilahInceleme.TestDolguSiddet = w == 2 ? 0.05f : 0.02f;
                SilahInceleme.TestDolguOfset = w == 2 ? (Vector3?)null : new Vector3(-0.12f, 0.1f, -0.08f);
                yield return 12;
                L("BILGI deneme (" + (w == 2 ? "yer0 0.05" : "sol ust 0.02") + ") " + Olc(Adlar[w], out _, out _));
                Kaydet($"{Adlar[w]}_karanlik_isikli_deneme");
                SilahInceleme.TestDolguSiddet = -1f; SilahInceleme.TestDolguOfset = null;
                e = Birak(); while (e.MoveNext()) yield return e.Current;
                continue;
            }
            string s = Olc(Adlar[w], out float el, out float sc);
            Kontrol(el >= 0.05f && el <= 0.15f, $"D2 {Adlar[w]} karanlikta eldiven luma {F(el)} (kapi 0.05-0.15); {s}");
            Kontrol(sc <= 0.6f, $"D3 {Adlar[w]} silahta isiktan gelen en yuksek luma (acik - kapali, 5x5 alan) {F(sc)} (kapi <= 0.6; yeni patlayan piksel varsa 1; tek piksel parilti satirda)");
            Kaydet($"{Adlar[w]}_karanlik_isikli");
            if (w == 3)
            {
                // D4: 1.5 m duvar, 2 m zombi
                var duvar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(duvar.GetComponent<Collider>());
                duvar.transform.position = cam.transform.position + cam.transform.forward * 1.5f;
                duvar.transform.rotation = cam.transform.rotation;
                duvar.transform.localScale = new Vector3(4f, 3f, 0.05f);
                yield return 2;
                var dm = Maske(new[] { duvar.GetComponent<Renderer>() });
                var km = Maske(KolOrguleri().Concat(SilahOrguleri()));
                // yalniz duvar + silah + kol (sahnedeki yakin bina duvari olcuye karismasin)
                var tut = new HashSet<Renderer>(KolOrguleri().Concat(SilahOrguleri())) { duvar.GetComponent<Renderer>() };
                var kapat = Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && !tut.Contains(r)).ToList();
                foreach (var r in kapat) r.enabled = false;
                var (wa, wk) = Cift();
                foreach (var r in kapat) r.enabled = true;
                int fark = 0, farkUzak = 0, n = 0; int W = rt.width, H = rt.height;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x; if (!dm[i] || km[i]) continue;
                        int f = Math.Max(Math.Abs(wa[i].r - wk[i].r), Math.Max(Math.Abs(wa[i].g - wk[i].g), Math.Abs(wa[i].b - wk[i].b)));
                        fark = Math.Max(fark, f); n++;
                        bool yakin = false;
                        for (int dy = -24; dy <= 24 && !yakin; dy += 6) for (int dx = -24; dx <= 24 && !yakin; dx += 6)
                        { int xx = x + dx, yy2 = y + dy; if (xx >= 0 && xx < W && yy2 >= 0 && yy2 < H && km[yy2 * W + xx]) yakin = true; }
                        if (!yakin) farkUzak = Math.Max(farkUzak, f);
                    }
                Kontrol(farkUzak <= 1, $"D4 1.5 m duvar: isik acik / kapali en buyuk fark {farkUzak}/255 (silah / kol kenarindan 24 px uzakta; kapi <= 1); kenar dahil {fark}/255, {n} px");
                Object.Destroy(duvar);
                yield return 2;
                var kalip = gm.Stages[gm.Stages.Length - 1].turler.Select(t => t.prefab).First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f && !p.name.StartsWith("Zombiegirl") && !p.name.StartsWith("copzombie"));
                Cagir(gm, "DusmanOlustur", kalip);
                var z = Dusman.Hepsi.Last();
                var ajan = z.GetComponent<NavMeshAgent>();
                if (ajan.isOnNavMesh) { ajan.isStopped = true; ajan.velocity = Vector3.zero; }
                foreach (var an in z.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                // dogma (topraktan cikis) bitsin, sonra 2 m'ye
                yield return 90;
                Vector3 ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized, sag = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
                Vector3 zp = fpc.transform.position + ileri * 1.85f - sag * 0.75f;
                ajan.updatePosition = false; ajan.updateRotation = false;
                z.transform.position = zp;
                z.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(fpc.transform.position - z.transform.position, Vector3.up));
                yield return 10;
                z.transform.position = zp;
                yield return 1;
                z.transform.position = zp;
                var zr0 = z.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled).ToList();
                Vector3 zg = zr0.Count > 0 ? zr0[0].bounds.center : z.transform.position;
                float zu = Vector3.Distance(zg, cam.transform.position);
                L($"BILGI zombi govde merkezi kameraya {F(zu, "F2")} m, oyuncuya yatay {F(new Vector2(zg.x - fpc.transform.position.x, zg.z - fpc.transform.position.z).magnitude, "F2")} m");
                var zb = z.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled).Select(r => r.bounds).ToList();
                L($"BILGI zombi {z.name} kameraya {F(zu, "F2")} m, orgu {zb.Count}, govde merkezi {(zb.Count > 0 ? zb[0].center.ToString("F2") : "-")}, oyuncu {fpc.transform.position.ToString("F2")}");
                // 11.12: zombinin ekrandaki kapladigi piksel kareden kareye cok degisiyor (toprak cikisi / durus: 9 px ... 48 000 px); gorunur oldugu ilk karede olc (en cok 8 deneme)
                int zf = 0, zn = 0;
                for (int deneme = 0; deneme < 8; deneme++)
                {
                    var zm = Maske(z.GetComponentsInChildren<Renderer>(false));
                    var tutZ = new HashSet<Renderer>(KolOrguleri().Concat(SilahOrguleri()).Concat(z.GetComponentsInChildren<Renderer>(false)));
                    var kapatZ = Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && !tutZ.Contains(r)).ToList();
                    foreach (var r in kapatZ) r.enabled = false;
                    var (za, zk) = Cift();
                    foreach (var r in kapatZ) r.enabled = true;
                    zf = 0; zn = 0;
                    for (int i = 0; i < zm.Length; i++)
                    {
                        if (!zm[i] || km[i]) continue;
                        zf = Math.Max(zf, Math.Max(Math.Abs(za[i].r - zk[i].r), Math.Max(Math.Abs(za[i].g - zk[i].g), Math.Abs(za[i].b - zk[i].b)))); zn++;
                    }
                    if (zn > 200) break;
                    L($"BILGI D4 zombi {deneme + 1}. denemede {zn} px (zombi yeterince gorunmuyor), 30 kare sonra tekrar");
                    yield return 30;
                    z.transform.position = zp;
                }
                Kontrol(zn > 200 && zf <= 1, $"D4 zombi ({F(zu, "F2")} m): isik acik / kapali en buyuk fark {zf}/255 ({zn} px; kapi <= 1)");
                Object.Destroy(z.gameObject);
                yield return 2;
            }
            e = Birak(); while (e.MoveNext()) yield return e.Current;
        }

        // D8 (12.12): balta gece spot dolgusu + agiz parlitisi (ayni karanlik yer, fener kapali)
        e = D8(); while (e.MoveNext()) yield return e.Current;

        // lamba altinda sniper (bilgi + onay karesi)
        SokakLambasi enYakin = null; float enD = float.MaxValue;
        foreach (var lm in Object.FindObjectsOfType<SokakLambasi>())
        {
            if (lm.kablosuz || lm.Projektor || lm.isiklar == null || lm.isiklar.Length == 0 || lm.isiklar[0] == null || !lm.isiklar[0].enabled) continue;
            float d = Vector3.Distance(lm.transform.position, karanlikYer);
            if (d < enD) { enD = d; enYakin = lm; }
        }
        if (enYakin != null)
        {
            Vector3 lp = enYakin.isiklar[0].transform.position; lp.y = karanlikYer.y;
            Vector3 hedef = lp + (karanlikYer - lp).normalized * 1.2f;
            if (NavMesh.SamplePosition(hedef, out NavMeshHit lh, 2f, NavMesh.AllAreas)) hedef = lh.position;
            if (cc != null) cc.enabled = false;
            fpc.transform.position = hedef + Vector3.up * 0.1f;
            if (cc != null) cc.enabled = true;
            yield return 20;
            e = Dondur(3); while (e.MoveNext()) yield return e.Current;
            L("BILGI lamba altinda " + Olc("sniper_lamba", out _, out _));
            Kaydet("sniper_lamba_alti");
            e = Birak(); while (e.MoveNext()) yield return e.Current;
        }
        else L("BILGI yanan sokak lambasi bulunamadi");

        // D6: gunduz
        if (gun != null)
        {
            gun.Saat = 12f;
            yield return 10;
            e = Dondur(3); while (e.MoveNext()) yield return e.Current;
            Kontrol(si.DolguSiddeti == 0f, $"D6 gunduz (gece agirligi {F(gun.GeceAgirligi)}): dolgu siddeti {F(si.DolguSiddeti)} (kapi 0)");
            e = Birak(); while (e.MoveNext()) yield return e.Current;
            gun.Saat = 23f;
            yield return 10;
        }

        // D7: Low kalite
        int eskiK = QualitySettings.GetQualityLevel();
        int low = Array.FindIndex(QualitySettings.names, n => n.ToLowerInvariant().Contains("low"));
        if (low >= 0)
        {
            // lambasiz karanlik yere geri (isik Low'da da yansin)
            if (cc != null) cc.enabled = false;
            fpc.transform.position = karanlikYer + Vector3.up * 0.1f;
            if (cc != null) cc.enabled = true;
            yield return 20;
            int h0 = hata;
            QualitySettings.SetQualityLevel(low, true);
            yield return 10;
            e = Dondur(3); while (e.MoveNext()) yield return e.Current;
            string sl = Olc("sniper_low", out _, out _);
            Kaydet("sniper_low");
            e = Birak(); while (e.MoveNext()) yield return e.Current;
            QualitySettings.SetQualityLevel(eskiK, true);
            yield return 5;
            Kontrol(hata == h0, $"D7 {QualitySettings.names[low]} kalitede hata yok ({hata - h0}); {sl}");
        }
        else L("BILGI Low kalite bulunamadi");
        yield return 5;
    }
}
