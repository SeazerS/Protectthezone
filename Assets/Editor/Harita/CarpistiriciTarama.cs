using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ev / araba çarpıştırıcılarını görünen geometriyle karşılaştırır, sahneyi kaydetmez
// batch: -executeMethod CarpistiriciTarama.Batch -ctSahne <sahne> -ctOut <klasor>
public static class CarpistiriciTarama
{
    public const int ProbKatmani = 31;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static readonly string[] YanAdi = { "-x", "+x", "-z", "+z", "ust" };

    public class Yan
    {
        public int ikisi, sadeceGorsel, sadeceCarp, ustIkisi, ustSadeceGorsel, ustSadeceCarp, hatDelik, hatHayalet;
        public readonly List<float> fark = new List<float>();      // oyuncu bandı: görsel - çarpıştırıcı mesafesi (+ = görünmez duvar)
        public readonly List<float> durma = new List<float>();     // her yatay hat: bandın en önü (görsel) - en önü (çarp.)
        public readonly List<float> ustFark = new List<float>();
        public int Toplam => ikisi + sadeceGorsel + sadeceCarp;
    }

    public class Olcum
    {
        public SehirCarpistirici.Hedef h;
        public string yol;
        public int gorsel, ucgen, carp, etkin;
        public Bounds g, c;
        public bool carpVar;
        public float zemin, esik;
        public readonly float[] yuz = new float[6];   // -x +x -y +y -z +z: + çarpıştırıcı taşıyor, - görsel taşıyor (m)
        public readonly Yan[] yan = new Yan[5];
        public readonly List<string> bulgu = new List<string>();
        public readonly List<string> detay = new List<string>();
        public bool Buyuk, Kucuk, BandBuyuk, BandKucuk;
        public float Skor;
        public bool Band => BandBuyuk || BandKucuk;
    }

    [MenuItem("Oyun/Sehir Haritasi/Carpistirici taramasi (rapor)")]
    static void Menu()
    {
        string klasor = Path.Combine(Path.GetTempPath(), "carpistirici_tarama");
        Directory.CreateDirectory(klasor);
        string ozet = Tara(SceneManager.GetActiveScene(), klasor, out _);
        Debug.Log(ozet + "\nRapor: " + klasor);
    }

    public static void Batch()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-ctOut") ?? "CarpistiriciTarama";
        string sahne = Arg("-ctSahne") ?? SehirCarpistirici.SehirSahnesi;
        Directory.CreateDirectory(cikti);
        try
        {
            var s = EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            Tara(s, cikti, out _);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    static string F(float v) => v.ToString("F2", C);
    static string F(Vector3 v) => "(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";
    static float Medyan(List<float> l) { if (l.Count == 0) return float.NaN; var s = l.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
    static float Yuzde(List<float> l, float p) { if (l.Count == 0) return float.NaN; var s = l.OrderBy(x => x).ToList(); return s[Mathf.Clamp(Mathf.RoundToInt(p * (s.Count - 1)), 0, s.Count - 1)]; }

    public static (float yaricap, float boy, float adim, float deri) Oyuncu()
    {
        var cc = Object.FindObjectsOfType<CharacterController>().FirstOrDefault(c => c.GetComponentInParent<Dusman>() == null);
        if (cc == null) return (0.5f, 2f, 0.3f, 0.08f);
        float s = Mathf.Max(Mathf.Abs(cc.transform.lossyScale.x), Mathf.Abs(cc.transform.lossyScale.z));
        return (cc.radius * s, cc.height * Mathf.Abs(cc.transform.lossyScale.y), cc.stepOffset, cc.skinWidth);
    }

    // çarpıştırıcının şeklini temsil eden dünya noktaları (kutu köşeleri / mesh köşeleri)
    public static IEnumerable<Vector3> Noktalar(Collider c)
    {
        if (c is BoxCollider b)
        {
            for (int i = 0; i < 8; i++)
            {
                var k = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, (i & 4) == 0 ? -0.5f : 0.5f);
                yield return b.transform.TransformPoint(b.center + Vector3.Scale(k, b.size));
            }
        }
        else if (c is MeshCollider m)
        {
            if (m.sharedMesh == null) yield break;
            var mat = m.transform.localToWorldMatrix;
            foreach (var v in m.sharedMesh.vertices) yield return mat.MultiplyPoint3x4(v);
        }
        else
        {
            var w = c.bounds;
            for (int i = 0; i < 8; i++)
                yield return new Vector3((i & 1) == 0 ? w.min.x : w.max.x, (i & 2) == 0 ? w.min.y : w.max.y, (i & 4) == 0 ? w.min.z : w.max.z);
        }
    }

    public static bool Etkin(Collider c) => SehirCarpistirici.Etkin(c) && !(c is MeshCollider mc && mc.sharedMesh == null);

    public static List<GameObject> ProbKur(List<MeshRenderer> rs)
    {
        var l = new List<GameObject>();
        foreach (var r in rs)
        {
            var t = new GameObject("__gorsel_prob") { hideFlags = HideFlags.HideAndDontSave, layer = ProbKatmani };
            t.transform.SetParent(r.transform, false);
            t.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            l.Add(t);
        }
        Physics.SyncTransforms();
        return l;
    }

    public static void ProbSil(List<GameObject> l) { foreach (var t in l) if (t != null) Object.DestroyImmediate(t); Physics.SyncTransforms(); }

    public static Olcum Olc(SehirCarpistirici.Hedef h, (float yaricap, float boy, float adim, float deri) oy)
    {
        var o = new Olcum { h = h, yol = SehirCarpistirici.Yol(h.kok.transform) };
        o.esik = h.tur == "arac" ? 0.10f : 0.25f;
        var kok = h.kok.transform;
        var rs = SehirCarpistirici.Gorseller(h.kok);
        var cs = h.kok.GetComponentsInChildren<Collider>(true).Where(c => c.gameObject.layer != ProbKatmani).ToList();
        var etkin = cs.Where(Etkin).ToList();
        o.gorsel = rs.Count; o.carp = cs.Count; o.etkin = etkin.Count;
        Quaternion q = Quaternion.Euler(0f, kok.eulerAngles.y, 0f), qi = Quaternion.Inverse(q);
        Vector3 org = kok.position;
        Vector3 Cer(Vector3 w) => qi * (w - org);
        Vector3 Dun(Vector3 f) => org + q * f;

        var gNok = new List<Vector3>();
        foreach (var r in rs)
        {
            var mesh = r.GetComponent<MeshFilter>().sharedMesh;
            var m = r.transform.localToWorldMatrix;
            foreach (var v in mesh.vertices) gNok.Add(m.MultiplyPoint3x4(v));
            for (int s = 0; s < mesh.subMeshCount; s++) o.ucgen += (int)(mesh.GetIndexCount(s) / 3);
        }
        if (gNok.Count == 0) { o.bulgu.Add("GORSEL YOK"); return o; }
        var gb = new Bounds(Cer(gNok[0]), Vector3.zero);
        foreach (var p in gNok) gb.Encapsulate(Cer(p));
        o.g = gb;
        o.carpVar = etkin.Count > 0;
        if (o.carpVar)
        {
            bool ilk = true; Bounds cb = default;
            foreach (var c in etkin) foreach (var p in Noktalar(c)) { var f = Cer(p); if (ilk) { cb = new Bounds(f, Vector3.zero); ilk = false; } else cb.Encapsulate(f); }
            o.c = cb;
            o.yuz[0] = gb.min.x - cb.min.x; o.yuz[1] = cb.max.x - gb.max.x;
            o.yuz[2] = gb.min.y - cb.min.y; o.yuz[3] = cb.max.y - gb.max.y;
            o.yuz[4] = gb.min.z - cb.min.z; o.yuz[5] = cb.max.z - gb.max.z;
        }
        else o.bulgu.Add("CARPISTIRICI YOK (icinden yurunur / mermi gecer)");

        // çarpıştırıcı ayrıntıları
        foreach (var c in cs)
        {
            string s = $"   {c.GetType().Name,-15} {SehirCarpistirici.Yol(c.transform).Replace(o.yol, "~")}  acik={c.enabled && c.gameObject.activeInHierarchy} tetik={c.isTrigger} katman={c.gameObject.layer} olcek={F(c.transform.lossyScale)}";
            if (c is BoxCollider b)
            {
                s += $" merkez={F(b.center)} boyut={F(b.size)} -> {F(Vector3.Scale(b.size, Abs(b.transform.lossyScale)))} m";
                if (b.size == Vector3.one && b.center == Vector3.zero) o.bulgu.Add("VARSAYILAN KUTU (1,1,1) hic ayarlanmamis: " + c.name);
                else for (int a = 0; a < 3; a++) if (Mathf.Approximately(b.size[a], 1f) && Mathf.Approximately(b.center[a], 0f)) o.bulgu.Add($"kutu {"xyz"[a]} ekseni varsayilan (boyut 1, merkez 0): {c.name}");
            }
            else if (c is MeshCollider m)
            {
                var mf = m.GetComponent<MeshFilter>();
                string my = m.sharedMesh != null ? AssetDatabase.GetAssetPath(m.sharedMesh) : "";
                s += $" mesh={(m.sharedMesh != null ? m.sharedMesh.name + " (" + m.sharedMesh.vertexCount + " kose) " + my : "YOK")} convex={m.convex}";
                if (m.sharedMesh == null) o.bulgu.Add("MESH COLLIDER MESH'I YOK (carpisma yok): " + c.name);
                else
                {
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh != m.sharedMesh) o.bulgu.Add($"MESH COLLIDER farkli mesh: {m.sharedMesh.name} / gorunen {mf.sharedMesh.name}");
                    if (m.sharedMesh.name.Contains("_LOD1") || m.sharedMesh.name.Contains("_LOD2") || my.Contains("/LOD/")) o.bulgu.Add("MESH COLLIDER dusuk LOD mesh'i: " + m.sharedMesh.name);
                    if (m.convex && m.bounds.size.magnitude > 4f && !my.Contains("/Carpistirici/")) o.bulgu.Add("buyuk CONVEX mesh collider (icini/oyuklari dolduruyor): " + c.name);
                }
            }
            o.detay.Add(s);
        }
        // aynı yeri kaplayan çift çarpıştırıcı
        for (int i = 0; i < etkin.Count; i++)
            for (int j = i + 1; j < etkin.Count; j++)
            {
                // FBX lod_0/1/2 kardeşleri aynı anda çiziliyor: üçünde de çarpıştırıcı bilerek
                if (etkin[i] is MeshCollider && etkin[j] is MeshCollider && SehirCarpistirici.LodKardesi(etkin[i].transform) && SehirCarpistirici.LodKardesi(etkin[j].transform)) continue;
                Bounds a = etkin[i].bounds, b = etkin[j].bounds;
                if (!a.Intersects(b)) continue;
                Vector3 mn = Vector3.Max(a.min, b.min), mx = Vector3.Min(a.max, b.max), k = mx - mn;
                float kes = Mathf.Max(0, k.x) * Mathf.Max(0, k.y) * Mathf.Max(0, k.z);
                float bir = a.size.x * a.size.y * a.size.z + b.size.x * b.size.y * b.size.z - kes;
                if (bir > 1e-6f && kes / bir > 0.85f) o.bulgu.Add($"CIFT carpistirici (%{kes / bir * 100f:F0} ortusuyor): {etkin[i].name} + {etkin[j].name}");
            }
        // kendi çerçevesinde görsel - kutu (eksen eksen)
        foreach (var b in etkin.OfType<BoxCollider>().Take(4))
        {
            var mat = b.transform.worldToLocalMatrix;
            var lb = new Bounds(mat.MultiplyPoint3x4(gNok[0]), Vector3.zero);
            foreach (var p in gNok) lb.Encapsulate(mat.MultiplyPoint3x4(p));
            Vector3 s = Abs(b.transform.lossyScale);
            o.detay.Add($"   yerel cerceve [{b.name}]: gorsel boyut {F(Vector3.Scale(lb.size, s))} m, kutu {F(Vector3.Scale(b.size, s))} m, fark {F(Vector3.Scale(b.size - lb.size, s))} m, merkez farki {F(Vector3.Scale(b.center - lb.center, s))} m");
        }

        // zemin: görselin altının 2 m üstünden, hedefin dışındaki ilk yatay yüzey (çevresinde 8 nokta, 0.6 m dışarıda)
        var zeminler = new List<float>();
        for (int i = 0; i < 8; i++)
        {
            float ax = i < 4 ? (i % 2 == 0 ? gb.min.x - 0.6f : gb.max.x + 0.6f) : (i == 4 ? gb.min.x - 0.6f : i == 5 ? gb.max.x + 0.6f : gb.center.x);
            float az = i < 4 ? (i < 2 ? gb.min.z - 0.6f : gb.max.z + 0.6f) : (i == 6 ? gb.min.z - 0.6f : i == 7 ? gb.max.z + 0.6f : gb.center.z);
            var f = new Vector3(ax, gb.min.y + 2f, az);
            foreach (var hit in Physics.RaycastAll(Dun(f), Vector3.down, 5f, ~(1 << ProbKatmani), QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
            {
                if (hit.collider.transform.IsChildOf(kok) || hit.normal.y < 0.6f) continue;
                zeminler.Add(hit.point.y); break;
            }
        }
        o.zemin = zeminler.Count > 0 ? Medyan(zeminler) : gb.min.y + org.y;
        float zeminF = o.zemin - org.y;   // çerçevede (dönüş sadece y, yükseklik aynı)

        // ışın yoklaması
        var prob = ProbKur(rs);
        try
        {
            bool arac = h.tur == "arac";
            float yanAdim = arac ? 0.1f : 0.4f, bandAdim = arac ? 0.12f : 0.3f, ustAdim = arac ? 0.2f : 1.0f;
            float bandAlt = zeminF + 0.12f, bandUst = zeminF + Mathf.Min(oy.boy, 2.0f);
            float maxD = 40f;
            float GorselMesafe(Ray r) => Physics.Raycast(r, out RaycastHit hv, maxD, 1 << ProbKatmani, QueryTriggerInteraction.Collide) ? hv.distance : float.PositiveInfinity;
            float CarpMesafe(Ray r)
            {
                float d = float.PositiveInfinity;
                foreach (var c in etkin) if (c.Raycast(r, out RaycastHit hc, maxD)) d = Mathf.Min(d, hc.distance);
                return d;
            }
            for (int k = 0; k < 4; k++)
            {
                var y = o.yan[k] = new Yan();
                Vector3 n = k == 0 ? Vector3.left : k == 1 ? Vector3.right : k == 2 ? Vector3.back : Vector3.forward;
                Vector3 la = k < 2 ? Vector3.forward : Vector3.right;
                float ext = Mathf.Abs(Vector3.Dot(gb.extents, n)), lMin = Vector3.Dot(gb.min, la), lMax = Vector3.Dot(gb.max, la);
                float pay = (lMax - lMin) * 0.02f;
                int nl = Mathf.Clamp(Mathf.CeilToInt((lMax - lMin) / yanAdim), 6, 120);
                for (int li = 0; li <= nl; li++)
                {
                    float u = Mathf.Lerp(lMin + pay, lMax - pay, li / (float)nl);
                    float minG = float.PositiveInfinity, minC = float.PositiveInfinity;
                    for (float yy = bandAlt; yy <= gb.max.y - 0.02f; yy += (yy < bandUst ? bandAdim : ustAdim))
                    {
                        Vector3 f = gb.center + la * (u - Vector3.Dot(gb.center, la)) + n * (ext + 2.5f);
                        f.y = yy;
                        var ray = new Ray(Dun(f), q * -n);
                        float dg = GorselMesafe(ray), dc = CarpMesafe(ray);
                        bool g = !float.IsInfinity(dg), c = !float.IsInfinity(dc);
                        bool band = yy < bandUst;
                        if (band)
                        {
                            if (g && c) { y.ikisi++; y.fark.Add(dg - dc); } else if (g) y.sadeceGorsel++; else if (c) y.sadeceCarp++;
                            minG = Mathf.Min(minG, dg); minC = Mathf.Min(minC, dc);
                        }
                        else
                        {
                            if (g && c) { y.ustIkisi++; y.ustFark.Add(dg - dc); } else if (g) y.ustSadeceGorsel++; else if (c) y.ustSadeceCarp++;
                        }
                    }
                    bool gH = !float.IsInfinity(minG), cH = !float.IsInfinity(minC);
                    if (gH && cH) y.durma.Add(minG - minC); else if (gH) y.hatDelik++; else if (cH) y.hatHayalet++;
                }
            }
            {
                var y = o.yan[4] = new Yan();
                int nx = Mathf.Clamp(Mathf.CeilToInt(gb.size.x / yanAdim), 4, 80), nz = Mathf.Clamp(Mathf.CeilToInt(gb.size.z / yanAdim), 4, 80);
                for (int i = 0; i <= nx; i++)
                    for (int j = 0; j <= nz; j++)
                    {
                        var f = new Vector3(Mathf.Lerp(gb.min.x + gb.size.x * 0.02f, gb.max.x - gb.size.x * 0.02f, i / (float)nx), gb.max.y + 2f,
                                            Mathf.Lerp(gb.min.z + gb.size.z * 0.02f, gb.max.z - gb.size.z * 0.02f, j / (float)nz));
                        var ray = new Ray(Dun(f), Vector3.down);
                        float dg = GorselMesafe(ray), dc = CarpMesafe(ray);
                        bool g = !float.IsInfinity(dg), c = !float.IsInfinity(dc);
                        if (g && c) { y.ustIkisi++; y.ustFark.Add(dg - dc); } else if (g) y.ustSadeceGorsel++; else if (c) y.ustSadeceCarp++;
                    }
            }
        }
        finally { ProbSil(prob); }

        // karar
        float esik = o.esik;
        for (int k = 0; k < 4; k++)
        {
            var y = o.yan[k];
            float md = Medyan(y.durma);
            int hat = y.durma.Count + y.hatDelik + y.hatHayalet;
            if (!float.IsNaN(md) && md > esik) { o.Buyuk = o.BandBuyuk = true; o.bulgu.Add($"{YanAdi[k]} yani: carpistirici gorselden {md:F2} m ONDE (gorunmez duvar, medyan)"); }
            if (!float.IsNaN(md) && md < -esik) { o.Kucuk = o.BandKucuk = true; o.bulgu.Add($"{YanAdi[k]} yani: gorsel carpistiricidan {-md:F2} m tasiyor (oyuncu araca/eve giriyor, medyan)"); }
            if (hat > 0 && y.hatDelik > hat * 0.15f) { o.Kucuk = o.BandKucuk = true; o.bulgu.Add($"{YanAdi[k]} yani: hatlarin %{100f * y.hatDelik / hat:F0}'inde oyuncu boyunda carpistirici yok (delik)"); }
            if (hat > 0 && y.hatHayalet > hat * 0.15f) { o.Buyuk = o.BandBuyuk = true; o.bulgu.Add($"{YanAdi[k]} yani: hatlarin %{100f * y.hatHayalet / hat:F0}'inde gorsel yokken carpistirici var (hayalet)"); }
            o.Skor = Mathf.Max(o.Skor, float.IsNaN(md) ? 0f : Mathf.Abs(md));
        }
        {
            var y = o.yan[4];
            float md = Medyan(y.ustFark);
            int t = y.ustIkisi + y.ustSadeceGorsel + y.ustSadeceCarp;
            if (!float.IsNaN(md) && Mathf.Abs(md) > esik * 2f) o.bulgu.Add($"tepe: carpistirici gorsel catidan {md:F2} m {(md > 0 ? "YUKSEK" : "ALCAK (ust kisim mermi gecirir)")} (medyan)");
            if (t > 0 && y.ustSadeceGorsel > t * 0.2f) o.bulgu.Add($"tepe: noktalarin %{100f * y.ustSadeceGorsel / t:F0}'inde yukaridan carpistirici yok");
            if (t > 0 && y.ustSadeceCarp > t * 0.2f) o.bulgu.Add($"tepe: noktalarin %{100f * y.ustSadeceCarp / t:F0}'inde gorsel yokken carpistirici var");
        }
        if (o.carpVar)
            for (int a = 0; a < 6; a++)
            {
                if (a == 2) continue;   // alt yüz: zeminin altı önemsiz
                if (o.yuz[a] > esik) o.Buyuk = true;
                if (o.yuz[a] < -esik) o.Kucuk = true;
                o.Skor = Mathf.Max(o.Skor, Mathf.Abs(o.yuz[a]));
            }
        if (!o.carpVar) { o.Kucuk = o.BandKucuk = true; o.Skor = 99f; }
        return o;
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    public static string Tara(Scene sahne, string klasor, out List<Olcum> olcumler)
    {
        var sb = new StringBuilder();
        var elenen = new List<string>();
        var hedefler = SehirCarpistirici.Hedefler(sahne, elenen);
        var oy = Oyuncu();
        int katmanda = sahne.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Count(t => t.gameObject.layer == ProbKatmani);
        sb.AppendLine($"Sahne {sahne.path}  hedef {hedefler.Count} (ev {hedefler.Count(x => x.tur == "ev")}, arac {hedefler.Count(x => x.tur == "arac")})");
        sb.AppendLine($"Oyuncu CharacterController: yaricap {oy.yaricap:F2} boy {oy.boy:F2} stepOffset {oy.adim:F2} skinWidth {oy.deri:F3}; katman {ProbKatmani}'de nesne {katmanda} (0 olmali)");
        sb.AppendLine("Isaret: yuz farki + = carpistirici gorselin DISINA tasiyor (gorunmez duvar), - = gorsel carpistiricinin disina tasiyor (icine girilir / mermi gecer).");
        sb.AppendLine("durma = oyuncu boyu bandinda (zemin+0.12..+2.0 m) her yatay hatta once carpan yuzeyin farki: + gorunmez bosluk, - gorsele girme.\n");

        olcumler = new List<Olcum>();
        foreach (var h in hedefler) olcumler.Add(Olc(h, oy));

        var csv = new StringBuilder("yol;tur;kaynak;gorsel;ucgen;carp;etkin;gorsel_boyut;carp_boyut;yuz_-x;yuz_+x;yuz_-y;yuz_+y;yuz_-z;yuz_+z;durma_-x;durma_+x;durma_-z;durma_+z;delik_hat;hayalet_hat;tepe_fark;buyuk;kucuk;bant;skor;bulgular\n");
        foreach (var o in olcumler)
        {
            var d = Enumerable.Range(0, 4).Select(k => Medyan(o.yan[k]?.durma ?? new List<float>())).ToArray();
            int delik = o.yan.Take(4).Sum(y => y?.hatDelik ?? 0), hayalet = o.yan.Take(4).Sum(y => y?.hatHayalet ?? 0);
            csv.AppendLine(string.Join(";", new[] { o.yol, o.h.tur, o.h.kaynak, o.gorsel.ToString(), o.ucgen.ToString(), o.carp.ToString(), o.etkin.ToString(), F(o.g.size), o.carpVar ? F(o.c.size) : "-" }
                .Concat(o.yuz.Select(F)).Concat(d.Select(F)).Concat(new[] { delik.ToString(), hayalet.ToString(), F(Medyan(o.yan[4]?.ustFark ?? new List<float>())), o.Buyuk ? "1" : "0", o.Kucuk ? "1" : "0", o.Band ? "1" : "0", F(o.Skor), string.Join(" | ", o.bulgu) })));
        }
        File.WriteAllText(Path.Combine(klasor, "olcum.csv"), csv.ToString(), Encoding.UTF8);

        // özet
        foreach (var tur in new[] { "ev", "arac" })
        {
            var l = olcumler.Where(o => o.h.tur == tur).ToList();
            sb.AppendLine($"== {tur.ToUpperInvariant()}: {l.Count} nesne, esik {(tur == "arac" ? 0.10 : 0.25):F2} m");
            sb.AppendLine($"   carpistiricisiz {l.Count(o => !o.carpVar)}, gorselden BUYUK (gorunmez duvar/hayalet) {l.Count(o => o.Buyuk)}, gorselden KUCUK (girilir/delik) {l.Count(o => o.Kucuk)}, uyumsuz toplam {l.Count(o => o.Buyuk || o.Kucuk)}");
            sb.AppendLine($"   OYUNCU BANDINDA (zemin+0.12..2 m) uyumsuz {l.Count(o => o.Band)} (gorunmez duvar {l.Count(o => o.BandBuyuk)}, girilir/delik {l.Count(o => o.BandKucuk)}); sadece bas ustunde kutu farki olan {l.Count(o => (o.Buyuk || o.Kucuk) && !o.Band)}");
            foreach (var g in l.GroupBy(o => o.h.kaynak))
                sb.AppendLine($"   - {g.Key}: {g.Count()} (uyumsuz {g.Count(o => o.Buyuk || o.Kucuk)}, buyuk {g.Count(o => o.Buyuk)}, kucuk {g.Count(o => o.Kucuk)}; oyuncu bandinda {g.Count(o => o.Band)})");
            sb.AppendLine("   en kotu 12:");
            foreach (var o in l.OrderByDescending(o => o.Skor).Take(12))
                sb.AppendLine($"     {o.Skor,5:F2} m  {o.yol}  gorsel {F(o.g.size)} carp {(o.carpVar ? F(o.c.size) : "-")}  yuz(-x,+x,+y,-z,+z) {F(o.yuz[0])} {F(o.yuz[1])} {F(o.yuz[3])} {F(o.yuz[4])} {F(o.yuz[5])}");
            sb.AppendLine();
        }
        sb.AppendLine("== AYRINTI");
        foreach (var o in olcumler.OrderBy(o => o.h.tur).ThenByDescending(o => o.Skor))
        {
            sb.AppendLine($"-- [{o.h.tur}] {o.yol}  ({o.h.kaynak}; {o.h.neden})");
            sb.AppendLine($"   konum {F(o.h.kok.transform.position)} yaw {o.h.kok.transform.eulerAngles.y:F1} olcek {F(o.h.kok.transform.lossyScale)} zemin y {o.zemin:F2}; gorsel {o.gorsel} renderer {o.ucgen} ucgen; carpistirici {o.carp} (etkin {o.etkin})");
            sb.AppendLine($"   yaw cercevesi: gorsel min {F(o.g.min)} max {F(o.g.max)} boyut {F(o.g.size)}");
            if (o.carpVar) sb.AppendLine($"                  carp.  min {F(o.c.min)} max {F(o.c.max)} boyut {F(o.c.size)}  yuz farki -x {F(o.yuz[0])} +x {F(o.yuz[1])} -y {F(o.yuz[2])} +y {F(o.yuz[3])} -z {F(o.yuz[4])} +z {F(o.yuz[5])}");
            for (int k = 0; k < 5; k++)
            {
                var y = o.yan[k];
                if (y == null) continue;
                if (k < 4)
                    sb.AppendLine($"   {YanAdi[k],-3} durma medyan {F(Medyan(y.durma))} [p10 {F(Yuzde(y.durma, 0.1f))} p90 {F(Yuzde(y.durma, 0.9f))}] hat {y.durma.Count}+delik {y.hatDelik}+hayalet {y.hatHayalet}; band isin ikisi {y.ikisi} sadece gorsel {y.sadeceGorsel} sadece carp {y.sadeceCarp}; ust isin ikisi {y.ustIkisi} medyan {F(Medyan(y.ustFark))} sadece gorsel {y.ustSadeceGorsel} sadece carp {y.ustSadeceCarp}");
                else
                    sb.AppendLine($"   tepe   fark medyan {F(Medyan(y.ustFark))} [p10 {F(Yuzde(y.ustFark, 0.1f))} p90 {F(Yuzde(y.ustFark, 0.9f))}] ikisi {y.ustIkisi} sadece gorsel {y.ustSadeceGorsel} sadece carp {y.ustSadeceCarp}");
            }
            foreach (var d in o.detay) sb.AppendLine(d);
            foreach (var b in o.bulgu) sb.AppendLine("   ! " + b);
        }
        // kutu / doğma / saldırı noktaları, oyuncu başlangıcı ve dinamik eşyalar ev-araba çarpıştırıcısının içinde mi
        {
            var hedefCarp = new HashSet<Collider>(hedefler.SelectMany(h => h.kok.GetComponentsInChildren<Collider>(false).Where(Etkin)));
            var noktalar = new List<(string ad, Vector3 p)>();
            foreach (var kok in sahne.GetRootGameObjects())
                if (new[] { "MermiYerleri", "HealBoxPoint", "GranatePoint", "ÖnemliNoktalar", "KutuNoktalari" }.Contains(kok.name))
                    foreach (Transform c in kok.transform) noktalar.Add((kok.name + "/" + c.name, c.position));
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            if (fpc != null) noktalar.Add(("oyuncu baslangici", fpc.transform.position));
            int nk = 0;
            sb.AppendLine("\n== Cakisma: nokta / dinamik esya ev-araba carpistiricisinin icinde mi");
            foreach (var (ad, p) in noktalar)
            {
                var ic = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.6f, 0.4f, ~(1 << ProbKatmani), QueryTriggerInteraction.Ignore).Where(hedefCarp.Contains).ToList();
                if (ic.Count > 0) { nk++; sb.AppendLine($"   NOKTA {ad} {F(p)} -> {string.Join(", ", ic.Select(x => SehirCarpistirici.Yol(x.transform)))}"); }
            }
            int ek = 0;
            foreach (var rb in sahne.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Rigidbody>(false)).Where(x => !x.isKinematic))
                foreach (var a in rb.GetComponentsInChildren<Collider>(false).Where(Etkin))
                    foreach (var b in Physics.OverlapBox(a.bounds.center, a.bounds.extents, Quaternion.identity, ~(1 << ProbKatmani), QueryTriggerInteraction.Ignore).Where(hedefCarp.Contains))
                    {
                        bool gercek; Vector3 yon = Vector3.zero; float derin = 0f;
                        try { gercek = Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out yon, out derin); }
                        catch { gercek = true; }
                        if (!gercek || derin < 0.01f) continue;
                        ek++;
                        sb.AppendLine($"   ESYA {SehirCarpistirici.Yol(rb.transform)} {F(rb.position)} -> {SehirCarpistirici.Yol(b.transform)} derinlik {derin:F2} m");
                    }
            sb.AppendLine($"   {noktalar.Count} nokta: {nk} cakisiyor; dinamik esya cakismasi {ek}");
        }

        sb.AppendLine("\n== Adi ev/araba gibi olup sayilmayanlar:");
        foreach (var e in elenen) sb.AppendLine("   " + e);
        File.WriteAllText(Path.Combine(klasor, "rapor.txt"), sb.ToString(), Encoding.UTF8);
        var hs = new StringBuilder();
        foreach (var h in hedefler) hs.AppendLine($"{h.tur}\t{h.kaynak}\t{SehirCarpistirici.Yol(h.kok.transform)}\t{h.neden}");
        File.WriteAllText(Path.Combine(klasor, "hedefler.txt"), hs.ToString(), Encoding.UTF8);
        return sb.ToString().Split('\n').Take(40).Aggregate((a, b) => a + "\n" + b);
    }
}
