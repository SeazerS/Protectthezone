using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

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
    public Toggle fullscreenToggle;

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
    const bool DEFAULT_FULLSCREEN = true;
    // kayıtlı eski ayarlar bir kez yeni varsayılanlara çekilsin (başlangıç da yarıda açılsın)
    const int AYAR_SURUMU = 2;
    static readonly string[] KaliteAdlari = { "ÇOK DÜŞÜK", "DÜŞÜK", "ORTA", "YÜKSEK", "ÇOK YÜKSEK", "ULTRA" };
    static int varsayilanKalite = -1;

    public static float mouseSensitivity = 1f;
    // dürbündeki ek çarpan (zoom oranının üstüne)
    public static float durbunHassasiyeti = 0.85f;

    float savedMaster, savedMusic, savedSfx, savedSensitivity, savedDurbun;
    bool savedFullscreen;
    int savedKalite, kalite;

    void Start()
    {
        if (varsayilanKalite < 0) varsayilanKalite = QualitySettings.GetQualityLevel();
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
        savedFullscreen = PlayerPrefs.GetInt("TamEkran", DEFAULT_FULLSCREEN ? 1 : 0) == 1;
        savedKalite = Mathf.Clamp(PlayerPrefs.GetInt("GrafikKalitesi", varsayilanKalite), 0, QualitySettings.names.Length - 1);

        DuzeniKur();
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        DurbunUygula(savedDurbun, true);

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(ApplyMaster);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(ApplyMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(ApplySfx);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
        if (durbunSlider != null) durbunSlider.onValueChanged.AddListener(v => DurbunUygula(v, false));
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(ApplyFullscreen);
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
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(DEFAULT_FULLSCREEN);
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
        if (yazi != null) yazi.text = "Dürbün Hassasiyeti";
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

    // 1 = dürbünde zoom oranında düşmüş hassasiyet (ekranda normal görüşle aynı his)
    void DurbunUygula(float deger, bool arayuz)
    {
        durbunHassasiyeti = Mathf.Clamp(deger, DURBUN_EN_AZ, DURBUN_EN_COK);
        if (arayuz && durbunSlider != null) durbunSlider.SetValueWithoutNotify(durbunHassasiyeti);
    }

    void ApplyAll(float master, float music, float sfx, float sens, bool fullscreen, int kaliteSeviyesi)
    {
        ApplyMaster(master);
        ApplyMusic(music);
        ApplySfx(sfx);
        ApplySensitivity(sens);
        Screen.fullScreen = fullscreen;
        KaliteUygula(kaliteSeviyesi);
    }

    void UpdateUIFromValues(float master, float music, float sfx, float sens, bool fullscreen, int kaliteSeviyesi)
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(master);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        kalite = kaliteSeviyesi;
        KaliteYazisi();
    }

    // sürüklerken hemen uygula, Kaydet'e basınca kalıcı olsun
    void ApplyMaster(float value) { if (audioMixer != null) audioMixer.SetFloat("MasterVolume", LinearToDecibel(value)); }
    void ApplyMusic(float value) { if (audioMixer != null) audioMixer.SetFloat("MusicVolume", LinearToDecibel(value)); }
    void ApplySfx(float value) { if (audioMixer != null) audioMixer.SetFloat("SFXVolume", LinearToDecibel(value)); }
    void ApplySensitivity(float value) => mouseSensitivity = Mathf.Clamp(value, HASSASIYET_EN_AZ, HASSASIYET_EN_COK);
    void ApplyFullscreen(bool value) => Screen.fullScreen = value;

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
            ? KaliteAdlari[kalite] : QualitySettings.names[Mathf.Clamp(kalite, 0, QualitySettings.names.Length - 1)].ToUpperInvariant();
    }

    public void SaveSettings()
    {
        if (masterSlider != null) savedMaster = masterSlider.value;
        if (musicSlider != null) savedMusic = musicSlider.value;
        if (sfxSlider != null) savedSfx = sfxSlider.value;
        if (sensitivitySlider != null) savedSensitivity = sensitivitySlider.value;
        if (durbunSlider != null) savedDurbun = durbunSlider.value;
        if (fullscreenToggle != null) savedFullscreen = fullscreenToggle.isOn;
        savedKalite = kalite;

        PlayerPrefs.SetFloat("GenelSes", savedMaster);
        PlayerPrefs.SetFloat("MuzikSesi", savedMusic);
        PlayerPrefs.SetFloat("EfektSesi", savedSfx);
        PlayerPrefs.SetFloat("FareHassasiyeti", savedSensitivity);
        PlayerPrefs.SetFloat("DurbunHassasiyeti", savedDurbun);
        PlayerPrefs.SetInt("TamEkran", savedFullscreen ? 1 : 0);
        PlayerPrefs.SetInt("GrafikKalitesi", savedKalite);
        PlayerPrefs.Save();
    }

    public void ResetToDefaults()
    {
        int k = varsayilanKalite >= 0 ? varsayilanKalite : QualitySettings.GetQualityLevel();
        UpdateUIFromValues(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN, k);
        ApplyAll(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN, k);
        DurbunUygula(DEFAULT_DURBUN, true);
        SaveSettings();
    }

    // Kapat'a basınca kaydedilmemiş ayarları geri al
    public void RevertToSaved()
    {
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        DurbunUygula(savedDurbun, true);
    }

    float LinearToDecibel(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(linear) * 20f;
    }
}
