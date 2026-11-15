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

// GECICI (sadece kopyada): harita dokumu - dogma / savunma / kutu noktalari, NavMesh, ustten goruntu, silah sesleri
// -hdOut <klasor> -hdSahne <yol>
public static class HaritaDokum
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string F(Vector3 v) => $"{v.x.ToString("F2", C)};{v.y.ToString("F2", C)};{v.z.ToString("F2", C)}";
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        string cikti = Arg("-hdOut") ?? "X:/kutu_dogma/dokum";
        string sahneYolu = Arg("-hdSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene(sahneYolu, OpenSceneMode.Single);
            var gm = Object.FindObjectOfType<GameManager>();
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            Vector3 bas = fpc.transform.position;
            sb.AppendLine("baslangic;" + F(bas));
            foreach (var a in gm.EnemyAttackPoint) sb.AppendLine($"hedef;{a.name};{F(a.transform.position)}");
            foreach (var s in Object.FindObjectsOfType<SavunmaNoktasi>()) sb.AppendLine($"savunma;{s.name};{F(s.GovdeSiniri.center)};{F(s.GovdeSiniri.size)}");

            NavMesh.SamplePosition(bas, out NavMeshHit kok, 6f, NavMesh.AllAreas);
            var yol = new NavMeshPath();
            for (int i = 0; i < gm.EnemySpawnPoint.Length; i++)
            {
                var g = gm.EnemySpawnPoint[i];
                if (g == null) { sb.AppendLine($"dogma;{i};BOS"); continue; }
                Vector3 p = g.transform.position;
                var dn = g.GetComponent<DogmaNoktasi>();
                bool ag = NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas);
                var uz = new List<string>();
                foreach (var a in gm.EnemyAttackPoint)
                {
                    bool ok = ag && NavMesh.CalculatePath(h.position, a.transform.position, NavMesh.AllAreas, yol) && yol.status == NavMeshPathStatus.PathComplete;
                    float L = 0f;
                    if (ok) for (int k = 1; k < yol.corners.Length; k++) L += Vector3.Distance(yol.corners[k - 1], yol.corners[k]);
                    uz.Add(ok ? L.ToString("F0", C) : "X");
                }
                bool basaGorunur = !Physics.Linecast(bas + Vector3.up * 1.6f, p + Vector3.up * 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool icinde = Physics.CheckBox(p + Vector3.up * 1f, new Vector3(0.3f, 0.6f, 0.3f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool tavan = Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                sb.AppendLine($"dogma;{i};{g.name};{F(p)};boy {(dn != null ? dn.azamiBoy : 0f).ToString("F1", C)};ag {(ag ? h.distance.ToString("F2", C) : "YOK")};yol {string.Join("/", uz)};gorunur {basaGorunur};ici {icinde};tavan {tavan};bas {Vector3.Distance(p, bas).ToString("F0", C)};ebeveyn {(g.transform.parent != null ? g.transform.parent.name : "-")}");
            }
            void Kutu(string tur, IEnumerable<GameObject> dizi) { foreach (var g in dizi) if (g != null) sb.AppendLine($"{tur};{g.name};{F(g.transform.position)};bas {Vector3.Distance(g.transform.position, bas).ToString("F0", C)}"); }
            Kutu("mermi", gm.AmmoBox.Point);
            Kutu("saglik", gm.HealthBox.HealBoxPoint);
            Kutu("bomba", gm.GranateBoxSpawner.GranateBoxPoint);

            // silahlarin sarjor sesleri
            foreach (var w in gm.Weapons)
            {
                if (w == null) continue;
                var s = w.GetComponent<SilahTemel>();
                if (s == null) continue;
                var k = s.sarjorSesi;
                string klip = k != null && k.clip != null ? AssetDatabase.GetAssetPath(k.clip) + " (" + k.clip.length.ToString("F2", C) + " sn)" : "-";
                sb.AppendLine($"silah;{w.name};{s.GetType().Name};sarjorSesi {klip};ses {(k != null ? k.volume : 0f).ToString("F2", C)};perde {(k != null ? k.pitch : 0f).ToString("F2", C)};kaynak {(k != null ? k.gameObject.name : "-")}");
                var an = s.GetComponent<Animator>() ?? s.GetComponentInChildren<Animator>();
                if (an != null && an.runtimeAnimatorController != null)
                    foreach (var c in an.runtimeAnimatorController.animationClips.Distinct())
                        foreach (var e in AnimationUtility.GetAnimationEvents(c))
                            sb.AppendLine($"  olay;{c.name} ({c.length.ToString("F2", C)} sn);{e.functionName};{e.time.ToString("F2", C)}");
            }

            // NavMesh ucgenleri
            var tri = NavMesh.CalculateTriangulation();
            var nm = new StringBuilder();
            foreach (var v in tri.vertices) nm.AppendLine("v;" + F(v));
            for (int i = 0; i < tri.indices.Length; i += 3) nm.AppendLine($"f;{tri.indices[i]};{tri.indices[i + 1]};{tri.indices[i + 2]}");
            File.WriteAllText(Path.Combine(cikti, "navmesh.txt"), nm.ToString());

            if (Environment.GetCommandLineArgs().Contains("-hdGoruntusuz"))
            {
                File.WriteAllText(Path.Combine(cikti, "dokum.txt"), sb.ToString(), new UTF8Encoding(false));
                EditorApplication.Exit(0);
                return;
            }
            // ustten goruntu (ortografik, duz isik)
            Bounds b = new Bounds(tri.vertices[0], Vector3.zero);
            foreach (var v in tri.vertices) b.Encapsulate(v);
            sb.AppendLine($"sinir;{F(b.min)};{F(b.max)}");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.9f, 0.9f, 0.9f);
            RenderSettings.fog = false;
            var go = new GameObject("UstKamera");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            float yari = Mathf.Max(b.extents.x, b.extents.z) + 4f;
            cam.orthographicSize = yari;
            cam.transform.position = new Vector3(b.center.x, b.max.y + 80f, b.center.z);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var l = new GameObject("UstIsik").AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.2f;
            l.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
            int px = 2048;
            var rt = new RenderTexture(px, px, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(px, px, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, px, px), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(cikti, "ust.png"), tex.EncodeToPNG());
            sb.AppendLine($"kamera;{F(cam.transform.position)};{yari.ToString("F2", C)};{px}");
            File.WriteAllText(Path.Combine(cikti, "dokum.txt"), sb.ToString(), new UTF8Encoding(false));
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n\n" + sb, new UTF8Encoding(false));
            EditorApplication.Exit(2);
        }
    }
}
