using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (kopyada): SampleScene kusbakisi goruntu + dogma noktalari / jeneratorler / aday boss noktalarindan jeneratore NavMesh yollari.
// -shOut <klasor>. harita.png + harita.txt (piksel donusumu ve yollar)
public static class SehirHarita
{
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-shOut");
        string cikti = i >= 0 ? a[i + 1] : "E:/ptz_out/sehir_harita";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>();
            // harita sınırı: x -90..110, z -110..110
            float x0 = -100f, x1 = 120f, z0 = -110f, z1 = 110f;
            int W = 2200, H = 2200;
            var go = new GameObject("UstKamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = (z1 - z0) * 0.5f;
            cam.aspect = (x1 - x0) / (z1 - z0);
            cam.transform.position = new Vector3((x0 + x1) * 0.5f, 120f, (z0 + z1) * 0.5f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f; cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            // gündüz gibi düz ışık
            var lg = new GameObject("Gunes").AddComponent<Light>(); lg.type = LightType.Directional; lg.intensity = 1.6f; lg.transform.rotation = Quaternion.Euler(70f, 30f, 0f); lg.shadows = LightShadows.None;
            RenderSettings.ambientLight = Color.gray; RenderSettings.fog = false;
            var rt = new RenderTexture(W, H, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(cikti, "harita.png"), tex.EncodeToPNG());
            sb.AppendLine($"DONUSUM x0 {x0} x1 {x1} z0 {z0} z1 {z1} W {W} H {H}  (piksel x = (x-x0)/(x1-x0)*W, y = (z1-z)/(z1-z0)*H)");
            for (int k = 0; k < gm.EnemySpawnPoint.Length; k++)
            {
                var p = gm.EnemySpawnPoint[k].transform.position; var dn = gm.EnemySpawnPoint[k].GetComponent<DogmaNoktasi>();
                sb.AppendLine($"DOGMA {k} {gm.EnemySpawnPoint[k].name} {p.x:F1} {p.z:F1} azamiBoy {(dn != null ? dn.azamiBoy : 0f):F1}");
            }
            for (int k = 0; k < gm.EnemyAttackPoint.Length; k++) { var p = gm.EnemyAttackPoint[k].transform.position; sb.AppendLine($"JENERATOR {k} {gm.EnemyAttackPoint[k].name} {p.x:F1} {p.z:F1}"); }
            var oyuncu = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            if (oyuncu != null) sb.AppendLine($"OYUNCU {oyuncu.transform.position.x:F1} {oyuncu.transform.position.z:F1} yon {oyuncu.transform.eulerAngles.y:F0}");
            Vector3 hedef = gm.EnemyAttackPoint.Aggregate(Vector3.zero, (s, g) => s + g.transform.position) / gm.EnemyAttackPoint.Length;
            // aday noktalar: 6 m aralıklı ızgara; NavMesh'te olan ve hedefe tam yolu olanlar
            var yol = new NavMeshPath();
            for (float z = -100f; z <= 105f; z += 6f)
                for (float x = -95f; x <= 115f; x += 6f)
                {
                    if (!NavMesh.SamplePosition(new Vector3(x, 1f, z), out NavMeshHit h, 1.5f, NavMesh.AllAreas)) continue;
                    if (!NavMesh.CalculatePath(h.position, hedef, NavMesh.AllAreas, yol) || yol.status != NavMeshPathStatus.PathComplete) continue;
                    float uz = 0f; for (int c = 1; c < yol.corners.Length; c++) uz += Vector3.Distance(yol.corners[c - 1], yol.corners[c]);
                    sb.AppendLine($"ADAY {h.position.x:F1} {h.position.z:F1} yol {uz:F0} duz {Vector3.Distance(h.position, hedef):F0}");
                }
            // dogma noktalarının yolları (çizmek için köşeler)
            for (int k = 0; k < gm.EnemySpawnPoint.Length; k++)
            {
                if (!NavMesh.CalculatePath(gm.EnemySpawnPoint[k].transform.position, hedef, NavMesh.AllAreas, yol)) continue;
                sb.AppendLine($"YOL {k} " + string.Join(" ", yol.corners.Select(c => $"{c.x:F1},{c.z:F1}")));
            }
            File.WriteAllText(Path.Combine(cikti, "harita.txt"), sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }
}
