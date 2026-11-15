using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): Sehir'de zombi dogma noktasi adaylari - NavMesh kenara yakin, gorunmez, yol uzunlugu
// -daOut <dosya>
public static class DogmaAday
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int ai = Array.IndexOf(a, "-daOut");
        string cikti = ai >= 0 ? a[ai + 1] : "X:/kutu_dogma/adaylar.txt";
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>();
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            Vector3 bas = fpc.transform.position;
            var hedefler = gm.EnemyAttackPoint.Select(g => g.transform.position).ToArray();
            var gozler = new List<Vector3> { bas + Vector3.up * 1.6f, new Vector3(18f, 1.6f, -5f) };
            foreach (var h in hedefler) gozler.Add(h + Vector3.up * 1.6f);
            var tri = NavMesh.CalculateTriangulation();
            Bounds b = new Bounds(tri.vertices[0], Vector3.zero);
            foreach (var v in tri.vertices) b.Encapsulate(v);
            var yol = new NavMeshPath();
            for (float x = b.min.x; x <= b.max.x; x += 3f)
                for (float z = b.min.z; z <= b.max.z; z += 3f)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 1f, z), out NavMeshHit h, 1.0f, NavMesh.AllAreas)) continue;
                    Vector3 p = h.position;
                    NavMesh.FindClosestEdge(p, out NavMeshHit kenar, NavMesh.AllAreas);
                    if (kenar.distance < 1.2f) continue;
                    if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckBox(p + Vector3.up * 1f, new Vector3(0.35f, 0.6f, 0.35f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    var uz = new List<string>();
                    foreach (var t in hedefler)
                    {
                        bool ok = NavMesh.CalculatePath(p, t, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete;
                        float L = 0f;
                        if (ok) for (int k = 1; k < yol.corners.Length; k++) L += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
                        uz.Add(ok ? L.ToString("F0", C) : "-1");
                    }
                    int gorunen = 0;
                    foreach (var g in gozler) if (!Physics.Linecast(g, p + Vector3.up * 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) gorunen++;
                    float sinira = Mathf.Min(p.x - b.min.x, b.max.x - p.x, p.z - b.min.z, b.max.z - p.z);
                    sb.AppendLine($"{p.x.ToString("F1", C)};{p.y.ToString("F2", C)};{p.z.ToString("F1", C)};{string.Join(";", uz)};{gorunen};{sinira.ToString("F1", C)};{kenar.distance.ToString("F1", C)}");
                }
            File.WriteAllText(cikti, sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(cikti + ".hata.txt", e.ToString());
            EditorApplication.Exit(2);
        }
    }
}
