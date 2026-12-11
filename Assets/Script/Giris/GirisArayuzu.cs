using TMPro;
using UnityEngine;
using UnityEngine.UI;

// giriş sahnesinin yazıları, sinema şeritleri ve kararma; tek tuvalde
public class GirisArayuzu
{
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color32 BeyazUst = new Color32(255, 255, 255, 255), CelikAlt = new Color32(176, 190, 204, 255);
    static readonly Color32 SicakUst = new Color32(255, 246, 228, 255), SicakAlt = new Color32(214, 196, 172, 255);
    static readonly Color Kor = new Color(1f, 0.36f, 0.12f);

    // test için: ekran oranını elle ver (0 = ekrandan)
    public static float testOrani;

    public Canvas tuval;
    // görev kartının çubuk / etiket rengi (boss girişinde kor)
    public Color vurguRengi = Amber;
    Image karartma, ust, alt, baslikCizgi, alt3;
    TextMeshProUGUI baslik, altBaslik;
    RectTransform baslikKok;
    float seritKesri;
    // sondaki kart: menüdeki başlıkla aynı (PROTECT THE / ZONE / alt yazı); yoksa eski düz yazı
    RectTransform kartKok;
    CanvasGroup kartGrup;

    // görev kartı: amber çubuk, daktilo etiket, kayarak gelen ad, açıklama
    RectTransform gorevKok, gorevCizgi, gorevElmas;
    Image gorevCubuk;
    Harfli gorevEtiket, gorevAd, gorevAciklama;
    CanvasGroup gorevGrup;
    // konum damgası: harf harf yazılan yer adı + imleç, altında çizgi ve saat
    RectTransform damgaKok, damgaCizgi, imlec;
    Harfli damgaYer, damgaAyrinti;
    CanvasGroup damgaGrup;
    // ortadaki vurgu: harfler toplanarak gelir, arızalı lamba gibi söner
    RectTransform vurguKok, vurguCizgi;
    Harfli vurguYazi;
    float vurguBoyut, vurguAralik; string vurguSon;   // küçültmeden önceki ölçüler: kısa söz gelince geri dönülsün
    // boss adı (ortada): harfler büyükten çarparak iner, arkada kızıl parıltı
    RectTransform devKok, devCizgi;
    Image devParilti;
    Harfli devEtiket, devAd, devUnvan;
    CanvasGroup devGrup;
    float devBoyut, devAralik; string devSon;   // İngilizce uzun ad ("THE EXECUTIONER") için küçültmeden önceki ölçüler
    // atla ipucu: tuş kapağı + yazı
    CanvasGroup atlaGrup;
    float zeminAlfa;

    // GirisKartlari (ek katmanlar) görüntü alanını ve başlık kartını buradan alır
    public float SeritKesri => seritKesri;
    public RectTransform KartKok => kartKok;

    // baslikAlti çevrilmiş gelir; verilmezse karantina yazısı etkin dilde
    public GirisArayuzu(TMP_FontAsset font, string baslikAlti = null)
    {
        if (baslikAlti == null) baslikAlti = Dil.T("KARANTİNA BÖLGESİNİ SAVUN");
        var go = new GameObject("GirisArayuzu");
        tuval = go.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 500;
        var olcek = go.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        // 07.12: tuval her oranda en az 1920x1080 (21:9'da dikey, 4:3'te yatay sıkışmasın)
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Transform kok = go.transform;

        // sinema oranı 2.2:1, daha geniş ekranda şerit yok
        float oran = testOrani > 0f ? testOrani : Screen.width / Mathf.Max(1f, (float)Screen.height);
        seritKesri = Mathf.Max(0f, (1f - oran / 2.2f) * 0.5f);

        // kararma en altta: başlık ve yazılar siyahın üstünde görünsün
        karartma = Panel("Karartma", kok, Color.black);
        TamEkran(karartma.rectTransform);

        // alt yazılar parlak sahnede okunsun diye altta yumuşak koyu geçiş
        alt3 = Panel("YaziZemini", kok, new Color(1f, 1f, 1f, 0f));
        alt3.sprite = ZeminSprite();
        var az = alt3.rectTransform;
        az.anchorMin = new Vector2(0f, seritKesri);
        az.anchorMax = new Vector2(1f, seritKesri + 0.42f);
        az.offsetMin = az.offsetMax = Vector2.zero;

        ust = Panel("UstSerit", kok, Color.black);
        alt = Panel("AltSerit", kok, Color.black);
        Serit(0f);

        Material golge = Resources.Load<Material>("Menu/BaslikUst");
        float taban = seritKesri;

        // ---- görev kartı (sol alt)
        gorevKok = Kok("Gorev", kok, new Vector2(0.055f, taban + 0.07f));
        gorevGrup = gorevKok.gameObject.AddComponent<CanvasGroup>();
        gorevCubuk = Panel("Cubuk", gorevKok, Amber);
        Yerles(gorevCubuk.rectTransform, Vector2.zero, new Vector2(5f, 0f), Vector2.zero);
        // 07.12: etiket 8 birim yukarıda; "JENERATÖRLER"in Ö noktaları "SAVUNMA NOKTASI"na değiyordu
        gorevEtiket = new Harfli(Yazi("Etiket", gorevKok, font, golge, 24f, 16f, TextAlignmentOptions.BottomLeft, new Vector2(28f, 112f)));
        gorevAd = new Harfli(Yazi("Ad", gorevKok, font, golge, 66f, 6f, TextAlignmentOptions.BottomLeft, new Vector2(24f, 34f)));
        gorevAciklama = new Harfli(Yazi("Aciklama", gorevKok, font, golge, 21f, 7f, TextAlignmentOptions.BottomLeft, new Vector2(28f, 0f)));
        gorevCizgi = Resim("Cizgi", gorevKok, MenuBasligi.Serit(false), new Vector2(0f, 0.5f));
        gorevElmas = Resim("Elmas", gorevKok, MenuBasligi.Beyaz(), new Vector2(0.5f, 0.5f));
        gorevElmas.sizeDelta = new Vector2(7f, 7f);
        gorevElmas.localRotation = Quaternion.Euler(0f, 0f, 45f);
        gorevCizgi.GetComponent<Image>().color = gorevElmas.GetComponent<Image>().color = Amber;

        // ---- konum damgası (sol alt, görevden sonra)
        damgaKok = Kok("Damga", kok, new Vector2(0.055f, taban + 0.07f));
        damgaGrup = damgaKok.gameObject.AddComponent<CanvasGroup>();
        damgaYer = new Harfli(Yazi("Yer", damgaKok, font, golge, 46f, 12f, TextAlignmentOptions.BottomLeft, new Vector2(0f, 46f)));
        damgaAyrinti = new Harfli(Yazi("Ayrinti", damgaKok, font, golge, 22f, 8f, TextAlignmentOptions.BottomLeft, new Vector2(2f, 0f)));
        damgaAyrinti.y.richText = true;
        damgaCizgi = Resim("Cizgi", damgaKok, MenuBasligi.Serit(false), new Vector2(0f, 0.5f));
        damgaCizgi.anchoredPosition = new Vector2(2f, 36f);
        damgaCizgi.GetComponent<Image>().color = new Color(Metin.r, Metin.g, Metin.b, 0.55f);
        imlec = Resim("Imlec", damgaKok, MenuBasligi.Beyaz(), new Vector2(0f, 0f));
        imlec.sizeDelta = new Vector2(16f, 5f);
        imlec.GetComponent<Image>().color = vurguRengi;

        // ---- vurgu (ortada, alt şeridin üstünde)
        vurguKok = Kok("Vurgu", kok, new Vector2(0.5f, taban + 0.085f));
        vurguYazi = new Harfli(Yazi("Yazi", vurguKok, font, golge, 74f, 14f, TextAlignmentOptions.Bottom, Vector2.zero, new Vector2(0.5f, 0f)));
        vurguCizgi = Resim("Cizgi", vurguKok, MenuBasligi.Beyaz(), new Vector2(0.5f, 0.5f));
        vurguCizgi.anchoredPosition = new Vector2(0f, -14f);

        // ---- boss adı (ortanın altı)
        devKok = Kok("DevAd", kok, new Vector2(0.5f, taban + 0.16f));
        devGrup = devKok.gameObject.AddComponent<CanvasGroup>();
        devParilti = Panel("Parilti", devKok, new Color(1f, 0.2f, 0.05f, 0f));
        devParilti.sprite = ParlamaSprite();
        Yerles(devParilti.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1300f, 380f), new Vector2(0f, 84f));
        devEtiket = new Harfli(Yazi("Etiket", devKok, font, golge, 26f, 26f, TextAlignmentOptions.Bottom, new Vector2(0f, 182f), new Vector2(0.5f, 0f)));
        devAd = new Harfli(Yazi("Ad", devKok, font, golge, 158f, 34f, TextAlignmentOptions.Bottom, new Vector2(0f, 14f), new Vector2(0.5f, 0f)));
        devCizgi = Resim("Cizgi", devKok, MenuBasligi.Serit(false), new Vector2(0.5f, 0.5f));
        devCizgi.anchoredPosition = new Vector2(0f, 4f);
        devUnvan = new Harfli(Yazi("Unvan", devKok, font, golge, 27f, 16f, TextAlignmentOptions.Top, new Vector2(0f, -16f), new Vector2(0.5f, 1f)));

        // ---- atla ipucu (sağ alt)
        var atla = Kok("Atla", kok, new Vector2(0.965f, taban + 0.035f));
        atlaGrup = atla.gameObject.AddComponent<CanvasGroup>();
        var kapak = Panel("Tus", atla, new Color(Soluk.r, Soluk.g, Soluk.b, 0.9f));
        kapak.sprite = TusSprite();
        kapak.type = Image.Type.Sliced;
        Yerles(kapak.rectTransform, new Vector2(1f, 0f), new Vector2(104f, 32f), new Vector2(-78f, 0f));
        var tusYazi = Yazi("TusYazi", kapak.rectTransform, font, null, 15f, 4f, TextAlignmentOptions.Center, Vector2.zero, new Vector2(0.5f, 0.5f));
        var tr = tusYazi.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
        tr.sizeDelta = new Vector2(104f, 32f);
        tusYazi.text = Dil.T("BOŞLUK");
        tusYazi.color = Metin;
        var atlaYazi = Yazi("Yazi", atla, font, null, 19f, 7f, TextAlignmentOptions.BottomRight, new Vector2(0f, 5f), new Vector2(1f, 0f));
        atlaYazi.text = Dil.T("ATLA");
        atlaYazi.color = Color.Lerp(Soluk, Metin, 0.5f);
        atlaGrup.alpha = 0f;

        baslikKok = new GameObject("Baslik", typeof(RectTransform)).GetComponent<RectTransform>();
        baslikKok.SetParent(kok, false);
        baslikKok.anchorMin = baslikKok.anchorMax = new Vector2(0.5f, 0.5f);
        baslikKok.sizeDelta = Vector2.zero;
        baslik = Yazi("Ad", baslikKok, font, null, 128f, 16f, TextAlignmentOptions.Bottom, new Vector2(0f, 14f), new Vector2(0.5f, 0f));
        baslik.outlineWidth = 0.12f;
        baslik.outlineColor = new Color32(0, 0, 0, 160);
        baslikCizgi = Panel("Cizgi", baslikKok, Amber);
        var bc = baslikCizgi.rectTransform;
        bc.anchorMin = bc.anchorMax = new Vector2(0.5f, 0.5f);
        bc.pivot = new Vector2(0.5f, 0.5f);
        bc.anchoredPosition = Vector2.zero;
        bc.sizeDelta = new Vector2(0f, 3f);
        altBaslik = Yazi("Alt", baslikKok, font, null, 34f, 12f, TextAlignmentOptions.Top, new Vector2(0f, -22f), new Vector2(0.5f, 1f));
        altBaslik.color = Amber;

        if (Resources.Load<Material>("Menu/BaslikZone") != null)
        {
            kartKok = new GameObject("BaslikKarti", typeof(RectTransform)).GetComponent<RectTransform>();
            kartKok.gameObject.layer = 5;
            kartKok.SetParent(kok, false);
            kartKok.anchorMin = kartKok.anchorMax = new Vector2(0.5f, 0.5f);
            kartKok.sizeDelta = Vector2.zero;
            kartGrup = kartKok.gameObject.AddComponent<CanvasGroup>();
            kartGrup.alpha = 0f;
            kartGrup.blocksRaycasts = false;
            MenuBasligi.Olustur(kartKok, font, baslikAlti);
            // kart görününce başlasın (animasyon Start'ta sıfırdan)
            kartKok.gameObject.SetActive(false);
        }

        Gorev(null, null, null, -1f, 1f);
        Damga(null, null, null, -1f, 1f);
        Vurgu(null, -1f, 1f);
        DevAd(null, null, null, -1f, 1f);
        Baslik("", "", 0f, 0f, 0f, 1f);
        Atla(0f);
        YaziZemini(0f);
        Karart(0f, 0f, Color.black);
    }

    public void Yok()
    {
        foreach (Harfli h in new[] { gorevEtiket, gorevAd, gorevAciklama, damgaYer, damgaAyrinti, vurguYazi, devEtiket, devAd, devUnvan }) h?.Birak();
        if (tuval != null) Object.Destroy(tuval.gameObject);
    }

    // 0 = şerit yok, 1 = tam
    public void Serit(float oran)
    {
        float h = seritKesri * Mathf.Clamp01(oran);
        var u = ust.rectTransform;
        u.anchorMin = new Vector2(0f, 1f - h);
        u.anchorMax = Vector2.one;
        u.offsetMin = u.offsetMax = Vector2.zero;
        var a = alt.rectTransform;
        a.anchorMin = Vector2.zero;
        a.anchorMax = new Vector2(1f, h);
        a.offsetMin = a.offsetMax = Vector2.zero;
    }

    // flas > 0: kararma siyah yerine flaş renginden siyaha iniyor (vuruşun patlaması)
    public void Karart(float alfa, float flas, Color flasRengi)
    {
        flasRengi.a = 1f;
        Color c = Color.Lerp(Color.black, flasRengi, Mathf.Clamp01(flas));
        c.a = Mathf.Clamp01(alfa);
        karartma.color = c;
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Cikis(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

    // t: yazının kendi zamanı (sn, < 0 gizli), sure: ekranda kalacağı süre
    public void Gorev(string etiket, string ad, string aciklama, float t, float sure)
    {
        bool acik = t >= 0f && !string.IsNullOrEmpty(ad);
        gorevKok.gameObject.SetActive(acik);
        if (!acik) return;
        float son = Yumusak((sure - t) / 0.5f);
        gorevGrup.alpha = son;
        gorevKok.anchoredPosition = new Vector2(-(1f - son) * 22f, 0f);
        zeminAlfa = Mathf.Max(zeminAlfa, Yumusak(t / 0.5f) * son);

        // çubuk aşağıdan büyür, çıkarken üstten kısalır
        float boy = 140f * Cikis(t / 0.32f);
        var cr = gorevCubuk.rectTransform;
        cr.sizeDelta = new Vector2(5f, boy * Mathf.Lerp(0.3f, 1f, son));
        gorevCubuk.color = gorevCizgi.GetComponent<Image>().color = gorevElmas.GetComponent<Image>().color = vurguRengi;

        gorevEtiket.Metin(etiket ?? "");
        int n = 0;
        Color32 vr = vurguRengi;
        gorevEtiket.Ciz(() => n = Daktilo(gorevEtiket, (t - 0.12f) / 0.45f, vr, vr));
        // etiketten sağa uzayan çizgi + elmas
        float cizgiBas = gorevEtiket.Genislik(n) + 40f;
        float uz = Mathf.Pow(Yumusak((t - 0.35f) / 0.5f), 0.6f);
        gorevCizgi.anchoredPosition = new Vector2(cizgiBas, 123f);
        gorevCizgi.sizeDelta = new Vector2(190f * uz, 2f);
        gorevElmas.anchoredPosition = new Vector2(cizgiBas - 9f, 123f);
        float pe = Mathf.Clamp01((t - 0.35f) / 0.3f);
        gorevElmas.localScale = Vector3.one * (pe <= 0f ? 0f : 1f + 0.6f * Mathf.Sin(pe * Mathf.PI) * (1f - pe));

        gorevAd.Metin(ad);
        gorevAd.Ciz(() => KayarakGel(gorevAd, t - 0.42f, BeyazUst, CelikAlt, 1.25f));

        gorevAciklama.Metin(aciklama ?? "");
        gorevAciklama.Ciz(() => Soldur(gorevAciklama, (t - 0.95f) / 0.4f, Soluk, 10f));
    }

    public void Damga(string yer, string ayrinti, string saat, float t, float sure)
    {
        bool acik = t >= 0f && !string.IsNullOrEmpty(yer);
        damgaKok.gameObject.SetActive(acik);
        if (!acik) return;
        float son = Yumusak((sure - t) / 0.5f);
        damgaGrup.alpha = son;
        damgaKok.anchoredPosition = new Vector2(-(1f - son) * 18f, 0f);
        zeminAlfa = Mathf.Max(zeminAlfa, Yumusak(t / 0.5f) * son);

        damgaYer.Metin(yer);
        float yaz = Mathf.Clamp01((t - 0.1f) / 0.85f);
        int n = 0;
        damgaYer.Ciz(() => n = Daktilo(damgaYer, yaz, BeyazUst, CelikAlt));
        // imleç: yazarken son harfin yanında, bitince bir süre yanıp söner
        float x = damgaYer.Genislik(n) + 8f;
        imlec.anchoredPosition = new Vector2(x, 48f);
        bool yanik = yaz < 1f || (Mathf.Repeat(t, 0.5f) < 0.28f && t < 2.2f);
        var ic = imlec.GetComponent<Image>();
        ic.color = new Color(vurguRengi.r, vurguRengi.g, vurguRengi.b, t > 0.05f && yanik ? 1f : 0f);

        float uz = Cikis((t - 0.85f) / 0.55f);
        damgaCizgi.sizeDelta = new Vector2(Mathf.Max(260f, damgaYer.Genislik(-1) + 40f) * uz, 1.5f);

        string metin = (string.IsNullOrEmpty(saat) ? "" : "<color=#" + ColorUtility.ToHtmlStringRGB(vurguRengi) + ">" + saat + "</color>   ·   ") + (ayrinti ?? "");
        damgaAyrinti.Metin(metin);
        damgaAyrinti.Ciz(() => Soldur(damgaAyrinti, (t - 1.05f) / 0.45f, Metin, 8f));
    }

    public void Vurgu(string metin, float t, float sure)
    {
        bool acik = t >= 0f && !string.IsNullOrEmpty(metin);
        vurguKok.gameObject.SetActive(acik);
        if (!acik) return;
        zeminAlfa = Mathf.Max(zeminAlfa, Yumusak(t / 0.5f) * Yumusak((sure - t) / 0.5f));
        if (vurguBoyut <= 0f) { vurguBoyut = vurguYazi.y.fontSize; vurguAralik = vurguYazi.y.characterSpacing; }
        if (vurguSon != metin)
        {
            // yeni söz: önceki sözün küçültmesi kalmasın
            vurguSon = metin;
            vurguYazi.y.fontSize = vurguBoyut;
            vurguYazi.y.characterSpacing = vurguAralik;
            vurguYazi.Kirlet();
        }
        vurguYazi.Metin(metin);
        float genislik = vurguYazi.Genislik(-1);
        // uzun söz ekranı aşıyordu (30.11 "IŞIKLARI BEN SÖNDÜRDÜM... SIRA SENDE." iki kenardan kesildi): genişliğe göre küçült
        float azami = ((RectTransform)vurguKok.parent).rect.width * 0.8f;   // kenarda %10'ar boşluk (0.9'da son harf kenara değiyordu)
        if (genislik * 2f > azami && vurguYazi.y.fontSize > 30f)
        {
            float o = Mathf.Max(30f / vurguYazi.y.fontSize, azami / (genislik * 2f));
            vurguYazi.y.fontSize *= o;
            vurguYazi.y.characterSpacing *= o;
            vurguYazi.Kirlet();
            genislik = vurguYazi.Genislik(-1);
        }
        float sonme = sure - 0.75f;
        vurguYazi.Ciz(() => VurguHarfleri(vurguYazi, metin, t, sure, genislik));
        // altta ortadan açılan ince kor çizgi
        float cz = Cikis((t - 0.3f) / 0.7f) * (1f - Yumusak((t - sonme) / 0.5f));
        vurguCizgi.sizeDelta = new Vector2(genislik * 0.42f * cz, 2f);
        vurguCizgi.GetComponent<Image>().color = new Color(Kor.r, Kor.g, Kor.b, 0.9f * cz);
    }

    // boss adı: üstte daktilo etiket, büyük ad harf harf çarparak iner (ilk harflerde kart sarsılır), altından kor çizgi açılır, unvan belirir
    public void DevAd(string etiket, string ad, string unvan, float t, float sure)
    {
        bool acik = t >= 0f && !string.IsNullOrEmpty(ad);
        devKok.gameObject.SetActive(acik);
        if (!acik) return;
        float son = Yumusak((sure - t) / 0.45f);
        devGrup.alpha = son;
        float sars = t < 0.9f ? Mathf.Exp(-t * 5f) : 0f;
        devKok.anchoredPosition = new Vector2(Mathf.Sin(t * 83f) * 7f * sars, Mathf.Cos(t * 71f) * 5f * sars);
        zeminAlfa = Mathf.Max(zeminAlfa, Yumusak(t / 0.4f) * son * 0.85f);

        float p = Cikis(t / 0.55f);
        devParilti.color = new Color(vurguRengi.r, vurguRengi.g * 0.45f, vurguRengi.b * 0.35f, 0.42f * p * (0.85f + 0.15f * Mathf.Sin(t * 9f)));
        devParilti.rectTransform.localScale = new Vector3(Mathf.Lerp(0.55f, 1.05f, p), Mathf.Lerp(0.35f, 1f, p), 1f);

        if (devBoyut <= 0f) { devBoyut = devAd.y.fontSize; devAralik = devAd.y.characterSpacing; }
        if (devSon != ad)
        {
            devSon = ad;
            devAd.y.fontSize = devBoyut;
            devAd.y.characterSpacing = devAralik;
            devAd.Kirlet();
            devAd.Metin(ad);
            // 05.12: "THE EXECUTIONER" iki kenardan kesiliyordu: ad ekranın %80'ine sığsın
            float gen = devAd.Genislik(-1);
            float azami = ((RectTransform)devKok.parent).rect.width * 0.8f;
            if (gen * 2f > azami && gen > 0f)
            {
                float o = Mathf.Max(0.35f, azami / (gen * 2f));
                devAd.y.fontSize *= o;
                devAd.y.characterSpacing *= o;
                devAd.Kirlet();
            }
        }
        devAd.Metin(ad);
        Color vr = vurguRengi;
        devAd.Ciz(() => HarfCarp(devAd, t, vr));

        devEtiket.Metin(etiket ?? "");
        Color32 vr32 = vurguRengi;
        devEtiket.Ciz(() => Daktilo(devEtiket, (t - 0.5f) / 0.4f, vr32, vr32));

        float cz = Cikis((t - 0.42f) / 0.5f);
        devCizgi.sizeDelta = new Vector2(880f * cz, 3f);
        devCizgi.GetComponent<Image>().color = new Color(vurguRengi.r, vurguRengi.g, vurguRengi.b, 0.95f * cz);

        devUnvan.Metin(unvan ?? "");
        devUnvan.Ciz(() => Soldur(devUnvan, (t - 0.72f) / 0.45f, Metin, 8f));
    }

    // harfler sırayla büyükten çarparak iner, inerken beyaz parlar, oturunca çelik; alt kenarı kor
    static void HarfCarp(Harfli h, float t, Color vurgu)
    {
        int toplam = h.Hazirla();
        if (toplam == 0) return;
        for (int i = 0; i < h.Sayi; i++)
        {
            if (!h.Al(i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renk, out int v, out int sira)) continue;
            float h0 = sira * 0.07f;
            float p = Mathf.Clamp01((t - h0) / 0.14f);
            float e = p * p * p;
            float sonra = t - h0 - 0.14f;
            float olcek = Mathf.Lerp(2.6f, 1f, e);
            if (sonra > 0f) olcek *= 1f - 0.08f * Mathf.Exp(-sonra * 12f) * Mathf.Cos(sonra * 40f);
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            float parla = sonra >= 0f ? Mathf.Exp(-sonra * 5f) : 1f;
            for (int j = 0; j < 4; j++)
            {
                hedef[v + j] = merkez + (kay[v + j] - merkez) * olcek + Vector3.up * ((1f - e) * 40f);
                Color c = j == 1 || j == 2 ? (Color)BeyazUst : (Color)CelikAlt;
                c = Color.Lerp(c, new Color(1f, 0.95f, 0.85f), parla * 0.9f);
                if (j == 0 || j == 3) c = Color.Lerp(c, vurgu, 0.3f + 0.4f * parla);
                c.a = Mathf.Clamp01(p * 3f);
                renk[v + j] = c;
            }
        }
        h.Yolla();
    }

    static Sprite parlama;
    static Sprite ParlamaSprite()
    {
        if (parlama != null) return parlama;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * a));
            }
        tex.Apply();
        parlama = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return parlama;
    }

    static void VurguHarfleri(Harfli h, string metin, float t, float sure, float genislik)
    {
        int toplam = h.Hazirla();
        if (toplam == 0) return;
        // harfler baştan geniş aralıklı, ekranda kaldıkça yavaşça toplanır
        float topla = Mathf.Lerp(1f, 0f, Cikis(t / Mathf.Max(0.5f, sure)));
        float sonme = sure - 0.75f;
        var rnd = new System.Random(metin.Length * 31 + 7);
        for (int i = 0; i < h.Sayi; i++)
        {
            if (!h.Al(i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renk, out int v, out int sira)) continue;
            float u = toplam > 1 ? sira / (toplam - 1f) - 0.5f : 0f;
            float p = Mathf.Clamp01((t - 0.06f - sira * 0.045f) / 0.4f);
            float e = Cikis(p);
            // her harf kendi anında arızalı lamba gibi teklleyip söner
            float kapan = sonme + (float)rnd.NextDouble() * 0.5f;
            float s = t - kapan;
            float isik = s < 0f ? 1f : s < 0.05f ? 0.2f : s < 0.11f ? 0.9f : s < 0.16f ? 0.15f : s < 0.21f ? 0.6f : 0f;
            Vector3 merkez = (kay[v] + kay[v + 2]) * 0.5f;
            Vector3 kayma = new Vector3(u * genislik * 0.22f * topla, (1f - e) * -10f, 0f);
            float sy = Mathf.Lerp(1.35f, 1f, e), sx = Mathf.Lerp(0.85f, 1f, e);
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = kay[v + j] - merkez;
                hedef[v + j] = merkez + new Vector3(q.x * sx, q.y * sy, 0f) + kayma;
                Color c = j == 1 || j == 2 ? (Color)SicakUst : (Color)SicakAlt;
                // gelirken kor rengi, oturunca beyaz
                c = Color.Lerp(Kor, c, Yumusak(p * 1.6f));
                c.a = Yumusak(p * 2.2f) * isik;
                renk[v + j] = c;
            }
        }
        h.Yolla();
    }

    // harf harf: yazılan harf bir an beyaz parlar; görünen harf sayısını döndürür
    static int Daktilo(Harfli h, float ilerleme, Color32 ustRenk, Color32 altRenk)
    {
        int toplam = h.Hazirla();
        if (toplam == 0) return 0;
        float sayi = Mathf.Clamp01(ilerleme) * toplam;
        int gorunen = Mathf.Min(toplam, Mathf.CeilToInt(sayi));
        for (int i = 0; i < h.Sayi; i++)
        {
            if (!h.Al(i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renk, out int v, out int sira)) continue;
            float yas = sayi - sira;
            float a = Mathf.Clamp01(yas * 3f);
            float flas = Mathf.Clamp01(1f - yas * 0.6f);
            for (int j = 0; j < 4; j++)
            {
                hedef[v + j] = kay[v + j];
                Color c = j == 1 || j == 2 ? (Color)ustRenk : (Color)altRenk;
                c = Color.Lerp(c, Color.white, flas * 0.7f);
                c.a = a;
                renk[v + j] = c;
            }
        }
        h.Yolla();
        return gorunen;
    }

    // harfler soldan kayarak, sırayla gelir; sonra üstünden bir kez ışık geçer
    static void KayarakGel(Harfli h, float t, Color32 ustRenk, Color32 altRenk, float isikAni)
    {
        int toplam = h.Hazirla();
        if (toplam == 0) return;
        Bounds kb = h.y.textBounds;
        float bant = t > isikAni - 0.42f ? -0.2f + 1.4f * ((t - (isikAni - 0.42f)) / 0.55f) : -9f;
        for (int i = 0; i < h.Sayi; i++)
        {
            if (!h.Al(i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renk, out int v, out int sira)) continue;
            float p = Mathf.Clamp01((t - sira * 0.035f) / 0.3f);
            float e = Cikis(p);
            Vector3 kayma = new Vector3(-(1f - e) * 26f, 0f, 0f);
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = kay[v + j];
                hedef[v + j] = q + kayma;
                Color c = j == 1 || j == 2 ? (Color)ustRenk : (Color)altRenk;
                float u = (q.x - kb.min.x) / Mathf.Max(1f, kb.size.x) + (q.y - kb.min.y) / Mathf.Max(1f, kb.size.y) * 0.2f;
                float b = Mathf.Exp(-Mathf.Pow((u - bant) / 0.09f, 2f)) * 0.8f;
                c = Color.Lerp(c, new Color(1f, 0.93f, 0.72f), b);
                c.a = Yumusak(p * 1.8f);
                renk[v + j] = c;
            }
        }
        h.Yolla();
    }

    // bütün satır birlikte: aşağıdan hafif kayarak belirir
    static void Soldur(Harfli h, float ilerleme, Color renk, float kayma)
    {
        int toplam = h.Hazirla();
        if (toplam == 0) return;
        float e = Cikis(ilerleme);
        for (int i = 0; i < h.Sayi; i++)
        {
            if (!h.Al(i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renkler, out int v, out int sira)) continue;
            for (int j = 0; j < 4; j++)
            {
                hedef[v + j] = kay[v + j] + new Vector3(0f, -(1f - e) * kayma, 0f);
                // zengin metindeki renk (saat amber) korunsun, sadece saydamlık
                Color c = h.Renk(i, renk);
                c.a = Yumusak(ilerleme) * c.a;
                renkler[v + j] = c;
            }
        }
        h.Yolla();
    }

    public void Baslik(string ad, string altYazi, float alfa, float altAlfa, float cizgi, float olcek)
    {
        if (kartKok != null)
        {
            if (alfa > 0f && !kartKok.gameObject.activeSelf) kartKok.gameObject.SetActive(true);
            kartGrup.alpha = Mathf.Clamp01(alfa);
            float genislik = ((RectTransform)tuval.transform).rect.width;
            if (genislik < 10f) genislik = 1920f;
            kartKok.localScale = Vector3.one * (olcek * Mathf.Min(1f, 0.88f * genislik / 760f));
            ad = altYazi = "";
            alfa = altAlfa = cizgi = 0f;
        }
        baslik.text = ad;
        altBaslik.text = altYazi;
        Alfa(baslik, alfa);
        Alfa(altBaslik, altAlfa);
        Color c = Amber;
        c.a = Mathf.Min(1f, cizgi * 2f) * (alfa > 0f ? 1f : 0f);
        baslikCizgi.color = c;
        baslikCizgi.rectTransform.sizeDelta = new Vector2(760f * cizgi, 3f);
        // dar ekranda (5:4) başlık taşmasın
        float tuvalGenisligi = ((RectTransform)tuval.transform).rect.width;
        if (tuvalGenisligi < 10f) tuvalGenisligi = 1920f;
        float sigdir = alfa > 0f ? Mathf.Min(1f, 0.88f * tuvalGenisligi / Mathf.Max(1f, baslik.preferredWidth * olcek)) : 1f;
        baslikKok.localScale = Vector3.one * (olcek * sigdir);
    }

    public void Atla(float alfa)
    {
        atlaGrup.alpha = Mathf.Clamp01(alfa);
    }

    // yazılar kendi saydamlıklarını bildiriyor; çağıran ayrıca vermezse onlarınki
    public void YaziZemini(float alfa)
    {
        alt3.color = new Color(0f, 0f, 0f, Mathf.Clamp01(Mathf.Max(alfa, zeminAlfa)));
        zeminAlfa = 0f;
    }

    static Sprite zemin, tus;
    static Sprite ZeminSprite()
    {
        if (zemin != null) return zemin;
        const int h = 64;
        var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            // altta koyu, yukarı doğru sönüyor
            float a = Mathf.Pow(1f - y / (h - 1f), 1.6f) * 0.7f;
            for (int x = 0; x < 2; x++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        zemin = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
        return zemin;
    }

    // köşeleri yuvarlak ince çerçeve (dokuz dilim)
    static Sprite TusSprite()
    {
        if (tus != null) return tus;
        const int n = 32;
        const float r = 9f, kalin = 2f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = Mathf.Max(r - px, px - (n - r), 0f), dy = Mathf.Max(r - py, py - (n - r), 0f);
                float d = r - Mathf.Sqrt(dx * dx + dy * dy);
                float dis = Mathf.Min(Mathf.Min(px, n - px), Mathf.Min(py, n - py));
                float kenar = dx > 0f && dy > 0f ? d : dis;
                float a = Mathf.Clamp01(kenar + 0.5f) * Mathf.Clamp01(kalin + 0.5f - kenar);
                // içi hafif dolu
                a = Mathf.Max(a, Mathf.Clamp01(kenar - kalin) > 0f ? 0.12f : 0f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        tus = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12f, 12f, 12f, 12f));
        return tus;
    }

    static void Alfa(TextMeshProUGUI t, float a)
    {
        Color c = t.color;
        c.a = Mathf.Clamp01(a);
        t.color = c;
    }

    static Image Panel(string ad, Transform ust, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(ust, false);
        var im = go.AddComponent<Image>();
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    static RectTransform Kok(string ad, Transform ust, Vector2 capa)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = 5;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa;
        rt.pivot = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static void Yerles(RectTransform rt, Vector2 pivot, Vector2 boy, Vector2 konum)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = pivot;
        rt.sizeDelta = boy;
        rt.anchoredPosition = konum;
    }

    static RectTransform Resim(string ad, Transform ust, Sprite s, Vector2 pivot)
    {
        var im = Panel(ad, ust, Color.white);
        im.sprite = s;
        var rt = im.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = pivot;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static void TamEkran(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ust, TMP_FontAsset font, Material mat, float boyut, float aralik,
                                TextAlignmentOptions hiza, Vector2 konum, Vector2? pivot = null)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = pivot ?? Vector2.zero;
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(1500f, boyut * 1.5f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (mat != null) t.fontSharedMaterial = mat;
        t.fontSize = boyut;
        t.color = Color.white;
        t.alignment = hiza;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    // TMP harflerini tek tek oynatmak için: metin değişince taban köşeleri kopyalanır
    class Harfli
    {
        public readonly TextMeshProUGUI y;
        Vector3[][] taban;
        Color32[][] tabanRenk;
        bool kirli = true, icerde;
        // bu karenin hareketi: TMP ağı kendiliğinden yeniden üretirse (ölçek / çözünürlük değişince) tekrar uygulanır
        System.Action ciz;

        public Harfli(TextMeshProUGUI y)
        {
            this.y = y;
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(Degisti);
            y.OnPreRenderText += YenidenUretildi;
        }

        public void Birak()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(Degisti);
            if (y != null) y.OnPreRenderText -= YenidenUretildi;
        }

        void Degisti(Object o) { if (o == y && !icerde) kirli = true; }

        void YenidenUretildi(TMP_TextInfo ti)
        {
            if (icerde || ciz == null) return;
            icerde = true;
            Kopyala();
            ciz();
            icerde = false;
        }

        public void Ciz(System.Action a)
        {
            ciz = a;
            a();
        }

        public void Metin(string s)
        {
            if (y.text == s) return;
            y.text = s;
            kirli = true;
        }

        public int Sayi => y.textInfo.characterCount;

        // yazı boyutu değişince ağ yeniden alınsın
        public void Kirlet() { kirli = true; }

        void Kopyala()
        {
            var mi = y.textInfo.meshInfo;
            taban = new Vector3[mi.Length][];
            tabanRenk = new Color32[mi.Length][];
            for (int i = 0; i < mi.Length; i++)
            {
                taban[i] = (Vector3[])mi[i].vertices.Clone();
                tabanRenk[i] = (Color32[])mi[i].colors32.Clone();
            }
            kirli = false;
        }

        // görünen harf sayısı
        public int Hazirla()
        {
            if ((kirli || taban == null) && !icerde)
            {
                icerde = true;
                y.ForceMeshUpdate();
                icerde = false;
                Kopyala();
            }
            int n = 0;
            var ti = y.textInfo;
            for (int i = 0; i < ti.characterCount; i++) if (ti.characterInfo[i].isVisible) n++;
            return n;
        }

        public bool Al(int i, out Vector3[] kay, out Vector3[] hedef, out Color32[] renk, out int v, out int sira)
        {
            kay = hedef = null;
            renk = null;
            v = sira = 0;
            var ti = y.textInfo;
            var ci = ti.characterInfo[i];
            if (!ci.isVisible) return false;
            int m = ci.materialReferenceIndex;
            v = ci.vertexIndex;
            if (m >= taban.Length || v + 3 >= taban[m].Length) return false;
            for (int k = 0; k < i; k++) if (ti.characterInfo[k].isVisible) sira++;
            kay = taban[m];
            hedef = ti.meshInfo[m].vertices;
            renk = ti.meshInfo[m].colors32;
            return true;
        }

        // zengin metinle verilmiş renk (beyaz değilse) o, değilse verilen
        public Color Renk(int i, Color varsayilan)
        {
            var ci = y.textInfo.characterInfo[i];
            Color32 c = tabanRenk[ci.materialReferenceIndex][ci.vertexIndex];
            return c.r == 255 && c.g == 255 && c.b == 255 ? varsayilan : (Color)c;
        }

        // ilk n görünen harfin sağ kenarı (n < 0: hepsi), yerel x
        public float Genislik(int n)
        {
            Hazirla();
            var ti = y.textInfo;
            float x = 0f;
            int s = 0;
            for (int i = 0; i < ti.characterCount; i++)
            {
                var ci = ti.characterInfo[i];
                if (!ci.isVisible) continue;
                if (n >= 0 && s >= n) break;
                x = ci.topRight.x;
                s++;
            }
            return x + y.rectTransform.anchoredPosition.x;
        }

        // yeniden üretim sırasında TMP ağı zaten kendisi yolluyor
        public void Yolla()
        {
            if (!icerde) y.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
