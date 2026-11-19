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

// GECICI (sadece kopyada, ses kapali): acilis girisi 7. surum "SEBEKE" - bolgenin barikatinda nobetteyiz, jeneratore bagli sokak lambalari uzaktan yakina
// tek tek olur; her lambanin son titremelerinde altinda figurler belirir (karanlikta ilerleyen stop-motion), projektorler de olunce zifiri karanlik,
// kivilcim, jeneratorun yeniden calismasiyla butun isiklar ayni anda yanar: sokak dolu, en yakini barikatin ustunden atlar.  -ssOut <klasor> -ssMod tam|deneme
public static class SebekeSinematik
{
    static string cikti, mod;
    static int kare, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kuruldu, bitti;
    static int basKare = -1;
    static Vignette vin; static ColorAdjustments renk; static Bloom bloom; static FilmGrain gren;
    static Image perde;
    static Material parlakMat;
    static Light kivilcim, dolgu;
    static Transform kivilcimHalo;
    static MaterialPropertyBlock mpb;
    static System.Random rastgele = new System.Random(1707);
    const int FPS = 30;

    // ---- cizelge (sn) = ses_uret7.py ile AYNI ----
    const float TPerde = 1.4f;                                   // siyah perde acilir
    const float TKivilcim = 14.0f;                               // karanlikta kivilcim (2 kare)
    const float TKick = 15.55f, TIsik = 15.75f, TSaldiri = 16.15f, TKes = 16.8f, TSon = 19.5f;
    // deneme kareleri (kare no, 30 fps): titremelerin ACIK anlari secildi
    static readonly int[] DenemeKareleri = { 24, 60, 99, 138, 148, 193, 198, 231, 259, 292, 298, 331, 337, 369, 375, 405, 421, 474, 483, 489, 494, 525 };

    // ---- kamera: barikatin sag ucunun arkasinda (barikat araligi x 2-3), sokagin ortasina bakar ----
    static readonly Vector3 KamBas = new Vector3(3.0f, 1.62f, -42.6f);
    static readonly Vector3 BakisHedef = new Vector3(1.2f, 1.25f, -10f);
    const float Fov = 50f;
    // projektorler sokagin ortasina cevrilir (sahnede duvar boyunca bakiyorlar)
    static readonly Vector3 ProjHedef = new Vector3(0.5f, 0.7f, -24f);

    // ---- lambalar (sahnedeki SokakLambasi, konumla bulunur); tBas titreme baslar, tOl olur ----
    class Lamba
    {
        public string ad; public Vector3 arama; public float tBas, tOl; public bool buyuk, golge;
        public SokakLambasi sl; public Light[] isiklar; public float[] tam; public Renderer[] parlayan; public int[] sira;
        public float seviye = 1f; public int flas = -1;
        public Transform halo, huzme; public Vector3 ampul; public float haloBoy = 0.9f, huzmeAlfa = 0.2f;
        public List<Figur> grup = new List<Figur>();
        public float adim = 0.7f;
    }
    static readonly Lamba[] lambalar =
    {
        new Lamba { ad = "Le", arama = new Vector3(5.75f, 0.15f, 26f), tBas = 1.5f, tOl = 2.0f },
        new Lamba { ad = "Ld", arama = new Vector3(-5.75f, 0.15f, 15f), tBas = 3.0f, tOl = 3.5f },
        new Lamba { ad = "Lc", arama = new Vector3(5.75f, 0.15f, -3f), tBas = 4.4f, tOl = 5.1f, buyuk = true },
        new Lamba { ad = "Lb", arama = new Vector3(-5.75f, 0.15f, -20f), tBas = 6.0f, tOl = 6.8f, buyuk = true, golge = true },
        new Lamba { ad = "DuvarSag", arama = new Vector3(9f, 2.5f, -26.8f), tBas = 7.3f, tOl = 7.95f, buyuk = true, golge = true, haloBoy = 0.55f, huzmeAlfa = 0.12f },
        new Lamba { ad = "DuvarSol", arama = new Vector3(-8.99f, 2.5f, -30.2f), tBas = 8.25f, tOl = 8.9f, buyuk = true, golge = true, haloBoy = 0.55f, huzmeAlfa = 0.12f },
        new Lamba { ad = "La", arama = new Vector3(5.75f, 0.15f, -38f), tBas = 9.2f, tOl = 10.1f, buyuk = true, golge = true, haloBoy = 1.1f },
        new Lamba { ad = "ProjSol", arama = new Vector3(-9f, 5.4f, -43.5f), tBas = 10.6f, tOl = 11.4f, buyuk = true, haloBoy = 1.4f, huzmeAlfa = 0.10f, adim = 0.5f },
        new Lamba { ad = "ProjSag", arama = new Vector3(9f, 5.4f, -43.5f), tBas = 11.75f, tOl = 12.6f, buyuk = true, haloBoy = 1.4f, huzmeAlfa = 0.10f, adim = 0.4f },
        new Lamba { ad = "Arka", arama = new Vector3(-5.75f, 0.15f, -55f), tBas = 12.9f, tOl = 13.3f },
    };
    // titreme desenleri (sure, seviye): acik = seviye > 0.5; flas sayaci acik parcalarla artar
    static readonly (float d, float l)[] DesenBuyuk = { (0.10f, 0.3f), (0.06f, 1f), (0.08f, 0f), (0.10f, 1f), (0.12f, 0f), (0.05f, 1.25f), (0.03f, 0.25f), (0.09f, 1f), (0.14f, 0f), (0.07f, 0.9f), (0.06f, 0f), (0.05f, 1f), (0.05f, 0.35f) };
    static readonly (float d, float l)[] DesenKucuk = { (0.08f, 0.3f), (0.06f, 1f), (0.09f, 0f), (0.07f, 1f), (0.10f, 0f), (0.05f, 1.1f), (0.05f, 0f) };

    // ---- zombiler ----
    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab", "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab",
        "Assets/Prefab/Zombies/Parasite L Starkie.prefab", "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab", "Assets/Prefab/Zombies/enes_baba.prefab"
    };
    static readonly float[] DurusFazi = new float[7];   // Walk klibinde ayaklarin en yakin oldugu an (duran poz)
    class Figur
    {
        public GameObject go; public Animator an; public Transform t; public int pf; public string ad;
        public float x, d0, d1, d2, d3, d4;     // serit (x) ve kameraya uzakliklar: ilk belirme, projektor sol, projektor sag, kivilcim, son
        public float govdeYaw;                  // kameraya gore govde sapmasi (kafa yine bize bakar)
        public float faz;                       // bu flasin yuruyus fazi
        public bool yuru; public Vector3 hedef; public float hiz;
        public bool gorunur;
    }
    static readonly List<Figur> figurler = new List<Figur>();
    static Figur atlayan, hulk, boss;
    static readonly HashSet<string> yapildi = new HashSet<string>();
    static Vector3 kamPos = KamBas, bakis = BakisHedef;
    static float roll;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} v{vKare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static float Yum(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Ara(float t, float a, float b) => Yum((t - a) / (b - a));
    static float R(float a, float b) => a + (float)rastgele.NextDouble() * (b - a);
    static bool Bir(string ad) { if (yapildi.Contains(ad)) return false; yapildi.Add(ad); return true; }

    public static void Run()
    {
        cikti = Arg("-ssOut") ?? "E:/ptz_out/sebeke";
        mod = Arg("-ssMod") ?? "deneme";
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
            if (kare % 15 == 0) EmisifKapat(true);
            OrtamUygula();
            Plan(t);
            Lambalar(t);
            Kamera(t);
            Perde(t);
            if (mod == "tam") Cek(t);
            else if (Array.IndexOf(DenemeKareleri, kare - basKare) >= 0) { Cek(t); L($"deneme kare t={t:F2}"); }
            if (t >= TSon) Bitir();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    // ---------------- kurulum ----------------
    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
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
        // sahne sistemleri: gece / gunduz, gokyuzu, ortam, sebeke, lamba scriptleri, kutular -> hepsi elimizde
        foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            string tn = mb.GetType().Name;
            if (tn.Contains("Gece") || tn.Contains("Gokyuzu") || tn.Contains("Ortam") || tn.Contains("Yagmur") || tn.Contains("Atmosfer") || tn.Contains("Kutu") || tn.Contains("Dogur") || tn.Contains("Ikmal") || tn.Contains("Sebeke") || tn == "SokakLambasi" || tn.Contains("Jenerator"))
                mb.enabled = false;
        }
        int kapatilan = 0;
        foreach (var l in Object.FindObjectsOfType<Light>(true)) if (l.enabled) { l.enabled = false; kapatilan++; }
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) if (!lr.name.StartsWith("Kablo")) lr.enabled = false;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true)) { var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = false; }
        int emisif = EmisifKapat();
        OrtamUygula();
        foreach (var s in Object.FindObjectsOfType<SavunmaNoktasi>()) L($"jenerator {s.name} {s.transform.position}");
        // barikat / engel taramasi (kameranin onu)
        var tarama = new StringBuilder("engeller: ");
        for (float z = -41.5f; z <= -35f; z += 0.5f) for (float x = -4f; x <= 6f; x += 0.5f)
                if (Physics.Raycast(new Vector3(x, 4f, z), Vector3.down, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore) && h.point.y > 0.3f) tarama.Append($"({x:F1},{h.point.y:F1},{z:F1}){h.collider.name} ");
        L(tarama.ToString());

        // kamera + post
        var go = new GameObject("SinematikKam");
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = RenderSettings.fogColor;
        cam.fieldOfView = Fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 160f;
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
        gren = prof.Add<FilmGrain>(true); gren.type.Override(FilmGrainLookup.Medium1); gren.intensity.Override(0.32f); gren.response.Override(0.85f);
        vin = prof.Add<Vignette>(true); vin.intensity.Override(0.38f); vin.smoothness.Override(0.55f); vin.rounded.Override(false);
        var ca = prof.Add<ChromaticAberration>(true); ca.intensity.Override(0.12f);
        renk = prof.Add<ColorAdjustments>(true); renk.contrast.Override(12f); renk.saturation.Override(-18f); renk.postExposure.Override(0.35f);
        bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.9f); bloom.threshold.Override(0.85f); bloom.scatter.Override(0.72f);
        var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        vol.profile = prof;

        // siyah perde (baslangic) : kameraya bagli tuval
        var cg = new GameObject("PerdeTuval", typeof(RectTransform));
        var cv = cg.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.1f;
        var olcek = cg.AddComponent<CanvasScaler>(); olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; olcek.referenceResolution = new Vector2(1920f, 1080f);
        var pg = new GameObject("Perde", typeof(RectTransform)); pg.transform.SetParent(cg.transform, false);
        perde = pg.AddComponent<Image>(); perde.color = Color.black; perde.raycastTarget = false;
        var pr = (RectTransform)pg.transform; pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = new Vector2(-50f, -50f); pr.offsetMax = new Vector2(50f, 50f);
        cg.layer = 5; pg.layer = 5;   // UI katmani: kesimden sonra sadece bu cizilir

        // parlama malzemesi (oyunun additive parcacik malzemesinin kopyasi)
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/NamluYildiz_Ek");
        parlakMat = new Material(kaynak) { name = "SinematikParlama" };
        parlakMat.SetInt("_Cull", (int)CullMode.Off);
        parlakMat.SetColor("_BaseColor", Color.white);
        mpb = new MaterialPropertyBlock();

        // lambalar
        var hepsi = Object.FindObjectsOfType<SokakLambasi>(true);
        foreach (var lb in lambalar)
        {
            lb.sl = hepsi.OrderBy(s => Vector3.Distance(s.transform.position, lb.arama)).FirstOrDefault();
            if (lb.sl == null || Vector3.Distance(lb.sl.transform.position, lb.arama) > 0.8f) { L($"LAMBA BULUNAMADI {lb.ad} {lb.arama}"); hata++; continue; }
            lb.isiklar = lb.sl.isiklar.Where(i => i != null).ToArray();
            // sahne gunduz basliyor: SokakLambasi.Update yogunluklari 0'a cekmis olur; tasarim degeri scriptin tamYogunluk'unda (Start'ta alinmis)
            var tamAlan = typeof(SokakLambasi).GetField("tamYogunluk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var tamDizi = tamAlan != null ? tamAlan.GetValue(lb.sl) as float[] : null;
            lb.tam = new float[lb.isiklar.Length];
            for (int i = 0; i < lb.isiklar.Length; i++)
            {
                float v = tamDizi != null && i < tamDizi.Length ? tamDizi[i] : lb.isiklar[i].intensity;
                if (v < 0.5f) v = lb.isiklar[i].type == LightType.Spot ? 160f : (lb.sl.name.Contains("Duvar") ? 4.5f : 14f);
                // sinematik dengesi: projektorler kisik (yakin asfalt bembeyaz olmasin), sokak lambalari guclu, bizim lamba en guclu (olumu hissedilsin)
                lb.tam[i] = v * (lb.isiklar[i].type == LightType.Spot ? 0.42f : (lb.sl.name.Contains("Duvar") ? 1.6f : (lb.ad == "La" ? 1.75f : 1.35f)));
            }
            lb.parlayan = lb.sl.parlayanlar; lb.sira = lb.sl.parlayanSira;
            lb.ampul = lb.sl.AmpulNoktasi;
            foreach (var i in lb.isiklar)
            {
                i.enabled = true;
                if (lb.golge) { i.shadows = LightShadows.Soft; i.shadowStrength = 0.9f; i.shadowBias = 0.05f; i.shadowNormalBias = 0.5f; }
                if (i.type == LightType.Point) i.range = Mathf.Max(i.range, 22f);
                if (i.type == LightType.Spot)
                {
                    // projektor sokagin ortasina: yakin kalabalik ve saldiri onden aydinlansin
                    i.transform.rotation = Quaternion.LookRotation((ProjHedef - i.transform.position).normalized);
                    i.spotAngle = 78f; i.innerSpotAngle = 38f; i.range = Mathf.Max(i.range, 50f);
                    i.shadows = LightShadows.Soft; i.shadowStrength = 0.85f;
                }
            }
            foreach (var pr2 in lb.parlayan) if (pr2 != null) pr2.enabled = true;
            bool projektor = lb.isiklar.Any(i => i.type == LightType.Spot);
            Color c = lb.isiklar.Length > 0 ? lb.isiklar[0].color : lb.sl.parlamaRengi;
            lb.halo = Halo(lb.ampul, lb.haloBoy, c, "Sinematik_" + lb.ad + "_halo");
            if (projektor)
            {
                var isik = lb.isiklar.First(i => i.type == LightType.Spot);
                lb.huzme = Koni(isik.transform.position, isik.transform.forward, 22f, isik.spotAngle * 0.42f, c, "Sinematik_" + lb.ad + "_huzme");
                lb.huzmeAlfa = 0.028f;
            }
            else lb.huzme = Huzme(lb.ampul, lb.ad == "DuvarSag" || lb.ad == "DuvarSol" ? 2.6f : 3.5f, 0.5f, lb.ad.StartsWith("Duvar") ? 3.2f : 5.5f, c, "Sinematik_" + lb.ad + "_huzme");
            L($"lamba {lb.ad}: {lb.sl.name} {lb.sl.transform.position} isik {lb.isiklar.Length} ({(lb.isiklar.Length > 0 ? lb.isiklar[0].type.ToString() + " " + lb.tam[0].ToString("F1") : "-")}) parlayan {lb.parlayan.Length}");
        }
        // kivilcim isigi (sol projektorun kutusu) : kapali
        var kg = new GameObject("Kivilcim");
        kg.transform.position = new Vector3(-8.3f, 4.4f, -43.3f);
        kivilcim = kg.AddComponent<Light>();
        kivilcim.type = LightType.Point; kivilcim.range = 34f; kivilcim.intensity = 0f; kivilcim.color = new Color(0.75f, 0.85f, 1f); kivilcim.shadows = LightShadows.Soft; kivilcim.enabled = false;
        kivilcimHalo = Halo(kg.transform.position, 0.8f, kivilcim.color, "Sinematik_Kivilcim_halo"); kivilcimHalo.gameObject.SetActive(false);
        // barikatin is lambasi: kameranin dibinde sonuk sicak dolgu (saldiran yuz gorunsun); sebekeyle birlikte olur, jeneratorle doner
        var dg = new GameObject("Sinematik_Dolgu");
        dolgu = dg.AddComponent<Light>();
        dolgu.type = LightType.Point; dolgu.range = 5.5f; dolgu.intensity = 1.4f; dolgu.color = new Color(1f, 0.8f, 0.6f); dolgu.shadows = LightShadows.None;

        DurusFazlari();
        Figurler();
        L($"kuruldu: isik kapatilan {kapatilan}, emisif {emisif}, mod {mod}, figur {figurler.Count}");
    }

    static void OrtamUygula()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.016f, 0.018f, 0.027f);
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.024f;
        RenderSettings.fogColor = new Color(0.011f, 0.012f, 0.018f);
        if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
    }

    // kendinden parlayan seyler kapali (lambalarin ampulleri haric)
    static int EmisifKapat(bool logla = false)
    {
        int n = 0;
        var adlar = new List<string>();
        var koru = new HashSet<Renderer>(lambalar.Where(l => l.parlayan != null).SelectMany(l => l.parlayan).Where(r => r != null));
        foreach (var l in Object.FindObjectsOfType<Light>()) if (l.enabled && l != kivilcim && l != dolgu && !lambalar.Any(lb => lb.isiklar != null && lb.isiklar.Contains(l))) { l.enabled = false; n++; adlar.Add("isik:" + l.name); }
        foreach (var ps in Object.FindObjectsOfType<ParticleSystemRenderer>()) if (ps.enabled) { ps.enabled = false; n++; adlar.Add("partikul:" + ps.name); }
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>()) if (lr.enabled && !lr.name.StartsWith("Kablo")) { lr.enabled = false; n++; adlar.Add("cizgi:" + lr.name); }
        foreach (var k in Object.FindObjectsOfType<KutuGorseli>()) { adlar.Add("kutu:" + k.transform.root.name); Object.Destroy(k.transform.root.gameObject); n++; }
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (!r.enabled || r.name.StartsWith("Kablo") || r.name.StartsWith("Sinematik") || koru.Contains(r)) continue;
            if (r.GetComponentInParent<Animator>() != null) continue;
            bool parlak = false;
            for (var p = r.transform; p != null; p = p.parent)
                if (p.name.Contains("Kutu") || p.name.Contains("Sutun") || p.name.Contains("Isaret") || p.name.Contains("Pencere_Isik")) { parlak = true; break; }
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) continue;
                string sn = m.shader.name;
                if (m.name.Contains("Pencere") || m.name.Contains("Isik")) { parlak = true; break; }   // aydinlik pencereler: karantina karanlik
                if (sn.Contains("Unlit") || sn.Contains("Particles") || sn.Contains("Additive") || sn.Contains("Sprites")) { parlak = true; break; }
                if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f) { parlak = true; break; }
                if (m.HasProperty("_BaseColor") && m.GetColor("_BaseColor").maxColorComponent > 1.5f) { parlak = true; break; }
            }
            if (parlak) { r.enabled = false; n++; adlar.Add("emisif:" + r.name); }
        }
        if (logla && n > 0) L($"sonradan kapatilan {n}: " + string.Join(", ", adlar.Take(8)));
        return n;
    }

    // ---------------- parlama dokulari / levhalar ----------------
    static Texture2D haloDoku, huzmeDoku, koniDoku;
    static Texture2D Doku(int w, int h, Func<float, float, float> alfa, string ad)
    {
        var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = ad };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float a = Mathf.Clamp01(alfa((x + 0.5f) / w, (y + 0.5f) / h));
                px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tx.SetPixels32(px); tx.Apply(false, true);
        return tx;
    }
    static Mesh Dortgen(float w, float h, float altV0)
    {
        // XY duzleminde, ortasi (0,0) ; altV0 = 1 ise alt kenar (y=-h) v=0
        var m = new Mesh();
        m.vertices = new[] { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
        m.RecalculateBounds();
        return m;
    }
    static Transform Levha(string ad, Mesh mesh, Texture2D doku, Color c, float alfa)
    {
        var go = new GameObject(ad);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        var m = new Material(parlakMat) { name = ad + "_mat" };
        m.SetTexture("_BaseMap", doku);
        m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alfa));
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        return go.transform;
    }
    static Transform Halo(Vector3 pos, float boy, Color c, string ad)
    {
        if (haloDoku == null) haloDoku = Doku(128, 128, (u, v) => { float r = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f; return Mathf.Pow(1f - Mathf.Clamp01(r), 2.2f); }, "SinematikHalo");
        var t = Levha(ad, Dortgen(boy, boy, 0f), haloDoku, c, 0.55f);
        t.position = pos;
        return t;
    }
    // asagi bakan lamba: dikey levha (kameraya doner), ustte dar parlak, altta genis sonuk
    static Transform Huzme(Vector3 ampul, float boy, float ustGen, float altGen, Color c, string ad)
    {
        if (huzmeDoku == null) huzmeDoku = Doku(128, 256, (u, v) =>
        {
            float gen = Mathf.Lerp(0.10f, 1.0f, 1f - v);             // v=1 ust (ampul), v=0 alt (zemin)
            float kenar = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) * 2f / gen);
            return Mathf.Pow(kenar, 1.6f) * Mathf.Pow(v, 0.75f) * Mathf.Lerp(0.35f, 1f, v);
        }, "SinematikHuzme");
        var t = Levha(ad, Dortgen(altGen, boy, 1f), huzmeDoku, c, 0.2f);
        t.position = ampul + Vector3.down * boy / 2f;
        return t;
    }
    // projektor konisi: tepe isikta, taban uzakta; ciftli yuzey, tepede parlak tabanda sonuk
    static Transform Koni(Vector3 tepe, Vector3 yon, float uzunluk, float yariAci, Color c, string ad)
    {
        if (koniDoku == null) koniDoku = Doku(4, 256, (u, v) => Mathf.Pow(1f - v, 1.8f), "SinematikKoni");   // v=0 tepe
        const int n = 28;
        var m = new Mesh();
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); var cl = new List<Color>();
        float r = Mathf.Tan(yariAci * Mathf.Deg2Rad) * uzunluk;
        for (int i = 0; i <= n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2f;
            vs.Add(new Vector3(0f, 0f, 0f)); uv.Add(new Vector2(i / (float)n, 0f)); cl.Add(new Color(1, 1, 1, 1f));
            vs.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, uzunluk)); uv.Add(new Vector2(i / (float)n, 1f)); cl.Add(new Color(1, 1, 1, 0f));
        }
        for (int i = 0; i < n; i++)
        {
            int a = i * 2, b = i * 2 + 1, c2 = i * 2 + 2, d = i * 2 + 3;
            tri.AddRange(new[] { a, b, d, a, d, c2, a, d, b, a, c2, d });
        }
        m.SetVertices(vs); m.SetUVs(0, uv); m.SetColors(cl); m.SetTriangles(tri, 0); m.RecalculateBounds();
        var t = Levha(ad, m, koniDoku, c, 0.10f);
        t.position = tepe; t.rotation = Quaternion.LookRotation(yon);
        return t;
    }
    static void LevhaAlfa(Transform t, float a)
    {
        if (t == null) return;
        var mr = t.GetComponent<MeshRenderer>();
        mr.enabled = a > 0.003f;
        if (!mr.enabled) return;
        var c = mr.sharedMaterial.GetColor("_BaseColor");
        mr.sharedMaterial.SetColor("_BaseColor", new Color(c.r, c.g, c.b, a));
    }

    // ---------------- lambalar ----------------
    static float Desen((float d, float l)[] p, float u, float toplam, out int flas)
    {
        float olcek = toplam / p.Sum(x => x.d);
        float bas = 0f; int f = -1; float onceki = 1f;
        for (int i = 0; i < p.Length; i++)
        {
            bool acik = p[i].l > 0.5f;
            if (acik && onceki <= 0.5f) f++;
            float son = bas + p[i].d * olcek;
            if (u < son)
            {
                // acik parcadaysak bu flas, kapali parcadaysak siradaki flas (figurler karanlikta yerlesir)
                flas = acik ? f : f + 1;
                return p[i].l;
            }
            bas = son; onceki = p[i].l;
        }
        flas = f + 1;
        return 0f;
    }
    static void Lambalar(float t)
    {
        foreach (var lb in lambalar)
        {
            if (lb.sl == null) continue;
            float s; int flas = -1;
            if (t >= TIsik)
            {
                float u = t - TIsik;
                s = u < 0.1f ? 1.45f : (u < 0.5f ? Mathf.Lerp(1.2f, 1f, Ara(u, 0.1f, 0.5f)) * (0.93f + 0.07f * Mathf.PerlinNoise(u * 40f, lb.tBas)) : 1f);
            }
            else if (t < lb.tBas) s = 1f;
            else if (t < lb.tOl) s = Desen(lb.buyuk ? DesenBuyuk : DesenKucuk, t - lb.tBas, lb.tOl - lb.tBas, out flas);
            else s = 0.14f * Mathf.Exp(-(t - lb.tOl) / 0.22f);           // sonen ampulun kor
            if (s > 0.5f && t < TIsik) s *= 0.965f + 0.035f * Mathf.PerlinNoise(t * 23f, lb.tBas * 7f);   // yanarken hafif voltaj titremesi
            if (s < 0.004f) s = 0f;
            lb.seviye = s;
            for (int i = 0; i < lb.isiklar.Length; i++) { lb.isiklar[i].intensity = lb.tam[i] * s * 1.15f; lb.isiklar[i].enabled = s > 0.01f; }
            for (int i = 0; i < lb.parlayan.Length; i++)
            {
                if (lb.parlayan[i] == null) continue;
                int sira = i < lb.sira.Length ? lb.sira[i] : 0;
                lb.parlayan[i].GetPropertyBlock(mpb, sira);
                mpb.SetColor("_EmissionColor", lb.sl.parlamaRengi * (lb.sl.parlamaGucu * s));
                lb.parlayan[i].SetPropertyBlock(mpb, sira);
            }
            LevhaAlfa(lb.halo, 0.55f * Mathf.Clamp01(s));
            LevhaAlfa(lb.huzme, lb.huzmeAlfa * Mathf.Clamp01(s));
            // flas degisti: figurler karanlikta bir adim ilerler, poz degisir
            if (flas >= 0 && flas != lb.flas) { lb.flas = flas; FlasYerlesimi(lb, flas); }
        }
        // dolgu lambasi: ProjSag ile birlikte soner, isikla doner
        var projSag = lambalar.First(l => l.ad == "ProjSag");
        float ds = projSag.seviye;
        dolgu.enabled = ds > 0.01f; dolgu.intensity = 1.4f * Mathf.Clamp01(ds);
        dolgu.transform.position = kamPos + cam.transform.forward * 0.35f + Vector3.down * 0.45f;
        // kivilcim: 2 kare
        bool kv = t >= TKivilcim && t < TKivilcim + 3.5f / FPS;
        kivilcim.enabled = kv; kivilcim.intensity = kv ? (t < TKivilcim + 1.5f / FPS ? 240f : 110f) : 0f;
        kivilcimHalo.gameObject.SetActive(kv);
    }

    // ---------------- figurler ----------------
    static void DurusFazlari()
    {
        // her prefab icin yuruyus klibinde iki ayagin en yakin oldugu faz: durur gibi poz
        for (int p = 0; p < Prefablar.Length; p++)
        {
            var pre = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[p]);
            var go = Object.Instantiate(pre, new Vector3(0f, -80f, 0f), Quaternion.identity);
            BilesenleriSok(go);
            var an = go.GetComponentInChildren<Animator>();
            float enIyi = 0f;
            if (an != null && an.isHuman)
            {
                an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.fireEvents = false;
                string durum = an.HasState(0, Animator.StringToHash("Walk")) ? "Walk" : "Run";
                float enAz = float.MaxValue;
                var sol = an.GetBoneTransform(HumanBodyBones.LeftFoot); var sag = an.GetBoneTransform(HumanBodyBones.RightFoot);
                for (float f = 0f; f < 1f; f += 0.04f)
                {
                    an.Play(durum, 0, f); an.Update(0f);
                    float d = sol != null && sag != null ? Vector3.Distance(new Vector3(sol.position.x, 0, sol.position.z), new Vector3(sag.position.x, 0, sag.position.z)) : 0f;
                    if (d < enAz) { enAz = d; enIyi = f; }
                }
                L($"durus fazi {Path.GetFileNameWithoutExtension(Prefablar[p])}: {durum} {enIyi:F2} (ayak araligi {enAz:F2})");
            }
            DurusFazi[p] = enIyi;
            Object.DestroyImmediate(go);
        }
    }

    static Figur Koy(int pf, string ad)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[pf]);
        var go = Object.Instantiate(p, new Vector3(0f, -80f, 0f), Quaternion.identity);
        go.name = "Sinematik_" + ad;
        BilesenleriSok(go);
        if (go.GetComponent<ZeminOturtma>() == null) go.AddComponent<ZeminOturtma>();
        var an = go.GetComponentInChildren<Animator>();
        if (an != null) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.fireEvents = false; an.speed = 0f; }
        var f = new Figur { go = go, an = an, t = go.transform, pf = pf, ad = ad, govdeYaw = R(-35f, 35f) };
        figurler.Add(f);
        Goster(f, false);
        return f;
    }
    static void Goster(Figur f, bool ac)
    {
        if (f.gorunur == ac) return;
        f.gorunur = ac;
        foreach (var r in f.go.GetComponentsInChildren<Renderer>(true)) r.enabled = ac;
    }
    static void BilesenleriSok(GameObject go)
    {
        foreach (var a in go.GetComponents<NavMeshAgent>()) Object.DestroyImmediate(a);
        var kalan = new List<MonoBehaviour>(go.GetComponents<MonoBehaviour>().Where(m => m != null && !(m is ZeminOturtma)));
        for (int tur = 0; tur < 6 && kalan.Count > 0; tur++)
        {
            foreach (var mb in kalan.ToArray())
            {
                bool istenen = kalan.Any(o => o != mb && o.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>()
                    .Any(rc => (rc.m_Type0 != null && rc.m_Type0.IsAssignableFrom(mb.GetType())) || (rc.m_Type1 != null && rc.m_Type1.IsAssignableFrom(mb.GetType())) || (rc.m_Type2 != null && rc.m_Type2.IsAssignableFrom(mb.GetType()))));
                if (istenen) continue;
                Object.DestroyImmediate(mb);
                kalan.Remove(mb);
            }
        }
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null && !(mb is ZeminOturtma)) mb.enabled = false;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    // gruplar: hangi lambanin titremesinde ilk kez gorunur (d0 kameraya uzaklik), sonraki duraklar, son dizilis (d4)
    static void Figurler()
    {
        Lamba Lb(string ad) => lambalar.First(l => l.ad == ad);
        void Ekle(string lamba, int pf, string ad, float x, float d0, float d4)
        {
            var f = Koy(pf, ad);
            f.x = x; f.d0 = d0; f.d4 = d4;
            f.d1 = Mathf.Clamp(d0 * 0.45f + R(-0.6f, 0.6f), 4.6f, 14f);
            f.d2 = Mathf.Max(3.4f, f.d1 * 0.72f + R(-0.4f, 0.3f));
            f.d3 = Mathf.Max(2.3f, f.d2 * 0.75f + R(-0.3f, 0.2f));
            if (lamba != null) Lb(lamba).grup.Add(f);
            if (ad == "hulk") hulk = f;
        }
        // Lc (39 m): dev, tek basina sokagin ortasinda
        Ekle("Lc", 5, "hulk", 2.4f, 39.5f, 9.2f);
        // Lb (22 m): uc figur
        Ekle("Lb", 1, "polis1", -2.6f, 23.5f, 5.3f);
        Ekle("Lb", 2, "asker1", 0.4f, 24.5f, 6.6f);
        Ekle("Lb", 0, "izci1", 2.4f, 22.8f, 8.1f);
        // sag duvar lambasi (16 m)
        Ekle("DuvarSag", 3, "kadin1", 1.2f, 17.5f, 4.2f);
        Ekle("DuvarSag", 1, "polis2", 2.8f, 18.6f, 6.6f);
        Ekle("DuvarSag", 0, "izci2", 4.2f, 17.0f, 8.0f);
        Ekle("DuvarSag", 2, "asker2", 5.4f, 18.0f, 9.6f);
        // sol duvar lambasi (12 m)
        Ekle("DuvarSol", 1, "polis3", -5.2f, 14.6f, 4.3f);
        Ekle("DuvarSol", 3, "kadin2", -3.6f, 13.8f, 5.4f);
        Ekle("DuvarSol", 2, "asker3", -2.0f, 15.0f, 6.5f);
        Ekle("DuvarSol", 0, "izci3", -0.6f, 14.2f, 8.2f);
        Ekle("DuvarSol", 4, "parazit", -4.3f, 13.0f, 12.2f);
        // bizim lamba (4 m onde): yedi figur, havuzun kenarindan; atlayan polis son dizilisde 3.2 m'de, saldirida uzerimize gelir
        Ekle("La", 1, "polisAtlayan", 2.6f, 9.6f, 3.2f);
        Ekle("La", 3, "kadin3", -3.8f, 9.0f, 5.5f);
        Ekle("La", 0, "izci4", -2.2f, 10.2f, 6.4f);
        Ekle("La", 2, "asker4", -0.8f, 9.4f, 8.0f);
        Ekle("La", 1, "polis4", 0.9f, 10.4f, 9.8f);
        Ekle("La", 3, "kadin4", 4.0f, 9.2f, 12.3f);
        Ekle("La", 2, "asker5", 5.2f, 10.0f, 12.6f);
        atlayan = figurler.First(f => f.ad == "polisAtlayan");
        // projektor titremelerinde herkes: gruplar
        foreach (var f in figurler) { Lb("ProjSol").grup.Add(f); Lb("ProjSag").grup.Add(f); }
        // sadece son dizilisde gorunenler (karanliktan gelenler)
        int k = 0;
        float[] dSon = { 12.5f, 15f, 15.3f, 15.6f, 19f, 19.4f, 19.8f, 24f, 24.3f, 24.6f, 28f, 28.4f, 28.8f, 15.9f, 19.2f, 24.9f };
        float[] xSon = { -4.6f, -4.9f, -1.6f, 3.4f, -4.2f, -1.2f, 3.9f, -5.1f, -1.9f, 2.6f, -4.0f, 0.2f, 4.6f, 1.6f, 5.2f, 5.0f };
        for (int i = 0; i < dSon.Length; i++) Ekle(null, k++ % 4, "ek" + i, xSon[i], 60f, dSon[i]);
        boss = Koy(6, "boss"); boss.x = -4.3f; boss.d4 = 16.5f; boss.d0 = 60f; boss.govdeYaw = 0f;   // sol seritte, kalabaligin arkasinda gorunur
        hulk.govdeYaw = 0f; atlayan.govdeYaw = 0f;
    }

    static float Zemin(float x, float z)
    {
        if (Physics.Raycast(new Vector3(x, 6f, z), Vector3.down, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore)) return h.point.y;
        return 0.15f;
    }
    // figuru kameraya d uzaklikta x seridine koyar, govde bize donuk (+sapma), yuruyus fazinda donuk poz
    static void Yerlestir(Figur f, float x, float d, float fazKaydir = 0f)
    {
        float z = kamPos.z + d;
        f.t.position = new Vector3(x, Zemin(x, z), z);
        Vector3 bize = kamPos - f.t.position; bize.y = 0f;
        f.t.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(bize.normalized).eulerAngles.y + f.govdeYaw, 0f);
        if (f.an != null)
        {
            f.an.speed = 0f;
            string durum = f.pf == 4 ? "Run" : (f.pf == 6 ? "Walk" : "Walk");
            f.faz = Mathf.Repeat(DurusFazi[f.pf] + fazKaydir, 1f);
            f.an.Play(durum, 0, f.faz); f.an.Update(0f);
        }
        Goster(f, true);
    }
    static void FlasYerlesimi(Lamba lb, int flas)
    {
        bool projektor = lb.ad.StartsWith("Proj");
        foreach (var f in lb.grup)
        {
            float d;
            if (lb.ad == "ProjSol") d = f.d1 - flas * lb.adim;
            else if (lb.ad == "ProjSag") d = f.d2 - flas * lb.adim;
            else d = f.d0 - flas * lb.adim;
            float x = f.x + (projektor ? 0f : R(-0.15f, 0.15f));
            Yerlestir(f, x, d, flas * 0.17f + R(-0.03f, 0.03f));
        }
        if (projektor && flas == 0) L($"{lb.ad} flas 0: {lb.grup.Count} figur yerlesti");
    }
    // kafa bize doner (animator yazdiktan sonra, cekimden once)
    static void Kafalar()
    {
        foreach (var f in figurler)
        {
            if (!f.gorunur || f.an == null || !f.an.isHuman || f.yuru) continue;
            var kafa = f.an.GetBoneTransform(HumanBodyBones.Head); var boyun = f.an.GetBoneTransform(HumanBodyBones.Neck);
            if (kafa == null) continue;
            Vector3 ileri = f.t.forward; Vector3 hedef = kamPos - kafa.position;
            float yaw = Vector3.SignedAngle(new Vector3(ileri.x, 0, ileri.z), new Vector3(hedef.x, 0, hedef.z), Vector3.up);
            yaw = Mathf.Clamp(yaw, -70f, 70f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(hedef.y, new Vector3(hedef.x, 0, hedef.z).magnitude) * Mathf.Rad2Deg, -25f, 30f);
            var ek = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, f.t.right);
            if (boyun != null) boyun.rotation = Quaternion.Slerp(Quaternion.identity, ek, 0.35f) * boyun.rotation;
            kafa.rotation = Quaternion.Slerp(Quaternion.identity, ek, 0.65f) * kafa.rotation;
        }
    }

    // ---------------- plan ----------------
    static void Plan(float t)
    {
        float dt = 1f / FPS;
        // kivilcimdan hemen once: herkes bir adim daha yakinda (2 karelik flasta gorunur)
        if (t >= TKivilcim - 0.06f && Bir("kivilcimDizilis"))
            foreach (var f in figurler) if (f.d0 < 50f) Yerlestir(f, f.x + R(-0.2f, 0.2f), f.d3, R(0f, 1f));
        // isiklar yanmadan hemen once: son dizilis, herkes yuruyor
        if (t >= TIsik - 0.06f && Bir("sonDizilis"))
        {
            foreach (var f in figurler)
            {
                if (f == boss) continue;
                Yerlestir(f, f.x, f.d4, R(0f, 1f));
                f.yuru = true; f.hiz = f == hulk ? 0.9f : R(0.75f, 1.05f); f.hedef = new Vector3(kamPos.x + R(-0.4f, 0.4f), 0f, kamPos.z);
                if (f.an != null) { f.an.speed = f == hulk ? 1.0f : R(1.1f, 1.3f); if (f.pf == 4) f.an.Play("Run", 0, R(0f, 1f)); }
                f.t.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(new Vector3(f.hedef.x - f.t.position.x, 0f, f.hedef.z - f.t.position.z)).eulerAngles.y, 0f);
            }
            // boss sokagin ortasinda kukrer
            boss.t.position = new Vector3(boss.x, Zemin(boss.x, kamPos.z + boss.d4), kamPos.z + boss.d4);
            boss.t.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(new Vector3(kamPos.x - boss.x, 0f, -boss.d4)).eulerAngles.y, 0f);
            if (boss.an != null) { boss.an.Play("Roar", 0, 0f); boss.an.speed = 1f; }
            Goster(boss, true);
            var bossSmr = boss.go.GetComponentInChildren<SkinnedMeshRenderer>();
            L("son dizilis: " + figurler.Count(f => f.gorunur) + " figur gorunur; boss " + boss.t.position + " sinir " + (bossSmr != null ? bossSmr.bounds.size.ToString() : "-") + " hulk " + hulk.t.position);
        }
        // en yakin polis barikatin ustunden atlar
        if (t >= TSaldiri && Bir("saldiri") && atlayan != null)
        {
            atlayan.yuru = false;
            atlayan.t.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(new Vector3(kamPos.x - atlayan.t.position.x, 0f, kamPos.z - atlayan.t.position.z)).eulerAngles.y, 0f);
            if (atlayan.an != null) { atlayan.an.Play("Saldiri", 0, 0.04f); atlayan.an.speed = 1.35f; }
        }
        if (t >= TSaldiri && atlayan != null)
        {
            // saldiri boyunca 3.2 m'den bir karis onumuze (0.6 m) atilir
            float u = Ara(t, TSaldiri, TKes - 0.1f);
            Vector3 yon = new Vector3(atlayan.t.position.x - kamPos.x, 0f, atlayan.t.position.z - kamPos.z).normalized;
            float d = Mathf.Lerp(3.2f, 0.6f, u);
            Vector3 p = new Vector3(kamPos.x, 0f, kamPos.z) + yon * d;
            atlayan.t.position = new Vector3(p.x, Zemin(p.x, p.z), p.z);
            atlayan.t.rotation = Quaternion.Euler(0f, Quaternion.LookRotation(-yon).eulerAngles.y, 0f);
        }
        // yuruyenler
        foreach (var f in figurler)
        {
            if (!f.yuru) continue;
            Vector3 d = f.hedef - f.t.position; d.y = 0f;
            if (d.magnitude < 0.9f) continue;
            f.t.rotation = Quaternion.Slerp(f.t.rotation, Quaternion.LookRotation(d.normalized), dt * 6f);
            f.t.position += d.normalized * f.hiz * dt;
        }
        Kafalar();
    }

    // ---------------- kamera ----------------
    static void Kamera(float t)
    {
        // nobet: hafif el / nefes sallantisi; lambalar oldukce tedirginlik artar; kivilcimda irkilme; isiklar yaninca geri cekilme; saldirida sarsinti
        float korku = t < 6f ? 0.35f : (t < 10.1f ? 0.6f : (t < TIsik ? 0.9f : 1.6f));
        Vector3 ileri = (BakisHedef - KamBas).normalized;
        float yol = Mathf.Min(t, 10f) * 0.045f;                                   // 10 sn boyunca yavas yavas one egilir
        if (t >= 12.6f) yol -= 0.18f * Ara(t, 12.6f, 14.5f);                         // karanlikta bir adim geri
        if (t >= TKivilcim) yol -= 0.06f * Mathf.Exp(-(t - TKivilcim) / 0.25f);     // irkilme
        if (t >= TIsik) yol -= 0.35f * Ara(t, TIsik, TIsik + 0.35f);                // isik: geri cekilme
        if (t >= TSaldiri + 0.35f) yol -= 0.25f * Ara(t, TSaldiri + 0.35f, TKes);   // carpma
        Vector3 pos = KamBas + ileri * yol;
        float ybob = 0.012f * Mathf.Sin(t * 1.9f) + (t >= TIsik ? -0.06f * Ara(t, TIsik, TIsik + 0.3f) : 0f);
        Vector3 tit = new Vector3(Mathf.PerlinNoise(t * 1.7f, 0.3f) - 0.5f, Mathf.PerlinNoise(0.8f, t * 2.1f) - 0.5f, 0f) * 0.018f * korku
                    + new Vector3(Mathf.PerlinNoise(t * 12f, 4.4f) - 0.5f, Mathf.PerlinNoise(5.5f, t * 14f) - 0.5f, 0f) * 0.004f * korku;
        kamPos = pos + new Vector3(0f, ybob, 0f) + tit;
        Vector3 hedef = BakisHedef;
        // kivilcima bakis kaymasi (sola yukari), isikta hafif yukari (irkilme), saldirida zombinin kafasina
        if (t >= TKivilcim && t < TKivilcim + 0.9f) hedef += new Vector3(-6f, 1.5f, -8f) * Mathf.Sin(Mathf.Clamp01((t - TKivilcim) / 0.9f) * Mathf.PI) * 0.25f;
        if (t >= TIsik) hedef += new Vector3(0f, 0.8f, 0f) * Ara(t, TIsik, TIsik + 0.3f) * (1f - Ara(t, TIsik + 0.5f, TIsik + 1f));
        if (t >= TSaldiri + 0.2f && atlayan != null && atlayan.an != null)
        {
            var kafa = atlayan.an.isHuman ? atlayan.an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (kafa != null) hedef = Vector3.Lerp(hedef, kafa.position, Ara(t, TSaldiri + 0.2f, TSaldiri + 0.5f));
        }
        bakis = hedef;
        Vector3 dd = bakis - kamPos;
        float yawN = (Mathf.PerlinNoise(t * 0.7f, 7.1f) - 0.5f) * 2.2f * korku + (Mathf.PerlinNoise(t * 6f, 2.2f) - 0.5f) * 0.6f * korku;
        float pitchN = (Mathf.PerlinNoise(3.3f, t * 0.9f) - 0.5f) * 1.6f * korku + (Mathf.PerlinNoise(9.1f, t * 7f) - 0.5f) * 0.5f * korku;
        roll = (Mathf.PerlinNoise(t * 1.1f, 11f) - 0.5f) * 1.2f * korku;
        if (t >= TSaldiri + 0.35f) roll += 9f * Ara(t, TSaldiri + 0.35f, TKes);
        cam.transform.position = kamPos;
        cam.transform.rotation = Quaternion.LookRotation(dd.normalized, Vector3.up) * Quaternion.Euler(pitchN, yawN, roll);
        // parlama levhalari kameraya doner (halolar tam, huzmeler dikey eksende)
        foreach (var lb in lambalar)
        {
            if (lb.halo != null) lb.halo.rotation = Quaternion.LookRotation(lb.halo.position - kamPos);
            if (lb.huzme != null && !lb.ad.StartsWith("Proj")) { Vector3 v = lb.huzme.position - kamPos; v.y = 0f; lb.huzme.rotation = Quaternion.LookRotation(v.normalized); }
        }
        kivilcimHalo.rotation = Quaternion.LookRotation(kivilcimHalo.position - kamPos);
        // kesim: siyah
        vin.intensity.Override(t >= TIsik ? 0.45f : 0.38f);
    }

    static void Perde(float t)
    {
        // karanliktan acilis: once pozlama (goz aliyor), perde de ustunde
        float u = Ara(t, 0.1f, TPerde);
        float a = t < TPerde ? Mathf.Pow(1f - u, 1.6f) : 0f;
        if (t >= TKes) a = 1f;
        perde.color = new Color(0f, 0f, 0f, a);
        perde.enabled = a > 0.001f;
        // kesimden sonra sahne hic cizilmesin (0.6 m'deki zombinin kolu perdenin onune (0.05-0.1 m) giriyordu)
        if (t >= TKes && Bir("kesimKaranlik")) { cam.cullingMask = 1 << 5; foreach (var f in figurler) Goster(f, false); }
        renk.postExposure.Override(t < TPerde ? Mathf.Lerp(-5f, 0.35f, Mathf.Pow(u, 0.6f)) : (t >= TIsik ? 0.35f + 0.5f * (1f - Ara(t, TIsik, TIsik + 0.4f)) : 0.35f));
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
