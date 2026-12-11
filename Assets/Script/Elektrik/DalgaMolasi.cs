using TMPro;
using UnityEngine;
using UnityEngine.UI;

// dalga arası mola: üstte geri sayım (sonraki dalganın adı, kalan süre, akan çizgi), altında ne yapılacağı; son 5 sn kızıl + tik;
// ENTER ile hemen başlatılır (GameManager.EnemySpawnTime bakıyor)
public class DalgaMolasi : MonoBehaviour
{
    public static DalgaMolasi Aktif { get; private set; }

    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Kirmizi = new Color(1f, 0.33f, 0.26f), Metin = new Color(0.918f, 0.941f, 0.961f);
    const float UstY = -118f, KartAltiY = -356f;

    RectTransform kok, dolgu;
    CanvasGroup grup;
    Image zemin, dolguResim, cizgiZemin;
    TextMeshProUGUI baslik, sayac, alt, karne;
    TMP_FontAsset font;
    DuyuruKarti kart;
    float bitis = -1f, sure = 1f, alfa, pop, karneAlfa = 1f, baslikAlfa = 1f;
    // 09.12: kart açıkken başlık gizlenince sayaç ve alt satır bu kadar yukarı kayar
    // kart aralığı 12'de en kötü kartla 16:9'da 36 birim kalıyordu (kapı 40): 8
    const float BaslikKayma = 28f, KartAraligi = 8f, AltSatirBoyu = 22f;
    int sonSaniye = -1;
    bool atla, acik, bossDalgasi;
    static AudioClip[] tikler;
    static bool tikArandi;

    public bool Acik => acik;
    public float Kalan => acik ? Mathf.Max(0f, bitis - Time.time) : 0f;
    // açıkken alt kenarı (üst kenardan aşağı, eksi; kapalıyken 0): saldırı şeridi molada bunun altına iner
    // açıldığı an (daha görünmeden) geçerli: şerit panel belirmeden yolundan çekilsin
    public static float AltKenar => Aktif != null && Aktif.acik ? Aktif.kok.anchoredPosition.y - Aktif.kok.sizeDelta.y : 0f;

    public static void Baslat(float sure, int dalgaNo, string ad, bool boss)
    {
        if (Aktif == null) Kur();
        if (Aktif == null) return;
        Aktif.Ac(sure, dalgaNo, ad, boss);
    }

    // GameManager: dalga gerçekten başlayınca (süre doldu ya da atlandı)
    public static void Bitti()
    {
        if (Aktif != null && Aktif.acik) Aktif.Kapat();
    }

    public static bool AtlaIstendi()
    {
        if (Aktif == null || !Aktif.acik) return false;
        if (Aktif.atla) { Aktif.atla = false; return true; }
        return false;
    }

    // 24.11 akşam: temizlenen dalganın karnesi (süre, dalga rekoru, yıldızlar, kafa, seri) geri sayımın altında, mola boyunca
    public static void Karne(string metin)
    {
        if (Aktif == null || !Aktif.acik || string.IsNullOrEmpty(metin)) return;
        Aktif.KarneYaz(metin);
    }

    void KarneYaz(string metin)
    {
        if (karne == null)
        {
            karne = Yazi("Karne", font, 17f, new Vector2(0f, -106f), new Vector2(620f, 22f));
            karne.characterSpacing = 2f;
            karne.color = Metin;
            karne.enableAutoSizing = true; karne.fontSizeMin = 12f; karne.fontSizeMax = 17f;
        }
        karne.text = metin;
        karne.gameObject.SetActive(true);
        kok.sizeDelta = new Vector2(640f, 132f);
    }

    public string KarneMetni => karne != null && karne.gameObject.activeSelf ? karne.text : "";

    static void Kur()
    {
        var hud = GameObject.Find("GeriBildirimDuyuru");
        if (hud == null) return;
        var rt = new GameObject("DalgaMolasi", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = hud.layer;
        rt.SetParent(hud.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, UstY);
        rt.sizeDelta = new Vector2(640f, 104f);
        var m = rt.gameObject.AddComponent<DalgaMolasi>();
        m.kok = rt;
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        var gm = GameManager.Instance;
        if (gm != null && gm.EnemyCounter != null) font = gm.EnemyCounter.font;
        m.Yap(font);
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; }

    void Yap(TMP_FontAsset font)
    {
        this.font = font;
        grup = gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;
        zemin = gameObject.AddComponent<Image>();
        zemin.sprite = Serit();
        zemin.color = new Color(0f, 0f, 0f, 0.6f);
        zemin.raycastTarget = false;

        baslik = Yazi("Baslik", font, 21f, new Vector2(0f, -9f), new Vector2(620f, 26f));
        baslik.characterSpacing = 6f;
        baslik.color = Amber;
        // 07.12: sayaç 3 birim yukarıda, rakamların dibi alttaki çubuğa değiyordu
        sayac = Yazi("Sayac", font, 46f, new Vector2(0f, -31f), new Vector2(620f, 52f));
        sayac.fontStyle = FontStyles.Bold;
        sayac.characterSpacing = 4f;
        sayac.color = Metin;
        alt = Yazi("Alt", font, 18f, new Vector2(0f, -82f), new Vector2(620f, 22f));
        alt.characterSpacing = 2f;
        alt.color = new Color(0.72f, 0.76f, 0.8f);
        // İngilizce alt satır ("COLLECT AMMO · REPAIR GENERATORS (E) · ENTER start now") levhanın kenarına dayanıyordu: iki yanda pay, sığmazsa küçülür
        YaziSigdir.Sigdir(baslik, 0.6f, 10f);
        YaziSigdir.Sigdir(alt, 0.6f, 10f);

        var cz = new GameObject("Cizgi", typeof(RectTransform)).GetComponent<RectTransform>();
        cz.gameObject.layer = gameObject.layer;
        cz.SetParent(kok, false);
        cz.anchorMin = new Vector2(0.5f, 1f); cz.anchorMax = new Vector2(0.5f, 1f); cz.pivot = new Vector2(0.5f, 1f);
        cz.anchoredPosition = new Vector2(0f, -76f);
        cz.sizeDelta = new Vector2(520f, 3f);
        cizgiZemin = cz.gameObject.AddComponent<Image>();
        cizgiZemin.color = new Color(1f, 1f, 1f, 0.16f);
        cizgiZemin.raycastTarget = false;
        dolgu = new GameObject("Dolgu", typeof(RectTransform)).GetComponent<RectTransform>();
        dolgu.gameObject.layer = gameObject.layer;
        dolgu.SetParent(cz, false);
        dolgu.anchorMin = Vector2.zero; dolgu.anchorMax = Vector2.one; dolgu.pivot = new Vector2(0.5f, 0.5f);
        dolgu.offsetMin = dolgu.offsetMax = Vector2.zero;
        dolguResim = dolgu.gameObject.AddComponent<Image>();
        dolguResim.color = Amber;
        dolguResim.raycastTarget = false;
    }

    TextMeshProUGUI Yazi(string ad, TMP_FontAsset font, float boy, Vector2 konum, Vector2 alan)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = gameObject.layer;
        rt.SetParent(kok, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var y = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.fontSize = boy;
        y.alignment = TextAlignmentOptions.Center;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        y.outlineWidth = 0.18f;
        y.outlineColor = new Color32(0, 0, 0, 200);
        return y;
    }

    static Sprite serit;
    static Sprite Serit()
    {
        if (serit != null) return serit;
        const int g = 128, y = 16;
        var tex = new Texture2D(g, y, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int j = 0; j < y; j++)
            for (int i = 0; i < g; i++)
            {
                float ux = Mathf.Abs((i + 0.5f) / g * 2f - 1f);
                float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.6f, 1f, ux));
                tex.SetPixel(i, j, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        serit = Sprite.Create(tex, new Rect(0, 0, g, y), new Vector2(0.5f, 0.5f), 100f);
        serit.name = "MolaSeridi";
        return serit;
    }

    void Ac(float s, int dalgaNo, string ad, bool boss)
    {
        sure = Mathf.Max(1f, s);
        bitis = Time.time + sure;
        acik = true;
        atla = false;
        bossDalgasi = boss;
        sonSaniye = -1;
        pop = 1f;
        baslik.text = Dil.F("SONRAKİ DALGA  ·  {0}", dalgaNo) + (string.IsNullOrEmpty(ad) ? "" : "  ·  " + Dil.T(ad));
        baslik.color = boss ? Kirmizi : Amber;
        dolguResim.color = boss ? Kirmizi : Amber;
        // karne yeni dalga temizlenince ayrıca yazılır
        if (karne != null) karne.gameObject.SetActive(false);
        kok.sizeDelta = new Vector2(640f, 104f);
        alt.text = Dil.F("MERMİ TOPLA   ·   JENERATÖRLERİ ONAR (<b>{0}</b>)   ·   <b>ENTER</b> hemen başlat", Tuslar.Ad(Tuslar.Eylem.Etkilesim));
    }

    void Kapat()
    {
        acik = false;
        bitis = -1f;
    }

    void Update()
    {
        if (!acik && alfa <= 0f) return;
        if (kart == null) kart = FindObjectOfType<DuyuruKarti>();
        bool kartAcik = kart != null && kart.Acik && !kart.Gizli;
        if (!acik)
        {
            // yeni dalganın kartı açılırken yerinde sönen panel bir an kartın yazısına biniyordu: kart varsa hemen söner
            alfa = Mathf.MoveTowards(alfa, 0f, Time.unscaledDeltaTime * (kartAcik ? 12f : 3f));
            grup.alpha = alfa;
            return;
        }
        bool gizli = GameManager.isGamePaused || GirisSahnesi.Oynuyor || BossGirisi.Oynuyor;
        if (!gizli && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) atla = true;

        float kalan = Mathf.Max(0f, bitis - Time.time);
        int sn = Mathf.CeilToInt(kalan);
        bool son = kalan <= 5.05f;
        if (sn != sonSaniye)
        {
            sonSaniye = sn;
            sayac.text = (sn / 60) + ":" + (sn % 60).ToString("00");
            if (son && sn > 0) { pop = 1f; Tik(sn); }
        }
        Color c = son ? Kirmizi : Metin;
        sayac.color = c;
        float p = 1f + 0.22f * pop * pop;
        sayac.rectTransform.localScale = new Vector3(p, p, 1f);
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 3f);
        dolgu.anchorMax = new Vector2(Mathf.Clamp01(kalan / sure), 1f);
        if (son) dolguResim.color = Kirmizi;

        float oncekiAlfa = alfa;
        alfa = Mathf.MoveTowards(alfa, gizli ? 0f : 1f, Time.unscaledDeltaTime * 4f);
        grup.alpha = alfa;
        // kart açıkken panel aşağı itilince karne satırı nişangâhın üstüne düşüyordu: kart kapanana kadar gizli
        if (karne != null)
        {
            karneAlfa = kartAcik ? 0f : Mathf.MoveTowards(karneAlfa, 1f, Time.unscaledDeltaTime * 4f);
            karne.alpha = karneAlfa;
        }
        // 09.12 (kullanıcı: arayüz pürüzü): uzun dalga kartı açıkken alt satır nişangâha değiyordu; kart açıkken kartın zaten yazdığı başlık
        // ("SONRAKİ DALGA · 2 · …") ve her molada aynı yönlendirme satırı gizlenir, sayaç ile ilerleme çizgisi kalır ve yukarı kayar;
        // kart kapanınca ikisi 0.25 sn'de geri gelir
        baslikAlfa = kartAcik ? 0f : Mathf.MoveTowards(baslikAlfa, 1f, Time.unscaledDeltaTime * 4f);
        baslik.alpha = baslikAlfa;
        alt.alpha = baslikAlfa;
        float kay = BaslikKayma * (1f - baslikAlfa);
        sayac.rectTransform.anchoredPosition = new Vector2(0f, -31f + kay);
        cizgiZemin.rectTransform.anchoredPosition = new Vector2(0f, -76f + kay);
        alt.rectTransform.anchoredPosition = new Vector2(0f, -82f + kay);
        bool karneVar = karne != null && karne.gameObject.activeSelf;
        if (karne != null) karne.rectTransform.anchoredPosition = new Vector2(0f, -106f + kay);
        // alt satır gizliyken levha çizginin hemen altında biter
        float boy = (karneVar ? 132f : 104f) - kay - AltSatirBoyu * (1f - baslikAlfa);
        if (!Mathf.Approximately(kok.sizeDelta.y, boy)) kok.sizeDelta = new Vector2(640f, boy);
        // dalga kartı açıkken onun altına; görünmezken kaymadan yerine (açılırken kartın içinden geçiyordu)
        float y = kartAcik ? Mathf.Min(KartAltiY, kart.Alt - KartAraligi) : UstY;
        if (oncekiAlfa <= 0.01f) kok.anchoredPosition = new Vector2(0f, y);
        else kok.anchoredPosition = new Vector2(0f, Mathf.MoveTowards(kok.anchoredPosition.y, y, Time.unscaledDeltaTime * (y < kok.anchoredPosition.y ? 3600f : 900f)));
    }

    void Tik(int sn)
    {
        if (!tikArandi)
        {
            tikArandi = true;
            var l = new System.Collections.Generic.List<AudioClip>();
            for (int i = 0; i < 3; i++) { var k = Resources.Load<AudioClip>("Acilis/tik_" + i); if (k != null) l.Add(k); }
            tikler = l.ToArray();
        }
        if (tikler == null || tikler.Length == 0) return;
        var s = SesCalar.Cal2B(tikler[sn % tikler.Length], 0.5f, true);
        if (s != null) s.pitch = 1f + (5 - sn) * 0.04f;
    }

    // test
    public void TestAtla() { atla = true; }
}
