using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): ev / araba çarpıştırıcılarını modelin üstüne çizip PNG alır
// kırmızı = çarpıştırıcı (kutu kenarları + kesit konturları), camgöbeği = görünen mesh'in aynı kesitleri
// -crSahne <sahne> -crOut <klasor>
public static class CarpistiriciResim
{
    static readonly string[] Secim = { "House_1", "House_3", "House_4", "Taxi (1)", "Car_2", "Car_4", "Car_1", "Bus_1", "Bus_2", "Bus_2 (1)", "S_Kuzey_3", "S_Dogu_1", "covered_car" };
    static Material cizgiMat;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly Color Kirmizi = new Color(1f, 0.08f, 0.08f), Camgobegi = new Color(0.1f, 0.95f, 1f);

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Batch()
    {
        string cikti = Arg("-crOut") ?? "X:/carpistirici/resim";
        string sahneYol = Arg("-crSahne") ?? SehirCarpistirici.SehirSahnesi;
        Directory.CreateDirectory(cikti);
        try
        {
            var sahne = EditorSceneManager.OpenScene(sahneYol, OpenSceneMode.Single);
            cizgiMat = new Material(Shader.Find("Hidden/Internal-Colored"));
            cizgiMat.SetInt("_ZTest", (int)CompareFunction.Always);
            cizgiMat.SetInt("_Cull", 0);
            cizgiMat.SetInt("_ZWrite", 0);
            rt = new RenderTexture(1280, 800, 24);
            tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            var hedefler = SehirCarpistirici.Hedefler(sahne);
            var kam = new GameObject("__ResimKamera").AddComponent<Camera>();
            kam.targetTexture = rt;
            kam.fieldOfView = 40f; kam.nearClipPlane = 0.1f; kam.farClipPlane = 600f;
            kam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var tumRenderer = sahne.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Renderer>(false)).ToList();
            var yollar = sahne.GetRootGameObjects().FirstOrDefault(r => r.name == "Yollar");

            foreach (var ad in Secim)
            {
                var h = hedefler.FirstOrDefault(x => x.kok.name == ad);
                if (h == null) continue;
                var gizli = new List<Renderer>();
                foreach (var r in tumRenderer)
                {
                    if (!r.enabled || r.transform.IsChildOf(h.kok.transform) || (yollar != null && r.transform.IsChildOf(yollar.transform))) continue;
                    r.enabled = false; gizli.Add(r);
                }
                Quaternion q = Quaternion.Euler(0f, h.kok.transform.eulerAngles.y, 0f);
                var rs = SehirCarpistirici.Gorseller(h.kok);
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var ciz = new List<GameObject> { KutuKenarlari(new[] { h }) };
                ciz.AddRange(Konturlar(h, rs, q, b, true));
                float uzak = b.extents.magnitude / Mathf.Sin(20f * Mathf.Deg2Rad) * 1.05f;
                for (int v = 0; v < 2; v++)
                {
                    Vector3 yon = q * new Vector3(v == 0 ? -1f : 1f, 0.75f, v == 0 ? -1f : 1f).normalized;
                    kam.orthographic = false;
                    kam.transform.position = b.center + yon * uzak;
                    kam.transform.LookAt(b.center);
                    Cek(kam, Path.Combine(cikti, Temiz(ad) + "_aci" + (v + 1) + ".png"));
                }
                // yandan (boyuna kesit görünsün)
                {
                    Vector3 yan = q * Vector3.right;
                    if (b.size.x * Mathf.Abs(yan.x) + b.size.z * Mathf.Abs(yan.z) > b.size.x * Mathf.Abs(yan.z) + b.size.z * Mathf.Abs(yan.x)) yan = q * Vector3.forward;
                    kam.orthographic = true;
                    kam.orthographicSize = b.extents.magnitude * 0.62f + 0.3f;
                    kam.transform.position = b.center + yan * (b.extents.magnitude + 30f);
                    kam.transform.rotation = Quaternion.LookRotation(-yan, Vector3.up);
                    Cek(kam, Path.Combine(cikti, Temiz(ad) + "_yan.png"));
                }
                kam.orthographic = true;
                kam.orthographicSize = Mathf.Max(b.extents.z, b.extents.x / kam.aspect) * 1.15f + 0.5f;
                kam.transform.position = b.center + Vector3.up * (b.extents.y + 30f);
                kam.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                Cek(kam, Path.Combine(cikti, Temiz(ad) + "_tepe.png"));
                foreach (var g in ciz) Object.DestroyImmediate(g);
                foreach (var r in gizli) r.enabled = true;
            }
            // genel tepeden: güney şeridi (evler + başlangıç) ve orta otopark (arabalar); 1 m yükseklikte çarpıştırıcı kesiti
            var hepsi = new List<GameObject> { KutuKenarlari(hedefler) };
            foreach (var h in hedefler)
            {
                var rs = SehirCarpistirici.Gorseller(h.kok);
                if (rs.Count == 0) continue;
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                hepsi.AddRange(Konturlar(h, rs, Quaternion.Euler(0f, h.kok.transform.eulerAngles.y, 0f), b, false));
            }
            foreach (var (ad, mn, mx) in new[] { ("genel_guney", new Vector2(-45f, -82f), new Vector2(62f, -48f)), ("genel_orta", new Vector2(-45f, -45f), new Vector2(85f, 40f)), ("genel_dogu_kose", new Vector2(55f, -82f), new Vector2(92f, -50f)) })
            {
                kam.orthographic = true;
                Vector2 m = (mn + mx) * 0.5f, s = mx - mn;
                kam.orthographicSize = Mathf.Max(s.y * 0.5f, s.x * 0.5f / kam.aspect);
                kam.transform.position = new Vector3(m.x, 80f, m.y);
                kam.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                Cek(kam, Path.Combine(cikti, ad + ".png"));
            }
            foreach (var g in hepsi) Object.DestroyImmediate(g);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    static string Temiz(string s) => s.Replace(" ", "_").Replace("(", "").Replace(")", "");

    static void Cek(Camera kam, string yol)
    {
        kam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(yol, tex.EncodeToPNG());
    }

    static GameObject CizgiNesnesi(List<Vector3> v, Color renk)
    {
        var go = new GameObject("__Cizgiler") { hideFlags = HideFlags.HideAndDontSave };
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(v);
        mesh.SetIndices(Enumerable.Range(0, v.Count).ToArray(), MeshTopology.Lines, 0);
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = new Material(cizgiMat) { color = renk };
        mr.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static GameObject KutuKenarlari(IEnumerable<SehirCarpistirici.Hedef> hedefler)
    {
        var v = new List<Vector3>();
        foreach (var h in hedefler)
            foreach (var bc in h.kok.GetComponentsInChildren<BoxCollider>(false).Where(CarpistiriciTarama.Etkin))
            {
                var k = new Vector3[8];
                for (int i = 0; i < 8; i++)
                    k[i] = bc.transform.TransformPoint(bc.center + Vector3.Scale(new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, (i & 4) == 0 ? -0.5f : 0.5f), bc.size));
                for (int i = 0; i < 8; i++)
                    for (int bit = 1; bit < 8; bit <<= 1)
                        if ((i & bit) == 0) { v.Add(k[i]); v.Add(k[i | bit]); }
            }
        return CizgiNesnesi(v, Kirmizi);
    }

    // dışarıdan merkeze ışınla kesit çizgisi: çarpıştırıcı (kırmızı) ve görünen mesh (camgöbeği)
    static List<GameObject> Konturlar(SehirCarpistirici.Hedef h, List<MeshRenderer> rs, Quaternion q, Bounds b, bool tam)
    {
        var carp = h.kok.GetComponentsInChildren<Collider>(false).Where(CarpistiriciTarama.Etkin).ToList();
        var prob = tam ? CarpistiriciTarama.ProbKur(rs) : null;
        var cv = new List<Vector3>(); var gv = new List<Vector3>();
        float R = b.extents.magnitude + 2f;
        void Halka(Vector3 merkez, Vector3 e1, Vector3 e2)
        {
            const int N = 360;
            Vector3? oc = null, og = null;
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                Vector3 d = Mathf.Cos(a) * e1 + Mathf.Sin(a) * e2;
                var ray = new Ray(merkez + d * R, -d);
                Vector3? c = null, g = null;
                float en = float.PositiveInfinity;
                foreach (var col in carp) if (col.Raycast(ray, out var hc, 2f * R) && hc.distance < en) { en = hc.distance; c = hc.point; }
                if (prob != null && Physics.Raycast(ray, out var hg, 2f * R, 1 << CarpistiriciTarama.ProbKatmani, QueryTriggerInteraction.Collide)) g = hg.point;
                if (oc.HasValue && c.HasValue && (oc.Value - c.Value).magnitude < R * 0.1f) { cv.Add(oc.Value); cv.Add(c.Value); }
                if (og.HasValue && g.HasValue && (og.Value - g.Value).magnitude < R * 0.1f) { gv.Add(og.Value); gv.Add(g.Value); }
                oc = c; og = g;
            }
        }
        Vector3 sag = q * Vector3.right, ileri = q * Vector3.forward;
        float zemin = b.min.y;
        var seviyeler = tam ? new[] { zemin + 0.5f, zemin + 1.2f, zemin + b.size.y * 0.5f, zemin + b.size.y * 0.85f } : new[] { zemin + 1.0f };
        foreach (float y in seviyeler) Halka(new Vector3(b.center.x, y, b.center.z), sag, ileri);
        if (tam) { Halka(b.center, ileri, Vector3.up); Halka(b.center, sag, Vector3.up); }
        if (prob != null) CarpistiriciTarama.ProbSil(prob);
        var l = new List<GameObject> { CizgiNesnesi(cv, Kirmizi) };
        if (tam) l.Add(CizgiNesnesi(gv, Camgobegi));
        return l;
    }
}
