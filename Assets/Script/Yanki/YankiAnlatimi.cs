using TMPro;
using UnityEngine;
using UnityEngine.UI;

// yankı protokolünü oyuncuya oyun içinde anlatan kısa kartlar (sağ üstte, KAYIT panelinin altında)
public class YankiAnlatimi : MonoBehaviour
{
    // kaç oyunda gösterildi; ilk birkaç oyundan sonra çıkmıyor
    public const string Anahtar = "YankiAnlatimi";
    public const int AzamiOyun = 3;
    const float Genislik = 480f;

    // oturum boyunca (TEKRAR OYNA'da aynı kart tekrar çıkmasın), menüden yeni oyunda sıfırlanır
    static bool sayildi, oturumAcik, kayitAnlatildi, klonAnlatildi, kayipAnlatildi;

    static readonly Color Mavi = new Color32(0x6F, 0xE3, 0xFF, 0xFF);
    static readonly Color Kirmizi = new Color32(0xFF, 0x6A, 0x5A, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    const string Kayit = "BU DALGA KAYDEDİLİYOR";
    static readonly string[] KayitMaddeleri =
    {
        "Yürüdüğün yol, nişanın, atışların ve bombaların kaydediliyor (sağ üstte KAYIT).",
        "Sonraki dalgada kaydın mavi bir hologram, yankın olarak döner ve aynısını yapar.",
        "İyi oyna: sana yardım edecek olan bu kayıt.",
    };
    const string Klon = "YANKIN SAHADA";
    static readonly string[] KlonMaddeleri =
    {
        "Mavi hologram önceki dalgadaki halin: aynı yoldan yürür, aynı anda ateş eder.",
        "İsabet ettirdiğin atışları tekrarlar, ıskaladıklarını o da ıskalar.",
        "Yanında savaş (7 m): REZONANS, yankı beyaz parlar ve %50 daha sert vurur.",
        "B (İKMAL) hattı zayıfladıkça yankı da zayıflar. Kalan süresi sağ üstte.",
    };
    const string Kayip = "KAYIP YANKI";
    static readonly string[] KayipMaddeleri =
    {
        "Kırmızı hologram, 1. dalgada kaybettiğin deneme: önceki dalga kaydı olmadığı için o geldi, seninle savaşır.",
        "Bu sefer daha iyisini kaydet: sonraki dalgada yanında mavi yankın olacak.",
    };

    GameManager gm;
    YankiProtokolu protokol;
    RectTransform kart;
    CanvasGroup grup;
    Image serit;
    TextMeshProUGUI ust, baslik, govde, alt;
    float bekleme = -1f, gecen, sure;
    // yankıyı anlatan kart molada çıkıp yankı gelmeden kapanıyordu: yankı sahaya çıkana kadar bekler
    bool yankiBekliyor;

    // kart ekrandayken yıldız hedefleri gizlenir (ikisi sağ üstte üst üste biniyordu); yankıyı beklerken kart etkin ama görünmez
    public bool KartGorunur => kart != null && kart.gameObject.activeSelf && grup != null && grup.alpha > 0.01f;

    public static void Sifirla()
    {
        sayildi = oturumAcik = kayitAnlatildi = klonAnlatildi = kayipAnlatildi = false;
    }

    // ilk dalga başladığında sayılır: ilk AzamiOyun oyunda açık
    static bool Acik()
    {
        if (sayildi) return oturumAcik;
        sayildi = true;
        int n = PlayerPrefs.GetInt(Anahtar, 0);
        oturumAcik = n < AzamiOyun;
        if (oturumAcik)
        {
            PlayerPrefs.SetInt(Anahtar, n + 1);
            PlayerPrefs.Save();
        }
        return oturumAcik;
    }

    void Awake()
    {
        gm = GetComponent<GameManager>();
        protokol = GetComponent<YankiProtokolu>();
    }

    // GameManager her dalga başında çağırıyor; duyuru bu kadar saniye ekranda kalıyor
    public void DalgaBasladi(int dalga, int yankiSayisi, bool kayipYanki, float duyuruSuresi)
    {
        // YALNIZ kuralında protokol yok, anlatım da yok (sayaç da harcanmasın)
        if (Zorluk.Simdiki.yankiKapali) return;
        if (!Acik()) return;
        // büyük duyuru bitince: üstüne binmesin
        float gecikme = duyuruSuresi + 0.3f;
        if (yankiSayisi > 0 && kayipYanki && !kayipAnlatildi)
        {
            kayipAnlatildi = true;
            Goster(Kayip, KayipMaddeleri, Kirmizi, gecikme, 10f, true);
        }
        else if (yankiSayisi > 0 && !kayipYanki && !klonAnlatildi)
        {
            klonAnlatildi = true;
            Goster(Klon, KlonMaddeleri, Mavi, gecikme, 14f, true);
        }
        else if (dalga == 0 && yankiSayisi == 0 && !kayitAnlatildi)
        {
            kayitAnlatildi = true;
            Goster(Kayit, KayitMaddeleri, Mavi, gecikme, 12f, false);
        }
    }

    void Goster(string ad, string[] maddeler, Color renk, float gecikme, float kalma, bool yankiyiBekle)
    {
        if (kart == null && !Kur()) return;
        yankiBekliyor = yankiyiBekle && protokol != null;
        string hex = ColorUtility.ToHtmlStringRGB(renk);
        string metin = "";
        for (int i = 0; i < maddeler.Length; i++)
            metin += (i > 0 ? "\n" : "") + "<color=#" + hex + ">-</color>  " + Dil.T(maddeler[i]);
        ust.text = Dil.T("YANKI PROTOKOLÜ");
        ust.color = renk;
        baslik.text = Dil.T(ad);
        govde.text = metin;
        serit.color = renk;
        // yükseklik yazıya göre
        govde.ForceMeshUpdate();
        float g = govde.preferredHeight;
        govde.rectTransform.sizeDelta = new Vector2(govde.rectTransform.sizeDelta.x, g);
        alt.rectTransform.anchoredPosition = new Vector2(alt.rectTransform.anchoredPosition.x, -92f - g - 12f);
        kart.sizeDelta = new Vector2(kart.sizeDelta.x, 92f + g + 12f + 30f);
        bekleme = gecikme;
        gecen = 0f;
        sure = kalma;
        grup.alpha = 0f;
        kart.gameObject.SetActive(true);
    }

    void Update()
    {
        if (kart == null || !kart.gameObject.activeSelf) return;
        // duraklatınca gizli, süre de işlemiyor
        if (GameManager.isGamePaused)
        {
            grup.alpha = 0f;
            return;
        }
        // oyun zamanı: yavaşlatma / durdurma anında kart da bekler
        float dt = Time.deltaTime;
        if (yankiBekliyor)
        {
            // yankı mola bitince, ilk zombiyle çıkıyor; duyurunun süresi bu arada işler
            if (protokol != null && protokol.YankiSayisi == 0)
            {
                bekleme -= dt;
                grup.alpha = 0f;
                return;
            }
            yankiBekliyor = false;
            bekleme = Mathf.Max(bekleme, 0.5f);
        }
        if (bekleme > 0f)
        {
            bekleme -= dt;
            grup.alpha = 0f;
            return;
        }
        gecen += dt;
        float giris = Mathf.SmoothStep(0f, 1f, gecen / 0.35f);
        float cikis = Mathf.Clamp01((sure - gecen) / 0.6f);
        grup.alpha = Mathf.Min(giris, cikis);
        kart.anchoredPosition = new Vector2(-34f + 40f * (1f - giris), kart.anchoredPosition.y);
        if (gecen >= sure) kart.gameObject.SetActive(false);
    }

    bool Kur()
    {
        if (gm == null || gm.EnemyCounter == null || gm.EnemyCounter.canvas == null) return false;
        Canvas tuval = gm.EnemyCounter.canvas.rootCanvas;
        TMP_FontAsset font = gm.EnemyCounter.font;

        kart = Rt("YankiAnlatimi", tuval.transform);
        kart.anchorMin = kart.anchorMax = kart.pivot = new Vector2(1f, 1f);
        kart.anchoredPosition = new Vector2(-34f, -214f);
        kart.sizeDelta = new Vector2(Genislik, 200f);
        grup = kart.gameObject.AddComponent<CanvasGroup>();
        grup.blocksRaycasts = false;
        grup.interactable = false;

        // zemin: HUD'daki dalga panelinin görünümü
        var zemin = kart.gameObject.AddComponent<Image>();
        zemin.raycastTarget = false;
        Image ornek = gm.StageCounter != null ? gm.StageCounter.GetComponentInParent<Image>() : null;
        if (ornek != null && ornek.sprite != null)
        {
            zemin.sprite = ornek.sprite;
            zemin.type = ornek.type;
            zemin.color = ornek.color;
        }
        else zemin.color = new Color(0.04f, 0.06f, 0.08f, 0.85f);

        serit = Rt("Serit", kart).gameObject.AddComponent<Image>();
        var sr = serit.rectTransform;
        sr.anchorMin = new Vector2(0f, 0f);
        sr.anchorMax = new Vector2(0f, 1f);
        sr.pivot = new Vector2(0f, 0.5f);
        sr.offsetMin = new Vector2(0f, 10f);
        sr.offsetMax = new Vector2(4f, -10f);
        serit.raycastTarget = false;

        ust = Yazi("Ust", font, 15f, Mavi, new Vector2(24f, -16f), 26f, 6f);
        baslik = Yazi("Baslik", font, 26f, Metin, new Vector2(24f, -40f), 40f, 4f);
        govde = Yazi("Govde", font, 18f, Metin, new Vector2(24f, -92f), 100f, 1f);
        govde.enableWordWrapping = true;
        govde.lineSpacing = 8f;
        alt = Yazi("Alt", font, 13f, Soluk, new Vector2(24f, -200f), 22f, 3f);
        alt.text = Dil.T("Tekrar okumak için: Ana menü > Nasıl Oynanır");
        kart.gameObject.SetActive(false);
        return true;
    }

    static RectTransform Rt(string ad, Transform ust)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = ust.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        return rt;
    }

    TextMeshProUGUI Yazi(string ad, TMP_FontAsset font, float boyut, Color renk, Vector2 konum, float yukseklik, float aralik)
    {
        var rt = Rt(ad, kart);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(Genislik - konum.x - 22f, yukseklik);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = boyut;
        t.color = renk;
        t.characterSpacing = aralik;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }
}
