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
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 14.11 gece zorlastirma turu - boss evreleri / cagri / bar, balta kirilma, zafer sahnesi + panel
// -tgOut <klasor>
public static class TurGTest
{
    static string cikti;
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
    static Dusman boss, son;
    static int r0;
    static float t0 = -1f;
    static readonly float[] anlar = { 0.15f, 0.9f, 1.6f, 2.4f, 3.6f, 4.5f, 5.4f, 6.8f };
    static int anIndeksi;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1} u{Time.unscaledTime:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static object F(object o, string ad) => o.GetType().GetField(ad, O).GetValue(o);
    static void S(object o, string ad, object v) => o.GetType().GetField(ad, O).SetValue(o, v);

    public static void Run()
    {
        cikti = Arg("-tgOut") ?? "X:/elektrik/turg/test";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        rt = new RenderTexture(1600, 900, 24);
        tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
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
            if (gm == null) Kur();
            foreach (var d in Dusman.Hepsi.ToArray()) if (d != null && !benim.Contains(d)) Object.Destroy(d.gameObject);
            KatmanlariKameraya();
            Adimlar();
            if (kare > 9000) { L("ZAMAN ASIMI"); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        S(gm, "remainingEnemy", 500);
        cam = gm.benimCam;
        KatmanlariKameraya();
        adimBas = kare;
    }

    // ekran katmanlarını kameraya bağla (kare yakalama için); sonradan doğan katmanlar da
    static void KatmanlariKameraya()
    {
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = cam;
            cv.planeDistance = cam.nearClipPlane * 1.5f + (cv.name == "ZaferSahnesi" ? 0f : 0.02f);
        }
    }

    static void Sonraki() { adim++; adimBas = kare; }
    static int G => kare - adimBas;

    static void Bak(float yaw, float pitch)
    {
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        fpc.Egim = pitch;
    }

    static void Tasi(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out RaycastHit h, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h.point.y + 0.05f;
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static Dusman Koy(GameObject kalip, Vector3 p)
    {
        gm.GetType().GetMethod("DusmanOlustur", O).Invoke(gm, new object[] { kalip });
        var d = Dusman.Hepsi[Dusman.Hepsi.Count - 1];
        benim.Add(d);
        if (NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) p = h.position;
        d.transform.position = p;
        var ag = d.GetComponent<NavMeshAgent>();
        if (ag != null && ag.enabled && ag.isOnNavMesh) ag.Warp(p);
        d.dusmanPower = 0f;
        d.Durdur(true);
        return d;
    }

    static int Kalan => Convert.ToInt32(F(gm, "remainingEnemy"));
    static string EvreYazisi()
    {
        var t = F(gm.Hud, "bossEvre") as TMPro.TextMeshProUGUI;
        var y = F(gm.Hud, "bossYuzde") as TMPro.TextMeshProUGUI;
        return (y != null ? y.text : "?") + " / " + (t != null ? t.text : "?");
    }

    static void Adimlar()
    {
        switch (adim)
        {
            case 0:
                // boss: 5. dalga yüklenir, boss 12 m önde; %74 / %49 / %24'e indirilir, çağrılar ve bar
                if (G == 1)
                {
                    gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { gm.Stages.Length - 1, 0f, false });
                    S(gm, "enemyNumber", 0); S(gm, "bossBekliyor", false); S(gm, "remainingEnemy", 500); S(gm, "currentStageIndex", gm.Stages.Length - 1);
                    Tasi(new Vector3(8f, 0.3f, -14f)); Bak(180f, 4f);
                    boss = Koy(gm.Stages[gm.Stages.Length - 1].bossPrefab, new Vector3(8f, 0.3f, -27f));
                }
                if (G > 1 && G < 1000 && boss != null) boss.Durdur(true);
                if (G == 12) { r0 = Kalan; L($"boss can {boss.heal:F0} (12000 olmali), bar {EvreYazisi()}, kalan {r0}; boss girisi oynuyor mu {BossGirisi.Oynuyor}"); }
                if (G == 14) boss.EnemyHeal(boss.heal * 0.26f);
                if (G == 20) { L($"%74: kalan {Kalan} (+2 olmali, {Kalan - r0}), evre {boss.GetComponent<BossZombi>().Evre} (1), bar {EvreYazisi()}"); etiket = "boss_74"; Cek(cam); r0 = Kalan; }
                if (G == 24) boss.EnemyHeal(boss.heal - 0.49f * 12000f);
                if (G == 30) { L($"%49: kalan {Kalan} (+3, {Kalan - r0}), evre {boss.GetComponent<BossZombi>().Evre} (2), bar {EvreYazisi()}"); etiket = "boss_49"; Cek(cam); r0 = Kalan; }
                // öfke kükremesinde zarar görmez (CiglikliKosucu, en çok 4 sn): %24 için bekle
                if (G == 34 + 150) boss.EnemyHeal(boss.heal - 0.24f * 12000f);
                if (G == 40 + 150) { L($"%24: kalan {Kalan} (+4, {Kalan - r0}), evre {boss.GetComponent<BossZombi>().Evre} (3), bar {EvreYazisi()}; 30 sn bekleniyor (duzenli cagri 2+1)"); etiket = "boss_24"; Cek(cam); r0 = Kalan; }
                if (G == 190 + 31 * 30) { L($"30 sn sonra: kalan {Kalan} (+3, {Kalan - r0})"); r0 = Kalan; }
                if (G == 190 + 61 * 30) { L($"60 sn sonra: kalan {Kalan} (+3 daha, {Kalan - r0})"); etiket = "boss_iz"; Cek(cam); Sonraki(); }
                break;
            case 1:
                // balta: onarım yok, yıprandıkça kırılma
                if (G == 1)
                {
                    var b = gm.Balta;
                    S(b, "can", 50f);
                    b.KutuIleOnar();
                    L($"balta 50 -> kutu alindi -> {b.Can:0} (50 kalmali, kutuOnarimi {b.kutuOnarimi}); kirilma sansi {b.kirilmaSansi}, zorluk carpani {Zorluk.Simdiki.baltaKirilma}");
                    var asin = typeof(Balta).GetMethod("Asin", O);
                    int deneme = 60, toplam = 0, erken = 0;
                    for (int i = 0; i < deneme; i++)
                    {
                        S(b, "can", 30f);
                        int vurus = 0;
                        while (!b.Kirik && vurus < 40) { asin.Invoke(b, new object[] { 2f, false }); vurus++; }
                        toplam += vurus;
                        if (vurus < 15) erken++;
                    }
                    L($"balta 30 candan 2'lik vurusla: ortalama {toplam / (float)deneme:F1} vurusta kirildi (asinmayla 15), {erken}/{deneme} erken kirildi");
                    S(b, "can", 100f);
                    Sonraki();
                }
                break;
            case 2:
                // zafer sahnesi: son zombi 8 m önde solda düşer
                if (G == 1)
                {
                    if (boss != null) Object.Destroy(boss.gameObject);
                    Tasi(new Vector3(8f, 0.3f, -14f)); Bak(180f, 2f);
                    son = Koy(gm.Stages[0].turler[0].prefab, new Vector3(12f, 0.3f, -21f));
                }
                if (G > 1 && G < 8 && son != null) son.Durdur(true);
                if (G == 8)
                {
                    S(gm, "remainingEnemy", 1);
                    son.Death();
                    t0 = Time.unscaledTime;
                    L($"son zombi olduruldu: zafer sahnesi {ZaferSahnesi.Aktif}, zaman {Time.timeScale:F2}, bakis yaw {fpc.transform.eulerAngles.y:F0} egim {fpc.Egim:F0}");
                }
                if (t0 >= 0f && anIndeksi < anlar.Length && Time.unscaledTime - t0 >= anlar[anIndeksi])
                {
                    var grup = gm.EnemyCounter.canvas.rootCanvas.GetComponent<CanvasGroup>();
                    var panel = Object.FindObjectOfType<BitisPaneli>();
                    L($"u+{anlar[anIndeksi]:F1}: sahne {ZaferSahnesi.Aktif}, zaman {Time.timeScale:F2}, hud alfa {(grup != null ? grup.alpha : -1f):F2}, yaw {fpc.transform.eulerAngles.y:F0} egim {fpc.Egim:F0}, panel {(panel != null)}, duraklama {GameManager.isGamePaused}");
                    etiket = $"zafer_{anlar[anIndeksi]:0.0}".Replace(",", "_").Replace(".", "_");
                    Cek(cam);
                    anIndeksi++;
                    if (anIndeksi >= anlar.Length) { L("BITTI hata=" + hata); Bitir(); }
                }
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
