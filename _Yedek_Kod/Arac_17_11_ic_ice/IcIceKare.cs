using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// SampleScene'den verilen noktalara bakan kareler (kopyada, düzenleme modu, sessiz).
// batch: -executeMethod IcIceKare.Batch -ikSahne <sahne> -ikOut <klasor> -ikListe "ad:x:y:z:mesafe[:aci];ad2:..."
// her nokta için 3 bakış: güney-yüksek, doğu-yüksek, üstten çapraz; <ad>_a/_b/_c.png
public static class IcIceKare
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Batch()
    {
        string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        string cikti = Arg("-ikOut") ?? "IcIceKare";
        string sahne = Arg("-ikSahne") ?? "Assets/Scenes/SampleScene.unity";
        string liste = Arg("-ikListe") ?? "";
        Directory.CreateDirectory(cikti);
        try
        {
            EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
            Kareler(cikti, liste);
            EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    public static void Kareler(string klasor, string liste)
    {
        var go = new GameObject("IcIceKamera");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 50f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.Skybox;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        // oyun kamerasi / isiklar sahnede duruyor; sadece bizimki render eder
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>()) if (c != cam) c.enabled = false;
        foreach (var giris in liste.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var p = giris.Split(':');
            string ad = p[0];
            var hedef = new Vector3(float.Parse(p[1], C), float.Parse(p[2], C), float.Parse(p[3], C));
            float mesafe = float.Parse(p[4], C);
            var yonler = new[] { new Vector3(0.0f, 0.55f, -1f), new Vector3(1f, 0.55f, 0.0f), new Vector3(-0.6f, 1.1f, -0.6f) };
            // 6. alan "k": kuzeyden (+z) bakis (guney kenardaki evler icin disardan degil, oyun alanindan)
            if (p.Length > 5 && p[5] == "k") yonler = new[] { new Vector3(0.0f, 0.4f, 1f), new Vector3(-1f, 0.4f, 1f), new Vector3(1f, 0.4f, 1f) };
            for (int i = 0; i < 3; i++)
            {
                cam.transform.position = hedef + yonler[i].normalized * mesafe;
                cam.transform.LookAt(hedef);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(klasor, ad + "_" + "abc"[i] + ".png"), tex.EncodeToPNG());
            }
        }
        UnityEngine.Object.DestroyImmediate(go);
    }
}
