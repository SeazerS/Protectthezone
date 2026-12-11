using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 02.12: mermi kutusunun üstündeki "hangi silahın mermisi" etiketi. Eskiden renkli katalog fotoğrafı 40° yatık, sündürülmüş halde
// saniyede bir tur dönüyordu (atari gibi). Şimdi koyu pahlı levhada oyundaki silahın şablon boyalı silueti + adı + mermi sayısı.
// Kutu oturunca boyanır gibi belirir, oyuncuya döner, hafifçe salınır; dibine gelince ve uzakta söner (uzakta ekrandaki işaret devralır).
// Prefabdaki dünya tuvali kullanılır, dönme animatörü kapatılır; hepsi kodla
public class MermiEtiketi : MonoBehaviour
{
    // tuval biriminin metresi: levha 0.63 x 0.29 m
    const float Olcek = 0.0021f;
    const float En = 300f, Boy = 140f;
    const int Pah = 14;
    // kutunun tabanından levhanın ortasına
    const float Yukseklik = 1.05f;
    const float BelirmeGecikmesi = 0.7f, BelirmeSuresi = 0.5f;
    // dibindeyken söner (alırken görüşü kapatmasın), uzakta ekrandaki işarete bırakır (KutuIsaretleri)
    const float YakinSon = 1.5f, YakinTam = 2.6f;
    public const float UzakTam = 7f, UzakSon = 9f;

    // yol çizgisi / duvar levhanın içinden yazıya karışmasın
    static readonly Color LevhaRenk = new Color(0.05f, 0.06f, 0.065f, 0.84f);
    static readonly Color Kemik = new Color(0.80f, 0.76f, 0.66f);
    static readonly Color Amber = new Color(0.86f, 0.60f, 0.14f);
    static readonly Color Soluk = new Color(0.55f, 0.57f, 0.58f);
    static readonly string[] Adlar = { "KELEŞ", "POMPALI", "MAGNUM", "SNIPER" };

    MermiKutusu kutu;
    Transform taban;
    RectTransform tuval;
    CanvasGroup grup;
    Image siluet, cizgi;
    TextMeshProUGUI ad, adet;
    Camera kam;
    Quaternion yon;
    float dogus, faz, gorunurluk, doluSorgu;
    bool kuruldu, dolu, sonDolu;

    public static void Kur(MermiKutusu k)
    {
        if (k == null || k.Olusan_Silah_Image == null || k.GetComponent<MermiEtiketi>() != null) return;
        k.gameObject.AddComponent<MermiEtiketi>().kutu = k;
    }

    void Start()
    {
        dogus = Time.time;
        faz = Random.value * 10f;
        // eski hızlı dönme animasyonu
        var an = GetComponent<Animator>();
        if (an != null) an.enabled = false;
        var kg = GetComponentInChildren<KutuGorseli>();
        taban = kg != null ? kg.transform : transform;
    }

    void Yap()
    {
        kuruldu = true;
        var im = kutu.Olusan_Silah_Image;
        var cv = im.canvas != null ? im.canvas.rootCanvas : null;
        if (cv == null) { enabled = false; return; }
        tuval = (RectTransform)cv.transform;
        tuval.anchorMin = tuval.anchorMax = tuval.pivot = new Vector2(0.5f, 0.5f);
        tuval.sizeDelta = new Vector2(En, Boy);
        grup = cv.GetComponent<CanvasGroup>();
        if (grup == null) grup = cv.gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;

        var levha = Resim("Levha", MenuDugmesi.Pahli(Pah, 0f, 0f), LevhaRenk, true);
        Ger(levha.rectTransform);
        var kenar = Resim("Kenar", MenuDugmesi.Pahli(Pah, 2f, 0f), new Color(Kemik.r, Kemik.g, Kemik.b, 0.42f), true);
        Ger(kenar.rectTransform);

        // siluet: üstte, soldan sağa boyanır gibi açılır
        siluet = im;
        siluet.transform.SetAsLastSibling();
        siluet.sprite = kutu.Olusan_Silah_Resmi;
        siluet.color = Kemik;
        siluet.preserveAspect = true;
        siluet.raycastTarget = false;
        siluet.type = Image.Type.Filled;
        siluet.fillMethod = Image.FillMethod.Horizontal;
        siluet.fillOrigin = (int)Image.OriginHorizontal.Left;
        siluet.fillAmount = 0f;
        var sr = siluet.rectTransform;
        sr.localRotation = Quaternion.identity;
        sr.localScale = Vector3.one;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0.5f);
        sr.anchoredPosition = new Vector2(0f, 20f);
        sr.sizeDelta = new Vector2(264f, 82f);

        cizgi = Resim("Cizgi", null, new Color(Kemik.r, Kemik.g, Kemik.b, 0.22f), false);
        var cr = cizgi.rectTransform;
        cr.anchoredPosition = new Vector2(0f, -30f);
        cr.sizeDelta = new Vector2(264f, 2f);

        TMP_FontAsset font = GameManager.Instance != null && GameManager.Instance.EnemyCounter != null ? GameManager.Instance.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        int i = Mathf.Clamp(kutu.SilahIndeksi, 0, Adlar.Length - 1);
        ad = Yazi("Ad", font, Dil.T(Adlar[i]), 26f, Kemik, TextAlignmentOptions.MidlineLeft, new Vector2(-38f, -48f), new Vector2(188f, 34f));
        ad.characterSpacing = 4f;
        adet = Yazi("Adet", font, "+" + kutu.Olusan_Mermisi, 28f, Amber, TextAlignmentOptions.MidlineRight, new Vector2(78f, -48f), new Vector2(104f, 34f));
        adet.fontStyle = FontStyles.Bold;

        siluet.gameObject.SetActive(true);
        yon = Quaternion.identity;
        if (KameraAl()) yon = Hedef(Konum(0f));
    }

    void LateUpdate()
    {
        if (kutu == null) return;
        float t = Time.time - dogus - BelirmeGecikmesi;
        if (t < 0f) return;
        if (!kuruldu) Yap();
        if (tuval == null) return;
        // boss videosu / son mermi kamerası tuvallere geçici CanvasGroup ekleyip sonunda siliyor; etiket onu almışsa yenisini kur
        if (grup == null)
        {
            grup = tuval.GetComponent<CanvasGroup>();
            if (grup == null) grup = tuval.gameObject.AddComponent<CanvasGroup>();
            grup.blocksRaycasts = false;
            grup.interactable = false;
        }

        float u = Mathf.Clamp01(t / BelirmeSuresi);
        float e = u * u * (3f - 2f * u);
        // kutudan yükselip yerine oturur, sonra yavaş salınır
        float salinim = Mathf.Sin((Time.time + faz) * Mathf.PI * 2f * 0.32f) * 0.018f * e;
        Vector3 p = Konum((1f - e) * -0.08f + salinim);
        tuval.position = p;
        Transform ust = tuval.parent;
        float o = ust != null ? Mathf.Max(1e-5f, ust.lossyScale.x) : 1f;
        tuval.localScale = Vector3.one * (Olcek / o);

        float d = 0f;
        if (KameraAl())
        {
            yon = Quaternion.Slerp(yon, Hedef(p), 1f - Mathf.Exp(-Time.deltaTime * 7f));
            d = Vector3.Distance(kam.transform.position, p);
        }
        tuval.rotation = yon;
        float yakin = Duz(YakinSon, YakinTam, d), uzak = 1f - Duz(UzakTam, UzakSon, d);
        // ara sahnelerde görünmesin (ZaferSahnesi.Aktif kayıp ve son mermi kamerasını da kapsıyor)
        bool sahne = BossGirisi.Oynuyor || ZaferSahnesi.Aktif;
        gorunurluk = Mathf.MoveTowards(gorunurluk, sahne ? 0f : 1f, Time.unscaledDeltaTime / 0.25f);
        grup.alpha = e * yakin * uzak * gorunurluk;

        // şablon boyası: soldan sağa birkaç onda saniyede
        float f = Mathf.Clamp01((t - 0.12f) / 0.38f);
        siluet.fillAmount = f * f * (3f - 2f * f);

        // yedeği dolu silahın kutusu alınmıyor (yerde kalıyor): etikette söyle
        if (Time.time >= doluSorgu)
        {
            doluSorgu = Time.time + 0.25f;
            dolu = GameManager.Instance != null && GameManager.Instance.MermiDolu(kutu.Olusan_Silah);
        }
        if (dolu != sonDolu || adet.text.Length == 0)
        {
            sonDolu = dolu;
            adet.text = dolu ? Dil.T("DOLU") : "+" + kutu.Olusan_Mermisi;
            adet.color = dolu ? Soluk : Amber;
            adet.fontSize = dolu ? 22f : 28f;
            siluet.color = dolu ? new Color(Kemik.r, Kemik.g, Kemik.b, 0.55f) : Kemik;
            ad.color = dolu ? Soluk : Kemik;
        }
    }

    Vector3 Konum(float ek) => taban.position + Vector3.up * (Yukseklik + ek);

    bool KameraAl()
    {
        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        return kam != null;
    }

    // dik durur, yüzü oyuncuya
    Quaternion Hedef(Vector3 p)
    {
        Vector3 b = p - kam.transform.position;
        b.y = 0f;
        return b.sqrMagnitude < 1e-4f ? yon : Quaternion.LookRotation(b.normalized, Vector3.up);
    }

    static float Duz(float a, float b, float x)
    {
        float u = Mathf.Clamp01((x - a) / (b - a));
        return u * u * (3f - 2f * u);
    }

    Image Resim(string isim, Sprite s, Color c, bool dilimli)
    {
        var rt = new GameObject(isim, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = tuval.gameObject.layer;
        rt.SetParent(tuval, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (dilimli) im.type = Image.Type.Sliced;
        return im;
    }

    TextMeshProUGUI Yazi(string isim, TMP_FontAsset font, string metin, float boy, Color c, TextAlignmentOptions hiza, Vector2 konum, Vector2 olcu)
    {
        var rt = new GameObject(isim, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = tuval.gameObject.layer;
        rt.SetParent(tuval, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = olcu;
        var y = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = hiza;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        return y;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
