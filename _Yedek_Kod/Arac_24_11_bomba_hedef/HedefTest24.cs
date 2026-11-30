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

// GECICI (kopyada, sessiz): 24.11 aksam dalga yildiz hedefleri. Karantina 1. dalga: hedefler kuruldu (KAFA 8, SIZDIRMA YOK), kart satiri,
// HUD paneli dalga panelinin altinda; 8 kafa olumu -> HEDEF TAMAM + 40 keles; sizdirma -> KACTI; dalga temizlenince yildiz yazildi, karne;
// 2. dalga: seri x5 -> tamam, bombayla 3 -> tamam (+1 bomba); ana menude kart rozeti "YILDIZ 3 / 10". -h4Out <klasor>
public static class HedefTest24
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
    static readonly List<(int bekle, Func<bool> kosul, Action is_)> isler = new List<(int, Func<bool>, Action)>();
    static DalgaHedefleri hd;
    static bool menude;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static void Sonra(int bekle, Action a) => isler.Add((bekle, null, a));
    static void Kosulla(int bekle, Func<bool> k, Action a) => isler.Add((bekle, k, a));

    public static void Run()
    {
        cikti = Arg("-h4Out") ?? "E:/ptz_out/hedef24";
        Directory.CreateDirectory(cikti);
        foreach (var f in Directory.GetFiles(cikti, "*.jpg")) File.Delete(f);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        // yıldızlar sıfırdan (kopyanın PlayerPrefs'i ayrı)
        for (int i = 0; i < 6; i++) { PlayerPrefs.DeleteKey("Yildiz_KarantinaSokagi_" + i); PlayerPrefs.DeleteKey("Yildiz_SampleScene_" + i); }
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
            if (isler.Count == 0) { Bitir(); return; }
            var adim = isler[0];
            if (kare - adimBas < adim.bekle) return;
            if (adim.kosul != null && !adim.kosul() && kare - adimBas < adim.bekle + 450) return;
            isler.RemoveAt(0);
            adimBas = kare;
            adim.is_();
            if (kare > 12000) { L("ZAMAN ASIMI"); Bitir(); }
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

    static void Cek(string ad)
    {
        var c = menude ? Camera.main : cam;
        if (c == null) { L("kamera yok: " + ad); return; }
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        Canvas.ForceUpdateCanvases();
        var eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
        RenderTexture.active = null;
        c.targetTexture = eski;
        File.WriteAllBytes(Path.Combine(cikti, ad + ".jpg"), tex.EncodeToJPG(90));
        Object.DestroyImmediate(tex);
        L("kare " + ad);
    }

    static TextMeshProUGUI Yazi(string icerik) => Object.FindObjectsOfType<TextMeshProUGUI>().FirstOrDefault(t => t.text != null && t.text.Contains(icerik) && t.gameObject.activeInHierarchy);

    static Dusman Dogur(GameObject prefab, Vector3 p)
    {
        int once = Dusman.Hepsi.Count;
        Cagir(gm, "DusmanOlustur", prefab);
        var d = Dusman.Hepsi.Count > once ? Dusman.Hepsi[Dusman.Hepsi.Count - 1] : Object.FindObjectsOfType<Dusman>().OrderBy(x => x.GetInstanceID()).Last();
        var ag = d.GetComponent<NavMeshAgent>();
        if (ag != null && NavMesh.SamplePosition(p, out NavMeshHit h, 4f, NavMesh.AllAreas)) ag.Warp(h.position); else d.transform.position = p;
        d.Durdur(true);
        return d;
    }

    // silahla kafadan öldürmüş gibi bildir (SilahTemel.Vuruldu), sonra öldür
    static void KafadanOldur(Dusman d)
    {
        var s = SilahTemel.Eldeki;
        var m = typeof(SilahTemel).GetMethod("IsabetBildir", O);
        m.Invoke(s, new object[] { d, d.transform.position + Vector3.up * 1.6f, true, true, false, 10f, 100f });
        d.EnemyHeal(1e6f);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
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
        fpc.transform.rotation = Quaternion.identity;
        hd = gm.Hedefler;
        Kontrol(hd != null, "DalgaHedefleri kuruldu");
        Kontrol(hd != null && hd.Hedefler.Count == 2, $"1. dalga hedefleri: {(hd != null ? string.Join(" / ", hd.Hedefler.Select(h => h.ad + " (" + h.odul + ")")) : "-")}");
        var panel = GameObject.Find("DalgaHedefleri");
        var ust = gm.EnemyCounter.transform.parent as RectTransform;
        Kontrol(panel != null, "HUD hedef paneli var");
        if (panel != null && ust != null)
        {
            var prt = panel.GetComponent<RectTransform>();
            var a = new Vector3[4]; var b = new Vector3[4];
            prt.GetWorldCorners(a); ust.GetWorldCorners(b);
            float panelUst = a.Max(v => v.y), dalgaAlt = b.Min(v => v.y);
            Kontrol(panelUst <= dalgaAlt + 0.001f, $"hedef paneli dalga panelinin altinda (panel ust {panelUst:F3}, dalga alt {dalgaAlt:F3}); genislik {prt.rect.width:F0} / {ust.rect.width:F0}");
        }
        var kart = Object.FindObjectOfType<DuyuruKarti>();
        // 25.11: kart ek satırları brifing tablosu ("HEDEF\t...")
        string ek = kart != null ? kart.EkMetni : null;
        Kontrol(ek != null && ek.Contains("HEDEF\t") && ek.Contains("8 KAFA VURUŞU"), "dalga kartinda hedef satiri: " + (ek != null ? ek.Replace("\n", " | ").Replace("\t", " > ") : "-"));
        GameObject prefab = gm.Stages[0].turler[0].prefab;
        int keles0 = 0, bomba0 = 0;

        Sonra(40, () => Cek("00_kart"));
        // dalga başlasın (2 sn bekleme), kafa öldürmeleri
        Sonra(40, () =>
        {
            hd.TestDalgaAc();
            keles0 = gm.Weapons[0].GetComponent<SilahTemel>().YedekMermi;
            for (int i = 0; i < 8; i++)
            {
                var d = Dogur(prefab, fpc.transform.position + fpc.transform.forward * (10f + i) + fpc.transform.right * (i % 2 == 0 ? 1.5f : -1.5f));
                if (i == 7) Cek("01_hud_7_8");
                KafadanOldur(d);
            }
        });
        Sonra(3, () =>
        {
            var kafa = hd.Hedefler[0];
            Kontrol(kafa.tamam && kafa.ilerleme == 8, $"8 kafa olumu: hedef tamam ({kafa.ilerleme}/{kafa.hedef})");
            int keles = gm.Weapons[0].GetComponent<SilahTemel>().YedekMermi;
            Kontrol(keles - keles0 == DalgaHedefleri.MermiOdulu, $"odul: keles yedegi {keles0} -> {keles}");
            var bildirim = Yazi("HEDEF TAMAM");
            Kontrol(bildirim != null, "HEDEF TAMAM bildirimi: " + (bildirim != null ? bildirim.text : "-"));
            Cek("02_hedef_tamam");
        });
        // sızdırma: bir zombi jeneratöre vurmuş say
        Sonra(10, () =>
        {
            var d = Dogur(prefab, fpc.transform.position + fpc.transform.forward * 12f);
            hd.TestSizdirma(d);
            var siz = hd.Hedefler[1];
            Kontrol(siz.bozuldu, "sizdirma hedefi KACTI");
            d.EnemyHeal(1e6f);
        });
        Sonra(3, () => Cek("03_sizdirma_kacti"));
        // dalgayı bitir: kalan sayacı canlılara eşitle (en az bir), hepsini indir
        Sonra(5, () => DalgayiBitir(prefab));
        Sonra(5, () =>
        {
            int y = Rekorlar.Yildiz("KarantinaSokagi", 0);
            Kontrol(y == 1, $"1. dalga yildiz maskesi {y} (sadece kafa)");
            Kontrol(Rekorlar.YildizToplam("KarantinaSokagi") == 1 && Rekorlar.YildizAzami("KarantinaSokagi") == 10, $"toplam {Rekorlar.YildizToplam("KarantinaSokagi")}/{Rekorlar.YildizAzami("KarantinaSokagi")}");
            string karne = DalgaMolasi.Aktif != null ? DalgaMolasi.Aktif.KarneMetni : "";
            Kontrol(karne.Contains("DALGA 1 TEMİZLENDİ") && karne.Contains("KAFA 8"), "karne: " + karne);
            Kontrol(Rekorlar.DalgaSuresi("KarantinaSokagi", 0) > 0, $"1. dalga sure rekoru {Rekorlar.DalgaSuresi("KarantinaSokagi", 0)} sn");
            Kontrol(hd.Dalga == 1 && hd.Hedefler.Count == 2 && hd.Hedefler[0].tur == DalgaHedefleri.Tur.Seri, $"2. dalga hedefleri: {string.Join(" / ", hd.Hedefler.Select(h => h.ad))}");
        });
        Sonra(8, () => Cek("04_karne"));
        // 2. dalga: molayı atla, seri ve bomba hedefleri
        Sonra(5, () => { if (DalgaMolasi.Aktif != null) DalgaMolasi.Aktif.TestAtla(); });
        Sonra(40, () =>
        {
            hd.TestDalgaAc();
            bomba0 = Kaynaklar.Al(Kaynaklar.Bomba);
            var hud = gm.Hud;
            var m = typeof(GeriBildirimHUD).GetMethod("SeriArttir", O);
            for (int i = 0; i < 5; i++) m.Invoke(hud, new object[] { 1 });
        });
        Vector3 kumeM = Vector3.zero;
        Sonra(3, () =>
        {
            var seri = hd.Hedefler[0];
            Kontrol(seri.tamam, $"seri x5 hedefi tamam ({seri.ilerleme}/{seri.hedef})");
            // bombayla tek seferde 3: küme (çarpıştırıcılar yerine otursun diye patlama sonraki adımda)
            kumeM = fpc.transform.position + fpc.transform.forward * 14f;
            for (int i = 0; i < 3; i++) Dogur(prefab, kumeM + fpc.transform.right * (i - 1) * 1.2f);
        });
        Sonra(4, () =>
        {
            Physics.SyncTransforms();
            var s = Patlama.Uygula(kumeM + Vector3.up * 0.2f, new Patlama.Ayar { ad = "BOMBA", yaricap = 5.6f, olumYaricapi = 3.4f, hasarIc = 220f, hasarDis = 90f, bossCarpani = 1f, bossKenar = 0.6f, itme = 40f, itmeYukari = 1f, yanmaSure = 3.5f, gorusGerek = false });
            L($"patlama: olen {s.olen} vurulan {s.vurulan}");
            var bomba = hd.Hedefler[1];
            Kontrol(bomba.tamam, $"bombayla tek seferde 3 hedefi tamam (olen {s.olen})");
            Kontrol(Kaynaklar.Al(Kaynaklar.Bomba) == bomba0 + 1 || Kaynaklar.Al(Kaynaklar.Bomba) >= gm.azamiBomba, $"odul: bomba {bomba0} -> {Kaynaklar.Al(Kaynaklar.Bomba)} (azami {gm.azamiBomba})");
        });
        Sonra(4, () => Cek("05_iki_hedef_tamam"));
        // dalgayı bitir, yıldız 3 olsun; ana menüde kart rozeti
        Sonra(5, () => DalgayiBitir(prefab));
        Sonra(5, () =>
        {
            Kontrol(Rekorlar.YildizToplam("KarantinaSokagi") == 3, $"yildiz toplami {Rekorlar.YildizToplam("KarantinaSokagi")} (1 + 2)");
            L("karne 2: " + (DalgaMolasi.Aktif != null ? DalgaMolasi.Aktif.KarneMetni : ""));
        });
        Sonra(8, () => Cek("06_karne2"));
        Sonra(2, () =>
        {
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
            menude = true;
            SceneManager.LoadScene("AnaMenu");
        });
        Sonra(90, () =>
        {
            // harita panelini açmak için OYNA (AnaMenu.Oyna); menü tuvali kameradan çizilsin ki kare alınabilsin
            var menu = Object.FindObjectOfType<AnaMenu>();
            L("menu: " + (menu != null));
            if (menu != null) menu.Oyna();
            foreach (var cv in Object.FindObjectsOfType<Canvas>())
                if (cv.isRootCanvas && cv.renderMode == RenderMode.ScreenSpaceOverlay && Camera.main != null) { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = Camera.main; cv.planeDistance = 0.5f; }
        });
        Sonra(40, () =>
        {
            var rozetler = Object.FindObjectsOfType<TextMeshProUGUI>(true).Where(t => t.text != null && t.text.Contains("YILDIZ")).ToList();
            foreach (var r in rozetler) L("rozet (" + r.gameObject.activeInHierarchy + "): " + System.Text.RegularExpressions.Regex.Replace(r.text, "<[^>]+>", ""));
            Kontrol(rozetler.Any(r => r.text.Contains("3 / 10")), "ana menu kartinda YILDIZ 3 / 10");
            Cek("07_menu_kart");
        });
    }

    static void DalgayiBitir(GameObject prefab)
    {
        typeof(GameManager).GetField("enemyNumber", O).SetValue(gm, 0);
        var canli = Dusman.Hepsi.Where(d => d != null && !d.OlduMu).ToList();
        if (canli.Count == 0) canli.Add(Dogur(prefab, fpc.transform.position + fpc.transform.forward * 15f));
        typeof(GameManager).GetField("remainingEnemy", O).SetValue(gm, canli.Count);
        L($"dalga bitiriliyor: {canli.Count} canli");
        foreach (var d in canli) d.EnemyHeal(1e6f);
    }
}
