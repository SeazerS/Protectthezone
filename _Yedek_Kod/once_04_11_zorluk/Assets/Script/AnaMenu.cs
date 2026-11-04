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
        // başlık: PROTECT THE / dev ZONE, çarparak iner
        MenuBasligi.Kur(anaPanel);
        // arka plan: ateş, lambalar, kıvılcım, kül, duman
        MenuArkaPlan.Kur(arkaPlan);
        Goster(anaPanel);
        if (enIyiYazi != null) enIyiYazi.text = ToplamSatiri();
        HaritaRozetleri();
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

    // harita kartlarının resmine o haritanın rekoru: temizlendiyse en iyi süre, değilse en ileri dalga
    void HaritaRozetleri()
    {
        if (haritaPanel == null) return;
        foreach (var (kartAdi, sahne) in Kartlar)
        {
            Transform kart = haritaPanel.transform.Find(kartAdi);
            RectTransform resim = kart != null ? kart.Find("Resim") as RectTransform : null;
            string metin = RozetMetni(sahne);
            if (resim == null || metin == null || resim.Find("Rekor") != null) continue;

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
        "İpucu: Kırmızı varilleri ve gaz tüplerini vur. Alev alıp patlar, yanındaki zombileri uçurur.",
        "İpucu: Varil, kutu ve bidonları yürüyerek itebilirsin; vurduğun eşya da sarsılıp devrilir.",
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
