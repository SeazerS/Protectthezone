using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada): kam1 kadrajindaki ince uzun (kapsul gibi) gorselleri listeler. -kaOut <dosya>
public static class KapsulAra
{
    static int kare;
    static string cikti;
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-kaOut");
        cikti = i >= 0 ? a[i + 1] : "E:/ptz_out/kapsul.txt";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (++kare < 60) return;
        EditorApplication.update -= Tick;
        var sb = new StringBuilder();
        Vector3 kam = new Vector3(5.6f, 5.3f, -60.5f), bak = new Vector3(-0.6f, 0.9f, -33f);
        Vector3 ileri = (bak - kam).normalized;
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
            Bounds b = r.bounds;
            Vector3 f = b.center - kam;
            if (f.magnitude > 40f || Vector3.Angle(f, ileri) > 45f) continue;
            if (b.size.y < 1.0f || b.size.y > 3.2f || Mathf.Max(b.size.x, b.size.z) > 1.4f) continue;
            string yol = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) yol = t.name + "/" + yol;
            var mf = r.GetComponent<MeshFilter>();
            sb.AppendLine($"{yol} | aktif {r.gameObject.activeInHierarchy} gorunur {r.enabled} | merkez {b.center:F1} boy {b.size:F2} | mesh {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : r.GetType().Name)} | malzeme {(r.sharedMaterial != null ? r.sharedMaterial.name : "-")} | katman {r.gameObject.layer}");
        }
        File.WriteAllText(cikti, sb.ToString());
        EditorApplication.Exit(0);
    }
}
