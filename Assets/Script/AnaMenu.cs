using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ana menü: oyna -> harita seç -> yükleme ekranı
public class AnaMenu : MonoBehaviour
{
    [Header("Paneller")]
    public GameObject anaPanel;
    public GameObject haritaPanel;
    public GameObject ayarlarPanel;
    public GameObject nasilPanel;
    public GameObject yuklemePanel;

    [Header("Yukleme ekrani")]
    public Image yuklemeDolgu;
    public TextMeshProUGUI yuklemeYazi;

    [Header("Arka plan")]
    public RectTransform arkaPlan;
    [Tooltip("Bir yakinlasip uzaklasma turunun suresi (sn).")]
    public float yakinlasmaSuresi = 50f;
    [Tooltip("En yakin anda olcek artisi (0.06 = %6).")]
    public float yakinlasma = 0.07f;

    [Header("Bilgi")]
    [Tooltip("Sol alttaki toplam istatistik satiri (indirilen zombi, zafer). Harita rekorlari kartlarin resminde rozet.")]
    public TextMeshProUGUI enIyiYazi;

    [Header("Ses")]
    public AudioClip uzerineSesi;
    public AudioClip onaySesi;

    static AnaMenu etkin;
    bool yukleniyor;

    void Start()
    {
        etkin = this;
        Time.timeScale = 1f;
        GameManager.isGamePaused = false;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // nasıl oynanır'a yankı protokolü sayfası
        YankiMenuSayfasi.Kur(nasilPanel);
        // açılış girişi (unity logosundan sonra, oturumda bir kez); başlık: PROTECT THE / dev ZONE, çarparak iner (giriş bitince)
        AcilisGirisi.Baslat(enIyiYazi != null ? enIyiYazi.font : null, () => MenuBasligi.Kur(anaPanel));
        // arka plan: ateş, lambalar, kıvılcım, kül, duman
        MenuArkaPlan.Kur(arkaPlan);
        Goster(anaPanel);
        if (enIyiYazi != null) enIyiYazi.text = ToplamSatiri();
        ZorlukSecici();
        HaritaRozetleri();
        HaritaKartlari();
        KontrolMetinleri();
        SurumYazisi();
    }

    // kontroller sayfasında sağ tık: sniper dürbünü + pompalının çift namlusu; dalga sayısı bölüme göre
    void KontrolMetinleri()
    {
        if (nasilPanel == null) return;
        foreach (var t in nasilPanel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t.text == "Nişan al (Sniper)") t.text = "Dürbün (Sniper) · Çift namlu";
            else if (t.text.StartsWith("5 dalgayı temizle.")) t.text = t.text.Replace("5 dalgayı temizle.", "Dalgaları temizle (Bölüm 1: 5, Bölüm 2: 6; Şehir, Karantina temizlenince açılır).");
        }
    }

    // sağ altta sürüm ve ekran görüntüsü tuşu
    void SurumYazisi()
    {
        Canvas c = anaPanel != null ? anaPanel.GetComponentInParent<Canvas>() : null;
        if (c == null) return;
        TMP_FontAsset font = enIyiYazi != null ? enIyiYazi.font : null;
        var y = MenuYazisi(c.rootCanvas.transform, "Surum", "v" + Application.version + "   ·   F12 ekran görüntüsü", font, 15f,
                           new Color32(0x8E, 0x9B, 0xA9, 0xC0), Vector2.zero, new Vector2(520f, 24f), TextAlignmentOptions.BottomRight);
        var rt = y.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-26f, 16f);
        y.characterSpacing = 3f;
    }

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color MetinRengi = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    readonly MenuDugmeSesi[] zorlukDugmeleri = new MenuDugmeSesi[3];
    readonly TextMeshProUGUI[] zorlukYazilari = new TextMeshProUGUI[3];
    TextMeshProUGUI zorlukAciklama;

    // harita seç: kartların altında KOLAY / ORTA / ZOR ve seçilenin açıklaması; yer için panel 100 px uzuyor (sahne değişmiyor)
    void ZorlukSecici()
    {
        if (haritaPanel == null) return;
        Transform p = haritaPanel.transform;
        var geri = p.Find("Geri") as RectTransform;
        if (geri == null || p.Find("Zorluk") != null) return;
        foreach (Transform c in p)
        {
            var rt = c as RectTransform;
            if (rt == null) continue;
            if (c.name == "Govde") rt.sizeDelta += new Vector2(0f, 100f);
            else if (c == geri) rt.anchoredPosition += new Vector2(0f, -40f);
            else rt.anchoredPosition += new Vector2(0f, 50f);
        }
        Transform aksan = p.Find("Govde/AksanCizgi");
        if (aksan is RectTransform art) art.anchoredPosition += new Vector2(0f, 50f);

        var kok = new GameObject("Zorluk", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(geri.GetSiblingIndex());
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.anchoredPosition = new Vector2(0f, -214f);
        kok.sizeDelta = new Vector2(900f, 46f);

        TMP_FontAsset font = geri.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        var etiket = MenuYazisi(kok, "Etiket", "ZORLUK", font, 18f, new Color32(0x8E, 0x9B, 0xA9, 0xFF), new Vector2(-300f, 0f), new Vector2(160f, 30f), TextAlignmentOptions.MidlineRight);
        etiket.rectTransform.pivot = new Vector2(1f, 0.5f);
        etiket.characterSpacing = 8f;

        for (int i = 0; i < 3; i++)
        {
            var d = Instantiate(geri, kok);
            d.name = "Zorluk_" + i;
            d.anchoredPosition = new Vector2(-190f + i * 190f, 0f);
            d.sizeDelta = new Vector2(176f, 46f);
            var b = d.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            var seviye = (Zorluk.Seviye)i;
            b.onClick.AddListener(() => ZorlukSec(seviye));
            zorlukDugmeleri[i] = d.GetComponent<MenuDugmeSesi>();
            zorlukYazilari[i] = d.GetComponentInChildren<TextMeshProUGUI>(true);
            if (zorlukYazilari[i] != null) zorlukYazilari[i].text = Zorluk.Al(seviye).ad;
        }

        zorlukAciklama = MenuYazisi(p, "ZorlukAciklama", "", font, 19f, new Color32(0x8E, 0x9B, 0xA9, 0xFF), new Vector2(0f, -258f), new Vector2(1100f, 28f), TextAlignmentOptions.Center);
        zorlukAciklama.transform.SetSiblingIndex(geri.GetSiblingIndex());
        ZorlukGoster();
    }

    void ZorlukSec(Zorluk.Seviye s)
    {
        Zorluk.Secili = s;
        ZorlukGoster();
        HaritaRozetleri();
    }

    void ZorlukGoster()
    {
        int secili = (int)Zorluk.Secili;
        for (int i = 0; i < 3; i++)
        {
            if (zorlukDugmeleri[i] != null) zorlukDugmeleri[i].Secili = i == secili;
            if (zorlukYazilari[i] != null) zorlukYazilari[i].color = i == secili ? Amber : MetinRengi;
        }
        if (zorlukAciklama != null) zorlukAciklama.text = Zorluk.Simdiki.aciklama;
    }

    static TextMeshProUGUI MenuYazisi(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk, Vector2 konum, Vector2 alan, TextAlignmentOptions hiza)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    const string Soluk = "<color=#8E9BA9>", Parlak = "<color=#EAF0F5><b>", Kapat = "</b></color>";

    // bütün oyunların toplamı; hiç oynanmadıysa boş
    static string ToplamSatiri()
    {
        int oldurme = Rekorlar.ToplamOldurme, zafer = Rekorlar.ToplamZafer;
        if (oldurme <= 0 && zafer <= 0) return "";
        return Soluk + "İNDİRİLEN ZOMBİ</color>  " + Parlak + Rekorlar.Sayi(oldurme) + Kapat
             + "        " + Soluk + "ZAFER</color>  " + Parlak + zafer + Kapat;
    }

    // kart adı -> sahne (kartlar menü kurulumunda: Oyun > Menu ve Savunma > Hepsini kur)
    static readonly (string kart, string sahne)[] Kartlar = { ("Kart_Karantina", "KarantinaSokagi"), ("Kart_Sehir", "SampleScene") };

    // harita kartlarının resmine o haritanın seçili zorluktaki rekoru: temizlendiyse en iyi süre, değilse en ileri dalga
    void HaritaRozetleri()
    {
        if (haritaPanel == null) return;
        foreach (var (kartAdi, sahne) in Kartlar)
        {
            Transform kart = haritaPanel.transform.Find(kartAdi);
            RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
            string metin = RozetMetni(sahne);
            if (resim == null) continue;
            Transform eski = resim.Find("Rekor");
            if (eski != null)
            {
                // zorluk değişince
                eski.gameObject.SetActive(metin != null);
                var eskiYazi = eski.GetComponentInChildren<TextMeshProUGUI>(true);
                if (metin != null && eskiYazi != null) eskiYazi.text = metin;
                continue;
            }
            if (metin == null) continue;

            var rozet = new GameObject("Rekor", typeof(RectTransform)).GetComponent<RectTransform>();
            rozet.SetParent(resim, false);
            rozet.anchorMin = rozet.anchorMax = rozet.pivot = Vector2.zero;
            rozet.anchoredPosition = new Vector2(14f, 14f);
            var zemin = rozet.gameObject.AddComponent<Image>();
            if (kart.TryGetComponent(out Image kartZemini) && kartZemini.sprite != null)
            {
                zemin.sprite = kartZemini.sprite;
                zemin.type = Image.Type.Sliced;
                // kartın köşe yuvarlağı rozete büyük: yarısı
                zemin.pixelsPerUnitMultiplier = 2f;
            }
            zemin.color = new Color(0.02f, 0.03f, 0.04f, 0.85f);
            zemin.raycastTarget = false;
            var dizi = rozet.gameObject.AddComponent<HorizontalLayoutGroup>();
            dizi.padding = new RectOffset(16, 16, 7, 7);
            dizi.childControlWidth = dizi.childControlHeight = true;
            dizi.childForceExpandWidth = dizi.childForceExpandHeight = false;
            var sigdir = rozet.gameObject.AddComponent<ContentSizeFitter>();
            sigdir.horizontalFit = sigdir.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var yazi = new GameObject("Yazi", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            yazi.transform.SetParent(rozet, false);
            Transform isim = kart.Find("Isim");
            if (isim != null && isim.TryGetComponent(out TextMeshProUGUI isimYazi)) yazi.font = isimYazi.font;
            yazi.fontSize = 18f;
            yazi.characterSpacing = 4f;
            yazi.color = Color.white;
            yazi.enableWordWrapping = false;
            yazi.raycastTarget = false;
            yazi.text = metin;
        }
    }

    // bölüm 2 (Şehir) Karantina temizlenince açılır (14.11 sabah)
    static bool SehirAcik => Rekorlar.Temizlendi("KarantinaSokagi");
    RectTransform kilit;
    float kilitSarsinti = -1f;
    bool kartlarKuruldu;

    // kartlar canlı güvenlik kamerası gibi oynar, açıklamalar gerilimli; BÖLÜM çipleri, Şehir kilidi / YENİ rozeti
    void HaritaKartlari()
    {
        if (haritaPanel == null) return;
        Transform karantina = haritaPanel.transform.Find("Kart_Karantina"), sehir = haritaPanel.transform.Find("Kart_Sehir");
        bool acik = SehirAcik;
        KartAciklamasi(karantina, "Sürü kuzeyden barikata dayandı.\nKontrol noktasındaki iki jeneratörü koru.");
        KartAciklamasi(sehir, acik ? "Yağmur hiç dinmedi, ışıklar birer birer sönüyor.\nİki trafoyu koru. Altı dalga, üçüncüsünde şebeke çöker."
                                   : "Kilitli. Karantina Sokağı'nı temizleyince açılır.");
        if (!kartlarKuruldu)
        {
            kartlarKuruldu = true;
            HaritaKartiAtmosfer.Kur(karantina, HaritaKartiAtmosfer.Tur.Karantina, "KAM 02 · KONTROL NOKTASI", 0.6f);
            HaritaKartiAtmosfer.Kur(sehir, HaritaKartiAtmosfer.Tur.Sehir, "KAM 07 · ŞEHİR MERKEZİ", 20.4f);
            BolumCipi(karantina, "BÖLÜM 1");
            BolumCipi(sehir, "BÖLÜM 2");
        }
        if (kilit != null) { Destroy(kilit.gameObject); kilit = null; }
        Transform eskiYeni = sehir != null ? sehir.Find("Yeni") : null;
        if (eskiYeni != null) Destroy(eskiYeni.gameObject);
        if (!acik) KilitKur(sehir);
        else if (PlayerPrefs.GetInt("SehirKartiGoruldu", 0) == 0) YeniRozeti(sehir);
    }

    // resmin sol üstünde küçük kehribar çip
    static void BolumCipi(Transform kart, string metin)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite s = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;
        // sağ altta (sol üstte kamera etiketi, sol altta rekor rozeti var)
        var cip = Cip(resim, "Bolum", metin, s, font, Amber, new Color(0.1f, 0.07f, 0.02f), new Vector2(1f, 0f), new Vector2(-12f, 12f));
        cip.SetAsLastSibling();
    }

    static void YeniRozeti(Transform kart)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite s = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;
        // kamera saatinin altında
        var cip = Cip(resim, "Yeni", "YENİ", s, font, new Color32(0x7F, 0xD9, 0x9A, 0xFF), new Color(0.03f, 0.1f, 0.05f), new Vector2(1f, 1f), new Vector2(-12f, -44f));
        cip.SetParent(kart, true);
        cip.SetAsLastSibling();
    }

    static RectTransform Cip(RectTransform ust, string ad, string metin, Sprite s, TMP_FontAsset font, Color zemin, Color yaziRengi, Vector2 kose, Vector2 ofset)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = kose;
        rt.anchoredPosition = ofset;
        rt.sizeDelta = new Vector2(16f + metin.Length * 11f, 28f);
        var im = rt.gameObject.AddComponent<Image>();
        if (s != null) { im.sprite = s; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.5f; }
        im.color = zemin;
        im.raycastTarget = false;
        var y = MenuYazisi(rt, "Yazi", metin, font, 14f, yaziRengi, Vector2.zero, rt.sizeDelta, TextAlignmentOptions.Center);
        y.fontStyle = FontStyles.Bold;
        y.characterSpacing = 5f;
        return rt;
    }

    // kilit: resmin üstünde karartma, asma kilit (gövde + kelepçe), KİLİTLİ ve açılma şartı
    void KilitKur(Transform kart)
    {
        RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
        if (resim == null) return;
        Sprite dolu = kart.TryGetComponent(out Image ki) ? ki.sprite : null;
        Sprite cerceve = kart.Find("Cerceve")?.GetComponent<Image>()?.sprite;
        TMP_FontAsset font = kart.Find("Isim")?.GetComponent<TextMeshProUGUI>()?.font;

        kilit = new GameObject("Kilit", typeof(RectTransform)).GetComponent<RectTransform>();
        kilit.SetParent(resim, false);
        kilit.anchorMin = Vector2.zero; kilit.anchorMax = Vector2.one; kilit.offsetMin = kilit.offsetMax = Vector2.zero;
        kilit.SetAsLastSibling();
        var veil = kilit.gameObject.AddComponent<Image>();
        veil.color = new Color(0f, 0f, 0f, 0.74f);
        veil.raycastTarget = false;

        // kelepçe (çerçeve sprite'ı) ve gövde (dolu sprite)
        var kelepce = new GameObject("Kelepce", typeof(RectTransform)).GetComponent<RectTransform>();
        kelepce.SetParent(kilit, false);
        kelepce.anchorMin = kelepce.anchorMax = new Vector2(0.5f, 0.5f);
        kelepce.anchoredPosition = new Vector2(0f, 52f);
        kelepce.sizeDelta = new Vector2(34f, 38f);
        var ki2 = kelepce.gameObject.AddComponent<Image>();
        if (cerceve != null) { ki2.sprite = cerceve; ki2.type = Image.Type.Sliced; ki2.pixelsPerUnitMultiplier = 1.2f; }
        ki2.color = Amber; ki2.raycastTarget = false;
        var govde = new GameObject("Govde", typeof(RectTransform)).GetComponent<RectTransform>();
        govde.SetParent(kilit, false);
        govde.anchorMin = govde.anchorMax = new Vector2(0.5f, 0.5f);
        govde.anchoredPosition = new Vector2(0f, 24f);
        govde.sizeDelta = new Vector2(50f, 40f);
        var gi = govde.gameObject.AddComponent<Image>();
        if (dolu != null) { gi.sprite = dolu; gi.type = Image.Type.Sliced; gi.pixelsPerUnitMultiplier = 2.5f; }
        gi.color = Amber; gi.raycastTarget = false;
        var delik = new GameObject("Delik", typeof(RectTransform)).GetComponent<RectTransform>();
        delik.SetParent(govde, false);
        delik.anchorMin = delik.anchorMax = new Vector2(0.5f, 0.5f);
        delik.anchoredPosition = new Vector2(0f, -2f);
        delik.sizeDelta = new Vector2(8f, 14f);
        var di = delik.gameObject.AddComponent<Image>();
        di.color = new Color(0.1f, 0.07f, 0.02f); di.raycastTarget = false;

        var baslik = MenuYazisi(kilit, "Baslik", "KİLİTLİ", font, 28f, Color.white, new Vector2(0f, -22f), new Vector2(400f, 36f), TextAlignmentOptions.Center);
        baslik.fontStyle = FontStyles.Bold;
        baslik.characterSpacing = 12f;
        var sart = MenuYazisi(kilit, "Sart", "Karantina Sokağı'nı temizle", font, 16f, new Color32(0xEA, 0xF0, 0xF5, 0xC8), new Vector2(0f, -54f), new Vector2(460f, 24f), TextAlignmentOptions.Center);
        sart.characterSpacing = 3f;
    }

    // kilitli karta tıklanınca: hata sesi, kilit sarsılır
    void KilitUyari()
    {
        if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
        kilitSarsinti = Time.unscaledTime;
    }

    static void KartAciklamasi(Transform kart, string metin)
    {
        Transform t = kart != null ? kart.Find("Aciklama") : null;
        if (t != null && t.TryGetComponent(out TextMeshProUGUI yazi)) yazi.text = metin;
    }

    static string RozetMetni(string sahne)
    {
        if (Rekorlar.Zafer(sahne) > 0)
        {
            int sn = Rekorlar.Sure(sahne);
            return "<color=#FFAF1F><b>TEMİZLENDİ</b></color>" + (sn > 0 ? "     " + Soluk + "EN İYİ SÜRE</color>  " + Parlak + Rekorlar.SureYazisi(sn) + Kapat : "");
        }
        int dalga = Rekorlar.Dalga(sahne);
        return dalga > 0 ? Soluk + "REKOR</color>  " + Parlak + dalga + ". DALGA" + Kapat : null;
    }

    void Update()
    {
        if (arkaPlan != null)
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(1f, yakinlasmaSuresi) * 2f * Mathf.PI);
            arkaPlan.localScale = Vector3.one * (1f + yakinlasma * t);
            arkaPlan.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 0.05f) * 18f, 0f);
        }
        if (kilitSarsinti >= 0f && kilit != null)
        {
            float s = Time.unscaledTime - kilitSarsinti;
            if (s < 0.45f) kilit.anchoredPosition = new Vector2(Mathf.Sin(s * 55f) * 9f * (1f - s / 0.45f), 0f);
            else { kilit.anchoredPosition = Vector2.zero; kilitSarsinti = -1f; }
        }
        if (Input.GetKeyDown(KeyCode.Escape) && !yukleniyor && anaPanel != null && !anaPanel.activeSelf)
        {
            if (ayarlarPanel != null && ayarlarPanel.activeSelf)
            {
                var ayar = GetComponent<SettingsManager>();
                if (ayar != null) ayar.RevertToSaved();
            }
            Geri();
        }
    }

    public void Oyna() => Goster(haritaPanel);
    public void Ayarlar() => Goster(ayarlarPanel);
    public void NasilOynanir() => Goster(nasilPanel);
    public void Geri() => Goster(anaPanel);

    // haritaya girerken oturumu sıfırla, 1. dalgadan başlasın
    public void HaritaSec(string sahne)
    {
        if (yukleniyor) return;
        // bölüm 2 kilitli
        if (sahne == "SampleScene" && !SehirAcik) { KilitUyari(); return; }
        if (sahne == "SampleScene") PlayerPrefs.SetInt("SehirKartiGoruldu", 1);
        if (!Application.CanStreamedLevelBeLoaded(sahne))
        {
            Debug.LogWarning("Sahne '" + sahne + "' Build Settings'te yok (Oyun > Menu ve Savunma > Hepsini kur).");
            return;
        }
        StartCoroutine(Yukle(sahne));
    }

    public void Cikis()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator Yukle(string sahne)
    {
        yukleniyor = true;
        Goster(yuklemePanel);
        IpucuSec();
        GameManager.YeniOyunHazirla();
        if (yuklemeDolgu != null) yuklemeDolgu.fillAmount = 0f;
        yield return null;
        AsyncOperation op = SceneManager.LoadSceneAsync(sahne);
        while (!op.isDone)
        {
            float oran = Mathf.Clamp01(op.progress / 0.9f);
            if (yuklemeDolgu != null) yuklemeDolgu.fillAmount = oran;
            if (yuklemeYazi != null) yuklemeYazi.text = "YÜKLENİYOR  %" + Mathf.RoundToInt(oran * 100f);
            yield return null;
        }
    }

    static readonly string[] Ipuclari =
    {
        "İpucu: Y tuşu can kitiyle savunmayı onarır. Can kitlerini kritik anlar için sakla.",
        "İpucu: Her dalga kaydedilir, sonraki dalgada yankın seninle savaşır. Yanında savaşırsan REZONANS ile güçlenir.",
        "İpucu: Kırmızı varilleri ve gaz tüplerini vur. Alev alıp patlar, yanındaki zombileri uçurur.",
        "İpucu: Varil, kutu ve bidonları yürüyerek itebilirsin; vurduğun eşya da sarsılıp devrilir.",
        "İpucu: Pompalıda sağ tık iki namluyu birden ateşler. Yakından kol bacak koparır.",
        "İpucu: Zombinin koluna art arda vurursan kol kopar ve savunmaya daha zayıf vurur.",
    };

    // yükleme ekranındaki ipucu her seferinde değişsin
    void IpucuSec()
    {
        Transform t = yuklemePanel != null ? yuklemePanel.transform.Find("Ipucu") : null;
        if (t != null && t.TryGetComponent(out TextMeshProUGUI yazi)) yazi.text = Ipuclari[Random.Range(0, Ipuclari.Length)];
    }

    void Goster(GameObject panel)
    {
        foreach (var p in new[] { anaPanel, haritaPanel, ayarlarPanel, nasilPanel, yuklemePanel })
            if (p != null) p.SetActive(p == panel);
    }

    public static void Ses(bool onay)
    {
        // oyun sahnelerinde (bitiş kartı, duraklatma) ana menü yok: aynı sesler kütüphaneden
        AudioClip klip = etkin != null ? (onay ? etkin.onaySesi : etkin.uzerineSesi) : null;
        if (klip == null)
        {
            var k = SesKutuphanesi.Al();
            if (k != null) klip = onay ? k.uiOnay : k.uiUzerine;
        }
        SesCalar.Cal2B(klip, onay ? 0.55f : 0.3f);
    }
}
