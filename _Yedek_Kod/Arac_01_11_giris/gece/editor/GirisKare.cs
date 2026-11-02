using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): kamera acisi tarama. -gkSahne -gkOut -gkListe <dosya> [-gkYol "x y z"] [-gkHedef n]
// liste satiri:  ad ; px py pz ; lx ly lz ; fov ; saat ; kalabalik(0/1)
public static class GirisKare
{
    static string cikti, sahne, liste;
    static int kare;
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<string[]> isler = new List<string[]>();
    static readonly List<GirisAktor> aktorler = new List<GirisAktor>();
    static int sira;
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static Vector3 V(string s) { var p = s.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }

    public static void Run()
    {
        cikti = Arg("-gkOut") ?? "X:/giris";
        sahne = Arg("-gkSahne") ?? "Assets/Scenes/KarantinaSokagi.unity";
        liste = Arg("-gkListe");
        Directory.CreateDirectory(cikti);
        foreach (var s in File.ReadAllLines(liste))
        {
            if (string.IsNullOrWhiteSpace(s) || s.StartsWith("#")) continue;
            isler.Add(s.Split(';').Select(x => x.Trim()).ToArray());
        }
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) File.AppendAllText(Path.Combine(cikti, "hata.txt"), "[" + t + "] " + m.Split('\n')[0] + "\n"); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 60; rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); return; }
            if (kare < 20) return;
            if (kare == 20) { Kur(); return; }
            foreach (var a in aktorler) if (a != null) a.Adim(Time.deltaTime);
            if (kare < 40 || kare % 6 != 0) return;
            if (sira >= isler.Count) { EditorApplication.Exit(0); return; }
            Is(isler[sira++]);
        }
        catch (Exception e) { File.AppendAllText(Path.Combine(cikti, "hata.txt"), e + "\n"); EditorApplication.Exit(3); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        cam = Camera.main;
        var brain = cam.GetComponent<CinemachineBrain>();
        if (brain != null) brain.enabled = false;
        foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var r in Object.FindObjectOfType<FirstPersonController>().GetComponentsInChildren<Renderer>()) r.enabled = false;
        var ek = cam.GetUniversalAdditionalCameraData();
        ek.renderPostProcessing = true;
        if (isler.Any(s => s.Length > 5 && s[5] == "1")) Kalabalik();
    }

    static void Kalabalik()
    {
        int h = Arg("-gkHedef") != null ? int.Parse(Arg("-gkHedef")) : 0;
        var ap = gm.EnemyAttackPoint[h];
        var sn = ap.GetComponentInParent<SavunmaNoktasi>();
        Vector3 bas = Arg("-gkYol") != null ? V(Arg("-gkYol")) : gm.EnemySpawnPoint[0].transform.position;
        var ham = GirisSahnesi.Yol(bas, ap.transform.position);
        Vector3 yaklasma = ham[Mathf.Max(0, ham.Length - 6)];
        Vector3 yuzey = sn != null ? sn.YuzeyNoktasi(yaklasma) : ap.transform.position;
        Vector3 geri = yaklasma - yuzey; geri.y = 0f;
        geri = geri.sqrMagnitude < 1e-4f ? Vector3.forward : geri.normalized;
        var yol = GirisSahnesi.Yol(bas, yuzey + geri * 0.95f);
        var prefablar = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).Distinct().Where(p => !p.name.StartsWith("Parasite")).ToList();
        var rnd = new System.Random(7);
        float[] mesafe = { 4, 7, 9.5f, 12, 14.5f, 17, 19.5f, 22, 25, 28, 31, 35, 40 };
        for (int i = 0; i < mesafe.Length; i++)
        {
            var pf = prefablar[rnd.Next(prefablar.Count)];
            if (i == 9) pf = prefablar.First(p => p.name.StartsWith("Pumpkin"));
            float L = 0f;
            for (int j = 1; j < yol.Length; j++) L += Vector3.Distance(yol[j - 1], yol[j]);
            var a = GirisAktor.Olustur(pf, yol, Mathf.Max(0f, L - mesafe[i]));
            a.adimHizi = 0f;
            a.Bak(yuzey);
            aktorler.Add(a);
        }
    }

    static void Is(string[] s)
    {
        string ad = s[0];
        Vector3 p = V(s[1]);
        Vector3 l = V(s[2]);
        float fov = s.Length > 3 && s[3] != "" ? F(s[3]) : 40f;
        float saat = s.Length > 4 && s[4] != "" ? F(s[4]) : -1f;
        if (saat >= 0f)
        {
            var g = Object.FindObjectOfType<GeceGunduzSistemi>();
            typeof(GeceGunduzSistemi).GetField("mevcutSaat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, saat);
            typeof(GeceGunduzSistemi).GetMethod("HerSeyiGuncelle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(g, null);
        }
        cam.transform.position = p;
        cam.transform.rotation = Quaternion.LookRotation(l - p, Vector3.up);
        cam.fieldOfView = fov;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }
}
