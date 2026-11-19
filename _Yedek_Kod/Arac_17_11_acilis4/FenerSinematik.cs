using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): acilis girisi 5. surum - gercek 3B sahnede (KarantinaSokagi) fenerli korku sinematigi, kare kare JPG.
// Sahne isiklari kapali, sis, kameraya bagli fener spotu, gercek zombi prefablari (Dusman kapali, animator elle), post (gren / vinyet / renk sapmasi / ACES).
// -fsOut <klasor> -fsMod tam|deneme (deneme: secili anlarda kare)   cizelge: ses_uret5.py ile AYNI
public static class FenerSinematik
{
    static string cikti, mod;
    static int kare, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Camera cam;
    static Light spot, yayilma;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kuruldu, bitti;
    static float basKare = -1f;
    const int FPS = 30;

    // ---- cizelge (sn) ----
    const float TAc = 1.0f, TSonum = 9.9f, TKes = 10.6f, TYuz = 12.3f, TYuzSure = 0.13f, TDusme = 12.6f, TYer = 13.6f, TSonOl = 15.7f, TSon = 16.5f;
    static readonly Vector2[] Kirpma = { new Vector2(7.3f, 0.15f), new Vector2(8.4f, 0.2f), new Vector2(9.4f, 0.3f) };
    static readonly float[] DenemeAnlari = { 0.5f, 1.15f, 2.0f, 2.9f, 4.7f, 6.5f, 7.1f, 7.8f, 8.9f, 9.7f, 10.3f, 11.5f, 12.36f, 13.0f, 14.2f, 15.0f, 15.5f, 16.2f };

    // ---- sahne noktalari (Karantina sokagi: kuzey +z) ----
    static readonly Vector3 K0 = new Vector3(1.4f, 1.62f, -47.5f);
    static readonly Vector3 CesetSol = new Vector3(-6.4f, 0.5f, -38.4f), CesetSag = new Vector3(6.6f, 0.4f, -37.0f);
    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab", "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab"
    };

    class Zombi { public GameObject go; public Animator an; public Transform t; public string ad; public Vector3 hedef; public float hiz; public bool yuru; }
    static readonly List<Zombi> zombiler = new List<Zombi>();
    static Zombi z1, z2, z3, z4, z5;
    static readonly HashSet<string> yapildi = new HashSet<string>();

    static Vector3 kamPos = K0, bakis = K0 + Vector3.forward * 8f;
    static float roll;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} v{vKare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ara(float t, float a, float b) => Yum((t - a) / (b - a));

    public static void Run()
    {
        cikti = Arg("-fsOut") ?? "E:/ptz_out/fener_sinematik";
        mod = Arg("-fsMod") ?? "deneme";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || bitti) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = FPS; return; }
            if (kare < 60) return;
            if (!kuruldu) { Kur(); kuruldu = true; basKare = kare + 2; return; }
            if (kare < basKare) return;
            float t = (kare - basKare) / (float)FPS;
            Plan(t);
            Isik(t);
            KameraUygula(t);
            if (mod == "tam") Cek(t);
            else
            {
                foreach (float a in DenemeAnlari) if (Mathf.Abs(t - a) < 0.5f / FPS) { Cek(t); L($"deneme kare t={t:F2}"); }
            }
            if (t >= TSon) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        if (gm.gunSistemi != null) gm.gunSistemi.enabled = false;
        // oyuncu: hareket / girdi / silahlar kapali, kendi kamerasi kapali
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        if (fpc != null)
        {
            fpc.enabled = false;
            var cc = fpc.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            var pi = fpc.GetComponent<PlayerInput>(); if (pi != null) pi.enabled = false;
            var si = fpc.GetComponent<StarterAssetsInputs>(); if (si != null) si.enabled = false;
            // oyuncu kapsulu sahneden uzaga: zombi tetikleyicileri ona carpmasin
            fpc.transform.position = new Vector3(0f, -90f, 0f);
        }
        var oyuncuKam = gm.benimCam != null ? gm.benimCam : Camera.main;
        if (oyuncuKam != null)
        {
            foreach (var r in oyuncuKam.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            oyuncuKam.enabled = false;
        }
        int kapatilan = 0;
        foreach (var l in Object.FindObjectsOfType<Light>(true)) if (l.enabled) { l.enabled = false; kapatilan++; }
        // mavi bolge halkalari (JeneratorDestegi) ve isik cizgileri: yerde parlayan seritler sinematikte olmasin
        foreach (var jd in Object.FindObjectsOfType<JeneratorDestegi>()) jd.enabled = false;
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) if (!lr.name.StartsWith("Kablo")) lr.enabled = false;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true)) { var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = false; }
        // kendinden parlayan seyler (ikmal kutusu isik sutunu, emisif ilan panolari, unlit / additive malzemeler): zifiri karanlikta gorunmesin
        int emisif = 0;
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (!r.enabled || r.name.StartsWith("Kablo")) continue;
            bool parlak = false;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) continue;
                string sn = m.shader.name;
                if (sn.Contains("Unlit") || sn.Contains("Particles") || sn.Contains("Additive") || sn.Contains("Sprites")) { parlak = true; break; }
                if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f) { parlak = true; break; }
            }
            if (parlak) { r.enabled = false; emisif++; }
        }
        L("kendinden parlayan renderer kapatildi: " + emisif);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.006f, 0.008f, 0.013f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.06f;
        RenderSettings.fogColor = new Color(0.010f, 0.012f, 0.018f);

        var go = new GameObject("SinematikKam");
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.04f;
        cam.farClipPlane = 120f;
        cam.cullingMask = ~(1 << 5);
        cam.allowHDR = true;
        var ek = go.AddComponent<UniversalAdditionalCameraData>();
        ek.renderPostProcessing = true;
        ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ek.renderShadows = true;
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

        // post: gren, vinyet, renk sapmasi, soguk sikilmis renk, ACES
        var vg = new GameObject("SinematikVolume");
        var vol = vg.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 100f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var gren = prof.Add<FilmGrain>(true); gren.type.Override(FilmGrainLookup.Medium2); gren.intensity.Override(0.5f); gren.response.Override(0.8f);
        var vin = prof.Add<Vignette>(true); vin.intensity.Override(0.42f); vin.smoothness.Override(0.55f); vin.rounded.Override(false);
        var ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(0.22f);
        var renk = prof.Add<ColorAdjustments>(true); renk.contrast.Override(14f); renk.saturation.Override(-22f); renk.postExposure.Override(0.45f);
        var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.45f); bloom.threshold.Override(0.85f); bloom.scatter.Override(0.75f);
        var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        vol.profile = prof;

        // fener: kameranin sag altinda elde; ElFeneri degerleri
        var sg = new GameObject("Fener"); sg.transform.SetParent(cam.transform, false); sg.transform.localPosition = new Vector3(0.25f, -0.22f, 0.12f);
        spot = sg.AddComponent<Light>();
        spot.type = LightType.Spot; spot.spotAngle = 44f; spot.innerSpotAngle = 18f; spot.range = 36f; spot.intensity = 0f; spot.color = new Color(1f, 0.93f, 0.82f);
        spot.shadows = LightShadows.Soft; spot.shadowStrength = 0.95f; spot.shadowBias = 0.03f; spot.shadowNormalBias = 0.4f;
        var yg = new GameObject("Yayilma"); yg.transform.SetParent(cam.transform, false); yg.transform.localPosition = sg.transform.localPosition;
        yayilma = yg.AddComponent<Light>();
        yayilma.type = LightType.Spot; yayilma.spotAngle = 110f; yayilma.innerSpotAngle = 20f; yayilma.range = 20f; yayilma.intensity = 0f; yayilma.color = spot.color; yayilma.shadows = LightShadows.None;

        L($"kuruldu: isik kapatilan {kapatilan}, sis {RenderSettings.fogDensity}, mod {mod}");
    }

    // ---------------- zombiler ----------------
    static Zombi Koy(int prefab, string ad, Vector3 pos, float yaw, string durum = "Walk", float hiz = 1f, float zaman = 0f)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[prefab]);
        var go = Object.Instantiate(p, pos, Quaternion.Euler(0f, yaw, 0f));
        go.name = "Sinematik_" + ad;
        // kapali Dusman bile OnTrigger ile vurus korutini baslatiyordu (gameManager yok -> NullReference): bilesen tamamen kalkar
        foreach (var a in go.GetComponents<NavMeshAgent>()) Object.DestroyImmediate(a);
        foreach (var d in go.GetComponents<Dusman>()) Object.DestroyImmediate(d);
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (!(mb is ZeminOturtma)) mb.enabled = false;
        if (go.GetComponent<ZeminOturtma>() == null) go.AddComponent<ZeminOturtma>();
        var an = go.GetComponentInChildren<Animator>();
        if (an != null) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.fireEvents = false; an.Play(durum, 0, zaman); an.speed = hiz; }
        var z = new Zombi { go = go, an = an, t = go.transform, ad = ad, hiz = 0f };
        zombiler.Add(z);
        L($"zombi {ad}: {Path.GetFileNameWithoutExtension(Prefablar[prefab])} {pos} yaw {yaw} {durum} hiz {hiz}");
        return z;
    }

    static void Yerlestir(Zombi z, Vector3 pos, float yaw, string durum = null, float? hiz = null, float zaman = 0f)
    {
        if (z == null) return;
        z.t.position = pos; z.t.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (durum != null && z.an != null) z.an.Play(durum, 0, zaman);
        if (hiz.HasValue && z.an != null) z.an.speed = hiz.Value;
        z.yuru = false;
    }

    // kameraya dogru (ya da hedefe) yurusun
    static void Yuru(Zombi z, Vector3 hedef, float hiz, float animHiz = 1f)
    {
        if (z == null) return;
        z.hedef = hedef; z.hiz = hiz; z.yuru = true;
        if (z.an != null) { var st = z.an.GetCurrentAnimatorStateInfo(0); if (!st.IsName("Walk")) z.an.Play("Walk", 0, 0f); z.an.speed = animHiz; }
    }

    static void ZombileriIlerlet(float dt)
    {
        foreach (var z in zombiler)
        {
            if (!z.yuru) continue;
            Vector3 d = z.hedef - z.t.position; d.y = 0f;
            if (d.magnitude < 0.05f) continue;
            z.t.rotation = Quaternion.Slerp(z.t.rotation, Quaternion.LookRotation(d.normalized), dt * 6f);
            z.t.position += d.normalized * Mathf.Min(z.hiz * dt, d.magnitude);
        }
    }

    static Vector3 Kafa(Zombi z)
    {
        var k = z.an != null && z.an.isHuman ? z.an.GetBoneTransform(HumanBodyBones.Head) : null;
        return k != null ? k.position + Vector3.up * 0.06f : z.t.position + Vector3.up * 2.0f;
    }

    static float Yaw(Vector3 from, Vector3 to) { Vector3 d = to - from; d.y = 0f; return Quaternion.LookRotation(d.normalized).eulerAngles.y; }
    static Vector3 Yer(Vector3 p) => new Vector3(p.x, 0f, p.z);

    // ---------------- plan ----------------
    static bool Bir(string ad) { if (yapildi.Contains(ad)) return false; yapildi.Add(ad); return true; }

    static void Plan(float t)
    {
        float dt = 1f / FPS;
        // ---- kamera: yurume, bakislar ----
        if (t < TDusme)
        {
            float z = -47.5f + 4.0f * Ara(t, 1.3f, 6.0f);
            if (t >= 8.6f) z -= 1.0f * Ara(t, 8.6f, 9.4f);
            if (t >= 9.4f) z -= 1.0f * Ara(t, 9.4f, 9.9f);
            if (t >= 9.9f) z -= 0.7f * Ara(t, 9.9f, 10.6f);
            if (t >= 10.6f) z -= 0.6f * Ara(t, 10.6f, 12.0f);
            float yuruyor = t > 1.3f && t < 6.0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 1.3f) / 4.7f)) : 0f;
            kamPos = new Vector3(1.4f + 0.05f * Mathf.Sin(t * 1.3f), 1.62f + 0.035f * Mathf.Sin(t * 2f * Mathf.PI * 1.7f) * yuruyor, z);
            roll = 0f;
            Vector3 ileri = kamPos + new Vector3(-0.1f, -0.35f, 8f);
            Vector3 uzak = new Vector3(1.0f, 1.1f, -30f);
            Vector3 b = ileri;
            if (t < 2.4f) b = ileri;
            else if (t < 3.3f) b = Vector3.Lerp(ileri, CesetSol, Ara(t, 2.4f, 2.9f));
            else if (t < 4.2f) b = Vector3.Lerp(CesetSol, ileri, Ara(t, 3.3f, 3.9f));
            else if (t < 5.1f) b = Vector3.Lerp(ileri, CesetSag, Ara(t, 4.2f, 4.7f));
            else if (t < 6.0f) b = Vector3.Lerp(CesetSag, uzak, Ara(t, 5.1f, 5.8f));
            else if (t < TYuz - 0.3f) b = z1 != null ? z1.t.position + Vector3.up * 1.75f : uzak;
            else b = z1 != null ? Kafa(z1) : uzak;
            if (t >= TKes && t < TYuz - 0.3f) b = Vector3.Lerp(b, kamPos + new Vector3(0.3f, -0.2f, 6f), Ara(t, TKes, TKes + 0.6f));
            bakis = b;
        }
        else
        {
            // dusme: fener yere, kamera yan yatik, asfalt boyunca bakiyor
            float u = Ara(t, TDusme, TDusme + 0.3f);
            kamPos = Vector3.Lerp(new Vector3(1.5f, 1.62f, -46.9f), new Vector3(1.9f, 0.12f, -46.9f), u);
            roll = Mathf.Lerp(0f, 64f, u);
            bakis = Vector3.Lerp(kamPos + new Vector3(0f, 0.1f, 6f), new Vector3(3.6f, 0.25f, -40f), u);
        }

        // ---- zombiler ----
        if (t >= 4.3f && Bir("gecis"))
        {
            z5 = Koy(2, "gecen", new Vector3(-7.5f, 0f, -33f), 90f, "Walk", 1.4f, 0.2f);
            Yuru(z5, new Vector3(8f, 0f, -33.5f), 1.9f, 1.4f);
        }
        if (t >= 5.4f && z5 != null && Bir("gecenYok")) { Object.Destroy(z5.go); zombiler.Remove(z5); z5 = null; }
        if (t >= 5.6f && Bir("z1")) z1 = Koy(0, "ana", new Vector3(1.0f, 0f, -34f), 0f, "Walk", 0f, 0.35f);
        if (t >= 6.9f && t < 7.3f && z1 != null) z1.t.rotation = Quaternion.Euler(0f, Mathf.Lerp(0f, 180f, Ara(t, 6.9f, 7.3f)), 0f);
        if (t >= Kirpma[0].x && Bir("kirp1"))
        {
            Yerlestir(z1, new Vector3(1.0f, 0f, -37.5f), 180f, "Walk", 0f, 0.55f);
            z2 = Koy(1, "polis", new Vector3(-2.6f, 0f, -30f), 180f, "Walk", 0f, 0.1f);
            z3 = Koy(2, "asker", new Vector3(4.2f, 0f, -28f), 190f, "Walk", 0f, 0.7f);
        }
        if (t >= Kirpma[1].x && Bir("kirp2"))
        {
            Yerlestir(z1, new Vector3(1.2f, 0f, -40.3f), 180f, "Walk", 0f, 0.2f);
            Yerlestir(z2, new Vector3(-2.0f, 0f, -36f), 180f); Yuru(z2, new Vector3(0.3f, 0f, -44f), 0.7f, 0.9f);
            Yerlestir(z3, new Vector3(3.6f, 0f, -35f), 180f); Yuru(z3, new Vector3(2.4f, 0f, -44f), 0.7f, 0.9f);
            z4 = Koy(3, "ikinci", new Vector3(0f, 0f, -31f), 180f, "Walk", 0.9f, 0.5f); Yuru(z4, new Vector3(1.2f, 0f, -43f), 0.75f, 0.9f);
        }
        if (t >= Kirpma[2].x && Bir("kirp3"))
        {
            Yerlestir(z1, new Vector3(1.35f, 0f, -43.0f), 180f, "Walk", 0f, 0.62f);
            z1.t.rotation = Quaternion.Euler(0f, 180f, 11f);
        }
        if (t >= TSonum && Bir("yuru")) Yuru(z1, Yer(kamPos) + Vector3.forward * 0.6f, 0.75f, 0.85f);
        if (z1 != null && z1.yuru && t < TYuz - 0.3f) z1.hedef = Yer(kamPos) + Vector3.forward * 0.6f;
        if (t >= TYuz - 0.3f && Bir("yuz"))
        {
            Vector3 ileri = Vector3.ProjectOnPlane(bakis - kamPos, Vector3.up).normalized;
            Yerlestir(z1, Yer(kamPos) + ileri * 0.8f, Yaw(kamPos + ileri * 0.8f, kamPos), "Saldiri", 1.1f, 0.05f);
        }
        if (t >= TYer - 0.05f && Bir("yer"))
        {
            // yerde: bacaklar; ana zombi onumuzde durur, digerleri yanlardan gecer
            Yerlestir(z1, new Vector3(2.3f, 0f, -45.2f), 200f, "Walk", 0f, 0.5f);
            Yerlestir(z2, new Vector3(-0.6f, 0f, -39.5f), 180f); Yuru(z2, new Vector3(0.9f, 0f, -47.5f), 0.8f, 0.9f);
            Yerlestir(z3, new Vector3(4.8f, 0f, -40.5f), 190f); Yuru(z3, new Vector3(3.9f, 0f, -47.5f), 0.8f, 0.9f);
            Yerlestir(z4, new Vector3(1.6f, 0f, -36.5f), 180f); Yuru(z4, new Vector3(2.0f, 0f, -46.5f), 0.9f, 0.9f);
        }
        if (t >= 14.9f && Bir("uzer")) Yuru(z1, new Vector3(1.95f, 0f, -47.2f), 0.9f, 0.9f);
        ZombileriIlerlet(dt);
    }

    // ---------------- isik ----------------
    static void Isik(float t)
    {
        float L = 0f; bool viz = false;
        if (t >= TAc && t < TKes)
        {
            L = 1f;
            if (t < TAc + 0.32f) { L = Mathf.PerlinNoise(t * 60f, 1.3f) > 0.42f ? 1f : 0.25f; L *= Mathf.Clamp01((t - TAc) / 0.12f) * 0.75f + 0.25f; viz = true; }
            foreach (var k in Kirpma)
            {
                if (t >= k.x && t < k.x + k.y) L = 0f;
                else if (t >= k.x + k.y && t < k.x + k.y + 0.1f) L *= 0.55f + 0.45f * ((t - k.x - k.y) / 0.1f);
            }
            if (t >= TSonum)
            {
                float u = (t - TSonum) / (TKes - TSonum);
                L *= Mathf.Lerp(1f, 0.18f, u * u) * (0.75f + 0.25f * Mathf.PerlinNoise(t * 31f, 3.3f)) - (Mathf.PerlinNoise(t * 19f, 9.9f) > 0.8f ? 0.3f : 0f);
            }
        }
        else if (t >= TYuz && t < TYuz + TYuzSure) L = 1.3f;
        else if (t >= TYer && t < TSonOl)
        {
            float u = (t - TYer) / 0.3f;
            float acilis = u < 1f ? (Mathf.PerlinNoise(t * 47f, 2.2f) > 0.45f ? 1f : 0.2f) * u : 1f;
            float titrek = 0.6f + 0.3f * Mathf.PerlinNoise(t * 9f, 5.5f) - (Mathf.PerlinNoise(t * 23f, 8.1f) > 0.86f ? 0.4f : 0f);
            if (t >= 15.3f) titrek *= Mathf.PerlinNoise(t * 40f, 1f) > 0.35f ? 1f : 0.1f;
            L = Mathf.Clamp01(acilis * titrek) * (1f - Ara(t, TSonOl - 0.25f, TSonOl));
        }
        L = Mathf.Max(0f, L);
        spot.intensity = 28f * L;
        yayilma.intensity = 6f * L;
        spot.enabled = yayilma.enabled = L > 0.001f;
    }

    // ---------------- kamera ----------------
    static void KameraUygula(float t)
    {
        // el titremesi + korkunca artan sarsinti
        float korku = t > 7.3f && t < TDusme ? 1f + 1.2f * Ara(t, 7.3f, 10.6f) : (t >= TYer ? 0.35f : 1f);
        Vector3 tit = new Vector3(Mathf.PerlinNoise(t * 1.9f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.8f, t * 2.3f) - 0.5f, 0f) * 0.025f * korku
                    + new Vector3(Mathf.PerlinNoise(t * 11f, 4.4f) - 0.5f, Mathf.PerlinNoise(5.5f, t * 13f) - 0.5f, 0f) * 0.006f * korku;
        Vector3 pos = kamPos + tit;
        Vector3 d = bakis - pos;
        Quaternion q = Quaternion.LookRotation(d.normalized, Vector3.up);
        float yawN = (Mathf.PerlinNoise(t * 0.9f, 7.1f) - 0.5f) * 3.2f * korku + (Mathf.PerlinNoise(t * 7f, 2.2f) - 0.5f) * 0.9f * korku;
        float pitchN = (Mathf.PerlinNoise(3.3f, t * 1.1f) - 0.5f) * 2.4f * korku + (Mathf.PerlinNoise(9.1f, t * 8f) - 0.5f) * 0.7f * korku;
        cam.transform.position = pos;
        cam.transform.rotation = q * Quaternion.Euler(pitchN, yawN, roll + (Mathf.PerlinNoise(t * 1.4f, 11f) - 0.5f) * 1.5f * korku);
        // fener elde: kameradan biraz geri kalir
        spot.transform.localRotation = Quaternion.Euler((Mathf.PerlinNoise(t * 1.6f, 21f) - 0.5f) * 3f, (Mathf.PerlinNoise(t * 1.3f, 23f) - 0.5f) * 4f, 0f);
        yayilma.transform.localRotation = spot.transform.localRotation;
    }

    static void Cek(float t)
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        string ad = mod == "tam" ? $"f_{vKare:0000}.jpg" : "d_" + t.ToString("00.00").Replace(',', '_').Replace('.', '_') + ".jpg";
        File.WriteAllBytes(Path.Combine(cikti, ad), tex.EncodeToJPG(94));
        vKare++;
    }

    static void Bitir()
    {
        bitti = true;
        L($"BITTI kare={vKare} hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
