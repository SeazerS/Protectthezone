using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Gelistirme araci: kapi/garaj kanatlarinin olculeri ve zombilerin ayakta boylari.
public static class KarantinaOlcu
{
    public static void Run()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "Olcu";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        foreach (var (kit, parcalar) in new[] {
            ("modular_factory_facade", new[] { "door_garage_double_01", "door_garage_door_01", "door_garage_centered_01", "door_recessed_large_01", "door_recessed_small_01", "door_centered_small_01" }),
            ("modular_urban_apartments_facade", new[] { "door_centered_large_01", "door_centered_small_01", "door_centered_small_02", "door_offset_small_01" }) })
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(KarantinaSahne.Kok + "/Modeller/" + kit + "/" + kit + ".fbx");
            foreach (var p in parcalar)
            {
                var mf = pf.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == p);
                if (mf == null) { sb.AppendLine($"{kit}/{p}: YOK"); continue; }
                var t = mf.transform;
                var m4 = Matrix4x4.TRS(Vector3.zero, t.rotation, t.lossyScale);
                Bounds b = mf.sharedMesh.bounds;
                Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var w = m4.MultiplyPoint3x4(c); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w);
                }
                sb.AppendLine($"{kit}/{p}: x {mn.x:F2}..{mx.x:F2} (genislik {mx.x - mn.x:F2}), y {mn.y:F2}..{mx.y:F2}");
            }
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        foreach (var yol in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var z = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(yol));
            z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var mb in z.GetComponents<MonoBehaviour>()) mb.enabled = false;
            var an = z.GetComponent<Animator>();
            var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
            float ajanBoy = ajan != null ? ajan.height * z.transform.lossyScale.y : 0f;
            if (ajan != null) ajan.enabled = false;
            float bas = 0f, ust = 0f;
            if (an != null && an.runtimeAnimatorController != null)
            {
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                an.Rebind(); an.Update(0f);
                var basK = an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
                if (basK != null) bas = basK.position.y;
                var m = new Mesh();
                foreach (var s in z.GetComponentsInChildren<SkinnedMeshRenderer>()) { s.BakeMesh(m, true); foreach (var v in m.vertices) ust = Mathf.Max(ust, s.transform.TransformPoint(v).y); }
            }
            sb.AppendLine($"{Path.GetFileNameWithoutExtension(yol)}: ajan boyu {ajanBoy:F2} m, yaricap {(ajan != null ? ajan.radius * z.transform.lossyScale.x : 0):F2}, bas kemigi {bas:F2} m, agin tepesi {ust:F2} m (ilk durum pozu)");
            Object.DestroyImmediate(z);
        }
        File.WriteAllText(Path.Combine(cikti, "olcu.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }
}
