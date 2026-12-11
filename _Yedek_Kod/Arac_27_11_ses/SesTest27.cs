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

// GECICI (sadece kopyada, ses kapali): 27.11 ses atmosferi. -s7Out <klasor>
// duzenleme: yeni klipler (sentez cin yerine kayittan) bagli / sureleri, Normal.wav (mp3'ten, GUID ayni) prefablarda
// oyun: SesOrtami + sinirlayici + sahneye gore yanki (Karantina / Sehir / menude yok), havuzda mesafe boguklugu, kuru 2B, arayuz yankisiz,
//       2B donguler yankisiz, zombi sesleri sonen egri + perde cesidi, izci kiz cigligi 3B, sarjor duzeyleri, oldurme sesi, sinirlayici birim testi
public static class SesTest27
{
    static string cikti;
    static int kare, hata, adimBas;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> is_)> isler = new List<(int, Func<bool>)>();
    static int beklemeSayac;
    static GameObject izci;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }

    static void Klip(AudioClip c, string ad, float enAz, float enCok, int kanal = 1)
    {
        Kontrol(c != null && c.name == ad && c.length >= enAz && c.length <= enCok && c.channels == kanal,
                $"{ad}: {(c == null ? "BOS" : c.name + " " + c.length.ToString("F2") + " sn " + c.channels + " kanal")} (beklenen {enAz}-{enCok}, {kanal} kanal)");
    }

    public static void Run()
    {
        cikti = Arg("-s7Out") ?? "E:/ptz_out/ses_27_11";
        Directory.CreateDirectory(cikti);
        var k = Resources.Load<SesKutuphanesi>("SesKutuphanesi");
        Kontrol(k != null, "SesKutuphanesi yuklendi");
        if (k != null)
        {
            Kontrol(k.isabetMetal != null && k.isabetMetal.Length == 3, "isabetMetal 3 klip");
            foreach (var c in k.isabetMetal) Klip(c, c != null ? c.name : "?", 0.7f, 0.9f);
            foreach (var c in k.bombaSekme) Klip(c, c != null ? c.name : "?", 0.55f, 0.7f);
            foreach (var c in k.baltaDuvar) Klip(c, c != null ? c.name : "?", 0.65f, 0.75f);
            Klip(k.bombaFirlatma, "bomba_firlat", 0.3f, 0.4f);
            Klip(k.magnumGumleme, "magnum_gumleme", 0.4f, 0.45f);
        }
        Klip(Resources.Load<AudioClip>("Elektrik/sebeke_pop"), "sebeke_pop", 0.65f, 0.75f);
        Klip(Resources.Load<AudioClip>("Elektrik/sebeke_donus"), "sebeke_donus", 1.0f, 1.2f);
        Klip(Resources.Load<AudioClip>("Elektrik/sebeke_kesinti"), "sebeke_kesinti", 0.5f, 0.6f);
        for (int i = 1; i <= 3; i++) Klip(Resources.Load<AudioClip>("Elektrik/onarim_anahtar_" + i), "onarim_anahtar_" + i, 0.4f, 0.45f);
        Klip(Resources.Load<AudioClip>("Zafer/sonmermi_donma"), "sonmermi_donma", 2.55f, 2.65f, 2);
        Klip(Resources.Load<AudioClip>("Zafer/sonmermi_ucus"), "sonmermi_ucus", 2.55f, 2.65f, 2);
        Klip(Resources.Load<AudioClip>("Zafer/sonmermi_isabet"), "sonmermi_isabet", 3.55f, 3.65f, 2);

        var normal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Enemy/Normal.wav");
        Klip(normal, "Normal", 8.0f, 8.2f, 2);
        Kontrol(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Enemy/Normal.mp3") == null, "eski Normal.mp3 yok");
        // 08.12 kullanici "zombiler yururken hepsi ayni sesi veriyor": eski kosul dort turun de Normal.wav calmasini sart tutuyordu, sikayetin kendisi buydu.
        // Yeni beklenti: prefab yine Normal.wav'a bagli (yer tutucu, prefab degismedi), oyunda her tur kendi >= 2 dongusunu calar, turler arasi ortak dongu yok
        var gorulen = new HashSet<AudioClip>();
        foreach (var ad in new[] { "copzombie_l_actisdato", "Girlscout T Masuyama", "Warzombie F Pedroso", "Zombiegirl W Kurniawan" })
        {
            var g = AssetDatabase.FindAssets(ad + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ad);
            var pf = g != null ? AssetDatabase.LoadAssetAtPath<GameObject>(g) : null;
            var dongu = pf != null ? pf.GetComponentsInChildren<AudioSource>(true).FirstOrDefault(a => a.loop) : null;
            var tur = SesOrtami.TurDongu(SesOrtami.ZombiTuru(ad)) ?? new AudioClip[0];
            bool ayri = tur.All(c => c != null && c != normal && gorulen.Add(c));
            Kontrol(dongu != null && dongu.clip == normal && tur.Length >= 2 && ayri,
                    $"{ad}: prefab dongusu {(dongu?.clip != null ? dongu.clip.name : "BOS")} (yer tutucu), oyunda kendi {tur.Length} dongusu ({string.Join(", ", tur.Select(c => c != null ? c.name : "BOS"))}), turler arasi ortak yok: {ayri}");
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

    // is_ false donerse ayni adim sonraki karede yeniden denenir (en cok 900 kare)
    static void Sonra(int bekle, Action a) => isler.Add((bekle, () => { a(); return true; }));
    static void Bekle(int bekle, Func<bool> kosul, string ad) => isler.Add((bekle, () =>
    {
        if (kosul()) { L("bekleme tamam: " + ad); return true; }
        if (++beklemeSayac > 900) { Kontrol(false, "bekleme zaman asimi: " + ad); return true; }
        return false;
    }));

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
            if (!adim.is_()) return;
            isler.RemoveAt(0);
            beklemeSayac = 0;
            adimBas = kare;
        }
        catch (Exception e) { L("ISTISNA " + e); hata++; Bitir(); }
    }

    static void Bitir()
    {
        L("BITTI hata=" + hata);
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static AudioSource[] Havuz() => (AudioSource[])typeof(SesCalar).GetField("kaynaklar", SO).GetValue(null);
    static AudioLowPassFilter Suzgec(AudioSource a)
    {
        var s = (AudioLowPassFilter[])typeof(SesCalar).GetField("suzgecler", SO).GetValue(null);
        int i = Array.IndexOf(Havuz(), a);
        return i >= 0 && s != null ? s[i] : null;
    }

    static AudioListener Dinleyici() => Object.FindObjectsOfType<AudioListener>().FirstOrDefault(a => a.isActiveAndEnabled);

    static void YankiKontrol(string sahne, float decay)
    {
        var al = Dinleyici();
        Kontrol(al != null, sahne + ": etkin AudioListener var (" + (al != null ? al.name : "-") + ")");
        Kontrol(al != null && al.GetComponent<SesSinirlayici>() != null, sahne + ": dinleyicide SesSinirlayici");
        var y = SesOrtami.Yanki;
        if (decay <= 0f) { Kontrol(y == null, sahne + ": yanki yok"); return; }
        // 02.12 kış: Şehir karlı gecede yankı kısa (kar sesi yutar)
        if (sahne == "Sehir" && YagmurluHava.KisAktif) decay = 1.3f;
        Kontrol(y != null && y.reverbPreset == AudioReverbPreset.User && Mathf.Abs(y.decayTime - decay) < 0.01f && al != null && y.transform.parent == al.transform,
                $"{sahne}: yanki User, sonum {(y != null ? y.decayTime : -1):F2} (beklenen {decay}), dinleyicinin cocugu, min {(y != null ? y.minDistance : -1)}");
    }

    static GameObject Ornek(string ad, Vector3 konum)
    {
        var yol = AssetDatabase.FindAssets(ad + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ad);
        var pf = yol != null ? AssetDatabase.LoadAssetAtPath<GameObject>(yol) : null;
        return pf != null ? Object.Instantiate(pf, konum, Quaternion.identity) : null;
    }

    static void Kur()
    {
        L("sahne " + SceneManager.GetActiveScene().name);
        Kontrol(GameObject.Find("SesOrtami") != null, "SesOrtami nesnesi var");
        YankiKontrol("Karantina", 1.35f);

        // sinirlayici birim testi: +6 dBFS sinus patlamasi, sonra -10 dBFS
        var sg = new GameObject("SinirTest").AddComponent<SesSinirlayici>();
        var f = typeof(SesSinirlayici).GetMethod("OnAudioFilterRead", O);
        const int sr = 48000;
        float tepeYuksek = 0f, tepeSonra = 0f; bool nan = false;
        SesSinirlayici.Sifirla();
        for (int blok = 0; blok < 60; blok++)
        {
            var v = new float[1024 * 2];
            for (int i = 0; i < 1024; i++)
            {
                float t = (blok * 1024 + i) / (float)sr;
                float a = t < 0.25f ? 2f : 0.316f;
                v[2 * i] = v[2 * i + 1] = a * Mathf.Sin(2f * Mathf.PI * 220f * t);
            }
            f.Invoke(sg, new object[] { v, 2 });
            float m = v.Max(x => Mathf.Abs(x));
            if (v.Any(float.IsNaN)) nan = true;
            float tb = blok * 1024f / sr;
            if (tb < 0.25f) tepeYuksek = Mathf.Max(tepeYuksek, m);
            if (tb > 1.0f) tepeSonra = Mathf.Max(tepeSonra, m);
        }
        Kontrol(!nan && tepeYuksek <= 1.0f && tepeYuksek > 0.8f, $"sinirlayici: +6 dB giris tepe {tepeYuksek:F3} (<=1, >0.8)");
        Kontrol(tepeSonra > 0.29f && tepeSonra < 0.33f, $"sinirlayici: birakinca sessiz kisim dokunulmuyor (tepe {tepeSonra:F3}, giris 0.316)");
        Kontrol(SesSinirlayici.EnCokKisma < -5f, $"sinirlayici: en cok kisma {SesSinirlayici.EnCokKisma:F1} dB, giris tepesi {SesSinirlayici.TepeGiris:F2}");
        Object.Destroy(sg.gameObject);

        // havuz: mesafe boguklugu, kuru 2B
        var kut = SesKutuphanesi.Al();
        var dk = Dinleyici().transform.position;
        var uzak = SesCalar.Cal(kut.bombaPatlamasi, dk + new Vector3(100f, 0f, 0f), 0.01f, 1f, 1f, 14f, 180f);
        var s1 = Suzgec(uzak);
        Kontrol(s1 != null && s1.enabled && s1.cutoffFrequency > 2000f && s1.cutoffFrequency < 4000f, $"100 m patlama boguk: suzgec {(s1 != null ? s1.enabled + " " + s1.cutoffFrequency.ToString("F0") : "YOK")} Hz");
        var yakin = SesCalar.Cal(kut.isabetMetal, dk + new Vector3(5f, 0f, 0f), 0.01f);
        var s2 = Suzgec(yakin);
        Kontrol(s2 != null && !s2.enabled && yakin.reverbZoneMix == 1f, $"5 m isabet acik: suzgec {(s2 != null ? s2.enabled.ToString() : "YOK")}, yanki karisimi {yakin.reverbZoneMix}");
        var ikib = SesCalar.Cal2B(kut.bombaPim, 0.01f);
        Kontrol(!Suzgec(ikib).enabled && ikib.reverbZoneMix == 1f, $"2B atis / pim yankili, suzgecsiz (karisim {ikib.reverbZoneMix})");
        var kuru = SesCalar.Cal2B(kut.vurusTik, 0.01f, true);
        Kontrol(kuru.reverbZoneMix == 0f, $"kuru 2B (vurus tiki) yankisiz (karisim {kuru.reverbZoneMix})");
        Kontrol(ReferenceEquals(Suzgec(uzak), s1) && Suzgec(uzak).gameObject == uzak.gameObject, "suzgec kaynakla ayni nesnede");
        SesCalar.Arayuz(kut.uiUzerine, 0.01f);
        SesCalar.Onemli(kut.kutuDolu, 0.01f);
        var ar = GameObject.Find("SesArayuz")?.GetComponent<AudioSource>();
        var on = GameObject.Find("SesOnemli")?.GetComponent<AudioSource>();
        Kontrol(ar != null && ar.bypassReverbZones, "arayuz kanali yankisiz");
        Kontrol(on != null && !on.bypassReverbZones && Mathf.Abs(on.reverbZoneMix - 0.35f) < 0.01f, $"onemli kanal hafif yankili ({(on != null ? on.reverbZoneMix : -1)})");
        var hud = typeof(GeriBildirimHUD).GetField("etkin", SO).GetValue(null) as GeriBildirimHUD;
        Kontrol(hud != null && Mathf.Abs(hud.oldurmeSesi - 0.3f) < 0.001f, $"oldurme sesi {(hud != null ? hud.oldurmeSesi : -1)} (0.3)");

        // sarjor duzeyleri
        foreach (var st in Object.FindObjectsOfType<SilahTemel>(true))
        {
            var ss = typeof(SilahTemel).GetField("sarjorSesi", O)?.GetValue(st) as AudioSource;
            if (ss == null || ss.clip == null) continue;
            L($"sarjor {st.GetType().Name}: {ss.clip.name} -> {SilahTemel.SarjorDuzeyi(ss.clip):F2}");
            if (ss.clip.name == "Sarjordoldurma") Kontrol(Mathf.Abs(SilahTemel.SarjorDuzeyi(ss.clip) - 0.45f) < 0.001f, "AK sarjor 0.45");
        }

        // zombi: dogal dogani bekle, yoksa prefabtan koy
        Bekle(5, () => Dusman.Hepsi.Any(d => d != null && d.GetComponent<BossZombi>() == null) || beklemeSayac > 400, "zombi dogdu");
        Sonra(30, () =>
        {
            var z = Dusman.Hepsi.FirstOrDefault(d => d != null && d.GetComponent<BossZombi>() == null);
            if (z == null)
            {
                var go = Ornek("copzombie_l_actisdato", Dinleyici().transform.position + new Vector3(20f, 0f, 0f));
                L("dogal zombi yok, prefabtan kondu: " + (go != null));
            }
        });
        Sonra(10, () =>
        {
            int n = 0;
            foreach (var d in Dusman.Hepsi.Where(x => x != null && x.GetComponent<BossZombi>() == null).Take(6))
            {
                foreach (var a in d.GetComponentsInChildren<AudioSource>(true).Where(a => a.clip != null && a.spatialBlend > 0.5f))
                {
                    var e = a.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
                    bool ok = a.rolloffMode == AudioRolloffMode.Custom && a.maxDistance >= 35f && e != null && Mathf.Abs(e.Evaluate(0f) - 1f) < 0.01f && e.Evaluate(1f) < 0.01f;
                    Kontrol(ok, $"{d.name} / {a.clip.name}: rolloff {a.rolloffMode}, max {a.maxDistance:F0}, egri 0:{e?.Evaluate(0f):F2} 0.3:{e?.Evaluate(0.3f):F2} 0.7:{e?.Evaluate(0.7f):F2} 1:{e?.Evaluate(1f):F2}, ses {a.volume:F2}, perde {a.pitch:F2}");
                    if (a.loop && a.clip.name == "Ghost_Run") Kontrol(Mathf.Abs(a.volume - 0.6f) < 0.01f, "kosucu dongusu 0.6");
                    n++;
                }
            }
            Kontrol(n > 0, "kontrol edilen zombi sesi: " + n);
        });

        // izci kiz cigligi 3B
        Sonra(5, () => izci = Ornek("Girlscout T Masuyama", Dinleyici().transform.position + new Vector3(30f, 0f, 0f)));
        Sonra(10, () =>
        {
            var go = izci;
            var ck = go != null ? go.GetComponent<CiglikliKosucu>() : null;
            Kontrol(ck != null, "izci kiz kondu, CiglikliKosucu var");
            if (ck == null) return;
            var cs = typeof(CiglikliKosucu).GetField("ciglikSesi", O)?.GetValue(ck) as AudioSource;
            L("ciglik once: blend " + (cs != null ? cs.spatialBlend.ToString() : "-"));
            typeof(CiglikliKosucu).GetMethod("CiglikBaslat", O).Invoke(ck, null);
            Kontrol(cs != null && cs.spatialBlend == 1f && cs.minDistance == 10f && cs.maxDistance == 120f, $"ciglik 3B (blend {cs?.spatialBlend}, {cs?.minDistance}/{cs?.maxDistance})");
        });

        // 2B donguler (ruzgar, bocek, alarm) yankisiz
        Sonra(150, () =>
        {
            var kotu = Object.FindObjectsOfType<AudioSource>().Where(a => a.loop && a.spatialBlend < 0.5f && !a.bypassReverbZones).Select(a => a.name + ":" + (a.clip != null ? a.clip.name : "-")).ToArray();
            Kontrol(kotu.Length == 0, "yankili 2B dongu yok (" + string.Join(", ", kotu) + ")");
            var muz = Object.FindObjectsOfType<AudioSource>().Where(a => a.outputAudioMixerGroup != null && a.outputAudioMixerGroup == kut.muzikGrubu && !a.bypassReverbZones).Select(a => a.name).ToArray();
            Kontrol(muz.Length == 0, "yankili muzik kaynagi yok (" + string.Join(", ", muz) + ")");
            L("havuz: " + string.Join(", ", Havuz().Select(a => a.clip != null ? a.clip.name : "-")));
        });

        // Sehir
        Sonra(5, () => SceneManager.LoadScene("SampleScene"));
        Sonra(90, () => YankiKontrol("Sehir", 2.0f));
        Sonra(5, () =>
        {
            var kut2 = SesKutuphanesi.Al();
            var d = Dinleyici().transform.position;
            var a = SesCalar.Cal(kut2.isabetBeton, d + new Vector3(0f, 0f, 40f), 0.01f);
            var s = Suzgec(a);
            Kontrol(s != null && s.enabled && s.cutoffFrequency > 6000f && s.cutoffFrequency < 8000f, $"Sehir 40 m isabet: {(s != null ? s.cutoffFrequency.ToString("F0") : "YOK")} Hz (~7 kHz)");
        });
        // menu: yanki yok
        Sonra(5, () => SceneManager.LoadScene("AnaMenu"));
        Sonra(90, () => YankiKontrol("AnaMenu", 0f));
        Sonra(5, () => L("son"));
    }
}
