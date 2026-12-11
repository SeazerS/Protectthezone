using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.Events;

public class SettingsManager : MonoBehaviour
{
    [Header("Ses Mixer (Assets > Create > Audio Mixer ile olusturulacak)")]
    public AudioMixer audioMixer;

    [Header("UI Kontrolleri (SettingsPanel'in altindaki objeler)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Slider sensitivitySlider;
    [Tooltip("Bos birakilirsa fare hassasiyeti satiri kopyalanip altina eklenir.")]
    public Slider durbunSlider;

    [Header("Grafik kalitesi (istege bagli)")]
    [Tooltip("Secili kalite seviyesinin adi; < > dugmeleri KaliteOnceki / KaliteSonraki'ye baglanir.")]
    public TextMeshProUGUI kaliteYazi;

    // varsayılanlar kaydırıcıların ortası: sesler yarıda, hassasiyetler aralığın ortasında
    const float DEFAULT_VOLUME = 0.5f;
    const float DEFAULT_SENSITIVITY = 1f;
    const float HASSASIYET_EN_AZ = 0.2f, HASSASIYET_EN_COK = 1.8f;
    // 1 = ekranda normal görüşle aynı hız; biraz altı daha ince
    const float DEFAULT_DURBUN = 0.85f;
    const float DURBUN_EN_AZ = 0.3f, DURBUN_EN_COK = 1.4f;
    // kayıtlı eski ayarlar bir kez yeni varsayılanlara çekilsin (başlangıç da yarıda açılsın)
    const int AYAR_SURUMU = 2;
    static readonly string[] KaliteAdlari = { "ÇOK DÜŞÜK", "DÜŞÜK", "ORTA", "YÜKSEK", "ÇOK YÜKSEK", "ULTRA" };
    static int varsayilanKalite = -1;

    public static float mouseSensitivity = 1f;
    // dürbündeki ek çarpan (zoom oranının üstüne)
    public static float durbunHassasiyeti = 0.85f;

    float savedMaster, savedMusic, savedSfx, savedSensitivity, savedDurbun;
    int savedKalite, kalite;
    // 05.12: tam ekran ayarı kalktı, oyun hep tam ekran (oturumda bir kez)
    static bool tamEkranUygulandi;
    // dil değişip kaydedilince ana menü yeniden kurulur; açılınca ayarlar paneli açık gelsin
    public static bool DilYenilemesi;
    Dil.Kod secilenDil, kayitliDil;
    TextMeshProUGUI dilYazi;

    void Start()
    {
        if (!tamEkranUygulandi)
        {
            tamEkranUygulandi = true;
            if (PlayerPrefs.HasKey("TamEkran")) PlayerPrefs.DeleteKey("TamEkran");
            Screen.fullScreen = true;
        }
        secilenDil = kayitliDil = Dil.Aktif;
        Dil.Degisti += DilYenile;
        if (varsayilanKalite < 0) varsayilanKalite = IlkKalite();
        if (PlayerPrefs.GetInt("AyarSurumu", 0) < AYAR_SURUMU)
        {
            PlayerPrefs.SetFloat("GenelSes", DEFAULT_VOLUME);
            PlayerPrefs.SetFloat("MuzikSesi", DEFAULT_VOLUME);
            PlayerPrefs.SetFloat("EfektSesi", DEFAULT_VOLUME);
            PlayerPrefs.SetFloat("FareHassasiyeti", DEFAULT_SENSITIVITY);
            PlayerPrefs.SetFloat("DurbunHassasiyeti", DEFAULT_DURBUN);
            PlayerPrefs.SetInt("AyarSurumu", AYAR_SURUMU);
            PlayerPrefs.Save();
        }
        savedMaster = PlayerPrefs.GetFloat("GenelSes", DEFAULT_VOLUME);
        savedMusic = PlayerPrefs.GetFloat("MuzikSesi", DEFAULT_VOLUME);
        savedSfx = PlayerPrefs.GetFloat("EfektSesi", DEFAULT_VOLUME);
        savedSensitivity = PlayerPrefs.GetFloat("FareHassasiyeti", DEFAULT_SENSITIVITY);
        savedDurbun = PlayerPrefs.GetFloat("DurbunHassasiyeti", DEFAULT_DURBUN);
        savedKalite = Mathf.Clamp(PlayerPrefs.GetInt("GrafikKalitesi", varsayilanKalite), 0, QualitySettings.names.Length - 1);
        savedParlaklik = Mathf.Clamp01(PlayerPrefs.GetFloat("Parlaklik", Parlaklik.Varsayilan));
        Parlaklik.Uygula(savedParlaklik);

        DuzeniKur();
        GorunumuGiydir();
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedKalite);
        DurbunUygula(savedDurbun, true);

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(ApplyMaster);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(ApplyMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(ApplySfx);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
        if (durbunSlider != null) durbunSlider.onValueChanged.AddListener(v => DurbunUygula(v, false));
    }

    void OnDestroy() => Dil.Degisti -= DilYenile;

    // ilk açılışta kayıtlı kalite yokken zayıf ekran kartı Ultra ile başlamasın
    static int IlkKalite()
    {
        int k = QualitySettings.GetQualityLevel();
        if (Application.isEditor) return k;
        string ad = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
        int vram = SystemInfo.graphicsMemorySize;
        bool tumlesik = (ad.Contains("intel") && !ad.Contains("arc")) || (ad.Contains("radeon") && !ad.Contains("rx")) || ad.Contains("microsoft basic");
        if (tumlesik || (vram > 0 && vram <= 2100)) return Mathf.Min(k, 1);
        if (vram > 0 && vram <= 4200) return Mathf.Min(k, 2);
        if (vram > 0 && vram <= 6200) return Mathf.Min(k, 3);
        if (vram > 0 && vram <= 8200) return Mathf.Min(k, 4);
        return k;
    }

    // dil değişti: sayı / ad yazıları yeniden (birebir etiketleri DilTarayici çevirir)
    void DilYenile()
    {
        KaliteYazisi();
        DegerleriYaz();
        if (dilYazi != null) dilYazi.text = Dil.Ad(secilenDil);
    }

    // < > ikisi de öbür dile geçer; hemen önizlenir, KAYDET kalıcı yapar, KAPAT geri alır
    public void DilDegistir()
    {
        secilenDil = secilenDil == Dil.Kod.TR ? Dil.Kod.EN : Dil.Kod.TR;
        Dil.Ayarla(secilenDil, false);
        if (dilYazi != null) dilYazi.text = Dil.Ad(secilenDil);
    }

    // panelin yerleşimi (dürbün satırı, kalite satırı, alt düğmeler, yazı küçültme). Oyun başlarken de, düzenleyicide
    // (Oyun > Menü ve Savunma > Ayar panelini sahneye işle) de bu çalışır; ikinci çağrı hiçbir şeyi değiştirmez
    public void DuzeniKur()
    {
        // sahnedeki kaydırıcı 0-1'di: varsayılan 1 en uçtaydı, artırılamıyordu; 0'da kamera dönmüyordu
        if (sensitivitySlider != null)
        {
            sensitivitySlider.minValue = HASSASIYET_EN_AZ;
            sensitivitySlider.maxValue = HASSASIYET_EN_COK;
        }
        DurbunSatiriKur();
        if (durbunSlider != null)
        {
            durbunSlider.minValue = DURBUN_EN_AZ;
            durbunSlider.maxValue = DURBUN_EN_COK;
        }
        KaliteSatiriDuzenle();
        PaneliSigdir();
    }

    // sahnede kayıtlı kaydırıcılar varsayılanı göstersin (oyunda kayıtlı ayardan okunur); sadece düzenleyicide işleme sırasında
    public void VarsayilanlariGoster()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(DEFAULT_VOLUME);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(DEFAULT_VOLUME);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(DEFAULT_VOLUME);
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(DEFAULT_SENSITIVITY);
        if (durbunSlider != null) durbunSlider.SetValueWithoutNotify(DEFAULT_DURBUN);
    }

    // satırı kopyalayıp hemen altına koyar: üst kenar yerinde kalsın diye panel yarım satır iner, içindekiler yarım satır çıkar, alttakiler bir satır iner
    RectTransform SatirCogalt(RectTransform satir, string ad)
    {
        RectTransform panel = satir != null ? satir.parent as RectTransform : null;
        if (panel == null) return null;
        const float aralik = 66f;
        float satirY = satir.anchoredPosition.y;
        panel.sizeDelta += new Vector2(0f, aralik);
        panel.anchoredPosition -= new Vector2(0f, aralik * 0.5f);
        foreach (Transform t in panel)
        {
            RectTransform c = t as RectTransform;
            if (c == null || c.anchorMin != c.anchorMax) continue;
            float y = c.anchoredPosition.y + aralik * 0.5f;
            if (c.anchoredPosition.y < satirY - 1f) y -= aralik;
            c.anchoredPosition = new Vector2(c.anchoredPosition.x, y);
        }
        RectTransform yeni = Instantiate(satir, panel);
        yeni.name = ad;
        yeni.SetSiblingIndex(satir.GetSiblingIndex() + 1);
        yeni.anchoredPosition = new Vector2(satir.anchoredPosition.x, satir.anchoredPosition.y - aralik);
        return yeni;
    }

    // sahnede ayrı satır yok: fare hassasiyeti satırı kopyalanıp altına ekleniyor, panel bir satır uzuyor
    void DurbunSatiriKur()
    {
        if (durbunSlider != null || sensitivitySlider == null) return;
        // sahneye işlenmiş panelde satır zaten var (alanı atanmamış olabilir): ikincisini ekleme
        Transform panelKok = sensitivitySlider.transform.parent != null ? sensitivitySlider.transform.parent.parent : null;
        Transform varOlan = panelKok != null ? panelKok.Find("DurbunHassasiyeti") : null;
        if (varOlan != null) { durbunSlider = varOlan.GetComponentInChildren<Slider>(true); if (durbunSlider != null) return; }
        RectTransform yeni = SatirCogalt(sensitivitySlider.transform.parent as RectTransform, "DurbunHassasiyeti");
        if (yeni == null) return;
        durbunSlider = yeni.GetComponentInChildren<Slider>(true);
        TextMeshProUGUI yazi = yeni.GetComponentInChildren<TextMeshProUGUI>(true);
        if (yazi != null) yazi.text = Dil.T("Dürbün Hassasiyeti");
        if (durbunSlider != null)
        {
            durbunSlider.minValue = DURBUN_EN_AZ;
            durbunSlider.maxValue = DURBUN_EN_COK;
        }
    }

    // < > kaydırıcıların iki ucuna, kalite adı aralarına: "ÇOK YÜKSEK" düğmelerin altına girmesin
    void KaliteSatiriDuzenle()
    {
        if (kaliteYazi == null || sensitivitySlider == null) return;
        RectTransform satir = kaliteYazi.rectTransform.parent as RectTransform;
        RectTransform sol = satir != null ? satir.Find("Onceki") as RectTransform : null;
        RectTransform sag = satir != null ? satir.Find("Sonraki") as RectTransform : null;
        if (sol == null || sag == null) return;
        var k = new Vector3[4];
        ((RectTransform)sensitivitySlider.transform).GetWorldCorners(k);
        float bas = satir.InverseTransformPoint(k[0]).x, son = satir.InverseTransformPoint(k[2]).x;
        float dugme = sag.rect.width;
        Ortala(sol, bas + dugme * 0.5f);
        Ortala(sag, son - dugme * 0.5f);
        RectTransform y = kaliteYazi.rectTransform;
        y.sizeDelta = new Vector2(son - bas - 2f * dugme - 12f, y.sizeDelta.y);
        Ortala(y, (bas + son) * 0.5f);
        kaliteYazi.enableWordWrapping = false;
        kaliteYazi.overflowMode = TextOverflowModes.Overflow;
        // dil / yazı tipi değişirse sığmayan ad küçülsün (ikinci çağrıda küçülmüş boyutu taban alma)
        if (!kaliteYazi.enableAutoSizing)
        {
            kaliteYazi.fontSizeMax = kaliteYazi.fontSize;
            kaliteYazi.fontSizeMin = kaliteYazi.fontSize * 0.7f;
            kaliteYazi.enableAutoSizing = true;
        }
    }

    static void Ortala(RectTransform r, float x)
    {
        Vector3 p = r.localPosition;
        p.x = x + (r.pivot.x - 0.5f) * r.rect.width;
        r.localPosition = p;
    }

    // 16.11 gece: alttaki üç düğme panelin kenarına dayanıyordu, içeri alınıp ortalanır; hiçbir yazı kutusundan taşmasın (otomatik küçülme)
    void PaneliSigdir()
    {
        RectTransform panel = masterSlider != null ? masterSlider.transform.parent.parent as RectTransform : null;
        if (panel == null) return;
        float w = panel.rect.width, h = panel.rect.height;
        const float kenar = 40f, bosluk = 14f;
        var dugmeler = new System.Collections.Generic.List<RectTransform>();
        foreach (string ad in new[] { "Default", "Save", "Close" })
        {
            RectTransform d = panel.Find(ad) as RectTransform;
            if (d != null && d.anchorMin == d.anchorMax) dugmeler.Add(d);
        }
        if (dugmeler.Count == 3)
        {
            float gen = Mathf.Min(dugmeler[0].rect.width, (w - 2f * kenar - 2f * bosluk) / 3f);
            float y = dugmeler[1].anchoredPosition.y;
            float altSinir = -h * 0.5f + 30f + dugmeler[1].rect.height * 0.5f;
            if (y < altSinir) y = altSinir;
            for (int i = 0; i < 3; i++)
            {
                dugmeler[i].sizeDelta = new Vector2(gen, dugmeler[i].sizeDelta.y);
                dugmeler[i].anchoredPosition = new Vector2((i - 1) * (gen + bosluk), y);
                // "VARSAYILANA DÖN" çerçeveye yapışmasın: yazı kenarlardan içeride küçülür
                var yazi = dugmeler[i].GetComponentInChildren<TextMeshProUGUI>(true);
                if (yazi != null) yazi.margin = new Vector4(16f, 0f, 16f, 0f);
            }
        }
        // satır etiketleri ve düğme yazıları: kutuya sığmayan yazı küçülsün, satır atlamasın
        foreach (var t in panel.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t == kaliteYazi || t.enableAutoSizing) continue;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Max(10f, t.fontSize * 0.6f);
            t.enableAutoSizing = true;
        }
    }

    // ---------------------------------------------------------------- 21.11: panel ana menünün yeni diliyle giyinir
    // bölüm başlıkları (SES / KONTROL / GÖRÜNTÜ), kaydırıcının yanında değeri (%50, 1.00x), alt düğmeler pahlı çelik levha (MenuDugmesi, KAYDET amber).
    // Çalışma anında ve menü önizlemesinde kurulur, sahneye yazılmaz (MenuDugmesi dokuları kaydedilemez); ikinci çağrı bir şey yapmaz
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF), Celik = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    // 24.11: TUŞLAR bölümü (satırları sahnede yok, TuslarBolumu kurar) ve GÖRÜNTÜ'ye Parlaklık
    // 05.12: tam ekran satırı çıktı, en alta DİL (Türkçe / İngilizce)
    static readonly (string ad, string[] satirlar)[] Bolumler =
    {
        ("SES", new[] { "General_Audio", "Music", "EffecktAudio" }),
        ("KONTROL", new[] { "MouseSensitive", "DurbunHassasiyeti" }),
        ("TUŞLAR", new string[0]),
        ("GÖRÜNTÜ", new[] { "GrafikKalitesi", "Parlaklik" }),
        ("DİL", new[] { "Dil" }),
    };
    const float TusSatirAdim = 46f;
    static readonly Tuslar.Eylem[] TusSirasi = { Tuslar.Eylem.Fener, Tuslar.Eylem.Incele, Tuslar.Eylem.Etkilesim, Tuslar.Eylem.Bomba, Tuslar.Eylem.Sarjor, Tuslar.Eylem.Alarm };
    Slider parlaklikSlider;
    float savedParlaklik = Parlaklik.Varsayilan;
    readonly Dictionary<Slider, TextMeshProUGUI> degerYazilari = new Dictionary<Slider, TextMeshProUGUI>();
    bool giydirildi;

    public void GorunumuGiydir()
    {
        RectTransform panel = masterSlider != null && masterSlider.transform.parent != null ? masterSlider.transform.parent.parent as RectTransform : null;
        if (panel == null || giydirildi) return;
        giydirildi = true;
        PaneliGiydir(panel, degerYazilari);
        // parlaklık satırı PaneliGiydir'de kuruldu (sahnede yok): kaydırıcısını bağla
        var ps = panel.Find("Parlaklik");
        parlaklikSlider = ps != null ? ps.GetComponentInChildren<Slider>(true) : null;
        if (parlaklikSlider != null)
        {
            parlaklikSlider.minValue = 0f; parlaklikSlider.maxValue = 1f;
            parlaklikSlider.SetValueWithoutNotify(savedParlaklik);
            parlaklikSlider.onValueChanged.AddListener(Parlaklik.Uygula);
        }
        foreach (var kv in degerYazilari)
        {
            Slider s = kv.Key; TextMeshProUGUI y = kv.Value;
            s.onValueChanged.AddListener(_ => y.text = DegerYazisi(s));
        }
        DegerleriYaz();
        // dil satırı PaneliGiydir'de kalite satırından kopyalandı: oklar dili değiştirsin
        var ds = panel.Find("Dil");
        if (ds != null)
        {
            var d = ds.Find("Deger");
            dilYazi = d != null ? d.GetComponent<TextMeshProUGUI>() : null;
            if (dilYazi != null) dilYazi.text = Dil.Ad(secilenDil);
            foreach (string ad in new[] { "Onceki", "Sonraki" })
            {
                var o = ds.Find(ad);
                if (o != null && o.TryGetComponent(out Button b)) b.onClick.AddListener(DilDegistir);
            }
        }
    }

    void DegerleriYaz()
    {
        foreach (var kv in degerYazilari) if (kv.Key != null && kv.Value != null) kv.Value.text = DegerYazisi(kv.Key);
    }

    static string DegerYazisi(Slider s)
    {
        // parlaklık: ortası 0, -5 .. +5
        if (s.transform.parent != null && s.transform.parent.name == "Parlaklik") return Mathf.RoundToInt((s.value - Parlaklik.Varsayilan) * 10f).ToString("+0;-0;0");
        return s.maxValue <= 1.001f ? Dil.F("%{0}", Mathf.RoundToInt(s.value * 100f)) : s.value.ToString("0.00", CultureInfo.InvariantCulture) + "x";
    }

    // sahnedeki ayar panelini (menü ya da oyun; önizlemede kopyasını) giydirir. degerler: kaydırıcı -> değer yazısı (null = sadece görünüm)
    public static void PaneliGiydir(RectTransform panel, Dictionary<Slider, TextMeshProUGUI> degerler)
    {
        if (panel == null || panel.Find("Bolum_SES") != null) return;
        var baslik = panel.Find("Baslik") != null ? panel.Find("Baslik").GetComponent<TextMeshProUGUI>() : null;
        TMP_FontAsset font = baslik != null ? baslik.font : null;
        if (baslik != null) baslik.characterSpacing = 5f;
        ParlaklikSatiriKur(panel);
        // 05.12: tam ekran gereksiz bulundu (oyun hep tam ekran); yerine dil satırı
        var tamEkran = panel.Find("FullScreen");
        if (tamEkran != null) Object.DestroyImmediate(tamEkran.gameObject);
        DilSatiriKur(panel);
        // 24.11: bölüm başlığı ve satırlar sıkıldı (TUŞLAR + parlaklık sığsın, 768 yükseklikte de)
        const float ustPay = 112f, baslikBoy = 28f, satirAdim = 52f, bolumArasi = 6f, dugmeBoy = 54f;
        int satirSayisi = 0;
        foreach (var b in Bolumler) foreach (var s in b.satirlar) if (panel.Find(s) != null) satirSayisi++;
        float tusBoy = Mathf.Ceil(TusSirasi.Length / 2f) * TusSatirAdim;
        float boy = ustPay + Bolumler.Length * baslikBoy + satirSayisi * satirAdim + tusBoy + (Bolumler.Length - 1) * bolumArasi + 20f + dugmeBoy + 30f;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, boy);
        // satır eklenince panel yarım satır aşağı kayıyordu (SatirCogalt): ekranın ortasında dursun (21:9'da alttan taşmasın)
        panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, 0f);
        float ust = boy * 0.5f;
        Yerlestir(panel.Find("Baslik"), ust - 62f);
        Yerlestir(panel.Find("Ayirac"), ust - 112f);
        float cur = ust - ustPay;
        foreach (var (ad, satirlar) in Bolumler)
        {
            BolumBasligi(panel, ad, font, cur - baslikBoy * 0.5f);
            cur -= baslikBoy;
            if (satirlar.Length == 0) { TuslarBolumu(panel, font, cur); cur -= tusBoy + bolumArasi; continue; }
            foreach (string s in satirlar)
            {
                var satir = panel.Find(s) as RectTransform;
                if (satir == null) continue;
                satir.anchoredPosition = new Vector2(satir.anchoredPosition.x, cur - satirAdim * 0.5f + 2f);
                cur -= satirAdim;
                SatiriGiydir(satir, font, degerler);
            }
            cur -= bolumArasi;
        }
        // alt düğmeler: SIFIRLA / KAYDET (amber) / KAPAT, panelin altına yaslı
        float dy = -ust + 30f + dugmeBoy * 0.5f;
        var dugmeler = new[]
        {
            ("Default", MenuDugmesi.Tur.Kucuk, MenuDugmesi.Simge.Sifirla, "SIFIRLA"), ("Save", MenuDugmesi.Tur.KucukBirincil, MenuDugmesi.Simge.Kaydet, "KAYDET"),
            ("Close", MenuDugmesi.Tur.Kucuk, MenuDugmesi.Simge.Geri, "KAPAT"),
        };
        for (int i = 0; i < dugmeler.Length; i++)
        {
            var (ad, tur, simge, yazi) = dugmeler[i];
            var d = panel.Find(ad) as RectTransform;
            if (d == null) continue;
            d.anchoredPosition = new Vector2(d.anchoredPosition.x, dy);
            var t = d.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) { t.text = Dil.T(yazi); t.margin = Vector4.zero; }
            if (d.TryGetComponent(out Button b)) MenuDugmesi.Kur(b, tur, simge, i, font);
        }
        // sahnede kayıtlı Türkçe etiketler (oyunda DilTarayici sahne açılırken çevirir; menü önizlemesinde burada)
        if (Dil.Ingilizce) DilTarayici.Cevir(panel.gameObject, Dil.Kod.EN);
    }

    // dil satırı: grafik kalitesi satırının kopyası (< TÜRKÇE >); okları SettingsManager bağlar, etiket iki dilde de okunur
    static void DilSatiriKur(RectTransform panel)
    {
        if (panel.Find("Dil") != null) return;
        var ornek = panel.Find("GrafikKalitesi") as RectTransform;
        if (ornek == null) return;
        var yeni = Object.Instantiate(ornek, panel);
        yeni.name = "Dil";
        foreach (var t in yeni.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t.transform.parent != yeni) continue;
            t.text = t.name == "Deger" ? Dil.Ad(Dil.Aktif) : "Dil / Language";
        }
        foreach (string ad in new[] { "Onceki", "Sonraki" })
        {
            var o = yeni.Find(ad);
            if (o == null || !o.TryGetComponent(out Button b)) continue;
            // kopyalanan kalite okları kaliteyi değiştirmesin
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++) b.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            b.onClick.RemoveAllListeners();
        }
    }

    static void Yerlestir(Transform t, float y)
    {
        if (t is RectTransform r) r.anchoredPosition = new Vector2(r.anchoredPosition.x, y);
    }

    // kaydırıcı biraz kısalır, sağına değer yazısı; tam ekran kutusu ve kalite okları kaydırıcının yeni ucuna
    static void SatiriGiydir(RectTransform satir, TMP_FontAsset font, Dictionary<Slider, TextMeshProUGUI> degerler)
    {
        const float sliderX = 125f, sliderEn = 290f, sagUc = 270f;
        var etiket = satir.Find("Text (TMP)") != null ? satir.Find("Text (TMP)").GetComponent<TextMeshProUGUI>() : null;
        if (etiket != null) { etiket.fontSizeMax = 22f; etiket.fontSize = 22f; etiket.characterSpacing = 1f; }
        var slider = satir.GetComponentInChildren<Slider>(true);
        if (slider != null)
        {
            var sr = (RectTransform)slider.transform;
            sr.anchoredPosition = new Vector2(sliderX, sr.anchoredPosition.y);
            sr.sizeDelta = new Vector2(sliderEn, sr.sizeDelta.y);
            var deger = Yazi(satir, "Deger", DegerYazisi(slider), font, 16f, Celik, new Vector2(340f, 0f), new Vector2(72f, 30f), TextAlignmentOptions.MidlineRight, new Vector2(1f, 0.5f));
            if (degerler != null) degerler[slider] = deger;
        }
        var toggle = satir.Find("Toggle") as RectTransform;
        if (toggle != null) toggle.anchoredPosition = new Vector2(sagUc - toggle.rect.width * 0.5f, toggle.anchoredPosition.y);
        var sonraki = satir.Find("Sonraki") as RectTransform;
        var onceki = satir.Find("Onceki") as RectTransform;
        var kalite = satir.Find("Deger") as RectTransform;
        if (sonraki != null && onceki != null && kalite != null && slider == null)
        {
            float x1 = sagUc - sonraki.rect.width * 0.5f, x0 = onceki.anchoredPosition.x;
            sonraki.anchoredPosition = new Vector2(x1, sonraki.anchoredPosition.y);
            kalite.anchoredPosition = new Vector2((x0 + x1) * 0.5f, kalite.anchoredPosition.y);
            kalite.sizeDelta = new Vector2(x1 - x0 - sonraki.rect.width - 12f, kalite.sizeDelta.y);
        }
    }

    // amber küçük başlık + sağına doğru ince çizgi
    static void BolumBasligi(RectTransform panel, string ad, TMP_FontAsset font, float y)
    {
        var t = Yazi(panel, "Bolum_" + ad, Dil.T(ad), font, 14f, Amber, new Vector2(-330f, y), new Vector2(240f, 22f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f));
        t.fontStyle = FontStyles.Bold;
        t.characterSpacing = 7f;
        t.ForceMeshUpdate();
        float x = -330f + t.preferredWidth + 14f;
        var go = new GameObject("BolumCizgi_" + ad, typeof(RectTransform)) { layer = panel.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(panel, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(340f - x, 1f);
        var im = go.AddComponent<Image>();
        im.color = new Color(1f, 1f, 1f, 0.08f);
        im.raycastTarget = false;
    }

    // parlaklık: genel ses satırının kopyası (sahnede yok; menü önizlemesinde de kurulur)
    static void ParlaklikSatiriKur(RectTransform panel)
    {
        if (panel.Find("Parlaklik") != null) return;
        var ornek = panel.Find("General_Audio") as RectTransform;
        if (ornek == null) return;
        var yeni = Object.Instantiate(ornek, panel);
        yeni.name = "Parlaklik";
        var deger = yeni.Find("Deger");
        if (deger != null) Object.DestroyImmediate(deger.gameObject);
        var etiket = yeni.Find("Text (TMP)") != null ? yeni.Find("Text (TMP)").GetComponent<TextMeshProUGUI>() : null;
        if (etiket != null) etiket.text = Dil.T("Parlaklık");
        var s = yeni.GetComponentInChildren<Slider>(true);
        if (s != null)
        {
            // kopyalanan genel ses kaydırıcısının sahnedeki bağlantısı parlaklığı değiştirirken sesi de oynatmasın
            for (int i = 0; i < s.onValueChanged.GetPersistentEventCount(); i++) s.onValueChanged.SetPersistentListenerState(i, UnityEventCallState.Off);
            s.onValueChanged.RemoveAllListeners(); s.minValue = 0f; s.maxValue = 1f; s.SetValueWithoutNotify(Parlaklik.Deger);
        }
    }

    // tuşlar: iki sütun, her hücrede eylem adı + tuş düğmesi (tıkla, yeni tuşa bas); çalışma anında ve önizlemede kurulur
    static void TuslarBolumu(RectTransform panel, TMP_FontAsset font, float ust)
    {
        if (panel.Find("TusHucre_0") != null) return;
        Sprite dolgu = MenuDugmesi.Pahli(8, 0f, 0f), cerceve = MenuDugmesi.Pahli(8, 1.6f, 0f);
        for (int i = 0; i < TusSirasi.Length; i++)
        {
            var e = TusSirasi[i];
            int sutun = i % 2, sira = i / 2;
            float x = sutun == 0 ? -330f : 20f, y = ust - TusSatirAdim * (sira + 0.5f);
            var hucre = new GameObject("TusHucre_" + i, typeof(RectTransform)) { layer = panel.gameObject.layer };
            var hr = (RectTransform)hucre.transform;
            hr.SetParent(panel, false);
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f);
            hr.pivot = new Vector2(0f, 0.5f);
            hr.anchoredPosition = new Vector2(x, y);
            hr.sizeDelta = new Vector2(310f, 40f);
            // tuş düğmesi genişledi: EN "MIDDLE CLICK" 104'lük düğmede 12 punta iniyordu
            var ad = Yazi(hr, "Ad", Dil.T(Tuslar.Adlar[(int)e]), font, 19f, new Color(0.92f, 0.94f, 0.96f), new Vector2(0f, 0f), new Vector2(176f, 34f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f));
            ad.rectTransform.anchorMin = ad.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ad.characterSpacing = 1f;
            ad.enableAutoSizing = true; ad.fontSizeMax = 19f; ad.fontSizeMin = 13f;
            // tuş düğmesi: pahlı koyu levha + amber çerçeve, içinde tuş adı
            var d = new GameObject("Tus", typeof(RectTransform)) { layer = panel.gameObject.layer };
            var dr = (RectTransform)d.transform;
            dr.SetParent(hr, false);
            dr.anchorMin = dr.anchorMax = new Vector2(0f, 0.5f);
            dr.pivot = new Vector2(1f, 0.5f);
            dr.anchoredPosition = new Vector2(310f, 0f);
            dr.sizeDelta = new Vector2(128f, 36f);
            var zemin = d.AddComponent<Image>();
            zemin.sprite = dolgu; zemin.type = Image.Type.Sliced; zemin.color = new Color(0.08f, 0.1f, 0.12f, 0.95f);
            var cg = new GameObject("Cerceve", typeof(RectTransform)) { layer = panel.gameObject.layer };
            var cr = (RectTransform)cg.transform;
            cr.SetParent(dr, false);
            cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = cr.offsetMax = Vector2.zero;
            var ci = cg.AddComponent<Image>();
            ci.sprite = cerceve; ci.type = Image.Type.Sliced; ci.color = new Color(Amber.r, Amber.g, Amber.b, 0.85f); ci.raycastTarget = false;
            var t = Yazi(dr, "Harf", Tuslar.Ad(e), font, 17f, Amber, Vector2.zero, new Vector2(120f, 34f), TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f));
            t.fontStyle = FontStyles.Bold; t.characterSpacing = 2f;
            t.enableAutoSizing = true; t.fontSizeMax = 17f; t.fontSizeMin = 10f;
            TusRozeti.Bagla(t, e);
            var b = d.AddComponent<Button>();
            b.targetGraphic = zemin;
            var renk = b.colors; renk.highlightedColor = new Color(1.25f, 1.2f, 1.1f); renk.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = renk;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var at = d.AddComponent<TusAtama>();
            at.eylem = e; at.yazi = t; at.cerceve = ci;
        }
    }

    static TextMeshProUGUI Yazi(Transform ust, string ad, string metin, TMP_FontAsset font, float px, Color renk, Vector2 konum, Vector2 boyut, TextAlignmentOptions hiza, Vector2 pivot)
    {
        var go = new GameObject(ad, typeof(RectTransform)) { layer = ust.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = pivot;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = px;
        t.color = renk;
        t.alignment = hiza;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // 1 = dürbünde zoom oranında düşmüş hassasiyet (ekranda normal görüşle aynı his)
    void DurbunUygula(float deger, bool arayuz)
    {
        durbunHassasiyeti = Mathf.Clamp(deger, DURBUN_EN_AZ, DURBUN_EN_COK);
        if (arayuz && durbunSlider != null) { durbunSlider.SetValueWithoutNotify(durbunHassasiyeti); DegerleriYaz(); }
    }

    void ApplyAll(float master, float music, float sfx, float sens, int kaliteSeviyesi)
    {
        ApplyMaster(master);
        ApplyMusic(music);
        ApplySfx(sfx);
        ApplySensitivity(sens);
        KaliteUygula(kaliteSeviyesi);
    }

    void UpdateUIFromValues(float master, float music, float sfx, float sens, int kaliteSeviyesi)
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(master);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);
        kalite = kaliteSeviyesi;
        KaliteYazisi();
        DegerleriYaz();
    }

    // sürüklerken hemen uygula, Kaydet'e basınca kalıcı olsun
    void ApplyMaster(float value) { if (audioMixer != null) audioMixer.SetFloat("MasterVolume", LinearToDecibel(value)); }
    void ApplyMusic(float value) { if (audioMixer != null) audioMixer.SetFloat("MusicVolume", LinearToDecibel(value)); }
    void ApplySfx(float value) { if (audioMixer != null) audioMixer.SetFloat("SFXVolume", LinearToDecibel(value)); }
    void ApplySensitivity(float value) => mouseSensitivity = Mathf.Clamp(value, HASSASIYET_EN_AZ, HASSASIYET_EN_COK);

    public void KaliteOnceki() => KaliteUygula(kalite - 1);
    public void KaliteSonraki() => KaliteUygula(kalite + 1);

    void KaliteUygula(int seviye)
    {
        kalite = Mathf.Clamp(seviye, 0, QualitySettings.names.Length - 1);
        if (QualitySettings.GetQualityLevel() != kalite) QualitySettings.SetQualityLevel(kalite, true);
        KaliteYazisi();
    }

    void KaliteYazisi()
    {
        if (kaliteYazi == null) return;
        kaliteYazi.text = kalite < KaliteAdlari.Length && QualitySettings.names.Length == KaliteAdlari.Length
            ? Dil.T(KaliteAdlari[kalite]) : QualitySettings.names[Mathf.Clamp(kalite, 0, QualitySettings.names.Length - 1)].ToUpperInvariant();
    }

    public void SaveSettings()
    {
        if (masterSlider != null) savedMaster = masterSlider.value;
        if (musicSlider != null) savedMusic = musicSlider.value;
        if (sfxSlider != null) savedSfx = sfxSlider.value;
        if (sensitivitySlider != null) savedSensitivity = sensitivitySlider.value;
        if (durbunSlider != null) savedDurbun = durbunSlider.value;
        savedKalite = kalite;

        PlayerPrefs.SetFloat("GenelSes", savedMaster);
        PlayerPrefs.SetFloat("MuzikSesi", savedMusic);
        PlayerPrefs.SetFloat("EfektSesi", savedSfx);
        PlayerPrefs.SetFloat("FareHassasiyeti", savedSensitivity);
        PlayerPrefs.SetFloat("DurbunHassasiyeti", savedDurbun);
        PlayerPrefs.SetInt("GrafikKalitesi", savedKalite);
        if (parlaklikSlider != null) savedParlaklik = parlaklikSlider.value;
        PlayerPrefs.SetFloat("Parlaklik", savedParlaklik);
        PlayerPrefs.Save();
        Tuslar.Kaydet();
        // dil: kaydedilince kalıcı; ana menüde menü yeni dille baştan kurulur (sayılı yazılar da), panel açık gelir
        bool dilDegisti = kayitliDil != secilenDil;
        kayitliDil = secilenDil;
        Dil.Ayarla(secilenDil, true);
        if (dilDegisti && Application.isPlaying && FindObjectOfType<AnaMenu>() != null)
        {
            DilYenilemesi = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void ResetToDefaults()
    {
        int k = varsayilanKalite >= 0 ? varsayilanKalite : QualitySettings.GetQualityLevel();
        UpdateUIFromValues(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, k);
        ApplyAll(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, k);
        DurbunUygula(DEFAULT_DURBUN, true);
        // 24.11: parlaklık ortaya, tuşlar varsayılana (fener G, incele F ...)
        if (parlaklikSlider != null) parlaklikSlider.SetValueWithoutNotify(Parlaklik.Varsayilan);
        Parlaklik.Uygula(Parlaklik.Varsayilan);
        Tuslar.Sifirla();
        DegerleriYaz();
        SaveSettings();
    }

    // Kapat'a basınca kaydedilmemiş ayarları geri al
    public void RevertToSaved()
    {
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedKalite);
        DurbunUygula(savedDurbun, true);
        // kaydedilmemiş dil seçimi geri
        secilenDil = kayitliDil;
        Dil.Ayarla(secilenDil, false);
        if (dilYazi != null) dilYazi.text = Dil.Ad(secilenDil);
        if (parlaklikSlider != null) parlaklikSlider.SetValueWithoutNotify(savedParlaklik);
        Parlaklik.Uygula(savedParlaklik);
        Tuslar.GeriAl();
        DegerleriYaz();
    }

    float LinearToDecibel(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(linear) * 20f;
    }
}
