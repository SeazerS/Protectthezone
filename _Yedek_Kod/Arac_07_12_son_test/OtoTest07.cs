using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

// GECICI (sadece kopyada derlenen TEST oyununa girer, gercek projeye konmaz). Derlenmis oyun "-otoTest <klasor>" ile acilinca kendi gezer.
// SES HEP KISIK: AudioListener.volume her karede 0 + dinleyiciye takilan olcer veriyi okuyup sifirlar (hoparlore hic ses gitmez).
// Varsayilan akis (Fable 07.12 senaryolari):
//   S1 ilk acilis: surum / sirket / dil / kalite (IlkKalite) / zorluk / Bolum 2 kilidi / ayar paneli / CIKIS gercekten kapatir
//   S3 varyant: 5 kodla acilan anahtar (bomba / lamba cami _EMISSION, damla / zerre _FADING_ON, yazi UNDERLAY_ON) kamerada cizilir;
//      test build'i "strict shader variant matching" ile derlenir -> eksik varyant log'da hata
//   S4 ses: menude / oyunda / boss girisinde dinleyici RMS (kisik oncesi olculebiliyorsa) + calan kaynaklar + boss sozu klibi
//   S5 odak (mantik duzeyi): oynanis / duraklatma / boss ara sahnesi / ara sahne sonrasi; StarterAssetsInputs.OnApplicationFocus(true)
// "-perfTest": S2 - her iki bolumde aktif dalgada her kalite duzeyi icin 1920x1080 RT'ye 70 cizim (ilk 10 atilir), 1 piksel okuma ile GPU
//   senkronu, ortanca ms. Cikti: <klasor>\oto_test.txt + PNG'ler.
// "-zaferTest" (08.12 Fable): Karantina'da dalga sonu nefesi (F4) + son dalga -> zafer sahnesi -> zafer paneli, EN kosusunda TurkceTara.
public class OtoTest07 : MonoBehaviour
{
    static string klasor;
    static bool perf, zafer, sizinti, parca;
    // yalniz D4 sizinti olcumu suresince dinleyici sesi 1 (olcer ciktiyi yine sifirlar, mikser -80 dB)
    static bool olcumAcik;
    static int hata, uyari, bulgu, varyantHata;
    static readonly StringBuilder log = new StringBuilder();
    // 07.12: tekillestirilmis (ileti -> adet); 280 ayni NRE listeyi doldurup baska hatalari gizliyordu
    static readonly List<string> hatalar = new List<string>();
    static readonly Dictionary<string, int> hataAdet = new Dictionary<string, int>();
    const string TR = "ĞğİıŞşÇçÖöÜü";
    const BindingFlags O = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Basla()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-otoTest");
        if (i < 0 || i + 1 >= a.Length) return;
        AudioListener.volume = 0f;
        klasor = a[i + 1];
        perf = Array.IndexOf(a, "-perfTest") >= 0;
        zafer = Array.IndexOf(a, "-zaferTest") >= 0;
        sizinti = Array.IndexOf(a, "-sesSizinti") >= 0;
        parca = Array.IndexOf(a, "-parcaTest") >= 0;
        Directory.CreateDirectory(klasor);
        Application.logMessageReceived += (m, st, t) =>
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert)
            {
                hata++;
                if (m.IndexOf("variant", StringComparison.OrdinalIgnoreCase) >= 0) varyantHata++;
                string anahtar = $"{t}: {m.Split('\n')[0]} | {(st ?? "").Split('\n').FirstOrDefault()}";
                if (hataAdet.ContainsKey(anahtar)) hataAdet[anahtar]++;
                else if (hatalar.Count < 80) { hatalar.Add(anahtar); hataAdet[anahtar] = 1; }
            }
            else if (t == LogType.Warning) uyari++;
        };
        // 07.12: -kaliteZorla N -> SettingsManager acilista bu kaydi okur (Low / Very Low tam akis kosusu)
        int kz = Array.IndexOf(a, "-kaliteZorla");
        if (kz >= 0 && kz + 1 < a.Length && int.TryParse(a[kz + 1], out int zorla)) { PlayerPrefs.SetInt("GrafikKalitesi", zorla); PlayerPrefs.Save(); }
        int kb = Array.IndexOf(a, "-kareBoyut");
        if (kb >= 0 && kb + 1 < a.Length)
        {
            var p = a[kb + 1].Split('x');
            if (p.Length == 2 && int.TryParse(p[0], out int w) && int.TryParse(p[1], out int h) && w >= 320 && h >= 240) { kW = w; kH = h; }
        }
        var go = new GameObject("OtoTest07");
        DontDestroyOnLoad(go);
        go.AddComponent<OtoTest07>();
        // 10.12: oyuncu surumunde pembe (macenta) izleyici; olcum kosusunu bozmasin diye perfTest'te yok
        if (!perf) PembeIzleyici07.Ekle(klasor);
    }

    // ---------------------------------------------------------------- ses: kisik tut, dinleyiciye olcer tak
    public class SesOlcer : MonoBehaviour
    {
        public static readonly object Kilit = new object();
        public static double Toplam, Tepe;
        public static long Adet;
        void OnAudioFilterRead(float[] d, int ch)
        {
            double s = 0, t = 0;
            for (int i = 0; i < d.Length; i++) { double v = d[i]; s += v * v; if (v > t) t = v; else if (-v > t) t = -v; d[i] = 0f; }
            lock (Kilit) { Toplam += s; Adet += d.Length; if (t > Tepe) Tepe = t; }
        }
        public static void Sifirla() { lock (Kilit) { Toplam = 0; Adet = 0; Tepe = 0; } }
    }

    // 07.12 duzeltme: akis eşyordami bir istisnayla duserse oyun asili kalmasin
    bool bekciCalisti;
    void LateUpdate()
    {
        if (!bekciCalisti && Time.realtimeSinceStartup > (perf ? 540f : 480f)) { bekciCalisti = true; Bulgu("bekci: akis zamaninda bitmedi (eşyordam dustu mu?)"); Bitir(); }
        AudioListener.volume = olcumAcik ? 1f : 0f;
        foreach (var dl in FindObjectsOfType<AudioListener>())
            if (dl.GetComponent<SesOlcer>() == null) dl.gameObject.AddComponent<SesOlcer>();
    }

    // ---------------------------------------------------------------- kayit
    static void L(string s) { log.AppendLine($"[{Time.realtimeSinceStartup,6:F1} k{Time.frameCount}] {s}"); Yaz(""); }
    static void Yaz(string son)
    {
        var sb = new StringBuilder(log.ToString());
        sb.AppendLine($"hata(log)={hata} varyant_hata={varyantHata} uyari(log)={uyari} bulgu={bulgu}");
        foreach (var h in hatalar) sb.AppendLine($"  !! {hataAdet[h]} x {h}");
        if (son != "") sb.AppendLine(son);
        File.WriteAllText(Path.Combine(klasor, "oto_test.txt"), sb.ToString());
    }
    static void Bulgu(string s) { bulgu++; L("BULGU " + s); }
    static void Kontrol(bool ok, string s) { if (ok) L("TAMAM " + s); else Bulgu(s); }
    static void Bilgi(string s) => L("BILGI " + s);

    static object Cagir(object o, string ad, params object[] a)
    {
        var t = o as Type ?? o.GetType();
        var m = t.GetMethods(O).First(x => x.Name == ad && x.GetParameters().Length == a.Length);
        return m.Invoke(o is Type ? null : o, a);
    }
    static void AlanYaz(object o, string ad, object v) => o.GetType().GetField(ad, O).SetValue(o, v);

    static void TurkceTara(string yer)
    {
        if (!Dil.Ingilizce) return;
        var bulunan = new List<string>();
        foreach (var t in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (t == null || !t.enabled || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.gameObject.scene.name)) continue;
            string s = t.text;
            if (!string.IsNullOrEmpty(s) && s.IndexOfAny(TR.ToCharArray()) >= 0) bulunan.Add(Yol(t.transform) + " = \"" + Kisa(s) + "\"");
        }
        foreach (var t in Resources.FindObjectsOfTypeAll<UnityEngine.UI.Text>())
        {
            if (t == null || !t.enabled || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.gameObject.scene.name)) continue;
            string s = t.text;
            if (!string.IsNullOrEmpty(s) && s.IndexOfAny(TR.ToCharArray()) >= 0) bulunan.Add(Yol(t.transform) + " = \"" + Kisa(s) + "\"");
        }
        if (bulunan.Count == 0) L($"TAMAM turkce harf [{yer}] 0");
        else { Bulgu($"turkce harf [{yer}] {bulunan.Count}"); foreach (var b in bulunan.Take(25)) L("     " + b); }
    }
    // 07.12: siki build'de "Shader Standard pass 2 (ShadowCaster)" hatasi; editor taramasi kaynagi gostermedi, build icinde ara
    static void StandardTara(string yer)
    {
        var bulunan = new List<string>();
        foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
        {
            if (r == null || string.IsNullOrEmpty(r.gameObject.scene.name)) continue;
            foreach (var m in r.sharedMaterials)
            {
                string sh = m == null ? "(malzeme yok)" : m.shader == null ? "(shader yok)" : m.shader.name;
                if (sh != "Standard" && sh != "Standard (Specular setup)" && !sh.StartsWith("Legacy Shaders/Diffuse") && !sh.StartsWith("Legacy Shaders/VertexLit")) continue;
                bulunan.Add($"{Yol(r.transform)} [{r.GetType().Name}] etkin={r.gameObject.activeInHierarchy} renderer={r.enabled} golge={r.shadowCastingMode} malzeme='{(m != null ? m.name : "-")}' ({sh})");
            }
        }
        L($"STANDARD [{yer}] {bulunan.Count} renderer");
        foreach (var b in bulunan.Distinct().Take(20)) L("     " + b);
        // Fable: renderer'a bagli olmayan yuklu malzemeler de (parcacik, kod ile kurulan, gizli) Standard'a dusebilir
        var malz = new List<string>();
        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (m == null || m.shader == null) continue;
            string sh = m.shader.name;
            if (sh != "Standard" && sh != "Standard (Specular setup)" && !sh.StartsWith("Legacy Shaders/Diffuse") && !sh.StartsWith("Legacy Shaders/VertexLit")) continue;
            malz.Add($"malzeme='{m.name}' ({sh}) hideFlags={m.hideFlags}");
        }
        L($"STANDARD MALZEME [{yer}] {malz.Count}");
        foreach (var b in malz.Distinct().Take(20)) L("     " + b);
    }
    static string Kisa(string s) { s = s.Replace("\n", " / "); return s.Length > 90 ? s.Substring(0, 90) + "..." : s; }

    // 08.12 Fable D: ses kaynaginin sahibi (zombi / boss / yanki / ortam ...)
    static string SesSinifi(AudioSource s)
    {
        if (s.GetComponentInParent<BossZombi>() != null) return "BOSS";
        if (s.GetComponentInParent<Dusman>() != null) return "ZOMBI";
        for (var p = s.transform; p != null; p = p.parent)
            foreach (var mb in p.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                string n = mb.GetType().Name;
                if (n.StartsWith("Yanki")) return "YANKI";
                if (n == "BossGirisi" || n.StartsWith("Boss")) return "BOSS_" + n;
                if (n == "OrtamSesleri" || n == "OrtamYonetmeni" || n == "YagmurluHava" || n == "SesOrtami") return "ORTAM_" + n;
                if (n.StartsWith("Elektrik") || n.StartsWith("Jenerator") || n.StartsWith("Trafo") || n.StartsWith("Savunma")) return "ELEKTRIK_" + n;
                if (n == "SesCalar" || n == "GameManager" || n == "AudioManager") return n.ToUpperInvariant();
            }
        return "DIGER:" + s.transform.root.name;
    }

    // 08.12 Fable D: testin kendi sinifi (oyunun SesKapisi.Sinifla'sindan bagimsiz yazildi): KORU / ZOMBI / KES / ORTAM.
    // Havuz (SesHavuzu) kaynagi: giris basladiginda caliyorduysa KES (soner); giriste baslayan (bossun gok gurultusu, lamba) KORU.
    static long HavuzAnahtar(AudioSource s) => ((long)s.GetInstanceID() << 32) ^ (uint)(s.clip != null ? s.clip.GetInstanceID() : 0);
    static bool HavuzKaynagi(AudioSource s) => s.transform.parent != null && s.transform.parent.name == "SesHavuzu";
    static string TestSinif(AudioSource s, HashSet<long> havuzOnce = null)
    {
        string ad = s.clip != null ? s.clip.name.ToLowerInvariant() : "";
        bool zombiKlip = new[] { "normal", "ghost_run", "steps", "death", "scream" }.Contains(ad) || ad.Contains("zombie") || ad.Contains("uttering");
        bool kesKlip = ad.Contains("uzak_inleme") || ad.Contains("siren") || ad.Contains("alarm") || ad.Contains("heli");
        if (s.ignoreListenerPause) return "KORU";
        if (s.GetComponentInParent<BossZombi>() != null || s.GetComponentInParent<BossGirisi>() != null || s.GetComponentInParent<BossAtmosferi>() != null) return "KORU";
        if (ad.StartsWith("boss_") || ad.Contains("lamba_cizirti")) return "KORU";
        if (s.outputAudioMixerGroup != null && s.outputAudioMixerGroup.name == "Music") return "KORU";
        if (s.GetComponentInParent<Dusman>() != null) return "ZOMBI";
        if (HavuzKaynagi(s))
        {
            if (havuzOnce != null && havuzOnce.Contains(HavuzAnahtar(s))) return "KES";
            return zombiKlip ? "ZOMBI" : kesKlip ? "KES" : "KORU";
        }
        if (zombiKlip) return "ZOMBI";
        if (kesKlip || s.GetComponentInParent<Yanki>() != null || Yol(s.transform).Contains("Helikopter")) return "KES";
        return "ORTAM";
    }

    // ---------------------------------------------------------------- 08.12 Fable D4: kare basinda yazilan duzey ses motoruna sizar mi
    // SesKapisi kismayi kare sonunda yazip kare basinda geri aliyor; Unity duzeyi ses motoruna kare sonunda aktarmiyorsa geri alinan duzey sizar.
    // Tek dongu kaynagi (digerleri duraklatilir): kare basinda (sira -32000) 1, kare sonunda (sira 32000) 0 yazilir; kontrol kosusunda hep 1.
    // Hoparlore ses gitmez: olcer ciktiyi sifirlar, mikser MasterVolume -80 dB (sinyal gorulmezse -60). Kapi: sizinti RMS kontrolun >= 50 dB altinda.
    public static AudioSource sizintiKaynak;
    public static bool sizintiSifir;
    [DefaultExecutionOrder(-32000)] public class SizintiOnce : MonoBehaviour { void Update() { if (sizintiKaynak != null) sizintiKaynak.volume = 1f; } }
    [DefaultExecutionOrder(32000)] public class SizintiSon : MonoBehaviour { void LateUpdate() { if (sizintiKaynak != null) sizintiKaynak.volume = sizintiSifir ? 0f : 1f; } }
    static double RmsDb()
    {
        double t; long n;
        lock (SesOlcer.Kilit) { t = SesOlcer.Toplam; n = SesOlcer.Adet; }
        double r = n > 0 ? Math.Sqrt(t / n) : 0;
        return r > 0 ? 20 * Math.Log10(r) : double.NegativeInfinity;
    }
    IEnumerator SizintiAkis()
    {
        var kut = SesKutuphanesi.Al();
        var mikser = kut != null && kut.efektGrubu != null ? kut.efektGrubu.audioMixer : null;
        var klip = Resources.Load<AudioClip>("Atmosfer/boss_gerilim");
        if (mikser == null || klip == null) { Bulgu($"D4 sizinti: mikser {(mikser != null)} / klip {(klip != null)} yok"); Bitir(); yield break; }
        mikser.GetFloat("MasterVolume", out float eskiMaster);
        var duranlar = new List<AudioSource>();
        foreach (var s in FindObjectsOfType<AudioSource>()) if (s.isPlaying) { s.Pause(); duranlar.Add(s); }
        var go = new GameObject("SizintiKaynagi");
        var src = go.AddComponent<AudioSource>();
        src.clip = klip; src.loop = true; src.spatialBlend = 0f; src.outputAudioMixerGroup = kut.efektGrubu; src.ignoreListenerPause = true; src.priority = 0; src.volume = 1f;
        sizintiKaynak = src; sizintiSifir = false;
        go.AddComponent<SizintiOnce>(); go.AddComponent<SizintiSon>();
        L($"D4 sizinti: {duranlar.Count} kaynak duraklatildi, klip {klip.name} ({klip.length:F1} sn), eski master {eskiMaster:F1} dB");
        bool olculdu = false;
        foreach (float m in new[] { -80f, -60f })
        {
            mikser.SetFloat("MasterVolume", m);
            olcumAcik = true;
            if (!src.isPlaying) src.Play();
            yield return Bekle(0.5f);
            sizintiSifir = false; SesOlcer.Sifirla(); yield return Bekle(2f); double kontrol = RmsDb();
            sizintiSifir = true; yield return Bekle(0.3f); SesOlcer.Sifirla(); yield return Bekle(2f); double sizan = RmsDb();
            sizintiSifir = false; yield return Bekle(0.3f); SesOlcer.Sifirla(); yield return Bekle(2f); double kontrol2 = RmsDb();
            L($"D4 sizinti [master {m:F0} dB]: kontrol {kontrol:F1} dBFS, sizinti {sizan:F1} dBFS, kontrol2 {kontrol2:F1} dBFS");
            if (double.IsInfinity(kontrol) || double.IsInfinity(kontrol2) || kontrol < -250) { Bilgi($"master {m:F0} dB'de sinyal gorulmedi, bir sonraki duzey"); continue; }
            double taban = Math.Min(kontrol, kontrol2);
            Kontrol(sizan <= taban - 50, $"D4: kare basinda geri alinan duzey ses motoruna sizmiyor (sizinti {(double.IsInfinity(sizan) ? "-inf" : sizan.ToString("F1"))} <= kontrol {taban:F1} - 50 dB)");
            olculdu = true;
            break;
        }
        if (!olculdu) Bulgu("D4: iki master duzeyinde de sinyal yok, sizinti olculemedi");
        olcumAcik = false;
        src.Stop();
        sizintiKaynak = null;
        Destroy(go);
        mikser.SetFloat("MasterVolume", eskiMaster);
        foreach (var s in duranlar) if (s != null) s.UnPause();
        yield return Bekle(0.5f);
        Bitir();
    }

    bool sesIzleBitti = true;
    // 08.12 Fable D: boss girisi boyunca her karenin SONUNDA (kisma yazildiktan sonra) her kaynak; giris oncesi son etkin duzey taban.
    // Kapilar: giristen 0.4 sn sonra bitise kadar ZOMBI / KES etkin duzey 0; ORTAM giris oncesinin <= 0.35 kati; bitisten 1.5 sn sonra kapi acik,
    // zombi donguleri eski duzeyinde (+-0.001). Giris ortasinda dogan zombi ve olen zombinin olum sesi de susmali.
    IEnumerator BossSesIzle(GameObject ornekKalip)
    {
        var once = new Dictionary<int, float>();
        float b0 = Time.realtimeSinceStartup;
        while (!BossGirisi.Oynuyor && Time.realtimeSinceStartup - b0 < 25f)
        {
            yield return new WaitForEndOfFrame();
            if (BossGirisi.Oynuyor) break;
            foreach (var s in FindObjectsOfType<AudioSource>()) once[s.GetInstanceID()] = s.volume;
        }
        if (!BossGirisi.Oynuyor) { Bulgu("D: boss girisi 25 sn'de baslamadi, ses olculemedi"); sesIzleBitti = true; yield break; }
        // giris basladigi karenin sonunda havuzda calanlar
        var havuzOnce = new HashSet<long>();
        foreach (var s in FindObjectsOfType<AudioSource>()) if (s.isPlaying && HavuzKaynagi(s)) havuzOnce.Add(HavuzAnahtar(s));
        float t0 = Time.realtimeSinceStartup, bitis = -1f;
        var dokum = new Dictionary<string, Vector4>();
        int zIhlal = 0, kIhlal = 0, oIhlal = 0, olcum = 0, oOlcum = 0;
        string zOrnek = "", kOrnek = "", oOrnek = "";
        float oOranEnCok = 0f, oTabanEnCok = 0f;
        // Fable D: Devret'te ortam kaynaginda tek kare sicramasi (<= 0.05) ve giris boyunca ortam toplami (bilgi)
        // sicrama ikiye ayrilir: kapinin katkisi (asil duzeydeki degisimle aciklanamayan) KAPI, betigin kendi asil duzey sicramasi (lamba yanmasi) BILGI
        var oncekiV = new Dictionary<int, Vector2>();
        float sicramaEnCok = 0f, betikSicramaEnCok = 0f, ortamTopEnAz = float.MaxValue, ortamTopOnce = 0f;
        string sicramaOrnek = "", betikOrnek = "";
        foreach (var s in FindObjectsOfType<AudioSource>())
            if (s.isPlaying && TestSinif(s, havuzOnce) == "ORTAM" && once.TryGetValue(s.GetInstanceID(), out var ov)) ortamTopOnce += ov;
        bool dogdu = false, oldurdu = false, donusBakildi = false;
        Dusman yeni = null, olen = null;
        while (true)
        {
            yield return new WaitForEndOfFrame();
            float t = Time.realtimeSinceStartup - t0;
            bool suruyor = BossGirisi.Oynuyor;
            if (!suruyor && bitis < 0f) bitis = t;
            float ortamTop = 0f;
            foreach (var s in FindObjectsOfType<AudioSource>())
            {
                string sinif = TestSinif(s, havuzOnce);
                float v = s.volume;
                if (sinif == "ORTAM")
                {
                    int sid = s.GetInstanceID();
                    if (s.isPlaying) ortamTop += v;
                    float tb = SesKapisi.TabanDuzeyi(s, out float tbv) ? tbv : v;
                    if (bitis >= 0f && t <= bitis + 1.6f && oncekiV.TryGetValue(sid, out Vector2 p))
                    {
                        // onceki karedeki kapi orani bu karenin asil duzeyine uygulansaydi
                        float oran = p.y > 0.001f ? p.x / p.y : 1f;
                        float j = Mathf.Abs(v - tb * oran);
                        if (j > sicramaEnCok) { sicramaEnCok = j; sicramaOrnek = $"{Yol(s.transform)} {(s.clip != null ? s.clip.name : "-")} {p.x:F3} -> {v:F3} (asil {p.y:F3} -> {tb:F3}) t {t:F2}"; }
                        float jb = Mathf.Abs(tb - p.y);
                        if (jb > betikSicramaEnCok) { betikSicramaEnCok = jb; betikOrnek = $"{Yol(s.transform)} {(s.clip != null ? s.clip.name : "-")} asil {p.y:F3} -> {tb:F3} t {t:F2}"; }
                    }
                    oncekiV[sid] = new Vector2(v, tb);
                }
                if (s.isPlaying)
                {
                    string k = $"{sinif} | {SesSinifi(s)} | {Yol(s.transform)} | {(s.clip != null ? s.clip.name : "-")}";
                    if (dokum.TryGetValue(k, out var d)) dokum[k] = new Vector4(d.x, t, Mathf.Max(d.z, v), d.w);
                    else dokum[k] = new Vector4(t, t, v, once.TryGetValue(s.GetInstanceID(), out var o0) ? o0 : -1f);
                }
                if (!suruyor || t < 0.4f || !s.isPlaying) continue;
                olcum++;
                if (sinif == "ZOMBI" && v > 0.001f) { zIhlal++; if (zOrnek == "") zOrnek = $"{Yol(s.transform)} {(s.clip != null ? s.clip.name : "-")} {v:F3} t {t:F2}"; }
                if (sinif == "KES" && v > 0.001f) { kIhlal++; if (kOrnek == "") kOrnek = $"{Yol(s.transform)} {(s.clip != null ? s.clip.name : "-")} {v:F3} t {t:F2}"; }
                if (sinif == "ORTAM")
                {
                    float r = once.TryGetValue(s.GetInstanceID(), out var o) ? o : (SesKapisi.TabanDuzeyi(s, out var tb) ? tb : -1f);
                    if (r > 0.001f && t > 0.4f)
                    {
                        oOlcum++;
                        oOranEnCok = Mathf.Max(oOranEnCok, v / r);
                        // bilgi: kaynagin o anki asil duzeyine gore (lamba vizıltısı gibi duzeyi kendiliginden degisenler)
                        if (SesKapisi.TabanDuzeyi(s, out var tbn) && tbn > 0.001f) oTabanEnCok = Mathf.Max(oTabanEnCok, v / tbn);
                        if (v > 0.35f * r + 1e-4f) { oIhlal++; if (oOrnek == "") oOrnek = $"{Yol(s.transform)} {(s.clip != null ? s.clip.name : "-")} {v:F3} / once {r:F3} t {t:F2}"; }
                    }
                }
            }
            if (suruyor && t >= 0.4f) ortamTopEnAz = Mathf.Min(ortamTopEnAz, ortamTop);
            // giris ortasinda yeni zombi dogar, biri olur (olum sesi)
            if (suruyor && !dogdu && t >= 3f && ornekKalip != null)
            {
                dogdu = true;
                Cagir(GameManager.Instance, "DusmanOlustur", ornekKalip);
                yeni = Dusman.Hepsi.LastOrDefault();
                L($"D: giris ortasinda zombi dogdu ({(yeni != null ? yeni.name : "-")}) t {t:F2}");
            }
            if (suruyor && !oldurdu && t >= 3.5f)
            {
                oldurdu = true;
                olen = Dusman.Hepsi.FirstOrDefault(d => d != null && !d.OlduMu && d.GetComponent<BossZombi>() == null && d != yeni);
                if (olen != null) { olen.Death(); L($"D: giris ortasinda zombi oldu ({olen.name}) t {t:F2}"); }
            }
            if (bitis >= 0f && !donusBakildi && t >= bitis + 1.5f)
            {
                donusBakildi = true;
                Kontrol(SesKapisi.TakipSayisi == 0 && SesKapisi.ZombiKazanc >= 1f && SesKapisi.KesKazanc >= 1f && SesKapisi.OrtamKazanc >= 1f,
                    $"D: bitisten 1.5 sn sonra kapi acik (takip {SesKapisi.TakipSayisi}, kazanc zombi {SesKapisi.ZombiKazanc:F3} kes {SesKapisi.KesKazanc:F3} ortam {SesKapisi.OrtamKazanc:F3})");
                int esit = 0, fark = 0; string fOrnek = "";
                foreach (var s in FindObjectsOfType<AudioSource>())
                {
                    if (TestSinif(s) != "ZOMBI" || !s.loop || !once.TryGetValue(s.GetInstanceID(), out var o)) continue;
                    if (Mathf.Abs(s.volume - o) <= 0.001f) esit++; else { fark++; if (fOrnek == "") fOrnek = $"{Yol(s.transform)} {s.volume:F3} / once {o:F3}"; }
                }
                Kontrol(fark == 0 && esit > 0, $"D: bitisten 1.5 sn sonra zombi donguleri eski duzeyinde (esit {esit}, farkli {fark}{(fOrnek != "" ? ": " + fOrnek : "")})");
            }
            if (bitis >= 0f && t >= bitis + 2.0f) break;
            if (t > 45f) { Bulgu("D: giris 45 sn'de bitmedi"); break; }
        }
        L($"SES DOKUM [boss girisi, 0. kareden bitis+1 sn] {dokum.Count} kaynak; bitis {bitis:F2} sn (sinif | sahibi | yol | klip: ilk-son sn, en yuksek etkin ses, giris oncesi)");
        foreach (var kv in dokum.OrderBy(x => x.Key)) L($"     {kv.Key}: {kv.Value.x:F2}-{kv.Value.y:F2} sn, en yuksek {kv.Value.z:F3}, once {(kv.Value.w >= 0f ? kv.Value.w.ToString("F3") : "-")}");
        L("SES DOKUM sinif ozeti: " + string.Join(", ", dokum.Keys.GroupBy(x => x.Split('|')[0].Trim()).Select(g => $"{g.Key} {g.Count()}")));
        Kontrol(zIhlal == 0, $"D: giristen 0.4 sn sonra bitise kadar ZOMBI etkin duzey 0 ({olcum} kaynak-kare, ihlal {zIhlal}{(zOrnek != "" ? ": " + zOrnek : "")})");
        Kontrol(kIhlal == 0, $"D: alarm / siren / uzak inilti / helikopter / yanki 0 (ihlal {kIhlal}{(kOrnek != "" ? ": " + kOrnek : "")})");
        Kontrol(oIhlal == 0 && oOlcum > 0, $"D: ORTAM giris oncesinin <= 0.35 kati ({oOlcum} olcum, en yuksek oran {oOranEnCok:F3}, ihlal {oIhlal}{(oOrnek != "" ? ": " + oOrnek : "")})");
        Bilgi($"D: ORTAM o anki asil duzeyine gore en yuksek oran {oTabanEnCok:F3} (kapi carpani {SesKapisi.OrtamDuzeyi:F2})");
        Kontrol(sicramaEnCok <= 0.05f, $"D: Devret'ten sonra ortam kaynaginda kapinin yaptigi tek kare sicrama <= 0.05 (en buyuk {sicramaEnCok:F3}{(sicramaOrnek != "" ? ": " + sicramaOrnek : "")})");
        Bilgi($"D: ayni pencerede betigin kendi asil duzey sicramasi en cok {betikSicramaEnCok:F3}{(betikOrnek != "" ? ": " + betikOrnek : "")} (lamba yanmasi vb., kapidan bagimsiz)");
        Bilgi($"D: ortam toplami giris oncesi {ortamTopOnce:F3}, giris boyunca en az {(ortamTopEnAz < float.MaxValue ? ortamTopEnAz : -1f):F3}{(ortamTopEnAz < 0.001f ? " (SIFIRA INDI)" : "")}");
        Kontrol(dogdu && yeni != null, "D: giris ortasinda dogan zombi olculdu (sesi ZOMBI kapisinda)");
        sesIzleBitti = true;
    }
    static string Yol(Transform t) { var p = new List<string>(); for (int i = 0; t != null && i < 5; i++, t = t.parent) p.Insert(0, t.name); return string.Join("/", p); }

    // ---------------------------------------------------------------- kare: ana kamera + ekran tuvalleri (gecici kameraya alinir)
    // -kareBoyut WxH (Fable G1 / G2: 16:10 kosusu); varsayilan 1280x720
    static int kW = 1280, kH = 720;
    IEnumerator Cek(string ad)
    {
        int W = kW, H = kH;
        var sahneRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var uiRt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
        var uiGo = new GameObject("OtoTestUiKam");
        var uiKam = uiGo.AddComponent<Camera>();
        uiKam.clearFlags = CameraClearFlags.SolidColor;
        uiKam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        uiKam.cullingMask = ~0;
        uiKam.nearClipPlane = 0.01f;
        uiKam.farClipPlane = 200f;
        uiKam.enabled = false;
        uiKam.targetTexture = uiRt;
        uiGo.transform.position = new Vector3(0f, -5000f, 0f);
        var degisen = FindObjectsOfType<Canvas>().Where(c => c.isRootCanvas && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
        foreach (var c in degisen)
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = uiKam;
            c.planeDistance = 100f - Mathf.Clamp(c.sortingOrder, -500, 500) * 0.15f;
        }
        Canvas.ForceUpdateCanvases();
        for (int i = 0; i < 3; i++) yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D sahne = null, ui = null;
        try
        {
            Camera kam = Camera.main;
            if (kam == null || !kam.isActiveAndEnabled) kam = FindObjectsOfType<Camera>().Where(k => k.enabled && k != uiKam && k.targetTexture == null).OrderByDescending(k => k.depth).FirstOrDefault();
            if (kam != null) { var e = kam.targetTexture; kam.targetTexture = sahneRt; kam.Render(); kam.targetTexture = e; }
            uiKam.Render();
            sahne = Oku(sahneRt, W, H);
            ui = Oku(uiRt, W, H);
            var sp = sahne.GetPixels32();
            var up = ui.GetPixels32();
            for (int i = 0; i < sp.Length; i++)
            {
                float a = up[i].a / 255f;
                if (a <= 0f) continue;
                sp[i] = new Color32((byte)(up[i].r * a + sp[i].r * (1f - a)), (byte)(up[i].g * a + sp[i].g * (1f - a)), (byte)(up[i].b * a + sp[i].b * (1f - a)), 255);
            }
            sahne.SetPixels32(sp);
            sahne.Apply();
            File.WriteAllBytes(Path.Combine(klasor, ad + ".png"), sahne.EncodeToPNG());
            L($"kare {ad} (kamera {(kam != null ? kam.name : "YOK")}, tuval {degisen.Count})");
        }
        catch (Exception e) { Bulgu("kare " + ad + " alinamadi: " + e.Message); }
        foreach (var c in degisen) if (c != null) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null; }
        Destroy(uiGo);
        if (sahne != null) Destroy(sahne);
        if (ui != null) Destroy(ui);
        sahneRt.Release(); uiRt.Release();
    }

    static Texture2D Oku(RenderTexture rt, int w, int h)
    {
        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        t.Apply();
        RenderTexture.active = onceki;
        return t;
    }

    static IEnumerator Bekle(float sn) { float b = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - b < sn) yield return null; }

    // ---------------------------------------------------------------- S4 ses penceresi
    struct SesSonuc { public double rms, tepe; public int calan, ilerleyen; public string klipler; }
    SesSonuc sonSes;
    IEnumerator SesPencere(string yer, float sn)
    {
        SesOlcer.Sifirla();
        var kaynaklar = FindObjectsOfType<AudioSource>().Where(s => s.isActiveAndEnabled && s.clip != null && s.isPlaying).ToList();
        var zaman = kaynaklar.ToDictionary(s => s, s => s.time);
        var klipler = new HashSet<string>(kaynaklar.Select(s => s.clip.name));
        float b = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - b < sn)
        {
            foreach (var s in FindObjectsOfType<AudioSource>()) if (s.isActiveAndEnabled && s.isPlaying && s.clip != null) klipler.Add(s.clip.name);
            yield return null;
        }
        int ilerleyen = kaynaklar.Count(s => s != null && s.isPlaying && Mathf.Abs(s.time - zaman[s]) > 0.05f);
        double rms, tepe; long adet;
        lock (SesOlcer.Kilit) { adet = SesOlcer.Adet; rms = adet > 0 ? Math.Sqrt(SesOlcer.Toplam / adet) : 0; tepe = SesOlcer.Tepe; }
        sonSes = new SesSonuc { rms = rms, tepe = tepe, calan = kaynaklar.Count, ilerleyen = ilerleyen, klipler = string.Join(", ", klipler.Take(14)) };
        string dB = rms > 0 ? (20 * Math.Log10(rms)).ToString("F1") + " dBFS" : "-inf";
        L($"SES [{yer}] dinleyici RMS {dB} tepe {tepe:F3} ornek {adet}; calan kaynak {kaynaklar.Count}, zamani ilerleyen {ilerleyen}; dinleyici sesi {AudioListener.volume} duraklat={AudioListener.pause}");
        L($"     klipler: {sonSes.klipler}");
    }

    static void MikserYaz()
    {
        foreach (var m in Resources.FindObjectsOfTypeAll<AudioMixer>())
        {
            var sb = new StringBuilder();
            foreach (var p in new[] { "MasterVolume", "MusicVolume", "SFXVolume" }) sb.Append(m.GetFloat(p, out float v) ? $" {p}={v:F1}dB" : $" {p}=yok");
            L($"mikser {m.name}:{sb}");
        }
    }

    // ---------------------------------------------------------------- S5 odak (mantik): oyunun alt-tab yollarini taklit et
    static void OdakKaybi()
    {
        // GameManager.OnApplicationFocus(false) batch'te erken doner: ayni kosullarla PauseGame
        var gm = GameManager.Instance;
        if (gm == null) return;
        bool bitti = gm.OyunBitti;
        bool engel = bitti || GameManager.isGamePaused || GirisSahnesi.Oynuyor || ZaferSahnesi.Aktif || gm.PausePanel == null || gm.PausePanel.activeSelf || (gm.SettingsPanel != null && gm.SettingsPanel.activeSelf);
        if (!engel) Cagir(gm, "PauseGame");
    }
    static void OdakDonusu()
    {
        foreach (var g in FindObjectsOfType<StarterAssets.StarterAssetsInputs>()) Cagir(g, "OnApplicationFocus", true);
    }
    static string ImlecDurum() => $"lockState={Cursor.lockState} visible={Cursor.visible} timeScale={Time.timeScale} duraklatildi={GameManager.isGamePaused} panel={(GameManager.Instance != null && GameManager.Instance.PausePanel != null && GameManager.Instance.PausePanel.activeSelf)}";

    // ---------------------------------------------------------------- S3 varyant denemesi: oyundaki gibi kopya malzeme + anahtar, kamerada ciz
    IEnumerator VaryantDeneme(string yer)
    {
        var kam = Camera.main;
        if (kam == null) { Bilgi("varyant denemesi: kamera yok"); yield break; }
        var tum = Resources.FindObjectsOfTypeAll<Material>();
        var liste = new (string mat, string anahtar)[]
        {
            ("Granate", "_EMISSION"), ("street_lamp_01_glass", "_EMISSION"), ("street_lamp_02_glass", "_EMISSION"),
            ("namlu_duman_Saydam", "_FADING_ON"), ("NamluYildiz_Ek", "_FADING_ON"), ("DustPuffParticle_D", "_FADING_ON"),
        };
        var rt = new RenderTexture(640, 360, 24);
        foreach (var (ad, anahtar) in liste)
        {
            var k = tum.FirstOrDefault(m => m != null && m.name == ad);
            if (k == null) { Bilgi($"varyant [{yer}] {ad}: malzeme bu sahnede yuklu degil"); continue; }
            // 07.12: CreatePrimitive player'da yerlesik Default-Material (Standard) takiyor; Standard denetimine bulasmasin
            var q = new GameObject("OtoTestVaryantQuad");
            q.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            q.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.transform.position = kam.transform.position + kam.transform.forward * 1.2f;
            q.transform.rotation = Quaternion.LookRotation(kam.transform.forward, kam.transform.up);
            var m2 = new Material(k);
            m2.EnableKeyword(anahtar);
            q.GetComponent<Renderer>().sharedMaterial = m2;
            int once = varyantHata, onceH = hata;
            for (int i = 0; i < 3; i++)
            {
                var e = kam.targetTexture; kam.targetTexture = rt; kam.Render(); kam.targetTexture = e;
                yield return null;
            }
            Kontrol(varyantHata == once, $"varyant [{yer}] {ad} + {anahtar} ({k.shader.name}): eksik varyant hatasi {varyantHata - once}, yeni log hatasi {hata - onceH}");
            Destroy(q); Destroy(m2);
        }
        // yazi: acilis yazisinin fosfor isimasi (UNDERLAY_ON)
        var font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f => f.name == "RussoOne TR SDF");
        if (font != null)
        {
            var go = new GameObject("VaryantYazi");
            go.transform.position = kam.transform.position + kam.transform.forward * 2f;
            go.transform.rotation = Quaternion.LookRotation(kam.transform.forward, kam.transform.up);
            var tm = go.AddComponent<TextMeshPro>();
            tm.font = font;
            tm.text = "VARYANT";
            tm.fontSize = 4;
            var mm = new Material(font.material);
            mm.EnableKeyword("UNDERLAY_ON");
            tm.fontSharedMaterial = mm;
            int once = varyantHata;
            for (int i = 0; i < 3; i++) { var e = kam.targetTexture; kam.targetTexture = rt; kam.Render(); kam.targetTexture = e; yield return null; }
            Kontrol(varyantHata == once, $"varyant [{yer}] RussoOne TR SDF + UNDERLAY_ON ({mm.shader.name}): eksik varyant hatasi {varyantHata - once}");
            Destroy(go); Destroy(mm);
        }
        else Bilgi("varyant: RussoOne TR SDF yuklu degil");
        rt.Release();
    }

    // ---------------------------------------------------------------- S2 GPU olcumu
    IEnumerator GpuOlc(string yer)
    {
        var kam = Camera.main;
        if (kam == null) { Bulgu("gpu olcumu: kamera yok"); yield break; }
        string kart = SystemInfo.graphicsDeviceName;
        L($"GPU [{yer}] kart='{kart}' vram={SystemInfo.graphicsMemorySize} MB gecerli olcum (Intel)={kart.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0}");
        int eski = QualitySettings.GetQualityLevel();
        var rt = new RenderTexture(1920, 1080, 24);
        var t1 = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        var sw = new Stopwatch();
        for (int q = 0; q < QualitySettings.names.Length; q++)
        {
            QualitySettings.SetQualityLevel(q, true);
            for (int i = 0; i < 4; i++) yield return null;
            int hata0 = hata;
            var ms = new List<double>();
            for (int i = 0; i < 70; i++)
            {
                sw.Restart();
                var e = kam.targetTexture; kam.targetTexture = rt; kam.Render(); kam.targetTexture = e;
                var onceki = RenderTexture.active; RenderTexture.active = rt; t1.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); t1.Apply(); RenderTexture.active = onceki;
                sw.Stop();
                if (i >= 10) ms.Add(sw.Elapsed.TotalMilliseconds);
                if (i % 10 == 9) yield return null;
            }
            ms.Sort();
            double ort = ms[ms.Count / 2];
            L($"GPU [{yer}] kalite {q} {QualitySettings.names[q],-10} ortanca {ort,6:F1} ms (~{1000.0 / ort:F0} kare/sn, RT 1920x1080, sunum ve HUD haric) en iyi {ms[0]:F1} en kotu {ms[ms.Count - 1]:F1}; zombi {Dusman.Hepsi.Count}; bu duzeyde yeni log hatasi {hata - hata0}");
            // 07.12: duzeyin goruntusu (Low'da ana isik kapali: Medium ile karsilastirma icin)
            {
                var e = kam.targetTexture; kam.targetTexture = rt; kam.Render(); kam.targetTexture = e;
                var tam = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                var onceki = RenderTexture.active; RenderTexture.active = rt; tam.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tam.Apply(); RenderTexture.active = onceki;
                File.WriteAllBytes(Path.Combine(klasor, $"kalite_{yer}_{q}.jpg"), tam.EncodeToJPG(85));
                Destroy(tam);
            }
        }
        QualitySettings.SetQualityLevel(eski, true);
        rt.Release();
        Destroy(t1);
    }

    // ---------------------------------------------------------------- akis
    AnaMenu menu;
    // 07.12 duzeltme: ilk acilista marka / acilis daha baslamadan menu hazir sayiliyordu; giris istendiyse once baslamasini, sonra 1 sn
    // boyunca ikisinin de kapali kalmasini bekler (marka ile acilis arasindaki tek karelik bosluk bitmis sayilmasin)
    IEnumerator MenuBekle(string neden, bool girisBekle = false)
    {
        float b = Time.realtimeSinceStartup;
        menu = null;
        bool acilisKare = false, markaKare = false, girisGoruldu = false;
        float bos = 0f;
        var argv = Environment.GetCommandLineArgs();
        bool girisVar = girisBekle && (Array.IndexOf(argv, "-acilisGoster") >= 0 || Array.IndexOf(argv, "-markaGoster") >= 0);
        while (Time.realtimeSinceStartup - b < 120f)
        {
            bool giris = AcilisGirisi.Calisiyor || MarkaGirisi.Calisiyor;
            if (giris) { girisGoruldu = true; bos = 0f; } else bos += Time.unscaledDeltaTime;
            if (!markaKare && MarkaGirisi.Calisiyor && MarkaGirisi.Zamani > 3f) { markaKare = true; yield return Cek("00_marka"); }
            if (!acilisKare && AcilisGirisi.Calisiyor && AcilisGirisi.Zamani > 6f) { acilisKare = true; yield return Cek("00_acilis"); }
            if (SceneManager.GetActiveScene().name == "AnaMenu") menu = FindObjectOfType<AnaMenu>();
            bool girisBitti = !girisVar || (girisGoruldu && bos > 1f) || (!girisGoruldu && Time.realtimeSinceStartup - b > 5f);
            if (menu != null && !giris && girisBitti) break;
            yield return null;
        }
        if (girisVar) L($"giris: goruldu={girisGoruldu} marka karesi={markaKare} acilis karesi={acilisKare} {Time.realtimeSinceStartup - b:F1} sn");
        if (menu == null) Bulgu($"ana menu gelmedi ({neden}), sahne={SceneManager.GetActiveScene().name}");
        else L($"ana menu geldi ({neden}) {Time.realtimeSinceStartup - b:F1} sn");
        yield return Bekle(2.5f);
    }

    static int IlkKaliteKarari()
    {
        var m = typeof(SettingsManager).GetMethod("IlkKalite", O);
        return m != null ? (int)m.Invoke(null, null) : -99;
    }

    IEnumerator Start()
    {
        L($"surum={Application.version} urun='{Application.productName}' sirket='{Application.companyName}' unity={Application.unityVersion} mod={(perf ? "perf" : "tam")}");
        L($"sistem dili={Application.systemLanguage} oyun dili={Dil.Aktif} dil kaydi var={PlayerPrefs.HasKey("Dil")} kart='{SystemInfo.graphicsDeviceName}' vram={SystemInfo.graphicsMemorySize} gfx={SystemInfo.graphicsDeviceType}");
        L($"ekran={Screen.width}x{Screen.height} tamEkran={Screen.fullScreen} mod={Screen.fullScreenMode} hedefFps={Application.targetFrameRate} ilk kayit sayaci={PlayerPrefs.GetInt("OtoTestAcilis", 0)}");
        PlayerPrefs.SetInt("OtoTestAcilis", PlayerPrefs.GetInt("OtoTestAcilis", 0) + 1);
        PlayerPrefs.Save();
        yield return MenuBekle("ilk acilis", true);
        if (menu == null) { Bitir(); yield break; }
        int ilk = IlkKaliteKarari();
        L($"kalite: uygulanan {QualitySettings.GetQualityLevel()} ({QualitySettings.names[QualitySettings.GetQualityLevel()]}), IlkKalite karari {ilk}, kayitli GrafikKalitesi var={PlayerPrefs.HasKey("GrafikKalitesi")}");
        L($"zorluk={Zorluk.Secili} bolum1 temiz={Rekorlar.Temizlendi("KarantinaSokagi")} toplam oldurme={Rekorlar.ToplamOldurme}");
        if (sizinti) { yield return SizintiAkis(); yield break; }
        if (perf) { yield return PerfAkis(); yield break; }
        if (zafer) { yield return ZaferAkis(); yield break; }
        if (parca) { yield return ParcaAkis(); yield break; }

        MikserYaz();
        TurkceTara("ana menu");
        yield return Cek("01_menu");
        yield return SesPencere("menu", 2.5f);
        menu.Ayarlar(); yield return Bekle(1.5f); TurkceTara("ayarlar"); yield return Cek("02_ayarlar");
        menu.Geri(); yield return Bekle(0.8f);
        menu.NasilOynanir(); yield return Bekle(1.5f); TurkceTara("nasil oynanir"); yield return Cek("03_nasil");
        menu.Geri(); yield return Bekle(0.8f);
        menu.Sicil(); yield return Bekle(1.5f); TurkceTara("sicil"); yield return Cek("04_sicil");
        menu.Geri(); yield return Bekle(0.8f);
        menu.Oyna(); yield return Bekle(1.5f); TurkceTara("harita secimi"); yield return Cek("05_harita");

        // 07.12 duzeltme: ikinci acilista Bolum 2 aciksa kilit denemesi yapilmaz (acik bolume tiklamak Sehir'i yukluyordu)
        bool acikti = Rekorlar.Temizlendi("KarantinaSokagi");
        if (acikti) Bilgi("Bolum 2 zaten acik (ikinci acilis: kayit kaldi); kilit denemesi atlandi");
        else
        {
            menu.HaritaSec("SampleScene");
            yield return Bekle(2f);
            Kontrol(SceneManager.GetActiveScene().name == "AnaMenu", "kilitli Bolum 2 acilmadi (ilk acilis)");
            if (SceneManager.GetActiveScene().name != "AnaMenu")
            {
                yield return MenuBekle("Bolum 2 erken acildi");
                if (menu == null) { Bitir(); yield break; }
            }
        }
        yield return Cek("06_kilit");

        yield return Oyna("KarantinaSokagi", "1", false);
        yield return MenuBekle("Bolum 1 sonrasi");
        if (menu == null) { Bitir(); yield break; }

        PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + (Zorluk.Seviye)0, 1);
        PlayerPrefs.Save();
        Kontrol(Rekorlar.Temizlendi("KarantinaSokagi"), "test icin Bolum 1 temiz sayildi (Bolum 2 acik)");
        yield return Oyna("SampleScene", "2", true);
        yield return MenuBekle("Bolum 2 sonrasi");
        if (menu == null) { Bitir(); yield break; }

        StandardTara("son ana menu");
        L("CIKIS dugmesi");
        Yaz($"BITTI hata(log)={hata} varyant_hata={varyantHata} bulgu={bulgu} (cikis bekleniyor)");
        menu.Cikis();
        yield return Bekle(10f);
        Bulgu("CIKIS'tan 10 sn sonra oyun hala acik");
        Bitir();
    }

    // ---------------------------------------------------------------- Fable G2: gorev karti acikken yildiz hedefleri paneli gizli, kart (ve ilk
    // oyunlardaki yanki karti) kapaninca geri gelir. 0 = kart bekleniyor, 1 = acik goruldu (kare alindi), 2 = kapanis denetlendi
    int kartDurum;
    float kartAcilis = -1f, kartKapanis = -1f;
    static float HedefAlfa()
    {
        var dh = DalgaHedefleri.Aktif;
        if (dh == null) return -1f;
        var f = typeof(DalgaHedefleri).GetField("grup", O);
        var g = f != null ? f.GetValue(dh) as CanvasGroup : null;
        return g != null ? g.alpha : -1f;
    }
    static bool YankiKartiGorunur()
    {
        var gm = GameManager.Instance;
        var ya = gm != null ? gm.GetComponent<YankiAnlatimi>() : null;
        return ya != null && ya.KartGorunur;
    }
    IEnumerator KartIzle(string harita, string no)
    {
        float simdi = Time.realtimeSinceStartup;
        if (kartDurum == 0)
        {
            if (!GeriBildirimHUD.DuyuruKartiAcik) { kartAcilis = -1f; yield break; }
            if (kartAcilis < 0f) kartAcilis = simdi;
            if (simdi - kartAcilis < 0.8f) yield break;
            float a = HedefAlfa();
            Kontrol(a < 0.05f, $"G2 {harita} gorev karti acikken yildiz paneli gizli: alfa {a:F2}");
            yield return Cek($"1{no}_{harita}_gorev_karti");
            kartDurum = 1;
            yield break;
        }
        if (kartDurum != 1) yield break;
        if (GeriBildirimHUD.DuyuruKartiAcik || YankiKartiGorunur() || GameManager.isGamePaused) { kartKapanis = -1f; yield break; }
        if (kartKapanis < 0f) kartKapanis = simdi;
        if (simdi - kartKapanis < 0.8f) yield break;
        float b = HedefAlfa();
        Kontrol(b > 0.95f || b < 0f, $"G2 {harita} gorev karti kapaninca yildiz paneli geri geldi: alfa {b:F2}");
        yield return Cek($"1{no}_{harita}_kart_sonrasi");
        kartDurum = 2;
    }
    IEnumerator BekleKartIzle(float sure, string harita, string no)
    {
        float bas = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - bas < sure) { yield return KartIzle(harita, no); yield return null; }
    }

    // Fable G1: iki-uc satirli ipucu gelince jenerator destegi cipi ipucunun ustune kacar (cip alt >= ipucu ust + 8)
    IEnumerator DestekIpucu(string harita, string no)
    {
        var ust = GameObject.Find("GeriBildirimDuyuru");
        var cip = ust != null ? ust.transform.Find("JeneratorDestegi") as RectTransform : null;
        var ipucu = ust != null ? ust.transform.Find("Ipucu") as RectTransform : null;
        if (cip == null || ipucu == null) { Bilgi($"G1 {harita}: cip={cip != null} ipucu={ipucu != null}, atlandi"); yield break; }
        GeriBildirimHUD.Bildir("", Dil.F("JENERATÖRÜN DİBİNDE MERMİLERİN %{0} DAHA SERT VURUYOR, AKIM ZOMBİYİ SENDELETİR  ·  uzaklaşınca {1} sn daha sürer", 35, 3), 6f);
        yield return Bekle(1.2f);
        var c = new Vector3[4]; var k = new Vector3[4];
        cip.GetWorldCorners(c); ipucu.GetWorldCorners(k);
        var tuval = ust.GetComponentInParent<Canvas>();
        float olcek = tuval != null && tuval.scaleFactor > 0f ? tuval.scaleFactor : 1f;
        float cipAlt = c[0].y / olcek, ipucuUst = k[1].y / olcek;
        Kontrol(cipAlt >= ipucuUst + 7.5f, $"G1 {harita} destek cipi ipucunun ustunde: cip alt {cipAlt:F0} >= ipucu ust {ipucuUst:F0} + 8 (ipucu {ipucu.sizeDelta.x:F0}x{ipucu.sizeDelta.y:F0}, cip y {cip.anchoredPosition.y:F0}, ekran {Screen.width}x{Screen.height})");
        yield return Cek($"1{no}_{harita}_destek_ipucu");
    }

    IEnumerator Yukle(string harita)
    {
        if (menu == null) { Bulgu($"{harita}: ana menu yok, yukleme atlandi"); yield break; }
        menu.Oyna();
        yield return Bekle(0.8f);
        float b = Time.realtimeSinceStartup;
        menu.HaritaSec(harita);
        while ((SceneManager.GetActiveScene().name != harita || GameManager.Instance == null) && Time.realtimeSinceStartup - b < 120f) yield return null;
        if (SceneManager.GetActiveScene().name != harita || GameManager.Instance == null) { Bulgu($"{harita} 120 sn'de yuklenmedi"); yield break; }
        L($"{harita} yuklendi {Time.realtimeSinceStartup - b:F1} sn; fener={FindObjectOfType<ElFeneri>() != null}");
        StandardTara(harita + " yuklendi");
    }

    IEnumerator Oyna(string harita, string no, bool boss)
    {
        yield return Yukle(harita);
        if (SceneManager.GetActiveScene().name != harita) yield break;
        var gm = GameManager.Instance;
        yield return Bekle(6f);
        TurkceTara(harita + " giris");
        yield return Cek($"1{no}_{harita}_giris");
        yield return SesPencere(harita + " oynanis", 3f);
        yield return VaryantDeneme(harita);
        int k0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
        kartDurum = 0; kartAcilis = kartKapanis = -1f;
        yield return BekleKartIzle(16f, harita, no);
        float fps = (Time.frameCount - k0) / Mathf.Max(0.01f, Time.realtimeSinceStartup - t0);
        L($"{harita} ~28 sn: zombi {Dusman.Hepsi.Count}, kare/sn ~{fps:F0} (basliksiz, kart kareleri dahil), {ImlecDurum()}");
        StandardTara(harita + " 28 sn");
        TurkceTara(harita + " oyun");
        yield return Cek($"1{no}_{harita}_oyun");
        // kart 28. sn'de hala aciksa kapanisi en cok 14 sn daha beklenir
        float ekBas = Time.realtimeSinceStartup;
        while (kartDurum == 1 && Time.realtimeSinceStartup - ekBas < 14f) { yield return KartIzle(harita, no); yield return null; }
        if (kartDurum == 0) Bilgi($"G2 {harita}: gorev karti izleme penceresinde gorulmedi");
        else if (kartDurum == 1) Bulgu($"G2 {harita}: gorev karti / yanki karti 14 sn icinde kapanmadi");
        if (no == "1") yield return DestekIpucu(harita, no);

        // S5: oynanista odak kaybi -> duraklat, odak donusu -> imlec serbest (panel acik)
        L("S5 oynanis once: " + ImlecDurum());
        OdakKaybi(); yield return Bekle(0.6f);
        L("S5 oynanis odak kaybi: " + ImlecDurum());
        OdakDonusu(); yield return Bekle(0.3f);
        Kontrol(Time.timeScale == 0f && gm.PausePanel.activeSelf, "S5 odak kaybi oyunu duraklatti: " + ImlecDurum());
        TurkceTara(harita + " duraklat");
        yield return Cek($"1{no}_{harita}_duraklat");
        gm.ResumePanel();
        yield return Bekle(1.2f);
        Kontrol(Time.timeScale > 0f && !gm.PausePanel.activeSelf, "S5 devam: " + ImlecDurum());

        if (boss)
        {
            // son dalga + boss: ara sahne batch'te de oynasin (S4 boss sozu, S5 ara sahne)
            int son = gm.Stages.Length - 1;
            BossGirisi.BatchtaOyna = true;
            Cagir(gm, "LoadStage", son, 0.5f, false);
            AlanYaz(gm, "currentStageIndex", son);
            yield return Bekle(3f);
            var bp = gm.Stages[son].bossPrefab;
            L($"boss: dalga {son + 1}, prefab {(bp != null ? bp.name : "YOK")}");
            if (bp != null)
            {
                // 08.12 Fable D: bossun dogdugu yerin cevresine farkli turlerden 6 zombi (sesleri girisde duyulmamali)
                var turler = gm.Stages[son].turler.Select(t => t.prefab).Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null).Distinct().ToList();
                Vector3 merkez = gm.bossDogmaNoktasi != null ? gm.bossDogmaNoktasi.position : gm.benimCam.transform.position + gm.benimCam.transform.forward * 15f;
                for (int i = 0; i < 6 && turler.Count > 0; i++)
                {
                    Cagir(gm, "DusmanOlustur", turler[i % turler.Count]);
                    var z = Dusman.Hepsi.LastOrDefault();
                    var ajan = z != null ? z.GetComponent<UnityEngine.AI.NavMeshAgent>() : null;
                    Vector3 p = merkez + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * (4f + i);
                    if (ajan != null && UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 6f, UnityEngine.AI.NavMesh.AllAreas)) ajan.Warp(h.position);
                }
                L($"boss oncesi {Mathf.Min(6, turler.Count * 6)} zombi bossun dogma yerine konuldu ({string.Join(", ", turler.Select(t => t.name))}); canli {Dusman.Hepsi.Count(d => d != null && !d.OlduMu)}");
                sesIzleBitti = false;
                StartCoroutine(BossSesIzle(turler.FirstOrDefault()));
                Cagir(gm, "DusmanOlustur", bp);
                float b = Time.realtimeSinceStartup;
                while (!BossGirisi.Oynuyor && Time.realtimeSinceStartup - b < 20f) yield return null;
                Kontrol(BossGirisi.Oynuyor, "boss girisi basladi");
                if (BossGirisi.Oynuyor)
                {
                    yield return Bekle(1.5f);
                    yield return Cek($"1{no}_boss_giris");
                    OdakKaybi(); OdakDonusu(); yield return Bekle(0.3f);
                    L("S5 boss ara sahnesi odak donusu: " + ImlecDurum());
                    // boss sozu: ara sahne boyunca hangi soz klibi caldi
                    var sozler = new HashSet<string>();
                    SesOlcer.Sifirla();
                    long adet0; lock (SesOlcer.Kilit) adet0 = SesOlcer.Adet;
                    float bas = Time.realtimeSinceStartup;
                    bool kareAlindi = false;
                    while (BossGirisi.Oynuyor && Time.realtimeSinceStartup - bas < 45f)
                    {
                        foreach (var s in FindObjectsOfType<AudioSource>())
                            if (s.isPlaying && s.clip != null && s.clip.name.IndexOf("soz", StringComparison.OrdinalIgnoreCase) >= 0) sozler.Add(s.clip.name);
                        if (!kareAlindi && Time.realtimeSinceStartup - bas > 6f) { kareAlindi = true; yield return Cek($"1{no}_boss_ad"); }
                        yield return null;
                    }
                    double rms; long adet; lock (SesOlcer.Kilit) { adet = SesOlcer.Adet; rms = adet > 0 ? Math.Sqrt(SesOlcer.Toplam / adet) : 0; }
                    L($"SES [boss girisi] dinleyici RMS {(rms > 0 ? (20 * Math.Log10(rms)).ToString("F1") + " dBFS" : "-inf")} ornek {adet}; soz klipleri: {string.Join(", ", sozler)}");
                    float sb0 = Time.realtimeSinceStartup;
                    while (!sesIzleBitti && Time.realtimeSinceStartup - sb0 < 6f) yield return null;
                    string bek = Dil.Ingilizce ? "boss_soz_en" : "boss_soz";
                    if (sozler.Count == 0) L("SONUCSUZ S4 boss sozu: calan soz klibi gorulmedi (karar sahibin kulagina)");
                    else Kontrol(sozler.Any(z => Dil.Ingilizce ? z.Contains("_en") : !z.Contains("_en")), $"S4 boss sozu dile uygun: {string.Join(", ", sozler)} (beklenen {bek})");
                    yield return Bekle(1.5f);
                    OdakDonusu(); yield return Bekle(0.3f);
                    L("S5 boss ara sahnesi sonrasi: " + ImlecDurum());
                    Kontrol(!GameManager.isGamePaused && Time.timeScale > 0f, "boss ara sahnesi bitti, oyun akiyor: " + ImlecDurum());
                    yield return Cek($"1{no}_boss_sonra");
                    StandardTara(harita + " boss sonrasi");
                }
            }
        }
        L($"{harita}: ana menuye don");
        gm.AnaMenuyeDon();
    }

    IEnumerator PerfAkis()
    {
        foreach (var harita in new[] { "KarantinaSokagi", "SampleScene" })
        {
            if (harita == "SampleScene") { PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + (Zorluk.Seviye)0, 1); PlayerPrefs.Save(); }
            yield return Yukle(harita);
            if (SceneManager.GetActiveScene().name != harita) break;
            float b = Time.realtimeSinceStartup;
            while ((Dusman.Hepsi.Count < 3 || GirisSahnesi.Oynuyor) && Time.realtimeSinceStartup - b < 60f) yield return null;
            yield return Bekle(3f);
            L($"{harita}: aktif dalga, zombi {Dusman.Hepsi.Count}");
            StandardTara(harita + " aktif dalga");
            yield return GpuOlc(harita);
            yield return Cek("perf_" + harita);
            GameManager.Instance.AnaMenuyeDon();
            yield return MenuBekle(harita + " sonrasi");
            if (menu == null) break;
        }
        Bitir();
    }

    // ---------------------------------------------------------------- 08.12 Fable: "-zaferTest" (EN kosusu): player'da dalga sonu nefesi (F4)
    // + son dalga -> zafer sahnesi -> zafer paneli (panel acikken zaman 0). Zombi Death() ile duser, son dalgaya boss akisi gibi LoadStage ile gecilir.
    static Dusman CanliZombi(bool bossHaric) => Dusman.Hepsi.FirstOrDefault(d => d != null && !d.OlduMu && (!bossHaric || d.GetComponent<BossZombi>() == null));
    IEnumerator ZaferAkis()
    {
        const string harita = "KarantinaSokagi";
        yield return Yukle(harita);
        if (SceneManager.GetActiveScene().name != harita) { Bitir(); yield break; }
        var gm = GameManager.Instance;
        float b = Time.realtimeSinceStartup;
        while ((GirisSahnesi.Oynuyor || CanliZombi(false) == null) && Time.realtimeSinceStartup - b < 60f) yield return null;
        yield return Bekle(1f);
        TurkceTara("zafer akisi dalga 1");
        var z = CanliZombi(false);
        if (z == null) { Bulgu("zafer akisi: 60 sn'de canli zombi yok"); Bitir(); yield break; }
        L($"zafer akisi: dalga {gm.DalgaIndeksi + 1}, kalan {gm.KalanDusman}, zaman {Time.timeScale:F2}");
        AlanYaz(gm, "remainingEnemy", 1);
        z.Death();
        float t0 = Time.realtimeSinceStartup, enDusuk = 1f, dusus = -1f, donus = -1f;
        while (Time.realtimeSinceStartup - t0 < 2f)
        {
            yield return null;
            float s = Time.timeScale;
            if (s < enDusuk) enDusuk = s;
            if (s < 0.999f && dusus < 0f) dusus = Time.realtimeSinceStartup - t0;
            if (dusus >= 0f && donus < 0f && s >= 0.999f) donus = Time.realtimeSinceStartup - t0;
        }
        Kontrol(gm.DalgaIndeksi == 1, $"F4 player: son zombi dalgayi bitirdi (dalga {gm.DalgaIndeksi + 1})");
        Kontrol(enDusuk < 0.5f && donus >= 0f && Mathf.Approximately(Time.timeScale, 1f),
            $"F4 player: dalga sonu nefesi (en dusuk zaman {enDusuk:F2}, {dusus:F2} sn'de indi, {donus:F2} sn'de 1.0'a dondu, simdi {Time.timeScale:F2})");
        yield return Cek("z1_dalga_sonu_mola");
        TurkceTara("zafer akisi dalga molasi");
        // son dalga: mola kapanir, LoadStage bekleyen dalgayi ezer (StopAllCoroutines dogurma dongusunu de durduruyordu, boss akisi gibi)
        DalgaMolasi.Bitti();
        int son = gm.Stages.Length - 1;
        Cagir(gm, "LoadStage", son, 0.5f, false);
        AlanYaz(gm, "currentStageIndex", son);
        yield return Bekle(3f);
        b = Time.realtimeSinceStartup;
        while (CanliZombi(true) == null && Time.realtimeSinceStartup - b < 30f) yield return null;
        z = CanliZombi(true) ?? CanliZombi(false);
        if (z == null) { Bulgu("zafer akisi: son dalgada canli zombi yok"); Bitir(); yield break; }
        L($"zafer akisi: son dalga {gm.DalgaIndeksi + 1} / {gm.Stages.Length}, zaman {Time.timeScale:F2}, boss girisi {BossGirisi.Oynuyor}");
        AlanYaz(gm, "remainingEnemy", 1);
        z.Death();
        b = Time.realtimeSinceStartup;
        bool sahne = false;
        // 08.12 Fable: zafer paneli BitisPaneli ile kurulur; WinPanel yalniz o kurulamazsa acilan yedek
        System.Func<bool> panelAcik = () => { var bp = FindObjectOfType<BitisPaneli>(); return (bp != null && bp.isActiveAndEnabled) || (gm.WinPanel != null && gm.WinPanel.activeInHierarchy); };
        while (!panelAcik() && Time.realtimeSinceStartup - b < 20f)
        {
            if (ZaferSahnesi.Aktif && !KayipSahnesi.Aktif) sahne = true;
            yield return null;
        }
        float panelSn = Time.realtimeSinceStartup - b;
        Kontrol(gm.OyunBitti && !KayipSahnesi.Aktif, $"zafer akisi: oyun zaferle bitti (bitti {gm.OyunBitti}, kayip {KayipSahnesi.Aktif})");
        Kontrol(panelAcik(), $"zafer akisi: zafer paneli acildi ({panelSn:F1} sn, zafer sahnesi goruldu {sahne}, BitisPaneli {FindObjectOfType<BitisPaneli>() != null})");
        yield return Bekle(1.5f);
        Kontrol(Time.timeScale == 0f && GameManager.isGamePaused, $"zafer akisi: panel acikken zaman 0, oyun duraklatildi (zaman {Time.timeScale:F2})");
        TurkceTara("zafer paneli");
        StandardTara("zafer paneli");
        yield return Cek("z2_zafer_paneli");
        L("zafer akisi: ana menuye don");
        gm.AnaMenuyeDon();
        yield return MenuBekle("zafer sonrasi");
        Bitir();
    }

    // ---------------------------------------------------------------- 10.12: "-parcaTest": oyuncu surumunde zombi parcalari (kullanici: "parcalar yere dusunce pembe")
    // Her harita: dalga durur, her zombi turunden biri onde dogar, oldurulur + patlamayla parcalanir; parcalarin malzemeleri ve yakin kare 1.2 sn
    // (zombi duruyor) ve 7 sn (zombi silinmis) sonra pembe icin olculur.
    IEnumerator ParcaAkis()
    {
        foreach (var harita in new[] { "KarantinaSokagi", "SampleScene" })
        {
            if (harita == "SampleScene") { PlayerPrefs.SetInt("Rekor_KarantinaSokagi_Zafer_" + (Zorluk.Seviye)0, 1); PlayerPrefs.Save(); }
            yield return Yukle(harita);
            if (SceneManager.GetActiveScene().name != harita) break;
            float b = Time.realtimeSinceStartup;
            while ((Dusman.Hepsi.Count < 3 || GirisSahnesi.Oynuyor) && Time.realtimeSinceStartup - b < 60f) yield return null;
            yield return Bekle(2f);
            yield return ParcaDeneme(harita);
            GameManager.Instance.AnaMenuyeDon();
            yield return MenuBekle(harita + " sonrasi");
            if (menu == null) break;
        }
        Bitir();
    }

    IEnumerator ParcaDeneme(string harita)
    {
        var gm = GameManager.Instance; var kam = Camera.main; var izle = PembeIzleyici07.Ornek;
        if (gm == null || kam == null || izle == null) { Bulgu($"parca denemesi [{harita}]: oyun / kamera / izleyici yok"); yield break; }
        gm.StopAllCoroutines();
        foreach (var d in Dusman.Hepsi.ToList()) if (d != null) Destroy(d.gameObject);
        yield return null;
        var turler = gm.Stages.SelectMany(s => s.turler).Select(t => t.prefab)
            .Where(p => p != null && p.GetComponent<Dusman>() != null && p.GetComponent<BossZombi>() == null)
            .GroupBy(p => p.name).Select(g => g.First()).OrderBy(p => p.name).ToList();
        Vector3 ileri = Vector3.ProjectOnPlane(kam.transform.forward, Vector3.up).normalized;
        Vector3 yan = Vector3.Cross(Vector3.up, ileri);
        var deneme = new List<(string ad, Dusman d)>();
        for (int i = 0; i < turler.Count; i++)
        {
            Cagir(gm, "DusmanOlustur", turler[i]);
            var z = Dusman.Hepsi.LastOrDefault();
            if (z == null) continue;
            var ajan = z.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Vector3 p = kam.transform.position + ileri * 7f + yan * ((i - (turler.Count - 1) * 0.5f) * 2.4f);
            if (ajan != null && UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 8f, UnityEngine.AI.NavMesh.AllAreas)) ajan.Warp(h.position);
            deneme.Add((turler[i].name, z));
        }
        Kontrol(deneme.Count > 0, $"parca [{harita}]: {deneme.Count} zombi turu dogdu ({string.Join(", ", deneme.Select(x => x.ad))})");
        yield return Bekle(0.5f);
        foreach (var (ad, z) in deneme)
        {
            if (z == null) continue;
            z.Death();
            Parcalanma.Patlama(z, z.transform.position + Vector3.up, 3f);
        }
        yield return Bekle(1.2f);
        string s = izle.ParcaDenetle(harita + " 1.2 sn", out float oran, out int sorun, out int sayi);
        Kontrol(sayi > 0 && sorun == 0 && oran < 0.004f, "parca [" + harita + "] " + s);
        yield return Bekle(5.8f);
        s = izle.ParcaDenetle(harita + " 7 sn", out oran, out sorun, out sayi);
        Kontrol(sorun == 0 && oran < 0.004f, "parca [" + harita + "] " + s + $" (zombi kalan {deneme.Count(x => x.d != null)})");
    }

    void Bitir()
    {
        Yaz($"BITTI hata(log)={hata} varyant_hata={varyantHata} bulgu={bulgu}");
        Application.Quit();
    }
}
