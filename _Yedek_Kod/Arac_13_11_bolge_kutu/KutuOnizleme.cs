using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): kutu prefablarini doker ve ceker. -koOut <klasor> [-koPlay] (Play modunda: parcaciklar akar)
public static class KutuOnizleme
{
    static string cikti;
    static readonly string[] Yollar = { "Assets/Prefab/Other/Mermiler 1.prefab", "Assets/Prefab/Other/medbox1.prefab", "Assets/Prefab/Other/SpawnGranate.prefab" };
    static readonly StringBuilder sb = new StringBuilder();
    static int kare;
    static GameObject[] ornek;
    static Vector3 yer;
    static Camera kam;
    static RenderTexture rt;
    static Texture2D tex;

    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-koOut");
        cikti = i >= 0 ? a[i + 1] : "X:/kutu_gorsel/onizleme";
        Directory.CreateDirectory(cikti);
        foreach (var y in Yollar)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(y);
            sb.AppendLine("=== " + y);
            Dok(p.transform, "");
        }
        File.WriteAllText(Path.Combine(cikti, "hiyerarsi.txt"), sb.ToString());
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Dok(Transform t, string g)
    {
        var bil = t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
        string ek = "";
        var mr = t.GetComponent<Renderer>();
        if (mr != null) ek += " malz=" + string.Join(",", mr.sharedMaterials.Select(m => m != null ? m.name + "(" + m.shader.name + ")" : "-")) + " sinir=" + mr.bounds.size.ToString("F2");
        var l = t.GetComponent<Light>();
        if (l != null) ek += $" isik {l.type} {l.color} g{l.intensity:F1} m{l.range:F1}";
        var ps = t.GetComponent<ParticleSystem>();
        if (ps != null) { var m = ps.main; ek += $" ps omur {m.startLifetime.constantMax:F1} boy {m.startSize.constantMax:F2} hiz {m.startSpeed.constantMax:F1} oran {ps.emission.rateOverTime.constantMax:F0} malz {ps.GetComponent<ParticleSystemRenderer>().sharedMaterial?.name}"; }
        sb.AppendLine($"{g}{t.name} [{string.Join(", ", bil)}] p{t.localPosition.ToString("F2")} s{t.localScale.ToString("F2")}{ek}");
        foreach (Transform c in t) Dok(c, g + "  ");
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 60)
            {
                var gm = GameManager.Instance;
                foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
                Vector3 bas = new Vector3(14f, 0.45f, -30f);
                if (UnityEngine.AI.NavMesh.SamplePosition(bas, out var nh, 3f, UnityEngine.AI.NavMesh.AllAreas)) bas = nh.position;
                yer = bas;
                ornek = new GameObject[Yollar.Length];
                for (int i = 0; i < Yollar.Length; i++)
                {
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(Yollar[i]);
                    ornek[i] = Object.Instantiate(p, bas + Vector3.right * (i - 1) * 1.6f, Quaternion.Euler(0f, 30f, 0f));
                    foreach (var ps in ornek[i].GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; }
                }
                var go = new GameObject("KoKamera");
                kam = go.AddComponent<Camera>();
                kam.fieldOfView = 40f;
                kam.nearClipPlane = 0.05f;
                go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
                rt = new RenderTexture(1600, 900, 24);
                tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
                kam.targetTexture = rt;
                kam.enabled = false;
                kam.transform.position = bas + new Vector3(0f, 1.5f, -4.2f);
                kam.transform.LookAt(bas + Vector3.up * 0.35f);
            }
            if (kare > 60 && kare <= 84 && (kare - 60) % 3 == 0) Cek($"inis_{kare:000}.jpg");
            if (kare == 170 || kare == 230) Cek($"gece_{kare:000}.jpg");
            if (kare == 232 || kare == 240)
            {
                // studyo isigi: sekil icin
                if (kare == 240)
                {
                    var l = new GameObject("Studyo").AddComponent<Light>();
                    l.type = LightType.Directional;
                    l.intensity = 1.3f;
                    l.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
                }
                string on = kare == 232 ? "yakin_gece_" : "yakin_isik_";
                for (int i = 0; i < ornek.Length; i++)
                {
                    Bounds b = new Bounds(ornek[i].transform.position, Vector3.zero);
                    bool ilk = true;
                    foreach (var r in ornek[i].GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds); }
                    kam.transform.position = b.center + new Vector3(0.45f, 0.5f, -1f).normalized * Mathf.Max(0.9f, b.size.magnitude * 1.7f);
                    kam.transform.LookAt(b.center);
                    for (int j = 0; j < ornek.Length; j++) ornek[j].SetActive(j == i);
                    Cek($"{on}{i}.jpg");
                    sb.AppendLine($"ornek {i} model sinir {b.size.ToString("F2")} alt {b.min.y:F3} kok y {ornek[i].transform.position.y:F3}");
                }
                for (int j = 0; j < ornek.Length; j++) ornek[j].SetActive(true);
                kam.transform.position = yer + new Vector3(0f, 1.5f, -4.2f);
                kam.transform.LookAt(yer + Vector3.up * 0.35f);
            }
            if (kare == 245)
            {
                File.WriteAllText(Path.Combine(cikti, "hiyerarsi.txt"), sb.ToString());
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(3); }
    }

    static void Cek(string ad)
    {
        kam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad), tex.EncodeToJPG(90));
    }
}
