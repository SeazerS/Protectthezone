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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable A - sniper / magnum incelemesi her karede (30 fps = 0.033 sn): cekme, bosta, inceleme + bitis
// sonrasi, %30 / %60 / %90 iptal, silah degistirerek iptal; keles / pompali / balta incelemesi 3 karede bir. Her karede olcum: silahin kameraya gore
// sicramasi (aci / konum), elin silaha gore kaymasi, kol / el yakin kesme, kadraj, NaN. Supheli kareler isaretlenir. -ikOut <klasor>
public static class InceleKare0812
{
    static string cikti;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly StringBuilder csv = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly string[] Adlar = { "keles", "pompali", "magnum", "sniper", "balta" };

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-ikOut") ?? "E:/ptz_out/incele_08_12/kare";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        csv.AppendLine("seri,i,inc_t,dpos_cm,dang_deg,govde_dang_deg,kayma_sag_cm,kayma_sol_cm,yakin_m,ust_kol,kadraj,cevirme,dugme,isaret");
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
        L("BITTI hata=" + hata);
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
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
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        L($"kamera yakin kesme {cam.nearClipPlane:F3}, fov {cam.fieldOfView:F1}, en-boy {cam.aspect:F3}");
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
        Object.DestroyImmediate(tex);
    }

    // ---------------------------------------------------------------- olcum
    static Transform Bul(Transform k, string ad) => k == null ? null : k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);

    class Satir
    {
        public string ad; public int i; public float incT, cevirme, dugme, yakin = 9f, kadraj;
        public Vector3 pos, govdePos, sagLok, solLok, sagDunya, solDunya; public Quaternion rot, govdeRot; public bool ust, nan, govdeVar, sagVar, solVar;
        public float dpos, dang, govdeDang, kaymaSag, kaymaSol; public string isaret = "";
    }
    static readonly List<Satir> seri = new List<Satir>();
    static string seriAd;
    static Transform dugum, govde, elSag, elSol;
    static Transform[] kolU = new Transform[2], kolA = new Transform[2], kolE = new Transform[2];
    static Renderer[] silahRend;

    static void SeriBasla(string ad)
    {
        seriAd = ad;
        seri.Clear();
        var s = SilahTemel.Eldeki;
        dugum = s != null ? (s.transform.Find("Silah") ?? s.transform) : null;
        govde = dugum != null ? dugum.Find("gun_complete_v2") : null;
        elSag = Bul(s != null ? s.transform : null, "hand_r");
        elSol = Bul(s != null ? s.transform : null, "hand_l");
        string[] y = { "l", "r" };
        for (int k = 0; k < 2; k++)
        {
            kolU[k] = Bul(s != null ? s.transform : null, "upperarm_" + y[k]);
            kolA[k] = Bul(s != null ? s.transform : null, "lowerarm_" + y[k]);
            kolE[k] = Bul(s != null ? s.transform : null, "hand_" + y[k]);
        }
        silahRend = dugum != null ? dugum.GetComponentsInChildren<MeshRenderer>(false).Cast<Renderer>().ToArray() : new Renderer[0];
        if (silahRend.Length == 0 && dugum != null) silahRend = dugum.GetComponentsInChildren<Renderer>(false).Where(r => !(r is SkinnedMeshRenderer)).ToArray();
    }

    static bool Gorunur(Vector3 p, float r, out float z)
    {
        Vector3 c = cam.transform.InverseTransformPoint(p);
        z = c.z;
        if (c.z < 0.001f) return false;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect;
        return Mathf.Abs(c.x) < c.z * tanH + r && Mathf.Abs(c.y) < c.z * tanV + r;
    }

    static void Olc(bool kaydet = true)
    {
        if (dugum == null) return;
        var si = SilahInceleme.Instance;
        var r = new Satir { ad = seriAd, i = seri.Count, incT = SilahInceleme.Suruyor ? si.Zaman : -1f, cevirme = si != null ? si.CevirmeAcisi : 0f, dugme = si != null ? si.DugmeAgirligi : 0f };
        r.pos = cam.transform.InverseTransformPoint(dugum.position);
        r.rot = Quaternion.Inverse(cam.transform.rotation) * dugum.rotation;
        r.nan = float.IsNaN(dugum.position.x) || float.IsNaN(dugum.position.y) || float.IsNaN(dugum.position.z);
        if (govde != null) { r.govdeVar = true; r.govdePos = cam.transform.InverseTransformPoint(govde.position); r.govdeRot = Quaternion.Inverse(cam.transform.rotation) * govde.rotation; }
        if (elSag != null) { r.sagVar = true; r.sagLok = dugum.InverseTransformPoint(elSag.position); r.sagDunya = elSag.position; }
        if (elSol != null) { r.solVar = true; r.solLok = dugum.InverseTransformPoint(elSol.position); r.solDunya = elSol.position; }
        for (int k = 0; k < 2; k++)
        {
            if (kolU[k] == null || kolA[k] == null || kolE[k] == null) continue;
            for (int j = 0; j <= 10; j++)
            {
                if (Gorunur(Vector3.Lerp(kolU[k].position, kolA[k].position, j / 10f), 0.03f, out float z1)) { r.ust = true; r.yakin = Mathf.Min(r.yakin, z1); }
                if (Gorunur(Vector3.Lerp(kolA[k].position, kolE[k].position, j / 10f), 0.03f, out float z2)) r.yakin = Mathf.Min(r.yakin, z2);
            }
        }
        // kadraj: silah orgulerinin sinir kutusu koselerinin ekranda kalan payi
        int ic = 0, top = 0;
        foreach (var rd in silahRend)
        {
            if (rd == null || !rd.enabled) continue;
            var b = rd.bounds;
            for (int c = 0; c < 8; c++)
            {
                Vector3 p = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                Vector3 v = cam.WorldToViewportPoint(p);
                top++;
                if (v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f) ic++;
            }
        }
        r.kadraj = top > 0 ? ic / (float)top : 1f;
        if (seri.Count > 0)
        {
            var o = seri[seri.Count - 1];
            r.dpos = (r.pos - o.pos).magnitude * 100f;
            r.dang = Quaternion.Angle(r.rot, o.rot);
            if (r.govdeVar && o.govdeVar) r.govdeDang = Quaternion.Angle(r.govdeRot, o.govdeRot);
            // el kaymasi: onceki karede silaha gore oldugu yer bu karede silahla birlikte nereye gitmeliydi
            if (r.sagVar && o.sagVar) r.kaymaSag = (dugum.TransformPoint(o.sagLok) - r.sagDunya).magnitude * 100f;
            if (r.solVar && o.solVar) r.kaymaSol = (dugum.TransformPoint(o.solLok) - r.solDunya).magnitude * 100f;
        }
        if (kaydet) seri.Add(r);
    }

    static float Kom(Func<Satir, float> f, int i) => i >= 0 && i < seri.Count ? f(seri[i]) : 0f;

    // yalitik sicrama: deger esikten buyuk ve iki komsunun en buyugunun 2.5 katindan fazla
    static bool Sivri(Func<Satir, float> f, int i, float esik) { float v = f(seri[i]); return v > esik && v > 2.5f * Mathf.Max(Kom(f, i - 1), Kom(f, i + 1)); }

    static void SeriBitir(int incBas = -1, int incSon = -1)
    {
        int isaretli = 0;
        for (int i = 0; i < seri.Count; i++)
        {
            var r = seri[i];
            var isr = new List<string>();
            if (i > 0 && Sivri(x => x.dang, i, 4f)) isr.Add("SICRAMA_ACI");
            if (i > 0 && Sivri(x => x.dpos, i, 1.0f)) isr.Add("SICRAMA_KONUM");
            if (i > 0 && r.govdeVar && Sivri(x => x.govdeDang, i, 6f)) isr.Add("GOVDE_SICRAMA");
            if (i > 0 && i > 1 && r.govdeVar && Mathf.Abs(r.govdeDang - seri[i - 1].govdeDang) > Mathf.Max(10f, 0.6f * Mathf.Max(r.govdeDang, seri[i - 1].govdeDang))) isr.Add("GOVDE_IVME");
            if (i > 0 && Sivri(x => x.kaymaSag, i, 1.0f)) isr.Add("EL_SAG_KAYMA");
            if (i > 0 && Sivri(x => x.kaymaSol, i, 1.0f)) isr.Add("EL_SOL_KAYMA");
            if (r.yakin < cam.nearClipPlane + 0.03f) isr.Add("YAKIN_KESME");
            if (r.kadraj < 0.5f) isr.Add("KADRAJ");
            if (r.nan) isr.Add("NAN");
            if (i == incBas) isr.Add("BAS");
            if (i == incSon) isr.Add("SON");
            r.isaret = string.Join("|", isr);
            if (isr.Any(x => x != "BAS" && x != "SON")) isaretli++;
            csv.AppendLine(string.Join(",", r.ad, r.i.ToString(IC), r.incT.ToString("F3", IC), r.dpos.ToString("F2", IC), r.dang.ToString("F2", IC), r.govdeDang.ToString("F2", IC),
                r.kaymaSag.ToString("F2", IC), r.kaymaSol.ToString("F2", IC), r.yakin.ToString("F3", IC), r.ust ? "1" : "0", r.kadraj.ToString("F2", IC),
                r.cevirme.ToString("F0", IC), r.dugme.ToString("F2", IC), r.isaret));
        }
        float enAci = seri.Count > 1 ? seri.Skip(1).Max(x => x.dang) : 0f, enKonum = seri.Count > 1 ? seri.Skip(1).Max(x => x.dpos) : 0f;
        float enSag = seri.Count > 1 ? seri.Skip(1).Max(x => x.kaymaSag) : 0f, enSol = seri.Count > 1 ? seri.Skip(1).Max(x => x.kaymaSol) : 0f;
        float enYakin = seri.Count > 0 ? seri.Min(x => x.yakin) : 9f, enKadraj = seri.Count > 0 ? seri.Min(x => x.kadraj) : 1f;
        int ust = seri.Count(x => x.ust);
        L($"SERI {seriAd}: {seri.Count} kare, isaretli {isaretli}; en buyuk kare farki aci {enAci:F1} derece / konum {enKonum:F2} cm, el kaymasi sag {enSag:F2} / sol {enSol:F2} cm, " +
          $"kol en yakin {enYakin:F3} m, ust kol gorunen {ust}, kadraj en az {enKadraj:F2}");
        foreach (var r in seri.Where(x => !string.IsNullOrEmpty(x.isaret) && x.isaret != "BAS" && x.isaret != "SON"))
            L($"   ISARET {seriAd}_{r.i:000} t {r.incT:F3}: {r.isaret} (aci {r.dang:F1}, konum {r.dpos:F2} cm, govde {r.govdeDang:F1}, el sag {r.kaymaSag:F2} sol {r.kaymaSol:F2}, yakin {r.yakin:F3}, kadraj {r.kadraj:F2})");
    }

    // ---------------------------------------------------------------- akis
    static IEnumerator Bekle(int n) { yield return n; }

    static IEnumerator Akis()
    {
        Kontrol(SilahInceleme.Instance != null, "SilahInceleme var");
        foreach (int w in new[] { 3, 2 }) { var e = Yogun(w); while (e.MoveNext()) yield return e.Current; }
        foreach (int w in new[] { 0, 1, 4 }) { var e = Seyrek(w); while (e.MoveNext()) yield return e.Current; }
    }

    static IEnumerator Yogun(int w)
    {
        string ad = Adlar[w];
        // cekme: baska silahtan animasyonlu degisimle
        gm.SilahiAnindaDegistir((w + 1) % 5);
        yield return 40;
        Cagir(gm, "WeaponsChanged", w);
        yield return 1;
        SeriBasla(ad + "_cekme");
        int k = 0;
        while ((SilahDegistirme.Suruyor || k < 4) && k < 120) { SeriBasla2(); Olc(); Cek($"{ad}_cekme_{k:000}"); k++; yield return 1; }
        for (int j = 0; j < 6; j++) { Olc(); Cek($"{ad}_cekme_{k:000}"); k++; yield return 1; }
        SeriBitir();
        Kontrol(SilahTemel.Eldeki != null && SilahTemel.Eldeki.SilahAdı != null, $"{ad}: cekme bitti ({k} kare, eldeki {SilahTemel.Eldeki?.SilahAdı})");
        yield return 30;

        // bosta + tam inceleme (her kare) + bitis sonrasi 12 kare
        SeriBasla(ad + "_inceleme");
        for (int j = 0; j < 3; j++) { Olc(); Cek($"{ad}_inceleme_{seri.Count - 1:000}"); yield return 1; }
        bool ok = SilahInceleme.Instance.Baslat();
        Kontrol(ok, $"{ad}: inceleme basladi (sure {SilahInceleme.Sure(SilahTemel.Eldeki):F2} sn)");
        int bas = seri.Count, son = -1, guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) { Olc(); Cek($"{ad}_inceleme_{seri.Count - 1:000}"); yield return 1; }
        son = seri.Count;
        for (int j = 0; j < 12; j++) { Olc(); Cek($"{ad}_inceleme_{seri.Count - 1:000}"); yield return 1; }
        Kontrol(!SilahInceleme.Suruyor, $"{ad}: inceleme bitti ({son - bas} kare)");
        // bitiste bosta pozuna donus: ilk bosta karesine gore
        var b0 = seri[0]; var bn = seri[seri.Count - 1];
        float dp = (bn.pos - b0.pos).magnitude * 1000f, da = Quaternion.Angle(bn.rot, b0.rot);
        // bosta salinimi (nefes) da oynatir: hata degil bilgi, buyukse gozle bakilir
        L($"{(dp < 1.5f && da < 0.5f ? "BILGI" : "BULGU")} {ad}: inceleme sonrasi bosta pozuna donus (ilk bosta karesine gore konum farki {dp:F2} mm, aci {da:F2} derece)");
        SeriBitir(bas, son);
        yield return 20;

        // iptal: %30 / %60 / %90
        float sure = SilahInceleme.Sure(SilahTemel.Eldeki);
        foreach (float oran in new[] { 0.3f, 0.6f, 0.9f })
        {
            string sad = $"{ad}_iptal{Mathf.RoundToInt(oran * 100)}";
            SilahInceleme.Instance.Baslat();
            guv = 0;
            while (SilahInceleme.Suruyor && SilahInceleme.Instance.Zaman < oran * sure && guv++ < 200) yield return 1;
            SeriBasla(sad);
            Olc(); Cek($"{sad}_{0:000}");
            float t0 = Time.time;
            SilahInceleme.Instance.Iptal();
            int bitisKare = -1;
            int sinir = 7;
            for (int j = 1; j <= Math.Max(12, sinir + 2); j++) { yield return 1; Olc(); Cek($"{sad}_{j:000}"); if (bitisKare < 0 && !SilahInceleme.Suruyor) bitisKare = j; }
            Kontrol(bitisKare > 0 && bitisKare <= sinir, $"{sad}: iptal {bitisKare} karede ({bitisKare / 30f:F3} sn) bitti (sinir {sinir} kare)");
            SeriBitir(0, bitisKare);
            yield return 20;
        }

        // silah degistirerek iptal (%50)
        {
            string sad = $"{ad}_degisiptal";
            SilahInceleme.Instance.Baslat();
            guv = 0;
            while (SilahInceleme.Suruyor && SilahInceleme.Instance.Zaman < 0.5f * sure && guv++ < 200) yield return 1;
            SeriBasla(sad);
            Olc(); Cek($"{sad}_{0:000}");
            Cagir(gm, "WeaponsChanged", (w + 1) % 5);
            for (int j = 1; j <= 15; j++) { yield return 1; if (SilahTemel.Eldeki == null) continue; SeriBasla2(); Olc(); Cek($"{sad}_{j:000}"); }
            Kontrol(!SilahInceleme.Suruyor, $"{sad}: silah degisimiyle inceleme birakildi");
            SeriBitir();
            guv = 0;
            while (SilahDegistirme.Suruyor && guv++ < 200) yield return 1;
            gm.SilahiAnindaDegistir(w);
            yield return 40;
        }
    }

    // silah degisirken eldeki degisebilir: olcum dugumlerini guncelle (seri kaydi korunur)
    static void SeriBasla2()
    {
        var eski = new List<Satir>(seri);
        string a = seriAd;
        SeriBasla(a);
        seri.AddRange(eski);
    }

    static IEnumerator Seyrek(int w)
    {
        string ad = Adlar[w];
        gm.SilahiAnindaDegistir(w);
        yield return 40;
        SeriBasla(ad + "_inceleme");
        Olc(); Cek($"{ad}_inceleme_{0:000}");
        bool ok = SilahInceleme.Instance.Baslat();
        Kontrol(ok, $"{ad}: inceleme basladi (sure {SilahInceleme.Sure(SilahTemel.Eldeki):F2} sn)");
        int bas = seri.Count, guv = 0, adim = 0;
        while (SilahInceleme.Suruyor && guv++ < 300)
        {
            Olc();
            if (adim++ % 3 == 0) Cek($"{ad}_inceleme_{seri.Count - 1:000}");
            yield return 1;
        }
        int son = seri.Count;
        for (int j = 0; j < 6; j++) { Olc(); if (j % 3 == 0 || j == 5) Cek($"{ad}_inceleme_{seri.Count - 1:000}"); yield return 1; }
        var b0 = seri[0]; var bn = seri[seri.Count - 1];
        Kontrol(!SilahInceleme.Suruyor, $"{ad}: inceleme bitti ({son - bas} kare)");
        L($"{ad}: inceleme sonrasi bosta farki konum {(bn.pos - b0.pos).magnitude * 1000f:F2} mm, aci {Quaternion.Angle(bn.rot, b0.rot):F2} derece");
        SeriBitir(bas, son);
        yield return 20;
    }
}
