using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada), Play modunda: (1) dalga adlari + boss adi icin TMP fontunda glif var mi, (2) dalga gecisinde savunma
// cubugu onarimi + ekrandaki yazi, (3) saglik kiti orani, (4) 1500 sn'lik kutu dogum simulasyonu (mermi / saglik / bomba):
// oyuncuya yakinlik, kutular arasi mesafe, nokta kullanim dagilimi. -ytOut <dosya> -ytSahne <yol>
public static class YeniOzellikTest
{
    static string cikti, sahne;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    static GameManager gm;
    static StarterAssets.FirstPersonController fpc;
    static List<Vector3> yurunebilir = new List<Vector3>();
    static readonly System.Random rnd = new System.Random(7);
    static readonly BindingFlags Ozel = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static float baslangicZamani, sonOyuncuTasima, sonAlim;
    const float Sure = 1500f;

    class Olay { public string tur; public int nokta; public float oyuncuUzaklik, digerKutuUzaklik; }
    static readonly List<Olay> olaylar = new List<Olay>();
    static readonly HashSet<int> gorulen = new HashSet<int>();
    static readonly Dictionary<int, (string tur, GameObject obj, float t)> aktif = new Dictionary<int, (string, GameObject, float)>();

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine(s); File.WriteAllText(cikti, sb.ToString(), new UTF8Encoding(false)); }

    public static void Run()
    {
        cikti = Arg("-ytOut") ?? "X:/yeni_ozellik_test.txt";
        sahne = Arg("-ytSahne") ?? "Assets/Scenes/SampleScene.unity";
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene(sahne, OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) L("[" + t + "] " + m.Split('\n')[0]); };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static object Al(object o, string ad) => o.GetType().GetField(ad, Ozel).GetValue(o);
    static void Ver(object o, string ad, object d) => o.GetType().GetField(ad, Ozel).SetValue(o, d);

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 2)
            {
                gm = Object.FindObjectOfType<GameManager>();
                fpc = Object.FindObjectOfType<StarterAssets.FirstPersonController>();
                L("SAHNE " + sahne);
                GlifTesti();
                CanTesti();
                gm.StopAllCoroutines();   // zombi dogumu kapali: sadece kutu simulasyonu
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                Time.timeScale = 10f;
                baslangicZamani = Time.time;
                // yuruyulebilir noktalar: NavMesh ucgenlerinden
                var tri = NavMesh.CalculateTriangulation();
                for (int i = 0; i < 400; i++)
                {
                    int t = rnd.Next(tri.indices.Length / 3);
                    Vector3 p = (tri.vertices[tri.indices[t * 3]] + tri.vertices[tri.indices[t * 3 + 1]] + tri.vertices[tri.indices[t * 3 + 2]]) / 3f;
                    yurunebilir.Add(p);
                }
                return;
            }
            if (kare < 3) return;

            float gecen = Time.time - baslangicZamani;
            if (gecen - sonOyuncuTasima >= 25f) { sonOyuncuTasima = gecen; OyuncuTasi(yurunebilir[rnd.Next(yurunebilir.Count)]); }
            Izle(gecen);
            if (gecen - sonAlim >= 9f) { sonAlim = gecen; Al_(); }
            if (gecen >= Sure) Bitir();
        }
        catch (Exception e)
        {
            L("HATA " + e);
            EditorApplication.Exit(3);
        }
    }

    // ---------------------------------------------------------------- 1) glif
    static void GlifTesti()
    {
        var hud = gm.Hud;
        var yazi = (TMP_Text)Al(hud, "duyuru");
        var font = yazi.font;
        string metin = string.Join("", gm.Stages.Select(s => s.asamaAdi + s.duyuru).Concat(new[] { "CELLAT SAVUNMA ONARILDI +%0123456789 DALGA -" }));
        var eksik = metin.Distinct().Where(c => !font.HasCharacter(c, true, true)).ToList();
        L("GLIF: duyuru fontu '" + font.name + "'; eksik harf: " + (eksik.Count == 0 ? "YOK" : string.Join(" ", eksik.Select(c => "'" + c + "'(U+" + ((int)c).ToString("X4") + ")"))));
        L("Dalga adlari: " + string.Join(" | ", gm.Stages.Select((s, i) => (i + 1) + ":" + s.asamaAdi)));
        var boss = gm.Stages.Last().bossPrefab != null ? gm.Stages.Last().bossPrefab.GetComponent<BossZombi>() : null;
        L("Boss adi: " + (boss != null ? boss.bossAdi : "boss yok") + "; son dalga duyurusu: " + gm.Stages.Last().duyuru);
    }

    // ---------------------------------------------------------------- 2) can
    static void CanTesti()
    {
        var hud = gm.Hud;
        var yazi = (TMP_Text)Al(hud, "duyuru");
        L("BASLANGIC: cubuk " + gm.HealtBar.fillAmount.ToString("F2") + "  (oyun basinda dolu olmali)  ayar normal/dusuk/esik " + gm.asamaIyilesmeNormal + "/" + gm.asamaIyilesmeDusukCan + "/" + gm.dusukCanEsigi);
        float[] oncekiler = { 0.05f, 0.30f, 0.49f, 0.50f, 0.55f, 0.95f };
        int stageIdx = 0;
        foreach (float onceki in oncekiler)
        {
            if (stageIdx >= gm.Stages.Length - 1) break;
            gm.HealtBar.fillAmount = onceki;
            Ver(gm, "remainingEnemy", 1);
            gm.EnemyCounterUpdate();
            stageIdx++;
            L($"DALGA GECISI {stageIdx}->{stageIdx + 1}: cubuk {onceki:F2} -> {gm.HealtBar.fillAmount:F2}  (AttackHeal {gm.AttackHeal:F2})  yazi: \"{yazi.text.Replace("\n", " / ")}\"");
        }
        // Saglik kiti: cubuk 0.40, 1 kit
        Kaynaklar.Ayarla(Kaynaklar.Saglik, 2);
        for (int i = 0; i < gm.Stages.Length; i++)
        {
            Ver(gm, "currentStage", gm.Stages[i]);
            gm.HealtBar.fillAmount = 0.40f; gm.HealtBar.fillAmount = 0.40f;
            Kaynaklar.Ayarla(Kaynaklar.Saglik, 1);
            gm.AttackHeal = 0.40f;
            bool ok = gm.SaglikKitiKullan();
            L($"SAGLIK KITI dalga {i + 1}: ayar %{gm.Stages[i].saglikKitiOrani * 100f:0} -> cubuk 0.40 -> {gm.HealtBar.fillAmount:F2} (kullanildi {ok})");
        }
        Ver(gm, "currentStage", gm.Stages[Mathf.Min(stageIdx, gm.Stages.Length - 1)]);
        gm.HealtBar.fillAmount = 1f;
    }

    // ---------------------------------------------------------------- 4) kutu simulasyonu
    static void OyuncuTasi(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p + Vector3.up * 0.1f;
        cc.enabled = true;
        // kamera Cinemachine ile gec takip eder; kutu secici benimCam konumunu okur -> kamerayi da hemen tasi
        if (gm.benimCam != null) gm.benimCam.transform.position = p + Vector3.up * 1.6f;
    }

    static Vector3 OyuncuKonumu() => gm.benimCam != null ? gm.benimCam.transform.position : fpc.transform.position;

    static void Izle(float gecen)
    {
        var simdikiler = new List<(string tur, GameObject obj, int nokta)>();
        foreach (var k in Object.FindObjectsOfType<MermiKutusu>()) simdikiler.Add(("mermi", k.gameObject, k.noktasi));
        foreach (var go in Object.FindObjectsOfType<GameObject>())
            if (go.activeInHierarchy && go.name.StartsWith("medbox1")) simdikiler.Add(("saglik", go, -1));
            else if (go.activeInHierarchy && go.name.StartsWith("SpawnGranate")) simdikiler.Add(("bomba", go, -1));
        foreach (var (tur, obj, nokta) in simdikiler)
        {
            int id = obj.GetInstanceID();
            if (gorulen.Contains(id)) continue;
            gorulen.Add(id);
            // Hangi nokta: konumu en yakin nokta objesine esle
            var noktalar = tur == "mermi" ? gm.AmmoBox.Point.ToArray() : tur == "saglik" ? gm.HealthBox.HealBoxPoint : gm.GranateBoxSpawner.GranateBoxPoint;
            int ni = 0; float en = float.MaxValue;
            for (int i = 0; i < noktalar.Length; i++) { float d = Vector3.Distance(noktalar[i].transform.position, obj.transform.position); if (d < en) { en = d; ni = i; } }
            float digerEn = float.MaxValue;
            foreach (var (t2, o2, _) in simdikiler) if (o2 != obj && o2 != null) digerEn = Mathf.Min(digerEn, Vector3.Distance(o2.transform.position, obj.transform.position));
            Vector3 oy = OyuncuKonumu();
            float oyUz = Mathf.Sqrt((oy.x - obj.transform.position.x) * (oy.x - obj.transform.position.x) + (oy.z - obj.transform.position.z) * (oy.z - obj.transform.position.z));
            olaylar.Add(new Olay { tur = tur, nokta = ni, oyuncuUzaklik = oyUz, digerKutuUzaklik = digerEn });
            aktif[id] = (tur, obj, gecen);
        }
    }

    // Her 9 sn'de her turun en eski kutusunu "alir" (silahin KutuTemasi mantigindaki cagrilarla ayni: NoktaSil / healBoxtaken / GranateBoxtaken)
    static void Al_()
    {
        foreach (string tur in new[] { "mermi", "saglik", "bomba" })
        {
            var en = aktif.Where(kv => kv.Value.tur == tur && kv.Value.obj != null && kv.Value.obj.activeInHierarchy).OrderBy(kv => kv.Value.t).FirstOrDefault();
            if (en.Value.obj == null) continue;
            var obj = en.Value.obj;
            if (tur == "mermi") gm.AmmoBox.NoktaSil(obj.GetComponentInChildren<MermiKutusu>().noktasi);
            else if (tur == "saglik") gm.HealthBox.healBoxtaken = false;
            else gm.GranateBoxSpawner.GranateBoxtaken = false;
            aktif.Remove(en.Key);
            obj.SetActive(false);
            Object.Destroy(obj);
        }
    }

    static void Bitir()
    {
        L("");
        L($"KUTU SIMULASYONU: {Sure:F0} sn (zaman x10), oyuncu her 25 sn'de rastgele yuruyebilir noktaya tasindi, her 9 sn'de her turun en eski kutusu alindi");
        foreach (string tur in new[] { "mermi", "saglik", "bomba" })
        {
            var o = olaylar.Where(x => x.tur == tur).ToList();
            if (o.Count == 0) { L($"  {tur}: HIC KUTU DOGMADI"); continue; }
            var noktalar = tur == "mermi" ? gm.AmmoBox.Point.ToArray() : tur == "saglik" ? gm.HealthBox.HealBoxPoint : gm.GranateBoxSpawner.GranateBoxPoint;
            var sayim = new int[noktalar.Length];
            foreach (var x in o) sayim[x.nokta]++;
            L($"  {tur}: {o.Count} dogum, {noktalar.Length} nokta; nokta basina min {sayim.Min()} / ort {sayim.Average():F1} / maks {sayim.Max()}; " +
              $"oyuncuya en yakin dogum {o.Min(x => x.oyuncuUzaklik):F1} m (<8 m: {o.Count(x => x.oyuncuUzaklik < 8f)}); " +
              $"baska kutuya en yakin dogum {o.Where(x => x.digerKutuUzaklik < 9999f).DefaultIfEmpty().Min(x => x != null ? x.digerKutuUzaklik : -1f):F1} m");
            L($"     dagilim: " + string.Join(" ", sayim));
        }
        // Arka arkaya ayni nokta
        foreach (string tur in new[] { "mermi", "saglik", "bomba" })
        {
            var o = olaylar.Where(x => x.tur == tur).ToList();
            int ayni = 0; for (int i = 1; i < o.Count; i++) if (o[i].nokta == o[i - 1].nokta) ayni++;
            L($"  {tur}: arka arkaya ayni noktaya dogan: {ayni} / {Mathf.Max(0, o.Count - 1)}");
        }
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
        EditorApplication.Exit(0);
    }
}
