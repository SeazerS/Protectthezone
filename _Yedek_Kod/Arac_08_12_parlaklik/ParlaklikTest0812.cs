using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable E - parlaklik kapilari, gece, HUD'suz (yalniz kamera). Her bakista AYNI KAREDE birden cok cizim:
// varsayilan (hacim kapali), 08-12'nin -5'i (yalniz LGG gama -0.35), yeni -5, yeni +2 (0.7), yeni +5 (1.0), 08-12'nin +5'i (bilgi).
// Kapilar: varsayilan ve -5 08-12 ile piksel ayni (+-1/255); +5'te karanlik bolge kazanci <= 1.40 (hedef 1.3, dogrusal); koyu % (sRGB luma < 0.04)
// varsayilanin >= %85'i; lamba alti orta ton 1.25-1.5; patlak % (> 0.9) artisi <= 1 puan; kare ortalamasi -5 < 0 < +2 < +5; 15 m zombi kontrasti
// (fener kapali) varsayilanin <= 1.15 kati. Gece gogu bantlanmasi icin +5 kesitleri PNG. -ptOut <klasor> -ptSahne KarantinaSokagi|SampleScene
public static class ParlaklikTest0812
{
    static string cikti, sahne;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D tex;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-ptOut") ?? "E:/ptz_out/parlaklik_08_12";
        sahne = Arg("-ptSahne") ?? "KarantinaSokagi";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene($"Assets/Scenes/{sahne}.unity", OpenSceneMode.Single);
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
            if (kare < 60) return;
            if (akis == null) akis = Akis();
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Parlaklik.Uygula(Parlaklik.Varsayilan);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    // ---------------------------------------------------------------- 08-12 esdegeri: yalniz LGG gama (eski Parlaklik.cs)
    static Volume eskiHacim;
    static LiftGammaGain eskiLgg;
    static void Eski(float v)
    {
        if (eskiHacim == null)
        {
            var go = new GameObject("EskiParlaklik");
            var ornek = Object.FindObjectsOfType<Volume>().FirstOrDefault(x => x.gameObject.name != "ParlaklikHacmi");
            if (ornek != null) go.layer = ornek.gameObject.layer;
            eskiHacim = go.AddComponent<Volume>();
            eskiHacim.isGlobal = true; eskiHacim.priority = 900f; eskiHacim.weight = 1f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            eskiLgg = p.Add<LiftGammaGain>(true);
            eskiHacim.sharedProfile = p;
        }
        eskiLgg.gamma.Override(new Vector4(1f, 1f, 1f, (v - 0.5f) * 0.7f));
        eskiHacim.enabled = Mathf.Abs(v - 0.5f) > 0.002f;
    }
    static void EskiKapat() { if (eskiHacim != null) eskiHacim.enabled = false; }

    static Color32[] Ciz()
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        return tex.GetPixels32();
    }
    static void Kaydet(string ad) => File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));

    static float SrgbLuma(Color32 c) => (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
    static float Dogrusal(byte b) { float x = b / 255f; return x <= 0.04045f ? x / 12.92f : Mathf.Pow((x + 0.055f) / 1.055f, 2.4f); }
    static readonly float[] dog = Enumerable.Range(0, 256).Select(i => Dogrusal((byte)i)).ToArray();
    static float Lum(Color32 c) => 0.2126f * dog[c.r] + 0.7152f * dog[c.g] + 0.0722f * dog[c.b];

    class Ozet { public float ort, koyu, patlak; }
    static Ozet Ozetle(Color32[] p)
    {
        double t = 0; int k = 0, pt = 0, n = 0;
        for (int i = 0; i < p.Length; i += 3) { float l = SrgbLuma(p[i]); t += l; if (l < 0.04f) k++; if (l > 0.9f) pt++; n++; }
        return new Ozet { ort = (float)(t / n), koyu = 100f * k / n, patlak = 100f * pt / n };
    }
    // taban karesinde dogrusal isiklik [lo, hi] olan piksellerde ortalama kazanc
    static float Kazanc(Color32[] taban, Color32[] yeni, float lo, float hi, out int adet)
    {
        double a = 0, b = 0; adet = 0;
        for (int i = 0; i < taban.Length; i += 2)
        {
            float l = Lum(taban[i]);
            if (l < lo || l > hi) continue;
            a += l; b += Lum(yeni[i]); adet++;
        }
        return adet > 0 && a > 0 ? (float)(b / a) : 0f;
    }
    static int EnBuyukFark(Color32[] a, Color32[] b)
    {
        int m = 0;
        for (int i = 0; i < a.Length; i++) m = Math.Max(m, Math.Max(Math.Abs(a[i].r - b[i].r), Math.Max(Math.Abs(a[i].g - b[i].g), Math.Abs(a[i].b - b[i].b))));
        return m;
    }
    static float Weber(Color32[] p, Dusman d)
    {
        var rs = d.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && (r is SkinnedMeshRenderer || r is MeshRenderer)).ToArray();
        if (rs.Length == 0) return float.NaN;
        Bounds bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        float x0 = 1, y0 = 1, x1 = 0, y1 = 0;
        for (int c = 0; c < 8; c++)
        {
            Vector3 q = bb.center + Vector3.Scale(bb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            Vector3 v = cam.WorldToViewportPoint(q);
            if (v.z <= 0f) return float.NaN;
            x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
        }
        int W = rt.width, H = rt.height;
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hw = (x1 - x0) * 0.5f, hh = (y1 - y0) * 0.5f;
        double ic = 0, cv = 0; int ni = 0, nc = 0;
        for (int y = Mathf.Max(0, (int)((cy - hh * 1.3f) * H)); y < Mathf.Min(H, (int)((cy + hh * 1.3f) * H)); y++)
            for (int x = Mathf.Max(0, (int)((cx - hw * 1.6f) * W)); x < Mathf.Min(W, (int)((cx + hw * 1.6f) * W)); x++)
            {
                float fx = x / (float)W, fy = y / (float)H;
                float l = SrgbLuma(p[y * W + x]);
                if (Mathf.Abs(fx - cx) < hw * 0.3f && Mathf.Abs(fy - cy) < hh * 0.6f) { ic += l; ni++; }
                else if (fx < x0 || fx > x1 || fy < y0 || fy > y1) { cv += l; nc++; }
            }
        if (ni == 0 || nc == 0) return float.NaN;
        float mi = (float)(ic / ni), mc = (float)(cv / nc);
        return (mi - mc) / Mathf.Max(0.01f, mc);
    }

    static IEnumerator Akis()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        if (sahne == "KarantinaSokagi" && gm.gunSistemi != null) gm.gunSistemi.Saat = 23f;
        if (ElFeneri.Aktif != null) ElFeneri.Aktif.TestAc(false);
        yield return 90;
        L($"{sahne}: gece agirligi {(gm.gunSistemi != null ? gm.gunSistemi.GeceAgirligi : -1f):F2}, saat {(gm.gunSistemi != null ? gm.gunSistemi.SaatiAl() : "-")}");
        // 15 m onde (bakis 0) bir zombi: kontrast olcumu
        var kalip = gm.Stages[0].turler.Select(t => t.prefab).First(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<Dusman>().bombaHasari <= 0f && !p.name.StartsWith("Zombiegirl"));
        Vector3 goz = fpc.transform.position;
        float[] yawlar = { 0f, 90f, 180f, 270f };
        // adaylar "gama:orta,..." (ilki uretimdeki); 08.12 Fable yedegi 0.10:0 (asimetrik gama), oneri 0.03:0.10
        var IC = CultureInfo.InvariantCulture;
        var adaylar = (Arg("-ptAday") ?? $"{Parlaklik.AcikGama.ToString(IC)}:{Parlaklik.AcikOrta.ToString(IC)},0.10:0,0.03:0.10").Split(',')
            .Select(x => { var q = x.Split(':'); return (float.Parse(q[0], IC), float.Parse(q[1], IC)); }).ToList();
        L("adaylar: " + string.Join(" | ", adaylar.Select(a => $"gama {a.Item1:F2} orta {a.Item2:F2}")));
        Dusman zombi = null;
        var tumKazancKoyu = new List<float>(); var tumKazancOrta = new List<float>();
        int kotuPiksel = 0;
        for (int bi = 0; bi < yawlar.Length; bi++)
        {
            float yaw = yawlar[bi];
            fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 2f);
            if (bi == 0)
            {
                Vector3 hedef = goz + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 15f;
                if (NavMesh.SamplePosition(hedef, out NavMeshHit h, 5f, NavMesh.AllAreas))
                {
                    Cagir(gm, "DusmanOlustur", kalip);
                    zombi = Dusman.Hepsi.Last();
                    var ajan = zombi.GetComponent<NavMeshAgent>();
                    ajan.Warp(h.position); ajan.isStopped = true;
                    Vector3 y = goz - zombi.transform.position; y.y = 0f;
                    if (y.sqrMagnitude > 0.01f) zombi.transform.rotation = Quaternion.LookRotation(y);
                    foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
            }
            yield return 20;
            // ayni karede cizimler: varsayilan, -5 (yeni / 08-12), 08-12 +5
            EskiKapat(); Parlaklik.Uygula(0.5f); var p0 = Ciz(); Kaydet($"{sahne}_b{bi}_0"); var o0 = Ozetle(p0);
            EskiKapat(); Parlaklik.Uygula(0.5f); var p0b = Ciz();
            Parlaklik.Uygula(0.5f); Eski(0f); var pe5 = Ciz();
            EskiKapat(); Parlaklik.Uygula(0f); var pm5 = Ciz(); Kaydet($"{sahne}_b{bi}_eksi5"); var om5 = Ozetle(pm5);
            Parlaklik.Uygula(0.5f); Eski(1f); var peP5 = Ciz(); var oeP5 = Ozetle(peP5);
            EskiKapat(); Parlaklik.Uygula(0.5f);
            int gurultu = EnBuyukFark(p0, p0b), fEksi = EnBuyukFark(pe5, pm5);
            float kKe = Kazanc(p0, peP5, 0.003f, 0.03f, out _), kOe = Kazanc(p0, peP5, 0.1f, 0.4f, out _);
            L($"BAKIS {bi} (yaw {yaw:F0}): ort -5 {om5.ort:F3} / 0 {o0.ort:F3} (08-12 +5 {oeP5.ort:F3}, koyu x{kKe:F2}, orta x{kOe:F2}); koyu % {o0.koyu:F1}; patlak % {o0.patlak:F2}; ayni kare gurultu {gurultu}/255, -5 yeni-eski en buyuk fark {fEksi}/255");
            Kontrol(gurultu <= 1, $"bakis {bi}: varsayilan cizim kararli (ayni kare iki cizim farki {gurultu}/255)");
            Kontrol(fEksi <= 1, $"bakis {bi}: -5 08-12 ile piksel ayni (en buyuk fark {fEksi}/255)");
            Kontrol(Parlaklik.Ofset == 0f && Parlaklik.OrtaTon == 0f, $"bakis {bi}: varsayilanda hacim kapali (gama {Parlaklik.Ofset:F3}, orta {Parlaklik.OrtaTon:F3})");
            float w0 = bi == 0 && zombi != null ? Weber(p0, zombi) : float.NaN;
            // adaylar: ilki uretimdeki (kapisi hata sayar), digerleri ADAY satiri (karar icin)
            for (int ai = 0; ai < adaylar.Count; ai++)
            {
                var (ag, ao) = adaylar[ai];
                string an = $"[gama {ag:F2} orta {ao:F2}]";
                Parlaklik.AcikGama = ag; Parlaklik.AcikOrta = ao;
                Parlaklik.Uygula(0.7f); var pp2 = Ciz(); var op2 = Ozetle(pp2);
                Parlaklik.Uygula(1f); var pp5 = Ciz(); var op5 = Ozetle(pp5);
                if (ai == 0) { Kaydet($"{sahne}_b{bi}_arti5"); if (bi < 2) File.WriteAllBytes(Path.Combine(cikti, $"{sahne}_b{bi}_arti5_gok.png"), tex.EncodeToPNG()); }
                else Kaydet($"{sahne}_b{bi}_arti5_aday{ai}");
                Parlaklik.Uygula(0.5f);
                float kK = Kazanc(p0, pp5, 0.003f, 0.03f, out int nK), kO = Kazanc(p0, pp5, 0.1f, 0.4f, out int nO);
                if (ai == 0) { if (nK > 200) tumKazancKoyu.Add(kK); if (nO > 200) tumKazancOrta.Add(kO); }
                float altO = ai == 0 ? 1.25f : (ao <= 0f ? 1.08f : 1.25f);
                L($"   {an} +2 ort {op2.ort:F3}, +5 ort {op5.ort:F3}; +5 koyu x{kK:F2} ({nK} px), orta x{kO:F2} ({nO} px); koyu % {o0.koyu:F1} -> {op5.koyu:F1}; patlak % -> {op5.patlak:F2}");
                Action<bool, string> K = (ok, s) => { if (ai == 0) Kontrol(ok, s); else L((ok ? "ADAY TAMAM " : "ADAY KACTI ") + s); };
                K(nK < 200 || kK <= 1.40f, $"bakis {bi} {an}: +5 karanlik bolge kazanci <= 1.40 (x{kK:F2}, {nK} px)");
                K(o0.koyu < 1f || op5.koyu >= 0.85f * o0.koyu, $"bakis {bi} {an}: +5 koyu % varsayilanin >= %85'i ({op5.koyu:F1} / {o0.koyu:F1})");
                K(nO < 200 || (kO >= altO && kO <= 1.5f), $"bakis {bi} {an}: +5 lamba alti orta ton {altO:F2}-1.5 (x{kO:F2}, {nO} px)");
                K(op5.patlak - o0.patlak <= 1f, $"bakis {bi} {an}: +5 patlak % artisi <= 1 puan ({o0.patlak:F2} -> {op5.patlak:F2})");
                K(om5.ort < o0.ort && o0.ort < op2.ort && op2.ort < op5.ort, $"bakis {bi} {an}: ortalama -5 < 0 < +2 < +5 ({om5.ort:F3} < {o0.ort:F3} < {op2.ort:F3} < {op5.ort:F3})");
                if (bi == 0 && zombi != null)
                {
                    float w5 = Weber(pp5, zombi);
                    L($"   {an} 15 m zombi (fener kapali) weber: 0 {w0:+0.00;-0.00}, +5 {w5:+0.00;-0.00}");
                    K(!float.IsNaN(w0) && !float.IsNaN(w5) && Mathf.Abs(w5) <= 1.15f * Mathf.Abs(w0) + 0.01f, $"15 m {an}: zombi kontrasti +5'te varsayilanin <= 1.15 kati (|{w5:F2}| / |{w0:F2}|)");
                }
            }
            Parlaklik.AcikGama = adaylar[0].Item1; Parlaklik.AcikOrta = adaylar[0].Item2;
            if (fEksi > 1) kotuPiksel++;
        }
        if (tumKazancKoyu.Count > 0) L($"OZET {sahne}: +5 koyu kazanc ort x{tumKazancKoyu.Average():F2} (en cok x{tumKazancKoyu.Max():F2}), orta ton ort x{(tumKazancOrta.Count > 0 ? tumKazancOrta.Average() : 0f):F2}");
        yield return 2;
    }
}
