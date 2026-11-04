using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, edit modu): hareketli parcalarin klip boyunca kok uzayindaki konum / donusu (pivot ve yol bilgisi). -so3Out <klasor>
public static class SilahOlcum3
{
    static readonly (string prefab, string[] parcalar)[] Silahlar =
    {
        ("FPS-AK47", new[] { "Silah/AK-47", "Silah/AK-47/pCube30", "Silah/AK-47/pCube31" }),
        ("Magnum", new[] { "Silah/gun_complete_v2", "Silah/gun_complete_v2/group5", "Silah/gun_complete_v2/group5/popper", "Silah/gun_complete_v2/hammer", "Silah/gun_complete_v2/group5/chamber" }),
        ("Sniper", new[] { "Silah/springfield", "Silah/springfield/bolt", "Silah/springfield/Mermi", "Silah/springfield/Sniper_Bos_Kovan" }),
        ("Pompalı", new[] { "Pompalı", "Pompalı/model", "Pompalı/model/barrel_low", "Pompalı/model/barrel_low/Cylinder (1)" }),
    };
    static readonly StringBuilder sb = new StringBuilder();
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static string V(Vector3 v) => $"({v.x.ToString("F4", C)}, {v.y.ToString("F4", C)}, {v.z.ToString("F4", C)})";

    static Transform Bul(Transform kok, string yol)
    {
        Transform t = kok;
        foreach (string ad in yol.Split('/'))
        {
            Transform c = null;
            foreach (Transform x in t) if (x.name.Trim() == ad.Trim()) { c = x; break; }
            if (c == null) return null;
            t = c;
        }
        return t;
    }

    public static void Run()
    {
        string cikti = Arg("-so3Out") ?? "X:/silah/olcum4";
        Directory.CreateDirectory(cikti);
        try
        {
            foreach (var s in Silahlar)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Weapons/" + s.prefab + ".prefab");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.SetActive(true);
                inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
                sb.AppendLine("######## " + s.prefab);
                var an = inst.GetComponent<Animator>();
                var ac = an != null ? an.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
                var dugumler = s.parcalar.Select(p => (p, Bul(inst.transform, p))).ToList();
                var kemikler = inst.GetComponentsInChildren<Transform>(true).ToList();
                Transform hr = kemikler.FirstOrDefault(x => x.name == "hand_r"), hl = kemikler.FirstOrDefault(x => x.name == "hand_l");
                // dugum orijinleri ve eksenleri (kok uzayi), baglama pozunda
                foreach (var (p, t) in dugumler)
                {
                    if (t == null) { sb.AppendLine("  yok: " + p); continue; }
                    sb.AppendLine($"  dugum {p}: orijin {V(t.position)}  X {V(t.right)} Y {V(t.up)} Z {V(t.forward)}  lossyScale {V(t.lossyScale)}");
                }
                if (ac != null)
                {
                    foreach (var k in ac.animationClips.Distinct())
                    {
                        string n = k.name.ToLowerInvariant();
                        if (!(n.Contains("ates") || n.Contains("mermi") || n.Contains("nisan"))) continue;
                        sb.AppendLine("  klip " + k.name + " " + k.length.ToString("F2", C) + " sn");
                        int adim = n.Contains("mermi") ? 16 : 8;
                        for (int i = 0; i <= adim; i++)
                        {
                            float t = k.length * i / adim;
                            k.SampleAnimation(inst, t);
                            var satir = new StringBuilder($"    t {t,5:F2}:");
                            foreach (var (p, tr) in dugumler)
                            {
                                if (tr == null) continue;
                                satir.Append($"  {p.Split('/').Last()} lp{V(tr.localPosition)} lr{V(tr.localEulerAngles)}" + (tr.gameObject.activeSelf ? "" : " KAPALI"));
                            }
                            if (hr != null) satir.Append("  hand_r " + V(hr.position));
                            if (hl != null) satir.Append("  hand_l " + V(hl.position));
                            sb.AppendLine(satir.ToString());
                        }
                    }
                }
                Object.DestroyImmediate(inst);
            }
            File.WriteAllText(Path.Combine(cikti, "hareket.txt"), sb.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e + "\n" + sb, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }
}
