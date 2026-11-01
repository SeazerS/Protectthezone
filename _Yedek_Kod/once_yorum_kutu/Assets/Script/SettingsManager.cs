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
    public Toggle fullscreenToggle;

    [Header("Grafik kalitesi (istege bagli)")]
    [Tooltip("Secili kalite seviyesinin adi; < > dugmeleri KaliteOnceki / KaliteSonraki'ye baglanir.")]
    public TextMeshProUGUI kaliteYazi;

    const float DEFAULT_VOLUME = 1f;
    const float DEFAULT_SENSITIVITY = 1f;
    const bool DEFAULT_FULLSCREEN = true;
    static readonly string[] KaliteAdlari = { "ÇOK DÜŞÜK", "DÜŞÜK", "ORTA", "YÜKSEK", "ÇOK YÜKSEK", "ULTRA" };
    // Projenin kendi varsayilan kalitesi (oturumda ilk okunan) - "Varsayilana Don" buna doner.
    static int varsayilanKalite = -1;

    // Baska scriptler (ornegin mouselook) buradan okuyabilir: SettingsManager.mouseSensitivity
    public static float mouseSensitivity = 1f;

    // En son KAYDEDILMIS degerler - Kapat (kaydetmeden) buraya doner
    float savedMaster, savedMusic, savedSfx, savedSensitivity;
    bool savedFullscreen;
    int savedKalite, kalite;

    void Start()
    {
        if (varsayilanKalite < 0) varsayilanKalite = QualitySettings.GetQualityLevel();
        savedMaster = PlayerPrefs.GetFloat("GenelSes", DEFAULT_VOLUME);
        savedMusic = PlayerPrefs.GetFloat("MuzikSesi", DEFAULT_VOLUME);
        savedSfx = PlayerPrefs.GetFloat("EfektSesi", DEFAULT_VOLUME);
        savedSensitivity = PlayerPrefs.GetFloat("FareHassasiyeti", DEFAULT_SENSITIVITY);
        savedFullscreen = PlayerPrefs.GetInt("TamEkran", DEFAULT_FULLSCREEN ? 1 : 0) == 1;
        savedKalite = Mathf.Clamp(PlayerPrefs.GetInt("GrafikKalitesi", varsayilanKalite), 0, QualitySettings.names.Length - 1);

        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(ApplyMaster);
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(ApplyMusic);
        if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(ApplySfx);
        if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(ApplyFullscreen);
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

    // --- Canli onizleme: her surukleyiste hemen uygulanir, PlayerPrefs'e YAZILMAZ ---
    void ApplyMaster(float value) { if (audioMixer != null) audioMixer.SetFloat("MasterVolume", LinearToDecibel(value)); }
    void ApplyMusic(float value) { if (audioMixer != null) audioMixer.SetFloat("MusicVolume", LinearToDecibel(value)); }
    void ApplySfx(float value) { if (audioMixer != null) audioMixer.SetFloat("SFXVolume", LinearToDecibel(value)); }
    void ApplySensitivity(float value) => mouseSensitivity = value;
    void ApplyFullscreen(bool value) => Screen.fullScreen = value;

    // --- Grafik kalitesi: < > dugmelerine bagla (hemen uygulanir, Kaydet ile kalici olur) ---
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

    // --- "Kaydet" butonuna bagla ---
    public void SaveSettings()
    {
        if (masterSlider != null) savedMaster = masterSlider.value;
        if (musicSlider != null) savedMusic = musicSlider.value;
        if (sfxSlider != null) savedSfx = sfxSlider.value;
        if (sensitivitySlider != null) savedSensitivity = sensitivitySlider.value;
        if (fullscreenToggle != null) savedFullscreen = fullscreenToggle.isOn;
        savedKalite = kalite;

        PlayerPrefs.SetFloat("GenelSes", savedMaster);
        PlayerPrefs.SetFloat("MuzikSesi", savedMusic);
        PlayerPrefs.SetFloat("EfektSesi", savedSfx);
        PlayerPrefs.SetFloat("FareHassasiyeti", savedSensitivity);
        PlayerPrefs.SetInt("TamEkran", savedFullscreen ? 1 : 0);
        PlayerPrefs.SetInt("GrafikKalitesi", savedKalite);
        // Normalde oyun kapanirken yazilir; oyun cokerse / gorev yoneticisinden kapatilirsa ayarlar kaybolmasin.
        PlayerPrefs.Save();
    }

    // --- "Varsayilana Don" butonuna bagla ---
    public void ResetToDefaults()
    {
        int k = varsayilanKalite >= 0 ? varsayilanKalite : QualitySettings.GetQualityLevel();
        UpdateUIFromValues(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN, k);
        ApplyAll(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN, k);
        SaveSettings();
    }

    // --- "Kapat" butonuna EK bir OnClick olarak bagla ---
    public void RevertToSaved()
    {
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen, savedKalite);
    }

    float LinearToDecibel(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(linear) * 20f;
    }
}
