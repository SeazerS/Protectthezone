using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci (sadece kopyada): Zombi_Vurus klibini yeniden uretip birkac zombide kare kare iki acidan
// (yan ve on-capraz) render eder (tek PNG).
public static class KarantinaVurusOnizleme
{
    public static void Run()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "VurusOnizleme";
        Directory.CreateDirectory(cikti);
        OyunBakimKurulumu.SadeceVurusKlibi();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var isik = new GameObject("Gunes").AddComponent<Light>();
        isik.type = LightType.Directional; isik.intensity = 1.6f; isik.transform.rotation = Quaternion.Euler(35, 60, 0);
        var isik2 = new GameObject("Dolgu").AddComponent<Light>();
        isik2.type = LightType.Directional; isik2.intensity = 1.0f; isik2.transform.rotation = Quaternion.Euler(20, 120, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.85f, 0.85f, 0.9f);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane); zemin.transform.localScale = Vector3.one * 3;
        var hedef = GameObject.CreatePrimitive(PrimitiveType.Cube);   // jenerator yerine kutu (vurus yuksekligi icin)
        hedef.transform.localScale = new Vector3(1.4f, 1.1f, 1.0f);

        string[] zombiler = { "copzombie_l_actisdato", "Zombiegirl W Kurniawan", "Pumpkinhulk L Shaw" };
        float[] anlar = { 0f, 0.18f, 0.34f, 0.46f, 0.56f, 0.66f, 0.9f };
        const int G = 280, Y = 340;
        int satir = zombiler.Length * 2;
        var sayfa = new Texture2D(G * anlar.Length, Y * satir, TextureFormat.RGB24, false);
        var rt = new RenderTexture(G, Y, 24);
        var log = new System.Text.StringBuilder();
        var kam = new GameObject("Kamera").AddComponent<Camera>();
        kam.targetTexture = rt; kam.fieldOfView = 35; kam.backgroundColor = new Color(0.2f, 0.22f, 0.25f); kam.clearFlags = CameraClearFlags.SolidColor;

        for (int zi = 0; zi < zombiler.Length; zi++)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/" + zombiler[zi] + ".prefab");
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
            // okunurluk icin isaretler: eller kirmizi, bas sari
            foreach (var (kemik, renk) in new[] { (HumanBodyBones.LeftHand, Color.red), (HumanBodyBones.RightHand, new Color(1f, 0.4f, 0f)), (HumanBodyBones.Head, Color.yellow) })
            {
                var isaret = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(isaret.GetComponent<Collider>());
                isaret.transform.SetParent(an.GetBoneTransform(kemik), false);
                isaret.transform.localPosition = Vector3.zero;
                isaret.transform.localScale = Vector3.one * (0.16f / Mathf.Max(1e-4f, isaret.transform.parent.lossyScale.x));
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.color = renk;
                isaret.GetComponent<Renderer>().sharedMaterial = mat;
            }

            for (int gi = 0; gi < 2; gi++)
            {
                if (gi == 0) kam.transform.position = new Vector3(-boy * 1.9f, boy * 0.55f, 0.5f);
                else kam.transform.position = new Vector3(-boy * 1.1f, boy * 0.65f, boy * 1.7f);
                kam.transform.LookAt(new Vector3(0, boy * 0.5f, 0.4f));
                for (int ai = 0; ai < anlar.Length; ai++)
                {
                    an.Rebind();
                    an.Play("Saldiri", 0, anlar[ai] / 1.15f);
                    an.Update(0f);
                    if (gi == 0)
                    {
                        var k = z.transform;
                        var bilgi = an.GetCurrentAnimatorStateInfo(0);
                        log.AppendLine($"{zombiler[zi]} t={anlar[ai]:F2} durum={(bilgi.IsName("Saldiri") ? "Saldiri" : "?" + bilgi.shortNameHash)} nt={bilgi.normalizedTime:F3} " +
                            $"bas {k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position):F2} " +
                            $"solEl {k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.LeftHand).position):F2} " +
                            $"solAyak {k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.LeftFoot).position):F2} " +
                            $"sagAyak {k.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.RightFoot).position):F2}");
                    }
                    // Batchmode'da GPU deri guncellemesi her pozda yenilenmiyor (render eski pozu gosteriyordu):
                    // CPU'da bake edilmis agi gecici MeshRenderer ile ciz.
                    var gecici = new System.Collections.Generic.List<GameObject>();
                    var deriler = z.GetComponentsInChildren<SkinnedMeshRenderer>();
                    foreach (var s in deriler)
                    {
                        var m = new Mesh();
                        s.BakeMesh(m, true);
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
                    if (gi == 0 && (ai == 0 || ai == 2))
                    {
                        var k = z.transform;
                        var smr = z.GetComponentsInChildren<SkinnedMeshRenderer>();
                        var el = an.GetBoneTransform(HumanBodyBones.LeftHand);
                        string bagli = string.Join(",", smr.Select(s => s.name + (s.bones.Contains(el) ? ":el-bagli" : ":el-YOK") + " kok=" + (s.rootBone != null ? s.rootBone.name : "-")));
                        // gorunen agin gercek koseleri: en yuksek nokta
                        var m = new Mesh();
                        float ustY = float.MinValue;
                        foreach (var s in smr) { s.BakeMesh(m, true); foreach (var v in m.vertices) ustY = Mathf.Max(ustY, k.InverseTransformPoint(s.transform.TransformPoint(v)).y); }
                        log.AppendLine($"   render sonrasi t={anlar[ai]:F2}: solEl {k.InverseTransformPoint(el.position):F2} | ag en ust y {ustY:F2} | {bagli}");
                    }
                    RenderTexture.active = rt;
                    var tex = new Texture2D(G, Y, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, G, Y), 0, 0); tex.Apply();
                    sayfa.SetPixels(ai * G, (satir - 1 - (zi * 2 + gi)) * Y, G, Y, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                }
            }
            Object.DestroyImmediate(z);
        }
        RenderTexture.active = null;
        File.WriteAllText(Path.Combine(cikti, "onizleme_kemikler.txt"), log.ToString());
        File.WriteAllBytes(Path.Combine(cikti, "vurus_kareleri.png"), sayfa.EncodeToPNG());
        EditorApplication.Exit(0);
    }
}
