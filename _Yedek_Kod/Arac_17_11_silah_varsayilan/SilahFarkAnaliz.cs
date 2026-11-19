using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// GECICI (sadece kopyada): 04.11 oncesi silah prefablari (varsayilan model) ile guncel prefablari dugum yoluna gore karsilastirir.
// eski prefablar kopyada Assets/Prefab/Weapons/_Eski/<ad>.prefab olarak durur. -sfOut <dosya>
public static class SilahFarkAnaliz
{
    static readonly StringBuilder sb = new StringBuilder();
    static void L(string s) { sb.AppendLine(s); }

    static string Yol(Transform t, Transform kok)
    {
        var l = new List<string>();
        for (var x = t; x != null && x != kok; x = x.parent) l.Add(x.name);
        l.Reverse();
        return string.Join("/", l);
    }

    static Dictionary<string, Transform> Harita(GameObject kok)
    {
        var d = new Dictionary<string, Transform>();
        foreach (var t in kok.GetComponentsInChildren<Transform>(true))
        {
            string y = Yol(t, kok.transform);
            int n = 1; string k = y;
            while (d.ContainsKey(k)) k = y + "#" + (++n);
            d[k] = t;
        }
        return d;
    }

    static string MeshAd(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        var sk = t.GetComponent<SkinnedMeshRenderer>();
        string m = mf != null ? (mf.sharedMesh != null ? mf.sharedMesh.name : "(bos)") : sk != null ? "skin:" + (sk.sharedMesh != null ? sk.sharedMesh.name : "?") : "-";
        var mr = t.GetComponent<MeshRenderer>();
        string mat = mr != null ? string.Join(",", mr.sharedMaterials.Select(x => x != null ? x.name : "null")) : sk != null ? string.Join(",", sk.sharedMaterials.Select(x => x != null ? x.name : "null")) : "-";
        return $"{m} | {mat}{(mr != null ? " | enabled " + mr.enabled + " golge " + mr.shadowCastingMode : "")}";
    }

    public static void Run()
    {
        string cikti = Environment.GetCommandLineArgs().SkipWhile(x => x != "-sfOut").Skip(1).FirstOrDefault() ?? "E:/ptz_out/silahfark.txt";
        try
        {
            foreach (string ad in new[] { "FPS-AK47", "Magnum", "Sniper", "Pompalı" })
            {
                var eski = PrefabUtility.LoadPrefabContents("Assets/Prefab/Weapons/_Eski/" + ad + ".prefab");
                var yeni = PrefabUtility.LoadPrefabContents("Assets/Prefab/Weapons/" + ad + ".prefab");
                var he = Harita(eski); var hy = Harita(yeni);
                L($"==================== {ad}: dugum eski {he.Count} yeni {hy.Count}");
                foreach (var k in hy.Keys.Where(k => !he.ContainsKey(k))) L($"  SADECE YENIDE: {k}  [{string.Join(",", hy[k].GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "null"))}]  {MeshAd(hy[k])}");
                foreach (var k in he.Keys.Where(k => !hy.ContainsKey(k))) L($"  SADECE ESKIDE: {k}  [{string.Join(",", he[k].GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "null"))}]  {MeshAd(he[k])}");
                int ayniMesh = 0, farkMesh = 0, farkTr = 0;
                foreach (var k in he.Keys.Where(k => hy.ContainsKey(k)))
                {
                    var a = he[k]; var b = hy[k];
                    string ma = MeshAd(a), mb = MeshAd(b);
                    if (ma != mb) { farkMesh++; L($"  MESH FARKI {k}:\n      eski {ma}\n      yeni {mb}"); } else ayniMesh++;
                    bool pos = (a.localPosition - b.localPosition).sqrMagnitude > 1e-10f, rot = Quaternion.Angle(a.localRotation, b.localRotation) > 0.01f, olc = (a.localScale - b.localScale).sqrMagnitude > 1e-10f;
                    if (pos || rot || olc) { farkTr++; L($"  TR FARKI {k}: {(pos ? "konum " + a.localPosition + "->" + b.localPosition + " " : "")}{(rot ? "donus " : "")}{(olc ? "olcek " + a.localScale + "->" + b.localScale : "")}"); }
                    string ca = string.Join(",", a.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "null")), cb = string.Join(",", b.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "null"));
                    if (ca != cb) L($"  BILESEN FARKI {k}: eski [{ca}] yeni [{cb}]");
                }
                L($"  ozet: ortak dugum mesh ayni {ayniMesh}, farkli {farkMesh}, transform farkli {farkTr}");
                PrefabUtility.UnloadPrefabContents(eski); PrefabUtility.UnloadPrefabContents(yeni);
            }
            File.WriteAllText(cikti, sb.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(cikti, sb + "\nHATA " + e, Encoding.UTF8); EditorApplication.Exit(2); }
    }
}
