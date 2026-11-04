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

    [Tooltip("Vurus sesleri (tik / kafa / oldurme) acik mi ve ses seviyeleri.")]
    public bool vurusSesleri = true;
    [Range(0f, 1f)] public float tikSesi = 0.3f;
    [Range(0f, 1f)] public float kafaSesi = 0.45f;
    [Range(0f, 1f)] public float oldurmeSesi = 0.5f;

    Image hasarFlasi;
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
    // sniperla öldürünce nişangahın altında mesafe
    TextMeshProUGUI oldurmeYazisi;
    float oldurmeYazisiBitis;
    int oldurmeKaresi = -1, karedeOlen;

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

        SavunmaIsaretleri.Kur(kok, font);
        // mermi, kit ve bomba kutularının işaretleri (iki haritada da)
        KutuIsaretleri.Kur(kok, font);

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
        // en üstte: nişangahın ve dürbünün altında kalmasın
        IsaretKur(ustKatman);

        oldurmeYazisi = YeniYazi("OldurmeYazisi", ustKatman, font, 24f, new Vector2(0f, -70f), new Vector2(600f, 40f));
        oldurmeYazisi.characterSpacing = 6f;
        oldurmeYazisi.outlineWidth = 0.2f;
        oldurmeYazisi.outlineColor = new Color32(0, 0, 0, 200);
        oldurmeYazisi.color = Color.clear;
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
        BossCanGuncelle(1f);
        bossBariAcik = true;
        bossKok.SetActive(!GameManager.isGamePaused);
    }

    bool bossBariAcik;

    public void BossCanGuncelle(float oran)
    {
        if (bossDolgu == null) return;
        Vector2 ust = bossDolgu.anchorMax;
        ust.x = Mathf.Clamp01(oran);
        bossDolgu.anchorMax = ust;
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

    // saçmada aynı karede birkaç isabet: en güçlüsü (öldürme > kafa > gövde) kalıyor
    void Isabet(SilahTemel silah, bool kafa, bool oldu, bool bagisik, float mesafe)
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
        if (oldu && silah is Sniper) OldurmeYazisi(kafa, mesafe);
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
            AudioSource b = SesCalar.Cal2B(k.vurusTik, tikSesi * 0.8f);
            if (b != null) b.pitch = 0.55f;
            return;
        }
        float tikSes = tikSesi * (hafif ? 0.55f : 1f);
        AudioSource tik = SesCalar.Cal2B(k.vurusTik, oncelik == 3 ? tikSes * 0.8f : tikSes);
        if (tik != null) tik.pitch = Random.Range(0.97f, 1.03f);
        sonTik = Time.unscaledTime;
        if (kafa)
        {
            AudioSource cin = SesCalar.Cal2B(k.vurusKafa, kafaSesi * (hafif ? 0.6f : 1f));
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

    void OldurmeYazisi(bool kafa, float mesafe)
    {
        karedeOlen = oldurmeKaresi == Time.frameCount ? karedeOlen + 1 : 1;
        oldurmeKaresi = Time.frameCount;
        string yazi = Mathf.RoundToInt(mesafe) + " m" + (kafa ? "   KAFA" : "") + (karedeOlen >= 2 ? "   ÇİFTE" : "");
        oldurmeYazisi.text = yazi;
        oldurmeYazisi.color = karedeOlen >= 2 ? oldurmeRengi : kafa ? kafaIsabetRengi : Metin;
        oldurmeYazisiBitis = Time.unscaledTime + 0.9f;
    }

    void IsaretGuncelle()
    {
        if (bekleyenZaman > 0f && Time.unscaledTime >= bekleyenZaman)
        {
            AudioSource tok = SesCalar.Cal2B(bekleyenKlip, bekleyenSes);
            if (tok != null) tok.pitch = bekleyenPerde;
            bekleyenZaman = -1f;
        }
        if (oldurmeYazisi != null && oldurmeYazisi.color.a > 0f)
        {
            float kalan = oldurmeYazisiBitis - Time.unscaledTime;
            Color c = oldurmeYazisi.color;
            c.a = GameManager.isGamePaused ? 0f : Mathf.Clamp01(kalan / 0.25f);
            oldurmeYazisi.color = c;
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

        if (hasarAlfa > 0f)
        {
            hasarAlfa = Mathf.Max(0f, hasarAlfa - dt * 2f);
            Color c = hasarFlasRengi;
            c.a *= hasarAlfa;
            hasarFlasi.color = c;
        }

        // duraklatma / oyun sonu panelinin arkasından taşmasın
        bool gizli = GameManager.isGamePaused;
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
