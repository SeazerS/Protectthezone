using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ekran üstündeki dalga / görev / boss duyurusu: küçük etiket, damga gibi inen başlık, açıklama, ek satırlar.
// 23.11 akşam: parlak altın gradyan + ışıltı + üstünden geçen ışık bandı atari / mobil oyun gibi duruyordu; şimdi şablon levha dili:
// tek renk kemik beyazı (tehlikede kan kızılı) harf, koyu kontur, parıltı yok
public class DuyuruKarti : MonoBehaviour
{
    public enum Tur { Normal, Tehlike }

    static readonly Color32 AltinUst = new Color32(236, 228, 208, 255), AltinAlt = new Color32(236, 228, 208, 255);
    static readonly Color32 KirmiziUst = new Color32(222, 72, 56, 255), KirmiziAlt = new Color32(222, 72, 56, 255);
    static readonly Color32 CelikUst = new Color32(238, 244, 248, 255), CelikAlt = new Color32(176, 188, 200, 255);
    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Kirmizi = new Color(1f, 0.33f, 0.26f);
    static readonly Color SicakBeyaz = new Color(1f, 0.97f, 0.88f);

    static readonly Color Kemik = new Color32(236, 228, 208, 255);

    TextMeshProUGUI etiket, baslik, alt;
    Image zemin;
    RectTransform solCizgi, sagCizgi, solElmas, sagElmas, ayrac;

    // 25.11: ek satırlar tek yazıda üst üste biniyordu; şimdi brifing tablosu: "ETİKET\tdeğer" satırında etiket sütunu sağa, değer sola yaslı,
    // sekmesiz satır ortada
    const int SatirSiniri = 5;
    const float SatirAdim = 30f, SutunArasi = 22f, DegerBoy = 21f, BlokSiniri = 820f;
    readonly TextMeshProUGUI[] ekEtiket = new TextMeshProUGUI[SatirSiniri], ekDeger = new TextMeshProUGUI[SatirSiniri];
    int satirSayisi;
    float ayracBoy;
    public string EkMetni { get; private set; } = "";
    // kartın alt kenarı (ekranın üstüne göre): altına kayan şeritler (mola, saldırı) buna bakar
    public float Alt { get; private set; } = -336f;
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
        // ışıltılı menü malzemesi yerine yazı tipinin kendi malzemesi + koyu kontur (baslikMat boş kalır)
        baslik = Yazi("Baslik", font, null, 68f, 10f, new Vector2(0f, 6f), 100f);
        // 05.12: İngilizce uzun başlık ("PROTECT THE GENERATORS") sağ üstteki yıldız hedefleri paneline binmesin: dar kutu, yazı küçülür
        baslik.rectTransform.sizeDelta = new Vector2(1100f, 100f);
        baslik.enableAutoSizing = true;
        // EN "THE EXECUTIONER CRUSHED THE DEFENSE!" 42'de de kutudan taşıyordu
        baslik.fontSizeMin = 36f;
        baslik.fontSizeMax = 68f;
        baslik.fontStyle = FontStyles.Bold;
        baslik.outlineWidth = 0.22f;
        baslik.outlineColor = new Color32(8, 7, 6, 235);
        alt = Yazi("Alt", font, um, 28f, 4f, new Vector2(0f, -62f), 40f);
        alt.enableAutoSizing = true;
        alt.fontSizeMin = 20f;
        alt.fontSizeMax = 28f;
        ayrac = Resim("Ayrac", MenuBasligi.Beyaz(), Vector2.zero, new Vector2(0f, 1f));
        for (int i = 0; i < SatirSiniri; i++)
        {
            // taban çizgisine hizalı: küçük etiket ile büyük değer aynı satırda otursun
            ekEtiket[i] = Yazi("EkEtiket" + i, font, um, 16f, 10f, Vector2.zero, 34f);
            ekEtiket[i].alignment = TextAlignmentOptions.BaselineRight;
            ekEtiket[i].rectTransform.pivot = new Vector2(1f, 0.5f);
            ekDeger[i] = Yazi("EkDeger" + i, font, um, DegerBoy, 2f, Vector2.zero, 34f);
            ekDeger[i].alignment = TextAlignmentOptions.BaselineLeft;
            ekDeger[i].rectTransform.pivot = new Vector2(0f, 0.5f);
        }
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
        EkMetni = ekYazi ?? "";
        sure = Mathf.Max(1.2f, gosterim);
        t = 0f;
        Color e = tur == Tur.Tehlike ? Kirmizi : Amber;
        etiket.color = Color.white;
        foreach (var r in new[] { solCizgi, sagCizgi, solElmas, sagElmas }) r.GetComponent<Image>().color = e;
        if (baslikMat != null) baslikMat.SetColor(ShaderUtilities.ID_GlowColor, tur == Tur.Tehlike ? new Color(1f, 0.1f, 0.04f, 0.85f) : new Color(1f, 0.42f, 0.03f, 0.8f));
        // etiketin iki yanına çizgi
        etiket.ForceMeshUpdate();
        float yarim = etiket.text.Length > 0 ? etiket.textBounds.extents.x + 18f : 8f;
        Vector2 ep = etiket.rectTransform.anchoredPosition;
        solCizgi.anchoredPosition = new Vector2(-yarim, ep.y);
        sagCizgi.anchoredPosition = new Vector2(yarim, ep.y);
        solElmas.anchoredPosition = new Vector2(-yarim + 4f, ep.y);
        sagElmas.anchoredPosition = new Vector2(yarim - 4f, ep.y);
        EkDiz(e);
        kirli = true;
        Ciz();
    }

    void EkDiz(Color vurgu)
    {
        string[] satirlar = EkMetni.Length > 0 ? EkMetni.Split('\n') : System.Array.Empty<string>();
        satirSayisi = 0;
        float etiketGen = 0f, degerGen = 0f, ortaGen = 0f;
        for (int i = 0; i < SatirSiniri; i++)
        {
            string s = i < satirlar.Length ? satirlar[i].Trim('\r') : "";
            int sekme = s.IndexOf('\t');
            ekDeger[i].fontSize = DegerBoy;
            ekEtiket[i].text = sekme >= 0 ? s.Substring(0, sekme) : "";
            ekDeger[i].text = sekme >= 0 ? s.Substring(sekme + 1) : s;
            bool dolu = s.Length > 0;
            ekEtiket[i].gameObject.SetActive(dolu && sekme >= 0);
            ekDeger[i].gameObject.SetActive(dolu);
            if (!dolu) continue;
            satirSayisi = i + 1;
            if (sekme >= 0)
            {
                etiketGen = Mathf.Max(etiketGen, ekEtiket[i].GetPreferredValues(ekEtiket[i].text).x);
                degerGen = Mathf.Max(degerGen, ekDeger[i].GetPreferredValues(ekDeger[i].text).x);
            }
            else ortaGen = Mathf.Max(ortaGen, ekDeger[i].GetPreferredValues(ekDeger[i].text).x);
        }

        // EN uzun YANKI satırı sağ üstteki Yankı kartına değiyordu: tablo 820'yi geçerse değerler birlikte küçülür
        if (etiketGen > 0f && etiketGen + SutunArasi + degerGen > BlokSiniri)
        {
            float oran = Mathf.Max(0.72f, (BlokSiniri - etiketGen - SutunArasi) / degerGen);
            for (int i = 0; i < satirSayisi; i++)
                if (ekEtiket[i].gameObject.activeSelf) ekDeger[i].fontSize = DegerBoy * oran;
            degerGen *= oran;
        }
        // tablo bütün olarak ortada: etiket sütunu en uzun etikete, değer sütunu en uzun değere göre
        float blok = etiketGen > 0f ? etiketGen + SutunArasi + degerGen : 0f;
        float sol = -blok * 0.5f;
        float ayracY = alt.text.Length > 0 ? -89f : -46f;
        float y0 = ayracY - 25f;
        for (int i = 0; i < satirSayisi; i++)
        {
            float y = y0 - i * SatirAdim;
            var d = ekDeger[i];
            if (ekEtiket[i].gameObject.activeSelf)
            {
                ekEtiket[i].rectTransform.anchoredPosition = new Vector2(sol + etiketGen, y);
                d.alignment = TextAlignmentOptions.BaselineLeft;
                d.rectTransform.pivot = new Vector2(0f, 0.5f);
                d.rectTransform.anchoredPosition = new Vector2(sol + etiketGen + SutunArasi, y);
            }
            else
            {
                d.alignment = TextAlignmentOptions.Baseline;
                d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                d.rectTransform.anchoredPosition = new Vector2(0f, y);
            }
        }

        // başlık / açıklama ile tablo arasında ince çizgi; zemin tabloyu da örtecek kadar uzar
        ayrac.gameObject.SetActive(satirSayisi > 0);
        ayrac.anchoredPosition = new Vector2(0f, ayracY);
        ayrac.GetComponent<Image>().color = new Color(vurgu.r, vurgu.g, vurgu.b, 0.35f);
        ayracBoy = Mathf.Max(blok, ortaGen) + 70f;
        float ust = 119f;
        float taban = satirSayisi > 0 ? Mathf.Min(-131f, y0 - (satirSayisi - 1) * SatirAdim - 56f) : -131f;
        zemin.rectTransform.sizeDelta = new Vector2(1500f, ust - taban);
        zemin.rectTransform.anchoredPosition = new Vector2(0f, (ust + taban) * 0.5f);
        Alt = -205f + taban;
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
        // gizliyken (bitiş ekranı) zaman durur: bir kez sakla, her karede çizme
        if (Gizli) { if (grup.alpha != 0f) grup.alpha = 0f; return; }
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
        // tablo satırları sırayla belirir
        Color etiketRengi = tur == Tur.Tehlike ? Kirmizi : Amber;
        for (int i = 0; i < satirSayisi; i++)
        {
            float a = Yumusak((t - 0.5f - i * 0.09f) / 0.3f);
            Renk(ekEtiket[i], etiketRengi, a);
            Renk(ekDeger[i], Kemik, a);
        }
        if (satirSayisi > 0) ayrac.sizeDelta = new Vector2(ayracBoy * Yumusak((t - 0.4f) / 0.35f), 1f);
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
        // ışık bandı yok (parlak yüzey hissi veriyordu)
        const float bant = -9f;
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
            // damga: daha az büyükten, daha kısa yoldan iner
            float olcek = Mathf.Lerp(1.45f, 1f, e);
            if (sonra > 0f) olcek *= 1f - 0.05f * Mathf.Exp(-sonra * 12f) * Mathf.Cos(sonra * 38f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            for (int j = 0; j < 4; j++) hedef[v + j] = merkez + (kay[v + j] - merkez) * olcek + Vector3.up * ((1f - e) * 18f);
            float flas = sonra >= 0f ? Mathf.Exp(-sonra * 9f) * 0.6f : 0f;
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
        if (baslikMat != null) baslikMat.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(0.45f + 0.5f * Mathf.Exp(-Mathf.Max(0f, t - 0.4f) * 3f)));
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
