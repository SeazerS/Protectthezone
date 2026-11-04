using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, edit modu): her silahin govde dugumu uzayinda (ham ag uzayi) el / namlu noktalari, parca dugumlerinin
// govdeye gore matrisleri ve ham aglar OBJ. Yeni modeller bu uzayda uretilecek. -so2Out <klasor>
public static class SilahOlcum2
{
    // prefab, govde dugumu yolu (kok altinda), parca dugumleri
    static readonly (string prefab, string govde, string[] parcalar)[] Silahlar =
    {
        ("FPS-AK47", "Silah/AK-47/pCube30", new[] { "Silah/AK-47", "Silah/AK-47/pCube31", "Silah/AK-47/KovanPoint", "Silah/AK-47/AKAtesMuzzleEfekt" }),
        ("Magnum", "Silah/gun_complete_v2/mainbody", new[] { "Silah/gun_complete_v2", "Silah/gun_complete_v2/group5", "Silah/gun_complete_v2/group5/chamber", "Silah/gun_complete_v2/group5/popper", "Silah/gun_complete_v2/group5/slide_open", "Silah/gun_complete_v2/hammer", "Silah/gun_complete_v2/handle", "Silah/gun_complete_v2/trigger", "Silah/gun_complete_v2/barel", "Silah/gun_complete_v2/nuts", "Silah/gun_complete_v2/aim_front", "Silah/gun_complete_v2/aim_back", "Silah/gun_complete_v2/button", "Silah/gun_complete_v2/flute", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan2", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan3", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan4", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan5", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan6", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan7", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan8", "Silah/gun_complete_v2/group5/popper/Magnum_Bos_Kovan9", "Silah/gun_complete_v2/MagnumAtesMuzzleEfekt " }),
        ("Sniper", "Silah/springfield/rifle.003", new[] { "Silah/springfield", "Silah/springfield/bolt", "Silah/springfield/scope", "Silah/springfield/Mermi", "Silah/springfield/Sniper_Bos_Kovan", "Silah/springfield/AKAtesMuzzleEfekt" }),
        ("Pompalı", "Pompalı/model/handle_low", new[] { "Pompalı", "Pompalı/model", "Pompalı/model/barrel_low", "Pompalı/model/barrel_low/Cylinder (1)", "Pompalı/model/barrel_low/Cylinder (2)", "Pompalı/model/PompalıAtesMuzzleEfekt " }),
    };
    static readonly StringBuilder sb = new StringBuilder();
    static string cikti;
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static string F(float f) => f.ToString("F6", C);
    static string V(Vector3 v) => "[" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + "]";
    static string M(Matrix4x4 m) { var l = new List<string>(); for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) l.Add(F(m[r, c])); return "[" + string.Join(", ", l) + "]"; }

    public static void Run()
    {
        cikti = Arg("-so2Out") ?? "X:/silah/olcum3";
        Directory.CreateDirectory(cikti);
        try
        {
            sb.AppendLine("{");
            bool ilk = true;
            foreach (var s in Silahlar)
            {
                if (!ilk) sb.AppendLine(",");
                ilk = false;
                Olc(s.prefab, s.govde, s.parcalar);
            }
            sb.AppendLine("}");
            File.WriteAllText(Path.Combine(cikti, "cerceve.json"), sb.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString() + "\n" + sb, Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static Transform Bul(Transform kok, string yol)
    {
        var t = kok.Find(yol);
        if (t == null)
        {
            // bosluklu / ozel adlar
            string[] p = yol.Split('/');
            t = kok;
            foreach (string ad in p)
            {
                Transform c = null;
                foreach (Transform x in t) if (x.name.Trim() == ad.Trim()) { c = x; break; }
                if (c == null) return null;
                t = c;
            }
        }
        return t;
    }

    static void Olc(string prefabAd, string govdeYolu, string[] parcalar)
    {
        string yol = "Assets/Prefab/Weapons/" + prefabAd + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.SetActive(true);
        inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
        Transform govde = Bul(inst.transform, govdeYolu);
        if (govde == null) throw new Exception("govde yok " + prefabAd + " " + govdeYolu);
        // bind pozu: animator kapali, prefab hali
        Matrix4x4 dunyadanGovde = govde.worldToLocalMatrix;
        sb.AppendLine("\"" + prefabAd + "\": {");
        sb.AppendLine("  \"govde\": \"" + govdeYolu + "\",");
        sb.AppendLine("  \"govdeKokeGore\": " + M(inst.transform.worldToLocalMatrix * govde.localToWorldMatrix) + ",");
        // eller ve parmaklar govde uzayinda
        var kemikler = inst.GetComponentsInChildren<Transform>(true).ToList();
        sb.AppendLine("  \"kemikler\": {");
        bool ilk = true;
        foreach (string e in new[] { "hand_l", "hand_r", "index_01_l", "index_02_l", "index_03_l", "index_01_r", "index_02_r", "index_03_r", "thumb_01_r", "thumb_03_r", "thumb_03_l", "middle_01_r", "middle_03_r", "middle_03_l", "pinky_03_r", "pinky_03_l", "ring_03_r", "lowerarm_l", "lowerarm_r" })
        {
            var t = kemikler.FirstOrDefault(x => x.name == e);
            if (t == null) continue;
            if (!ilk) sb.AppendLine(",");
            ilk = false;
            sb.Append("    \"" + e + "\": {\"p\": " + V(dunyadanGovde.MultiplyPoint3x4(t.position)) + ", \"ileri\": " + V(dunyadanGovde.MultiplyVector(t.forward).normalized) + ", \"yukari\": " + V(dunyadanGovde.MultiplyVector(t.up).normalized) + ", \"sag\": " + V(dunyadanGovde.MultiplyVector(t.right).normalized) + "}");
        }
        sb.AppendLine("\n  },");
        // kamera / kok ekseni govde uzayinda: oyuncunun ileri / yukari yonu
        sb.AppendLine("  \"kokIleri\": " + V(dunyadanGovde.MultiplyVector(inst.transform.forward).normalized) + ",");
        sb.AppendLine("  \"kokYukari\": " + V(dunyadanGovde.MultiplyVector(inst.transform.up).normalized) + ",");
        sb.AppendLine("  \"kokSag\": " + V(dunyadanGovde.MultiplyVector(inst.transform.right).normalized) + ",");
        sb.AppendLine("  \"kokKonum\": " + V(dunyadanGovde.MultiplyPoint3x4(inst.transform.position)) + ",");
        var st = inst.GetComponent<SilahTemel>();
        if (st != null && st.AtesParticle != null) sb.AppendLine("  \"namluEfekti\": " + V(dunyadanGovde.MultiplyPoint3x4(st.AtesParticle.transform.position)) + ",");
        // parcalar: govdeye gore matris, ham ag sinirlari; OBJ govde uzayinda ve ham
        sb.AppendLine("  \"parcalar\": {");
        ilk = true;
        var hepsi = new List<string> { govdeYolu };
        hepsi.AddRange(parcalar);
        foreach (string py in hepsi)
        {
            var t = Bul(inst.transform, py);
            if (t == null) { Debug.LogWarning("parca yok: " + py); continue; }
            if (!ilk) sb.AppendLine(",");
            ilk = false;
            Matrix4x4 govdeyeGore = dunyadanGovde * t.localToWorldMatrix;
            var mf = t.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            sb.Append("    \"" + py.Trim() + "\": {\"govdeyeGore\": " + M(govdeyeGore) + ", \"lp\": " + V(t.localPosition) + ", \"lr\": " + V(t.localEulerAngles) + ", \"ls\": " + V(t.localScale));
            if (m != null)
            {
                sb.Append(", \"agMin\": " + V(m.bounds.min) + ", \"agMax\": " + V(m.bounds.max) + ", \"v\": " + m.vertexCount);
                // govde uzayinda OBJ
                string dosya = prefabAd + "__" + t.name.Trim().Replace(' ', '_').Replace('(', '_').Replace(')', '_') + ".obj";
                var o = new StringBuilder();
                foreach (var v in m.vertices) { var p = govdeyeGore.MultiplyPoint3x4(v); o.AppendLine("v " + F(p.x) + " " + F(p.y) + " " + F(p.z)); }
                var tr = m.triangles;
                for (int i = 0; i + 2 < tr.Length; i += 3) o.AppendLine("f " + (tr[i] + 1) + " " + (tr[i + 1] + 1) + " " + (tr[i + 2] + 1));
                File.WriteAllText(Path.Combine(cikti, dosya), o.ToString());
                sb.Append(", \"obj\": \"" + dosya + "\"");
            }
            var r = t.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null) sb.Append(", \"mat\": \"" + r.sharedMaterial.name + "\"");
            sb.Append("}");
        }
        sb.AppendLine("\n  }");
        sb.Append("}");
        Object.DestroyImmediate(inst);
    }
}
