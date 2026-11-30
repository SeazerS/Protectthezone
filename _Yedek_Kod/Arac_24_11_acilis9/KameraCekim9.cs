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

// GECICI (sadece kopyada, ses kapali): acilis girisi 9. surum cilasi (24.11) icin guvenlik kamerasi kesitleri KarantinaSokagi'nda yeniden cekilir.
// 8. surumden farki: kam1 suruye yakin (figurler okunur), zombilerde kizilotesi goz parlamasi (retina yansimasi), her karede figurlerin ekran kutusu
// (<ad>_kutu.txt: kayit cihazinin hareket kutusu icin), yuz cekimi yanmiyor (dolgu kisik, 1.05 m) ve iki aday (kadin = kam2'deki, polis), "arka" =
// yayin ekraninin arkasina bulanik gece sokagi. Kareler ham renkli JPG; islem kamera_isle9.py.  -kcOut <klasor>
public static class KameraCekim9
{
    static string cikti;
    static int kare, hata;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static bool kuruldu, bitti;
    static int basKare = -1;
    static Volume vol; static VolumeProfile prof; static ColorAdjustments renk; static Bloom bloom;
    static MaterialPropertyBlock mpb;
    static System.Random rastgele = new System.Random(2411);
    static Light dolgu;
    static Material gozMat;
    static bool gozAcik;
    const int FPS = 30;
    const int W = 1920, H = 1080;

    class Cekim { public string ad; public int kareSayisi; public bool goz = true, kutu = true; public Action hazirla; public Action<int> adim; }
    static readonly List<Cekim> cekimler = new List<Cekim>();
    static int cekimNo = -1, cekimKare;
    static Figur yuzFigur;
    static StringBuilder kutuYazi;

    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab", "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab",
        "Assets/Prefab/Zombies/Parasite L Starkie.prefab", "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab"
    };
    class Figur
    {
        public GameObject go; public Animator an; public Transform t; public int pf; public bool yuru; public Vector3 hedef; public float hiz; public bool gorunur; public bool kafaBize;
        public Transform gozL, gozR, kemikL, kemikR; public float olcek = 1f; public int no;
    }
    static readonly List<Figur> figurler = new List<Figur>();
    class Lamba { public SokakLambasi sl; public Light[] isiklar; public float[] tam; }
    static readonly List<Lamba> lambalar = new List<Lamba>();
    static Vector3 kamPos, bakis;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static float R(float a, float b) => a + (float)rastgele.NextDouble() * (b - a);

    public static void Run()
    {
        cikti = Arg("-kcOut") ?? "E:/ptz_out/kamera9";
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
            if (cekimNo < 0 || cekimKare >= cekimler[cekimNo].kareSayisi)
            {
                if (cekimNo >= 0 && kutuYazi != null) File.WriteAllText(Path.Combine(cikti, cekimler[cekimNo].ad + "_kutu.txt"), kutuYazi.ToString());
                cekimNo++; cekimKare = 0;
                if (cekimNo >= cekimler.Count) { Bitir(); return; }
                foreach (var f in figurler) { Goster(f, false); f.yuru = false; }
                gozAcik = cekimler[cekimNo].goz;
                kutuYazi = cekimler[cekimNo].kutu ? new StringBuilder("# kare figur pf x0 y0 x1 y1 (viewport, sol alt 0) uzaklik\n") : null;
                cekimler[cekimNo].hazirla();
                L($"cekim {cekimler[cekimNo].ad} basladi");
                return;   // bir kare otursun (ZeminOturtma, animator)
            }
            var c = cekimler[cekimNo];
            c.adim(cekimKare);
            Yuruyenler(1f / FPS);
            Kafalar();
            cam.transform.position = kamPos; cam.transform.rotation = Quaternion.LookRotation((bakis - kamPos).normalized, Vector3.up);
            Gozler();
            if (dolgu != null && dolgu.enabled) dolgu.transform.position = kamPos + cam.transform.forward * 0.25f;
            Cek(c.ad, cekimKare);
            if (kutuYazi != null) Kutular(cekimKare);
            if (cekimKare == 0) GozRaporu(c.ad);
            cekimKare++;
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
        // oyuncunun gri kapsulu (PlayerCapsule, katman 8) gorunmesin
        int gizlenen = 0;
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            string yol = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) yol = t.name + "/" + yol;
            if (r.gameObject.layer == 8 || yol.Contains("PlayerCapsule") || (fpc != null && r.transform.IsChildOf(fpc.transform))) { r.enabled = false; r.gameObject.SetActive(false); gizlenen++; }
        }
        L("oyuncu gorselleri gizlendi: " + gizlenen);
        foreach (var mb in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            string tn = mb.GetType().Name;
            if (tn.Contains("Gece") || tn.Contains("Gokyuzu") || tn.Contains("Ortam") || tn.Contains("Yagmur") || tn.Contains("Atmosfer") || tn.Contains("Kutu") || tn.Contains("Dogur") || tn.Contains("Ikmal") || tn.Contains("Sebeke") || tn == "SokakLambasi" || tn.Contains("Jenerator") || tn == "IsikYonetmeni")
                mb.enabled = false;
        }
        foreach (var l in Object.FindObjectsOfType<Light>(true)) l.enabled = false;
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) if (!lr.name.StartsWith("Kablo")) lr.enabled = false;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true)) { var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = false; }
        // 24.11 jeneratorun calisma lambasi (kodla kurulan direk) sahnede kalmasin: 18.11 cekimlerinde yoktu
        foreach (var t in Object.FindObjectsOfType<Transform>(true)) if (t.name.StartsWith("CalismaLambasi_") || t.name.StartsWith("DestekHalkasi_")) t.gameObject.SetActive(false);
        EmisifKapat();
        mpb = new MaterialPropertyBlock();

        // lambalar: tasarim yogunlugu (gunduz basladigi icin intensity 0)
        var tamAlan = typeof(SokakLambasi).GetField("tamYogunluk", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (var sl in Object.FindObjectsOfType<SokakLambasi>(true))
        {
            var lb = new Lamba { sl = sl, isiklar = sl.isiklar.Where(i => i != null).ToArray() };
            var tamDizi = tamAlan != null ? tamAlan.GetValue(sl) as float[] : null;
            lb.tam = new float[lb.isiklar.Length];
            for (int i = 0; i < lb.isiklar.Length; i++)
            {
                float v = tamDizi != null && i < tamDizi.Length ? tamDizi[i] : lb.isiklar[i].intensity;
                if (v < 0.5f) v = lb.isiklar[i].type == LightType.Spot ? 160f : (sl.name.Contains("Duvar") ? 4.5f : 14f);
                lb.tam[i] = v * (lb.isiklar[i].type == LightType.Spot ? 0.45f : (sl.name.Contains("Duvar") ? 1.6f : 1.4f));
                if (lb.isiklar[i].type == LightType.Point) lb.isiklar[i].range = Mathf.Max(lb.isiklar[i].range, 22f);
                if (lb.isiklar[i].type == LightType.Spot)
                {
                    lb.isiklar[i].transform.rotation = Quaternion.LookRotation((new Vector3(0.5f, 0.7f, -24f) - lb.isiklar[i].transform.position).normalized);
                    lb.isiklar[i].spotAngle = 78f; lb.isiklar[i].innerSpotAngle = 38f; lb.isiklar[i].range = Mathf.Max(lb.isiklar[i].range, 50f);
                }
            }
            lambalar.Add(lb);
        }
        Ortam(true);

        var go = new GameObject("KameraCekimKam");
        cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.fieldOfView = 60f; cam.nearClipPlane = 0.04f; cam.farClipPlane = 160f; cam.cullingMask = ~0; cam.allowHDR = true;
        var ek = go.AddComponent<UniversalAdditionalCameraData>();
        ek.renderPostProcessing = true; ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ek.renderShadows = true;
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var vg = new GameObject("KameraCekimVolume");
        vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 100f;
        prof = ScriptableObject.CreateInstance<VolumeProfile>();
        renk = prof.Add<ColorAdjustments>(true); renk.contrast.Override(8f); renk.saturation.Override(-10f); renk.postExposure.Override(0.4f);
        bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.5f); bloom.threshold.Override(0.9f);
        var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        vol.profile = prof;

        var dg = new GameObject("KameraCekimDolgu");
        dolgu = dg.AddComponent<Light>(); dolgu.type = LightType.Point; dolgu.range = 6f; dolgu.intensity = 1.5f; dolgu.color = new Color(1f, 0.85f, 0.7f); dolgu.enabled = false;

        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        gozMat = new Material(sh != null ? sh : Shader.Find("Unlit/Color")) { name = "KizilotesiGoz" };
        if (gozMat.HasProperty("_BaseColor")) gozMat.SetColor("_BaseColor", new Color(5f, 5f, 4.6f, 1f));
        if (gozMat.HasProperty("_Color")) gozMat.SetColor("_Color", new Color(5f, 5f, 4.6f, 1f));

        // figur havuzu
        for (int i = 0; i < 18; i++) Koy(i % 4);
        Koy(5); Koy(4); Koy(1); Koy(3); Koy(2); Koy(3);
        Cekimler();
        L($"kuruldu: lamba {lambalar.Count}, figur {figurler.Count}");
    }

    static void Ortam(bool gece)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = gece ? new Color(0.02f, 0.022f, 0.03f) : Color.black;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.skybox = null; RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = gece; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.022f;
        RenderSettings.fogColor = new Color(0.012f, 0.013f, 0.019f);
        if (cam != null) cam.backgroundColor = gece ? RenderSettings.fogColor : Color.black;
    }

    static void Lambalar(bool ac, float carpan = 1f)
    {
        foreach (var lb in lambalar)
        {
            for (int i = 0; i < lb.isiklar.Length; i++) { lb.isiklar[i].intensity = lb.tam[i] * carpan; lb.isiklar[i].enabled = ac; }
            for (int i = 0; i < lb.sl.parlayanlar.Length; i++)
            {
                var r = lb.sl.parlayanlar[i]; if (r == null) continue;
                int sira = i < lb.sl.parlayanSira.Length ? lb.sl.parlayanSira[i] : 0;
                r.GetPropertyBlock(mpb, sira); mpb.SetColor("_EmissionColor", lb.sl.parlamaRengi * (ac ? lb.sl.parlamaGucu : 0f)); r.SetPropertyBlock(mpb, sira);
            }
        }
    }
    static void Golgeler(Vector3 merkez, float yaricap)
    {
        foreach (var lb in lambalar) foreach (var i in lb.isiklar)
                i.shadows = Vector3.Distance(i.transform.position, merkez) < yaricap ? LightShadows.Soft : LightShadows.None;
    }
    // ates: varil alevleri + isigi (kam1)
    static void Ates(bool ac)
    {
        foreach (var l in Object.FindObjectsOfType<Light>(true)) if (l.name.StartsWith("Ates_Isik") || l.name.StartsWith("Kor_Isik")) l.enabled = ac;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true))
        {
            bool ates = false;
            for (var p = ps.transform; p != null; p = p.parent) if (p.name.Contains("Ates") || p.name.Contains("Alev") || p.name.Contains("Yanan") || p.name.Contains("Kivilcim") || p.name.Contains("Duman")) { ates = true; break; }
            if (!ates) continue;
            var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = ac;
            if (ac && !ps.isPlaying) ps.Play();
        }
    }

    static int EmisifKapat()
    {
        int n = 0;
        var koru = new HashSet<Renderer>(Object.FindObjectsOfType<SokakLambasi>(true).SelectMany(s => s.parlayanlar).Where(r => r != null));
        foreach (var r in Object.FindObjectsOfType<Renderer>(true))
        {
            if (!r.enabled || r.name.StartsWith("Kablo") || koru.Contains(r)) continue;
            if (r.GetComponentInParent<Animator>() != null) continue;
            bool parlak = false;
            for (var p = r.transform; p != null; p = p.parent)
                if (p.name.Contains("Kutu") || p.name.Contains("Sutun") || p.name.Contains("Isaret") || p.name.Contains("Pencere_Isik")) { parlak = true; break; }
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null) continue;
                string sn = m.shader.name;
                if (m.name.Contains("Pencere") || m.name.Contains("Isik")) { parlak = true; break; }
                if (sn.Contains("Unlit") || sn.Contains("Particles") || sn.Contains("Additive") || sn.Contains("Sprites")) { parlak = true; break; }
                if (m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f) { parlak = true; break; }
            }
            if (parlak) { r.enabled = false; n++; }
        }
        return n;
    }

    // ---------------- figurler ----------------
    static Figur Koy(int pf)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(Prefablar[pf]);
        var go = Object.Instantiate(p, new Vector3(0f, -80f, 0f), Quaternion.identity);
        go.name = "Sinematik_" + pf + "_" + figurler.Count;
        BilesenleriSok(go);
        if (go.GetComponent<ZeminOturtma>() == null) go.AddComponent<ZeminOturtma>();
        var an = go.GetComponentInChildren<Animator>();
        if (an != null) { an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.fireEvents = false; an.speed = 0f; }
        var f = new Figur { go = go, an = an, t = go.transform, pf = pf, no = figurler.Count };
        // kizilotesi goz parlamasi: iki kucuk isik noktasi (goz kemigi varsa onun onunde, yoksa kafa kemiginden tahmin)
        if (an != null && an.isHuman) { f.kemikL = an.GetBoneTransform(HumanBodyBones.LeftEye); f.kemikR = an.GetBoneTransform(HumanBodyBones.RightEye); }
        f.gozL = GozKur(go.name + "_GozL"); f.gozR = GozKur(go.name + "_GozR");
        figurler.Add(f);
        Goster(f, false);
        return f;
    }
    static Transform GozKur(string ad)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = ad;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = gozMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        g.SetActive(false);
        return g.transform;
    }
    static Figur Bos(int pf) => figurler.First(f => f.pf == pf && !f.gorunur);
    static void Goster(Figur f, bool ac)
    {
        if (f.gorunur == ac) return;
        f.gorunur = ac;
        foreach (var r in f.go.GetComponentsInChildren<Renderer>(true)) r.enabled = ac;
        if (!ac) { f.t.position = new Vector3(0f, -80f, 0f); f.gozL.gameObject.SetActive(false); f.gozR.gameObject.SetActive(false); }
    }
    static void BilesenleriSok(GameObject go)
    {
        foreach (var a in go.GetComponents<NavMeshAgent>()) Object.DestroyImmediate(a);
        var kalan = new List<MonoBehaviour>(go.GetComponents<MonoBehaviour>().Where(m => m != null && !(m is ZeminOturtma)));
        for (int tur = 0; tur < 6 && kalan.Count > 0; tur++)
            foreach (var mb in kalan.ToArray())
            {
                bool istenen = kalan.Any(o => o != mb && o.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>()
                    .Any(rc => (rc.m_Type0 != null && rc.m_Type0.IsAssignableFrom(mb.GetType())) || (rc.m_Type1 != null && rc.m_Type1.IsAssignableFrom(mb.GetType())) || (rc.m_Type2 != null && rc.m_Type2.IsAssignableFrom(mb.GetType()))));
                if (istenen) continue;
                Object.DestroyImmediate(mb); kalan.Remove(mb);
            }
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null && !(mb is ZeminOturtma)) mb.enabled = false;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }
    static float Zemin(float x, float z) => Physics.Raycast(new Vector3(x, 6f, z), Vector3.down, out RaycastHit h, 12f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : 0.15f;
    static Figur Yerlestir(int pf, Vector3 pos, float yaw, string durum, float faz, float hiz, bool kafaBize = false)
    {
        var f = Bos(pf);
        f.t.position = new Vector3(pos.x, Zemin(pos.x, pos.z), pos.z);
        f.t.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (f.an != null) { f.an.Play(durum, 0, faz); f.an.speed = hiz; f.an.Update(0f); }
        f.kafaBize = kafaBize;
        Goster(f, true);
        // boy (goz tahmini icin): gorunur govdenin yuksekligi / 1.75
        var b = Sinir(f);
        f.olcek = b.size.y > 0.3f ? b.size.y / 1.75f : 1f;
        return f;
    }
    static Bounds Sinir(Figur f)
    {
        Bounds b = new Bounds(f.t.position + Vector3.up, Vector3.zero); bool ilk = true;
        foreach (var r in f.go.GetComponentsInChildren<Renderer>())
        {
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer) || r.transform == f.gozL || r.transform == f.gozR) continue;
            if (ilk) { b = r.bounds; ilk = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }
    static float Yaw(Vector3 from, Vector3 to) { Vector3 d = to - from; d.y = 0f; return Quaternion.LookRotation(d.normalized).eulerAngles.y; }
    static void Yuru(Figur f, Vector3 hedef, float hiz) { f.hedef = hedef; f.hiz = hiz; f.yuru = true; }
    static void Yuruyenler(float dt)
    {
        foreach (var f in figurler)
        {
            if (!f.yuru || !f.gorunur) continue;
            Vector3 d = f.hedef - f.t.position; d.y = 0f;
            if (d.magnitude < 0.05f) continue;
            f.t.rotation = Quaternion.Slerp(f.t.rotation, Quaternion.LookRotation(d.normalized), dt * 6f);
            f.t.position += d.normalized * f.hiz * dt;
        }
    }
    static void Kafalar()
    {
        foreach (var f in figurler)
        {
            if (!f.gorunur || !f.kafaBize || f.an == null || !f.an.isHuman) continue;
            var kafa = f.an.GetBoneTransform(HumanBodyBones.Head); var boyun = f.an.GetBoneTransform(HumanBodyBones.Neck);
            if (kafa == null) continue;
            Vector3 ileri = f.t.forward; Vector3 hedef = kamPos - kafa.position;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(new Vector3(ileri.x, 0, ileri.z), new Vector3(hedef.x, 0, hedef.z), Vector3.up), -70f, 70f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(hedef.y, new Vector3(hedef.x, 0, hedef.z).magnitude) * Mathf.Rad2Deg, -35f, 35f);
            var ek = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(pitch, f.t.right);
            if (boyun != null) boyun.rotation = Quaternion.Slerp(Quaternion.identity, ek, 0.35f) * boyun.rotation;
            kafa.rotation = Quaternion.Slerp(Quaternion.identity, ek, 0.65f) * kafa.rotation;
        }
    }

    // kizilotesi goz parlamasi: yuzu kameraya donukse iki nokta; uzaktakilerde biraz buyur (IR kamerada retina yansimasi uzaktan da secilir)
    static void Gozler()
    {
        foreach (var f in figurler)
        {
            bool ac = gozAcik && f.gorunur && f.an != null && f.an.isHuman;
            var kafa = ac ? f.an.GetBoneTransform(HumanBodyBones.Head) : null;
            if (kafa == null) { if (f.gozL.gameObject.activeSelf) { f.gozL.gameObject.SetActive(false); f.gozR.gameObject.SetActive(false); } continue; }
            Vector3 bize = (kamPos - kafa.position); float uz = bize.magnitude; bize /= Mathf.Max(0.01f, uz);
            Vector3 yuz = f.kafaBize ? Vector3.RotateTowards(f.t.forward, bize, 70f * Mathf.Deg2Rad, 0f) : f.t.forward;
            bool gorur = Vector3.Dot(yuz, bize) > 0.3f;
            f.gozL.gameObject.SetActive(gorur); f.gozR.gameObject.SetActive(gorur);
            if (!gorur) continue;
            Vector3 sag = Vector3.Cross(Vector3.up, yuz).normalized;
            float s = f.olcek;
            Vector3 pL, pR;
            if (f.kemikL != null && f.kemikR != null) { pL = f.kemikL.position + yuz * 0.012f * s; pR = f.kemikR.position + yuz * 0.012f * s; }
            else
            {
                Vector3 orta = kafa.position + Vector3.up * 0.075f * s + yuz * 0.095f * s;
                pL = orta - sag * 0.031f * s; pR = orta + sag * 0.031f * s;
            }
            float r = Mathf.Max(0.0075f * s, uz * 0.0026f);
            f.gozL.position = pL; f.gozR.position = pR;
            f.gozL.localScale = f.gozR.localScale = Vector3.one * (2f * r);
        }
    }
    static void GozRaporu(string ad)
    {
        var g = figurler.Where(f => f.gorunur).Select(f => $"{f.go.name}:{(f.kemikL != null ? "kemik" : "tahmin")}{(f.gozL.gameObject.activeSelf ? "+" : "-")}");
        L($"  {ad} gozler: " + string.Join(" ", g));
    }

    // kayit cihazinin hareket kutusu icin: gorunur figurlerin ekran kutusu (viewport)
    static void Kutular(int k)
    {
        foreach (var f in figurler)
        {
            if (!f.gorunur) continue;
            // deri sinirlari (SkinnedMeshRenderer.bounds) cok genis cikiyordu: kutu kemiklerden (+ kafa ustu, ayak alti)
            var noktalar = new List<Vector3>();
            if (f.an != null && f.an.isHuman)
                for (int bi = 0; bi < (int)HumanBodyBones.LastBone; bi++)
                {
                    var kt = f.an.GetBoneTransform((HumanBodyBones)bi);
                    if (kt != null) noktalar.Add(kt.position);
                }
            if (noktalar.Count < 4) { var b = Sinir(f); noktalar.Add(b.min); noktalar.Add(b.max); }
            else
            {
                var kafa = f.an.GetBoneTransform(HumanBodyBones.Head);
                if (kafa != null) noktalar.Add(kafa.position + Vector3.up * 0.17f * f.olcek);
                foreach (var ay in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }) { var at = f.an.GetBoneTransform(ay); if (at != null) noktalar.Add(at.position - Vector3.up * 0.08f * f.olcek); }
            }
            float x0 = 9f, y0 = 9f, x1 = -9f, y1 = -9f; bool on = false;
            foreach (var c in noktalar)
            {
                Vector3 v = cam.WorldToViewportPoint(c);
                if (v.z <= 0.05f) continue;
                on = true;
                x0 = Mathf.Min(x0, v.x); y0 = Mathf.Min(y0, v.y); x1 = Mathf.Max(x1, v.x); y1 = Mathf.Max(y1, v.y);
            }
            // omuz / kol kalinligi payi
            float py = (y1 - y0) * 0.03f, px = (y1 - y0) * 0.09f * cam.aspect / 1.7778f;
            x0 -= px; x1 += px; y0 -= py; y1 += py;
            if (!on || x1 < 0f || x0 > 1f || y1 < 0f || y0 > 1f) continue;
            var bb = Sinir(f);
            float uzk = Vector3.Distance(kamPos, bb.center);
            kutuYazi.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3:F4} {4:F4} {5:F4} {6:F4} {7:F2}", k, f.no, f.pf, x0, y0, x1, y1, uzk));
        }
    }

    // ---------------- cekimler ----------------
    static void Cekimler()
    {
        // KAM 04 GUNEY GIRISI: direkte genis kamera, bolge onde, barikatin otesinden gelen suru 13-20 m'de (8. surumde 22-28 m, figurler okunmuyordu)
        cekimler.Add(new Cekim
        {
            ad = "kam1", kareSayisi = 33,
            hazirla = () =>
            {
                Ortam(true); Lambalar(true, 1f); Golgeler(new Vector3(0f, 0f, -40f), 25f); Ates(true); dolgu.enabled = false;
                cam.fieldOfView = 60f; kamPos = new Vector3(4.3f, 4.3f, -49.5f); bakis = new Vector3(-0.6f, 0.9f, -31f);
                renk.postExposure.Override(0.55f); bloom.intensity.Override(0.7f);
                float[] xs = { -4.5f, -2.6f, -0.8f, 1.1f, 2.9f, 4.6f, -3.6f, -1.5f, 0.4f, 2.2f, 4.0f, -5.0f, -2.0f, 1.6f, 3.4f, -0.2f, 5.2f, -3.0f };
                float[] zs = { -37f, -34f, -38.5f, -32f, -36f, -39f, -30f, -27f, -32f, -25f, -29f, -23f, -20f, -22f, -18f, -39.5f, -33f, -39.2f };
                for (int i = 0; i < 18; i++)
                {
                    var f = Yerlestir(i % 4, new Vector3(xs[i], 0f, zs[i]), Yaw(new Vector3(xs[i], 0, zs[i]), new Vector3(xs[i] * 0.3f, 0, -48f)) + R(-15f, 15f), "Walk", R(0f, 1f), R(0.9f, 1.15f));
                    Yuru(f, new Vector3(xs[i] * 0.3f + R(-0.5f, 0.5f), 0f, -48f), R(0.8f, 1.15f));
                }
                // en onde bir dev (barikata dogru) ve kosan parazit
                var dev = Yerlestir(5, new Vector3(0.6f, 0f, -31f), Yaw(new Vector3(0.6f, 0, -31f), new Vector3(0.5f, 0, -48f)), "Walk", 0.2f, 1f); Yuru(dev, new Vector3(0.5f, 0f, -48f), 0.9f);
                var par = Yerlestir(4, new Vector3(-4.8f, 0f, -24f), Yaw(new Vector3(-4.8f, 0, -24f), new Vector3(-1f, 0, -46f)), "Run", 0f, 1.2f); Yuru(par, new Vector3(-1f, 0f, -46f), 4.5f);
            },
            adim = k => { }
        });
        // KAM 02 SAVUNMA HATTI: alcak duvar kamerasi, kadin zombi kameraya yuruyup bakar (0.7 sn)
        cekimler.Add(new Cekim
        {
            ad = "kam2", kareSayisi = 21,
            hazirla = () =>
            {
                Ortam(true); Lambalar(true, 1f); Golgeler(new Vector3(2f, 0f, -40f), 12f); Ates(false); dolgu.enabled = true; dolgu.intensity = 1.2f; dolgu.range = 6f;
                cam.fieldOfView = 58f; kamPos = new Vector3(1.6f, 2.35f, -43.8f); bakis = new Vector3(2.7f, 1.15f, -40.0f);
                renk.postExposure.Override(0.45f); bloom.intensity.Override(0.5f);
                var k = Yerlestir(3, new Vector3(2.9f, 0f, -38.6f), Yaw(new Vector3(2.9f, 0, -38.6f), new Vector3(1.6f, 0, -43.8f)), "Walk", 0.1f, 1.1f, true);
                Yuru(k, new Vector3(1.7f, 0f, -43.5f), 1.0f);
                var iz = Yerlestir(0, new Vector3(0.2f, 0f, -35.5f), Yaw(new Vector3(0.2f, 0, -35.5f), new Vector3(1.6f, 0, -43.8f)), "Walk", 0.6f, 1.0f, true);
                Yuru(iz, new Vector3(1.6f, 0f, -43.5f), 0.9f);
                var pl = Yerlestir(1, new Vector3(4.6f, 0f, -33.5f), Yaw(new Vector3(4.6f, 0, -33.5f), new Vector3(2f, 0, -43f)), "Walk", 0.4f, 1.0f);
                Yuru(pl, new Vector3(2.5f, 0f, -43.5f), 0.85f);
            },
            adim = k => { }
        });
        // YUZ: karanlikta ani yuz; 8. surumde dolgu 0.25 m'de 2.6 ile yuzu yakiyor, kamera 0.85 m'de sapkanin icini goruyordu.
        // simdi 1.05 m, kamera yuzun biraz altindan bakar, dolgu kisik; iki aday: kadin (kam2'de kameraya yuruyen) ve polis
        foreach (var aday in new[] { new { ad = "yuz", pf = 3 }, new { ad = "yuz_b", pf = 1 } })
        {
            int pf = aday.pf;
            cekimler.Add(new Cekim
            {
                ad = aday.ad, kareSayisi = 12, kutu = false,
                hazirla = () =>
                {
                    Ortam(true); Lambalar(true, 0.55f); Golgeler(new Vector3(3f, 0f, -42f), 8f); Ates(false); dolgu.enabled = true; dolgu.intensity = 0.75f; dolgu.range = 3.2f;
                    cam.fieldOfView = 46f; kamPos = new Vector3(3.0f, 1.5f, -42.6f); bakis = new Vector3(3.0f, 1.6f, -41.5f);
                    renk.postExposure.Override(0.15f); bloom.intensity.Override(0.45f);
                    yuzFigur = Yerlestir(pf, new Vector3(3.02f, 0f, -41.55f), Yaw(new Vector3(3.02f, 0, -41.55f), new Vector3(3.0f, 0f, -42.6f)), "Saldiri", 0.06f, 0.55f, true);
                },
                // kamera kafa kemigine bakar, yuzun biraz altinda durur
                adim = k => { var kafa = yuzFigur != null && yuzFigur.an != null && yuzFigur.an.isHuman ? yuzFigur.an.GetBoneTransform(HumanBodyBones.Head) : null; if (kafa != null) { bakis = kafa.position + Vector3.up * 0.05f; kamPos = new Vector3(3.0f, kafa.position.y - 0.1f, -42.6f); } }
            });
        }
        // ARKA: yayin ekraninin arkasinda bulanik gece sokagi (renkli, lambalar yanik, uzakta iki karaltı); islemde agir bulaniklik
        cekimler.Add(new Cekim
        {
            ad = "arka", kareSayisi = 4, goz = true, kutu = false,
            hazirla = () =>
            {
                Ortam(true); Lambalar(true, 1.1f); Golgeler(new Vector3(0f, 0f, -35f), 30f); Ates(true); dolgu.enabled = false;
                cam.fieldOfView = 55f; kamPos = new Vector3(0.6f, 1.75f, -51f); bakis = new Vector3(-0.2f, 1.9f, -22f);
                renk.postExposure.Override(0.7f); bloom.intensity.Override(1.2f);
                var a = Yerlestir(2, new Vector3(-1.2f, 0f, -27f), Yaw(new Vector3(-1.2f, 0, -27f), new Vector3(0.6f, 0, -51f)), "Walk", 0.3f, 0.9f);
                var b = Yerlestir(0, new Vector3(1.8f, 0f, -24f), Yaw(new Vector3(1.8f, 0, -24f), new Vector3(0.6f, 0, -51f)), "Walk", 0.7f, 0.9f);
            },
            adim = k => { }
        });
    }

    static void Cek(string ad, int k)
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{ad}_{k:000}.jpg"), tex.EncodeToJPG(95));
    }

    static void Bitir()
    {
        bitti = true;
        L($"BITTI hata={hata}");
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }
}
