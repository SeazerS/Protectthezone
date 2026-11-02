using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): uretilen LOD mesh'lerini LOD0 / LOD1 / LOD2 yan yana ciz (gozle kalite kontrolu)
// -loOut <klasor>
public static class LodOnizleme
{
    public static void Run()
    {
        var a = Environment.GetCommandLineArgs();
        int i0 = Array.IndexOf(a, "-loOut");
        string cikti = i0 >= 0 && i0 + 1 < a.Length ? a[i0 + 1] : "X:/lod_onizleme";
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var isik = new GameObject("isik").AddComponent<Light>();
            isik.type = LightType.Directional; isik.intensity = 1.3f;
            isik.transform.rotation = Quaternion.Euler(40f, -40f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            var cam = new GameObject("kam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
            cam.fieldOfView = 30f;
            var rt = new RenderTexture(1500, 520, 24);
            var tex = new Texture2D(1500, 520, TextureFormat.RGB24, false);

            var lod1ler = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Prefab/Harita/LOD" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith("_LOD1.asset")).ToList();
            int sayi = 0;
            foreach (string p1 in lod1ler)
            {
                string kok = Path.GetFileNameWithoutExtension(p1).Replace("_LOD1", "");
                var l1 = AssetDatabase.LoadAssetAtPath<Mesh>(p1);
                var l2 = AssetDatabase.LoadAssetAtPath<Mesh>(p1.Replace("_LOD1", "_LOD2"));
                Mesh l2Sahne = null;
                // kaynak mesh + malzeme: sahnelerde bu LOD1'i kullanan nesnenin ebeveyni
                Mesh l0 = null; Material[] mats = null;
                foreach (string sahneYol in new[] { "Assets/Scenes/KarantinaSokagi.unity", "Assets/Scenes/SampleScene.unity" })
                {
                    if (l0 != null) break;
                    var sc = EditorSceneManager.OpenScene(sahneYol, OpenSceneMode.Additive);
                    foreach (var mf in sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)))
                        if (mf.sharedMesh == l1 && mf.transform.parent != null)
                        {
                            var pmf = mf.transform.parent.GetComponent<MeshFilter>();
                            l0 = pmf != null ? pmf.sharedMesh : null;
                            mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
                            // LOD2 FBX'teki hazir mesh olabilir: kardes LOD2 nesnesinden al
                            var k2 = mf.transform.parent.Find("LOD2");
                            if (k2 != null && k2.GetComponent<MeshFilter>() != null) l2Sahne = k2.GetComponent<MeshFilter>().sharedMesh;
                            break;
                        }
                    EditorSceneManager.CloseScene(sc, true);
                }
                if (l0 == null) continue;
                if (l2 == null) l2 = l2Sahne;
                var gos = new GameObject[3];
                Mesh[] ms = { l0, l1, l2 };
                Bounds b = l0.bounds;
                float boy = Mathf.Max(b.size.x, b.size.y, b.size.z);
                // her LOD ayni yerde, ayni kamerayla ayri cizilir (yan yana koyunca perspektif farki olmasin)
                for (int i = 0; i < 3; i++)
                {
                    if (ms[i] == null) continue;
                    gos[i] = new GameObject("m" + i);
                    gos[i].AddComponent<MeshFilter>().sharedMesh = ms[i];
                    gos[i].AddComponent<MeshRenderer>().sharedMaterials = mats;
                    gos[i].transform.rotation = Quaternion.Euler(0f, 30f, 0f);
                    gos[i].transform.position = -(gos[i].transform.rotation * b.center);
                    gos[i].SetActive(false);
                }
                cam.aspect = 500f / 520f;
                float uzak = boy * 0.75f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) + boy * 0.5f;
                // Poly Haven mesh'leri santimetre biriminde: kirpma duzlemleri boya gore
                cam.nearClipPlane = boy * 0.01f;
                cam.farClipPlane = uzak * 4f + boy * 4f;
                cam.transform.position = new Vector3(0f, boy * 0.35f, -uzak);
                cam.transform.LookAt(Vector3.zero);
                if (rt.width != 500) { rt = new RenderTexture(500, 520, 24); }
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 3; j++) if (gos[j] != null) gos[j].SetActive(j == i);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 500, 520), i * 500, 0);
                    RenderTexture.active = null; cam.targetTexture = null;
                }
                tex.Apply();
                int u(Mesh m) { int n = 0; if (m != null) for (int s = 0; s < m.subMeshCount; s++) n += (int)m.GetIndexCount(s) / 3; return n; }
                File.WriteAllBytes(Path.Combine(cikti, $"{sayi:00}_{kok}_{u(l0)}_{u(l1)}_{u(l2)}.jpg"), tex.EncodeToJPG(85));
                foreach (var g in gos) if (g != null) UnityEngine.Object.DestroyImmediate(g);
                sayi++;
            }
            File.WriteAllText(Path.Combine(cikti, "ozet.txt"), $"onizleme {sayi} / {lod1ler.Count}");
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); }
        EditorApplication.Exit(0);
    }
}
