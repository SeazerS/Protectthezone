using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): Sehir jenerator yeri icin olcum - bina cepheleri, zemin, jenerator prefabi, bolge nesneleri, yakin ust goruntu
public static class JenProbe
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string V(Vector3 v) => $"({v.x.ToString("F2", C)},{v.y.ToString("F2", C)},{v.z.ToString("F2", C)})";

    public static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            Physics.SyncTransforms();
            var gm = Object.FindObjectOfType<GameManager>();
            foreach (var ap in gm.EnemyAttackPoint)
            {
                sb.AppendLine($"AP {ap.name} pos {V(ap.transform.position)} rot {V(ap.transform.eulerAngles)} olcek {V(ap.transform.lossyScale)} ebeveyn {(ap.transform.parent ? ap.transform.parent.name : "-")} prefab {PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(ap)}");
                var rs = ap.GetComponentsInChildren<Renderer>();
                if (rs.Length > 0) { Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); sb.AppendLine($"   gorunen sinir {V(b.min)} - {V(b.max)}"); }
                foreach (var c in ap.GetComponentsInChildren<Collider>()) sb.AppendLine($"   carp {c.name} {c.GetType().Name} tetik {c.isTrigger} {V(c.bounds.min)}-{V(c.bounds.max)} katman {c.gameObject.layer}");
                foreach (var o in ap.GetComponentsInChildren<NavMeshObstacle>()) sb.AppendLine($"   engel {o.name} oyma {o.carving}");
                foreach (Transform t in ap.transform) sb.AppendLine($"   cocuk {t.name} {V(t.localPosition)}");
            }
            var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
            sb.AppendLine("oyuncu " + V(fpc.transform.position));

            // bina cephesi: z=-56'dan guneye isin
            sb.AppendLine("cephe taramasi (x: zemin y / guneye ilk carpma z ad)");
            int maske = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8) | (1 << 9));
            for (float x = -24f; x <= 40f; x += 1f)
            {
                float y = Physics.Raycast(new Vector3(x, 20f, -58f), Vector3.down, out RaycastHit h, 40f, maske, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
                string on = Physics.Raycast(new Vector3(x, (float.IsNaN(y) ? 0.5f : y) + 1.0f, -56f), Vector3.back, out RaycastHit w, 30f, maske, QueryTriggerInteraction.Ignore) ? $"{w.point.z.ToString("F2", C)} {w.collider.name}" : "-";
                string ust = Physics.Raycast(new Vector3(x, (float.IsNaN(y) ? 0.5f : y) + 4.5f, -56f), Vector3.back, out RaycastHit w2, 30f, maske, QueryTriggerInteraction.Ignore) ? $"{w2.point.z.ToString("F2", C)} {w2.collider.name}" : "-";
                bool ag = NavMesh.SamplePosition(new Vector3(x, 0.5f, -60f), out NavMeshHit nh, 0.6f, NavMesh.AllAreas);
                sb.AppendLine($"  x {x.ToString("F0", C)}: zemin {y.ToString("F2", C)} | 1m: {on} | 4.5m: {ust} | ag(z-60) {ag}");
            }
            // yol kenari: x=8'de kuzeye
            for (float z = -64f; z <= -40f; z += 1f)
            {
                float y = Physics.Raycast(new Vector3(8f, 20f, z), Vector3.down, out RaycastHit h, 40f, maske, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
                sb.AppendLine($"  x8 z {z.ToString("F0", C)}: zemin {y.ToString("F3", C)} {(Physics.Raycast(new Vector3(8f, 20f, z), Vector3.down, out RaycastHit h2, 40f, maske, QueryTriggerInteraction.Ignore) ? h2.collider.name : "-")}");
            }
            // bolgedeki nesneler
            sb.AppendLine("bolge nesneleri (x -25..40, z -82..-40), sinir > 0.6 m:");
            foreach (var r in Object.FindObjectsOfType<Renderer>())
            {
                Bounds b = r.bounds;
                if (b.max.x < -25f || b.min.x > 40f || b.max.z < -82f || b.min.z > -40f) continue;
                if (b.size.magnitude < 0.6f || b.size.magnitude > 60f) continue;
                if (r is ParticleSystemRenderer || r.GetComponentInParent<Canvas>() != null) continue;
                string yol = r.name; var p = r.transform.parent; int d = 0; while (p != null && d < 3) { yol = p.name + "/" + yol; p = p.parent; d++; }
                sb.AppendLine($"  {yol} {V(b.center)} boyut {V(b.size)} carp {(r.GetComponentInParent<Collider>() != null)}");
            }
            // yakin ust goruntu
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.9f, 0.9f, 0.9f);
            RenderSettings.fog = false;
            var cam = new GameObject("UstKamera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 26f;
            cam.transform.position = new Vector3(8f, 90f, -58f);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cam.nearClipPlane = 1f; cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var l = new GameObject("UstIsik").AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.2f; l.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
            int px = 1600;
            var rt = new RenderTexture(px, px, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(px, px, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, px, px), 0, 0); tex.Apply();
            File.WriteAllBytes("X:/jen/yakin_ust.png", tex.EncodeToPNG());
            sb.AppendLine("yakin ust: merkez (8,-58), yari 26 m, 1600 px");
            File.WriteAllText("X:/jen/probe.txt", sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText("X:/jen/probe.txt", e + "\n" + sb); EditorApplication.Exit(2); }
    }
}
