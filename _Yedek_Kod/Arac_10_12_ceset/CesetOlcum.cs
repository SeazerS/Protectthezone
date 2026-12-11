using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): 10.12 kullanici "ceset olan haritada bazi zombiler zemine oturmamis, havada asili". KarantinaSokagi cesetleri
// (Cesetler/Ceset_N) GORUNEN zemine gore olculur: cevredeki gorunur meshlere gecici MeshCollider (katman 31), govdenin alt yuzu 4 cm
// hucrelerde, her hucrenin en alt noktasi ile altindaki zemin arasi. Yerlesimin kullandigi zemin (KarantinaSahne.CesetZemini: duz zemin +
// "Yol" carpistiricisi) ile gorunen zemin farki da olculur (kok neden). -coOut <klasor>
public static class CesetOlcum
{
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static string cikti;
    static int hata;
    public const int Katman = 31;
    const float Hucre = 0.04f;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float v, string f = "F2") => v.ToString(f, IC);

    public struct Olcu { public float enAz, enCok, alt15, destek, batma; public int hucre; public Vector3 merkez; }

    public static void Run()
    {
        cikti = Arg("-coOut") ?? "E:/ptz_out/ceset_10_12";
        Directory.CreateDirectory(cikti);
        try { EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single); }
        catch (Exception e) { hata++; L("ISTISNA " + e); }
        SahneyiOlc(cikti);
        L($"BITTI hata={hata}");
        EditorApplication.Exit(0);
    }

    // acik sahnedeki cesetler (CesetYatirTest de cagirir)
    public static int SahneyiOlc(string klasor)
    {
        cikti = klasor;
        Directory.CreateDirectory(cikti);
        try
        {
            var cesetler = Cesetler();
            L($"ceset {cesetler.Count}");
            csv.AppendLine("ad,x,y,z,hucre,en_az_cm,alt15_cm,destek_orani,en_cok_cm,batma_cm,yerlesim_fark_ort_cm,yerlesim_fark_en_cm,merkez_x,merkez_y,merkez_z");
            // once / sonra ayni kamera konumundan: -coKameraYaz <dosya> yazar, -coKameraOku <dosya> okur
            var kameraOku = new Dictionary<string, string[]>();
            if (Arg("-coKameraOku") != null && File.Exists(Arg("-coKameraOku")))
                foreach (var sat in File.ReadAllLines(Arg("-coKameraOku"))) { var pr = sat.Split(' '); if (pr.Length >= 11) kameraOku[pr[0]] = pr; }
            var kameraYaz = new StringBuilder();
            var gecici = GorunenZemin(b => cesetler.Any(c => new Vector2(b.center.x - c.position.x, b.center.z - c.position.z).magnitude < 3f + 0.5f * new Vector2(b.size.x, b.size.z).magnitude),
                                      t => cesetler.Any(c => t.IsChildOf(c)));
            L($"gecici MeshCollider {gecici.Count}");
            var yerlesim = typeof(KarantinaSahne).GetMethod("CesetZemini", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            foreach (var c in cesetler)
            {
                var v = Noktalar(c);
                Vector3 m = v.Count > 0 ? v.Aggregate(Vector3.zero, (a, b) => a + b) / v.Count : c.position;
                float ust = m.y + 2f;
                // her noktanin 25 cm ustunden: ustteki cisim zemin sayilmaz
                var o = OlcNoktalar(v, p => ZeminAl(p, p.y + 0.25f));
                // yerlesim zemini - gorunen zemin (alt yuzun hucrelerinde)
                float farkOrt = 0f, farkEn = 0f; int fn = 0;
                if (yerlesim != null)
                    foreach (var w in AltYuz(v))
                    {
                        float g = ZeminAl(w, w.y + 0.25f);
                        if (float.IsNaN(g)) continue;
                        float y = (float)yerlesim.Invoke(null, new object[] { w });
                        float d = y - g;
                        farkOrt += d; fn++;
                        if (Mathf.Abs(d) > Mathf.Abs(farkEn)) farkEn = d;
                    }
                if (fn > 0) farkOrt /= fn;
                csv.AppendLine(string.Join(",", c.name, F(c.position.x, "F3"), F(c.position.y, "F3"), F(c.position.z, "F3"), o.hucre, F(o.enAz * 100f), F(o.alt15 * 100f), F(o.destek, "F3"), F(o.enCok * 100f), F(o.batma * 100f), F(farkOrt * 100f), F(farkEn * 100f), F(m.x, "F3"), F(m.y, "F3"), F(m.z, "F3")));
                L($"{c.name} {c.position.ToString("F2")}: alt yuz {o.hucre} hucre, en alcak hucre {F(o.enAz * 100f)} cm, en alt %15 ort {F(o.alt15 * 100f)} cm, zemine <= 3 cm hucre orani {F(o.destek, "F3")}, en cok {F(o.enCok * 100f)} cm, zemine batma {F(o.batma * 100f)} cm; yerlesim zemini - gorunen ort {F(farkOrt * 100f)} cm, en {F(farkEn * 100f)} cm");
                // 10.12 Fable tanim degisikligi: kapi en alcak nokta + batma (her parca <= 2.5 cm CesetYatir gunlugunde); alt %15 yalniz bilgi
                Kontrol(o.enAz <= 0.005f && o.batma <= 0.02f, $"{c.name}: zemine oturuyor (en alcak <= 0.5 cm, batma <= 2 cm; alt %15 {F(o.alt15 * 100f)} cm bilgi)");
                // govdenin yatay uzun ekseni: yan kare ona dik, uzaklik boyuna gore (butun govde kadrajda)
                float sxx = 0f, szz = 0f, sxz = 0f;
                foreach (var p in v) { float dx = p.x - m.x, dz = p.z - m.z; sxx += dx * dx; szz += dz * dz; sxz += dx * dz; }
                float aci = 0.5f * Mathf.Atan2(2f * sxz, sxx - szz);
                Vector3 uzun = new Vector3(Mathf.Cos(aci), 0f, Mathf.Sin(aci));
                float boy = v.Count > 0 ? v.Max(p => Vector3.Dot(p - m, uzun)) - v.Min(p => Vector3.Dot(p - m, uzun)) : 1.6f;
                // 8 yonden gorus hatti acik olan ikisi (once uzun eksene dik olanlar); duvar / arac arkasindan cekmesin
                float uz = Mathf.Max(1.6f, 1.05f * boy);
                var yonler = Enumerable.Range(0, 8).Select(k => Quaternion.AngleAxis(90f + 45f * k, Vector3.up) * uzun)
                    .Where(yn => !Physics.Linecast(o.merkez + Vector3.up * 0.1f - yn * uz + Vector3.up * 0.06f, o.merkez + Vector3.up * 0.1f, 1 << Katman, QueryTriggerInteraction.Collide))
                    .ToList();
                if (yonler.Count == 0) yonler.Add(Vector3.Cross(Vector3.up, uzun));
                Vector3 ya = yonler[0], yb = yonler.Count > 1 ? yonler[yonler.Count / 2] : -yonler[0], km = o.merkez;
                if (kameraOku.TryGetValue(c.name, out var kk))
                {
                    float Fl(int i) => float.Parse(kk[i], IC);
                    ya = new Vector3(Fl(1), 0f, Fl(2)); yb = new Vector3(Fl(3), 0f, Fl(4)); uz = Fl(5); km = new Vector3(Fl(6), Fl(7), Fl(8));
                }
                kameraYaz.AppendLine(string.Join(" ", c.name, F(ya.x, "F4"), F(ya.z, "F4"), F(yb.x, "F4"), F(yb.z, "F4"), F(uz, "F3"), F(km.x, "F3"), F(km.y, "F3"), F(km.z, "F3"), "0", "0"));
                Cek(cikti, c.name + "_a", km, 0, p => ZeminAl(p, ust), ya, uz);
                Cek(cikti, c.name + "_b", km, 1, p => ZeminAl(p, ust), yb, uz);
            }
            File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
            if (Arg("-coKameraYaz") != null) File.WriteAllText(Arg("-coKameraYaz"), kameraYaz.ToString());
            foreach (var g in gecici) if (g != null) Object.DestroyImmediate(g.gameObject);
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); }
        return hata;
    }

    public static List<Transform> Cesetler() =>
        Object.FindObjectsOfType<Transform>(true).Where(t => t.name.StartsWith("Ceset_") && t.parent != null && t.parent.name == "Cesetler").OrderBy(t => t.name).ToList();

    // yakin olan gorunen meshler (kan izleri ve haric tutulanlar disinda) gecici carpistirici alir
    public static List<Collider> GorunenZemin(Func<Bounds, bool> yakin, Func<Transform, bool> haric)
    {
        var l = new List<Collider>();
        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || haric(r.transform) || r.name.StartsWith("Kan_") || r.name.StartsWith("_zemin_")) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || !yakin(r.bounds)) continue;
            var go = new GameObject("_zemin_" + r.name) { layer = Katman };
            go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            go.transform.localScale = r.transform.lossyScale;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            l.Add(mc);
        }
        Physics.SyncTransforms();
        return l;
    }

    public static float ZeminAl(Vector3 p, float ust)
    {
        if (Physics.Raycast(new Vector3(p.x, ust, p.z), Vector3.down, out var h, ust - p.y + 1.5f, 1 << Katman, QueryTriggerInteraction.Collide)) return h.point.y;
        return float.NaN;
    }

    public static List<Vector3> Noktalar(Transform c)
    {
        var l = new List<Vector3>();
        foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) l.Add(m.MultiplyPoint3x4(v));
        }
        return l;
    }

    // alt yuz: 4 cm hucrelerde en alt nokta
    public static IEnumerable<Vector3> AltYuz(IEnumerable<Vector3> noktalar)
    {
        var alt = new Dictionary<(int, int), Vector3>();
        foreach (var w in noktalar)
        {
            var k = (Mathf.FloorToInt(w.x / Hucre), Mathf.FloorToInt(w.z / Hucre));
            if (!alt.TryGetValue(k, out var e) || w.y < e.y) alt[k] = w;
        }
        return alt.Values;
    }

    // zemine yakin (<= 3 cm) hucrelerin orani govdenin yattigini, en alcak hucre temasi gosterir
    public static Olcu OlcNoktalar(List<Vector3> noktalar, Func<Vector3, float> zemin)
    {
        var o = new Olcu { merkez = noktalar.Count > 0 ? noktalar.Aggregate(Vector3.zero, (a, b) => a + b) / noktalar.Count : Vector3.zero };
        var bosluk = new List<float>();
        float batma = 0f;
        foreach (var w in AltYuz(noktalar))
        {
            float z = zemin(w);
            if (float.IsNaN(z)) continue;
            float d = w.y - z;
            bosluk.Add(d);
            batma = Mathf.Max(batma, -d);
        }
        if (bosluk.Count == 0) { o.enAz = 99f; return o; }
        bosluk.Sort();
        int k15 = Mathf.Max(1, bosluk.Count * 15 / 100);
        o.hucre = bosluk.Count;
        o.enAz = bosluk[0];
        o.enCok = bosluk[bosluk.Count - 1];
        o.alt15 = bosluk.Take(k15).Average(x => Mathf.Max(0f, x));
        o.destek = bosluk.Count(x => x <= 0.03f) / (float)bosluk.Count;
        o.batma = batma;
        return o;
    }

    // yerden 25 cm, 1.6 m uzaktan iki dik yonden; gecici isikla (gece sahnesinde sekil gorunsun)
    public static void Cek(string klasor, string ad, Vector3 merkez, int yon, Func<Vector3, float> zemin, Vector3? bakis = null, float uzaklik = 1.6f)
    {
        var camGo = new GameObject("_olcum_kamera");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 40f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.4f, 0.45f);
        Vector3 d = bakis.HasValue && bakis.Value.sqrMagnitude > 1e-6f ? bakis.Value.normalized : Quaternion.Euler(0f, yon * 90f, 0f) * Vector3.forward;
        float zy = zemin(merkez);
        if (float.IsNaN(zy)) zy = merkez.y - 0.2f;
        Vector3 hedef = new Vector3(merkez.x, zy + 0.12f, merkez.z);
        camGo.transform.position = hedef - d * uzaklik + Vector3.up * 0.06f;
        camGo.transform.LookAt(hedef);
        var isikGo = new GameObject("_olcum_isik");
        var isik = isikGo.AddComponent<Light>();
        isik.type = LightType.Directional; isik.intensity = 1.6f; isik.color = Color.white;
        isikGo.transform.rotation = Quaternion.LookRotation(d + Vector3.down * 0.8f + Vector3.Cross(Vector3.up, d) * 0.4f);
        var amb = RenderSettings.ambientLight; var ambMod = RenderSettings.ambientMode;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tx = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tx.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tx.Apply();
        File.WriteAllBytes(Path.Combine(klasor, ad + ".jpg"), tx.EncodeToJPG(88));
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tx);
        Object.DestroyImmediate(camGo); Object.DestroyImmediate(isikGo);
        RenderSettings.ambientLight = amb; RenderSettings.ambientMode = ambMod;
    }
}
