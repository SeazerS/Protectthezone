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
using Object = UnityEngine.Object;

// GECICI (kopyada, sessiz): 24.11 Karantina patlayici yerlesimi. Yerlesim (10 nokta, zeminde, ust uste degil, tasarim yerine yakin), zombi yollari
// hala acik, kusbakisi kare (ust_sonra.png + noktalar), oyuncu bakisinda isaretler, FIRSAT (yaninda 3+ zombi), patlama oldurur, zincirleme
// (varil -> yanindaki tup), dalga gecisinde ikmal (yerine yenisi).  -ptOut <klasor>
public static class PatlayiciTest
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
    static readonly List<GameObject> zombiler = new List<GameObject>();

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F1}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, a));
    static readonly HashSet<Action> kartBekle = new HashSet<Action>();
    static readonly Dictionary<Action, Func<bool>> kartHazir = new Dictionary<Action, Func<bool>>();
    static int kartAcikKare = -1000, kartAcikEnCok, kartAcilis;
    static bool kartOnceAcik;
    static float kartKapanisT = -100f;
    // 07.12 U4: kart kapaninca en cok 0.5 sn (unscaledTime) hazir olana dek yokla; kare sayisi sure degil
    static void KartKapaninca(int bekle, Func<bool> hazir, Action a) { kartBekle.Add(a); kartHazir[a] = hazir; isler.Add((bekle, a)); }
    static string KartSuresi => kartAcilis == 0 ? "kart hic acilmadi" : $"kart kapanisindan {Time.unscaledTime - kartKapanisT:F2} sn sonra (unscaledTime)";
    static VarilIsaretleri VI() => Object.FindObjectOfType<VarilIsaretleri>();
    static string V(Vector3 v) => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2} {1:F2} {2:F2}", v.x, v.y, v.z);

    public static void Run()
    {
        cikti = Arg("-ptOut") ?? "E:/ptz_out/patlayici_test";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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
            if (kare == 60) { adimBas = kare; Kur(); return; }
            if (kare < 60) return;
            bool kartAcik = GeriBildirimHUD.DuyuruKartiAcik;
            if (kartAcik)
            {
                kartAcikKare = kare;
                if (!kartOnceAcik) kartAcilis++;
                kartOnceAcik = true;
                var vi0 = VI();
                if (vi0 != null) kartAcikEnCok = Mathf.Max(kartAcikEnCok, vi0.GorunenSayisi);
            }
            else if (kartOnceAcik) { kartOnceAcik = false; kartKapanisT = Time.unscaledTime; }
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            // 07.12 U4: gorev / dalga karti acikken isaretler gizli; kart kapanana dek (en cok 30 sn), sonra en cok 0.5 sn hazir olana dek yokla
            if (kartBekle.Contains(adim.is_) && kare - adimBas < adim.bekle + 900)
            {
                if (kartAcik) return;
                if (!kartHazir[adim.is_]() && Time.unscaledTime - kartKapanisT < 0.5f) return;
            }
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

    static void Cek(string ad, Camera c = null)
    {
        c = c ?? cam;
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - cam.transform.position;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, pitch);
    }

    static PatlayanVaril Nokta(string ad) => PatlayiciYerlesim.Instance.Noktalar.FirstOrDefault(n => n.ad == ad).v;

    static void Kur()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        rt = new RenderTexture(1920, 1080, 24);
        cam.targetTexture = rt;
        cam.cullingMask |= 1 << 5;
        foreach (var cv in Object.FindObjectsOfType<Canvas>())
        {
            if (!cv.isRootCanvas || cv.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 0.5f;
        }
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        var py = PatlayiciYerlesim.Instance;
        Kontrol(py != null, "PatlayiciYerlesim kuruldu (Karantina)");
        if (py == null) return;
        L("ozet: " + py.Ozet);
        Kontrol(py.NoktaSayisi == 10, $"10 patlayici noktasi ({py.NoktaSayisi})");
        // tasarim yerleri (PatlayiciYerlesim.Karantina ile ayni)
        var tasarim = new Dictionary<string, Vector2>
        {
            ["us_sol_tup"] = new Vector2(-3.5f, -50.2f), ["us_sag_tup"] = new Vector2(3.5f, -50.2f), ["sol_yakin"] = new Vector2(-4.4f, -43f), ["barikat_onu"] = new Vector2(0.2f, -35f),
            ["zincir1_varil"] = new Vector2(4.6f, -27f), ["zincir1_tup"] = new Vector2(1.6f, -25.4f), ["orta"] = new Vector2(1.4f, -19f), ["zincir2_varil"] = new Vector2(2.6f, -11.6f),
            ["zincir2_tup"] = new Vector2(3.2f, -14.6f), ["kavsak_yolu"] = new Vector2(7.2f, 6f),
        };
        var oyuncu = fpc.transform.position;
        var liste = py.Noktalar.ToList();
        foreach (var (ad, konum, v) in liste)
        {
            Vector2 xz = new Vector2(konum.x, konum.z);
            float sapma = tasarim.TryGetValue(ad, out var t) ? (xz - t).magnitude : 99f;
            bool zemin = Physics.Raycast(konum + Vector3.up * 0.4f, Vector3.down, out RaycastHit h, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var b = v != null ? v.Sinir() : default;
            L($"patlayici {ad} {(v != null && v.tup ? "tup" : "varil")} {V(konum)} sapma {sapma:F2} m oyuncuya {Vector3.Distance(oyuncu, konum):F1} m alt {b.min.y:F2} zemin {(zemin ? h.point.y.ToString("F2") : "-")}");
            Kontrol(v != null && sapma < 2.5f, $"{ad}: tasarim yerinin {sapma:F2} m yakininda");
            Kontrol(v != null && zemin && Mathf.Abs(b.min.y - h.point.y) < 0.12f, $"{ad}: zemine oturuyor (alt {b.min.y:F2}, zemin {(zemin ? h.point.y : 0f):F2})");
        }
        int yakin = 0;
        for (int i = 0; i < liste.Count; i++) for (int j = i + 1; j < liste.Count; j++) if ((liste[i].konum - liste[j].konum).magnitude < 0.7f) yakin++;
        Kontrol(yakin == 0, "patlayicilar ust uste degil");
        // zincir ciftleri varilin tutusturma menzilinde (yaricap 4.5 x 0.84 = 3.76 m), digerleri zincire girmesin
        foreach (var z in new[] { "zincir1", "zincir2" })
        {
            var a = liste.First(x => x.ad == z + "_varil").konum; var b2 = liste.First(x => x.ad == z + "_tup").konum;
            float d = Vector3.Distance(a, b2);
            Kontrol(d < 3.6f, $"{z}: varil ile tup arasi {d:F2} m (zincirleme patlar)");
        }
        foreach (var (ad, konum, v) in liste)
            if (!ad.StartsWith("zincir") && !ad.StartsWith("us_"))
                foreach (var (ad2, konum2, v2) in liste)
                    if (ad2 != ad && Vector3.Distance(konum, konum2) < 4f) Kontrol(false, $"{ad} ile {ad2} istenmeden zincir mesafesinde ({Vector3.Distance(konum, konum2):F2} m)");
        Kontrol(PatlayanVaril.Hepsi.Count(v => v != null) >= 10, $"sahnedeki patlayici sayisi {PatlayanVaril.Hepsi.Count(v => v != null)}");
        // zombi yollari acik (oyma guncellensin diye birkac kare sonra)
        Sonra(20, () =>
        {
            int tam = 0, toplam = 0;
            foreach (var s in gm.EnemySpawnPoint)
                foreach (var a in gm.EnemyAttackPoint)
                {
                    if (s == null || a == null) continue;
                    toplam++;
                    NavMesh.SamplePosition(s.transform.position, out NavMeshHit h0, 4f, NavMesh.AllAreas);
                    NavMesh.SamplePosition(a.transform.position, out NavMeshHit h1, 4f, NavMesh.AllAreas);
                    var p = new NavMeshPath();
                    if (NavMesh.CalculatePath(h0.position, h1.position, NavMesh.AllAreas, p) && p.status == NavMeshPathStatus.PathComplete) tam++;
                }
            Kontrol(tam == toplam && toplam > 0, $"dogma -> saldiri yollari acik ({tam} / {toplam})");
            UstKare();
        });
        // oyuncu bakisi: isaretler
        Sonra(5, () => { Bak(new Vector3(2f, 1f, -20f)); });
        KartKapaninca(8, () => VI() != null && VI().GorunenSayisi >= 5, () =>
        {
            Cek("01_oyuncu_bakis");
            var vi = VI();
            L("kart acik " + GeriBildirimHUD.DuyuruKartiAcik + "; " + KartSuresi + "; isaretler: " + (vi != null ? vi.GorunenSayisi + " gorunuyor" : "yok"));
            Kontrol(vi != null && vi.GorunenSayisi >= 5, $"oyuncu bakisinda en az 5 patlayici isareti ({(vi != null ? vi.GorunenSayisi : 0)}), {KartSuresi}");
            if (kartAcilis > 0) Kontrol(kartAcikEnCok == 0, $"kart acikken gorunen isaret {kartAcikEnCok} = 0 ({kartAcilis} acilis)");
            else L("BILGI kart hic acilmadi: kart acikken 0 denetimi bu kosuda olculemedi");
        });
        // FIRSAT: barikat onundeki varilin dibine 4 zombi
        Sonra(3, () =>
        {
            var v = Nokta("barikat_onu");
            var prefab = gm.Stages[0].enemyPrefabs[0];
            Vector3 c = v.Sinir().center;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = c + Quaternion.Euler(0f, i * 90f + 20f, 0f) * Vector3.forward * 1.4f;
                p.y = 0.1f;
                var z = Object.Instantiate(prefab, p, Quaternion.LookRotation(oyuncu - p));
                foreach (var ag in z.GetComponentsInChildren<NavMeshAgent>()) ag.isStopped = true;
                zombiler.Add(z);
            }
            Bak(c + Vector3.up * 0.5f);
        });
        KartKapaninca(20, () => VI() != null && VI().GetComponentsInChildren<TextMeshProUGUI>().Any(t => t.enabled && t.text.Contains("FIRSAT")), () =>
        {
            L("kart acik " + GeriBildirimHUD.DuyuruKartiAcik + "; " + KartSuresi);
            var v = Nokta("barikat_onu");
            int n = PatlayiciYerlesim.YakinZombi(v);
            var vi = Object.FindObjectOfType<VarilIsaretleri>();
            string yazilar = vi != null ? string.Join(" | ", vi.GetComponentsInChildren<TextMeshProUGUI>().Where(t => t.enabled && t.text.Length > 0).Select(t => t.text)) : "-";
            Cek("02_firsat");
            Kontrol(n >= 3, $"FIRSAT: varilin yaninda {n} zombi sayildi");
            Kontrol(yazilar.Contains("FIRSAT"), "isarette FIRSAT yaziyor: " + yazilar);
            v.Hasar(999f, v.Sinir().center);
        });
        Sonra(20, () => Cek("03_alev"));
        // fitil 1.6 sn
        Sonra(40, () =>
        {
            Cek("04_patlama");
            int olen = zombiler.Count(z => z == null || z.GetComponent<Dusman>() == null || z.GetComponent<Dusman>().OlduMu);
            Kontrol(olen >= 3, $"patlama dibindeki zombileri oldurdu ({olen} / {zombiler.Count})");
            Kontrol(Nokta("barikat_onu") == null || Nokta("barikat_onu").Patladi, "barikat onu varili patladi");
            // zincir: varili tutustur, yanindaki tup de patlamali
            var z1 = Nokta("zincir1_varil");
            z1.Hasar(999f, z1.Sinir().center);
            Bak(z1.Sinir().center);
        });
        Sonra(75, () =>
        {
            Cek("05_zincir");
            var t1 = Nokta("zincir1_tup");
            Kontrol(t1 == null || t1.Patladi, "zincirleme: zincir1 varili patlayinca yanindaki tup de patladi");
        });
        // ikmal: ates sonsun (7 sn + 2.5 sn), sonra dalga gecisi
        Sonra(330, () =>
        {
            var py2 = PatlayiciYerlesim.Instance;
            int bos = py2.Noktalar.Count(n => n.v == null);
            L($"ates sondu: bos nokta {bos}");
            gm.GetType().GetMethod("LoadStage", O).Invoke(gm, new object[] { 1, 5f, true });
            gm.StopAllCoroutines();
        });
        Sonra(45, () =>
        {
            var py2 = PatlayiciYerlesim.Instance;
            int dolu = py2.Noktalar.Count(n => n.v != null && !n.v.Patladi);
            Kontrol(py2.ToplamYenilenen >= 3 && dolu == 10, $"dalga gecisinde ikmal: {py2.ToplamYenilenen} yenilendi, dolu {dolu} / 10");
            Bak(new Vector3(2f, 1f, -28f));
        });
        Sonra(6, () => Cek("06_ikmal_sonrasi"));
    }

    // kusbakisi: gunduz, sis yok; noktalar sonuc.txt'de (patlayici satirlari), izdusum ust.txt
    static void UstKare()
    {
        var gun = gm.gunSistemi;
        float eskiSaat = gun != null ? gun.Saat : 0f;
        bool sis = RenderSettings.fog;
        if (gun != null) gun.Saat = 13f;
        RenderSettings.fog = false;
        var go = new GameObject("UstKamera");
        var c = go.AddComponent<Camera>();
        float cx = 1.5f, cz = -22f, yarim = 34f;
        c.orthographic = true; c.orthographicSize = yarim; c.aspect = 1920f / 1080f;
        c.transform.position = new Vector3(cx, 90f, cz);
        c.transform.rotation = Quaternion.Euler(90f, -90f, 0f);
        c.nearClipPlane = 1f; c.farClipPlane = 200f; c.cullingMask = ~(1 << 5);
        Cek("00_ust", c);
        File.WriteAllText(Path.Combine(cikti, "ust.txt"), string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} donuk", cx, cz, yarim));
        Object.Destroy(go);
        if (gun != null) gun.Saat = eskiSaat;
        RenderSettings.fog = sis;
    }
}
