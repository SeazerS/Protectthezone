using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): 10.12 ZeminOturtma'nin oran kurali (bilek = 0.085 L, parmak = 0.025 L; parmaksiz bilek 0.12 L) her zombi
// modelinin GERCEK tabanina gore: prefab kendi kayitli pozunda (ayak duz), baskin kemigi ayak / parmak olan derinin en alt noktasi. -atOut
public static class AyakTabaniOlcum
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public static void Run()
    {
        var x = Environment.GetCommandLineArgs();
        int a = Array.IndexOf(x, "-atOut");
        string cikti = a >= 0 && a + 1 < x.Length ? x[a + 1] : "E:/ptz_out/p10_12b/ayak_tabani";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        try
        {
            var prefablar = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefab/Zombies" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null && p.GetComponent<Dusman>() != null).OrderBy(p => p.name).ToList();
            foreach (var pf in prefablar)
            {
                var z = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                z.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var an = z.GetComponentInChildren<Animator>();
                bool insansi = an != null && an.isHuman;
                Transform Bul(string ad) => z.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == ad);
                Transform K(HumanBodyBones b, string ad) => insansi ? an.GetBoneTransform(b) : Bul(ad);
                Transform uyluk = K(HumanBodyBones.LeftUpperLeg, "Thigh.L"), diz = K(HumanBodyBones.LeftLowerLeg, "Shin.L");
                Transform[] ayak = { K(HumanBodyBones.LeftFoot, "Foot.L"), K(HumanBodyBones.RightFoot, "Foot.R") };
                Transform[] parmak = insansi ? new[] { an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) } : new Transform[2];
                if (uyluk == null || diz == null || ayak[0] == null) { sb.AppendLine($"{pf.name}: kemik yok"); Object.DestroyImmediate(z); continue; }
                float L = Vector3.Distance(uyluk.position, diz.position) + Vector3.Distance(diz.position, ayak[0].position);
                bool parmakVar = parmak[0] != null && parmak[1] != null;
                float oranBilek = (parmakVar ? 0.085f : 0.12f) * L, oranParmak = 0.025f * L;
                // ayak derisinin en alti (iki ayak)
                var gercekBilek = new List<float>(); var gercekParmak = new List<float>();
                for (int s = 0; s < 2; s++)
                {
                    float enAlt = float.MaxValue;
                    foreach (var smr in z.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var m = new Mesh();
                        smr.BakeMesh(m, false);
                        var mt = smr.transform.localToWorldMatrix;
                        var v = m.vertices; var bw = smr.sharedMesh.boneWeights;
                        for (int i = 0; i < v.Length && i < bw.Length; i++)
                        {
                            var b = smr.bones[bw[i].boneIndex0];
                            if (b == null || !(b == ayak[s] || b.IsChildOf(ayak[s]))) continue;
                            enAlt = Mathf.Min(enAlt, mt.MultiplyPoint3x4(v[i]).y);
                        }
                        Object.DestroyImmediate(m);
                    }
                    if (enAlt == float.MaxValue) continue;
                    gercekBilek.Add(ayak[s].position.y - enAlt);
                    if (parmak[s] != null) gercekParmak.Add(parmak[s].position.y - enAlt);
                }
                float gb = gercekBilek.Count > 0 ? gercekBilek.Average() : float.NaN, gp = gercekParmak.Count > 0 ? gercekParmak.Average() : float.NaN;
                sb.AppendLine(string.Format(IC, "{0}: olcek {1:F2}, insansi {2}, L {3:F3} m; oran bilek {4:F1} cm / gercek {5:F1} cm (fark {6:F1}); oran parmak {7:F1} cm / gercek {8:F1} cm (fark {9:F1})",
                    pf.name, pf.transform.localScale.y, insansi, L, oranBilek * 100f, gb * 100f, (oranBilek - gb) * 100f, oranParmak * 100f, gp * 100f, (oranParmak - gp) * 100f));
                Object.DestroyImmediate(z);
            }
        }
        catch (Exception e) { sb.AppendLine("ISTISNA " + e); }
        sb.AppendLine("BITTI hata=0");
        File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }
}
