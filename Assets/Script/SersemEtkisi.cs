using UnityEngine;
using UnityEngine.UI;

// 08.12 (kullanıcı: "karakter bombanın etki alanında kalırsa ufak sersemlemeler yaşasın"): patlama yarıçapındaki oyuncu kısa süre sersemler.
// Görüntü sarsılır, nişan salınır (dürbünde zoom kadar küçük), kenarlar kararır, dünya boğuklaşır; girdi kilidi, yavaşlama ve hasar yok.
// Şiddet = 1 - uzaklık / yarıçap, süre 0.6 + 0.9 x şiddet (en çok 1.5 sn); üst üste gelen patlama toplanmaz, büyüğüyle yenilenir.
public class SersemEtkisi : MonoBehaviour
{
    static SersemEtkisi ornek;

    public const float SureTavani = 1.5f;
    // nişan salınımı tepesi (derece): eğim ve dönüş birlikte en çok 1.5
    public const float EgimGenligi = 0.8f, DonusGenligi = 1.2f, YatmaGenligi = 1.1f;
    public const float VinyetTepe = 0.35f;
    public const float AcikKesim = 22000f, BogukKesim = 1100f;

    public static float Siddet => ornek != null && !Engelli ? ornek.Guc : 0f;
    public static bool Suruyor => Siddet > 0.001f;
    // görünen sarsmaya eklenen salınım (derece: eğim, dönüş, yatma); KameraTepmesi dürbünde zoom'a böler
    public static Vector3 Salinim { get; private set; }
    // test: kaç kez sersemledi, son şiddet ve süre
    public static int Sayac;
    public static float SonSiddet, SonSure;

    float bas = -10f, sure = 1f, tepe, fazA, fazB, fazC, sonTitreme = -10f;
    Image vinyet;
    AudioLowPassFilter suzgec;
    bool suzgecBizim;

    float Guc
    {
        get
        {
            float t = Time.time - bas;
            if (t < 0f || t > sure) return 0f;
            // hızlı çarpar, yavaş çözülür
            float giris = Mathf.Clamp01(t / 0.06f);
            float cikis = 1f - Mathf.SmoothStep(0f, 1f, (t - sure * 0.2f) / (sure * 0.8f));
            return tepe * giris * cikis;
        }
    }

    // duraklatma, zafer / kayıp, boss girişi, son mermi kamerası ve açılışta sersemlik yok
    static bool Engelli
    {
        get
        {
            var gm = GameManager.Instance;
            return GameManager.isGamePaused || ZaferSahnesi.Aktif || SonVurusKamerasi.Suruyor || BossGirisi.Oynuyor || Dusman.DunyaDonuk
                   || GirisSahnesi.Oynuyor || (gm != null && gm.OyunBitti);
        }
    }

    public static void Uygula(float siddet)
    {
        siddet = Mathf.Clamp01(siddet);
        if (siddet < 0.02f || Engelli) return;
        if (ornek == null) ornek = new GameObject("SersemEtkisi").AddComponent<SersemEtkisi>();
        // süren sersemlik daha güçlüyse o kalır; değilse büyüğüyle baştan
        if (ornek.Guc >= siddet) return;
        ornek.bas = Time.time;
        ornek.tepe = siddet;
        ornek.sure = Mathf.Min(SureTavani, 0.6f + 0.9f * siddet);
        ornek.fazA = Random.value * 6.28f;
        ornek.fazB = Random.value * 6.28f;
        ornek.fazC = Random.value * 6.28f;
        ornek.sonTitreme = -10f;
        Sayac++;
        SonSiddet = siddet;
        SonSure = ornek.sure;
    }

    public static void Temizle()
    {
        if (ornek != null) ornek.bas = -10f;
        Salinim = Vector3.zero;
    }

    void Awake()
    {
        var kok = new GameObject("SersemKatmani", typeof(RectTransform));
        kok.transform.SetParent(transform, false);
        var cv = kok.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 39;
        kok.layer = 5;
        var rt = new GameObject("Vinyet", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(kok.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        vinyet = rt.gameObject.AddComponent<Image>();
        vinyet.sprite = HazirVinyet();
        vinyet.raycastTarget = false;
        vinyet.color = new Color(1f, 1f, 1f, 0f);
    }

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
        Salinim = Vector3.zero;
        if (suzgec != null && !SonVurusKamerasi.Suruyor) suzgec.cutoffFrequency = AcikKesim;
    }

    // 17.12: doku ilk patlamada (savaşın ortasında) üretiliyordu, ~20 ms takılma; bölüm açılışında bir kez üretilir
    static Sprite vinyetHazir;
    public static void Isit() => HazirVinyet();
    static Sprite HazirVinyet() => vinyetHazir != null ? vinyetHazir : (vinyetHazir = VinyetDokusu());

    // kenarlara doğru koyulaşan is rengi halka (korkunun kızılından ayrı)
    static Sprite VinyetDokusu()
    {
        const int N = 256;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var p = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.1f, r));
                p[y * N + x] = new Color(0.05f, 0.04f, 0.035f, a);
            }
        t.SetPixels32(p);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }

    void Update()
    {
        float g = Siddet;
        float t = Time.time - bas;
        // nişan salınımı: yavaş, iki frekanslı; şiddet sıfırlanınca tam sıfır
        Salinim = g <= 0.001f ? Vector3.zero : g * new Vector3(EgimGenligi * Mathf.Sin(t * 9.4f + fazA),
                                                             DonusGenligi * Mathf.Sin(t * 6.9f + fazB),
                                                             YatmaGenligi * Mathf.Sin(t * 5.3f + fazC));
        vinyet.color = new Color(1f, 1f, 1f, VinyetTepe * g);
        Bogukluk(g);
        if (g <= 0.001f) return;
        // görüntü titrer (yay sönümlü, 0.6 sn'de söner)
        if (Time.time - sonTitreme > 0.1f && KameraTepmesi.Instance != null)
        {
            sonTitreme = Time.time;
            KameraTepmesi.Instance.Titret(Random.Range(-0.4f, 0.4f) * g, 0.5f * g);
        }
    }

    // dinleyicideki süzgeç (son mermi kamerası da aynısını kullanır; o sürerken dokunmuyoruz)
    void Bogukluk(float g)
    {
        if (SonVurusKamerasi.Suruyor) return;
        if (suzgec == null)
        {
            if (g <= 0.001f) return;
            var dinleyici = FindObjectOfType<AudioListener>();
            if (dinleyici == null) return;
            suzgec = dinleyici.GetComponent<AudioLowPassFilter>();
            suzgecBizim = suzgec == null;
            if (suzgecBizim) suzgec = dinleyici.gameObject.AddComponent<AudioLowPassFilter>();
        }
        float kesim = g <= 0.001f ? AcikKesim : Mathf.Lerp(AcikKesim, BogukKesim, Mathf.Pow(g, 0.6f));
        if (!Mathf.Approximately(suzgec.cutoffFrequency, kesim)) suzgec.cutoffFrequency = kesim;
    }

    // test: süzgecin kesimi (yoksa açık)
    public static float SuzgecKesimi => ornek != null && ornek.suzgec != null ? ornek.suzgec.cutoffFrequency : AcikKesim;
    public static float VinyetAlfa => ornek != null && ornek.vinyet != null ? ornek.vinyet.color.a : 0f;
}
