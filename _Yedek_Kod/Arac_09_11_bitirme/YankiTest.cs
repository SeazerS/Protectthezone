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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 09.11 yanki protokolu gorunurlugu: kayit -> dogus -> panel -> yanki vurusu / etiketi ->
// rezonans -> ekran disi isareti -> bitis karti satiri -> 1. dalgada kaybedip tekrar: kirmizi kayip yanki. -ytOut <klasor>
public static class YankiTest
{
    static string cikti;
    static int kare;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int kare, Action is_)> isler = new List<(int, Action)>();
    static int sonIs, hata;
    static GameManager gm;
    static FirstPersonController fpc;
    static Camera cam, disKam;
    static RenderTexture rt;
    static Texture2D tex;
    static DateTime bekleBitis = DateTime.MinValue;
    static Vector3 baslangic, ileri, sag;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    public static void Run()
    {
        cikti = Arg("-ytOut") ?? "X:/yanki_test";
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
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Sonra(int bekle, Action a) { sonIs += bekle; isler.Add((sonIs, a)); }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            // gerçek zamanlı beklemede sayaç durur: sonraki işler tek karede yığılmasın
            if (DateTime.Now < bekleBitis) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare == 40) { sonIs = 40; Kur(); return; }
            if (kare < 40) return;
            for (int i = 0; i < isler.Count; i++)
            {
                if (isler[i].kare > kare) continue;
                Action a = isler[i].is_;
                isler.RemoveAt(i); i--;
                a();
                if (DateTime.Now < bekleBitis) break;
            }
            if (isler.Count == 0) Bitir(hata == 0 ? 0 : 1);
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
    static GameObject Kalip(string bas) => gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab).First(p => p != null && p.name.StartsWith(bas));
    static void Temizle() { foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject); }

    // sahne (yeniden) yüklenince: kamerayı görüntüye bağla
    static void Bagla()
    {
        gm = GameManager.Instance;
        gm.StopAllCoroutines();
        cam = gm.benimCam;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        if (rt == null) { rt = new RenderTexture(1280, 720, 24); tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); }
        cam.targetTexture = rt;
        var kanvas = gm.EnemyCounter.canvas.rootCanvas;
        kanvas.renderMode = RenderMode.ScreenSpaceCamera;
        kanvas.worldCamera = cam;
        kanvas.planeDistance = 0.5f;
        cam.cullingMask |= 1 << 5;
        if (disKam == null)
        {
            disKam = new GameObject("DisKamera").AddComponent<Camera>();
            Object.DontDestroyOnLoad(disKam.gameObject);
            disKam.enabled = false;
            disKam.fieldOfView = 55f;
            disKam.nearClipPlane = 0.1f;
        }
        disKam.cullingMask = cam.cullingMask & ~(1 << 5);
        baslangic = fpc.transform.position;
        ileri = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        sag = Vector3.Cross(Vector3.up, ileri);
    }

    static void Kur()
    {
        Zorluk.Secili = Zorluk.Seviye.Orta;
        Bagla();
        Temizle();
        Cagir(gm, "LoadStage", 0, 0f, false);
        gm.StopAllCoroutines();
        Sonra(10, () => Cek("1_dalga1_kart_kayit"));
        Sonra(2, KayitTuru);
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

    static Dusman ZombiKoy(string ad, Vector3 nokta, float can = -1f)
    {
        if (NavMesh.SamplePosition(nokta, out NavMeshHit h, 4f, NavMesh.AllAreas)) nokta = h.position;
        Vector3 bakis = baslangic - nokta; bakis.y = 0f;
        var z = Object.Instantiate(Kalip(ad), nokta, Quaternion.LookRotation(bakis)).GetComponent<Dusman>();
        z.DusmanBelirtec(gm.EnemyAttackPoint[0]);
        if (can > 0f) z.heal = can;
        return z;
    }

    static void Durdur(Dusman z)
    {
        var a = z != null ? z.GetComponent<NavMeshAgent>() : null;
        if (a != null && a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; }
    }

    static void Git(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    // ---------------- 1. dalga: oyuncu yürür, zombilere ateş eder (kayıt) ----------------
    static readonly List<Vector3> hedefYerleri = new List<Vector3>();

    static void KayitTuru()
    {
        var keles = gm.Weapons[0].GetComponent<SilahTemel>();
        hedefYerleri.Clear();
        for (int i = 0; i < 4; i++) hedefYerleri.Add(baslangic + ileri * (9f + i * 1.5f) + sag * ((i % 2 == 0) ? -2f : 2f));
        var hedefler = new List<Dusman>();
        Sonra(1, () => { foreach (var p in hedefYerleri) hedefler.Add(ZombiKoy("Warzombie", p, 40f)); });
        // 12 sn: yan yan yürü, her 0.5 sn bir hedefe ateş
        for (int k = 0; k < 360; k++)
        {
            int kk = k;
            Sonra(1, () =>
            {
                foreach (var h in hedefler) Durdur(h);
                float u = kk / 360f;
                Git(baslangic + sag * Mathf.Sin(u * Mathf.PI * 2f) * 2.5f + ileri * u * 2f);
                if (kk % 15 == 0)
                {
                    var h = hedefler.FirstOrDefault(x => x != null && !x.OlduMu);
                    if (h != null)
                    {
                        Bak(h.GovdeSiniri.center);
                        Yaz(keles, "kalanMermi", 30);
                    }
                }
                if (kk % 15 == 2)
                {
                    keles.AtesEt();
                }
            });
        }
        Sonra(1, () =>
        {
            var yp = gm.GetComponent<YankiProtokolu>();
            var kayit = Al<object>(yp, "simdiki");
            var kareler = (System.Collections.IList)Alan(kayit.GetType(), "kareler").GetValue(kayit);
            var atislar = (System.Collections.IList)Alan(kayit.GetType(), "atislar").GetValue(kayit);
            int isabetli = 0;
            foreach (var a in atislar) if ((float)Alan(a.GetType(), "verilen").GetValue(a) > 0f) isabetli++;
            Kontrol(kareler.Count > 100 && atislar.Count >= 20 && isabetli >= 3, $"1. dalga kaydi: {kareler.Count} kare, {atislar.Count} atis, {isabetli} isabetli");
            Temizle();
        });
        Sonra(3, YankiTuru);
    }

    // ---------------- 2. dalga: yankı doğar ----------------
    static Yanki yanki;

    static void YankiTuru()
    {
        Sonra(1, () =>
        {
            Git(baslangic + sag * 6f);
            Bak(baslangic + ileri * 4f + Vector3.up * 1f);
            Cagir(gm, "LoadStage", 1, 0f, true);
            gm.StopAllCoroutines();
            yanki = Object.FindObjectOfType<Yanki>();
            Kontrol(yanki != null, "2. dalga basinda yanki dogdu: " + (yanki != null ? yanki.name : "yok"));
            var yp = gm.GetComponent<YankiProtokolu>();
            L("dalga karti yanki satiri: '" + yp.SonOzet + "'");
            Kontrol(yp.SonOzet.Contains("İSABET"), "dalga kartinda kaydin ozeti");
            float flas = Al<float>(gm.Hud, "yankiFlasAlfa");
            Kontrol(flas > 0.5f, $"ekran kenarinda mavi nabiz {flas:F2}");
        });
        Sonra(1, () => Cek("2_yanki_dogus_a"));
        Sonra(6, () => Cek("2_yanki_dogus_b"));
        Sonra(10, () =>
        {
            disKam.transform.position = yanki.transform.position + sag * 4f + Vector3.up * 2.2f - ileri * 3f;
            disKam.transform.rotation = Quaternion.LookRotation(yanki.transform.position + Vector3.up * 1f - disKam.transform.position);
            Cek("3_yanki_disaridan", disKam);
        });
        // hedefleri aynı yerlere koy: yankı kayıttaki isabetli atışları tekrarlasın
        Sonra(2, () =>
        {
            Yanki.ToplamIsabet = Yanki.ToplamOldurme = 0;
            foreach (var p in hedefYerleri) { var z = ZombiKoy("Warzombie", p, 30f); Durdur(z); }
            Bak(hedefYerleri[0] + Vector3.up * 1.2f);
        });
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            Sonra(25, () =>
            {
                foreach (var d in Dusman.Hepsi) Durdur(d);
                if (k == 2) Cek("4_yanki_savasiyor");
                if (k == 3)
                {
                    disKam.transform.position = yanki.transform.position + sag * 3f + Vector3.up * 1.8f + ileri * 1f;
                    disKam.transform.rotation = Quaternion.LookRotation(yanki.transform.position + Vector3.up * 1.1f - disKam.transform.position);
                    Cek("5_yanki_iz", disKam);
                }
            });
        }
        Sonra(1, () =>
        {
            var panel = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name == "YankiPaneli");
            var yazilar = panel != null ? string.Join(" | ", panel.GetComponentsInChildren<TextMeshProUGUI>().Select(t => t.text)) : "yok";
            L("sag ust panel: " + yazilar + ", yanki aktif " + yanki.Aktif + ", kalan " + yanki.KalanSure.ToString("F1"));
            Kontrol(panel != null && panel.gameObject.activeSelf && yazilar.Contains("YANKI PROTOKOLÜ"), "sag ustte YANKI PROTOKOLU paneli");
        });
        // rezonans: yankının dibine git
        Sonra(2, () =>
        {
            Git(yanki.transform.position + sag * 2f);
            Bak(yanki.transform.position + Vector3.up * 1.2f);
        });
        Sonra(4, () =>
        {
            Kontrol(yanki.Rezonans, "yaninda: REZONANS");
            Cek("6_rezonans_a");
        });
        Sonra(8, () => Cek("6_rezonans_b"));
        // ekran dışı işaret: arkasını dön, uzaklaş
        Sonra(10, () =>
        {
            Git(yanki.transform.position + sag * 18f);
            Bak(yanki.transform.position + sag * 40f + Vector3.up * 1.5f);
        });
        Sonra(4, () =>
        {
            var isaret = Object.FindObjectsOfType<RectTransform>(true).FirstOrDefault(r => r.name.StartsWith("YankiIsareti") && r.gameObject.activeSelf);
            Kontrol(isaret != null, "ekran disindaki yanki icin kenar isareti: " + (isaret != null ? isaret.anchoredPosition.ToString() + " '" + isaret.GetComponentInChildren<TextMeshProUGUI>().text + "'" : "yok"));
            Cek("7_ekran_disi_isaret");
        });
        // kayıt bitince yankı söner; sayılar
        Sonra(200, () =>
        {
            L($"yanki: aktif {yanki != null && yanki.Aktif}, isabet {Yanki.ToplamIsabet}, oldurme {Yanki.ToplamOldurme}, kosu {YankiProtokolu.KosuIsabet}/{YankiProtokolu.KosuOldurme}, rezonans {YankiProtokolu.KosuRezonans:F1} sn");
            Kontrol(Yanki.ToplamIsabet > 0, "yanki kayittaki isabetli atislari tekrarladi");
        });
        // bitiş kartı: yankı satırı
        Sonra(5, () => Cagir(gm, "GameOver"));
        Sonra(1, () => { bekleBitis = DateTime.Now.AddSeconds(2.5); });
        Sonra(3, () =>
        {
            var p = Object.FindObjectOfType<BitisPaneli>();
            var satir = p != null ? p.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t => t.name == "Yanki") : null;
            Kontrol(satir != null, "bitis kartinda yanki satiri: " + (satir != null ? System.Text.RegularExpressions.Regex.Replace(satir.text, "<[^>]+>", "") : "yok"));
            Cek("8_bitis_karti");
            // ayarlar düğmesi: panel kartın üstünde açılmalı
            var ayar = p.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b => b.name.Contains("AYARLAR"));
            ayar?.onClick.Invoke();
            Kontrol(gm.SettingsPanel.activeSelf && gm.SettingsPanel.transform.GetSiblingIndex() > p.transform.GetSiblingIndex(), "bitis kartindaki AYARLAR paneli kartin ustunde");
        });
        Sonra(4, () => { Cek("9_bitis_ayarlar"); gm.CloseSettings(); });
        Sonra(3, KayipTuru);
    }

    // ---------------- 1. dalgada kaybet, TEKRAR OYNA: kırmızı kayıp yankı ----------------
    static GameManager eskiGm;

    static void KayipTuru()
    {
        Sonra(1, () =>
        {
            var p = Object.FindObjectOfType<BitisPaneli>();
            if (p != null) Object.Destroy(p.gameObject);
            // yeni oyun: 1. dalga
            GameManager.YeniOyunHazirla();
            typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
            Yaz(gm, "oyunBittiMi", false);
            Cagir(gm, "LoadStage", 0, 0f, false);
            gm.StopAllCoroutines();
        });
        for (int k = 0; k < 300; k++)
        {
            int kk = k;
            Sonra(1, () => Git(baslangic + sag * Mathf.Sin(kk / 300f * 6.28f) * 2f + ileri * 1.5f));
        }
        Sonra(1, () =>
        {
            var yp = gm.GetComponent<YankiProtokolu>();
            var s = Al<object>(yp, "simdiki");
            L($"kaybetmeden once kayit: {(s != null ? ((System.Collections.IList)Alan(s.GetType(), "kareler").GetValue(s)).Count + " kare, dalga " + Alan(s.GetType(), "dalga").GetValue(s) : "yok")}, paused {GameManager.isGamePaused}, timeScale {Time.timeScale}");
            Cagir(gm, "GameOver");
            eskiGm = gm;
            var kk2 = typeof(YankiProtokolu).GetField("kayipKayit", SO).GetValue(null);
            L($"GameOver sonrasi kayipKayit {(kk2 != null ? "var" : "YOK")}, kaybedildi {Al<bool>(gm, "kaybedildi")}, savedStageIndex {typeof(GameManager).GetField("savedStageIndex", SO).GetValue(null)}");
        });
        Sonra(3, () =>
        {
            var p = Object.FindObjectOfType<BitisPaneli>();
            var tekrar = p.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name.Contains("TEKRAR"));
            tekrar.onClick.Invoke();
        });
        Sonra(2, () =>
        {
            var kk2 = typeof(YankiProtokolu).GetField("kayipKayit", SO).GetValue(null);
            L($"TEKRAR'dan hemen sonra kayipKayit {(kk2 != null ? "var" : "YOK")}, giris oynuyor {GirisSahnesi.Oynuyor}");
        });
        Sonra(58, () =>
        {
            var kk2 = typeof(YankiProtokolu).GetField("kayipKayit", SO).GetValue(null);
            L($"yuklemeden sonra kayipKayit {(kk2 != null ? "var" : "YOK")}, giris {GirisSahnesi.Oynuyor}, dalga {(GameManager.Instance != null ? Al<int>(GameManager.Instance, "currentStageIndex") : -1)}, yanki nesnesi {Object.FindObjectsOfType<Yanki>().Length}");
            Kontrol(GameManager.Instance != null && GameManager.Instance != eskiGm, "TEKRAR OYNA sahneyi yeniden yukledi");
            Bagla();
            Temizle();
            Git(baslangic + sag * 5f);
        });
        Sonra(30, () =>
        {
            // giriş yok: oyun başladıysa 1. dalga kartı ve kırmızı yankı
            var y = Object.FindObjectOfType<Yanki>();
            Kontrol(y != null && y.Kayip, "1. dalgada kaybedip tekrar: KIRMIZI kayip yanki " + (y != null ? y.name : "yok"));
            if (y != null) Bak(y.transform.position + Vector3.up * 1.2f);
        });
        Sonra(4, () => Cek("10_kayip_yanki"));
        Sonra(20, () => Cek("11_kayip_yanki_kart"));
    }
}
