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
        Goster(anaPanel);
        if (enIyiYazi != null)
        {
            int enIyi = Kaynaklar.Al(Kaynaklar.EnIyiDalga);
            enIyiYazi.text = enIyi > 0 ? "EN İYİ: DALGA " + enIyi : "";
        }
    }

    void Update()
    {
        if (arkaPlan != null)
        {
            float t = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(1f, yakinlasmaSuresi) * 2f * Mathf.PI);
            arkaPlan.localScale = Vector3.one * (1f + yakinlasma * t);
            arkaPlan.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 0.05f) * 18f, 0f);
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
            if (yuklemeYazi != null) yuklemeYazi.text = "YÜKLENİYOR  " + Mathf.RoundToInt(oran * 100f) + "%";
            yield return null;
        }
    }

    static readonly string[] Ipuclari =
    {
        "İpucu: Y tuşu can kitiyle savunmayı onarır. Can kitlerini kritik anlar için sakla.",
        "İpucu: Her dalga kaydedilir, sonraki dalgada klonun seninle savaşır. Yanında savaşırsan REZONANS ile güçlenir.",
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
        if (etkin == null) return;
        SesCalar.Cal2B(onay ? etkin.onaySesi : etkin.uzerineSesi, onay ? 0.55f : 0.3f);
    }
}
