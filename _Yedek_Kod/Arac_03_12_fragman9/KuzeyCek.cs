using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada): 03.12 fragman 9 - bolum 3 KUZEY HATTI "yakinda" tanitim plani. KisKartCek'in (kart gorseli) sahnesi,
// hareketli: kamera yolda yavasca ilerler, suru tipiden kameraya yurur, dev arkada daha yavas, ortada tipi sertlesir.
// -kkOut <klasor> [-kkTipi 0.55] [-kkSure 7] (sn) [-kkIleri 4] (m). Cikti f_00000.jpg.. (30 fps, 1920x1080), olaylar.txt, zaman.txt
public static class KuzeyCek
{
    static string cikti;
    static int kare, vKare;
    static Camera kam;
    static float tipi = 0.55f, ark = 0f, sure = 7f, ileri = 4f;
    const int Bas = 80;
    static readonly List<(Transform t, float hiz)> yuruyenler = new List<(Transform, float)>();
    static readonly List<string> olaylar = new List<string>();
    static readonly List<string> zamanlar = new List<string>();
    static RenderTexture rt;
    static Texture2D tex;
    static Vector3 kamBas, bakBas;
    static readonly StringBuilder log = new StringBuilder();
    static Shader karli;
    static KarTaneleri kar;
    static ParticleSystem yakinPs;
    // fragman: tek yanan lamba sonda bir kerede soner (titremeden); -kkSonme cekim suresinin orani, <0 sonmez
    static Light lambaIsik;
    static Material ampulMat;
    static float sonme = 0.843f;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { log.AppendLine($"[{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "kis_kart_log.txt"), log.ToString()); }

    public static void Run()
    {
        cikti = Arg("-kkOut") ?? "X:/kis/kart3";
        if (Arg("-kkTipi") != null) tipi = float.Parse(Arg("-kkTipi"), System.Globalization.CultureInfo.InvariantCulture);
        if (Arg("-kkArk") != null) ark = float.Parse(Arg("-kkArk"), System.Globalization.CultureInfo.InvariantCulture);
        if (Arg("-kkSure") != null) sure = float.Parse(Arg("-kkSure"), System.Globalization.CultureInfo.InvariantCulture);
        if (Arg("-kkIleri") != null) ileri = float.Parse(Arg("-kkIleri"), System.Globalization.CultureInfo.InvariantCulture);
        if (Arg("-kkSonme") != null) sonme = float.Parse(Arg("-kkSonme"), System.Globalization.CultureInfo.InvariantCulture);
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Exception) L("[Exception] " + m.Split('\n')[0]); };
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
            if (kare == 5) Kur();
            if (kare == 6 && kar != null) kar.Doldur();
            if (kare < 6) return;
            // sürü ve dev her karede yürür (kök hareketi kapalı: elle ileri)
            float dt = 1f / 30f;
            foreach (var (t, hiz) in yuruyenler) if (t != null) t.position += t.forward * hiz * dt;
            if (kare < Bas) return;
            int n = Mathf.RoundToInt(sure * 30f);
            int i = kare - Bas;
            if (i == 0) { Olay("seg", "kuzey"); kamBas = kam.transform.position; bakBas = new Vector3(0.6f, 2.6f, 30f); }
            // kamera: yumuşak başlayıp yumuşak biten ileri kayış, bakış hafif aşağı iner (sürü büyür)
            float u = Mathf.Clamp01(i / (float)n);
            float s = u * u * (3f - 2f * u);
            kam.transform.position = kamBas + new Vector3(0f, -0.1f * s, ileri * s);
            kam.transform.LookAt(bakBas + new Vector3(0f, -0.5f * s, ileri * s));
            kam.fieldOfView = Mathf.Lerp(46f, 39f, s);
            // ortada tipi sertleşir, sonda biraz diner
            if (i == (int)(n * 0.45f) && kar != null) { kar.Hamle(1f); Olay("tipi", "1.0"); }
            if (i == (int)(n * 0.8f) && kar != null) { kar.Hamle(tipi); Olay("tipi", tipi.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)); }
            if (sonme >= 0f && i == (int)(n * sonme) && lambaIsik != null)
            {
                lambaIsik.enabled = false;
                if (ampulMat != null) ampulMat.SetColor("_BaseColor", new Color(0.06f, 0.05f, 0.045f));
                Olay("lamba_son", "");
            }
            KareCek();
            if (yakinPs != null && (i == 1 || i == n / 2)) L($"kar yakin parcacik {yakinPs.particleCount} (kare {i})");
            if (i >= n) Bitir(0);
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static Material Karli(Material m)
    {
        if (m == null) return null;
        var k = new Material(m) { name = "Karli_" + m.name };
        if (m.shader != null && m.shader.name == "Universal Render Pipeline/Lit") k.shader = karli;
        return k;
    }

    static void Karla(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(Karli).ToArray();
    }

    static GameObject Koy(string yol, Vector3 p, float yaw, Vector3? olcek = null, float gom = 0f)
    {
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (kalip == null) { L("YOK " + yol); return null; }
        // Poly Haven FBX'lerinin kökü 90 derece döndürülmüş: kendi dönüşü korunur, üstüne yalnız yön
        var go = (GameObject)Object.Instantiate(kalip, p - Vector3.up * gom, Quaternion.Euler(0f, yaw, 0f) * kalip.transform.rotation);
        if (olcek.HasValue) go.transform.localScale = olcek.Value;
        Karla(go);
        return go;
    }

    // zombi: betikleri ve yol ajanı kapalı, animatör varsayılan yürüyüşünde
    static void Olay(string tip, string d) { olaylar.Add($"{vKare}|{tip}|{d}"); }

    // zombi: betikleri ve yol ajanı kapalı, animatör varsayılan yürüyüşünde; yurume m/sn ile ileri itilir
    static void Zombi(string yol, Vector3 p, float yaw, float hiz = 1f, float yurume = 0.55f)
    {
        var kalip = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (kalip == null) { L("YOK " + yol); return; }
        var kap = new GameObject("Kap");
        kap.SetActive(false);
        var go = (GameObject)Object.Instantiate(kalip, p, Quaternion.Euler(0f, yaw, 0f), kap.transform);
        for (int tur = 0; tur < 4; tur++)
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) { try { Object.DestroyImmediate(mb); } catch { } }
        foreach (var ag in go.GetComponentsInChildren<NavMeshAgent>(true)) Object.DestroyImmediate(ag);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
        go.transform.SetParent(null, true);
        Object.Destroy(kap);
        var an = go.GetComponentInChildren<Animator>();
        if (an != null)
        {
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.speed = hiz;
            foreach (var prm in an.parameters) if (prm.type == AnimatorControllerParameterType.Float && prm.name == "Yuruyus") an.SetFloat(prm.name, UnityEngine.Random.Range(0f, 1f));
            an.Update(UnityEngine.Random.Range(0f, 2f));
        }
        yuruyenler.Add((go.transform, yurume * hiz));
    }

    static void Kur()
    {
        karli = Shader.Find("Karantina/Karli Lit");
        var h = KisMalzemeleri.Al();
        if (h != null && h.gurultu != null) Shader.SetGlobalTexture("_KarGurultu", h.gurultu);
        Shader.SetGlobalFloat("_KarMiktari", 1f);
        Shader.SetGlobalVector("_KarRengi", new Color(0.78f, 0.82f, 0.89f));
        Shader.SetGlobalVector("_KarAyar", new Vector4(0.38f, 0.3f, 0.11f, 1.25f));
        Shader.SetGlobalVector("_KarAyar2", new Vector4(0.08f, 0.3f, 0.12f, 0f));
        L("karli shader " + (karli != null) + ", gurultu " + (h != null && h.gurultu != null));

        // gece, ayaz: sis koyu mavi-gri, ortam düşük
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.2f, 0.225f, 0.27f);
        RenderSettings.fogDensity = 0.034f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.27f, 0.3f, 0.37f);
        RenderSettings.ambientEquatorColor = new Color(0.2f, 0.22f, 0.27f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.13f, 0.15f);
        var gokKaynak = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Sehir/Gokyuzu_Yagmur.mat");
        if (gokKaynak != null)
        {
            var gok = new Material(gokKaynak);
            gok.SetColor("_UstRenk", new Color(0.09f, 0.095f, 0.115f));
            gok.SetColor("_UfukRenk", new Color(0.24f, 0.25f, 0.29f));
            gok.SetColor("_BulutAcik", new Color(0.3f, 0.31f, 0.35f));
            gok.SetColor("_BulutKoyu", new Color(0.1f, 0.105f, 0.12f));
            gok.SetColor("_AksamRengi", new Color(0.12f, 0.16f, 0.2f));
            gok.SetFloat("_AksamGucu", 0.4f);
            gok.SetFloat("_SisUyumu", 0.85f);
            gok.SetColor("_SimsekRengi", new Color(0.6f, 0.8f, 0.86f));
            gok.SetFloat("_Simsek", ark);
            gok.SetVector("_SimsekYonu", new Vector4(0.55f, 0.1f, 0.83f, 0f));
            RenderSettings.skybox = gok;
        }
        var ay = new GameObject("Ay").AddComponent<Light>();
        ay.type = LightType.Directional;
        ay.color = new Color(0.58f, 0.67f, 0.82f);
        ay.intensity = 0.32f + 0.6f * ark;
        ay.shadows = LightShadows.Soft;
        ay.shadowStrength = 0.6f;
        ay.transform.rotation = Quaternion.Euler(28f, -150f, 0f);

        // zemin: kara gömülü yol (örtü lekelerinde koyu toprak / asfalt seçilir)
        var zeminMat = new Material(karli);
        zeminMat.SetColor("_BaseColor", new Color(0.16f, 0.15f, 0.14f));
        zeminMat.SetFloat("_Smoothness", 0.2f);
        var zemin = GameObject.CreatePrimitive(PrimitiveType.Plane);
        zemin.transform.localScale = new Vector3(40f, 1f, 40f);
        zemin.GetComponent<MeshRenderer>().sharedMaterial = zeminMat;
        // yol kenarında kürünmüş kar yığıntıları
        var rs = new System.Random(7);
        for (int i = 0; i < 18; i++)
        {
            bool sag = i % 2 == 0;
            float z = 4f + i * 4.2f + (float)rs.NextDouble() * 2f;
            float x = (sag ? 4.6f : -5.2f) + (float)(rs.NextDouble() - 0.5) * 1.4f;
            var y = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(y.GetComponent<Collider>());
            y.transform.position = new Vector3(x, -0.35f, z);
            y.transform.localScale = new Vector3(3.2f + (float)rs.NextDouble() * 2.5f, 1.3f + (float)rs.NextDouble() * 0.8f, 3.5f + (float)rs.NextDouble() * 3f);
            y.transform.rotation = Quaternion.Euler(0f, (float)rs.NextDouble() * 40f - 20f, 0f);
            y.GetComponent<MeshRenderer>().sharedMaterial = zeminMat;
        }

        // elektrik hattı: sağda ufka giden ahşap direkler, sarkık üç tel
        var direkMat = new Material(karli);
        direkMat.SetColor("_BaseColor", new Color(0.11f, 0.085f, 0.065f));
        direkMat.SetFloat("_Smoothness", 0.1f);
        var telMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        telMat.SetColor("_BaseColor", new Color(0.03f, 0.032f, 0.036f));
        var uclar = new List<Vector3[]>();
        for (int i = 0; i < 7; i++)
        {
            float z = 7f + i * 13f;
            var p = new Vector3(7.2f + i * 0.35f, 0f, z);
            float egim = (i % 3 == 1) ? 6f : (i == 4 ? -9f : 1.5f);
            var direk = new GameObject("Direk" + i).transform;
            direk.position = p;
            direk.rotation = Quaternion.Euler(0f, 0f, egim);
            var govde = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(govde.GetComponent<Collider>());
            govde.transform.SetParent(direk, false);
            govde.transform.localPosition = new Vector3(0f, 4.5f, 0f);
            govde.transform.localScale = new Vector3(0.26f, 4.5f, 0.26f);
            govde.GetComponent<MeshRenderer>().sharedMaterial = direkMat;
            var kol = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(kol.GetComponent<Collider>());
            kol.transform.SetParent(direk, false);
            kol.transform.localPosition = new Vector3(0f, 8.4f, 0f);
            kol.transform.localScale = new Vector3(2.4f, 0.16f, 0.16f);
            kol.GetComponent<MeshRenderer>().sharedMaterial = direkMat;
            uclar.Add(new[] { direk.TransformPoint(-1.05f, 8.5f, 0f), direk.TransformPoint(0f, 8.5f, 0f), direk.TransformPoint(1.05f, 8.5f, 0f) });
        }
        for (int i = 0; i + 1 < uclar.Count; i++)
            for (int t = 0; t < 3; t++)
            {
                // biri kopmuş: yerde sarkıyor
                bool kopuk = i == 3 && t == 2;
                var lr = new GameObject("Tel").AddComponent<LineRenderer>();
                lr.sharedMaterial = telMat;
                lr.widthMultiplier = 0.035f;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                const int N = 24;
                lr.positionCount = N;
                Vector3 a = uclar[i][t], b = kopuk ? uclar[i][t] + new Vector3(-1.5f, -8.3f, 6f) : uclar[i + 1][t];
                for (int k = 0; k < N; k++)
                {
                    float u = k / (N - 1f);
                    Vector3 q = Vector3.Lerp(a, b, u);
                    q.y -= (kopuk ? 2.2f : 1.25f) * 4f * u * (1f - u);
                    lr.SetPosition(k, q);
                }
            }

        // terk edilmiş araç, bariyerler, fıçılar, sandık: yarı gömülü
        const string K = "Assets/Prefab/Harita/Karantina/";
        Koy(K + "covered_car/covered_car.fbx", new Vector3(-4.2f, 0f, 10.5f), 24f, null, 0.18f);
        Koy(K + "concrete_road_barrier/concrete_road_barrier.fbx", new Vector3(-1.2f, 0f, 15.5f), 78f, null, 0.15f);
        Koy(K + "concrete_road_barrier_02/concrete_road_barrier_02.fbx", new Vector3(1.9f, 0f, 17.2f), 101f, null, 0.2f);
        Koy(K + "concrete_road_barrier/concrete_road_barrier.fbx", new Vector3(3.6f, 0f, 13.8f), 64f, null, 0.25f);
        Koy(K + "Barrel_01/Barrel_01.fbx", new Vector3(3.3f, 0f, 7.6f), 10f, null, 0.1f);
        Koy(K + "Barrel_02/Barrel_02.fbx", new Vector3(3.9f, 0f, 8.3f), 40f, null, 0.05f);
        var devrik = Koy(K + "barrel_03/barrel_03.fbx", new Vector3(-2.2f, 0.25f, 7.2f), 0f, null, 0f);
        if (devrik != null) devrik.transform.rotation = Quaternion.Euler(0f, 30f, 88f) * AssetDatabase.LoadAssetAtPath<GameObject>(K + "barrel_03/barrel_03.fbx").transform.rotation;
        Koy(K + "wooden_crate_01/wooden_crate_01.fbx", new Vector3(-5.6f, 0f, 16.5f), 15f, null, 0.2f);

        // tek yanan lamba (sodyum), ötekiler sönük
        var lamba = Koy(K + "street_lamp_01/street_lamp_01.fbx", new Vector3(-3.4f, 0f, 21f), 90f);
        var lamba2 = Koy(K + "street_lamp_01/street_lamp_01.fbx", new Vector3(-3.6f, 0f, 46f), 90f);
        if (lamba != null)
        {
            Bounds b = new Bounds(lamba.transform.position, Vector3.zero);
            foreach (var r in lamba.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var l = new GameObject("LambaIsigi").AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.64f, 0.3f);
            l.intensity = 16f;
            l.range = 15f;
            l.shadows = LightShadows.Soft;
            l.transform.position = new Vector3(b.center.x, b.max.y - 0.45f, b.center.z) + new Vector3(0.3f, 0f, 0f);
            var ampul = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(ampul.GetComponent<Collider>());
            ampul.transform.position = l.transform.position;
            ampul.transform.localScale = Vector3.one * 0.22f;
            var am = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            am.SetColor("_BaseColor", new Color(3f, 1.9f, 0.9f));
            ampul.GetComponent<MeshRenderer>().sharedMaterial = am;
            lambaIsik = l; ampulMat = am;
            L("lamba " + b.size.ToString("F2") + " isik " + l.transform.position);
        }

        // tipiden gelen sürü, arkada dev
        const string Z = "Assets/Prefab/Zombies/";
        string[] zombiler = { "copzombie_l_actisdato", "Warzombie F Pedroso", "Zombiegirl W Kurniawan", "Girlscout T Masuyama" };
        var zr = new System.Random(11);
        var yerler = new[] { new Vector3(-0.8f, 0f, 27f), new Vector3(1.6f, 0f, 30.5f), new Vector3(-2.6f, 0f, 33f), new Vector3(3.1f, 0f, 35.5f),
                             new Vector3(0.4f, 0f, 38f), new Vector3(-1.6f, 0f, 41f), new Vector3(2.2f, 0f, 43.5f), new Vector3(-3.4f, 0f, 46.5f),
                             new Vector3(0.9f, 0f, 49f) };
        for (int i = 0; i < yerler.Length; i++)
            Zombi(Z + zombiler[i % zombiler.Length] + ".prefab", yerler[i], 180f + (float)(zr.NextDouble() - 0.5) * 36f, 0.9f + (float)zr.NextDouble() * 0.2f);
        Zombi(Z + "Pumpkinhulk L Shaw.prefab", new Vector3(1.4f, 0f, 53f), 186f, 0.8f, 0.4f);
        // dev: tipide sürünün arkasında iri siluet
        var dev = GameObject.Find("Pumpkinhulk L Shaw(Clone)");
        if (dev != null) dev.transform.localScale *= 1.3f;

        // kamera: yolun ortasında, göz hizasından biraz alçak
        var go = new GameObject("KisKartKamerasi");
        kam = go.AddComponent<Camera>();
        kam.fieldOfView = 46f;
        kam.nearClipPlane = 0.1f;
        kam.farClipPlane = 400f;
        kam.allowHDR = true;
        kam.clearFlags = CameraClearFlags.Skybox;
        var veri = go.AddComponent<UniversalAdditionalCameraData>();
        veri.renderPostProcessing = true;
        veri.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        kam.transform.position = new Vector3(0.4f, 1.35f, 0f);
        kam.transform.LookAt(new Vector3(0.6f, 2.6f, 30f));
        kam.tag = "MainCamera";

        // renk: soğuk, soluk, karanlık kenar
        var hacim = new GameObject("Hacim").AddComponent<Volume>();
        hacim.isGlobal = true;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        var ca = prof.Add<ColorAdjustments>(true);
        ca.postExposure.Override(0.55f);
        ca.contrast.Override(18f);
        ca.saturation.Override(-35f);
        ca.colorFilter.Override(new Color(0.9f, 0.95f, 1f));
        var bl = prof.Add<Bloom>(true);
        bl.threshold.Override(0.9f);
        bl.intensity.Override(0.7f);
        bl.scatter.Override(0.75f);
        var vg = prof.Add<Vignette>(true);
        vg.intensity.Override(0.42f);
        vg.smoothness.Override(0.5f);
        var fg = prof.Add<FilmGrain>(true);
        fg.type.Override(FilmGrainLookup.Medium2);
        fg.intensity.Override(0.25f);
        hacim.sharedProfile = prof;

        kar = KarTaneleri.Kur("KisKartKar", new Vector2(-1.4f, 0.3f), 1.35f);
        if (kar != null)
        {
            kar.hedef = kam.transform;
            // fragman plani: hareketli karede taneler secilsin (oyunun kendi ayari degismez, yalniz bu cekim)
            var f = typeof(KarTaneleri).GetField("yakinHiz", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            // 1. deneme: tane sayisi siniri (13000 / 22x22 m) yogunlugu m3'te ~2'de tutuyordu -> kamera cevresi 12x12 m, sinir 60000
            if (f != null) f.SetValue(kar, 7000f);
            var yk = kar.transform.Find("Kar_Yakin");
            if (yk != null)
            {
                var ps = yk.GetComponent<ParticleSystem>();
                var ana = ps.main; ana.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f); ana.maxParticles = 60000;
                var sh = ps.shape; sh.scale = new Vector3(12f, 0.2f, 12f);
                yk.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.03f;
                // 3. deneme: 60000 sinirla bile kadrajda birkac tane vardi -> yakin taneler dogar dogmaz bir carpistiriciya degip olu; bu cekimde carpisma yok
                var col = ps.collision; col.enabled = false;
                yakinPs = ps;
            }
            kar.Hamle(0.01f); kar.Hamle(tipi);
            L("kar yakin hiz " + (f != null ? f.GetValue(kar) : "?"));
        }
        L($"kuruldu: tipi {tipi} ark {ark}");
    }

    static void KareCek()
    {
        if (rt == null)
        {
            rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        }
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, $"f_{vKare:00000}.jpg"), tex.EncodeToJPG(92));
        zamanlar.Add(Time.time.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
        vKare++;
    }

    static void Cek(string ad)
    {
        const int w = 2032, h = 1048;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        kam.targetTexture = rt;
        kam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        kam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        L("cekildi " + ad);
    }

    static void Bitir(int kod)
    {
        File.WriteAllLines(Path.Combine(cikti, "olaylar.txt"), olaylar);
        File.WriteAllLines(Path.Combine(cikti, "zaman.txt"), zamanlar);
        L("bitti " + kod + " kare " + vKare);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(kod);
    }
}
