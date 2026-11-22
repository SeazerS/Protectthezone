using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 21.11 (kopya): taramada bulunan batik / havada esyalari zemine oturtur, sahneyi kaydeder. -edOut <klasor>
public static class EsyaZeminDuzelt
{
    // sahne, renderer adi, yaklasik (x,z), tasinacak ust nesne kurali: "lod" = LODGroup'lu ata, "ad:xxx" = adi xxx ile baslayan ata, "" = kendisi
    static readonly (string sahne, string ad, float x, float z, string kok)[] Liste =
    {
        ("Assets/Scenes/KarantinaSokagi.unity", "FuzZombie", 6.6f, -37.0f, "lod"),
        ("Assets/Scenes/KarantinaSokagi.unity", "FuzZombie", 3.0f, 39.0f, "lod"),
        ("Assets/Scenes/SampleScene.unity", "Object015", -10.0f, -47.3f, ""),
        ("Assets/Scenes/SampleScene.unity", "Object022", 42.0f, 34.0f, ""),
        ("Assets/Scenes/SampleScene.unity", "Object021", 33.4f, 28.6f, ""),
        ("Assets/Scenes/SampleScene.unity", "Object005", 56.7f, -47.9f, ""),
        ("Assets/Scenes/SampleScene.unity", "Object017", 52.5f, -49.7f, ""),
        ("Assets/Scenes/SampleScene.unity", "Object015", 57.6f, -50.1f, ""),
        ("Assets/Scenes/SampleScene.unity", "covered_car_wheel_02", 43.5f, -9.7f, "ad:covered_car"),
        ("Assets/Scenes/SampleScene.unity", "ParkLamp (2)", -9.7f, -10.8f, ""),
    };

    public static void Run()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-edOut");
        string cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : @"E:\ptz_out\zemin";
        Directory.CreateDirectory(cikti);
        var sb = new StringBuilder();
        string acik = null; UnityEngine.SceneManagement.Scene sahne = default;
        var tasinan = new HashSet<Transform>();
        foreach (var e in Liste)
        {
            if (acik != e.sahne)
            {
                if (acik != null) EditorSceneManager.SaveScene(sahne);
                sahne = EditorSceneManager.OpenScene(e.sahne, OpenSceneMode.Single); acik = e.sahne; tasinan.Clear();
                sb.AppendLine("=== " + e.sahne);
            }
            Renderer r = null; float enYakin = 1.5f;
            foreach (var x in Object.FindObjectsOfType<Renderer>(false))
            {
                if (x.name != e.ad) continue;
                float d = Vector2.Distance(new Vector2(x.bounds.center.x, x.bounds.center.z), new Vector2(e.x, e.z));
                if (d < enYakin) { enYakin = d; r = x; }
            }
            if (r == null) { sb.AppendLine($"{e.ad} ({e.x},{e.z}) BULUNAMADI"); continue; }
            Transform kok = r.transform;
            if (e.kok == "lod") { var lg = r.GetComponentInParent<LODGroup>(); if (lg != null) kok = lg.transform; }
            else if (e.kok.StartsWith("ad:")) { string on = e.kok.Substring(3); for (Transform t = r.transform; t != null; t = t.parent) if (t.name.StartsWith(on)) kok = t; }
            if (tasinan.Contains(kok)) { sb.AppendLine($"{e.ad}: {kok.name} zaten tasindi"); continue; }
            // tasinacak nesnenin butun gorunen parcalari
            bool var = false; Bounds b = new Bounds();
            foreach (var x in kok.GetComponentsInChildren<Renderer>(false))
            {
                if (x is ParticleSystemRenderer || !x.enabled) continue;
                if (!var) { b = x.bounds; var = true; } else b.Encapsulate(x.bounds);
            }
            if (!var) { sb.AppendLine($"{e.ad}: renderer yok"); continue; }
            // zemin: merkez + taban koselerinin (%20 iceride) altindaki en yuksek yuzey
            float zemin = float.NegativeInfinity; string zad = "-";
            var ornekler = new[] { b.center, new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.2f), 0, Mathf.Lerp(b.min.z, b.max.z, 0.2f)), new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.8f), 0, Mathf.Lerp(b.min.z, b.max.z, 0.2f)),
                                    new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.2f), 0, Mathf.Lerp(b.min.z, b.max.z, 0.8f)), new Vector3(Mathf.Lerp(b.min.x, b.max.x, 0.8f), 0, Mathf.Lerp(b.min.z, b.max.z, 0.8f)) };
            foreach (var o in ornekler)
            {
                foreach (var h in Physics.RaycastAll(new Vector3(o.x, b.max.y + 0.5f, o.z), Vector3.down, b.size.y + 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform == kok || h.collider.transform.IsChildOf(kok) || h.collider.attachedRigidbody != null) continue;
                    if (h.point.y > b.max.y - 0.02f) continue;
                    if (h.point.y > zemin) { zemin = h.point.y; zad = h.collider.name; }
                }
            }
            if (float.IsNegativeInfinity(zemin)) { sb.AppendLine($"{e.ad}: zemin bulunamadi"); continue; }
            float delta = zemin + 0.005f - b.min.y;
            if (Mathf.Abs(delta) < 0.03f) { sb.AppendLine($"{e.ad}: zaten oturuyor (fark {delta:F3})"); continue; }
            Undo.RecordObject(kok, "zemine otur");
            kok.position += Vector3.up * delta;
            EditorUtility.SetDirty(kok);
            tasinan.Add(kok);
            sb.AppendLine($"{e.ad} -> {kok.name} tasindi {delta:+0.00;-0.00} m (alt {b.min.y:F2} -> {b.min.y + delta:F2}, zemin {zemin:F2} {zad})");
        }
        if (acik != null) EditorSceneManager.SaveScene(sahne);
        File.WriteAllText(Path.Combine(cikti, "esya_duzelt.txt"), sb.ToString());
        EditorApplication.Exit(0);
    }
}
