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

    const float DEFAULT_VOLUME = 1f;
    const float DEFAULT_SENSITIVITY = 1f;
    const bool DEFAULT_FULLSCREEN = true;

    // Baska scriptler (ornegin mouselook) buradan okuyabilir: SettingsManager.mouseSensitivity
    public static float mouseSensitivity = 1f;

    // En son KAYDEDILMIS degerler - Kapat (kaydetmeden) buraya doner
    float savedMaster, savedMusic, savedSfx, savedSensitivity;
    bool savedFullscreen;

    void Start()
    {
        savedMaster = PlayerPrefs.GetFloat("GenelSes", DEFAULT_VOLUME);
        savedMusic = PlayerPrefs.GetFloat("MuzikSesi", DEFAULT_VOLUME);
        savedSfx = PlayerPrefs.GetFloat("EfektSesi", DEFAULT_VOLUME);
        savedSensitivity = PlayerPrefs.GetFloat("FareHassasiyeti", DEFAULT_SENSITIVITY);
        savedFullscreen = PlayerPrefs.GetInt("TamEkran", DEFAULT_FULLSCREEN ? 1 : 0) == 1;

        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen);

        masterSlider.onValueChanged.AddListener(ApplyMaster);
        musicSlider.onValueChanged.AddListener(ApplyMusic);
        sfxSlider.onValueChanged.AddListener(ApplySfx);
        sensitivitySlider.onValueChanged.AddListener(ApplySensitivity);
        fullscreenToggle.onValueChanged.AddListener(ApplyFullscreen);
    }

    void ApplyAll(float master, float music, float sfx, float sens, bool fullscreen)
    {
        ApplyMaster(master);
        ApplyMusic(music);
        ApplySfx(sfx);
        ApplySensitivity(sens);
        Screen.fullScreen = fullscreen;
    }

    void UpdateUIFromValues(float master, float music, float sfx, float sens, bool fullscreen)
    {
        masterSlider.SetValueWithoutNotify(master);
        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);
        sensitivitySlider.SetValueWithoutNotify(sens);
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
    }

    // --- Canli onizleme: her surukleyiste hemen uygulanir, PlayerPrefs'e YAZILMAZ ---
    void ApplyMaster(float value) => audioMixer.SetFloat("MasterVolume", LinearToDecibel(value));
    void ApplyMusic(float value) => audioMixer.SetFloat("MusicVolume", LinearToDecibel(value));
    void ApplySfx(float value) => audioMixer.SetFloat("SFXVolume", LinearToDecibel(value));
    void ApplySensitivity(float value) => mouseSensitivity = value;
    void ApplyFullscreen(bool value) => Screen.fullScreen = value;

    // --- "Kaydet" butonuna bagla ---
    public void SaveSettings()
    {
        savedMaster = masterSlider.value;
        savedMusic = musicSlider.value;
        savedSfx = sfxSlider.value;
        savedSensitivity = sensitivitySlider.value;
        savedFullscreen = fullscreenToggle.isOn;

        PlayerPrefs.SetFloat("GenelSes", savedMaster);
        PlayerPrefs.SetFloat("MuzikSesi", savedMusic);
        PlayerPrefs.SetFloat("EfektSesi", savedSfx);
        PlayerPrefs.SetFloat("FareHassasiyeti", savedSensitivity);
        PlayerPrefs.SetInt("TamEkran", savedFullscreen ? 1 : 0);
    }

    // --- "Varsayilana Don" butonuna bagla ---
    public void ResetToDefaults()
    {
        UpdateUIFromValues(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN);
        ApplyAll(DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_VOLUME, DEFAULT_SENSITIVITY, DEFAULT_FULLSCREEN);
        SaveSettings();
    }

    // --- "Kapat" butonuna EK bir OnClick olarak bagla ---
    public void RevertToSaved()
    {
        UpdateUIFromValues(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen);
        ApplyAll(savedMaster, savedMusic, savedSfx, savedSensitivity, savedFullscreen);
    }

    float LinearToDecibel(float linear)
    {
        if (linear <= 0.0001f) return -80f;
        return Mathf.Log10(linear) * 20f;
    }
}