using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// GECICI (sadece kopyada): silah / kol modellerinin icerigi (yanki bedeni icin)
public static class ModelDokum
{
    public static void Calistir()
    {
        var sb = new StringBuilder();
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        var gm = Object.FindObjectOfType<GameManager>();
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            var w = gm.Weapons[i];
            sb.AppendLine("==== Weapons[" + i + "] " + w.name);
            foreach (var r in w.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : (r.TryGetComponent(out MeshFilter mf) ? mf.sharedMesh : null);
                sb.AppendLine($"  {r.GetType().Name} '{r.name}' mesh '{(m != null ? m.name : "-")}' v{(m != null ? m.vertexCount : 0)} bounds {r.bounds.size:F2} aktif {r.gameObject.activeInHierarchy}/{r.enabled}" +
                              (r is SkinnedMeshRenderer sk ? $" kemik {sk.bones.Length} kok {(sk.rootBone != null ? sk.rootBone.name : "-")}" : ""));
                if (r is SkinnedMeshRenderer sk2 && i == 0)
                    sb.AppendLine("     kemikler: " + string.Join(", ", sk2.bones.Where(b => b != null).Select(b => b.name).Take(70)));
                if (m != null && i == 0) sb.AppendLine($"     mesh local bounds {m.bounds.size:F3} center {m.bounds.center:F3}");
            }
        }
        sb.AppendLine("==== FPS-AK47.fbx varliklari");
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Character/3rd Party Assets/FPS/FPS-AK47.fbx"))
        {
            if (o is Mesh m) sb.AppendLine($"  Mesh {m.name} v{m.vertexCount} bounds {m.bounds.size:F3}");
            if (o is Avatar av) sb.AppendLine($"  Avatar {av.name} insansi {av.isHuman} gecerli {av.isValid}");
            if (o is AnimationClip c) sb.AppendLine($"  Clip {c.name} {c.length:F2}s");
        }
        var imp = AssetImporter.GetAtPath("Assets/Character/3rd Party Assets/FPS/FPS-AK47.fbx") as ModelImporter;
        if (imp != null) sb.AppendLine($"  importer animationType {imp.animationType}");
        sb.AppendLine("==== Warzombie (yanki bedeni adayi)");
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/Warzombie F Pedroso.prefab");
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        z.transform.position = Vector3.zero; z.transform.rotation = Quaternion.identity;
        var an = z.GetComponent<Animator>();
        sb.AppendLine($"  animator insansi {(an != null && an.isHuman)} avatar {(an != null && an.avatar != null ? an.avatar.name : "-")}");
        foreach (var r in z.GetComponentsInChildren<Renderer>(true))
            sb.AppendLine($"  {r.GetType().Name} '{r.name}' malzeme {r.sharedMaterials.Length} bounds {r.bounds.size:F2} merkez {r.bounds.center:F2}");
        if (an != null && an.isHuman)
            foreach (HumanBodyBones b in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
                     HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                     HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot })
            {
                var t = an.GetBoneTransform(b);
                sb.AppendLine($"  {b,-14} {(t != null ? t.name : "YOK"),-28} konum {(t != null ? t.position.ToString("F3") : "")}");
            }
        sb.AppendLine("  bilesenler: " + string.Join(", ", z.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct()));
        System.IO.File.WriteAllText("X:/model_dokum.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
