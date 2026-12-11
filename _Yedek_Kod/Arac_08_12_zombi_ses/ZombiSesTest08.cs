using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada, ses kapali): 08.12 zombi yuruyus sesleri (Fable C). -zsOut <klasor> [-zsSahne KarantinaSokagi|SampleScene]
// statik: dort tur >= 2 dongu, turler arasi ortak yok, ithal ayarlari Normal.wav.meta ile ayni (GUID haric), prefablar degismedi (olum sesi ilk kaynak),
//         her dalgada en yaygin tek klibin payi <= %35 (eski Normal payi da yazilir)
// calisma ani (SesOrtami.DonguOlayi kancasi; ses kapali: klip / perde / ses / baslangic kodun atadigi degerlerden): 24 zombi (4 tur x 6) ~12 m kumede,
//         15 m icinde ayni klip + < %2 perde + < 0.25 sn faz farki olan cift yok (olcum aninda ve 120 sn ufukta), komsu turlerin ortalama perdesi >= %6 ayri,
//         perde taban +-%5, ses 0.85-1.0, baslangic [0, L), deste dengesi, olenler + yeni dogan 6 zombi, bombaci pim x1.12 / x1.3, devin adim dongusu
//         yalniz yururken (sersemletince susar, sonra doner), kosucu Ghost_Run 0.6 degismedi, SesKapisi yeni kaynaklari zombi sayiyor, log temiz
public static class ZombiSesTest08
{
    static string cikti;
    static int kare, hata, adimBas, beklemeSayac;
    static readonly StringBuilder sb = new StringBuilder();
    const BindingFlags O = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    const BindingFlags SO = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly List<(int bekle, Func<bool> is_)> isler = new List<(int, Func<bool>)>();
    static GameManager gm;

    static readonly string[] Onek = { "Warzombie", "copzombie", "Zombiegirl", "Girlscout" };
    static readonly string[] TurAd = { "asker", "polis", "kadin", "izci" };

    class Olay { public Dusman d; public AudioSource k; public AudioClip klip; public float perde, ses, bas, zaman; public string tur; }
    static readonly Dictionary<int, Olay> olaylar = new Dictionary<int, Olay>();
    static int olaySayisi;

    static string Arg(string ad) { var x = Environment.GetCommandLineArgs(); int i = Array.IndexOf(x, ad); return i >= 0 && i + 1 < x.Length ? x[i + 1] : null; }
    static void L(string s) { sb.AppendLine($"[k{kare} t{Time.unscaledTime:F2}] {s}"); File.WriteAllText(Path.Combine(cikti, "sonuc.txt"), sb.ToString()); }
    static void Kontrol(bool ok, string s) { if (!ok) hata++; L((ok ? "TAMAM " : "HATA  ") + s); }
    static object Cagir(object o, string ad, params object[] a) => o.GetType().GetMethods(O).First(m => m.Name == ad && m.GetParameters().Length == a.Length).Invoke(o, a);

    public static void Run()
    {
        cikti = Arg("-zsOut") ?? "E:/ptz_out/c_08_12/zombi_ses";
        Directory.CreateDirectory(cikti);
        string sahne = Arg("-zsSahne") ?? "KarantinaSokagi";
        try { Statik(); }
        catch (Exception e) { L("ISTISNA (statik) " + e); hata++; }

        Zorluk.Secili = Zorluk.Seviye.Orta;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorSceneManager.OpenScene("Assets/Scenes/" + sahne + ".unity", OpenSceneMode.Single);
        GameManager.YeniOyunHazirla();
        typeof(GirisSahnesi).GetField("oynandi", SO).SetValue(null, true);
        BossGirisi.BatchtaOyna = false;
        SesOrtami.DonguOlayi += Kayit;
        Application.logMessageReceived += (m, st, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { hata++; L("[" + t + "] " + m.Split('\n')[0] + " | " + st.Split('\n').FirstOrDefault()); } };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Kayit(Dusman d, AudioSource k, float bas)
    {
        olaySayisi++;
        if (d == null || k == null) { L("BOS olay"); hata++; return; }
        olaylar[d.GetInstanceID()] = new Olay { d = d, k = k, klip = k.clip, perde = k.pitch, ses = k.volume, bas = bas, zaman = Time.unscaledTime, tur = SesOrtami.ZombiTuru(d.name) };
    }

    // ---------------------------------------------------------------- statik
    static string MetaGovde(string yol)
    {
        var satirlar = File.ReadAllLines(yol + ".meta").Where(s => !s.StartsWith("guid:")).Select(s => s.TrimEnd());
        return string.Join("\n", satirlar);
    }

    static GameObject Prefab(string ad)
    {
        var yol = AssetDatabase.FindAssets(ad + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == ad);
        return yol != null ? AssetDatabase.LoadAssetAtPath<GameObject>(yol) : null;
    }

    static AudioSource Dongu(GameObject g) => g != null ? g.GetComponents<AudioSource>().FirstOrDefault(a => a.loop) : null;

    static void Statik()
    {
        const string normalYol = "Assets/Audio/Enemy/Normal.wav";
        var normal = AssetDatabase.LoadAssetAtPath<AudioClip>(normalYol);
        string normalMeta = MetaGovde(normalYol);
        var gorulen = new Dictionary<AudioClip, string>();
        foreach (var tur in TurAd)
        {
            var set = SesOrtami.TurDongu(tur) ?? new AudioClip[0];
            var uzun = set.Where(c => c != null).Select(c => Mathf.Round(c.length * 100f) / 100f).ToList();
            Kontrol(set.Length >= 2 && set.All(c => c != null), $"{tur}: {set.Length} dongu ({string.Join(", ", set.Select(c => c != null ? c.name : "BOS"))})");
            Kontrol(uzun.All(u => u >= 6f && u <= 10f) && uzun.Distinct().Count() == uzun.Count, $"{tur}: uzunluklar {string.Join(" / ", uzun.Select(u => u.ToString("F2")))} sn (6-10, hepsi ayri)");
            foreach (var c in set.Where(c => c != null))
            {
                string yol = AssetDatabase.GetAssetPath(c);
                string guid = AssetDatabase.AssetPathToGUID(yol);
                string diskGuid = File.ReadAllLines(yol + ".meta").FirstOrDefault(s => s.StartsWith("guid:"))?.Substring(5).Trim();
                bool ayri = !gorulen.ContainsKey(c);
                if (ayri) gorulen[c] = tur;
                Kontrol(c != normal && c.name != "Ghost_Run" && c.name != "Steps" && c.name.StartsWith("zombi_" + tur) && ayri,
                        $"{tur}/{c.name}: kendi klibi, baska turde yok ({yol})");
                Kontrol(c.channels == 2 && c.frequency == 44100 && MetaGovde(yol) == normalMeta && guid == diskGuid && guid.Length == 32,
                        $"{c.name}: {c.channels} kanal {c.frequency} Hz, ithal ayarlari Normal.wav.meta ile ayni, GUID {guid} (diskteki {diskGuid})");
            }
        }
        var guidler = gorulen.Keys.Select(c => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c))).ToList();
        Kontrol(guidler.Distinct().Count() == guidler.Count && !guidler.Contains(AssetDatabase.AssetPathToGUID(normalYol)), $"{guidler.Count} yeni klibin GUID'leri benzersiz");

        // prefablar degismedi: olum sesi ilk kaynak, dongu kaynagi yerinde
        foreach (var (ad, ilk, dongu) in new[] {
            ("copzombie_l_actisdato", "Death", "Normal"), ("Warzombie F Pedroso", "Death", "Normal"), ("Zombiegirl W Kurniawan", "Death", "Normal"),
            ("Girlscout T Masuyama", "Death", "Normal"), ("Parasite L Starkie", "Death", "Ghost_Run"), ("Pumpkinhulk L Shaw", "michael_t_p_l-zombie-uttering-1-408078", "Steps") })
        {
            var pf = Prefab(ad);
            var k0 = pf != null ? pf.GetComponent<AudioSource>() : null;
            var dk = Dongu(pf);
            Kontrol(k0 != null && k0.clip != null && k0.clip.name == ilk && !k0.loop && dk != null && dk.clip != null && dk.clip.name == dongu,
                    $"prefab {ad}: ilk kaynak {(k0?.clip != null ? k0.clip.name : "BOS")}, dongu {(dk?.clip != null ? dk.clip.name : "BOS")}");
        }

        // dalga payi: her dalgada en yaygin tek klibin payi (tur icinde donguler esit: deste)
        float enKotu = 0f, eskiEnKotu = 0f;
        foreach (var yol in AssetDatabase.FindAssets("t:StageData", new[] { "Assets/Data" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
        {
            var st = AssetDatabase.LoadAssetAtPath<StageData>(yol);
            if (st == null || st.turler == null || st.turler.Length == 0) continue;
            var pay = new Dictionary<string, float>();
            var eski = new Dictionary<string, float>();
            float toplam = 0f;
            foreach (var t in st.turler)
            {
                if (t == null || t.prefab == null || t.adet <= 0) continue;
                toplam += t.adet;
                var dk = Dongu(t.prefab);
                string eskiKlip = dk != null && dk.clip != null ? dk.clip.name : t.prefab.name;
                eski[eskiKlip] = (eski.TryGetValue(eskiKlip, out var e) ? e : 0f) + t.adet;
                var set = SesOrtami.TurDongu(SesOrtami.ZombiTuru(t.prefab.name));
                if (set != null && set.Length > 0) foreach (var c in set) pay[c.name] = (pay.TryGetValue(c.name, out var v) ? v : 0f) + t.adet / (float)set.Length;
                else pay[eskiKlip] = (pay.TryGetValue(eskiKlip, out var v) ? v : 0f) + t.adet;
            }
            if (toplam <= 0f) continue;
            var en = pay.OrderByDescending(kv => kv.Value).First();
            var enEski = eski.OrderByDescending(kv => kv.Value).First();
            enKotu = Mathf.Max(enKotu, en.Value / toplam);
            eskiEnKotu = Mathf.Max(eskiEnKotu, enEski.Value / toplam);
            Kontrol(en.Value / toplam <= 0.35f, $"{st.name}: {toplam} zombi, en yaygin klip {en.Key} %{100f * en.Value / toplam:F0} (<= %35; eskiden {enEski.Key} %{100f * enEski.Value / toplam:F0})");
        }
        L($"dalga payi en kotu %{100f * enKotu:F0} (eskiden %{100f * eskiEnKotu:F0})");
    }

    // ---------------------------------------------------------------- oyun
    static void Sonra(int bekle, Action a) => isler.Add((bekle, () => { a(); return true; }));
    static void Bekle(int bekle, Func<bool> kosul, string ad) => isler.Add((bekle, () =>
    {
        if (kosul()) { L("bekleme tamam: " + ad); return true; }
        if (++beklemeSayac > 600) { Kontrol(false, "bekleme zaman asimi: " + ad); return true; }
        return false;
    }));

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
        SesOrtami.DonguOlayi -= Kayit;
        Time.timeScale = 1f;
        EditorApplication.update -= Tick;
        EditorApplication.Exit(hata > 0 ? 1 : 0);
    }

    static GameObject TurPrefabi(string onek)
    {
        foreach (var st in gm.Stages)
        {
            if (st == null || st.turler == null) continue;
            foreach (var t in st.turler) if (t != null && t.prefab != null && t.prefab.name.StartsWith(onek)) return t.prefab;
        }
        return null;
    }

    static Dusman Dogur(GameObject p)
    {
        int once = Dusman.Hepsi.Count;
        Cagir(gm, "DusmanOlustur", p);
        return Dusman.Hepsi.Count > once ? Dusman.Hepsi.Last() : null;
    }

    static readonly List<Dusman> kume = new List<Dusman>();
    static Vector3 merkez;

    static void Kur()
    {
        gm = GameManager.Instance;
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        typeof(GameManager).GetField("currentStageIndex", O).SetValue(gm, son);
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToArray()) if (d != null) Object.Destroy(d.gameObject);
        L("sahne " + SceneManager.GetActiveScene().name + ", son dalga " + gm.Stages[son].name);

        // 24 zombi: turler karisik sirayla, 6 x 4 izgara (2 m), hepsi birbirine 15 m'den yakin
        Sonra(5, () =>
        {
            var pf = Onek.Select(TurPrefabi).ToArray();
            for (int i = 0; i < Onek.Length; i++) Kontrol(pf[i] != null, "prefab bulundu: " + Onek[i]);
            if (pf.Any(p => p == null)) return;
            for (int i = 0; i < 24; i++)
            {
                var d = Dogur(pf[i % 4]);
                if (d == null) { Kontrol(false, "dogmadi: " + Onek[i % 4]); continue; }
                if (i == 0) merkez = d.transform.position;
                Yerlestir(d, merkez + new Vector3((i % 6 - 2.5f) * 2f, 0f, (i / 6 - 1.5f) * 2f));
                kume.Add(d);
            }
            foreach (var an in Object.FindObjectsOfType<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            L($"{kume.Count} zombi kuruldu, merkez {merkez}");
        });
        Sonra(30, () => Denetle(kume, "ilk 24", true));
        Sonra(1, Bombaci);

        // 8'i olur, 6 yenisi dogar: olenler kayittan duser, yeniler yasayanlarla ayni agizdan cikmaz
        Sonra(5, () =>
        {
            int n = 0;
            foreach (var d in kume.Where(d => d != null && !d.OlduMu).Take(8).ToList())
            {
                var k = olaylar.TryGetValue(d.GetInstanceID(), out var o) ? o.k : null;
                // oldurme sayilmasin (kopyanin rekoruna da yazmasin)
                d.Death(false);
                n++;
                Kontrol(k != null && !k.loop && !k.isPlaying, $"{d.name} oldu: dongu durdu (loop {k?.loop}, ilk kaynak {(d.GetComponent<AudioSource>()?.clip != null ? d.GetComponent<AudioSource>().clip.name : "BOS")})");
            }
            L("olduruldu " + n);
        });
        Sonra(10, () =>
        {
            var pf = Onek.Select(TurPrefabi).ToArray();
            for (int i = 0; i < 6; i++)
            {
                var d = Dogur(pf[(i * 3) % 4]);
                if (d == null) continue;
                Yerlestir(d, merkez + new Vector3((i - 2.5f) * 2f, 0f, 4f));
                kume.Add(d);
            }
        });
        Sonra(30, () => Denetle(kume.Where(d => d != null && !d.OlduMu).ToList(), "olumden sonra kalanlar + 6 yeni", false));

        // kosucu: Ghost_Run 0.6, tur dongusu yok
        Sonra(1, () =>
        {
            var p = TurPrefabi("Parasite") ?? Prefab("Parasite L Starkie");
            var d = p != null ? Dogur(p) : null;
            kosucu = d;
            Kontrol(d != null, "kosucu dogdu");
        });
        Sonra(20, () =>
        {
            var k = Dongu(kosucu != null ? kosucu.gameObject : null);
            Kontrol(k != null && k.clip != null && k.clip.name == "Ghost_Run" && Mathf.Abs(k.volume - 0.6f) < 0.01f && k.pitch >= 0.929f && k.pitch <= 1.071f
                    && kosucu != null && !olaylar.ContainsKey(kosucu.GetInstanceID()),
                    $"kosucu kendi sesinde: {(k?.clip != null ? k.clip.name : "BOS")} ses {k?.volume:F2} perde {k?.pitch:F3}, tur olayi yok");
        });

        // dev: adim dongusu yalniz yururken
        Sonra(1, () =>
        {
            var p = TurPrefabi("Pumpkinhulk") ?? Prefab("Pumpkinhulk L Shaw");
            dev = p != null ? Dogur(p) : null;
            Kontrol(dev != null, "dev dogdu");
            if (dev != null) foreach (var an in dev.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        });
        Bekle(10, () => Adim() != null && Adim().Yuruyor && Adim().Agirlik >= 0.999f, "dev yuruyor");
        Sonra(1, () =>
        {
            if (dev == null) return;
            var a = Adim(); var k = Dongu(dev.gameObject);
            Kontrol(a != null && k != null && k.clip != null && k.clip.name == "Steps" && Mathf.Abs(a.Taban - 0.8f) < 0.01f && Mathf.Abs(k.volume - a.Taban) < 0.01f && !a.Duraklatildi
                    && k.pitch >= 0.929f && k.pitch <= 1.071f && !olaylar.ContainsKey(dev.GetInstanceID()),
                    $"dev yururken adim dongusu acik: {(k?.clip != null ? k.clip.name : "BOS")} ses {k?.volume:F2} / taban {a?.Taban:F2}, perde {k?.pitch:F3}, hiz {dev.GetComponent<NavMeshAgent>().velocity.magnitude:F2}");
            dev.Sersemlet(2.5f, 0.3f);
        });
        Sonra(15, () =>
        {
            if (dev == null) return;
            var a = Adim(); var k = Dongu(dev.gameObject);
            Kontrol(a != null && k != null && !a.Yuruyor && a.Agirlik <= 0f && k.volume <= 0.0001f && a.Duraklatildi, $"dev sersemken adim sustu: yuruyor {a?.Yuruyor} agirlik {a?.Agirlik:F2} ses {k?.volume:F3} duraklatildi {a?.Duraklatildi}");
        });
        Bekle(30, () => Adim() != null && Adim().Yuruyor && Adim().Agirlik >= 0.999f, "dev yeniden yuruyor");
        Sonra(1, () =>
        {
            if (dev == null) return;
            var a = Adim(); var k = Dongu(dev.gameObject);
            Kontrol(a != null && k != null && Mathf.Abs(k.volume - a.Taban) < 0.01f && !a.Duraklatildi, $"dev yuruyunce adim geri geldi: ses {k?.volume:F2}, duraklatildi {a?.Duraklatildi}");
            dev.Death(false);
        });
        Sonra(10, () =>
        {
            var k = dev != null ? dev.GetComponents<AudioSource>().FirstOrDefault(s => s.clip != null && s.clip.name == "Steps") : null;
            var a = Adim();
            Kontrol(k != null && !k.loop && a != null && !a.enabled, $"dev olunce adim dongusu durdu (loop {k?.loop}), kapi kapandi (etkin {a?.enabled})");
            // isitma: ses kapali kopyada yukleme durumu bilgi icin
            var durum = TurAd.SelectMany(t => SesOrtami.TurDongu(t) ?? new AudioClip[0]).Select(c => c != null ? c.loadState.ToString() : "BOS").GroupBy(s => s).Select(g => g.Key + " " + g.Count());
            L("BILGI 12 dongunun yukleme durumu: " + string.Join(", ", durum));
            L($"olay sayisi {olaySayisi}");
        });
    }

    static Dusman kosucu, dev;
    static AdimDongusu Adim() => dev != null ? dev.GetComponent<AdimDongusu>() : null;

    static void Yerlestir(Dusman d, Vector3 p)
    {
        var ajan = d.GetComponent<NavMeshAgent>();
        if (ajan != null && NavMesh.SamplePosition(p, out NavMeshHit h, 3f, NavMesh.AllAreas)) ajan.Warp(h.position);
    }

    static float Faz(Olay o, float t) => Mathf.Repeat(o.bas + (t - o.zaman) * o.perde, o.klip.length);

    static void Denetle(List<Dusman> liste, string ad, bool deste)
    {
        L($"--- denetim: {ad} ({liste.Count} zombi)");
        float simdi = Time.unscaledTime;
        var ol = new List<Olay>();
        foreach (var d in liste)
        {
            if (d == null) continue;
            if (!olaylar.TryGetValue(d.GetInstanceID(), out var o)) { Kontrol(false, $"{d.name}: tur dongusu olayi yok"); continue; }
            ol.Add(o);
            var set = SesOrtami.TurDongu(o.tur);
            float taban = SesOrtami.TurPerdesi(o.tur);
            var ilk = d.GetComponent<AudioSource>();
            bool ok = set != null && set.Contains(o.klip) && o.k == Dongu(d.gameObject) && o.k.clip == o.klip && o.k.loop
                      && o.perde >= taban * 0.95f - 1e-4f && o.perde <= taban * 1.05f + 1e-4f && Mathf.Abs(o.k.pitch - o.perde) < 1e-5f
                      && o.ses >= 0.85f - 1e-4f && o.ses <= 1f + 1e-4f && o.bas >= 0f && o.bas < o.klip.length
                      && ilk != null && ilk.clip != null && ilk.clip.name == "Death" && o.k.rolloffMode == AudioRolloffMode.Custom
                      && SesKapisi.Sinifla(o.k) == SesKapisi.Sinif.Zombi;
            if (!ok || ol.Count <= 6)
                Kontrol(ok, $"{d.name,-26} {o.tur,-5} {o.klip.name,-15} perde {o.perde:F3} (taban {taban:F2}) ses {o.ses:F2} bas {o.bas:F2}/{o.klip.length:F2} ilk {(ilk?.clip != null ? ilk.clip.name : "BOS")} kapi {SesKapisi.Sinifla(o.k)} timeSamples {o.k.timeSamples}");
            else if (ok) L($"  {d.name,-26} {o.tur,-5} {o.klip.name,-15} perde {o.perde:F3} ses {o.ses:F2} bas {o.bas:F2}");
        }
        Kontrol(ol.Count == liste.Count, $"{ol.Count}/{liste.Count} zombide tur dongusu kuruldu");

        // 15 m icinde ayni agiz: ayni klip + < %2 perde + < 0.25 sn faz farki (simdi ve 120 sn ufukta)
        int cift = 0, ayniKlip = 0, kotuSimdi = 0, kotuUfuk = 0;
        float enAzFaz = 99f, enAzPerde = 99f;
        for (int i = 0; i < ol.Count; i++)
            for (int j = i + 1; j < ol.Count; j++)
            {
                var a = ol[i]; var b = ol[j];
                if (Vector3.Distance(a.d.transform.position, b.d.transform.position) > 15f) continue;
                cift++;
                if (a.klip != b.klip) continue;
                ayniKlip++;
                float L_ = a.klip.length;
                float pf = Mathf.Abs(a.perde - b.perde) / Mathf.Min(a.perde, b.perde);
                float d0 = Mathf.Abs(Faz(a, simdi) - Faz(b, simdi)); d0 = Mathf.Min(d0, L_ - d0);
                enAzPerde = Mathf.Min(enAzPerde, pf);
                if (pf < 0.02f)
                {
                    enAzFaz = Mathf.Min(enAzFaz, d0);
                    if (d0 < 0.25f) { kotuSimdi++; L($"  AYNI AGIZ (simdi): {a.d.name} / {b.d.name} {a.klip.name} perde farki %{pf * 100f:F2} faz farki {d0:F3} sn"); }
                    float enAz = 99f;
                    for (float t = 0f; t <= 120f; t += 0.5f)
                    {
                        float d = Mathf.Abs(Faz(a, simdi + t) - Faz(b, simdi + t)); d = Mathf.Min(d, L_ - d);
                        enAz = Mathf.Min(enAz, d);
                    }
                    if (enAz < 0.25f) { kotuUfuk++; L($"  AYNI AGIZ (120 sn icinde): {a.d.name} / {b.d.name} {a.klip.name} perde farki %{pf * 100f:F2} en yakin faz {enAz:F3} sn"); }
                }
            }
        Kontrol(kotuSimdi == 0, $"15 m icinde {cift} cift, ayni klipli {ayniKlip}: ayni klip + < %2 perde + < 0.25 sn faz farki olan cift {kotuSimdi} (en az perde farki %{enAzPerde * 100f:F2}, %2 alti ciftlerde en az faz {(enAzFaz < 98f ? enAzFaz.ToString("F2") : "-")} sn)");
        Kontrol(kotuUfuk == 0, $"ayni ciftler 120 sn ufukta da ayri kaliyor (kotu {kotuUfuk})");

        // tur perdeleri ve deste dengesi
        var ort = TurAd.Select(t => (t, ol.Where(o => o.tur == t).Select(o => o.perde).DefaultIfEmpty(0f).Average())).OrderBy(x => x.Item2).ToList();
        L("tur ortalama perdeleri: " + string.Join(", ", ort.Select(x => $"{x.t} {x.Item2:F3}")) + "; aralik: " +
          string.Join(", ", TurAd.Select(t => ol.Where(o => o.tur == t).Select(o => o.perde).DefaultIfEmpty(0f)).Select((p, i) => $"{TurAd[i]} {p.Min():F3}-{p.Max():F3}")));
        for (int i = 1; i < ort.Count; i++)
        {
            bool ok = ort[i - 1].Item2 > 0f && ort[i].Item2 / ort[i - 1].Item2 >= 1.06f;
            string s = $"komsu turler {ort[i - 1].t} -> {ort[i].t}: %{(ort[i].Item2 / Mathf.Max(ort[i - 1].Item2, 1e-4f) - 1f) * 100f:F1} ayri (>= %6)";
            // kapi art arda dogan 24 zombide; olumden sonra kalanlar rastgele bir alt kume, orada bilgi
            if (deste) Kontrol(ok, s);
            else L((ok ? "BILGI " : "BILGI (alt kume, %6 alti) ") + s);
        }
        foreach (var t in TurAd)
        {
            var say = ol.Where(o => o.tur == t).GroupBy(o => o.klip.name).Select(g => (g.Key, g.Count())).ToList();
            int en = say.Count > 0 ? say.Max(x => x.Item2) : 0, az = say.Count > 0 ? say.Min(x => x.Item2) : 0;
            int n = ol.Count(o => o.tur == t), setN = SesOrtami.TurDongu(t)?.Length ?? 0;
            string s = $"{t}: {n} zombi, klipler {string.Join(", ", say.Select(x => x.Key + " x" + x.Item2))}";
            // deste dengesi yalniz art arda doganlarda (olenler rastgele secildi)
            if (deste) Kontrol(say.Count == Mathf.Min(n, setN) && en - az <= 1, s + " (deste dengesi)");
            else L("  " + s);
        }
        var payEn = ol.GroupBy(o => o.klip).Select(g => g.Count()).DefaultIfEmpty(0).Max();
        Kontrol(ol.Count == 0 || payEn / (float)ol.Count <= 0.35f, $"bu kumede en yaygin tek klip %{(ol.Count > 0 ? 100f * payEn / ol.Count : 0f):F0} (<= %35)");
    }

    static void Bombaci()
    {
        var d = kume.FirstOrDefault(x => x != null && !x.OlduMu && x.GetComponent<BombaciAsker>() != null);
        if (d == null) { L("BILGI bombaci bulunamadi (Warzombie'de BombaciAsker yok)"); return; }
        var k = Dongu(d.gameObject);
        float p0 = k.pitch, v0 = k.volume;
        var b = d.GetComponent<BombaciAsker>();
        typeof(BombaciAsker).GetMethod("KosuyaGec", O).Invoke(b, null);
        Kontrol(Mathf.Abs(k.pitch - p0 * 1.12f) < 1e-4f && Mathf.Abs(k.volume - Mathf.Min(1f, v0 * 1.3f)) < 1e-4f && k.clip.name.StartsWith("zombi_asker"),
                $"bombaci pim sonrasi: {k.clip.name} perde {p0:F3} -> {k.pitch:F3} (x1.12), ses {v0:F2} -> {k.volume:F2} (x1.3, en cok 1)");
        // perdesi degisti: sonraki denetimlere girmesin; Death degil Destroy (gogusteki bomba dusup kumede patlamasin)
        kume.Remove(d);
        Object.Destroy(d.gameObject);
    }
}
