using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (kopyada, ses kapali): her silahin oyuncu gozunden ve yandan kareleri (bos, ates, sarjor). -sgOut <klasor>
public static class SilahGorunum
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIs;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "gorunum.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-sgOut") ?? "X:/silah/gorunum";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-sgSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) { sonIs += bekle; isler.Add((sonIs, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { sonIs = 40; Kur(); return; }
            if (kare < 40) return;
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i); i--;
                a();
            }
            if (isler.Count == 0) { L("BITTI"); EditorApplication.update -= Tick; EditorApplication.Exit(0); }
        }
        catch (Exception e) { L("ISTISNA " + e); EditorApplication.update -= Tick; EditorApplication.Exit(3); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        disKam = new GameObject("DisKamera").AddComponent<Camera>();
        disKam.enabled = false;
        disKam.fieldOfView = 30f;
        disKam.nearClipPlane = 0.02f;
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        // bakış: hafif yukarı, gökyüzü arka plan sade olsun
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -6f);
        string[] adlar = { "keles", "pompali", "magnum", "sniper" };
        for (int w = 0; w < 4; w++)
        {
            int i = w;
            Sonra(5, () => gm.SilahiAnindaDegistir(i));
            Sonra(45, () =>
            {
                Cek(adlar[i] + "_bos");
                Yandan(adlar[i] + "_yandan", i, new Vector3(1f, 0.15f, 0.2f));
                Yandan(adlar[i] + "_ustten", i, new Vector3(0.2f, 1f, 0.1f));
                Yandan(adlar[i] + "_capraz", i, new Vector3(0.8f, 0.5f, -0.6f));
                var s = gm.Weapons[i].GetComponent<SilahTemel>();
                var rs = s.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToList();
                L($"{adlar[i]}: renderer {rs.Count}: " + string.Join(" | ", rs.Select(r => r.name + " " + r.bounds.size.ToString("F2"))));
            });
            Sonra(2, () => { var s = gm.Weapons[i].GetComponent<SilahTemel>(); typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, 5); s.AtesEt(); });
            Sonra(1, () => Cek(adlar[i] + "_ates1"));
            Sonra(2, () => Cek(adlar[i] + "_ates2"));
            Sonra(6, () => Cek(adlar[i] + "_ates3"));
            Sonra(30, () => { var s = gm.Weapons[i].GetComponent<SilahTemel>(); typeof(SilahTemel).GetMethod("SarjorDegistirBaslat", O).Invoke(s, null); });
            Sonra(9, () => Cek(adlar[i] + "_sarjor1"));
            Sonra(12, () => Cek(adlar[i] + "_sarjor2"));
            Sonra(15, () => Cek(adlar[i] + "_sarjor3"));
            Sonra(60, () => { });
        }
    }

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    // silahın görünen ağlarının merkezine dışarıdan bakan kamera
    static void Yandan(string ad, int i, Vector3 yon)
    {
        var s = gm.Weapons[i];
        var rs = s.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r is MeshRenderer).ToList();
        if (rs.Count == 0) rs = s.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        Vector3 d = cam.transform.TransformDirection(yon.normalized);
        disKam.transform.position = b.center + d * (b.size.magnitude * 1.6f + 0.2f);
        disKam.transform.rotation = Quaternion.LookRotation(b.center - disKam.transform.position, Vector3.up);
        Cek(ad, disKam);
    }
}
