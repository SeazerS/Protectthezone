using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 24.11 isiklandirma taramasi. Calisma anindaki butun isiklar (tur / yogunluk / menzil / golge),
// RenderSettings, kalite / boru hatti, Volume'ler; Karantina gecesi ve Sehir'de kareler (sokak, lamba alti, jenerator destegi, fener,
// atis ani). -isOut <klasor> [-isSaat 23]
public static class IsikTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static Camera cam;
    static FirstPersonController fpc;
    static RenderTexture rt;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static GameManager oncekiGm;
    static float saat = 23f;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o.GetType();
        while (t != null)
        {
            var m = t.GetMethods(O).FirstOrDefault(x => x.Name == ad && x.GetParameters().Length == a.Length);
            if (m != null) return m.Invoke(o, a);
            t = t.BaseType;
        }
        throw new Exception("metot yok " + ad);
    }

    public static void Run()
    {
        cikti = Arg("-isOut") ?? "E:/ptz_out/isik_24_11";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        saat = float.Parse(Arg("-isSaat") ?? "23", System.Globalization.CultureInfo.InvariantCulture);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        int hi = Array.IndexOf(QualitySettings.names, "High");
        if (hi >= 0) QualitySettings.SetQualityLevel(hi, true);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        if (rt == null) rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        if (gm.gunSistemi != null) gm.gunSistemi.Saat = saat;
    }

    static void Cek(string ad)
    {
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        // ortalama parlaklik + koyu piksel orani (teshis)
        var px = tex.GetPixels32();
        double top = 0; int koyu = 0, parlak = 0;
        for (int i = 0; i < px.Length; i += 7) { float l = (0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b) / 255f; top += l; if (l < 0.04f) koyu++; if (l > 0.9f) parlak++; }
        int n = (px.Length + 6) / 7;
        Object.DestroyImmediate(tex);
        L($"kare {ad}: ort parlaklik {top / n:F3}, koyu %{100.0 * koyu / n:F0}, patlak %{100.0 * parlak / n:F1}; saat {(gm.gunSistemi != null ? gm.gunSistemi.SaatiAl() : "-")}");
    }

    static void Bak(float yaw, float pitch = 0f)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static void Yone(Vector3 hedef, float pitch = 0f)
    {
        Vector3 d = hedef - fpc.transform.position; d.y = 0f;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        Bak(yaw, pitch);
    }

    static void Envanter(string etiket)
    {
        var isiklar = Object.FindObjectsOfType<Light>(true);
        int acik = isiklar.Count(l => l.enabled && l.gameObject.activeInHierarchy);
        L($"--- ISIK ENVANTERI {etiket}: {isiklar.Length} isik, {acik} acik; kalite {QualitySettings.names[QualitySettings.GetQualityLevel()]}, boru hatti {(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "-")}");
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) L($"    URP: ek isik/nesne {urp.maxAdditionalLightsCount}, ek golge {urp.supportsAdditionalLightShadows}, golge mesafe {urp.shadowDistance}, HDR {urp.supportsHDR}, MSAA {urp.msaaSampleCount}, yumusak golge {urp.supportsSoftShadows}");
        var ek = cam.GetComponent<UniversalAdditionalCameraData>();
        if (ek != null) L($"    kamera: post {ek.renderPostProcessing}, AA {ek.antialiasing}, golge {ek.renderShadows}, volumeMask {ek.volumeLayerMask.value}");
        L($"    RenderSettings: ambientMode {RenderSettings.ambientMode}, ambient {RenderSettings.ambientLight}, gok {RenderSettings.ambientSkyColor}, ufuk {RenderSettings.ambientEquatorColor}, zemin {RenderSettings.ambientGroundColor}, sis {RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogColor} yog {RenderSettings.fogDensity:F4}, yansima {RenderSettings.reflectionIntensity:F2} {RenderSettings.defaultReflectionMode}");
        foreach (var v in Object.FindObjectsOfType<Volume>(true))
        {
            var p = v.sharedProfile != null ? v.sharedProfile : v.profile;
            string comps = p != null ? string.Join(", ", p.components.Select(c => c.GetType().Name + (c.active ? "" : "(kapali)"))) : "-";
            L($"    VOLUME {v.name}: global {v.isGlobal}, agirlik {v.weight:F2}, aktif {v.enabled && v.gameObject.activeInHierarchy}, profil {(p != null ? p.name : "-")}: {comps}");
            if (p != null)
            {
                if (p.TryGet(out Bloom b)) L($"      Bloom aktif {b.active}: esik {b.threshold.value:F2} ({b.threshold.overrideState}), yogunluk {b.intensity.value:F2} ({b.intensity.overrideState}), sacilma {b.scatter.value:F2}");
                if (p.TryGet(out ColorAdjustments ca)) L($"      ColorAdjustments aktif {ca.active}: pozlama {ca.postExposure.value:F2} ({ca.postExposure.overrideState}), kontrast {ca.contrast.value:F1}, doygunluk {ca.saturation.value:F1}, filtre {ca.colorFilter.value}");
                if (p.TryGet(out Tonemapping tm)) L($"      Tonemapping aktif {tm.active}: {tm.mode.value} ({tm.mode.overrideState})");
                if (p.TryGet(out Vignette vg)) L($"      Vignette aktif {vg.active}: {vg.intensity.value:F2} ({vg.intensity.overrideState}) yumusak {vg.smoothness.value:F2}");
                if (p.TryGet(out LiftGammaGain lgg)) L($"      LiftGammaGain aktif {lgg.active}");
                if (p.TryGet(out ShadowsMidtonesHighlights smh)) L($"      SMH aktif {smh.active}");
                if (p.TryGet(out FilmGrain fg)) L($"      FilmGrain aktif {fg.active}: {fg.intensity.value:F2}");
                if (p.TryGet(out ChromaticAberration cab)) L($"      ChromaticAberration aktif {cab.active}: {cab.intensity.value:F2}");
                if (p.TryGet(out MotionBlur mb)) L($"      MotionBlur aktif {mb.active}: {mb.intensity.value:F2}");
            }
        }
        var sirali = isiklar.OrderByDescending(l => l.intensity).ToList();
        int say = 0;
        foreach (var l in sirali)
        {
            bool on = l.enabled && l.gameObject.activeInHierarchy;
            string ust = l.transform.parent != null ? l.transform.parent.name : "-";
            float uzak = cam != null ? Vector3.Distance(cam.transform.position, l.transform.position) : 0f;
            L($"    {(on ? "ACIK " : "kapali")} {l.type,-11} {l.name,-22} ust {ust,-24} yog {l.intensity,6:F2} menzil {l.range,5:F1} aci {l.spotAngle,3:F0} renk ({l.color.r:F2},{l.color.g:F2},{l.color.b:F2}) golge {l.shadows} mod {l.renderMode} uzak {uzak:F0} m");
            if (++say >= 60) { L("    ..."); break; }
        }
        var lambalar = Object.FindObjectsOfType<SokakLambasi>();
        L($"    SokakLambasi {lambalar.Length}: parlayan {lambalar.Count(x => x.Parlaklik > 0.3f)}, titrek {lambalar.Count(x => x.titrek)}, projektor {lambalar.Count(x => x.Projektor)}, hepYanik {lambalar.Count(x => x.hepYanik)}");
        var sn = SavunmaNoktasi.Hepsi.Count;
        L($"    SavunmaNoktasi {sn}; sebeke {(ElektrikSebekesi.Aktif != null ? ElektrikSebekesi.Aktif.AcikSayisi + "/" + ElektrikSebekesi.Aktif.Toplam : "-")}");
    }

    static SokakLambasi YakinLamba(Vector3 p)
    {
        SokakLambasi en = null; float enU = float.MaxValue;
        foreach (var l in Object.FindObjectsOfType<SokakLambasi>())
        {
            if (l.isiklar == null || l.isiklar.Length == 0 || l.isiklar[0] == null || l.isiklar[0].type != LightType.Point) continue;
            float u = Vector3.Distance(p, l.transform.position);
            if (u < enU) { enU = u; en = l; }
        }
        return en;
    }

    static Vector3 eskiYer;
    static GameObject sokZombi;

    static void Nisan(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        Bak(yaw, pitch);
    }

    static void LambaDurumu(string etiket)
    {
        var jd = JeneratorDestegi.Instance;
        var sn = SavunmaNoktasi.Hepsi.FirstOrDefault(x => x != null);
        var l = jd != null && sn != null ? jd.LambaIsigi(sn) : null;
        Kontrol(l != null, $"calisma lambasi var ({etiket})");
        if (l != null) L($"  lamba {etiket}: yog {l.intensity:F2} acik {l.enabled} golge {l.shadows} aci {l.spotAngle:F0} menzil {l.range:F0} yer {l.transform.position:F1}; isik yonetmeni {(IsikYonetmeni.Aktif != null ? IsikYonetmeni.Aktif.Ozet : "-")}");
        if (etiket.StartsWith("dipte")) Kontrol(l != null && l.intensity > 6f, $"dipte sarj doluyken lamba parlak ({(l != null ? l.intensity : 0f):F1})");
        // oyuncu jeneratorun 5 m yakininda doguyor: sarj bastan dolu, uzaklasinca 8 sn'de bosalir; lamba o sarja gore (taban 3 + destek 9 x sarj)
        float sarj = jd != null ? jd.Sarj : 0f;
        if (etiket.StartsWith("uzak"))
        {
            float bekl = (jd != null ? jd.lambaTaban : 3f) + (jd != null ? jd.lambaDestek : 9f) * sarj;
            Kontrol(l != null && Mathf.Abs(l.intensity - bekl) < 0.2f * bekl + 0.4f, $"uzakta lamba sarja uygun ({(l != null ? l.intensity : 0f):F1}, sarj {sarj:F2}, beklenen {bekl:F1})");
        }
        if (etiket.StartsWith("bosalinca")) Kontrol(l != null && sarj <= 0.01f && l.intensity > 0.5f && l.intensity < 5f, $"sarj bosalinca lamba kisik ({(l != null ? l.intensity : 0f):F1}, sarj {sarj:F2})");
    }

    static void JeneratoreGit(int i, float uzaklik)
    {
        var n = SavunmaNoktasi.Hepsi.Where(x => x != null).ElementAtOrDefault(i);
        if (n == null) return;
        Vector3 c = n.GovdeSiniri.center;
        Vector3 yon = fpc.transform.position - c; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
        Isinla(new Vector3(c.x, fpc.transform.position.y, c.z) + yon * uzaklik);
        Yone(c, uzaklik < 4f ? 12f : 4f);
    }

    static void Kur()
    {
        Bagla();
        eskiYer = fpc.transform.position;
        Bak(0f);
        Sonra(40, () => { Envanter("Karantina gece"); Cek("k01_sokak_on"); });
        Sonra(2, () => Bak(180f));
        Sonra(8, () => Cek("k02_sokak_arka"));
        // lamba alti
        Sonra(2, () =>
        {
            var l = YakinLamba(fpc.transform.position);
            if (l == null) { L("lamba yok"); return; }
            Vector3 lp = l.isiklar[0].transform.position;
            Vector3 yon = fpc.transform.position - lp; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Isinla(new Vector3(lp.x, fpc.transform.position.y, lp.z) + yon * 5f);
            Yone(lp, 14f);
            L($"lamba {l.name}: isik yog {l.isiklar[0].intensity:F1} menzil {l.isiklar[0].range:F1} parlaklik {l.Parlaklik:F2}");
        });
        Sonra(10, () => Cek("k03_lamba_alti"));
        Sonra(2, () => { var l = YakinLamba(fpc.transform.position); if (l != null) { Vector3 lp = l.isiklar[0].transform.position; Isinla(new Vector3(lp.x, fpc.transform.position.y, lp.z) + Vector3.forward * 0.5f); Bak(fpc.transform.eulerAngles.y + 90f, -8f); } });
        Sonra(8, () => Cek("k04_lamba_dibinden"));
        // fener
        Sonra(2, () => { Isinla(eskiYer); Bak(0f); var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) { f.TestPil(1f); f.TestAc(true); } });
        Sonra(24, () =>
        {
            Cek("k05_fener");
            var f = Object.FindObjectOfType<ElFeneri>();
            if (f != null && f.isik != null) L($"fener: acik {f.Acik}, isik enabled {f.isik.enabled} yog {f.isik.intensity:F1} menzil {f.isik.range:F0} aci {f.isik.spotAngle:F0} yer {f.isik.transform.position:F1} kam {cam.transform.position:F1} golge {f.isik.shadows}");
        });
        Sonra(2, () => { var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) f.TestAc(false); });
        // jenerator: uzaktan, sonra dibinde destek sarjli, atis
        Sonra(10, () => JeneratoreGit(0, 11f));
        Sonra(10, () => { Cek("k06_jenerator_uzak"); LambaDurumu("uzakta"); });
        Sonra(2, () => JeneratoreGit(0, 2.2f));
        Sonra(75, () =>
        {
            Cek("k07_jenerator_destek");
            L($"destek: etkin {JeneratorDestegi.Etkin}, sarj {(JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.Sarj : 0f):F2}, carpan {JeneratorDestegi.HasarCarpani:F2}");
            LambaDurumu("dipte sarj dolu");
            var s = SilahTemel.Eldeki; if (s != null) s.AtesEt();
        });
        Sonra(1, () => Cek("k08_jenerator_atis"));
        Sonra(1, () => Cek("k09_jenerator_atis2"));
        // sok: zombi 3.5 m onde, dort atis
        Sonra(10, () =>
        {
            var prefab = gm.Stages != null && gm.Stages.Length > 0 && gm.Stages[0].enemyPrefabs != null && gm.Stages[0].enemyPrefabs.Length > 0 ? gm.Stages[0].enemyPrefabs[0] : null;
            if (prefab == null) { L("zombi prefabi yok"); return; }
            Vector3 p = fpc.transform.position + fpc.transform.forward * 3.5f;
            sokZombi = Object.Instantiate(prefab, p, Quaternion.LookRotation(-fpc.transform.forward));
            foreach (var a in sokZombi.GetComponentsInChildren<Animator>()) a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            JeneratorDestegi.SokSayisi = 0; ZombiSok.Sayi = 0;
            L("sok zombisi kuruldu " + p.ToString("F1"));
        });
        for (int i = 0; i < 4; i++)
        {
            int ii = i;
            Sonra(ii == 0 ? 12 : 4, () =>
            {
                var d = sokZombi != null ? sokZombi.GetComponent<Dusman>() : null;
                if (d == null) return;
                Nisan(d.GovdeSiniri.center + Vector3.up * 0.1f);
                var s = SilahTemel.Eldeki; if (s != null) s.AtesEt();
            });
            Sonra(1, () => { Cek($"k09_sok{ii + 1}"); L($"  sok sayisi {JeneratorDestegi.SokSayisi}, ZombiSok {ZombiSok.Sayi}"); });
        }
        Sonra(2, () =>
        {
            Kontrol(JeneratorDestegi.SokSayisi >= 1 && ZombiSok.Sayi >= 1, $"destekte vurulan zombi sok yedi: {JeneratorDestegi.SokSayisi} / {ZombiSok.Sayi}");
            if (sokZombi != null) Object.Destroy(sokZombi);
        });
        Sonra(10, () => { Bak(fpc.transform.eulerAngles.y + 150f, 0f); });
        Sonra(8, () => { Cek("k10_destek_sokaga_bak"); var s = SilahTemel.Eldeki; if (s != null) s.AtesEt(); });
        Sonra(1, () => Cek("k11_destek_sokaga_atis"));
        Sonra(5, () => { JeneratoreGit(1, 2.2f); });
        Sonra(40, () => Cek("k12_jenerator_b"));
        // uzaklasinca destek suresi (dogma yeri jeneratorun 5 m yakininda: oraya degil, 12 m uzaga)
        Sonra(2, () => { JeneratoreGit(0, 12f); });
        Sonra(30, () => { Cek("k13_destek_uzakta"); L($"destek uzakta: etkin {JeneratorDestegi.Etkin}, kalan {(JeneratorDestegi.Instance != null ? JeneratorDestegi.Instance.Kalan : 0f):F1}"); });
        // sarj bosalinca (ORTA 8 sn) lamba tabana iner
        Sonra(290, () => { Cek("k13b_destek_bitti"); L($"destek bitti: etkin {JeneratorDestegi.Etkin}"); LambaDurumu("bosalinca"); });
        // aksam saati (karsilastirma)
        Sonra(2, () => { if (gm.gunSistemi != null) gm.gunSistemi.Saat = 19.6f; });
        Sonra(10, () => Cek("k14_aksam_19_6"));
        Sonra(2, () => { if (gm.gunSistemi != null) gm.gunSistemi.Saat = 13f; });
        Sonra(10, () => Cek("k15_gunduz_13"));
        Sonra(2, () => { if (gm.gunSistemi != null) gm.gunSistemi.Saat = saat; });
        // Sehir
        Sonra(10, () =>
        {
            oncekiGm = GameManager.Instance;
            GameManager.YeniOyunHazirla();
            typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
            SceneManager.LoadScene("SampleScene");
        });
        Sonra(5, SehirBekle);
    }

    static void SehirBekle()
    {
        if (GameManager.Instance == null || GameManager.Instance == oncekiGm)
        {
            if (kare > 8000) { L("Sehir yuklenmedi"); hata++; return; }
            Sonra(5, SehirBekle);
            return;
        }
        Sonra(40, () => { Bagla(); eskiYer = fpc.transform.position; Bak(0f); });
        Sonra(30, () => { Envanter("Sehir"); Cek("s01_on"); });
        Sonra(2, () => Bak(90f));
        Sonra(8, () => Cek("s02_sag"));
        Sonra(2, () => JeneratoreGit(0, 2.2f));
        Sonra(75, () => { Cek("s03_jenerator_destek"); LambaDurumu("dipte sarj dolu (Sehir)"); var s = SilahTemel.Eldeki; if (s != null) s.AtesEt(); });
        Sonra(1, () => Cek("s04_jenerator_atis"));
        Sonra(2, () => { Bak(fpc.transform.eulerAngles.y + 160f, -4f); });
        Sonra(8, () => Cek("s04b_destek_sokaga"));
        Sonra(2, () =>
        {
            var l = YakinLamba(fpc.transform.position);
            if (l == null) return;
            Vector3 lp = l.isiklar[0].transform.position;
            Vector3 yon = fpc.transform.position - lp; yon.y = 0f; yon = yon.sqrMagnitude > 0.01f ? yon.normalized : Vector3.back;
            Isinla(new Vector3(lp.x, fpc.transform.position.y, lp.z) + yon * 5f);
            Yone(lp, 14f);
        });
        Sonra(10, () => Cek("s05_lamba"));
        Sonra(5, () => L("tamamlandi"));
    }
}
