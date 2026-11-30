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

// GECICI (sadece kopyada, ses kapali): 23.11 aksam ses yenilemesi. -stOut <klasor>
// 1) duzenleme modunda SesKutuphanesi'nin butun klipleri dolu mu, yeni klipler (silah_indir / silah_kaldir_* / hata_bos) bagli mi, sureleri makul mu
// 2) oyunda: silah degisiminde once silah_indir sonra silaha ozgu silah_kaldir_* havuzda caliyor mu, baltada balta_cek, hata sesi arayuz kanalinda,
//    fener klikleri, vurus tik / kafa / oldurme, seri basamagi, bolge uyarisi; ele alma (ElineAl) sonrasi kurma sesi
public static class SesTest
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;
    static FirstPersonController fpc;
    static readonly List<(int bekle, Action is_)> isler = new List<(int, Action)>();
    static float arayuzOnce;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    // havuzda su anda bu adla calan (SesCalar.Baslat clip'i yazar, bitis zamanini tutar) kaynak var mi
    static bool Calan(string ad)
    {
        var kay = (AudioSource[])typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null);
        var bit = (float[])typeof(SesCalar).GetField("bitisler", SO).GetValue(null);
        if (kay == null) return false;
        for (int i = 0; i < kay.Length; i++)
            if (kay[i] != null && kay[i].clip != null && kay[i].clip.name == ad && bit[i] > Time.unscaledTime) return true;
        return false;
    }

    static string Calanlar()
    {
        var kay = (AudioSource[])typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null);
        var bit = (float[])typeof(SesCalar).GetField("bitisler", SO).GetValue(null);
        if (kay == null) return "-";
        var l = new List<string>();
        for (int i = 0; i < kay.Length; i++) if (kay[i] != null && kay[i].clip != null && bit[i] > Time.unscaledTime) l.Add(kay[i].clip.name);
        return l.Count == 0 ? "-" : string.Join(",", l);
    }

    // bu onekle baslayan kliplerin en gec bitis zamani: yeni bir baslatma bunu buyutur (testte unscaledTime oyun zamanindan yavas akiyor,
    // "artik calmiyor" kontrolu guvenilmez)
    static float EnSonBitis(string onek)
    {
        var kay = (AudioSource[])typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null);
        var bit = (float[])typeof(SesCalar).GetField("bitisler", SO).GetValue(null);
        float m = -1f;
        if (kay == null) return m;
        for (int i = 0; i < kay.Length; i++)
            if (kay[i] != null && kay[i].clip != null && kay[i].clip.name.StartsWith(onek)) m = Mathf.Max(m, bit[i]);
        return m;
    }
    static float kaldirBitisOnce;

    static float ArayuzBitis()
    {
        var b = (float[])typeof(SesCalar).GetField("arayuzBitis", SO).GetValue(null);
        return b == null || b.Length == 0 ? -1f : b.Max();
    }

    static void Beklenen(AudioClip c, string ad, float enAz, float enCok)
    {
        Kontrol(c != null && c.name == ad && c.length >= enAz && c.length <= enCok,
                $"{ad}: {(c == null ? "BOS" : c.name + " " + c.length.ToString("F2") + " sn")} (beklenen {enAz}-{enCok})");
    }

    public static void Run()
    {
        cikti = Arg("-stOut") ?? "E:/ptz_out/ses_23_11";
        Directory.CreateDirectory(cikti);
        var k = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        Kontrol(k != null, "SesKutuphanesi yuklendi");
        if (k != null)
        {
            foreach (var f in typeof(SesKutuphanesi).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (f.FieldType == typeof(AudioClip))
                {
                    var c = (AudioClip)f.GetValue(k);
                    Kontrol(c != null, $"klip {f.Name}: {(c != null ? c.name + " " + c.length.ToString("F2") + " sn" : "BOS")}");
                }
                else if (f.FieldType == typeof(AudioClip[]))
                {
                    var d = (AudioClip[])f.GetValue(k);
                    Kontrol(d != null && d.Length > 0 && d.All(c => c != null), $"dizi {f.Name}: {(d == null ? 0 : d.Length)}");
                }
            }
            Beklenen(k.silahIndir, "silah_indir", 0.3f, 0.7f);
            Beklenen(k.silahKaldirKeles, "silah_kaldir_keles", 0.4f, 0.9f);
            Beklenen(k.silahKaldirPompali, "silah_kaldir_pompali", 0.5f, 1f);
            Beklenen(k.silahKaldirMagnum, "silah_kaldir_magnum", 0.4f, 0.9f);
            Beklenen(k.silahKaldirSniper, "silah_kaldir_sniper", 0.5f, 1f);
            Beklenen(k.hataSesi, "hata_bos", 0.2f, 0.5f);
            Beklenen(k.uiUzerine, "ui_uzerine", 0.02f, 0.1f);
            Beklenen(k.uiOnay, "ui_onay", 0.1f, 0.4f);
            Beklenen(k.vurusTik, "vurus_tik", 0.03f, 0.1f);
            Beklenen(k.vurusKafa, "vurus_kafa", 0.1f, 0.3f);
            Beklenen(k.seriBasamak, "seri_basamak", 0.4f, 1f);
            Beklenen(k.savunmaAlarmi, "savunma_alarmi", 0.99f, 1.01f);
            Beklenen(k.dalgaTemizlendi, "dalga_temizlendi", 3f, 4f);
            Beklenen(k.yankiDogus, "yanki_dogus", 1f, 1.6f);
            Beklenen(k.surguAc, "surgu_ac", 0.2f, 0.4f);
            Beklenen(k.magnumHoroz, "magnum_horoz", 0.08f, 0.2f);
        }
        foreach (var yol in new[] { "Arayuz/bolge_uyari", "Elektrik/onarim_tamam", "Elektrik/destek_akim" })
        {
            var c = Resources.Load<AudioClip>(yol);
            Kontrol(c != null, $"Resources {yol}: {(c != null ? c.length.ToString("F2") + " sn" : "YOK")}");
        }

        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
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

    static void Degistir(int n) => Cagir(gm, "WeaponsChanged", n);

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        Kontrol(SilahDegistirme.Instance != null, "SilahDegistirme var");
        gm.SilahiAnindaDegistir(0);

        // silah degisimi: iner (silah_indir) -> yenisi kalkar (silah_kaldir_*)
        Sonra(40, () => { L("eldeki " + SilahTemel.Eldeki?.SilahAdı + "; calanlar: " + Calanlar()); Degistir(1); });
        Sonra(1, () => Kontrol(Calan("silah_indir"), "pompaliya gecerken silah_indir caliyor (" + Calanlar() + ")"));
        Sonra(10, () => Kontrol(SilahTemel.Eldeki is Pompalı && Calan("silah_kaldir_pompali"), "pompali kalkarken silah_kaldir_pompali (" + Calanlar() + ")"));
        Sonra(30, () => Degistir(2));
        Sonra(11, () => Kontrol(SilahTemel.Eldeki is Magnum && Calan("silah_kaldir_magnum"), "magnum kalkarken silah_kaldir_magnum (" + Calanlar() + ")"));
        Sonra(30, () => Degistir(3));
        Sonra(11, () => Kontrol(SilahTemel.Eldeki is Sniper && Calan("silah_kaldir_sniper"), "sniper kalkarken silah_kaldir_sniper (" + Calanlar() + ")"));
        Sonra(40, () => Degistir(0));
        Sonra(11, () => Kontrol(SilahTemel.Eldeki is Ak47 && Calan("silah_kaldir_keles"), "keles kalkarken silah_kaldir_keles (" + Calanlar() + ")"));
        Sonra(30, () => { kaldirBitisOnce = EnSonBitis("silah_kaldir"); Degistir(4); });
        Sonra(11, () =>
        {
            Kontrol(SilahTemel.Eldeki is Balta, "balta elde");
            Kontrol(Calan("balta_cek"), "baltada balta_cek (" + Calanlar() + ")");
            Kontrol(EnSonBitis("silah_kaldir") <= kaldirBitisOnce + 0.001f, $"baltada yeni silah_kaldir_* baslamadi (en son bitis {EnSonBitis("silah_kaldir"):F2}, once {kaldirBitisOnce:F2})");
        });
        Sonra(30, () => Degistir(0));
        // ele alma: bekleme bitince kurma sesi
        Sonra(40, () => SilahDegistirme.Instance.ElineAl(0.1f));
        Sonra(6, () => Kontrol(Calan("silah_kaldir_keles"), "ElineAl sonrasi silah_kaldir_keles (" + Calanlar() + ")"));
        // hata sesi: arayuz kanalina gider (eski Error kaynagi degil)
        Sonra(30, () =>
        {
            arayuzOnce = ArayuzBitis();
            Kontrol(AudioManager.Ana != null, "AudioManager.Ana var");
            if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
        });
        Sonra(1, () =>
        {
            float b = ArayuzBitis();
            Kontrol(b > Time.unscaledTime && b > arayuzOnce, $"hata sesi arayuz kanalinda (bitis {b:F2}, simdi {Time.unscaledTime:F2})");
            Kontrol(!Calan("miraclei-sample_error_input02_kofi_by_miraclei-363642"), "eski error mp3 havuzda yok");
        });
        // fener
        Sonra(10, () =>
        {
            var f = Object.FindObjectOfType<ElFeneri>();
            Kontrol(f != null, "ElFeneri var");
            if (f != null) { f.TestPil(1f); f.TestAc(true); }
        });
        Sonra(1, () => Kontrol(Calan("fener_ac"), "fener acilinca fener_ac (" + Calanlar() + ")"));
        Sonra(15, () => { var f = Object.FindObjectOfType<ElFeneri>(); if (f != null) f.TestAc(false); });
        Sonra(1, () => Kontrol(Calan("fener_kapa"), "fener kapaninca fener_kapa (" + Calanlar() + ")"));
        // vurus geri bildirimi
        Sonra(20, () =>
        {
            var hud = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);
            Kontrol(hud != null, "GeriBildirimHUD etkin");
            if (hud != null) Cagir(hud, "VurusSesi", 3, true, 1f);
        });
        Sonra(1, () => Kontrol(Calan("vurus_tik") && Calan("vurus_kafa"), "kafadan oldurmede vurus_tik + vurus_kafa (" + Calanlar() + ")"));
        // 0.06 sn gecikme unscaledTime ile: testte kareler gercek zamandan hizli, genis bekle
        Sonra(20, () => Kontrol(Calan("vurus_oldurme"), "gecikmeli vurus_oldurme (" + Calanlar() + ")"));
        Sonra(20, () =>
        {
            var hud = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null);
            if (hud != null) Cagir(hud, "VurguGoster", "ÇİFTE", 2, 1);
        });
        Sonra(1, () => Kontrol(Calan("seri_basamak"), "seri basamaginda seri_basamak (" + Calanlar() + ")"));
        // bolge uyarisi
        Sonra(20, () =>
        {
            var si = Object.FindObjectOfType<SavunmaIsaretleri>();
            Kontrol(si != null, "SavunmaIsaretleri var");
            if (si != null) Cagir(si, "YeniSaldiri");
        });
        Sonra(1, () => Kontrol(Calan("bolge_uyari"), "yeni saldirida bolge_uyari (" + Calanlar() + ")"));
        Sonra(10, () => L("son durum calanlar: " + Calanlar()));
    }
}
