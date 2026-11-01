// Gecici dogrulama araci - SADECE proje KOPYASINDA. Play'de (carve oturduktan sonra) hedef cevresindeki
// NavMesh'i izgara ile tarar, ASCII harita + engellerin konumlarini yazar, ustten PNG alir.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ZombiHarita
{
    static string outDir;
    static StringBuilder log = new StringBuilder();
    static bool basladi;
    static CultureInfo C => CultureInfo.InvariantCulture;
    static string V(Vector3 v) => "(" + v.x.ToString("F2", C) + "," + v.y.ToString("F2", C) + "," + v.z.ToString("F2", C) + ")";

    public static void Run()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-ztOut") outDir = args[i + 1];
        Directory.CreateDirectory(outDir);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        log.AppendLine("=== EDIT MODU (carve yok)");
        Tara();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            if (!basladi) { basladi = true; Time.captureFramerate = 50; return; }
            if (Time.time < 5f) return;
            log.AppendLine("=== PLAY t=" + Time.time.ToString("F2", C) + " (carve oturmus)");
            foreach (var o in UnityEngine.Object.FindObjectsOfType<NavMeshObstacle>())
            {
                var t = o.transform;
                Vector3 c = t.TransformPoint(o.center);
                Vector3 boyut = Vector3.Scale(o.size, t.lossyScale);
                log.AppendLine($"Engel {o.name} en={o.enabled} carve={o.carving} merkez={V(c)} dunyaBoyut={V(boyut)} rot={V(t.eulerAngles)} yol={Yol(t)}");
            }
            Tara();
            Png();
            File.WriteAllText(Path.Combine(outDir, "harita.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.update -= Tick;
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            log.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(outDir, "harita.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(3);
        }
    }

    static string Yol(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    // '#': NavMesh var, '.': yok; 'T' / 't': tetikleyici kutusu icinde (NavMesh var / yok); 'A' hedef noktasi.
    static void Tara()
    {
        var g = UnityEngine.Object.FindObjectOfType<GameManager>();
        foreach (var ap in g.EnemyAttackPoint)
        {
            var bc = ap.GetComponent<BoxCollider>();
            Vector3 a = ap.transform.position;
            log.AppendLine($"-- {ap.name} {V(a)}  kutu x[{bc.bounds.min.x:F2},{bc.bounds.max.x:F2}] z[{bc.bounds.min.z:F2},{bc.bounds.max.z:F2}]  (satir = z, ust +z; sutun = x; adim 0.1 m)");
            float ilkNavZ = float.NaN;
            for (float dz = 3f; dz >= -2.0f; dz -= 0.1f)
            {
                var sb = new StringBuilder();
                sb.Append((a.z + dz).ToString("F2", C).PadLeft(8) + " ");
                for (float dx = -4f; dx <= 4f; dx += 0.1f)
                {
                    Vector3 p = new Vector3(a.x + dx, 0.35f, a.z + dz);
                    bool nav = NavMesh.SamplePosition(p, out NavMeshHit h, 0.5f, NavMesh.AllAreas) && new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude < 0.02f;
                    bool kutu = p.x >= bc.bounds.min.x && p.x <= bc.bounds.max.x && p.z >= bc.bounds.min.z && p.z <= bc.bounds.max.z;
                    bool hedef = Mathf.Abs(dx) < 0.05f && Mathf.Abs(dz) < 0.05f;
                    sb.Append(hedef ? 'A' : kutu ? (nav ? 'T' : 't') : (nav ? '#' : '.'));
                }
                log.AppendLine(sb.ToString());
            }
            // hedef sutununda (x = a.x) yukaridan inerken NavMesh'in bittigi z
            for (float dz = 3f; dz >= -2f; dz -= 0.01f)
            {
                Vector3 p = new Vector3(a.x, 0.35f, a.z + dz);
                bool nav = NavMesh.SamplePosition(p, out NavMeshHit h, 0.5f, NavMesh.AllAreas) && new Vector2(h.position.x - p.x, h.position.z - p.z).magnitude < 0.005f;
                if (!nav) { ilkNavZ = a.z + dz; break; }
            }
            log.AppendLine($"   hedef hizasinda NavMesh'in bittigi z = {ilkNavZ:F3}  (kutu on yuzu z = {bc.bounds.max.z:F3}, fark = {(ilkNavZ - bc.bounds.max.z):F3} m)");
            bool ok = NavMesh.SamplePosition(a, out NavMeshHit hh, 10f, NavMesh.AllAreas);
            log.AppendLine($"   hedefin NavMesh izdusumu: {V(hh.position)} mesafe={hh.distance:F3}");
        }
    }

    static void Png()
    {
        var g = UnityEngine.Object.FindObjectOfType<GameManager>();
        var tri = NavMesh.CalculateTriangulation();
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.vertices = tri.vertices.Select(v => v + Vector3.up * 0.08f).ToArray();
        mesh.triangles = tri.indices;
        var navGo = new GameObject("NavGorsel");
        navGo.AddComponent<MeshFilter>().sharedMesh = mesh;
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var yesil = new Material(sh); yesil.SetColor("_BaseColor", new Color(0.1f, 0.8f, 0.3f));
        navGo.AddComponent<MeshRenderer>().sharedMaterial = yesil;
        navGo.layer = 30;
        var kirmizi = new Material(sh); kirmizi.SetColor("_BaseColor", new Color(1f, 0.15f, 0.1f));

        var camGo = new GameObject("UstKamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 4f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 50f;
        var rt = new RenderTexture(800, 800, 24);
        var tex = new Texture2D(800, 800, TextureFormat.RGB24, false);
        foreach (var ap in g.EnemyAttackPoint)
        {
            var bc = ap.GetComponent<BoxCollider>();
            // tetikleyici kutusunun cercevesi (ince kirmizi kutular)
            Vector3 mn = bc.bounds.min, mx = bc.bounds.max; float y = 0.6f;
            Cubuk(new Vector3(mn.x, y, mn.z), new Vector3(mx.x, y, mn.z), kirmizi);
            Cubuk(new Vector3(mn.x, y, mx.z), new Vector3(mx.x, y, mx.z), kirmizi);
            Cubuk(new Vector3(mn.x, y, mn.z), new Vector3(mn.x, y, mx.z), kirmizi);
            Cubuk(new Vector3(mx.x, y, mn.z), new Vector3(mx.x, y, mx.z), kirmizi);
            foreach (bool sadeceNav in new[] { true, false })
            {
                cam.cullingMask = sadeceNav ? (1 << 30) : ~0;
                camGo.transform.position = ap.transform.position + new Vector3(0, sadeceNav ? 10f : 3.2f, 1f);
                camGo.transform.rotation = Quaternion.Euler(90, 0, 0);
                cam.targetTexture = rt; cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); tex.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(outDir, ap.name + (sadeceNav ? "_nav" : "_sahne") + ".png"), tex.EncodeToPNG());
            }
        }
    }

    static void Cubuk(Vector3 a, Vector3 b, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = (a + b) * 0.5f;
        go.transform.rotation = Quaternion.LookRotation(b - a);
        go.transform.localScale = new Vector3(0.05f, 0.05f, (b - a).magnitude);
        go.GetComponent<MeshRenderer>().sharedMaterial = m;
        go.layer = 30;
    }
}
