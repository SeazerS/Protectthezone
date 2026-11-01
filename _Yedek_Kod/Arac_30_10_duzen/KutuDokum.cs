using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// GECICI (sadece kopyada): sahnelerdeki kutu noktalari, dogma noktalari, savunma noktalari ve NavMesh siniri dokumu.
public static class KutuDokum
{
    public static void Calistir()
    {
        string cikti = "X:/dokum.txt";
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-dokumOut") cikti = args[i + 1];
        var sb = new StringBuilder();
        if (System.Array.IndexOf(args, "-dengeUygula") >= 0) DengeKurulum.Uygula();
        foreach (string yol in new[] { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/KarantinaSokagi.unity" })
        {
            var sahne = EditorSceneManager.OpenScene(yol, OpenSceneMode.Single);
            sb.AppendLine("==== " + yol);
            var gm = Object.FindObjectOfType<GameManager>();
            if (gm == null) { sb.AppendLine("GameManager yok"); continue; }
            Dok(sb, "HealBoxPoint", gm.HealthBox != null ? gm.HealthBox.HealBoxPoint : null, gm.HealthBox);
            Dok(sb, "MermiPoint", gm.AmmoBox != null ? gm.AmmoBox.Point.ToArray() : null, gm.AmmoBox);
            Dok(sb, "GranateBoxPoint", gm.GranateBoxSpawner != null ? gm.GranateBoxSpawner.GranateBoxPoint : null, gm.GranateBoxSpawner);
            Dok(sb, "EnemySpawnPoint", gm.EnemySpawnPoint, null);
            Dok(sb, "EnemyAttackPoint", gm.EnemyAttackPoint, null);
            sb.AppendLine("MermiPoint.maxBoxCount=" + (gm.AmmoBox != null ? gm.AmmoBox.maxBoxCount : -1));
            sb.AppendLine("HealBox prefab=" + (gm.HealthBox != null ? gm.HealthBox.HealBox : null) + "  GranateBox prefab=" + (gm.GranateBoxSpawner != null ? gm.GranateBoxSpawner.GranateBox : null) + "  Mermi prefab=" + (gm.AmmoBox != null ? gm.AmmoBox.OlusanObje : null));
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            sb.AppendLine("Oyuncu: " + (fpc != null ? fpc.transform.position.ToString("F2") : "yok"));
            foreach (var s in Object.FindObjectsOfType<SavunmaNoktasi>()) sb.AppendLine("SavunmaNoktasi " + Yol(s.transform) + " " + s.transform.position.ToString("F1"));
            var tri = NavMesh.CalculateTriangulation();
            Vector3 mn = new Vector3(1e9f, 1e9f, 1e9f), mx = -mn;
            foreach (var v in tri.vertices) { mn = Vector3.Min(mn, v); mx = Vector3.Max(mx, v); }
            sb.AppendLine("NavMesh: " + tri.vertices.Length + " kose, sinir " + mn.ToString("F1") + " .. " + mx.ToString("F1"));
            var js = new StringBuilder("{\"v\":[");
            for (int i = 0; i < tri.vertices.Length; i++) js.Append(i > 0 ? "," : "").Append(tri.vertices[i].x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(tri.vertices[i].z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            js.Append("],\"i\":[").Append(string.Join(",", tri.indices)).Append("]}");
            System.IO.File.WriteAllText(System.IO.Path.ChangeExtension(cikti, null) + "_" + System.IO.Path.GetFileNameWithoutExtension(yol) + "_navmesh.json", js.ToString());
            // Ust kokler
            foreach (var go in sahne.GetRootGameObjects()) sb.AppendLine("  kok: " + go.name + " (" + go.transform.childCount + " cocuk)");
        }
        System.IO.File.WriteAllText(cikti, sb.ToString());
        EditorApplication.Exit(0);
    }

    static void Dok(StringBuilder sb, string ad, GameObject[] liste, Object sahip)
    {
        sb.AppendLine("-- " + ad + " (" + (liste != null ? liste.Length : -1) + ")" + (sahip != null ? " sahip=" + sahip.name : ""));
        if (liste == null) return;
        foreach (var g in liste)
        {
            if (g == null) { sb.AppendLine("   NULL"); continue; }
            Vector3 p = g.transform.position;
            bool nav = NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas);
            sb.AppendLine("   " + Yol(g.transform) + "  " + p.ToString("F2") + "  nav=" + (nav ? h.distance.ToString("F2") : "YOK"));
        }
    }

    static string Yol(Transform t)
    {
        string s = t.name;
        while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}

