using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci: Zombi_Vurus klibinin egri degerleri ile Animator'un uyguladigi kas degerlerini karsilastirir.
public static class KarantinaKasOlcum
{
    static readonly string[] Kaslar = { "Spine Front-Back", "Chest Front-Back", "Left Arm Down-Up", "Left Arm Front-Back",
        "Left Forearm Stretch", "Left Shoulder Down-Up", "Head Nod Down-Up", "RootT.y", "RootT.z" };

    public static void Run()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KasOlcum";
        Directory.CreateDirectory(cikti);
        OyunBakimKurulumu.SadeceVurusKlibi();
        var sb = new StringBuilder();
        var klip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animasyon/Ortak/Zombi_Vurus.anim");
        var bag = AnimationUtility.GetCurveBindings(klip);
        sb.AppendLine("klip uzunlugu " + klip.length + " humanMotion " + klip.humanMotion);
        float[] anlar = { 0f, 0.18f, 0.34f, 0.46f, 0.56f, 0.66f, 0.9f };
        foreach (var k in Kaslar)
        {
            var b = bag.FirstOrDefault(x => x.propertyName == k);
            var e = b.propertyName == k ? AnimationUtility.GetEditorCurve(klip, b) : null;
            sb.AppendLine($"egri {k,-24}: " + (e == null ? "YOK" : string.Join("  ", anlar.Select(t => e.Evaluate(t).ToString("F3")))));
        }

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/copzombie_l_actisdato.prefab");
        var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
        var an = z.GetComponent<Animator>();
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        an.applyRootMotion = false;
        var ajan0 = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (ajan0 != null) ajan0.enabled = false;
        var hph = new HumanPoseHandler(an.avatar, z.transform);
        var poz = new HumanPose();
        var adlar = HumanTrait.MuscleName;
        foreach (float t in anlar)
        {
            an.Rebind();
            an.Play("Saldiri", 0, t / klip.length);
            an.Update(0f);
            var bilgi = an.GetCurrentAnimatorStateInfo(0);
            hph.GetHumanPose(ref poz);
            sb.Append($"t={t:F2} durum={(bilgi.IsName("Saldiri") ? "Saldiri" : bilgi.shortNameHash.ToString())} nt={bilgi.normalizedTime:F3} |");
            foreach (var k in Kaslar.Where(x => !x.StartsWith("Root")))
            {
                int i = System.Array.IndexOf(adlar, k);
                sb.Append($" {k}={(i >= 0 ? poz.muscles[i].ToString("F3") : "?")}");
            }
            sb.AppendLine($" bodyPos={poz.bodyPosition:F3}");
            var ust = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var alt = an.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var el = an.GetBoneTransform(HumanBodyBones.LeftHand);
            var sagEl = an.GetBoneTransform(HumanBodyBones.RightHand);
            var bas = an.GetBoneTransform(HumanBodyBones.Head);
            var kalca = an.GetBoneTransform(HumanBodyBones.Hips);
            var omuz = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            var t0 = z.transform;
            sb.AppendLine($"     (yerel, +z ileri) sol el {t0.InverseTransformPoint(el.position):F2}  sag el {t0.InverseTransformPoint(sagEl.position):F2}  sol omuz {t0.InverseTransformPoint(omuz.position):F2}  bas {t0.InverseTransformPoint(bas.position):F2}  kalca {t0.InverseTransformPoint(kalca.position):F2}  ileri {t0.forward:F2}");
        }
        File.WriteAllText(Path.Combine(cikti, "kas_olcum.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }
}
