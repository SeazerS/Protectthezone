using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (kopya): boss yuzunu onden cek, kafa koselerinin dagilimini yaz (goz yeri icin). -byOut <klasor> [-byGoz "x,y,z;..." boss uzayinda isaret]
public static class BossYuzCek
{
    static string cikti;
    static int kare;
    static GameManager gm;
    static GameObject boss;
    static Camera kam;
    static readonly StringBuilder log = new StringBuilder();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-byOut") ?? "X:/boss2/yuz";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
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
            if (kare == 40)
            {
                gm = GameManager.Instance;
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                var kalip = gm.Stages.Select(s => s.bossPrefab).First(p => p != null);
                Vector3 p0 = new Vector3(8f, 0.5f, -32f);
                if (NavMesh.SamplePosition(p0, out NavMeshHit h, 4f, NavMesh.AllAreas)) p0 = h.position;
                boss = Object.Instantiate(kalip, p0, Quaternion.LookRotation(Vector3.back));
                L("boss " + kalip.name + " " + p0);
                return;
            }
            if (boss != null && kare > 40)
            {
                var d = boss.GetComponent<Dusman>();
                if (d != null) d.Durdur(true);
                boss.transform.rotation = Quaternion.LookRotation(Vector3.back);
            }
            if (kare == 150) { Olc(); Cek(""); GozBoya(); }
            if (kare == 152) { Cek("_kizil"); Bitir(); }
        }
        catch (Exception e) { log.AppendLine(e.ToString()); Bitir(); }
    }

    static Transform Bul(string ad) => boss.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);

    static void Olc()
    {
        Transform bas = Bul("Head"), cene = Bul("Jaw");
        L("Head " + (bas != null) + " Jaw " + (cene != null) + " kemikler: " + string.Join(",", boss.GetComponentsInChildren<Transform>().Select(t => t.name).Where(n => n.Contains("Eye") || n.Contains("Head") || n.Contains("Jaw") || n.Contains("Neck"))));
        var noktalar = new List<Vector3>();
        foreach (SkinnedMeshRenderer smr in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh m = smr.sharedMesh;
            if (m == null || !m.isReadable) { L("okunamaz " + smr.name); continue; }
            var kemik = smr.bones;
            var sec = kemik.Select(k => k == bas).ToArray();
            var w = m.boneWeights;
            var pm = new Mesh();
            smr.BakeMesh(pm);
            var v = pm.vertices;
            int say = 0;
            for (int i = 0; i < v.Length && i < w.Length; i++)
            {
                var a = w[i];
                float g = (sec[a.boneIndex0] ? a.weight0 : 0) + (sec[a.boneIndex1] ? a.weight1 : 0) + (sec[a.boneIndex2] ? a.weight2 : 0) + (sec[a.boneIndex3] ? a.weight3 : 0);
                if (g < 0.6f) continue;
                noktalar.Add(boss.transform.InverseTransformPoint(smr.transform.TransformPoint(v[i])));
                say++;
            }
            L("smr " + smr.name + " kafa kose " + say + " / " + v.Length + " malzeme " + string.Join(",", smr.sharedMaterials.Select(x => x != null ? x.name : "-")));
            Object.Destroy(pm);
        }
        if (noktalar.Count == 0) return;
        float x0 = noktalar.Min(p => p.x), x1 = noktalar.Max(p => p.x), y0 = noktalar.Min(p => p.y), y1 = noktalar.Max(p => p.y), z0 = noktalar.Min(p => p.z), z1 = noktalar.Max(p => p.z);
        L($"kafa kutusu (boss uzayi) x {x0:F3}..{x1:F3} y {y0:F3}..{y1:F3} z {z0:F3}..{z1:F3}");
        // yükseklik dilimlerine göre en öndeki z
        for (int s = 0; s < 12; s++)
        {
            float ya = y0 + (y1 - y0) * s / 12f, yb = y0 + (y1 - y0) * (s + 1) / 12f;
            var dil = noktalar.Where(p => p.y >= ya && p.y < yb).ToList();
            if (dil.Count == 0) continue;
            var on = dil.OrderByDescending(p => p.z).First();
            L($"  dilim y {ya:F3}-{yb:F3}: {dil.Count} kose, en on z {on.z:F3} x {on.x:F3}, ort x genislik {dil.Min(p => p.x):F3}..{dil.Max(p => p.x):F3}");
        }
        // isaretler
        string goz = Arg("-byGoz");
        var isaretler = new List<Vector3>();
        if (goz != null) foreach (var s in goz.Split(';')) { var q = s.Split(','); isaretler.Add(new Vector3(float.Parse(q[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(q[2], System.Globalization.CultureInfo.InvariantCulture))); }
        foreach (var p in isaretler)
        {
            var k = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(k.GetComponent<Collider>());
            k.transform.localScale = Vector3.one * 0.03f;
            k.transform.position = boss.transform.TransformPoint(p);
            var mr = k.GetComponent<MeshRenderer>();
            mr.material.color = Color.red;
            mr.material.EnableKeyword("_EMISSION");
            mr.material.SetColor("_EmissionColor", Color.red * 4f);
        }
        yuzMerkez = boss.transform.TransformPoint(new Vector3((x0 + x1) / 2, y0 + (y1 - y0) * 0.55f, z1));
    }

    static Vector3 yuzMerkez;
    static void L(string s) => log.AppendLine($"[{kare}] {s}");

    static void GozBoya()
    {
        foreach (SkinnedMeshRenderer smr in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var ms = smr.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                if (ms[i] == null || !ms[i].name.Contains("Goz")) continue;
                var mpb = new MaterialPropertyBlock();
                smr.GetPropertyBlock(mpb, i);
                mpb.SetColor("_EmissionColor", new Color(1f, 0.07f, 0.02f) * 8f);
                mpb.SetColor("_BaseColor", new Color(1f, 0.25f, 0.2f));
                smr.SetPropertyBlock(mpb, i);
                L("goz boyandi " + smr.name + " #" + i + " " + ms[i].name + " shader " + ms[i].shader.name + " alt mesh " + smr.sharedMesh.subMeshCount);
            }
        }
    }

    static void Cek(string ek)
    {
        if (kam != null) { Object.DestroyImmediate(kam.gameObject); }
        var go = new GameObject("YuzKamerasi");
        kam = go.AddComponent<Camera>();
        kam.fieldOfView = 30f;
        kam.nearClipPlane = 0.05f;
        var veri = go.AddComponent<UniversalAdditionalCameraData>();
        veri.renderPostProcessing = false;
        var isik = new GameObject("YuzIsigi").AddComponent<Light>();
        isik.type = LightType.Spot; isik.range = 6f; isik.intensity = 6f; isik.spotAngle = 60f;
        foreach (var (ad, ofset) in new[] { ("on", new Vector3(0f, 0.05f, -1.3f)), ("yan", new Vector3(1.1f, 0.1f, -0.7f)), ("ust", new Vector3(0f, 0.7f, -1.0f)) })
        {
            Vector3 p = yuzMerkez + boss.transform.rotation * new Vector3(ofset.x, ofset.y, -ofset.z);
            kam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(yuzMerkez - p));
            isik.transform.SetPositionAndRotation(p + Vector3.up * 0.3f, Quaternion.LookRotation(yuzMerkez - p));
            var rt = new RenderTexture(1200, 900, 24);
            kam.targetTexture = rt;
            kam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1200, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1200, 900), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            kam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(cikti, "yuz_" + ad + ek + ".png"), tex.EncodeToPNG());
        }
    }

    static void Bitir()
    {
        File.WriteAllText(Path.Combine(cikti, "yuz_log.txt"), log.ToString(), Encoding.UTF8);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }
}
