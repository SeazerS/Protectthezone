using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 08.12 boss konuşurken arkada zombiler homurdanıyordu: bütün sesler tek kapıdan geçer. Boss girişinde zombi, alarm, siren, uzak inilti, helikopter
// ve Yankı susar, hava (yağmur, rüzgâr, uğultu) ~-10 dB kısılır, boss ve sözü tam kalır. Kısma çalınacak düzeye karenin sonunda yazılır, bir sonraki
// karenin başında geri alınır: sesini kendi düzeyine göre ayarlayan betikler (rüzgâr, uğultu) hep asıl düzeyi görür, kısma birikmez.
[DefaultExecutionOrder(32000)]
public class SesKapisi : MonoBehaviour
{
    public enum Sinif { Koru, Zombi, Kes, Ortam }
    public const float InisSuresi = 0.3f, CikisSuresi = 1.2f;
    // ~-11 dB: lamba vızıltısı gibi girişte kendiliğinden yükselen kaynak da giriş öncesinin 0.35'ini aşmasın
    public const float OrtamDuzeyi = 0.28f;

    static SesKapisi ben;
    static bool sinematik;
    public static float ZombiKazanc { get; private set; } = 1f;
    public static float KesKazanc { get; private set; } = 1f;
    public static float OrtamKazanc { get; private set; } = 1f;
    public static bool Kapali => sinematik;

    class Kayit { public AudioSource s; public float taban, yazilan; public Sinif sinif; public int klip; }
    static readonly Dictionary<int, Kayit> kayitlar = new Dictionary<int, Kayit>();
    static readonly List<int> silinecek = new List<int>();
    // giriş başladığında havuzda çalan sesler (siren, inilti, eski gök gürültüsü): kaynak + klip
    static readonly HashSet<long> girisOncesiHavuz = new HashSet<long>();
    // giriş başlarken her kaynağın düzeyi: hava girişte kendiliğinden yükselse de (bossun lamba gösterisinde vızıltı) bunun üstüne çıkmaz
    static readonly Dictionary<int, float> girisOncesiDuzey = new Dictionary<int, float>();
    public static int TakipSayisi => kayitlar.Count;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        if (ben != null) return;
        var go = new GameObject("SesKapisi");
        DontDestroyOnLoad(go);
        ben = go.AddComponent<SesKapisi>();
        go.AddComponent<SesKapisiGeri>();
    }

    void OnEnable() => SceneManager.sceneLoaded += Yuklendi;
    void OnDisable() => SceneManager.sceneLoaded -= Yuklendi;
    void Yuklendi(Scene s, LoadSceneMode m) { if (m == LoadSceneMode.Single) Sifirla(); }

    public static void Sifirla()
    {
        sinematik = false;
        ZombiKazanc = KesKazanc = OrtamKazanc = 1f;
        kayitlar.Clear();
        girisOncesiHavuz.Clear();
        girisOncesiDuzey.Clear();
    }

    // BossGirisi: Kur'da kapanır, Devret'te (atlanınca da) açılır
    public static void Sinematik(bool kapat)
    {
        if (kapat && !sinematik)
        {
            girisOncesiHavuz.Clear();
            girisOncesiDuzey.Clear();
            foreach (var s in FindObjectsOfType<AudioSource>())
            {
                girisOncesiDuzey[s.GetInstanceID()] = s.volume;
                if (s.isPlaying && Havuzda(s)) girisOncesiHavuz.Add(Anahtar(s));
            }
        }
        sinematik = kapat;
    }

    static bool Havuzda(AudioSource s) => s.transform.parent != null && s.transform.parent.name == "SesHavuzu";
    static long Anahtar(AudioSource s) => ((long)s.GetInstanceID() << 32) ^ (uint)(s.clip != null ? s.clip.GetInstanceID() : 0);

    static bool ZombiKlibi(string ad) => ad == "normal" || ad == "ghost_run" || ad == "steps" || ad == "death" || ad == "scream" || ad.Contains("zombie") || ad.Contains("zombi");
    static bool KesKlibi(string ad) => ad.Contains("uzak_inleme") || ad.Contains("siren") || ad.Contains("alarm") || ad.Contains("heli");

    // ses kaynağının sınıfı (test de bakar)
    public static Sinif Sinifla(AudioSource s)
    {
        if (s == null) return Sinif.Koru;
        // arayüz sesleri (duraklatmada da çalanlar)
        if (s.ignoreListenerPause) return Sinif.Koru;
        if (s.GetComponentInParent<BossZombi>() != null || s.GetComponentInParent<BossGirisi>() != null || s.GetComponentInParent<BossAtmosferi>() != null) return Sinif.Koru;
        var kut = SesKutuphanesi.Al();
        if (kut != null && kut.muzikGrubu != null && s.outputAudioMixerGroup == kut.muzikGrubu) return Sinif.Koru;
        if (s.GetComponentInParent<Yanki>() != null) return Sinif.Kes;
        if (s.GetComponentInParent<Dusman>() != null) return Sinif.Zombi;
        string ad = s.clip != null ? s.clip.name.ToLowerInvariant() : "";
        if (Havuzda(s))
        {
            // giriş başlarken çalan söner; girişte başlayan (bossun gök gürültüsü, patlayan lamba) tam kalır
            if (sinematik && girisOncesiHavuz.Contains(Anahtar(s))) return Sinif.Kes;
            if (ZombiKlibi(ad)) return Sinif.Zombi;
            if (KesKlibi(ad)) return Sinif.Kes;
            return Sinif.Koru;
        }
        if (KesKlibi(ad) || s.gameObject.name.Contains("Helikopter")) return Sinif.Kes;
        if (ZombiKlibi(ad)) return Sinif.Zombi;
        // ateş, lamba vızıltısı, elektrik / jeneratör uğultusu, rüzgâr, yağmur: kısılır
        return Sinif.Ortam;
    }

    public static float Kazanc(Sinif c) => c == Sinif.Zombi ? ZombiKazanc : c == Sinif.Kes ? KesKazanc : c == Sinif.Ortam ? OrtamKazanc : 1f;

    // test: kaynağın asıl (kısılmamış) düzeyi
    public static bool TabanDuzeyi(AudioSource s, out float taban)
    {
        taban = s != null ? s.volume : 0f;
        if (s == null || !kayitlar.TryGetValue(s.GetInstanceID(), out var k)) return false;
        taban = k.taban;
        return true;
    }

    // test: kaynağın en son çalınan (kısılmış) düzeyi
    public static float EtkinDuzey(AudioSource s) => s != null && kayitlar.TryGetValue(s.GetInstanceID(), out var k) ? k.yazilan : (s != null ? s.volume : 0f);

    // ağır çekimde de gerçek hızda (BossGirisi'nin saatiyle aynı)
    static float Dt() => Time.timeScale > 0.001f ? Time.deltaTime / Time.timeScale : Time.unscaledDeltaTime;

    static float Yaklas(float g, float hedef, float aralik, float dt) =>
        Mathf.MoveTowards(g, hedef, dt * aralik / (hedef < g ? InisSuresi : CikisSuresi));

    void LateUpdate()
    {
        float dt = Mathf.Min(Dt(), 0.1f);
        ZombiKazanc = Yaklas(ZombiKazanc, sinematik ? 0f : 1f, 1f, dt);
        KesKazanc = Yaklas(KesKazanc, sinematik ? 0f : 1f, 1f, dt);
        OrtamKazanc = Yaklas(OrtamKazanc, sinematik ? OrtamDuzeyi : 1f, 1f - OrtamDuzeyi, dt);
        if (!sinematik && ZombiKazanc >= 1f && KesKazanc >= 1f && OrtamKazanc >= 1f)
        {
            if (kayitlar.Count > 0) Birak();
            girisOncesiHavuz.Clear();
            girisOncesiDuzey.Clear();
            return;
        }
        // giriş düzeyine kenet Devret'ten sonra kazançla aynı rampada çözülür (bir anda bırakılınca lamba vızıltısı sıçrıyordu)
        float cozul = sinematik ? 0f : Mathf.Clamp01((OrtamKazanc - OrtamDuzeyi) / (1f - OrtamDuzeyi));
        foreach (var s in FindObjectsOfType<AudioSource>())
        {
            int id = s.GetInstanceID(), klip = s.clip != null ? s.clip.GetInstanceID() : 0;
            if (!kayitlar.TryGetValue(id, out var k))
            {
                k = new Kayit { s = s, sinif = Sinifla(s), klip = klip };
                kayitlar[id] = k;
            }
            else if (klip != k.klip)
            {
                // havuz kaynağı başka bir ses çalıyor
                k.klip = klip;
                k.sinif = Sinifla(s);
            }
            // karenin başında asıl düzey geri yazıldı; betikler bu kare ne yazdıysa asıl düzey odur
            k.taban = s.volume;
            float duzey = k.taban;
            if (k.sinif == Sinif.Ortam && girisOncesiDuzey.TryGetValue(id, out float once)) duzey = Mathf.Lerp(Mathf.Min(duzey, once), duzey, cozul);
            k.yazilan = duzey * Kazanc(k.sinif);
            s.volume = k.yazilan;
        }
        silinecek.Clear();
        foreach (var kv in kayitlar) if (kv.Value.s == null) silinecek.Add(kv.Key);
        foreach (int id in silinecek) kayitlar.Remove(id);
    }

    // karenin başında: betikler asıl düzeyi görsün (kısma yalnız çalınan seste)
    internal static void GeriAl()
    {
        foreach (var k in kayitlar.Values)
            if (k.s != null && Mathf.Abs(k.s.volume - k.yazilan) < 1e-6f) k.s.volume = k.taban;
    }

    static void Birak()
    {
        GeriAl();
        kayitlar.Clear();
    }
}

// SesKapisi'nin karenin başındaki yarısı: kısmayı geri alır
[DefaultExecutionOrder(-32000)]
public class SesKapisiGeri : MonoBehaviour
{
    void Update() => SesKapisi.GeriAl();
}
