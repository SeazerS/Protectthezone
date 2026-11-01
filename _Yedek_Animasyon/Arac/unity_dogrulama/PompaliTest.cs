// Gecici dogrulama araci - SADECE proje KOPYASINDA. Play'de pompaliya gecer, ates eder; her karede namlu ucu,
// eller ve silah kokunun KAMERA uzayindaki konumunu (mm) CSV'ye yazar, istenen anlarda oyuncu gozunden PNG alir.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PompaliTest
{
    static string outDir, etiket = "x";
    static bool basladi;
    static int kare;
    static float atesT = 2.0f, atesT2 = -1f;
    static float[] cekimler = { -0.05f, 0.017f, 0.033f, 0.05f, 0.067f, 0.083f, 0.1f, 0.133f, 0.167f, 0.2f, 0.25f, 0.3f, 0.4f, 0.6f };
    static StringBuilder csv = new StringBuilder();
    static StringBuilder log = new StringBuilder();
    static Pompalı p;
    static Transform kok, silah, elL, elR, namlu;
    static Camera cam;
    static bool atildi, atildi2;
    static RenderTexture rt;
    static Texture2D tex;
    static CultureInfo C => CultureInfo.InvariantCulture;

    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
        {
            if (a[i] == "-ptOut") outDir = a[i + 1];
            if (a[i] == "-ptEtiket") etiket = a[i + 1];
            if (a[i] == "-ptIkinci") atesT2 = float.Parse(a[i + 1], C);
        }
        Directory.CreateDirectory(outDir);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static Transform Bul(Transform t, string ad)
    {
        if (t.name == ad) return t;
        foreach (Transform c in t) { var r = Bul(c, ad); if (r != null) return r; }
        return null;
    }

    static string V(Vector3 v) => (v.x * 1000).ToString("F2", C) + "," + (v.y * 1000).ToString("F2", C) + "," + (v.z * 1000).ToString("F2", C);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            if (!basladi)
            {
                basladi = true;
                Time.captureFramerate = 60;
                rt = new RenderTexture(960, 540, 24);
                tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                return;
            }
            kare++;
            float t = Time.time;
            if (p == null && t > 0.8f)
            {
                var gm = UnityEngine.Object.FindObjectOfType<GameManager>();
                typeof(GameManager).GetMethod("WeaponsChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gm, new object[] { 1 });
                p = UnityEngine.Object.FindObjectOfType<Pompalı>();
                cam = p.benimCam;
                kok = p.Animatorum.transform;
                silah = kok.Cast<Transform>().FirstOrDefault(c => c.name == "Pompalı");
                elL = Bul(kok, "hand_l"); elR = Bul(kok, "hand_r");
                namlu = p.AtesParticle.transform;
                // batchmode'da kamera her kare cizmedigi icin CullUpdateTransforms kemik yazimini atliyor (olcum kesik cikiyor)
                p.Animatorum.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                log.AppendLine($"kok={kok.name} parent={kok.parent.name} kokLocalPos={V(kok.localPosition)} kokLocalRot={kok.localEulerAngles} kokScale={kok.localScale} silah={(silah != null)} elL={(elL != null)} elR={(elR != null)} namlu={namlu.name} cam={cam.name} fov={cam.fieldOfView}");
                log.AppendLine($"dinlenme kamera uzayi (mm): kok={V(cam.transform.InverseTransformPoint(kok.position))} silah={V(cam.transform.InverseTransformPoint(silah.position))} elL={V(cam.transform.InverseTransformPoint(elL.position))} elR={V(cam.transform.InverseTransformPoint(elR.position))} namlu={V(cam.transform.InverseTransformPoint(namlu.position))}");
                csv.AppendLine("t,kok.x,kok.y,kok.z,silah.x,silah.y,silah.z,elL.x,elL.y,elL.z,elR.x,elR.y,elR.z,namlu.x,namlu.y,namlu.z,silahPitch,silahYaw,silahRoll,kokPitch");
            }
            if (p == null) return;

            if (!atildi && t >= atesT) { atildi = true; Ates(); log.AppendLine("ates t=" + t.ToString("F3", C)); }
            if (atesT2 > 0 && !atildi2 && t >= atesT2) { atildi2 = true; Ates(); log.AppendLine("ates2 t=" + t.ToString("F3", C)); }

            if (t >= atesT - 0.2f && t <= atesT + 1.2f + Mathf.Max(0, atesT2 - atesT))
            {
                var ct = cam.transform;
                Vector3 fwd = ct.InverseTransformDirection(silah.forward), up = ct.InverseTransformDirection(silah.up);
                Vector3 kf = ct.InverseTransformDirection(kok.forward);
                csv.Append((t - atesT).ToString("F4", C));
                foreach (var tr in new[] { kok, silah, elL, elR, namlu }) csv.Append("," + V(ct.InverseTransformPoint(tr.position)));
                csv.Append("," + (Mathf.Atan2(fwd.y, new Vector2(fwd.x, fwd.z).magnitude) * Mathf.Rad2Deg).ToString("F3", C));
                csv.Append("," + (Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg).ToString("F3", C));
                csv.Append("," + (Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg).ToString("F3", C));
                csv.Append("," + (Mathf.Atan2(kf.y, new Vector2(kf.x, kf.z).magnitude) * Mathf.Rad2Deg).ToString("F3", C));
                csv.AppendLine();

                foreach (float c in cekimler)
                    if (Mathf.Abs((t - atesT) - c) < 0.5f / 60f) Cek(c);
            }

            if (t > atesT + 1.3f + Mathf.Max(0, atesT2 - atesT))
            {
                File.WriteAllText(Path.Combine(outDir, etiket + ".csv"), csv.ToString(), Encoding.UTF8);
                File.WriteAllText(Path.Combine(outDir, etiket + "_log.txt"), log.ToString(), Encoding.UTF8);
                EditorApplication.update -= Tick;
                EditorApplication.isPlaying = false;
                EditorApplication.Exit(0);
            }
        }
        catch (Exception e)
        {
            log.AppendLine("HATA " + e);
            File.WriteAllText(Path.Combine(outDir, etiket + "_log.txt"), log.ToString(), Encoding.UTF8);
            EditorApplication.Exit(3);
        }
    }

    static void Ates()
    {
        p.AtesEt();
        typeof(Pompalı).GetMethod("AtesSonrasi", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(p, null);
    }

    static void Cek(float c)
    {
        var eski = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(outDir, etiket + "_" + Mathf.RoundToInt(c * 1000).ToString("+000;-000") + ".png"), tex.EncodeToPNG());
    }
}
