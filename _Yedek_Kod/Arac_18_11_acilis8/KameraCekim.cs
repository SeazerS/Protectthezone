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

// GECICI (sadece kopyada, ses kapali): acilis girisi 8. surum (3. surumun gelistirilmisi) icin guvenlik kamerasi kesitleri KarantinaSokagi'nda cekilir:
// kam1 genis (bolge + ates + suru), kam2 yakin (kameraya yuruyen kadin zombi), yuz (karanlikta ani yuz), golge (siluet: siyah fonda kameradan aydinlatilmis).
// Kareler ham renkli JPG; gece kamerasi islemi kamera_isle8.py'de.  -kcOut <klasor>
public static class KameraCekim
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
    static System.Random rastgele = new System.Random(1808);
    static Light dolgu, arkaIsik;
    const int FPS = 30;

    class Cekim { public string ad; public int kareSayisi; public Action hazirla; public Action<int> adim; }
    static readonly List<Cekim> cekimler = new List<Cekim>();
    static int cekimNo = -1, cekimKare;
    static Figur yuzFigur;

    static readonly string[] Prefablar =
    {
        "Assets/Prefab/Zombies/Girlscout T Masuyama.prefab", "Assets/Prefab/Zombies/copzombie_l_actisdato.prefab",
        "Assets/Prefab/Zombies/Warzombie F Pedroso.prefab", "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab",
        "Assets/Prefab/Zombies/Parasite L Starkie.prefab", "Assets/Prefab/Zombies/Pumpkinhulk L Shaw.prefab"
    };
    class Figur { public GameObject go; public Animator an; public Transform t; public int pf; public bool yuru; public Vector3 hedef; public float hiz; public bool gorunur; public bool kafaBize; }
    static readonly List<Figur> figurler = new List<Figur>();
    class Lamba { public SokakLambasi sl; public Light[] isiklar; public float[] tam; }
    static readonly List<Lamba> lambalar = new List<Lamba>();
    static Vector3 kamPos, bakis;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static float R(float a, float b) => a + (float)rastgele.NextDouble() * (b - a);

    public static void Run()
    {
        cikti = Arg("-kcOut") ?? "E:/ptz_out/kamera8";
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
                cekimNo++; cekimKare = 0;
                if (cekimNo >= cekimler.Count) { Bitir(); return; }
                foreach (var f in figurler) { Goster(f, false); f.yuru = false; }
                cekimler[cekimNo].hazirla();
                L($"cekim {cekimler[cekimNo].ad} basladi");
                return;   // bir kare otursun (ZeminOturtma, animator)
            }
            var c = cekimler[cekimNo];
            c.adim(cekimKare);
            Yuruyenler(1f / FPS);
            Kafalar();
            cam.transform.position = kamPos; cam.transform.rotation = Quaternion.LookRotation((bakis - kamPos).normalized, Vector3.up);
            if (dolgu != null && dolgu.enabled) dolgu.transform.position = kamPos + cam.transform.forward * 0.25f;
            Cek(c.ad, cekimKare);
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
        // 18.11 aksam: kullanici "giris videosunda bizim karakterimiz gozukmesin": kam1'de oyuncunun gri kapsulu (PlayerCapsule/Capsule, katman 8) sokakta duruyordu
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
            if (tn.Contains("Gece") || tn.Contains("Gokyuzu") || tn.Contains("Ortam") || tn.Contains("Yagmur") || tn.Contains("Atmosfer") || tn.Contains("Kutu") || tn.Contains("Dogur") || tn.Contains("Ikmal") || tn.Contains("Sebeke") || tn == "SokakLambasi" || tn.Contains("Jenerator"))
                mb.enabled = false;
        }
        foreach (var l in Object.FindObjectsOfType<Light>(true)) l.enabled = false;
        foreach (var lr in Object.FindObjectsOfType<LineRenderer>(true)) if (!lr.name.StartsWith("Kablo")) lr.enabled = false;
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>(true)) { var r = ps.GetComponent<ParticleSystemRenderer>(); if (r != null) r.enabled = false; }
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
        rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        var vg = new GameObject("KameraCekimVolume");
        vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 100f;
        prof = ScriptableObject.CreateInstance<VolumeProfile>();
        renk = prof.Add<ColorAdjustments>(true); renk.contrast.Override(8f); renk.saturation.Override(-10f); renk.postExposure.Override(0.4f);
        bloom = prof.Add<Bloom>(true); bloom.intensity.Override(0.5f); bloom.threshold.Override(0.9f);
        var ton = prof.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.ACES);
        vol.profile = prof;

        var dg = new GameObject("KameraCekimDolgu");
        dolgu = dg.AddComponent<Light>(); dolgu.type = LightType.Point; dolgu.range = 6f; dolgu.intensity = 1.5f; dolgu.color = new Color(1f, 0.85f, 0.7f); dolgu.enabled = false;
        var ag = new GameObject("KameraCekimArka");
        arkaIsik = ag.AddComponent<Light>(); arkaIsik.type = LightType.Point; arkaIsik.range = 1.9f; arkaIsik.intensity = 60f; arkaIsik.color = Color.white; arkaIsik.enabled = false;

        // figur havuzu
        for (int i = 0; i < 18; i++) Koy(i % 4);
        Koy(5); Koy(4); Koy(1); Koy(3); Koy(2);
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
        var f = new Figur { go = go, an = an, t = go.transform, pf = pf };
        figurler.Add(f);
        Goster(f, false);
        return f;
    }
    static Figur Bos(int pf) => figurler.First(f => f.pf == pf && !f.gorunur);
    static void Goster(Figur f, bool ac)
    {
        if (f.gorunur == ac) return;
        f.gorunur = ac;
        foreach (var r in f.go.GetComponentsInChildren<Renderer>(true)) r.enabled = ac;
        if (!ac) f.t.position = new Vector3(0f, -80f, 0f);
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
        return f;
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

    // ---------------- cekimler ----------------
    static void Cekimler()
    {
        // KAM 04 GUNEY GIRISI: duvara asili genis kamera, bolge + yanan varil + barikat + sokaktan gelen suru (1.1 sn)
        cekimler.Add(new Cekim
        {
            ad = "kam1", kareSayisi = 33,
            hazirla = () =>
            {
                Ortam(true); Lambalar(true, 1f); Golgeler(new Vector3(0f, 0f, -42f), 25f); Ates(true); dolgu.enabled = false; arkaIsik.enabled = false;
                // duvardan uzak, yuksekte: bolge (varil, kum torbalari, jeneratorler) onde, barikatin otesinde yaklasan suru ortada
                cam.fieldOfView = 70f; kamPos = new Vector3(5.6f, 5.3f, -60.5f); bakis = new Vector3(-0.6f, 0.9f, -33f);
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
                Ortam(true); Lambalar(true, 1f); Golgeler(new Vector3(2f, 0f, -40f), 12f); Ates(false); dolgu.enabled = true; dolgu.intensity = 1.2f; arkaIsik.enabled = false;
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
        // YUZ: karanlikta ani yuz, polis zombisi 0.45 m'de, saldiri klibi (agiz acik) (0.4 sn)
        cekimler.Add(new Cekim
        {
            ad = "yuz", kareSayisi = 12,
            hazirla = () =>
            {
                Ortam(true); Lambalar(true, 0.6f); Golgeler(new Vector3(3f, 0f, -42f), 8f); Ates(false); dolgu.enabled = true; dolgu.intensity = 2.6f; dolgu.range = 3f; arkaIsik.enabled = false;
                cam.fieldOfView = 48f; kamPos = new Vector3(3.0f, 1.9f, -42.6f); bakis = new Vector3(3.0f, 2.1f, -41.8f);
                renk.postExposure.Override(0.5f); bloom.intensity.Override(0.4f);
                // 0.85 m onde, saldirinin basi (kollar kalkar, agiz acilir), yavas: 0.6 m'de kafa kameranin icine giriyordu
                yuzFigur = Yerlestir(1, new Vector3(3.02f, 0f, -41.75f), Yaw(new Vector3(3.02f, 0, -41.75f), kamPos), "Saldiri", 0.06f, 0.55f, true);
            },
            // kamera kafa kemigine bakar, kafa hizasinda durur
            adim = k => { var kafa = yuzFigur != null && yuzFigur.an != null && yuzFigur.an.isHuman ? yuzFigur.an.GetBoneTransform(HumanBodyBones.Head) : null; if (kafa != null) { bakis = kafa.position + Vector3.up * 0.03f; kamPos = new Vector3(3.0f, kafa.position.y - 0.06f, -42.6f); } }
        });
        // GOLGE: siyah fonda sadece kameradan aydinlatilan yakin figur (asker), sagdan sola gecer; alfa = parlaklik (kamera_isle8.py)
        cekimler.Add(new Cekim
        {
            ad = "golge", kareSayisi = 16,
            hazirla = () =>
            {
                Ortam(false); Lambalar(false); Ates(false); dolgu.enabled = false;
                RenderSettings.fog = false; cam.backgroundColor = Color.black;
                arkaIsik.enabled = true; arkaIsik.range = 3.2f; arkaIsik.intensity = 90f;
                // kamera hafif yukari bakar: zemin kadraja girmez, figur 1.5 m'de bas + govde olarak gecer
                cam.fieldOfView = 60f; kamPos = new Vector3(3.0f, 1.45f, -42.6f); bakis = new Vector3(3.0f, 1.85f, -40f);
                renk.postExposure.Override(0.3f); bloom.intensity.Override(0f);
                var a = Yerlestir(2, new Vector3(5.6f, 0f, -41.1f), 270f, "Walk", 0.35f, 1.2f);
                Yuru(a, new Vector3(0.2f, 0f, -41.1f), 9f);
            },
            adim = k => { arkaIsik.transform.position = kamPos + cam.transform.forward * 0.15f; }
        });
    }

    static void Cek(string ad, int k)
    {
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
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
