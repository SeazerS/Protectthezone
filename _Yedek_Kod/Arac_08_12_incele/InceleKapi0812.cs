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

// GECICI (sadece kopyada, ses kapali): 08.12 Fable A1-asgari kapilari. Sniper / magnum incelemesi her karede (30 fps) olculur, gece saati sabit.
// Sniper: surgu ses olayindan <= 1 kare sonra harekette, >= 0.10 cikip 0'a doner; sol el kare sicramasi <= 6 cm; el / onkol derisi silah agina
// girmez; sol elin izdusumu durbun dikdortgeninin <= %15'i (08.12 gece A1B: dugme geri geldi, 3 tik sesi). Magnum: durus hatasi < 2 derece, kadraj (cevirme >= 0.70, yakalama >= 0.90),
// mermi paneli, el gorunur; ates / nisan / sarjorde govde ayni karede tabanda, nisanda namlu 0.4 sn icinde < 2 derece, alev / iz <= 1 cm.
// Ikisi: bosta donus <= 2 mm, iptal <= 0.2 sn, nisan kaymasi 0, ates / sarjor / degisim / kosu ayni karede. -ikOut <klasor>
// Ciktilar: sonuc.txt, olcum.csv (pafta0812.py ile uyumlu: seri,i,inc_t,isaret), sesler.csv, kareler sniper_inceleme_NNN / magnum_inceleme_NNN
public static class InceleKapi0812
{
    static string cikti;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static Texture2D okuma;
    static readonly List<(string ad, float t, int kare)> sesler = new List<(string, float, int)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static string F(float v, string f = "F3") => v.ToString(f, IC);

    public static void Run()
    {
        cikti = Arg("-ikOut") ?? "E:/ptz_out/a1_08_12/kapi";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        SilahInceleme.SesOlayi += (ad, zt) => sesler.Add((ad, zt, kare));
        csv.AppendLine("seri,i,inc_t,isaret,dpos_cm,dang_deg,sol_sicrama_cm,el_ag_cm,onkol_ag_cm,parmak_ag_cm,durbun_ortu,surgu_z,kadraj,kadraj_obb,panel,sag_el_gorunur,cevirme,eksen_hata");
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
            if (akis == null) { Kur(); akis = KapiAkisi(); }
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
        File.WriteAllText(Path.Combine(cikti, "sesler.csv"), "ad,inc_t,kare\n" + string.Join("\n", sesler.Select(s => $"{s.ad},{F(s.t)},{s.kare}")));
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
        cam.cullingMask |= 1 << 5;
        // HUD (mermi paneli) karede ve olcumde: tuvaller bu kameraya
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
        L($"kamera yakin kesme {F(cam.nearClipPlane)}, fov {F(cam.fieldOfView, "F1")}, en-boy {F(cam.aspect)}, saat sabit 23");
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        okuma.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        okuma.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), okuma.EncodeToJPG(90));
    }

    // ---------------------------------------------------------------- silah / kol
    static Transform Bul(Transform k, string ad) => k == null ? null : k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static SilahTemel S => SilahTemel.Eldeki;
    static Transform Dugum => S != null ? (S.transform.Find("Silah") ?? S.transform) : null;

    static Renderer[] SilahRend()
    {
        var d = Dugum;
        if (d == null) return new Renderer[0];
        return d.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && (r is MeshRenderer) && !(r.name.ToLowerInvariant().Contains("kovan"))
            && !(r.name.ToLowerInvariant().Contains("muzzle")) && !(r.name.ToLowerInvariant().Contains("ates"))).ToArray();
    }

    // kadraj: silah orgulerinin sinir kutusu koselerinin ekranda kalan payi (dunya eksenli kutu, 08.12 sabah olcusuyle ayni); obb: orgunun kendi
    // eksenli kutusu (bilgi). Kutu yerel sinirdan TransformPoint ile kurulur
    static float sonObb;
    static Rect sonEkran;
    static float Kadraj()
    {
        int icA = 0, icO = 0, top = 0;
        float xa = float.MaxValue, xb = float.MinValue, ya = float.MaxValue, yb = float.MinValue;
        var w = new Vector3[8];
        foreach (var rd in SilahRend())
        {
            var mf = rd.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds lb = mf.sharedMesh.bounds;
            var tr = rd.transform;
            Vector3 mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), mx = -mn;
            for (int c = 0; c < 8; c++)
            {
                w[c] = tr.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                mn = Vector3.Min(mn, w[c]); mx = Vector3.Max(mx, w[c]);
            }
            for (int c = 0; c < 8; c++)
            {
                Vector3 vo = cam.WorldToViewportPoint(w[c]);
                Vector3 va = cam.WorldToViewportPoint(new Vector3((c & 1) == 0 ? mn.x : mx.x, (c & 2) == 0 ? mn.y : mx.y, (c & 4) == 0 ? mn.z : mx.z));
                top++;
                if (va.z > 0f && va.x >= 0f && va.x <= 1f && va.y >= 0f && va.y <= 1f) icA++;
                if (vo.z > 0f && vo.x >= 0f && vo.x <= 1f && vo.y >= 0f && vo.y <= 1f) icO++;
                if (vo.z > 0f) { xa = Mathf.Min(xa, vo.x); xb = Mathf.Max(xb, vo.x); ya = Mathf.Min(ya, vo.y); yb = Mathf.Max(yb, vo.y); }
            }
        }
        sonEkran = xa < xb ? Rect.MinMaxRect(Mathf.Clamp01(xa) * 1920f, Mathf.Clamp01(ya) * 1080f, Mathf.Clamp01(xb) * 1920f, Mathf.Clamp01(yb) * 1080f) : new Rect();
        sonObb = top > 0 ? icO / (float)top : 1f;
        return top > 0 ? icA / (float)top : 1f;
    }

    // mermi paneli (HUD "Panel") ekran dikdortgeni (piksel, alt sol 0)
    static Rect panelRect;
    static bool panelVar;
    static void PanelBul()
    {
        var kt = gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas.transform : null;
        var p = kt != null ? kt.Find("Panel") as RectTransform : null;
        if (p == null) { L("BILGI mermi paneli bulunamadi"); return; }
        Canvas.ForceUpdateCanvases();
        var k = new Vector3[4];
        p.GetWorldCorners(k);
        float xa = float.MaxValue, xb = float.MinValue, ya = float.MaxValue, yb = float.MinValue;
        foreach (var c in k) { var s = cam.WorldToScreenPoint(c); xa = Mathf.Min(xa, s.x); xb = Mathf.Max(xb, s.x); ya = Mathf.Min(ya, s.y); yb = Mathf.Max(yb, s.y); }
        panelRect = Rect.MinMaxRect(xa, ya, xb, yb);
        panelVar = panelRect.width > 10 && panelRect.height > 10;
        L($"mermi paneli ekranda x {F(panelRect.xMin, "F0")}-{F(panelRect.xMax, "F0")} y {F(panelRect.yMin, "F0")}-{F(panelRect.yMax, "F0")}");
    }

    // sag elin gorunen payi: el + parmak eklemleri ekranda ve mermi panelinin disinda
    static float SagElGorunur()
    {
        var noktalar = S.GetComponentsInChildren<Transform>().Where(x => x.name == "hand_r" || (x.name.EndsWith("_r") && (x.name.Contains("_01") || x.name.Contains("_02") || x.name.Contains("_03")))).ToList();
        if (noktalar.Count == 0) return 0f;
        int gor = 0;
        foreach (var n in noktalar)
        {
            Vector3 v = cam.WorldToViewportPoint(n.position);
            if (v.z < cam.nearClipPlane || v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue;
            if (panelVar && panelRect.Contains(new Vector2(v.x * 1920f, v.y * 1080f))) continue;
            gor++;
        }
        return gor / (float)noktalar.Count;
    }

    // ---------------------------------------------------------------- kol derisi (elle derileme) ve silah agi
    class Deri { public SkinnedMeshRenderer smr; public Vector3[] v; public BoneWeight[] bw; public Matrix4x4[] bp; public bool[] solMu, sagMu, parmakMu, onkolMu; public int[] solIndeks, ucgen; }
    static Deri deri;
    static Vector3[] deriDunya = new Vector3[0];
    static Matrix4x4[] kemikM = new Matrix4x4[0];
    static readonly List<(MeshFilter mf, Vector3[] v, int[] t, bool durbun)> silahAg = new List<(MeshFilter, Vector3[], int[], bool)>();

    static void AgHazirla()
    {
        deri = null; silahAg.Clear();
        foreach (var smr in S.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var m = smr.sharedMesh;
            if (m == null || !m.isReadable || smr.bones == null || !smr.bones.Any(b => b != null && b.name == "hand_l")) continue;
            var bw = m.boneWeights;
            if (bw == null || bw.Length != m.vertexCount) continue;
            var d = new Deri { smr = smr, v = m.vertices, bw = bw, bp = m.bindposes, ucgen = m.triangles };
            int n = bw.Length;
            d.solMu = new bool[n]; d.sagMu = new bool[n]; d.parmakMu = new bool[n]; d.onkolMu = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var b = smr.bones[bw[i].boneIndex0];
                if (b == null || bw[i].weight0 < 0.35f) continue;
                string a = b.name;
                bool parmak = a.StartsWith("index") || a.StartsWith("middle") || a.StartsWith("ring") || a.StartsWith("pinky") || a.StartsWith("thumb");
                bool el = a.StartsWith("hand_") || parmak, onkol = a.StartsWith("lowerarm");
                if (!el && !onkol) continue;
                bool sol = a.EndsWith("_l") || a.Contains("_l.") || a.EndsWith("_l_end");
                d.solMu[i] = sol; d.sagMu[i] = !sol; d.parmakMu[i] = parmak; d.onkolMu[i] = onkol;
            }
            d.solIndeks = Enumerable.Range(0, n).Where(i => d.solMu[i]).ToArray();
            deri = d;
            break;
        }
        foreach (var mf in Dugum.GetComponentsInChildren<MeshFilter>(false))
        {
            if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            var r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled) continue;
            string ad = (mf.name + " " + mf.sharedMesh.name).ToLowerInvariant();
            if (ad.Contains("kovan") || ad.Contains("muzzle") || ad.Contains("mermi")) continue;
            silahAg.Add((mf, mf.sharedMesh.vertices, mf.sharedMesh.triangles, ad.Contains("scope")));
        }
        L($"ag: deri {(deri != null ? deri.smr.name + " sol " + deri.solIndeks.Length + " kose" : "YOK (okunamaz)")}, silah orgusu {string.Join(" ", silahAg.Select(x => x.mf.name + ":" + x.t.Length / 3))}");
    }

    // derileme: kemik dunya matrisi * bindpose, dort agirlik (BakeMesh olcek tuzagina dusmemek icin elle)
    static void DeriPisir()
    {
        if (deri == null) return;
        var bones = deri.smr.bones;
        if (kemikM.Length != bones.Length) kemikM = new Matrix4x4[bones.Length];
        for (int b = 0; b < bones.Length; b++) kemikM[b] = bones[b] != null ? bones[b].localToWorldMatrix * deri.bp[b] : Matrix4x4.identity;
        if (deriDunya.Length != deri.v.Length) deriDunya = new Vector3[deri.v.Length];
        for (int i = 0; i < deri.v.Length; i++)
        {
            var w = deri.bw[i]; var v = deri.v[i];
            Vector3 p = kemikM[w.boneIndex0].MultiplyPoint3x4(v) * w.weight0;
            if (w.weight1 > 0f) p += kemikM[w.boneIndex1].MultiplyPoint3x4(v) * w.weight1;
            if (w.weight2 > 0f) p += kemikM[w.boneIndex2].MultiplyPoint3x4(v) * w.weight2;
            if (w.weight3 > 0f) p += kemikM[w.boneIndex3].MultiplyPoint3x4(v) * w.weight3;
            deriDunya[i] = p;
        }
    }

    static readonly List<Vector3> agUcgen = new List<Vector3>();
    static readonly List<Vector3> agNormal = new List<Vector3>();
    static readonly Dictionary<long, List<int>> izgara = new Dictionary<long, List<int>>();
    const float Hucre = 0.015f;
    static long Anahtar(int x, int y, int z) => ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (long)(z & 0x1FFFFF);

    static void AgDunya()
    {
        agUcgen.Clear(); agNormal.Clear(); izgara.Clear();
        foreach (var (mf, v, t, _) in silahAg)
        {
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]);
                int id = agUcgen.Count / 3;
                agUcgen.Add(a); agUcgen.Add(b); agUcgen.Add(c);
                var n = Vector3.Cross(b - a, c - a);
                agNormal.Add(n.sqrMagnitude > 1e-14f ? n.normalized : Vector3.zero);
                Vector3 mn = Vector3.Min(a, Vector3.Min(b, c)), mx = Vector3.Max(a, Vector3.Max(b, c));
                int x0 = Mathf.FloorToInt(mn.x / Hucre), x1 = Mathf.FloorToInt(mx.x / Hucre), y0 = Mathf.FloorToInt(mn.y / Hucre), y1 = Mathf.FloorToInt(mx.y / Hucre);
                int z0 = Mathf.FloorToInt(mn.z / Hucre), z1 = Mathf.FloorToInt(mx.z / Hucre);
                if ((x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1) > 4000) continue;
                for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
                {
                    long k = Anahtar(x, y, z);
                    if (!izgara.TryGetValue(k, out var l)) izgara[k] = l = new List<int>();
                    l.Add(id);
                }
            }
        }
    }

    // noktanin silah agina isaretli uzakligi (en yakin ucgenin normaline gore, - = icinde; 4.5 cm otesi aranmaz)
    static float AgUzaklik(Vector3 p)
    {
        int cx = Mathf.FloorToInt(p.x / Hucre), cy = Mathf.FloorToInt(p.y / Hucre), cz = Mathf.FloorToInt(p.z / Hucre);
        float en = 0.045f * 0.045f; int enId = -1; Vector3 enQ = p;
        for (int x = cx - 3; x <= cx + 3; x++) for (int y = cy - 3; y <= cy + 3; y++) for (int z = cz - 3; z <= cz + 3; z++)
        {
            if (!izgara.TryGetValue(Anahtar(x, y, z), out var l)) continue;
            foreach (int id in l)
            {
                Vector3 q = NoktaUcgen(p, agUcgen[id * 3], agUcgen[id * 3 + 1], agUcgen[id * 3 + 2]);
                float d = (q - p).sqrMagnitude;
                if (d < en) { en = d; enId = id; enQ = q; }
            }
        }
        if (enId < 0) return 0.045f;
        return Mathf.Sqrt(en) * (Vector3.Dot(p - enQ, agNormal[enId]) < -1e-5f ? -1f : 1f);
    }

    static Vector3 NoktaUcgen(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f) return a;
        Vector3 bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3) return b;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
        Vector3 cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6) return c;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
        float den = 1f / (va + vb + vc);
        return a + ab * (vb * den) + ac * (vc * den);
    }

    // sol el / on kol / parmak derisinin silah agina en kisa (isaretli) uzakligi (cm)
    static void KolAgUzakligi(out float el, out float onkol, out float parmak)
    {
        el = onkol = parmak = 4.5f;
        if (deri == null || silahAg.Count == 0) return;
        for (int k = 0; k < deri.solIndeks.Length; k += 2)
        {
            int i = deri.solIndeks[k];
            float d = AgUzaklik(deriDunya[i]) * 100f;
            if (deri.parmakMu[i]) parmak = Mathf.Min(parmak, d);
            else if (deri.onkolMu[i]) onkol = Mathf.Min(onkol, d);
            else el = Mathf.Min(el, d);
        }
    }

    // durbun dikdortgeninin elle ortulen payi: 480x270 derinlik izgarasi, sol kol derisi silahtan onde olan pikseller / durbun dikdortgeni
    const int GW = 480, GH = 270;
    static readonly float[] zSilah = new float[GW * GH], zSol = new float[GW * GH];
    static readonly bool[] durbunPiksel = new bool[GW * GH];

    static float DurbunOrtusu()
    {
        if (deri == null || silahAg.Count == 0) return 0f;
        for (int i = 0; i < zSilah.Length; i++) { zSilah[i] = float.MaxValue; zSol[i] = float.MaxValue; durbunPiksel[i] = false; }
        foreach (var (mf, v, t, durbun) in silahAg)
        {
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < t.Length; i += 3)
                Ciz(m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), zSilah, durbun ? durbunPiksel : null);
        }
        var u = deri.ucgen;
        for (int i = 0; i + 2 < u.Length; i += 3)
        {
            int a = u[i], b = u[i + 1], c = u[i + 2];
            if (deri.solMu[a] || deri.solMu[b] || deri.solMu[c]) Ciz(deriDunya[a], deriDunya[b], deriDunya[c], zSol, null);
        }
        int xa = GW, xb = -1, ya = GH, yb = -1;
        for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++) if (durbunPiksel[y * GW + x]) { xa = Math.Min(xa, x); xb = Math.Max(xb, x); ya = Math.Min(ya, y); yb = Math.Max(yb, y); }
        if (xb < 0) return 0f;
        int alan = (xb - xa + 1) * (yb - ya + 1), ortu = 0;
        // 08.12 gece 2. tur (Fable): derinlikli; yalniz durbunun kendi pikselinin ONUNDE (kameraya yakin) kalan kol sayilir
        for (int y = ya; y <= yb; y++) for (int x = xa; x <= xb; x++) { int i = y * GW + x; if (durbunPiksel[i] && zSol[i] < zSilah[i]) ortu++; }
        return ortu / (float)alan;
    }

    static void Ciz(Vector3 a, Vector3 b, Vector3 c, float[] z, bool[] isaret)
    {
        Vector3 pa = cam.WorldToViewportPoint(a), pb = cam.WorldToViewportPoint(b), pc = cam.WorldToViewportPoint(c);
        if (pa.z < cam.nearClipPlane || pb.z < cam.nearClipPlane || pc.z < cam.nearClipPlane) return;
        float ax = pa.x * GW, ay = pa.y * GH, bx = pb.x * GW, by = pb.y * GH, cx = pc.x * GW, cy = pc.y * GH;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx)))), x1 = Mathf.Min(GW - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy)))), y1 = Mathf.Min(GH - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));
        if (x0 > x1 || y0 > y1) return;
        float alan = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
        if (Mathf.Abs(alan) < 1e-6f) return;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float w0 = ((bx - px) * (cy - py) - (by - py) * (cx - px)) / alan;
                float w1 = ((cx - px) * (ay - py) - (cy - py) * (ax - px)) / alan;
                float w2 = 1f - w0 - w1;
                if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                float zz = w0 * pa.z + w1 * pb.z + w2 * pc.z;
                int i = y * GW + x;
                if (zz < z[i]) z[i] = zz;
                if (isaret != null) isaret[i] = true;
            }
    }

    // ---------------------------------------------------------------- olcum satiri
    class Satir
    {
        public string seri, isaret = ""; public int i; public float incT, dpos, dang, solSicrama, elAg = 4.5f, onkolAg = 4.5f, parmakAg = 4.5f, ortu, surguZ, kadraj, obb, sagGor, cevirme, eksenHata;
        public bool panel; public Vector3 pos, solKam; public Quaternion rot; public Rect ekran;
    }
    static readonly List<Satir> seri = new List<Satir>();
    static string seriAd;
    static bool agOlc, karede;

    static void SeriBasla(string ad, bool ag, bool kareCek)
    {
        seriAd = ad; seri.Clear(); agOlc = ag; karede = kareCek;
        if (ag) AgHazirla();
    }

    // magnum: eksen hatasi = govdenin tabana gore donusunun, modelin yanal ekseni (namlu govde z'sinde ise x) etrafinda saf donusten sapmasi
    static Transform govdeT;
    static Quaternion govdeTabanDonus;
    static Vector3 modelEksen = Vector3.right;

    static void MagnumTabanAl()
    {
        govdeT = Dugum != null ? Dugum.Find("gun_complete_v2") : null;
        if (govdeT == null) return;
        govdeTabanDonus = govdeT.localRotation;
        var tambur = Bul(govdeT, "chamber");
        var agiz = S.AtesParticle != null ? S.AtesParticle.transform : null;
        Vector3 namlu = tambur != null && agiz != null ? govdeT.InverseTransformDirection(agiz.position - tambur.position).normalized : Vector3.forward;
        modelEksen = Mathf.Abs(namlu.z) > 0.9f ? Vector3.right : Vector3.forward;
    }

    static void Olc()
    {
        var dg = Dugum;
        if (dg == null) return;
        var si = SilahInceleme.Instance;
        var r = new Satir { seri = seriAd, i = seri.Count, incT = SilahInceleme.Suruyor ? si.Zaman : -1f, cevirme = si.CevirmeAcisi };
        r.pos = cam.transform.InverseTransformPoint(dg.position);
        r.rot = Quaternion.Inverse(cam.transform.rotation) * dg.rotation;
        r.kadraj = Kadraj(); r.obb = sonObb;
        r.panel = panelVar && sonEkran.Overlaps(panelRect);
        r.ekran = sonEkran;
        r.sagGor = SagElGorunur();
        var solEl = Bul(S.transform, "hand_l");
        if (solEl != null) r.solKam = cam.transform.InverseTransformPoint(solEl.position);
        if (S is Sniper) { var bolt = Bul(Bul(S.transform, "springfield"), "bolt"); if (bolt != null) r.surguZ = bolt.localPosition.z; }
        if (agOlc)
        {
            DeriPisir();
            AgDunya();
            KolAgUzakligi(out r.elAg, out r.onkolAg, out r.parmakAg);
            r.ortu = DurbunOrtusu();
        }
        if (S is Magnum && govdeT != null)
        {
            Quaternion fark = Quaternion.Inverse(govdeTabanDonus) * govdeT.localRotation;
            fark.ToAngleAxis(out float a, out Vector3 eks);
            if (a > 180f) { a = 360f - a; eks = -eks; }
            float isaretli = Vector3.Dot(eks, modelEksen) >= 0f ? a : -a;
            r.eksenHata = Quaternion.Angle(govdeT.localRotation, govdeTabanDonus * Quaternion.AngleAxis(isaretli, modelEksen));
        }
        if (seri.Count > 0)
        {
            var o = seri[seri.Count - 1];
            r.dpos = (r.pos - o.pos).magnitude * 100f;
            r.dang = Quaternion.Angle(r.rot, o.rot);
            r.solSicrama = (r.solKam - o.solKam).magnitude * 100f;
        }
        if (karede) Cek($"{seriAd}_{r.i:000}");
        seri.Add(r);
    }

    static void SeriYaz(int bas = -1, int son = -1)
    {
        foreach (var r in seri)
        {
            var isr = new List<string>();
            if (r.solSicrama > 6f) isr.Add("SOL_SICRAMA");
            // avuc bostada da kundaga ~0.7 cm gomulu (tutus klibi): karede isaret yalniz onkol girerse ya da avuc bostakinden 2 mm derine inerse
            if (agOlc && (r.onkolAg < 0f || r.elAg < seri[0].elAg - 0.2f)) isr.Add("AG_GIRDI");
            if (r.ortu > 0.15f) isr.Add("DURBUN_ORTU");
            if (r.eksenHata > 2f) isr.Add("EKSEN");
            if (seriAd.StartsWith("magnum_inceleme") && r.incT >= 0.4f && r.incT < 1.3f && r.kadraj < 0.70f) isr.Add("KADRAJ");
            if (seriAd.StartsWith("magnum_inceleme") && r.incT >= 1.3f && r.incT <= 1.5f && (r.kadraj < 0.90f || r.panel)) isr.Add("YAKALAMA");
            if (r.i == bas) isr.Add("BAS");
            if (r.i == son) isr.Add("SON");
            r.isaret = string.Join("|", isr);
            csv.AppendLine(string.Join(",", r.seri, r.i.ToString(IC), F(r.incT), r.isaret, F(r.dpos, "F2"), F(r.dang, "F2"), F(r.solSicrama, "F2"), F(r.elAg, "F2"),
                F(r.onkolAg, "F2"), F(r.parmakAg, "F2"), F(r.ortu, "F3"), F(r.surguZ, "F4"), F(r.kadraj, "F2"), F(r.obb, "F2"), r.panel ? "1" : "0", F(r.sagGor, "F2"),
                F(r.cevirme, "F1"), F(r.eksenHata, "F2")));
        }
    }

    // ---------------------------------------------------------------- yardimcilar
    static IEnumerable Sec(int w, int bekleKare = 40)
    {
        gm.SilahiAnindaDegistir(w);
        yield return bekleKare;
    }

    static void Doldur() { var s = S; typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, s.sarjorMermi); s.atesEdebilirMi = true; }
    static void Ates() { Doldur(); Cagir(S, "TetikCek"); }
    static (float yaw, float pitch) Nisan() => (fpc.transform.eulerAngles.y, (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc));

    // ---------------------------------------------------------------- KAPILAR
    static IEnumerator KapiAkisi()
    {
        Kontrol(SilahInceleme.Instance != null, "SilahInceleme var");
        PanelBul();
        var e = SniperKapilari(); while (e.MoveNext()) yield return e.Current;
        e = MagnumKapilari(); while (e.MoveNext()) yield return e.Current;
        e = Geciktirmez(3); while (e.MoveNext()) yield return e.Current;
        e = Geciktirmez(2); while (e.MoveNext()) yield return e.Current;
    }

    static IEnumerator SniperKapilari()
    {
        foreach (var x in Sec(3)) yield return x;
        var si = SilahInceleme.Instance;
        // 08.12 gece (Fable A1B): dugme cevirmesi geri geldi, sure yine 3.55
        Kontrol(Mathf.Abs(SilahInceleme.Sure(S) - 3.55f) < 0.01f, $"sniper: inceleme suresi {F(SilahInceleme.Sure(S), "F2")} sn (dugme geri geldi: 3.55)");
        SeriBasla("sniper_inceleme", true, true);
        for (int j = 0; j < 3; j++) { Olc(); yield return 1; }
        var b0 = seri[0];
        var n0 = Nisan();
        sesler.Clear();
        Kontrol(si.Baslat(), "sniper: inceleme basladi");
        int bas = seri.Count, guv = 0;
        var sesKare = new Dictionary<string, int>();
        while (SilahInceleme.Suruyor && guv++ < 200)
        {
            Olc();
            foreach (var s in sesler) if (!sesKare.ContainsKey(s.ad)) sesKare[s.ad] = seri.Count - 1;
            yield return 1;
        }
        int son = seri.Count;
        for (int j = 0; j < 12; j++) { Olc(); yield return 1; }
        var bn = seri[seri.Count - 1];
        var n1 = Nisan();
        var inc = seri.Skip(bas).Take(son - bas).ToList();
        int acK = sesKare.TryGetValue("surgu_ac", out int a1) ? a1 : -1, kapaK = sesKare.TryGetValue("surgu_kapa", out int k1) ? k1 : -1;
        int hareket = seri.FindIndex(r => r.i >= acK && acK >= 0 && r.surguZ > 0.002f);
        int kapanma = kapaK >= 0 ? seri.FindIndex(r => r.i >= kapaK && r.surguZ < seri[kapaK - 1].surguZ - 0.002f) : -1;
        float enZ = inc.Max(r => r.surguZ);
        Kontrol(acK >= 0 && hareket >= 0 && hareket - acK <= 1, $"G-S1a surgu surgu_ac olayindan {(hareket >= 0 && acK >= 0 ? hareket - acK : -1)} kare sonra harekette (ses kare {acK}, hareket kare {hareket}; kapi <= 1)");
        Kontrol(kapaK >= 0 && kapanma >= 0 && kapanma - kapaK <= 1, $"G-S1b surgu kapanisi surgu_kapa olayindan {(kapanma >= 0 && kapaK >= 0 ? kapanma - kapaK : -1)} kare sonra (ses kare {kapaK}; kapi <= 1)");
        Kontrol(enZ >= 0.10f && Mathf.Abs(bn.surguZ) < 0.001f, $"G-S1c surgu en cok {F(enZ, "F4")} (kapi >= 0.10), bitiste {F(bn.surguZ, "F4")} (0)");
        Kontrol(sesler.Count(s => s.ad == "surgu_ac") == 1 && sesler.Count(s => s.ad == "surgu_kapa") == 1 && sesler.Count(s => s.ad == "magnum_horoz") == 3,
            $"sniper: incelemede surgu_ac {sesler.Count(s => s.ad == "surgu_ac")}, surgu_kapa {sesler.Count(s => s.ad == "surgu_kapa")}, dugme tiki {sesler.Count(s => s.ad == "magnum_horoz")}");
        var sic = seri.Skip(1).OrderByDescending(r => r.solSicrama).First();
        Kontrol(sic.solSicrama <= 6f, $"G-S2 sol el en buyuk kare sicramasi {F(sic.solSicrama, "F2")} cm (kare {sic.i}, t {F(sic.incT, "F2")}; kapi <= 6)");
        var ag = inc.OrderBy(r => Mathf.Min(r.elAg, r.onkolAg)).First();
        // 08.12 Fable: avuc bostada da ~0.7 cm gomulu (tutus klibi), "> 0" tabani da dusuruyordu; kapi: onkol > 0, avuc bostakinden en cok 0.2 cm derin
        float avucDerin = b0.elAg - inc.Min(r => r.elAg);
        Kontrol(inc.Min(r => r.onkolAg) > 0f && avucDerin <= 0.2f, $"G-S3 onkol derisi - silah agi en kisa {F(inc.Min(r => r.onkolAg), "F2")} cm (kapi > 0); avuc bostakinden en cok {F(avucDerin, "F2")} cm derin (kapi <= 0.2; bostada {F(b0.elAg, "F2")}, incelemede en kisa {F(inc.Min(r => r.elAg), "F2")}, kare {ag.i}, t {F(ag.incT, "F2")}); parmaklar en kisa {F(inc.Min(r => r.parmakAg), "F2")} cm (bilgi, kundakta)");
        L($"BILGI G-S3 tabani: bostada (inceleme oncesi) avuc {F(b0.elAg, "F2")} cm, onkol {F(b0.onkolAg, "F2")} cm, parmak {F(b0.parmakAg, "F2")} cm; incelemede avuc bostakinden en cok {F(b0.elAg - inc.Min(r => r.elAg), "F2")} cm derin");
        var or = inc.OrderByDescending(r => r.ortu).First();
        // 08.12 gece (Fable A1B): dugmede el + onkol izdusumu durbun dikdortgeninin <= %15'i
        Kontrol(or.ortu <= 0.15f, $"G-S4 sol el izdusumu durbun dikdortgeninin en cok %{F(or.ortu * 100f, "F1")}'i (kare {or.i}, t {F(or.incT, "F2")}; kapi <= %15)");
        float dp = (bn.pos - b0.pos).magnitude * 1000f;
        Kontrol(dp <= 2f, $"G-B5 sniper bosta pozuna donus {F(dp, "F2")} mm, {F(Quaternion.Angle(bn.rot, b0.rot), "F2")} derece (kapi <= 2 mm)");
        float dy = Mathf.Abs(Mathf.DeltaAngle(n0.yaw, n1.yaw)), dpi = Mathf.Abs(n1.pitch - n0.pitch);
        Kontrol(dy < 0.001f && dpi < 0.001f, $"G-B7 sniper nisan kaymasi yaw {F(dy, "F4")} / egim {F(dpi, "F4")} derece (kapi 0)");
        SeriYaz(bas, son);
        yield return 20;
        foreach (float oran in new[] { 0.3f, 0.6f, 0.9f })
        {
            var e = IptalSeri("sniper_iptal" + Mathf.RoundToInt(oran * 100), oran, 0); while (e.MoveNext()) yield return e.Current;
        }
        var e2 = IptalSeri("sniper_nisan", 0.4f, 1); while (e2.MoveNext()) yield return e2.Current;
    }

    static IEnumerator MagnumKapilari()
    {
        foreach (var x in Sec(2)) yield return x;
        var si = SilahInceleme.Instance;
        MagnumTabanAl();
        bostaNamlu = cam.transform.InverseTransformPoint(S.AtesParticle.transform.position);
        SeriBasla("magnum_inceleme", false, true);
        for (int j = 0; j < 3; j++) { Olc(); yield return 1; }
        var b0 = seri[0];
        var n0 = Nisan();
        Kontrol(si.Baslat(), $"magnum: inceleme basladi (eksen gövde uzayinda {si.MagnumEksenYerel}, model ekseni {modelEksen})");
        int bas = seri.Count, guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) { Olc(); yield return 1; }
        int son = seri.Count;
        for (int j = 0; j < 12; j++) { Olc(); yield return 1; }
        var inc = seri.Skip(bas).Take(son - bas).ToList();
        var bn = seri[seri.Count - 1];
        var ek = inc.OrderByDescending(r => r.eksenHata).First();
        float enCev = inc.Max(r => Mathf.Abs(r.cevirme));
        Kontrol(ek.eksenHata < 2f && enCev > 700f, $"G-M1 magnum durus hatasi en cok {F(ek.eksenHata, "F2")} derece (kare {ek.i}, t {F(ek.incT, "F2")}, cevirme {F(ek.cevirme, "F0")}; en buyuk cevirme {F(enCev, "F0")}; kapi < 2)");
        var spin = inc.Where(r => r.incT >= 0.4f && r.incT < 1.3f).ToList();
        var yak = inc.Where(r => r.incT >= 1.3f && r.incT <= 1.5f).ToList();
        var sm = spin.OrderBy(r => r.kadraj).First();
        Kontrol(sm.kadraj >= 0.70f, $"G-M2a cevirme boyunca kadraj en az {F(sm.kadraj, "F2")} (kare {sm.i}, t {F(sm.incT, "F2")}; kendi eksenli kutu {F(spin.Min(r => r.obb), "F2")}; kapi >= 0.70)");
        Kontrol(yak.Min(r => r.kadraj) >= 0.90f, $"G-M2b yakalamada (1.3-1.5) kadraj en az {F(yak.Min(r => r.kadraj), "F2")} (kapi >= 0.90)");
        Kontrol(yak.Count(r => r.panel) == 0, $"G-M2c yakalamada mermi paneliyle kesisen kare {yak.Count(r => r.panel)} (butun incelemede {inc.Count(r => r.panel)}, bostada da kesisiyor: {seri[0].panel}); yakalamada silahin ekran kutusu sag kenari en cok {F(yak.Max(r => r.ekran.xMax), "F0")}, alt kenari en az {F(yak.Min(r => r.ekran.yMin), "F0")} px (panel x >= {F(panelRect.xMin, "F0")}, y <= {F(panelRect.yMax, "F0")})");
        Kontrol(yak.Min(r => r.sagGor) >= 0.6f, $"G-M2d yakalamada sag el gorunur payi en az {F(yak.Min(r => r.sagGor), "F2")} (el + parmak eklemleri ekranda ve panelin disinda; kapi >= 0.6)");
        float dp = (bn.pos - b0.pos).magnitude * 1000f;
        Kontrol(dp <= 2f, $"G-B5 magnum bosta pozuna donus {F(dp, "F2")} mm, {F(Quaternion.Angle(bn.rot, b0.rot), "F2")} derece (kapi <= 2 mm)");
        var n1 = Nisan();
        Kontrol(Mathf.Abs(Mathf.DeltaAngle(n0.yaw, n1.yaw)) < 0.001f && Mathf.Abs(n1.pitch - n0.pitch) < 0.001f, "G-B7 magnum nisan kaymasi 0 (kamera titremesi nisani kaydirmaz)");
        SeriYaz(bas, son);
        yield return 20;
        foreach (float oran in new[] { 0.3f, 0.6f, 0.9f })
        {
            var e = IptalSeri("magnum_iptal" + Mathf.RoundToInt(oran * 100), oran, 0); while (e.MoveNext()) yield return e.Current;
        }
        var e2 = IptalSeri("magnum_nisan", 0.65f / 2.65f, 1); while (e2.MoveNext()) yield return e2.Current;
        e2 = IptalSeri("magnum_sarjor", 0.75f / 2.65f, 2); while (e2.MoveNext()) yield return e2.Current;
        foreach (var x in Sec(2)) yield return x;
        MagnumTabanAl();
        bostaNamlu = cam.transform.InverseTransformPoint(S.AtesParticle.transform.position);
        e2 = IptalSeri("magnum_ates", 0.8f / 2.65f, 3); while (e2.MoveNext()) yield return e2.Current;
    }

    static Vector3 bostaNamlu;

    // tur: 0 edilgen (Iptal), 1 nisan (TestNisan), 2 sarjor (TestSarjorIstegi), 3 ates (TetikCek)
    static IEnumerator IptalSeri(string ad, float oran, int tur)
    {
        var si = SilahInceleme.Instance;
        Doldur();
        yield return 2;
        si.Baslat();
        float sure = SilahInceleme.Sure(S);
        int guv = 0;
        while (SilahInceleme.Suruyor && si.Zaman < oran * sure && guv++ < 200) yield return 1;
        SeriBasla(ad, false, false);
        Olc();
        if (tur == 0) si.Iptal();
        else if (tur == 1) { if (S is Magnum) Magnum.TestNisan = true; else Sniper.TestNisan = true; }
        else if (tur == 2) { typeof(SilahTemel).GetField("kalanMermi", O).SetValue(S, 1); S.atesEdebilirMi = true; SilahTemel.TestSarjorIstegi = true; }
        else if (tur == 3)
        {
            Ates();
            var alev = S.transform.Find("NamluAlevi");
            float alevFark = alev != null ? (cam.transform.InverseTransformPoint(alev.position) - bostaNamlu).magnitude * 100f : 99f;
            float izFark = (cam.transform.InverseTransformPoint(S.AtesParticle.transform.position) - bostaNamlu).magnitude * 100f;
            Kontrol(alevFark <= 1f && izFark <= 1f && !SilahInceleme.Suruyor, $"G-M5c {ad}: ates aninda alev bostaki namludan {F(alevFark, "F2")} cm, iz baslangici {F(izFark, "F2")} cm (kapi <= 1); inceleme ayni karede bitti {!SilahInceleme.Suruyor}");
        }
        int bitis = tur == 3 && !SilahInceleme.Suruyor ? 0 : -1;
        var nisanEksen = new List<float>();
        for (int j = 1; j <= 15; j++)
        {
            yield return 1;
            Olc();
            if (S is Magnum m && tur == 1) nisanEksen.Add(Vector3.Angle(cam.transform.InverseTransformDirection(m.transform.parent.TransformDirection(m.NamluEkseniKamera)), Vector3.forward));
            if (j == 1 && (tur == 1 || tur == 2) && S is Magnum)
            {
                float tabanFark = govdeT != null ? Quaternion.Angle(govdeT.localRotation, govdeTabanDonus) : 0f;
                if (tur == 1) Kontrol(tabanFark < 0.5f && si.CevirmeAcisi == 0f, $"G-M5a {ad}: govde iptalin ilk karesinde tabanda (fark {F(tabanFark, "F2")} derece, cevirme {F(si.CevirmeAcisi, "F1")})");
                else Kontrol(si.CevirmeAcisi == 0f && (si.SertIptal || !SilahInceleme.Suruyor), $"G-M5a {ad}: sarjor basladigi karede incelemenin cevirmesi {F(si.CevirmeAcisi, "F1")} (gövde tabanda; sarjor klibi govdeyi kendisi oynatir), sert iptal {si.SertIptal}");
            }
            if (bitis < 0 && !SilahInceleme.Suruyor) bitis = j;
        }
        if (tur == 1 && S is Magnum)
        {
            float a12 = nisanEksen.Count >= 12 ? nisanEksen[11] : 99f;
            Kontrol(a12 < 2f, $"G-M5b {ad}: nisanda namlu ekseni 0.4 sn icinde {F(a12, "F2")} derece (kapi < 2; kareler {string.Join(" ", nisanEksen.Take(12).Select(x => F(x, "F1")))})");
        }
        Kontrol(bitis >= 0 && bitis <= 7, $"G-B6 {ad}: iptal {bitis} karede ({F(Mathf.Max(0, bitis) / 30f, "F3")} sn) bitti (kapi <= 0.2 sn: 6 kare + olcum karesi)");
        if (S is Sniper) { float enSic = seri.Skip(1).Max(r => r.solSicrama); Kontrol(enSic <= 6f, $"G-S2 {ad}: sol el en buyuk kare sicramasi {F(enSic, "F2")} cm (kapi <= 6)"); }
        SeriYaz(0, bitis);
        Magnum.TestNisan = false; Sniper.TestNisan = false;
        guv = 0;
        while ((SilahTemel.SarjorDegisiyorMu || SilahInceleme.Suruyor) && guv++ < 300) yield return 1;
        yield return 20;
    }

    // inceleme atesi / sarjoru / degisimi / kosuyu geciktirmez (ayni karede)
    static IEnumerator Geciktirmez(int w)
    {
        string ad = w == 3 ? "sniper" : "magnum";
        var si = SilahInceleme.Instance;
        foreach (var x in Sec(w)) yield return x;
        si.Baslat();
        yield return 20;
        int ateslenen = -1;
        Action<SilahTemel> dinle = s => ateslenen = kare;
        SilahTemel.AtesEdildi += dinle;
        int k0 = kare;
        Ates();
        SilahTemel.AtesEdildi -= dinle;
        Kontrol(ateslenen == k0 && !SilahInceleme.Suruyor, $"G-B8a {ad}: incelemedeyken ates ayni karede ({ateslenen - k0} kare gecikme), inceleme bitti");
        yield return 60;
        typeof(SilahTemel).GetField("kalanMermi", O).SetValue(S, 1);
        S.atesEdebilirMi = true;
        si.Baslat();
        yield return 20;
        SilahTemel.TestSarjorIstegi = true;
        yield return 1;
        Kontrol(SilahTemel.SarjorDegisiyorMu, $"G-B8b {ad}: incelemedeyken sarjor ayni karede basladi ({SilahTemel.SarjorDegisiyorMu})");
        int guv = 0;
        while (SilahTemel.SarjorDegisiyorMu && guv++ < 400) yield return 1;
        yield return 10;
        si.Baslat();
        yield return 20;
        Cagir(gm, "WeaponsChanged", (w + 1) % 5);
        Kontrol(SilahDegistirme.Suruyor, $"G-B8c {ad}: incelemedeyken silah degisimi ayni karede basladi ({SilahDegistirme.Suruyor})");
        guv = 0;
        while (SilahDegistirme.Suruyor && guv++ < 400) yield return 1;
        foreach (var x in Sec(w)) yield return x;
        si.Baslat();
        yield return 20;
        SilahSalinim.TestKosu = 1f;
        yield return 1;
        Kontrol(SilahSalinim.KosuAgirligi >= 0.99f, $"G-B8d {ad}: incelemedeyken kosu ayni karede ({F(SilahSalinim.KosuAgirligi, "F2")})");
        SilahSalinim.TestKosu = -1f;
        guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) yield return 1;
        yield return 20;
    }
}
