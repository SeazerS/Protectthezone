using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// mermi kutularını ekranda gösteriyor, kutu ekran dışındaysa kenarda ok çıkıyor
public class KutuIsaretleri : MonoBehaviour
{
    class Isaret
    {
        public MermiKutusu kutu;
        public RectTransform kok, govde, ok;
        public Image rozet, cerceve, ikon, okResim;
        public TextMeshProUGUI yazi;
    }

    static readonly Color Renk = new Color(0.45f, 0.80f, 1f);
    // silah resimleri koyu, açık zeminde daha iyi seçiliyor
    static readonly Color RozetZemini = new Color(0.82f, 0.90f, 0.97f, 0.6f);
    const float Boy = 44f;
    const float Kenar = 64f;
    const float YakindaGizle = 5f;

    readonly List<Isaret> isaretler = new List<Isaret>();
    RectTransform alan;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;

    public static KutuIsaretleri Kur(RectTransform ust, TMP_FontAsset font)
    {
        var rt = new GameObject("KutuIsaretleri", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var k = rt.gameObject.AddComponent<KutuIsaretleri>();
        k.alan = rt;
        k.font = font;
        k.canvas = ust.GetComponentInParent<Canvas>().rootCanvas;
        return k;
    }

    bool IsaretiVar(MermiKutusu k)
    {
        for (int n = 0; n < isaretler.Count; n++) if (isaretler[n].kutu == k) return true;
        return false;
    }

    void LateUpdate()
    {
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel == null) return;
        foreach (var k in MermiKutusu.Hepsi)
            if (k != null && !IsaretiVar(k)) isaretler.Add(Olustur(k, gorsel));

        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        bool gizle = kam == null || GameManager.isGamePaused;
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(Kenar, Kenar);

        for (int n = isaretler.Count - 1; n >= 0; n--)
        {
            var i = isaretler[n];
            if (i.kutu == null || !i.kutu.isActiveAndEnabled) { Destroy(i.kok.gameObject); isaretler.RemoveAt(n); continue; }

            Vector3 dunya = i.kutu.transform.position + Vector3.up * 1.2f;
            float uzaklik = gizle ? 0f : Vector3.Distance(kam.transform.position, dunya);
            // dibindeyken kutu zaten görünüyor, işaret kalabalık yapmasın
            bool aktif = !gizle && uzaklik > YakindaGizle;
            if (i.kok.gameObject.activeSelf != aktif) i.kok.gameObject.SetActive(aktif);
            if (!aktif) continue;

            Vector3 ekran = kam.WorldToScreenPoint(dunya);
            bool arkada = ekran.z < 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 yerel);
            if (arkada) yerel = -yerel;
            bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || Mathf.Abs(yerel.y) > yari.y;
            if (disarida)
            {
                Vector2 yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
                float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), yari.y / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
                yerel = yon * t;
                i.ok.anchoredPosition = yon * (Boy * 0.5f + 12f);
                i.ok.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f);
            }
            i.kok.anchoredPosition = yerel;
            if (i.ok.gameObject.activeSelf != disarida) i.ok.gameObject.SetActive(disarida);

            // kutunun içindeki silahın resmi (kutu doğunca belli oluyor)
            if (i.ikon.sprite != i.kutu.Olusan_Silah_Resmi) i.ikon.sprite = i.kutu.Olusan_Silah_Resmi;
            i.ikon.enabled = i.ikon.sprite != null;

            float alfa = disarida ? 0.85f : Mathf.Lerp(0.5f, 0.9f, Mathf.InverseLerp(8f, 30f, uzaklik));
            Color c = Renk; c.a = alfa;
            i.cerceve.color = c;
            i.okResim.color = c;
            i.ikon.color = new Color(1f, 1f, 1f, alfa);
            i.rozet.color = new Color(RozetZemini.r, RozetZemini.g, RozetZemini.b, RozetZemini.a * alfa);
            i.yazi.color = new Color(0.92f, 0.94f, 0.96f, alfa);
            string metin = Mathf.RoundToInt(uzaklik) + " m";
            if (i.yazi.text != metin) i.yazi.text = metin;
        }
    }

    Isaret Olustur(MermiKutusu k, SavunmaGorselleri g)
    {
        var i = new Isaret { kutu = k };
        i.kok = Obje("MermiIsareti", alan, Vector2.zero);
        i.govde = Obje("Govde", i.kok, Vector2.zero);
        i.rozet = Resim("Rozet", i.govde, g.rozet, Boy, Vector2.zero);
        i.cerceve = Resim("Cerceve", i.govde, g.rozetCerceve, Boy, Vector2.zero);
        i.ikon = Resim("Silah", i.govde, null, Boy * 0.8f, Vector2.zero);
        i.okResim = Resim("Ok", i.govde, g.ok, 22f, Vector2.zero);
        i.ok = i.okResim.rectTransform;
        i.ok.gameObject.SetActive(false);

        var yrt = Obje("Yazi", i.govde, new Vector2(0f, -Boy * 0.5f - 16f));
        yrt.sizeDelta = new Vector2(160f, 26f);
        i.yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) i.yazi.font = font;
        i.yazi.fontSize = 17f;
        i.yazi.characterSpacing = 3f;
        i.yazi.alignment = TextAlignmentOptions.Center;
        i.yazi.outlineWidth = 0.2f;
        i.yazi.outlineColor = new Color32(0, 0, 0, 200);
        i.yazi.raycastTarget = false;
        i.yazi.enableWordWrapping = false;
        return i;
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
