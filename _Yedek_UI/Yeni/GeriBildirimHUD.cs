using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Isabet isareti (hitmarker), savunma hasar alinca kirmizi ekran flasi ve
// ortadaki duyuru yazisi ("DALGA 2" gibi). Sahneye elle bir sey eklemek
// gerekmesin diye GameManager bunu calisma aninda mevcut Canvas'in icine kurar.
public class GeriBildirimHUD : MonoBehaviour
{
    public Color normalIsabetRengi = Color.white;
    public Color kafaIsabetRengi = new Color(1f, 0.69f, 0.13f);
    public Color oldurmeRengi = new Color(1f, 0.35f, 0.30f);
    // Vinyet (kenarlardan merkeze solan) oldugu icin eskisinden (0.35) daha koyu: sadece ekran kenarlari kızarır.
    public Color hasarFlasRengi = new Color(0.9f, 0.1f, 0.08f, 0.6f);

    // Yeni UI paleti (sahnedeki Canvas ile ayni)
    static readonly Color Metin = new Color(0.918f, 0.941f, 0.961f);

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
        hasarFlasi.sprite = VinyetSprite();
        hasarFlasi.raycastTarget = false;
        hasarFlasi.color = Color.clear;

        // Savunma noktalarinin ekran isaretleri (simge + uzaklik / ekran disinda yon oku): neyi savundugumuz gorunsun.
        SavunmaIsaretleri.Kur(kok, font);

        isabetIsareti = YeniYazi("IsabetIsareti", kok, font, 36f, Vector2.zero, new Vector2(80f, 80f));
        isabetIsareti.text = "X";
        isabetIsareti.fontStyle = FontStyles.Bold;
        isabetIsareti.color = Color.clear;

        // Beyaz duyuru yazisi gunduz acik gokyuzunun onunde okunmuyordu: arkasinda kenarlari yumusak koyu bir serit,
        // yaziyla birlikte belirip soner (yazidan once olusturuldu ki arkada cizilsin).
        RectTransform zrt = YeniObje("DuyuruZemin", ustKatman);
        zrt.anchorMin = zrt.anchorMax = new Vector2(0.5f, 1f);
        zrt.pivot = new Vector2(0.5f, 1f);
        zrt.anchoredPosition = new Vector2(0f, -112f);
        zrt.sizeDelta = new Vector2(1500f, 196f);
        duyuruZemin = zrt.gameObject.AddComponent<Image>();
        duyuruZemin.sprite = SeritSprite();
        duyuruZemin.raycastTarget = false;
        duyuruZemin.color = Color.clear;

        // Ekranin ust ortasina - orta kisim nisangah ve panellerle dolu. Iki satir (DALGA X + duyuru) sigsin diye 160 px.
        duyuru = YeniYazi("Duyuru", ustKatman, font, 72f, Vector2.zero, new Vector2(1400f, 160f));
        RectTransform drt = duyuru.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -130f);
        duyuru.characterSpacing = 12f;
        // uzun gorev metni ("ELEKTRIK KUTULARINI KORU") satir kirip alttaki dalga satiriyla cakisiyordu: kirma yok, sigmazsa kuculur
        duyuru.enableWordWrapping = false;
        duyuru.enableAutoSizing = true;
        duyuru.fontSizeMin = 40f;
        duyuru.fontSizeMax = 72f;
        duyuru.outlineWidth = 0.18f;
        duyuru.outlineColor = new Color32(0, 0, 0, 190);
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
        kok.anchoredPosition = new Vector2(0f, -28f);
        kok.sizeDelta = new Vector2(640f, 64f);
        bossKok = kok.gameObject;

        bossYazi = YeniYazi("BossAdi", kok, font, 26f, Vector2.zero, new Vector2(640f, 34f));
        RectTransform yrt = bossYazi.rectTransform;
        yrt.anchorMin = yrt.anchorMax = new Vector2(0.5f, 1f);
        yrt.pivot = new Vector2(0.5f, 1f);
        yrt.anchoredPosition = Vector2.zero;
        bossYazi.characterSpacing = 8f;
        bossYazi.color = Metin;

        // Duz (sekilsiz) dikdortgenler: 1 piksellik ince cerceve + koyu zemin + kirmizi dolgu.
        RectTransform cerceve = YeniObje("Cerceve", kok);
        cerceve.anchorMin = new Vector2(0f, 0f);
        cerceve.anchorMax = new Vector2(1f, 0f);
        cerceve.pivot = new Vector2(0.5f, 0f);
        cerceve.sizeDelta = new Vector2(0f, 20f);
        cerceve.anchoredPosition = new Vector2(0f, 4f);
        Image cerceveResim = cerceve.gameObject.AddComponent<Image>();
        cerceveResim.color = new Color(1f, 1f, 1f, 0.22f);
        cerceveResim.raycastTarget = false;

        RectTransform zemin = YeniObje("Zemin", cerceve);
        zemin.anchorMin = Vector2.zero;
        zemin.anchorMax = Vector2.one;
        zemin.offsetMin = new Vector2(1f, 1f);
        zemin.offsetMax = new Vector2(-1f, -1f);
        Image zeminResim = zemin.gameObject.AddComponent<Image>();
        zeminResim.color = new Color(0.04f, 0.06f, 0.08f, 0.9f);
        zeminResim.raycastTarget = false;

        bossDolgu = YeniObje("Dolgu", zemin);
        bossDolgu.anchorMin = new Vector2(0f, 0f);
        bossDolgu.anchorMax = new Vector2(1f, 1f);
        bossDolgu.pivot = new Vector2(0f, 0.5f);
        bossDolgu.offsetMin = new Vector2(3f, 3f);
        bossDolgu.offsetMax = new Vector2(-3f, -3f);
        Image dolguResim = bossDolgu.gameObject.AddComponent<Image>();
        dolguResim.color = new Color(1f, 0.35f, 0.30f);
        dolguResim.raycastTarget = false;

        bossKok.SetActive(false);
    }

    // Ortasi koyu, dort kenari yumusakca seffaflasan serit (duyurunun arka plani).
    static Sprite serit;
    static Sprite SeritSprite()
    {
        if (serit != null) return serit;
        const int g = 128, y = 32;
        Texture2D tex = new Texture2D(g, y, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int j = 0; j < y; j++)
        {
            for (int i = 0; i < g; i++)
            {
                float ux = Mathf.Abs((i + 0.5f) / g * 2f - 1f);
                float uy = Mathf.Abs((j + 0.5f) / y * 2f - 1f);
                float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.55f, 1f, ux)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.45f, 1f, uy));
                tex.SetPixel(i, j, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        serit = Sprite.Create(tex, new Rect(0, 0, g, y), new Vector2(0.5f, 0.5f), 100f);
        serit.name = "DuyuruSeridi";
        return serit;
    }

    // Kenarlari opak, merkezi seffaf yuvarlak degrade: ekran kenarlari kizarir, ortasi (nisangah) temiz kalir.
    static Sprite vinyet;
    static Sprite VinyetSprite()
    {
        if (vinyet != null) return vinyet;
        const int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float uzaklik = Mathf.Sqrt(dx * dx + dy * dy);          // kosede ~1.41
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, uzaklik));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        vinyet = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        vinyet.name = "HasarVinyeti";
        return vinyet;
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
        // tek satirlik duyuruda (boss, en iyi dalga) serit daha ince
        duyuruZemin.rectTransform.sizeDelta = new Vector2(1500f, metin.Contains("\n") ? 196f : 120f);
        duyuruZemin.color = new Color(0f, 0f, 0f, ZeminAlfa);
    }

    const float ZeminAlfa = 0.55f;
    Image duyuruZemin;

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
            duyuruZemin.color = new Color(0f, 0f, 0f, ZeminAlfa * c.a);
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
