using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ana menü > nasıl oynanır: ikinci sayfa olarak yankı protokolü (sahnede yok, açılışta kuruluyor)
public class YankiMenuSayfasi : MonoBehaviour
{
    static readonly Color Mavi = new Color32(0x6F, 0xE3, 0xFF, 0xFF);
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);

    // ">" ile başlayan satır bir öncekinin devamı (imsiz); her renk kendi maddesinde anlatılıyor; güç yüzdeleri Zorluk tablosundan
    static string[] Maddeler()
    {
        string Y(Zorluk.Seviye s) => "%" + Mathf.RoundToInt(Zorluk.Al(s).yanki * 100f);
        return new[]
        {
            "Her dalga kaydedilir: yürüdüğün yol, nişanın, silahın, atışların ve bombaların.",
            "Kayıt sürerken sağ üstte kırmızı KAYIT ışığı yanar.",
            "<color=#6FE3FF>MAVİ YANKI</color>  sonraki dalgada o kayıt hologram klonun olarak döner ve aynısını yapar.",
            "Yankı isabetli atışlarını tekrarlar, ıskaladığını o da ıskalar.",
            ">Gücü ORTA " + Y(Zorluk.Seviye.Orta) + "  ·  KOLAY " + Y(Zorluk.Seviye.Kolay) + "  ·  ZOR " + Y(Zorluk.Seviye.Zor)
                + "  ·  KÂBUS " + Y(Zorluk.Seviye.Kabus) + "; YALNIZ kuralında kapalı.",
            // yankının gücü ortak çubuğa değil B (ikmal) jeneratörüne bağlı (YankiProtokolu.Guc)
            "B (İKMAL) jeneratörü hasar aldıkça yankı zayıflar; B'yi koru ki yankın da güçlü kalsın.",
            "<color=#FFFFFF>BEYAZ PARILTI = REZONANS</color>  yankının 7 m yakınında savaşırsan beyaz parlar,",
            ">aranızda ışık bağı çıkar ve yankı %50 daha sert vurur. Sağ üstte REZONANS yazar.",
            "<color=#FF6A5A>KIRMIZI = KAYIP YANKI</color>  1. dalgada kaybedip TEKRAR OYNA dersen, önceki",
            ">dalga kaydı olmadığı için kaybettiğin o deneme kırmızı hologram olarak yanında savaşır.",
        };
    }

    readonly List<GameObject> ilkSayfa = new List<GameObject>();
    GameObject ikinciSayfa;
    TextMeshProUGUI baslik, dugmeYazi;
    string ilkBaslik;
    bool ikincide;

    public static void Kur(GameObject panel)
    {
        if (panel == null || panel.GetComponent<YankiMenuSayfasi>() != null) return;
        Transform geri = panel.transform.Find("Geri");
        Transform bas = panel.transform.Find("Baslik");
        if (geri == null || bas == null) return;
        panel.AddComponent<YankiMenuSayfasi>().Olustur(geri as RectTransform, bas.GetComponent<TextMeshProUGUI>());
    }

    void Olustur(RectTransform geri, TextMeshProUGUI bas)
    {
        baslik = bas;
        ilkBaslik = bas.text;
        TMP_FontAsset font = bas.font;
        Transform p = transform;
        foreach (Transform c in p)
        {
            if (c.name == "Govde" || c.name == "Baslik" || c.name == "Ayirac" || c.name == "Geri") continue;
            ilkSayfa.Add(c.gameObject);
        }

        // geri düğmesi sola, yanına sayfa düğmesi (geri'nin kopyası)
        Vector2 gp = geri.anchoredPosition;
        geri.anchoredPosition = new Vector2(gp.x - 200f, gp.y);
        var sayfa = Instantiate(geri, p);
        sayfa.name = "YankiSayfasiDugmesi";
        sayfa.anchoredPosition = new Vector2(gp.x + 190f, gp.y);
        sayfa.sizeDelta = new Vector2(380f, geri.sizeDelta.y);
        var b = sayfa.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(Degistir);
        dugmeYazi = sayfa.GetComponentInChildren<TextMeshProUGUI>(true);
        if (dugmeYazi != null)
        {
            dugmeYazi.enableAutoSizing = true;
            dugmeYazi.fontSizeMax = dugmeYazi.fontSize;
            dugmeYazi.fontSizeMin = dugmeYazi.fontSize * 0.7f;
        }

        // ikinci sayfa
        var kok = new GameObject("YankiSayfasi", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.SetParent(p, false);
        kok.SetSiblingIndex(sayfa.GetSiblingIndex());
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0.5f);
        kok.sizeDelta = Vector2.zero;
        ikinciSayfa = kok.gameObject;

        var ust = Yazi(kok, "Ust", "ÖNCEKİ DALGADAKİ SEN, ŞİMDİ YANINDA", font, 22f, Mavi, new Vector2(-530f, 232f));
        ust.characterSpacing = 10f;
        // dokuz satır sığsın diye aralık 46 -> 36; devam satırı bir öncekine daha yakın
        float y = 190f;
        string[] maddeler = Maddeler();
        for (int i = 0; i < maddeler.Length; i++)
        {
            bool devam = maddeler[i].StartsWith(">");
            if (i > 0) y -= devam ? 28f : 36f;
            if (!devam)
            {
                var im = new GameObject("Imi_" + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                im.SetParent(kok, false);
                im.anchoredPosition = new Vector2(-523f, y);
                im.sizeDelta = new Vector2(8f, 8f);
                im.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var imr = im.gameObject.AddComponent<Image>();
                imr.color = Mavi;
                imr.raycastTarget = false;
            }
            Yazi(kok, "Madde_" + (i + 1), devam ? maddeler[i].Substring(1) : maddeler[i], font, 20f, Metin, new Vector2(-504f, y));
        }

        var kutu = new GameObject("Ipucu", typeof(RectTransform)).GetComponent<RectTransform>();
        kutu.SetParent(kok, false);
        kutu.anchoredPosition = new Vector2(0f, -170f);
        kutu.sizeDelta = new Vector2(1060f, 56f);
        var kz = kutu.gameObject.AddComponent<Image>();
        kz.color = new Color(Mavi.r, Mavi.g, Mavi.b, 0.1f);
        kz.raycastTarget = false;
        var ipucu = Yazi(kok, "IpucuYazi", "İPUCU: Bir dalgayı iyi oyna, sonraki dalgada sana yardım edecek olan o kayıt.", font, 20f, Mavi, new Vector2(-504f, -170f));
        ipucu.characterSpacing = 2f;

        var renkler = Yazi(kok, "Renkler", "<color=#6FE3FF>MAVİ</color>  önceki dalgadaki sen    <color=#FF6A5A>KIRMIZI</color>  1. dalgada kaybettiğin deneme    " +
                           "<color=#FFFFFF>BEYAZ PARILTI</color>  yankının yanındasın", font, 18f, Soluk, new Vector2(-504f, -232f));
        renkler.characterSpacing = 2f;

        ikinciSayfa.SetActive(false);
        Goster(false);
    }

    void OnEnable()
    {
        // menü her açıldığında ilk sayfadan
        if (ikinciSayfa != null) Goster(false);
    }

    // tık sesini düğmedeki MenuDugmeSesi çalıyor
    void Degistir()
    {
        Goster(!ikincide);
    }

    void Goster(bool ikinci)
    {
        ikincide = ikinci;
        foreach (var g in ilkSayfa) if (g != null) g.SetActive(!ikinci);
        ikinciSayfa.SetActive(ikinci);
        baslik.text = ikinci ? "YANKI PROTOKOLÜ" : ilkBaslik;
        if (dugmeYazi != null) dugmeYazi.text = ikinci ? "KONTROLLER" : "YANKI PROTOKOLÜ";
    }

    static TextMeshProUGUI Yazi(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk, Vector2 konum)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(ust, false);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(1030f, 32f);
        rt.pivot = new Vector2(0f, 0.5f);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = TextAlignmentOptions.Left;
        t.enableWordWrapping = false;
        // kutuya sığmayan satır (renk açıklaması, güç yüzdeleri) panelden taşmasın: küçülür
        t.enableAutoSizing = true;
        t.fontSizeMax = boyut;
        t.fontSizeMin = boyut * 0.7f;
        t.raycastTarget = false;
        return t;
    }
}
