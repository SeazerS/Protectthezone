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
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 Fable A3-asgari kapilari (inceleme hissi). Inceleme her karede (30 fps) olculur.
// Ses ani = klibin baslangici + klipteki tik (wav'dan: pencerede tepeden -6 dB atak) / perde. Kapilar:
//   H-O titreme ani = ses tiki (<= 1 kare); H-K keles kurma kolu cekme / birakma = sesin tiklari (<= 1 kare), zarf sesin icinde;
//   H-P1 pompali horoz kuruldugu kare = tik (<= 1 kare), H-P2 2.05 pompa sesi yok; H-B bos namluda tik yok;
//   H-N nisan kaymasi 0; H-T titreme genligi ve 0.6 sn sonraki degeri (yerinde + tek basina) < 0.001 derece; H-D duraklatmada titreme yok;
//   H-S iptal / devirde inceleme sesleri olceksiz 0.08 sn'de soner (0.08'i gecen ilk karede 0); H-R perde Cal2B'den once (havuz bitisi = klip / perde).
//   H-BD (yalniz bilgi): balta ikinci yuze donusunde 2.25 cevresindeki aci hizi (dur-kalk kalemi geri alindi).
// -ihOut <klasor>. Ciktilar: sonuc.txt, olcum.csv (her kare), olaylar.csv (ses + titreme olaylari)
public static class InceleHis0812
{
    static string cikti;
    static int kare, hata, bekle;
    static IEnumerator akis;
    static readonly StringBuilder sb = new StringBuilder(), csv = new StringBuilder(), ocsv = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    const float Kare = 1f / 30f, Pay = 1e-3f;
    static GameManager gm;
    static FirstPersonController fpc;
    static string seri = "-";

    class SesO { public string seri, ad; public float incT, zaman, olceksiz, perde = -1f, sure = -1f, uzunluk; public int kare; }
    class TitO { public string seri, ad; public float egim, yatma, incT, zaman; public int kare; }
    class Orn { public int kare; public float zaman, incT, dt, udt, surgu, horozSol, horozSag, bolt; public Vector3 d; public float D => d.magnitude; public Quaternion bIz, bModel; }
    static readonly List<SesO> sesler = new List<SesO>();
    static readonly List<TitO> titler = new List<TitO>();
    static readonly List<Orn> orn = new List<Orn>();
    static readonly Dictionary<string, float> atak = new Dictionary<string, float>();

    // titreme -> sesi (klip adi, atak anahtari, perde)
    static readonly (string tit, string ses, string atak, float perde)[] Esler =
    {
        ("kurma_birak", "silah_kaldir_keles", "keles_birak", 1f),
        ("sarjor_tik", "magnum_horoz", "horoz", 1.35f),
        ("horoz_sol", "magnum_horoz", "horoz", 0.9f),
        ("horoz_sag", "magnum_horoz", "horoz", 0.86f),
        ("surgu_ac", "surgu_ac", "surgu_ac", 1f),
        ("surgu_kapa", "surgu_kapa", "surgu_kapa", 1f),
        ("suzme_sonu", "balta_suzme", "balta_son", 1f),
        ("yakalama", "magnum_horoz", "horoz", 1f),
        // 11.12 gece balta firlatma koreografisi: sol el kavrama + yakalama titremeleri baltaCek sesiyle
        ("kavrama", "balta_cek", "balta_cek", 1.1f),
        ("balta_yakalama", "balta_cek", "balta_cek", 1f),
    };

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.time:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);
    static string F(float v, string f = "F3") => v.ToString(f, IC);

    public static void Run()
    {
        cikti = Arg("-ihOut") ?? "E:/ptz_out/a3_08_12/his";
        Directory.CreateDirectory(cikti);
        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/KarantinaSokagi.unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        SilahInceleme.SesOlayi += (ad, zt) => sesler.Add(new SesO { seri = seri, ad = ad, incT = zt, zaman = Time.time, olceksiz = Time.unscaledTime, kare = kare });
        SilahInceleme.TitretOlayi += (ad, e, y, zt) => titler.Add(new TitO { seri = seri, ad = ad, egim = e, yatma = y, incT = zt, zaman = Time.time, kare = kare });
        csv.AppendLine("seri,kare,zaman,inc_t,dt,udt,darbe_x,darbe_y,darbe_z,darbe,surgu_mm,horoz_sol,horoz_sag,bolt_z");
        ocsv.AppendLine("seri,tur,ad,inc_t,zaman,kare,egim,yatma,perde,sure");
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
            if (kare < 45) return;
            if (akis == null) { Kur(); akis = Akis(); }
            if (bekle > 0) { bekle--; return; }
            if (!akis.MoveNext()) { Bitir(); return; }
            if (akis.Current is int n) bekle = Math.Max(0, n - 1);
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        File.WriteAllText(Path.Combine(cikti, "olcum.csv"), csv.ToString());
        foreach (var s in sesler) ocsv.AppendLine(string.Join(",", s.seri, "ses", s.ad, F(s.incT), F(s.zaman), s.kare.ToString(IC), "", "", F(s.perde, "F2"), F(s.sure, "F4")));
        foreach (var t in titler) ocsv.AppendLine(string.Join(",", t.seri, "titreme", t.ad, F(t.incT), F(t.zaman), t.kare.ToString(IC), F(t.egim, "F2"), F(t.yatma, "F2"), "", ""));
        File.WriteAllText(Path.Combine(cikti, "olaylar.csv"), ocsv.ToString());
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static void Kur()
    {
        gm = GameManager.Instance;
        fpc = Object.FindObjectOfType<FirstPersonController>();
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        fpc.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).SetValue(fpc, 0f);
        var g = Object.FindObjectOfType<GeceGunduzSistemi>();
        if (g != null) { g.saatDursun = true; g.Saat = 23f; }
    }

    // ---------------------------------------------------------------- klipteki tik anlari (wav, 16 bit mono / cok kanal ortalama)
    static float[] Zarf(string ad, out float adim)
    {
        adim = 0.005f;
        var b = File.ReadAllBytes(Path.Combine(Application.dataPath, "Audio/Uretilen/" + ad + ".wav"));
        int kanal = 1, hiz = 44100, bit = 16, veri = -1, boy = 0;
        for (int p = 12; p + 8 <= b.Length;)
        {
            string id = Encoding.ASCII.GetString(b, p, 4);
            int n = BitConverter.ToInt32(b, p + 4);
            if (id == "fmt ") { kanal = BitConverter.ToInt16(b, p + 10); hiz = BitConverter.ToInt32(b, p + 12); bit = BitConverter.ToInt16(b, p + 22); }
            else if (id == "data") { veri = p + 8; boy = Math.Min(n, b.Length - veri); break; }
            p += 8 + n + (n & 1);
        }
        if (veri < 0 || bit != 16) return new float[0];
        int ornekSay = boy / 2 / kanal;
        int hop = Mathf.RoundToInt(hiz * 0.005f);
        var z = new List<float>();
        for (int i = 0; i + hop <= ornekSay; i += hop)
        {
            double top = 0;
            for (int j = i; j < i + hop; j++)
            {
                float x = 0f;
                for (int c = 0; c < kanal; c++) x += BitConverter.ToInt16(b, veri + (j * kanal + c) * 2) / 32768f;
                x /= kanal;
                top += x * x;
            }
            z.Add(20f * Mathf.Log10(Mathf.Sqrt((float)(top / hop)) + 1e-9f));
        }
        return z.ToArray();
    }

    static float Atak(string ad, float a, float b)
    {
        var z = Zarf(ad, out float adim);
        int i0 = Mathf.FloorToInt(a / adim), i1 = Math.Min(z.Length - 1, Mathf.FloorToInt(b / adim));
        if (z.Length == 0 || i0 > i1) return -1f;
        float tepe = float.MinValue;
        for (int i = i0; i <= i1; i++) tepe = Mathf.Max(tepe, z[i]);
        for (int i = i0; i <= i1; i++) if (z[i] >= tepe - 6f) return i * adim;
        return -1f;
    }

    static void TikTablosu()
    {
        atak["keles_cek"] = Atak("silah_kaldir_keles", 0f, 0.2f);
        atak["keles_birak"] = Atak("silah_kaldir_keles", 0.2f, 0.4f);
        atak["horoz"] = Atak("magnum_horoz", 0f, 0.13f);
        atak["surgu_ac"] = Atak("surgu_ac", 0f, 0.28f);
        atak["surgu_kapa"] = Atak("surgu_kapa", 0f, 0.26f);
        atak["balta_son"] = Atak("balta_suzme", 0.67f, 0.78f);
        atak["balta_cek"] = Atak("balta_cek", 0f, 0.25f);
        L("BILGI klip tik anlari (wav, -6 dB atak): " + string.Join(", ", atak.Select(x => x.Key + " " + F(x.Value))));
        Kontrol(atak.Values.All(v => v >= 0f), "tik tablosu wav'lardan okundu");
    }

    // ---------------------------------------------------------------- olcum
    static SilahTemel S => SilahTemel.Eldeki;
    static Transform Bul(Transform k, string ad) => k == null ? null : k.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == ad);
    static SilahMekanik Mekanik() => S != null ? S.GetComponent<SilahMekanik>() : null;
    static Transform surguT, hSolT, hSagT;
    static Vector3 surguTaban;
    static Quaternion hSolTaban, hSagTaban;

    static Transform baltaModel;

    static void MekanikHazirla()
    {
        // balta: en buyuk orgu (kafa + sap) ekranda donen govde
        baltaModel = S is Balta ? S.GetComponentsInChildren<MeshRenderer>(false).OrderByDescending(r => r.bounds.size.magnitude).Select(r => r.transform).FirstOrDefault() : null;
        surguT = Bul(S.transform, "Surgu"); hSolT = Bul(S.transform, "HorozSol"); hSagT = Bul(S.transform, "HorozSag");
        if (surguT != null) surguTaban = surguT.localPosition;
        if (hSolT != null) hSolTaban = hSolT.localRotation;
        if (hSagT != null) hSagTaban = hSagT.localRotation;
    }

    static void Ornekle()
    {
        var si = SilahInceleme.Instance;
        var o = new Orn { kare = kare, zaman = Time.time, incT = SilahInceleme.Suruyor ? si.Zaman : -1f, dt = Time.deltaTime, udt = Time.unscaledDeltaTime, d = KameraTepmesi.Instance.Darbe };
        if (surguT != null) o.surgu = surguT.parent.TransformVector(surguT.localPosition - surguTaban).magnitude * 1000f;
        if (hSolT != null) o.horozSol = Quaternion.Angle(hSolTaban, hSolT.localRotation);
        if (hSagT != null) o.horozSag = Quaternion.Angle(hSagTaban, hSagT.localRotation);
        if (S is Sniper) o.bolt = si.SurguZ;
        if (S is Balta)
        {
            var bk = S.GetComponent<BaltaKollari>();
            if (bk != null) o.bIz = bk.SonPoz.donus;
            if (baltaModel != null) o.bModel = Quaternion.Inverse(gm.benimCam.transform.rotation) * baltaModel.rotation;
        }
        orn.Add(o);
        csv.AppendLine(string.Join(",", seri, o.kare.ToString(IC), F(o.zaman, "F4"), F(o.incT, "F4"), F(o.dt, "F4"), F(o.udt, "F4"), F(o.d.x, "F5"), F(o.d.y, "F5"), F(o.d.z, "F5"),
            F(o.D, "F5"), F(o.surgu, "F2"), F(o.horozSol, "F2"), F(o.horozSag, "F2"), F(o.bolt, "F4")));
        foreach (var s in sesler) if (s.perde < 0f) PerdeOlc(s);
    }

    static List<(AudioSource a, float bitis)> Havuz()
    {
        var ka = typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null) as AudioSource[];
        var bi = typeof(SesCalar).GetField("bitisler", SO).GetValue(null) as float[];
        var l = new List<(AudioSource, float)>();
        if (ka != null && bi != null) for (int i = 0; i < ka.Length; i++) if (ka[i] != null) l.Add((ka[i], bi[i]));
        return l;
    }

    // sesin havuzdaki kaynagi: perde ve bitis suresi (bitis = baslangic + klip / perde ise perde calmadan once verilmis)
    static void PerdeOlc(SesO s)
    {
        var h = Havuz().Where(x => x.a.clip != null && x.a.clip.name == s.ad).OrderByDescending(x => x.bitis).FirstOrDefault();
        if (h.a == null) { s.perde = 0f; return; }
        s.perde = h.a.pitch; s.sure = h.bitis - s.olceksiz; s.uzunluk = h.a.clip.length;
    }

    static (float yaw, float pitch) Nisan() => (fpc.transform.eulerAngles.y, (float)typeof(FirstPersonController).GetField("_cinemachineTargetPitch", O).GetValue(fpc));
    static void Doldur() { var s = S; typeof(SilahTemel).GetField("kalanMermi", O).SetValue(s, s.sarjorMermi); s.atesEdebilirMi = true; }
    static void Ates() { Doldur(); Cagir(S, "TetikCek"); }

    static IEnumerator Sec(int w)
    {
        gm.SilahiAnindaDegistir(w);
        yield return 40;
        Doldur();
        if (w == 1 && Mekanik() != null) Mekanik().SarjorBitti();
        yield return 3;
    }

    static readonly string[] Adlar = { "keles", "pompali", "magnum", "sniper", "balta" };

    // ---------------------------------------------------------------- akis
    static IEnumerator Akis()
    {
        Kontrol(SilahInceleme.Instance != null && KameraTepmesi.Instance != null, "SilahInceleme ve KameraTepmesi var");
        TikTablosu();
        foreach (int w in new[] { 0, 1, 3, 4, 2 }) { var e = Tam(w); while (e.MoveNext()) yield return e.Current; }
        var e2 = BosNamlu(); while (e2.MoveNext()) yield return e2.Current;
        e2 = TitretTek(); while (e2.MoveNext()) yield return e2.Current;
        e2 = Duraklatma(); while (e2.MoveNext()) yield return e2.Current;
        foreach (var (ad, w, an, tur) in new[] { ("keles_iptal", 0, 0.70f, 0), ("keles_devir", 0, 0.70f, 1), ("pompali_iptal", 1, 1.72f, 0), ("magnum_iptal", 2, 0.8f, 0), ("sniper_ates", 3, 0.95f, 2), ("balta_iptal", 4, 1.2f, 0) })
        {
            var e = Sonme(ad, w, an, tur); while (e.MoveNext()) yield return e.Current;
        }
    }

    // tam inceleme: olay / ses / titreme, nisan, perde
    static IEnumerator Tam(int w)
    {
        var e = Sec(w); while (e.MoveNext()) yield return e.Current;
        seri = Adlar[w];
        var si = SilahInceleme.Instance;
        MekanikHazirla();
        orn.Clear();
        var n0 = Nisan();
        float sure = SilahInceleme.Sure(S);
        Kontrol(si.Baslat(), $"{seri}: inceleme basladi (sure {F(sure, "F2")} sn)");
        int guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 200) { Ornekle(); yield return 1; }
        for (int j = 0; j < 27; j++) { Ornekle(); yield return 1; }
        var n1 = Nisan();
        var ss = sesler.Where(s => s.seri == seri).ToList();
        var tt = titler.Where(t => t.seri == seri).ToList();
        L($"BILGI {seri}: sesler {string.Join(", ", ss.Select(s => s.ad + "@" + F(s.incT)))}; titremeler {string.Join(", ", tt.Select(t => t.ad + "@" + F(t.incT) + "(" + F(t.egim, "F2") + "/" + F(t.yatma, "F2") + ")"))}");

        // H-O titreme ani = ses tiki
        foreach (var t in tt)
        {
            var es = Esler.FirstOrDefault(x => x.tit == t.ad);
            if (es.tit == null) continue;
            var aday = ss.Where(s => s.ad == es.ses).OrderBy(s => Mathf.Abs(s.incT + atak[es.atak] / es.perde - t.incT)).FirstOrDefault();
            float tik = aday != null ? aday.incT + atak[es.atak] / es.perde : -9f;
            float fk = (t.incT - tik) / Kare;
            Kontrol(aday != null && Mathf.Abs(fk) <= 1f + Pay, $"H-O {seri} titreme {t.ad} {F(t.incT)} sn, ses tiki {F(tik)} sn ({es.ses} {(aday != null ? F(aday.incT) : "-")} + {F(atak[es.atak])} / {F(es.perde, "F2")}); fark {F(fk, "F2")} kare (kapi <= 1)");
        }
        // bitiste oturma titremesi
        var bt = tt.Where(t => t.ad == "bitis").ToList();
        Kontrol(bt.Count == 1 && bt[0].incT >= sure - Pay, $"H-O {seri} bitiste oturma titremesi {bt.Count} kez, {(bt.Count > 0 ? F(bt[0].incT) : "-")} sn (sure {F(sure, "F2")})");

        // H-T yerinde: genlik ve 0.6 sn sonrasi
        foreach (var t in tt)
        {
            float tepe = orn.Where(o => o.zaman >= t.zaman - Pay && o.zaman <= t.zaman + 0.25f).Select(o => o.D).DefaultIfEmpty(0f).Max();
            var o6 = orn.FirstOrDefault(o => o.zaman >= t.zaman + 0.6f - Pay);
            bool arada = tt.Any(u => u.zaman > t.zaman + Pay && u.zaman <= t.zaman + 0.6f + Pay);
            string sat = $"H-T {seri} yerinde {t.ad} ({F(t.egim, "F2")}/{F(t.yatma, "F2")}): tepe {F(tepe)} derece, 0.6 sn sonra {(o6 != null ? F(o6.D, "F6") : "-")} derece";
            if (arada) L("BILGI " + sat + " (0.6 sn icinde baska titreme var)");
            else Kontrol(o6 != null && o6.D < 0.001f, sat + " (kapi < 0.001)");
        }

        // H-N nisan kaymasi
        float dy = Mathf.Abs(Mathf.DeltaAngle(n0.yaw, n1.yaw)), dp = Mathf.Abs(n1.pitch - n0.pitch);
        Kontrol(dy < 0.001f && dp < 0.001f, $"H-N {seri} nisan kaymasi yaw {F(dy, "F5")} / egim {F(dp, "F5")} derece (kapi 0; gorunen titreme en cok {F(orn.Max(o => o.D))} derece)");

        // silaha ozgu mekanik olaylar
        if (w == 0) KelesMekanik(ss);
        if (w == 1) PompaliMekanik(ss, tt);
        if (w == 3) foreach (var t in tt.Where(x => x.ad.StartsWith("surgu")))
            {
                var o = orn.FirstOrDefault(x => Mathf.Abs(x.zaman - t.zaman) < Pay);
                L($"BILGI sniper {t.ad} titremesi aninda surgu {(o != null ? F(o.bolt, "F4") : "-")} (boy 0.118)");
            }
        if (w == 4) foreach (var t in tt.Where(x => x.ad == "suzme_sonu"))
                L($"BILGI balta suzme_sonu {F(t.incT)} sn: kistirma agirligi {F(BaltaKollari.KistirAgirlik(t.incT), "F2")} (kenar alt ucta {F(BaltaKollari.KistirSon, "F2")}, gardda {F(BaltaKollari.KistirBit, "F2")})");
        if (w == 4) BaltaDonus();

        // H-R perde Cal2B'den once
        foreach (var s in ss)
            Kontrol(s.perde > 0f && Mathf.Abs(s.sure - s.uzunluk / Mathf.Abs(s.perde)) < 0.002f,
                $"H-R {seri} {s.ad}: kaynagin perdesi {F(s.perde, "F2")}, havuz bitisi {F(s.sure, "F4")} sn = klip {F(s.uzunluk, "F4")} / perde -> {F(s.uzunluk / Mathf.Max(0.01f, Mathf.Abs(s.perde)), "F4")}");
        yield return 10;
    }

    // balta ikinci yuze donusu (1.75-2.65): 2.25 anahtarinda durup kalkmasin (iz pozu ve ekrandaki orgu, kare basina aci hizi)
    static void BaltaDonus()
    {
        var inc = orn.Where(o => o.incT >= 0f).ToList();
        var hizIz = new List<(float t, float w)>();
        var hizM = new List<(float t, float w)>();
        for (int i = 1; i < inc.Count; i++)
        {
            float dt = inc[i].incT - inc[i - 1].incT;
            if (dt <= 1e-5f) continue;
            float tm = 0.5f * (inc[i].incT + inc[i - 1].incT);
            hizIz.Add((tm, Quaternion.Angle(inc[i - 1].bIz, inc[i].bIz) / dt));
            hizM.Add((tm, Quaternion.Angle(inc[i - 1].bModel, inc[i].bModel) / dt));
        }
        float enAzIz = hizIz.Where(x => x.t >= 2.15f && x.t <= 2.35f).Select(x => x.w).DefaultIfEmpty(0f).Min();
        float enAzM = hizM.Where(x => x.t >= 2.15f && x.t <= 2.35f).Select(x => x.w).DefaultIfEmpty(0f).Min();
        float tepe = hizM.Where(x => x.t >= 1.75f && x.t <= 2.65f).Select(x => x.w).DefaultIfEmpty(0f).Max();
        L("BILGI balta donus hizi (ekrandaki orgu, der/s): " + string.Join(" ", hizM.Where(x => x.t >= 1.7f && x.t <= 2.7f).Select(x => F(x.t, "F2") + ":" + F(x.w, "F0"))));
        // 08.12 balta dur-kalk kalemi geri alindi (akista sag bilek 33.4 -> 36.6-40.5 derece): yalniz olcum
        L($"BILGI H-BD balta ikinci yuze donus 2.25 cevresinde (2.15-2.35) en dusuk aci hizi: ekranda {F(enAzM, "F0")}, iz {F(enAzIz, "F0")} der/s (donusun tepesi {F(tepe, "F0")}; kalem geri alindi, kapi degil)");
    }

    static void KelesMekanik(List<SesO> ss)
    {
        var ks = ss.FirstOrDefault(s => s.ad == "silah_kaldir_keles");
        float en = orn.Count > 0 ? orn.Max(o => o.surgu) : 0f;
        if (ks == null || en < 1f) { Kontrol(false, $"H-K keles kurma: ses {(ks != null)}, kol en cok {F(en, "F1")} mm"); return; }
        float tikCek = ks.incT + atak["keles_cek"], tikBirak = ks.incT + atak["keles_birak"];
        int iCek = orn.FindIndex(o => o.incT >= 0f && o.surgu >= 0.5f * en);
        int iTepe = orn.FindIndex(o => o.incT >= 0f && o.surgu >= 0.9f * en);
        int iBirak = iTepe >= 0 ? orn.FindIndex(iTepe, o => o.surgu <= 0.5f * en) : -1;
        int iBas = orn.FindIndex(o => o.incT >= 0f && o.surgu > 0.05f * en);
        int iSon = iBirak >= 0 ? orn.FindIndex(iBirak, o => o.surgu <= 0.05f * en) : -1;
        float cek = iCek >= 0 ? orn[iCek].incT : -9f, birak = iBirak >= 0 ? orn[iBirak].incT : -9f;
        Kontrol(Mathf.Abs(cek - tikCek) <= Kare + Pay, $"H-K1 keles kurma kolu cekildi {F(cek)} sn, sesin cekme tiki {F(tikCek)} sn ({F(ks.incT)} + {F(atak["keles_cek"])}); fark {F((cek - tikCek) / Kare, "F2")} kare (kapi <= 1)");
        Kontrol(Mathf.Abs(birak - tikBirak) <= Kare + Pay, $"H-K2 keles kurma kolu yerine carpti {F(birak)} sn, sesin birakma tiki {F(tikBirak)} sn ({F(ks.incT)} + {F(atak["keles_birak"])}); fark {F((birak - tikBirak) / Kare, "F2")} kare (kapi <= 1)");
        float zBas = iBas >= 0 ? orn[iBas].incT : -9f, zSon = iSon >= 0 ? orn[iSon].incT : -9f;
        float sesSon = ks.incT + (ks.uzunluk > 0f ? ks.uzunluk : 0.66f);
        Kontrol(zBas >= ks.incT && zSon <= sesSon && zBas <= tikCek + Kare + Pay && zSon >= tikBirak - Pay, $"H-K3 keles kurma zarfi {F(zBas)}-{F(zSon)} sn (geride {F(en, "F1")} mm), ses {F(ks.incT)}-{F(sesSon)} sn: zarf sesin icinde, iki tiki kapsiyor");
    }

    static void PompaliMekanik(List<SesO> ss, List<TitO> tt)
    {
        int pompa = ss.Count(s => s.ad == "silah_kaldir_pompali");
        var ag = tt.FirstOrDefault(t => t.ad == "agirlik");
        Kontrol(pompa == 0 && ag != null, $"H-P2 pompali 2.05 pompa sesi {pompa} kez (kapi 0), yerine titreme {(ag != null ? F(ag.incT) : "-")} sn");
        var tik = ss.Where(s => s.ad == "magnum_horoz").OrderBy(s => s.incT).ToList();
        for (int h = 0; h < 2; h++)
        {
            Func<Orn, float> aci = h == 0 ? (Func<Orn, float>)(o => o.horozSol) : (o => o.horozSag);
            var inc = orn.Where(o => o.incT >= 0f).ToList();
            float enInik = inc.Count > 0 ? inc.Max(aci) : 0f;
            int iTepe = orn.FindIndex(o => o.incT >= 0f && aci(o) >= enInik - 0.01f);
            int iBas = iTepe >= 0 ? orn.FindIndex(iTepe, o => aci(o) < enInik - 0.5f) : -1;
            int iKur = iTepe >= 0 ? orn.FindIndex(iTepe, o => aci(o) < 0.5f) : -1;
            float bas = iBas >= 0 ? orn[iBas].incT : -9f, kur = iKur >= 0 ? orn[iKur].incT : -9f;
            float perde = h == 0 ? 0.9f : 0.86f;
            var s = tik.Count > h ? tik[h] : null;
            float sesT = s != null ? s.incT + atak["horoz"] / perde : -9f;
            Kontrol(enInik > 8f && Mathf.Abs(kur - sesT) <= Kare + Pay && sesT >= bas, $"H-P1 pompali {(h == 0 ? "sol" : "sag")} horoz {F(enInik, "F1")} derece inik, kurma {F(bas)}-{F(kur)} sn, tik {F(sesT)} sn; fark {F((kur - sesT) / Kare, "F2")} kare (kapi <= 1, tik kurmanin sonunda)");
        }
    }

    // bos namlu: inik horoz kipirdamaz, tiki da yok
    static IEnumerator BosNamlu()
    {
        foreach (int bos in new[] { 1, 2 })
        {
            var e = Sec(1); while (e.MoveNext()) yield return e.Current;
            var m = Mekanik();
            m.Ates(1f);
            if (bos == 2) m.Ates(-1f);
            typeof(SilahTemel).GetField("kalanMermi", O).SetValue(S, 2 - bos);
            yield return 5;
            seri = "pompali_bos" + bos;
            MekanikHazirla();
            orn.Clear();
            Kontrol(SilahInceleme.Instance.Baslat(), $"{seri}: inceleme basladi ({bos} namlu bos)");
            int guv = 0;
            while (SilahInceleme.Suruyor && guv++ < 200) { Ornekle(); yield return 1; }
            for (int j = 0; j < 10; j++) { Ornekle(); yield return 1; }
            var ss = sesler.Where(s => s.seri == seri).ToList();
            var tt = titler.Where(t => t.seri == seri).ToList();
            int tik = ss.Count(s => s.ad == "magnum_horoz"), ht = tt.Count(t => t.ad.StartsWith("horoz"));
            float solHar = orn.Max(o => o.horozSol), sagHar = orn.Max(o => o.horozSag);
            int kip = (solHar > 2f ? 1 : 0) + (sagHar > 2f ? 1 : 0);
            bool solTik = tt.Any(t => t.ad == "horoz_sol"), sagTik = tt.Any(t => t.ad == "horoz_sag");
            Kontrol(tik == 2 - bos && ht == 2 - bos && kip == 2 - bos && !sagTik && (bos == 2 ? !solTik : solTik),
                $"H-B {seri}: tik sesi {tik}, horoz titremesi {ht} (sol {solTik}, sag {sagTik}); kipirdayan horoz {kip} (sol {F(solHar, "F1")}, sag {F(sagHar, "F1")} derece); kapi: bos namluda tik yok ({2 - bos} tik)");
            m.SarjorBitti();
            Doldur();
            yield return 10;
        }
    }

    // her titreme tek basina: genlik ve 0.6 sn sonraki deger
    static IEnumerator TitretTek()
    {
        seri = "tek";
        var cesit = titler.GroupBy(t => t.ad).Select(g => g.First()).ToList();
        foreach (var t in cesit)
        {
            int guv = 0;
            while (KameraTepmesi.Instance.Darbe.magnitude > 1e-6f && guv++ < 90) yield return 1;
            orn.Clear();
            Ornekle();
            float d0 = orn[0].D;
            KameraTepmesi.Instance.Titret(t.egim, t.yatma);
            for (int j = 0; j < 24; j++) { yield return 1; Ornekle(); }
            var sonra = orn.Skip(1).ToList();
            float tepe = sonra.Max(o => o.D);
            int tk = sonra.FindIndex(o => o.D >= tepe) + 1;
            float v6 = orn[18].D;
            Kontrol(tepe > 0.01f && v6 < 0.001f, $"H-T tek {t.ad} ({F(t.egim, "F2")}/{F(t.yatma, "F2")}): tepe {F(tepe)} derece ({tk}. kare), 0.6 sn sonra {F(v6, "F6")} derece (oncesi {F(d0, "F6")}; kapi < 0.001)");
        }
    }

    // duraklatmada titreme yok (inceleme iptal olur, dogrudan cagri da yazmaz)
    static IEnumerator Duraklatma()
    {
        var e = Sec(0); while (e.MoveNext()) yield return e.Current;
        seri = "duraklatma";
        var si = SilahInceleme.Instance;
        MekanikHazirla();
        orn.Clear();
        si.Baslat();
        int guv = 0;
        while (SilahInceleme.Suruyor && si.Zaman < 0.75f && guv++ < 200) { Ornekle(); yield return 1; }
        int t0 = titler.Count;
        var hizF = typeof(KameraTepmesi).GetField("darbeHiz", O);
        Cagir(gm, "PauseGame");
        yield return 1;
        bool dur = GameManager.isGamePaused;
        Vector3 d0 = KameraTepmesi.Instance.Darbe;
        Vector3 h0 = (Vector3)hizF.GetValue(KameraTepmesi.Instance);
        float enFark = 0f;
        for (int j = 0; j < 60; j++) { yield return 1; Ornekle(); enFark = Mathf.Max(enFark, (KameraTepmesi.Instance.Darbe - d0).magnitude); }
        int tDur = titler.Count - t0;
        typeof(SilahInceleme).GetMethod("Titret", SO).Invoke(null, new object[] { "test", 1f, 1f });
        Vector3 h1 = (Vector3)hizF.GetValue(KameraTepmesi.Instance);
        int tDog = titler.Count - t0 - tDur;
        bool iptalOldu = !SilahInceleme.Suruyor || si.IptalEdildi;
        gm.ResumePanel();
        guv = 0;
        while (SilahInceleme.Suruyor && guv++ < 100) { Ornekle(); yield return 1; }
        for (int j = 0; j < 30; j++) { Ornekle(); yield return 1; }
        int tSonra = titler.Count - t0 - tDur - tDog;
        Kontrol(dur && tDur == 0 && tDog == 0 && (h1 - h0).magnitude < 1e-6f && enFark < 1e-6f && tSonra == 0 && iptalOldu,
            $"H-D duraklatmada titreme yok: duraklatildi {dur}, inceleme iptal {iptalOldu}, 2 sn icinde titreme {tDur}, dogrudan cagri {tDog} (darbe hizi farki {F((h1 - h0).magnitude, "F6")}), gorunen titreme degisimi {F(enFark, "F6")}; devamda {tSonra}");
        yield return 10;
    }

    // iptal / devir / ates: calan inceleme sesleri 0.08 sn'de soner
    static IEnumerator Sonme(string ad, int w, float an, int tur)
    {
        var e = Sec(w); while (e.MoveNext()) yield return e.Current;
        seri = "sonme_" + ad;
        var si = SilahInceleme.Instance;
        MekanikHazirla();
        orn.Clear();
        // incelemeden once calmaya baslamis kaynaklar (silaha gecis sesi balta_cek 0.63, inceleme sesiyle ayni klip) sayilmaz: bitis zamani degismemis olanlar
        var onceBitis = Havuz().ToDictionary(x => x.a, x => x.bitis);
        si.Baslat();
        int guv = 0;
        while (SilahInceleme.Suruyor && si.Zaman < an && guv++ < 200) { Ornekle(); yield return 1; }
        float incT = si.Zaman;
        var adlar = new HashSet<string>(sesler.Where(s => s.seri == seri).Select(s => s.ad));
        var iz = Havuz().Where(x => x.a.clip != null && adlar.Contains(x.a.clip.name) && x.bitis > Time.unscaledTime && x.a.volume > 0f && !(onceBitis.TryGetValue(x.a, out float ob) && Mathf.Abs(ob - x.bitis) < 1e-4f)).Select(x => x.a).ToList();
        var v0 = iz.Select(a => a.volume).ToArray();
        var klip = iz.Select(a => a.clip.name).ToArray();
        float surgu0 = surguT != null ? surguT.parent.TransformVector(surguT.localPosition - surguTaban).magnitude * 1000f : 0f;
        if (tur == 0) si.Iptal(); else if (tur == 1) Cagir(gm, "WeaponsChanged", (w + 1) % 5); else Ates();
        var vol = new List<float[]>();
        var udt = new List<float>();
        var surdu = new List<bool>();
        var surguK = new List<float>();
        // sonme olceksiz saatle (duraklatmada da isler); batch'te olceksiz kare suresi duvar saati (~6 ms), oyun karesi 1/30
        for (int j = 1; j <= 60; j++)
        {
            yield return 1;
            vol.Add(iz.Select(a => a != null ? a.volume : 0f).ToArray());
            udt.Add(Time.unscaledDeltaTime);
            surdu.Add(SilahInceleme.Suruyor && !si.IptalEdildi);
            surguK.Add(surguT != null ? surguT.parent.TransformVector(surguT.localPosition - surguTaban).magnitude * 1000f : 0f);
            if (j >= 6 && vol[vol.Count - 1].All(v => v <= 1e-4f)) break;
        }
        // sonmenin basi: iptal / ates cagri aninda, devirde incelemenin bittigi karede
        int s0 = tur == 1 ? Math.Max(1, surdu.FindIndex(x => !x) + 1) : 0;
        bool ok = iz.Count > 0;
        var sat = new List<string>();
        for (int i = 0; i < iz.Count; i++)
        {
            // kapi: olceksiz 0.08 sn dolmadan ses kisiliyor ama susmuyor, 0.08'i gecen ilk karede 0
            float cum = 0f; int jz = -1; bool fade = true; float onceki = v0[i];
            for (int j = s0; j < vol.Count; j++)
            {
                cum += udt[j];
                if (cum >= 0.08f - 1e-4f) { jz = j; break; }
                fade &= vol[j][i] > 1e-4f && vol[j][i] <= onceki + 1e-5f && vol[j][i] < v0[i];
                onceki = vol[j][i];
            }
            bool sustu = jz >= 0 && vol[jz][i] <= 1e-4f;
            ok &= sustu && fade;
            sat.Add($"{klip[i]} {F(v0[i], "F2")} -> {string.Join(" ", vol.Skip(s0).Take(Math.Max(0, jz - s0 + 1)).Where((v, q) => q < 4 || q >= jz - s0 - 1).Select(v => F(v[i], "F2")))} "
                + $"({(jz >= 0 ? jz - s0 + 1 : -1)} kare, olceksiz {F(cum)} sn; kisildi {fade}, sustu {sustu})");
        }
        Kontrol(ok, $"H-S {ad} (inceleme {F(incT, "F2")} sn): calan {iz.Count} ses; {string.Join("; ", sat)}; kapi: olceksiz 0.08 sn icinde kisilir, 0.08'i gecen ilk karede susar");
        if (w == 0) L($"BILGI {ad}: kurma kolu {F(surgu0, "F1")} mm -> {string.Join(" ", surguK.Take(5).Select(x => F(x, "F1")))} mm (iptalde geride beklemez)");
        guv = 0;
        while ((SilahInceleme.Suruyor || SilahDegistirme.Suruyor || SilahTemel.SarjorDegisiyorMu) && guv++ < 300) yield return 1;
        yield return 20;
    }
}
