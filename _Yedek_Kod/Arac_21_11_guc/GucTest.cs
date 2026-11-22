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
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 21.11 nefes karti (sol alt), kukreme yavaslatmasi, jenerator destegi sarj + silah ustu elektrik efekti. -gtOut <klasor>
// 1) kuzey caddesinde shift: kart gorunur (KOSU), tukenince YORGUN (kizil), dolunca soner; kartin yeri Hud sutununun ustu
// 2) Yavaslat(3, 0.5): kosu hizi yariya iner, 3.5 sn sonra geri gelir; boss prefabinin Patla'si (kukreme) ayni yavaslamayi + korkuyu verir
// 3) jenerator A'nin dibi: sarj 1 sn'de dolar, hasar x1.15, silahin ustunde arklar / kivilcim / isik; 20 m uzaklasinca 8 sn'de soner (ORTA)
public static class GucTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static void S(string ad, object v) => typeof(GameManager).GetField(ad, O).SetValue(gm, v);
    static float Hiz => (float)typeof(FirstPersonController).GetField("_olculenYatayHiz", O).GetValue(fpc);

    public static void Run()
    {
        cikti = Arg("-gtOut") ?? "E:/ptz_out/guc_21_11";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = false;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 45) { adimBas = kare; Kur(); return; }
            if (kare < 45) return;
            Izle();
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 900) return;
            if (adim.kosul != null && !adim.kosul()) L("UYARI: kosul 30 sn'de saglanmadi, adim yine de islendi");
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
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

    static void Cek(string ad)
    {
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(88));
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - (fpc.transform.position + Vector3.up * 1.5f);
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) p = h.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // koşu alanı: kuzey caddesi (19, 26..62); ucuna gelince başa ışınla
    static bool kosuAlani, kosuyordu, olcuyor;
    static float kosuBas = -1f, tukenmeAni = -1f, enYuksekHiz, olcumEnYuksek, olcumToplam; static int olcumSayi, sonLog;
    static int arkGorulen, arkOrnek; static float isikEnYuksek, kivilcimEnYuksek;

    static void Izle()
    {
        if (kosuAlani)
        {
            if (fpc.transform.position.z > 62f) Isinla(new Vector3(19f, 1f, 26f));
            bool k = fpc.Kosuyor;
            if (k && !kosuyordu && kosuBas < 0f) kosuBas = Time.time;
            if (k) enYuksekHiz = Mathf.Max(enYuksekHiz, Hiz);
            if (!k && kosuyordu && tukenmeAni < 0f && fpc.Yorgun) tukenmeAni = Time.time;
            kosuyordu = k;
            if (olcuyor) { olcumEnYuksek = Mathf.Max(olcumEnYuksek, Hiz); olcumToplam += Hiz; olcumSayi++; }
            if (kare - sonLog >= 30) { sonLog = kare; L($"  nefes {fpc.Dayaniklilik:F2} yorgun {fpc.Yorgun} kosuyor {k} hiz {Hiz:F1} carpan {fpc.HizCarpani:F2} kart {(HudGorunum.Aktif != null && HudGorunum.Aktif.KosuCubuguGorunur)}"); }
        }
        var ef = Object.FindObjectOfType<SilahGucEfekti>();
        if (ef != null && ef.gameObject.activeInHierarchy)
        {
            arkOrnek++;
            int ark = ef.GetComponentsInChildren<LineRenderer>().Count(l => l.positionCount > 0);
            if (ark > 0) arkGorulen++;
            var l_ = ef.GetComponentInChildren<Light>(); if (l_ != null) isikEnYuksek = Mathf.Max(isikEnYuksek, l_.intensity);
            var ps = ef.GetComponentInChildren<ParticleSystem>(); if (ps != null) kivilcimEnYuksek = Mathf.Max(kivilcimEnYuksek, ps.emission.rateOverTime.constant);
        }
    }

    static GameObject bossGo;

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc.GetComponent<StarterAssetsInputs>();
        cam = gm.benimCam;
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        S("currentStageIndex", son);
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        L($"oyuncu {fpc.transform.position:F1}, MoveSpeed {fpc.MoveSpeed} SprintSpeed {fpc.SprintSpeed}; ORTA destek x{Zorluk.Simdiki.jeneratorDestek} sure {Zorluk.Simdiki.jeneratorDestekSuresi} sn");
        Kontrol(Mathf.Approximately(Zorluk.Simdiki.jeneratorDestekSuresi, 8f), "ORTA jeneratorDestekSuresi 8 sn");
        Kontrol(HudGorunum.Aktif != null, "HudGorunum kurulu");
        var kart = GameObject.Find("KosuNefesi");
        Kontrol(kart != null && kart.transform.parent != null && kart.transform.parent.name == "Hud", "nefes karti Hud sutununun altinda (sol alt): " + (kart != null ? kart.transform.parent.name + " " + ((RectTransform)kart.transform).anchoredPosition : "YOK"));

        // ---- 1) nefes kartı
        Sonra(5, () =>
        {
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.5f, 80f));
            kosuAlani = true;
            girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
            L("kosu basladi (kuzey caddesi)");
        });
        Kosulla(30, () => fpc.Kosuyor, () => L($"kosuyor; nefes {fpc.Dayaniklilik:F2}"));
        Sonra(60, () =>
        {
            Cek("1_nefes_karti_kosu");
            var h = HudGorunum.Aktif;
            Kontrol(h.KosuCubuguGorunur && h.KosuCubuguDoluluk > 0.4f && h.KosuCubuguDoluluk < 0.85f, $"kosarken nefes karti gorunur, doluluk {h.KosuCubuguDoluluk:F2} (nefes {fpc.Dayaniklilik:F2})");
        });
        Kosulla(1, () => tukenmeAni > 0f, () => Kontrol(fpc.Yorgun && !fpc.Kosuyor, $"tukendi: yorgun {fpc.Yorgun}, kosu {tukenmeAni - kosuBas:F1} sn surdu"));
        Sonra(12, () =>
        {
            Cek("1_nefes_karti_yorgun");
            Kontrol(HudGorunum.Aktif.KosuCubuguGorunur, "yorgunken kart gorunur (YORGUN kizil)");
            girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        });
        Kosulla(1, () => fpc.Dayaniklilik >= 0.995f, () => { });
        Sonra(45, () => { Kontrol(!HudGorunum.Aktif.KosuCubuguGorunur, "nefes dolunca kart sondu"); Cek("1_nefes_dolu_kart_yok"); });

        // ---- 2) yavaşlama: doğrudan, sonra bossun kükremesiyle
        Sonra(5, () =>
        {
            Isinla(new Vector3(19f, 1f, 26f));
            Bak(new Vector3(19f, 1.5f, 80f));
            kosuBas = -1f; tukenmeAni = -1f; kosuyordu = false; enYuksekHiz = 0f;
            kosuAlani = true;
            girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        });
        Kosulla(20, () => fpc.Kosuyor && Hiz > fpc.SprintSpeed * 0.8f, () =>
        {
            normalHiz = Hiz;
            fpc.Yavaslat(3f, 0.5f);
            olcuyor = true; olcumEnYuksek = 0f; olcumToplam = 0f; olcumSayi = 0;
            L($"Yavaslat(3, 0.5) cagrildi; normal kosu hizi {normalHiz:F1}, carpan {fpc.HizCarpani:F2}");
            Kontrol(fpc.Yavas && Mathf.Approximately(fpc.HizCarpani, 0.5f), "yavaslama acik, carpan 0.5");
        });
        Sonra(45, () =>
        {
            olcuyor = false;
            float ort = olcumSayi > 0 ? olcumToplam / olcumSayi : 0f;
            // ilk yarim saniye hiz dusuyor: en yuksek degil ortalama; 1.5 sn'de ortalama normalin ~%55-70'i
            Kontrol(ort < normalHiz * 0.75f && ort > normalHiz * 0.35f, $"yavasken 1.5 sn ortalama hiz {ort:F1} (normal {normalHiz:F1}, en yuksek {olcumEnYuksek:F1})");
        });
        Kosulla(1, () => !fpc.Yavas, () => L($"yavaslama bitti; carpan {fpc.HizCarpani:F2}"));
        Sonra(20, () =>
        {
            Kontrol(Mathf.Approximately(fpc.HizCarpani, 1f) && Hiz > normalHiz * 0.85f, $"3.5 sn sonra hiz geri geldi: {Hiz:F1}");
            girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        });
        Sonra(10, () =>
        {
            // boss 10 m önde; kükreme fonksiyonu doğrudan (zamanlama BossKukremesi'nin kendi testinde)
            var prefab = gm.Stages[gm.Stages.Length - 1].bossPrefab;
            if (prefab == null) { Kontrol(false, "boss prefabi yok"); return; }
            Vector3 p = fpc.transform.position + fpc.transform.forward * 10f;
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
            bossGo = Object.Instantiate(prefab, p, Quaternion.LookRotation(fpc.transform.position - p));
            foreach (var an in bossGo.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Bak(p + Vector3.up * 2f);
            L("boss kuruldu " + p.ToString("F1"));
        });
        Sonra(40, () =>
        {
            var bk = bossGo != null ? bossGo.GetComponent<BossKukremesi>() : null;
            Kontrol(bk != null, "BossKukremesi bileseni var");
            if (bk == null) return;
            girdi.move = new Vector2(0f, 1f); girdi.sprint = true; kosuAlani = true; kosuBas = -1f; kosuyordu = false;
            typeof(BossKukremesi).GetMethod("Patla", O).Invoke(bk, null);
            L($"Patla cagrildi; korku {bk.SonKorku:F2} kudurma {bk.SonKudurma}; yavas {fpc.Yavas} carpan {fpc.HizCarpani:F2} KorkuEtkisi {KorkuEtkisi.Siddet:F2}");
            Kontrol(fpc.Yavas && fpc.HizCarpani < 0.75f, $"kukreme oyuncuyu yavaslatti (carpan {fpc.HizCarpani:F2}, korku {bk.SonKorku:F2})");
        });
        // korku 0.15 sn'de girer: ayni karede 0 okunur, 0.4 sn sonra bak
        Sonra(12, () =>
        {
            Kontrol(KorkuEtkisi.Siddet > 0.3f, $"korku etkisi {KorkuEtkisi.Siddet:F2}");
            Cek("2_kukreme_yavas"); girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false; if (bossGo != null) Object.Destroy(bossGo); KorkuEtkisi.Temizle();
        });

        // ---- 3) jeneratör desteği: A'nın dibi
        Sonra(30, () =>
        {
            var sn = SavunmaNoktasi.Hepsi.Where(s => s != null).OrderBy(s => s.transform.position.x).FirstOrDefault();
            if (sn == null) { Kontrol(false, "savunma noktasi yok"); return; }
            Bounds b = sn.GovdeSiniri;
            Vector3 yon = (fpc.transform.position - b.center); yon.y = 0f; yon = yon.sqrMagnitude > 0.1f ? yon.normalized : Vector3.back;
            Vector3 p = b.center + yon * (b.extents.magnitude + 2.2f); p.y = b.min.y;
            Isinla(p);
            gm.SilahiAnindaDegistir(0);
            Bak(b.center + Vector3.up * 0.3f);
            jenGovde = b; jenAd = sn.name;
            arkGorulen = 0; arkOrnek = 0; isikEnYuksek = 0f; kivilcimEnYuksek = 0f;
            L($"jenerator {sn.name} dibine isinlandi ({p:F1}); eldeki {(SilahTemel.Eldeki != null ? SilahTemel.Eldeki.SilahAdı : "-")}");
        });
        Sonra(15, () =>
        {
            var jd = JeneratorDestegi.Instance;
            Kontrol(jd != null && jd.Icerde, $"destek icerde (0.5 sn): sarj {(jd != null ? jd.Sarj : -1f):F2}");
            Kontrol(jd != null && jd.Sarj > 0.2f && jd.Sarj < 0.95f, $"sarj doluyor: {(jd != null ? jd.Sarj : -1f):F2}");
            Kontrol(Mathf.Approximately(JeneratorDestegi.HasarCarpani, 1.15f), $"hasar carpani ilk kareden {JeneratorDestegi.HasarCarpani:F2}");
        });
        Sonra(30, () =>
        {
            var jd = JeneratorDestegi.Instance;
            Kontrol(jd != null && jd.Sarj >= 0.99f, $"1.5 sn sonra sarj dolu: {(jd != null ? jd.Sarj : -1f):F2}");
            var ef = Object.FindObjectOfType<SilahGucEfekti>();
            Kontrol(ef != null && ef.gameObject.activeInHierarchy && SilahTemel.Eldeki != null && ef.transform.parent == SilahTemel.Eldeki.transform, "silah efekti eldeki silaha bagli: " + (ef != null && ef.transform.parent != null ? ef.transform.parent.name : "-"));
            Kontrol(arkOrnek > 0 && arkGorulen > arkOrnek / 4, $"arklar goruldu: {arkGorulen}/{arkOrnek} karede");
            Kontrol(isikEnYuksek > 0.3f, $"silah isigi en yuksek {isikEnYuksek:F2}");
            Kontrol(kivilcimEnYuksek > 5f, $"kivilcim orani en yuksek {kivilcimEnYuksek:F1}/sn");
            Cek("3_destek_silah_dipte");
        });
        Sonra(8, () => { Bak(jenGovde.center + Vector3.up * 0.3f + Vector3.right * 2f); });
        Sonra(4, () => Cek("3_destek_silah_dipte_b"));
        Sonra(2, () =>
        {
            Vector3 yon = (fpc.transform.position - jenGovde.center); yon.y = 0f; yon.Normalize();
            Isinla(jenGovde.center + yon * 22f);
            Bak(jenGovde.center + Vector3.up * 0.5f);
            ayrilma = Time.time;
            L("22 m uzaklasildi");
        });
        Sonra(15, () =>
        {
            var jd = JeneratorDestegi.Instance;
            Kontrol(jd != null && !jd.Icerde && jd.Aktif, $"uzakta: icerde {(jd != null && jd.Icerde)}, aktif {(jd != null && jd.Aktif)}, kalan {(jd != null ? jd.Kalan : -1f):F1} sn, sarj {(jd != null ? jd.Sarj : -1f):F2}");
            Kontrol(jd != null && jd.Kalan > 6.8f && jd.Kalan < 7.8f, $"0.5 sn sonra kalan ~7.5 sn: {(jd != null ? jd.Kalan : -1f):F1}");
            Cek("3_destek_uzakta_cip");
        });
        Kosulla(1, () => JeneratorDestegi.Instance == null || !JeneratorDestegi.Instance.Aktif, () =>
        {
            float sure = Time.time - ayrilma;
            Kontrol(sure > 7.3f && sure < 8.8f, $"destek uzaklastiktan {sure:F1} sn sonra sondu (hedef 8)");
            Kontrol(Mathf.Approximately(JeneratorDestegi.HasarCarpani, 1f), "hasar carpani 1'e dondu");
        });
        Sonra(20, () =>
        {
            var ef = Object.FindObjectOfType<SilahGucEfekti>();
            var l_ = ef != null ? ef.GetComponentInChildren<Light>() : null;
            Kontrol(l_ == null || l_.intensity < 0.05f, $"sondukten sonra silah isigi {(l_ != null ? l_.intensity : 0f):F2}");
            int ark = ef != null ? ef.GetComponentsInChildren<LineRenderer>().Count(l => l.positionCount > 0) : 0;
            Kontrol(ark == 0, "sondukten sonra ark yok");
            Cek("3_destek_sondu");
        });
    }

    static float normalHiz, ayrilma;
    static Bounds jenGovde; static string jenAd;
}
