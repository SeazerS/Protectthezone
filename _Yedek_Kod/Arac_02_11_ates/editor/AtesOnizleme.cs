using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): yeni ateşleri sahneye koyup yakından / yukarıdan / uzaktan çeker
// -aoOut <klasor> -aoSahne <yol> -aoSaat <saat> [-aoGiris] [-aoKurma]
public static class AtesOnizleme
{
    static string cikti;
    static int kare, sira, bekle;
    static bool ikinci;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<(string ad, Vector3 k, Vector3 b)> cekimler = new List<(string, Vector3, Vector3)>();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static bool Var(string ad) => Environment.GetCommandLineArgs().Contains(ad);
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "onizleme.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-aoOut") ?? "X:/ates/onizleme";
        Directory.CreateDirectory(cikti);
        if (!Var("-aoKurma")) AtesKurulum.Kur();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-aoSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        Object.FindObjectOfType<GameManager>().girisSahnesi = false;
        Application.logMessageReceived += (m, st, t) => { if (t != LogType.Log) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static float Zemin(Vector3 p)
    {
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f).OrderBy(h => h.distance))
            if (!h.collider.isTrigger) return h.point.y;
        return p.y;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); return; }
            foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
            if (kare < 20) return;
            if (kare == 20) { Hazirla(); return; }
            if (kare < 110) return;
            if (sira >= cekimler.Count) { L("bitti"); EditorApplication.Exit(0); return; }
            var c = cekimler[sira];
            cam.transform.position = c.k;
            cam.transform.rotation = Quaternion.LookRotation(c.b - c.k);
            if (bekle-- > 0) return;
            Cek(sira.ToString("00") + "_" + c.ad + (ikinci ? "_b" : "_a"));
            if (!ikinci) { ikinci = true; bekle = 6; }
            else { ikinci = false; bekle = 2; sira++; }
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }

    static void Hazirla()
    {
        GameManager.Instance.StopAllCoroutines();
        cam = Camera.main;
        var brain = cam.GetComponent<CinemachineBrain>();
        if (brain != null) brain.enabled = false;
        foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
        var oyuncu = Object.FindObjectOfType<FirstPersonController>();
        if (oyuncu != null) foreach (var r in oyuncu.GetComponentsInChildren<Renderer>()) r.enabled = false;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        cam.fieldOfView = 50f;
        var g = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (g != null) g.Saat = float.Parse(Arg("-aoSaat") ?? "23.5", System.Globalization.CultureInfo.InvariantCulture);
        L(AtesKurulum.SahneyiYenile());
        if (Var("-aoGiris"))
        {
            AtesKurulum.Koy(AtesKurulum.Zemin, new Vector3(2.3f, Zemin(new Vector3(2.3f, 0f, -25.4f)), -25.4f), null);
            AtesKurulum.Koy(AtesKurulum.Arac, new Vector3(3.3f, Zemin(new Vector3(3.3f, 0f, -8f)), -8f), null);
        }
        // -aoKamera x,y,z -aoBak x,y,z: sadece bu açıdan çek
        if (Arg("-aoKamera") != null)
        {
            Vector3 V(string s) { var p = s.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(p[0], p[1], p[2]); }
            cam.fieldOfView = float.Parse(Arg("-aoFov") ?? "30", System.Globalization.CultureInfo.InvariantCulture);
            cekimler.Add(("ozel", V(Arg("-aoKamera")), V(Arg("-aoBak"))));
            return;
        }
        var hedefler = Object.FindObjectsOfType<Transform>().Where(t => t.name.StartsWith("Ates_") && t.GetComponentInChildren<ParticleSystem>() != null && t.parent?.name.StartsWith("Ates_") != true)
            .OrderBy(t => t.position.z).ToList();
        string filtre = Arg("-aoFiltre");
        foreach (var t in hedefler)
        {
            if (filtre != null && !t.name.Contains(filtre)) continue;
            Vector3 p = t.position;
            float buyuk = t.name.Contains("Arac") || t.name.Contains("Zemin") ? 2.2f : 1f;
            Vector3 yon = Yon(p, 2.4f * buyuk);
            float y0 = Zemin(p + yon * 2.4f * buyuk);
            cekimler.Add((t.name + "_goz", p + yon * 2.4f * buyuk + Vector3.up * (y0 + 1.65f - p.y), p + Vector3.up * 0.35f * buyuk));
            cekimler.Add((t.name + "_ust", p + yon * 1.1f * buyuk + Vector3.up * 1.25f * buyuk, p + Vector3.up * 0.1f));
            Vector3 uz = Yon(p, 8f * buyuk);
            cekimler.Add((t.name + "_uzak", p + uz * 8f * buyuk + Vector3.up * (Zemin(p + uz * 8f * buyuk) + 1.7f - p.y), p + Vector3.up * 0.5f * buyuk));
        }
        L("hedef " + hedefler.Count + " cekim " + cekimler.Count);
    }

    static Vector3 Yon(Vector3 p, float mesafe)
    {
        for (int a = 0; a < 16; a++)
        {
            float aci = a * 22.5f * Mathf.Deg2Rad;
            Vector3 yon = new Vector3(Mathf.Sin(aci), 0f, -Mathf.Cos(aci));
            Vector3 k = p + yon * mesafe + Vector3.up * 1.5f;
            if (Physics.Linecast(k, p + Vector3.up * 0.4f, out var h) && (h.point - p).magnitude > 1f) continue;
            if (Physics.CheckSphere(k, 0.3f)) continue;
            return yon;
        }
        return Vector3.back;
    }

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
    }
}
