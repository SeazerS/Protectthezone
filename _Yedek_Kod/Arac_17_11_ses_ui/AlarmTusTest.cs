using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 17.11 kritik savunma alarmini M ile susturma / acma (GameManager.AlarmSesiniDegistir).
// alarm calarken sustur -> kaynak mute, ses calmaya devam eder (ekran nabzi / AlarmFazi surer), secim PlayerPrefs'e yazilir; yeniden ac -> mute kalkar.
// -atOut <klasor>
public static class AlarmTusTest
{
    static string cikti;
    static int kare, hata, adim, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static GameManager gm;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static FieldInfo Alan(Type t, string ad) { while (t != null) { var f = t.GetField(ad, O); if (f != null) return f; t = t.BaseType; } return null; }
    static T Al<T>(object o, string ad) => (T)Alan(o.GetType(), ad).GetValue(o);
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

    public static void Run()
    {
        cikti = Arg("-atOut") ?? "E:/ptz_out/alarmtus";
        Directory.CreateDirectory(cikti);
        PlayerPrefs.SetInt("ZorlukKurallar", 0);
        PlayerPrefs.SetInt("Alarm_Sessiz", 0);
        // 23.11: alarm ipucu ilk 3 oyunda cikar; kopyanin sayaci onceki kosularla dolunca ipucu (dogru olarak) gelmiyordu
        PlayerPrefs.SetInt("Ipucu_AlarmSustur", 0);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0]); } };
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
            if (kare < 60) return;
            if (gm == null)
            {
                gm = GameManager.Instance;
                gm.StopAllCoroutines();
                foreach (var d in Object.FindObjectsOfType<Dusman>()) Object.Destroy(d.gameObject);
                adimBas = kare;
                return;
            }
            Adimlar();
            if (kare > 3000) { L("ZAMAN ASIMI adim " + adim); Bitir(); }
        }
        catch (Exception e) { L("ISTISNA " + e); Bitir(); }
    }

    static int A => kare - adimBas;
    static void Ilerle() { adim++; adimBas = kare; }

    static void BarAyarla(float oran)
    {
        SavunmaNoktasi.HasarSifirla();
        float hasar = (1f - oran) / Mathf.Max(1, SavunmaNoktasi.Hepsi.Count);
        foreach (var n in SavunmaNoktasi.Hepsi) n.HasarEkle(hasar);
        Cagir(gm, "BarYenile");
        Cagir(gm, "AlarmGuncelle");
    }

    static AudioSource Kaynak() => Al<AudioSource>(gm, "alarmKaynagi");

    static void Bitir()
    {
        PlayerPrefs.SetInt("Alarm_Sessiz", 0);
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Adimlar()
    {
        var hud = Al<GeriBildirimHUD>(gm, "hud");
        switch (adim)
        {
            case 0: // savunma kritik: alarm calar, susturulmamis, ipucu gorunur
                if (A == 1) BarAyarla(0.2f);
                if (A == 12)
                {
                    var k = Kaynak();
                    // kopyada ses kapali (m_DisableAudio): isPlaying hep false; kaynagin olusmasi (alarm yolu calisti) yeterli
                    Kontrol(k != null, "bar %20: alarm kaynagi olustu (ses kapali, isPlaying " + (k != null && k.isPlaying) + ")");
                    Kontrol(k != null && !k.mute, "baslangicta alarm susturulmamis (mute " + (k != null && k.mute) + ")");
                    // 23.11: ipucu seridi artik sirali; serit doluysa alarm ipucu bekleyen yuvada durur
                    var ipYazi = Al<TMPro.TextMeshProUGUI>(hud, "ipucuYazi");
                    string ip = ipYazi != null && ipYazi.text != null ? ipYazi.text : "";
                    var bek = Al<object>(hud, "bekleyenIpucu");
                    string bekMetin = bek != null ? (bek.GetType().GetField("metin")?.GetValue(bek) as string ?? "") : "";
                    L($"  ipucu yazisi '{ip.Replace("\n", " ")}', bekleyen '{bekMetin}', ipucu sayaci {PlayerPrefs.GetInt("Ipucu_AlarmSustur", -1)}");
                    Kontrol((ip.Contains("M") && ip.Contains("alarm")) || bekMetin.Contains("alarm"), "alarm ipucu seritte ya da sirada: '" + ip.Replace("\n", " ") + "' / '" + bekMetin + "'");
                    Ilerle();
                }
                break;
            case 1: // M: sustur
                if (A == 1) gm.AlarmSesiniDegistir();
                if (A == 6)
                {
                    var k = Kaynak();
                    Kontrol(gm.AlarmSessiz, "AlarmSessiz true");
                    Kontrol(k.mute, "kaynak mute");
                    L($"  bilgi: AlarmFazi {gm.AlarmFazi:F2} (ses kapaliyken -1; HUD zamandan nabiz uretir), isPlaying {k.isPlaying}");
                    Kontrol(PlayerPrefs.GetInt("Alarm_Sessiz", 0) == 1, "PlayerPrefs Alarm_Sessiz = 1");
                    string ip = Al<TMPro.TextMeshProUGUI>(hud, "ipucuYazi").text;
                    Kontrol(ip.Contains("kapalı"), "bildirim: '" + ip.Replace("\n", " ") + "'");
                }
                if (A == 40)
                {
                    Kontrol(Al<float>(hud, "kritikSeviye") > 0.05f, $"susturulmusken kritik nabiz suruyor (seviye {Al<float>(hud, "kritikSeviye"):F2})");
                    Ilerle();
                }
                break;
            case 2: // savunma toparlanir, alarm durur; tekrar kritik: susturulmus kalir
                if (A == 1) BarAyarla(0.8f);
                if (A == 6) { L("  bilgi: bar %80, calma durumu " + Kaynak().isPlaying); BarAyarla(0.15f); }
                if (A == 12)
                {
                    var k = Kaynak();
                    Kontrol(k.mute, "tekrar kritik: susturulmus kaldi (mute " + k.mute + ")");
                    Ilerle();
                }
                break;
            case 3: // M: tekrar ac
                if (A == 1) gm.AlarmSesiniDegistir();
                if (A == 6)
                {
                    var k = Kaynak();
                    Kontrol(!gm.AlarmSessiz && !k.mute, "tekrar acildi: mute kalkti");
                    Kontrol(PlayerPrefs.GetInt("Alarm_Sessiz", 1) == 0, "PlayerPrefs Alarm_Sessiz = 0");
                    string ip = Al<TMPro.TextMeshProUGUI>(hud, "ipucuYazi").text;
                    Kontrol(ip.Contains("açık"), "bildirim: '" + ip.Replace("\n", " ") + "'");
                    Ilerle();
                }
                break;
            case 4:
                if (A == 2) Bitir();
                break;
        }
    }
}
