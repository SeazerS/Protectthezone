using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 21.11 (kopya, duzenleme modu): sahnedeki esyalardan zemine batanlar / havada kalanlar (kucuk / orta boy mesh'ler)
public static class EsyaZeminTest
{
    static readonly string[] ZeminAd = { "road", "pavement", "plane", "terrain", "ground", "zemin", "yol", "kaldirim", "bordur", "asfalt", "building", "wall", "fence", "cit", "duvar", "house", "bina", "sky", "park_center", "parking" };
    public static void Run()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-ezOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : @"E:\ptz_out\zemin";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        foreach (string sahne in new[] { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" })
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            var liste = new List<(float fark, string satir)>();
            int sayi = 0;
            foreach (var r in Object.FindObjectsOfType<MeshRenderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                string ad = r.name.ToLowerInvariant();
                bool zeminGibi = false;
                foreach (var z in ZeminAd) if (ad.Contains(z)) { zeminGibi = true; break; }
                if (zeminGibi) continue;
                Bounds b = r.bounds;
                if (b.size.y > 6f || b.size.x > 14f || b.size.z > 14f || b.size.magnitude < 0.15f) continue;
                sayi++;
                float zy = float.NegativeInfinity; string zad = null;
                foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.center.y, b.center.z), Vector3.down, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform == r.transform || h.collider.transform.IsChildOf(r.transform)) continue;
                    if (h.collider.attachedRigidbody != null) continue;
                    // ayni esyanin (ust nesnenin) parcasi olabilir: ayni kokten ve kucukse atla
                    if (h.collider.transform.root == r.transform.root && h.collider.bounds.size.magnitude < 20f) continue;
                    if (h.point.y > zy) { zy = h.point.y; zad = h.collider.name; }
                }
                if (zad == null) continue;
                float fark = b.min.y - zy;   // negatif: batik
                if (fark < -0.12f && -fark < b.size.y * 0.9f || fark > 0.2f && fark < 2.5f)
                    liste.Add((fark, $"{(fark < 0 ? "BATIK " : "HAVADA")} {fark,6:F2} {r.name,-28} boy={b.size.y:F2} alt={b.min.y:F2} zemin={zy:F2} ({zad}) pos=({b.center.x:F1},{b.center.z:F1}) kok={r.transform.root.name}"));
            }
            liste.Sort((x, y) => x.fark.CompareTo(y.fark));
            sb.AppendLine($"=== {sahne}: taranan {sayi}, supheli {liste.Count}");
            int n = 0;
            foreach (var l in liste) { sb.AppendLine(l.satir); if (++n >= 80) { sb.AppendLine("..."); break; } }
        }
        File.WriteAllText(Path.Combine(cikti, "esya.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }
}
