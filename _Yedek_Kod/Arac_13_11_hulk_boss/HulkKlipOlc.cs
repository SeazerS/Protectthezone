using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): Hulk uzerinde saldiri kliplerini olc - kalca kaymasi / yuksekligi, ellerin en alt ani, uzunluk, olaylar
public static class HulkKlipOlc
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Run()
    {
        var sb = new StringBuilder();
        try
        {
            var kalip = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(kalip);
            var an = go.GetComponent<Animator>();
            sb.AppendLine($"hulk olcek {go.transform.localScale}, avatar {an.avatar?.name}, insansi {an.isHuman}");
            string[] yollar = { "Assets/Animasyon/Enemy_Animation/Mutant Jump Attack.fbx", "Assets/Animasyon/Ortak/Zombi_Vurus.anim", "Assets/Animasyon/Enemy_Animation/Zombie Attack.fbx" };
            foreach (var y in yollar)
            {
                var klip = AssetDatabase.LoadAllAssetsAtPath(y).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (klip == null) { sb.AppendLine("klip yok " + y); continue; }
                sb.AppendLine($"== {y}: {klip.name} {klip.length:F2} sn, kare {klip.frameRate}, dongu {klip.isLooping}, olay {string.Join(",", AnimationUtility.GetAnimationEvents(klip).Select(e => e.functionName + "@" + e.time.ToString("F2", C)))}, insansi {klip.humanMotion}");
                Transform kalca = an.GetBoneTransform(HumanBodyBones.Hips), sol = an.GetBoneTransform(HumanBodyBones.LeftHand), sag = an.GetBoneTransform(HumanBodyBones.RightHand), bas = an.GetBoneTransform(HumanBodyBones.Head);
                AnimationMode.StartAnimationMode();
                Vector3 k0 = Vector3.zero; float enAlt = 9f, enAltT = 0f, enYuksekKalca = -9f;
                var satir = new StringBuilder("   t: kalca(x,y,z) / el ort y / bas y\n");
                int n = Mathf.CeilToInt(klip.length * 30f);
                for (int i = 0; i <= n; i++)
                {
                    float t = Mathf.Min(klip.length, i / 30f);
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(go, klip, t);
                    AnimationMode.EndSampling();
                    Vector3 k = go.transform.InverseTransformPoint(kalca.position);
                    if (i == 0) k0 = k;
                    float el = (go.transform.InverseTransformPoint(sol.position).y + go.transform.InverseTransformPoint(sag.position).y) * 0.5f;
                    if (el < enAlt) { enAlt = el; enAltT = t; }
                    enYuksekKalca = Mathf.Max(enYuksekKalca, k.y);
                    if (i % 3 == 0) satir.AppendLine($"   {t:F2}: ({(k.x - k0.x):F2},{k.y:F2},{(k.z - k0.z):F2}) / {el:F2} / {go.transform.InverseTransformPoint(bas.position).y:F2}");
                }
                AnimationMode.StopAnimationMode();
                sb.AppendLine($"   ellerin en alti {enAlt:F2} @ {enAltT:F2} sn, kalca en yuksek {enYuksekKalca:F2}");
                sb.Append(satir);
            }
            Object.DestroyImmediate(go);
            File.WriteAllText("X:/hulk/klip_olcum.txt", sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText("X:/hulk/klip_olcum.txt", e + "\n" + sb); EditorApplication.Exit(2); }
    }
}
