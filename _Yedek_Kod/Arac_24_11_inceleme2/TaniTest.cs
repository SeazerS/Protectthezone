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

// GECICI (kopyada, sessiz): 24.11 ikinci inceleme turu tanisi. (1) her silahta incelemede kol / eldiven DERISININ (bake) kameraya en yakin
// noktasi (gorus konisi icinde, yakin kesme 0.2) zamana gore; bosta durusu taban. (2) sniper: "scope" adli aglar (aktif mi), gorunen
// durbunun yakin cekimleri (yan / ust / arka), bulunan dugme noktasi. (3) balta: kafanin poz uzayinda agiz kenari (y dilimlerinde en uc z),
// sol el kemikleri. -tnOut <klasor>
public static class TaniTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-tnOut") ?? "E:/ptz_out/tani_24_11";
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

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (olcuyor && SilahTemel.Eldeki != null) DeriOlc(SilahInceleme.Suruyor ? SilahInceleme.Instance.Zaman : -1f);
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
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

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
        Object.DestroyImmediate(tex);
    }

    // ---- deri yakinligi
    static bool olcuyor;
    static readonly Dictionary<string, List<(float t, float z, int n)>> deri = new Dictionary<string, List<(float, float, int)>>();
    static Mesh bake;
    static void DeriOlc(float zaman)
    {
        var s = SilahTemel.Eldeki;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tanH = tanV * cam.aspect;
        float enAz = 9f; int yakin = 0;
        if (bake == null) bake = new Mesh();
        foreach (var smr in s.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || !smr.gameObject.activeInHierarchy) continue;
            smr.BakeMesh(bake, true);
            var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            var c2 = cam.transform.worldToLocalMatrix * m;
            var v = bake.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 p = c2.MultiplyPoint3x4(v[i]);
                float zc = Mathf.Max(p.z, cam.nearClipPlane);
                if (Mathf.Abs(p.x) > zc * tanH || Mathf.Abs(p.y) > zc * tanV) continue;
                if (p.z < enAz) enAz = p.z;
                if (p.z < 0.24f) yakin++;
            }
        }
        string ad = s.SilahAdı + (zaman < 0f ? "_bosta" : "");
        if (!deri.TryGetValue(ad, out var l)) deri[ad] = l = new List<(float, float, int)>();
        l.Add((zaman, enAz, yakin));
    }

    static Transform Bul(Transform k, string ad) => k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static string V(Vector3 v) => $"({v.x:F3}, {v.y:F3}, {v.z:F3})";

    static void Kur()
    {
        gm = GameManager.Instance;
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        L($"kamera fov {cam.fieldOfView:F1} near {cam.nearClipPlane} aspect {cam.aspect:F3}");

        string[] adlar = { "keles", "pompali", "magnum", "sniper", "balta" };
        for (int i = 0; i < adlar.Length; i++)
        {
            int ix = i;
            Sonra(10, () => gm.SilahiAnindaDegistir(ix));
            // bosta taban: 20 kare
            Sonra(30, () => olcuyor = true);
            Sonra(20, () => { olcuyor = false; if (ix == 3) SniperTani(); if (ix == 4) BaltaTani(); });
            Sonra(2, () => { olcuyor = true; SilahInceleme.Instance.Baslat(); });
            if (ix == 0)
            {
                // keles: 0.1 sn'de bir kare
                for (int k = 0; k < 20; k++) { int kk = k; Sonra(k == 0 ? 3 : 3, () => Cek($"keles_{kk * 0.1f + 0.1f:0.0}".Replace('.', '_').Replace(',', '_'))); }
            }
            if (ix == 3)
            {
                // sniper 2.3 - 3.4 arasi yakin cekim + kare
                Sonra(69, () => { Cek("sniper_2_3"); Yakin("sniper_yakin_2_3"); });
                Sonra(9, () => { Cek("sniper_2_6"); Yakin("sniper_yakin_2_6"); });
                Sonra(9, () => { Cek("sniper_2_9"); Yakin("sniper_yakin_2_9"); SolElDurumu(); });
                Sonra(9, () => { Cek("sniper_3_2"); Yakin("sniper_yakin_3_2"); });
            }
            if (ix == 4)
            {
                for (int k = 0; k < 6; k++) { int kk = k; Sonra(12, () => Cek($"balta_{(kk + 1) * 0.4f:0.0}".Replace('.', '_').Replace(',', '_'))); }
            }
            Sonra(ix == 0 ? 60 : ix == 3 ? 20 : ix == 4 ? 20 : 95, () => { olcuyor = false; });
        }
        Sonra(5, () =>
        {
            foreach (var kv in deri)
            {
                var l = kv.Value;
                if (kv.Key.EndsWith("_bosta")) { L($"DERI {kv.Key}: en yakin {l.Min(x => x.z):F3} m, yakin(<0.24) kose {l.Max(x => x.n)}"); continue; }
                var e = l.OrderBy(x => x.z).First();
                L($"DERI {kv.Key}: en yakin {e.z:F3} m (t {e.t:F2}), yakin(<0.24) kose en cok {l.Max(x => x.n)}");
                L("   zaman: " + string.Join(" ", l.Where((x, j) => j % 3 == 0).Select(x => $"{x.t:F1}:{x.z:F2}/{x.n}")));
            }
        });
    }

    static void SolElDurumu()
    {
        var s = SilahTemel.Eldeki;
        var si = SilahInceleme.Instance;
        var c = cam.transform;
        L($"sniper t {si.Zaman:F2} dugme agirlik {si.DugmeAgirligi:F2} dugme (kamera) {V(c.InverseTransformPoint(si.DugmeDunya))}");
        foreach (var n in new[] { "hand_l", "index_01_l", "index_03_l", "middle_01_l", "middle_03_l", "thumb_03_l", "lowerarm_l", "upperarm_l" })
        {
            var t = Bul(s.transform, n);
            if (t != null) L($"   {n} {V(c.InverseTransformPoint(t.position))}");
        }
    }

    // gorunen durbun: yan / ust / arka yakin cekim (kamera kopyasi)
    static void Yakin(string ad)
    {
        var s = SilahTemel.Eldeki;
        var mf = s.GetComponentsInChildren<MeshFilter>().FirstOrDefault(x => x.sharedMesh != null && x.sharedMesh.name.ToLowerInvariant().Contains("scope"));
        if (mf == null) return;
        var r = mf.GetComponent<Renderer>();
        Vector3 mrk = r.bounds.center;
        var go = new GameObject("TaniKamera");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.nearClipPlane = 0.01f; c.fieldOfView = 30f;
        var kok = BombaAtici.Instance.SilahKoku;
        Vector3[] yonler = { -cam.transform.right, cam.transform.up, -cam.transform.forward };
        string[] ek = { "yan", "ust", "on" };
        for (int i = 0; i < 3; i++)
        {
            go.transform.position = mrk - yonler[i] * -0.45f;
            go.transform.rotation = Quaternion.LookRotation(mrk - go.transform.position, i == 1 ? cam.transform.forward : cam.transform.up);
            Cek(ad + "_" + ek[i], c);
        }
        Object.DestroyImmediate(go);
    }

    static void SniperTani()
    {
        var s = SilahTemel.Eldeki;
        L("SNIPER aglari:");
        foreach (var mf in s.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = mf.GetComponent<Renderer>();
            string yol = mf.transform.name; var p = mf.transform.parent; while (p != null && p != s.transform) { yol = p.name + "/" + yol; p = p.parent; }
            L($"   {yol} mesh '{mf.sharedMesh?.name}' aktif {mf.gameObject.activeInHierarchy} renderer {(r != null && r.enabled)} okunur {mf.sharedMesh?.isReadable} " +
              $"sinir(kamera) {(r != null ? V(cam.transform.InverseTransformPoint(r.bounds.center)) + " +-" + V(r.bounds.extents) : "-")}");
        }
        var kok = BombaAtici.Instance.SilahKoku;
        L($"kok up (kamera) {V(cam.transform.InverseTransformDirection(kok.up))}");
        foreach (var smr in s.GetComponentsInChildren<SkinnedMeshRenderer>(true)) L($"   deri {smr.name} aktif {smr.gameObject.activeInHierarchy} kok {smr.rootBone?.name}");
        // bosta da yakin cekim
        Yakin("sniper_bosta");
    }

    static void BaltaTani()
    {
        var s = SilahTemel.Eldeki;
        var bk = s.GetComponent<BaltaKollari>();
        if (bk == null) { L("BaltaKollari yok"); return; }
        var p = BaltaKollari.PozAl(BaltaKollari.Bosta);
        var c = cam.transform;
        L($"BALTA balta={bk.balta?.name} solKavramaY {bk.solKavramaY} solTutusKonum {V(bk.solTutusKonum)} sagTutusKonum {V(bk.sagTutusKonum)}");
        // poz uzayi: kavrama noktasi kokeni, y sap, z agiz
        Quaternion qi = Quaternion.Inverse(p.donus);
        var noktalar = new List<Vector3>();
        foreach (var mf in bk.balta.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) { L($"   okunmaz ag {mf.name}"); continue; }
            L($"   ag {mf.name} '{mf.sharedMesh.name}' {mf.sharedMesh.vertexCount} kose aktif {mf.gameObject.activeInHierarchy}");
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) noktalar.Add(qi * (c.InverseTransformPoint(m.MultiplyPoint3x4(v)) - p.konum));
        }
        if (noktalar.Count == 0) return;
        L($"   poz uzayi sinir: x {noktalar.Min(q => q.x):F3}..{noktalar.Max(q => q.x):F3} y {noktalar.Min(q => q.y):F3}..{noktalar.Max(q => q.y):F3} z {noktalar.Min(q => q.z):F3}..{noktalar.Max(q => q.z):F3}");
        float y0 = noktalar.Min(q => q.y), y1 = noktalar.Max(q => q.y);
        for (float y = Mathf.Floor(y0 * 100f) / 100f; y <= y1; y += 0.01f)
        {
            var dil = noktalar.Where(q => q.y >= y && q.y < y + 0.01f).ToList();
            if (dil.Count == 0) continue;
            var uc = dil.OrderByDescending(q => q.z).First();
            var arka = dil.OrderBy(q => q.z).First();
            L($"   y {y:F2}: n {dil.Count,4} on z {uc.z:F3} (x {uc.x:F3}) arka z {arka.z:F3} kalinlik x {dil.Min(q => q.x):F3}..{dil.Max(q => q.x):F3}");
        }
        // sol el kemikleri ve yumruk durusu
        var el = bk.sol.bilek;
        L($"sol bilek {el.name}; cocuklar:");
        foreach (var t in el.GetComponentsInChildren<Transform>(true)) if (t != el) L($"   {t.name} yerel {V(el.InverseTransformPoint(t.position))} donus {t.localEulerAngles}");
        L($"sol ustKol {bk.sol.ustKol.name} altKol {bk.sol.altKol.name} altKolUc {bk.sol.altKolUc.name}; sol kol olcek {bk.sol.ustKol.lossyScale}");
        L($"kok {bk.transform.parent?.name} kok olcek {bk.transform.lossyScale}");
    }
}
