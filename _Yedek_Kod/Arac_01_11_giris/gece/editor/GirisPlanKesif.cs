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

// GECICI (sadece kopyada): kus bakisi render + lamba / isik / arac / yol dokumu (duzenleme modunda)
// -pkSahne <yol> -pkOut <klasor> -pkAlan "xmin zmin xmax zmax" -pkYol "x y z"
public static class GirisPlanKesif
{
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{0:F1} {1:F1} {2:F1}", v.x, v.y, v.z);

    public static void Run()
    {
        string cikti = Arg("-pkOut") ?? "X:/giris/kesif";
        Directory.CreateDirectory(cikti);
        EditorSceneManager.OpenScene(Arg("-pkSahne"), OpenSceneMode.Single);
        var a = Arg("-pkAlan").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(F).ToArray();
        float xmin = a[0], zmin = a[1], xmax = a[2], zmax = a[3];
        var sb = new StringBuilder();
        sb.AppendLine($"ALAN {xmin} {zmin} {xmax} {zmax}");

        foreach (var l in Object.FindObjectsOfType<SokakLambasi>())
            sb.AppendLine($"LAMBA {V(l.transform.position)} | {l.name} titrek={l.titrek} hep={l.hepYanik} isik={l.isiklar.Length} {(l.isiklar.Length > 0 && l.isiklar[0] != null ? V(l.isiklar[0].transform.position) + " r=" + l.isiklar[0].range.ToString("F1") + " g=" + l.isiklar[0].intensity.ToString("F1") : "")}");
        foreach (var l in Object.FindObjectsOfType<Light>())
        {
            if (l.type == LightType.Directional) continue;
            var p = l.transform.position;
            if (p.x < xmin || p.x > xmax || p.z < zmin || p.z > zmax) continue;
            sb.AppendLine($"ISIK {V(p)} | {Yol(l.transform)} {l.type} g={l.intensity:F1} r={l.range:F1} renk={ColorUtility.ToHtmlStringRGB(l.color)} acik={l.enabled && l.gameObject.activeInHierarchy} lamba={(l.GetComponentInParent<SokakLambasi>() != null)}");
        }
        string[] arac = { "car", "araba", "vehicle", "police", "van", "truck", "bus", "taxi", "jeep", "sedan", "suv", "hatch", "pickup", "humvee", "military", "tank", "ambulance" };
        foreach (var r in Object.FindObjectsOfType<Renderer>())
        {
            var t = r.transform;
            string ad = t.name.ToLowerInvariant();
            string ust = t.parent != null ? t.parent.name.ToLowerInvariant() : "";
            if (!arac.Any(k => ad.Contains(k) || ust.Contains(k))) continue;
            var b = r.bounds;
            if (b.center.x < xmin || b.center.x > xmax || b.center.z < zmin || b.center.z > zmax) continue;
            if (b.size.x * b.size.z < 2f) continue;
            sb.AppendLine($"ARAC {V(b.center)} boy={V(b.size)} | {Yol(t)}");
        }
        var gm = Object.FindObjectOfType<GameManager>();
        foreach (var ap in gm.EnemyAttackPoint)
        {
            var sn = ap.GetComponentInParent<SavunmaNoktasi>();
            sb.AppendLine($"HEDEF {V(ap.transform.position)} govde={(sn != null ? V(sn.GovdeSiniri.center) + " boy=" + V(sn.GovdeSiniri.size) : "-")}");
            if (Arg("-pkYol") != null)
            {
                var y = Arg("-pkYol").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(F).ToArray();
                var yol = GirisSahnesi.Yol(new Vector3(y[0], y[1], y[2]), ap.transform.position);
                sb.AppendLine("YOL " + string.Join(" > ", yol.Select(V)));
            }
        }
        // navmesh kenar ornekleri: yururken yana ne kadar acilabilir
        for (float z = zmin; z <= zmax; z += 4f)
            for (float x = xmin; x <= xmax; x += 4f)
                if (NavMesh.SamplePosition(new Vector3(x, 0.5f, z), out NavMeshHit h, 0.3f, NavMesh.AllAreas))
                    sb.AppendLine($"NAV {h.position.x:F0} {h.position.y:F2} {h.position.z:F0}");
        File.WriteAllText(Path.Combine(cikti, "dokum.txt"), sb.ToString());

        // kus bakisi
        var go = new GameObject("KusBakisi");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = (zmax - zmin) * 0.5f;
        cam.aspect = (xmax - xmin) / (zmax - zmin);
        cam.transform.position = new Vector3((xmin + xmax) * 0.5f, 120f, (zmin + zmax) * 0.5f);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 1f;
        cam.farClipPlane = 300f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        int yuk = 2000, gen = Mathf.RoundToInt(yuk * cam.aspect);
        var rt = new RenderTexture(gen, yuk, 24);
        cam.targetTexture = rt;
        RenderSettings.fog = false;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(gen, yuk, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, gen, yuk), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(cikti, "kus.png"), tex.EncodeToPNG());
        EditorApplication.Exit(0);
    }

    static string Yol(Transform t)
    {
        string s = t.name;
        for (int i = 0; i < 2 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}
