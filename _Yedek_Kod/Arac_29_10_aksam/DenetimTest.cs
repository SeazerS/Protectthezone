using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Gelistirme araci (sadece kopyada): 29.10 aksam "eksikler" turunun Play modu dogrulamasi + tam oyun akisi.
// AnaMenu -> Karantina: silah degistirme sesi, el feneri, imlec, duraklatma sesi, ESC-ayarlar, durbun, yuruyerek mermi,
// 5 dalga (zombiler otomatik oldurulur, silahlar ates eder, bomba atilir) -> KAZANDIN -> TEKRAR OYNA (1. dalga mi) ->
// ANA MENU -> Sehir (SampleScene): ayni kontroller kisa -> CIKIS. Tum hata / uyari loglari toplanir.
public static class DenetimTest
{
    const BindingFlags OZEL = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags OZEL_S = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    static string cikti;
    static int kare, adim, bekle, adimKare;
    static readonly StringBuilder log = new StringBuilder();
    static readonly Dictionary<string, int> hatalar = new Dictionary<string, int>();
    static readonly Dictionary<string, int> uyarilar = new Dictionary<string, int>();
    static int hata, uyari, basarisiz;
    static float oyunBasi;
    static int oldurulen, bombalar, atislar;
    static readonly Dictionary<int, int> zombiYasi = new Dictionary<int, int>();

    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-dtOut");
        cikti = i >= 0 && i + 1 < a.Length ? a[i + 1] : "DenetimTest";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        Application.logMessageReceived += (m, st, t) =>
        {
            string ilk = m.Split('\n')[0];
            if (ilk.Length > 220) ilk = ilk.Substring(0, 220);
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                hata++;
                hatalar[t + ": " + ilk] = hatalar.TryGetValue(t + ": " + ilk, out int n) ? n + 1 : 1;
                if (hatalar[t + ": " + ilk] == 1 && t == LogType.Exception)
                    log.AppendLine("   !! " + t + ": " + ilk + "\n      " + st.Split('\n').FirstOrDefault());
            }
            else if (t == LogType.Warning)
            {
                uyari++;
                uyarilar[ilk] = uyarilar.TryGetValue(ilk, out int n) ? n + 1 : 1;
            }
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void L(string s) { log.AppendLine($"[{kare} / oyun {Time.time:F1} sn] {s}"); }

    static void Kontrol(bool ok, string ne)
    {
        if (!ok) basarisiz++;
        L((ok ? "OK    " : "HATA  ") + ne);
    }

    static void Yaz()
    {
        var sb = new StringBuilder(log.ToString());
        sb.AppendLine($"\nBASARISIZ KONTROL: {basarisiz}   HATA LOGU: {hata}   UYARI LOGU: {uyari}");
        sb.AppendLine("--- hata loglari (benzersiz) ---");
        foreach (var kv in hatalar.OrderByDescending(k => k.Value)) sb.AppendLine($"  {kv.Value,5} x {kv.Key}");
        sb.AppendLine("--- uyari loglari (benzersiz) ---");
        foreach (var kv in uyarilar.OrderByDescending(k => k.Value)) sb.AppendLine($"  {kv.Value,5} x {kv.Key}");
        File.WriteAllText(Path.Combine(cikti, "denetim_test.txt"), sb.ToString(), Encoding.UTF8);
    }

    static object Cagir(object o, string ad, params object[] p) => o.GetType().GetMethod(ad, OZEL).Invoke(o, p);
    static T Alan<T>(object o, string ad) => (T)o.GetType().GetField(ad, OZEL).GetValue(o);
    static int KayitliDalga => (int)typeof(GameManager).GetField("savedStageIndex", OZEL_S).GetValue(null);
    static GameManager GM => GameManager.Instance;

    static SilahTemel Silah(int i) => GM.Weapons[i].GetComponent<SilahTemel>();

    static void Gecis(int yeni, int bekleKare = 0) { adim = yeni; bekle = bekleKare; adimKare = kare; }

    // Oyun icindeki genel kontroller (her harita icin ayni)
    static void HaritaKontrolleri(string harita)
    {
        L($"--- {harita} --- dalga {Alan<int>(GM, "currentStageIndex") + 1}, imlec={Cursor.lockState} gorunur={Cursor.visible}");
        Kontrol(Cursor.lockState == CursorLockMode.Locked && !Cursor.visible, "oyun basinda imlec kilitli + gizli");
        Kontrol(!AudioListener.pause, "oyun basinda sesler acik (AudioListener.pause=false)");
        var fenerler = Object.FindObjectsOfType<ElFeneri>();
        Kontrol(fenerler.Length == 1, "el feneri tam 1 adet (" + fenerler.Length + ")");
        var ses = GM.ChangeWeaponSound;
        Kontrol(ses != null && ses.clip != null, "silah degistirme sesinin klibi: " + (ses != null && ses.clip != null ? ses.clip.name + " " + ses.clip.length.ToString("F2") + " sn" : "YOK"));

        for (int i = GM.Weapons.Length - 1; i >= 0; i--)
        {
            Cagir(GM, "WeaponsChanged", i);
            Kontrol((int)Cagir(GM, "SeciliSilah") == i, $"WeaponsChanged({i}) -> SeciliSilah {Cagir(GM, "SeciliSilah")} ({Silah(i).SilahAdı})");
        }

        // duraklatma -> ayarlar -> ESC (AyarlariKapat) -> devam
        Cagir(GM, "PauseGame");
        Kontrol(AudioListener.pause && Time.timeScale == 0f && GM.PausePanel.activeSelf, "duraklatinca sesler durdu, zaman durdu, panel acik");
        GM.Settings();
        Cagir(GM, "AyarlariKapat");
        Kontrol(!GM.SettingsPanel.activeSelf && GM.PausePanel.activeSelf && GameManager.isGamePaused, "ESC ayarlari kapatti, duraklatma paneline donuldu");
        GM.ResumePanel();
        Kontrol(!AudioListener.pause && Time.timeScale == 1f && !GM.PausePanel.activeSelf && Cursor.lockState == CursorLockMode.Locked, "DEVAM: sesler acik, zaman 1, imlec kilitli");
    }

    static Sniper sniper;

    static void DurbunBaslat()
    {
        sniper = GM.Weapons.Select(w => w.GetComponent<Sniper>()).FirstOrDefault(s => s != null);
        if (sniper == null) { Kontrol(false, "sniper bulunamadi"); return; }
        Cagir(GM, "WeaponsChanged", Array.IndexOf(GM.Weapons, sniper.gameObject));
        Cagir(sniper, "Nisan", true);
        L("durbun elle acildi: " + sniper.Scope.activeSelf + " (sag tus basili degil)");
    }

    static GameObject hedefKutu;
    static int mermiOnce;
    static string kutuSilahi;

    static bool MermiKutusuHazirla()
    {
        var kutu = Object.FindObjectsOfType<MermiKutusu>().FirstOrDefault(k => k.GetComponent<Collider>() != null && !k.GetComponent<Collider>().isTrigger);
        if (kutu == null) return false;
        var c = kutu.GetComponent<Collider>();
        hedefKutu = kutu.gameObject;
        kutuSilahi = kutu.Olusan_Silah;
        int idx = new[] { "Keles", "Pompali", "Magnum", "Sniper" }.ToList().IndexOf(kutuSilahi);
        mermiOnce = Alan<int>(Silah(idx), "toplamMermi");
        var cc = Object.FindObjectOfType<StarterAssets.FirstPersonController>().GetComponent<CharacterController>();
        Vector3 yan = Vector3.right * (c.bounds.extents.x + cc.radius + 0.12f);
        cc.enabled = false;
        cc.transform.position = new Vector3(c.bounds.center.x, c.bounds.min.y + 0.02f, c.bounds.center.z) + yan;
        cc.enabled = true;
        L($"mermi kutusu ({kutuSilahi}, kati collider) yanina isinlandi; once {mermiOnce} mermi");
        return true;
    }

    static void OyunSur()
    {
        // zombileri ~2.5 sn yasadiktan sonra oldur (dalgalar hizli ilerlesin), boss'u hasarla
        foreach (var d in Object.FindObjectsOfType<Dusman>())
        {
            if (d.OlduMu) continue;
            int id = d.GetInstanceID();
            zombiYasi[id] = zombiYasi.TryGetValue(id, out int y) ? y + 1 : 1;
            if (zombiYasi[id] > 75)
            {
                if (d.GetComponent<BossZombi>() != null) d.EnemyHeal(400f);
                else { d.Death(); oldurulen++; }
            }
        }
        if (kare % 9 == 0)
        {
            var s = GM.Weapons.Select(w => w.GetComponent<SilahTemel>()).FirstOrDefault(w => w != null && w.silahAktif);
            if (s != null && Alan<int>(s, "kalanMermi") > 0) { s.AtesEt(); atislar++; }
        }
        if (kare % 240 == 0) Cagir(GM, "WeaponsChanged", (kare / 240) % GM.Weapons.Length);
        if (kare % 400 == 0 && Kaynaklar.Al(Kaynaklar.Bomba) > 0) { Cagir(GM, "BombaAt"); bombalar++; }
        if (kare % 500 == 0) { GM.AttackHealtBar(0.05f); if (Kaynaklar.Al(Kaynaklar.Saglik) > 0) GM.HealHealtBar(0.1f); }
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying)
            {
                if (adim == 99)
                {
                    L("CIKIS sonrasi Play durdu (beklenen)");
                    Yaz();
                    EditorApplication.update -= Tick;
                    EditorApplication.Exit(0);
                }
                return;
            }
            kare++;
            if (kare == 1) Time.captureFramerate = 30;
            if (bekle > 0) { bekle--; return; }
            var menu = Object.FindObjectOfType<AnaMenu>();
            string sahne = SceneManager.GetActiveScene().name;
            switch (adim)
            {
                case 0:
                    if (kare < 20) return;
                    Kontrol(menu != null && !AudioListener.pause && Cursor.lockState == CursorLockMode.None, "ana menu: sesler acik, imlec serbest");
                    menu.HaritaSec("KarantinaSokagi");
                    Gecis(1);
                    break;
                case 1:
                    if (sahne != "KarantinaSokagi" || GM == null) return;
                    Gecis(2, 45);
                    break;
                case 2:
                    HaritaKontrolleri("KARANTINA SOKAGI");
                    DurbunBaslat();
                    Gecis(3, 3);
                    break;
                case 3:
                    Kontrol(sniper != null && !sniper.Scope.activeSelf, "durbun sag tus basili degilken kendiliginden kapandi (takili kalmiyor)");
                    Cagir(GM, "WeaponsChanged", 0);
                    Gecis(4);
                    break;
                case 4:
                    // mermi kutularinin dogmasini bekle (asamanin kutu araligi)
                    if (!MermiKutusuHazirla()) { if (kare - adimKare > 1500) { Kontrol(false, "mermi kutusu dogmadi"); Gecis(6); } return; }
                    Gecis(5, 4);
                    break;
                case 5:
                {
                    int idx = new[] { "Keles", "Pompali", "Magnum", "Sniper" }.ToList().IndexOf(kutuSilahi);
                    int sonra = Alan<int>(Silah(idx), "toplamMermi");
                    Kontrol(hedefKutu == null || !hedefKutu.activeInHierarchy, $"yuruyerek mermi kutusu alindi: {kutuSilahi} {mermiOnce} -> {sonra}");
                    Kontrol(sonra > mermiOnce, "mermi artti");
                    oyunBasi = Time.time;
                    Gecis(6);
                    break;
                }
                case 6:
                    // tam oyun: 5 dalga + boss, kazanma paneline kadar
                    if (!GM.WinPanel.activeSelf && !GM.GameOverPanel.activeSelf)
                    {
                        OyunSur();
                        if (kare % 900 == 0) L($"dalga {Alan<int>(GM, "currentStageIndex") + 1}, kalan {GM.EnemyCounter.text}, oldurulen {oldurulen}, cubuk {GM.HealtBar.fillAmount:F2}");
                        if (Time.time - oyunBasi > 1500f) { Kontrol(false, "oyun 1500 sn'de bitmedi"); Gecis(8); }
                        return;
                    }
                    L($"OYUN BITTI: kazandi={GM.WinPanel.activeSelf} oyun suresi {Time.time - oyunBasi:F0} sn, oldurulen {oldurulen}, atis {atislar}, bomba {bombalar}");
                    Kontrol(GM.WinPanel.activeSelf, "KAZANDIN paneli acildi");
                    Kontrol(KayitliDalga == 0, "kazaninca kayitli dalga 0 (TEKRAR OYNA bastan)");
                    GM.RestartGame();
                    Gecis(7, 5);
                    break;
                case 7:
                    if (sahne != "KarantinaSokagi" || GM == null || GM.WinPanel.activeSelf) return;
                    if (kare - adimKare < 20) return;
                    Kontrol(Alan<int>(GM, "currentStageIndex") == 0, "TEKRAR OYNA sonrasi 1. dalga (" + (Alan<int>(GM, "currentStageIndex") + 1) + ")");
                    Kontrol(Time.timeScale == 1f && !GameManager.isGamePaused && Cursor.lockState == CursorLockMode.Locked, "TEKRAR OYNA: zaman 1, duraklatma yok, imlec kilitli");
                    Gecis(8);
                    break;
                case 8:
                    Cagir(GM, "PauseGame");
                    GM.AnaMenuyeDon();
                    Gecis(9);
                    break;
                case 9:
                    if (sahne != "AnaMenu" || menu == null) return;
                    Kontrol(!AudioListener.pause && Cursor.lockState == CursorLockMode.None, "duraklatmadan ANA MENU: sesler acik, imlec serbest");
                    menu.HaritaSec("SampleScene");
                    Gecis(10);
                    break;
                case 10:
                    if (sahne != "SampleScene" || GM == null) return;
                    Gecis(11, 45);
                    break;
                case 11:
                    HaritaKontrolleri("SEHIR (SampleScene)");
                    var fener = Object.FindObjectOfType<ElFeneri>();
                    Kontrol(fener != null && fener.isik != null && !fener.isik.enabled, "SampleScene el feneri kuruldu, kapali basliyor");
                    DurbunBaslat();
                    Gecis(12, 3);
                    break;
                case 12:
                    Kontrol(sniper != null && !sniper.Scope.activeSelf, "SampleScene durbun takili kalmiyor");
                    Cagir(GM, "WeaponsChanged", 0);
                    oyunBasi = Time.time;
                    Gecis(13);
                    break;
                case 13:
                    if (!MermiKutusuHazirla()) { if (kare - adimKare > 1500) { Kontrol(false, "SampleScene mermi kutusu dogmadi"); Gecis(15); } return; }
                    Gecis(14, 4);
                    break;
                case 14:
                {
                    int idx = new[] { "Keles", "Pompali", "Magnum", "Sniper" }.ToList().IndexOf(kutuSilahi);
                    int sonra = Alan<int>(Silah(idx), "toplamMermi");
                    Kontrol((hedefKutu == null || !hedefKutu.activeInHierarchy) && sonra > mermiOnce, $"SampleScene yuruyerek mermi: {kutuSilahi} {mermiOnce} -> {sonra}");
                    oyunBasi = Time.time;
                    Gecis(15);
                    break;
                }
                case 15:
                    // sehirde 2 dalga oyna
                    if (Alan<int>(GM, "currentStageIndex") < 2 && !GM.GameOverPanel.activeSelf && Time.time - oyunBasi < 400f) { OyunSur(); return; }
                    L($"SampleScene: dalga {Alan<int>(GM, "currentStageIndex") + 1}'e gelindi, {Time.time - oyunBasi:F0} sn");
                    // kaybetme -> TEKRAR OYNA ayni dalgadan devam (tasarim) kontrolu
                    int dalga = Alan<int>(GM, "currentStageIndex");
                    GM.AttackHealtBar(2f);
                    Kontrol(GM.GameOverPanel.activeSelf && KayitliDalga == dalga, $"kaybedince GAME OVER, kayitli dalga {KayitliDalga + 1} (oldugu dalga)");
                    L("CIKIS");
                    adim = 99;
                    GM.ExitGame();
                    break;
            }
            if (kare > 200000) { L("ZAMAN ASIMI adim " + adim); Yaz(); EditorApplication.Exit(4); }
        }
        catch (Exception e)
        {
            L("TEST HATASI " + e);
            Yaz();
            EditorApplication.Exit(3);
        }
    }
}
