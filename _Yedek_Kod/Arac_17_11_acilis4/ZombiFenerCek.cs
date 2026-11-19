using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): acilis girisi (fener kavrami) icin zombiyi fener isiginda karanlikta ceker.
// KarantinaSokagi Play modu; zombi gokyuzunde (y 80, cevresinde hicbir sey yok), sahne isiklari kapali, kameraya bagli spot (oyundaki ElFeneri degerleri).
// -zfOut <klasor> [-zfPrefab "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab"]
public static class ZombiFenerCek
{
    static string cikti, prefabYolu;
    static int kare, hata, adim, adimBas, cekim;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Camera cam;
    static Light spot, yayilma;
    static GameObject zombi;
    static Animator animator;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly Vector3 Z0 = new Vector3(0f, 80f, 0f);
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    // ad, mesafe, kamera yuksekligi, bakis yuksekligi, kare sayisi, kare araligi (sn), animasyon durumu (bos: oldugu gibi)
    static readonly (string ad, float d, float ky, float by, int n, float ara, string durum)[] Cekimler =
    {
        ("uzak", 5.0f, 1.55f, 1.0f, 10, 0.14f, ""),
        ("orta", 2.6f, 1.55f, 1.2f, 10, 0.14f, ""),
        // model 2.4 m boyunda (olcekli): kafa ~2.15 m
        ("yakin", 1.6f, 1.9f, 1.7f, 10, 0.14f, ""),
        ("bakis", 1.15f, 1.95f, 2.05f, 12, 0.12f, ""),
        ("yuz", 0.62f, 2.0f, 2.12f, 18, 0.07f, "Saldiri"),
        ("yuz2", 0.62f, 2.0f, 2.12f, 18, 0.07f, "Saldiri2"),
    };

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-zfOut") ?? "E:/ptz_out/fener_zombi";
        prefabYolu = Arg("-zfPrefab") ?? "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab";
        Directory.CreateDirectory(cikti);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 60) return;
            if (gm == null) { Kur(); adimBas = kare; return; }
            // kok hareketi olsa da yerinde kalsin
            zombi.transform.position = Z0;
            Adimlar();
            if (kare > 4000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        if (gm.gunSistemi != null) gm.gunSistemi.enabled = false;
        int kapatilan = 0;
        foreach (var l in Object.FindObjectsOfType<Light>(true)) { if (l.enabled) { l.enabled = false; kapatilan++; } }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.black;
        RenderSettings.ambientIntensity = 0f;
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0f;

        var go = new GameObject("FenerKam");
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.fieldOfView = 50f;
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 60f;
        cam.cullingMask = ~(1 << 5);
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

        // elde tutulan fener: kameranin sag altinda, oyundaki ElFeneri degerleri
        var sg = new GameObject("Spot");
        sg.transform.SetParent(cam.transform, false);
        sg.transform.localPosition = new Vector3(0.22f, -0.2f, 0.05f);
        spot = sg.AddComponent<Light>();
        spot.type = LightType.Spot; spot.spotAngle = 42f; spot.innerSpotAngle = 17f; spot.range = 34f; spot.intensity = 24f;
        spot.color = new Color(1f, 0.95f, 0.86f);
        spot.shadows = LightShadows.Soft; spot.shadowStrength = 1f; spot.shadowBias = 0.02f; spot.shadowNormalBias = 0.3f;
        var yg = new GameObject("Yayilma");
        yg.transform.SetParent(cam.transform, false);
        yg.transform.localPosition = new Vector3(0.22f, -0.2f, 0.05f);
        yayilma = yg.AddComponent<Light>();
        yayilma.type = LightType.Spot; yayilma.spotAngle = 100f; yayilma.innerSpotAngle = 20f; yayilma.range = 18f; yayilma.intensity = 5f;
        yayilma.color = spot.color; yayilma.shadows = LightShadows.None;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabYolu);
        zombi = Object.Instantiate(prefab, Z0, Quaternion.LookRotation(Vector3.forward));
        zombi.name = "FenerZombi";
        // Start calismasin (NavMesh, zemin oturtma, ozellikler): sadece animator
        foreach (var d in zombi.GetComponents<Dusman>()) d.enabled = false;
        foreach (var a in zombi.GetComponents<NavMeshAgent>()) a.enabled = false;
        foreach (var mb in zombi.GetComponentsInChildren<MonoBehaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
        animator = zombi.GetComponentInChildren<Animator>();
        if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        var rs = zombi.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        L($"kuruldu: prefab {Path.GetFileName(prefabYolu)}, isik kapatilan {kapatilan}, animator {(animator != null ? animator.runtimeAnimatorController.name : "yok")}, renderer {rs.Length}, sinir merkez {b.center - Z0} boyut {b.size}");
    }

    static int A => kare - adimBas;

    static void Adimlar()
    {
        if (adim >= Cekimler.Length) { Bitir(); return; }
        var c = Cekimler[adim];
        if (A == 1)
        {
            Vector3 kamPos = Z0 + new Vector3(0f, c.ky, c.d);
            cam.transform.position = kamPos;
            cam.transform.LookAt(Z0 + new Vector3(0f, c.by, 0f));
            if (!string.IsNullOrEmpty(c.durum) && animator != null) animator.Play(c.durum, 0, 0f);
            cekim = 0;
            L($"cekim {c.ad}: mesafe {c.d}, durum '{c.durum}'");
        }
        int ara = Mathf.Max(1, Mathf.RoundToInt(c.ara * 30f));
        if (A >= 8 && (A - 8) % ara == 0 && cekim < c.n)
        {
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(cikti, $"{c.ad}_{cekim:00}.png"), tex.EncodeToPNG());
            var st = animator != null ? animator.GetCurrentAnimatorStateInfo(0) : default;
            L($"  kare {c.ad}_{cekim:00} anim t={st.normalizedTime:F2}");
            cekim++;
            if (cekim >= c.n) { adim++; adimBas = kare; }
        }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
