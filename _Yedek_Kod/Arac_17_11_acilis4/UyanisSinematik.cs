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
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): acilis girisi 6. surum "UYANIS" - KarantinaSokagi'nda yerde uyanan sag kalan: goz kapaklari, bulanik gorus,
// donen kirmizi alarm isigi, cesedin basinda beslenen zombi, her isik turunda siste daha cok zombi, kalkinca fark edilme, ciglik, kosarak saldiri.
// -usOut <klasor> -usMod tam|deneme   cizelge: ses_uret6.py ile AYNI
public static class UyanisSinematik
{
    static string cikti, mod;
    static int kare, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Camera cam;
    static Light alarm, alarmNokta;
    static Transform alarmKok;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kuruldu, bitti;
    static float basKare = -1f;
    static DepthOfField dof;
    static Vignette vin;
    static ColorAdjustments renk;
    static Image ustKapak, altKapak;
    static RectTransform kapakKok;
    const int FPS = 30;

    // ---- cizelge (sn) ----
    const float TGoz1 = 1.3f, TKapan1 = 2.0f, TGoz2 = 2.8f, TKalk1 = 7.6f, TKalk2 = 8.8f, TTeneke = 9.7f, TDonus = 9.9f, TCiglik = 10.2f, TKos = 11.0f, TTemas = 12.0f, TKapan = 12.05f, TSon = 15.0f;
    // alarm 2.4 sn'de bir tur: 3.1 / 5.5 / 7.9 / 10.3 (ciglik aninda uzerinde) / 12.7
    const float AlarmPeriyot = 2.4f, AlarmFaz = 130f;
    static readonly float[] DenemeAnlari = { 1.6f, 1.9f, 2.9f, 3.3f, 4.6f, 5.7f, 7.0f, 8.1f, 9.0f, 9.8f, 10.15f, 10.6f, 11.3f, 11.6f, 11.9f, 12.1f, 12.3f, 13.0f };

    // ---- sahne (Karantina: kuzey +z; yerde sagimizdaki ceset Ceset_2 (4.6, -37)) ----
    static readonly Vector3 YatisPos = new Vector3(3.2f, 0.22f, -39.6f), YatisBakis = new Vector3(1.9f, 0.75f, -35.5f);
    static readonly Vector3 BeslenenPos = new Vector3(2.0f, 0f, -36.4f), CesetPos = new Vector3(1.4f, 0f, -35.7f);
    static readonly Vector3 AlarmPos = new Vector3(6.8f, 3.7f, -33.0f), LambaPos = new Vector3(5.6f, 4.3f, -37.5f);
    const float YatisRoll = 58f;
    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab", "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab"
    };
    // siste beliren zombiler: konum, prefab, belirme ani
    static readonly (Vector3 p, int pf, float t)[] Uzaktakiler =
    {
        (new Vector3(-1.2f, 0f, -27f), 1, 5.3f), (new Vector3(3.4f, 0f, -24f), 2, 5.3f),
        (new Vector3(-3.8f, 0f, -22f), 3, 7.6f), (new Vector3(1.0f, 0f, -19f), 1, 7.6f), (new Vector3(5.2f, 0f, -17f), 2, 7.7f), (new Vector3(-2.2f, 0f, -14f), 3, 7.7f),
    };

    class Zombi { public GameObject go; public Animator an; public Transform t; public string ad; public Vector3 hedef; public float hiz; public bool yuru; }
    static readonly List<Zombi> zombiler = new List<Zombi>();
    static Zombi beslenen;
    static readonly HashSet<string> yapildi = new HashSet<string>();

    static Vector3 kamPos = YatisPos, bakis = YatisBakis;
    static float roll = YatisRoll;
    static Light lamba;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} v{vKare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ara(float t, float a, float b) => Yum((t - a) / (b - a));

    public static void Run()
    {
        cikti = Arg("-usOut") ?? "E:/ptz_out/uyanis";
        mod = Arg("-usMod") ?? "deneme";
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
            if (kare % 15 == 0) EmisifKapat(true);   // sonradan dogan ikmal kutusu isik sutunu vb.
            Plan(t);
            Gozler(t);
            KameraUygula(t);
            if (mod == "tam") Cek(t);
            else foreach (float a in DenemeAnlari) if (Mathf.Abs(t - a) < 0.5f / FPS) { Cek(t); L($"deneme kare t={t:F2}"); }
            if (t >= TSon) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        // ikmal kutusu dogurucular (Health / MermiPoint / GranatePoint): 5 sn'de bir gokten kutu dusuruyordu; kapatmak yetmiyor (korutin / Invoke suruyor), bilesen silinir
        if (gm.HealthBox != null) Object.Destroy(gm.HealthBox);
        if (gm.AmmoBox != null) Object.Destroy(gm.AmmoBox);
        if (gm.GranateBoxSpawner != null) Object.Destroy(gm.GranateBoxSpawner);
        foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
        if (gm.gunSistemi != null) gm.gunSistemi.enabled = false;
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        if (fpc != null)
        {
            fpc.enabled = false;
            var cc = fpc.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
            var pi = fpc.GetComponent<PlayerInput>(); if (pi != null) pi.enabled = false;
            var si = fpc.GetComponent<StarterAssetsInputs>(); if (si != null) si.enabled = false;
            fpc.transform.position = new Vector3(0f, -90f, 0f);
        }
        var oyuncuKam = gm.benimCam != null ? gm.benimCam : Camera.main;
        if (oyuncuKam != null) { foreach (var r in oyuncuKam.GetComponentsInChildren<Renderer>(true)) r.enabled = false; oyuncuKam.enabled = false; }
        int kapatilan = 0;
        foreach (var l in Object.FindObjectsOfType<Light>(true)) if (l.enabled) { l.enabled = false; kapatilan++; }
        foreach (var jd in Object.FindObjectsOfType<JeneratorDestegi>()) jd.enabled = false;
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) if (!lr.name.StartsWith("Kablo")) lr.enabled = false;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true)) { var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = false; }
        // ikmal kutusu dogurucular vb. sonradan parlayan sey dogurmasin
        foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            string tn = mb.GetType().Name;
            if (tn.Contains("Kutu") || tn.Contains("Dogur") || tn.Contains("Ikmal")) mb.enabled = false;
        }
        int emisif = EmisifKapat();
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.022f, 0.027f, 0.042f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.038f;
        RenderSettings.fogColor = new Color(0.014f, 0.015f, 0.022f);

        var go = new GameObject("SinematikKam");
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.04f;
        cam.farClipPlane = 120f;
        cam.cullingMask = ~0;
        cam.allowHDR = true;
        var ek = go.AddComponent<UniversalAdditionalCameraData>();
        ek.renderPostProcessing = true;
        ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        ek.renderShadows = true;
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

        var vg = new GameObject("SinematikVolume");
        var vol = vg.AddComponent<Volume>();
        vol.isGlobal = true; vol.priority = 100f;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var gren = prof.Add<FilmGrain>(true); gren.type.Override(FilmGrainLookup.Medium2); gren.intensity.Override(0.45f); gren.response.Override(0.8f);
        vin = prof.Add<Vignette>(true); vin.intensity.Override(0.5f); vin.smoothness.Override(0.6f); vin.rounded.Override(false);
        var ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(0.3f);
        renk = prof.Add<ColorAdjustments>(true); renk.contrast.Override(16f); renk.saturation.Override(-30f); renk.postExposure.Override(0.5f);
        var bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.6f); bloom.threshold.Override(0.8f); bloom.scatter.Override(0.8f);
        var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        dof = prof.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(0.05f); dof.gaussianEnd.Override(0.3f); dof.gaussianMaxRadius.Override(1.5f); dof.highQualitySampling.Override(true);
        vol.profile = prof;

        // donen kirmizi alarm isigi (direkte): sokagi tarar
        alarmKok = new GameObject("AlarmKok").transform;
        alarmKok.position = AlarmPos;
        var ag = new GameObject("Alarm"); ag.transform.SetParent(alarmKok, false); ag.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
        alarm = ag.AddComponent<Light>();
        alarm.type = LightType.Spot; alarm.spotAngle = 55f; alarm.innerSpotAngle = 25f; alarm.range = 48f; alarm.intensity = 90f; alarm.color = new Color(1f, 0.08f, 0.04f);
        alarm.shadows = LightShadows.Soft; alarm.shadowStrength = 0.9f; alarm.shadowBias = 0.03f; alarm.shadowNormalBias = 0.4f;
        var ng = new GameObject("AlarmNokta"); ng.transform.SetParent(alarmKok, false);
        alarmNokta = ng.AddComponent<Light>();
        alarmNokta.type = LightType.Point; alarmNokta.range = 9f; alarmNokta.intensity = 3f; alarmNokta.color = alarm.color; alarmNokta.shadows = LightShadows.None;
        // hala yanan, titreyen tek sokak lambasi: sahnenin temel isigi
        var lg = new GameObject("Lamba"); lg.transform.position = LambaPos;
        lamba = lg.AddComponent<Light>();
        lamba.type = LightType.Point; lamba.range = 26f; lamba.intensity = 16f; lamba.color = new Color(1f, 0.78f, 0.5f);
        lamba.shadows = LightShadows.Soft; lamba.shadowStrength = 0.85f; lamba.shadowBias = 0.03f; lamba.shadowNormalBias = 0.4f;

        // goz kapaklari: kameraya bagli tuval (karelere girer)
        var cg = new GameObject("KapakTuval", typeof(RectTransform));
        var cv = cg.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.08f;
        var olcek = cg.AddComponent<CanvasScaler>(); olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; olcek.referenceResolution = new Vector2(1920f, 1080f);
        kapakKok = (RectTransform)cg.transform;
        ustKapak = Kapak("UstKapak", true); altKapak = Kapak("AltKapak", false);

        // cesetler: beslenenin altindaki + sagimizdaki ek ceset
        Ceset(0, CesetPos, 250f);
        Ceset(2, new Vector3(4.9f, 0f, -41.2f), 120f);
        beslenen = Koy(0, "beslenen", BeslenenPos, Yaw(BeslenenPos, CesetPos), "Saldiri", 0.55f, 0.1f);
        beslenen.t.position = BeslenenPos + Vector3.down * 0.74f;
        beslenen.t.rotation = Quaternion.Euler(28f, Yaw(BeslenenPos, CesetPos), 0f);
        var zo = beslenen.go.GetComponent<ZeminOturtma>(); if (zo != null) zo.enabled = false;
        L($"kuruldu: isik kapatilan {kapatilan}, emisif {emisif}, mod {mod}, beslenen ciglik klip {(beslenen.an != null ? beslenen.an.runtimeAnimatorController.name : "yok")}");
    }

    // kendinden parlayan seyler (ikmal kutusu isik sutunu, emisif ilan panolari, unlit / additive malzemeler): zifiri karanlikta gorunmesin
    static int EmisifKapat(bool logla = false)
    {
        int n = 0;
        var adlar = new List<string>();
        // sonradan dogan sey: isik (bizimkiler haric), partikul, cizgi, ikmal kutusu
        foreach (var l in Object.FindObjectsOfType<Light>()) if (l.enabled && l != alarm && l != alarmNokta && l != lamba) { l.enabled = false; n++; adlar.Add("isik:" + l.name); }
        foreach (var ps in Object.FindObjectsOfType<ParticleSystemRenderer>()) if (ps.enabled) { ps.enabled = false; n++; adlar.Add("partikul:" + ps.name); }
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>()) if (lr.enabled && !lr.name.StartsWith("Kablo")) { lr.enabled = false; n++; adlar.Add("cizgi:" + lr.name); }
        foreach (var k in Object.FindObjectsOfType<KutuGorseli>()) { adlar.Add("kutu:" + k.transform.root.name); Object.Destroy(k.transform.root.gameObject); n++; }   // kutu klonu kok nesne (ebeveynsiz Instantiate)
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (!r.enabled || r.name.StartsWith("Kablo") || r.name.StartsWith("Sinematik")) continue;
            if (r.GetComponentInParent<Animator>() != null) continue;
            bool parlak = false;
            // ikmal kutusu gorselleri (isik sutunu, duman) ve isaretler: adina gore
            for (var p = r.transform; p != null; p = p.parent)
                if (p.name.Contains("Kutu") || p.name.Contains("Sutun") || p.name.Contains("Isaret") || p.name.Contains("Isik")) { parlak = true; break; }
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) continue;
                string sn = m.shader.name;
                if (sn.Contains("Unlit") || sn.Contains("Particles") || sn.Contains("Additive") || sn.Contains("Sprites")) { parlak = true; break; }
                if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f) { parlak = true; break; }
                if (m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").maxColorComponent > 1.5f) { parlak = true; break; }
            }
            if (parlak) { r.enabled = false; n++; adlar.Add("emisif:" + r.name); }
        }
        if (logla && n > 0) L($"sonradan kapatilan {n}: " + string.Join(", ", adlar.Take(8)));
        return n;
    }

    // goz kapagi: ortasi hafif kemerli yumusak kenarli siyah levha
    static Image Kapak(string ad, bool ust)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(kapakKok, false);
        var im = go.AddComponent<Image>();
        im.sprite = KapakSprite(ust);
        im.color = Color.black;
        im.raycastTarget = false;
        var r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0.5f, ust ? 1f : 0f); r.anchorMax = r.anchorMin; r.pivot = new Vector2(0.5f, ust ? 1f : 0f);
        r.sizeDelta = new Vector2(2600f, 1400f);
        return im;
    }

    static Sprite ustSprite, altSprite;
    static Sprite KapakSprite(bool ust)
    {
        if (ust && ustSprite != null) return ustSprite;
        if (!ust && altSprite != null) return altSprite;
        const int w = 512, h = 256;
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;   // v 0 alt, 1 ust
                float kemer = 0.16f * (1f - 4f * (u - 0.5f) * (u - 0.5f));   // ortada daha acik (gozun badem bicimi)
                float kenar = 0.08f + kemer * 1.1f;   // saydam bant ortada %26, kenarlarda %8
                float d = ust ? v - kenar : (1f - v) - kenar;   // kapagin ic kenarina uzaklik (pozitif = kapak ici)
                float a = Yum(d / 0.07f + 0.5f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tx.SetPixels32(px); tx.Apply(false, true);
        var sp = Sprite.Create(tx, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        if (ust) ustSprite = sp; else altSprite = sp;
        return sp;
    }

    // ---------------- zombiler / cesetler ----------------
    static Zombi Koy(int prefab, string ad, Vector3 pos, float yaw, string durum = "Walk", float hiz = 1f, float zaman = 0f)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[prefab]);
        var go = Object.Instantiate(p, pos, Quaternion.Euler(0f, yaw, 0f));
        go.name = "Sinematik_" + ad;
        BilesenleriSok(go);
        if (go.GetComponent<ZeminOturtma>() == null) go.AddComponent<ZeminOturtma>();
        var an = go.GetComponentInChildren<Animator>();
        if (an != null) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.fireEvents = false; an.Play(durum, 0, zaman); an.speed = hiz; }
        var z = new Zombi { go = go, an = an, t = go.transform, ad = ad, hiz = 0f };
        zombiler.Add(z);
        L($"zombi {ad}: {Path.GetFileNameWithoutExtension(Prefablar[prefab])} {pos} yaw {yaw:F0} {durum} hiz {hiz}");
        return z;
    }

    // oyun scriptleri (Dusman, CiglikliKosucu, NavMeshAgent...) bagimlilik sirasiyla sokulur: kapali Dusman bile OnTrigger ile korutin baslatiyordu
    static void BilesenleriSok(GameObject go)
    {
        foreach (var a in go.GetComponents<NavMeshAgent>()) Object.DestroyImmediate(a);
        var kalan = new List<MonoBehaviour>(go.GetComponents<MonoBehaviour>().Where(m => m != null && !(m is ZeminOturtma)));
        for (int tur = 0; tur < 6 && kalan.Count > 0; tur++)
        {
            foreach (var mb in kalan.ToArray())
            {
                // baska biri bunu RequireComponent ile istiyorsa once o gitsin
                bool istenen = kalan.Any(o => o != mb && o.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>()
                    .Any(rc => (rc.m_Type0 != null && rc.m_Type0.IsAssignableFrom(mb.GetType())) || (rc.m_Type1 != null && rc.m_Type1.IsAssignableFrom(mb.GetType())) || (rc.m_Type2 != null && rc.m_Type2.IsAssignableFrom(mb.GetType()))));
                if (istenen) continue;
                Object.DestroyImmediate(mb);
                kalan.Remove(mb);
            }
        }
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null && !(mb is ZeminOturtma)) mb.enabled = false;
    }

    // olum pozunda donmus zombi (kok hareketiyle klibin sonuna kadar sarilir)
    static void Ceset(int prefab, Vector3 pos, float yaw)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[prefab]);
        var go = Object.Instantiate(p, pos, Quaternion.Euler(0f, yaw, 0f));
        go.name = "Sinematik_ceset";
        BilesenleriSok(go);
        var zo = go.GetComponent<ZeminOturtma>(); if (zo != null) zo.enabled = false;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        var an = go.GetComponentInChildren<Animator>();
        if (an == null) return;
        an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = true; an.fireEvents = false;
        an.Rebind(); an.Play("Death", 0, 0f); an.Update(0f);
        float sure = an.GetCurrentAnimatorStateInfo(0).length;
        for (float t = 0f; t < sure - 0.001f; t += 1f / 60f) an.Update(Mathf.Min(1f / 60f, sure - t));
        an.speed = 0f;
        // zemine: en alt nokta
        float enAlt = float.MaxValue;
        foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) enAlt = Mathf.Min(enAlt, s.bounds.min.y);
        if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f, ~0, QueryTriggerInteraction.Ignore)) go.transform.position += Vector3.up * (h.point.y - enAlt + 0.01f);
        L($"ceset: {Path.GetFileNameWithoutExtension(Prefablar[prefab])} {pos} (klip {sure:F2} sn)");
    }

    static void Yerlestir(Zombi z, Vector3 pos, float yaw, string durum = null, float? hiz = null, float zaman = 0f)
    {
        if (z == null) return;
        z.t.position = pos; z.t.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (durum != null && z.an != null) z.an.Play(durum, 0, zaman);
        if (hiz.HasValue && z.an != null) z.an.speed = hiz.Value;
        z.yuru = false;
    }

    static void Yuru(Zombi z, Vector3 hedef, float hiz, string durum = "Walk", float animHiz = 1f)
    {
        if (z == null) return;
        z.hedef = hedef; z.hiz = hiz; z.yuru = true;
        if (z.an != null) { var st = z.an.GetCurrentAnimatorStateInfo(0); if (!st.IsName(durum)) z.an.Play(durum, 0, 0f); z.an.speed = animHiz; }
    }

    static void ZombileriIlerlet(float dt)
    {
        foreach (var z in zombiler)
        {
            if (!z.yuru) continue;
            Vector3 d = z.hedef - z.t.position; d.y = 0f;
            if (d.magnitude < 0.05f) continue;
            z.t.rotation = Quaternion.Slerp(z.t.rotation, Quaternion.LookRotation(d.normalized), dt * 8f);
            z.t.position += d.normalized * Mathf.Min(z.hiz * dt, d.magnitude);
        }
    }

    static float Yaw(Vector3 from, Vector3 to) { Vector3 d = to - from; d.y = 0f; return Quaternion.LookRotation(d.normalized).eulerAngles.y; }
    static Vector3 Yer(Vector3 p) => new Vector3(p.x, 0f, p.z);
    static Vector3 Kafa(Zombi z)
    {
        var k = z.an != null && z.an.isHuman ? z.an.GetBoneTransform(HumanBodyBones.Head) : null;
        return k != null ? k.position + Vector3.up * 0.06f : z.t.position + Vector3.up * 2.0f;
    }
    static bool Bir(string ad) { if (yapildi.Contains(ad)) return false; yapildi.Add(ad); return true; }

    // ---------------- plan ----------------
    static void Plan(float t)
    {
        float dt = 1f / FPS;
        // alarm isigi donuyor
        alarmKok.rotation = Quaternion.Euler(0f, AlarmFaz + 360f * t / AlarmPeriyot, 0f);

        // ---- kamera ----
        // lamba titrer
        lamba.intensity = 16f * (0.82f + 0.18f * Mathf.PerlinNoise(t * 13f, 2f)) * (Mathf.PerlinNoise(t * 4f, 9f) > 0.22f ? 1f : 0.25f);
        if (t < TKalk1)
        {
            kamPos = YatisPos + new Vector3(0f, 0.012f * Mathf.Sin(t * 2.1f), 0f);
            roll = YatisRoll + 2f * Mathf.Sin(t * 0.7f);
            bakis = YatisBakis + new Vector3(0.3f * Mathf.Sin(t * 0.5f), 0.1f * Mathf.Sin(t * 0.9f), 0f);
        }
        else if (t < TTemas)
        {
            float u1 = Ara(t, TKalk1, TKalk1 + 1.0f), u2 = Ara(t, TKalk2, TKalk2 + 0.8f);
            float y = Mathf.Lerp(0.22f, 0.95f, u1); y = Mathf.Lerp(y, 1.52f, u2);
            // kalkarken sendeleme
            float sendele = (1f - u2) * u1 * 0.05f * Mathf.Sin(t * 9f);
            kamPos = new Vector3(YatisPos.x + sendele, y, YatisPos.z + 0.3f * u1);
            roll = Mathf.Lerp(YatisRoll, 20f, u1); roll = Mathf.Lerp(roll, 0f, u2);
            Vector3 b = Vector3.Lerp(YatisBakis, Yer(BeslenenPos) + Vector3.up * 1.2f, u1);
            if (t >= TDonus && beslenen != null) b = Vector3.Lerp(b, Kafa(beslenen), Ara(t, TDonus, TDonus + 0.4f));
            // kosarken geri sendeleme
            if (t >= TKos) kamPos += new Vector3(0f, -0.05f * Ara(t, TKos, TTemas), -0.6f * Ara(t, TKos, TTemas));
            bakis = b;
        }
        else
        {
            // carpma: geriye duser, bakis yukari
            float u = Ara(t, TTemas, TTemas + 0.35f);
            kamPos = Vector3.Lerp(new Vector3(YatisPos.x, 1.47f, YatisPos.z - 0.3f), new Vector3(YatisPos.x + 0.2f, 0.6f, YatisPos.z - 1.0f), u);
            roll = Mathf.Lerp(0f, -25f, u);
            bakis = beslenen != null ? Kafa(beslenen) : kamPos + Vector3.forward;
        }

        // ---- zombiler ----
        foreach (var uz in Uzaktakiler)
        {
            string ad = "uzak_" + uz.p.x.ToString("F1") + "_" + uz.p.z.ToString("F0");
            if (t >= uz.t && Bir(ad))
            {
                var z = Koy(uz.pf, ad, uz.p, Yaw(uz.p, YatisPos) + UnityEngine.Random.Range(-25f, 25f), "Walk", 0.35f, UnityEngine.Random.value);
                Yuru(z, Yer(YatisPos), 0.22f, "Walk", 0.35f);   // sisin icinde surunerek yaklasir
            }
        }
        if (t >= TDonus && t <= TDonus + 0.35f && beslenen != null)
        {
            // fark etti: dogrulur, bize doner (sadece bu 0.3 sn; sonra konumu serbest, yoksa kosu her kare sifirlaniyordu)
            float u = Ara(t, TDonus, TDonus + 0.3f);
            beslenen.t.position = Vector3.Lerp(BeslenenPos + Vector3.down * 0.74f, BeslenenPos, u);
            beslenen.t.rotation = Quaternion.Euler(Mathf.Lerp(28f, 0f, u), Mathf.LerpAngle(Yaw(BeslenenPos, CesetPos), Yaw(BeslenenPos, YatisPos), u), 0f);
            // dogrulurken saldiri klibi oynamaya devam eder (donuk yuruyus pozu havada asili gibi duruyordu)
            if (Bir("donus")) { beslenen.an.speed = 0.9f; var zo = beslenen.go.GetComponent<ZeminOturtma>(); if (zo != null) zo.enabled = true; }
        }
        if (t >= TCiglik && Bir("ciglik") && beslenen != null) { beslenen.an.Play("Scream", 0, 0f); beslenen.an.speed = 1f; beslenen.an.Update(0f); L("ciglik klibi " + beslenen.an.GetCurrentAnimatorStateInfo(0).length.ToString("F2") + " / " + (beslenen.an.GetCurrentAnimatorClipInfo(0).Length > 0 ? beslenen.an.GetCurrentAnimatorClipInfo(0)[0].clip.name + " " + beslenen.an.GetCurrentAnimatorClipInfo(0)[0].clip.length.ToString("F2") : "klip yok")); }
        if (t >= TCiglik + 0.3f && Bir("suru"))
            foreach (var z in zombiler) if (z != beslenen) Yuru(z, Yer(YatisPos), 1.1f, "Walk", 1.0f);
        if (t >= TKos && Bir("kos") && beslenen != null) Yuru(beslenen, Yer(kamPos) + (Yer(BeslenenPos) - Yer(kamPos)).normalized * 0.55f, 5.2f, "Run", 1.25f);
        if (beslenen != null && beslenen.yuru) beslenen.hedef = Yer(kamPos) + (Yer(beslenen.t.position) - Yer(kamPos)).normalized * 0.55f;
        if (t >= TTemas && Bir("temas") && beslenen != null)
        {
            // temas: ne olursa olsun bir karis onumuzde (kosu kok hareketi / mesafe sapmasi olmasin)
            L($"temas: zombi mesafesi {Vector3.Distance(Yer(beslenen.t.position), Yer(kamPos)):F2} m");
            Vector3 ileri = Vector3.ProjectOnPlane(bakis - kamPos, Vector3.up).normalized;
            beslenen.yuru = false;
            beslenen.t.position = Yer(kamPos) + ileri * 0.7f;
            beslenen.t.rotation = Quaternion.Euler(0f, Yaw(beslenen.t.position, kamPos), 0f);
            beslenen.an.Play("Saldiri", 0, 0.05f); beslenen.an.speed = 1.3f;
        }
        ZombileriIlerlet(dt);
    }

    // ---------------- goz kapaklari + bulaniklik ----------------
    static float acik;   // 0 kapali .. 1 tam acik
    static void Gozler(float t)
    {
        float a = 0f;
        if (t < TGoz1) a = 0f;
        else if (t < TKapan1) a = 0.36f * Ara(t, TGoz1, TGoz1 + 0.55f);
        else if (t < TGoz2) a = 0.36f * (1f - Ara(t, TKapan1, TKapan1 + 0.3f));
        else if (t < TKalk1) a = Mathf.Lerp(0.62f * Ara(t, TGoz2, TGoz2 + 0.8f), 0.9f, Ara(t, TGoz2 + 1.2f, 5.2f)) * (Mathf.Repeat(t, 3.1f) < 0.12f && t > 4.0f ? 0.3f : 1f);
        else if (t < TKapan) a = Mathf.Lerp(0.9f, 1f, Ara(t, TKalk1, TKalk2 + 0.8f)) * (Mathf.Repeat(t, 2.7f) < 0.1f ? 0.5f : 1f);
        else a = 1f - Ara(t, TKapan, TKapan + 0.28f);
        acik = a;
        // kapak levhasi 1400 yuksek, ortada alt 358 px saydam: a=0'da iki kapak ortada bindirerek kapanir, a=1'de ekran disi
        float y = 460f + 750f * a;
        ustKapak.rectTransform.anchoredPosition = new Vector2(0f, y);
        altKapak.rectTransform.anchoredPosition = new Vector2(0f, -y);
        // bulaniklik: uyanirken tam, kalkinca acilir; carpmada tekrar
        float net = t < TGoz2 ? 0f : Ara(t, TGoz2, 7.4f);
        if (t >= TTemas) net = 1f - 0.6f * Ara(t, TTemas, TTemas + 0.3f);
        dof.gaussianEnd.Override(Mathf.Lerp(0.3f, 40f, net * net));
        dof.gaussianMaxRadius.Override(Mathf.Lerp(1.5f, 0.6f, net));
        vin.intensity.Override(Mathf.Lerp(0.62f, 0.42f, net));
        renk.saturation.Override(Mathf.Lerp(-55f, -25f, net));
        renk.postExposure.Override(Mathf.Lerp(0.2f, 0.55f, Ara(t, TGoz2, 6f)));
    }

    // ---------------- kamera ----------------
    static void KameraUygula(float t)
    {
        float korku = t < TKalk1 ? 0.5f : (t < TDonus ? 1f : 2.2f);
        Vector3 tit = new Vector3(Mathf.PerlinNoise(t * 1.9f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.8f, t * 2.3f) - 0.5f, 0f) * 0.02f * korku
                    + new Vector3(Mathf.PerlinNoise(t * 11f, 4.4f) - 0.5f, Mathf.PerlinNoise(5.5f, t * 13f) - 0.5f, 0f) * 0.006f * korku;
        Vector3 pos = kamPos + tit;
        Vector3 d = bakis - pos;
        Quaternion q = Quaternion.LookRotation(d.normalized, Vector3.up);
        float yawN = (Mathf.PerlinNoise(t * 0.9f, 7.1f) - 0.5f) * 3f * korku + (Mathf.PerlinNoise(t * 7f, 2.2f) - 0.5f) * 0.8f * korku;
        float pitchN = (Mathf.PerlinNoise(3.3f, t * 1.1f) - 0.5f) * 2.4f * korku + (Mathf.PerlinNoise(9.1f, t * 8f) - 0.5f) * 0.7f * korku;
        cam.transform.position = pos;
        cam.transform.rotation = q * Quaternion.Euler(pitchN, yawN, roll + (Mathf.PerlinNoise(t * 1.4f, 11f) - 0.5f) * 1.5f * korku);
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
