using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 21.11 (kopya, duzenleme modu): BUTUN aracin / esyanin kokunu tabanina gore zemine oturtur (ilk deneme tekerlekleri tek tek tasimisti, geri alindi).
// Taban alti 3x3 ornekle olculur; zemin egimli / basamakliysa (fark > 12 cm) dokunmaz. Sahneyi kaydeder. -edOut <klasor>
public static class EsyaZeminDuzelt2
{
    static readonly (string sahne, string ad, float x, float z)[] Liste =
    {
        ("Assets/Scenes/SampleScene.unity", "Bus_2", 37.7f, 31.3f),
        ("Assets/Scenes/SampleScene.unity", "Taxi (2)", 55f, -49f),
        ("Assets/Scenes/SampleScene.unity", "ParkLamp (2)", -9.7f, -10.8f),
    };

    public static void Run()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-edOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : @"E:\ptz_out\zemin";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        string acik = null; UnityEngine.SceneManagement.Scene sahne = default;
        foreach (var e in Liste)
        {
            if (acik != e.sahne)
            {
                if (acik != null) EditorSceneManager.SaveScene(sahne);
                sahne = EditorSceneManager.OpenScene(e.sahne, OpenSceneMode.Single); acik = e.sahne;
                sb.AppendLine("=== " + e.sahne);
            }
            Transform kok = null; float enYakin = 8f; Bounds b = new Bounds();
            foreach (var t in Object.FindObjectsOfType<Transform>(false))
            {
                if (t.name != e.ad) continue;
                if (!Sinir(t, out Bounds tb)) continue;
                float d = Vector2.Distance(new Vector2(tb.center.x, tb.center.z), new Vector2(e.x, e.z));
                if (d < enYakin) { enYakin = d; kok = t; b = tb; }
            }
            if (kok == null) { sb.AppendLine($"{e.ad} ({e.x},{e.z}) BULUNAMADI"); continue; }
            float enYuksek = float.NegativeInfinity, enDusuk = float.PositiveInfinity; string zad = "-"; int bulunan = 0;
            for (int ix = 0; ix < 3; ix++)
                for (int iz = 0; iz < 3; iz++)
                {
                    float x = Mathf.Lerp(b.min.x, b.max.x, 0.15f + 0.35f * ix), z = Mathf.Lerp(b.min.z, b.max.z, 0.15f + 0.35f * iz);
                    float zy = float.NegativeInfinity; string ad = null;
                    foreach (var h in Physics.RaycastAll(new Vector3(x, b.max.y + 1f, z), Vector3.down, b.size.y + 15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (h.collider.transform == kok || h.collider.transform.IsChildOf(kok) || h.collider.attachedRigidbody != null) continue;
                        if (h.point.y > b.max.y - 0.02f) continue;
                        if (h.point.y > zy) { zy = h.point.y; ad = h.collider.name; }
                    }
                    if (ad == null) continue;
                    bulunan++;
                    if (zy > enYuksek) { enYuksek = zy; zad = ad; }
                    if (zy < enDusuk) enDusuk = zy;
                }
            if (bulunan < 5) { sb.AppendLine($"{e.ad}: altinda zemin bulunamadi ({bulunan}/9)"); continue; }
            float yayilim = enYuksek - enDusuk;
            if (yayilim > 0.12f) { sb.AppendLine($"{e.ad}: zemin basamakli / egimli (yayilim {yayilim:F2}, {enDusuk:F2}..{enYuksek:F2}), DOKUNULMADI"); continue; }
            float delta = enYuksek + 0.005f - b.min.y;
            if (Mathf.Abs(delta) < 0.04f) { sb.AppendLine($"{e.ad}: zaten oturuyor (fark {delta:F3})"); continue; }
            Undo.RecordObject(kok, "zemine otur");
            kok.position += Vector3.up * delta;
            EditorUtility.SetDirty(kok);
            sb.AppendLine($"{e.ad} ({kok.name}, {kok.GetComponentsInChildren<Renderer>().Length} parca) tasindi {delta:+0.00;-0.00} m: taban {b.min.y:F2} -> {b.min.y + delta:F2}, zemin {enYuksek:F2} ({zad}), yayilim {yayilim:F2}");
        }
        if (acik != null) EditorSceneManager.SaveScene(sahne);
        File.WriteAllText(Path.Combine(cikti, "esya_duzelt2.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }

    static bool Sinir(Transform kok, out Bounds b)
    {
        b = new Bounds(); bool var = false;
        foreach (var r in kok.GetComponentsInChildren<Renderer>(false))
        {
            if (r is ParticleSystemRenderer || !r.enabled) continue;
            if (!var) { b = r.bounds; var = true; } else b.Encapsulate(r.bounds);
        }
        return var;
    }
}
