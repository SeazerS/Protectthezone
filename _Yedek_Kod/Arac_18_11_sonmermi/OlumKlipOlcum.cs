using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// GECICI (kopyada): uc olum klibinin dusus yonu / suresi. Zombi kok uzayinda (z = zombinin baktigi yon) kalca / kafa yolu + yan ve on kareler.
public static class OlumKlipOlcum
{
    public static void Run()
    {
        string cikti = "E:/ptz_out/olum_klip";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane); zemin.transform.localScale = Vector3.one * 3f;
        string[] klipler = { "Zombie Death", "Zombie Dying", "Mutant Dying" };
        var rt = new RenderTexture(960, 540, 24);
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        var kamGo = new GameObject("K"); var kam = kamGo.AddComponent<Camera>(); kam.targetTexture = rt; kam.fieldOfView = 50f;
        foreach (string ad in klipler)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Animasyon/Enemy_Animation/" + ad + ".fbx");
            AnimationClip c = null;
            foreach (var o in clip) if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) c = ac;
            var p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/copzombie_l_actisdato.prefab");
            var z = (GameObject)PrefabUtility.InstantiatePrefab(p);
            z.transform.position = Vector3.zero; z.transform.rotation = Quaternion.identity;
            foreach (var mb in z.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;
            var an = z.GetComponentInChildren<Animator>();
            an.applyRootMotion = true;
            var g = PlayableGraph.Create("olcum");
            var outp = AnimationPlayableOutput.Create(g, "o", an);
            var cp = AnimationClipPlayable.Create(g, c);
            outp.SetSourcePlayable(cp);
            g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            g.Play();
            sb.AppendLine($"== {ad}: uzunluk {c.length:F2} sn, kok hareketi {c.hasRootCurves}/{c.hasMotionCurves}");
            float onceki = 0f;
            for (int i = 0; i <= 10; i++)
            {
                float t = c.length * i / 10f;
                cp.SetTime(t); g.Evaluate(0f);
                Vector3 kalca = z.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Hips).position);
                Vector3 kafa = z.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Head).position);
                Vector3 gogus = z.transform.InverseTransformPoint(an.GetBoneTransform(HumanBodyBones.Chest).position);
                sb.AppendLine($"  t {t:F2}: kalca {kalca:F2} gogus {gogus:F2} kafa {kafa:F2}");
                if (i % 2 == 0)
                {
                    foreach (var (yon, ek) in new[] { (Vector3.right, "yan"), (Vector3.forward, "on") })
                    {
                        kamGo.transform.position = new Vector3(0f, 1.2f, 0f) + yon * 4.5f;
                        kamGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
                        kam.Render();
                        RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
                        File.WriteAllBytes($"{cikti}/{ad.Replace(" ", "_")}_{ek}_{i:00}.jpg", tex.EncodeToJPG(85));
                    }
                }
            }
            g.Destroy();
            Object.DestroyImmediate(z);
        }
        File.WriteAllText(cikti + "/olcum.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
