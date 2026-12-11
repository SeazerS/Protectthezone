using TMPro;
using UnityEngine;
using UnityEngine.UI;

// oyun sonu paneli: sahnedeki eski kutu yerine çalışma anında kurulan tam ekran kart (başlık çarparak iner, sayılar sayarak dolar)
public class BitisPaneli : MonoBehaviour
{
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Kirmizi = new Color32(0xFF, 0x5A, 0x4A, 0xFF);
    static readonly Color Zemin = new Color(0.05f, 0.065f, 0.085f, 0.92f);

    class Kutu { public RectTransform kok; public TextMeshProUGUI deger; public int hedef; public bool sure, sayi, yuzde; public string sabit; }
    class Kor { public RectTransform rt; public Image im; public float hiz, salinim, faz, boy; }

    GameManager gm;
    CanvasGroup grup;
    RectTransform band, ayirac;
    float bandY = 236f;
    TextMeshProUGUI etiket, altBilgi;
    HarfSlam baslik;
    Image parlama;
    readonly System.Collections.Generic.List<Kor> korlar = new System.Collections.Generic.List<Kor>();
    readonly Kutu[] kutular = new Kutu[5];
    readonly RectTransform[] dugmeler = new RectTransform[3];
    readonly float[] dugmeY = new float[3];
    float bas = -1f;
    bool baslikBasladi;
    Color renk;

    static BitisPaneli etkin;

    // true: panel kuruldu ve gösterildi (false dönerse eski panel kullanılır); savunma >= 0: kazanınca beşinci kutu (jeneratör canı %)
    public static bool Goster(GameManager gm, bool kazandi, int dalga, int dalgaSayisi, int oldurme, int sureSn, int enUzunSeri,
                              string rekorEtiketi, string rekorDegeri, bool yeniRekor, int savunma = -1, string ekDuyuru = null)
    {
        if (gm == null || gm.EnemyCounter == null) return false;
        Canvas canvas = gm.EnemyCounter.canvas != null ? gm.EnemyCounter.canvas.rootCanvas : null;
        if (canvas == null) return false;
        if (etkin != null) Destroy(etkin.gameObject);
        var kok = new GameObject("BitisPaneli", typeof(RectTransform)).GetComponent<RectTransform>();
        kok.gameObject.layer = canvas.gameObject.layer;
        kok.SetParent(canvas.transform, false);
        kok.SetAsLastSibling();
        kok.anchorMin = Vector2.zero; kok.anchorMax = Vector2.one; kok.offsetMin = kok.offsetMax = Vector2.zero;
        etkin = kok.gameObject.AddComponent<BitisPaneli>();
        etkin.gm = gm;
        etkin.ekDuyuru = ekDuyuru;
        etkin.Kur(kazandi, dalga, dalgaSayisi, oldurme, sureSn, enUzunSeri, rekorEtiketi, rekorDegeri, yeniRekor, savunma);
        return true;
    }

    // alt bilgide "BÖLGE GÜVENDE" yerine (örn. yeni bölüm açıldı)
    string ekDuyuru;

    // görünür harflerin ortasına en yakın "·" ayırıcısını satır sonu yapar (renk etiketleri sayılmaz)
    static string OrtadanBol(string s)
    {
        int toplam = 0;
        bool etiket = false;
        foreach (char c in s) { if (c == '<') etiket = true; if (!etiket) toplam++; if (c == '>') etiket = false; }
        int yarim = toplam / 2, enIyi = -1, fark = int.MaxValue, gorunur = 0;
        etiket = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<') etiket = true;
            if (!etiket)
            {
                if (c == '·' && Mathf.Abs(gorunur - yarim) < fark) { fark = Mathf.Abs(gorunur - yarim); enIyi = i; }
                gorunur++;
            }
            if (c == '>') etiket = false;
        }
        if (enIyi < 0) return s;
        int bas = enIyi, son = enIyi + 1;
        while (bas > 0 && s[bas - 1] == ' ') bas--;
        while (son < s.Length && s[son] == ' ') son++;
        return s.Substring(0, bas) + "\n" + s.Substring(son);
    }

    static string HaritaAdi(string sahne)
    {
        switch (sahne)
        {
            case "KarantinaSokagi": return Dil.T("KARANTİNA SOKAĞI");
            case "SampleScene": return Dil.T("ŞEHİR MERKEZİ");
            default: return sahne.ToUpperInvariant();
        }
    }

    // zorluk etiketi etkin dilde (Zorluk.Etiket gibi: "KÂBUS +YALNIZ")
    static string ZorlukEtiketi()
    {
        string e = Dil.T(Zorluk.Simdiki.ad);
        foreach (var kb in Zorluk.Kurallar) if (Zorluk.KuralAcik(kb.kural)) e += " +" + Dil.T(kb.ad);
        return e;
    }

    void Kur(bool kazandi, int dalga, int dalgaSayisi, int oldurme, int sureSn, int enUzunSeri, string rekorEtiketi, string rekorDegeri, bool yeniRekor, int savunma)
    {
        TMP_FontAsset font = gm.EnemyCounter.font;
        renk = kazandi ? Amber : Kirmizi;
        var rt = (RectTransform)transform;
        grup = gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;

        // karartma + vinyet
        Image karartma = Resim("Karartma", rt, null, new Color(0f, 0f, 0f, 0.78f));
        Ger(karartma.rectTransform);
        Image vinyet = Resim("Vinyet", rt, VinyetSprite(), new Color(0f, 0f, 0f, 0.75f));
        Ger(vinyet.rectTransform);

        // zaferde: başlığın arkasında sıcak parıltı, yukarı süzülen korlar (14.11 gece)
        if (kazandi)
        {
            parlama = Resim("Parlama", rt, ParlamaSprite(), new Color(Amber.r, Amber.g, Amber.b, 0f));
            parlama.rectTransform.anchoredPosition = new Vector2(0f, 236f);
            parlama.rectTransform.sizeDelta = new Vector2(1700f, 520f);
            KorlariKur(rt);
        }

        // başlığın arkasından geçen eğik bant
        band = Resim("Band", rt, null, new Color(renk.r, renk.g, renk.b, 0.14f)).rectTransform;
        band.anchorMin = band.anchorMax = new Vector2(0.5f, 0.5f);
        band.sizeDelta = new Vector2(3200f, 150f);
        band.anchoredPosition = new Vector2(-700f, 236f);
        // 23.11: eğik spor yayını bandı değil, düz levha

        etiket = Yazi("Etiket", rt, Dil.T(kazandi ? "ZAFER" : "KAYBETTİN"), font, kazandi ? 30f : 24f, renk, new Vector2(0f, 328f), new Vector2(800f, 36f));
        etiket.characterSpacing = kazandi ? 24f : 16f;
        etiket.fontStyle = FontStyles.Bold;

        TextMeshProUGUI b = Yazi("Baslik", rt, "", font, 92f, Color.white, new Vector2(0f, 240f), new Vector2(1500f, 110f));
        b.fontStyle = FontStyles.Bold;
        b.characterSpacing = 14f;
        b.outlineWidth = 0.18f;
        b.outlineColor = new Color32(0, 0, 0, 200);
        baslik = b.gameObject.AddComponent<HarfSlam>();
        // 23.11: gradyan yerine tek renk (zaferde sıcak kemik, kayıpta kan kızılı): duyuru kartıyla aynı şablon dili
        if (kazandi) { baslik.ust = new Color32(242, 212, 150, 255); baslik.alt = new Color32(242, 212, 150, 255); }
        else { baslik.ust = new Color32(222, 84, 70, 255); baslik.alt = new Color32(222, 84, 70, 255); }
        baslik.gecikme = 0.03f;
        baslik.inis = 0.17f;
        baslikMetni = Dil.T(kazandi ? "BÖLGE TEMİZLENDİ" : "SAVUNMA DÜŞTÜ");

        string sahneAdi = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        string harita = HaritaAdi(sahneAdi);
        // son bölüm (şehir) bitince ayrı söz
        string guvende = Dil.T(sahneAdi == "SampleScene" ? "ŞEHİR KURTARILDI   ·   SON BÖLÜM TAMAMLANDI" : "BÖLGE GÜVENDE");
        // zorluk etiketi ek kurallarla ("KÂBUS +YALNIZ"); kaybedişte de rütbe duyurusu olabilir (ekDuyuru çağıranda çevrilmiş gelir)
        string alt = kazandi ? harita + "   ·   " + ZorlukEtiketi() + "   ·   " + Dil.F("{0} DALGA TEMİZLENDİ", dalgaSayisi) + "   ·   "
                               + (string.IsNullOrEmpty(ekDuyuru) ? guvende : "<color=#FFAF1F>" + ekDuyuru + "</color>")
                             : harita + "   ·   " + ZorlukEtiketi() + "   ·   " + Dil.F("DALGA {0} / {1}", dalga, dalgaSayisi)
                               + (string.IsNullOrEmpty(ekDuyuru) ? "" : "   ·   <color=#FFAF1F>" + ekDuyuru + "</color>");
        // dört kural + kâbus + terfi + nişanlar bir aradayken en küçük boyda bile ekrandan taşıyordu: gerekirse iki satıra kayar
        altBilgi = Yazi("AltBilgi", rt, alt, font, 22f, Soluk, new Vector2(0f, 166f), new Vector2(1500f, 58f));
        altBilgi.characterSpacing = 6f;
        altBilgi.enableWordWrapping = true;
        altBilgi.lineSpacing = -8f;
        altBilgi.enableAutoSizing = true; altBilgi.fontSizeMin = 14f; altBilgi.fontSizeMax = 22f;
        // iki satıra kayınca alt satır bandın dışında kalıyor, rütbe adı ikiye bölünüyordu: satır ortadaki "·"da kırılır, bant aşağı uzar
        float ayiracY = 132f;
        altBilgi.ForceMeshUpdate();
        if (altBilgi.textInfo.lineCount > 1)
        {
            altBilgi.text = OrtadanBol(alt);
            altBilgi.ForceMeshUpdate();
            float altKenar = 166f + altBilgi.textBounds.min.y - 8f;
            if (altKenar < 161f)
            {
                bandY = (311f + altKenar) * 0.5f;
                band.sizeDelta = new Vector2(3200f, 311f - altKenar);
                band.anchoredPosition = new Vector2(-700f, bandY);
                ayiracY = Mathf.Min(ayiracY, altKenar - 10f);
            }
        }

        ayirac = Resim("Ayirac", rt, null, new Color(1f, 1f, 1f, 0.16f)).rectTransform;
        ayirac.anchorMin = ayirac.anchorMax = new Vector2(0.5f, 0.5f);
        ayirac.anchoredPosition = new Vector2(0f, ayiracY);
        ayirac.sizeDelta = new Vector2(0f, 1f);

        // kutular: öldürülen, süre, en uzun seri, (zaferde savunma), rekor
        bool bes = savunma >= 0;
        float ilkX = bes ? -450f : -375f, adim = bes ? 225f : 250f, genislik = bes ? 212f : 230f;
        kutular[0] = KutuKur(rt, font, 0, Dil.T("ÖLDÜRÜLEN DÜŞMAN"), oldurme, false, null, false, ilkX, adim, genislik);
        kutular[1] = KutuKur(rt, font, 1, Dil.T("SÜRE"), sureSn, true, null, false, ilkX, adim, genislik);
        kutular[2] = KutuKur(rt, font, 2, Dil.T("EN UZUN SERİ"), enUzunSeri, false, enUzunSeri >= 2 ? null : Dil.T("YOK"), false, ilkX, adim, genislik);
        if (bes) kutular[3] = KutuKur(rt, font, 3, Dil.T("SAVUNMA"), savunma, false, null, false, ilkX, adim, genislik, true);
        kutular[bes ? 4 : 3] = KutuKur(rt, font, bes ? 4 : 3, rekorEtiketi, 0, false, rekorDegeri, yeniRekor, ilkX, adim, genislik);

        // kutuların altında: bu koşuda yankıların yaptığı, kâbusta kafa avı iadesi (oyunun kendi mekanikleri, ayrı satır)
        const string ac = "<color=#EAF0F5><b>", kapa = "</b></color>";
        string ekMetin = "";
        if (YankiProtokolu.KosuYanki > 0)
        {
            int rz = Mathf.RoundToInt(YankiProtokolu.KosuRezonans);
            ekMetin = Dil.F("<color=#6FE3FF><b>YANKI PROTOKOLÜ</b></color>      "
                + ac + "{0}" + kapa + " YANKI   ·   "
                + ac + "{1}" + kapa + " İSABET   ·   "
                + ac + "{2}" + kapa + " ZOMBİ", YankiProtokolu.KosuYanki, YankiProtokolu.KosuIsabet, YankiProtokolu.KosuOldurme)
                + (rz > 0 ? "   ·   " + Dil.F("REZONANS " + ac + "{0}" + kapa, Rekorlar.SureYazisi(rz)) : "");
        }
        if (KafaAvi.KosuIade > 0)
            ekMetin += (ekMetin.Length > 0 ? "        " : "") + Dil.F("<color=#FFAF1F><b>KAFA AVI</b></color>   " + ac + "{0}" + kapa + " MERMİ İADE", KafaAvi.KosuIade);
        if (ekMetin.Length > 0)
        {
            yankiSatiri = Yazi("Yanki", rt, ekMetin, font, 19f, Soluk, new Vector2(0f, -50f), new Vector2(1400f, 28f));
            yankiSatiri.characterSpacing = 4f;
            yankiSatiri.enableAutoSizing = true; yankiSatiri.fontSizeMin = 13f; yankiSatiri.fontSizeMax = 19f;
            Alfa(yankiSatiri, 0f);
        }
        // rütbe yükseldiyse etiketin üstünde terfi: yeni rozet başlıktan sonra damga gibi iner, altında "TERFİ · AD" kademe renginde (25.11 akşam)
        // duyuru çağıranda çevrilmiş gelir: iki dilde de ara
        if (!string.IsNullOrEmpty(ekDuyuru) && (ekDuyuru.Contains("YENİ RÜTBE") || ekDuyuru.Contains(Dil.T("YENİ RÜTBE"))))
        {
            int yeni = Rutbe.Simdiki;
            RutbeRozeti.Kur(rt, yeni, 100f, new Vector2(0f, 448f)).Damga(0.85f);
            string kademe = ColorUtility.ToHtmlStringRGB(RutbeRozeti.KademeRengi(yeni));
            terfiYazi = Yazi("Terfi", rt, Dil.F("<color=#8E9BA9>TERFİ</color>   <color=#{0}>{1}</color>", kademe, Dil.T(Rutbe.Ad(yeni))), font, 19f, Metin, new Vector2(0f, 383f), new Vector2(800f, 26f));
            terfiYazi.characterSpacing = 10f;
            terfiYazi.fontStyle = FontStyles.Bold;
            Alfa(terfiYazi, 0f);
        }

        dugmeler[0] = Dugme(rt, font, "TEKRAR OYNA", new Vector2(-330f, -108f), true, () => gm.RestartGame());
        dugmeler[1] = Dugme(rt, font, "ANA MENÜ", new Vector2(0f, -108f), false, () => gm.AnaMenuyeDon());
        dugmeler[2] = Dugme(rt, font, "ÇIKIŞ", new Vector2(330f, -108f), false, () => gm.ExitGame());
        for (int i = 0; i < 3; i++) dugmeY[i] = dugmeler[i].anchoredPosition.y;

        // ayarlar: üç düğmenin altında (17.11: sağ üstteyken dalga panelinin KALAN DÜŞMAN yazısının üstüne biniyordu)
        RectTransform ayar = Dugme(rt, font, "AYARLAR", new Vector2(0f, -190f), false, () => gm.Settings());
        ayar.sizeDelta = new Vector2(170f, 44f);
        var ayarYazi = ayar.GetComponentInChildren<TextMeshProUGUI>();
        if (ayarYazi != null) ayarYazi.fontSize = 17f;

        bas = Time.unscaledTime;
        Guncelle();
    }

    string baslikMetni;
    TextMeshProUGUI yankiSatiri, terfiYazi;

    Kutu KutuKur(RectTransform ust, TMP_FontAsset font, int i, string ad, int deger, bool sure, string sabit, bool rekor, float ilkX, float adim, float genislik, bool yuzde = false)
    {
        var k = new Kutu { hedef = deger, sure = sure, sabit = sabit, sayi = sabit == null, yuzde = yuzde };
        k.kok = Resim("Kutu" + i, ust, YuvarlakKutu(), Zemin).rectTransform;
        k.kok.anchorMin = k.kok.anchorMax = new Vector2(0.5f, 0.5f);
        k.kok.anchoredPosition = new Vector2(ilkX + i * adim, 36f);
        k.kok.sizeDelta = new Vector2(genislik, 118f);
        Image cerceve = Resim("Cerceve", k.kok, YuvarlakCerceve(), new Color(1f, 1f, 1f, rekor ? 0.55f : 0.12f));
        if (rekor) cerceve.color = new Color(Amber.r, Amber.g, Amber.b, 0.7f);
        Ger(cerceve.rectTransform);
        // üst kenarda renkli aksan
        Image aksan = Resim("Aksan", k.kok, null, rekor ? Amber : new Color(renk.r, renk.g, renk.b, 0.8f));
        aksan.rectTransform.anchorMin = new Vector2(0f, 1f); aksan.rectTransform.anchorMax = new Vector2(1f, 1f);
        aksan.rectTransform.pivot = new Vector2(0.5f, 1f);
        aksan.rectTransform.offsetMin = new Vector2(14f, -3f); aksan.rectTransform.offsetMax = new Vector2(-14f, -1f);

        TextMeshProUGUI etk = Yazi("Ad", k.kok, ad, font, 15f, Soluk, new Vector2(0f, 34f), new Vector2(200f, 22f));
        etk.characterSpacing = 5f;
        etk.alignment = TextAlignmentOptions.MidlineLeft;
        etk.enableAutoSizing = true; etk.fontSizeMin = 10f; etk.fontSizeMax = 15f;
        k.deger = Yazi("Deger", k.kok, "", font, 42f, Metin, new Vector2(0f, -14f), new Vector2(200f, 50f));
        k.deger.fontStyle = FontStyles.Bold;
        // "5. DALGA" gibi uzun değer kutudan taşmasın
        k.deger.enableAutoSizing = true;
        k.deger.fontSizeMax = 42f;
        k.deger.fontSizeMin = 26f;
        k.deger.alignment = TextAlignmentOptions.MidlineLeft;
        if (rekor)
        {
            RectTransform rozet = Resim("Rozet", k.kok, YuvarlakKutu(), Amber).rectTransform;
            rozet.anchorMin = rozet.anchorMax = new Vector2(1f, 1f);
            rozet.pivot = new Vector2(1f, 0.5f);
            rozet.anchoredPosition = new Vector2(-12f, 2f);
            rozet.sizeDelta = new Vector2(104f, 22f);
            TextMeshProUGUI ry = Yazi("Yazi", rozet, Dil.T("YENİ REKOR"), font, 12f, new Color(0.1f, 0.07f, 0.02f), Vector2.zero, new Vector2(104f, 22f));
            ry.fontStyle = FontStyles.Bold;
            ry.characterSpacing = 3f;
        }
        k.kok.localScale = Vector3.zero;
        return k;
    }

    // 23.11: yuvarlak hap düğme yerine duraklatma menüsüyle aynı dil: pahlı çelik levha (gölge, sol sekme, kenar); TEKRAR OYNA amber
    static readonly Color KoyuLevha = new Color(0.07f, 0.09f, 0.12f, 0.94f), Celik = new Color(0.72f, 0.78f, 0.84f), KoyuYazi = new Color(0.1f, 0.07f, 0.02f);

    RectTransform Dugme(RectTransform ust, TMP_FontAsset font, string yazi, Vector2 konum, bool dolu, UnityEngine.Events.UnityAction tik)
    {
        // kök: görünmez tıklama alanı
        Image kok = Resim("Dugme_" + yazi, ust, null, Color.clear);
        RectTransform rt = kok.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(300f, 60f);
        kok.raycastTarget = true;
        const int pah = 12;
        Image golge = Resim("Golge", rt, MenuDugmesi.Pahli(pah, 0f, 6f), new Color(0f, 0f, 0f, 0.5f));
        Ger(golge.rectTransform);
        golge.rectTransform.offsetMin = new Vector2(-7f + 4f, -7f - 7f);
        golge.rectTransform.offsetMax = new Vector2(7f + 4f, 7f - 7f);
        Image levha = Resim("Levha", rt, MenuDugmesi.Pahli(pah, 0f, 0f), dolu ? Amber : KoyuLevha);
        Ger(levha.rectTransform);
        Image sekme = Resim("Sekme", rt, null, dolu ? new Color(0f, 0f, 0f, 0.38f) : new Color(Celik.r, Celik.g, Celik.b, 0.6f));
        sekme.rectTransform.anchorMin = Vector2.zero; sekme.rectTransform.anchorMax = new Vector2(0f, 1f);
        sekme.rectTransform.offsetMin = new Vector2(7f, 10f); sekme.rectTransform.offsetMax = new Vector2(12f, -10f);
        Image cerceve = Resim("Cerceve", rt, MenuDugmesi.Pahli(pah, 1.5f, 0f), dolu ? new Color(1f, 0.88f, 0.55f, 0.8f) : new Color(Celik.r, Celik.g, Celik.b, 0.4f));
        Ger(cerceve.rectTransform);
        // nesne adı Türkçe kalsın, görünen yazı etkin dilde
        TextMeshProUGUI y = Yazi("Yazi", rt, Dil.T(yazi), font, 22f, dolu ? KoyuYazi : Metin, Vector2.zero, new Vector2(300f, 60f));
        y.fontStyle = FontStyles.Bold;
        y.characterSpacing = 6f;
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = kok;
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(tik);
        var ses = rt.gameObject.AddComponent<MenuDugmeSesi>();
        ses.cerceve = cerceve;
        ses.normal = cerceve.color;
        ses.vurgulu = dolu ? new Color(1f, 0.96f, 0.82f, 1f) : new Color(Amber.r, Amber.g, Amber.b, 0.95f);
        return rt;
    }

    void Update() { Guncelle(); }

    // sıra: karartma, bant, etiket, başlık (çarparak), alt bilgi, ayıraç, kutular (zıplayarak), düğmeler (aşağıdan)
    void Guncelle()
    {
        if (bas < 0f) return;
        float t = Time.unscaledTime - bas;
        grup.alpha = Mathf.Clamp01(t / 0.3f);
        float u = Yumusak(t / 0.5f);
        band.anchoredPosition = new Vector2(Mathf.Lerp(-900f, 0f, u), bandY);
        Alfa(etiket, Mathf.Clamp01((t - 0.15f) / 0.25f));
        if (!baslikBasladi && t >= 0.12f) { baslikBasladi = true; baslik.Oynat(baslikMetni); }
        Alfa(altBilgi, Mathf.Clamp01((t - 0.6f) / 0.3f));
        ayirac.sizeDelta = new Vector2(980f * Yumusak((t - 0.55f) / 0.45f), 1f);
        for (int i = 0; i < kutular.Length; i++)
        {
            Kutu k = kutular[i];
            if (k == null) continue;
            float p = Mathf.Clamp01((t - 0.7f - i * 0.09f) / 0.3f);
            float olcek = p <= 0f ? 0f : 1f + 0.18f * Mathf.Sin(p * Mathf.PI) * (1f - p) - 0.0f;
            olcek = Mathf.Lerp(0.6f, 1f, Yumusak(p)) + 0.12f * Mathf.Sin(p * Mathf.PI);
            k.kok.localScale = p <= 0f ? Vector3.zero : new Vector3(olcek, olcek, 1f);
            // sayı sayarak dolar
            float s = Mathf.Clamp01((t - 0.85f - i * 0.09f) / 0.9f);
            s = 1f - (1f - s) * (1f - s);
            if (!k.sayi) k.deger.text = k.sabit;
            else
            {
                int v = Mathf.RoundToInt(k.hedef * s);
                k.deger.text = k.sure ? Rekorlar.SureYazisi(v) : k.yuzde ? Dil.F("%{0}", v) : (i == 2 ? "×" + v : Rekorlar.Sayi(v));
            }
        }
        ZaferSusleri(t);
        if (yankiSatiri != null) Alfa(yankiSatiri, Mathf.Clamp01((t - 1.15f) / 0.35f));
        if (terfiYazi != null) Alfa(terfiYazi, Mathf.Clamp01((t - 1.0f) / 0.3f));
        for (int i = 0; i < dugmeler.Length; i++)
        {
            float p = Yumusak((t - 1.05f - i * 0.08f) / 0.35f);
            dugmeler[i].anchoredPosition = new Vector2(dugmeler[i].anchoredPosition.x, dugmeY[i] - 60f * (1f - p));
            var cg = dugmeler[i].GetComponent<CanvasGroup>();
            if (cg == null) cg = dugmeler[i].gameObject.AddComponent<CanvasGroup>();
            cg.alpha = p;
            cg.interactable = cg.blocksRaycasts = p > 0.9f;
        }
    }

    // zafer süsleri: parıltı nefes alır, korlar yukarı süzülür (zaman durmuşken de, unscaled)
    void KorlariKur(RectTransform ust)
    {
        for (int i = 0; i < 44; i++)
        {
            var k = new Kor();
            k.im = Resim("Kor" + i, ust, KorSprite(), Amber);
            k.rt = k.im.rectTransform;
            k.boy = Random.Range(5f, 13f);
            k.rt.sizeDelta = new Vector2(k.boy, k.boy);
            k.hiz = Random.Range(28f, 80f);
            k.salinim = Random.Range(14f, 40f);
            k.faz = Random.Range(0f, 6.28f);
            k.rt.anchoredPosition = new Vector2(Random.Range(-920f, 920f), Random.Range(-620f, 560f));
            korlar.Add(k);
        }
    }

    void ZaferSusleri(float t)
    {
        float dt = Time.unscaledDeltaTime;
        if (parlama != null)
        {
            float a = (0.16f + 0.05f * Mathf.Sin(t * 2.1f)) * Mathf.Clamp01((t - 0.2f) / 0.8f);
            parlama.color = new Color(Amber.r, Amber.g, Amber.b, a);
            float o = 1f + 0.03f * Mathf.Sin(t * 1.7f);
            parlama.rectTransform.localScale = new Vector3(o, o, 1f);
        }
        foreach (Kor k in korlar)
        {
            Vector2 p = k.rt.anchoredPosition;
            p.y += k.hiz * dt;
            p.x += Mathf.Sin(t * 1.3f + k.faz) * k.salinim * dt;
            if (p.y > 600f) { p.y = -620f; p.x = Random.Range(-920f, 920f); }
            k.rt.anchoredPosition = p;
            // alttan ve üstten doğru solar, orta bantta parlak
            float u = Mathf.InverseLerp(-620f, 600f, p.y);
            float alfa = Mathf.Sin(u * Mathf.PI) * (0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 3f + k.faz))) * Mathf.Clamp01(t / 1.2f);
            k.im.color = new Color(1f, Mathf.Lerp(0.6f, 0.85f, u), Mathf.Lerp(0.1f, 0.35f, u), alfa);
        }
    }

    static float Yumusak(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    static void Alfa(TextMeshProUGUI y, float a)
    {
        Color c = y.color; c.a = a; y.color = c;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    Image Resim(string ad, Transform ust, Sprite s, Color c)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
        var rt = (RectTransform)g.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        var im = g.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (s != null && s.border.sqrMagnitude > 0f) { im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; }
        return im;
    }

    TextMeshProUGUI Yazi(string ad, Transform ust, string metin, TMP_FontAsset font, float boy, Color c, Vector2 konum, Vector2 alan)
    {
        var g = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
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

    static Sprite kutu, cerceveSprite, vinyet, kor, parlamaSprite;

    // yumuşak kenarlı nokta (kor) ve geniş sıcak parıltı
    static Sprite KorSprite()
    {
        if (kor != null) return kor;
        kor = Yumusak2B(24, 0.25f, "BitisKor");
        return kor;
    }

    static Sprite ParlamaSprite()
    {
        if (parlamaSprite != null) return parlamaSprite;
        parlamaSprite = Yumusak2B(96, 0f, "BitisParlama");
        return parlamaSprite;
    }

    static Sprite Yumusak2B(int n, float sertIc, string ad)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 1f - Mathf.SmoothStep(sertIc, 1f, d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        s.name = ad;
        return s;
    }

    // köşeleri yuvarlak dolu kutu (9 dilim)
    static Sprite YuvarlakKutu()
    {
        if (kutu != null) return kutu;
        kutu = Yuvarlak(48, 12, 0, "BitisKutu");
        return kutu;
    }

    static Sprite YuvarlakCerceve()
    {
        if (cerceveSprite != null) return cerceveSprite;
        cerceveSprite = Yuvarlak(48, 12, 1.5f, "BitisCerceve");
        return cerceveSprite;
    }

    static Sprite Yuvarlak(int n, float r, float kenar, string ad)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, r, n - r), cy = Mathf.Clamp(py, r, n - r);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float ic = Mathf.Clamp01(r - d + 0.5f);
                float a = kenar > 0f ? ic * (1f - Mathf.Clamp01(r - kenar - d + 0.5f)) : ic;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
        s.name = ad;
        return s;
    }

    static Sprite VinyetSprite()
    {
        if (vinyet != null) return vinyet;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.3f, Mathf.Sqrt(dx * dx + dy * dy)));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        vinyet = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        vinyet.name = "BitisVinyet";
        return vinyet;
    }
}
