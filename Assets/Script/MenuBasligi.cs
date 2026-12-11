using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ana menü başlığı: üstte ince PROTECT THE, altta dev altın ZONE; harfler çarparak iner, ışık geçer, kıvılcım uçar
public class MenuBasligi : MonoBehaviour
{
    [Header("Yazi")]
    public float zoneBoyu = 230f;
    public float ustBoyu = 62f;
    [Tooltip("ZONE harflerinin alt cizgisi (panelin ustunden, px).")]
    public float zoneAlt = -372f;
    public float solKenar = 172f;

    [Header("Acilis")]
    public float gecikme = 0.25f;
    public float harfAraligi = 0.11f;
    public float inisSuresi = 0.26f;

    [Header("Surekli")]
    [Tooltip("Isik bandi kac saniyede bir gecer.")]
    public float parlamaAraligi = 6.5f;
    public int kivilcimSayisi = 32;

    static readonly Color32 ZoneUst = new Color32(255, 216, 88, 255), ZoneAlt = new Color32(228, 92, 6, 255);
    static readonly Color32 CelikUst = new Color32(238, 244, 248, 255), CelikAlt = new Color32(160, 174, 188, 255);
    static readonly Color32 AltUst = new Color32(255, 224, 146, 255), AltAlt = new Color32(232, 150, 46, 255);
    static readonly Color SicakBeyaz = new Color(1f, 0.97f, 0.88f);
    static readonly Color Amber = new Color(1f, 0.69f, 0.12f);

    [Header("Alt yazi")]
    public float altBoyu = 28f;
    [Tooltip("ZONE harflerinin altindan alt yazinin ortasina (px).")]
    public float altMesafe = 40f;

    TextMeshProUGUI zone, ust, alt;
    RectTransform arkaIsik;
    Image arkaIsikResim;
    Material zoneMat;
    Vector3[][] zoneTaban, ustTaban, altTaban;
    bool zoneKirli = true, ustKirli = true, altKirli = true;
    Rect zoneKutu;
    // alt yazının iki yanındaki süs çizgileri (eski çubuğun yerine)
    RectTransform solCizgi, sagCizgi, solElmas, sagElmas, solParilti, sagParilti;
    float cizgiBoy;
    float bas;
    Vector2 sarsinti, sarsintiHiz;
    readonly HashSet<int> inenler = new HashSet<int>();
    int titreyenHarf = -1;
    float titremeBas = -10f, sonrakiTitreme;
    bool kuruldu;

    struct Kivilcim { public RectTransform rt; public Image im; public Vector2 p, v; public float yas, omur, boy, faz; }
    readonly List<Kivilcim> kivilcimlar = new List<Kivilcim>();
    static Sprite nokta, hale;

    [Header("Yerlesim")]
    [Tooltip("Ortali: giris sonundaki kart gibi ebeveynin tam ortasinda.")]
    public bool ortali;
    Vector2 capa = new Vector2(0f, 1f);

    // giriş sonundaki kart için: ebeveynin ortasında, yazılarını kendisi kurar
    public static MenuBasligi Olustur(RectTransform ebeveyn, TMP_FontAsset font, string altMetin)
    {
        var z = new GameObject("Baslik", typeof(RectTransform)) { layer = ebeveyn.gameObject.layer };
        z.transform.SetParent(ebeveyn, false);
        var zt = z.AddComponent<TextMeshProUGUI>();
        if (font != null) zt.font = font;
        zt.raycastTarget = false;
        var a = new GameObject("AltBaslik", typeof(RectTransform)) { layer = ebeveyn.gameObject.layer };
        a.transform.SetParent(ebeveyn, false);
        var at = a.AddComponent<TextMeshProUGUI>();
        if (font != null) at.font = font;
        at.text = altMetin;
        at.raycastTarget = false;
        var mb = z.AddComponent<MenuBasligi>();
        mb.ortali = true;
        return mb;
    }

    public static void Kur(GameObject anaPanel)
    {
        if (anaPanel == null) return;
        Transform b = anaPanel.transform.Find("Baslik");
        if (b == null || b.GetComponent<MenuBasligi>() != null) return;
        b.gameObject.AddComponent<MenuBasligi>();
    }

    void Start()
    {
        zone = GetComponent<TextMeshProUGUI>();
        var zm = Resources.Load<Material>("Menu/BaslikZone");
        var um = Resources.Load<Material>("Menu/BaslikUst");
        if (zone == null || zm == null) { enabled = false; return; }
        Transform panel = transform.parent;
        if (ortali) capa = new Vector2(0.5f, 0.5f);

        zoneMat = new Material(zm);
        zone.fontSharedMaterial = zoneMat;
        zone.text = "ZONE";
        zone.fontSize = zoneBoyu;
        zone.characterSpacing = 3f;
        zone.enableWordWrapping = false;
        zone.alignment = TextAlignmentOptions.BottomLeft;
        zone.raycastTarget = false;
        var zr = zone.rectTransform;
        zr.anchorMin = zr.anchorMax = capa;
        zr.pivot = Vector2.zero;
        zr.sizeDelta = new Vector2(1300f, 320f);

        var ug = new GameObject("BaslikUst", typeof(RectTransform)) { layer = gameObject.layer };
        ust = ug.AddComponent<TextMeshProUGUI>();
        ust.rectTransform.SetParent(panel, false);
        ust.rectTransform.SetSiblingIndex(transform.GetSiblingIndex() + 1);
        ust.font = zone.font;
        if (um != null) ust.fontSharedMaterial = um;
        ust.text = "PROTECT THE";
        ust.fontSize = ustBoyu;
        ust.enableWordWrapping = false;
        ust.alignment = TextAlignmentOptions.BottomLeft;
        ust.raycastTarget = false;
        var ur = ust.rectTransform;
        ur.anchorMin = ur.anchorMax = capa;
        ur.pivot = Vector2.zero;
        ur.sizeDelta = new Vector2(1300f, 120f);

        // ZONE harflerinin kutusuna göre yerleştir, PROTECT THE aynı genişlikte üstüne
        Rect zk = HarfKutusu(zone);
        // ortada: blok (PROTECT THE + ZONE + alt yazı) dikeyde ortalansın
        if (ortali) { solKenar = -zk.width * 0.5f; zoneAlt = -(zk.height + 63f - 50f) * 0.5f; }
        zr.anchoredPosition = new Vector2(solKenar - zk.xMin, zoneAlt - zk.yMin);
        zone.ForceMeshUpdate();
        zoneKutu = HarfKutusu(zone);
        zoneKutu.position += zr.anchoredPosition;
        Genislet(ust, zoneKutu.width);
        Rect uk = HarfKutusu(ust);
        ur.anchoredPosition = new Vector2(solKenar + 3f - uk.xMin, zoneKutu.yMax + 18f - uk.yMin);

        // eski amber çubuk yerine alt yazının iki yanına süs çizgisi
        var eskiCizgi = panel.Find("AksanCizgi");
        if (eskiCizgi != null) eskiCizgi.gameObject.SetActive(false);
        var at = panel.Find("AltBaslik");
        if (at != null && at.TryGetComponent(out alt)) AltKur(panel, um);

        // arkadan sıcak hale
        var hg = new GameObject("BaslikHalesi", typeof(RectTransform)) { layer = gameObject.layer };
        arkaIsik = (RectTransform)hg.transform;
        arkaIsik.SetParent(panel, false);
        arkaIsik.SetSiblingIndex(transform.GetSiblingIndex());
        arkaIsik.anchorMin = arkaIsik.anchorMax = capa;
        arkaIsik.pivot = new Vector2(0.5f, 0.5f);
        arkaIsik.anchoredPosition = zoneKutu.center + new Vector2(0f, 30f);
        arkaIsik.sizeDelta = new Vector2(zoneKutu.width * 1.6f, (zoneKutu.yMax - zoneKutu.yMin) * 2.8f);
        arkaIsikResim = hg.AddComponent<Image>();
        arkaIsikResim.sprite = Hale();
        arkaIsikResim.raycastTarget = false;
        arkaIsikResim.color = new Color(1f, 0.5f, 0.08f, 0f);

        for (int i = 0; i < kivilcimSayisi; i++)
        {
            var kg = new GameObject("Kivilcim", typeof(RectTransform)) { layer = gameObject.layer };
            var rt = (RectTransform)kg.transform;
            rt.SetParent(panel, false);
            // yazının önünde uçsun
            rt.SetSiblingIndex(transform.GetSiblingIndex() + 1);
            rt.anchorMin = rt.anchorMax = capa;
            var im = kg.AddComponent<Image>();
            im.sprite = Nokta();
            im.raycastTarget = false;
            im.color = Color.clear;
            var k = new Kivilcim { rt = rt, im = im };
            Yenile(ref k, true);
            kivilcimlar.Add(k);
        }

        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(MetinDegisti);
        bas = Time.time;
        sonrakiTitreme = 8f + Random.value * 4f;
        kuruldu = true;
        LateUpdate();
    }

    void OnDestroy()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(MetinDegisti);
        if (zoneMat != null) UiYardim.Yok(zoneMat);
    }

    // düzenleyicideki önizleme (Play yok): harfler inmiş, ışık oturmuş, arızalı tabela titremesi yok
    public void SakinDurum()
    {
        if (!kuruldu) Start();
        if (!kuruldu) return;
        bas = Time.time - 30f;
        sonrakiTitreme = float.MaxValue;
        titreyenHarf = -1;
        LateUpdate();
    }

    // önizleme kaldırılırken: Play dışında OnDestroy çağrılmaz, TMP olay aboneliği açıkta kalmasın
    public void OnizlemeTemizle()
    {
        if (!kuruldu) return;
        kuruldu = false;
        OnDestroy();
    }

    void MetinDegisti(Object o)
    {
        if (o == zone) zoneKirli = true;
        if (o == ust) ustKirli = true;
        if (o == alt) altKirli = true;
    }

    // alt yazı ZONE'un altında ortalanır; yazı + iki yandaki çizgiler ZONE genişliğini tutar
    void AltKur(Transform panel, Material um)
    {
        if (um != null) alt.fontSharedMaterial = um;
        alt.fontSize = altBoyu;
        alt.enableWordWrapping = false;
        alt.alignment = TextAlignmentOptions.Center;
        alt.raycastTarget = false;
        alt.color = Color.white;
        var r = alt.rectTransform;
        r.anchorMin = r.anchorMax = capa;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(zoneKutu.width + 300f, 70f);

        const float bosluk = 18f, enAzCizgi = 56f;
        float sigacak = zoneKutu.width - 2f * (bosluk + enAzCizgi);
        alt.characterSpacing = 9f;
        float w = HarfKutusu(alt).width;
        while (w > sigacak && alt.characterSpacing > 0f) { alt.characterSpacing -= 1f; w = HarfKutusu(alt).width; }
        while (w > sigacak && alt.fontSize > 18f) { alt.fontSize -= 1f; w = HarfKutusu(alt).width; }
        Rect k = HarfKutusu(alt);
        float cx = zoneKutu.center.x, cy = zoneKutu.yMin - altMesafe;
        r.anchoredPosition = new Vector2(cx - k.center.x, cy - k.center.y);
        float ic = k.width * 0.5f + bosluk;
        cizgiBoy = zoneKutu.width * 0.5f - ic;

        int sira = alt.transform.GetSiblingIndex();
        solCizgi = Resim("AltCizgiSol", panel, sira, Serit(true), new Vector2(cx - ic, cy), new Vector2(1f, 0.5f), new Vector2(0f, 2f));
        sagCizgi = Resim("AltCizgiSag", panel, sira, Serit(false), new Vector2(cx + ic, cy), new Vector2(0f, 0.5f), new Vector2(0f, 2f));
        solElmas = Resim("AltElmasSol", panel, sira, Beyaz(), new Vector2(cx - ic + 4f, cy), new Vector2(0.5f, 0.5f), new Vector2(7f, 7f));
        sagElmas = Resim("AltElmasSag", panel, sira, Beyaz(), new Vector2(cx + ic - 4f, cy), new Vector2(0.5f, 0.5f), new Vector2(7f, 7f));
        solElmas.localRotation = sagElmas.localRotation = Quaternion.Euler(0f, 0f, 45f);
        solParilti = Resim("AltPariltiSol", panel, sira + 4, Nokta(), new Vector2(cx - ic, cy), new Vector2(0.5f, 0.5f), new Vector2(14f, 6f));
        sagParilti = Resim("AltPariltiSag", panel, sira + 4, Nokta(), new Vector2(cx + ic, cy), new Vector2(0.5f, 0.5f), new Vector2(14f, 6f));
        foreach (var x in new[] { solCizgi, sagCizgi, solElmas, sagElmas }) x.GetComponent<Image>().color = Amber;
        solParilti.GetComponent<Image>().color = sagParilti.GetComponent<Image>().color = Color.clear;

        // oyunun kendi mekaniği alt yazının altında: yankı protokolü
        var yg = new GameObject("YankiSatiri", typeof(RectTransform)) { layer = gameObject.layer };
        yankiSatiri = yg.AddComponent<TextMeshProUGUI>();
        var yr = yankiSatiri.rectTransform;
        yr.SetParent(panel, false);
        yr.SetSiblingIndex(sira + 1);
        yr.anchorMin = yr.anchorMax = capa;
        yr.pivot = new Vector2(0.5f, 0.5f);
        yr.anchoredPosition = new Vector2(cx, cy - 46f);
        yr.sizeDelta = new Vector2(zoneKutu.width + 300f, 32f);
        yankiSatiri.font = alt.font;
        yankiSatiri.fontSize = 18f;
        yankiSatiri.characterSpacing = 3f;
        yankiSatiri.alignment = TextAlignmentOptions.Center;
        yankiSatiri.enableWordWrapping = false;
        yankiSatiri.raycastTarget = false;
        yankiSatiri.text = YankiMetni();
        yankiSatiri.color = new Color(0.79f, 0.83f, 0.87f, 0f);
    }

    TextMeshProUGUI yankiSatiri;

    // YALNIZ kuralı yankıyı kapatır: başlık altı seçilen moda göre söylesin
    static string YankiMetni()
    {
        return Zorluk.Simdiki.yankiKapali
            ? Dil.T("<color=#FF5A4D><b>YANKI PROTOKOLÜ KAPALI</b></color>  ·  bu sefer yalnızsın")
            : Dil.T("<color=#6FE3FF><b>YANKI PROTOKOLÜ</b></color>  ·  önceki dalgadaki sen, şimdi yanında");
    }

    RectTransform Resim(string ad, Transform ust, int sira, Sprite s, Vector2 konum, Vector2 pivot, Vector2 boy)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.SetSiblingIndex(sira);
        rt.anchorMin = rt.anchorMax = capa;
        rt.pivot = pivot;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boy;
        var im = g.AddComponent<Image>();
        im.sprite = s;
        im.raycastTarget = false;
        return rt;
    }

    // görünen harflerin yerel kutusu (pivota göre)
    static Rect HarfKutusu(TMP_Text t)
    {
        t.ForceMeshUpdate();
        var ti = t.textInfo;
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var c = ti.characterInfo[i];
            if (!c.isVisible) continue;
            x0 = Mathf.Min(x0, c.bottomLeft.x); x1 = Mathf.Max(x1, c.topRight.x);
            y0 = Mathf.Min(y0, c.bottomLeft.y); y1 = Mathf.Max(y1, c.topRight.y);
        }
        return x0 > x1 ? new Rect() : Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // harf aralığını açıp verilen genişliğe getir
    static void Genislet(TMP_Text t, float hedef)
    {
        t.characterSpacing = 0f;
        float w0 = HarfKutusu(t).width;
        t.characterSpacing = 20f;
        float w1 = HarfKutusu(t).width;
        if (w1 - w0 > 1f) t.characterSpacing = Mathf.Max(0f, 20f * (hedef - w0) / (w1 - w0));
        t.ForceMeshUpdate();
    }

    static Vector3[][] Kopyala(TMP_Text t)
    {
        t.ForceMeshUpdate();
        var mi = t.textInfo.meshInfo;
        var k = new Vector3[mi.Length][];
        for (int i = 0; i < mi.Length; i++) k[i] = (Vector3[])mi[i].vertices.Clone();
        return k;
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void LateUpdate()
    {
        if (!kuruldu) return;
        float t = Time.time - bas;
        float dt = Mathf.Min(Time.deltaTime, 0.05f);

        // sarsıntı: yay
        sarsintiHiz += (-sarsinti * 900f - sarsintiHiz * 22f) * dt;
        sarsinti += sarsintiHiz * dt;

        // TMP ağı yeniden ürettiyse (panel açılınca vb.) taban köşeleri tazele
        if (zoneKirli) { zoneTaban = Kopyala(zone); zoneKirli = false; }
        if (ustKirli) { ustTaban = Kopyala(ust); ustKirli = false; }
        if (alt != null && altKirli) { altTaban = Kopyala(alt); altKirli = false; }

        float sonInis = gecikme + 3f * harfAraligi + inisSuresi;
        ZoneCiz(t, sonInis);
        UstCiz(t - sonInis - 0.05f);

        // parıltı: son harf inince parlar, sonra nefes alır; titreyen harfte söner
        float glow;
        if (t < sonInis) glow = 0.15f;
        else
        {
            float s = t - sonInis;
            glow = 0.55f + 0.1f * Mathf.Sin(t * 1.8f) + 0.9f * Mathf.Exp(-s * 3.2f);
        }
        if (Titriyor(t, out float tk)) glow *= Mathf.Lerp(0.35f, 1f, tk);
        zoneMat.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(glow));

        float haleA = t < sonInis ? 0f : Yumusak((t - sonInis) / 0.8f) * (0.10f + 0.025f * Mathf.Sin(t * 1.8f)) + 0.18f * Mathf.Exp(-(t - sonInis) * 3f);
        arkaIsikResim.color = new Color(1f, 0.5f, 0.08f, haleA);

        if (alt != null) AltCiz(t, sonInis);
        if (yankiSatiri != null)
        {
            // seçilen mod değişmiş olabilir (YALNIZ): saniyede birkaç kez bak
            if (Time.frameCount % 20 == 0)
            {
                string yt = YankiMetni();
                if (yankiSatiri.text != yt) yankiSatiri.text = yt;
            }
            Color yc = yankiSatiri.color;
            yc.a = Yumusak((t - sonInis - 1.1f) / 0.7f);
            yankiSatiri.color = yc;
        }

        for (int i = 0; i < kivilcimlar.Count; i++)
        {
            var k = kivilcimlar[i];
            k.yas += dt;
            if (k.yas >= k.omur) Yenile(ref k, false);
            k.p += k.v * dt;
            k.v.y += 6f * dt;
            float x = k.p.x + Mathf.Sin(k.yas * 2.3f + k.faz) * 10f;
            k.rt.anchoredPosition = new Vector2(x, k.p.y);
            float u = k.yas / k.omur;
            float a = t < sonInis ? 0f : Yumusak(u / 0.12f) * (1f - Yumusak((u - 0.45f) / 0.55f));
            Color c = Color.Lerp(new Color(1f, 0.92f, 0.6f), new Color(1f, 0.25f, 0.04f), u);
            c.a = a;
            k.im.color = c;
            float boy = k.boy * (1f - 0.5f * u);
            k.rt.sizeDelta = new Vector2(boy, boy);
            kivilcimlar[i] = k;
        }
    }

    void Yenile(ref Kivilcim k, bool ilk)
    {
        k.p = new Vector2(Random.Range(zoneKutu.xMin - 30f, zoneKutu.xMax + 30f), zoneKutu.yMin + Random.Range(-14f, 40f));
        bool hizli = Random.value < 0.18f;
        k.v = new Vector2(Random.Range(-14f, 14f), hizli ? Random.Range(120f, 170f) : Random.Range(30f, 75f));
        k.omur = hizli ? Random.Range(1.0f, 1.6f) : Random.Range(2.4f, 4.6f);
        k.yas = ilk ? Random.Range(0f, k.omur) : 0f;
        k.boy = hizli ? Random.Range(4f, 6f) : Random.Range(6f, 11f);
        k.faz = Random.value * 6.3f;
        if (ilk) k.p += k.v * k.yas;
    }

    bool Titriyor(float t, out float k)
    {
        k = 1f;
        if (t > sonrakiTitreme && titreyenHarf < 0)
        {
            titreyenHarf = Random.Range(0, 4);
            titremeBas = t;
        }
        if (titreyenHarf < 0) return false;
        float s = t - titremeBas;
        if (s > 0.42f)
        {
            titreyenHarf = -1;
            sonrakiTitreme = t + Random.Range(7f, 13f);
            return false;
        }
        // arızalı tabela: iki kısa sönme
        k = s < 0.07f || (s > 0.16f && s < 0.21f) || (s > 0.3f && s < 0.33f) ? 0.25f : 1f;
        return true;
    }

    void ZoneCiz(float t, float sonInis)
    {
        var ti = zone.textInfo;
        if (zoneTaban == null) return;
        bool titreme = Titriyor(t, out float tk);
        // ışık bandı: sol alttan sağ üste
        float donem = t - sonInis - 1.2f;
        float bantMerkez = donem >= 0f ? -0.35f + 1.7f * ((donem % parlamaAraligi) / 0.95f) : -9f;
        Rect yk = Rect.MinMaxRect(zoneKutu.xMin - zone.rectTransform.anchoredPosition.x, zoneKutu.yMin - zone.rectTransform.anchoredPosition.y,
            zoneKutu.xMax - zone.rectTransform.anchoredPosition.x, zoneKutu.yMax - zone.rectTransform.anchoredPosition.y);
        int gorunen = 0;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int m = ci.materialReferenceIndex, v = ci.vertexIndex;
            var kay = zoneTaban[m];
            var hedef = ti.meshInfo[m].vertices;
            var renk = ti.meshInfo[m].colors32;
            float h0 = gecikme + gorunen * harfAraligi;
            float p = Mathf.Clamp01((t - h0) / inisSuresi);
            float e = p * p * p;
            float sonra = t - h0 - inisSuresi;
            if (sonra >= 0f && inenler.Add(i))
            {
                // çarpma: başlık sarsılır, son harf daha sert
                bool son = gorunen == 3;
                sarsintiHiz += new Vector2(Random.Range(-1f, 1f), -1f).normalized * (son ? 520f : 260f);
            }
            float olcek = Mathf.Lerp(2.6f, 1f, e);
            if (sonra > 0f) olcek *= 1f - 0.09f * Mathf.Exp(-sonra * 10f) * Mathf.Cos(sonra * 34f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            Vector3 kayma = new Vector3(sarsinti.x, sarsinti.y + (1f - e) * 70f, 0f);
            for (int j = 0; j < 4; j++) hedef[v + j] = merkez + (kay[v + j] - merkez) * olcek + kayma;

            float flas = sonra >= 0f ? Mathf.Exp(-sonra * 5f) : 0f;
            float alfa = Yumusak(p * 3f);
            float sonme = titreme && i == titreyenHarf ? tk : 1f;
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = kay[v + j];
                Color c = j == 1 || j == 2 ? (Color)ZoneUst : (Color)ZoneAlt;
                float u = (q.x - yk.xMin) / Mathf.Max(1f, yk.width) + (q.y - yk.yMin) / Mathf.Max(1f, yk.height) * 0.3f;
                float bant = Mathf.Exp(-Mathf.Pow((u - bantMerkez) / 0.1f, 2f)) * 0.8f;
                c = Color.Lerp(c, SicakBeyaz, Mathf.Clamp01(flas * 0.85f + bant));
                c.r *= sonme; c.g *= sonme; c.b *= sonme;
                c.a = alfa;
                renk[v + j] = c;
            }
            gorunen++;
        }
        zone.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    void UstCiz(float t)
    {
        var ti = ust.textInfo;
        if (ustTaban == null) return;
        int gorunen = 0;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int m = ci.materialReferenceIndex, v = ci.vertexIndex;
            var kay = ustTaban[m];
            var hedef = ti.meshInfo[m].vertices;
            var renk = ti.meshInfo[m].colors32;
            float p = Mathf.Clamp01((t - gorunen * 0.035f) / 0.34f);
            float e = 1f - Mathf.Pow(1f - p, 3f);
            Vector3 kayma = new Vector3(sarsinti.x * 0.6f - (1f - e) * 28f, sarsinti.y * 0.6f, 0f);
            for (int j = 0; j < 4; j++)
            {
                hedef[v + j] = kay[v + j] + kayma;
                Color c = j == 1 || j == 2 ? (Color)CelikUst : (Color)CelikAlt;
                c.a = e;
                renk[v + j] = c;
            }
            gorunen++;
        }
        ust.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    // çizgiler yazıdan dışa doğru uzar, elmaslar belirir; harfler soldan sağa damga gibi basılır
    void AltCiz(float t, float sonInis)
    {
        float c0 = sonInis + 0.2f;
        float uzama = Mathf.Pow(Yumusak((t - c0) / 0.5f), 0.6f);
        if (solCizgi != null)
        {
            solCizgi.sizeDelta = sagCizgi.sizeDelta = new Vector2(cizgiBoy * uzama, 2f);
            float pe = Mathf.Clamp01((t - c0) / 0.3f);
            float es = pe <= 0f ? 0f : 1f + 0.5f * Mathf.Sin(pe * Mathf.PI) * (1f - pe);
            solElmas.localScale = sagElmas.localScale = Vector3.one * es;
            // ZONE'daki ışık bandıyla birlikte çizgi boyunca parıltı kayar
            float donem = t - sonInis - 1.2f;
            float u = donem >= 0f ? ((donem % parlamaAraligi) - 0.35f) / 0.55f : -1f;
            float pa = u >= 0f && u <= 1f ? Mathf.Sin(u * Mathf.PI) : 0f;
            float x = Mathf.Lerp(0f, cizgiBoy, Yumusak(u));
            solParilti.anchoredPosition = solCizgi.anchoredPosition + new Vector2(-x, 0f);
            sagParilti.anchoredPosition = sagCizgi.anchoredPosition + new Vector2(x, 0f);
            solParilti.GetComponent<Image>().color = sagParilti.GetComponent<Image>().color = new Color(1f, 0.95f, 0.75f, pa);
        }

        var ti = alt.textInfo;
        if (altTaban == null) return;
        float h0 = sonInis + 0.45f;
        int gorunen = 0;
        for (int i = 0; i < ti.characterCount; i++)
        {
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) continue;
            int m = ci.materialReferenceIndex, v = ci.vertexIndex;
            var kay = altTaban[m];
            var hedef = ti.meshInfo[m].vertices;
            var renk = ti.meshInfo[m].colors32;
            float p = Mathf.Clamp01((t - h0 - gorunen * 0.035f) / 0.22f);
            float e = 1f - Mathf.Pow(1f - p, 3f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            float sx = Mathf.Lerp(1.5f, 1f, e), sy = Mathf.Lerp(0.6f, 1f, e);
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = kay[v + j] - merkez;
                hedef[v + j] = merkez + new Vector3(q.x * sx, q.y * sy, 0f) + new Vector3(sarsinti.x * 0.4f, sarsinti.y * 0.4f, 0f);
                Color c = j == 1 || j == 2 ? (Color)AltUst : (Color)AltAlt;
                c = Color.Lerp(SicakBeyaz, c, e);
                c.a = Yumusak(p * 2f);
                renk[v + j] = c;
            }
            gorunen++;
        }
        alt.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    static Sprite serSol, serSag, beyaz;
    public static Sprite Beyaz() => beyaz != null ? beyaz : beyaz = Serit(64, 0f, false);
    public static Sprite Serit(bool sol) => sol ? (serSol != null ? serSol : serSol = Serit(64, 1.4f, true)) : (serSag != null ? serSag : serSag = Serit(64, 1.4f, false));

    // yatay şerit: iç uçta tam, dış uca doğru söner (us 0 = düz)
    static Sprite Serit(int n, float us, bool sol)
    {
        var tex = new Texture2D(n, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * 4];
        for (int x = 0; x < n; x++)
        {
            float u = (float)x / (n - 1);
            float a = us <= 0f ? 1f : Mathf.Pow(sol ? u : 1f - u, us);
            for (int y = 0; y < 4; y++) px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, 4), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite Nokta() => nokta != null ? nokta : nokta = Yuvarlak(32, 1.1f);
    static Sprite Hale() => hale != null ? hale : hale = Yuvarlak(128, 1.6f);

    // ortası dolu, kenara yumuşak sönen daire
    static Sprite Yuvarlak(int n, float us)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), us);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
