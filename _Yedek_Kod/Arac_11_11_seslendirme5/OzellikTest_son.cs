using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 09.11 seslendirme kuyrugu, magnum (nisan / yelpaze / delme / son mermi), fener. -otOut <klasor>
public static class OzellikTest
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    // adımlar sırayla: bekle kare (öncekinden sonra) + istenirse koşul (en çok 30 sn)
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static int adimBas, hata;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static readonly List<string> soylenenler = new List<string>();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-otOut") ?? "X:/ozellik_test";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); }
            else if (t == LogType.Warning && m.StartsWith("Seslendirme")) { hata++; L("[uyari] " + m); }
        };
        Seslendirme.Soylendi += ad => { soylenenler.Add(ad); L("  >> seslendirme: " + ad); };
        // ses kapalı: klip süresi kare zamanıyla aksın (unscaledTime gerçek zaman, batch 30 kare/sn'den hızlı)
        Seslendirme.Saat = () => Time.time;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) { isler.Add((bekle, null, a)); }
    // seslendirme susup kuyruk boşalınca (klip süreleri captureFramerate ile kare kare akıyor)
    static void Sessizlesince(int bekle, Action a) { isler.Add((bekle, () => !Seslendirme.Caliyor && SesKuyrugu() == 0, a)); }
    static int SesKuyrugu() { var o = typeof(Seslendirme).GetField("ornek", SO).GetValue(null); return o == null ? 0 : ((System.Collections.ICollection)Al<object>(o, "sira")).Count; }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { adimBas = 40; Kur(); return; }
            if (kare < 40) return;
            if (isler.Count == 0) { Bitir(hata == 0 ? 0 : 1); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 900) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(3); }
    }

    static void Bitir(int kod)
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(kod);
    }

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
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
    static void Yaz(object o, string ad, object v) => Alan(o.GetType(), ad).SetValue(o, v);
    static SilahTemel Silah(int i) => gm.Weapons[i].GetComponent<SilahTemel>();
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));
    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); foreach (var k in Object.FindObjectsOfType<KopanParca>()) Object.Destroy(k.gameObject); }

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        Temizle();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1280, 720, 24);
        tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        disKam = new GameObject("DisKamera").AddComponent<Camera>();
        disKam.enabled = false;
        disKam.fieldOfView = 50f;
        disKam.nearClipPlane = 0.05f;
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // klipler
        string[] adlar = { "baslangic", "dalga_1", "dalga_2", "dalga_3", "dalga_4", "dalga_5", "temiz_1", "temiz_2", "temiz_3", "savunma_kritik", "savunma_onarildi",
                           "boss_ofke", "boss_songuc", "boss_suru", "boss_yenildi", "yanki_dogus", "yanki_kayip", "yanki_rezonans", "kaybettin", "kazandin",
                           "seri_cifte", "seri_uclu", "seri_katliam", "seri_durdurulamaz", "seri_ordu", "kafadan", "uzak_atis" };
        var eksik = adlar.Where(a => Resources.Load<AudioClip>("Seslendirme/" + a) == null).ToList();
        Kontrol(eksik.Count == 0, "seslendirme klipleri yuklendi (" + adlar.Length + "), eksik: " + string.Join(",", eksik));
        float toplam = adlar.Sum(a => { var c = Resources.Load<AudioClip>("Seslendirme/" + a); return c != null ? c.length : 0f; });
        L($"toplam seslendirme {toplam:F1} sn; magnum gumleme {(SesKutuphanesi.Al().magnumGumleme != null ? "var" : "YOK")}");

        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        L($"kalite {QualitySettings.names[QualitySettings.GetQualityLevel()]}, ek isiklar {(urp != null ? urp.additionalLightsRenderingMode.ToString() + " x" + urp.maxAdditionalLightsCount : "?")}");
        Kontrol(urp == null || urp.additionalLightsRenderingMode == UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel, "ek isiklar piksel basina (fener gorunur)");
        Cagir(gm, "LoadStage", 0, 2f, false);
        gm.StopAllCoroutines();
        Sonra(40, SeslendirmeTesti);
    }

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
    }

    static void Bak(Vector3 nokta)
    {
        Vector3 d = nokta - cam.transform.position;
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    static Vector3 Ileri() => Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;

    static Dusman ZombiKoy(string ad, float mesafe, float yan, float can = -1f)
    {
        Vector3 nokta = cam.transform.position + Ileri() * mesafe + Vector3.Cross(Vector3.up, Ileri()) * yan;
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = cam.transform.position - nokta; bakis.y = 0f;
        var z = Object.Instantiate(Kalip(ad), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        if (can > 0f) z.heal = can;
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
        if (z != null && !z.OlduMu) { Vector3 bakis = cam.transform.position - z.transform.position; bakis.y = 0f; z.transform.rotation = Quaternion.LookRotation(bakis); }
    }

    static Transform Kemik(Dusman z, HumanBodyBones b) => z.GetComponent<Animator>().GetBoneTransform(b);

    // ---------------- 1) seslendirme kuyrugu ----------------
    static void SeslendirmeTesti()
    {
        Kontrol(soylenenler.Contains("baslangic"), "ilk dalgada 'baslangic' soylendi: " + string.Join(",", soylenenler));
        L("sahnedeki yankilar: " + string.Join(",", Object.FindObjectsOfType<Yanki>().Select(y => y.name)) + " | kayitli dalga sayisi " + ((System.Collections.IDictionary)typeof(YankiProtokolu).GetField("kayitlar", SO).GetValue(null)).Count);
        var alt = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "Altyazi");
        var altGrup = alt != null ? alt.GetComponent<CanvasGroup>() : null;
        L($"alt yazi: {(alt != null ? alt.GetComponentInChildren<TextMeshProUGUI>().text : "yok")} alfa {(altGrup != null ? altGrup.alpha : -1f)}");
        Seslendirme.Sustur();
        soylenenler.Clear();
        // seri: 2 -> cifte, 3 -> uclu, 5 -> katliam; her satır bitince sıradaki
        Sonra(2, () => Cagir(gm.Hud, "SeriArttir", 2));
        Sessizlesince(2, () => Cagir(gm.Hud, "SeriArttir", 1));
        Sessizlesince(2, () => Cagir(gm.Hud, "SeriArttir", 2));
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.SequenceEqual(new[] { "seri_cifte", "seri_uclu", "seri_katliam" }), "seri spikeri sirayla: " + string.Join(",", soylenenler));
            // yeni basamak çalan duyuruyu keser, hiçbiri düşmez: üst üste iki satır + aynı karede ek satır
            soylenenler.Clear();
            Cagir(gm.Hud, "SeriArttir", 3);     // 8 -> durdurulamaz
            Cagir(gm.Hud, "SeriArttir", 4);     // 12 -> ordu, oncekini keser
            Seslendirme.Soyle("uzak_atis", Seslendirme.Dusuk, 0f, 8f);     // kanal dolu: ek satir hic soylenmez
        });
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.SequenceEqual(new[] { "seri_durdurulamaz", "seri_ordu" }), "iki spiker satiri da soylendi, ek satir dustu: " + string.Join(",", soylenenler));
            soylenenler.Clear();
            // yeni seri: ayni basamak yine soylenir (bekleme yok)
            Cagir(gm.Hud, "SeriyiBitir");
            Cagir(gm.Hud, "SeriArttir", 2);
        });
        Sonra(3, () => { });
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.Count == 1 && soylenenler[0] == "seri_cifte", "ayni basamak tekrar soylendi: " + string.Join(",", soylenenler));
            soylenenler.Clear();
            // kanal bos: ek satir soylenir
            Seslendirme.Soyle("uzak_atis", Seslendirme.Dusuk, 0f, 8f);
        });
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.Count == 1 && soylenenler[0] == "uzak_atis", "kanal bosken ek satir soylendi: " + string.Join(",", soylenenler));
            soylenenler.Clear();
            // savunma kritik (acil) -> onarildi
            gm.HealtBar.fillAmount = 0.5f; gm.AttackHeal = 0.5f;
            gm.AttackHealtBar(0.3f);
        });
        Sonra(3, () => Kontrol(soylenenler.Contains("savunma_kritik"), "savunma kritik hemen soylendi (nefes payi beklemeden): " + string.Join(",", soylenenler)));
        // alt yazı gerçek zamanla açılıyor (duraklatmada da görünsün diye), batch kareleri hızlı: bolca kare bekle
        Sonra(45, () =>
        {
            Cek("altyazi_savunma");
            var altGrup2 = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "Altyazi")?.GetComponent<CanvasGroup>();
            Kontrol(altGrup2 != null && altGrup2.alpha > 0.9f, $"alt yazi gorunur (alfa {altGrup2?.alpha:F2})");
            Kaynaklar.Ayarla(Kaynaklar.Saglik, 2);
            gm.HealHealtBar(0.3f);
        });
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.Contains("savunma_onarildi"), "savunma onarildi soylendi: " + string.Join(",", soylenenler));
            soylenenler.Clear();
            // dalga bitti: temiz -> dalga_2 -> yanki_dogus; yankı oyuncunun dibinde doğuyor, rezonans satırı en sona kalmalı
            Yaz(gm, "remainingEnemy", 1);
            gm.EnemyCounterUpdate(true);
            gm.StopAllCoroutines();
        });
        Sonra(40, () => Kontrol(soylenenler.Count == 1 && soylenenler[0].StartsWith("temiz_"), "dalga bitince once temizlendi satiri: " + string.Join(",", soylenenler)));
        Sessizlesince(2, () =>
        {
            L("sahnedeki yankilar: " + string.Join(",", Object.FindObjectsOfType<Yanki>().Select(y => y.name + (y.Rezonans ? "(rezonans)" : ""))));
            Kontrol(soylenenler.Count >= 3 && soylenenler[1] == "dalga_2" && soylenenler[2] == "yanki_dogus", "temizlendi -> dalga anonsu -> yanki dogusu: " + string.Join(",", soylenenler));
            Kontrol(soylenenler.IndexOf("yanki_rezonans") > soylenenler.IndexOf("yanki_dogus"), "rezonans satiri dogus anonsundan sonra: " + string.Join(",", soylenenler));
            soylenenler.Clear();
            // acil satir calani keser
            Seslendirme.Soyle("dalga_3", Seslendirme.Yuksek);
        });
        Sonra(20, () => Seslendirme.Soyle("kaybettin", Seslendirme.Acil));
        Sonra(3, () => Kontrol(soylenenler.SequenceEqual(new[] { "dalga_3", "kaybettin" }), "acil satir calani kesti: " + string.Join(",", soylenenler)));
        Sessizlesince(2, () =>
        {
            // ayni satir beklemede tekrar etmez
            soylenenler.Clear();
            Seslendirme.Soyle("kafadan", Seslendirme.Dusuk, 0f, 9f);
            Seslendirme.Soyle("kafadan", Seslendirme.Dusuk, 0f, 9f);
        });
        Sessizlesince(2, () =>
        {
            Kontrol(soylenenler.Count(s => s == "kafadan") == 1, "bekleme suresinde tekrar yok: " + string.Join(",", soylenenler));
            soylenenler.Clear();
        });
        Sonra(5, MagnumTesti);
    }

    // ---------------- 2) magnum ----------------
    static void MagnumTesti()
    {
        var m = (Magnum)Silah(2);
        Vector3 hipKonum = Vector3.zero;
        Vector2 sensor = Vector2.zero;
        gm.SilahiAnindaDegistir(2);
        Sonra(5, () =>
        {
            hipKonum = m.transform.localPosition;
            sensor = cam.sensorSize;
            L($"magnum: kafa carpani {m.kafaCarpani}, guc {m.power}, aralik {m.dısarıdaAtesSıklıgı}, tepme dikey {m.tepme.dikey} fov {m.tepme.fovVurus}, vurus savrulma {m.vurus.savrulma} kafaDurdurma {m.vurus.kafaDurdurma}");
            Kontrol(m.kafaCarpani == 3f && Mathf.Abs(m.dısarıdaAtesSıklıgı - 0.5f) < 0.001f && m.vurus.kafaDurdurma > 0f, "prefab degerleri yeni");
            L($"bel pozu: konum {m.transform.localPosition:F3} euler {m.transform.localRotation.eulerAngles:F1} namlu ekseni {m.NamluEkseniKamera:F3} tambur {m.TamburKamera:F3}");
            L("magnum parcalari: " + string.Join(" | ", m.GetComponentsInChildren<Renderer>().Where(r => r.enabled).Select(r => $"{r.name}({r.GetType().Name.Replace("Renderer", "")}) z{m.transform.parent.InverseTransformPoint(r.bounds.center).z - m.TamburKamera.z:+0.000;-0.000} ust{m.transform.parent.InverseTransformPoint(r.bounds.center).y + r.bounds.extents.y - m.TamburKamera.y:+0.000;-0.000}")));
            Bak(cam.transform.position + Ileri() * 20f + Vector3.up * 1.2f);
        });
        Sonra(3, () => Cek("magnum_bel"));
        Sonra(1, () => { Magnum.TestNisan = true; });
        Sonra(12, () =>
        {
            var sniper = Object.FindObjectOfType<Sniper>(true);
            Kontrol(m.NisanOrani > 0.99f && Mathf.Abs(Sniper.ZoomOrani - m.nisanBuyutme) < 0.01f && Mathf.Abs(cam.sensorSize.y * m.nisanBuyutme - sensor.y) < 0.01f,
                $"nisan: oran {m.NisanOrani:F2}, zoom {Sniper.ZoomOrani:F2}, sensor {cam.sensorSize.y:F2} (taban {sensor.y:F2})");
            Kontrol(sniper == null || sniper.Crosshair == null || !sniper.Crosshair.activeSelf, "nisanda nisangah gizli");
            Vector3 eksen = m.NamluEkseniKamera, tambur = m.TamburKamera;
            Kontrol(Vector3.Dot(eksen, Vector3.forward) > 0.999f && Mathf.Abs(tambur.x) < 0.005f && Mathf.Abs(tambur.y + m.NisanGozHizasiSon) < 0.005f && m.NisanGozHizasiSon != m.nisanGozHizasi,
                $"nisanda namlu kameraya paralel, arpacik goz hizasinda: eksen {eksen:F3}, tambur {tambur:F3}, goz hizasi {m.NisanGozHizasiSon:F3} (modelden), kok {m.transform.localPosition:F3} euler {m.transform.localRotation.eulerAngles:F1}");
            Cek("magnum_nisan");
        });
        // nişandayken yakın zombiye kafadan: tek atış
        Dusman kafaHedef = null;
        Sonra(2, () => { kafaHedef = ZombiKoy("Warzombie", 6f, 0f); });
        Sonra(4, () => { Durdur(kafaHedef); Bak(Kemik(kafaHedef, HumanBodyBones.Head).position + Vector3.up * 0.05f); });
        Sonra(3, () =>
        {
            Yaz(m, "kalanMermi", 6);
            m.atesEdebilirMi = true;
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            float can = kafaHedef.heal;
            Cagir(m, "TetikCek");
            Kontrol(kafaHedef.OlduMu, $"nisanda kafadan tek atis oldurdu: can {can} -> {kafaHedef.heal}, oldu {kafaHedef.OlduMu}");
            Cek("magnum_nisan_ates");
        });
        Sonra(10, () => { Magnum.TestNisan = false; });
        Sonra(12, () =>
        {
            Kontrol(m.NisanOrani < 0.001f && Mathf.Abs(cam.sensorSize.y - sensor.y) < 0.01f && Mathf.Abs(Sniper.ZoomOrani - 1f) < 0.001f, $"nisandan cikinca kamera eski: sensor {cam.sensorSize.y:F2} zoom {Sniper.ZoomOrani:F2}");
            Kontrol((m.transform.localPosition - hipKonum).magnitude < 0.02f, $"silah bele dondu: fark {(m.transform.localPosition - hipKonum).magnitude:F4} (bekleme animasyonu payi)");
            var sniper = Object.FindObjectOfType<Sniper>(true);
            Kontrol(sniper == null || sniper.Crosshair == null || sniper.Crosshair.activeSelf, "nisangah geri geldi");
            Temizle();
        });
        // delip geçme: arka arkaya iki zombi
        Dusman on = null, arka = null;
        Sonra(3, () => { on = ZombiKoy("Warzombie", 5f, 0f, 1000f); arka = ZombiKoy("copzombie", 8.5f, 0f, 1000f); });
        Sonra(4, () => { Durdur(on); Durdur(arka); Bak(on.GovdeSiniri.center); });
        Sonra(2, () =>
        {
            float c1 = on.heal, c2 = arka.heal;
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            Cagir(m, "TetikCek");
            float h1 = c1 - on.heal, h2 = c2 - arka.heal;
            Kontrol(h1 > 0f && h2 > 0f && h2 < h1, $"mermi delip gecti: on {h1:F0}, arka {h2:F0} (beklenen %60)");
            float sonraki = Al<float>(m, "ıcerideAtesSıklıgı") - Time.time;
            Kontrol(Mathf.Abs(sonraki - m.dısarıdaAtesSıklıgı) < 0.02f, $"tek tik araligi {sonraki:F2} sn");
        });
        Sonra(1, () => Cek("magnum_ates"));
        // yelpaze: tetik basılı kalıyor
        Sonra(20, () =>
        {
            Magnum.TestTetik = true;
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            Yaz(m, "kalanMermi", 6);
            Durdur(on); Bak(on.GovdeSiniri.center);
        });
        Sonra(2, () =>
        {
            // ilk basış: tetik önceki atıştan sonra bırakılmıştı -> normal atış
            float c1 = on.heal;
            Cagir(m, "TetikCek");
            Kontrol(!m.SonAtisYelpaze && Mathf.Abs(c1 - on.heal - m.power) < 1f, $"basili tutusun ilk atisi normal: yelpaze {m.SonAtisYelpaze}, hasar {c1 - on.heal:F0}");
        });
        Sonra(3, () =>
        {
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            float c1 = on.heal;
            Cagir(m, "TetikCek");
            float sonraki = Al<float>(m, "ıcerideAtesSıklıgı") - Time.time;
            Kontrol(m.SonAtisYelpaze && m.YelpazeSayisi == 1 && Mathf.Abs(sonraki - m.dısarıdaAtesSıklıgı * m.yelpazeAraligi) < 0.02f && Mathf.Abs(c1 - on.heal - m.power * m.yelpazeHasari) < 1f,
                $"yelpaze 1: sayi {m.YelpazeSayisi}, aralik {sonraki:F2} (beklenen {m.dısarıdaAtesSıklıgı * m.yelpazeAraligi:F2}), hasar {c1 - on.heal:F0} (x{m.yelpazeHasari})");
            Cek("magnum_yelpaze");
        });
        Sonra(3, () =>
        {
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            Cagir(m, "TetikCek");
            Kontrol(m.SonAtisYelpaze && m.YelpazeSayisi == 2, $"yelpaze 2: sayi {m.YelpazeSayisi}");
        });
        Sonra(3, () => { Magnum.TestTetik = false; });
        // son mermi
        Sonra(5, () =>
        {
            Yaz(m, "kalanMermi", 1);
        });
        Sonra(3, () =>
        {
            Kontrol(m.KalanMermi != null && m.KalanMermi.color == m.sonMermiRengi, "son mermide sayi turuncu");
            Durdur(on); Bak(on.GovdeSiniri.center);
            Yaz(m, "ıcerideAtesSıklıgı", 0f);
            float c1 = on.heal;
            Cagir(m, "TetikCek");
            float h = c1 - on.heal;
            Kontrol(Mathf.Abs(h - m.power * m.sonMermiHasari) < 1f, $"son mermi hasari {h:F0} (beklenen {m.power * m.sonMermiHasari:F0})");
            Cek("magnum_son_mermi");
        });
        Sonra(3, () => Kontrol(m.KalanMermi != null && m.KalanMermi.color != m.sonMermiRengi, "tambur bosalinca sayi rengi normale dondu"));
        Sonra(5, () => { Temizle(); gm.SilahiAnindaDegistir(0); });
        Sonra(5, FenerTesti);
    }

    // ---------------- 3) fener ----------------
    static void FenerTesti()
    {
        var fener = Object.FindObjectOfType<ElFeneri>();
        Kontrol(fener != null, "ElFeneri var");
        if (fener == null) return;
        GameObject duvar = null;
        float kapaliParlaklik = 0f;
        Sonra(1, () =>
        {
            if (gm.gunSistemi != null) gm.gunSistemi.Saat = 23.5f;
            // 4 m önde gri duvar: huzme ölçülsün
            duvar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            duvar.name = "TestDuvari";
            duvar.transform.position = cam.transform.position + Ileri() * 4f;
            duvar.transform.rotation = Quaternion.LookRotation(Ileri());
            duvar.transform.localScale = new Vector3(6f, 4f, 0.2f);
            duvar.GetComponent<Renderer>().material.color = new Color(0.5f, 0.5f, 0.5f);
            Bak(duvar.transform.position);
        });
        Sonra(15, () =>
        {
            L($"gece: saat {gm.gunSistemi?.Saat:F1}, gece agirligi {gm.gunSistemi?.GeceAgirligi:F2}");
            Cek("fener_kapali");
            kapaliParlaklik = OrtaParlaklik();
            var panel = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "Fener_Panel");
            Kontrol(panel != null && panel.gameObject.activeInHierarchy, "HUD'da Fener_Panel var: " + (panel != null ? string.Join("|", panel.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text)) + " @" + panel.anchoredPosition : "yok"));
            Kontrol(PlayerPrefs.GetInt("Ipucu_Fener", 0) > 0, "gece fener ipucu gosterildi");
            Cagir(fener, "Ac", true);
        });
        Sonra(2, () => Cek("fener_acilis"));
        Sonra(12, () =>
        {
            Cek("fener_acik");
            float acikParlaklik = OrtaParlaklik();
            Kontrol(acikParlaklik > kapaliParlaklik * 1.5f + 0.02f && acikParlaklik < 0.97f, $"huzme duvari aydinlatti, 4 m'de patlamiyor: ekran ortasi parlaklik {kapaliParlaklik:F3} -> {acikParlaklik:F3}");
            var isik = Al<Light>(fener, "isik");
            var yay = Al<Light>(fener, "yayilma");
            var kameraT = Al<Transform>(fener, "kamera");
            bool isin = Physics.Raycast(isik.transform.position, isik.transform.forward, out RaycastHit fh, 50f);
            L($"fener kamerasi {kameraT.name} @{kameraT.position:F2} (oyun kam {cam.name} @{cam.transform.position:F2}); isik @{isik.transform.position:F2} ileri {isik.transform.forward:F2} kam ileri {cam.transform.forward:F2}; duvara {Vector3.Distance(isik.transform.position, duvar.transform.position):F2} m; isin {(isin ? fh.collider.name + " " + fh.distance.ToString("F2") + " m" : "bos")}");
            var dr = duvar.GetComponent<Renderer>();
            var kd = cam.GetUniversalAdditionalCameraData();
            L($"isik: tip {isik.type} mod {isik.renderMode} bake {isik.lightmapBakeType} mask {isik.cullingMask} katman {isik.renderingLayerMask} golge {isik.shadows} menzil {isik.range}; duvar {dr.sharedMaterial.shader.name} katman {dr.renderingLayerMask}; sahnede {Object.FindObjectsOfType<Light>().Count(l => l.enabled && l.type != LightType.Directional)} etkin ek isik; kam pp {kd.renderPostProcessing} renderer {kd.scriptableRenderer?.GetType().Name}");
            Kontrol(fener.Acik && isik.enabled && Mathf.Abs(isik.intensity - fener.huzmeGucu) < 0.01f && fener.huzmeGucu < 30f && yay.enabled && yay.intensity > 0f, $"fener acik: ana {isik.intensity:F1}, yayilma {yay.intensity:F1}, aci {isik.spotAngle}/{yay.spotAngle}");
            var panel = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "Fener_Panel");
            Kontrol(panel != null && panel.GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.text == "AÇIK"), "gosterge ACIK yaziyor");
            // yandan: huzme duvara
            disKam.transform.position = cam.transform.position + Vector3.Cross(Vector3.up, Ileri()) * 3f + Vector3.up * 0.5f;
            disKam.transform.rotation = Quaternion.LookRotation(cam.transform.position + Ileri() * 8f - disKam.transform.position);
            Cek("fener_yandan", disKam);
            Cagir(fener, "Ac", false);
        });
        Sonra(8, () =>
        {
            var isik = Al<Light>(fener, "isik");
            Kontrol(!fener.Acik && !isik.enabled, $"fener kapandi: etkin {isik.enabled}");
            Cek("fener_kapandi");
            if (duvar != null) Object.Destroy(duvar);
            if (gm.gunSistemi != null) gm.gunSistemi.Saat = 8f;
        });
    }

    // son çekilen görüntünün ortasındaki parlaklık (0-1)
    static float OrtaParlaklik()
    {
        var px = tex.GetPixels(tex.width / 2 - 60, tex.height / 2 - 60, 120, 120);
        float t = 0f;
        foreach (var c in px) t += c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        return t / px.Length;
    }
}
