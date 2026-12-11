using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// savunma çökünce kısa kayıp sahnesi (17.11): zaman yavaşlar, ekran kızıl çakar, jeneratör sönme sesi, kenarlar kararır, tarama çizgileri, "SAVUNMA HATTI ÇÖKTÜ";
// sonra karartmayla bitiş paneli (ZaferSahnesi'nin kötü ikizi, aynı oyuncu kilidi: ZaferSahnesi.Aktif bu bayrağı da içerir)
public class KayipSahnesi : MonoBehaviour
{
    public static bool Aktif { get; private set; }

    const float YavasHiz = 0.35f, YavasSure = 1.7f, ToplamSure = 2.3f, KarartmaSuresi = 0.45f;

    GameManager gm;
    Action bitince;
    Canvas canvas;
    Image kirmizi, vinyet, karartma;
    RawImage tarama;
    TextMeshProUGUI etiket, alt;
    CanvasGroup hudGrup;
    float hudAlfa0 = 1f, bas;
    bool bitti;

    public static bool Baslat(GameManager gm, Action bitince)
    {
        if (Aktif || ZaferSahnesi.Aktif || gm == null) return false;
        var k = gm.gameObject.AddComponent<KayipSahnesi>();
        k.gm = gm; k.bitince = bitince;
        k.Kur();
        return true;
    }

    void Kur()
    {
        Aktif = true;
        bas = Time.unscaledTime;
        Canvas kok = gm.EnemyCounter != null && gm.EnemyCounter.canvas != null ? gm.EnemyCounter.canvas.rootCanvas : null;
        if (kok != null)
        {
            hudGrup = kok.GetComponent<CanvasGroup>();
            if (hudGrup == null) hudGrup = kok.gameObject.AddComponent<CanvasGroup>();
            hudAlfa0 = hudGrup.alpha;
        }

        var go = new GameObject("KayipSahnesi", typeof(RectTransform));
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var olcek = go.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var rt = (RectTransform)go.transform;

        vinyet = Resim("Vinyet", rt, VinyetSprite(), new Color(0.32f, 0f, 0f, 0f));
        Ger(vinyet.rectTransform);
        kirmizi = Resim("Kirmizi", rt, null, new Color(0.8f, 0.04f, 0.03f, 0f));
        Ger(kirmizi.rectTransform);
        var tg = new GameObject("Tarama", typeof(RectTransform));
        var trt = (RectTransform)tg.transform;
        trt.SetParent(rt, false);
        Ger(trt);
        tarama = tg.AddComponent<RawImage>();
        tarama.texture = TaramaDokusu();
        tarama.color = new Color(0f, 0f, 0f, 0f);
        tarama.raycastTarget = false;

        TMP_FontAsset font = gm.EnemyCounter != null ? gm.EnemyCounter.font : null;
        etiket = Yazi("Etiket", rt, Dil.T("SAVUNMA HATTI ÇÖKTÜ"), font, 54f, new Color(1f, 0.32f, 0.26f, 0f), new Vector2(0f, 40f), new Vector2(1500f, 70f));
        etiket.characterSpacing = 18f;
        etiket.fontStyle = FontStyles.Bold;
        etiket.outlineWidth = 0.18f;
        etiket.outlineColor = new Color32(0, 0, 0, 200);
        alt = Yazi("Alt", rt, Dil.T("JENERATÖRLER DEVRE DIŞI  ·  SİNYAL KESİLDİ"), font, 20f, new Color(0.92f, 0.94f, 0.96f, 0f), new Vector2(0f, -22f), new Vector2(1200f, 30f));
        alt.characterSpacing = 8f;
        karartma = Resim("Karartma", rt, null, new Color(0f, 0f, 0f, 0f));
        Ger(karartma.rectTransform);

        Time.timeScale = YavasHiz;
        var klip = Resources.Load<AudioClip>("Kayip/savunma_coktu");
        if (klip != null) SesCalar.Cal2B(klip, 1f);
    }

    void Update()
    {
        if (bitti) return;
        float t = Time.unscaledTime - bas;
        // yavaş çekim, sonra 0.5 sn'de biraz hızlanır
        Time.timeScale = t < YavasSure ? YavasHiz : Mathf.Lerp(YavasHiz, 0.7f, Mathf.Clamp01((t - YavasSure) / 0.5f));
        float p = Cikis(t / 1.1f);
        // ilk çakış: sert kızıl, 0.35 sn'de sönüp zayıf nabza iner
        float cakis = Mathf.Exp(-t * 6f) * 0.6f;
        float nabiz = t > 0.3f ? 0.05f + 0.05f * Mathf.Sin(t * 9f) : 0f;
        kirmizi.color = new Color(0.8f, 0.04f, 0.03f, cakis + nabiz * p);
        vinyet.color = new Color(0.32f, 0f, 0f, 0.92f * p);
        // jeneratör sönerken ekran seyrek titrer: tarama çizgileri belirir ve kayar
        float titre = 0.10f + 0.06f * Mathf.PerlinNoise(t * 12f, 3.1f);
        tarama.color = new Color(0f, 0f, 0f, titre * p);
        // doku 4 piksellik tekrar: ekran boyunca Screen.height / 4 çizgi, saniyede ~12 piksel kayar
        tarama.uvRect = new Rect(0f, -t * 3f, 1f, Mathf.Max(1f, Screen.height / 4f));
        if (hudGrup != null) hudGrup.alpha = hudAlfa0 * (1f - 0.75f * p);
        // yazı: 0.35 sn'de gelir, arızalı tabela gibi arada kırpar
        float g = Mathf.Clamp01((t - 0.35f) / 0.35f);
        bool kirp = Mathf.PerlinNoise(t * 9f, 7.7f) > 0.82f;
        Color e = etiket.color; e.a = kirp ? g * 0.35f : g; etiket.color = e;
        Color a = alt.color; a.a = Mathf.Clamp01((t - 0.8f) / 0.4f) * 0.85f; alt.color = a;
        if (t >= ToplamSure)
        {
            karartma.color = new Color(0f, 0f, 0f, Mathf.Clamp01((t - ToplamSure) / KarartmaSuresi));
            if (t >= ToplamSure + KarartmaSuresi) Bitir();
        }
    }

    void Bitir()
    {
        bitti = true;
        Aktif = false;
        if (hudGrup != null) hudGrup.alpha = hudAlfa0;
        Time.timeScale = 1f;
        bitince?.Invoke();
        StartCoroutine(Erit());
    }

    // panel açıldı (zaman durdu): karartma ve kızıllık erir, katman silinir
    IEnumerator Erit()
    {
        float b0 = Time.unscaledTime;
        while (Time.unscaledTime - b0 < 0.8f)
        {
            float u = (Time.unscaledTime - b0) / 0.8f;
            karartma.color = new Color(0f, 0f, 0f, 1f - u);
            vinyet.color = new Color(0.32f, 0f, 0f, 0.92f * (1f - u));
            kirmizi.color = new Color(0.8f, 0.04f, 0.03f, 0f);
            tarama.color = new Color(0f, 0f, 0f, 0f);
            Color e = etiket.color; e.a = 0f; etiket.color = e;
            Color a = alt.color; a.a = 0f; alt.color = a;
            yield return null;
        }
        if (canvas != null) Destroy(canvas.gameObject);
        Destroy(this);
    }

    void OnDestroy()
    {
        if (!bitti) { Aktif = false; Time.timeScale = 1f; if (hudGrup != null) hudGrup.alpha = hudAlfa0; }
        if (canvas != null) Destroy(canvas.gameObject);
    }

    static float Cikis(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image Resim(string ad, Transform ust, Sprite s, Color c)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        var im = g.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ust, string metin, TMP_FontAsset font, float boy, Color c, Vector2 konum, Vector2 alan)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var y = g.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = TextAlignmentOptions.Center;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        return y;
    }

    static Sprite vinyetSprite;
    static Sprite VinyetSprite()
    {
        if (vinyetSprite != null) return vinyetSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1.2f, Mathf.Sqrt(dx * dx + dy * dy)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        vinyetSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        vinyetSprite.name = "KayipVinyet";
        return vinyetSprite;
    }

    // yatay tarama çizgileri: iki piksel şeffaf, iki piksel dolu; ekranda ~270 çizgi
    static Texture2D taramaDoku;
    static Texture2D TaramaDokusu()
    {
        if (taramaDoku != null) return taramaDoku;
        taramaDoku = new Texture2D(2, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "KayipTarama" };
        for (int y = 0; y < 4; y++) for (int x = 0; x < 2; x++) taramaDoku.SetPixel(x, y, new Color(1f, 1f, 1f, y < 2 ? 0f : 1f));
        taramaDoku.Apply();
        return taramaDoku;
    }
}
