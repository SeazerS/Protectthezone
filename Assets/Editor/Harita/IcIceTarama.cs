using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// SampleScene'de (Şehir) iç içe geçmiş nesneleri ölçer; sahneyi kaydetmez. Düzeltme: SehirIcIce.cs
// batch: -executeMethod IcIceTarama.Batch -icSahne <sahne yolu> -icOut <klasor> [-icEsik 0.12]
//        -executeMethod IcIceTarama.Bilgi -icAd "Bus_2;House_1" (konum / sınır kutusu dökümü)
// Yöntem: farklı "birim"lerin (araba, bina, çit, kasa, bitki...) renderer çiftlerinden sınır kutusu kesişenlerin köşe noktalarını karşı ağa göre
// işaretli mesafeyle ölçer (negatif = karşı yüzeyin içinde); en derin batma >= eşik ise iç içe sayılır. Aynı birimin parçaları (cephe / pencere / duvar) sayılmaz.
// Çıktı: ozet.txt, gercek.txt (iç içe çiftler, derinliğe göre)
public static class IcIceTarama
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    public static string F(float v) => v.ToString("F2", C);
    public static string F(Vector3 v) => "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")";

    public class Oge
    {
        public Renderer r;
        public string yol, ad, mesh, birimAdi, kategori;
        public Transform t, birim;
        public Bounds b;
        public Vector3[] dunya;    // dünya uzayı köşeler (tembel)
        public int[] ucgen;
        public Vector3[] normal;   // üçgen normalleri (dünya)
    }

    public static string Yol(Transform t)
    {
        var s = new List<string>();
        for (; t != null; t = t.parent) s.Add(t.name);
        s.Reverse();
        return string.Join("/", s);
    }

    public static void Batch()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-icOut") ?? "IcIceTarama";
        string sahne = Arg("-icSahne") ?? "Assets/Scenes/SampleScene.unity";
        float esik = float.Parse(Arg("-icEsik") ?? "0.12", C);
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            Tara(cikti, esik);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    // verilen adları (içerir) taşıyan nesnelerin konum / dönüş / sınır kutusu
    public static void Bilgi()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-icOut") ?? "IcIceTarama";
        string sahne = Arg("-icSahne") ?? "Assets/Scenes/SampleScene.unity";
        string[] adlar = (Arg("-icAd") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            var sb = new StringBuilder();
            foreach (var t in Object.FindObjectsOfType<Transform>().OrderBy(t => Yol(t)))
            {
                if (!adlar.Any(a => t.name.Contains(a))) continue;
                var rs = t.GetComponentsInChildren<Renderer>(false).Where(r => r is MeshRenderer).ToArray();
                Bounds b = default; bool var = false;
                foreach (var r in rs) { if (!var) { b = r.bounds; var = true; } else b.Encapsulate(r.bounds); }
                sb.AppendLine(Yol(t) + "  pos " + F(t.position) + "  rot " + F(t.eulerAngles) + "  olcek " + F(t.lossyScale) + "  aktif " + t.gameObject.activeInHierarchy + (var ? "  sinir merkez " + F(b.center) + " boyut " + F(b.size) : "  (renderer yok)"));
            }
            File.WriteAllText(Path.Combine(cikti, "bilgi.txt"), sb.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    static bool Gruplayici(Transform t)
    {
        // kendi renderer'ı yok, en az iki çocuğunun altında renderer var
        if (t.GetComponent<MeshRenderer>() != null) return false;
        int n = 0;
        foreach (Transform c in t) if (c.GetComponentInChildren<MeshRenderer>(false) != null) n++;
        return n >= 2;
    }

    // birim: kökten aşağı ilk "gerçek nesne" (cephe / pencere gibi parçalar bina biriminin içinde sayılır)
    public static Transform Birim(Transform t)
    {
        var z = new List<Transform>();
        for (var x = t; x != null; x = x.parent) z.Add(x);
        z.Reverse();
        if (z.Count == 1) return z[0];
        if (z[0].name == "Sehir_Dolgu")
        {
            if (z.Count < 3) return z[z.Count - 1];
            if (z[1].name == "Binalar") return z[2];
            // eşyalar: ara grup (BaslangicUssu, Kucultme_Citler ...) varsa bir alt seviye
            if (z.Count > 3 && Gruplayici(z[2])) return z[3];
            return z[2];
        }
        return z[1];
    }

    public static Oge Yeni(Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        string yol = Yol(r.transform);
        var birim = Birim(r.transform);
        var kat = yol.Split('/');
        return new Oge { r = r, t = r.transform, yol = yol, ad = r.name, mesh = mf.sharedMesh.name, birim = birim, birimAdi = Yol(birim), kategori = kat.Length > 1 ? kat[0] + "/" + kat[1] : yol, b = r.bounds };
    }

    // oyuncu silahları, nokta işaretleri ve zombiler dışında etkin bütün MeshRenderer'lar
    public static List<Oge> Topla()
    {
        var l = new List<Oge>();
        // LOD grubunda LOD0'ı dolu olan nesnelerin uzak LOD kopyaları aynı yerde durur: ölçüye girmez
        var uzakLod = new HashSet<Renderer>();
        foreach (var lg in Object.FindObjectsOfType<LODGroup>())
        {
            var lods = lg.GetLODs();
            if (lods.Length < 2 || !lods[0].renderers.Any(x => x != null)) continue;
            var ilk = new HashSet<Renderer>(lods[0].renderers.Where(x => x != null));
            for (int i = 1; i < lods.Length; i++) foreach (var x in lods[i].renderers) if (x != null && !ilk.Contains(x)) uzakLod.Add(x);
        }
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            if (!(r is MeshRenderer) || !r.enabled || !r.gameObject.activeInHierarchy || uzakLod.Contains(r)) continue;
            if (r.GetComponentInParent<Dusman>() != null) continue;
            string yol = Yol(r.transform);
            if (yol.StartsWith("NestedParent_Unpack") || yol.StartsWith("ÖnemliNoktalar")) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            l.Add(Yeni(r));
        }
        return l;
    }

    // yer / yol dilimleri: zemine oturan her şey onlarla temas eder, sayılmaz
    public static bool Zemin(Oge o) => o.mesh.StartsWith("Karantina_Duzlem") || o.yol.StartsWith("Yollar") || o.yol.Contains("/Yamalar/") || o.kategori.EndsWith("Yamalar");

    public static float[] KesisimBoyut(Bounds a, Bounds b)
    {
        return new[]
        {
            Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x),
            Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y),
            Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z),
        };
    }

    // nesne taşındı: sınır kutusu ve dünya köşeleri yeniden hesaplansın
    public static void Sifirla(Oge o)
    {
        o.dunya = null; o.ucgen = null; o.normal = null;
        o.b = o.r.bounds;
    }

    static void Hazirla(Oge o)
    {
        if (o.dunya != null) return;
        var m = o.t.GetComponent<MeshFilter>().sharedMesh;
        var v = m.vertices;
        var M = o.t.localToWorldMatrix;
        o.dunya = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++) o.dunya[i] = M.MultiplyPoint3x4(v[i]);
        var tri = m.triangles;
        o.ucgen = tri;
        o.normal = new Vector3[tri.Length / 3];
        for (int i = 0; i < o.normal.Length; i++)
        {
            Vector3 a = o.dunya[tri[i * 3]], b = o.dunya[tri[i * 3 + 1]], c = o.dunya[tri[i * 3 + 2]];
            o.normal[i] = Vector3.Cross(b - a, c - a).normalized;
        }
        // ters ölçekte (negatif determinant) sarım ters: normaller içeri bakar
        if (M.determinant < 0f) for (int i = 0; i < o.normal.Length; i++) o.normal[i] = -o.normal[i];
    }

    // p noktasının üçgene en yakın mesafesi (Ericson)
    static float YakinUcgen(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out Vector3 q)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0f && d2 <= 0f) { q = a; return (p - q).magnitude; }
        Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0f && d4 <= d3) { q = b; return (p - q).magnitude; }
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0f && d1 >= 0f && d3 <= 0f) { float v = d1 / (d1 - d3); q = a + v * ab; return (p - q).magnitude; }
        Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0f && d5 <= d6) { q = c; return (p - q).magnitude; }
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0f && d2 >= 0f && d6 <= 0f) { float w = d2 / (d2 - d6); q = a + w * ac; return (p - q).magnitude; }
        float va = d3 * d6 - d5 * d4;
        if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) { float w = (d4 - d3) / ((d4 - d3) + (d5 - d6)); q = b + w * (c - b); return (p - q).magnitude; }
        float den = 1f / (va + vb + vc);
        float vv = vb * den, ww = vc * den;
        q = a + ab * vv + ac * ww;
        return (p - q).magnitude;
    }

    // a'nın köşelerinden b'nin içinde kalanların en derin batması (m); b'nin a'ya yakın üçgenleriyle
    public static float Batma(Oge a, Oge b, out Vector3 yer)
    {
        Hazirla(a); Hazirla(b);
        yer = Vector3.zero;
        var bolge = b.b; bolge.Expand(0.02f);
        // ince levhalarda en yakın yüzey a'nın kutusunun dışında kalabilir: üçgen süzgeci 0.6 m geniş
        var genis = a.b; genis.Expand(0.6f);
        var uc = new List<int>();
        for (int i = 0; i < b.normal.Length; i++)
        {
            Vector3 p0 = b.dunya[b.ucgen[i * 3]], p1 = b.dunya[b.ucgen[i * 3 + 1]], p2 = b.dunya[b.ucgen[i * 3 + 2]];
            var tb = new Bounds(p0, Vector3.zero); tb.Encapsulate(p1); tb.Encapsulate(p2);
            if (tb.Intersects(genis)) uc.Add(i);
        }
        if (uc.Count == 0) return 0f;
        float enDerin = 0f;
        int adim = Mathf.Max(1, a.dunya.Length / 600);
        for (int vi = 0; vi < a.dunya.Length; vi += adim)
        {
            Vector3 p = a.dunya[vi];
            if (!bolge.Contains(p)) continue;
            float en = float.MaxValue; float isaret = 1f;
            foreach (int ti in uc)
            {
                float d = YakinUcgen(p, b.dunya[b.ucgen[ti * 3]], b.dunya[b.ucgen[ti * 3 + 1]], b.dunya[b.ucgen[ti * 3 + 2]], out Vector3 q);
                if (d < en) { en = d; isaret = Vector3.Dot(b.normal[ti], p - q) >= 0f ? 1f : -1f; }
            }
            if (isaret < 0f && en > enDerin) { enDerin = en; yer = p; }
        }
        return enDerin;
    }

    // iki parçanın birbirine en derin batması (iki yönlü) ve yeri
    public static float Derinlik(Oge a, Oge b, out Vector3 yer)
    {
        float d1 = Batma(a, b, out Vector3 y1), d2 = Batma(b, a, out Vector3 y2);
        yer = d1 >= d2 ? y1 : y2;
        return Mathf.Max(d1, d2);
    }

    public static void Tara(string klasor, float esik)
    {
        var liste = Topla();
        var sb = new StringBuilder();
        sb.AppendLine("MeshRenderer: " + liste.Count + "  birim: " + liste.Select(o => o.birim).Distinct().Count());
        foreach (var g in liste.GroupBy(o => o.kategori).OrderByDescending(g => g.Count()).Take(25)) sb.AppendLine("  " + g.Count().ToString().PadLeft(5) + "  " + g.Key);
        File.WriteAllText(Path.Combine(klasor, "ozet.txt"), sb.ToString(), new UTF8Encoding(false));

        var ana = liste.Where(o => !Zemin(o)).OrderBy(o => o.b.min.x).ToList();
        var cift = new List<(Oge a, Oge b, float derin, Vector3 yer)>();
        int incelenen = 0;
        for (int i = 0; i < ana.Count; i++)
        {
            var a = ana[i];
            for (int j = i + 1; j < ana.Count && ana[j].b.min.x < a.b.max.x; j++)
            {
                var b = ana[j];
                if (a.birim == b.birim) continue;
                if (a.t.IsChildOf(b.t) || b.t.IsChildOf(a.t)) continue;
                var k = KesisimBoyut(a.b, b.b);
                if (k[0] <= 0.04f || k[1] <= 0.04f || k[2] <= 0.04f) continue;
                incelenen++;
                float d = Derinlik(a, b, out Vector3 yer);
                if (d >= esik) cift.Add((a, b, d, yer));
            }
        }
        // aynı iki birim arasındaki parçalar tek satır: en derin
        var gruplu = cift.GroupBy(c => c.a.birimAdi + "  <>  " + c.b.birimAdi).Select(g => g.OrderByDescending(c => c.derin).First()).OrderByDescending(c => c.derin).ToList();
        var cs = new StringBuilder();
        cs.AppendLine("incelenen aday cift: " + incelenen + "  ic ice (>= " + F(esik) + " m) parca cifti: " + cift.Count + "  birim cifti: " + gruplu.Count);
        foreach (var c in gruplu)
            cs.AppendLine(F(c.derin) + "\t" + F(c.yer) + "\t" + c.a.birimAdi + "\t<>\t" + c.b.birimAdi + "\t[" + c.a.mesh + " / " + c.b.mesh + "]");
        File.WriteAllText(Path.Combine(klasor, "gercek.txt"), cs.ToString(), new UTF8Encoding(false));
    }
}
