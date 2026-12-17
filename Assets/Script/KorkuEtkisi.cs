using UnityEngine;
using UnityEngine.UI;

// boss kükremesinin oyuncudaki korkusu (20.11): ekran kenarı kalple atan koyu kızıl, görüntü titrer, nişan dağılır (SilahTemel.SapmaliYon)
public class KorkuEtkisi : MonoBehaviour
{
    static KorkuEtkisi ornek;

    // nişana eklenen sapma (derece) ve korkunun o anki gücü (0-1)
    public static float EkSapma => ornek != null ? ornek.sapma * ornek.Guc : 0f;
    public static float Siddet => ornek != null ? ornek.Guc : 0f;

    float bas = -10f, sure = 1f, tepe, sapma, sonTitreme;
    Image vinyet, karartma;

    float Guc
    {
        get
        {
            float t = Time.time - bas;
            if (t < 0f || t > sure) return 0f;
            // hızlı girer, yavaş çözülür
            float giris = Mathf.Clamp01(t / 0.15f);
            float cikis = 1f - Mathf.Clamp01((t - sure * 0.35f) / (sure * 0.65f));
            return tepe * giris * cikis * cikis;
        }
    }

    public static void Uygula(float guc, float saniye, float ekSapma)
    {
        if (guc <= 0f || saniye <= 0f) return;
        if (ornek == null) ornek = new GameObject("KorkuEtkisi").AddComponent<KorkuEtkisi>();
        // süren korkunun üstüne gelirse güçlü olan kalır
        if (Siddet > guc * 0.9f) return;
        ornek.bas = Time.time;
        ornek.sure = saniye;
        ornek.tepe = Mathf.Clamp01(guc);
        ornek.sapma = ekSapma;
    }

    public static void Temizle()
    {
        if (ornek != null) ornek.bas = -10f;
    }

    void Awake()
    {
        var kok = new GameObject("KorkuKatmani", typeof(RectTransform));
        kok.transform.SetParent(transform, false);
        var cv = kok.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 40;
        kok.layer = 5;
        karartma = Katman(kok.transform, "Karartma", null);
        vinyet = Katman(kok.transform, "Vinyet", HazirVinyet());
        Ayarla(0f, 0f);
    }

    void OnDestroy()
    {
        if (ornek == this) ornek = null;
    }

    static Image Katman(Transform ust, string ad, Sprite sprite)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.raycastTarget = false;
        return im;
    }

    // 17.12: doku ilk kükremede (savaşın ortasında) üretiliyordu, ~20 ms takılma; bölüm açılışında bir kez üretilir
    static Sprite vinyetHazir;
    public static void Isit() => HazirVinyet();
    static Sprite HazirVinyet() => vinyetHazir != null ? vinyetHazir : (vinyetHazir = VinyetDokusu());

    // kenarlara doğru koyulaşan kızıl-siyah halka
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
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1.15f, r));
                float kizil = Mathf.Lerp(0.32f, 0.04f, a);
                p[y * N + x] = new Color(kizil, 0f, 0.01f, Mathf.Pow(a, 1.3f));
            }
        t.SetPixels32(p);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
    }

    void Ayarla(float v, float k)
    {
        vinyet.color = new Color(1f, 1f, 1f, v);
        karartma.color = new Color(0.05f, 0f, 0f, k);
    }

    void Update()
    {
        // zafer / kayıp sahnesi ve son mermi kamerasında arayüzün geri kalanı gibi gizli (ağır çekimde vinyet ve titreme uzuyordu)
        float g = GameManager.isGamePaused || ZaferSahnesi.Aktif ? 0f : Guc;
        if (g <= 0.001f) { Ayarla(0f, 0f); return; }
        // çift vuruşlu kalp: korku arttıkça hızlanır
        float hz = Mathf.Lerp(1.1f, 1.8f, g);
        float f = (Time.time - bas) * hz % 1f;
        float nabiz = Mathf.Exp(-f * 14f) + 0.6f * Mathf.Exp(-Mathf.Max(0f, f - 0.18f) * 14f) * (f >= 0.18f ? 1f : 0f);
        Ayarla(Mathf.Clamp01(g * (0.45f + 0.3f * nabiz)), g * 0.09f);
        // görüntü titrer (nişan kaymaz, sadece kamera hedefi)
        if (Time.time - sonTitreme > 0.11f && KameraTepmesi.Instance != null)
        {
            sonTitreme = Time.time;
            KameraTepmesi.Instance.Titret(Random.Range(-0.35f, 0.35f) * g, 0.45f * g);
        }
    }
}
