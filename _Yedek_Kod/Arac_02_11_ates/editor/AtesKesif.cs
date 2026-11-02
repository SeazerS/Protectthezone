using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): sahnedeki ateşleri listele, gece yakından çek. -akOut <klasor> -akSahne <yol> [-akGiris]
public static class AtesKesif
{
    static string cikti;
    static int kare, sira;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly List<(string ad, Vector3 hedef, Vector3 kamera)> cekimler = new List<(string, Vector3, Vector3)>();
    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "ates.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-akOut") ?? "X:/ates/kesif";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(Arg("-akSahne") ?? "Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        Object.FindObjectOfType<GameManager>().girisSahnesi = false;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static string Yol(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); return; }
            foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
            if (kare < 20) return;
            if (kare == 20)
            {
                GameManager.Instance.StopAllCoroutines();
                cam = Camera.main;
                var brain = cam.GetComponent<CinemachineBrain>();
                if (brain != null) brain.enabled = false;
                foreach (var r in cam.GetComponentsInChildren<Renderer>()) r.enabled = false;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cam.fieldOfView = 45f;
                var g = Object.FindObjectOfType<GeceGunduzSistemi>();
                if (g != null) g.Saat = float.Parse(Arg("-akSaat") ?? "23.5", System.Globalization.CultureInfo.InvariantCulture);
                Listele();
                return;
            }
            // ateşler 4 sn yansın
            if (kare < 140) return;
            if (sira >= cekimler.Count) { L("bitti"); EditorApplication.Exit(0); return; }
            var c = cekimler[sira];
            cam.transform.position = c.kamera;
            cam.transform.rotation = Quaternion.LookRotation(c.hedef - c.kamera);
            if (kare % 2 == 0) return; // bir kare yerleşsin
            Cek(sira.ToString("00") + "_" + c.ad);
            sira++;
        }
        catch (Exception e) { L("HATA " + e); EditorApplication.Exit(3); }
    }

    static void Listele()
    {
        var kokler = Object.FindObjectsOfType<ParticleSystem>()
            .Where(p => (p.name.Contains("Flame") || p.name.Contains("Fire")) && (p.transform.parent == null || p.transform.parent.GetComponent<ParticleSystem>() == null))
            .OrderBy(p => p.transform.position.z).ToList();
        L("ATES SAYISI " + kokler.Count);
        foreach (var ps in kokler)
        {
            Vector3 p = ps.transform.position;
            L($"== {Yol(ps.transform)} poz={p:F2} don={ps.transform.eulerAngles:F0} olcek={ps.transform.lossyScale:F2}");
            foreach (var s in ps.GetComponentsInChildren<ParticleSystem>(true))
            {
                var m = s.main; var sh = s.shape; var r = s.GetComponent<ParticleSystemRenderer>();
                L($"   {s.name}: aktif={s.gameObject.activeInHierarchy} oynuyor={s.isPlaying} sayi={s.particleCount} sekil={sh.shapeType} r={sh.radius:F2} aci={sh.angle:F0} spoz={sh.position:F2} sdon={sh.rotation:F0} solcek={sh.scale:F2} " +
                  $"hiz={m.startSpeed.constantMin:F2}-{m.startSpeed.constantMax:F2} boy={m.startSize.constantMin:F2}-{m.startSize.constantMax:F2} omur={m.startLifetime.constantMin:F2}-{m.startLifetime.constantMax:F2} yercek={m.gravityModifier.constant:F2} uzay={m.simulationSpace} olcekMod={m.scalingMode} " +
                  $"vol={s.velocityOverLifetime.enabled}/{s.velocityOverLifetime.space}/{s.velocityOverLifetime.y.constantMax:F2} mat={(r != null && r.sharedMaterial != null ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "-")} mod={(r != null ? r.renderMode.ToString() : "-")} sinir={(r != null ? r.bounds.center.ToString("F2") + " " + r.bounds.size.ToString("F2") : "-")}");
            }
            // altında / yanında ne var
            var yakin = Physics.OverlapSphere(p, 1.2f).Select(c => Yol(c.transform) + " " + c.bounds.center.ToString("F2") + " " + c.bounds.size.ToString("F2")).Take(6);
            L("   yakin: " + string.Join(" | ", yakin));
            var rend = Object.FindObjectsOfType<MeshRenderer>().Where(r => r.bounds.SqrDistance(p) < 0.5f * 0.5f).Select(r => Yol(r.transform) + " " + r.bounds.center.ToString("F2") + " " + r.bounds.size.ToString("F2")).Take(6);
            L("   mesh: " + string.Join(" | ", rend));
            if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var hit, 10f)) L($"   asagi: {Yol(hit.collider.transform)} y={hit.point.y:F2}");

            string filtre = Arg("-akFiltre");
            if (filtre != null && !Yol(ps.transform).Contains(filtre)) continue;
            float mesafe = float.Parse(Arg("-akMesafe") ?? "3.6", System.Globalization.CultureInfo.InvariantCulture);
            float yuk = float.Parse(Arg("-akYuk") ?? "1.1", System.Globalization.CultureInfo.InvariantCulture);
            // görüş açısı açık iki yönden çek
            int n = 0;
            Vector3 bak = p + Vector3.up * (yuk > 1.5f ? 0.1f : 0.5f);
            for (int a = 0; a < 16 && n < 2; a++)
            {
                float aci = a * 22.5f * Mathf.Deg2Rad + (n == 1 ? 1.2f : 0f);
                Vector3 yon = new Vector3(Mathf.Sin(aci), 0f, -Mathf.Cos(aci));
                Vector3 k = p + yon * mesafe + Vector3.up * yuk;
                if (Physics.Linecast(k, bak, out var h) && (h.point - bak).magnitude > 0.9f) continue;
                if (Physics.CheckSphere(k, 0.3f)) continue;
                cekimler.Add((ps.name + "_" + n, bak, k));
                n++;
            }
            if (n == 0) cekimler.Add((ps.name + "_ust", bak, p + new Vector3(0f, 3f, -3f)));
        }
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
        L($"kare {ad} kamera={cam.transform.position:F2}");
    }
}
