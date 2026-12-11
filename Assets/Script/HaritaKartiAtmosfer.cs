using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// harita seç kartının resmi canlı bir güvenlik kamerası gibi: titreyen ışık, gren, tarama çizgisi, kayıt yazısı;
// şehirde yağmur + şimşek, karantinada dönen alarm ışığı + elektrik kesilmesi; üzerine gelince parazit ve yakınlaşma.
// 03.12: Şehir yine yağmurlu; karlı harita "yakında" bölümü (Tur.Kis): iki katman süzülen kar, şimşek yerine ufukta seyrek hat arkı
public class HaritaKartiAtmosfer : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum Tur { Karantina, Sehir, Kis }

    Tur tur;
    RectTransform kareRt;
    Image kare, flas, alarm;
    RawImage yagmur1, yagmur2, gren, tarama;
    TextMeshProUGUI kayit, saatYazi;
    float baslangicSaati, sonrakiOlay, olayAni = -10f, parazit, yakinlik, tohum;
    bool ustunde;
    int olayTuru;

    const float YagmurAlfa = 0.16f, GrenAlfa = 0.03f, KarAlfa = 0.55f;
    static Texture2D yagmurDoku, grenDoku, taramaDoku, vinyetDoku, karDoku;
    static Sprite isikSprite;

    public static void Kur(Transform kart, Tur tur, string kamera, float saat)
    {
        if (kart == null || kart.GetComponent<HaritaKartiAtmosfer>() != null) return;
        var resim = kart.Find("Resim") as RectTransform;
        var ri = resim != null ? resim.GetComponent<Image>() : null;
        if (ri == null || ri.sprite == null) return;
        kart.gameObject.AddComponent<HaritaKartiAtmosfer>().Hazirla(resim, ri, tur, kamera, saat);
    }

    void Hazirla(RectTransform resim, Image ri, Tur t, string kamera, float saat)
    {
        tur = t;
        baslangicSaati = saat;
        tohum = Random.value * 100f;
        Dokular();

        // resim kendi içinde yakınlaşsın, kart taşmasın
        resim.gameObject.AddComponent<RectMask2D>();
        kare = Katman<Image>(resim, "Kare", 0, 10f);
        kare.sprite = ri.sprite;
        kare.preserveAspect = false;
        kareRt = kare.rectTransform;
        ri.color = new Color(0.02f, 0.025f, 0.03f, 1f);
        ri.sprite = null;

        int sira = 1;
        if (tur == Tur.Kis)
        {
            // uzak ince kar + yakın iri kar
            yagmur2 = Yagmur(resim, "Kar2", sira++, KarAlfa * 0.6f, 3.2f, karDoku, -4f);
            yagmur1 = Yagmur(resim, "Kar1", sira++, KarAlfa, 1.9f, karDoku, -7f);
        }
        else if (tur == Tur.Sehir)
        {
            yagmur1 = Yagmur(resim, "Yagmur1", sira++, YagmurAlfa, 1.4f, yagmurDoku, -11f);
            yagmur2 = Yagmur(resim, "Yagmur2", sira++, 0.09f, 2.3f, yagmurDoku, -11f);
        }
        else
        {
            // dönen alarm lambasının kızıl ışığı sahneyi yalayıp geçer
            alarm = Katman<Image>(resim, "Alarm", sira++, 0f);
            alarm.sprite = isikSprite;
            var art = alarm.rectTransform;
            art.anchorMin = new Vector2(-0.45f, -0.55f);
            art.anchorMax = new Vector2(0.75f, 0.85f);
            alarm.color = new Color(1f, 0.08f, 0.04f, 0f);
        }
        flas = Katman<Image>(resim, "Flas", sira++, 0f);
        flas.color = new Color(0.8f, 0.88f, 1f, 0f);

        tarama = Katman<RawImage>(resim, "Tarama", sira++, 0f);
        tarama.texture = taramaDoku;
        tarama.color = new Color(0f, 0f, 0f, 0.14f);
        tarama.uvRect = new Rect(0f, 0f, 1f, resim.rect.height / 3f);

        gren = Katman<RawImage>(resim, "Gren", sira++, 0f);
        gren.texture = grenDoku;
        gren.color = new Color(1f, 1f, 1f, GrenAlfa);

        var vin = Katman<RawImage>(resim, "Vinyet", sira++, 0f);
        vin.texture = vinyetDoku;
        vin.color = new Color(0f, 0f, 0f, 0.6f);

        // köşede kamera yazısı: canlı kayıt ve saat
        TMP_FontAsset font = null;
        var isim = transform.Find("Isim");
        if (isim != null && isim.TryGetComponent(out TextMeshProUGUI iy)) font = iy.font;
        kayit = Yazi(resim, "Kayit", sira++, font, Dil.F("CANLI   {0}", kamera), new Vector2(0f, 1f), new Vector2(32f, -10f), TextAlignmentOptions.TopLeft);
        // "CANLI   KAM 02 · KONTROL NOKTASI" 260'lık kutuyu aşıyordu; saat sağ üstte, arada yer var
        kayit.rectTransform.sizeDelta = new Vector2(340f, 24f);
        kayitNokta = Katman<Image>(resim, "KayitNokta", sira++, 0f);
        kayitNokta.sprite = isikSprite;
        var nrt = kayitNokta.rectTransform;
        nrt.anchorMin = nrt.anchorMax = new Vector2(0f, 1f);
        nrt.sizeDelta = new Vector2(16f, 16f);
        nrt.anchoredPosition = new Vector2(21f, -18f);
        kayitNokta.color = new Color(1f, 0.16f, 0.1f, 1f);
        saatYazi = Yazi(resim, "Saat", sira++, font, "", new Vector2(1f, 1f), new Vector2(-14f, -10f), TextAlignmentOptions.TopRight);

        sonrakiOlay = Time.unscaledTime + Random.Range(1.5f, 4f);
    }

    T Katman<T>(RectTransform ust, string ad, int sira, float tasma) where T : Graphic
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.SetSiblingIndex(sira);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-tasma, -tasma);
        rt.offsetMax = new Vector2(tasma, tasma);
        var g = rt.gameObject.AddComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    // eğik yağmur: kartın dışına taşan döndürülmüş katman, maske kırpar
    RawImage Yagmur(RectTransform ust, string ad, int sira, float alfa, float olcek, Texture2D doku, float aci)
    {
        var r = Katman<RawImage>(ust, ad, sira, 0f);
        var rt = r.rectTransform;
        rt.anchorMin = new Vector2(-0.25f, -0.4f);
        rt.anchorMax = new Vector2(1.25f, 1.4f);
        rt.localEulerAngles = new Vector3(0f, 0f, aci);
        r.texture = doku;
        r.color = new Color(0.78f, 0.86f, 1f, alfa);
        r.uvRect = new Rect(Random.value, Random.value, olcek * 1.5f, olcek);
        return r;
    }

    TextMeshProUGUI Yazi(RectTransform ust, string ad, int sira, TMP_FontAsset font, string metin, Vector2 kose, Vector2 konum, TextAlignmentOptions hiza)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.SetSiblingIndex(sira);
        rt.anchorMin = rt.anchorMax = rt.pivot = kose;
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(260f, 24f);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = 14f;
        t.characterSpacing = 4f;
        t.color = new Color(0.86f, 0.9f, 0.95f, 0.72f);
        t.alignment = hiza;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        ustunde = true;
        // sinyal bir an bozulur
        parazit = 1f;
    }

    public void OnPointerExit(PointerEventData e) => ustunde = false;

    // düzenleyicideki önizleme (Play yok): bir kare ilerlet, efektler yerine otursun
    public void SakinDurum()
    {
        if (kare != null && gren != null && saatYazi != null) Update();
    }

    void OnDisable()
    {
        ustunde = false;
        parazit = 0f;
    }

    void Update()
    {
        if (kare == null) return;
        float t = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        yakinlik = Mathf.MoveTowards(yakinlik, ustunde ? 1f : 0f, dt * 2.5f);
        float y = Mathf.SmoothStep(0f, 1f, yakinlik);
        parazit = Mathf.MoveTowards(parazit, 0f, dt * 5f);

        // yavaş kayma, üstüne gelince yakınlaşır
        float olcek = 1.03f + 0.012f * Mathf.Sin(t * 0.21f + tohum) + 0.07f * y;
        kareRt.localScale = new Vector3(olcek, olcek, 1f);
        Vector2 kay = new Vector2(Mathf.Sin(t * 0.13f + tohum) * 6f, Mathf.Cos(t * 0.11f + tohum) * 3f);
        if (parazit > 0.01f) kay.x += (Random.value - 0.5f) * 22f * parazit;
        kareRt.anchoredPosition = kay;

        // ışık hafif titrer, arada bir olay (şimşek / elektrik kesilmesi)
        float isik = Mathf.Lerp(0.88f, 1f, y) * (0.95f + 0.05f * Mathf.PerlinNoise(t * 9f, tohum));
        float o = t - olayAni;
        float simsek = 0f;
        if (t >= sonrakiOlay)
        {
            olayAni = t;
            o = 0f;
            olayTuru = Random.Range(0, 3);
            sonrakiOlay = t + (tur == Tur.Kis ? Random.Range(7f, 15f) : Random.Range(tur == Tur.Sehir ? 5f : 6f, tur == Tur.Sehir ? 11f : 13f));
        }
        if (tur == Tur.Kis)
        {
            // ufukta hat arkı: dört hızlı kırpışma, sonra kısa kor; her olayda değil (karlı gece çoğu zaman sakin)
            if (olayTuru != 1)
            {
                if (o < 0.04f) simsek = 1f;
                else if (o > 0.09f && o < 0.13f) simsek = 0.5f;
                else if (o > 0.2f && o < 0.24f) simsek = 0.8f;
                else if (o > 0.32f && o < 0.36f) simsek = 0.55f;
                else if (o > 0.36f && o < 1.2f) simsek = 0.25f * Mathf.Exp(-(o - 0.36f) / 0.2f);
                simsek *= olayTuru == 0 ? 0.5f : 0.8f;
            }
            flas.color = new Color(0.85f, 0.93f, 0.95f, 0.08f * simsek);
            isik = Mathf.Lerp(isik, 1f, simsek * 0.8f);
            // kar yavaş süzülür, yana salınır (doku yukarı kayınca taneler aşağı iner)
            float salin = Mathf.Sin(t * 0.7f + tohum) * 0.04f;
            yagmur1.uvRect = new Rect(salin + t * 0.03f, t * 0.16f, yagmur1.uvRect.width, yagmur1.uvRect.height);
            yagmur2.uvRect = new Rect(-salin * 0.6f + t * 0.02f, t * 0.09f, yagmur2.uvRect.width, yagmur2.uvRect.height);
            yagmur1.color = new Color(0.92f, 0.95f, 1f, KarAlfa + 0.25f * simsek);
            yagmur2.color = new Color(0.9f, 0.93f, 0.98f, KarAlfa * 0.6f + 0.15f * simsek);
        }
        else if (tur == Tur.Sehir)
        {
            // çift çakış
            if (o < 0.05f) simsek = 1f;
            else if (o < 0.11f) simsek = 0.1f;
            else if (o < 0.19f) simsek = 0.8f;
            else if (o < 1.4f) simsek = 0.7f * Mathf.Exp(-(o - 0.19f) / 0.2f);
            simsek *= olayTuru == 0 ? 0.55f : 1f;
            flas.color = new Color(0.8f, 0.88f, 1f, 0.1f * simsek);
            isik = Mathf.Lerp(isik, 1f, simsek);
            // doku yukarı kayınca damlalar aşağı akar (eksi işaret yağmuru yukarı yağdırıyordu)
            float yHiz = t * 1.7f;
            yagmur1.uvRect = new Rect(yagmur1.uvRect.x, yHiz, yagmur1.uvRect.width, yagmur1.uvRect.height);
            yagmur2.uvRect = new Rect(yagmur2.uvRect.x, yHiz * 1.45f, yagmur2.uvRect.width, yagmur2.uvRect.height);
            yagmur1.color = new Color(0.78f, 0.86f, 1f, YagmurAlfa + 0.2f * simsek);
        }
        else
        {
            // elektrik gidip gelir: iki üç kısa kararma
            if (o < 0.45f && ((o > 0.0f && o < 0.07f) || (o > 0.14f && o < 0.19f) || (olayTuru > 0 && o > 0.3f && o < 0.4f))) isik *= 0.3f;
            float tur1 = Mathf.Repeat(t / 1.7f, 1f);
            float a = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(tur1 * Mathf.PI * 2f)), 4f);
            alarm.color = new Color(1f, 0.08f, 0.04f, 0.33f * a);
            alarm.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(tur1 * Mathf.PI * 2f) * 40f, 0f);
        }
        kare.color = new Color(isik, isik, isik * 1.02f, 1f);

        // gren saniyede ~18 kez yer değiştirir
        if (Mathf.FloorToInt(t * 18f) != Mathf.FloorToInt((t - dt) * 18f))
            gren.uvRect = new Rect(Random.value, Random.value, 2.4f, 1.25f);
        gren.color = new Color(1f, 1f, 1f, GrenAlfa + 0.25f * parazit);
        tarama.uvRect = new Rect(0f, t * 0.6f, 1f, tarama.uvRect.height);

        // kayıt noktası yanıp söner, saat işler (yazı sadece değişince)
        kayitNokta.enabled = Mathf.Repeat(t, 1.2f) < 0.7f;
        int sn = Mathf.FloorToInt(baslangicSaati * 3600f + t);
        if (sn != sonSaniye)
        {
            sonSaniye = sn;
            saatYazi.text = $"{sn / 3600 % 24:00}:{sn / 60 % 60:00}:{sn % 60:00}";
        }
    }

    Image kayitNokta;
    int sonSaniye = -1;

    // ---------------------------------------------------------------- dokular (bir kez)
    static void Dokular()
    {
        if (yagmurDoku != null) return;
        var r = new System.Random(1211);
        yagmurDoku = new Texture2D(128, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "KartYagmur" };
        var px = new Color32[128 * 256];
        for (int i = 0; i < 70; i++)
        {
            int x = r.Next(128), y0 = r.Next(256), boy = 10 + r.Next(30);
            float a = 0.25f + (float)r.NextDouble() * 0.6f;
            for (int k = 0; k < boy; k++)
            {
                int y = (y0 + k) % 256;
                float uc = Mathf.Sin(k / (float)boy * Mathf.PI);
                px[y * 128 + x] = new Color32(255, 255, 255, (byte)(255 * a * uc));
            }
        }
        yagmurDoku.SetPixels32(px);
        yagmurDoku.Apply(false, true);

        // kar: seyrek, yumuşak kenarlı taneler (iri / ince karışık)
        karDoku = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "KartKar" };
        var kp = new Color32[128 * 128];
        // ilk denemede iri taneler bokeh lekesi gibi duruyordu: küçük ve seyrek
        for (int i = 0; i < 34; i++)
        {
            int cx = r.Next(128), cy = r.Next(128);
            float yc = 0.55f + (float)r.NextDouble() * (i % 7 == 0 ? 0.9f : 0.45f);
            float a0 = 0.45f + (float)r.NextDouble() * 0.55f;
            int ry = Mathf.CeilToInt(yc * 2f);
            for (int dy = -ry; dy <= ry; dy++)
                for (int dx = -ry; dx <= ry; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / yc;
                    if (d > 2f) continue;
                    int j = ((cy + dy + 128) % 128) * 128 + (cx + dx + 128) % 128;
                    byte a = (byte)(255 * a0 * Mathf.Exp(-d * d));
                    if (a > kp[j].a) kp[j] = new Color32(255, 255, 255, a);
                }
        }
        karDoku.SetPixels32(kp);
        karDoku.Apply(false, true);

        grenDoku = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "KartGren" };
        px = new Color32[128 * 128];
        for (int i = 0; i < px.Length; i++)
        {
            float v = (float)r.NextDouble();
            byte c = (byte)(v > 0.5f ? 255 : 0);
            px[i] = new Color32(c, c, c, (byte)(255 * Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 2.2f)));
        }
        grenDoku.SetPixels32(px);
        grenDoku.Apply(false, true);

        taramaDoku = new Texture2D(1, 3, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point, name = "KartTarama" };
        taramaDoku.SetPixels32(new[] { new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 255) });
        taramaDoku.Apply(false, true);

        vinyetDoku = new Texture2D(128, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "KartVinyet" };
        px = new Color32[128 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = (x + 0.5f) / 64f - 1f, dy = (y + 0.5f) / 32f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                px[y * 128 + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(Mathf.Clamp01((d - 0.55f) / 0.75f), 1.5f)));
            }
        vinyetDoku.SetPixels32(px);
        vinyetDoku.Apply(false, true);

        var isik = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "KartIsik" };
        px = new Color32[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = (x + 0.5f) / 32f - 1f, dy = (y + 0.5f) / 32f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * 64 + x] = new Color32(255, 255, 255, (byte)(255 * a * a));
            }
        isik.SetPixels32(px);
        isik.Apply(false, true);
        isikSprite = Sprite.Create(isik, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
    }
}
