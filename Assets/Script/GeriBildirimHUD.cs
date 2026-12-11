using TMPro;
using UnityEngine;
using UnityEngine.UI;

// hitmarker, hasar flaşı, ortadaki duyuru yazısı; sahnede elle kurmaya gerek yok
public class GeriBildirimHUD : MonoBehaviour
{
    public Color normalIsabetRengi = Color.white;
    public Color kafaIsabetRengi = new Color(1f, 0.69f, 0.13f);
    public Color oldurmeRengi = new Color(1f, 0.35f, 0.30f);
    public Color hasarFlasRengi = new Color(0.9f, 0.1f, 0.08f, 0.6f);

    static readonly Color Metin = new Color(0.918f, 0.941f, 0.961f);
    // şablon levha harf rengi (duyuru kartı, seri vurgusu); yankı vurgusu soğuk gri-mavi (kayıt / sayısal kimliği kalsın)
    static readonly Color32 Kemik = new Color32(236, 228, 208, 255), YankiHarf = new Color32(196, 224, 232, 255);

    [Tooltip("Vurus sesleri (tik / kafa / oldurme) acik mi ve ses seviyeleri.")]
    public bool vurusSesleri = true;
    [Range(0f, 1f)] public float tikSesi = 0.3f;
    [Range(0f, 1f)] public float kafaSesi = 0.45f;
    // 27.11: 0.5'te silah atışına 5 dB yakındı, her öldürmede üst üste biniyordu
    [Range(0f, 1f)] public float oldurmeSesi = 0.3f;

    Image hasarFlasi;
    // 17.11: savunma kritikken (alarm eşiğinin altı) ekran kenarları alarm döngüsüyle kızıl nabız atar
    Image kritikFlasi;
    float kritikSeviye;
    // yankı doğunca / rezonansa girince kenarlardan mavi nabız
    Image yankiFlasi;
    float yankiFlasAlfa;
    TextMeshProUGUI duyuru;

    public Color bagisikRengi = new Color(0.6f, 0.6f, 0.6f);

    // vuruş işareti: ortada dört çapraz çizgi, kafada ortada elmas
    RectTransform isaret;
    Image[] isaretCizgileri;
    Image kafaNoktasi;
    float isaretZamani = -10f, isaretAgirligi, isaretSuresi;
    Color isaretRengi;
    bool isaretOldurme, isaretKafa, isaretGorunur;
    int isaretKaresi = -1, isaretOnceligi, sesKaresi = -1, sesOnceligi;
    // art arda kafa vuruşu: çın sesi her seferinde biraz tizleşiyor
    int kafaSerisi;
    float sonKafa = -10f, sonTik = -10f;
    // öldürme tok'u ağır silahta atış gümlemesinin altında kalmasın diye biraz gecikiyor
    AudioClip bekleyenKlip;
    float bekleyenZaman = -1f, bekleyenSes, bekleyenPerde = 1f;

    // öldürünce zombinin yanında "33 m  KAFADAN" (bütün silahlar, bomba ve varil de): çarparak iner, altından çizgi çıkar, yükselip söner
    class Etiket { public RectTransform kok, cizgi; public TextMeshProUGUI yazi; public Image cizgiResim; public Vector3 dunya; public Color renk; public float bas = -10f, genislik; public bool acik, solda; }
    // 09.12 (kullanıcı: arayüz pürüzü): etiket doğuşta 2.3 kat büyüyüp sağ kenardan taşıyordu; kenar payı ve büyümenin tepesi
    // harf payı: hizalanan kenarda son / ilk harf çerçeveden birkaç birim taşar (büyüyünce o kadar fazla)
    const float EtiketKenarPayi = 16f, EtiketPopTepe = 2.3f, EtiketHarfPayi = 5f;
    // kafadan: vuruş yerinde açılan halka
    class Halka { public RectTransform rt; public Image resim; public Vector3 dunya; public float bas = -10f; public bool acik; }
    const int EtiketSayisi = 8, HalkaSayisi = 4;
    const float EtiketOmru = 1.4f, HalkaOmru = 0.45f;
    // boss barı 124'te, yıldız paneli ~273'te bitiyor: dünya etiketi 290'ın altında kalır
    const float EtiketTavani = 290f;
    readonly Etiket[] etiketler = new Etiket[EtiketSayisi];
    readonly Halka[] halkalar = new Halka[HalkaSayisi];
    RectTransform etiketKatmani;
    Canvas kokCanvas;
    int oldurmeKaresi = -1, karedeOlen;

    // seri: 3.5 sn içinde bir sonraki öldürme seriyi sürdürür
    const float SeriPenceresi = 3.5f;
    static readonly (int adet, string ad)[] SeriAdlari = { (2, "ÇİFTE"), (3, "ÜÇLÜ"), (5, "KATLİAM"), (8, "DURDURULAMAZ"), (12, "TEK KİŞİLİK ORDU") };
    RectTransform seriKok, seriDolgu;
    TextMeshProUGUI seriSayi, seriAd;
    CanvasGroup seriGrup;
    int seri;
    float seriBitis = -1f, seriVurus = -10f, seriSonme = -1f;
    // yeni basamakta ortada büyük vurgu: harfler çarparak iner, iki yandan şerit kayar, altında ×N
    RectTransform vurguKok, vurguSol, vurguSag;
    HarfSlam vurguSlam;
    TextMeshProUGUI vurguSayi;
    CanvasGroup vurguGrup;
    float vurguBas = -10f, vurguGenislik;
    // seri vurgusu kısa, yankı rezonans yazısı biraz daha uzun kalıyor
    float vurguOmru = 1.25f, vurguPop = 0.5f;

    static GeriBildirimHUD etkin;

    GameObject bossKok;
    RectTransform bossDolgu;
    TextMeshProUGUI bossYazi;

    float hasarAlfa;
    float duyuruBitis;

    public static GeriBildirimHUD Olustur(TextMeshProUGUI ornekYazi)
    {
        Canvas canvas = ornekYazi != null ? ornekYazi.canvas : Object.FindObjectOfType<Canvas>();
        if (canvas == null) return null;
        canvas = canvas.rootCanvas;

        RectTransform kok = YeniObje("GeriBildirimHUD", canvas.transform);
        TamEkran(kok);
        kok.SetAsFirstSibling();

        RectTransform ustKatman = YeniObje("GeriBildirimDuyuru", canvas.transform);
        TamEkran(ustKatman);
        ustKatman.SetAsLastSibling();

        GeriBildirimHUD hud = kok.gameObject.AddComponent<GeriBildirimHUD>();
        hud.kokCanvas = canvas;
        hud.Kur(kok, ustKatman, ornekYazi != null ? ornekYazi.font : TMP_Settings.defaultFontAsset);
        etkin = hud;
        return hud;
    }

    void Kur(RectTransform kok, RectTransform ustKatman, TMP_FontAsset font)
    {
        RectTransform kf = YeniObje("KritikNabiz", kok);
        TamEkran(kf);
        kritikFlasi = kf.gameObject.AddComponent<Image>();
        kritikFlasi.sprite = VinyetSprite();
        kritikFlasi.raycastTarget = false;
        kritikFlasi.color = Color.clear;
        RectTransform flas = YeniObje("HasarFlasi", kok);
        TamEkran(flas);
        hasarFlasi = flas.gameObject.AddComponent<Image>();
        hasarFlasi.sprite = VinyetSprite();
        hasarFlasi.raycastTarget = false;
        hasarFlasi.color = Color.clear;
        RectTransform yf = YeniObje("YankiFlasi", kok);
        TamEkran(yf);
        yankiFlasi = yf.gameObject.AddComponent<Image>();
        yankiFlasi.sprite = VinyetSprite();
        yankiFlasi.raycastTarget = false;
        yankiFlasi.color = Color.clear;

        SavunmaIsaretleri.Kur(kok, font);
        // boss çıkınca başının üstünde işaret, ekran dışındaysa kenarda ok (18.11)
        BossIsareti.Kur(kok, font);
        // mermi, kit ve bomba kutularının işaretleri (iki haritada da)
        KutuIsaretleri.Kur(kok, font);
        // patlayan varil / tüplerin üstünde tehlike üçgeni (19.11)
        VarilIsaretleri.Kur(kok, font);
        // vurulan zombinin üstünde hasar sayısı ve can çubuğu
        HasarSayilari.Kur(kok, font, kokCanvas);

        RectTransform zrt = YeniObje("DuyuruZemin", ustKatman);
        zrt.anchorMin = zrt.anchorMax = new Vector2(0.5f, 1f);
        zrt.pivot = new Vector2(0.5f, 1f);
        zrt.anchoredPosition = new Vector2(0f, -112f);
        zrt.sizeDelta = new Vector2(1500f, 196f);
        duyuruZemin = zrt.gameObject.AddComponent<Image>();
        duyuruZemin.sprite = SeritSprite();
        duyuruZemin.raycastTarget = false;
        duyuruZemin.color = Color.clear;

        duyuru = YeniYazi("Duyuru", ustKatman, font, 72f, Vector2.zero, new Vector2(1400f, 160f));
        RectTransform drt = duyuru.rectTransform;
        drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -130f);
        duyuru.characterSpacing = 12f;
        duyuru.enableWordWrapping = false;
        duyuru.enableAutoSizing = true;
        duyuru.fontSizeMin = 40f;
        duyuru.fontSizeMax = 72f;
        duyuru.outlineWidth = 0.18f;
        duyuru.outlineColor = new Color32(0, 0, 0, 190);
        duyuru.color = Color.clear;
        // yeni duyuru kartı (malzemesi yoksa eski tek yazı kalır)
        kart = DuyuruKarti.Olustur(ustKatman, font, SeritSprite());

        BossBariKur(ustKatman, font);
        EtiketleriKur(ustKatman, font);
        SeriKur(ustKatman, font);
        VurguKur(ustKatman, font);
        IpucuKur(ustKatman, font);
        // en üstte: nişangahın ve dürbünün altında kalmasın
        IsaretKur(ustKatman);
    }

    void EtiketleriKur(RectTransform ust, TMP_FontAsset font)
    {
        etiketKatmani = YeniObje("OldurmeEtiketleri", ust);
        TamEkran(etiketKatmani);
        for (int i = 0; i < HalkaSayisi; i++)
        {
            RectTransform rt = YeniObje("Halka" + i, etiketKatmani);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(64f, 64f);
            Image im = rt.gameObject.AddComponent<Image>();
            im.sprite = HalkaSprite();
            im.raycastTarget = false;
            rt.gameObject.SetActive(false);
            halkalar[i] = new Halka { rt = rt, resim = im };
        }
        for (int i = 0; i < EtiketSayisi; i++)
        {
            RectTransform kok = YeniObje("Etiket" + i, etiketKatmani);
            kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
            kok.pivot = new Vector2(0f, 0.5f);
            kok.sizeDelta = new Vector2(460f, 44f);
            TextMeshProUGUI y = YeniYazi("Yazi", kok, font, 30f, Vector2.zero, new Vector2(460f, 44f));
            y.rectTransform.anchorMin = y.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            y.rectTransform.pivot = new Vector2(0f, 0.5f);
            y.alignment = TextAlignmentOptions.MidlineLeft;
            y.enableWordWrapping = false;
            y.characterSpacing = 5f;
            y.outlineWidth = 0.25f;
            y.outlineColor = new Color32(0, 0, 0, 220);
            RectTransform cz = YeniObje("Cizgi", kok);
            cz.anchorMin = cz.anchorMax = new Vector2(0f, 0.5f);
            cz.pivot = new Vector2(0f, 0.5f);
            cz.anchoredPosition = new Vector2(2f, -17f);
            cz.sizeDelta = new Vector2(0f, 3f);
            Image czr = cz.gameObject.AddComponent<Image>();
            czr.raycastTarget = false;
            kok.gameObject.SetActive(false);
            etiketler[i] = new Etiket { kok = kok, yazi = y, cizgi = cz, cizgiResim = czr };
        }
    }

    static Sprite halka;
    // kafadan öldürmede vuruş yerinde açılan yumuşak kenarlı halka
    static Sprite HalkaSprite()
    {
        if (halka != null) return halka;
        const int n = 64;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        halka = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        halka.name = "KafaHalkasi";
        return halka;
    }

    // seri yeni basamağa çıkınca ortada büyük vurgu
    void VurguKur(RectTransform ust, TMP_FontAsset font)
    {
        vurguKok = YeniObje("SeriVurgusu", ust);
        vurguKok.anchorMin = vurguKok.anchorMax = new Vector2(0.5f, 0.5f);
        vurguKok.anchoredPosition = new Vector2(0f, -178f);
        vurguKok.sizeDelta = new Vector2(1200f, 120f);
        vurguGrup = vurguKok.gameObject.AddComponent<CanvasGroup>();
        vurguGrup.alpha = 0f;
        vurguGrup.blocksRaycasts = false;
        vurguGrup.interactable = false;

        // 23.11: altın gradyan yerine tek renk kemik beyazı (duyuru kartıyla aynı şablon dili), biraz daha küçük
        TextMeshProUGUI ad = YeniYazi("Ad", vurguKok, font, 54f, new Vector2(0f, 12f), new Vector2(1200f, 76f));
        ad.fontStyle = FontStyles.Bold;
        ad.characterSpacing = 12f;
        ad.enableWordWrapping = false;
        ad.outlineWidth = 0.22f;
        ad.outlineColor = new Color32(0, 0, 0, 230);
        vurguSlam = ad.gameObject.AddComponent<HarfSlam>();
        vurguSlam.ust = Kemik;
        vurguSlam.alt = Kemik;
        vurguSlam.gecikme = 0.022f;
        vurguSlam.inis = 0.15f;

        vurguSayi = YeniYazi("Sayi", vurguKok, font, 28f, new Vector2(0f, -36f), new Vector2(1100f, 36f));
        vurguSayi.enableWordWrapping = false;
        vurguSayi.characterSpacing = 8f;
        vurguSayi.color = Metin;
        vurguSayi.outlineWidth = 0.2f;
        vurguSayi.outlineColor = new Color32(0, 0, 0, 220);
        // uzun yankı cümlesi ("YOUR ECHO TURNED ON A GENERATOR ATTACKER") ekrandan taşıyordu: kutusuna sığana kadar küçülür
        YaziSigdir.Sigdir(vurguSayi, 0.5f);

        vurguSol = VurguSeridi("Sol", MenuBasligi.Serit(true));
        vurguSag = VurguSeridi("Sag", MenuBasligi.Serit(false));
    }

    RectTransform VurguSeridi(string ad, Sprite s)
    {
        RectTransform rt = YeniObje("Serit" + ad, vurguKok);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(120f, 10f);
        rt.anchoredPosition = new Vector2(0f, 12f);
        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = kafaIsabetRengi;
        im.raycastTarget = false;
        return rt;
    }

    // nişangahın sağ altında (öldürme yazısı hedefin sağ üstüne çıkıyor): küçük ad, büyük ×N, altında akan süre çizgisi
    void SeriKur(RectTransform ust, TMP_FontAsset font)
    {
        seriKok = YeniObje("Seri", ust);
        seriKok.anchorMin = seriKok.anchorMax = new Vector2(0.5f, 0.5f);
        seriKok.pivot = new Vector2(0f, 0.5f);
        seriKok.anchoredPosition = new Vector2(150f, -96f);
        seriKok.sizeDelta = new Vector2(260f, 80f);
        seriGrup = seriKok.gameObject.AddComponent<CanvasGroup>();
        seriGrup.alpha = 0f;
        seriGrup.blocksRaycasts = false;
        seriGrup.interactable = false;

        seriAd = YeniYazi("Ad", seriKok, font, 16f, Vector2.zero, new Vector2(260f, 22f));
        // ×N büyüyüp otururken Ç çengeline biniyordu: ad biraz yukarıda
        Sola(seriAd.rectTransform, new Vector2(0f, 30f));
        seriAd.alignment = TextAlignmentOptions.MidlineLeft;
        seriAd.characterSpacing = 8f;
        seriAd.color = Metin;
        seriAd.outlineWidth = 0.2f;
        seriAd.outlineColor = new Color32(0, 0, 0, 200);

        seriSayi = YeniYazi("Sayi", seriKok, font, 50f, Vector2.zero, new Vector2(260f, 52f));
        Sola(seriSayi.rectTransform, new Vector2(-2f, -6f));
        seriSayi.alignment = TextAlignmentOptions.MidlineLeft;
        seriSayi.fontStyle = FontStyles.Bold;
        seriSayi.color = kafaIsabetRengi;
        seriSayi.outlineWidth = 0.22f;
        seriSayi.outlineColor = new Color32(0, 0, 0, 210);

        RectTransform zemin = YeniObje("Sure", seriKok);
        Sola(zemin, new Vector2(0f, -34f));
        zemin.sizeDelta = new Vector2(96f, 3f);
        Image zr = zemin.gameObject.AddComponent<Image>();
        zr.color = new Color(1f, 1f, 1f, 0.18f);
        zr.raycastTarget = false;
        seriDolgu = YeniObje("Dolgu", zemin);
        seriDolgu.anchorMin = Vector2.zero;
        seriDolgu.anchorMax = Vector2.one;
        seriDolgu.pivot = new Vector2(0f, 0.5f);
        seriDolgu.offsetMin = seriDolgu.offsetMax = Vector2.zero;
        Image dr = seriDolgu.gameObject.AddComponent<Image>();
        dr.color = kafaIsabetRengi;
        dr.raycastTarget = false;
    }

    static void Sola(RectTransform rt, Vector2 konum)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = konum;
    }

    void IsaretKur(RectTransform ust)
    {
        isaret = YeniObje("IsabetIsareti", ust);
        isaret.anchorMin = isaret.anchorMax = new Vector2(0.5f, 0.5f);
        isaret.sizeDelta = Vector2.zero;
        isaretCizgileri = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform c = YeniObje("Cizgi" + i, isaret);
            c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
            c.pivot = new Vector2(0.5f, 0f);
            c.localRotation = Quaternion.Euler(0f, 0f, 45f + 90f * i);
            Image img = c.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = Color.clear;
            Outline kenar = c.gameObject.AddComponent<Outline>();
            kenar.effectColor = new Color(0f, 0f, 0f, 0.55f);
            kenar.effectDistance = new Vector2(1f, -1f);
            isaretCizgileri[i] = img;
        }
        RectTransform nokta = YeniObje("KafaNoktasi", isaret);
        nokta.anchorMin = nokta.anchorMax = new Vector2(0.5f, 0.5f);
        nokta.sizeDelta = new Vector2(5f, 5f);
        nokta.localRotation = Quaternion.Euler(0f, 0f, 45f);
        kafaNoktasi = nokta.gameObject.AddComponent<Image>();
        kafaNoktasi.raycastTarget = false;
        kafaNoktasi.color = Color.clear;
    }

    // boss can barı en üstte
    // 14.11 gece: boss barı büyüdü (900 px), dört evre (%75 / %50 / %25 çentikleri), sağda EVRE, solda yüzde, hasar izi (beyaz iz
    // yavaşça iner), evre ilerledikçe rengi koyulaşır, son evrede nabız
    RectTransform bossIz;
    TextMeshProUGUI bossEvre, bossYuzde;
    Image bossDolguResim;
    float bossOran = 1f, bossIzOran = 1f;
    int bossEvreNo;
    static readonly Color[] EvreRenkleri =
    {
        new Color(1f, 0.38f, 0.32f), new Color(1f, 0.30f, 0.24f), new Color(0.95f, 0.20f, 0.18f), new Color(0.80f, 0.08f, 0.12f),
    };

    void BossBariKur(RectTransform ust, TMP_FontAsset font)
    {
        // 17.11: eskiden 900 px sabit genişlikte ortalıydı ve sol jeneratör paneline biniyordu (panel x 40-640, sağ panel 1510-1880, referans 1920).
        // Şimdi iki panelin arasına gerilir (ekran oranına göre daralır / genişler); ad üstte, bar ortada, % ve evre barın ALTINDA
        // (dar ekranda ad ile evre yazısı yan yana sığmıyordu)
        RectTransform kok = YeniObje("BossBari", ust);
        kok.anchorMin = new Vector2(0f, 1f);
        kok.anchorMax = new Vector2(1f, 1f);
        kok.pivot = new Vector2(0.5f, 1f);
        kok.offsetMin = new Vector2(662f, -124f);
        kok.offsetMax = new Vector2(-432f, -26f);
        bossKok = kok.gameObject;

        bossYazi = YeniYazi("BossAdi", kok, font, 30f, Vector2.zero, new Vector2(0f, 38f));
        RectTransform yrt = bossYazi.rectTransform;
        yrt.anchorMin = new Vector2(0f, 1f);
        yrt.anchorMax = new Vector2(1f, 1f);
        yrt.pivot = new Vector2(0.5f, 1f);
        yrt.anchoredPosition = Vector2.zero;
        yrt.sizeDelta = new Vector2(0f, 38f);
        bossYazi.characterSpacing = 10f;
        bossYazi.color = Metin;

        bossYuzde = YeniYazi("Yuzde", kok, font, 16f, Vector2.zero, new Vector2(160f, 22f));
        RectTransform yzrt = bossYuzde.rectTransform;
        yzrt.anchorMin = yzrt.anchorMax = new Vector2(0f, 0f);
        yzrt.pivot = new Vector2(0f, 0f);
        yzrt.anchoredPosition = new Vector2(2f, 0f);
        bossYuzde.alignment = TextAlignmentOptions.MidlineLeft;
        bossYuzde.characterSpacing = 4f;
        bossYuzde.color = new Color(0.918f, 0.941f, 0.961f, 0.8f);

        bossEvre = YeniYazi("Evre", kok, font, 16f, Vector2.zero, new Vector2(320f, 22f));
        RectTransform ert = bossEvre.rectTransform;
        ert.anchorMin = ert.anchorMax = new Vector2(1f, 0f);
        ert.pivot = new Vector2(1f, 0f);
        ert.anchoredPosition = new Vector2(-2f, 0f);
        bossEvre.alignment = TextAlignmentOptions.MidlineRight;
        bossEvre.characterSpacing = 4f;
        bossEvre.enableAutoSizing = true;
        bossEvre.fontSizeMax = 16f; bossEvre.fontSizeMin = 11f;
        bossEvre.color = new Color(0.918f, 0.941f, 0.961f, 0.8f);

        // 24.11 evre çentiğinde sersemlik: barın sağ altında geri sayım (evre yazısının yerini o süre alır; ortada altına gelen duyuru
        // kartının etiketine değiyordu)
        bossSersem = YeniYazi("Sersem", kok, font, 20f, Vector2.zero, new Vector2(420f, 26f));
        RectTransform srt = bossSersem.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(1f, 0f);
        srt.anchoredPosition = new Vector2(-2f, -3f);
        bossSersem.alignment = TextAlignmentOptions.MidlineRight;
        bossSersem.enableAutoSizing = true;
        bossSersem.fontSizeMax = 20f; bossSersem.fontSizeMin = 13f;
        bossSersem.characterSpacing = 6f;
        bossSersem.fontStyle = FontStyles.Bold;
        bossSersem.outlineWidth = 0.2f;
        bossSersem.outlineColor = new Color32(0, 0, 0, 210);
        bossSersem.color = SersemRengi;
        bossSersem.gameObject.SetActive(false);

        RectTransform cerceve = YeniObje("Cerceve", kok);
        cerceve.anchorMin = new Vector2(0f, 1f);
        cerceve.anchorMax = new Vector2(1f, 1f);
        cerceve.pivot = new Vector2(0.5f, 1f);
        cerceve.sizeDelta = new Vector2(0f, 26f);
        cerceve.anchoredPosition = new Vector2(0f, -42f);
        Image cerceveResim = cerceve.gameObject.AddComponent<Image>();
        cerceveResim.color = new Color(1f, 1f, 1f, 0.22f);
        cerceveResim.raycastTarget = false;
        bossCerceveResim = cerceveResim;
        // sersemlik süresi: barın hemen altında ortadan kısalan amber çizgi
        bossSersemCizgi = YeniObje("SersemCizgi", cerceve);
        bossSersemCizgi.anchorMin = new Vector2(0f, 0f);
        bossSersemCizgi.anchorMax = new Vector2(1f, 0f);
        bossSersemCizgi.pivot = new Vector2(0.5f, 1f);
        bossSersemCizgi.sizeDelta = new Vector2(0f, 4f);
        bossSersemCizgi.anchoredPosition = new Vector2(0f, -3f);
        var sci = bossSersemCizgi.gameObject.AddComponent<Image>();
        sci.color = SersemRengi;
        sci.raycastTarget = false;
        bossSersemCizgi.gameObject.SetActive(false);

        RectTransform zemin = YeniObje("Zemin", cerceve);
        zemin.anchorMin = Vector2.zero;
        zemin.anchorMax = Vector2.one;
        zemin.offsetMin = new Vector2(1f, 1f);
        zemin.offsetMax = new Vector2(-1f, -1f);
        Image zeminResim = zemin.gameObject.AddComponent<Image>();
        zeminResim.color = new Color(0.04f, 0.06f, 0.08f, 0.9f);
        zeminResim.raycastTarget = false;

        // hasar izi: dolgunun altında beyaz, hedefe yavaş iner
        bossIz = YeniObje("Iz", zemin);
        bossIz.anchorMin = new Vector2(0f, 0f);
        bossIz.anchorMax = new Vector2(1f, 1f);
        bossIz.pivot = new Vector2(0f, 0.5f);
        bossIz.offsetMin = new Vector2(3f, 3f);
        bossIz.offsetMax = new Vector2(-3f, -3f);
        Image izResim = bossIz.gameObject.AddComponent<Image>();
        izResim.color = new Color(1f, 0.92f, 0.85f, 0.75f);
        izResim.raycastTarget = false;

        bossDolgu = YeniObje("Dolgu", zemin);
        bossDolgu.anchorMin = new Vector2(0f, 0f);
        bossDolgu.anchorMax = new Vector2(1f, 1f);
        bossDolgu.pivot = new Vector2(0f, 0.5f);
        bossDolgu.offsetMin = new Vector2(3f, 3f);
        bossDolgu.offsetMax = new Vector2(-3f, -3f);
        bossDolguResim = bossDolgu.gameObject.AddComponent<Image>();
        bossDolguResim.color = EvreRenkleri[0];
        bossDolguResim.raycastTarget = false;

        // %75 / %50 / %25: evre çentikleri
        foreach (float x in new[] { 0.75f, 0.5f, 0.25f })
        {
            RectTransform centik = YeniObje("Centik", zemin);
            centik.anchorMin = new Vector2(x, 0f);
            centik.anchorMax = new Vector2(x, 1f);
            centik.sizeDelta = new Vector2(3f, 8f);
            Image cr = centik.gameObject.AddComponent<Image>();
            cr.color = new Color(0.04f, 0.06f, 0.08f, 0.9f);
            cr.raycastTarget = false;
        }

        bossKok.SetActive(false);
    }

    // 24.11 boss sersemliği: kalan > 0 iken "SERSEMLEDİ · 2.4 sn" + kısalan çizgi, çerçeve amber nabız; 0 = kapalı (BossSersemleme)
    TextMeshProUGUI bossSersem;
    RectTransform bossSersemCizgi;
    Image bossCerceveResim;
    static readonly Color SersemRengi = new Color(1f, 0.69f, 0.12f);
    public void BossSersem(float kalan, float toplam)
    {
        if (bossSersem == null) return;
        bool acik = kalan > 0.01f && bossBariAcik;
        if (bossSersem.gameObject.activeSelf != acik) bossSersem.gameObject.SetActive(acik);
        if (bossSersemCizgi != null && bossSersemCizgi.gameObject.activeSelf != acik) bossSersemCizgi.gameObject.SetActive(acik);
        if (bossEvre != null) bossEvre.enabled = !acik;
        if (bossCerceveResim != null) bossCerceveResim.color = acik ? Color.Lerp(new Color(1f, 1f, 1f, 0.22f), new Color(SersemRengi.r, SersemRengi.g, SersemRengi.b, 0.75f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f)) : new Color(1f, 1f, 1f, 0.22f);
        if (!acik) return;
        string m = Dil.F("SERSEMLEDİ  ·  {0:0.0} sn", kalan);
        if (bossSersem.text != m) bossSersem.text = m;
        bossSersem.color = Color.Lerp(SersemRengi, Color.white, 0.25f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f));
        float u = Mathf.Clamp01(kalan / Mathf.Max(0.01f, toplam));
        bossSersemCizgi.anchorMin = new Vector2(0.5f - 0.5f * u, 0f);
        bossSersemCizgi.anchorMax = new Vector2(0.5f + 0.5f * u, 0f);
    }

    // evre: 0 tam, 1 yaralı, 2 öfke, 3 son güç (BossZombi)
    public void BossEvre(int evre)
    {
        bossEvreNo = Mathf.Clamp(evre, 0, 3);
        if (bossEvre != null) bossEvre.text = Dil.F("EVRE {0} / 4", bossEvreNo + 1) + (bossEvreNo == 1 ? "  ·  " + Dil.T("YARALI") : bossEvreNo == 2 ? "  ·  " + Dil.T("ÖFKE") : bossEvreNo == 3 ? "  ·  " + Dil.T("SON GÜÇ") : "");
        if (bossDolguResim != null) bossDolguResim.color = EvreRenkleri[bossEvreNo];
    }

    // hasar izi yavaşça iner, son evrede nabız
    void BossIzGuncelle(float dt)
    {
        if (bossIz == null || !bossBariAcik) return;
        if (bossIzOran > bossOran) bossIzOran = Mathf.Max(bossOran, bossIzOran - dt * Mathf.Max(0.08f, (bossIzOran - bossOran) * 2.2f));
        else bossIzOran = bossOran;
        Vector2 ust = bossIz.anchorMax;
        ust.x = Mathf.Clamp01(bossIzOran);
        bossIz.anchorMax = ust;
        if (bossDolguResim != null && bossEvreNo >= 3)
        {
            Color c = EvreRenkleri[3];
            float n = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            bossDolguResim.color = Color.Lerp(c, new Color(1f, 0.45f, 0.35f), n * 0.5f);
        }
    }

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
                float uzaklik = Mathf.Sqrt(dx * dx + dy * dy);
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
        bossIzOran = 1f;
        BossEvre(0);
        BossCanGuncelle(1f);
        bossBariAcik = true;
        bossKok.SetActive(!GameManager.isGamePaused);
    }

    bool bossBariAcik;

    public void BossCanGuncelle(float oran)
    {
        if (bossDolgu == null) return;
        bossOran = Mathf.Clamp01(oran);
        Vector2 ust = bossDolgu.anchorMax;
        ust.x = bossOran;
        bossDolgu.anchorMax = ust;
        if (bossYuzde != null) bossYuzde.text = Dil.F("%{0}", Mathf.CeilToInt(bossOran * 100f));
    }

    public void BossBariGizle()
    {
        bossBariAcik = false;
        if (bossKok != null) bossKok.SetActive(false);
    }

    void OnEnable()
    {
        SilahTemel.Vuruldu += Isabet;
    }

    void OnDisable()
    {
        SilahTemel.Vuruldu -= Isabet;
    }

    void OnDestroy()
    {
        if (etkin == this) etkin = null;
    }

    // saçmada aynı karede birkaç isabet: en güçlüsü (öldürme > kafa > gövde) kalıyor
    void Isabet(SilahTemel silah, Dusman dusman, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        // dokunulmaza kafadan girse de hasar yok: gri kalsın, çın çalmasın
        if (bagisik) kafa = false;
        float agirlik = silah != null && silah.Vurus != null ? silah.Vurus.isaretAgirligi : 0.3f;
        int oncelik = oldu ? 3 : kafa ? 2 : bagisik ? 0 : 1;
        bool ayniKare = isaretKaresi == Time.frameCount;
        if (!ayniKare || oncelik >= isaretOnceligi)
        {
            isaretRengi = oldu ? oldurmeRengi : kafa ? kafaIsabetRengi : bagisik ? bagisikRengi : normalIsabetRengi;
            isaretOldurme = oldu;
            isaretKafa = kafa;
            isaretOnceligi = oncelik;
            if (!ayniKare) isaret.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-6f, 6f));
        }
        isaretAgirligi = ayniKare ? Mathf.Max(isaretAgirligi, agirlik) : agirlik;
        isaretSuresi = 0.22f + 0.2f * isaretAgirligi + (isaretOldurme ? 0.15f : 0f);
        isaretZamani = Time.unscaledTime;
        isaretKaresi = Time.frameCount;
        VurusSesi(oncelik, kafa, agirlik);
        if (oldu && dusman != null) SilahlaOldurme(dusman, kafa, mesafe, silah is Balta);
    }

    void VurusSesi(int oncelik, bool kafa, float agirlik)
    {
        if (!vurusSesleri) return;
        if (sesKaresi == Time.frameCount && oncelik <= sesOnceligi) return;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k == null) return;
        bool hafif = agirlik < 0.4f;
        // keleşte her mermide tık ve çın olmasın: kısık ve seyrek
        if (hafif && oncelik == 1 && Time.unscaledTime - sonTik < 0.18f) return;
        if (hafif && oncelik == 2 && Time.unscaledTime - sonKafa < 0.25f) return;
        sesKaresi = Time.frameCount;
        sesOnceligi = oncelik;
        if (kafa)
        {
            kafaSerisi = Time.unscaledTime - sonKafa < 1.5f ? kafaSerisi + 1 : 0;
            sonKafa = Time.unscaledTime;
        }
        else if (oncelik >= 1) kafaSerisi = 0;

        if (oncelik == 0)
        {
            // dokunulmaz (çığlık atan): boğuk tok
            AudioSource b = SesCalar.Cal2B(k.vurusTik, tikSesi * 0.8f, true);
            if (b != null) b.pitch = 0.55f;
            return;
        }
        float tikSes = tikSesi * (hafif ? 0.55f : 1f);
        AudioSource tik = SesCalar.Cal2B(k.vurusTik, oncelik == 3 ? tikSes * 0.8f : tikSes, true);
        if (tik != null) tik.pitch = Random.Range(0.97f, 1.03f);
        sonTik = Time.unscaledTime;
        if (kafa)
        {
            AudioSource cin = SesCalar.Cal2B(k.vurusKafa, kafaSesi * (hafif ? 0.6f : 1f), true);
            if (cin != null) cin.pitch = Mathf.Min(1.26f, 1f + 0.06f * kafaSerisi);
        }
        if (oncelik == 3)
        {
            bekleyenKlip = k.vurusOldurme;
            bekleyenSes = oldurmeSesi;
            bekleyenPerde = Random.Range(0.97f, 1.03f);
            bekleyenZaman = Time.unscaledTime + (hafif ? 0f : 0.06f);
        }
    }

    // tek mermiyle iki zombi (delip geçen sniper, saçma) aynı karede: ikincisi ÇİFTE yazar
    void SilahlaOldurme(Dusman d, bool kafa, float mesafe, bool balta = false)
    {
        karedeOlen = oldurmeKaresi == Time.frameCount ? karedeOlen + 1 : 1;
        oldurmeKaresi = Time.frameCount;
        // baltada metre yazmanın anlamı yok
        string metin = balta ? "<size=120%><b>" + Dil.T("BALTA") + "</b></size>" : "<size=135%><b>" + Mathf.RoundToInt(mesafe) + "</b></size><size=70%> m</size>";
        if (kafa) metin += "   <b>" + Dil.T("KAFADAN") + "</b>";
        if (karedeOlen == 2) metin += "   " + Dil.T("ÇİFTE");
        else if (karedeOlen == 3) metin += "   " + Dil.T("ÜÇLÜ");
        else if (karedeOlen > 3) metin += "   ×" + karedeOlen;
        if (mesafe >= 60f) metin = "<size=70%>" + Dil.T("UZAK ATIŞ") + "</size>   " + metin;
        Color renk = karedeOlen >= 2 ? oldurmeRengi : kafa ? kafaIsabetRengi : Metin;
        Vector3 tepe = d.KafaUstu;
        EtiketGoster(tepe, metin, renk);
        if (kafa) HalkaGoster(tepe - Vector3.up * 0.3f);
        SeriArttir(1);
    }

    // bomba / varil: patlamanın yerinde tek yazı, seriye hepsi sayılır
    public static void PatlamaOldurmesi(Vector3 nokta, int olen, string ad)
    {
        if (etkin == null || olen <= 0) return;
        // ateş topunun üstünde okunsun
        etkin.EtiketGoster(nokta + Vector3.up * 2.4f, "<b>" + ad + "</b>" + (olen >= 2 ? "  <size=135%><b>×" + olen + "</b></size>" : ""), etkin.kafaIsabetRengi);
        etkin.SeriArttir(olen);
    }

    // dünyadaki bir noktanın üstünde kısa yazı (bombacının "PİM ÇEKİLDİ"si)
    public static void DunyaYazisi(Vector3 dunya, string metin, Color renk)
    {
        if (etkin != null) etkin.EtiketGoster(dunya, metin, renk);
    }

    void EtiketGoster(Vector3 dunya, string metin, Color renk)
    {
        // boşta olan yoksa en eskisi
        Etiket e = etiketler[0];
        foreach (Etiket x in etiketler)
        {
            if (!x.acik) { e = x; break; }
            if (x.bas < e.bas) e = x;
        }
        e.acik = true;
        e.bas = Time.unscaledTime;
        e.dunya = dunya;
        e.renk = renk;
        e.yazi.text = metin;
        e.yazi.color = renk;
        e.kok.gameObject.SetActive(true);
        e.yazi.ForceMeshUpdate();
        e.genislik = Mathf.Max(40f, e.yazi.preferredWidth);
        e.cizgiResim.color = renk;
        // sağa sığmıyorsa (büyümenin tepesiyle) hedefin soluna, sağa hizalı kurulur: büyüme ekranın içine doğru olur; ömrü boyunca yanı değişmez
        e.solda = false;
        if (Ekranda(dunya, out Vector2 yer))
        {
            float yari = etiketKatmani.rect.width * 0.5f - EtiketKenarPayi, w = (e.genislik + 2f) * EtiketPopTepe;
            float sagBos = yari - (yer.x + 26f), solBos = (yer.x - 26f) + yari;
            e.solda = sagBos < w && solBos > sagBos;
        }
        Vector2 yon = e.solda ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
        e.kok.pivot = yon;
        e.yazi.rectTransform.anchorMin = e.yazi.rectTransform.anchorMax = yon;
        e.yazi.rectTransform.pivot = yon;
        e.yazi.alignment = e.solda ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
        e.cizgi.anchorMin = e.cizgi.anchorMax = yon;
        e.cizgi.pivot = yon;
        e.cizgi.anchoredPosition = new Vector2(e.solda ? -2f : 2f, -17f);
        EtiketYerlestir(e, 0f);
    }

    void HalkaGoster(Vector3 dunya)
    {
        Halka h = halkalar[0];
        foreach (Halka x in halkalar)
        {
            if (!x.acik) { h = x; break; }
            if (x.bas < h.bas) h = x;
        }
        h.acik = true;
        h.bas = Time.unscaledTime;
        h.dunya = dunya;
        h.rt.gameObject.SetActive(true);
    }

    // dünyadaki noktanın tuvaldeki yeri; kameranın arkasındaysa false
    bool Ekranda(Vector3 dunya, out Vector2 yerel)
    {
        yerel = Vector2.zero;
        Camera kam = GameManager.Instance != null && GameManager.Instance.benimCam != null ? GameManager.Instance.benimCam : Camera.main;
        if (kam == null) return false;
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        if (ekran.z <= 0.1f) return false;
        Camera uiKam = kokCanvas != null && kokCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? kokCanvas.worldCamera : null;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(etiketKatmani, ekran, uiKam, out yerel);
    }

    // zombinin sağ üstüne çarparak iner (beyaz parlar, rengine döner), altından çizgi uzar, yavaşça yükselip söner
    void EtiketYerlestir(Etiket e, float gecen)
    {
        bool gorunur = Ekranda(e.dunya, out Vector2 yerel) && !GameManager.isGamePaused;
        e.yazi.enabled = gorunur;
        e.cizgiResim.enabled = gorunur;
        if (!gorunur) return;
        float yukselme = 44f * (1f - Mathf.Pow(1f - Mathf.Clamp01(gecen / EtiketOmru), 2f));
        float u = Mathf.Clamp01(gecen / 0.16f);
        float pop = 1f + 1.3f * Mathf.Pow(1f - u, 2.2f) - 0.1f * Mathf.Sin(u * Mathf.PI);
        Vector2 konum = yerel + new Vector2(e.solda ? -26f : 26f, 20f + yukselme);
        // üst banda çıkan etiket (boss sersemi) boss adının / üst panellerin üstüne biniyordu: üst kenarı tavanın altında kalsın
        float tavan = etiketKatmani.rect.height * 0.5f - EtiketTavani - 28f * pop;
        if (konum.y > tavan) konum.y = tavan;
        // 09.12: yatayda tuvalin içinde kalsın (alt çizgi dahil, kenardan 16 birim pay)
        float yari = etiketKatmani.rect.width * 0.5f - EtiketKenarPayi, harf = EtiketHarfPayi * pop, gen = (e.genislik + 2f) * pop + harf;
        konum.x = e.solda ? Mathf.Clamp(konum.x, -yari + gen, Mathf.Max(-yari + gen, yari - harf)) : Mathf.Clamp(konum.x, -yari + harf, Mathf.Max(-yari + harf, yari - gen));
        e.kok.anchoredPosition = konum;
        e.kok.localScale = new Vector3(pop, pop, 1f);
        float alfa = Mathf.Clamp01((EtiketOmru - gecen) / 0.35f);
        Color c = Color.Lerp(Color.white, e.renk, Mathf.Clamp01((gecen - 0.06f) / 0.16f));
        c.a = alfa;
        e.yazi.color = c;
        float cizgi = Mathf.Clamp01((gecen - 0.05f) / 0.22f);
        cizgi = 1f - (1f - cizgi) * (1f - cizgi);
        e.cizgi.sizeDelta = new Vector2(e.genislik * cizgi, 3f);
        Color cc = e.renk;
        cc.a = alfa * 0.9f;
        e.cizgiResim.color = cc;
    }

    void EtiketleriGuncelle()
    {
        foreach (Etiket e in etiketler)
        {
            if (e == null || !e.acik) continue;
            float gecen = Time.unscaledTime - e.bas;
            if (gecen >= EtiketOmru)
            {
                e.acik = false;
                e.kok.gameObject.SetActive(false);
                continue;
            }
            EtiketYerlestir(e, gecen);
        }
        foreach (Halka h in halkalar)
        {
            if (h == null || !h.acik) continue;
            float gecen = Time.unscaledTime - h.bas;
            if (gecen >= HalkaOmru) { h.acik = false; h.rt.gameObject.SetActive(false); continue; }
            Vector2 yerel = Vector2.zero;
            bool gorunur = !GameManager.isGamePaused && Ekranda(h.dunya, out yerel);
            h.resim.enabled = gorunur;
            if (!gorunur) continue;
            float u = gecen / HalkaOmru;
            h.rt.anchoredPosition = yerel;
            float boy = Mathf.Lerp(18f, 96f, 1f - (1f - u) * (1f - u));
            h.rt.sizeDelta = new Vector2(boy, boy);
            Color c = kafaIsabetRengi;
            c.a = (1f - u) * 0.9f;
            h.resim.color = c;
        }
    }

    // alt ortada kısa ipucu (tuş + açıklama): her biri ilk birkaç oyunda, oturumda bir kez
    RectTransform ipucuKok;
    CanvasGroup ipucuGrup;
    TextMeshProUGUI ipucuYazi;
    float ipucuBas = -10f, ipucuSure;
    static readonly System.Collections.Generic.HashSet<string> gosterilenIpuclari = new System.Collections.Generic.HashSet<string>();
    // şeritteki sayaçlı ipucu (bildirimde null) ve sırada bekleyen tek ipucu: şerit doluyken gelen, öndekini silip kendi hakkını da yakıyordu
    class Ipucu { public string anahtar, tus, metin; public int azami; public float sure; }
    Ipucu seritIpucu, bekleyenIpucu;

    void IpucuKur(RectTransform ust, TMP_FontAsset font)
    {
        ipucuKok = YeniObje("Ipucu", ust);
        ipucuKok.anchorMin = ipucuKok.anchorMax = new Vector2(0.5f, 0f);
        ipucuKok.pivot = new Vector2(0.5f, 0f);
        ipucuKok.anchoredPosition = new Vector2(0f, 128f);
        ipucuKok.sizeDelta = new Vector2(1100f, 46f);
        ipucuGrup = ipucuKok.gameObject.AddComponent<CanvasGroup>();
        ipucuGrup.alpha = 0f;
        ipucuGrup.blocksRaycasts = false;
        ipucuGrup.interactable = false;
        Image z = ipucuKok.gameObject.AddComponent<Image>();
        z.sprite = SeritSprite();
        z.color = new Color(0f, 0f, 0f, 0.62f);
        z.raycastTarget = false;
        ipucuYazi = YeniYazi("Yazi", ipucuKok, font, 21f, Vector2.zero, new Vector2(1100f, 46f));
        ipucuYazi.enableWordWrapping = false;
        ipucuYazi.characterSpacing = 3f;
        ipucuYazi.color = Metin;
        ipucuYazi.outlineWidth = 0.18f;
        ipucuYazi.outlineColor = new Color32(0, 0, 0, 200);
    }

    // anahtar: PlayerPrefs sayacı ("Ipucu_" + anahtar), azami: kaç oyunda gösterilsin
    public static void IpucuGoster(string anahtar, string tus, string metin, int azami, float sure = 5f)
    {
        if (etkin == null || etkin.ipucuYazi == null || gosterilenIpuclari.Contains(anahtar)) return;
        if (etkin.bekleyenIpucu != null && etkin.bekleyenIpucu.anahtar == anahtar) return;
        string k = "Ipucu_" + anahtar;
        int n = PlayerPrefs.GetInt(k, 0);
        if (n >= azami) return;
        // şerit doluysa (ipucu ya da bildirim) sırada bekler; sayaç ancak ekrana çıkınca harcanır
        if (Time.unscaledTime - etkin.ipucuBas < etkin.ipucuSure)
        {
            if (etkin.bekleyenIpucu == null) etkin.bekleyenIpucu = new Ipucu { anahtar = anahtar, tus = tus, metin = metin, azami = azami, sure = sure };
            return;
        }
        gosterilenIpuclari.Add(anahtar);
        PlayerPrefs.SetInt(k, n + 1);
        etkin.seritIpucu = new Ipucu { anahtar = anahtar, tus = tus, metin = metin, azami = azami, sure = sure };
        etkin.dengeliYaz = anahtar.StartsWith("Kontroller");
        etkin.IpucuYaz((string.IsNullOrEmpty(tus) ? "" : "<color=#FFAF1F><b>" + tus + "</b></color>    ") + metin);
        etkin.dengeliYaz = false;
        etkin.ipucuBas = Time.unscaledTime;
        etkin.ipucuSure = sure;
    }

    // sayaçsız kısa bildirim (ekran görüntüsü vb.)
    public static void Bildir(string tus, string metin, float sure = 2.5f)
    {
        if (etkin == null || etkin.ipucuYazi == null) return;
        etkin.IpucuKesildi();
        etkin.IpucuYaz("<color=#FFAF1F><b>" + tus + "</b></color>    " + metin);
        etkin.ipucuBas = Time.unscaledTime;
        etkin.ipucuSure = sure;
    }

    // uzun ipucu (özellikle İngilizce) sağdaki silah paneline biniyordu: kutu en çok 980 px ya da tuval - 900, sığmayan iki satıra kayar
    void IpucuYaz(string metin)
    {
        float tuval = 1920f;
        if (kokCanvas != null && kokCanvas.rootCanvas.transform is RectTransform kt && kt.rect.width > 1f) tuval = kt.rect.width;
        float azami = Mathf.Max(420f, Mathf.Min(980f, tuval - 900f));
        RectTransform yrt = ipucuYazi.rectTransform;
        ipucuYazi.enableWordWrapping = false;
        yrt.sizeDelta = new Vector2(1100f, 46f);
        ipucuYazi.text = metin;
        ipucuYazi.ForceMeshUpdate();
        float gen = ipucuYazi.preferredWidth;
        if (gen + 140f <= azami)
        {
            ipucuKok.sizeDelta = new Vector2(Mathf.Max(420f, gen + 140f), 46f);
            return;
        }
        float ic = azami - 140f;
        // 09.12 tuş satırı kendiliğinden kayınca son çift ("T bomba") alt satırda yalnız kalıyordu: ayraçtan iki dengeli satıra bölünür
        if (dengeliYaz && IkiSatiraBol(metin, ic, out string iki, out float genis))
        {
            ipucuYazi.text = iki;
            yrt.sizeDelta = new Vector2(ic, 46f);
            ipucuYazi.ForceMeshUpdate();
            float boy2 = Mathf.Max(46f, ipucuYazi.preferredHeight + 18f);
            yrt.sizeDelta = new Vector2(ic, boy2);
            ipucuKok.sizeDelta = new Vector2(Mathf.Clamp(genis + 140f, 420f, azami), boy2);
            return;
        }
        ipucuYazi.enableWordWrapping = true;
        yrt.sizeDelta = new Vector2(ic, 46f);
        ipucuYazi.ForceMeshUpdate();
        float boy = Mathf.Max(46f, ipucuYazi.preferredHeight + 18f);
        yrt.sizeDelta = new Vector2(ic, boy);
        ipucuKok.sizeDelta = new Vector2(azami, boy);
    }

    // tuş satırı ipuçları (Kontroller) dengeli bölünür; test de açıp kapatır
    bool dengeliYaz;
    const string IpucuAyraci = "  ·  ";

    // iki satır en dar hangi ayraçtan olur; iki yarı da kutuya sığmıyorsa bölünmez (eski kayma)
    bool IkiSatiraBol(string metin, float ic, out string iki, out float genis)
    {
        iki = null; genis = 0f;
        float enIyi = float.MaxValue; int yer = -1;
        for (int i = metin.IndexOf(IpucuAyraci); i > 0; i = metin.IndexOf(IpucuAyraci, i + 1))
        {
            float m = Mathf.Max(ipucuYazi.GetPreferredValues(metin.Substring(0, i)).x, ipucuYazi.GetPreferredValues(metin.Substring(i + IpucuAyraci.Length)).x);
            if (m <= ic && m < enIyi) { enIyi = m; yer = i; }
        }
        if (yer < 0) return false;
        iki = metin.Substring(0, yer) + "\n" + metin.Substring(yer + IpucuAyraci.Length);
        genis = enIyi;
        return true;
    }

    // jeneratör desteği çipi iki-üç satırlık ipucunun altında kalıyordu: çip bu kenarın üstüne çıkar (giriş kayması çipi titretmesin diye sabit 128)
    public static float IpucuUstKenar => etkin != null && etkin.ipucuGrup != null && etkin.ipucuGrup.alpha > 0.01f ? 128f + etkin.ipucuKok.sizeDelta.y : 0f;

    // görev kartının uzun başlığı (İngilizce, 16:10 / 5:4) sağ üstteki yıldız hedeflerine biniyordu: kart açıkken o panel gizlenir
    public static bool DuyuruKartiAcik => etkin != null && etkin.kart != null && etkin.kart.Acik && !etkin.kart.Gizli;

    // bildirim hemen çıkar; yarısına gelmemiş bir ipucunun üstüne yazdıysa o ipucunun hakkı geri verilir, yuva boşsa bildirimden sonra yeniden çıkar
    void IpucuKesildi()
    {
        Ipucu i = seritIpucu;
        seritIpucu = null;
        if (i == null || Time.unscaledTime - ipucuBas >= i.sure * 0.5f) return;
        gosterilenIpuclari.Remove(i.anahtar);
        string k = "Ipucu_" + i.anahtar;
        PlayerPrefs.SetInt(k, Mathf.Max(0, PlayerPrefs.GetInt(k, 0) - 1));
        if (bekleyenIpucu == null) bekleyenIpucu = i;
    }

    void IpucuGuncelle()
    {
        if (ipucuGrup == null) return;
        float t = Time.unscaledTime - ipucuBas;
        // şerit boşaldı: sırada bekleyen ipucu çıkar
        if (t >= ipucuSure && bekleyenIpucu != null && !GameManager.isGamePaused)
        {
            Ipucu b = bekleyenIpucu;
            bekleyenIpucu = null;
            IpucuGoster(b.anahtar, b.tus, b.metin, b.azami, b.sure);
            t = Time.unscaledTime - ipucuBas;
        }
        if (t >= ipucuSure || GameManager.isGamePaused)
        {
            ipucuGrup.alpha = 0f;
            // duraklatmada süre işlemesin
            if (GameManager.isGamePaused && t < ipucuSure) ipucuBas += Time.unscaledDeltaTime;
            return;
        }
        ipucuGrup.alpha = Mathf.Min(Mathf.Clamp01(t / 0.25f), Mathf.Clamp01((ipucuSure - t) / 0.5f));
        ipucuKok.anchoredPosition = new Vector2(0f, 128f - 12f * (1f - Mathf.Clamp01(t / 0.25f)));
    }

    // yankı protokolü: mavi kenar nabzı, zombinin üstünde YANKI yazısı, ortada REZONANS vurgusu
    public void YankiFlas(float guc = 1f) => yankiFlasAlfa = Mathf.Max(yankiFlasAlfa, guc);

    public void YankiEtiket(Vector3 dunya, string metin, Color renk) => EtiketGoster(dunya, metin, renk);

    public void YankiVurgu(string ad, string alt)
    {
        if (vurguSlam == null) return;
        VurguRenk(YankiHarf, YankiHarf, new Color(0.55f, 0.78f, 0.86f));
        vurguOmru = 2.2f;
        // uzun cümle ×N gibi 1.5 kat zıplarsa kenardan taşar
        vurguPop = 0.12f;
        vurguBas = Time.unscaledTime;
        vurguSlam.Oynat(ad);
        vurguSayi.text = alt;
        vurguGrup.alpha = 1f;
        TextMeshProUGUI y = vurguSlam.GetComponent<TextMeshProUGUI>();
        y.ForceMeshUpdate();
        vurguGenislik = y.preferredWidth;
        VurguGuncelle();
    }

    void VurguRenk(Color32 ust, Color32 alt, Color serit)
    {
        vurguSlam.ust = ust;
        vurguSlam.alt = alt;
        vurguSol.GetComponent<Image>().color = serit;
        vurguSag.GetComponent<Image>().color = serit;
    }

    void VurguGoster(string ad, int sayi, int basamak)
    {
        VurguRenk(Kemik, Kemik, kafaIsabetRengi);
        vurguOmru = 1.25f;
        vurguPop = 0.5f;
        vurguBas = Time.unscaledTime;
        vurguSlam.Oynat(ad);
        vurguSayi.text = "×" + sayi;
        vurguGrup.alpha = 1f;
        TextMeshProUGUI y = vurguSlam.GetComponent<TextMeshProUGUI>();
        y.ForceMeshUpdate();
        vurguGenislik = y.preferredWidth;
        VurguGuncelle();
        if (!vurusSesleri) return;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k == null) return;
        AudioSource s = SesCalar.Cal2B(k.seriBasamak != null ? k.seriBasamak : k.vurusKafa, k.seriBasamak != null ? 0.55f : kafaSesi * 0.8f, true);
        if (s != null) s.pitch = 0.94f + 0.06f * basamak;
    }

    // şeritler iki yandan yazıya kayar, ×N zıplar, sonunda hepsi söner
    void VurguGuncelle()
    {
        if (vurguGrup == null || vurguBas < 0f) return;
        float t = Time.unscaledTime - vurguBas;
        if (t >= vurguOmru || GameManager.isGamePaused)
        {
            vurguGrup.alpha = 0f;
            if (t >= vurguOmru) vurguBas = -10f;
            return;
        }
        vurguGrup.alpha = Mathf.Min(Mathf.Clamp01(t / 0.08f), Mathf.Clamp01((vurguOmru - t) / 0.25f));
        float u = Mathf.Clamp01(t / 0.32f);
        u = 1f - (1f - u) * (1f - u) * (1f - u);
        float x = Mathf.Lerp(vurguGenislik * 0.5f + 260f, vurguGenislik * 0.5f + 42f, u);
        vurguSol.anchoredPosition = new Vector2(-x, 12f);
        vurguSag.anchoredPosition = new Vector2(x, 12f);
        float pop = 1f + vurguPop * Mathf.Pow(1f - Mathf.Clamp01((t - 0.2f) / 0.18f), 2f);
        vurguSayi.rectTransform.localScale = t < 0.2f ? Vector3.zero : new Vector3(pop, pop, 1f);
        vurguSlam.alfa = 1f;
    }

    // 24.11 akşam: dalga hedefleri (SERİ ×N) dinler
    public static event System.Action<int> SeriDegisti;

    void SeriArttir(int n)
    {
        int onceki = seri;
        seri += n;
        // oyun saati: duraklatmada kendiliğinden durur
        seriBitis = Time.time + SeriPenceresi;
        seriSonme = -1f;
        SeriDegisti?.Invoke(seri);
        if (seri < 2) return;
        // yeni basamağa çıkınca büyüyüp oturur, tiz bir çın
        string ad = "SERİ";
        int basamak = -1;
        for (int i = 0; i < SeriAdlari.Length; i++)
            if (seri >= SeriAdlari[i].adet) { ad = SeriAdlari[i].ad; basamak = i; }
        bool yeniBasamak = basamak >= 0 && onceki < SeriAdlari[basamak].adet;
        ad = Dil.T(ad);
        seriAd.text = ad;
        seriSayi.text = "×" + seri;
        seriVurus = Time.time;
        if (yeniBasamak) VurguGoster(ad, seri, basamak);
    }

    // oyun biterken açık seri de sayılsın
    public void SeriyiBitir()
    {
        if (seri >= 2) GameManager.SeriBitti(seri);
        seri = 0;
        seriBitis = -1f;
        if (seriGrup != null) seriGrup.alpha = 0f;
    }

    void SeriGuncelle()
    {
        if (seriGrup == null) return;
        float simdi = Time.time;
        if (GameManager.isGamePaused)
        {
            seriGrup.alpha = 0f;
            return;
        }
        if (seriBitis > 0f && simdi >= seriBitis)
        {
            if (seri >= 2) GameManager.SeriBitti(seri);
            seri = 0;
            seriBitis = -1f;
            seriSonme = simdi;
        }
        if (seri >= 2)
        {
            seriGrup.alpha = 1f;
            float kalan = Mathf.Clamp01((seriBitis - simdi) / SeriPenceresi);
            Vector2 ust = seriDolgu.anchorMax;
            ust.x = kalan;
            seriDolgu.anchorMax = ust;
            float pop = 1f + 0.35f * (1f - Mathf.Clamp01((simdi - seriVurus) / 0.15f));
            seriSayi.rectTransform.localScale = new Vector3(pop, pop, 1f);
        }
        else seriGrup.alpha = seriSonme > 0f ? Mathf.Clamp01(1f - (simdi - seriSonme) / 0.4f) : 0f;
    }

    void IsaretGuncelle()
    {
        if (bekleyenZaman > 0f && Time.unscaledTime >= bekleyenZaman)
        {
            AudioSource tok = SesCalar.Cal2B(bekleyenKlip, bekleyenSes, true);
            if (tok != null) tok.pitch = bekleyenPerde;
            bekleyenZaman = -1f;
        }

        float gecen = Time.unscaledTime - isaretZamani;
        // duraklatma menüsünün üstünde kalmasın
        if (gecen >= isaretSuresi || GameManager.isGamePaused)
        {
            if (isaretGorunur)
            {
                foreach (Image c in isaretCizgileri) c.color = Color.clear;
                kafaNoktasi.color = Color.clear;
                isaretGorunur = false;
            }
            return;
        }
        isaretGorunur = true;
        float w = isaretAgirligi;
        // ilk 70 ms dışarıdan içeri oturuyor; öldürünce yavaşça açılıyor
        float pop = 1f - Mathf.Clamp01(gecen / 0.07f);
        float acilma = isaretOldurme ? 10f * Mathf.Clamp01(gecen / isaretSuresi) : 0f;
        float bosluk = 9f + 5f * w + 7f * pop * (0.6f + w) + acilma;
        float boy = (9f + 9f * w) * (isaretOldurme ? 1.35f : 1f);
        float kalinlik = 2f + 1.5f * w + (isaretOldurme ? 1f : 0f);
        float alfa = gecen < 0.06f ? 1f : 1f - (gecen - 0.06f) / Mathf.Max(0.01f, isaretSuresi - 0.06f);
        Color renk = isaretRengi;
        renk.a = alfa;
        for (int i = 0; i < 4; i++)
        {
            float a = (45f + 90f * i) * Mathf.Deg2Rad;
            RectTransform rt = isaretCizgileri[i].rectTransform;
            rt.anchoredPosition = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * bosluk;
            rt.sizeDelta = new Vector2(kalinlik, boy * (isaretKafa ? 1.25f : 1f));
            isaretCizgileri[i].color = renk;
        }
        Color nokta = kafaIsabetRengi;
        nokta.a = isaretKafa ? alfa : 0f;
        kafaNoktasi.color = nokta;
    }

    public void HasarAl()
    {
        hasarAlfa = 1f;
    }

    // savunma çubuğu alarm eşiğinin altına inince kenarlar kızıl nabız atar; nabız alarm döngüsüne (iki kısa bip, sonra sessizlik) bağlı,
    // çubuk düştükçe güçlenir. Oyun / duraklatma / sahne kilidinde ve oyun bitince söner
    void KritikNabizGuncelle(float dt)
    {
        if (kritikFlasi == null) return;
        var g = GameManager.Instance;
        bool gizli = g == null || GameManager.isGamePaused || ZaferSahnesi.Aktif || g.OyunBitti;
        float esik = g != null ? g.alarmEsigi : 0.3f, bar = g != null ? g.AttackHeal : 1f;
        float hedef = !gizli && bar > 0f && bar < esik ? Mathf.InverseLerp(esik, 0.04f, bar) : 0f;
        kritikSeviye = Mathf.MoveTowards(kritikSeviye, hedef, dt * 1.6f);
        if (kritikSeviye <= 0.001f) { if (kritikFlasi.color.a > 0f) kritikFlasi.color = Color.clear; return; }
        float faz = g != null ? g.AlarmFazi : -1f;
        if (faz < 0f) faz = Mathf.Repeat(Time.unscaledTime, 1f);
        // iki bip: 0.00 ve 0.20 sn'de; her biri hızla söner
        float darbe = Mathf.Max(faz >= 0f ? Mathf.Exp(-faz * 7f) : 0f, faz >= 0.2f ? Mathf.Exp(-(faz - 0.2f) * 7f) : 0f);
        // taban parıltı çubuk düştükçe artar (%30'da 0.10, %4'te 0.60), her bipte tam, aralarda %40'ına iner
        kritikFlasi.color = new Color(0.85f, 0.03f, 0.02f, (0.10f + 0.50f * kritikSeviye) * (0.40f + 0.60f * darbe) * Mathf.Min(1f, kritikSeviye * 4f));
    }

    DuyuruKarti kart;

    // etiket (küçük, üstte), başlık (büyük), açıklama, ek satırlar; tehlike: kırmızı
    public void Duyur(string etiket, string baslik, string alt, string ek, float sure, bool tehlike = false)
    {
        if (kart != null)
        {
            kart.Goster(etiket, baslik, alt, ek, sure, tehlike ? DuyuruKarti.Tur.Tehlike : DuyuruKarti.Tur.Normal);
            return;
        }
        string m = baslik;
        if (!string.IsNullOrEmpty(alt)) m += "\n<size=40%>" + alt + "</size>";
        if (!string.IsNullOrEmpty(ek)) m += "\n<size=38%>" + ek + "</size>";
        EskiDuyuru(m, sure);
    }

    public void Duyur(string metin, float sure)
    {
        if (kart != null)
        {
            string[] s = (metin ?? "").Split('\n');
            string Temiz(string x) => System.Text.RegularExpressions.Regex.Replace(x, "</?size[^>]*>", "");
            kart.Goster("", Temiz(s[0]), s.Length > 1 ? Temiz(s[1]) : "", s.Length > 2 ? Temiz(string.Join("\n", s, 2, s.Length - 2)) : "", sure, DuyuruKarti.Tur.Normal);
            return;
        }
        EskiDuyuru(metin, sure);
    }

    void EskiDuyuru(string metin, float sure)
    {
        duyuru.text = metin;
        duyuruBitis = Time.unscaledTime + sure;
        duyuru.color = Color.white;
        duyuruZemin.rectTransform.sizeDelta = new Vector2(1500f, metin.Contains("\n") ? 196f : 120f);
        duyuruZemin.color = new Color(0f, 0f, 0f, ZeminAlfa);
    }

    const float ZeminAlfa = 0.55f;
    Image duyuruZemin;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (isaretCizgileri != null) IsaretGuncelle();
        EtiketleriGuncelle();
        SeriGuncelle();
        VurguGuncelle();
        IpucuGuncelle();
        BossIzGuncelle(dt);

        KritikNabizGuncelle(dt);

        if (hasarAlfa > 0f)
        {
            hasarAlfa = Mathf.Max(0f, hasarAlfa - dt * 2f);
            Color c = hasarFlasRengi;
            c.a *= hasarAlfa;
            hasarFlasi.color = c;
        }

        if (yankiFlasAlfa > 0f)
        {
            yankiFlasAlfa = Mathf.Max(0f, yankiFlasAlfa - dt * 0.9f);
            float a = GameManager.isGamePaused ? 0f : 0.55f * yankiFlasAlfa * yankiFlasAlfa;
            yankiFlasi.color = new Color(0.35f, 0.85f, 1f, a);
        }

        // duraklatma / oyun sonu panelinin arkasından taşmasın; zafer sahnesinde de yok
        bool gizli = GameManager.isGamePaused || ZaferSahnesi.Aktif;
        if (kart != null) kart.Gizli = gizli;
        if (duyuru.enabled == gizli)
        {
            duyuru.enabled = !gizli;
            duyuruZemin.enabled = !gizli;
        }
        // duraklatmada duyuru süresi akmasın, boss barı da panelin üstüne çıkmasın
        if (gizli) duyuruBitis += dt;
        bool bossGorunur = bossBariAcik && !gizli;
        if (bossKok != null && bossKok.activeSelf != bossGorunur) bossKok.SetActive(bossGorunur);

        if (duyuru.color.a > 0f)
        {
            float kalan = duyuruBitis - Time.unscaledTime;
            Color c = duyuru.color;
            c.a = Mathf.Clamp01(kalan / 0.5f);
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
