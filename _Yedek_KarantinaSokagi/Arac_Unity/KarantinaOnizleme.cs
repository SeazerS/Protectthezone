using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Gelistirme araci: kitleri / sahneyi kameradan PNG'ye cizer (batchmode, -nographics OLMADAN).
public static class KarantinaOnizleme
{
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static void Cek(Camera cam, int w, int h, string dosya)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        Directory.CreateDirectory(Path.GetDirectoryName(dosya));
        File.WriteAllBytes(dosya, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
    }

    // ---- sahne onizlemesi: gunduz / gece, oyuncu goz hizasindan ----------------------------------------------
    public static void KurVeOnizleBatch()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try
        {
            KarantinaSahne.SahneyiKurIcerden(cikti);
            SahneOnizle(cikti);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(2);
        }
    }

    public static void SahneOnizleBatch()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        Directory.CreateDirectory(cikti);
        try { SahneOnizle(cikti); EditorApplication.Exit(0); }
        catch (Exception e) { File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString()); EditorApplication.Exit(2); }
    }

    struct Bakis { public string ad; public Vector3 p; public Vector3 hedef; public bool gece; public bool orto; public float fov; }

    static void SahneOnizle(string cikti)
    {
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        var gg = UnityEngine.Object.FindObjectOfType<GeceGunduzSistemi>();
        var gunes = gg != null ? gg.gunes : null;
        var lambalar = UnityEngine.Object.FindObjectsOfType<SokakLambasi>();

        var camGo = new GameObject("OnizlemeKamera");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.08f; cam.farClipPlane = 600f;
        var ek = cam.GetUniversalAdditionalCameraData();
        ek.renderPostProcessing = true;
        ek.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        // oyuncu kamerasi cizmesin (ayni anda iki kamera)
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Camera>()) if (c != cam) c.enabled = false;

        string sec = KarantinaKurulum.Arg("-ksBakislar");
        var bakislar = new List<Bakis>
        {
            new Bakis { ad = "01_baslangic", p = new Vector3(0f, 1.75f, -53.5f), hedef = new Vector3(0f, 2.2f, 0f), fov = 60 },
            new Bakis { ad = "02_kontrol_ustten", p = new Vector3(-6.5f, 7.5f, -61.5f), hedef = new Vector3(0f, 0f, -43f), fov = 60 },
            new Bakis { ad = "03_cadde_orta", p = new Vector3(2.5f, 1.75f, -6f), hedef = new Vector3(0f, 3f, 40f), fov = 60 },
            new Bakis { ad = "04_kavsak", p = new Vector3(-3.5f, 1.75f, 27f), hedef = new Vector3(-30f, 2.5f, 44f), fov = 60 },
            new Bakis { ad = "05_ara_sokak_bati", p = new Vector3(-12f, 1.75f, 41.5f), hedef = new Vector3(-45f, 2.5f, 42f), fov = 60 },
            new Bakis { ad = "06_ara_sokak_dogu", p = new Vector3(12f, 1.75f, 42.5f), hedef = new Vector3(45f, 2f, 42f), fov = 60 },
            new Bakis { ad = "07_kuzey_garaj", p = new Vector3(0.5f, 1.75f, 70f), hedef = new Vector3(0f, 3f, 95f), fov = 60 },
            new Bakis { ad = "08_geri_bakis", p = new Vector3(0.5f, 1.75f, -22f), hedef = new Vector3(0f, 1.5f, -60f), fov = 60 },
            new Bakis { ad = "09_harita", orto = true },
            new Bakis { ad = "10_genel", p = new Vector3(0f, 24f, -78f), hedef = new Vector3(0f, 0f, 0f), fov = 55 },
        };
        var tum = new List<Bakis>();
        foreach (var b in bakislar)
        {
            if (sec != null && !sec.Split(',').Any(s => b.ad.StartsWith(s))) continue;
            tum.Add(b);
            if (!b.orto && (b.ad.StartsWith("01") || b.ad.StartsWith("03") || b.ad.StartsWith("04") || b.ad.StartsWith("07") || b.ad.StartsWith("08") || b.ad.StartsWith("10")))
            { var g = b; g.gece = true; g.ad += "_gece"; tum.Add(g); }
        }

        foreach (var b in tum)
        {
            Durum(b.gece, gg, gunes, lambalar);
            if (b.orto)
            {
                cam.orthographic = true; cam.orthographicSize = 96f;
                cam.transform.position = new Vector3(2f, 120f, 14f);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                RenderSettings.fog = false;
                Cek(cam, 1600, 1600, Path.Combine(cikti, b.ad + ".png"));
                RenderSettings.fog = true;
                cam.orthographic = false;
                continue;
            }
            cam.fieldOfView = b.fov;
            cam.transform.position = b.p;
            cam.transform.rotation = Quaternion.LookRotation(b.hedef - b.p);
            Cek(cam, 1600, 900, Path.Combine(cikti, b.ad + ".png"));
        }
        UnityEngine.Object.DestroyImmediate(camGo);
    }

    // GeceGunduzSistemi'nin tam gunduz / tam gece degerlerini edit modunda taklit eder.
    static void Durum(bool gece, GeceGunduzSistemi gg, Light gunes, SokakLambasi[] lambalar)
    {
        Color amb = gece ? gg.geceAmbient : gg.gunduzAmbient;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = amb * 1.15f; RenderSettings.ambientEquatorColor = amb * 0.85f; RenderSettings.ambientGroundColor = amb * 0.42f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = gece ? gg.geceFog : gg.gunduzFog;
        RenderSettings.fogDensity = gece ? gg.geceFogYog : gg.gunduzFogYog;
        RenderSettings.skybox = gece ? gg.aksamSkybox : gg.gunduzSkybox;
        if (gunes != null)
        {
            gunes.transform.rotation = gece ? Quaternion.Euler(38f, 205f, 0f) : Quaternion.Euler(52f, 160f, 0f);
            gunes.intensity = gece ? gg.geceYogunluk : gg.gunduzYogunluk;
            gunes.color = gece ? gg.geceIsigiRengi : gg.gunduzIsigiRengi;
            gunes.shadowStrength = gece ? gg.geceGolgeGucu : gg.gunduzGolgeGucu;
            gunes.shadows = LightShadows.Soft;
        }
        DynamicGI.UpdateEnvironment();
        var mpb = new MaterialPropertyBlock();
        foreach (var sl in lambalar)
        {
            bool yanik = gece || sl.hepYanik;
            foreach (var l in sl.isiklar) if (l != null) l.enabled = yanik;
            for (int i = 0; i < sl.parlayanlar.Length; i++)
            {
                var r = sl.parlayanlar[i]; if (r == null) continue;
                int sira = i < sl.parlayanSira.Length ? sl.parlayanSira[i] : 0;
                r.GetPropertyBlock(mpb, sira);
                mpb.SetColor("_EmissionColor", yanik ? sl.parlamaRengi * sl.parlamaGucu : Color.black);
                r.SetPropertyBlock(mpb, sira);
            }
        }
    }

    // Her kiti/esyayi onden (kit uzayinda on yuz -z) ortografik cizer.
    public static void KitOnizleBatch()
    {
        string cikti = KarantinaKurulum.Arg("-ksOut") ?? "KarantinaRapor";
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);
            var isik = new GameObject("Isik").AddComponent<Light>();
            isik.type = LightType.Directional;
            isik.intensity = 1.2f;
            isik.shadows = LightShadows.Soft;
            isik.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
            var cam = new GameObject("Kamera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.27f, 0.3f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;

            string[] adlar = (KarantinaKurulum.Arg("-ksKitler") ?? "modular_urban_apartments_facade,modular_factory_facade,modular_fire_escape,modular_chainlink_fence").Split(',');
            foreach (var ad in adlar)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(KarantinaKurulum.Kok + "/Modeller/" + ad + "/" + ad + ".fbx");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                var rs = go.GetComponentsInChildren<Renderer>();
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                float aspect = 2.4f;
                int w = 2880, h = 1200;
                cam.aspect = aspect;
                cam.orthographicSize = Mathf.Max(b.size.y * 0.5f, b.size.x * 0.5f / aspect) * 1.05f;
                cam.transform.position = new Vector3(b.center.x, b.center.y, b.min.z - 50f);
                cam.transform.rotation = Quaternion.identity;   // +z'ye bakar: kitin on yuzu (-z) kameraya doner
                Cek(cam, w, h, Path.Combine(cikti, "kit_" + ad + ".png"));
                // ustten de (yerlesimi gormek icin)
                cam.transform.position = new Vector3(b.center.x, b.max.y + 50f, b.center.z);
                cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                cam.orthographicSize = Mathf.Max(b.size.z * 0.5f, b.size.x * 0.5f / aspect) * 1.1f;
                Cek(cam, w, h, Path.Combine(cikti, "kitust_" + ad + ".png"));
                UnityEngine.Object.DestroyImmediate(go);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Directory.CreateDirectory(cikti);
            File.WriteAllText(Path.Combine(cikti, "hata.txt"), e.ToString());
            EditorApplication.Exit(2);
        }
    }
}
