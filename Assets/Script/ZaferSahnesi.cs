using System;
using System.Collections;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// son zombi düşünce kısa zafer sahnesi (14.11 gece): zaman yavaşlar, bakış son zombiye döner, sinema bantları iner, ZAFER çarpar,
// ölüm izlenir; karartmayla panel açılır. Oyuncu kilitli: FirstPersonController / SilahTemel / BombaAtici / Balta Aktif'e bakar
public class ZaferSahnesi : MonoBehaviour
{
    // oyuncu kilidi (FirstPersonController / silahlar / bomba / ESC) zafer sahnesinde de, kayıp sahnesinde de aynı bayrağa bakar
    static bool zaferAktif;
    public static bool Aktif { get => zaferAktif || KayipSahnesi.Aktif || SonVurusKamerasi.Suruyor; private set => zaferAktif = value; }

    const float YavasHiz = 0.3f, YavasSure = 2.4f, DonusSuresi = 0.8f, ToplamSure = 4.4f, KarartmaSuresi = 0.45f, BantBoyu = 130f;

    GameManager gm;
    Dusman zombi;
    Action bitince;
    FirstPersonController fpc;
    CinemachineVirtualCamera vcam;
    float fov0 = -1f;
    Canvas canvas;
    RectTransform ustBant, altBant;
    Image karartma, vinyet;
    TextMeshProUGUI etiket;
    HarfSlam baslik;
    CanvasGroup hudGrup;
    float hudAlfa0 = 1f, bas;
    bool bitti, baslikOynadi, hedefVar;
    float yaw0, egim0, yawHedef, egimHedef;

    public static bool Baslat(GameManager gm, Dusman sonZombi, Action bitince)
    {
        if (Aktif || gm == null) return false;
        var fpc = FindObjectOfType<FirstPersonController>();
        if (fpc == null) return false;
        var z = gm.gameObject.AddComponent<ZaferSahnesi>();
        z.gm = gm; z.zombi = sonZombi; z.bitince = bitince; z.fpc = fpc;
        z.Kur();
        return true;
    }

    void Kur()
    {
        Aktif = true;
        bas = Time.unscaledTime;
        vcam = FindObjectOfType<CinemachineVirtualCamera>();
        if (vcam != null) fov0 = vcam.m_Lens.FieldOfView;

        // oyun arayüzü solar
        Canvas kok = gm.EnemyCounter != null && gm.EnemyCounter.canvas != null ? gm.EnemyCounter.canvas.rootCanvas : null;
        if (kok != null)
        {
            hudGrup = kok.GetComponent<CanvasGroup>();
            if (hudGrup == null) hudGrup = kok.gameObject.AddComponent<CanvasGroup>();
            hudAlfa0 = hudGrup.alpha;
        }

        // kendi katmanı: vinyet, bantlar, yazılar, karartma
        var go = new GameObject("ZaferSahnesi", typeof(RectTransform));
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var olcek = go.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var rt = (RectTransform)go.transform;

        vinyet = Resim("Vinyet", rt, VinyetSprite(), new Color(0f, 0f, 0f, 0f));
        Ger(vinyet.rectTransform);
        ustBant = Bant(rt, "UstBant", true);
        altBant = Bant(rt, "AltBant", false);
        TMP_FontAsset font = gm.EnemyCounter != null ? gm.EnemyCounter.font : null;
        // alt bandın ortası, ekranın altına bağlı: tuval 1080'den uzun olunca (4:3, 5:4) merkeze göre konunca bandın üstünde boşta kalıyordu
        etiket = Yazi("Etiket", rt, Dil.T("SON DÜŞMAN DÜŞTÜ"), font, 22f, new Color(1f, 0.69f, 0.12f, 0f), Vector2.zero, new Vector2(900f, 30f));
        etiket.rectTransform.anchorMin = etiket.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        etiket.rectTransform.anchoredPosition = new Vector2(0f, BantBoyu * 0.5f);
        etiket.characterSpacing = 14f;
        etiket.fontStyle = FontStyles.Bold;
        TextMeshProUGUI b = Yazi("Baslik", rt, "", font, 110f, Color.white, new Vector2(0f, 250f), new Vector2(1600f, 130f));
        b.fontStyle = FontStyles.Bold;
        b.characterSpacing = 22f;
        b.outlineWidth = 0.18f;
        b.outlineColor = new Color32(0, 0, 0, 200);
        baslik = b.gameObject.AddComponent<HarfSlam>();
        baslik.ust = new Color32(255, 228, 150, 255);
        baslik.alt = new Color32(240, 150, 40, 255);
        baslik.gecikme = 0.06f;
        baslik.inis = 0.2f;
        baslik.baslangicOlcegi = 2.8f;
        karartma = Resim("Karartma", rt, null, new Color(0f, 0f, 0f, 0f));
        Ger(karartma.rectTransform);

        // bakış son zombiye (yakınsa); yere düşerken göğüs hizası
        Camera cam = gm.benimCam != null ? gm.benimCam : Camera.main;
        if (zombi != null && cam != null)
        {
            Vector3 hedef = zombi.transform.position + Vector3.up * 0.9f;
            Vector3 fark = hedef - cam.transform.position;
            float yatay = new Vector2(fark.x, fark.z).magnitude;
            if (fark.magnitude < 70f && yatay > 0.5f)
            {
                hedefVar = true;
                yaw0 = fpc.transform.eulerAngles.y;
                egim0 = fpc.Egim;
                yawHedef = Mathf.Atan2(fark.x, fark.z) * Mathf.Rad2Deg;
                egimHedef = -Mathf.Atan2(fark.y, yatay) * Mathf.Rad2Deg;
            }
        }
        Time.timeScale = YavasHiz;
        Ses("Zafer/zafer_vurus", 0.85f);
    }

    void Update()
    {
        if (bitti) return;
        float t = Time.unscaledTime - bas;
        // yavaş çekim, sonra 0.6 sn'de normale
        Time.timeScale = t < YavasSure ? YavasHiz : Mathf.Lerp(YavasHiz, 1f, Mathf.Clamp01((t - YavasSure) / 0.6f));
        float p = Yumusak(t / 0.6f);
        ustBant.anchoredPosition = new Vector2(0f, Mathf.Lerp(BantBoyu, 0f, p));
        altBant.anchoredPosition = new Vector2(0f, Mathf.Lerp(-BantBoyu, 0f, p));
        vinyet.color = new Color(0f, 0f, 0f, 0.7f * p);
        if (hudGrup != null) hudGrup.alpha = hudAlfa0 * (1f - p);
        if (hedefVar)
        {
            float u = Yumusak(t / DonusSuresi);
            fpc.transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(yaw0, yawHedef, u), 0f);
            fpc.Egim = Mathf.Lerp(egim0, egimHedef, u);
        }
        if (vcam != null && fov0 > 0f) vcam.m_Lens.FieldOfView = Mathf.Lerp(fov0, fov0 * 0.74f, Yumusak(t / 1.4f));
        Color e = etiket.color;
        e.a = Mathf.Clamp01((t - 0.5f) / 0.4f);
        etiket.color = e;
        if (!baslikOynadi && t >= 1.2f)
        {
            baslikOynadi = true;
            baslik.Oynat(Dil.T("ZAFER"));
            Ses("Zafer/zafer_sting", 0.9f);
        }
        if (t >= ToplamSure)
        {
            karartma.color = new Color(0f, 0f, 0f, Mathf.Clamp01((t - ToplamSure) / KarartmaSuresi));
            if (t >= ToplamSure + KarartmaSuresi) Bitir();
        }
    }

    void Bitir()
    {
        bitti = true;
        Aktif = false;
        if (vcam != null && fov0 > 0f) vcam.m_Lens.FieldOfView = fov0;
        if (hudGrup != null) hudGrup.alpha = hudAlfa0;
        Time.timeScale = 1f;
        bitince?.Invoke();
        StartCoroutine(Erit());
    }

    // panel açıldı (zaman durdu): karartma ve bantlar erir, katman silinir
    IEnumerator Erit()
    {
        float b0 = Time.unscaledTime;
        while (Time.unscaledTime - b0 < 0.8f)
        {
            float u = (Time.unscaledTime - b0) / 0.8f;
            karartma.color = new Color(0f, 0f, 0f, 1f - u);
            ustBant.anchoredPosition = new Vector2(0f, BantBoyu * u);
            altBant.anchoredPosition = new Vector2(0f, -BantBoyu * u);
            vinyet.color = new Color(0f, 0f, 0f, 0.7f * (1f - u));
            // yazı bant altından çekilmeden söner
            Color e = etiket.color; e.a = Mathf.Clamp01(1f - u * 3f); etiket.color = e;
            baslik.alfa = 1f - u;
            yield return null;
        }
        if (canvas != null) Destroy(canvas.gameObject);
        Destroy(this);
    }

    void OnDestroy()
    {
        if (!bitti) { Aktif = false; Time.timeScale = 1f; }
        if (canvas != null) Destroy(canvas.gameObject);
    }

    static void Ses(string yol, float ses)
    {
        var klip = Resources.Load<AudioClip>(yol);
        if (klip != null) SesCalar.Cal2B(klip, ses);
    }

    static float Yumusak(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    static RectTransform Bant(RectTransform ust, string ad, bool ustte)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = new Vector2(0f, ustte ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, ustte ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, ustte ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, BantBoyu);
        rt.anchoredPosition = new Vector2(0f, ustte ? BantBoyu : -BantBoyu);
        var im = g.AddComponent<Image>();
        im.color = Color.black;
        im.raycastTarget = false;
        return rt;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image Resim(string ad, Transform ust, Sprite s, Color c)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        var im = g.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ust, string metin, TMP_FontAsset font, float boy, Color c, Vector2 konum, Vector2 alan)
    {
        var g = new GameObject(ad, typeof(RectTransform));
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = alan;
        var y = g.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = TextAlignmentOptions.Center;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        return y;
    }

    static Sprite vinyetSprite;
    static Sprite VinyetSprite()
    {
        if (vinyetSprite != null) return vinyetSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1.25f, Mathf.Sqrt(dx * dx + dy * dy)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        vinyetSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        vinyetSprite.name = "ZaferVinyet";
        return vinyetSprite;
    }
}
