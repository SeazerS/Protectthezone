using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ekran üstündeki dalga / görev / boss duyurusu: küçük etiket, çarparak inen altın başlık, açıklama, ek satırlar
public class DuyuruKarti : MonoBehaviour
{
    public enum Tur { Normal, Tehlike }

    static readonly Color32 AltinUst = new Color32(255, 216, 88, 255), AltinAlt = new Color32(228, 92, 6, 255);
    static readonly Color32 KirmiziUst = new Color32(255, 160, 128, 255), KirmiziAlt = new Color32(206, 28, 16, 255);
    static readonly Color32 CelikUst = new Color32(238, 244, 248, 255), CelikAlt = new Color32(176, 188, 200, 255);
    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Kirmizi = new Color(1f, 0.33f, 0.26f);
    static readonly Color SicakBeyaz = new Color(1f, 0.97f, 0.88f);

    TextMeshProUGUI etiket, baslik, alt, ek;
    Image zemin;
    RectTransform solCizgi, sagCizgi, solElmas, sagElmas;
    CanvasGroup grup;
    Material baslikMat;
    Vector3[][] taban;
    bool kirli = true;
    float t = -1f, sure;
    Tur tur;
    float cizgiBoy = 120f;

    public bool Gizli { get; set; }
    public bool Acik => t >= 0f && t < sure;

    public static DuyuruKarti Olustur(RectTransform ust, TMP_FontAsset font, Sprite zeminSprite)
    {
        var zm = Resources.Load<Material>("Menu/BaslikZone");
        if (zm == null) return null;
        var go = new GameObject("DuyuruKarti", typeof(RectTransform)) { layer = ust.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -205f);
        rt.sizeDelta = Vector2.zero;
        var k = go.AddComponent<DuyuruKarti>();
        k.Kur(font, zm, Resources.Load<Material>("Menu/BaslikUst"), zeminSprite);
        return k;
    }

    void Kur(TMP_FontAsset font, Material zm, Material um, Sprite zeminSprite)
    {
        grup = gameObject.AddComponent<CanvasGroup>();
        grup.blocksRaycasts = false;
        grup.alpha = 0f;
        zemin = Resim("Zemin", zeminSprite, new Vector2(0f, -6f), new Vector2(1500f, 250f)).GetComponent<Image>();
        solCizgi = Resim("CizgiSol", MenuBasligi.Serit(true), Vector2.zero, new Vector2(0f, 2f), new Vector2(1f, 0.5f));
        sagCizgi = Resim("CizgiSag", MenuBasligi.Serit(false), Vector2.zero, new Vector2(0f, 2f), new Vector2(0f, 0.5f));
        solElmas = Resim("ElmasSol", MenuBasligi.Beyaz(), Vector2.zero, new Vector2(7f, 7f));
        sagElmas = Resim("ElmasSag", MenuBasligi.Beyaz(), Vector2.zero, new Vector2(7f, 7f));
        solElmas.localRotation = sagElmas.localRotation = Quaternion.Euler(0f, 0f, 45f);

        etiket = Yazi("Etiket", font, um, 24f, 16f, new Vector2(0f, 74f), 40f);
        baslikMat = new Material(zm);
        baslik = Yazi("Baslik", font, baslikMat, 76f, 6f, new Vector2(0f, 6f), 100f);
        baslik.enableAutoSizing = true;
        baslik.fontSizeMin = 46f;
        baslik.fontSizeMax = 76f;
        alt = Yazi("Alt", font, um, 28f, 4f, new Vector2(0f, -62f), 40f);
        alt.enableAutoSizing = true;
        alt.fontSizeMin = 20f;
        alt.fontSizeMax = 28f;
        ek = Yazi("Ek", font, um, 23f, 3f, new Vector2(0f, -100f), 70f);
        ek.richText = true;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Degisti);
    }

    void OnDestroy()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Degisti);
        if (baslikMat != null) Destroy(baslikMat);
    }

    void Degisti(Object o)
    {
        if (o == baslik) kirli = true;
    }

    public void Goster(string etiketYazi, string baslikYazi, string altYazi, string ekYazi, float gosterim, Tur yeniTur)
    {
        tur = yeniTur;
        etiket.text = etiketYazi ?? "";
        baslik.text = baslikYazi ?? "";
        alt.text = altYazi ?? "";
        ek.text = ekYazi ?? "";
        sure = Mathf.Max(1.2f, gosterim);
        t = 0f;
        Color e = tur == Tur.Tehlike ? Kirmizi : Amber;
        etiket.color = Color.white;
        foreach (var r in new[] { solCizgi, sagCizgi, solElmas, sagElmas }) r.GetComponent<Image>().color = e;
        baslikMat.SetColor(ShaderUtilities.ID_GlowColor, tur == Tur.Tehlike ? new Color(1f, 0.1f, 0.04f, 0.85f) : new Color(1f, 0.42f, 0.03f, 0.8f));
        // etiketin iki yanına çizgi
        etiket.ForceMeshUpdate();
        float yarim = etiket.text.Length > 0 ? etiket.textBounds.extents.x + 18f : 8f;
        Vector2 ep = etiket.rectTransform.anchoredPosition;
        solCizgi.anchoredPosition = new Vector2(-yarim, ep.y);
        sagCizgi.anchoredPosition = new Vector2(yarim, ep.y);
        solElmas.anchoredPosition = new Vector2(-yarim + 4f, ep.y);
        sagElmas.anchoredPosition = new Vector2(yarim - 4f, ep.y);
        kirli = true;
        Ciz();
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void LateUpdate()
    {
        if (t < 0f) return;
        if (!Gizli) t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (t >= sure)
        {
            t = -1f;
            grup.alpha = 0f;
            return;
        }
        Ciz();
    }

    void Ciz()
    {
        float cikis = 1f - Yumusak((t - (sure - 0.45f)) / 0.45f);
        grup.alpha = Gizli ? 0f : Yumusak(t / 0.2f) * cikis;
        var rt = (RectTransform)transform;
        rt.anchoredPosition = new Vector2(0f, -205f + (1f - cikis) * 14f);
        zemin.color = new Color(0f, 0f, 0f, 0.72f);

        float uz = Mathf.Pow(Yumusak((t - 0.08f) / 0.4f), 0.6f);
        solCizgi.sizeDelta = sagCizgi.sizeDelta = new Vector2(cizgiBoy * uz, 2f);
        float pe = Mathf.Clamp01((t - 0.08f) / 0.25f);
        solElmas.localScale = sagElmas.localScale = Vector3.one * (pe <= 0f ? 0f : 1f + 0.5f * Mathf.Sin(pe * Mathf.PI) * (1f - pe));
        Renk(etiket, tur == Tur.Tehlike ? Kirmizi : Amber, Yumusak((t - 0.05f) / 0.25f));
        float altA = Yumusak((t - 0.35f) / 0.3f);
        Renk(alt, CelikUst, altA);
        alt.rectTransform.anchoredPosition = new Vector2(0f, -62f - (1f - altA) * 10f);
        Renk(ek, Color.white, Yumusak((t - 0.5f) / 0.3f));
        BaslikCiz();
    }

    static void Renk(TMP_Text y, Color c, float a)
    {
        c.a = Mathf.Clamp01(a);
        y.color = c;
    }

    // harfler sırayla büyükten çarparak iner, inerken beyaz parlar; sonra bir kez ışık geçer
    void BaslikCiz()
    {
        if (kirli)
        {
            baslik.ForceMeshUpdate();
            var mi0 = baslik.textInfo.meshInfo;
            taban = new Vector3[mi0.Length][];
            for (int i = 0; i < mi0.Length; i++) taban[i] = (Vector3[])mi0[i].vertices.Clone();
            kirli = false;
        }
        var ti = baslik.textInfo;
        if (taban == null || ti.characterCount == 0) return;
        Color32 cu = tur == Tur.Tehlike ? KirmiziUst : AltinUst, ca = tur == Tur.Tehlike ? KirmiziAlt : AltinAlt;
        Bounds kb = baslik.textBounds;
        float bant = t > 0.75f ? -0.3f + 1.6f * ((t - 0.75f) / 0.6f) : -9f;
        int gorunen = 0;
        int toplam = 0;
        for (int i = 0; i < ti.characterCount; i++) if (ti.characterInfo[i].isVisible) toplam++;
        float aralik = Mathf.Min(0.03f, 0.35f / Mathf.Max(1, toplam));
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int m = ci.materialReferenceIndex, v = ci.vertexIndex;
            if (m >= taban.Length || v + 3 >= taban[m].Length) continue;
            var kay = taban[m];
            var hedef = ti.meshInfo[m].vertices;
            var renk = ti.meshInfo[m].colors32;
            float h0 = 0.1f + gorunen * aralik;
            float p = Mathf.Clamp01((t - h0) / 0.18f);
            float e = p * p * p;
            float sonra = t - h0 - 0.18f;
            float olcek = Mathf.Lerp(1.9f, 1f, e);
            if (sonra > 0f) olcek *= 1f - 0.06f * Mathf.Exp(-sonra * 12f) * Mathf.Cos(sonra * 38f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            for (int j = 0; j < 4; j++) hedef[v + j] = merkez + (kay[v + j] - merkez) * olcek + Vector3.up * ((1f - e) * 30f);
            float flas = sonra >= 0f ? Mathf.Exp(-sonra * 6f) : 0f;
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = kay[v + j];
                Color c = j == 1 || j == 2 ? (Color)cu : (Color)ca;
                float u = (q.x - kb.min.x) / Mathf.Max(1f, kb.size.x) + (q.y - kb.min.y) / Mathf.Max(1f, kb.size.y) * 0.25f;
                float b = Mathf.Exp(-Mathf.Pow((u - bant) / 0.1f, 2f)) * 0.75f;
                c = Color.Lerp(c, SicakBeyaz, Mathf.Clamp01(flas * 0.8f + b));
                c.a = Yumusak(p * 3f);
                renk[v + j] = c;
            }
            gorunen++;
        }
        baslik.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        baslikMat.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(0.45f + 0.5f * Mathf.Exp(-Mathf.Max(0f, t - 0.4f) * 3f)));
    }

    RectTransform Resim(string ad, Sprite s, Vector2 konum, Vector2 boy, Vector2? pivot = null)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
        var rt = (RectTransform)g.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boy;
        var im = g.AddComponent<Image>();
        im.sprite = s;
        im.raycastTarget = false;
        return rt;
    }

    TextMeshProUGUI Yazi(string ad, TMP_FontAsset font, Material mat, float boy, float aralik, Vector2 konum, float yukseklik)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
        var rt = (RectTransform)g.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(1400f, yukseklik);
        var y = g.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        if (mat != null) y.fontSharedMaterial = mat;
        y.fontSize = boy;
        y.characterSpacing = aralik;
        y.alignment = TextAlignmentOptions.Center;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        y.color = new Color(1f, 1f, 1f, 0f);
        return y;
    }
}
