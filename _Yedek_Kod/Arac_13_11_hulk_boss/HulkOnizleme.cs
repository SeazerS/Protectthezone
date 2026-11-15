using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): Hulk yere vurus klibini kurar, kare kare iki acidan render eder; Walk -> Saldiri -> Walk gecisini de
public static class HulkOnizleme
{
    public static void Run()
    {
        string cikti = "X:/hulk";
        Directory.CreateDirectory(cikti);
        try
        {
            string rapor = HulkSaldiriKurulum.Uygula();
            File.WriteAllText(Path.Combine(cikti, "kurulum_rapor.txt"), rapor);
            Ciz(cikti);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "kurulum_rapor_hata.txt"), e.ToString());
            EditorApplication.Exit(2);
        }
    }

    public static void SadeceCiz() { Ciz("X:/hulk"); EditorApplication.Exit(0); }

    static void Ciz(string cikti)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var isik = new GameObject("Gunes").AddComponent<Light>();
        isik.type = LightType.Directional; isik.intensity = 1.6f; isik.transform.rotation = Quaternion.Euler(35, 60, 0);
        var isik2 = new GameObject("Dolgu").AddComponent<Light>();
        isik2.type = LightType.Directional; isik2.intensity = 1.0f; isik2.transform.rotation = Quaternion.Euler(20, 120, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.85f, 0.85f, 0.9f);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane); zemin.transform.localScale = Vector3.one * 3;
        var hedef = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hedef.transform.localScale = new Vector3(1.4f, 1.1f, 1.0f);

        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab");
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var an = z.GetComponent<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = false;
        float yaricap = 0.4f;
        var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (ajan != null) { yaricap = ajan.radius * z.transform.lossyScale.x; ajan.enabled = false; }
        hedef.transform.position = new Vector3(0, 0.55f, yaricap + 0.45f + 0.5f);
        var rs = z.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float boy = b.size.y;
        foreach (var (kemik, renk) in new[] { (HumanBodyBones.LeftHand, Color.red), (HumanBodyBones.RightHand, new Color(1f, 0.4f, 0f)) })
        {
            var isaret = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(isaret.GetComponent<Collider>());
            isaret.transform.SetParent(an.GetBoneTransform(kemik), false);
            isaret.transform.localScale = Vector3.one * (0.2f / Mathf.Max(1e-4f, isaret.transform.parent.lossyScale.x));
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = renk;
            isaret.GetComponent<Renderer>().sharedMaterial = mat;
        }

        float uz = HulkSaldiriKurulum.Uzunluk, da = HulkSaldiriKurulum.DarbeAni;
        float[] anlar = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1.0f, da, da + 0.2f, da + 0.45f, uz - 0.3f, uz };
        const int G = 240, Y = 300;
        int satir = 3;
        var sayfa = new Texture2D(G * anlar.Length, Y * satir, TextureFormat.RGB24, false);
        var rt = new RenderTexture(G, Y, 24);
        var kam = new GameObject("Kamera").AddComponent<Camera>();
        kam.targetTexture = rt; kam.fieldOfView = 40; kam.backgroundColor = new Color(0.2f, 0.22f, 0.25f); kam.clearFlags = CameraClearFlags.SolidColor;
        var log = new System.Text.StringBuilder($"boy {boy:F2}, uzunluk {uz:F2}, darbe {da:F2}\n");

        for (int gi = 0; gi < satir; gi++)
        {
            if (gi == 0) kam.transform.position = new Vector3(-boy * 1.9f, boy * 0.55f, 0.6f);
            else if (gi == 1) kam.transform.position = new Vector3(-boy * 1.1f, boy * 0.7f, boy * 1.7f);
            else kam.transform.position = new Vector3(boy * 0.9f, boy * 0.5f, -boy * 1.4f);
            kam.transform.LookAt(new Vector3(0, boy * 0.45f, 0.5f));
            for (int ai = 0; ai < anlar.Length; ai++)
            {
                an.Rebind();
                an.Play("Saldiri", 0, 0f);
                an.Update(0f);
                // adim adim ilerlet (olaylar ve gecis gercek)
                float t = 0f;
                while (t < anlar[ai] - 1e-4f) { float d = Mathf.Min(1f / 30f, anlar[ai] - t); an.Update(d); t += d; }
                if (gi == 0)
                {
                    var bilgi = an.GetCurrentAnimatorStateInfo(0);
                    log.AppendLine($"t={anlar[ai]:F2} durum={(bilgi.IsName("Saldiri") ? "Saldiri" : bilgi.IsName("Walk") ? "Walk" : "?")} nt={bilgi.normalizedTime:F3} kalca {z.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position):F2}");
                }
                var gecici = new System.Collections.Generic.List<GameObject>();
                var deriler = z.GetComponentsInChildren<SkinnedMeshRenderer>();
                foreach (var s in deriler)
                {
                    var m = new Mesh();
                    s.BakeMesh(m, false);
                    var g = new GameObject("bake");
                    g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
                    g.AddComponent<MeshFilter>().sharedMesh = m;
                    g.AddComponent<MeshRenderer>().sharedMaterials = s.sharedMaterials;
                    s.enabled = false;
                    gecici.Add(g);
                }
                kam.Render();
                foreach (var g in gecici) { Object.DestroyImmediate(g.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(g); }
                foreach (var s in deriler) s.enabled = true;
                RenderTexture.active = rt;
                var tex = new Texture2D(G, Y, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, G, Y), 0, 0); tex.Apply();
                sayfa.SetPixels(ai * G, (satir - 1 - gi) * Y, G, Y, tex.GetPixels());
                Object.DestroyImmediate(tex);
            }
        }
        RenderTexture.active = null;
        File.WriteAllText(Path.Combine(cikti, "onizleme_log.txt"), log.ToString());
        File.WriteAllBytes(Path.Combine(cikti, "hulk_kareler.png"), sayfa.EncodeToPNG());
    }
}
