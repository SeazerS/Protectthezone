using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): Karantina patlayici yerlesimi icin olcum. Oyun baslar, sonra: oyuncu, dogma noktalari, saldiri noktalari, jeneratorler,
// patlayicilar (ad / tur / konum / ust yol), her dogma -> her saldiri noktasi NavMesh yolu (1.5 m'de bir nokta) yazilir; gunduz isiginda kusbakisi
// ortografik kare (ust.png) + izdusum (ust.txt: merkez x z, yarim boy, en boy).  -phOut <klasor>  [-phSahne KarantinaSokagi]
public static class PatlayiciHarita
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static string V(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2} {1:F2} {2:F2}", v.x, v.y, v.z);

    public static void Run()
    {
        cikti = Arg("-phOut") ?? "E:/ptz_out/patlayici";
        sahne = Arg("-phSahne") ?? "KarantinaSokagi";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/" + sahne + ".unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) L("[istisna] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 90) return;
            Olc();
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.update -= Tick; EditorApplication.Exit(1); }
    }

    static void Olc()
    {
        var gm = GameManager.Instance;
        var fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
        L("oyuncu " + (fpc != null ? V(fpc.transform.position) : "-"));
        var noktalar = new System.Collections.Generic.List<Vector3>();
        if (fpc != null) noktalar.Add(fpc.transform.position);
        foreach (var s in gm.EnemySpawnPoint) if (s != null) { L("dogma " + s.name + " " + V(s.transform.position)); noktalar.Add(s.transform.position); }
        foreach (var a in gm.EnemyAttackPoint) if (a != null) { L("saldiri " + a.name + " " + V(a.transform.position)); noktalar.Add(a.transform.position); }
        foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null) { var b = sn.GovdeSiniri; L("jenerator " + sn.name + " " + V(b.center) + " boyut " + V(b.size)); noktalar.Add(b.center); }
        foreach (var v in PatlayanVaril.Hepsi)
        {
            if (v == null) continue;
            string yol = v.name; for (var t = v.transform.parent; t != null; t = t.parent) yol = t.name + "/" + yol;
            var rb = v.GetComponent<Rigidbody>(); var ob = v.GetComponent<NavMeshObstacle>();
            L($"patlayici {(v.tup ? "tup" : "varil")} {V(v.Sinir().center)} taban {V(v.transform.position)} rb {(rb != null ? (rb.isKinematic ? "kin" : "din") : "-")} engel {(ob != null ? (ob.carving ? "oyar" : "var") : "-")} yol {yol}");
            noktalar.Add(v.transform.position);
        }
        if (gm.bossDogmaNoktasi != null) L("boss " + V(gm.bossDogmaNoktasi.position));
        // dogma -> saldiri yollari
        foreach (var s in gm.EnemySpawnPoint)
        {
            if (s == null) continue;
            foreach (var a in gm.EnemyAttackPoint)
            {
                if (a == null) continue;
                var p = new NavMeshPath();
                NavMesh.SamplePosition(s.transform.position, out NavMeshHit h0, 4f, NavMesh.AllAreas);
                NavMesh.SamplePosition(a.transform.position, out NavMeshHit h1, 4f, NavMesh.AllAreas);
                if (!NavMesh.CalculatePath(h0.position, h1.position, NavMesh.AllAreas, p)) { L($"yol {s.name}->{a.name} YOK"); continue; }
                var sat = new StringBuilder($"yol {s.name}->{a.name} {p.status} ");
                float top = 0f;
                for (int i = 1; i < p.corners.Length; i++)
                {
                    Vector3 c0 = p.corners[i - 1], c1 = p.corners[i];
                    float u = Vector3.Distance(c0, c1);
                    for (float d = 0f; d < u; d += 1.5f) sat.Append(V(Vector3.Lerp(c0, c1, d / u))).Append(';');
                    top += u;
                }
                sat.Append(V(p.corners[p.corners.Length - 1]));
                L(sat.ToString() + " uzunluk " + top.ToString("F1"));
            }
        }
        // kusbakisi
        var b2 = new Bounds(noktalar[0], Vector3.zero);
        foreach (var n in noktalar) b2.Encapsulate(n);
        b2.Expand(new Vector3(14f, 0f, 14f));
        float yarim = Mathf.Max(b2.extents.x, b2.extents.z);
        if (gm.gunSistemi != null) gm.gunSistemi.Saat = 13f;
        RenderSettings.fog = false;
        var go = new GameObject("UstKamera");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = yarim; cam.aspect = 1f;
        cam.transform.position = new Vector3(b2.center.x, 90f, b2.center.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cam.nearClipPlane = 1f; cam.farClipPlane = 200f;
        cam.cullingMask = ~(1 << 5);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        var rt = new RenderTexture(2048, 2048, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(2048, 2048, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, "ust.png"), tex.EncodeToPNG());
        File.WriteAllText(Path.Combine(cikti, "ust.txt"), string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F3} {1:F3} {2:F3}", b2.center.x, b2.center.z, yarim));
        L("ust kare: merkez " + V(b2.center) + " yarim " + yarim.ToString("F1"));
        L("BITTI");
    }
}
