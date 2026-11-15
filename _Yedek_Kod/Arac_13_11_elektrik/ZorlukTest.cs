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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 14.11 zorluk turu - jenerator rolleri (A isik / B ikmal), kutu sureleri, dalga gecisinde can,
// sniper sapmasi, balta caninin tasinmasi, Karantina gece-gunduz
// -ztOut <klasor> -ztSahne <sahne>
public static class ZorlukTest
{
    static string cikti, sahne;
    static int kare, adim, adimBas, hata, vKare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam;
    static RenderTexture rt;
    static Texture2D tex;
    static string etiket = "x";
    static readonly List<Dusman> benim = new List<Dusman>();
    static float barOnce;
    static bool yenidenYuklendi;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }

    public static void Run()
    {
        cikti = Arg("-ztOut") ?? "X:/elektrik/zorluk";
        sahne = Arg("-ztSahne") ?? "Assets/Scenes/SampleScene.unity";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1920, 1080, 24);
        tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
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
            if (kare < 45) return;
            if (gm == null || gm != GameManager.Instance) { if (GameManager.Instance == null) return; Kur(); }
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            Adimlar();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        if (!yenidenYuklendi) gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 18);
        cam = gm.benimCam;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f;
        }
        if (gm.gunSistemi != null)
        {
            var g = gm.gunSistemi;
            float gun = Mathf.Max(0f, g.gunBatimi - g.gunDogumu), gece = 24f - gun;
            L($"gece-gunduz: bir gun {g.gununSuresi} dk, baslangic {g.baslangicSaati}, gun {g.gunDogumu}-{g.gunBatimi}: gunduz {gun} saat = {gun / 24f * g.gununSuresi * 60f:F0} sn, gece {gece} saat = {gece / 24f * g.gununSuresi * 60f:F0} sn, saatDursun {g.saatDursun}");
            g.Saat = 23.4f;
        }
        if (!yenidenYuklendi)
        {
            SavunmaNoktasi.GorevleriDagit();
            L("roller: " + string.Join(", ", SavunmaNoktasi.Hepsi.OrderBy(s => s.transform.position.x).Select(s => s.name + "=" + s.harf + "/" + s.GorevKisa)));
            var sn = gm.Weapons.Select(w => w != null ? w.GetComponent<Sniper>() : null).FirstOrDefault(s => s != null);
            if (sn != null) L($"sniper sapma: kalcadan durarak {sn.TestSapma(false, 0f):F1}, kalcadan yururken {sn.TestSapma(false, 1f):F1}, durbunde {sn.TestSapma(true, 0f):F2} derece; 30 m'de kalcadan +-{Mathf.Tan(sn.TestSapma(false, 0f) * Mathf.Deg2Rad) * 30f:F2} m");
            L($"kutu araliklari (dalga 1): mermi {gm.AmmoBox.spawnInterval:F0} sn, kit {gm.HealthBox.HealtBoxTime} sn, bomba {gm.GranateBoxSpawner.GranatetBoxTime} sn; balta kutu onarimi %{gm.Balta.kutuOnarimi * 100f:0}");
        }
        adimBas = kare;
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Bak(float yaw, float pitch)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        fpc.GetType().GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static void Tasi(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f;
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static SavunmaNoktasi Nokta(int i) => SavunmaNoktasi.Hepsi.OrderBy(x => x.transform.position.x).ElementAtOrDefault(i);
    static int YananLamba() { int n = 0; foreach (var l in Object.FindObjectsOfType<SokakLambasi>()) if (l.Parlaklik > 0.3f) n++; return n; }
    static int KutuIsareti()
    {
        var k = Object.FindObjectOfType<KutuIsaretleri>();
        if (k == null) return -1;
        int n = 0;
        foreach (Transform c in k.transform) if (c.gameObject.activeSelf) n++;
        return n;
    }
    static string Durum() => $"bar %{gm.AttackHeal * 100f:0} A(isik) can %{Nokta(0).KendiCan * 100f:0} B(ikmal) can %{Nokta(1).KendiCan * 100f:0} lamba {YananLamba()} ikmalHizi {SavunmaNoktasi.IkmalHizi:F2} haberlesme {SavunmaNoktasi.HaberlesmeVar} kutuIsareti {KutuIsareti()} dusmanYazisi '{gm.EnemyCounter.text}'";

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                if (G == 1) { Vector3 o = Vector3.zero; foreach (var a in gm.EnemyAttackPoint) o += a.transform.position; o /= gm.EnemyAttackPoint.Length; Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); }
                if (G == 100) { L("baslangic: " + Durum()); etiket = "baslangic"; Cek(cam); Sonraki(); }
                break;
            case 1:
                // B (ikmal) hasar: lambalar yanik kalmali, ikmal yavaslamali
                if (G == 1) gm.AttackHealtBar(0.30f, Nokta(1));
                if (G == 60) { L("B'ye 0.30: " + Durum() + " (lamba degismemeli, hiz dusmeli)"); gm.AttackHealtBar(0.12f, Nokta(1)); }
                if (G == 120) { L("B'ye +0.12 (can %16): " + Durum() + " (haberlesme KESIK olmali)"); etiket = "ikmal_kesik"; Cek(cam); }
                // mermi kutusu alindi: sure yavas akar
                if (G == 130)
                {
                    var k = MermiKutusu.Hepsi.FirstOrDefault(x => x != null);
                    if (k != null) { gm.AmmoBox.NoktaSil(k.noktasi); Object.Destroy(k.gameObject); L($"mermi kutusu alindi, kalan sure {gm.AmmoBox.KalanSure:F1} sn"); }
                    else L("mermi kutusu yok?");
                }
                if (G == 190) { L($"2 sn sonra kalan {gm.AmmoBox.KalanSure:F1} sn (tam hizda 24 olurdu, hiz {SavunmaNoktasi.IkmalHizi:F2})"); }
                // B onar (kit var 1): haberlesme geri
                if (G == 200) { var ap = Nokta(1).transform.position; Tasi(ap + new Vector3(0f, 0f, 2.1f)); Bak(180f, 14f); }
                if (G == 215) { bool ok = JeneratorOnarim.Instance.TestBaslat(); L("B onarimi basladi " + ok); }
                if (G > 215 && !JeneratorOnarim.Mesgul) { L("B onarildi: " + Durum()); Sonraki(); }
                if (G > 500) { L("B onarimi bitmedi?"); Sonraki(); }
                break;
            case 2:
                // A (isik) hasar: lambalar sonmeli, ikmal etkilenmemeli
                if (G == 1) { Vector3 o = Vector3.zero; foreach (var a in gm.EnemyAttackPoint) o += a.transform.position; o /= gm.EnemyAttackPoint.Length; Tasi(o + new Vector3(0f, 0f, -9f)); Bak(0f, -4f); gm.AttackHealtBar(0.30f, Nokta(0)); }
                if (G == 75) { L("A'ya 0.30: " + Durum() + " (lamba azalmali, ikmal hizi 1 olmali)"); etiket = "isik_kesik"; Cek(cam); Sonraki(); }
                break;
            case 3:
                // dalga gecisi: can olduğu gibi kalmali
                if (G == 1)
                {
                    barOnce = gm.AttackHeal;
                    gm.GetType().GetField("remainingEnemy", O).SetValue(gm, 1);
                    var kalip = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(x => x != null);
                    gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
                    var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
                    benim.Add(d);
                    d.Death();
                }
                if (G == 30) { L($"dalga gecisi: bar %{barOnce * 100f:0} -> %{gm.AttackHeal * 100f:0} (AYNI kalmali); " + Durum()); etiket = "dalga_gecisi"; Cek(cam); }
                if (G == 40)
                {
                    // balta cani 37'ye cek, TEKRAR OYNA (kaldigi dalgadan): sahne yeniden yuklenince 37 kalmali
                    var b = gm.Balta;
                    typeof(Balta).GetField("can", O).SetValue(b, 37f);
                    L($"balta cani {b.Can:0} yapildi, TEKRAR OYNA (KosuSuruyor {GameManager.KosuSuruyor})");
                    yenidenYuklendi = true;
                    gm.RestartGame();
                    Sonraki();
                }
                break;
            case 4:
                if (G == 90 && gm != null && gm.Balta != null) { L($"yeniden yuklendi: balta cani {gm.Balta.Can:0} (37 olmali), bar %{gm.AttackHeal * 100f:0} (yeni sahne, 100)"); Sonraki(); }
                if (G > 400) { L("yeniden yukleme olmadi?"); Sonraki(); }
                break;
            case 5:
                if (G == 1) { L("BITTI hata=" + hata); Bitir(); }
                break;
        }
    }

    static void Cek(Camera c)
    {
        var hedef = c.targetTexture;
        c.targetTexture = rt;
        Canvas.ForceUpdateCanvases();
        c.Render();
        c.targetTexture = hedef;
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, $"{vKare++:000}_{etiket}.jpg"), tex.EncodeToJPG(92));
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
