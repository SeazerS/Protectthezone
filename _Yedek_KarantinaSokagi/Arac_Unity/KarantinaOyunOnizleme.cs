using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Gelistirme araci (sadece proje kopyasinda): sahneyi PLAY modunda acar, GeceGunduzSistemi'ni ogle / gece yarisina
// alir ve gercek calisma zamani isigiyla (lambalar, ortam isigi, sis, post) goruntu ceker. Oyuncu kamerasindan da.
public static class KarantinaOyunOnizleme
{
    static string cikti;
    static int kare;
    static int adim;
    static Camera cam;
    static readonly List<(string ad, Vector3 p, Vector3 hedef)> bakislar = new List<(string, Vector3, Vector3)>
    {
        ("02_kontrol_ustten", new Vector3(-6.5f, 7.5f, -61.5f), new Vector3(0f, 0f, -43f)),
        ("03_cadde_orta", new Vector3(2.5f, 1.75f, -6f), new Vector3(0f, 3f, 40f)),
        ("04_kavsak", new Vector3(-3.5f, 1.75f, 27f), new Vector3(-30f, 2.5f, 44f)),
        ("06_ara_sokak_dogu", new Vector3(12f, 1.75f, 42.5f), new Vector3(45f, 2f, 42f)),
        ("07_kuzey_garaj", new Vector3(0.5f, 1.75f, 70f), new Vector3(0f, 3f, 95f)),
        ("08_geri_bakis", new Vector3(0.5f, 1.75f, -22f), new Vector3(0f, 1.5f, -60f)),
        ("11_ates_kontrol", new Vector3(1.6f, 1.35f, -55.6f), new Vector3(0f, 0.85f, -57.5f)),
        ("12_ates_ara_sokak", new Vector3(-37.0f, 1.4f, 44.0f), new Vector3(-38.6f, 0.85f, 45.7f)),
        ("13_mermi_kutusu", new Vector3(-5.2f, 1.6f, -32.2f), new Vector3(-7f, 0.3f, -36f)),
        ("14_siperler", new Vector3(0.5f, 1.75f, -31f), new Vector3(0f, 1.0f, -46f)),
        ("15_kuzey_kapilar", new Vector3(0.5f, 1.75f, 70f), new Vector3(-2f, 2f, 86f)),
        ("16_yanmis_arac", new Vector3(-3.5f, 1.75f, 31.5f), new Vector3(1.2f, 1.2f, 41.5f)),
        ("17_ara_bati_kapi", new Vector3(-30f, 1.75f, 41.5f), new Vector3(-45f, 1.8f, 40.5f)),
        ("18_avlu_kapi", new Vector3(36f, 1.75f, 42.5f), new Vector3(60f, 2f, 42f)),
        ("19_kose_pilastir", new Vector3(-1.5f, 2.5f, 29f), new Vector3(-9f, 7f, 36f)),
        ("20_cephe_dukkanlar", new Vector3(3.5f, 1.7f, -4f), new Vector3(-9f, 2.4f, 12f)),
        ("21_cephe_dogu", new Vector3(-3.5f, 1.7f, 2f), new Vector3(9f, 2.6f, 20f)),
    };

    public static void KurVeOynat()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try { KarantinaSahne.SahneyiKurIcerden(cikti); }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); return; }
        Run();
    }

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Saat(float s)
    {
        var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
        typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                var go = new GameObject("OnizlemeKamera");
                cam = go.AddComponent<Camera>();
                cam.enabled = false;
                cam.fieldOfView = 60f; cam.nearClipPlane = 0.08f; cam.farClipPlane = 600f;
                var ek = cam.GetUniversalAdditionalCameraData();
                ek.renderPostProcessing = true;
                ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                Saat(12.5f);
                return;
            }
            if (kare == 40) { Cek("gunduz"); Saat(0.5f); return; }
            if (kare == 80) { Cek("gece"); Saat(19.1f); return; }
            if (kare == 110) { Cek("aksam"); }
            if (kare > 112)
            {
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(3);
        }
    }

    static void Cek(string ek)
    {
        var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
        File.AppendAllText(Path.Combine(cikti, "durum.txt"), ek + ": saat=" + gg.SaatiAl() + " gece=" + gg.GeceAgirligi.ToString("F2") +
            " ambientMode=" + RenderSettings.ambientMode + " sky=" + RenderSettings.ambientSkyColor + " fog=" + RenderSettings.fogDensity.ToString("F4") +
            " gunes=" + (gg.gunes != null ? gg.gunes.intensity.ToString("F2") : "-") + " skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.name : "-") + "\n");
        // oyuncunun kendi kamerasi (FOV 40, silahla birlikte)
        var oyuncu = UnityEngine.Object.FindObjectsOfType<Camera>().FirstOrDefault(c => c.CompareTag("MainCamera"));
        string sec = KarantinaKurulum.Arg("-ksBakislar");
        if (oyuncu != null && (sec == null || sec.Contains("00"))) KarantinaOnizleme.Cek(oyuncu, 1600, 900, Path.Combine(cikti, "00_oyuncu_" + ek + ".png"));
        foreach (var b in bakislar)
        {
            if (sec != null && !sec.Split(',').Any(s => b.ad.StartsWith(s))) continue;
            cam.transform.position = b.p;
            cam.transform.rotation = Quaternion.LookRotation(b.hedef - b.p);
            KarantinaOnizleme.Cek(cam, 1600, 900, Path.Combine(cikti, b.ad + "_" + ek + ".png"));
        }
    }
}
