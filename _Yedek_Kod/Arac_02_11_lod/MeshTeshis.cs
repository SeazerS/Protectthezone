using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// GECICI: neden sadelesmiyor - birkac mesh'te dugum / kanat / kenar istatistigi
public static class MeshTeshis
{
    public static void Run()
    {
        var sb = new StringBuilder();
        string[] modeller = { "portable_generator", "street_lamp_01", "power_box_01", "barrel_stove", "concrete_road_barrier", "fire_hydrant" };
        foreach (string ad in modeller)
        {
            string yol = AssetDatabase.FindAssets(ad + " t:Model", new[] { "Assets/Prefab/Harita/Karantina" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ad);
            if (yol == null) { sb.AppendLine(ad + ": yok"); continue; }
            var imp = (ModelImporter)AssetImporter.GetAtPath(yol);
            sb.AppendLine($"== {yol}  weld {imp.weldVertices} normals {imp.importNormals} aci {imp.normalSmoothingAngle} tangents {imp.importTangents} optimize {imp.optimizeMeshVertices}/{imp.optimizeMeshPolygons} olcek {imp.globalScale}");
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Mesh>())
            {
                var v = m.vertices; var n = m.normals; var uv = m.uv;
                int tn = 0; var tri = new List<int>();
                for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); tri.AddRange(t); tn += t.Length / 3; }
                var konumlar = new Dictionary<Vector3, int>();
                foreach (var p in v) konumlar[p] = konumlar.TryGetValue(p, out int c) ? c + 1 : 1;
                // 0.1 mm yuvarlanmis konum
                var yuvarlak = new HashSet<(int, int, int)>(v.Select(p => (Mathf.RoundToInt(p.x * 10000f), Mathf.RoundToInt(p.y * 10000f), Mathf.RoundToInt(p.z * 10000f))));
                var dug = new Dictionary<Vector3, int>(); var dugumu = new int[v.Length];
                for (int i = 0; i < v.Length; i++) { if (!dug.TryGetValue(v[i], out int d)) { d = dug.Count; dug[v[i]] = d; } dugumu[i] = d; }
                var kenar = new Dictionary<long, int>();
                long N = dug.Count;
                for (int t = 0; t < tri.Count / 3; t++)
                    for (int k = 0; k < 3; k++)
                    {
                        long a = dugumu[tri[t * 3 + k]], b = dugumu[tri[t * 3 + (k + 1) % 3]];
                        long key = a < b ? a * N + b : b * N + a;
                        kenar[key] = kenar.TryGetValue(key, out int c) ? c + 1 : 1;
                    }
                int acik = kenar.Count(kv => kv.Value == 1), iki = kenar.Count(kv => kv.Value == 2), fazla = kenar.Count(kv => kv.Value > 2);
                // kanat: ayni konumda farkli normal / uv
                int normalBolunmus = 0, uvBolunmus = 0;
                foreach (var g in Enumerable.Range(0, v.Length).GroupBy(i => dugumu[i]))
                {
                    var l = g.ToList();
                    if (l.Count < 2) continue;
                    if (n.Length == v.Length && l.Any(i => Vector3.Dot(n[i], n[l[0]]) < 0.999f)) normalBolunmus++;
                    if (uv.Length == v.Length && l.Any(i => (uv[i] - uv[l[0]]).sqrMagnitude > 1e-8f)) uvBolunmus++;
                }
                sb.AppendLine($"  {m.name}: kose {v.Length} ucgen {tn} esiz konum {dug.Count} (0.1mm {yuvarlak.Count}) kenar 1:{acik} 2:{iki} >2:{fazla}  dugum normal-bolunmus {normalBolunmus} uv-bolunmus {uvBolunmus}");
                if (tn >= 2000) { var s1 = MeshSadelestir.Sadelestir(m, 0.45f); sb.AppendLine("     sadelestir: " + MeshSadelestir.SonRapor); }
            }
        }
        File.WriteAllText("X:/mesh_teshis.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
