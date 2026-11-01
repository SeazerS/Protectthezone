using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada), Play modunda:
//  A) yuk: zombisiz ve caddede 26 zombi + 2 patlama varken oyuncu kamerasinin cizim suresi (GPU senkron) ve kare suresi,
//     gunduz ve gece; B) her dalganin "DALGA X + duyuru" yazisinin ekran goruntusu (Canvas gecici olarak kamera uzayinda);
//  C) boss: jeneratore yaklasip vurmasi, yumruk araligi ve savunma kaybi.
public static class KarantinaYukTesti
{
    static string cikti;
    static int kare;
    static readonly StringBuilder log = new StringBuilder();
    static GameManager gm;
    static Camera oyuncuKam;
    static readonly List<GameObject> zombiler = new List<GameObject>();
    static Stopwatch saat = new Stopwatch();
    static readonly List<double> kareSureleri = new List<double>();
    static int asama;
    static GameObject boss;
    static float sonBar = -1f, sonYumruk = -1f;
    static int yumruk;
    static bool vurusBasladi;

    static void L(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(cikti, "yuk_log.txt"), log.ToString(), Encoding.UTF8); }

    public static void Run()
    {
        cikti = KarantinaKurulum.Arg("-ksOut") ?? "YukTesti";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(KarantinaSahne.SahneYolu, OpenSceneMode.Single);
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static object Cagir(object o, string ad, params object[] a) =>
        o.GetType().GetMethod(ad, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, a);

    static void Saat(float s)
    {
        var gg = Object.FindObjectOfType<GeceGunduzSistemi>();
        typeof(GeceGunduzSistemi).GetField("mevcutSaat", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(gg, s);
    }

    static double CizimSuresi(int adet)
    {
        var rt = RenderTexture.GetTemporary(1920, 1080, 24);
        var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
        var eski = oyuncuKam.targetTexture;
        oyuncuKam.targetTexture = rt;
        for (int i = 0; i < 3; i++) Ciz(rt, tex);
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < adet; i++) Ciz(rt, tex);
        sw.Stop();
        oyuncuKam.targetTexture = eski;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(tex);
        return sw.Elapsed.TotalMilliseconds / adet;
    }

    static void Ciz(RenderTexture rt, Texture2D tex)
    {
        oyuncuKam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
    }

    static void Goruntu(Camera k, string ad)
    {
        var rt = RenderTexture.GetTemporary(1600, 900, 24);
        var eski = k.targetTexture;
        k.targetTexture = rt;
        k.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        k.targetTexture = eski;
        RenderTexture.ReleaseTemporary(rt);
        File.WriteAllBytes(Path.Combine(cikti, ad + ".png"), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static void ZombiDok(int adet)
    {
        var stage = gm.Stages[4];
        var hedefler = gm.EnemyAttackPoint;
        var r = new System.Random(5);
        for (int i = 0; i < adet; i++)
        {
            var pf = stage.enemyPrefabs[r.Next(stage.enemyPrefabs.Length)];
            Vector3 p = new Vector3((float)(r.NextDouble() * 8 - 4), 0f, 8f + (float)r.NextDouble() * 70f);
            if (!NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) continue;
            var z = Object.Instantiate(pf, h.position, Quaternion.Euler(0, 180, 0));
            var d = z.GetComponent<Dusman>();
            d.DusmanBelirtec(hedefler[i % hedefler.Length]);
            d.ZorlukAyarla(stage.canCarpani, stage.hizCarpani, stage.hasarCarpani);
            zombiler.Add(z);
        }
        L($"yuk: {zombiler.Count} zombi caddede (z 8-78)");
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            double dt = saat.Elapsed.TotalMilliseconds; saat.Restart();
            if (kare == 1)
            {
                Time.captureFramerate = 30;
                gm = Object.FindObjectOfType<GameManager>();
                oyuncuKam = Object.FindObjectsOfType<Camera>().First(c => c.CompareTag("MainCamera"));
                Saat(12.5f);
                // dalga dogumunu durdur: yuk testi kendi zombilerini koyar
                gm.StopAllCoroutines();
                return;
            }
            // ---------------- A0) hangi grup ne kadar: tek tek kapatip olc
            if (kare == 30)
            {
                L($"A0 hepsi acik: {CizimSuresi(20):F2} ms");
                var kok = GameObject.Find("KarantinaSokagi_Cevre");
                var gruplar = new List<Transform>();
                if (kok != null)
                {
                    foreach (Transform t in kok.transform) gruplar.Add(t);
                    var atm = kok.transform.Find("Atmosfer");
                    if (atm != null) foreach (Transform t in atm) gruplar.Add(t);
                }
                foreach (var ad in new[] { "KarantinaSokagi_Devrilenler", "KarantinaSokagi_Sesler" }) { var g = GameObject.Find(ad); if (g != null) gruplar.Add(g.transform); }
                foreach (var g in gruplar)
                {
                    bool eski = g.gameObject.activeSelf;
                    g.gameObject.SetActive(false);
                    L($"   {g.name} kapali: {CizimSuresi(15):F2} ms");
                    g.gameObject.SetActive(eski);
                }
                var gunes = Object.FindObjectsOfType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
                if (gunes != null)
                {
                    var g0 = gunes.shadows; gunes.shadows = LightShadows.None;
                    L($"   gunes golgesi kapali: {CizimSuresi(15):F2} ms");
                    gunes.shadows = g0;
                }
                var ekv = oyuncuKam.GetUniversalAdditionalCameraData();
                bool post = ekv.renderPostProcessing; ekv.renderPostProcessing = false;
                L($"   post-processing kapali: {CizimSuresi(15):F2} ms");
                ekv.renderPostProcessing = post;
            }
            // ---------------- A) yuk
            if (kare == 40) { L($"A1 gunduz zombisiz: cizim {CizimSuresi(20):F2} ms, kare {Ortalama():F1} ms"); ZombiDok(26); }
            if (kare == 45)
            {
                var pat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/BigExplosion.prefab");
                foreach (var p in new[] { new Vector3(-1.5f, 0.2f, 20f), new Vector3(2f, 0.2f, 35f) })
                    if (pat != null) Object.Instantiate(pat, p, Quaternion.identity);
            }
            if (kare > 40 && kare < 130) kareSureleri.Add(dt);
            if (kare == 130)
            {
                L($"A2 gunduz 26 zombi + patlama: cizim {CizimSuresi(20):F2} ms, kare(editor dongusu) {Ortalama():F1} ms, canli {zombiler.Count(z => z != null)}");
                Goruntu(oyuncuKam, "yuk_gunduz_oyuncu");
                Saat(0.5f);
            }
            if (kare > 135 && kare < 200) kareSureleri.Add(dt);
            if (kare == 200)
            {
                L($"A3 gece 26 zombi: cizim {CizimSuresi(20):F2} ms, kare {Ortalama():F1} ms, isik {Object.FindObjectsOfType<Light>().Count(l => l.isActiveAndEnabled && l.intensity > 0.01f)}");
                Goruntu(oyuncuKam, "yuk_gece_oyuncu");
                var fener = Object.FindObjectOfType<ElFeneri>();
                if (fener != null && fener.isik != null) { fener.isik.enabled = true; }
            }
            if (kare == 206)
            {
                L($"A4 gece + el feneri: cizim {CizimSuresi(20):F2} ms");
                Goruntu(oyuncuKam, "yuk_gece_fener");
                var fener = Object.FindObjectOfType<ElFeneri>();
                if (fener != null && fener.isik != null) fener.isik.enabled = false;
                foreach (var z in zombiler) if (z != null) Object.Destroy(z);
                Saat(12.5f);
                // B) duyurular: Canvas gecici olarak kamera uzayinda (Overlay, kamera Render'ina girmez)
                foreach (var c in Object.FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas))
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = oyuncuKam;
                    c.planeDistance = Mathf.Max(oyuncuKam.nearClipPlane + 0.05f, 0.35f);
                }
            }
            // ---------------- B) her dalganin duyurusu
            if (kare >= 212 && kare < 212 + 5 * 6 && (kare - 212) % 6 == 0)
            {
                asama = (kare - 212) / 6;
                Cagir(gm, "LoadStage", asama, 4f);
            }
            if (kare >= 216 && kare < 216 + 5 * 6 && (kare - 216) % 6 == 0)
            {
                foreach (var t in Object.FindObjectsOfType<TMPro.TextMeshProUGUI>()) t.ForceMeshUpdate();
                Goruntu(oyuncuKam, "duyuru_dalga_" + (asama + 1));
                var duyuru = Object.FindObjectsOfType<TMPro.TextMeshProUGUI>().FirstOrDefault(t => t.name == "Duyuru");
                L($"B dalga {asama + 1}: duyuru '{(duyuru != null ? duyuru.text.Replace("\n", " | ") : "?")}' tasma={(duyuru != null ? duyuru.isTextOverflowing.ToString() : "?")}, satir {(duyuru != null ? duyuru.textInfo.lineCount : -1)}, tercih boyu {(duyuru != null ? duyuru.preferredHeight : -1):F0}/{(duyuru != null ? duyuru.rectTransform.rect.height : -1):F0}");
            }
            // ---------------- C) boss
            if (kare == 250)
            {
                gm.HealtBar.fillAmount = 1f; gm.AttackHeal = 1f;
                var st = gm.Stages[4];
                boss = Object.Instantiate(st.bossPrefab, new Vector3(2.5f, 0f, -24f), Quaternion.Euler(0, 180, 0));
                var d = boss.GetComponent<Dusman>();
                d.DusmanBelirtec(gm.EnemyAttackPoint[1]);
                d.ZorlukAyarla(st.bossCanCarpani, st.hizCarpani, st.bossHasarCarpani);
                Time.timeScale = 2f;
                L($"C boss dogdu: can {d.heal:F0} (x{st.bossCanCarpani}), yumruk gucu {d.dusmanPower:F3} (x{st.bossHasarCarpani}), hedef {gm.EnemyAttackPoint[1].name}");
                sonBar = gm.HealtBar.fillAmount;
            }
            if (boss != null && kare > 250)
            {
                var d = boss.GetComponent<Dusman>();
                bool vuruyor = d.SaldiriyorMu;
                if (vuruyor && !vurusBasladi)
                {
                    vurusBasladi = true;
                    var sn = gm.EnemyAttackPoint[1].GetComponent<SavunmaNoktasi>();
                    float m = sn != null ? Vector3.ProjectOnPlane(sn.YuzeyNoktasi(boss.transform.position) - boss.transform.position, Vector3.up).magnitude : -1f;
                    L($"C boss saldiriya basladi t={Time.time:F1}: jenerator yuzeyine {m:F2} m (yaricap {boss.GetComponent<NavMeshAgent>().radius * boss.transform.lossyScale.x:F2})");
                    var yan = new GameObject("BossKam").AddComponent<Camera>();
                    yan.enabled = false;
                    yan.fieldOfView = 55f;
                    yan.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    yan.transform.position = boss.transform.position + new Vector3(-6.5f, 2.4f, -2.5f);
                    yan.transform.LookAt(boss.transform.position + Vector3.up * 1.4f + Vector3.back * 0.6f);
                    bossKam = yan;
                }
                float bar = gm.HealtBar.fillAmount;
                if (bar < sonBar - 0.001f)
                {
                    yumruk++;
                    L($"C yumruk {yumruk} t={Time.time:F2} bar {sonBar:F3} -> {bar:F3} (aralik {(sonYumruk > 0 ? (Time.time - sonYumruk).ToString("F2") : "-")} sn)");
                    sonYumruk = Time.time;
                    if (yumruk == 1 && bossKam != null) Goruntu(bossKam, "boss_vurus");
                }
                sonBar = bar;
                if (bar < 0.35f) { gm.HealtBar.fillAmount = 1f; gm.AttackHeal = 1f; sonBar = 1f; }
                if (yumruk >= 6 || kare > 250 + 30 * 150)
                {
                    L($"C bitti: {yumruk} yumruk; tam savunma cubugu bu hizla {(yumruk > 1 ? (1f / Mathf.Max(0.001f, d.dusmanPower)).ToString("F0") : "?")} yumrukta biter");
                    Bitir();
                }
            }
        }
        catch (Exception e)
        {
            L("HATA " + e);
            EditorApplication.Exit(3);
        }
    }

    static Camera bossKam;

    static double Ortalama()
    {
        double o = kareSureleri.Count > 0 ? kareSureleri.Average() : -1;
        kareSureleri.Clear();
        return o;
    }

    static void Bitir()
    {
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }
}
