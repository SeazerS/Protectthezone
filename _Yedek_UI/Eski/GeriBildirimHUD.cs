using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Isabet isareti (hitmarker), savunma hasar alinca kirmizi ekran flasi ve
// ortadaki duyuru yazisi ("DALGA 2" gibi). Sahneye elle bir sey eklemek
// gerekmesin diye GameManager bunu calisma aninda mevcut Canvas'in icine kurar.
public class GeriBildirimHUD : MonoBehaviour
{
    public Color normalIsabetRengi = Color.white;
    public Color kafaIsabetRengi = new Color(1f, 0.85f, 0.2f);
    public Color oldurmeRengi = new Color(1f, 0.25f, 0.2f);
    public Color hasarFlasRengi = new Color(0.8f, 0f, 0f, 0.35f);

    Image hasarFlasi;
    TextMeshProUGUI isabetIsareti;
    TextMeshProUGUI duyuru;

    GameObject bossKok;
    RectTransform bossDolgu;
    TextMeshProUGUI bossYazi;

    float isabetAlfa;
    float hasarAlfa;
    float duyuruBitis;

    public static GeriBildirimHUD Olustur(TextMeshProUGUI ornekYazi)
    {
        Canvas canvas = ornekYazi != null ? ornekYazi.canvas : Object.FindObjectOfType<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;

        RectTransform kok = YeniObje("GeriBildirimHUD", canvas.transform);
        TamEkran(kok);
        // En alta (ilk sira) koy - oyun sonu / duraklatma panelleri ustte kalsin.
        kok.SetAsFirstSibling();

        // Duyuru ise EN USTTE - oyun sonu panelinin uzerinde de okunabilsin.
        RectTransform ustKatman = YeniObje("GeriBildirimDuyuru", canvas.transform);
        TamEkran(ustKatman);
        ustKatman.SetAsLastSibling();

        GeriBildirimHUD hud = kok.gameObject.AddComponent<GeriBildirimHUD>();
        hud.Kur(kok, ustKatman, ornekYazi != null ? ornekYazi.font : TMP_Settings.defaultFontAsset);
        return hud;
    }

    void Kur(RectTransform kok, RectTransform ustKatman, TMP_FontAsset font)
    {
        RectTransform flas = YeniObje("HasarFlasi", kok);
        TamEkran(flas);
        hasarFlasi = flas.gameObject.AddComponent<Image>();
        hasarFlasi.raycastTarget = false;
        hasarFlasi.color = Color.clear;

        isabetIsareti = YeniYazi("IsabetIsareti", kok, font, 40f, Vector2.zero, new Vector2(80f, 80f));
        isabetIsareti.text = "X";
        isabetIsareti.color = Color.clear;

        // Ekranin ust ortasina - orta kisim nisangah ve panellerle dolu.
        duyuru = YeniYazi("Duyuru", ustKatman, font, 64f, Vector2.zero, new Vector2(1200f, 120f));
        RectTransform drt = duyuru.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -110f);
        duyuru.fontStyle = FontStyles.Bold;
        duyuru.color = Color.clear;

        BossBariKur(ustKatman, font);
    }

    // Ekranin en ustunde isim + can bari. Image.fillAmount sprite istedigi
    // icin dolgu, sol kenara sabitli bir RectTransform'un genisligiyle yapiliyor.
    void BossBariKur(RectTransform ust, TMP_FontAsset font)
    {
        RectTransform kok = YeniObje("BossBari", ust);
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 1f);
        kok.pivot = new Vector2(0.5f, 1f);
        kok.anchoredPosition = new Vector2(0f, -20f);
        kok.sizeDelta = new Vector2(620f, 70f);
        bossKok = kok.gameObject;

        bossYazi = YeniYazi("BossAdi", kok, font, 30f, Vector2.zero, new Vector2(620f, 36f));
        RectTransform yrt = bossYazi.rectTransform;
        yrt.anchorMin = yrt.anchorMax = new Vector2(0.5f, 1f);
        yrt.pivot = new Vector2(0.5f, 1f);
        yrt.anchoredPosition = Vector2.zero;
        bossYazi.fontStyle = FontStyles.Bold;
        bossYazi.color = new Color(1f, 0.55f, 0.15f);

        RectTransform zemin = YeniObje("Zemin", kok);
        zemin.anchorMin = new Vector2(0f, 0f);
        zemin.anchorMax = new Vector2(1f, 0f);
        zemin.pivot = new Vector2(0.5f, 0f);
        zemin.sizeDelta = new Vector2(0f, 20f);
        zemin.anchoredPosition = new Vector2(0f, 6f);
        Image zeminResim = zemin.gameObject.AddComponent<Image>();
        zeminResim.color = new Color(0f, 0f, 0f, 0.65f);
        zeminResim.raycastTarget = false;

        bossDolgu = YeniObje("Dolgu", zemin);
        bossDolgu.anchorMin = new Vector2(0f, 0f);
        bossDolgu.anchorMax = new Vector2(1f, 1f);
        bossDolgu.pivot = new Vector2(0f, 0.5f);
        bossDolgu.offsetMin = new Vector2(3f, 3f);
        bossDolgu.offsetMax = new Vector2(-3f, -3f);
        Image dolguResim = bossDolgu.gameObject.AddComponent<Image>();
        dolguResim.color = new Color(0.75f, 0.08f, 0.05f);
        dolguResim.raycastTarget = false;

        bossKok.SetActive(false);
    }

    public void BossBariGoster(string ad)
    {
        if (bossKok == null) return;
        bossYazi.text = ad;
        BossCanGuncelle(1f);
        bossKok.SetActive(true);
    }

    public void BossCanGuncelle(float oran)
    {
        if (bossDolgu == null) return;
        Vector2 ust = bossDolgu.anchorMax;
        ust.x = Mathf.Clamp01(oran);
        bossDolgu.anchorMax = ust;
    }

    public void BossBariGizle()
    {
        if (bossKok != null) bossKok.SetActive(false);
    }

    void OnEnable()
    {
        SilahTemel.DusmanaIsabet += Isabet;
    }

    void OnDisable()
    {
        SilahTemel.DusmanaIsabet -= Isabet;
    }

    void Isabet(bool kafa, bool oldu)
    {
        Color renk = oldu ? oldurmeRengi : (kafa ? kafaIsabetRengi : normalIsabetRengi);
        isabetIsareti.color = renk;
        isabetIsareti.transform.localScale = Vector3.one * (oldu ? 1.4f : 1f);
        isabetAlfa = 1f;
    }

    public void HasarAl()
    {
        hasarAlfa = 1f;
    }

    public void Duyur(string metin, float sure)
    {
        duyuru.text = metin;
        duyuruBitis = Time.unscaledTime + sure;
        duyuru.color = Color.white;
    }

    void Update()
    {
        // unscaledDeltaTime: oyun durduruldugunda (timeScale 0) da sonsun.
        float dt = Time.unscaledDeltaTime;

        if (isabetAlfa > 0f)
        {
            isabetAlfa = Mathf.Max(0f, isabetAlfa - dt * 5f);
            Color c = isabetIsareti.color;
            c.a = isabetAlfa;
            isabetIsareti.color = c;
        }

        if (hasarAlfa > 0f)
        {
            hasarAlfa = Mathf.Max(0f, hasarAlfa - dt * 2f);
            Color c = hasarFlasRengi;
            c.a *= hasarAlfa;
            hasarFlasi.color = c;
        }

        if (duyuru.color.a > 0f)
        {
            float kalan = duyuruBitis - Time.unscaledTime;
            Color c = duyuru.color;
            c.a = Mathf.Clamp01(kalan / 0.5f); // son yarim saniyede soner
            duyuru.color = c;
        }
    }

    static RectTransform YeniObje(string ad, Transform ust)
    {
        GameObject go = new GameObject(ad, typeof(RectTransform));
        go.layer = ust.gameObject.layer;
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        return rt;
    }

    static void TamEkran(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI YeniYazi(string ad, Transform ust, TMP_FontAsset font, float boyut, Vector2 konum, Vector2 alan)
    {
        RectTransform rt = YeniObje(ad, ust);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;

        TextMeshProUGUI yazi = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) yazi.font = font;
        yazi.fontSize = boyut;
        yazi.alignment = TextAlignmentOptions.Center;
        yazi.raycastTarget = false;
        return yazi;
    }
}
