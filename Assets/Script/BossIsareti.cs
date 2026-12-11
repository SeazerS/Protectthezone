using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 18.11: kullanıcı "boss'un üstüne işaret koy, çıkınca nerede olduğunu anlayalım": başının üstünde kızıl kafatası rozeti + ad + uzaklık;
// ekran dışındaysa kenarda ok. Boss videosunda, son mermi kamerasında, zaferde ve duraklatmada gizli (savunma işaretleriyle aynı dil)
public class BossIsareti : MonoBehaviour
{
    const float Boy = 64f, Kenar = 72f, AltBosluk = 395f, UstBosluk = 210f;
    static readonly Color Kizil = new Color(1f, 0.16f, 0.12f);
    static readonly Color Zemin = new Color(0.22f, 0.02f, 0.02f, 0.86f);

    RectTransform alan, kok, govde, ok;
    Image rozet, cerceve, kafatasi, uc, okResim, halka;
    TextMeshProUGUI yazi;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;
    Dusman boss;
    string ad = "CELLAT";
    float sonArama = -10f, gorunmeBas = -1f;
    static Sprite kafatasiSprite, halkaSprite;

    public static BossIsareti Kur(RectTransform ust, TMP_FontAsset font)
    {
        var rt = new GameObject("BossIsareti", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var b = rt.gameObject.AddComponent<BossIsareti>();
        b.alan = rt;
        b.font = font;
        b.canvas = ust.GetComponentInParent<Canvas>().rootCanvas;
        b.Olustur();
        return b;
    }

    // test: işaretin ekran yeri ve görünürlüğü
    public bool Gorunur => kok != null && kok.gameObject.activeSelf;
    public Vector2 EkranYeri => kok != null ? kok.anchoredPosition : Vector2.zero;
    public bool Kenarda => ok != null && ok.gameObject.activeSelf;
    public string Yazi => yazi != null ? yazi.text : "";

    void LateUpdate()
    {
        // boss doğunca bul (yarım saniyede bir)
        if ((boss == null || boss.OlduMu) && Time.unscaledTime - sonArama > 0.5f)
        {
            sonArama = Time.unscaledTime;
            boss = null;
            foreach (var d in Dusman.Hepsi)
            {
                if (d == null || d.OlduMu) continue;
                var bz = d.GetComponent<BossZombi>();
                if (bz == null) continue;
                boss = d;
                if (!string.IsNullOrEmpty(bz.bossAdi)) ad = bz.bossAdi;
                gorunmeBas = -1f;
                break;
            }
        }
        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        bool goster = boss != null && !boss.OlduMu && kam != null && !GameManager.isGamePaused && !BossGirisi.Oynuyor
                      && !SonVurusKamerasi.Suruyor && !ZaferSahnesi.Aktif;
        if (kok.gameObject.activeSelf != goster) kok.gameObject.SetActive(goster);
        // videodan dönünce işaret yeniden belirerek çarpsın
        if (BossGirisi.Oynuyor) gorunmeBas = -1f;
        if (!goster) return;
        if (gorunmeBas < 0f) gorunmeBas = Time.unscaledTime;

        Vector3 dunya = boss.KafaUstu + Vector3.up * 0.9f * Mathf.Abs(boss.transform.lossyScale.y);
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        bool arkada = ekran.z < 0f;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 yerel);
        if (arkada) yerel = -yerel;
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(Kenar, Kenar);
        float ustSinir = Mathf.Max(60f, alan.rect.height * 0.5f - UstBosluk), altSinir = Mathf.Max(60f, alan.rect.height * 0.5f - AltBosluk);
        bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || yerel.y > ustSinir || yerel.y < -altSinir;
        if (disarida)
        {
            Vector2 yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
            float sinirY = yon.y >= 0f ? ustSinir : altSinir;
            float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), sinirY / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
            yerel = yon * t;
            ok.anchoredPosition = yon * (Boy * 0.5f + 16f);
            ok.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f);
        }
        kok.anchoredPosition = yerel;
        if (ok.gameObject.activeSelf != disarida) ok.gameObject.SetActive(disarida);
        uc.enabled = !disarida;

        float uzaklik = Vector3.Distance(kam.transform.position, boss.transform.position);
        // ilk görünüşte büyüyüp çarpar, sonra nabız; uzakta büyük (bulunsun), dibindeyken soluk (görüşü kapatmasın)
        float yeni = Mathf.Clamp01(1f - (Time.unscaledTime - gorunmeBas) / 2.5f);
        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
        float olcek = Mathf.Lerp(0.85f, 1.1f, Mathf.InverseLerp(10f, 90f, uzaklik)) * (1f + 0.6f * yeni * yeni) * (1f + 0.06f * nabiz);
        govde.localScale = new Vector3(olcek, olcek, 1f);
        float alfa = disarida ? 1f : Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(6f, 18f, uzaklik));
        Color c = Color.Lerp(Kizil, Color.white, 0.15f * nabiz + 0.4f * yeni);
        c.a = alfa;
        cerceve.color = c; kafatasi.color = new Color(1f, 0.93f, 0.9f, alfa); uc.color = c; okResim.color = c;
        rozet.color = new Color(Zemin.r, Zemin.g, Zemin.b, Zemin.a * alfa);
        float hs = 1f + 0.9f * ((Time.unscaledTime * 0.8f) % 1f);
        halka.rectTransform.localScale = new Vector3(hs, hs, 1f);
        halka.color = new Color(Kizil.r, Kizil.g, Kizil.b, alfa * 0.55f * (1f - (hs - 1f) / 0.9f));
        string metin = Dil.T(ad) + "  ·  " + Mathf.RoundToInt(uzaklik) + " m";
        if (yazi.text != metin) yazi.text = metin;
        yazi.color = new Color(1f, 0.82f, 0.78f, alfa);
        // kenarda yazı ekrandan taşmasın
        float gen = yazi.GetPreferredValues(metin).x * olcek * 0.5f, sinir = alan.rect.width * 0.5f - 10f, x = kok.anchoredPosition.x;
        float kayma = Mathf.Clamp(x, -sinir + gen, sinir - gen) - x;
        yazi.rectTransform.anchoredPosition = new Vector2(kayma / Mathf.Max(0.01f, olcek), -Boy * 0.5f - 28f);
    }

    void Olustur()
    {
        var g = SavunmaGorselleri.Al();
        kok = Obje("Kok", alan, Vector2.zero);
        govde = Obje("Govde", kok, Vector2.zero);
        halka = Resim("Halka", govde, HalkaSprite(), Boy * 1.1f, Vector2.zero);
        rozet = Resim("Rozet", govde, g != null ? g.rozet : null, Boy, Vector2.zero);
        cerceve = Resim("Cerceve", govde, g != null ? g.rozetCerceve : null, Boy, Vector2.zero);
        kafatasi = Resim("Kafatasi", govde, KafatasiSprite(), Boy * 0.62f, new Vector2(0f, 1f));
        uc = Resim("Uc", govde, g != null ? g.uc : null, 18f, new Vector2(0f, -Boy * 0.5f - 7f));
        okResim = Resim("Ok", govde, g != null ? g.ok : null, 30f, Vector2.zero);
        ok = okResim.rectTransform;
        ok.gameObject.SetActive(false);
        var yrt = Obje("Yazi", govde, new Vector2(0f, -Boy * 0.5f - 28f));
        yrt.sizeDelta = new Vector2(380f, 30f);
        yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) yazi.font = font;
        yazi.fontSize = 21f;
        yazi.fontStyle = FontStyles.Bold;
        yazi.characterSpacing = 4f;
        yazi.alignment = TextAlignmentOptions.Center;
        yazi.outlineWidth = 0.2f;
        yazi.outlineColor = new Color32(0, 0, 0, 210);
        yazi.raycastTarget = false;
        yazi.enableWordWrapping = false;
        kok.gameObject.SetActive(false);
    }

    // kodla çizilmiş kafatası: kafa, çene, göz ve burun boşlukları, dişler
    static Sprite KafatasiSprite()
    {
        if (kafatasiSprite != null) return kafatasiSprite;
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[N * N];
        float Daire(float x, float y, float cx, float cy, float r) => Mathf.Clamp01(r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) + 0.5f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float a = Daire(fx, fy, 32f, 37f, 21f);
                // çene
                if (fx > 19f && fx < 45f && fy > 12f && fy < 26f) a = 1f;
                // dişler arası
                if (fy > 12f && fy < 19f && (Mathf.Abs(fx - 26.5f) < 0.9f || Mathf.Abs(fx - 32f) < 0.9f || Mathf.Abs(fx - 37.5f) < 0.9f)) a = 0f;
                // gözler
                a = Mathf.Min(a, 1f - Daire(fx, fy, 24f, 35f, 6.2f));
                a = Mathf.Min(a, 1f - Daire(fx, fy, 40f, 35f, 6.2f));
                // burun
                if (fy > 23f && fy < 29f && Mathf.Abs(fx - 32f) < (29f - fy) * 0.45f) a = 0f;
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        kafatasiSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return kafatasiSprite;
    }

    static Sprite HalkaSprite()
    {
        if (halkaSprite != null) return halkaSprite;
        const int N = 96;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - N * 0.5f) * (x + 0.5f - N * 0.5f) + (y + 0.5f - N * 0.5f) * (y + 0.5f - N * 0.5f));
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - N * 0.44f) / 3f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        halkaSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return halkaSprite;
    }

    static RectTransform Obje(string ad, Transform ust, Vector2 konum)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = konum;
        return rt;
    }

    static Image Resim(string ad, Transform ust, Sprite sp, float boy, Vector2 konum)
    {
        var rt = Obje(ad, ust, konum);
        rt.sizeDelta = new Vector2(boy, boy);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp;
        im.preserveAspect = true;
        im.raycastTarget = false;
        return im;
    }
}
