using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 21.11 (kopya, duzenleme modu): kutu dogma noktalari ve variller zemine gore nerede (batik / havada)?
public static class ZeminTest
{
    public static void Run()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-ztOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : @"E:\ptz_out\zemin";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        foreach (string sahne in new[] { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" })
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            sb.AppendLine("=== " + sahne);
            foreach (var tip in new[] { typeof(MermiPoint), typeof(GranatePoint), typeof(Health) })
            {
                foreach (var c in Object.FindObjectsOfType(tip, true))
                {
                    var mb = (MonoBehaviour)c;
                    foreach (var f in tip.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        var v = f.GetValue(mb);
                        var liste = new List<Transform>();
                        if (v is List<GameObject> lg) foreach (var g in lg) if (g) liste.Add(g.transform);
                        if (v is GameObject[] ag) foreach (var g in ag) if (g) liste.Add(g.transform);
                        if (v is List<Transform> lt) foreach (var g in lt) if (g) liste.Add(g);
                        if (v is Transform[] at) foreach (var g in at) if (g) liste.Add(g);
                        if (liste.Count == 0) continue;
                        for (int k = 0; k < liste.Count; k++)
                        {
                            var t = liste[k];
                            string zem = Zemin(t.position, t, out float zy);
                            sb.AppendLine($"{tip.Name} {mb.name} {f.Name}[{k}] {t.name} y={t.position.y:F2} zemin={(zem == null ? "YOK" : zy.ToString("F2"))} fark={(zem == null ? 0 : t.position.y - zy):F2} ({zem}) pos=({t.position.x:F1},{t.position.z:F1})");
                        }
                    }
                }
            }
            // variller / tupler: renderer alt kenari zemine gore
            foreach (var r in Object.FindObjectsOfType<Renderer>(true))
            {
                string n = r.name;
                if (!(n.StartsWith("Barrel") || n.ToLower().Contains("propane") || n.ToLower().Contains("barrel"))) continue;
                if (r.GetComponentInParent<ParticleSystem>() != null) continue;
                Bounds b = r.bounds;
                string zem = Zemin(new Vector3(b.center.x, b.center.y, b.center.z), r.transform.root, out float zy);
                sb.AppendLine($"VARIL {n} alt={b.min.y:F2} zemin={(zem == null ? "YOK" : zy.ToString("F2"))} fark={(zem == null ? 0 : b.min.y - zy):F2} ({zem}) pos=({b.center.x:F1},{b.center.z:F1}) boy={b.size.y:F2}");
            }
        }
        File.WriteAllText(Path.Combine(cikti, "zemin.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    // noktanin 3 m ustunden asagi: kendisi, tetikleyiciler ve rigidbody'li seyler haric en yuksek zemin
    static string Zemin(Vector3 p, Transform kendi, out float y)
    {
        y = float.NegativeInfinity; string ad = null;
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (kendi != null && h.collider.transform.IsChildOf(kendi)) continue;
            if (h.collider.attachedRigidbody != null || h.collider is CharacterController) continue;
            if (h.collider.GetComponentInParent<SavunmaNoktasi>() != null) continue;
            if (h.point.y > y) { y = h.point.y; ad = h.collider.name; }
        }
        return ad;
    }
}
