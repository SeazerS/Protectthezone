using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Cinemachine;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): butun oyun akisi + log toplama.
// menu -> Karantina (giris 8. sn atla) -> 1-2. dalga (bazi zombiler duvara) -> 3. dalgada kaybet -> TEKRAR OYNA
// -> 3-5. dalga + boss, duraklat/ayarlar -> zafer -> ANA MENU -> Sehir (giris tam) -> 1-2. dalga -> duraklat -> ANA MENU
// -> Sehir tekrar (giris hemen atla) -> 1. dalga -> cik.
// -akOut <klasor> [-akAdimlar 0,1,2...]
public static class AkisTest
{
    const BindingFlags Ozel = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
    const BindingFlags OzelS = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    static string cikti;
    static int kare, adimKare;
    static float adimZaman;
    static int adim;
    static string asama = "baslangic";
    static readonly StringBuilder sb = new StringBuilder();
    static readonly Dictionary<string, int> mesajSayisi = new Dictionary<string, int>();
    static readonly List<(string anahtar, string metin)> mesajlar = new List<(string, string)>();
    static int logSayisi;
    static readonly System.Random rnd = new System.Random(3);

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    static void L(string s)
    {
        sb.AppendLine($"[k{kare} t{Time.time:F1} {asama}] {s}");
    }

    static void Bulgu(string s) => L("!!! BULGU: " + s);

    static void Yaz()
    {
        try
        {
            var o = new StringBuilder();
            o.AppendLine(sb.ToString());
            o.AppendLine($"===== LOG MESAJLARI (duz log {logSayisi}) =====");
            foreach (var (anahtar, metin) in mesajlar)
                o.AppendLine($"--- x{mesajSayisi[anahtar]}  {metin}\n");
            File.WriteAllText(Path.Combine(cikti, "akis.txt"), o.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }

    static void LogGeldi(string m, string st, LogType tur)
    {
        if (tur == LogType.Log) { logSayisi++; return; }
        string ilk = (m ?? "").Split('\n')[0];
        string stIlk = (st ?? "").Split('\n').FirstOrDefault(l => l.Trim().Length > 0) ?? "";
        string anahtar = tur + "|" + ilk + "|" + stIlk;
        if (mesajSayisi.TryGetValue(anahtar, out int n)) { mesajSayisi[anahtar] = n + 1; return; }
        mesajSayisi[anahtar] = 1;
        string zaman = "";
        try { zaman = Time.time.ToString("F1", C); } catch { }
        mesajlar.Add((anahtar, $"[{tur}] ({asama}, k{kare}, t{zaman}) {m}\n{st}"));
    }

    // ------------------------------------------------------------ yansima
    static FieldInfo Alan(Type t, string ad)
    {
        while (t != null) { var f = t.GetField(ad, Ozel); if (f != null) return f; t = t.BaseType; }
        return null;
    }
    static object Al(object o, string ad) => Alan(o.GetType(), ad)?.GetValue(o);
    static void Ver(object o, string ad, object d) => Alan(o.GetType(), ad)?.SetValue(o, d);
    static object Cagir(object o, string ad, params object[] p)
    {
        var t = o.GetType();
        MethodInfo m = null;
        while (t != null && m == null) { m = t.GetMethod(ad, Ozel); t = t.BaseType; }
        if (m == null) throw new Exception("metot yok: " + ad);
        return m.Invoke(o, p);
    }
    static object SAl(Type t, string ad) => t.GetField(ad, OzelS)?.GetValue(null) ?? t.GetProperty(ad, OzelS)?.GetValue(null);

    // ------------------------------------------------------------ giris
    public static void Run()
    {
        cikti = Arg("-akOut") ?? "X:/akis";
        Directory.CreateDirectory(cikti);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        Application.logMessageReceived += LogGeldi;
        Debug.Log("AkisTest kanca denemesi");
        // 17.11: kopyanin ayri PlayerPrefs'i; ORTA, ek kural yok, Bolum 1 temizlenmis (Sehir acik)
        PlayerPrefs.SetInt("Zorluk", 1); PlayerPrefs.SetInt("ZorlukKurallar", 0);
        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_Kolay", 1); PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Sure_Kolay", 800);
        PlayerPrefs.SetInt("SehirKartiGoruldu", 1); PlayerPrefs.SetInt("Bolum2Duyuruldu", 1); PlayerPrefs.SetInt("RekorSurumu", 2);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene("Assets/Scenes/AnaMenu.unity", OpenSceneMode.Single);
        L("PlayerPrefs (once): " + OnemliPrefs());
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static string OnemliPrefs()
    {
        string[] a = { "Toplam_Oldurme", "Toplam_Zafer", "Rekor_KarantinaSokagi_Dalga", "Rekor_KarantinaSokagi_Sure", "Rekor_KarantinaSokagi_Zafer",
                       "Rekor_SampleScene_Dalga", "Rekor_SampleScene_Sure", "Rekor_SampleScene_Zafer", "YankiAnlatimi" };
        return string.Join(", ", a.Select(k => k + "=" + (PlayerPrefs.HasKey(k) ? PlayerPrefs.GetInt(k).ToString() : "-")));
    }

    static void Bitir(string neden)
    {
        L("BITTI: " + neden);
        L("PlayerPrefs (sonra): " + OnemliPrefs());
        Yaz();
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }

    static void Gec(int yeni, string ad)
    {
        adim = yeni;
        asama = ad;
        adimKare = kare;
        adimZaman = Time.realtimeSinceStartup;
        L(">>> ADIM " + ad);
        Yaz();
    }

    static int AdimKaresi => kare - adimKare;

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare % 300 == 0) Yaz();
            if (kare > 200000) { Bitir("kare siniri"); return; }
            Denetle();
            switch (adim)
            {
                case 0: Menu("KarantinaSokagi", 1, "K-giris"); break;
                case 1: Giris(8f, 2, "K-dalga12"); break;
                case 2: Oyna(sizdir: true, oldur: true, bitis: () => Asama() >= 2, sonraki: 3, ad: "K-kaybet"); break;
                case 3: Kaybet(4, "K-tekrar"); break;
                case 4: Tekrar(5, "K-dalga345"); break;
                case 5: Oyna(sizdir: false, oldur: true, bitis: () => Bitti(true), sonraki: 6, ad: "K-zafer", duraklatmaDene: true); break;
                case 6: Zafer(7, "menu2"); break;
                case 7: Menu("SampleScene", 8, "S-giris"); break;
                case 8: Giris(-1f, 9, "S-dalga12"); break;
                case 9: Oyna(sizdir: true, oldur: true, bitis: () => Asama() >= 2, sonraki: 10, ad: "S-menuye"); break;
                case 10: DuraklatMenu(11, "menu3"); break;
                case 11: Menu("SampleScene", 12, "S2-giris"); break;
                case 12: Giris(1.2f, 13, "S2-dalga1"); break;
                case 13: Oyna(sizdir: false, oldur: true, bitis: () => Asama() >= 1, sonraki: 14, ad: "son"); break;
                default: Bitir("tamam"); break;
            }
        }
        catch (Exception e)
        {
            L("TEST HATASI " + e);
            Bitir("test hatasi");
        }
    }

    static GameManager Gm => GameManager.Instance;
    static int Asama() => Gm != null ? (int)Al(Gm, "currentStageIndex") : -1;

    // 09.11: oyun sonu artık çalışma anında kurulan BitisPaneli (eski paneller kapalı kalır)
    static BitisPaneli BitisKarti => Object.FindObjectOfType<BitisPaneli>();
    static bool Bitti(bool kazandi)
    {
        var gm = Gm;
        if (gm == null || BitisKarti == null || !(bool)Al(gm, "oyunBittiMi")) return false;
        return kazandi != (bool)Al(gm, "kaybedildi");
    }

    static bool KartDugmesi(string yazi)
    {
        var k = BitisKarti;
        var b = k != null ? k.GetComponentsInChildren<Button>(true).FirstOrDefault(x => x.name.Contains(yazi)) : null;
        if (b == null) return false;
        L($"kart dugmesi: {b.name} (etkilesim {b.interactable})");
        b.onClick.Invoke();
        return true;
    }

    static string KartYazilari()
    {
        var k = BitisKarti;
        return k == null ? "-" : string.Join(" | ", k.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true).Select(t => t.name + "=" + System.Text.RegularExpressions.Regex.Replace(t.text, "<[^>]+>", "")));
    }

    // ------------------------------------------------------------ menu
    static int menuAlt;
    static void Menu(string harita, int sonraki, string ad)
    {
        if (AdimKaresi > 100) { MenuYuklendiMi(harita, sonraki, ad); if (adim == sonraki) return; }
        var m = Object.FindObjectOfType<AnaMenu>();
        if (m == null)
        {
            if (AdimKaresi > 3000) { Bulgu("ana menu / harita yuklenmedi"); Bitir("menu yok"); }
            return;
        }
        if (AdimKaresi == 5)
        {
            L($"menu: timeScale {Time.timeScale} paused {GameManager.isGamePaused} AudioListener.pause {AudioListener.pause} Dusman.Hepsi {Dusman.Hepsi.Count} " +
              $"DontDestroy {DontDestroySayisi()} yazi '{(m.enIyiYazi != null ? m.enIyiYazi.text : "-")}'");
            if (Time.timeScale != 1f) Bulgu("menude timeScale " + Time.timeScale);
            if (GameManager.isGamePaused) Bulgu("menude isGamePaused true");
            if (AudioListener.pause) Bulgu("menude AudioListener.pause true");
        }
        if (AdimKaresi == 20) m.Oyna();
        if (AdimKaresi == 30) m.Geri();
        if (AdimKaresi == 40) m.NasilOynanir();
        if (AdimKaresi == 55) m.Geri();
        if (AdimKaresi == 65) m.Ayarlar();
        if (AdimKaresi == 80) m.Geri();
        if (AdimKaresi == 82) m.Sicil();
        if (AdimKaresi == 86) m.Geri();
        if (AdimKaresi == 90) { m.Oyna(); }
        if (AdimKaresi == 100)
        {
            // haritaya kartin kendi dugmesiyle gir (baglanti da denensin)
            Button dugme = null;
            foreach (var b in m.haritaPanel.GetComponentsInChildren<Button>(true))
                for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                    if (b.onClick.GetPersistentMethodName(i) == "HaritaSec" && Kart(b) == harita) dugme = b;
            if (dugme != null) { L("kart dugmesi: " + dugme.name); dugme.onClick.Invoke(); }
            else { Bulgu("harita karti dugmesi bulunamadi: " + harita); m.HaritaSec(harita); }
        }
        if (AdimKaresi > 100 && AdimKaresi % 60 == 0)
            L($"yukleniyor: {Al(m, "yukleniyor")} panel {(m.yuklemePanel != null && m.yuklemePanel.activeSelf)} yazi '{(m.yuklemeYazi != null ? m.yuklemeYazi.text : "-")}' dolgu {(m.yuklemeDolgu != null ? m.yuklemeDolgu.fillAmount : -1f):F2}");
        if (AdimKaresi == 400)
        {
            // batch modda async yukleme ilerlemiyorsa dogrudan yukle (oyunda menu async yukluyor)
            L("async yukleme 300 karede bitmedi -> SceneManager.LoadScene");
            SceneManager.LoadScene(harita);
        }
        if (AdimKaresi > 3000) { Bulgu("harita yuklenmedi " + harita); Bitir("yukleme"); }
    }

    static void MenuYuklendiMi(string harita, int sonraki, string ad)
    {
        if (Gm != null && SceneManager.GetActiveScene().name == harita)
        {
            menuAlt = 0;
            hazir = false;
            Gec(sonraki, ad);
        }
    }

    static string Kart(Button b)
    {
        // kalici olay arguman: sahne adi
        try
        {
            var olay = b.onClick;
            var calls = typeof(UnityEngine.Events.UnityEventBase).GetField("m_PersistentCalls", Ozel).GetValue(olay);
            var liste = (System.Collections.IList)calls.GetType().GetField("m_Calls", Ozel).GetValue(calls);
            foreach (var c in liste)
            {
                var args = c.GetType().GetField("m_Arguments", Ozel).GetValue(c);
                var s = (string)args.GetType().GetField("m_StringArgument", Ozel).GetValue(args);
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        catch { }
        return "";
    }

    static int DontDestroySayisi()
    {
        try
        {
            var g = new GameObject("dd_olcum");
            Object.DontDestroyOnLoad(g);
            int n = g.scene.rootCount - 1;
            string adlar = string.Join(",", g.scene.GetRootGameObjects().Where(x => x != g).Select(x => x.name));
            Object.DestroyImmediate(g);
            ddAdlar = adlar;
            return n;
        }
        catch { return -1; }
    }
    static string ddAdlar = "";

    // ------------------------------------------------------------ giris
    static float eskiSaat = -2f;
    static bool girisGoruldu;
    static void Giris(float atla, int sonraki, string ad)
    {
        var gs = Object.FindObjectOfType<GirisSahnesi>();
        if (AdimKaresi == 2) { girisGoruldu = false; eskiSaat = -2f; }
        if (gs != null && GirisSahnesi.Oynuyor)
        {
            girisGoruldu = true;
            float z = gs.Zaman;
            if (eskiSaat < -1f) eskiSaat = (float)Al(gs, "eskiSaat");
            if (atla >= 0f && z >= atla && !(bool)Al(gs, "atlandi"))
            {
                Ver(gs, "atlandi", true);
                Ver(gs, "atlaZamani", z);
                L($"giris atlandi z={z:F1}");
            }
            if (!GameManager.isGamePaused) Bulgu("giris oynarken isGamePaused false");
            if (AdimKaresi > 30 * 60) { Bulgu("giris 60 sn'de bitmedi"); }
            return;
        }
        if (AdimKaresi < 3) return;
        if (!girisGoruldu && AdimKaresi < 20) return;
        if (!girisGoruldu) L("giris oynamadi (beklenen mi?)");
        // devirden bir sure sonra her sey geri verildi mi
        if (devirKare < 0) { devirKare = kare; L($"devir: giris suresi {GirisSahnesi.Sure:F1}"); }
        if (kare - devirKare == 45)
        {
            DevirDenetle();
            devirKare = -1;
            Gec(sonraki, ad);
        }
    }
    static int devirKare = -1;

    static void DevirDenetle()
    {
        var gm = Gm;
        L($"devir+1.5sn: timeScale {Time.timeScale} paused {GameManager.isGamePaused} Oynuyor {GirisSahnesi.Oynuyor} dalga {Asama() + 1}");
        if (GameManager.isGamePaused) Bulgu("giristen sonra isGamePaused true");
        if (Time.timeScale != 1f) Bulgu("giristen sonra timeScale " + Time.timeScale);
        var brain = Object.FindObjectOfType<CinemachineBrain>();
        if (brain != null && !brain.enabled) Bulgu("giristen sonra CinemachineBrain kapali");
        foreach (var cg in Object.FindObjectsOfType<CanvasGroup>())
            if (cg.alpha < 0.01f && cg.GetComponent<Canvas>() != null && cg.GetComponent<Canvas>().isRootCanvas)
                L($"  kok tuval alfa 0: {Yol(cg.transform)}");
        int aktor = Object.FindObjectsOfType<GirisAktor>().Length;
        if (aktor > 0) Bulgu("giristen sonra GirisAktor kaldi: " + aktor);
        var kalan = Object.FindObjectsOfType<Transform>().Where(t => t.parent == null && (t.name.StartsWith("Giris") || t.name.Contains("GirisYagmur"))).Select(t => t.name).ToList();
        if (kalan.Count > 0) L("  giristen kalan kok nesneler: " + string.Join(", ", kalan));
        foreach (var ps in Object.FindObjectsOfType<ParticleSystem>())
            if (ps.isPlaying && ps.name.Contains("Yagmur")) Bulgu("giristen sonra yagmur caliyor: " + Yol(ps.transform));
        foreach (var s in Object.FindObjectsOfType<SokakLambasi>())
            if (Mathf.Abs(s.disCarpan - 1f) > 0.001f) { Bulgu($"lamba disCarpan {s.disCarpan} : {Yol(s.transform)}"); break; }
        if (gm != null && gm.gunSistemi != null) L($"  saat {gm.gunSistemi.Saat:F2} (girisin sakladigi {eskiSaat:F2})");
        // gun 2 dk: 1.5 sn = 0.3 saat ilerler
        if (gm != null && gm.gunSistemi != null && eskiSaat >= 0f && Mathf.Abs(gm.gunSistemi.Saat - eskiSaat) > 0.6f) Bulgu($"saat geri verilmedi: {gm.gunSistemi.Saat:F2} != {eskiSaat:F2}");
        var girdi = Object.FindObjectOfType<StarterAssets.StarterAssetsInputs>();
        if (girdi != null && girdi.jump) Bulgu("devirden sonra jump girdisi true kaldi");
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        if (fpc != null && !fpc.enabled) Bulgu("FirstPersonController kapali");
        if (gm != null)
        {
            int gorunen = gm.Weapons.Count(w => w.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled));
            L($"  gorunur silah {gorunen}, secili {SeciliSilah()}");
            if (gorunen != 1) Bulgu("giristen sonra gorunur silah sayisi " + gorunen);
        }
    }

    static string Yol(Transform t) => t.parent == null ? t.name : Yol(t.parent) + "/" + t.name;
    static int SeciliSilah() { var gm = Gm; for (int i = 0; i < gm.Weapons.Length; i++) if (gm.Weapons[i].GetComponent<SilahTemel>().silahAktif) return i; return -1; }

    // ------------------------------------------------------------ oyun botu
    class Z { public float dogum; public bool sizinti; public string tur; public bool oldu; public float duvarSaldiri = -1f; }
    static readonly Dictionary<Dusman, Z> zler = new Dictionary<Dusman, Z>();
    static int zSayac, oldurulen, duvaraUlasan;
    static bool hazir;
    static float sonrakiAtis, sonDegisim, sonKutu, sonBomba, dolumBas = -1f;
    static int silah;
    static int duraklatmaAdimi = -1, duraklatmaKare;
    static bool duraklatmaYapildi, bossDuraklatma, bossDuraklatmaKontrol;
    static int sonAsama = -1;
    static float dalgaBas;

    static void Hazirla()
    {
        var gm = Gm;
        hazir = true;
        zler.Clear();
        zSayac = oldurulen = duvaraUlasan = 0;
        sonrakiAtis = sonDegisim = sonKutu = sonBomba = 0f;
        dolumBas = -1f;
        duraklatmaAdimi = -1; duraklatmaYapildi = false;
        sonAsama = -1;
        foreach (var w in gm.Weapons) foreach (var an in w.GetComponentsInChildren<Animator>(true)) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        silah = Mathf.Max(0, SeciliSilah());
        L($"oyun hazir: sahne {SceneManager.GetActiveScene().name} dalga {Asama() + 1} mermi {string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi))} " +
          $"kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)} bar {gm.HealtBar.fillAmount:F2} Dusman.Hepsi {Dusman.Hepsi.Count} yanki {Object.FindObjectsOfType<Yanki>().Length} DontDestroy {DontDestroySayisi()} [{ddAdlar}]");
    }

    static void Oyna(bool sizdir, bool oldur, Func<bool> bitis, int sonraki, string ad, bool duraklatmaDene = false)
    {
        var gm = Gm;
        if (gm == null) return;
        if (!hazir) Hazirla();
        if (bitis()) { DalgaOzeti(); hazir = false; Gec(sonraki, ad); return; }
        if (Bitti(false) && adim != 3) { Bulgu("beklenmedik oyun sonu (kaybedildi) " + asama); DalgaOzeti(); Bitir("beklenmedik kayip"); return; }
        if (AdimKaresi > 30 * 60 * 25) { Bulgu("adim 25 dk'da bitmedi: " + asama); Bitir("zaman asimi"); return; }

        int a = Asama();
        if (a != sonAsama)
        {
            if (sonAsama >= 0) DalgaOzeti();
            sonAsama = a; dalgaBas = Time.time;
            var sd = gm.Stages[a];
            var ilkel = SceneManager.GetActiveScene().GetRootGameObjects().Where(g => g.name == "Sphere" || g.name == "Capsule" || g.name == "Cube").Select(g => g.name + g.transform.position.ToString("F1")).ToList();
            L($"== DALGA {a + 1} basladi: toplam {sd.ToplamZombi} boss {(sd.bossPrefab != null)} bar {gm.HealtBar.fillAmount:F2} yanki {string.Join(",", Object.FindObjectsOfType<Yanki>().Select(y => y.name))}" +
              (ilkel.Count > 0 ? " ORTADA KALAN ILKEL: " + string.Join(" ", ilkel) : ""));
        }
        if (AdimKaresi == 300)
        {
            var girisKalan = SceneManager.GetActiveScene().GetRootGameObjects().Where(g => g.name.StartsWith("Giris")).Select(g => g.name).ToList();
            if (girisKalan.Count > 0) Bulgu("giristen 10 sn sonra hala: " + string.Join(", ", girisKalan));
            if (Object.FindObjectsOfType<AudioSource>().Any(s => s.isPlaying && s.clip != null && s.clip.name.StartsWith("giris"))) Bulgu("giris muzigi 10 sn sonra caliyor");
        }

        if (duraklatmaDene && !duraklatmaYapildi && Time.time - dalgaBas > 12f && !BombaAtici.Mesgul) { Duraklatma(); return; }
        // boss sahnedeyken bir duraklatma daha: boss bari panelin ustune cikmasin
        if (duraklatmaDene && duraklatmaYapildi && !bossDuraklatma && Object.FindObjectOfType<BossZombi>() != null && !BombaAtici.Mesgul)
        {
            bossDuraklatma = true; duraklatmaYapildi = false; bossDuraklatmaKontrol = true; Duraklatma(); return;
        }
        if (duraklatmaAdimi >= 0) { Duraklatma(); return; }
        if (GameManager.isGamePaused || GirisSahnesi.Oynuyor) return;

        foreach (var d in Dusman.Hepsi.ToList())
        {
            if (d == null || zler.ContainsKey(d)) continue;
            var z = new Z { dogum = Time.time, tur = d.name.Replace("(Clone)", ""), sizinti = sizdir && (++zSayac % 4 == 0) };
            zler[d] = z;
            Dusman dd = d;
            d.Oldu += () =>
            {
                if (z.oldu) Bulgu("Oldu iki kez: " + z.tur);
                z.oldu = true;
                if (dd.SaldiriyorMu || (bool)Al(dd, "vuruyor")) duvaraUlasan++; else oldurulen++;
            };
        }

        float t = Time.time;
        var gm2 = gm;
        if (gm2.HealtBar.fillAmount < 0.55f && gm2.OnarimKiti > 0 && gm2.OnarimKitiKullan()) { foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null) sn.Onar(0.3f); L($"onarim kiti: bar -> {gm2.HealtBar.fillAmount:F2}"); }

        if (t - sonKutu > 4f) { sonKutu = t; KutulariTopla(); }

        if (BombaAtici.Mesgul) return;
        if (!oldur) return;

        var canli = zler.Where(kv => kv.Key != null && !kv.Key.OlduMu).ToList();
        foreach (var kv in canli)
        {
            var d = kv.Key; var z = kv.Value;
            bool boss = d.GetComponent<BossZombi>() != null;
            // 04.11'den beri savunmaya varan zombi ölmüyor, vurmaya devam ediyor: sızdırılan 5 sn vurduktan sonra indirilir
            if (z.sizinti && !boss)
            {
                if (d.VuruyorMu && z.duvarSaldiri < 0f) z.duvarSaldiri = t;
                if (z.duvarSaldiri > 0f && t - z.duvarSaldiri > 5f) d.EnemyHeal(1e6f);
                continue;
            }
            if (boss)
            {
                if (d.SaldiriyorMu && z.duvarSaldiri < 0f) { z.duvarSaldiri = t; L("boss duvarda vuruyor"); }
                if ((z.duvarSaldiri > 0f && t - z.duvarSaldiri > 8f) || t - z.dogum > 150f) { d.EnemyHeal(1e7f); L("boss olduruldu (zorla)"); }
                continue;
            }
            if (t - z.dogum > 9f) d.EnemyHeal(1e6f);
        }

        // silah: degistir, ates et, sarjor
        if (t - sonDegisim > 8f) { sonDegisim = t; silah = (silah + 1) % gm.Weapons.Length; Cagir(gm, "WeaponsChanged", silah); return; }
        var s = gm.Weapons[silah].GetComponent<SilahTemel>();
        int kalan = (int)Al(s, "kalanMermi");
        if (!s.atesEdebilirMi)
        {
            if (dolumBas < 0f) dolumBas = t;
            if (t - dolumBas > 7f)
            {
                var an = s.Animatorum; var st = an.GetCurrentAnimatorStateInfo(0);
                Bulgu($"sarjor 7 sn'de bitmedi {s.GetType().Name}: MermiDegistirme={st.IsName("MermiDegistirme")} norm {st.normalizedTime:F2} kalan {kalan} yedek {s.YedekMermi}");
                s.atesEdebilirMi = true; dolumBas = -1f;
            }
            return;
        }
        dolumBas = -1f;
        if (kalan <= 0) { if (s.YedekMermi > 0) Cagir(s, "SarjorDegistirBaslat"); return; }

        if (t - sonBomba > 20f && Kaynaklar.Al(Kaynaklar.Bomba) > 0)
        {
            var hedefB = canli.Select(kv => kv.Key).Where(d => d != null && !d.OlduMu).OrderBy(d => Vector3.Distance(d.transform.position, gm.benimCam.transform.position)).FirstOrDefault(d => Vector3.Distance(d.transform.position, gm.benimCam.transform.position) > 8f);
            if (hedefB != null)
            {
                sonBomba = t;
                Bak(hedefB.transform.position + Vector3.up * 6f);
                int once = Kaynaklar.Al(Kaynaklar.Bomba);
                Cagir(BombaAtici.Instance, "Baslat");
                L($"bomba atildi ({once} -> {Kaynaklar.Al(Kaynaklar.Bomba)})");
                return;
            }
        }

        if (t < sonrakiAtis) return;
        var hedef = canli.Select(kv => kv.Key).Where(d => d != null && !d.OlduMu && !zler[d].sizinti).OrderBy(d => Vector3.Distance(d.transform.position, gm.benimCam.transform.position)).FirstOrDefault();
        if (hedef == null) return;
        Vector3 nokta = hedef.GovdeSiniri.center;
        if (rnd.NextDouble() < 0.2) nokta.y = hedef.GovdeSiniri.max.y - 0.12f;
        Bak(nokta);
        s.AtesEt();
        Cagir(s, "AtesSonrasi");
        Cagir(s, "GeriTep");
        sonrakiAtis = t + Mathf.Max(0.1f, s.dısarıdaAtesSıklıgı);
    }

    static void Bak(Vector3 nokta)
    {
        var gm = Gm;
        var fpc = Object.FindObjectOfType<FirstPersonController>();
        Camera cam = gm.benimCam;
        Vector3 dir = (nokta - cam.transform.position).normalized;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
        fpc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Ver(fpc, "_cinemachineTargetPitch", pitch);
        Ver(fpc, "_rotationVelocity", 0f);
        cam.transform.rotation = Quaternion.LookRotation(dir);
    }

    static void KutulariTopla()
    {
        var gm = Gm;
        var s = gm.Weapons[Mathf.Max(0, SeciliSilah())].GetComponent<SilahTemel>();
        foreach (var k in Object.FindObjectsOfType<MermiKutusu>())
        {
            var c = k.GetComponentInChildren<Collider>();
            if (c != null && k.gameObject.activeInHierarchy) { s.KutuTemasi(c); L("mermi kutusu alindi"); return; }
        }
        foreach (var c in Object.FindObjectsOfType<Collider>())
        {
            if (!c.gameObject.activeInHierarchy) continue;
            if (c.CompareTag("Saglık") || (c.GetComponentInParent<Health>() != null && c.GetComponentInParent<Health>().gameObject != c.gameObject && c.GetComponentInParent<MermiKutusu>() == null))
            {
                if (c.GetComponentInParent<Health>() == gm.HealthBox && c.gameObject == gm.HealthBox.gameObject) continue;
                int once = Kaynaklar.Al(Kaynaklar.Saglik);
                s.KutuTemasi(c);
                L($"saglik kutusu: {once} -> {Kaynaklar.Al(Kaynaklar.Saglik)} ({Yol(c.transform)})");
                return;
            }
            if (c.CompareTag("Granate") && c.GetComponentInParent<Granate>() == null)
            {
                int once = Kaynaklar.Al(Kaynaklar.Bomba);
                s.KutuTemasi(c);
                L($"bomba kutusu: {once} -> {Kaynaklar.Al(Kaynaklar.Bomba)} ({Yol(c.transform)})");
                return;
            }
        }
    }

    static void Duraklatma()
    {
        var gm = Gm;
        if (duraklatmaAdimi < 0) { duraklatmaAdimi = 0; duraklatmaKare = kare; Cagir(gm, "PauseGame"); L("duraklatildi"); return; }
        int k = kare - duraklatmaKare;
        if (duraklatmaAdimi == 0 && k >= 20)
        {
            if (Time.timeScale != 0f || !GameManager.isGamePaused || !gm.PausePanel.activeSelf) Bulgu($"duraklatma: timeScale {Time.timeScale} paused {GameManager.isGamePaused} panel {gm.PausePanel.activeSelf}");
            if (bossDuraklatmaKontrol)
            {
                var bossBari = Object.FindObjectsOfType<Transform>(true).FirstOrDefault(t => t.name == "BossBari");
                L($"boss duraklatmasi: BossBari {(bossBari != null ? bossBari.gameObject.activeSelf.ToString() : "yok")}");
                if (bossBari != null && bossBari.gameObject.activeSelf) Bulgu("duraklatmada boss bari acik");
            }
            // ayarlar paneli: duraklatma panelindeki dugmeyle
            if (!DugmeyeBas(gm.PausePanel, "Settings")) gm.Settings();
            duraklatmaAdimi = 1; duraklatmaKare = kare;
            return;
        }
        if (duraklatmaAdimi == 1 && k >= 20)
        {
            if (!gm.SettingsPanel.activeSelf) Bulgu("ayarlar paneli acilmadi");
            Cagir(gm, "AyarlariKapat");
            duraklatmaAdimi = 2; duraklatmaKare = kare;
            return;
        }
        if (duraklatmaAdimi == 2 && k >= 20)
        {
            L($"ayarlar kapandi: pause panel {gm.PausePanel.activeSelf} paused {GameManager.isGamePaused} timeScale {Time.timeScale}");
            if (!DugmeyeBas(gm.PausePanel, "ResumePanel")) { Bulgu("duraklatma panelinde DEVAM dugmesi yok"); gm.ResumePanel(); }
            duraklatmaAdimi = 3; duraklatmaKare = kare;
            return;
        }
        if (duraklatmaAdimi == 3 && k >= 10)
        {
            L($"devam: timeScale {Time.timeScale} paused {GameManager.isGamePaused} AudioListener.pause {AudioListener.pause}");
            if (bossDuraklatmaKontrol)
            {
                bossDuraklatmaKontrol = false;
                var bossBari = Object.FindObjectsOfType<Transform>(true).FirstOrDefault(t => t.name == "BossBari");
                L($"devamda BossBari {(bossBari != null ? bossBari.gameObject.activeSelf.ToString() : "yok")}");
                if (bossBari != null && !bossBari.gameObject.activeSelf && Object.FindObjectOfType<BossZombi>() != null) Bulgu("devamdan sonra boss bari geri gelmedi");
            }
            if (Time.timeScale != 1f || GameManager.isGamePaused || AudioListener.pause) Bulgu($"devamdan sonra timeScale {Time.timeScale} paused {GameManager.isGamePaused} ses {AudioListener.pause}");
            duraklatmaAdimi = -1; duraklatmaYapildi = true;
        }
    }

    static bool DugmeyeBas(GameObject panel, string metot)
    {
        foreach (var b in panel.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == metot)
                {
                    L($"dugme: {Yol(b.transform)} -> {metot} (etkilesim {b.interactable}, aktif {b.gameObject.activeInHierarchy})");
                    b.onClick.Invoke();
                    return true;
                }
        return false;
    }

    static string Dugmeler(GameObject panel)
    {
        var l = new List<string>();
        foreach (var b in panel.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                l.Add(b.name + "->" + b.onClick.GetPersistentMethodName(i));
        return string.Join(", ", l);
    }

    static void DalgaOzeti()
    {
        var gm = Gm;
        L($"-- ozet: dalga {Asama() + 1} kayitli zombi {zler.Count} oldurulen {oldurulen} duvara {duvaraUlasan} kalan(sayac) {Al(gm, "remainingEnemy")} canli {Dusman.Hepsi.Count(d => d != null && !d.OlduMu)} bar {gm.HealtBar.fillAmount:F2} " +
          $"mermi {string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi + "+" + Al(w.GetComponent<SilahTemel>(), "kalanMermi")))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)} " +
          $"toplamOldurme {Al(gm, "toplamOldurme")} Toplam_Oldurme {PlayerPrefs.GetInt("Toplam_Oldurme")} yanki {Object.FindObjectsOfType<Yanki>().Length}");
    }

    // ------------------------------------------------------------ kaybet / tekrar / zafer / menu
    static int kaybetAlt;
    static void Kaybet(int sonraki, string ad)
    {
        var gm = Gm;
        if (gm == null) return;
        if (!Bitti(false))
        {
            if (AdimKaresi % 300 == 1) L($"kaybetmeyi bekliyor: bar {gm.HealtBar.fillAmount:F2} canli {Dusman.Hepsi.Count(d => !d.OlduMu)}");
            // zombileri birak, kit kullanma
            if (AdimKaresi > 30 * 60 * 10) { Bulgu("10 dk'da kaybedilmedi"); Bitir("kaybedilemedi"); }
            return;
        }
        if (kaybetAlt == 0)
        {
            kaybetAlt = 1; adimKare = kare;
            L($"OYUN SONU: timeScale {Time.timeScale} paused {GameManager.isGamePaused} imlec {Cursor.lockState}/{Cursor.visible} savedStageIndex {SAl(typeof(GameManager), "savedStageIndex")} eski panel {gm.GameOverPanel.activeSelf}");
            L("  kart: " + KartYazilari());
            if (Time.timeScale != 0f) Bulgu("oyun sonu timeScale " + Time.timeScale);
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible) Bulgu("oyun sonunda imlec serbest degil");
            return;
        }
        if (AdimKaresi == 40)
        {
            kaybetAlt = 0;
            oncekiGm = gm;
            if (!KartDugmesi("TEKRAR")) { Bulgu("oyun sonu kartinda TEKRAR OYNA yok"); gm.RestartGame(); }
            hazir = false;
            Gec(sonraki, ad);
        }
    }

    static GameManager oncekiGm;
    static void Tekrar(int sonraki, string ad)
    {
        var gm = Gm;
        if (gm == null || gm == oncekiGm) { if (AdimKaresi > 900) { Bulgu("TEKRAR OYNA sahneyi yeniden yuklemedi"); Bitir("tekrar"); } return; }
        if (AdimKaresi < 60) return;
        L($"tekrar sonrasi: dalga {Asama() + 1} giris {GirisSahnesi.Oynuyor} timeScale {Time.timeScale} paused {GameManager.isGamePaused} mermi {string.Join("/", gm.Weapons.Select(w => w.GetComponent<SilahTemel>().YedekMermi))} kit {Kaynaklar.Al(Kaynaklar.Saglik)} bomba {Kaynaklar.Al(Kaynaklar.Bomba)} bar {gm.HealtBar.fillAmount:F2}");
        if (GirisSahnesi.Oynuyor) Bulgu("TEKRAR OYNA'da giris oynuyor");
        hazir = false;
        Gec(sonraki, ad);
    }

    static void Zafer(int sonraki, string ad)
    {
        var gm = Gm;
        if (AdimKaresi == 1)
        {
            L($"ZAFER: timeScale {Time.timeScale} paused {GameManager.isGamePaused} imlec {Cursor.lockState}/{Cursor.visible} savedStageIndex {SAl(typeof(GameManager), "savedStageIndex")} yanki {Object.FindObjectsOfType<Yanki>().Length} kopan parca {Object.FindObjectsOfType<KopanParca>().Length}");
            L("  kart: " + KartYazilari());
        }
        if (AdimKaresi == 40)
        {
            if (!KartDugmesi("ANA MEN")) { Bulgu("zafer kartinda ANA MENU yok"); gm.AnaMenuyeDon(); }
            Gec(sonraki, ad);
        }
    }

    static void DuraklatMenu(int sonraki, string ad)
    {
        var gm = Gm;
        if (AdimKaresi == 1) { Cagir(gm, "PauseGame"); L($"duraklatma dugmeleri [{Dugmeler(gm.PausePanel)}]"); }
        if (AdimKaresi == 20)
        {
            if (!DugmeyeBas(gm.PausePanel, "AnaMenuyeDon")) { Bulgu("duraklatma panelinde ANA MENU yok"); gm.AnaMenuyeDon(); }
            Gec(sonraki, ad);
        }
    }

    // ------------------------------------------------------------ her kare denetim
    static int yavasKare, durdurulmusKare;
    static float sonCanliVar;
    static void Denetle()
    {
        var gm = Gm;
        if (gm == null) return;
        bool panel = gm.PausePanel.activeSelf || gm.SettingsPanel.activeSelf || gm.GameOverPanel.activeSelf || gm.WinPanel.activeSelf || BitisKarti != null;
        if (!GameManager.isGamePaused && Time.timeScale < 0.99f) { if (++yavasKare == 150) Bulgu($"timeScale {Time.timeScale} 5 sn'dir 1 degil (duraklatma yok)"); }
        else yavasKare = 0;
        if (GameManager.isGamePaused && !panel && !GirisSahnesi.Oynuyor) { if (++durdurulmusKare == 60) Bulgu("isGamePaused true ama panel / giris yok"); }
        else durdurulmusKare = 0;

        // dalga takildi mi: sayacta zombi var ama sahnede yok, dogacak da yok
        if (!GirisSahnesi.Oynuyor && !panel)
        {
            int canli = Dusman.Hepsi.Count(d => d != null && !d.OlduMu);
            int dogacak = (int)Al(gm, "enemyNumber");
            bool boss = (bool)Al(gm, "bossBekliyor");
            int kalan = (int)Al(gm, "remainingEnemy");
            if (canli > 0 || dogacak > 0 || boss || kalan <= 0) sonCanliVar = Time.time;
            else if (Time.time - sonCanliVar > 20f) { Bulgu($"dalga takildi: sayac {kalan} canli 0 dogacak 0"); sonCanliVar = Time.time; }
            if (kalan < 0) Bulgu("remainingEnemy negatif " + kalan);
        }
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null) continue;
            Vector3 p = d.transform.position;
            if (float.IsNaN(p.x) || float.IsNaN(p.y)) { Bulgu("zombi konumu NaN " + d.name); break; }
            if (p.y < -30f && !d.OlduMu) { Bulgu($"zombi dustu {d.name} {p}"); d.EnemyHeal(1e6f); break; }
        }
    }
}
