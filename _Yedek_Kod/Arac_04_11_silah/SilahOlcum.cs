using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, edit modu): silah prefablarinin yapisi - Silah altindaki parcalar, el kemikleri (Silah uzayinda), klip baglantilari,
// eski silah aglari OBJ olarak (Silah uzayinda). -soOut <klasor>
public static class SilahOlcum
{
    static readonly string[] Prefablar = { "FPS-AK47", "Magnum", "Sniper", "Pompalı" };
    static readonly StringBuilder sb = new StringBuilder();
    static string cikti;
    static readonly System.Globalization.CultureInfo C = System.Globalization.CultureInfo.InvariantCulture;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static string V(Vector3 v) => $"({v.x.ToString("F4", C)}, {v.y.ToString("F4", C)}, {v.z.ToString("F4", C)})";

    public static void Run()
    {
        cikti = Arg("-soOut") ?? "X:/silah/olcum";
        Directory.CreateDirectory(cikti);
        try
        {
            foreach (string ad in Prefablar) Olc(ad);
            File.WriteAllText(Path.Combine(cikti, "olcum.txt"), sb.ToString(), Encoding.UTF8);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            sb.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(cikti, "olcum.txt"), sb.ToString(), Encoding.UTF8);
            EditorApplication.Exit(2);
        }
    }

    static string Yol(Transform t, Transform kok)
    {
        var p = new List<string>();
        while (t != null && t != kok) { p.Add(t.name); t = t.parent; }
        p.Reverse();
        return string.Join("/", p);
    }

    static void Olc(string ad)
    {
        string yol = "Assets/Prefab/Weapons/" + ad + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        inst.SetActive(true);
        inst.transform.position = Vector3.zero;
        inst.transform.rotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;
        sb.AppendLine("################ " + ad + "  kok localPos " + V(prefab.transform.localPosition) + " rot " + V(prefab.transform.localEulerAngles) + " olcek " + V(prefab.transform.localScale));
        Transform silah = inst.transform.Find("Silah");
        if (silah == null) { sb.AppendLine("Silah yok!"); Object.DestroyImmediate(inst); return; }
        sb.AppendLine("Silah localPos " + V(silah.localPosition) + " localRot " + V(silah.localEulerAngles) + " olcek " + V(silah.localScale));

        // Silah altindaki hiyerarsi ve renderer'lar
        sb.AppendLine("-- Silah alti:");
        foreach (Transform t in silah.GetComponentsInChildren<Transform>(true))
        {
            if (t == silah) continue;
            string satir = "   " + Yol(t, silah) + "  lp" + V(t.localPosition) + " lr" + V(t.localEulerAngles) + " ls" + V(t.localScale);
            var mf = t.GetComponent<MeshFilter>();
            var smr = t.GetComponent<SkinnedMeshRenderer>();
            Mesh m = mf != null ? mf.sharedMesh : smr != null ? smr.sharedMesh : null;
            var r = t.GetComponent<Renderer>();
            if (m != null)
            {
                // Silah uzayinda sinir kutusu
                Matrix4x4 M = silah.worldToLocalMatrix * t.localToWorldMatrix;
                Bounds b = new Bounds(M.MultiplyPoint3x4(m.vertices[0]), Vector3.zero);
                foreach (var v in m.vertices) b.Encapsulate(M.MultiplyPoint3x4(v));
                satir += $"  MESH {m.name} v{m.vertexCount} t{m.triangles.Length / 3} subMesh {m.subMeshCount} sinir(Silah) min{V(b.min)} max{V(b.max)}";
                ObjYaz(ad, t, m, M);
            }
            if (r != null)
            {
                satir += "  MAT [" + string.Join(", ", r.sharedMaterials.Select(mt => mt == null ? "null" : mt.name + ":" + (mt.shader != null ? mt.shader.name : "?") + (mt.mainTexture != null ? " tex " + mt.mainTexture.name + " " + mt.mainTexture.width + "x" + mt.mainTexture.height : " texYok"))) + "]";
                satir += " aktif " + r.enabled + "/" + t.gameObject.activeInHierarchy;
            }
            sb.AppendLine(satir);
        }

        // kol agi ve kemikler
        var smrKol = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s => !s.transform.IsChildOf(silah));
        if (smrKol != null)
        {
            sb.AppendLine($"-- kol agi {smrKol.name}: mesh {smrKol.sharedMesh.name} v{smrKol.sharedMesh.vertexCount}, kemik {smrKol.bones.Length}, mat [{string.Join(", ", smrKol.sharedMaterials.Select(mt => mt == null ? "null" : mt.name + ":" + (mt.shader != null ? mt.shader.name : "?") + (mt.mainTexture != null ? " tex " + mt.mainTexture.name : "")))}]");
        }
        var kemikler = inst.GetComponentsInChildren<Transform>(true).Where(t => !t.IsChildOf(silah) && t != inst.transform).ToList();
        sb.AppendLine("-- kemik sayisi " + kemikler.Count + ": " + string.Join(" ", kemikler.Select(k => k.name)));

        // animator ve klipler
        var an = inst.GetComponent<Animator>();
        var rac = an != null ? an.runtimeAnimatorController : null;
        var klipler = rac != null ? rac.animationClips.Distinct().ToList() : new List<AnimationClip>();
        sb.AppendLine("-- animator: " + (rac != null ? rac.name : "yok") + ", klipler " + klipler.Count + ", applyRootMotion " + (an != null && an.applyRootMotion));
        var ac = rac as UnityEditor.Animations.AnimatorController;
        if (ac != null)
        {
            foreach (var layer in ac.layers)
            {
                sb.AppendLine("   katman " + layer.name + ": varsayilan " + (layer.stateMachine.defaultState != null ? layer.stateMachine.defaultState.name : "?"));
                foreach (var st in layer.stateMachine.states) sb.AppendLine($"     durum {st.state.name}: klip {(st.state.motion != null ? st.state.motion.name : "yok")} hiz {st.state.speed}");
            }
            foreach (var p in ac.parameters) sb.AppendLine("   parametre " + p.name + " " + p.type);
        }
        foreach (var k in klipler)
        {
            var yollar = AnimationUtility.GetCurveBindings(k).Select(b => b.path + " [" + b.type.Name + "]").Distinct().ToList();
            sb.AppendLine($"   klip {k.name}: {k.length:F2} sn, loop {k.isLooping}, event [{string.Join(", ", k.events.Select(e => e.functionName + "@" + e.time.ToString("F2", C)))}], yollar: {string.Join(" | ", yollar)}");
        }

        // el kemikleri: baglama pozu ve varsayilan durum (idle) 0. kare
        string[] eller = { "hand_l", "hand_r", "index_01_l", "index_03_l", "index_03_r", "index_01_r", "thumb_03_r", "thumb_03_l", "middle_03_r", "lowerarm_l", "lowerarm_r", "upperarm_l", "upperarm_r" };
        void Eller(string etiket)
        {
            sb.AppendLine("-- eller (" + etiket + "), Silah uzayinda:");
            foreach (string e in eller)
            {
                var t = kemikler.FirstOrDefault(x => x.name == e) ?? kemikler.FirstOrDefault(x => x.name.StartsWith(e));
                if (t == null) { sb.AppendLine("   " + e + " yok"); continue; }
                Vector3 p = silah.InverseTransformPoint(t.position);
                Vector3 ileri = silah.InverseTransformDirection(t.forward), yukari = silah.InverseTransformDirection(t.up);
                sb.AppendLine($"   {t.name,-14} {V(p)}  ileri{V(ileri)} yukari{V(yukari)}");
            }
            sb.AppendLine("   Silah dunya pos " + V(silah.position) + " rot " + V(silah.eulerAngles));
            var ates = inst.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault();
            if (ates != null) sb.AppendLine("   ilk particle " + Yol(ates.transform, inst.transform) + " Silah uzayinda " + V(silah.InverseTransformPoint(ates.transform.position)) + " ileri " + V(silah.InverseTransformDirection(ates.transform.forward)));
        }
        Eller("baglama pozu");
        if (an != null && ac != null)
        {
            an.enabled = true;
            foreach (var layer in ac.layers)
            {
                var st = layer.stateMachine.defaultState;
                if (st == null || st.motion == null) continue;
                an.Play(st.name, 0, 0f);
                an.Update(0f);
                an.Update(0.01f);
                Eller("idle: " + st.name);
                break;
            }
            // ates ve sarjor kliplerinde orta kare: Silah'in hareketi
            foreach (var k in klipler)
            {
                string n = k.name.ToLowerInvariant();
                if (!(n.Contains("ates") || n.Contains("fire") || n.Contains("shoot") || n.Contains("reload") || n.Contains("sarjor") || n.Contains("doldur"))) continue;
                foreach (float f in new[] { 0f, 0.25f, 0.5f, 0.75f })
                {
                    k.SampleAnimation(inst, k.length * f);
                    var hl = kemikler.FirstOrDefault(x => x.name == "hand_l"); var hr = kemikler.FirstOrDefault(x => x.name == "hand_r");
                    sb.AppendLine($"   klip {k.name} @{f:F2}: Silah lp{V(silah.localPosition)} lr{V(silah.localEulerAngles)} | hand_l {(hl != null ? V(silah.InverseTransformPoint(hl.position)) : "-")} hand_r {(hr != null ? V(silah.InverseTransformPoint(hr.position)) : "-")}");
                }
            }
        }
        // bilesen alanlari
        var st2 = inst.GetComponent<SilahTemel>();
        if (st2 != null)
        {
            sb.AppendLine($"-- SilahTemel: AtesParticle {(st2.AtesParticle != null ? Yol(st2.AtesParticle.transform, inst.transform) + " @" + V(silah.InverseTransformPoint(st2.AtesParticle.transform.position)) : "yok")}, kovan {(st2.Olu_Kovan_Point != null ? Yol(st2.Olu_Kovan_Point.transform, inst.transform) + " @" + V(silah.InverseTransformPoint(st2.Olu_Kovan_Point.transform.position)) : "yok")}, kovanPrefab {(st2.Olu_Kovan_Prefab != null ? st2.Olu_Kovan_Prefab.name : "yok")}, menzil {st2.menzil}, Animatorum {(st2.Animatorum != null ? st2.Animatorum.name : "yok")}");
            foreach (var f in st2.GetType().GetFields())
            {
                if (f.FieldType == typeof(GameObject) || f.FieldType == typeof(Transform))
                {
                    var v = f.GetValue(st2) as Object;
                    if (v != null) sb.AppendLine($"   alan {f.Name} = {v.name}");
                }
            }
        }
        Object.DestroyImmediate(inst);
    }

    // eski silah agini OBJ olarak yaz (Silah uzayinda) - yeni modelin oturacagi yeri bilmek icin
    static void ObjYaz(string silahAd, Transform t, Mesh m, Matrix4x4 M)
    {
        string dosya = Path.Combine(cikti, silahAd + "_" + t.name.Replace(' ', '_') + ".obj");
        var o = new StringBuilder();
        var vs = m.vertices;
        foreach (var v in vs) { var p = M.MultiplyPoint3x4(v); o.AppendLine("v " + p.x.ToString("F5", C) + " " + p.y.ToString("F5", C) + " " + p.z.ToString("F5", C)); }
        for (int s = 0; s < m.subMeshCount; s++)
        {
            o.AppendLine("g sub" + s);
            var tr = m.GetTriangles(s);
            for (int i = 0; i + 2 < tr.Length; i += 3) o.AppendLine("f " + (tr[i] + 1) + " " + (tr[i + 1] + 1) + " " + (tr[i + 2] + 1));
        }
        File.WriteAllText(dosya, o.ToString());
    }
}
