using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using StarterAssets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 12.12 oyuncu nefesi (OyuncuNefesi + NefesModeli) calisma kapilari N0-N32 (A_NEFES 9.2).
// Balta incelemesinde nefes kendi zaman cizelgesini surmez: SilahInceleme.NefesIstekOlayi (Al / Tut / Ver / Birak) izlenir; N18 ve N19 buna gore.
// Sesler dinlenmez (SES DINLENMEDI): her olcum NefesOlayi kayitlari, OyuncuNefesi statikleri ve kaynaklara her kare yazilan volume ile.
// Kosu seridi Sehir kuzey caddesi (19, 26..62; ucunda basa isinlanir), KosuVarilTest / HareketHisTest ile ayni.
// -ntOut <klasor> [-ntN17 <n17_girdi.csv + n17_beklenen.csv klasoru>]. Ciktilar: sonuc.txt, olcum.csv (her kare), olaylar.csv, istekler.csv
public static class NefesTest
{
    static string cikti;
    static int kare, hata, bekle, oturum, senaryo, gunlukHata, cakismaToplam;
    static bool bitti, kosuAlani, beklemeOk;
    static string sahne = "kurulum";
    static float oturumBas;
    static readonly StringBuilder sb = new StringBuilder();
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    const float KS = 1f / 30f;
    static GameManager gm;
    static FirstPersonController fpc;
    static StarterAssetsInputs girdi;
    static readonly Stack<IEnumerator> yigin = new Stack<IEnumerator>();
    static readonly List<(string ad, Func<IEnumerator> f)> senaryolar = new List<(string, Func<IEnumerator>)>();

    // testin degistirdigi ayarlar: bitiste hepsi geri yuklenir
    static float eskiCarpan = 1f, eskiSiddet = -1f, eskiSabit = -1f, eskiGecikme = 0.8f;
    static int eskiTohum = -1, eskiSniper = -1, eskiYakin = -1, eskiKoreografi = 2;
    static bool eskiKapali, eskiPisirme = true, eskiKis, pisirmeDegisti, gecikmeDegisti, kisDegisti;

    static string Arg(string ad) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, ad); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{F(Time.time, "F2")}] {s}"); if (cikti != null) File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static string F(float v, string f = "F3") => float.IsNaN(v) ? "NaN" : float.IsInfinity(v) ? "sonsuz" : v.ToString(f, IC);
    static string F(double v, string f = "F3") => double.IsNaN(v) ? "NaN" : v.ToString(f, IC);
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    // ozelligin arka alanini yazar (private set); statik icin o = null
    static void Arka(Type t, object o, string ad, object v)
    {
        var fi = t.GetField("<" + ad + ">k__BackingField", o == null ? SO : O);
        if (fi != null) { fi.SetValue(o, v); return; }
        var p = t.GetProperty(ad, o == null ? SO : O);
        var sm = p != null ? p.GetSetMethod(true) : null;
        if (sm != null) sm.Invoke(o, new[] { v });
        else L("UYARI: yazilamadi " + t.Name + "." + ad);
    }

    // ------------------------------------------------------------------ kayitlar
    class Orn
    {
        public int kare, oturum, adim, verme, kayma, cakisma, kesme, puf = -1, parcacik = -1;
        public string sahne;
        public float zaman, ts, D, I, B, M, E, A, G, Gen, Kaz, saat, camY, camX, silY, incT = -1f, hud = -1f, kosuAg, korku, sersem, hareket, sonPuf = -1f, tepeB = -1f, v0, v1, v2, ve, darbeZ, gorsel = -1f;
        public bool Y, K, yerde, tut, dur, sur, balta, etkin, kapali, savur;
        public OyuncuNefesi.Durum durum;
        public Vector3 silPos;
        public Quaternion silRot = Quaternion.identity;
        public float SesMax => Mathf.Max(v0, Mathf.Max(v1, v2));
    }
    static readonly List<Orn> orn = new List<Orn>();
    static readonly Dictionary<int, Orn> ornKare = new Dictionary<int, Orn>();
    static Orn son = new Orn();

    class Ol { public OyuncuNefesi.Kayit k; public int kare, oturum; public float zaman; public string sahne, kova; }
    static readonly List<Ol> olaylar = new List<Ol>();
    class Ist { public SilahInceleme.NefesIstegi n; public float t, zaman; public int kare; public string sahne; }
    static readonly List<Ist> istekler = new List<Ist>();
    static readonly List<(string sahne, string ad, float t, int kare)> incSesler = new List<(string, string, float, int)>();
    static readonly List<(bool balta, int kare, float zaman)> atesler = new List<(bool, int, float)>();
    static readonly List<int> atildilar = new List<int>();

    static void OlayGeldi(OyuncuNefesi.Kayit k) => olaylar.Add(new Ol { k = k, kare = Time.frameCount, oturum = oturum, zaman = Time.time, sahne = sahne, kova = KovaBul(k) });
    static void IstekGeldi(SilahInceleme.NefesIstegi n, float t) => istekler.Add(new Ist { n = n, t = t, zaman = Time.time, kare = Time.frameCount, sahne = sahne });
    static void IncSesGeldi(string ad, float t) => incSesler.Add((sahne, ad, t, Time.frameCount));
    static void AtesGeldi(SilahTemel s) => atesler.Add((s is Balta, Time.frameCount, Time.time));
    static void AtildiGeldi(Vector3 a, Vector3 b) => atildilar.Add(Time.frameCount);
    static void Gunluk(string m, string st, LogType t)
    {
        if (t != LogType.Error && t != LogType.Exception && t != LogType.Assert) return;
        hata++; gunlukHata++;
        L("[" + t + "] " + (m ?? "").Split('\n')[0] + " | " + (st ?? "").Split('\n').FirstOrDefault());
    }

    static bool AlMi(Ol x) => x.k.tur == OyuncuNefesi.Tur.Al;
    static bool VerMi(Ol x) => x.k.tur == OyuncuNefesi.Tur.Ver;
    // efor kaynagindaki sesler (efor_*, irkilme, of) soluk sayilmaz
    static bool EforSesi(string kova) => kova.StartsWith("efor_") || kova == "irkilme" || kova == "of";
    static bool Nefesli(Ol x) => !EforSesi(x.kova);
    static List<Ol> AlListe(int ot) => olaylar.Where(x => x.oturum == ot && AlMi(x) && Nefesli(x)).OrderBy(x => x.k.saat).ToList();
    static List<Ol> Olaylar(int k0, int k1, int ot) => olaylar.Where(x => x.oturum == ot && x.kare >= k0 && x.kare <= k1).ToList();
    static List<Orn> Pencere(int k0, int k1) => orn.Where(x => x.kare >= k0 && x.kare <= k1).ToList();
    static Orn OrnBul(int k) => ornKare.TryGetValue(k, out var o) ? o : null;
    static string Dizi(IEnumerable<Ol> l, int n) => string.Join(" ", l.Take(n).Select(x => x.kova + "@k" + x.kare));

    // ------------------------------------------------------------------ tablo (Resources/Nefes/nefes_tablo, TSV)
    class Satir { public string ad, kova; public float uzunluk = -1f, on = -1f, tepe = -1f, son10 = -1f, ver = -1f, ikinci = -1f; public float Cekirdek => son10 - on; }
    static Dictionary<string, Satir> tablo = new Dictionary<string, Satir>();
    static string tabloHata = "";
    static readonly Dictionary<string, int> KovaSayisi = new Dictionary<string, int>
    {
        { "l1_al", 6 }, { "l1_ver", 6 }, { "l2_al", 6 }, { "l2_ver", 6 }, { "l3_al", 8 }, { "l3_ver", 8 }, { "yakala", 4 }, { "tukenis", 3 }, { "irkilme", 3 },
        { "of", 3 }, { "rahatlama", 3 }, { "titrek", 3 }, { "tut", 3 }, { "birak", 4 }, { "efor_al", 3 }, { "efor_hafif", 6 }, { "efor_agir", 4 },
    };

    static string Hucre(string[] p, int j) => j >= 0 && j < p.Length ? p[j].Trim() : "";
    static float Sayi(string s) => float.TryParse(s, NumberStyles.Float, IC, out float v) ? v : -1f;
    static string AddanKova(string ad)
    {
        string v = ad ?? "";
        if (v.StartsWith("nefes_")) v = v.Substring(6);
        int i = v.LastIndexOf('_');
        if (i > 0 && int.TryParse(v.Substring(i + 1), out int _)) v = v.Substring(0, i);
        return v;
    }
    static string KovaBul(OyuncuNefesi.Kayit k)
    {
        string v = k.kova;
        if (string.IsNullOrEmpty(v) && k.klip != null && tablo.TryGetValue(k.klip, out var st)) v = st.kova;
        if (string.IsNullOrEmpty(v)) v = AddanKova(k.klip);
        if (v.StartsWith("nefes_")) v = v.Substring(6);
        return v;
    }

    static void TabloOku()
    {
        tablo = new Dictionary<string, Satir>();
        var ta = Resources.Load<TextAsset>("Nefes/nefes_tablo");
        if (ta == null) { tabloHata = "Resources/Nefes/nefes_tablo yok"; return; }
        var satirlar = ta.text.Replace("\r", "").Split('\n').Where(x => x.Trim().Length > 0).ToArray();
        if (satirlar.Length < 2) { tabloHata = "tablo bos"; return; }
        var bas = satirlar[0].Split('\t').Select(x => x.Trim().TrimStart('\uFEFF')).ToList();
        int iAd = bas.IndexOf("ad"), iKova = bas.IndexOf("kova"), iUz = bas.IndexOf("uzunluk"), iOn = bas.IndexOf("on"), iTepe = bas.IndexOf("tepe"), iSon = bas.IndexOf("son10"), iVer = bas.IndexOf("ver"), iIk = bas.IndexOf("ikinci");
        if (iAd < 0 || iUz < 0 || iOn < 0 || iSon < 0) { tabloHata = "baslik eksik: " + satirlar[0]; return; }
        for (int i = 1; i < satirlar.Length; i++)
        {
            var p = satirlar[i].Split('\t');
            var st = new Satir { ad = Hucre(p, iAd), kova = Hucre(p, iKova), uzunluk = Sayi(Hucre(p, iUz)), on = Sayi(Hucre(p, iOn)), tepe = Sayi(Hucre(p, iTepe)), son10 = Sayi(Hucre(p, iSon)), ver = Sayi(Hucre(p, iVer)), ikinci = Sayi(Hucre(p, iIk)) };
            if (string.IsNullOrEmpty(st.kova)) st.kova = AddanKova(st.ad);
            if (st.kova.StartsWith("nefes_")) st.kova = st.kova.Substring(6);
            if (!string.IsNullOrEmpty(st.ad)) tablo[st.ad] = st;
        }
    }

    static float Perde(Ol x) => x.k.perde > 0.01f ? x.k.perde : 1f;
    static Satir Sat(Ol x) => x.k.klip != null && tablo.TryGetValue(x.k.klip, out var st) ? st : null;
    static float Cekirdek(Ol x) { var st = Sat(x); return st != null ? st.Cekirdek : x.k.cekirdek; }
    static bool Uzun(Ol x) => Cekirdek(x) >= 0.75f;
    // cekirdek sonu: klip basi + son10 / perde (A 5.1); dosya sonu: uzunluk / perde
    static float CekirdekSonuSure(Ol x) { var st = Sat(x); return st != null ? st.son10 / Perde(x) : Mathf.Max(0f, x.k.cekirdek); }
    static float DosyaSure(Ol x) { var st = Sat(x); return st != null ? st.uzunluk / Perde(x) : Mathf.Max(0f, x.k.sure); }
    static float CekirdekSonu(Ol x) => x.k.saat + CekirdekSonuSure(x);
    static float DosyaSonu(Ol x) => x.k.saat + DosyaSure(x);

    // ------------------------------------------------------------------ baslat
    public static void Run()
    {
        cikti = Arg("-ntOut") ?? "E:/ptz_out/nefes_12_12";
        Directory.CreateDirectory(cikti);
        eskiCarpan = OyuncuNefesi.NefesSesCarpani; eskiSiddet = OyuncuNefesi.TestSiddet; eskiTohum = OyuncuNefesi.TestTohum;
        eskiSniper = OyuncuNefesi.TestSniperDurum; eskiYakin = OyuncuNefesi.TestYakin; eskiKapali = OyuncuNefesi.TestKapali;
        eskiSabit = SilahInceleme.TestSabitZaman; eskiKoreografi = BaltaKollari.Koreografi;
        // 14.12 (Fable): -ntTohum, -ntGecikme (ana kosu kac kare gec baslar: adim fazi kayar), -ntSadece (virgullu senaryo adlari), -ntEskiKapi (N3 / N6 / N27 eski tanim)
        int tohum = int.TryParse(Arg("-ntTohum"), out int th) ? th : 1234;
        ekGecikme = int.TryParse(Arg("-ntGecikme"), out int eg) ? Mathf.Max(0, eg) : 0;
        eskiKapi = Environment.GetCommandLineArgs().Contains("-ntEskiKapi");
        string sd = Arg("-ntSadece");
        sadece = string.IsNullOrEmpty(sd) ? null : new HashSet<string>(sd.Split(','));
        OyuncuNefesi.TestTohum = tohum; OyuncuNefesi.TestKapali = false; OyuncuNefesi.NefesSesCarpani = 1f; OyuncuNefesi.TestSiddet = -1f;
        OyuncuNefesi.TestSniperDurum = -1; OyuncuNefesi.TestYakin = -1;
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = false;
        Application.logMessageReceived += Gunluk;
        OyuncuNefesi.NefesOlayi += OlayGeldi;
        SilahInceleme.NefesIstekOlayi += IstekGeldi;
        SilahInceleme.SesOlayi += IncSesGeldi;
        SilahTemel.AtesEdildi += AtesGeldi;
        BombaAtici.Atildi += AtildiGeldi;
        Senaryolar();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Senaryolar()
    {
        senaryolar.Clear();
        senaryolar.Add(("N0_kurulum", N0));
        senaryolar.Add(("N17_model", N17));
        senaryolar.Add(("N1_bosta", N1));
        senaryolar.Add(("N12_duraklatma", N12));
        senaryolar.Add(("N13_kapilar", N13));
        senaryolar.Add(("N2_yurume", N2));
        senaryolar.Add(("N11_hareket_ikizi", N11));
        senaryolar.Add(("N10_kisa_kosu", N10));
        senaryolar.Add(("N3_N7_tukenme", AnaKosu));
        senaryolar.Add(("N15_degismezlik", N15));
        senaryolar.Add(("N8_yuruyerek", N8));
        senaryolar.Add(("N9_borc_hafizasi", N9));
        senaryolar.Add(("N29_cene", N29));
        senaryolar.Add(("N28_vurus_durmasi", N28));
        senaryolar.Add(("N16_belirlilik", N16));
        senaryolar.Add(("N21_ates_kismasi", N21));
        senaryolar.Add(("N22_kukreme_bekleyis", N22));
        senaryolar.Add(("N24_sersem", N24));
        senaryolar.Add(("N23_kukreme_sok", N23));
        senaryolar.Add(("N26_sniper", N26));
        senaryolar.Add(("N25_bomba", N25));
        senaryolar.Add(("N18k_keles_inceleme", N18k));
        senaryolar.Add(("N18_balta_inceleme", N18));
        senaryolar.Add(("N18g_balta_gogus", N18g));
        senaryolar.Add(("N18v_balta_silah", N18v));
        senaryolar.Add(("N18t_tut_zaman_asimi", N18t));
        senaryolar.Add(("N19_iptal", N19));
        senaryolar.Add(("N20_balta_efor", N20));
        senaryolar.Add(("N27_dalga_rahatlama", N27));
        senaryolar.Add(("N30_son_vuruslar", N30));
        senaryolar.Add(("N31_buhar", N31));
        // 15.12 durbun ve ziplama / ton N32'den once: genel kapilar (0.20 sn, cakisma, efor araligi) bunlari da tarar
        senaryolar.Add(("N41_durbun", N41));
        senaryolar.Add(("N42_ziplama_ton", N42));
        senaryolar.Add(("N32_genel", N32));
        senaryolar.Add(("N33_oran_karari", N33));
        senaryolar.Add(("N14_ana_menu", N14));
        // 15.12 gercekci oturum yalniz istenince (-ntSadece N40_gercekci): olagan kosuyu uzatmaz
        if (sadece != null && sadece.Contains("N40_gercekci")) senaryolar.Add(("N40_gercekci", N40));
        if (sadece != null) senaryolar.RemoveAll(x => x.Item1 != "N0_kurulum" && !sadece.Contains(x.Item1));
    }

    static int ekGecikme;
    static bool eskiKapi;
    static HashSet<string> sadece;

    // ================================================================== N33 oran karari = python (Fable 14.12: hizlanma ve yavaslama esikleri ikisi de)
    // OyuncuNefesi.OranKarari izgarada yazilir; nefes_ref.py -oran oran_karar.csv ayni girdilerle oran_sec'i calistirip satir satir karsilastirir
    static IEnumerator N33()
    {
        var s = new StringBuilder("N,secenek,a,P,karar\n");
        int[][] setler = { new[] { 4, 6, 8 }, new[] { 6, 8 }, new[] { 3, 4 } };
        int satir = 0, hizlan = 0, yavasla = 0;
        foreach (var sec in setler)
            foreach (int N in new[] { 3, 4, 6, 8 })
                for (int ai = 0; ai <= 25; ai++)
                    for (int pi = 0; pi <= 150; pi++)
                    {
                        float a = 0.20f + ai * 0.01f, P = 0.5f + pi * 0.02f;
                        int k = OyuncuNefesi.OranKarari(N, sec, a, P);
                        if (k < N) hizlan++; else if (k > N) yavasla++;
                        s.Append(N).Append(',').Append(string.Join(";", sec)).Append(',').Append(a.ToString("G9", CultureInfo.InvariantCulture)).Append(',')
                         .Append(P.ToString("G9", CultureInfo.InvariantCulture)).Append(',').Append(k).Append('\n');
                        satir++;
                    }
        File.WriteAllText(Path.Combine(cikti, "oran_karar.csv"), s.ToString());
        Kontrol(satir > 0 && hizlan > 0 && yavasla > 0, $"N33 oran karari izgarasi yazildi: {satir} satir (hizlanan {hizlan}, yavaslayan {yavasla}); python karsilastirmasi: nefes_ref.py -oran oran_karar.csv");
        yield return 1;
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || bitti) return;
            kare++;
            if (kare == 1) { Time.captureFramerate = 30; return; }
            if (kare < 45) return;
            if (kare == 45) Kur();
            Ornekle();
            Izle();
            Ilerle();
        }
        catch (Exception e) { hata++; L("ISTISNA " + e); Bitir(); }
    }

    // senaryo yigini: int = o kadar kare bekle, IEnumerator = alt adim; senaryoda istisna olursa o senaryo biter, sonrakine gecilir
    static void Ilerle()
    {
        if (bekle > 0) { bekle--; return; }
        for (int guv = 0; guv < 1000; guv++)
        {
            if (yigin.Count == 0)
            {
                if (senaryo >= senaryolar.Count) { Bitir(); return; }
                var sn = senaryolar[senaryo++];
                sahne = sn.ad;
                L("==== " + sn.ad);
                yigin.Push(sn.f());
                continue;
            }
            var ust = yigin.Peek();
            bool devam;
            try { devam = ust.MoveNext(); }
            catch (Exception e) { hata++; L("ISTISNA " + sahne + ": " + e); yigin.Clear(); Guvenli(); return; }
            if (!devam) { yigin.Pop(); continue; }
            object c = ust.Current;
            if (c is IEnumerator alt) { yigin.Push(alt); continue; }
            if (c is int n) bekle = Math.Max(0, n - 1);
            return;
        }
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        girdi = fpc != null ? fpc.GetComponent<StarterAssetsInputs>() : null;
        int sonAsama = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", sonAsama, 0.5f, false);
        typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, sonAsama);
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        TabloOku();
        oturumBas = Time.time;
        L($"oyuncu {fpc.transform.position}, MoveSpeed {F(fpc.MoveSpeed, "F1")} SprintSpeed {F(fpc.SprintSpeed, "F1")}, KosuSuresi {F(fpc.KosuSuresi, "F1")} Toparlanma {F(fpc.ToparlanmaSuresi, "F1")} gecikme {F(fpc.ToparlanmaGecikmesi, "F2")}; TestTohum {OyuncuNefesi.TestTohum}; tablo {tablo.Count} satir {tabloHata}");
    }

    // ------------------------------------------------------------------ her kare
    static readonly AudioSource[] sesler = new AudioSource[4];
    static readonly string[] SesAdlari = { "SesNefes0", "SesNefes1", "SesNefes2", "SesNefesEfor" };
    static AudioSource[] Sesler()
    {
        if (fpc == null) return sesler;
        for (int i = 0; i < 4; i++)
        {
            if (sesler[i] != null) continue;
            string ad = SesAdlari[i];
            var t = fpc.transform.Find(ad);
            if (t == null) t = fpc.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
            sesler[i] = t != null ? t.GetComponent<AudioSource>() : null;
        }
        return sesler;
    }
    static float Vol(AudioSource a) => a != null ? a.volume : 0f;

    static FieldInfo hudDolguF, modelF, nefesPsF;
    static MemberInfo pufUye, sonPufUye, gorselUye;
    static bool uyelerArandi;
    static void UyeleriAra()
    {
        if (uyelerArandi) return;
        uyelerArandi = true;
        hudDolguF = typeof(HudGorunum).GetField("kosuDolgu", O);
        modelF = typeof(OyuncuNefesi).GetFields(O).FirstOrDefault(x => x.FieldType == typeof(NefesModeli));
        nefesPsF = typeof(OrtamYonetmeni).GetField("nefesSistem", O);
        pufUye = (MemberInfo)typeof(OrtamYonetmeni).GetField("PufSayisi", SO) ?? typeof(OrtamYonetmeni).GetProperty("PufSayisi", SO);
        sonPufUye = (MemberInfo)typeof(OrtamYonetmeni).GetField("SonPufZamani", SO) ?? typeof(OrtamYonetmeni).GetProperty("SonPufZamani", SO);
        // A'nin balta incelemesi icin yayinladigi ayri gorsel carpan (adi sozlesmede yok): adinda Gorsel / Gorunen gecen statik float
        gorselUye = typeof(OyuncuNefesi).GetMembers(SO).FirstOrDefault(x => ((x is FieldInfo fi && fi.FieldType == typeof(float)) || (x is PropertyInfo pi && pi.PropertyType == typeof(float)))
            && (x.Name.IndexOf("Gorsel", StringComparison.OrdinalIgnoreCase) >= 0 || x.Name.IndexOf("Gorunen", StringComparison.OrdinalIgnoreCase) >= 0));
        L($"BILGI yansima: HudGorunum.kosuDolgu {(hudDolguF != null)}, OyuncuNefesi model alani {(modelF != null ? modelF.Name : "YOK")}, gorsel statik {(gorselUye != null ? gorselUye.Name : "YOK")}, OrtamYonetmeni.PufSayisi {(pufUye != null)}, SonPufZamani {(sonPufUye != null)}, nefesSistem {(nefesPsF != null)}");
    }
    static object UyeOku(MemberInfo m) => m is FieldInfo fi ? fi.GetValue(null) : m is PropertyInfo pi ? pi.GetValue(null) : null;
    static NefesModeli Model() { var e = OyuncuNefesi.Etkin; return e != null && modelF != null ? modelF.GetValue(e) as NefesModeli : null; }

    static float HudParlak()
    {
        var h = HudGorunum.Aktif;
        if (h == null || hudDolguF == null) return -1f;
        var im = hudDolguF.GetValue(h) as Image;
        if (im == null) return -1f;
        var c = im.color;
        return (c.r + c.g + c.b) / 3f;
    }

    static void Ornekle()
    {
        UyeleriAra();
        var o = new Orn { kare = Time.frameCount, oturum = oturum, sahne = sahne, zaman = Time.time, ts = Time.timeScale };
        if (fpc != null) { o.D = fpc.Dayaniklilik; o.Y = fpc.Yorgun; o.K = fpc.Kosuyor; o.yerde = fpc.Grounded; }
        var h = HareketHissi.Etkin;
        if (h != null) { o.adim = h.AdimSayisi; o.hareket = h.Hareket; o.camY = h.SonKonum.y; o.camX = h.SonAci.x; }
        o.etkin = OyuncuNefesi.Etkin != null; o.kapali = OyuncuNefesi.TestKapali;
        o.I = OyuncuNefesi.Siddet; o.B = OyuncuNefesi.Borc; o.M = OyuncuNefesi.Hafiza; o.E = OyuncuNefesi.Efor; o.A = OyuncuNefesi.Agiz;
        o.G = OyuncuNefesi.Gogus; o.Gen = OyuncuNefesi.Genlik; o.Kaz = OyuncuNefesi.Kazanc; o.saat = OyuncuNefesi.SesSaati;
        o.durum = OyuncuNefesi.SimdikiDurum; o.tut = OyuncuNefesi.Tutuyor; o.dur = OyuncuNefesi.Duraklatildi;
        o.verme = OyuncuNefesi.VermeSayisi; o.kayma = OyuncuNefesi.KaymaSayisi; o.cakisma = OyuncuNefesi.CakismaSayisi; o.kesme = OyuncuNefesi.KesmeSayisi;
        var ss = Sesler();
        o.v0 = Vol(ss[0]); o.v1 = Vol(ss[1]); o.v2 = Vol(ss[2]); o.ve = Vol(ss[3]);
        var sl = SilahSalinim.Etkin;
        if (sl != null) { o.silPos = sl.transform.localPosition; o.silRot = sl.transform.localRotation; o.silY = o.silPos.y; }
        o.sur = SilahInceleme.Suruyor;
        o.incT = o.sur && SilahInceleme.Instance != null ? SilahInceleme.Instance.Zaman : -1f;
        o.balta = SilahTemel.Eldeki is Balta;
        o.hud = HudParlak();
        o.kosuAg = SilahSalinim.KosuAgirligi; o.korku = KorkuEtkisi.Siddet; o.sersem = SersemEtkisi.Siddet;
        if (pufUye != null) { var pv = UyeOku(pufUye); if (pv is int pi) o.puf = pi; }
        if (sonPufUye != null) { var sv = UyeOku(sonPufUye); if (sv is float sf) o.sonPuf = sf; }
        var oy = OrtamYonetmeni.Aktif;
        if (oy != null && nefesPsF != null) { var ps = nefesPsF.GetValue(oy) as ParticleSystem; if (ps != null) o.parcacik = ps.particleCount; }
        var md = Model();
        o.tepeB = md != null ? md.TepeB : -1f;
        if (gorselUye != null) { var gv = UyeOku(gorselUye); if (gv is float gf) o.gorsel = gf; }
        var b = gm != null ? gm.Balta : null;
        if (b != null) { o.savur = b.Savuruyor; o.darbeZ = b.DarbeZamani; }
        orn.Add(o);
        ornKare[o.kare] = o;
        son = o;
        if (gkKayit) GkOrnekle();
    }

    // ================================================================== N40 gercekci oturum (15.12): insan gibi kesintisiz tur, ses kaydi
    // dur -> yuru -> tukenene dek kos -> yorgun yuru -> dur (toparlanma) -> yuru, kisa kos, yuru -> dur. Her kare: adim sayaci, hiz, durum,
    // 4 nefes kaynaginin klip / ses / perde, dinleyici konumu; her 30 karede caldigi varsayilan dongu kaynaklari (yagmur, ruzgar...).
    // Ses kapali (kopyada m_DisableAudio): karisimi _Yedek_Kod\Arac_15_12_ses_gercekci\ses_gercekci.py gercek kliplerle kurar ve olcer.
    static bool gkKayit;
    static readonly StringBuilder gkSb = new StringBuilder(), gkOrtam = new StringBuilder();

    static void GkOrnekle()
    {
        var ss = Sesler();
        var cc = fpc != null ? fpc.GetComponent<CharacterController>() : null;
        Vector3 v = cc != null ? cc.velocity : Vector3.zero;
        v.y = 0f;
        var cam = Camera.main != null ? Camera.main.transform.position : (fpc != null ? fpc.transform.position : Vector3.zero);
        var h = HareketHissi.Etkin;
        var c = CultureInfo.InvariantCulture;
        gkSb.Append(Time.frameCount).Append(',').Append(Time.time.ToString("F4", c)).Append(',').Append(OyuncuNefesi.SesSaati.ToString("F4", c)).Append(',')
            .Append(h != null ? h.AdimSayisi : 0).Append(',').Append(v.magnitude.ToString("F3", c)).Append(',').Append(fpc.Kosuyor ? 1 : 0).Append(',')
            .Append(fpc.Yorgun ? 1 : 0).Append(',').Append(fpc.Grounded ? 1 : 0).Append(',').Append(OyuncuNefesi.SimdikiDurum).Append(',')
            .Append(OyuncuNefesi.Kazanc.ToString("F4", c)).Append(',').Append(fpc.Dayaniklilik.ToString("F4", c));
        for (int i = 0; i < 4; i++)
        {
            var a = ss[i];
            gkSb.Append(',').Append(a != null && a.clip != null ? a.clip.name : "").Append(',').Append((a != null ? a.volume : 0f).ToString("F5", c))
                .Append(',').Append((a != null ? a.pitch : 1f).ToString("F4", c));
        }
        gkSb.Append(',').Append(cam.x.ToString("F2", c)).Append(',').Append(cam.y.ToString("F2", c)).Append(',').Append(cam.z.ToString("F2", c))
            .Append(',').Append(OyuncuNefesi.TonKesim.ToString("F0", c)).Append(',').Append(OyuncuNefesi.TestDurbun == 1 ? 1 : 0).Append(',')
            .Append(OyuncuNefesi.Tutuyor ? 1 : 0).Append('\n');
        if (Time.frameCount % 30 != 0) return;
        foreach (var a in Object.FindObjectsOfType<AudioSource>())
        {
            if (a == null || a.clip == null || !a.loop || !a.enabled) continue;
            var p = a.transform.position;
            gkOrtam.Append(Time.frameCount).Append(',').Append(Time.time.ToString("F3", c)).Append(',').Append(a.gameObject.name.Replace(',', ' ')).Append(',')
                .Append(a.clip.name.Replace(',', ' ')).Append(',').Append(a.volume.ToString("F4", c)).Append(',').Append(a.pitch.ToString("F3", c)).Append(',')
                .Append(a.spatialBlend.ToString("F2", c)).Append(',').Append(p.x.ToString("F1", c)).Append(',').Append(p.y.ToString("F1", c)).Append(',')
                .Append(p.z.ToString("F1", c)).Append(',').Append(a.minDistance.ToString("F1", c)).Append(',').Append(a.maxDistance.ToString("F1", c)).Append(',')
                .Append(a.rolloffMode).Append(',').Append(a.outputAudioMixerGroup != null ? a.outputAudioMixerGroup.name : "").Append(',').Append(a.mute ? 1 : 0).Append('\n');
        }
    }

    static IEnumerator N40()
    {
        yield return YeniOturum();
        yield return Hazirla(30, true);
        var ad = fpc.GetComponent<OyuncuAdimSesi>();
        var kut = SesKutuphanesi.Al();
        L($"BILGI N40 adim sesi: ses {(ad != null ? F(ad.ses, "F2") : "-")}, kosuHizi {(ad != null ? F(ad.kosuHizi, "F1") : "-")}, klipler {(kut != null && kut.adimlar != null ? string.Join(" ", kut.adimlar.Where(x => x != null).Select(x => x.name)) : "-")}, kis {YagmurluHava.KisAktif}, YurumeSesi {F(OyuncuNefesi.YurumeSesi, "F3")}");
        gkSb.Clear(); gkOrtam.Clear();
        gkSb.Append("kare,zaman,saat,adim,hiz,kosuyor,yorgun,yerde,durum,kazanc,D");
        for (int i = 0; i < 4; i++) gkSb.Append(",k").Append(i).Append(",v").Append(i).Append(",p").Append(i);
        gkSb.Append(",cx,cy,cz,kesim,durbun,tut\n");
        gkOrtam.Append("kare,zaman,ad,klip,ses,perde,uzay,x,y,z,min,max,egri,grup,sessiz\n");
        int k0 = Time.frameCount;
        gkKayit = true;
        yield return 150;                                                       // 5 sn durus
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
        yield return 210;                                                       // 7 sn yuruyus
        girdi.jump = true;                                                      // 15.12 zipla
        yield return 6;
        girdi.jump = false;
        yield return 204;                                                       // 7 sn yuruyus
        girdi.sprint = true;
        yield return Bekle(() => fpc.Yorgun, 600);                              // tukenene dek kosu
        bool tukendi = beklemeOk;
        girdi.sprint = false;
        yield return 300;                                                       // 10 sn yorgun yuruyus
        girdi.move = Vector2.zero; kosuAlani = false;
        yield return 540;                                                       // 18 sn durup toparlanma
        kosuAlani = true; girdi.move = new Vector2(0f, 1f);
        yield return 240;                                                       // 8 sn yuruyus
        girdi.sprint = true;
        yield return 90;                                                        // 3 sn kisa kosu
        girdi.sprint = false;
        yield return 240;                                                       // 8 sn yuruyus
        girdi.move = Vector2.zero; kosuAlani = false;
        yield return 60;                                                        // 2 sn durus
        // 15.12 durbun: ac (kendiliginden tutus, ~2 sn sonra birakis), kapa; ac, 1 sn sonra atis, kapa; ac, Shift'le 3 sn tut, birak, kapa
        OyuncuNefesi.TestDurbun = 1; yield return 150; OyuncuNefesi.TestDurbun = 0; yield return 60;
        OyuncuNefesi.TestDurbun = 1; yield return 30; OyuncuNefesi.TestAtes(true); yield return 45; OyuncuNefesi.TestDurbun = 0; yield return 60;
        OyuncuNefesi.TestDurbun = 1; yield return 25; OyuncuNefesi.TestSniperDurum = 1; yield return 90; OyuncuNefesi.TestSniperDurum = 0;
        yield return 30; OyuncuNefesi.TestDurbun = 0; OyuncuNefesi.TestSniperDurum = -1;
        yield return 90;                                                        // 3 sn durus
        gkKayit = false;
        File.WriteAllText(Path.Combine(cikti, "gercekci.csv"), gkSb.ToString());
        File.WriteAllText(Path.Combine(cikti, "ortam.csv"), gkOrtam.ToString());
        int nOl = olaylar.Count(x => x.oturum == oturum && x.kare >= k0);
        Kontrol(tukendi && nOl > 40, $"N40 gercekci oturum: {(Time.frameCount - k0) / 30f:F1} sn, tukendi {tukendi}, nefes olayi {nOl} (kapi tukenme + > 40); gercekci.csv / ortam.csv yazildi");
    }

    static void Izle()
    {
        if (kosuAlani && fpc != null && fpc.transform.position.z > 62f) Isinla(new Vector3(19f, 1f, 26f));
    }

    static void Isinla(Vector3 p)
    {
        var cc = fpc.GetComponent<CharacterController>();
        cc.enabled = false;
        if (NavMesh.SamplePosition(p, out NavMeshHit nh, 3f, NavMesh.AllAreas)) p = nh.position + Vector3.up * 0.1f;
        fpc.transform.position = p;
        cc.enabled = true;
    }

    static void Bak(Vector3 hedef)
    {
        Vector3 d = hedef - (fpc.transform.position + Vector3.up * 1.5f);
        fpc.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    // dinlenmis baslangic: nefes dolu, yorgun degil (senaryolar ayni durumdan baslasin)
    static void Dinlen()
    {
        Arka(typeof(FirstPersonController), fpc, "Dayaniklilik", 1f);
        Arka(typeof(FirstPersonController), fpc, "Yorgun", false);
        Arka(typeof(FirstPersonController), fpc, "Yorgunluk", 0f);
        var fi = typeof(FirstPersonController).GetField("_sonKosu", O);
        if (fi != null) fi.SetValue(fpc, -10f);
    }

    // adim fazi sifirlanir: ikiz kosularda adimlar ayni karelere duser
    static void FazSifirla()
    {
        var h = HareketHissi.Etkin;
        if (h == null) return;
        Arka(typeof(HareketHissi), h, "Faz", 0f);
        var fi = typeof(HareketHissi).GetField("sonAdimYarim", O);
        if (fi != null) fi.SetValue(h, -1);
    }

    // 14.12: ikiz kosularda bilesen dunya durulduktan sonra kurulur; once kurulursa ilk 30 karede onceki sahnenin hizi / dayanikliligi rastgele cekilisleri kaydiriyordu
    static IEnumerator IkizOturum()
    {
        yield return Hazirla(10, true);
        yield return YeniOturum();
        Dinlen();
        FazSifirla();
        yield return 25;
    }

    static IEnumerator Hazirla(int durgun, bool dinlen)
    {
        if (girdi != null) { girdi.move = Vector2.zero; girdi.sprint = false; girdi.jump = false; }
        kosuAlani = false;
        yield return 20;
        Isinla(new Vector3(19f, 1f, 26f));
        Bak(new Vector3(19f, 1.5f, 80f));
        if (dinlen) Dinlen();
        yield return 10;
        FazSifirla();
        yield return Math.Max(1, durgun);
    }

    static IEnumerator Bekle(Func<bool> kosul, int enCok)
    {
        beklemeOk = false;
        for (int i = 0; i < enCok; i++)
        {
            if (kosul()) { beklemeOk = true; yield break; }
            yield return 1;
        }
        beklemeOk = kosul();
    }

    static Ol bulunan;
    static IEnumerator YeniOlayBekle(Func<Ol, bool> kosul, int enCok)
    {
        int n0 = olaylar.Count;
        bulunan = null;
        for (int i = 0; i < enCok; i++)
        {
            for (int j = n0; j < olaylar.Count; j++)
                if (olaylar[j].oturum == oturum && kosul(olaylar[j])) { bulunan = olaylar[j]; yield break; }
            yield return 1;
        }
    }

    // bileseni yeniden kurar: TestTohum'la ayni tohum, model sifir (ikiz kosular, temiz baslangic)
    static IEnumerator YeniOturum()
    {
        cakismaToplam += OyuncuNefesi.CakismaSayisi;
        foreach (var c in fpc.GetComponents<OyuncuNefesi>()) Object.Destroy(c);
        foreach (var t in fpc.GetComponentsInChildren<Transform>(true).Where(x => x != null && x.name.StartsWith("SesNefes")).ToArray()) Object.Destroy(t.gameObject);
        yield return 2;
        oturum++;
        for (int i = 0; i < 4; i++) sesler[i] = null;
        fpc.gameObject.AddComponent<OyuncuNefesi>();
        oturumBas = Time.time;
        yield return 3;
        L($"BILGI yeni nefes oturumu {oturum}: bilesen {fpc.GetComponents<OyuncuNefesi>().Length}, Etkin {(OyuncuNefesi.Etkin != null)}, kaynak {Sesler().Count(x => x != null)}");
    }

    static void KapaliYap(bool k)
    {
        OyuncuNefesi.TestKapali = k;
        foreach (var b in fpc.GetComponents<OyuncuNefesi>()) { b.enabled = false; b.enabled = true; }
    }

    static void Guvenli()
    {
        if (girdi != null) { girdi.move = Vector2.zero; girdi.sprint = false; girdi.jump = false; }
        kosuAlani = false;
        OyuncuNefesi.TestSniperDurum = -1; OyuncuNefesi.TestYakin = -1; OyuncuNefesi.TestSiddet = -1f; OyuncuNefesi.NefesSesCarpani = 1f; OyuncuNefesi.TestDurbun = -1;
        if (OyuncuNefesi.TestKapali && fpc != null) KapaliYap(false);
        OyuncuNefesi.TestKapali = false;
        SilahInceleme.TestSabitZaman = -1f;
        BombaAtici.TestBasili = false;
        if (pisirmeDegisti && BombaAtici.Instance != null) { BombaAtici.Instance.pisirme = eskiPisirme; pisirmeDegisti = false; }
        if (gecikmeDegisti && fpc != null) { fpc.ToparlanmaGecikmesi = eskiGecikme; gecikmeDegisti = false; }
        if (kisDegisti && OrtamYonetmeni.Aktif != null) { var kf = typeof(OrtamYonetmeni).GetField("kis", O); if (kf != null) kf.SetValue(OrtamYonetmeni.Aktif, eskiKis); kisDegisti = false; }
        var zf = typeof(ZaferSahnesi).GetField("zaferAktif", SO);
        if (zf != null) zf.SetValue(null, false);
        Arka(typeof(KayipSahnesi), null, "Aktif", false);
        Arka(typeof(GirisSahnesi), null, "Oynuyor", false);
        Arka(typeof(Dusman), null, "DunyaDonuk", false);
        if (gm != null) { var ob = typeof(GameManager).GetField("oyunBittiMi", O); if (ob != null) ob.SetValue(gm, false); }
        KorkuEtkisi.Temizle();
        SersemEtkisi.Temizle();
        GameManager.isGamePaused = false;
        Time.timeScale = 1f;
        BaltaKollari.Koreografi = eskiKoreografi;
    }

    static void Bitir()
    {
        if (bitti) return;
        bitti = true;
        try { Guvenli(); } catch (Exception e) { L("ISTISNA geri yukleme: " + e.Message); }
        OyuncuNefesi.TestTohum = eskiTohum; OyuncuNefesi.TestKapali = eskiKapali; OyuncuNefesi.NefesSesCarpani = eskiCarpan; OyuncuNefesi.TestSiddet = eskiSiddet;
        OyuncuNefesi.TestSniperDurum = eskiSniper; OyuncuNefesi.TestYakin = eskiYakin;
        SilahInceleme.TestSabitZaman = eskiSabit; BaltaKollari.Koreografi = eskiKoreografi;
        OyuncuNefesi.NefesOlayi -= OlayGeldi;
        SilahInceleme.NefesIstekOlayi -= IstekGeldi;
        SilahInceleme.SesOlayi -= IncSesGeldi;
        SilahTemel.AtesEdildi -= AtesGeldi;
        BombaAtici.Atildi -= AtildiGeldi;
        try { CsvYaz(); } catch (Exception e) { L("ISTISNA csv: " + e.Message); }
        L($"BILGI geri yuklendi: TestTohum {OyuncuNefesi.TestTohum}, TestKapali {OyuncuNefesi.TestKapali}, NefesSesCarpani {F(OyuncuNefesi.NefesSesCarpani, "F2")}, TestSiddet {F(OyuncuNefesi.TestSiddet, "F2")}, TestSniperDurum {OyuncuNefesi.TestSniperDurum}, TestYakin {OyuncuNefesi.TestYakin}, TestSabitZaman {F(SilahInceleme.TestSabitZaman, "F2")}, Koreografi {BaltaKollari.Koreografi}");
        Application.logMessageReceived -= Gunluk;
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void CsvYaz()
    {
        var c = new StringBuilder();
        c.AppendLine("kare,oturum,sahne,zaman,ts,D,Y,K,yerde,hareket,adim,I,B,M,E,A,G,Genlik,Kazanc,saat,durum,tut,dur,verme,kayma,cakisma,kesme,v0,v1,v2,ve,camY_mm,camX,silY_mm,incT,sur,balta,hud,puf,sonPuf,parcacik,korku,sersem,tepeB,savur,darbeZ,etkin,gorsel");
        foreach (var o in orn)
            c.AppendLine(string.Join(",", o.kare, o.oturum, o.sahne, F(o.zaman, "F4"), F(o.ts, "F3"), F(o.D, "F4"), o.Y ? 1 : 0, o.K ? 1 : 0, o.yerde ? 1 : 0, F(o.hareket), o.adim, F(o.I, "F4"), F(o.B, "F4"), F(o.M, "F4"), F(o.E, "F4"), F(o.A, "F4"), F(o.G, "F4"), F(o.Gen, "F4"), F(o.Kaz, "F4"),
                F(o.saat, "F4"), o.durum, o.tut ? 1 : 0, o.dur ? 1 : 0, o.verme, o.kayma, o.cakisma, o.kesme, F(o.v0, "F4"), F(o.v1, "F4"), F(o.v2, "F4"), F(o.ve, "F4"), F(o.camY * 1000f, "F3"), F(o.camX, "F4"), F(o.silY * 1000f, "F3"),
                F(o.incT), o.sur ? 1 : 0, o.balta ? 1 : 0, F(o.hud), o.puf, F(o.sonPuf, "F4"), o.parcacik, F(o.korku), F(o.sersem), F(o.tepeB, "F4"), o.savur ? 1 : 0, F(o.darbeZ), o.etkin ? 1 : 0, F(o.gorsel)));
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), c.ToString());
        var e = new StringBuilder();
        e.AppendLine("kare,oturum,sahne,zaman,saat,tur,kova,klip,ses,perde,sure,cekirdek,durum,seviye,oran,adimSayisi,adimda,verme,oncelik,k_kare,oyunZamani");
        foreach (var x in olaylar)
            e.AppendLine(string.Join(",", x.kare, x.oturum, x.sahne, F(x.zaman, "F4"), F(x.k.saat, "F4"), x.k.tur, x.kova, x.k.klip, F(x.k.ses, "F4"), F(x.k.perde), F(x.k.sure), F(x.k.cekirdek), x.k.durum, x.k.seviye, x.k.oran, x.k.adimSayisi, x.k.adimda ? 1 : 0, x.k.verme ? 1 : 0, x.k.oncelik, x.k.kare, F(x.k.oyunZamani, "F4")));
        File.WriteAllText(Path.Combine(cikti, "olaylar.csv"), e.ToString());
        var s = new StringBuilder();
        s.AppendLine("kare,sahne,zaman,istek,inceleme_t");
        foreach (var x in istekler) s.AppendLine(string.Join(",", x.kare, x.sahne, F(x.zaman, "F4"), x.n, F(x.t)));
        File.WriteAllText(Path.Combine(cikti, "istekler.csv"), s.ToString());
    }

    // ------------------------------------------------------------------ olcum yardimcilari
    static float Medyan(List<float> l) { if (l.Count == 0) return float.NaN; var s = l.OrderBy(x => x).ToList(); return s.Count % 2 == 1 ? s[s.Count / 2] : 0.5f * (s[s.Count / 2 - 1] + s[s.Count / 2]); }
    static float Std(List<float> l) { if (l.Count < 2) return float.NaN; float m = l.Average(); return Mathf.Sqrt(l.Sum(x => (x - m) * (x - m)) / (l.Count - 1)); }
    static float Pearson(List<float> a, List<float> b)
    {
        int n = Math.Min(a.Count, b.Count);
        if (n < 3) return float.NaN;
        double ma = 0, mb = 0;
        for (int i = 0; i < n; i++) { ma += a[i]; mb += b[i]; }
        ma /= n; mb /= n;
        double sab = 0, saa = 0, sbb = 0;
        for (int i = 0; i < n; i++) { double da = a[i] - ma, db = b[i] - mb; sab += da * db; saa += da * da; sbb += db * db; }
        return saa > 1e-18 && sbb > 1e-18 ? (float)(sab / Math.Sqrt(saa * sbb)) : float.NaN;
    }

    // "bpm": penceredeki her alisin bir sonraki alisa uzakligindan 60 / periyot ortalamasi (saat: ses saati, t0'a gore)
    static string AdGovde(string ad) => System.Text.RegularExpressions.Regex.Replace(ad ?? "", "_[0-9]+$", "");

    static float Bpm(List<Ol> al, float a, float b, float t0, out int n)
    {
        var p = new List<float>();
        for (int i = 0; i + 1 < al.Count; i++)
        {
            float tt = al[i].k.saat - t0;
            if (tt < a || tt >= b) continue;
            float per = al[i + 1].k.saat - al[i].k.saat;
            if (per > 1e-3f) p.Add(60f / per);
        }
        n = p.Count;
        return n > 0 ? p.Average() : float.NaN;
    }

    // aralik ortasi pencerede olan ardisik alislar; haric alisla baslayan aralik sayilmaz
    static float BpmOrta(List<Ol> al, float a, float b, float t0, HashSet<Ol> haric, out int n)
    {
        var p = new List<float>();
        for (int i = 0; i + 1 < al.Count; i++)
        {
            if (haric.Contains(al[i])) continue;
            float per = al[i + 1].k.saat - al[i].k.saat;
            float orta = al[i].k.saat + per * 0.5f - t0;
            if (orta < a || orta >= b || per <= 1e-3f) continue;
            p.Add(60f / per);
        }
        n = p.Count;
        return n > 0 ? p.Average() : float.NaN;
    }

    static List<int> AdimKareleri(int k0, int k1)
    {
        var l = new List<int>();
        Orn onc = null;
        foreach (var o in orn)
        {
            if (o.kare < k0) continue;
            if (o.kare > k1) break;
            if (onc != null && o.adim != onc.adim && o.kare == onc.kare + 1) l.Add(o.kare);
            onc = o;
        }
        return l;
    }
    static int Tetik(List<int> adim, int k) { int en = -1; foreach (int fr in adim) { if (fr <= k) en = fr; else break; } return en; }
    // adim karesinde mi: OyuncuNefesi (-4) adimi HareketHissi'nden (0) bir kare sonra gorebilir
    static bool Kenetli(HashSet<int> adim, int k) => adim.Contains(k) || adim.Contains(k - 1);

    class Dongu { public Ol ol; public float saat, periyot = float.NaN; public int n = -1; public bool kenet; }
    static List<Dongu> Donguler(List<Ol> al, List<int> adim)
    {
        var l = new List<Dongu>();
        var ah = new HashSet<int>(adim);
        for (int i = 0; i < al.Count; i++)
        {
            var d = new Dongu { ol = al[i], saat = al[i].k.saat, kenet = Kenetli(ah, al[i].kare) };
            if (i + 1 < al.Count)
            {
                d.periyot = al[i + 1].k.saat - al[i].k.saat;
                int a = Tetik(adim, al[i].kare), b = Tetik(adim, al[i + 1].kare);
                if (a >= 0 && b >= 0) d.n = adim.Count(x => x > a && x <= b);
            }
            l.Add(d);
        }
        return l;
    }
    static float OrtAdimAraligi(List<int> adim, int k0, int k1)
    {
        var s = adim.Where(x => x >= k0 && x <= k1).ToList();
        return s.Count > 1 ? (s.Last() - s.First()) * KS / (s.Count - 1) : float.NaN;
    }

    // OyuncuNefesi'nin bir statik olaya abone oldugu temsilciler (yalniz onlar cagrilir; baska aboneler tetiklenmez)
    static List<Delegate> AboneBul(Type t, string ad)
    {
        var l = new List<Delegate>();
        var fi = t.GetField(ad, SO);
        var md = fi != null ? fi.GetValue(null) as Delegate : null;
        if (md == null) return l;
        foreach (var d in md.GetInvocationList())
        {
            var dt = d.Method.DeclaringType;
            bool bizim = dt == typeof(OyuncuNefesi) || (dt != null && dt.DeclaringType == typeof(OyuncuNefesi));
            if (!bizim) continue;
            // yok edilmis eski bilesenin kalmis aboneligi cagrilmaz
            if (d.Target is OyuncuNefesi hedef && !ReferenceEquals(hedef, OyuncuNefesi.Etkin)) continue;
            l.Add(d);
        }
        return l;
    }

    static void BaltaIstek(string ad)
    {
        var b = gm.Balta;
        if (b == null) return;
        var fi = typeof(Balta).GetField("istek", O);
        fi.SetValue(b, Enum.Parse(fi.FieldType, ad));
        typeof(Balta).GetField("istekZamani", O).SetValue(b, Time.time);
    }

    // ================================================================== N0 kurulum
    static IEnumerator N0()
    {
        yield return 5;
        var hepsi = Object.FindObjectsOfType<OyuncuNefesi>();
        var bil = fpc.GetComponents<OyuncuNefesi>();
        bool etkinBu = bil.Length > 0 && OyuncuNefesi.Etkin == bil[0];
        Kontrol(hepsi.Length == 1 && bil.Length == 1 && etkinBu, $"N0 bilesen: sahnede {hepsi.Length}, oyuncuda {bil.Length}, Etkin oyuncudaki {etkinBu} (kapi 1 / 1 / True)");
        N0Kaynaklar();
        N0Tablo();
    }

    static void N0Kaynaklar()
    {
        var ss = Sesler();
        var kut = SesKutuphanesi.Al();
        var grup = kut != null ? kut.efektGrubu : null;
        for (int i = 0; i < 4; i++)
        {
            var a = ss[i];
            int beklenen = i < 3 ? 80 : 72;
            if (a == null) { Kontrol(false, $"N0 kaynak {SesAdlari[i]}: YOK (oyuncunun cocugu olmali)"); continue; }
            bool ok = !a.playOnAwake && !a.loop && a.spatialBlend == 0f && a.dopplerLevel == 0f && a.panStereo == 0f && a.bypassReverbZones && a.reverbZoneMix == 0f
                      && !a.ignoreListenerPause && a.outputAudioMixerGroup == grup && grup != null && !a.bypassListenerEffects && a.priority == beklenen && a.transform.parent == fpc.transform;
            Kontrol(ok, $"N0 kaynak {SesAdlari[i]}: playOnAwake {a.playOnAwake} (False), loop {a.loop} (False), spatialBlend {F(a.spatialBlend, "F2")} (0), doppler {F(a.dopplerLevel, "F2")} (0), pan {F(a.panStereo, "F2")} (0), bypassReverbZones {a.bypassReverbZones} (True), reverbZoneMix {F(a.reverbZoneMix, "F2")} (0), ignoreListenerPause {a.ignoreListenerPause} (False), grup {(a.outputAudioMixerGroup != null ? a.outputAudioMixerGroup.name : "-")} (efektGrubu {(grup != null ? grup.name : "YOK")}), bypassListenerEffects {a.bypassListenerEffects} (False), oncelik {a.priority} ({beklenen}), oyuncunun cocugu {a.transform.parent == fpc.transform}");
            var sn = SesKapisi.Sinifla(a);
            Kontrol(sn == SesKapisi.Sinif.Ortam, $"N0 SesKapisi.Sinifla({SesAdlari[i]}) = {sn} (kapi Ortam)");
        }
        int say = fpc.GetComponentsInChildren<AudioSource>(true).Count(x => x.name.StartsWith("SesNefes"));
        Kontrol(say == 4, $"N0 oyuncuda SesNefes* kaynak sayisi {say} (kapi 4)");
    }

    static void N0Tablo()
    {
        Kontrol(tablo.Count == 79, $"N0 nefes_tablo satiri {tablo.Count} (kapi 79) {tabloHata}");
        var say = tablo.Values.GroupBy(x => x.kova).ToDictionary(g => g.Key, g => g.Count());
        var fark = KovaSayisi.Where(kv => !say.TryGetValue(kv.Key, out int n) || n != kv.Value).Select(kv => kv.Key + " " + (say.TryGetValue(kv.Key, out int n2) ? n2 : 0) + "/" + kv.Value).ToList();
        var fazla = say.Keys.Where(x => !KovaSayisi.ContainsKey(x)).ToList();
        Kontrol(fark.Count == 0 && fazla.Count == 0, $"N0 kova sayilari A 8.3'e gore: farkli {(fark.Count > 0 ? string.Join(", ", fark) : "yok")}, tanimsiz kova {(fazla.Count > 0 ? string.Join(", ", fazla) : "yok")}");
        int yok = 0, boy = 0; float enFark = 0f; string enAd = "-";
        foreach (var st in tablo.Values)
        {
            var c = Resources.Load<AudioClip>("Nefes/" + st.ad);
            if (c == null) { yok++; continue; }
            float d = Mathf.Abs(c.length - st.uzunluk);
            if (d > enFark) { enFark = d; enAd = st.ad; }
            if (d > 0.003f) boy++;
        }
        Kontrol(tablo.Count > 0 && yok == 0 && boy == 0, $"N0 klipler: yuklenemeyen {yok}, uzunluk farki > 3 ms {boy} (en buyuk {F(enFark * 1000f, "F2")} ms, {enAd}); kapi 0 / 0");
        int sira = tablo.Values.Count(x => !(x.on > 0f && x.on < x.tepe && x.tepe < x.son10 && x.son10 < x.uzunluk));
        int ver = tablo.Values.Count(x => x.kova == "rahatlama" && x.ver <= 0f), ik = tablo.Values.Count(x => x.kova == "yakala" && x.ikinci <= 0f);
        Kontrol(sira == 0 && ver == 0 && ik == 0, $"N0 tablo isaretleri: 0 < on < tepe < son10 < uzunluk bozuk {sira}, rahatlama 'ver' eksik {ver}, yakala 'ikinci' eksik {ik} (kapi 0)");
    }

    // ================================================================== N17 model (saf C#), Python referansinin cift duyarlik kopyasiyla kare kare
    class RefDayan
    {
        public double D = 1.0, son = -10.0; public bool Y;
        public void Adim(double t, double dt, bool harcar)
        {
            if (harcar) { son = t; D -= dt / 7.0; if (D <= 0) { D = 0.0; Y = true; } }
            else if (t >= son + 0.8) { D = Math.Min(1.0, D + dt / 11.0); if (Y && D >= 0.35) Y = false; }
        }
    }

    class RefModel
    {
        public double I = 0.04, B, M, E, tepeB, A, Ahedef, D0 = 1.0, sonKosu = -99.0; public bool Y0, kosu;
        static double C01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public bool Adim(double saat, double dt, double D, bool Y, bool kosuyor, double hareket, double Fk, double S, bool onarim, double taban, bool yakin, bool korkuDurum)
        {
            double dD = D - D0; D0 = D;
            bool harcar = dD < 0 && dD > -0.05;
            kosu = kosuyor || harcar;
            if (kosu) sonKosu = saat;
            if (harcar) B += 0.075 * (0.5 + (1 - D)) * dt;
            else { double tb = hareket > 0.3 ? 13.0 : 10.0; B -= B / (tb * (1 + 0.8 * M)) * dt; }
            if (Y && !Y0 && !(dD < -0.05)) { B += 0.35; M += 0.35; }
            Y0 = Y;
            M -= M / 90.0 * dt; E -= E / 2.0 * dt;
            B = C01(B); M = C01(M); E = Math.Min(0.5, Math.Max(0.0, E));
            tepeB = Math.Max(tepeB, B);
            double tAct = kosu ? 0.50 + 0.45 * (1 - D) : (hareket > 0.3 ? 0.14 + 0.08 * hareket : 0.04);
            if (onarim) tAct = Math.Max(tAct, 0.30);
            double tRec = C01(1.15 * (1 - D) * (0.55 + 0.45 * B) + 0.30 * B * M);
            double hedef = Math.Max(tAct, tRec) + E + 0.12 * S;
            if (Y) hedef = Math.Max(hedef, 0.92);
            hedef = C01(Math.Max(hedef, taban));
            double tau = hedef > I ? 0.8 : 2.0;
            I += (hedef - I) * (1 - Math.Exp(-dt / tau));
            bool topar = tepeB >= 0.45 && !kosu && !Y;
            if (I >= 0.45 || Fk >= 0.35 || Y || topar || korkuDurum || S > 0.5) Ahedef = 1.0;
            else if (I <= 0.34 && Fk < 0.20) Ahedef = 0.0;
            if (yakin && I < 0.75 && !Y && !korkuDurum) Ahedef = 0.0;
            double ta = Ahedef > A ? 0.8 : 2.5;
            A += (Ahedef - A) * (1 - Math.Exp(-dt / ta));
            return topar;
        }
        public bool Hakki(double saat, double D, bool Y, double sonRah, double sonIc) =>
            tepeB >= 0.45 && D >= 0.95 && B <= 0.40 && !kosu && saat - sonKosu >= 1.0 && !Y && I < 0.45 && saat - sonRah > 20.0 && saat - sonIc > 6.0;
        public void Rahatla() { I = Math.Min(I, 0.25); tepeB = 0; B = Math.Max(0.0, B - 0.12); }
        public void Ekle(double dE, double dB, double dM) { E = Math.Min(0.5, Math.Max(0.0, E + dE)); B = C01(B + dB); M = C01(M + dM); }
        public bool Sinirda(double saat, double D, double sonRah, double sonIc) =>
            Math.Abs(tepeB - 0.45) < 2e-3 || Math.Abs(B - 0.40) < 2e-3 || Math.Abs(I - 0.45) < 2e-3 || Math.Abs(D - 0.95) < 1e-4
            || Math.Abs(saat - sonKosu - 1.0) < 2e-3 || Math.Abs(saat - sonRah - 20.0) < 2e-3 || Math.Abs(saat - sonIc - 6.0) < 2e-3;
    }

    struct Ek { public double F, S, taban, kes, dE, dB, dM; public bool onarim, yakin, korku; }

    class Oynatma
    {
        public readonly List<double[]> satir = new List<double[]>();   // t, rI, rB, rM, rA, rTepe, nI, nB, nM, nA, nTepe, D, Y
        public readonly List<double> tukenis = new List<double>();
        public double tY = -1, enFark, enFarkT; public string enFarkAd = "-";
        public int toparFark, hakkiFark, rahatla, kosuFark; public bool kukreme;
        public List<float> nIz = new List<float>();
    }

    static Oynatma Oynat(Func<double, RefDayan, (bool, double)> scn, double sure, Func<double, Ek> ekf, bool rahatlat)
    {
        const double DT = 1.0 / 30.0;
        var st = new RefDayan(); var rm = new RefModel(); var nm = new NefesModeli();
        var r = new Oynatma();
        double t = 0.0, sonRah = -99.0, sonIc = -99.0; bool oncekiY = false;
        while (t < sure)
        {
            Ek ek = ekf != null ? ekf(t) : default(Ek);
            if (ek.kes > 0) { st.D = Math.Max(0.0, st.D - ek.kes); st.son = t; if (st.D <= 0) st.Y = true; }
            var (sprint, har) = scn(t, st);
            bool kos = sprint && !st.Y && st.D > 0 && har > 0.9;
            st.Adim(t, DT, kos);
            if (st.Y && !oncekiY) { r.tukenis.Add(t); if (r.tY < 0) r.tY = t; }
            bool yKenar = st.Y && !oncekiY;
            oncekiY = st.Y;
            if (ek.dE != 0 || ek.dB != 0 || ek.dM != 0) { rm.Ekle(ek.dE, ek.dB, ek.dM); nm.Ekle((float)ek.dE, (float)ek.dB, (float)ek.dM); }
            var g = new NefesModeli.Girdi { saat = (float)t, dt = (float)DT, D = (float)st.D, hareket = (float)har, F = (float)ek.F, S = (float)ek.S, taban = (float)ek.taban, Y = st.Y, kosuyor = kos, onarim = ek.onarim, yakin = ek.yakin, korkuDurum = ek.korku };
            bool tr = rm.Adim(t, DT, st.D, st.Y, kos, har, ek.F, ek.S, ek.onarim, ek.taban, ek.yakin, ek.korku);
            bool tn = nm.Adim(in g);
            if (tr != tn) r.toparFark++;
            if (rm.kosu != nm.Kosu) r.kosuFark++;
            if (yKenar && ek.kes > 0 && nm.KukremeYorgunu) r.kukreme = true;
            double[] fark = { Math.Abs(rm.I - nm.I), Math.Abs(rm.B - nm.B), Math.Abs(rm.M - nm.M), Math.Abs(rm.A - nm.A), Math.Abs(rm.tepeB - nm.TepeB), Math.Abs(rm.E - nm.E) };
            string[] adlar = { "I", "B", "M", "A", "TepeB", "E" };
            for (int i = 0; i < fark.Length; i++) if (fark[i] > r.enFark) { r.enFark = fark[i]; r.enFarkAd = adlar[i]; r.enFarkT = t; }
            bool hr = rm.Hakki(t, st.D, st.Y, sonRah, sonIc);
            bool hn = nm.RahatlamaHakki((float)t, (float)st.D, st.Y, (float)sonRah, (float)sonIc, false);
            if (hr != hn && !rm.Sinirda(t, st.D, sonRah, sonIc)) r.hakkiFark++;
            if (rahatlat && hr) { rm.Rahatla(); nm.Rahatla(); sonRah = t; sonIc = t; r.rahatla++; }
            r.satir.Add(new[] { t, rm.I, rm.B, rm.M, rm.A, rm.tepeB, nm.I, nm.B, nm.M, nm.A, nm.TepeB, st.D, st.Y ? 1.0 : 0.0 });
            r.nIz.Add(nm.I); r.nIz.Add(nm.B); r.nIz.Add(nm.M); r.nIz.Add(nm.A);
            t += DT;
        }
        return r;
    }

    static double[] EnYakin(List<double[]> rows, double t)
    {
        double[] en = null; double ed = double.MaxValue;
        foreach (var row in rows) { double d = Math.Abs(row[0] - t); if (d < ed) { ed = d; en = row; } }
        return en;
    }

    // Python referansinin senaryolari (nefes_ref.py ile ayni)
    static Func<double, RefDayan, (bool, double)> SprintSonra(bool yuru)
    {
        bool tamam = false;
        return (t, st) => { if (st.Y) tamam = true; if (t >= 1.0 && !tamam) return (true, 1.0); return (false, yuru ? 1.0 : 0.0); };
    }
    static Func<double, RefDayan, (bool, double)> Kismi(double d) => (t, st) => t >= 1 && t < 1 + d ? (true, 1.0) : (false, 0.0);
    static Func<double, RefDayan, (bool, double)> Tekrar3()
    {
        int n = 0; bool kos = true;
        return (t, st) =>
        {
            if (t < 1) return (false, 0.0);
            if (kos) { if (st.Y) { kos = false; n++; } return (true, 1.0); }
            if (st.D >= 0.999 && n < 3) { kos = true; return (true, 1.0); }
            return (false, 0.0);
        };
    }
    static (bool, double) HareketIkizi(double t, RefDayan st) => t < 3.8 ? (false, 1.0) : t < 7.1 ? (true, 1.0) : (false, 0.0);
    static (bool, double) Bosta(double t, RefDayan st) => (false, 0.0);
    static (bool, double) Yuru(double t, RefDayan st) => (false, 1.0);
    // butun dallar: korku egrisi + kukreme nefes kesmesi, stres, onarim, cene sikma, efor durtuleri, sersem tabani
    static (bool, double) MutfakHareket(double t, RefDayan st) => t >= 2 && t < 6 ? (false, 1.0) : t >= 6 && t < 9.5 ? (true, 1.0) : t >= 28 && t < 30 ? (true, 1.0) : (false, 0.0);
    static bool AnKare(double t, double an) => t >= an - 1e-9 && t < an + 1.0 / 30.0 - 1e-9;
    static Ek Mutfak(double t)
    {
        var e = new Ek();
        double kt = t - 12.0;
        if (kt > 0 && kt <= 3.5) { double giris = Math.Min(1.0, kt / 0.15), cikis = 1 - Math.Min(1.0, Math.Max(0.0, (kt - 3.5 * 0.35) / (3.5 * 0.65))); e.F = giris * cikis * cikis; }
        e.korku = kt > 0.03 && kt < 2.6;
        if (e.F >= 0.15) e.taban = 0.55;
        if (t >= 20 && t < 24) e.S = 0.7;
        e.onarim = t >= 24 && t < 27;
        e.yakin = t >= 27 && t < 33;
        if (t >= 40 && t < 41.5) e.taban = Math.Max(e.taban, 0.53);
        if (AnKare(t, 35.0) || AnKare(t, 35.4) || AnKare(t, 35.8)) { e.dE = 0.06; e.dB = 0.03; }
        if (AnKare(t, 36.5)) { e.dE = 0.12; e.dB = 0.06; }
        if (AnKare(t, 38.0)) { e.dE = 0.06; e.dB = 0.04; }
        // kukreme soku borcu kendi yazar (A 4.2: B +0.15 g, M +0.10 g)
        if (AnKare(t, 12.0)) { e.kes = 1.0; e.dB = 0.15; e.dM = 0.10; }
        return e;
    }

    static IEnumerator N17()
    {
        N17Calis();
        N17Csv();
        yield return 1;
    }

    static void N17Calis()
    {
        float h1 = NefesModeli.Hiz(0.5f), h2 = NefesModeli.Hiz(0.04f);
        Kontrol(Mathf.Abs(h1 - 36f) < 1e-3f && Mathf.Abs(h2 - 15.76f) < 1e-3f, $"N17 NefesModeli.Hiz: I 0.5 -> {F(h1)} (36), I 0.04 -> {F(h2)} (15.76)");
        var tumu = new List<(string ad, Oynatma r)>();
        // 1) sprint -> durus: python tablosu (nefes_ref.py, rahatlamadan once)
        var r1 = Oynat(SprintSonra(false), 40.0, null, false);
        tumu.Add(("sprint_durus", r1));
        Kontrol(Math.Abs(r1.tY - 241.0 / 30.0) < 0.02, $"N17 kopya dayaniklilik: tukenme {F(r1.tY)} sn (python 8.033)");
        double[,] tS = { { 0.0, 0.9037, 0.8800, 0.3499 }, { 2.5, 0.9827, 0.7232, 0.3403 }, { 4.65, 0.9372, 0.6096, 0.3322 }, { 7.0, 0.6575, 0.5066, 0.3237 }, { 9.0, 0.4514, 0.4319, 0.3166 }, { 11.25, 0.2472, 0.3612, 0.3088 } };
        TabloKarsilastir("sprint_durus", r1, tS);
        var r2 = Oynat(SprintSonra(true), 50.0, null, false);
        tumu.Add(("sprint_yuru", r2));
        double[,] tW = { { 0.0, 0.9037, 0.8800, 0.3499 }, { 2.5, 0.9873, 0.7568, 0.3403 }, { 4.65, 0.9395, 0.6635, 0.3322 }, { 7.0, 0.6742, 0.5755, 0.3237 }, { 9.0, 0.4700, 0.5091, 0.3166 }, { 11.25, 0.3050, 0.4437, 0.3088 } };
        TabloKarsilastir("sprint_yuru", r2, tW);
        // 2) uc tukenme: 3.'de M 0.864 (rahatlama M'yi degistirmez)
        var r3 = Oynat(Tekrar3(), 120.0, null, true);
        tumu.Add(("tekrar3", r3));
        if (r3.tukenis.Count >= 3)
        {
            var row = EnYakin(r3.satir, r3.tukenis[2] + 0.05);
            Kontrol(Math.Abs(row[8] - 0.864) <= 2e-3 && row[7] >= 0.95 && Math.Abs(r3.tukenis[2] - 45.67) < 0.03,
                $"N17 uc tukenme: tukenmeler {string.Join(" ", r3.tukenis.Select(x => F(x, "F2")))} (python 8.03 26.87 45.67), 3.'de NefesModeli M {F(row[8], "F4")} (python 0.864 +- 0.002), B {F(row[7], "F4")} (>= 0.95)");
        }
        else Kontrol(false, $"N17 uc tukenme: yalniz {r3.tukenis.Count} tukenme");
        // 3) HareketHisTest ikizi, kismi kosu, bosta, yurume
        var r4 = Oynat(HareketIkizi, 9.0, null, false);
        tumu.Add(("hareket_ikizi", r4));
        var row4 = EnYakin(r4.satir, 7.1 + 46 / 30.0);
        Kontrol(Math.Abs(row4[6] - 0.479) <= 2e-3, $"N17 HareketHisTest ikizi: durustan 46 kare sonra I {F(row4[6], "F4")} (python 0.479 +- 0.002)");
        var r5 = Oynat(Kismi(2.5), 30.0, null, false);
        tumu.Add(("kismi_2_5", r5));
        double tepe5 = r5.satir.Max(x => x[10]);
        Kontrol(Math.Abs(tepe5 - 0.128) <= 2e-3 && r5.tukenis.Count == 0, $"N17 kismi 2.5 sn: TepeB en cok {F(tepe5, "F4")} (python 0.128 +- 0.002), tukenme {r5.tukenis.Count} (0)");
        var r6 = Oynat(Bosta, 30.0, null, false);
        var r7 = Oynat(Yuru, 30.0, null, false);
        tumu.Add(("bosta", r6)); tumu.Add(("yurume", r7));
        Kontrol(Math.Abs(r6.satir.Last()[6] - 0.04) <= 2e-3 && Math.Abs(r7.satir.Last()[6] - 0.22) <= 2e-3, $"N17 sabit durum: bosta I {F(r6.satir.Last()[6], "F4")} (0.04), yurume I {F(r7.satir.Last()[6], "F4")} (0.22)");
        // 4) butun dallar
        var r8 = Oynat(MutfakHareket, 60.0, Mutfak, true);
        tumu.Add(("butun_dallar", r8));
        Kontrol(r8.kukreme, $"N17 kukreme nefes kesmesi (dD < -0.05) KukremeYorgunu: {r8.kukreme} (kapi True; tukenme {string.Join(" ", r8.tukenis.Select(x => F(x, "F2")))})");
        // kare kare: NefesModeli = referans kopyasi
        foreach (var x in tumu)
            Kontrol(x.r.enFark <= 2e-3 && x.r.toparFark == 0 && x.r.kosuFark == 0 && x.r.hakkiFark == 0,
                $"N17 {x.ad}: {x.r.satir.Count} kare, en buyuk fark {F(x.r.enFark, "E2")} ({x.r.enFarkAd}, t {F(x.r.enFarkT, "F2")}; kapi <= 2e-3), Toparlanma farki {x.r.toparFark}, Kosu farki {x.r.kosuFark}, RahatlamaHakki farki (sinir disi) {x.r.hakkiFark} (kapi 0 / 0 / 0), Rahatla {x.r.rahatla}");
        // belirlilik: ayni girdi ayni cikti
        var r9 = Oynat(SprintSonra(false), 40.0, null, false);
        bool ayni = r9.nIz.Count == r1.nIz.Count && !r9.nIz.Where((v, i) => v != r1.nIz[i]).Any();
        Kontrol(ayni, $"N17 NefesModeli belirli: ayni girdiyle iki kosu bit bit ayni {ayni}");
    }

    static void TabloKarsilastir(string ad, Oynatma r, double[,] tb)
    {
        double enN = 0, enR = 0; var sat = new List<string>();
        for (int i = 0; i < tb.GetLength(0); i++)
        {
            var row = EnYakin(r.satir, r.tY + tb[i, 0]);
            double dn = Math.Max(Math.Abs(row[6] - tb[i, 1]), Math.Max(Math.Abs(row[7] - tb[i, 2]), Math.Abs(row[8] - tb[i, 3])));
            double dr = Math.Max(Math.Abs(row[1] - tb[i, 1]), Math.Max(Math.Abs(row[2] - tb[i, 2]), Math.Abs(row[3] - tb[i, 3])));
            enN = Math.Max(enN, dn); enR = Math.Max(enR, dr);
            sat.Add($"{F(tb[i, 0], "F2")}: {F(row[6], "F4")}/{F(row[7], "F4")}/{F(row[8], "F4")}");
        }
        Kontrol(enN <= 2e-3 && enR <= 1e-3, $"N17 {ad} python tablosu (t: I/B/M): {string.Join("; ", sat)}; NefesModeli en buyuk fark {F(enN, "E2")} (kapi <= 2e-3), test kopyasi {F(enR, "E2")} (<= 1e-3)");
    }

    // n17_girdi.csv / n17_beklenen.csv (nefes_ref.py yazar) varsa satir satir oynat
    static void N17Csv()
    {
        var adaylar = new List<string>();
        if (Arg("-ntN17") != null) adaylar.Add(Arg("-ntN17"));
        adaylar.Add(Path.Combine(Application.dataPath, "../_Yedek_Kod/Arac_12_12_nefes"));
        // kopyada _Yedek_Kod yok: kuyrugun kaynagi E:\ptz_snap* (en yeni tablo)
        try
        {
            if (Directory.Exists("E:/"))
                adaylar.AddRange(Directory.GetDirectories("E:/", "ptz_snap*").Select(x => Path.Combine(x, "_Yedek_Kod/Arac_12_12_nefes"))
                    .Where(x => File.Exists(Path.Combine(x, "n17_beklenen.csv"))).OrderByDescending(x => File.GetLastWriteTime(Path.Combine(x, "n17_beklenen.csv"))));
        }
        catch (Exception e) { L("BILGI N17b E: taranamadi: " + e.Message); }
        string kl = adaylar.FirstOrDefault(x => File.Exists(Path.Combine(x, "n17_girdi.csv")) && File.Exists(Path.Combine(x, "n17_beklenen.csv")));
        if (kl == null) { L("BILGI N17b n17_girdi.csv / n17_beklenen.csv bulunamadi (" + string.Join(", ", adaylar) + "); N17a (testteki cift duyarlik kopya + python tablo degerleri) gecerli"); return; }
        var gi = CsvOku(Path.Combine(kl, "n17_girdi.csv"));
        var be = CsvOku(Path.Combine(kl, "n17_beklenen.csv"));
        if (gi.Count == 0 || be.Count == 0 || gi.Count != be.Count) { Kontrol(false, $"N17b CSV satir sayilari girdi {gi.Count}, beklenen {be.Count} (esit ve > 0 olmali; {kl})"); return; }
        string[] cikAd = { "i", "b", "m", "a", "tepeb" };
        var var_ = cikAd.Where(x => be[0].ContainsKey(x)).ToList();
        if (var_.Count == 0) { Kontrol(false, "N17b beklenen sutunlari tanimadi: " + string.Join(",", be[0].Keys)); return; }
        var nm = new NefesModeli();
        double en = 0; string enAd = "-"; int enSatir = -1, toparFark = 0;
        bool toparVar = be[0].ContainsKey("toparlanma");
        for (int i = 0; i < gi.Count; i++)
        {
            var s = gi[i];
            float Al(string a, float v0) => s.TryGetValue(a, out string v) && float.TryParse(v, NumberStyles.Float, IC, out float f) ? f : v0;
            bool Bo(string a) => s.TryGetValue(a, out string v) && (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
            float dE = Al("de", Al("ekle_e", 0f)), dB = Al("db", Al("ekle_b", 0f)), dM = Al("dm", Al("ekle_m", 0f));
            if (dE != 0f || dB != 0f || dM != 0f) nm.Ekle(dE, dB, dM);
            var g = new NefesModeli.Girdi { saat = Al("saat", i / 30f), dt = Al("dt", 1f / 30f), D = Al("d", 1f), hareket = Al("hareket", 0f), F = Al("f", 0f), S = Al("s", 0f), taban = Al("taban", 0f), Y = Bo("y"), kosuyor = Bo("kosuyor"), onarim = Bo("onarim"), yakin = Bo("yakin"), korkuDurum = Bo("korkudurum") || Bo("korku_durum") };
            bool topar = nm.Adim(in g);
            if (toparVar && be[i].TryGetValue("toparlanma", out string tv) && (tv == "1") != topar) toparFark++;
            if (Bo("rahatla")) nm.Rahatla();
            float[] deger = { nm.I, nm.B, nm.M, nm.A, nm.TepeB };
            for (int j = 0; j < cikAd.Length; j++)
            {
                if (!be[i].TryGetValue(cikAd[j], out string bv) || !double.TryParse(bv, NumberStyles.Float, IC, out double bd)) continue;
                double d = Math.Abs(deger[j] - bd);
                if (d > en) { en = d; enAd = cikAd[j]; enSatir = i; }
            }
        }
        Kontrol(en <= 2e-3 && toparFark == 0, $"N17b python tekrar oynatimi ({kl}): {gi.Count} kare, karsilastirilan {string.Join(",", var_)}, en buyuk fark {F(en, "E2")} ({enAd}, satir {enSatir}; kapi <= 2e-3), Toparlanma farkli kare {(toparVar ? toparFark.ToString() : "sutun yok")} (kapi 0)");
    }

    static List<Dictionary<string, string>> CsvOku(string yol)
    {
        var l = new List<Dictionary<string, string>>();
        var sat = File.ReadAllLines(yol).Where(x => x.Trim().Length > 0).ToArray();
        if (sat.Length < 2) return l;
        var bas = sat[0].TrimStart('\uFEFF').Split(',').Select(x => x.Trim().ToLowerInvariant()).ToArray();
        for (int i = 1; i < sat.Length; i++)
        {
            var p = sat[i].Split(',');
            var d = new Dictionary<string, string>();
            for (int j = 0; j < bas.Length && j < p.Length; j++) d[bas[j]] = p[j].Trim();
            l.Add(d);
        }
        return l;
    }

    // ================================================================== N1 bosta
    static int n1Bas = -1, n1Son = -1, n1Oturum = -1;
    static IEnumerator N1()
    {
        yield return Hazirla(30, true);
        yield return 180;
        int k0 = Time.frameCount; float s0 = OyuncuNefesi.SesSaati;
        yield return 600;
        int k1 = Time.frameCount; float s1 = OyuncuNefesi.SesSaati;
        n1Bas = k0; n1Son = k1; n1Oturum = oturum;
        N1Degerlendir(oturum, k0, k1, s0, s1);
    }

    static void N1Degerlendir(int ot, int k0, int k1, float s0, float s1)
    {
        var pen = Pencere(k0 + 1, k1).Where(x => x.oturum == ot).ToList();
        float sakin = pen.Count > 0 ? pen.Count(x => x.durum == OyuncuNefesi.Durum.Sakin) / (float)pen.Count : 0f;
        Kontrol(sakin >= 0.95f, $"N1 bosta 20 sn: Sakin kare orani {F(sakin)} ({pen.Count} kare; kapi >= 0.95)");
        var ev = Olaylar(k0 + 1, k1, ot);
        float bpm = Bpm(AlListe(ot), 0f, s1 - s0, s0, out int nb);
        Kontrol(nb >= 3 && bpm >= 13.5f && bpm <= 18.5f, $"N1 bosta soluk hizi {F(bpm, "F1")}/dk ({nb} soluk; kapi 13.5-18.5)");
        bool yalniz = ev.All(x => AlMi(x) || VerMi(x));
        int ardisik = 0;
        for (int i = 1; i < ev.Count; i++) if (ev[i].k.tur == ev[i - 1].k.tur) ardisik++;
        Kontrol(ev.Count >= 4 && yalniz && ardisik == 0, $"N1 Al -> Ver sirasi: {ev.Count} olay, yalniz Al/Ver {yalniz}, ust uste ayni tur {ardisik} (kapi 0); {Dizi(ev, 10)}");
        var kov = ev.Select(x => x.kova).Distinct().ToList();
        Kontrol(ev.Count > 0 && kov.All(x => x.StartsWith("l1_")), $"N1 yalniz l1_* kovalari: {string.Join(", ", kov)}");
        var vs = ev.Where(VerMi).Select(x => x.k.ses).ToList();
        float med = Medyan(vs);
        Kontrol(vs.Count > 0 && med >= 0.05f && med <= 0.09f, $"N1 verisin sesi (Kayit.ses) ortanca {F(med)} (en az {F(vs.DefaultIfEmpty(0f).Min())}, en cok {F(vs.DefaultIfEmpty(0f).Max())}; kapi ortanca 0.05-0.09)");
    }

    // ================================================================== N12 duraklatma
    static IEnumerator N12()
    {
        yield return Hazirla(60, true);
        for (int tur = 0; tur < 2; tur++)
        {
            string ad = tur == 0 ? "ESC PauseGame" : "Settings()";
            if (tur == 1 && gm.SettingsPanel == null) { L("BILGI N12 SettingsPanel yok, Settings() atlandi"); break; }
            yield return YeniOlayBekle(Nefesli, 240);
            yield return 10;
            var o0 = son; int e0 = olaylar.Count;
            if (tur == 0) Cagir(gm, "PauseGame"); else gm.Settings();
            float dSaat = 0f, dSid = 0f, dGog = 0f; bool durHep = true;
            for (int i = 0; i < 90; i++)
            {
                yield return 1;
                dSaat = Mathf.Max(dSaat, Mathf.Abs(son.saat - o0.saat)); dSid = Mathf.Max(dSid, Mathf.Abs(son.I - o0.I)); dGog = Mathf.Max(dGog, Mathf.Abs(son.G - o0.G));
                if (!son.dur) durHep = false;
            }
            int nDur = olaylar.Count - e0;
            if (tur == 0) gm.ResumePanel(); else { gm.CloseSettings(); GameManager.isGamePaused = false; }
            int e1 = olaylar.Count;
            yield return 6;
            int nSonra = olaylar.Count - e1;
            Kontrol(nDur == 0 && dSaat <= 1e-4f && dSid <= 1e-4f && dGog <= 1e-4f && durHep && nSonra <= 1,
                $"N12 {ad} 90 kare: olay {nDur} (0), SesSaati degisimi {F(dSaat, "E2")}, Siddet {F(dSid, "E2")}, Gogus {F(dGog, "E2")} (kapi <= 1e-4), Duraklatildi hep {durHep}, devamdan sonraki 0.2 sn'de olay {nSonra} (<= 1)");
            yield return 30;
        }
    }

    // ================================================================== N13 kapilar
    static IEnumerator N13()
    {
        yield return Hazirla(60, true);
        var zf = typeof(ZaferSahnesi).GetField("zaferAktif", SO);
        var obf = typeof(GameManager).GetField("oyunBittiMi", O);
        var kapilar = new List<(string ad, Action ac, Action kapa, bool zafer)>
        {
            ("ZaferSahnesi.zaferAktif", () => zf.SetValue(null, true), () => zf.SetValue(null, false), true),
            ("GirisSahnesi.Oynuyor", () => Arka(typeof(GirisSahnesi), null, "Oynuyor", true), () => Arka(typeof(GirisSahnesi), null, "Oynuyor", false), false),
            ("Dusman.DunyaDonuk", () => Arka(typeof(Dusman), null, "DunyaDonuk", true), () => Arka(typeof(Dusman), null, "DunyaDonuk", false), false),
            ("GameManager.oyunBittiMi", () => obf.SetValue(gm, true), () => obf.SetValue(gm, false), false),
        };
        foreach (var kp in kapilar)
        {
            yield return YeniOlayBekle(Nefesli, 240);
            yield return 10;
            float v0 = Mathf.Max(son.SesMax, son.ve); int e0 = olaylar.Count;
            kp.ac();
            int sessiz = -1;
            for (int i = 1; i <= 45; i++)
            {
                yield return 1;
                float vm = kp.zafer ? son.SesMax : Mathf.Max(son.SesMax, son.ve);
                if (sessiz < 0 && vm <= 0.001f) sessiz = i;
            }
            var ic = olaylar.Skip(e0).Where(x => !(kp.zafer && (x.kova == "rahatlama" || x.kova == "irkilme" || x.kova == "titrek"))).ToList();
            kp.kapa();
            int f1 = Time.frameCount; int e1 = olaylar.Count;
            yield return Bekle(() => olaylar.Count > e1, 120);
            var ilk = olaylar.Count > e1 ? olaylar[e1] : null;
            int fark = ilk != null ? ilk.kare - f1 : -1;
            Kontrol(ic.Count == 0 && sessiz >= 0 && sessiz <= 6 && ilk != null && fark >= 12 && AlMi(ilk),
                $"N13 {kp.ad}: kapaliyken ritim olayi {ic.Count} (0) {Dizi(ic, 4)}, {(kp.zafer ? "nefes kaynaklari (son vurus efor kaynaginda)" : "4 kaynak")} {F(v0)} -> <= 0.001: {sessiz}. kare (kapi <= 6), acilinca ilk olay {(ilk != null ? ilk.kova + " " + fark + " kare sonra" : "YOK")} (kapi >= 12 kare, Al)");
            yield return 30;
        }
    }

    // ================================================================== N2 yurume
    static IEnumerator N2()
    {
        yield return Hazirla(30, true);
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
        yield return 60;
        int k0 = Time.frameCount; float s0 = OyuncuNefesi.SesSaati;
        yield return 450;
        int k1 = Time.frameCount; float s1 = OyuncuNefesi.SesSaati;
        girdi.move = Vector2.zero; kosuAlani = false;
        N2Degerlendir(oturum, k0, k1, s0, s1);
        yield return 30;
    }

    static void N2Degerlendir(int ot, int k0, int k1, float s0, float s1)
    {
        var adim = AdimKareleri(k0 - 60, k1);
        var ah = new HashSet<int>(adim);
        var ev = Olaylar(k0, k1, ot).Where(x => Nefesli(x) && (AlMi(x) || VerMi(x))).ToList();
        int d0 = ev.Count(x => ah.Contains(x.kare)), d1 = ev.Count(x => !ah.Contains(x.kare) && ah.Contains(x.kare - 1));
        float ken = ev.Count > 0 ? (d0 + d1) / (float)ev.Count : 0f;
        Kontrol(ken >= 0.9f, $"N2 yurume 15 sn: Al/Ver baslangiclarinin {F(ken)}'i adim karesinde (ayni kare {d0}, 1 kare sonra {d1}, toplam {ev.Count}; OyuncuNefesi -4 sirada adimi bir kare sonra gorur; kapi >= 0.90)");
        var al = AlListe(ot).Where(x => x.kare >= k0 && x.kare <= k1).ToList();
        var dg = Donguler(al, adim).Where(x => x.n >= 0).ToList();
        float n8 = dg.Count > 0 ? dg.Count(x => x.n == 8) / (float)dg.Count : 0f;
        Kontrol(dg.Count > 0 && n8 >= 0.8f, $"N2 dongu basina adim N: {string.Join(" ", dg.Select(x => x.n))} -> N=8 orani {F(n8)} (kapi >= 0.80)");
        var ap = adim.Where(x => x >= k0 && x <= k1).ToList();
        float frek = ap.Count > 1 ? (ap.Count - 1) / ((ap.Last() - ap.First()) * KS) : float.NaN;
        float hedef = 60f * frek / 8f;
        float bpm = Bpm(AlListe(ot), 0f, s1 - s0, s0, out int nb);
        Kontrol(nb >= 1 && Mathf.Abs(bpm - hedef) <= 0.08f * hedef, $"N2 soluk hizi {F(bpm, "F2")}/dk, adim {F(frek, "F2")}/sn -> 60*f/8 = {F(hedef, "F2")} (kapi +-%8)");
        var kov = ev.Select(x => x.kova).Distinct().ToList();
        Kontrol(ev.Count > 0 && kov.All(x => x.StartsWith("l1_")), $"N2 yalniz l1_*: {string.Join(", ", kov)}");
        Kontrol(al.Count >= 5, $"N2 soluk sayisi {al.Count} (kapi >= 5)");
        // 14.12 (kullanici: yururken nefes belli olsun): veris ortanca 0.14-0.20 (0.16 = adimlarin ~5 dB alti; eskiden 0.106, ~10 dB alti)
        var vs = ev.Where(VerMi).Select(x => x.k.ses).ToList();
        float med = Medyan(vs);
        Kontrol(vs.Count > 0 && med >= 0.14f && med <= 0.20f, $"N2 yurume verisi sesi ortanca {F(med, "F3")} (adimlara gore {F(20f * Mathf.Log10(Mathf.Max(1e-4f, med) / 0.28f), "F1")} dB; kapi 0.14-0.20)");
    }

    // ================================================================== N11 HareketHisTest ikizi
    static IEnumerator N11()
    {
        yield return YeniOturum();
        yield return Hazirla(30, true);
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
        yield return 114;
        girdi.sprint = true;
        yield return 99;
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        yield return 45;
        var o45 = son;
        yield return 1;
        var o46 = son;
        Kontrol(Mathf.Abs(o45.camY) < 0.006f && Mathf.Abs(o46.camY) < 0.006f, $"N11 HareketHisTest ikizi (3.8 sn yurume, 3.3 sn kosu, dur): +45 kare kamera y {F(o45.camY * 1000f, "F2")} mm, +46 kare {F(o46.camY * 1000f, "F2")} mm (kapi |y| < 6 mm)");
        L($"BILGI N11 +46 karede Genlik {F(o46.Gen)} (benzetim 0.48, beklenen 0.35-0.60), Siddet {F(o46.I)}, Gogus {F(o46.G)}");
    }

    // ================================================================== N10 kisa kosu
    static IEnumerator N10()
    {
        yield return YeniOturum();
        yield return Hazirla(60, true);
        int ot = oturum; int k0 = Time.frameCount;
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return Bekle(() => fpc.Kosuyor, 60);
        yield return 75;
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        float sDur = OyuncuNefesi.SesSaati;
        yield return 600;
        N10Degerlendir(ot, k0, sDur);
    }

    static void N10Degerlendir(int ot, int k0, float sDur)
    {
        var al = AlListe(ot);
        int tuk = olaylar.Count(x => x.oturum == ot && x.kova == "tukenis" && x.kare >= k0);
        int rah = olaylar.Count(x => x.oturum == ot && x.kova == "rahatlama" && x.kare >= k0 && x.k.saat - sDur <= 15f);
        Kontrol(tuk == 0 && rah == 0, $"N10 2.5 sn kosu: tukenis {tuk}, 15 sn icinde rahatlama {rah} (kapi 0 / 0)");
        // 12.12: ~34/dk'da bir soluk 1.8 sn; [0, 1) penceresine hic alis dusmeyebiliyordu, pencere [0, 2) (spec: 0-1 sn 34, 1-3 sn 27)
        float b01 = Bpm(al, 0f, 2f, sDur, out int n01), b12 = Bpm(al, 12f, 20f, sDur, out int n12);
        Kontrol(n01 >= 1 && b01 >= 26f && b01 <= 40f, $"N10 durustan sonra [0, 2) sn soluk hizi {F(b01, "F1")}/dk ({n01} soluk; kapi 26-40)");
        Kontrol(n12 >= 1 && b12 <= 18.5f, $"N10 [12, 20) sn soluk hizi {F(b12, "F1")}/dk ({n12} soluk; kapi <= 18.5)");
    }

    // ================================================================== N3-N7 sprintten tukenmeye, sonra ayakta toparlanma
    static int anaBas = -1, anaY = -1, kapaliBas = -1, kapaliY = -1, kapaliSon = -1;
    static float tekRah = float.NaN, tek79 = float.NaN;
    static IEnumerator AnaKosu()
    {
        eskiGecikme = fpc.ToparlanmaGecikmesi; gecikmeDegisti = true;
        fpc.ToparlanmaGecikmesi = 0.81f;
        L($"BILGI N15 icin ToparlanmaGecikmesi {F(eskiGecikme, "F2")} -> 0.81 (iki kosuda ayni; 0.80 tam 24 kare, Time.time yuvarlamasi kosular arasinda dolmayi 1 kare kaydirabilir)");
        yield return YeniOturum();
        yield return Hazirla(90 + ekGecikme, true);
        int ot = oturum;
        anaBas = Time.frameCount;
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return Bekle(() => fpc.Yorgun, 600);
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        if (!beklemeOk) { Kontrol(false, "N3 kosu 20 sn'de tukenmedi"); yield break; }
        anaY = son.kare; float ySaat = son.saat;
        sahne = "N5_N7";
        yield return 1020;
        AnaDegerlendir(ot, anaBas, anaY, ySaat, Time.frameCount);
    }

    static void AnaDegerlendir(int ot, int kBas, int kY, float sY, int kSon)
    {
        var kosuO = orn.FirstOrDefault(x => x.kare > kBas && x.kare <= kY && x.K);
        float kSaat = kosuO != null ? kosuO.saat : float.NaN; int kosuF = kosuO != null ? kosuO.kare : kBas;
        var adim = AdimKareleri(kBas - 30, kSon);
        var ah = new HashSet<int>(adim);
        var al = AlListe(ot);
        L($"BILGI N3 Kosuyor k{kosuF} (saat {F(kSaat, "F2")}), Yorgun k{kY} (saat {F(sY, "F2")}), kosu {F(sY - kSaat, "F2")} sn");
        // N3
        var spr = olaylar.Where(x => x.oturum == ot && Nefesli(x) && (AlMi(x) || VerMi(x)) && x.k.saat >= kSaat + 0.5f && x.kare < kY).ToList();
        int ken = spr.Count(x => Kenetli(ah, x.kare));
        float kenO = spr.Count > 0 ? ken / (float)spr.Count : 0f;
        Kontrol(kenO >= 0.9f, $"N3 kosu: baslangiclarin {F(kenO)}'i adim karesinde ({ken}/{spr.Count}, Kosuyor + 0.5 sn'den tukenmeye; kapi >= 0.90)");
        var dg = Donguler(al.Where(x => x.kare >= kosuF && x.kare <= kY).ToList(), adim);
        // 14.12: tukenis solugu (kova tukenis) sY karesinde Al sayilir; ona dek olan dongu kesilmistir, tam degil
        // -ntEskiKapi: 13.12 tanimi (tukenis solugunda biten dongu tam sayilir)
        Func<Dongu, bool> tam = x => eskiKapi ? x.saat + x.periyot <= sY + 1e-3f : x.saat + x.periyot < sY - 1e-3f;
        if (eskiKapi) L("BILGI N3 / N6 / N27 ESKI KAPI (13.12 tanimi) ile");
        var dKos = dg.Where(x => x.saat - kSaat >= 1f && x.saat < sY && x.n >= 0 && tam(x)).ToList();
        bool nOk = dKos.Count > 0 && dKos.All(x => x.n == 4 || x.n == 6 || x.n == 8);
        Kontrol(nOk, $"N3 kosu dongu N (Kosuyor + 1 sn'den): {string.Join(" ", dKos.Select(x => x.n))} (kapi hepsi 4 / 6 / 8)");
        var d24 = dg.Where(x => x.n >= 0 && x.saat - kSaat >= 2f && x.saat - kSaat < 4f).Select(x => x.n).ToList();
        int mod = d24.Count > 0 ? d24.GroupBy(x => x).OrderByDescending(gr => gr.Count()).ThenBy(gr => gr.Key == 6 ? 0 : 1).First().Key : -1;
        Kontrol(mod == 6, $"N3 2-4 sn arasi N: {string.Join(" ", d24)} -> en sik {mod} (kapi 6)");
        // tukenisin kestigi son dongude sayilan adim eksik kalir: onun yerine planlanan N (Kayit.oran)
        var dSon = dg.Where(x => x.saat >= sY - 1.5f && x.saat < sY).Select(x => tam(x) ? x.n : (x.ol.k.oran > 0 ? x.ol.k.oran : x.n)).Where(x => x >= 0).ToList();
        Kontrol(dSon.Contains(4), $"N3 son 1.5 sn N: {string.Join(" ", dSon)} (kapi en az bir N=4)");
        float adimAra = OrtAdimAraligi(adim, kY - 60, kY);
        var p2 = new List<float>();
        foreach (var a2 in al.Where(x => x.k.saat >= sY - 2f && x.k.saat < sY))
        {
            int i = al.IndexOf(a2);
            if (i + 1 < al.Count && al[i + 1].k.saat < (eskiKapi ? sY : sY - 1e-3f)) p2.Add(60f / Mathf.Max(1e-3f, al[i + 1].k.saat - a2.k.saat));
            else
            {
                var dd = dg.FirstOrDefault(x => x.ol == a2);
                int nn = a2.k.oran > 0 ? a2.k.oran : (dKos.Count > 0 ? dKos.Last().n : 0);
                if (dd != null && dd.n > 0 && tam(dd)) nn = dd.n;
                if (nn > 0 && !float.IsNaN(adimAra)) p2.Add(60f / (nn * adimAra));
            }
        }
        float b2 = p2.Count > 0 ? p2.Average() : float.NaN;
        Kontrol(p2.Count > 0 && b2 >= 52f && b2 <= 63f, $"N3 son 2 sn soluk hizi {F(b2, "F1")}/dk ({p2.Count} soluk; tukenisin kestigi son dongu N x adim araligi {F(adimAra)} sn ile; kapi 52-63)");
        var aO = orn.FirstOrDefault(x => x.oturum == ot && x.kare >= kosuF && x.A >= 0.5f);
        float aT = aO != null ? aO.saat - kSaat : float.NaN;
        Kontrol(aO != null && aT <= 2.0f, $"N3 agiz A >= 0.5: Kosuyor'dan {F(aT, "F2")} sn sonra (kapi <= 2.0)");
        var l2 = al.FirstOrDefault(x => x.kare >= kosuF && x.k.seviye >= 2);
        float l2T = l2 != null ? l2.k.saat - kSaat : float.NaN;
        Kontrol(l2 != null && l2T <= 0.9f, $"N3 ilk L2 alis (kalkis): Kosuyor'dan {F(l2T, "F2")} sn sonra ({(l2 != null ? l2.kova : "-")}; kapi <= 0.9)");
        var oK = OrnBul(kosuF); var oYr = OrnBul(kY);
        int kayma = oK != null && oYr != null ? oYr.kayma - oK.kayma : -1;
        int dSay = al.Count(x => x.kare >= kosuF && x.kare < kY);
        Kontrol(kayma >= 0 && kayma <= 0.1f * Math.Max(1, dSay), $"N3 KaymaSayisi artisi {kayma}, dongu {dSay} (kapi <= %10)");
        // N4
        var tuk = olaylar.Where(x => x.oturum == ot && x.kova == "tukenis" && x.kare >= kBas && x.kare <= kSon).ToList();
        Kontrol(tuk.Count == 1 && tuk[0].kare == kY, $"N4 tukenis {tuk.Count} kez, kare {(tuk.Count > 0 ? "k" + tuk[0].kare : "-")}, Yorgun'un ilk karesi k{kY} (kapi tam 1, ayni kare)");
        // N5
        var al5 = al.Where(x => x.k.saat - sY >= 0.5f && x.k.saat - sY < 4.6f).ToList();
        float b5 = Bpm(al, 0.5f, 4.6f, sY, out int n5);
        var ara = new List<float>();
        for (int i = 1; i < al5.Count; i++) ara.Add(al5[i].k.saat - al5[i - 1].k.saat);
        float cv = ara.Count > 1 ? Std(ara) / ara.Average() : float.NaN;
        Kontrol(n5 >= 2 && b5 >= 48f && b5 <= 61f, $"N5 tukenme 0.5-4.6 sn soluk hizi {F(b5, "F1")}/dk ({n5} soluk; kapi 48-61)");
        Kontrol(ara.Count > 1 && cv >= 0.05f && cv <= 0.22f, $"N5 alis araliklari CV {F(cv)} ({ara.Count} aralik; kapi 0.05-0.22)");
        var ev5 = olaylar.Where(x => x.oturum == ot && Nefesli(x) && (AlMi(x) || VerMi(x)) && x.k.saat - sY >= 0.5f && x.k.saat - sY < 4.6f).ToList();
        var sev = ev5.Select(x => x.k.seviye).Distinct().ToList();
        Kontrol(ev5.Count > 0 && sev.All(x => x == 3), $"N5 seviyeler {string.Join(",", sev)} (kapi yalniz 3); kovalar {string.Join(",", ev5.Select(x => x.kova).Distinct())}");
        int yak = olaylar.Count(x => x.oturum == ot && x.kova == "yakala" && x.k.saat - sY >= 0f && x.k.saat - sY < 4.65f);
        Kontrol(yak >= 1, $"N5 yakala {yak} kez (kapi >= 1)");
        var v5 = ev5.Where(VerMi).Select(x => x.k.ses).ToList();
        Kontrol(v5.Count > 0 && v5.Min() >= 0.28f, $"N5 verisin sesi en az {F(v5.DefaultIfEmpty(0f).Min())} ({v5.Count} veris; kapi >= 0.28)");
        var g5 = orn.Where(x => x.oturum == ot && x.kare > kY && x.saat - sY >= 1f && x.saat - sY < 4.6f).Select(x => x.Gen).ToList();
        Kontrol(g5.Count > 0 && g5.Min() >= 0.85f, $"N5 Genlik 1-4.6 sn en az {F(g5.DefaultIfEmpty(0f).Min())} (kapi >= 0.85)");
        // N6
        var pc = new (float a, float b, float lo, float hi)[] { (4.65f, 6.5f, 44f, 56f), (6.5f, 8f, 37f, 47f), (8f, 9.5f, 31f, 42f), (9.5f, 11.25f, 26f, 37f), (15f, 20f, 14.5f, 19f) };
        float onceki = float.NaN;
        // 14.12: serbest kipte rahatlama o solugun verisinin yerine gecer; alisi pencereye duserse donemi 3.8 sn (ic cekis, N7'nin isi) olur.
        // N6 hizi ardisik alislarin ortasina gore pencerelenir, rahatlama alisiyla baslayan aralik sayilmaz
        var rahAlis = new HashSet<Ol>();
        foreach (var r in olaylar.Where(x => x.oturum == ot && x.kova == "rahatlama"))
        {
            var once = al.LastOrDefault(x => x.k.saat < r.k.saat);
            if (once != null && r.k.saat - once.k.saat < 2f) rahAlis.Add(once);
        }
        foreach (var pw in pc)
        {
            int nw;
            float bw = eskiKapi ? Bpm(al, pw.a, pw.b, sY, out nw) : BpmOrta(al, pw.a, pw.b, sY, rahAlis, out nw);
            bool art = float.IsNaN(onceki) || (!float.IsNaN(bw) && bw <= onceki + 2f);
            Kontrol(nw >= 1 && bw >= pw.lo && bw <= pw.hi && art, $"N6 [{F(pw.a, "F2")}, {F(pw.b, "F2")}) sn soluk hizi {F(bw, "F1")}/dk ({nw} soluk; kapi {F(pw.lo, "F1")}-{F(pw.hi, "F1")}; onceki pencere {F(onceki, "F1")} + 2'yi asmaz {art})");
            onceki = bw;
        }
        // 14.12: [7, 9) penceresine 1-2 soluk dusuyor, python'da bile tohuma gore fark 0.8-8.6; [6, 10) 3 solukla 4.6-9.8
        tek79 = Bpm(al, 6f, 10f, sY, out int n79);
        L($"BILGI N9 icin tek tukenme [6, 10) soluk hizi {F(tek79, "F1")}/dk ({n79} soluk)");
        var ls = al.Where(x => x.k.saat - sY >= 8f && x.k.saat - sY < 11.25f).ToList();
        Kontrol(ls.Count > 0 && ls.All(x => x.k.seviye <= 2), $"N6 8.0 sn'den sonra seviyeler {string.Join(" ", ls.Select(x => x.k.seviye))} (kapi hepsi <= 2)");
        int yakS = olaylar.Count(x => x.oturum == ot && x.kova == "yakala" && x.k.saat - sY >= 4.65f && x.kare <= kSon);
        Kontrol(yakS == 0, $"N6 4.65 sn'den sonra yakala {yakS} (kapi 0)");
        // N7
        var rah = olaylar.Where(x => x.oturum == ot && x.kova == "rahatlama" && x.kare > kY && x.kare <= kSon).ToList();
        var ilk = rah.FirstOrDefault();
        float rT = ilk != null ? ilk.k.saat - sY : float.NaN;
        tekRah = rT;
        Kontrol(rah.Count >= 1 && rT >= 11.25f && rT <= 14.0f, $"N7 rahatlama {rah.Count} kez, ilki {F(rT, "F2")} sn (kapi [11.25, 14.0])");
        if (ilk == null) return;
        Orn dus = null, onc = null; float dB = 0f;
        foreach (var o in orn)
        {
            // Rahatla rahatlamanin basladigi karede: bir onceki kareden itibaren bakilir
            if (o.oturum != ot || o.kare < ilk.kare - 1) continue;
            if (o.saat - ilk.k.saat > 6f) break;
            if (onc != null && o.kare == onc.kare + 1 && o.B - onc.B < -0.09f) { dus = o; dB = o.B - onc.B; break; }
            onc = o;
        }
        bool tepeOk = dus != null && (dus.tepeB < 0f || Mathf.Abs(dus.tepeB) < 1e-4f);
        Kontrol(dus != null && Mathf.Abs(dB + 0.12f) <= 0.01f && tepeOk && dus.I <= 0.26f,
            $"N7 Rahatla karesi: Borc tek karede {F(dB)} (kapi -0.12 +- 0.01), TepeB {(dus == null ? "-" : dus.tepeB < 0f ? "okunamadi" : F(dus.tepeB))} (0), Siddet {(dus != null ? F(dus.I) : "-")} (<= 0.25), rahatlama basindan {(dus != null ? F(dus.saat - ilk.k.saat, "F2") : "-")} sn sonra");
        var sa = al.FirstOrDefault(x => x.k.saat > ilk.k.saat);
        Kontrol(sa != null && sa.k.seviye == 1, $"N7 rahatlamadan sonraki ilk alis seviye {(sa != null ? sa.k.seviye.ToString() : "-")} ({(sa != null ? sa.kova : "-")}; kapi 1)");
        var o16 = orn.Where(x => x.oturum == ot && x.kare > kY && x.kare <= kSon).OrderBy(x => Mathf.Abs(x.saat - sY - 16f)).FirstOrDefault();
        Kontrol(o16 != null && o16.Gen <= 0.15f, $"N7 16 sn'de Genlik {(o16 != null ? F(o16.Gen) : "-")} (kapi <= 0.15)");
        int ikinci = rah.Count(x => x.k.saat > ilk.k.saat + 1e-3f && x.k.saat <= ilk.k.saat + 20f);
        var oSon = OrnBul(kSon) ?? orn.Last();
        float kapsam = oSon.saat - ilk.k.saat;
        Kontrol(ikinci == 0 && kapsam >= 19.9f, $"N7 ilk rahatlamadan sonraki 20 sn'de ikinci rahatlama {ikinci} (kapi 0; izlenen {F(kapsam, "F1")} sn)");
    }

    // ================================================================== N15 oynanis degismezligi (TestKapali ile ayni kosu)
    static IEnumerator N15()
    {
        if (anaBas < 0 || anaY < 0) { Kontrol(false, "N15 ana kosu yok"); yield break; }
        KapaliYap(true);
        yield return 2;
        L($"BILGI N15 TestKapali: Etkin {(OyuncuNefesi.Etkin != null)} (bos olmali)");
        yield return Hazirla(90, true);
        kapaliBas = Time.frameCount;
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return Bekle(() => fpc.Yorgun, 600);
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        kapaliY = son.kare;
        yield return 600;
        kapaliSon = Time.frameCount;
        KapaliYap(false);
        if (gecikmeDegisti) { fpc.ToparlanmaGecikmesi = eskiGecikme; gecikmeDegisti = false; }
        int n = Math.Min(anaY - anaBas + 600, kapaliSon - kapaliBas);
        float enD = 0f; int yF = 0, kF = 0, eksik = 0, ilkFark = -1;
        for (int i = 0; i <= n; i++)
        {
            var a = OrnBul(anaBas + i); var b = OrnBul(kapaliBas + i);
            if (a == null || b == null) { eksik++; continue; }
            float d = Mathf.Abs(a.D - b.D);
            if (d > enD) enD = d;
            if (a.Y != b.Y) yF++;
            if (a.K != b.K) kF++;
            if (ilkFark < 0 && (d > 0f || a.Y != b.Y || a.K != b.K)) ilkFark = i;
        }
        Kontrol(eksik == 0 && enD == 0f && yF == 0 && kF == 0, $"N15 {n + 1} kare nefes acik / TestKapali: Dayaniklilik en buyuk fark {F(enD, "E2")}, Yorgun farkli kare {yF}, Kosuyor farkli kare {kF} (kapi hepsi 0; tukenme karesi {anaY - anaBas} / {kapaliY - kapaliBas}, ilk fark {ilkFark}, eksik kare {eksik})");
    }

    // ================================================================== N8 tukenip yuruyerek
    static IEnumerator N8()
    {
        yield return YeniOturum();
        yield return Hazirla(90, true);
        int ot = oturum; int k0 = Time.frameCount;
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return Bekle(() => fpc.Yorgun, 600);
        girdi.sprint = false;
        if (!beklemeOk) { girdi.move = Vector2.zero; kosuAlani = false; Kontrol(false, "N8 kosu tukenmedi"); yield break; }
        int yk = son.kare; float ys = son.saat;
        yield return 780;
        girdi.move = Vector2.zero; kosuAlani = false;
        N8Degerlendir(ot, k0, yk, ys, Time.frameCount);
        yield return 30;
    }

    static void N8Degerlendir(int ot, int k0, int yk, float ys, int kSon)
    {
        var yDus = orn.FirstOrDefault(x => x.oturum == ot && x.kare > yk && !x.Y);
        float sYd = yDus != null ? yDus.saat : float.MaxValue;
        var al = AlListe(ot);
        var adim = AdimKareleri(k0, kSon);
        var dg = Donguler(al.Where(x => x.kare >= k0).ToList(), adim);
        var tukD = dg.Where(x => x.ol.k.durum == OyuncuNefesi.Durum.Tukenme && x.saat > ys + 1e-3f && x.saat < sYd && !float.IsNaN(x.periyot)).ToList();
        int iyi = tukD.Count(x => x.kenet && (x.n == 3 || x.n == 4));
        float oran = tukD.Count > 0 ? iyi / (float)tukD.Count : 0f;
        Kontrol(oran >= 0.7f, $"N8 tukenme yururken kenetli N 3/4 orani {F(oran)} ({iyi}/{tukD.Count}; N {string.Join(" ", tukD.Select(x => x.n))}; kapi >= 0.70)");
        float bt = tukD.Count > 0 ? tukD.Average(x => 60f / Mathf.Max(1e-3f, x.periyot)) : float.NaN;
        Kontrol(tukD.Count > 0 && bt >= 44f && bt <= 56f, $"N8 tukenme yururken soluk hizi {F(bt, "F1")}/dk (kapi 44-56)");
        var rah = olaylar.FirstOrDefault(x => x.oturum == ot && x.kova == "rahatlama" && x.kare > yk);
        float rT = rah != null ? rah.k.saat - ys : float.NaN;
        Kontrol(rah != null && rT >= 13f && rT <= 17f, $"N8 rahatlama {F(rT, "F2")} sn (kapi [13.0, 17.0])");
        if (rah == null) return;
        var n8 = dg.FirstOrDefault(x => x.saat > rah.k.saat && x.n == 8);
        float t8 = n8 != null ? n8.saat - rah.k.saat : float.NaN;
        Kontrol(n8 != null && t8 <= 6f, $"N8 rahatlamadan sonra ilk N=8 dongusu {F(t8, "F2")} sn sonra (kapi <= 6); sonraki N {string.Join(" ", dg.Where(x => x.saat > rah.k.saat).Select(x => x.n).Take(8))}");
    }

    // ================================================================== N9 borc hafizasi: arka arkaya uc tukenme
    static IEnumerator N9()
    {
        yield return YeniOturum();
        yield return Hazirla(90, true);
        int ot = oturum;
        var yS = new List<float>(); var yM = new List<float>(); var yB = new List<float>();
        for (int tur = 0; tur < 3; tur++)
        {
            kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
            yield return Bekle(() => fpc.Yorgun, 600);
            girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
            if (!beklemeOk) { Kontrol(false, $"N9 {tur + 1}. kosu tukenmedi"); yield break; }
            yS.Add(son.saat); yM.Add(son.M); yB.Add(son.B);
            L($"BILGI N9 {tur + 1}. tukenme: Borc {F(son.B)} Hafiza {F(son.M)} Siddet {F(son.I)}");
            if (tur < 2) { yield return Bekle(() => fpc.Dayaniklilik >= 0.999f, 900); }
        }
        float s3 = yS[2];
        yield return Bekle(() => olaylar.Any(x => x.oturum == ot && x.kova == "rahatlama" && x.k.saat > s3), 900);
        yield return 60;
        N9Degerlendir(ot, yS, yM, yB);
    }

    static void N9Degerlendir(int ot, List<float> yS, List<float> yM, List<float> yB)
    {
        Kontrol(yM[2] >= 0.75f && yB[2] >= 0.95f, $"N9 3. tukenmede Hafiza {F(yM[2])} (kapi >= 0.75), Borc {F(yB[2])} (kapi >= 0.95); 1. ve 2.'de M {F(yM[0])} / {F(yM[1])}");
        var rah3 = olaylar.FirstOrDefault(x => x.oturum == ot && x.kova == "rahatlama" && x.k.saat > yS[2]);
        float r3 = rah3 != null ? rah3.k.saat - yS[2] : float.NaN;
        Kontrol(rah3 != null && !float.IsNaN(tekRah) && r3 >= tekRah + 2.5f, $"N9 3. tukenmeden sonra rahatlama {F(r3, "F2")} sn, tek tukenmede {F(tekRah, "F2")} sn (kapi >= tek + 2.5)");
        float b79 = Bpm(AlListe(ot), 6f, 10f, yS[2], out int n79);
        Kontrol(n79 >= 2 && !float.IsNaN(tek79) && b79 >= tek79 + 3f, $"N9 3. tukenmeden sonra [6, 10) soluk hizi {F(b79, "F1")}/dk ({n79} soluk), tek tukenmede {F(tek79, "F1")} (kapi >= tek + 3)");
    }

    // ================================================================== N29 cene sikma (TestYakin)
    static IEnumerator N29()
    {
        var hacim = new List<float>[2]; var alSev = new List<int>[2]; var agiz = new List<float>[2];
        for (int v = 0; v < 2; v++)
        {
            yield return YeniOturum();
            yield return Hazirla(30, true);
            int ot = oturum;
            kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
            yield return 150;
            girdi.move = Vector2.zero; kosuAlani = false;
            OyuncuNefesi.TestYakin = v;
            int kDur = Time.frameCount;
            yield return 120;
            OyuncuNefesi.TestYakin = -1;
            hacim[v] = new List<float>(); agiz[v] = new List<float>();
            for (int i = 1; i <= 120; i++) { var o = OrnBul(kDur + i); hacim[v].Add(o != null ? o.v0 + o.v1 + o.v2 : 0f); agiz[v].Add(o != null ? o.A : -1f); }
            alSev[v] = AlListe(ot).Where(x => x.kare > kDur && x.kare <= kDur + 120).Select(x => x.k.seviye).ToList();
        }
        N29Degerlendir(hacim, agiz, alSev);
        // agiz aciktan cene sikma: kisa kosudan sonra A dusmeli
        yield return YeniOturum();
        yield return Hazirla(30, true);
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return Bekle(() => fpc.Kosuyor, 60);
        yield return 75;
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        float a0 = son.A, i0 = son.I;
        OyuncuNefesi.TestYakin = 1;
        int kY = Time.frameCount;
        yield return 90;
        OyuncuNefesi.TestYakin = -1;
        var dus = orn.FirstOrDefault(x => x.kare > kY && x.A < 0.5f);
        float tA = dus != null ? (dus.kare - kY) * KS : float.NaN;
        Kontrol(a0 >= 0.5f && dus != null && tA <= 2.5f, $"N29 agiz aciktan cene sikma: TestYakin=1 aninda A {F(a0)} (I {F(i0)}), A < 0.5 {F(tA, "F2")} sn sonra (kapi <= 2.5; baslangic A >= 0.5)");
    }

    static void N29Degerlendir(List<float>[] hacim, List<float>[] agiz, List<int>[] alSev)
    {
        var oran = new List<float>();
        for (int i = 0; i < hacim[0].Count && i < hacim[1].Count; i++) if (hacim[0][i] > 0.005f && hacim[1][i] > 0.005f) oran.Add(hacim[1][i] / hacim[0][i]);
        float med = Medyan(oran);
        Kontrol(oran.Count >= 10 && Mathf.Abs(med - 0.71f) <= 0.02f, $"N29 TestYakin=1 / 0 nefes kaynagi hacmi orani ortanca {F(med)} ({oran.Count} kare; kapi 0.71 +- 0.02)");
        int aKare = agiz[1].FindIndex(x => x >= 0f && x < 0.5f);
        Kontrol(aKare >= 0 && aKare + 1 <= 75, $"N29 cene sikmada A < 0.5 {(aKare >= 0 ? F((aKare + 1) * KS, "F2") + " sn" : "hic")} (kapi <= 2.5 sn)");
        Kontrol(alSev[1].Count > 0 && alSev[1].All(x => x == 1), $"N29 cene sikma 4 sn'de alis seviyeleri {string.Join(" ", alSev[1])} (kapi hepsi 1); TestYakin=0'da {string.Join(" ", alSev[0])}");
    }

    // ================================================================== N28 vurus durmasi: ses saati oyun hizindan etkilenmez
    static IEnumerator N28()
    {
        var liste = new List<(string klip, int k)>[2]; int kesme = 0, cakisma = 0, yavas = 0; float enAz = 1f;
        for (int v = 0; v < 2; v++)
        {
            yield return IkizOturum();
            int ot = oturum; int k0 = Time.frameCount; int e0 = olaylar.Count;
            int kes0 = OyuncuNefesi.KesmeSayisi, cak0 = OyuncuNefesi.CakismaSayisi;
            bool vuruldu = false;
            for (int i = 0; i < 210; i++)
            {
                if (v == 1 && !vuruldu && i >= 90)
                {
                    int fk = Time.frameCount;
                    var ver = olaylar.Skip(e0).LastOrDefault(x => x.oturum == ot && VerMi(x) && x.kare == fk);
                    if (ver != null) { ZamanDurdurma.Baslat(0.07f, 0.2f); vuruldu = true; L($"BILGI N28 veris {ver.kova} k{fk} uzerine ZamanDurdurma.Baslat(0.07, 0.2)"); }
                }
                yield return 1;
            }
            liste[v] = olaylar.Where(x => x.oturum == ot && x.kare >= k0 && x.kare < k0 + 210).Select(x => (x.k.klip, x.kare - k0)).ToList();
            if (v == 1)
            {
                kesme = OyuncuNefesi.KesmeSayisi - kes0; cakisma = OyuncuNefesi.CakismaSayisi - cak0;
                var yv = orn.Where(x => x.oturum == ot && x.kare >= k0 && x.ts < 0.99f).ToList();
                yavas = yv.Count; enAz = yv.Count > 0 ? yv.Min(x => x.ts) : 1f;
                if (!vuruldu) L("UYARI N28 veris bulunamadi, ZamanDurdurma yapilmadi");
            }
        }
        bool sayi = liste[0].Count == liste[1].Count;
        int enKay = 0; bool ad = true;
        for (int i = 0; sayi && i < liste[0].Count; i++) { if (liste[0][i].klip != liste[1][i].klip) ad = false; enKay = Math.Max(enKay, Math.Abs(liste[0][i].k - liste[1][i].k)); }
        Kontrol(yavas >= 1, $"N28 yavaslama goruldu: {yavas} kare, en dusuk timeScale {F(enAz, "F2")} (kapi >= 1 kare)");
        Kontrol(sayi && ad && enKay <= 1 && kesme == 0 && cakisma == 0, $"N28 ikiz bosta kosu (biri vurus durmali): olay {liste[0].Count} / {liste[1].Count}, klipler ayni {ad}, en buyuk kare kaymasi {enKay} (kapi <= 1), KesmeSayisi +{kesme}, CakismaSayisi +{cakisma} (kapi 0 / 0)");
    }

    // ================================================================== N16 belirlilik (ayni tohum, ayni girdi)
    static IEnumerator N16()
    {
        var liste = new List<(string klip, int k)>[2];
        for (int v = 0; v < 2; v++)
        {
            yield return IkizOturum();
            int ot = oturum; int k0 = Time.frameCount;
            yield return 150;
            kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
            yield return 150;
            girdi.sprint = true;
            yield return 120;
            girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
            yield return 15;
            liste[v] = olaylar.Where(x => x.oturum == ot && x.kare >= k0 && x.kare < k0 + 435).Select(x => (x.k.klip, x.kare - k0)).ToList();
        }
        // 12.12: iki oturumun ilk nefesi dunya durumuna gore (adim fazi, kapi) farkli karede baslayabiliyor; dizi ilk olaya gore hizalanir,
        // klipler ve araliklar ayni olmali (model belirliligi N17'de ayrica)
        int fark = -1;
        int n = Math.Min(liste[0].Count, liste[1].Count);
        int o0 = n > 0 ? liste[0][0].k : 0, o1 = n > 0 ? liste[1][0].k : 0;
        int karsilastir = Math.Max(0, n - 1);
        for (int i = 0; i < karsilastir; i++) if (liste[0][i].klip != liste[1][i].klip || Math.Abs((liste[0][i].k - o0) - (liste[1][i].k - o1)) > 1) { fark = i; break; }
        string ornek = fark >= 0 ? $"{liste[0][fark].klip}@{liste[0][fark].k - o0} / {liste[1][fark].klip}@{liste[1][fark].k - o1}" : "-";
        Kontrol(fark < 0 && karsilastir >= 5, $"N16 ayni tohumla iki kosu (5 sn bosta, 5 sn yurume, 4 sn kosu): olay {liste[0].Count} / {liste[1].Count}, ilk olay karesi {o0} / {o1}, hizali ilk {karsilastir} olayda ilk fark sirasi {fark} ({ornek}) (kapi klip ayni, aralik +-1 kare)");
    }

    // ================================================================== N21 kendi atesinde kisma
    static IEnumerator N21()
    {
        yield return Hazirla(60, true);
        var ak = Object.FindObjectsOfType<Ak47>(true).FirstOrDefault();
        var hedef = AboneBul(typeof(SilahTemel), "AtesEdildi");
        if (ak == null || hedef.Count == 0) { Kontrol(false, $"N21 Ak47 {(ak != null)}, OyuncuNefesi AtesEdildi abonesi {hedef.Count} (ikisi de olmali)"); yield break; }
        float k0 = son.Kaz;
        foreach (var d in hedef) d.DynamicInvoke(ak);
        yield return 1;
        float k1 = son.Kaz;
        yield return 9;
        float k10 = son.Kaz;
        Kontrol(k1 <= 0.52f, $"N21 keles ates isleyicisi ({hedef.Count} temsilci) sonraki karede Kazanc {F(k1)} (oncesi {F(k0)}; kapi <= 0.52)");
        Kontrol(k10 >= 0.97f, $"N21 0.30 sn sonra Kazanc {F(k10)} (kapi >= 0.97)");
    }

    // ================================================================== N22 kukreme bekleyisi
    static IEnumerator N22()
    {
        yield return Hazirla(60, true);
        for (int v = 0; v < 2; v++)
        {
            int ot = oturum;
            // ic cekis calmiyorken: verisin ortasi
            yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
            yield return 8;
            int e0 = olaylar.Count; int f0 = Time.frameCount;
            OyuncuNefesi.TestKukreme(fpc.transform.position + fpc.transform.forward * 10f, 45f, 1f);
            if (v == 0)
            {
                yield return 30;
                int f1 = Time.frameCount; int e1 = olaylar.Count;
                OyuncuNefesi.TestKukremeBitti(true);
                yield return 8;
                N22Degerlendir(ot, e0, f0, e1, f1, false);
            }
            else
            {
                yield return 90;
                N22Degerlendir(ot, e0, f0, -1, -1, true);
            }
            yield return 60;
        }
    }

    static void N22Degerlendir(int ot, int e0, int f0, int e1, int f1, bool zaman)
    {
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var tutO = ev.FirstOrDefault(x => x.kova == "tut");
        string ad = zaman ? "N22b" : "N22";
        Kontrol(tutO != null && tutO.kare - f0 <= 1, $"{ad} TestKukreme(10 m, 45, 1): 'tut' {(tutO != null ? (tutO.kare - f0) + " kare sonra" : "YOK")} (kapi <= 1 kare; verisin ortasinda)");
        if (!zaman)
        {
            int bas = tutO != null ? tutO.kare : f0 + 1;
            // tutus 'tut' ic cekisinin cekirdegi bitince baslar
            float tutSon = tutO != null ? CekirdekSonu(tutO) + KS : float.MaxValue;
            var hold = orn.Where(x => x.kare > bas && x.kare <= f1 && x.saat >= tutSon).ToList();
            bool tutHep = hold.Count > 0 && hold.All(x => x.tut);
            var arada = ev.Where(x => x.kare > bas && x.kare <= f1).ToList();
            Kontrol(tutHep && arada.Count == 0, $"N22 tutma ('tut' cekirdek sonundan birakmaya): Tutuyor {hold.Count(x => x.tut)}/{hold.Count} kare (kapi hepsi), 'tut'tan sonra olay {arada.Count} (kapi 0) {Dizi(arada, 4)}");
            var bk = olaylar.Skip(e1).FirstOrDefault(x => x.oturum == ot && x.kova == "birak");
            Kontrol(bk != null && bk.kare - f1 <= 1, $"N22 TestKukremeBitti(true) -> 'birak' {(bk != null ? (bk.kare - f1) + " kare sonra" : "YOK")} (kapi <= 1 kare)");
        }
        else
        {
            var bk = ev.FirstOrDefault(x => x.kova == "birak" && tutO != null && x.kare > tutO.kare);
            // vurus cagridan bir kare sonra baslar: cagridan olcum -1 / +2 kare, vurus / 'tut' basindan +- 1 kare
            float d0 = bk != null ? (bk.kare - f0) * KS : float.NaN, d1 = bk != null && tutO != null ? bk.k.saat - tutO.k.saat : float.NaN, d2 = bk != null && tutO != null ? bk.k.saat - CekirdekSonu(tutO) : float.NaN;
            bool ok = bk != null && ((d0 >= 2f - KS - 1e-3f && d0 <= 2f + 2f * KS + 1e-3f) || Mathf.Abs(d1 - 2f) <= KS + 1e-3f || Mathf.Abs(d2 - 2f) <= KS + 1e-3f);
            Kontrol(ok, $"N22b zaman asimi 'birak': cagridan {F(d0)} sn (kapi 2.0 -1 / +2 kare), 'tut' basindan {F(d1)} sn, 'tut' cekirdek sonundan {F(d2)} sn (kapi 2.0 +- 1 kare; biri yeter)");
        }
    }

    // ================================================================== N24 sersem
    static IEnumerator N24()
    {
        yield return Hazirla(30, true);
        yield return YeniOlayBekle(Nefesli, 240);
        yield return 10;
        int ot = oturum; int e0 = olaylar.Count; int f0 = Time.frameCount; int say0 = SersemEtkisi.Sayac;
        SersemEtkisi.Uygula(0.8f);
        int say1 = SersemEtkisi.Sayac;
        yield return 60;
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var ofO = ev.FirstOrDefault(x => x.kova == "of");
        Kontrol(say1 == say0 + 1 && ofO != null && ofO.kare - f0 <= 1, $"N24 SersemEtkisi.Uygula(0.8): Sayac {say0} -> {say1}, 'of' {(ofO != null ? (ofO.kare - f0) + " kare sonra" : "YOK")} (kapi <= 1 kare)");
        if (ofO != null)
        {
            var alO = ev.FirstOrDefault(x => x.kare > ofO.kare && Nefesli(x) && AlMi(x));
            float t1 = alO != null ? alO.k.saat - CekirdekSonu(ofO) : float.NaN, t2 = alO != null ? alO.k.saat - DosyaSonu(ofO) : float.NaN;
            var arada = ev.Where(x => x.kare > ofO.kare && alO != null && x.kare < alO.kare).ToList();
            Kontrol(alO != null && arada.Count == 0 && (Mathf.Abs(t1 - 0.64f) <= 0.05f || Mathf.Abs(t2 - 0.64f) <= 0.05f), $"N24 tutma: 'of' cekirdek sonundan alisa {F(t1)} sn, dosya sonundan {F(t2)} sn, arada olay {arada.Count} (kapi biri 0.64 +- 0.05, arada 0)");
            Kontrol(alO != null && (alO.k.seviye == 3 || alO.kova == "l3_al"), $"N24 tutmadan sonraki alis {(alO != null ? alO.kova + " seviye " + alO.k.seviye : "YOK")} (kapi L3)");
        }
        var kz = orn.Where(x => x.kare > f0 && x.kare <= f0 + 3).ToList();
        Kontrol(kz.Count > 0 && kz.Max(x => x.Kaz) >= 1.25f, $"N24 Kazanc ilk 3 karede {string.Join(" ", kz.Select(x => F(x.Kaz)))} (SersemEtkisi.Siddet {string.Join(" ", kz.Select(x => F(x.sersem, "F2")))}; kapi en cok >= 1.25)");
        SersemEtkisi.Temizle();
        yield return 60;
    }

    // ================================================================== N23 kukreme soku
    static IEnumerator N23()
    {
        yield return Hazirla(30, true);
        KorkuEtkisi.Temizle();
        for (int v = 0; v < 2; v++)
        {
            float guc = v == 0 ? 1f : 0.3f;
            Dinlen();
            yield return 30;
            yield return YeniOlayBekle(Nefesli, 240);
            yield return 10;
            int ot = oturum; int e0 = olaylar.Count; int f0 = Time.frameCount;
            KorkuEtkisi.Uygula(guc, 3.5f, 2f);
            fpc.NefesKes(guc);
            yield return 180;
            N23Degerlendir(ot, e0, f0, v == 0);
            yield return 30;
            KorkuEtkisi.Temizle();
            Dinlen();
            yield return 30;
        }
    }

    static void N23Degerlendir(int ot, int e0, int f0, bool tam)
    {
        string ad = tam ? "N23 tam (1 / 1)" : "N23 kismi (0.3 / 0.3)";
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var irk = ev.FirstOrDefault(x => x.kova == "irkilme");
        int tuk = ev.Count(x => x.kova == "tukenis");
        Kontrol(irk != null && irk.kare - f0 <= 2 && tuk == 0, $"{ad}: 'irkilme' {(irk != null ? (irk.kare - f0) + " kare sonra" : "YOK")} (kapi <= 2), tukenis {tuk} (kapi 0)");
        if (irk == null) return;
        var tit = ev.FirstOrDefault(x => x.kova == "titrek" && x.kare > irk.kare);
        float hedef = tam ? 1.4f : 0.98f;
        float g1 = tit != null ? tit.k.saat - CekirdekSonu(irk) : float.NaN, g2 = tit != null ? tit.k.saat - DosyaSonu(irk) : float.NaN;
        var arada = ev.Where(x => x.kare > irk.kare && tit != null && x.kare < tit.kare).ToList();
        float gTepe = orn.Where(x => x.kare > f0 && x.kare <= f0 + 30).Select(x => x.korku).DefaultIfEmpty(0f).Max();
        Kontrol(tit != null && arada.Count == 0 && (Mathf.Abs(g1 - hedef) <= 0.07f || Mathf.Abs(g2 - hedef) <= 0.07f),
            $"{ad}: sessiz tutma 'irkilme' cekirdek sonundan 'titrek'e {F(g1)} sn, dosya sonundan {F(g2)} sn, arada olay {arada.Count} (kapi biri {F(hedef, "F2")} +- 0.07, arada 0; olculen korku tepesi {F(gTepe, "F2")})");
        if (tit == null) return;
        var sonra = AlListe(ot).Where(x => x.kare > tit.kare).Take(2).ToList();
        if (tam) Kontrol(sonra.Count == 2 && sonra.All(x => x.k.seviye == 3), $"{ad}: titrekten sonraki alislar {string.Join(" ", sonra.Select(x => x.kova + "/L" + x.k.seviye + "/" + x.k.durum))} (kapi ikisi L3, Yorgun)");
        else Kontrol(sonra.Count >= 1 && sonra[0].k.seviye == 2, $"{ad}: titrekten sonraki alislar {string.Join(" ", sonra.Select(x => x.kova + "/L" + x.k.seviye + "/" + x.k.durum))} (kapi ilki L2, korku ritmi)");
    }

    // ================================================================== N26 sniper nefes tutma
    static IEnumerator N26()
    {
        gm.SilahiAnindaDegistir(3);
        yield return 40;
        yield return Hazirla(30, true);
        int ot = oturum;
        yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
        yield return 8;
        int e0 = olaylar.Count, f0 = Time.frameCount;
        OyuncuNefesi.TestSniperDurum = 1;
        yield return 45;
        int f1 = Time.frameCount, e1 = olaylar.Count;
        OyuncuNefesi.TestSniperDurum = 0;
        yield return 10;
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var tutO = ev.FirstOrDefault(x => x.kova == "tut");
        Kontrol(tutO != null && tutO.kare - f0 <= 1, $"N26 TestSniperDurum 1: 'tut' {(tutO != null ? (tutO.kare - f0) + " kare sonra" : "YOK")} (kapi <= 1 kare)");
        var arada = ev.Where(x => tutO != null && x.kare > tutO.kare && x.kare <= f1).ToList();
        Kontrol(tutO != null && arada.Count == 0, $"N26 1.5 sn tutarken olay {arada.Count} (kapi 0) {Dizi(arada, 4)}");
        var bk = olaylar.Skip(e1).FirstOrDefault(x => x.oturum == ot && x.kova == "birak");
        Kontrol(bk != null && bk.kare - f1 <= 1, $"N26 TestSniperDurum 0: 'birak' {(bk != null ? (bk.kare - f1) + " kare sonra" : "YOK")} (kapi <= 1 kare)");
        yield return 60;
        yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
        yield return 8;
        OyuncuNefesi.TestSniperDurum = 1;
        yield return 30;
        int f2 = Time.frameCount, e2 = olaylar.Count;
        OyuncuNefesi.TestSniperDurum = 2;
        yield return 50;
        OyuncuNefesi.TestSniperDurum = -1;
        var ev2 = olaylar.Skip(e2).Where(x => x.oturum == ot).ToList();
        var tuk = ev2.FirstOrDefault(x => x.kova == "tukenis");
        // L3 soluk: tukenisten sonraki 1.5 sn'de L3 Al / Ver baslangici
        var l3l = tuk != null ? ev2.Where(x => (AlMi(x) || VerMi(x)) && Nefesli(x) && x.kare > tuk.kare && x.k.saat - tuk.k.saat <= 1.5f && x.k.seviye == 3).ToList() : new List<Ol>();
        Kontrol(tuk != null && tuk.kare - f2 <= 1 && l3l.Count >= 2, $"N26 ceza (TestSniperDurum 2): 'tukenis' {(tuk != null ? (tuk.kare - f2) + " kare sonra" : "YOK")} (kapi <= 1), 1.5 sn icinde L3 soluk {l3l.Count} {Dizi(l3l, 4)} (kapi >= 2)");
        yield return 60;
    }

    // ================================================================== N41 durbun yerlesmesi (15.12)
    // acilinca sessiz 'tut' + ~2 sn tutus + uzun 'birak'; sonra kisik nefes; atista tepmeden sonra kisa 'birak'; Shift devralir (yeni ic cekis yok);
    // agir solukta tutus yok
    static IEnumerator N41()
    {
        yield return YeniOturum();
        yield return Hazirla(30, true);
        int ot = oturum;
        yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
        yield return 8;
        int e0 = olaylar.Count, f0 = Time.frameCount;
        OyuncuNefesi.TestDurbun = 1;
        yield return 150;
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var tutO = ev.FirstOrDefault(x => x.kova == "tut");
        Kontrol(tutO != null && tutO.kare - f0 <= 2, $"N41 durbun acildi: 'tut' {(tutO != null ? (tutO.kare - f0) + " kare sonra" : "YOK")} (kapi <= 2 kare)");
        var bk = tutO != null ? ev.FirstOrDefault(x => x.kova == "birak" && x.kare > tutO.kare) : null;
        float tutS = bk != null ? bk.k.saat - CekirdekSonu(tutO) : float.NaN;
        var arada = ev.Where(x => tutO != null && x.kare > tutO.kare && (bk == null || x.kare < bk.kare)).ToList();
        Kontrol(bk != null && arada.Count == 0 && tutS >= 1.7f && tutS <= 2.55f && Uzun(bk),
            $"N41 kendiliginden tutus {F(tutS, "F2")} sn (kapi 1.7-2.55), arada olay {arada.Count} (kapi 0), birakis cekirdek {(bk != null ? F(Cekirdek(bk)) : "-")} (uzun >= 0.75)");
        float kaz = orn.Where(x => x.oturum == ot && x.kare > Time.frameCount - 10).Select(x => x.Kaz).DefaultIfEmpty(1f).Average();
        Kontrol(kaz >= 0.66f && kaz <= 0.76f, $"N41 durbunde tutus sonrasi nefes kazanci {F(kaz)} (kapi 0.66-0.76, -3 dB)");
        OyuncuNefesi.TestDurbun = 0;
        yield return 45;

        yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
        yield return 8;
        OyuncuNefesi.TestDurbun = 1;
        yield return 30;
        int e1 = olaylar.Count, f1 = Time.frameCount;
        OyuncuNefesi.TestAtes(true);
        yield return 30;
        var bk2 = olaylar.Skip(e1).FirstOrDefault(x => x.oturum == ot && x.kova == "birak");
        float d2 = bk2 != null ? (bk2.kare - f1) * KS : float.NaN;
        Kontrol(bk2 != null && d2 >= 0.15f && d2 <= 0.36f && !Uzun(bk2), $"N41 atis: 'birak' {F(d2, "F2")} sn sonra (kapi 0.15-0.36, tepmeden sonra), cekirdek {(bk2 != null ? F(Cekirdek(bk2)) : "-")} (kisa)");
        OyuncuNefesi.TestDurbun = 0;
        yield return 60;

        yield return YeniOlayBekle(x => VerMi(x) && Nefesli(x), 300);
        yield return 8;
        int e2 = olaylar.Count;
        OyuncuNefesi.TestDurbun = 1;
        yield return 24;
        OyuncuNefesi.TestSniperDurum = 1;
        yield return 75;
        int f3 = Time.frameCount;
        OyuncuNefesi.TestSniperDurum = 0;
        yield return 10;
        var ev3 = olaylar.Skip(e2).Where(x => x.oturum == ot).ToList();
        var t3 = ev3.FirstOrDefault(x => x.kova == "tut");
        int tutSay = ev3.Count(x => x.kova == "tut");
        var arada3 = ev3.Where(x => t3 != null && x.kare > t3.kare && x.kare < f3).ToList();
        var bk3 = ev3.FirstOrDefault(x => x.kova == "birak" && x.kare >= f3);
        Kontrol(tutSay == 1 && arada3.Count == 0 && bk3 != null && bk3.kare - f3 <= 1 && Uzun(bk3),
            $"N41 Shift devralir: 'tut' {tutSay} (kapi 1), tutusta olay {arada3.Count} (kapi 0), Shift birakinca 'birak' {(bk3 != null ? (bk3.kare - f3) + " kare" : "YOK")} (kapi <= 1, uzun)");
        OyuncuNefesi.TestDurbun = 0; OyuncuNefesi.TestSniperDurum = -1;
        yield return 60;

        OyuncuNefesi.TestSiddet = 0.8f;
        yield return 30;
        int e4 = olaylar.Count;
        OyuncuNefesi.TestDurbun = 1;
        yield return 30;
        bool tut4 = olaylar.Skip(e4).Any(x => x.oturum == ot && x.kova == "tut");
        Kontrol(!tut4, $"N41 agir solukta (I 0.8) durbun: tutus {tut4} (kapi False)");
        OyuncuNefesi.TestDurbun = 0; OyuncuNefesi.TestSiddet = -1f;
        yield return 60;
    }

    // ================================================================== N42 ziplama efor solugu + ton (15.12)
    static IEnumerator N42()
    {
        yield return YeniOturum();
        yield return Hazirla(60, true);
        int ot = oturum;
        float kesDur = OyuncuNefesi.TonKesim;
        Kontrol(kesDur <= 8000f, $"N42 dururken (burun) ton kesimi {F(kesDur, "F0")} Hz (kapi <= 8000, boguk)");
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = false;
        yield return 60;
        int zip = 0, eforlu = 0;
        var not = new List<string>();
        for (int z = 0; z < 3; z++)
        {
            int e0 = olaylar.Count;
            girdi.jump = true;
            yield return Bekle(() => !fpc.Grounded, 20);
            bool kalkti = beklemeOk;
            int fk = Time.frameCount;
            girdi.jump = false;
            yield return 8;
            var ef = olaylar.Skip(e0).FirstOrDefault(x => x.oturum == ot && x.kova.StartsWith("efor"));
            if (kalkti) zip++;
            if (ef != null && Math.Abs(ef.kare - fk) <= 3) eforlu++;
            not.Add(ef != null ? $"{ef.kova}@{ef.kare - fk}" : "-");
            yield return 45;
        }
        Kontrol(zip == 3 && eforlu >= 2, $"N42 ziplama: kalkis {zip}/3, kalkista (+-3 kare) efor {eforlu} [{string.Join(" ", not)}] (kapi 3 / >= 2; olasilik 0.85)");
        girdi.sprint = true;
        yield return 150;
        float kesKos = OyuncuNefesi.TonKesim;
        girdi.sprint = false; girdi.move = Vector2.zero; kosuAlani = false;
        Kontrol(kesKos >= 12000f && kesKos >= 1.5f * kesDur, $"N42 kosuda (agiz) ton kesimi {F(kesKos, "F0")} Hz (kapi >= 12000 ve dururkenin 1.5 kati)");
        yield return 60;
    }

    // ================================================================== N25 bomba
    static IEnumerator N25()
    {
        yield return Hazirla(60, true);
        var ba = BombaAtici.Instance;
        if (ba == null) { Kontrol(false, "N25 BombaAtici yok"); yield break; }
        for (int v = 0; v < 2; v++)
        {
            if (v == 1) { eskiPisirme = ba.pisirme; pisirmeDegisti = true; ba.pisirme = false; }
            yield return Bekle(() => !BombaAtici.Mesgul, 120);
            yield return YeniOlayBekle(Nefesli, 240);
            yield return 10;
            int ot = oturum; int e0 = olaylar.Count; int a0 = atildilar.Count; int f0 = Time.frameCount;
            BombaAtici.TestBasili = true;
            ba.TestBaslat();
            bool mesgul = BombaAtici.Mesgul;
            yield return v == 0 ? 45 : 108;
            BombaAtici.TestBasili = false;
            yield return Bekle(() => atildilar.Count > a0, 90);
            yield return 8;
            N25Degerlendir(ot, e0, a0, f0, mesgul, v == 1);
            if (v == 1) { ba.pisirme = eskiPisirme; pisirmeDegisti = false; }
            yield return Bekle(() => !BombaAtici.Mesgul, 120);
            yield return 120;
            SersemEtkisi.Temizle();
        }
    }

    static void N25Degerlendir(int ot, int e0, int a0, int f0, bool mesgul, bool zaman)
    {
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var eal = ev.FirstOrDefault(x => x.kova == "efor_al");
        int atK = atildilar.Count > a0 ? atildilar[a0] : -1;
        string ad = zaman ? "N25b (pisirme kapali, 3.6 sn)" : "N25 (1.5 sn)";
        Kontrol(mesgul && eal != null && (eal.kare - f0) * KS <= 0.2f + 1e-3f, $"{ad}: Mesgul {mesgul}, 'efor_al' {(eal != null ? F((eal.kare - f0) * KS) + " sn sonra" : "YOK")} (kapi <= 0.2)");
        if (eal == null) return;
        if (!zaman)
        {
            var arada = ev.Where(x => x.kare > eal.kare && x.kare < atK).ToList();
            Kontrol(atK > 0 && arada.Count == 0, $"{ad}: tutarken ('efor_al' -> Atildi k{atK}) olay {arada.Count} (kapi 0) {Dizi(arada, 5)}");
            var eag = ev.FirstOrDefault(x => x.kova == "efor_agir" && x.kare >= atK);
            Kontrol(atK > 0 && eag != null && eag.kare - atK <= 1, $"{ad}: Atildi -> 'efor_agir' {(eag != null ? (eag.kare - atK) + " kare sonra" : "YOK")} (kapi <= 1 kare)");
        }
        else
        {
            // Mesgul cagridan bir kare sonra gorulur: cagridan olcum -1 / +2 kare
            var bk = ev.FirstOrDefault(x => x.kova == "birak" && x.kare > eal.kare);
            float d0 = bk != null ? (bk.kare - f0) * KS : float.NaN, d1 = bk != null ? bk.zaman - eal.zaman : float.NaN, d2 = bk != null ? bk.zaman - (eal.zaman + CekirdekSonuSure(eal)) : float.NaN;
            bool ok = bk != null && !Uzun(bk) && ((d0 >= 3f - KS - 1e-3f && d0 <= 3f + 2f * KS + 1e-3f) || Mathf.Abs(d1 - 3f) <= KS + 1e-3f || Mathf.Abs(d2 - 3f) <= KS + 1e-3f);
            Kontrol(ok, $"{ad}: tutma zaman asimi kisa 'birak' Mesgul'dan {F(d0)} sn (kapi 3.0 -1 / +2 kare), 'efor_al' basindan {F(d1)} sn, cekirdek sonundan {F(d2)} sn (+- 1 kare; biri yeter), cekirdek {(bk != null ? F(Cekirdek(bk)) : "-")} (kisa < 0.75)");
        }
    }

    // ================================================================== N18k keles incelemesinde kisma (her inceleme)
    static IEnumerator N18k()
    {
        gm.SilahiAnindaDegistir(0);
        yield return 40;
        yield return Hazirla(60, true);
        int k0 = Time.frameCount;
        bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
        Kontrol(ok, "N18k keles incelemesi basladi");
        if (!ok) yield break;
        yield return Bekle(() => !SilahInceleme.Suruyor, 240);
        int k1 = Time.frameCount;
        yield return 12;
        var inc = orn.Where(x => x.kare >= k0 && x.kare <= k1 && x.sur && x.incT >= 0.2f).ToList();
        float vMax = inc.Count > 0 ? inc.Max(x => x.SesMax) : -1f, kMax = inc.Count > 0 ? inc.Max(x => x.Kaz) : -1f;
        Kontrol(inc.Count > 0 && vMax <= 0.1201f && kMax <= 0.52f, $"N18k keles incelemesi ({inc.Count} kare, 0.2 sn'den): nefes kaynagi en cok {F(vMax, "F4")} (kapi <= 0.12), Kazanc en cok {F(kMax)} (kapi <= 0.52)");
        var o9 = OrnBul(k1 + 9);
        L($"BILGI N18k bitisten 0.3 sn sonra Kazanc {(o9 != null ? F(o9.Kaz) : "-")}; incelemede kamera gogus y oynamasi {F(inc.Count > 0 ? (inc.Max(x => x.camY) - inc.Min(x => x.camY)) * 1000f : 0f, "F2")} mm (balta disinda sifirlanmaz)");
    }

    // ================================================================== N18 balta incelemesi: istekler (Al / Tut / Ver)
    static int turIst, turOl, turBas, turSon;
    static IEnumerator BaltaTur(string ad, bool kos)
    {
        sahne = ad;
        yield return Hazirla(45, true);
        if (kos)
        {
            kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
            yield return Bekle(() => fpc.Kosuyor, 60);
            yield return 90;
            girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
            yield return Bekle(() => SilahSalinim.KosuAgirligi < 0.3f, 60);
        }
        turIst = istekler.Count; turOl = olaylar.Count; turBas = Time.frameCount;
        bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
        Kontrol(ok, $"{ad}: balta incelemesi basladi (KosuAgirligi {F(SilahSalinim.KosuAgirligi, "F2")}, Koreografi {BaltaKollari.Koreografi})");
        if (!ok) yield break;
        yield return Bekle(() => !SilahInceleme.Suruyor, 150);
        turSon = Time.frameCount;
        yield return 20;
    }

    static IEnumerator N18()
    {
        gm.SilahiAnindaDegistir(4);
        yield return 40;
        BaltaKollari.Koreografi = 2;
        KapaliYap(true);
        yield return BaltaTur("N18_taban", true);
        var taban = incSesler.Where(x => x.sahne == "N18_taban").ToList();
        KapaliYap(false);
        yield return 30;
        yield return BaltaTur("N18", true);
        N18Degerlendir(taban);
    }

    static string IstYaz(List<Ist> l) => l.Count == 0 ? "YOK" : string.Join(" ", l.Select(x => F(x.t, "F2") + "/k" + x.kare));

    static void N18Degerlendir(List<(string sahne, string ad, float t, int kare)> taban)
    {
        int ot = oturum;
        var ist = istekler.Skip(turIst).Where(x => x.kare <= turSon).ToList();
        var al = ist.Where(x => x.n == SilahInceleme.NefesIstegi.Al).ToList();
        var tut = ist.Where(x => x.n == SilahInceleme.NefesIstegi.Tut).ToList();
        var ver = ist.Where(x => x.n == SilahInceleme.NefesIstegi.Ver).ToList();
        var bir = ist.Where(x => x.n == SilahInceleme.NefesIstegi.Birak).ToList();
        Kontrol(al.Count == 1 && tut.Count == 1 && ver.Count == 1 && bir.Count == 0, $"N18 NefesIstekOlayi: Al {IstYaz(al)}, Tut {IstYaz(tut)}, Ver {IstYaz(ver)}, Birak {bir.Count} (kapi Al / Tut / Ver birer kez, Birak 0; B: 1.28 / 1.50 / 1.99)");
        if (al.Count == 0 || tut.Count == 0 || ver.Count == 0) return;
        var iAl = al[0]; var iTut = tut[0]; var iVer = ver[0];
        var ev = olaylar.Skip(turOl).Where(x => x.oturum == ot && x.kare <= turSon + 30).ToList();
        var tutK = ev.Where(x => x.kova == "tut" && x.kare >= iAl.kare && x.kare <= iAl.kare + 1).ToList();
        Kontrol(tutK.Count == 1, $"N18 Al istegi (t {F(iAl.t, "F2")}, k{iAl.kare}) -> 'tut' {tutK.Count} kez{(tutK.Count > 0 ? ", " + (tutK[0].kare - iAl.kare) + " kare sonra" : "")} (kapi tam 1, <= 1 kare)");
        if (tutK.Count > 0) Kontrol(tutK[0].k.ses >= 0.05f && tutK[0].k.ses <= 0.12f, $"N18 'tut' sesi (Kayit.ses) {F(tutK[0].k.ses)} (~0.10; kapi 0.05-0.12)");
        var arada = ev.Where(x => x.kare >= iAl.kare && x.kare < iVer.kare && !tutK.Contains(x)).ToList();
        Kontrol(arada.Count == 0, $"N18 Al -> Ver arasinda 'tut' disinda baslangic {arada.Count} (kapi 0; Tut k{iTut.kare} - Ver k{iVer.kare} tam sessiz) {Dizi(arada, 6)}");
        var bk = ev.Where(x => x.kova == "birak" && x.kare >= iVer.kare && x.kare <= iVer.kare + 1).ToList();
        Kontrol(bk.Count == 1 && Uzun(bk[0]), $"N18 Ver istegi (t {F(iVer.t, "F2")}) -> 'birak' {bk.Count} kez{(bk.Count > 0 ? ", " + (bk[0].kare - iVer.kare) + " kare sonra, cekirdek " + F(Cekirdek(bk[0])) + " sn" : "")} (kapi tam 1, <= 1 kare, uzun >= 0.75 sn)");
        if (bk.Count > 0)
        {
            var o1 = OrnBul(bk[0].kare); var o0 = OrnBul(bk[0].kare - 1);
            bool vs = o1 != null && o0 != null && o1.verme > o0.verme;
            Kontrol(bk[0].k.verme && vs, $"N18 'birak' verme sayilir (buhar): Kayit.verme {bk[0].k.verme}, VermeSayisi {(o0 != null ? o0.verme : -1)} -> {(o1 != null ? o1.verme : -1)} (kapi True, artar)");
        }
        var hold = orn.Where(x => x.kare > iTut.kare && x.kare < iVer.kare).ToList();
        bool tutHep = hold.Count > 0 && hold.All(x => x.tut);
        var sonra = OrnBul(iVer.kare + 1);
        Kontrol(tutHep && sonra != null && !sonra.tut, $"N18 Tutuyor Tut -> Ver arasi {hold.Count(x => x.tut)}/{hold.Count} kare (kapi hepsi), Ver'den 1 kare sonra {(sonra != null ? sonra.tut.ToString() : "-")} (kapi False)");
        var gh = orn.Where(x => x.kare > iTut.kare && x.kare <= iVer.kare).Select(x => x.G).ToList();
        float gp = gh.Count > 0 ? gh.Max() - gh.Min() : float.NaN;
        Kontrol(gh.Count > 0 && gp <= 0.01f, $"N18 tutarken Gogus oynamasi {F(gp, "F4")} ({gh.Count} kare; kapi <= 0.01)");
        var inc = orn.Where(x => x.kare >= turBas && x.kare <= turSon && x.sur && x.incT >= 0.15f + KS + 1e-3f).ToList();
        float vMax = inc.Count > 0 ? inc.Max(x => x.SesMax) : -1f, veMax = inc.Count > 0 ? inc.Max(x => x.ve) : -1f;
        Kontrol(inc.Count > 0 && vMax <= 0.1201f, $"N18 inceleme suresince nefes kaynaklari en cok {F(vMax, "F4")} (efor kaynagi {F(veMax, "F4")}; kapi <= 0.12, 0.15 sn sonrasi)");
        var kz = inc.Where(x => x.incT >= 0.2f).Select(x => x.Kaz).ToList();
        Kontrol(kz.Count > 0 && kz.Max() <= 0.52f, $"N18 inceleme kismasi Kazanc en cok {F(kz.DefaultIfEmpty(-1f).Max())} (kapi <= 0.52)");
        var bu = incSesler.Where(x => x.sahne == "N18").ToList();
        bool esit = taban.Count == bu.Count && taban.Count > 0;
        float enT = 0f;
        // varyant numarasi (balta_savur_2 / _3) rastgele secilir: adin govdesi karsilastirilir
        for (int i = 0; esit && i < taban.Count; i++) { if (AdGovde(taban[i].ad) != AdGovde(bu[i].ad)) esit = false; enT = Mathf.Max(enT, Mathf.Abs(taban[i].t - bu[i].t)); }
        Kontrol(esit && enT <= KS + 1e-3f, $"N18 SilahInceleme.SesOlayi TestKapali tabanina esit: {bu.Count}/{taban.Count} olay, ad sirasi ayni {esit}, en buyuk zaman farki {F(enT, "F4")} sn (kapi <= 1 kare)");
    }

    // ================================================================== N18g balta incelemesinde nefesin gogus / kamera oynamasi 0.15 sn'de 0
    static IEnumerator N18g()
    {
        yield return Hazirla(60, true);
        int p0 = Time.frameCount;
        yield return 60;
        int p1 = Time.frameCount;
        int k0 = Time.frameCount;
        bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
        Kontrol(ok, "N18g balta incelemesi basladi (durarak)");
        if (!ok) yield break;
        yield return Bekle(() => !SilahInceleme.Suruyor, 150);
        int k1 = Time.frameCount;
        yield return 20;
        var once = orn.Where(x => x.kare > p0 && x.kare <= p1).ToList();
        float ptpY = once.Count > 0 ? (once.Max(x => x.camY) - once.Min(x => x.camY)) * 1000f : 0f;
        Kontrol(ptpY >= 0.5f, $"N18g oncesinde (durarak 2 sn) kamera gogus y oynamasi {F(ptpY, "F2")} mm (kapi >= 0.5; olcum duyarli)");
        var inc = orn.Where(x => x.kare >= k0 && x.kare <= k1 && x.sur && x.balta && x.incT >= 0.15f + KS + 1e-3f).ToList();
        float yMax = inc.Count > 0 ? inc.Max(x => Mathf.Abs(x.camY)) * 1000f : -1f, xMax = inc.Count > 0 ? inc.Max(x => Mathf.Abs(x.camX)) : -1f;
        Kontrol(inc.Count > 0 && yMax <= 0.05f && xMax <= 0.003f, $"N18g balta incelemesinde (0.15 sn + 1 kare sonrasi, {inc.Count} kare) HareketHissi.SonKonum.y en cok {F(yMax, "F3")} mm (kapi <= 0.05), SonAci.x en cok {F(xMax, "F4")} derece (kapi <= 0.003); Genlik {F(inc.Count > 0 ? inc.Max(x => x.Gen) : -1f)}");
        // ayri gorsel carpan sozlesmede adsiz: yalniz bilgi (kapi uctan uca kamera / silah olcumu)
        var gOnce = once.Where(x => x.gorsel >= 0f).Select(x => x.gorsel).ToList();
        var gIc = inc.Where(x => x.gorsel >= 0f).Select(x => x.gorsel).ToList();
        var ilk = orn.Where(x => x.kare >= k0 && x.kare <= k1 && x.sur && x.balta && x.gorsel >= 0f && x.gorsel <= 0.001f).Select(x => x.incT).DefaultIfEmpty(-1f).First();
        L(gorselUye == null ? "BILGI N18g ayri gorsel statik bulunamadi (kapi uctan uca olcumde)"
            : $"BILGI N18g {gorselUye.Name}: oncesinde {F(gOnce.DefaultIfEmpty(-1f).Min())}-{F(gOnce.DefaultIfEmpty(-1f).Max())}, incelemede 0.15 sn + 1 kare sonrasi en cok {F(gIc.DefaultIfEmpty(-1f).Max())}, ilk 0 oldugu inceleme ani {F(ilk)} sn (beklenen 1 -> 0, <= 0.15 sn)");
    }

    // ================================================================== N18v balta incelemesinde silah nefesi 0 (TestSabitZaman 0.30: tekme ve bakis yok)
    static IEnumerator N18v()
    {
        yield return Hazirla(60, true);
        int p0 = Time.frameCount;
        yield return 45;
        int p1 = Time.frameCount;
        SilahInceleme.TestSabitZaman = 0.30f;
        bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
        Kontrol(ok, "N18v balta incelemesi 0.30 sn'de sabit basladi");
        if (!ok) { SilahInceleme.TestSabitZaman = -1f; yield break; }
        yield return 8;
        int k0 = Time.frameCount;
        yield return 45;
        int k1 = Time.frameCount;
        SilahInceleme.TestSabitZaman = -1f;
        SilahInceleme.Instance.Iptal();
        yield return Bekle(() => !SilahInceleme.Suruyor, 60);
        yield return 10;
        var once = orn.Where(x => x.kare > p0 && x.kare <= p1).ToList();
        var ic = orn.Where(x => x.kare > k0 && x.kare <= k1).ToList();
        float onceY = once.Count > 0 ? (once.Max(x => x.silY) - once.Min(x => x.silY)) * 1000f : 0f;
        float icY = ic.Count > 0 ? ic.Max(x => (x.silPos - ic[0].silPos).magnitude) * 1000f : -1f;
        float icA = ic.Count > 0 ? ic.Max(x => Quaternion.Angle(x.silRot, ic[0].silRot)) : -1f;
        float icK = ic.Count > 0 ? (ic.Max(x => x.camY) - ic.Min(x => x.camY)) * 1000f : -1f;
        float icG = ic.Count > 0 ? ic.Max(x => x.G) - ic.Min(x => x.G) : 0f;
        Kontrol(onceY >= 0.3f, $"N18v oncesinde silah nefes oynamasi y {F(onceY, "F3")} mm (kapi >= 0.3; olcum duyarli)");
        // 12.12: 0.023 mm dunya koordinatinda float gurultusu (nefes etkisi olsa mm mertebesi); kapi 0.05 mm
        Kontrol(ic.Count > 0 && icY <= 0.05f && icA <= 0.003f && icK <= 0.02f && icG >= 0.2f, $"N18v sabit balta incelemesinde ({ic.Count} kare): silah konum oynamasi {F(icY, "F4")} mm (kapi <= 0.05), donus {F(icA, "F4")} derece (<= 0.003), kamera y {F(icK, "F4")} mm (<= 0.02); nefes suruyor: Gogus oynamasi {F(icG)} (>= 0.2)");
    }

    // ================================================================== N18t Tut zaman asimi (Ver gelmezse 0.9 sn'de kisa birak)
    static IEnumerator N18t()
    {
        yield return Hazirla(60, true);
        int i0 = istekler.Count, e0 = olaylar.Count, ot = oturum;
        SilahInceleme.TestSabitZaman = 1.52f;
        bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
        if (!ok) { SilahInceleme.TestSabitZaman = -1f; Kontrol(false, "N18t inceleme baslamadi"); yield break; }
        yield return 45;
        int fI = Time.frameCount, eI = olaylar.Count, iI = istekler.Count;
        SilahInceleme.TestSabitZaman = -1f;
        SilahInceleme.Instance.Iptal();
        yield return 15;
        yield return Bekle(() => !SilahInceleme.Suruyor, 60);
        var ist = istekler.Skip(i0).Take(iI - i0).ToList();
        var iAl = ist.FirstOrDefault(x => x.n == SilahInceleme.NefesIstegi.Al); var iTut = ist.FirstOrDefault(x => x.n == SilahInceleme.NefesIstegi.Tut);
        if (iAl == null || iTut == null) { Kontrol(false, $"N18t 1.52'de sabit incelemede Al / Tut istegi gelmedi ({string.Join(" ", ist.Select(x => x.n))})"); yield break; }
        var ev = olaylar.Skip(e0).Take(eI - e0).Where(x => x.oturum == ot).ToList();
        var tutO = ev.FirstOrDefault(x => x.kova == "tut" && x.kare >= iAl.kare);
        Kontrol(tutO != null && tutO.kare - iAl.kare <= 1, $"N18t Al -> 'tut' {(tutO != null ? (tutO.kare - iAl.kare) + " kare" : "YOK")} (kapi <= 1)");
        var bk = ev.FirstOrDefault(x => x.kova == "birak" && x.kare > iTut.kare);
        float d1 = bk != null ? (bk.kare - iTut.kare) * KS : float.NaN, d2 = bk != null && tutO != null ? bk.k.saat - CekirdekSonu(tutO) : float.NaN;
        bool kisa = bk != null && !Uzun(bk);
        // istek bir sonraki karede islenebilir: Tut isteginden -1 / +2 kare
        bool zOk = (d1 >= 0.9f - KS - 1e-3f && d1 <= 0.9f + 2f * KS + 1e-3f) || Mathf.Abs(d2 - 0.9f) <= KS + 1e-3f;
        Kontrol(bk != null && kisa && zOk, $"N18t Ver gelmeyince kisa 'birak': Tut isteginden {F(d1)} sn (kapi 0.9 -1 / +2 kare), 'tut' cekirdek sonundan {F(d2)} sn (+- 1 kare; biri yeter), cekirdek {(bk != null ? F(Cekirdek(bk)) : "-")} (kisa < 0.75)");
        var oS = OrnBul(bk != null ? bk.kare + 2 : fI);
        Kontrol(oS != null && !oS.tut, $"N18t zaman asimindan 2 kare sonra Tutuyor {(oS != null ? oS.tut.ToString() : "-")} (kapi False)");
        var gec = istekler.Skip(iI).Where(x => x.n == SilahInceleme.NefesIstegi.Birak).ToList();
        int ikinci = olaylar.Skip(eI).Count(x => x.oturum == ot && x.kova == "birak");
        Kontrol(ikinci == 0, $"N18t zaman asimindan sonra gelen Birak istegi ({gec.Count}) ikinci 'birak' caldirmadi: {ikinci} (kapi 0)");
    }

    // ================================================================== N19 iptal (istek sozlesmesine gore)
    static IEnumerator N19()
    {
        var turlar = new (string ad, float an, bool saldiri)[] { ("tutarken_1.93", 1.93f, false), ("havada_1.70", 1.70f, false), ("saldiri_1.85", 1.85f, true), ("erken_0.70", 0.70f, false) };
        foreach (var it in turlar)
        {
            sahne = "N19_" + it.ad;
            yield return Hazirla(45, true);
            int i0 = istekler.Count, e0 = olaylar.Count;
            bool ok = SilahInceleme.Instance != null && SilahInceleme.Instance.Baslat();
            if (!ok) { Kontrol(false, $"N19 {it.ad}: inceleme baslamadi"); continue; }
            yield return Bekle(() => SilahInceleme.Suruyor && SilahInceleme.Instance.Zaman >= it.an, 120);
            float tau = SilahInceleme.Instance.Zaman; int fC = Time.frameCount;
            SilahInceleme.Instance.Iptal();
            if (it.saldiri) BaltaIstek("Hafif");
            yield return 45;
            yield return Bekle(() => !SilahInceleme.Suruyor, 90);
            yield return 15;
            N19Degerlendir(it.ad, i0, e0, fC, tau);
        }
    }

    static void N19Degerlendir(string ad, int i0, int e0, int fC, float tau)
    {
        int ot = oturum;
        var once = istekler.Skip(i0).Where(x => x.kare < fC).ToList();
        var sonra = istekler.Skip(i0).Where(x => x.kare >= fC).ToList();
        bool tutuluyordu = once.Any(x => x.n == SilahInceleme.NefesIstegi.Tut) && !once.Any(x => x.n == SilahInceleme.NefesIstegi.Ver || x.n == SilahInceleme.NefesIstegi.Birak);
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot && x.kare >= fC && x.kare <= fC + 60).ToList();
        var bir = ev.Where(x => x.kova == "birak").ToList();
        L($"BILGI N19 {ad}: iptal t {F(tau, "F3")} k{fC}; onceki istekler {string.Join(" ", once.Select(x => x.n + "@" + F(x.t, "F2")))}; sonraki {string.Join(" ", sonra.Select(x => x.n + "@" + F(x.t, "F2") + "/k" + x.kare))}; birak {Dizi(bir, 4)}");
        if (!tutuluyordu)
        {
            int tb = ev.Count(x => x.kova == "tut" || x.kova == "birak");
            bool tutGor = orn.Where(x => x.kare >= fC && x.kare <= fC + 45).Any(x => x.tut);
            Kontrol(tb == 0 && !tutGor && sonra.Count == 0, $"N19 {ad}: nefes tutulmuyordu; iptalden sonra 'tut' / 'birak' {tb} (0), Tutuyor goruldu {tutGor} (False), istek {sonra.Count} (0)");
            return;
        }
        var coz = sonra.FirstOrDefault(x => x.n == SilahInceleme.NefesIstegi.Ver || x.n == SilahInceleme.NefesIstegi.Birak);
        if (coz == null) { Kontrol(false, $"N19 {ad}: nefes tutuluyordu ama iptalden sonra Ver / Birak istegi gelmedi (B sozlesmesi)"); return; }
        var iTut = once.Last(x => x.n == SilahInceleme.NefesIstegi.Tut);
        float tutSure = (coz.kare - iTut.kare) * KS;
        bool verMi = coz.n == SilahInceleme.NefesIstegi.Ver;
        int pen = verMi ? 1 : 2;
        var bk = bir.Where(x => x.kare >= coz.kare && x.kare <= coz.kare + pen).ToList();
        if (!verMi && tutSure <= 0.3f)
            Kontrol(bir.Count == 0, $"N19 {ad}: Birak geldi, tutma {F(tutSure, "F2")} sn <= 0.3: kisa birak beklenmez, gorulen {bir.Count} (kapi 0)");
        else
        {
            bool turOk = bk.Count == 1 && (verMi ? Uzun(bk[0]) : !Uzun(bk[0]));
            Kontrol(turOk && bir.Count == 1, $"N19 {ad}: {coz.n} istegi k{coz.kare} (tutma {F(tutSure, "F2")} sn) -> 'birak' {(bk.Count > 0 ? (bk[0].kare - coz.kare) + " kare sonra, cekirdek " + F(Cekirdek(bk[0])) : "YOK")}; toplam birak {bir.Count} (kapi: {(verMi ? "Ver -> uzun, <= 1 kare" : "Birak -> kisa, <= 2 kare")}, tek)");
        }
        var o2 = OrnBul(coz.kare + 2);
        Kontrol(o2 != null && !o2.tut, $"N19 {ad}: cozumden 2 kare sonra Tutuyor {(o2 != null ? o2.tut.ToString() : "-")} (kapi False)");
    }

    // ================================================================== N20 balta eforlari
    static IEnumerator N20()
    {
        yield return Hazirla(45, true);
        var b = gm.Balta;
        if (b == null || !(SilahTemel.Eldeki is Balta)) { Kontrol(false, "N20 elde balta yok"); yield break; }
        int ot = oturum; float d0 = fpc.Dayaniklilik; int k0 = Time.frameCount;
        BaltaIstek("Agir");
        yield return Bekle(() => b.Savuruyor, 10);
        yield return Bekle(() => !b.Savuruyor, 90);
        yield return 20;
        BaltaIstek("Agir");
        yield return Bekle(() => b.Savuruyor && b.DarbeZamani >= 0.55f, 60);
        BaltaIstek("Agir");
        yield return Bekle(() => b.Savuruyor && b.DarbeZamani < 0.2f, 20);
        yield return Bekle(() => !b.Savuruyor, 90);
        yield return 20;
        int kAgir = Time.frameCount;
        for (int i = 0; i < 6; i++) { BaltaIstek("Hafif"); yield return 10; }
        yield return Bekle(() => !b.Savuruyor, 60);
        yield return 30;
        N20Degerlendir(ot, k0, kAgir, Time.frameCount, d0);
    }

    static void N20Degerlendir(int ot, int k0, int kAgir, int k1, float d0)
    {
        var bas = new List<int>();
        Orn onc = null;
        foreach (var o in orn)
        {
            if (o.kare < k0 || o.kare > kAgir) continue;
            if (onc != null && o.savur && (!onc.savur || o.darbeZ < onc.darbeZ - 0.001f)) bas.Add(o.kare);
            onc = o;
        }
        var ev = olaylar.Where(x => x.oturum == ot && x.kare >= k0 && x.kare <= k1).ToList();
        Kontrol(bas.Count == 3, $"N20 agir savurus baslangici {bas.Count} (kapi 3: tek + zincirli cift) k{string.Join(" k", bas)}");
        int alSay = bas.Count(sb2 => ev.Any(x => x.kova == "efor_al" && x.kare == sb2));
        bool zincirde = bas.Count == 3 && ev.Any(x => x.kova == "efor_al" && x.kare == bas[2]);
        Kontrol(alSay >= 2 && zincirde, $"N20 kurma 'efor_al' savurus karesinde {alSay}/{bas.Count} (kapi >= 2), zincirli agirda {zincirde} (kapi True)");
        var at = atesler.Where(x => x.balta && x.kare >= k0 && x.kare <= kAgir).Select(x => x.kare).ToList();
        int agirSay = at.Count(ak => ev.Any(x => x.kova == "efor_agir" && x.kare == ak));
        Kontrol(at.Count == 3 && agirSay == 3, $"N20 AtesEdildi karesinde 'efor_agir' {agirSay}/{at.Count} (kapi 3/3)");
        var efor = ev.Where(x => x.kova.StartsWith("efor_")).ToList();
        var ihlal = new List<string>();
        foreach (var ef in efor)
        {
            float bitis = CekirdekSonu(ef) + 0.15f;
            foreach (var r in ev) if (Nefesli(r) && (AlMi(r) || VerMi(r)) && r.k.saat >= ef.k.saat && r.k.saat <= bitis) ihlal.Add(ef.kova + ">" + r.kova + "@" + F(r.k.saat - ef.k.saat, "F2"));
        }
        Kontrol(ihlal.Count == 0, $"N20 efor basi - efor cekirdek sonu + 0.15 sn arasinda Al/Ver {ihlal.Count} (kapi 0) {string.Join(" ", ihlal.Take(5))}");
        var haf = ev.Where(x => x.kova == "efor_hafif" && x.kare > kAgir).ToList();
        var tumEfor = efor.OrderBy(x => x.k.saat).ToList();
        float enAra = float.MaxValue;
        foreach (var h in haf)
        {
            var oe = tumEfor.LastOrDefault(x => x.k.saat < h.k.saat - 1e-4f);
            if (oe != null) enAra = Mathf.Min(enAra, h.k.saat - oe.k.saat);
        }
        Kontrol(haf.Count >= 2 && haf.Count <= 6 && (enAra >= 0.35f - 1e-3f || enAra == float.MaxValue), $"N20 6 hafif savurusta 'efor_hafif' {haf.Count} (kapi 2-6), onceki efordan en kisa ara {(enAra == float.MaxValue ? "-" : F(enAra))} sn (kapi >= 0.35)");
        Kontrol(fpc.Dayaniklilik == d0, $"N20 savuruslar Dayaniklilik'a dokunmadi: {F(d0, "F4")} -> {F(fpc.Dayaniklilik, "F4")}");
    }

    // ================================================================== N27 dalga temizlendi rahatlamasi + yavas cekim
    static IEnumerator N27()
    {
        yield return Hazirla(30, true);
        int ot = oturum;
        yield return Bekle(() => Time.time - oturumBas > 11f && !olaylar.Any(x => x.oturum == ot && x.kova == "rahatlama" && Time.time - x.zaman < 11f), 450);
        yield return YeniOlayBekle(Nefesli, 240);
        yield return 10;
        var hedef = AboneBul(typeof(GameManager), "DalgaYuklendi");
        if (hedef.Count == 0) { Kontrol(false, "N27 OyuncuNefesi GameManager.DalgaYuklendi'ye abone degil"); yield break; }
        int e0 = olaylar.Count, f0 = Time.frameCount, kes0 = OyuncuNefesi.KesmeSayisi;
        foreach (var d in hedef) d.DynamicInvoke(gm.DalgaIndeksi, true);
        ZamanDurdurma.Baslat(0.30f, 0.35f);
        // 14.12: test bilerek bir nefesin ortasinda tetikler; o nefesin sonmesi tek kesme sayilir, sonrasinda ic cekis kesilmemeli (spec: "not stomped")
        yield return 3;
        int kes3 = OyuncuNefesi.KesmeSayisi;
        yield return 87;
        var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
        var rah = ev.FirstOrDefault(x => x.kova == "rahatlama");
        Kontrol(rah != null && rah.kare - f0 <= 2, $"N27 DalgaYuklendi(_, true) + ZamanDurdurma(0.30, 0.35): 'rahatlama' {(rah != null ? (rah.kare - f0) + " kare sonra" : "YOK")} (kapi <= 2 kare)");
        if (rah != null)
        {
            float cs = CekirdekSonu(rah);
            var ust = ev.Where(x => x != rah && Nefesli(x) && x.k.saat > rah.k.saat && x.k.saat < cs).ToList();
            int kesOnce = kes3 - kes0, kes = OyuncuNefesi.KesmeSayisi - kes3;
            // -ntEskiKapi: 13.12 tanimi (tetikte sonen nefes de kesme sayilir, toplam 0)
            if (eskiKapi) Kontrol(ust.Count == 0 && kes + kesOnce == 0, $"N27 (ESKI KAPI) rahatlama kesilmedi: baska baslangic {ust.Count}, KesmeSayisi toplam +{kes + kesOnce} (kapi 0 / 0)");
            else Kontrol(ust.Count == 0 && kes == 0 && kesOnce <= 1, $"N27 rahatlama kesilmedi: cekirdek sonuna ({F(cs - rah.k.saat, "F2")} sn) kadar baska baslangic {ust.Count}, ic cekis basladiktan sonra KesmeSayisi +{kes}, tetikte sonen nefes {kesOnce} (kapi 0 / 0 / <= 1)");
        }
        var yv = new List<float>(); int pufYavas = 0;
        for (int k = f0 + 1; k <= f0 + 90; k++)
        {
            var o = OrnBul(k); var op = OrnBul(k - 1);
            if (o == null || op == null) continue;
            if (o.ts > 0.3f && o.ts < 0.4f) yv.Add(o.saat - op.saat);
            if (o.ts < 0.5f && o.puf >= 0 && op.puf >= 0 && o.puf != op.puf) pufYavas++;
        }
        float enS = yv.Count > 0 ? yv.Max(x => Mathf.Abs(x - KS)) : float.NaN;
        Kontrol(yv.Count > 0 && enS <= 1e-4f, $"N27 timeScale 0.35 iken ({yv.Count} kare) SesSaati kare basi ilerleme 1/30'dan en cok {F(enS, "E2")} sapti (kapi <= 1e-4)");
        Kontrol(pufYavas == 0, $"N27 yavas cekimde buhar puf baslangici {pufYavas} (kapi 0)");
    }

    // ================================================================== N30 son vuruslar (kayip, zafer)
    static IEnumerator N30()
    {
        yield return Hazirla(60, true);
        var zf = typeof(ZaferSahnesi).GetField("zaferAktif", SO);
        for (int v = 0; v < 2; v++)
        {
            yield return YeniOlayBekle(Nefesli, 240);
            yield return 10;
            int ot = oturum; int e0 = olaylar.Count, f0 = Time.frameCount;
            if (v == 0) Arka(typeof(KayipSahnesi), null, "Aktif", true); else zf.SetValue(null, true);
            yield return 120;
            if (v == 0) Arka(typeof(KayipSahnesi), null, "Aktif", false); else zf.SetValue(null, false);
            var ev = olaylar.Skip(e0).Where(x => x.oturum == ot).ToList();
            if (v == 0)
            {
                var irk = ev.FirstOrDefault(x => x.kova == "irkilme");
                var tit = ev.FirstOrDefault(x => x.kova == "titrek" && irk != null && x.kare > irk.kare);
                float g1 = tit != null ? tit.zaman - (irk.zaman + CekirdekSonuSure(irk)) : float.NaN, g2 = tit != null ? tit.zaman - (irk.zaman + DosyaSure(irk)) : float.NaN;
                Kontrol(irk != null && irk.kare - f0 <= 2, $"N30 kayip: 'irkilme' {(irk != null ? (irk.kare - f0) + " kare sonra" : "YOK")} (kapi <= 2)");
                Kontrol(tit != null && (Mathf.Abs(g1 - 0.35f) <= 0.07f || Mathf.Abs(g2 - 0.35f) <= 0.07f), $"N30 kayip: 'titrek' irkilme cekirdek sonundan {F(g1)} sn, dosya sonundan {F(g2)} sn (kapi biri 0.35 +- 0.07)");
                Kontrol(ev.Count == 2, $"N30 kayip: 4 sn'de olaylar {Dizi(ev, 6)} (kapi yalniz irkilme + titrek, sonra sessiz)");
            }
            else
            {
                var rah = ev.FirstOrDefault();
                Kontrol(rah != null && rah.kova == "rahatlama" && rah.kare - f0 <= 2 && ev.Count == 1, $"N30 zafer: olaylar {Dizi(ev, 6)}, ilki {(rah != null ? (rah.kare - f0) + " kare sonra" : "-")} (kapi yalniz 'rahatlama' <= 2 kare, sonra sessiz)");
            }
            yield return 60;
        }
    }

    // ================================================================== N31 buhar: her duyulan verisle
    static IEnumerator N31()
    {
        var oy = OrtamYonetmeni.Aktif;
        var kf = typeof(OrtamYonetmeni).GetField("kis", O);
        if (oy == null || kf == null) { Kontrol(false, $"N31 OrtamYonetmeni {(oy != null)} / kis alani {(kf != null)}"); yield break; }
        eskiKis = (bool)kf.GetValue(oy); kisDegisti = true;
        kf.SetValue(oy, true);
        yield return Hazirla(30, true);
        int ot = oturum; int k0 = Time.frameCount;
        yield return 360;
        kosuAlani = true; girdi.move = new Vector2(0f, 1f); girdi.sprint = true;
        yield return 180;
        girdi.move = Vector2.zero; girdi.sprint = false; kosuAlani = false;
        yield return 120;
        int k1 = Time.frameCount;
        kf.SetValue(oy, eskiKis); kisDegisti = false;
        N31Degerlendir(ot, k0, k1);
    }

    static void N31Degerlendir(int ot, int k0, int k1)
    {
        var pen = orn.Where(x => x.oturum == ot && x.kare >= k0 && x.kare <= k1).ToList();
        bool sayacVar = pen.Any(x => x.puf >= 0);
        var veris = new List<(float t, float ts)>(); var puflar = new List<float>();
        int sonArtis = -100;
        for (int i = 1; i < pen.Count; i++)
        {
            var o = pen[i]; var op = pen[i - 1];
            if (o.kare != op.kare + 1) continue;
            if (o.verme > op.verme) veris.Add((o.zaman, o.ts));
            if (sayacVar) { if (o.puf > op.puf) puflar.Add(o.sonPuf >= 0f ? o.sonPuf : o.zaman); }
            else if (o.parcacik > op.parcacik && op.parcacik >= 0) { if (o.kare - sonArtis > 3) puflar.Add(o.zaman); sonArtis = o.kare; }
        }
        var gec = new List<float>(); int yetim = 0;
        foreach (float p in puflar)
        {
            var onceki = veris.Where(x => x.t <= p + 1e-4f).Select(x => x.t).DefaultIfEmpty(float.NaN).Max();
            if (float.IsNaN(onceki) || p - onceki > 0.15f) { yetim++; continue; }
            gec.Add(p - onceki);
        }
        int sayilan = veris.Count(x => x.ts >= 0.5f && x.t <= pen.Last().zaman - 0.2f);
        float oran = sayilan > 0 ? puflar.Count / (float)sayilan : 0f;
        string yontem = sayacVar ? "OrtamYonetmeni.PufSayisi / SonPufZamani" : "parcacik sayisi (PufSayisi yok)";
        Kontrol(gec.Count > 0 && gec.All(x => x >= 0.05f - 1e-3f && x <= 0.12f + 1e-3f), $"N31 buhar ({yontem}): veristen puf baslangicina {string.Join(" ", gec.Take(12).Select(x => F(x, "F3")))} sn ({gec.Count}; kapi hepsi 0.05-0.12)");
        Kontrol(yetim == 0, $"N31 onceki 0.15 sn'de verisi olmayan puf {yetim} (kapi 0)");
        Kontrol(oran >= 0.95f, $"N31 puf / duyulan veris {puflar.Count}/{sayilan} = {F(oran)} (kapi >= 0.95)");
    }

    // ================================================================== N32 butun kosu
    static IEnumerator N32()
    {
        N32Degerlendir();
        yield return 1;
    }

    static void N32Degerlendir()
    {
        int ihlal = 0, onAlim = 0; var ornekler = new List<string>(); var onOrnek = new List<string>(); int eforIhlal = 0; var eforOrnek = new List<string>(); int enCok60 = 0;
        foreach (var grup in olaylar.GroupBy(x => x.oturum))
        {
            var nf = grup.Where(Nefesli).ToList();
            for (int i = 1; i < nf.Count; i++)
            {
                float ara = Mathf.Max(nf[i].k.saat - nf[i - 1].k.saat, nf[i].zaman - nf[i - 1].zaman);
                if (ara >= 0.20f - 1e-3f) continue;
                // ritim (oncelik 0) erken baslarsa makineli nefes; vurusun (oncelik > 0) kesmesi A 4.1'e gore izinli, yalniz bilgi
                if (nf[i].k.oncelik == 0) { ihlal++; if (ornekler.Count < 6) ornekler.Add($"{nf[i - 1].kova}>{nf[i].kova}@k{nf[i].kare}({nf[i].sahne}) {F(ara, "F3")}"); }
                else { onAlim++; if (onOrnek.Count < 6) onOrnek.Add($"{nf[i - 1].kova}>{nf[i].kova}@k{nf[i].kare}({nf[i].sahne}) {F(ara, "F3")}"); }
            }
            var ef = grup.Where(x => x.kova.StartsWith("efor_")).ToList();
            for (int i = 1; i < ef.Count; i++)
            {
                if (ef[i].kova != "efor_hafif") continue;
                float ara = Mathf.Max(ef[i].k.saat - ef[i - 1].k.saat, ef[i].zaman - ef[i - 1].zaman);
                if (ara < 0.35f - 1e-3f) { eforIhlal++; if (eforOrnek.Count < 4) eforOrnek.Add($"{ef[i - 1].kova}>{ef[i].kova}@k{ef[i].kare} {F(ara, "F3")}"); }
            }
            int j0 = 0;
            for (int i = 0; i < nf.Count; i++)
            {
                while (nf[i].zaman - nf[j0].zaman > 60f) j0++;
                enCok60 = Math.Max(enCok60, i - j0 + 1);
            }
        }
        Kontrol(ihlal == 0, $"N32 nefes baslangiclari arasi >= 0.20 sn (ritim baslangici): ihlal {ihlal} (kapi 0) {string.Join("; ", ornekler)}");
        L($"BILGI N32 0.20 sn'den yakin vurus kesmesi (tukenis / inceleme Al / kukreme vb. oncelikli): {onAlim} {string.Join("; ", onOrnek)}");
        Kontrol(eforIhlal == 0, $"N32 hafif efor onceki efordan >= 0.35 sn: ihlal {eforIhlal} (kapi 0; agir muaf) {string.Join("; ", eforOrnek)}");
        Kontrol(enCok60 <= 124, $"N32 herhangi 60 sn'de nefes baslangici en cok {enCok60} (kapi <= 124)");
        int cak = cakismaToplam + OyuncuNefesi.CakismaSayisi;
        Kontrol(cak == 0, $"N32 CakismaSayisi toplam {cak} (kapi 0)");
        // yorgunken HUD kosu karti Gogus'le atar
        var h0 = new List<float>(); var g0 = new List<float>(); var h1 = new List<float>(); var g1 = new List<float>();
        for (int i = 1; i < orn.Count; i++)
        {
            var o = orn[i]; var op = orn[i - 1];
            if (!o.Y || !o.etkin || o.kapali || o.hud < 0f || o.dur || o.oturum != op.oturum || o.kare != op.kare + 1) continue;
            h0.Add(o.hud); g0.Add(o.G); h1.Add(o.hud); g1.Add(op.G);
        }
        float r0 = Pearson(h0, g0), r1 = Pearson(h1, g1);
        float rh = Mathf.Max(float.IsNaN(r0) ? -1f : r0, float.IsNaN(r1) ? -1f : r1);
        Kontrol(rh >= 0.9f, $"N32 yorgunken HUD kosu karti parlakligi - Gogus Pearson r: ayni kare {F(r0)}, bir kare gecikmeli {F(r1)} ({h0.Count} kare; kapi en iyisi >= 0.90)");
        // ayakta kamera gogsu Gogus'u izler (N1 penceresi)
        var c0 = new List<float>(); var q0 = new List<float>(); var c1 = new List<float>(); var q1 = new List<float>();
        for (int i = 1; i < orn.Count; i++)
        {
            var o = orn[i]; var op = orn[i - 1];
            if (o.kare <= n1Bas || o.kare > n1Son || o.oturum != n1Oturum || o.kare != op.kare + 1) continue;
            c0.Add(o.camY); q0.Add(2f * o.G - 1f); c1.Add(o.camY); q1.Add(2f * op.G - 1f);
        }
        float rc0 = Pearson(c0, q0), rc1 = Pearson(c1, q1);
        float rc = Mathf.Max(float.IsNaN(rc0) ? -1f : rc0, float.IsNaN(rc1) ? -1f : rc1);
        Kontrol(rc >= 0.9f, $"N32 ayakta HareketHissi.SonKonum.y - (2 Gogus - 1) Pearson r: ayni kare {F(rc0)}, bir kare gecikmeli {F(rc1)} ({c0.Count} kare, N1 penceresi; kapi en iyisi >= 0.90)");
        Kontrol(gunlukHata == 0, $"N32 Error / Exception / Assert gunlugu {gunlukHata} (kapi 0)");
        L($"BILGI N32 toplam nefes olayi {olaylar.Count}, oturum {oturum + 1}, istek {istekler.Count}, kare {orn.Count}");
    }

    // ================================================================== N14 ana menu
    static IEnumerator N14()
    {
        Guvenli();
        SceneManager.LoadScene("AnaMenu");
        yield return 5;
        int e0 = olaylar.Count;
        yield return 85;
        int nSes = Object.FindObjectsOfType<AudioSource>(true).Count(x => x != null && x.name.StartsWith("SesNefes"));
        int nBil = Object.FindObjectsOfType<OyuncuNefesi>(true).Length;
        int nOl = olaylar.Count - e0;
        Kontrol(OyuncuNefesi.Etkin == null && nSes == 0 && nBil == 0 && nOl == 0, $"N14 AnaMenu 90 kare: Etkin {(OyuncuNefesi.Etkin != null ? "DOLU" : "bos")}, OyuncuNefesi {nBil}, SesNefes* {nSes}, olay {nOl} (kapi bos / 0 / 0 / 0; sahne {SceneManager.GetActiveScene().name})");
    }
}
