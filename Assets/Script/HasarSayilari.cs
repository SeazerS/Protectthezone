using TMPro;
using UnityEngine;
using UnityEngine.UI;

// vurulan zombinin üstünde hasar sayısı (aynı zombiye art arda gelenler tek sayıda toplanır, büyüyerek) ve
// vurulunca bir süre görünen can çubuğu (az önce kaybettiği can açık renkte erir); yankının vuruşları mavi
public class HasarSayilari : MonoBehaviour
{
    class Sayi
    {
        public RectTransform rt;
        public TextMeshProUGUI yazi;
        public Dusman d;
        public Vector3 dunya;
        public Color renk;
        public Vector2 kayma;
        public float toplam, bas = -10f, son = -10f, pop = -10f;
        public bool acik, buyuk;
    }

    class Cubuk
    {
        public RectTransform rt, dolgu, iz;
        public CanvasGroup grup;
        public Dusman d;
        public float son = -10f, izOran = 1f, izBekle, olum = -1f;
        public bool acik;
    }

    const int SayiAdet = 16, CubukAdet = 10;
    const float SayiOmru = 0.85f, Birlesme = 0.16f, CubukSuresi = 2.6f;
    static readonly Color Beyaz = new Color(0.95f, 0.96f, 0.97f), Kafa = new Color(1f, 0.69f, 0.13f);
    static readonly Color YankiRengi = new Color(0.44f, 0.89f, 1f), Gri = new Color(0.62f, 0.62f, 0.62f);

    static HasarSayilari etkin;
    readonly Sayi[] sayilar = new Sayi[SayiAdet];
    readonly Cubuk[] cubuklar = new Cubuk[CubukAdet];
    RectTransform alan;
    Canvas kok;

    public static HasarSayilari Kur(RectTransform ust, TMP_FontAsset font, Canvas canvas)
    {
        var rt = Obje("HasarSayilari", ust);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var h = rt.gameObject.AddComponent<HasarSayilari>();
        h.alan = rt;
        h.kok = canvas;
        // çubuklar sayıların altında
        for (int i = 0; i < CubukAdet; i++) h.cubuklar[i] = h.CubukKur(i);
        for (int i = 0; i < SayiAdet; i++) h.sayilar[i] = h.SayiKur(i, font);
        etkin = h;
        return h;
    }

    void OnEnable() { SilahTemel.HasarVerildi += Vuruldu; }
    void OnDisable() { SilahTemel.HasarVerildi -= Vuruldu; }
    void OnDestroy() { if (etkin == this) etkin = null; }

    void Vuruldu(Dusman d, Vector3 nokta, float hasar, bool kafa, bool oldu)
    {
        Ekle(d, nokta, hasar, hasar <= 0f ? Gri : kafa ? Kafa : Beyaz, kafa);
    }

    // yankının vuruşu: mavi sayı
    public static void YankiHasari(Dusman d, Vector3 nokta, float hasar)
    {
        if (etkin != null) etkin.Ekle(d, nokta, hasar, YankiRengi, false);
    }

    void Ekle(Dusman d, Vector3 nokta, float hasar, Color renk, bool buyuk)
    {
        if (d == null) return;
        float t = Time.unscaledTime;
        Sayi s = null;
        // aynı zombiye kısa arayla aynı renkte gelen: tek sayı büyür (saçma, keleş serisi)
        foreach (var x in sayilar)
            if (x.acik && x.d == d && x.renk == renk && t - x.son < Birlesme) { s = x; break; }
        if (s == null)
        {
            s = sayilar[0];
            foreach (var x in sayilar)
            {
                if (!x.acik) { s = x; break; }
                if (x.son < s.son) s = x;
            }
            s.acik = true;
            s.d = d;
            s.renk = renk;
            s.toplam = 0f;
            s.bas = t;
            s.buyuk = false;
            s.kayma = new Vector2(Random.Range(-26f, 26f), Random.Range(-4f, 12f));
            s.rt.gameObject.SetActive(true);
        }
        s.toplam += Mathf.Max(0f, hasar);
        s.son = t;
        s.pop = t;
        s.dunya = nokta;
        s.buyuk |= buyuk;
        s.yazi.text = Mathf.RoundToInt(s.toplam).ToString();
        s.yazi.fontSize = s.buyuk ? 34f : 27f;
        if (hasar > 0f && d.GetComponent<BossZombi>() == null) CubukGoster(d, hasar);
    }

    void CubukGoster(Dusman d, float hasar)
    {
        Cubuk c = null;
        foreach (var x in cubuklar) if (x.acik && x.d == d) { c = x; break; }
        if (c == null)
        {
            c = cubuklar[0];
            foreach (var x in cubuklar)
            {
                if (!x.acik) { c = x; break; }
                if (x.son < c.son) c = x;
            }
            c.acik = true;
            c.d = d;
            // çubuk hasar işlendikten sonra açılıyor: ilk isabetin götürdüğü can da açık renkte erisin
            c.izOran = d.MaxCan > 0f ? Mathf.Clamp01((d.heal + hasar) / d.MaxCan) : Mathf.Clamp01(d.CanOrani + 0.001f);
            c.olum = -1f;
            c.rt.gameObject.SetActive(true);
        }
        c.son = Time.unscaledTime;
        c.izBekle = Time.unscaledTime + 0.35f;
    }

    void LateUpdate()
    {
        bool gizli = GameManager.isGamePaused;
        float t = Time.unscaledTime;
        foreach (var s in sayilar)
        {
            if (!s.acik) continue;
            float gecen = t - s.son;
            if (gecen >= SayiOmru || s.d == null && gecen > 0.2f)
            {
                s.acik = false;
                s.rt.gameObject.SetActive(false);
                continue;
            }
            bool gorunur = Ekranda(s.dunya, out Vector2 yerel) && !gizli;
            s.yazi.enabled = gorunur;
            if (!gorunur) continue;
            float yuksel = 42f * (1f - (1f - Mathf.Clamp01(gecen / SayiOmru)) * (1f - Mathf.Clamp01(gecen / SayiOmru)));
            s.rt.anchoredPosition = yerel + s.kayma + new Vector2(0f, 26f + yuksel);
            float p = Mathf.Clamp01((t - s.pop) / 0.12f);
            float olcek = 1f + 0.55f * (1f - p) * (1f - p);
            s.rt.localScale = new Vector3(olcek, olcek, 1f);
            Color c = Color.Lerp(Color.white, s.renk, p);
            c.a = Mathf.Clamp01((SayiOmru - gecen) / 0.3f);
            s.yazi.color = c;
        }

        foreach (var c in cubuklar)
        {
            if (!c.acik) continue;
            bool olu = c.d == null || c.d.OlduMu;
            if (olu && c.olum < 0f) c.olum = t;
            float sure = t - c.son;
            float alfa = olu ? Mathf.Clamp01(1f - (t - c.olum) / 0.25f) : Mathf.Clamp01((CubukSuresi - sure) / 0.4f);
            if (alfa <= 0f || c.d == null)
            {
                c.acik = false;
                c.rt.gameObject.SetActive(false);
                continue;
            }
            Vector3 tepe = c.d.KafaUstu;
            bool gorunur = Ekranda(tepe, out Vector2 yerel) && !gizli && Uzaklik(tepe) < 70f;
            c.grup.alpha = gorunur ? alfa : 0f;
            if (!gorunur) continue;
            c.rt.anchoredPosition = yerel;
            float oran = olu ? 0f : c.d.CanOrani;
            SetX(c.dolgu, oran);
            // kaybedilen can az bekleyip erir
            if (t > c.izBekle) c.izOran = Mathf.MoveTowards(c.izOran, oran, Time.unscaledDeltaTime * 1.4f);
            if (c.izOran < oran) c.izOran = oran;
            SetX(c.iz, c.izOran);
        }
    }

    static void SetX(RectTransform r, float oran)
    {
        Vector2 a = r.anchorMax;
        a.x = Mathf.Clamp01(oran);
        r.anchorMax = a;
    }

    float Uzaklik(Vector3 p)
    {
        Camera kam = Kamera();
        return kam != null ? Vector3.Distance(kam.transform.position, p) : 0f;
    }

    static Camera Kamera() => GameManager.Instance != null && GameManager.Instance.benimCam != null ? GameManager.Instance.benimCam : Camera.main;

    bool Ekranda(Vector3 dunya, out Vector2 yerel)
    {
        yerel = Vector2.zero;
        Camera kam = Kamera();
        if (kam == null) return false;
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        if (ekran.z <= 0.1f) return false;
        Camera uiKam = kok != null && kok.renderMode != RenderMode.ScreenSpaceOverlay ? kok.worldCamera : null;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran, uiKam, out yerel);
    }

    Sayi SayiKur(int i, TMP_FontAsset font)
    {
        var rt = Obje("Sayi" + i, alan);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(160f, 40f);
        var y = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.fontSize = 27f;
        y.fontStyle = FontStyles.Bold;
        y.alignment = TextAlignmentOptions.Center;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        y.characterSpacing = 2f;
        y.outlineWidth = 0.28f;
        y.outlineColor = new Color32(0, 0, 0, 225);
        rt.gameObject.SetActive(false);
        return new Sayi { rt = rt, yazi = y };
    }

    Cubuk CubukKur(int i)
    {
        var rt = Obje("CanCubugu" + i, alan);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(78f, 8f);
        var grup = rt.gameObject.AddComponent<CanvasGroup>();
        grup.blocksRaycasts = false;
        grup.interactable = false;
        Resim("Kenar", rt, new Color(0f, 0f, 0f, 0.7f), new Vector2(-1f, -1f), new Vector2(1f, 1f));
        Resim("Zemin", rt, new Color(0.06f, 0.07f, 0.09f, 0.85f), Vector2.zero, Vector2.zero);
        var iz = Resim("Iz", rt, new Color(1f, 0.88f, 0.62f, 0.95f), new Vector2(1f, 1f), new Vector2(-1f, -1f));
        var dolgu = Resim("Dolgu", rt, new Color(0.9f, 0.2f, 0.17f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f));
        rt.gameObject.SetActive(false);
        return new Cubuk { rt = rt, grup = grup, iz = iz, dolgu = dolgu };
    }

    static RectTransform Resim(string ad, RectTransform ust, Color renk, Vector2 offMin, Vector2 offMax)
    {
        var rt = Obje(ad, ust);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.offsetMin = offMin;
        rt.offsetMax = offMax;
        var im = rt.gameObject.AddComponent<Image>();
        im.color = renk;
        im.raycastTarget = false;
        return rt;
    }

    static RectTransform Obje(string ad, Transform ust)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = ust.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        return rt;
    }
}
