using TMPro;
using UnityEngine;
using UnityEngine.UI;

// giriş sahnesinin yazıları, sinema şeritleri ve kararma; tek tuvalde
public class GirisArayuzu
{
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    // test için: ekran oranını elle ver (0 = ekrandan)
    public static float testOrani;

    public Canvas tuval;
    Image karartma, ust, alt, gorevCubuk, baslikCizgi, alt3;
    TextMeshProUGUI damga, vurgu, gorevUst, gorevAlt, baslik, altBaslik, atla;
    RectTransform baslikKok;
    float seritKesri;
    // sondaki kart: menüdeki başlıkla aynı (PROTECT THE / ZONE / alt yazı); yoksa eski düz yazı
    RectTransform kartKok;
    CanvasGroup kartGrup;

    public GirisArayuzu(TMP_FontAsset font)
    {
        var go = new GameObject("GirisArayuzu");
        tuval = go.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 500;
        var olcek = go.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.matchWidthOrHeight = 0.5f;
        Transform kok = go.transform;

        // sinema oranı 2.2:1, daha geniş ekranda şerit yok
        float oran = testOrani > 0f ? testOrani : Screen.width / Mathf.Max(1f, (float)Screen.height);
        seritKesri = Mathf.Max(0f, (1f - oran / 2.2f) * 0.5f);

        // kararma en altta: başlık ve yazılar siyahın üstünde görünsün
        karartma = Panel("Karartma", kok, Color.black);
        TamEkran(karartma.rectTransform);

        // alt yazılar parlak sahnede okunsun diye altta yumuşak koyu geçiş
        alt3 = Panel("YaziZemini", kok, new Color(1f, 1f, 1f, 0f));
        alt3.sprite = ZeminSprite();
        var az = alt3.rectTransform;
        az.anchorMin = new Vector2(0f, seritKesri);
        az.anchorMax = new Vector2(1f, seritKesri + 0.42f);
        az.offsetMin = az.offsetMax = Vector2.zero;

        ust = Panel("UstSerit", kok, Color.black);
        alt = Panel("AltSerit", kok, Color.black);
        Serit(0f);

        float taban = seritKesri;
        damga = Yazi("Damga", kok, font, 30f, Metin, TextAlignmentOptions.BottomLeft, new Vector2(0.055f, taban + 0.045f), new Vector2(0f, 0f), 7f);
        vurgu = Yazi("Vurgu", kok, font, 70f, Metin, TextAlignmentOptions.Bottom, new Vector2(0.5f, taban + 0.075f), new Vector2(0.5f, 0f), 12f);
        vurgu.outlineWidth = 0.16f;
        vurgu.outlineColor = new Color32(0, 0, 0, 200);

        // görev bloğu: solda amber çubuk, üstte küçük amber yazı, altında büyük ad
        var blok = new GameObject("Gorev", typeof(RectTransform)).GetComponent<RectTransform>();
        blok.SetParent(kok, false);
        blok.anchorMin = blok.anchorMax = new Vector2(0.055f, taban + 0.07f);
        blok.pivot = Vector2.zero;
        blok.sizeDelta = Vector2.zero;
        gorevCubuk = Panel("Cubuk", blok, Amber);
        var gc = gorevCubuk.rectTransform;
        gc.anchorMin = gc.anchorMax = Vector2.zero;
        gc.pivot = Vector2.zero;
        gc.anchoredPosition = new Vector2(0f, 4f);
        gc.sizeDelta = new Vector2(5f, 112f);
        gorevUst = Yazi("Ust", blok, font, 26f, Amber, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.zero, 10f);
        gorevUst.rectTransform.anchoredPosition = new Vector2(26f, 78f);
        gorevAlt = Yazi("Alt", blok, font, 58f, Metin, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.zero, 8f);
        gorevAlt.rectTransform.anchoredPosition = new Vector2(26f, 0f);
        gorevAlt.outlineWidth = 0.14f;
        gorevAlt.outlineColor = new Color32(0, 0, 0, 200);

        atla = Yazi("Atla", kok, font, 22f, Soluk, TextAlignmentOptions.BottomRight, new Vector2(0.97f, taban + 0.03f), new Vector2(1f, 0f), 5f);

        baslikKok = new GameObject("Baslik", typeof(RectTransform)).GetComponent<RectTransform>();
        baslikKok.SetParent(kok, false);
        baslikKok.anchorMin = baslikKok.anchorMax = new Vector2(0.5f, 0.5f);
        baslikKok.sizeDelta = Vector2.zero;
        baslik = Yazi("Ad", baslikKok, font, 128f, Metin, TextAlignmentOptions.Bottom, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), 16f);
        baslik.rectTransform.anchoredPosition = new Vector2(0f, 14f);
        baslik.outlineWidth = 0.12f;
        baslik.outlineColor = new Color32(0, 0, 0, 160);
        baslikCizgi = Panel("Cizgi", baslikKok, Amber);
        var bc = baslikCizgi.rectTransform;
        bc.anchorMin = bc.anchorMax = new Vector2(0.5f, 0.5f);
        bc.pivot = new Vector2(0.5f, 0.5f);
        bc.anchoredPosition = Vector2.zero;
        bc.sizeDelta = new Vector2(0f, 3f);
        altBaslik = Yazi("Alt", baslikKok, font, 34f, Amber, TextAlignmentOptions.Top, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), 12f);
        altBaslik.rectTransform.anchoredPosition = new Vector2(0f, -22f);

        if (Resources.Load<Material>("Menu/BaslikZone") != null)
        {
            kartKok = new GameObject("BaslikKarti", typeof(RectTransform)).GetComponent<RectTransform>();
            kartKok.gameObject.layer = 5;
            kartKok.SetParent(kok, false);
            kartKok.anchorMin = kartKok.anchorMax = new Vector2(0.5f, 0.5f);
            kartKok.sizeDelta = Vector2.zero;
            kartGrup = kartKok.gameObject.AddComponent<CanvasGroup>();
            kartGrup.alpha = 0f;
            kartGrup.blocksRaycasts = false;
            MenuBasligi.Olustur(kartKok, font, "KARANTİNA BÖLGESİNİ SAVUN");
            // kart görününce başlasın (animasyon Start'ta sıfırdan)
            kartKok.gameObject.SetActive(false);
        }

        Hepsini(0f);
    }

    public void Yok()
    {
        if (tuval != null) Object.Destroy(tuval.gameObject);
    }

    // 0 = şerit yok, 1 = tam
    public void Serit(float oran)
    {
        float h = seritKesri * Mathf.Clamp01(oran);
        var u = ust.rectTransform;
        u.anchorMin = new Vector2(0f, 1f - h);
        u.anchorMax = Vector2.one;
        u.offsetMin = u.offsetMax = Vector2.zero;
        var a = alt.rectTransform;
        a.anchorMin = Vector2.zero;
        a.anchorMax = new Vector2(1f, h);
        a.offsetMin = a.offsetMax = Vector2.zero;
    }

    // flas > 0: kararma siyah yerine flaş renginden siyaha iniyor (vuruşun patlaması)
    public void Karart(float alfa, float flas, Color flasRengi)
    {
        flasRengi.a = 1f;
        Color c = Color.Lerp(Color.black, flasRengi, Mathf.Clamp01(flas));
        c.a = Mathf.Clamp01(alfa);
        karartma.color = c;
    }

    // yazilan: 0..1, daktilo gibi harf harf
    public void Damga(string metin, float alfa, float yazilan = 1f)
    {
        damga.text = metin;
        damga.maxVisibleCharacters = Mathf.CeilToInt(metin.Length * Mathf.Clamp01(yazilan));
        Alfa(damga, alfa);
    }

    public void Vurgu(string metin, float alfa)
    {
        vurgu.text = metin;
        Alfa(vurgu, alfa);
    }

    public void Gorev(string ustYazi, string altYazi, float alfa)
    {
        gorevUst.text = ustYazi;
        gorevAlt.text = altYazi;
        Alfa(gorevUst, alfa);
        Alfa(gorevAlt, alfa);
        Color c = Amber;
        c.a = alfa;
        gorevCubuk.color = c;
    }

    public void Baslik(string ad, string altYazi, float alfa, float altAlfa, float cizgi, float olcek)
    {
        if (kartKok != null)
        {
            if (alfa > 0f && !kartKok.gameObject.activeSelf) kartKok.gameObject.SetActive(true);
            kartGrup.alpha = Mathf.Clamp01(alfa);
            float genislik = ((RectTransform)tuval.transform).rect.width;
            if (genislik < 10f) genislik = 1920f;
            kartKok.localScale = Vector3.one * (olcek * Mathf.Min(1f, 0.88f * genislik / 760f));
            ad = altYazi = "";
            alfa = altAlfa = cizgi = 0f;
        }
        baslik.text = ad;
        altBaslik.text = altYazi;
        Alfa(baslik, alfa);
        Alfa(altBaslik, altAlfa);
        Color c = Amber;
        c.a = Mathf.Min(1f, cizgi * 2f) * (alfa > 0f ? 1f : 0f);
        baslikCizgi.color = c;
        baslikCizgi.rectTransform.sizeDelta = new Vector2(760f * cizgi, 3f);
        // dar ekranda (5:4) başlık taşmasın
        float tuvalGenisligi = ((RectTransform)tuval.transform).rect.width;
        if (tuvalGenisligi < 10f) tuvalGenisligi = 1920f;
        float sigdir = alfa > 0f ? Mathf.Min(1f, 0.88f * tuvalGenisligi / Mathf.Max(1f, baslik.preferredWidth * olcek)) : 1f;
        baslikKok.localScale = Vector3.one * (olcek * sigdir);
    }

    public void Atla(string metin, float alfa)
    {
        atla.text = metin;
        Alfa(atla, alfa);
    }

    public void YaziZemini(float alfa)
    {
        alt3.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alfa));
    }

    static Sprite zemin;
    static Sprite ZeminSprite()
    {
        if (zemin != null) return zemin;
        const int h = 64;
        var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            // altta koyu, yukarı doğru sönüyor
            float a = Mathf.Pow(1f - y / (h - 1f), 1.6f) * 0.7f;
            for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        zemin = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
        return zemin;
    }

    void Hepsini(float alfa)
    {
        Damga("", alfa);
        Vurgu("", alfa);
        Gorev("", "", alfa);
        Baslik("", "", alfa, alfa, 0f, 1f);
        Atla("", alfa);
        YaziZemini(0f);
        Karart(0f, 0f, Color.black);
    }

    static void Alfa(TextMeshProUGUI t, float a)
    {
        Color c = t.color;
        c.a = Mathf.Clamp01(a);
        t.color = c;
    }

    static Image Panel(string ad, Transform ust, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(ust, false);
        var im = go.AddComponent<Image>();
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    static void TamEkran(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ust, TMP_FontAsset font, float boyut, Color renk,
                                TextAlignmentOptions hiza, Vector2 capa, Vector2 pivot, float aralik)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa;
        rt.pivot = pivot;
        rt.sizeDelta = new Vector2(1500f, boyut * 1.5f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }
}
