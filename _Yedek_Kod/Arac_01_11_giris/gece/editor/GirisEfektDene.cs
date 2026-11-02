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

// GECICI (sadece kopyada, ses kapali): efekt prefablarini gece render edip URP uyumunu gor. -edOut <klasor>
public static class GirisEfektDene
{
    static readonly string[] Yollar =
    {
        "Assets/Prefab/Other/BigExplosion.prefab",
        "Assets/Prefab/Other/JeneratorKivilcimi.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/BigExplosion.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/SmallExplosion.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/FireBall.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/TinyFlames.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/WildFire.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/GroundFog.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/ElectricalSparks.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Misc Effects/Prefabs/SparksEffect.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/PlasmaExplosionEffect.prefab",
        "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/DustExplosion.prefab",
    };
    static readonly float[] Anlar = { 0.1f, 0.4f, 1.2f, 3f };

    static string cikti;
    static int kare, sira, anNo;
    static float basla;
    static GameObject simdiki;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        cikti = Arg("-edOut") ?? "X:/giris/efekt";
        Directory.CreateDirectory(cikti);
        foreach (var y in Yollar)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(y);
            sb.AppendLine("== " + y + (go == null ? "  YOK" : ""));
            if (go == null) continue;
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var ps = r.GetComponent<ParticleSystem>();
                var m = ps.main;
                sb.AppendLine($"   {r.name}: mod={r.renderMode} mat=[{string.Join(", ", r.sharedMaterials.Where(x => x != null).Select(x => x.name + "/" + x.shader.name + (x.HasProperty("_Surface") ? " surf=" + x.GetFloat("_Surface") : "") + (x.HasProperty("_Blend") ? " blend=" + x.GetFloat("_Blend") : "")))}] sure={m.duration} loop={m.loop} omur={m.startLifetime.constantMax:F1} boy={m.startSize.constantMax:F2} uzay={m.simulationSpace} olcekMod={m.scalingMode}");
            }
            foreach (var l in go.GetComponentsInChildren<Light>(true)) sb.AppendLine($"   isik {l.name} {l.type} guc={l.intensity} menzil={l.range}");
        }
        File.WriteAllText(Path.Combine(cikti, "efektler.txt"), sb.ToString());
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-edSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        Object.FindObjectOfType<GameManager>().girisSahnesi = false;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; rt = new RenderTexture(960, 540, 24); tex = new Texture2D(960, 540, TextureFormat.RGB24, false); return; }
            if (kare < 20) return;
            if (kare == 20)
            {
                GameManager.Instance.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                cam = Camera.main;
                var brain = cam.GetComponent<CinemachineBrain>();
                if (brain != null) brain.enabled = false;
                foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                var g = Object.FindObjectOfType<GeceGunduzSistemi>();
                typeof(GeceGunduzSistemi).GetField("mevcutSaat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(g, 23.5f);
                typeof(GeceGunduzSistemi).GetMethod("HerSeyiGuncelle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(g, null);
                cam.transform.position = new Vector3(0f, 1.6f, -20f);
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.6f, -8f) - cam.transform.position);
                cam.fieldOfView = 50f;
                return;
            }
            foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
            cam.transform.position = new Vector3(0f, 1.6f, -20f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.6f, -8f) - cam.transform.position);
            if (simdiki == null)
            {
                if (sira >= Yollar.Length) { EditorApplication.Exit(0); return; }
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Yollar[sira]);
                if (pf == null) { sira++; return; }
                simdiki = Object.Instantiate(pf, new Vector3(0f, 0.05f, -10f), Quaternion.identity);
                foreach (var ps in simdiki.GetComponentsInChildren<ParticleSystem>()) ps.Play();
                basla = Time.time;
                anNo = 0;
                return;
            }
            if (anNo < Anlar.Length && Time.time - basla >= Anlar[anNo])
            {
                Cek(sira.ToString("00") + "_" + Path.GetFileNameWithoutExtension(Yollar[sira]) + "_" + Anlar[anNo].ToString("0.0"));
                anNo++;
                if (anNo >= Anlar.Length) { Object.Destroy(simdiki); simdiki = null; sira++; }
            }
        }
        catch (Exception e) { File.AppendAllText(Path.Combine(cikti, "efektler.txt"), "HATA " + e); EditorApplication.Exit(3); }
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
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(85));
    }
}
