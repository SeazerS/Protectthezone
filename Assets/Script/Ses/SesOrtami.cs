using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 27.11 ses atmosferi ("bütün sesleri oyuna, atmosfere uygun ayarla"):
//  sahneye göre sokak yankısı (dinleyiciye bağlı AudioReverbZone: Karantina dar sokak kısa ve koyu, Şehir geniş meydan uzun ve seyrek; menüde yok),
//  ana çıkışa tepe sınırlayıcı, müzik ve 2B ortam döngüleri yankısız, uzaktaki sese hava / bina boğukluğu, zombi sesleri uzakta söner
public class SesOrtami : MonoBehaviour
{
    static SesOrtami ben;
    static Transform dinleyici;
    static AudioListener dinleyiciBileseni;
    AudioReverbZone yanki;
    float sonrakiBakis, taramaZamani;
    int tarama;

    public static bool Dinleyici(out Vector3 konum)
    {
        if (dinleyici != null) { konum = dinleyici.position; return true; }
        var kam = Camera.main;
        konum = kam != null ? kam.transform.position : Vector3.zero;
        return kam != null;
    }

    // şu anki yankı (test bakar)
    public static AudioReverbZone Yanki => ben != null ? ben.yanki : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        if (ben != null) return;
        var go = new GameObject("SesOrtami");
        DontDestroyOnLoad(go);
        ben = go.AddComponent<SesOrtami>();
    }

    void OnEnable() => SceneManager.sceneLoaded += Yuklendi;
    void OnDisable() => SceneManager.sceneLoaded -= Yuklendi;
    void Start() => Ayarla();

    void Yuklendi(Scene s, LoadSceneMode m)
    {
        if (m != LoadSceneMode.Single) return;
        dinleyici = null;
        dinleyiciBileseni = null;
        Ayarla();
    }

    void Update()
    {
        // müzik / giriş kaynakları sahne açıldıktan biraz sonra kuruluyor: üç kez süpür
        if (tarama < 3 && Time.unscaledTime >= taramaZamani)
        {
            tarama++;
            taramaZamani = Time.unscaledTime + 2.5f;
            Supur();
        }
        if (Time.unscaledTime < sonrakiBakis) return;
        sonrakiBakis = Time.unscaledTime + 1f;
        if (dinleyiciBileseni == null || !dinleyiciBileseni.isActiveAndEnabled) Ayarla();
    }

    void Ayarla()
    {
        AudioListener al = null;
        foreach (var a in FindObjectsOfType<AudioListener>()) if (a.isActiveAndEnabled) { al = a; break; }
        if (al == null) return;
        dinleyici = al.transform;
        dinleyiciBileseni = al;
        if (al.GetComponent<SesSinirlayici>() == null) al.gameObject.AddComponent<SesSinirlayici>();
        YankiKur(al.transform);
        tarama = 0;
        taramaZamani = 0f;
    }

    void YankiKur(Transform t)
    {
        string sahne = SceneManager.GetActiveScene().name;
        bool karantina = sahne == "KarantinaSokagi", sehir = sahne == "SampleScene";
        if (!karantina && !sehir)
        {
            if (yanki != null) Destroy(yanki.gameObject);
            yanki = null;
            return;
        }
        if (yanki == null || yanki.transform.parent != t)
        {
            if (yanki != null) Destroy(yanki.gameObject);
            var go = new GameObject("SesYankisi");
            go.transform.SetParent(t, false);
            yanki = go.AddComponent<AudioReverbZone>();
        }
        yanki.minDistance = 5000f;
        yanki.maxDistance = 6000f;
        yanki.reverbPreset = AudioReverbPreset.User;
        // değerler mB: room genel ıslaklık, roomHF tizi yutar (gece, ıslak beton), reflections / reverb room'a göre
        if (karantina)
        {
            // iki yanı bina dar sokak: erken yansıma yakın, kuyruk kısa ve koyu
            yanki.room = -1000; yanki.roomHF = -900; yanki.roomLF = -300;
            yanki.decayTime = 1.35f; yanki.decayHFRatio = 0.55f;
            yanki.reflections = -1000; yanki.reflectionsDelay = 0.012f;
            yanki.reverb = -600; yanki.reverbDelay = 0.024f;
            yanki.diffusion = 75f; yanki.density = 85f;
        }
        else if (YagmurluHava.KisAktif)
        {
            // 02.12 kış: kar sesi yutar; meydan geniş ama yansıma zayıf, kuyruk kısa ve tizsiz (karlı gecenin sessizliği)
            yanki.room = -1500; yanki.roomHF = -1900; yanki.roomLF = -500;
            yanki.decayTime = 1.3f; yanki.decayHFRatio = 0.4f;
            yanki.reflections = -1900; yanki.reflectionsDelay = 0.025f;
            yanki.reverb = -1000; yanki.reverbDelay = 0.04f;
            yanki.diffusion = 55f; yanki.density = 60f;
        }
        else
        {
            // geniş meydan, uzak cepheler, yağmur: yansıma geç ve seyrek, kuyruk uzun
            yanki.room = -1100; yanki.roomHF = -1100; yanki.roomLF = -400;
            yanki.decayTime = 2.0f; yanki.decayHFRatio = 0.5f;
            yanki.reflections = -1400; yanki.reflectionsDelay = 0.025f;
            yanki.reverb = -650; yanki.reverbDelay = 0.045f;
            yanki.diffusion = 60f; yanki.density = 70f;
        }
        yanki.HFReference = 5000f;
        yanki.LFReference = 250f;
    }

    // müzik grubundakiler ve 2B döngüler (rüzgâr, böcek, yağmur, alarm) yankıya girmez: zaten geniş, yankıda çamurlaşıyor
    void Supur()
    {
        var kut = SesKutuphanesi.Al();
        foreach (var k in FindObjectsOfType<AudioSource>())
        {
            bool muzik = kut != null && kut.muzikGrubu != null && k.outputAudioMixerGroup == kut.muzikGrubu;
            if (muzik || (k.loop && k.spatialBlend < 0.5f)) k.bypassReverbZones = true;
        }
    }

    // uzaktaki kısa sese hava / bina boğukluğu: 12 m'ye kadar açık, 40 m ~7 kHz, 100 m ~3 kHz, 200 m ve ötesi 1.8 kHz
    public static float Kesim(float mesafe)
    {
        if (mesafe <= 12f) return 22000f;
        return Mathf.Clamp(22000f * Mathf.Pow(12f / mesafe, 0.95f), 1800f, 22000f);
    }

    static readonly Dictionary<int, AnimationCurve> egriler = new Dictionary<int, AnimationCurve>();

    // zombi sesleri: logaritmik eğri en uzak mesafeden sonra hiç azalmıyordu (haritanın öbür ucundaki kalabalık hep -12 dB'de duyuluyordu);
    // artık uzakta söner, yaklaşan zombi duyulur. Döngülerin perdesi / başlangıcı karışık: kalabalık aynı ağızdan homurdanmasın.
    // Koşucu (Ghost_Run) ve dev adımları (Steps) silah kadar yüksekti, sıradan homurtu ise duyulmuyordu (Normal.wav +11 dB)
    public static void ZombiSesleri(Dusman d)
    {
        if (d == null) return;
        foreach (var k in d.GetComponentsInChildren<AudioSource>(true))
        {
            if (k.clip == null || k.spatialBlend < 0.5f || k.rolloffMode != AudioRolloffMode.Logarithmic) continue;
            float min = k.minDistance, max = Mathf.Max(k.maxDistance * 2.2f, 35f);
            k.rolloffMode = AudioRolloffMode.Custom;
            k.maxDistance = max;
            k.SetCustomCurve(AudioSourceCurveType.CustomRolloff, SonenEgri(min, max));
            k.dopplerLevel = 0f;
            if (!k.loop) continue;
            string ad = k.clip.name;
            if (ad == "Ghost_Run") k.volume *= 0.6f;
            else if (ad == "Steps") k.volume *= 0.8f;
            k.pitch *= Random.Range(0.93f, 1.07f);
            if (k.isPlaying) k.time = Random.Range(0f, k.clip.length * 0.9f);
        }
    }

    // min'e kadar tam, sonra logaritmik (min / d), en uzak mesafenin %55'inden sonra yumuşakça sıfıra
    static AnimationCurve SonenEgri(float min, float max)
    {
        int anahtar = Mathf.RoundToInt(min * 10f) * 10000 + Mathf.RoundToInt(max);
        if (egriler.TryGetValue(anahtar, out var e)) return e;
        var anahtarlar = new List<Keyframe> { new Keyframe(0f, 1f) };
        const int n = 16;
        for (int i = 0; i <= n; i++)
        {
            float d = Mathf.Lerp(min, max, Mathf.Pow(i / (float)n, 1.6f));
            float s = Mathf.InverseLerp(max, max * 0.55f, d);
            float g = Mathf.Min(1f, min / Mathf.Max(d, 0.01f)) * s * s * (3f - 2f * s);
            float x = d / max;
            if (x > anahtarlar[anahtarlar.Count - 1].time + 0.001f) anahtarlar.Add(new Keyframe(x, g));
        }
        e = new AnimationCurve(anahtarlar.ToArray());
        egriler[anahtar] = e;
        return e;
    }
}
