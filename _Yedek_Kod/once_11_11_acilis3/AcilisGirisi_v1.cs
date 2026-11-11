using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

// oyun açılınca (unity logosundan sonra) ana menüden önce ~15 sn gerilimli "acil durum yayını": siyahtan telsiz çıtırtısı, daktilo satırları,
// kalp atışı, kesilme, BÖLGEYİ KORU. Bir tuşa basınca atlanır, bir oturumda bir kez. Menü başlığı giriş bitince başlar.
public class AcilisGirisi : MonoBehaviour
{
    // çizelge (sn); ses (Resources/Acilis/acilis_ses) aynı anlara göre üretildi: _Yedek_Kod\Arac_11_11_acilis\ses_uret.py
    const float TBaslik = 1.3f, TSonKirmizi = 9.4f, TKes = 10.6f, TKelime1 = 11.5f, TKelime2 = 12.5f, TBoom = 14.0f, TMenu = 14.9f;
    static readonly float[] TSatir = { 2.4f, 4.1f, 5.8f, 7.7f };
    // çıtırtı / bozulma anları (başlangıç, süre); sonuncusu güç kesilmesi
    static readonly Vector2[] Cizirti = { new Vector2(3.3f, .14f), new Vector2(5f, .12f), new Vector2(6.9f, .16f), new Vector2(8.8f, .12f), new Vector2(9.5f, .10f), new Vector2(10.45f, .15f) };
    // kalp atışı: ilk atım, aralık (yavaştan hızlıya), lub-dub farkı
    const float AtimBas = 2f, AtimAra0 = 1.35f, AtimAra1 = 0.8f, Dub = 0.24f;
    const float YazmaHizi = 34f;

    const string SatirOn = "> ", SatirAra = "   ";
    static readonly string[] SatirZaman = { "03:47", "03:52", "04:01", "04:09" };
    static readonly string[] SatirMetin = { "KARANTİNA ÇEVRESİ İHLAL EDİLDİ", "DIŞ HATLAR ÇEVRİMDIŞI", "SON YÖNERGE: ENERJİ HATLARINI KORUYUN", "TAKVİYE YOK." };

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Celik = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Kirmizi = new Color32(0xFF, 0x40, 0x33, 0xFF);

    static bool gosterildi;
    static AcilisGirisi etkin;
    public static bool Calisiyor => etkin != null && !etkin.gecis;
    public static Canvas Tuval => etkin != null ? etkin.tuval : null;
    public static float Zamani => etkin != null ? etkin.gecenSure : -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { gosterildi = false; etkin = null; }

    // oyun otomasyonu (batch) girişi atlar, -acilisGoster ile açılır
    static bool Atlanmali()
    {
        if (gosterildi) return true;
        return Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-acilisGoster") < 0;
    }

    // girişi başlatır; bitince (ya da hiç oynamayacaksa hemen) bitince çağrılır
    public static void Baslat(TMP_FontAsset font, Action bitince)
    {
        if (Atlanmali()) { bitince?.Invoke(); return; }
        gosterildi = true;
        var go = new GameObject("AcilisGirisi", typeof(RectTransform));
        go.AddComponent<AcilisGirisi>().Kur(font, bitince);
    }

    public static void Atla() { if (etkin != null) etkin.Gec(true); }

    // ---------------- durum ----------------
    TMP_FontAsset font;
    Action bitince;
    Canvas tuval;
    RectTransform kok, metin, logKok;
    CanvasGroup metinGrubu, efektGrubu;
    Image zemin, alarm, kenar, bayrak, cizgi, kayitNokta;
    RawImage gren, tarama;
    TextMeshProUGUI baslik, sinyalYazi, zamanKodu, kayitYazi, atlaYazi, kelime1, kelime2;
    TextMeshProUGUI[] baslikHayalet = new TextMeshProUGUI[2], k1Hayalet = new TextMeshProUGUI[2], k2Hayalet = new TextMeshProUGUI[2];
    readonly TextMeshProUGUI[] satirlar = new TextMeshProUGUI[4];
    readonly int[] satirSayac = { -1, -1, -1, -1 };
    readonly bool[] satirImlec = new bool[4], satirKirmizi = new bool[4];
    readonly Image[] cubuklar = new Image[4];
    readonly Image[] yirtiklar = new Image[4];
    AudioSource ses, tikKaynagi;
    AudioClip[] tikler;
    AudioSource menuMuzik;
    float menuSesi;
    readonly List<float> atimlar = new List<float>();

    bool basladi, gecis, menuyeGecildi, atlandi;
    float bas, gecisBas, gecenSure;
    float grenSonra, tarSonra, cubukSonra, sarsinti;
    float solX = -760f;
    bool navAcikti;

    static Sprite kenarSprite;
    static Texture2D grenDokusu, taramaDokusu;

    void Kur(TMP_FontAsset f, Action b)
    {
        font = f;
        bitince = b;
        etkin = this;

        // atım çizelgesi (ses dosyasıyla aynı formül)
        for (float ta = AtimBas; ta < TKes - 0.25f; ta += Mathf.Lerp(AtimAra0, AtimAra1, Mathf.Clamp01((ta - AtimBas) / (TKes - AtimBas)))) atimlar.Add(ta);

        tuval = gameObject.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 5000;
        var olcek = gameObject.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        olcek.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        kok = (RectTransform)transform;

        zemin = Resim(kok, "Zemin", Color.black, null);
        alarm = Resim(kok, "Alarm", new Color(0.85f, 0.05f, 0.03f, 0f), KenarSpritesi());

        var mg = new GameObject("Metin", typeof(RectTransform));
        metin = (RectTransform)mg.transform;
        metin.SetParent(kok, false);
        Doldur(metin);
        metinGrubu = mg.AddComponent<CanvasGroup>();
        metinGrubu.blocksRaycasts = false;

        MetinKur();

        var eg = new GameObject("Efekt", typeof(RectTransform));
        var er = (RectTransform)eg.transform;
        er.SetParent(kok, false);
        Doldur(er);
        efektGrubu = eg.AddComponent<CanvasGroup>();
        efektGrubu.blocksRaycasts = false;
        kenar = Resim(er, "Kenar", new Color(0f, 0f, 0f, 0.95f), KenarSpritesi());
        for (int i = 0; i < yirtiklar.Length; i++)
        {
            yirtiklar[i] = Resim(er, "Yirtik" + i, new Color(1f, 1f, 1f, 0f), null);
            yirtiklar[i].raycastTarget = false;
        }
        tarama = new GameObject("Tarama", typeof(RectTransform)).AddComponent<RawImage>();
        tarama.transform.SetParent(er, false);
        Doldur((RectTransform)tarama.transform);
        tarama.texture = TaramaDokusu();
        tarama.color = new Color(1f, 1f, 1f, 1f);
        tarama.raycastTarget = false;
        gren = new GameObject("Gren", typeof(RectTransform)).AddComponent<RawImage>();
        gren.transform.SetParent(er, false);
        Doldur((RectTransform)gren.transform);
        gren.texture = GrenDokusu();
        gren.color = new Color(1f, 1f, 1f, 0.1f);
        gren.raycastTarget = false;
        bayrak = Resim(er, "Bayrak", new Color(1f, 0.96f, 0.9f, 0f), null);
        bayrak.raycastTarget = false;

        // zemin tıklamayı yutsun (altındaki menü düğmeleri çalışmasın)
        zemin.raycastTarget = true;
        // hepsi UI katmanında (kamera maskesi UI'yi çizmeyen sahnede de görünsün)
        foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;

        // sesler
        var k = SesKutuphanesi.Al();
        var klip = Resources.Load<AudioClip>("Acilis/acilis_ses");
        ses = gameObject.AddComponent<AudioSource>();
        ses.playOnAwake = false;
        ses.spatialBlend = 0f;
        ses.clip = klip;
        ses.volume = 0.9f;
        if (k != null) ses.outputAudioMixerGroup = k.muzikGrubu;
        tikKaynagi = gameObject.AddComponent<AudioSource>();
        tikKaynagi.playOnAwake = false;
        tikKaynagi.spatialBlend = 0f;
        if (k != null) tikKaynagi.outputAudioMixerGroup = k.efektGrubu;
        tikler = new[] { Resources.Load<AudioClip>("Acilis/tik_0"), Resources.Load<AudioClip>("Acilis/tik_1"), Resources.Load<AudioClip>("Acilis/tik_2") };

        // menü müziği giriş bitince baştan başlasın
        foreach (var a in FindObjectsOfType<AudioSource>(true))
        {
            if (a == ses || a == tikKaynagi || a.clip == null || a.clip.name != "menu_muzik") continue;
            menuMuzik = a;
            menuSesi = a.volume;
            a.Stop();
            break;
        }
        Cursor.visible = false;
        // atlama tuşu (enter / boşluk) alttaki menü düğmesine gitmesin
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) { navAcikti = es.sendNavigationEvents; es.sendNavigationEvents = false; es.SetSelectedGameObject(null); }
        Yerlestir();
        Zaman(0f);
    }

    // ---------------- yazılar ----------------
    void MetinKur()
    {
        // kesilmeden önceki her şey (yayın yazıları, kayıt göstergesi) tek kökte; kesilince topluca kapanır
        var lg = new GameObject("Log", typeof(RectTransform));
        logKok = (RectTransform)lg.transform;
        logKok.SetParent(metin, false);
        Doldur(logKok);

        baslik = Yazi(logKok, "Baslik", "ACİL DURUM YAYIN SİSTEMİ", 30f, new Color(Amber.r, Amber.g, Amber.b, 0f), TextAlignmentOptions.MidlineLeft, 14f);
        for (int i = 0; i < 2; i++)
            baslikHayalet[i] = Yazi(logKok, "BaslikHayalet" + i, baslik.text, 30f, i == 0 ? new Color(1f, 0.15f, 0.1f, 0f) : new Color(0.1f, 0.85f, 1f, 0f), TextAlignmentOptions.MidlineLeft, 14f);
        // hayaletler başlığın altında kalsın
        foreach (var h in baslikHayalet) h.transform.SetSiblingIndex(baslik.transform.GetSiblingIndex());

        cizgi = Resim(logKok, "Cizgi", new Color(Amber.r, Amber.g, Amber.b, 0.55f), null);
        cizgi.raycastTarget = false;

        for (int i = 0; i < satirlar.Length; i++)
            satirlar[i] = Yazi(logKok, "Satir" + i, "", 36f, Color.white, TextAlignmentOptions.MidlineLeft, 4f);

        sinyalYazi = Yazi(logKok, "Sinyal", "SİNYAL ZAYIF", 22f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.BottomLeft, 6f);
        for (int i = 0; i < cubuklar.Length; i++)
        {
            cubuklar[i] = Resim(logKok, "Cubuk" + i, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), null);
            cubuklar[i].raycastTarget = false;
        }
        zamanKodu = Yazi(logKok, "ZamanKodu", "", 26f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.TopRight, 5f);
        kayitYazi = Yazi(logKok, "Kayit", "KAYIT", 26f, new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0f), TextAlignmentOptions.TopLeft, 6f);
        kayitNokta = Resim(logKok, "KayitNokta", new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0f), BasitDaire());
        kayitNokta.raycastTarget = false;
        atlaYazi = Yazi(logKok, "Atla", "ATLAMAK İÇİN BİR TUŞA BASIN", 20f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.BottomRight, 5f);

        kelime1 = Yazi(metin, "Kelime1", "BÖLGEYİ", 170f, new Color(Celik.r, Celik.g, Celik.b, 0f), TextAlignmentOptions.Center, 6f);
        kelime2 = Yazi(metin, "Kelime2", "KORU.", 170f, new Color(1f, 0.29f, 0.18f, 0f), TextAlignmentOptions.Center, 6f);
        for (int i = 0; i < 2; i++)
        {
            Color c = i == 0 ? new Color(1f, 0.1f, 0.05f, 0f) : new Color(0.1f, 0.85f, 1f, 0f);
            k1Hayalet[i] = Yazi(metin, "K1Hayalet" + i, kelime1.text, 170f, c, TextAlignmentOptions.Center, 6f);
            k2Hayalet[i] = Yazi(metin, "K2Hayalet" + i, kelime2.text, 170f, c, TextAlignmentOptions.Center, 6f);
            k1Hayalet[i].transform.SetSiblingIndex(kelime1.transform.GetSiblingIndex());
            k2Hayalet[i].transform.SetSiblingIndex(kelime2.transform.GetSiblingIndex());
        }
        // iki kelime yan yana, ortalı
        float w1 = kelime1.GetPreferredValues(kelime1.text).x, w2 = kelime2.GetPreferredValues(kelime2.text).x, aralik = 46f;
        float top = w1 + aralik + w2;
        Vector2 p1 = new Vector2(-top * 0.5f + w1 * 0.5f, 0f), p2 = new Vector2(top * 0.5f - w2 * 0.5f, 0f);
        kelime1.rectTransform.anchoredPosition = p1; kelime2.rectTransform.anchoredPosition = p2;
        kelimeKonum1 = p1; kelimeKonum2 = p2;
        // cizgi başlığın altında, kelimeler ekranın ortasında
        kelime1.gameObject.SetActive(false); kelime2.gameObject.SetActive(false);
        foreach (var h in k1Hayalet) h.gameObject.SetActive(false);
        foreach (var h in k2Hayalet) h.gameObject.SetActive(false);
    }

    Vector2 kelimeKonum1, kelimeKonum2;

    TextMeshProUGUI Yazi(Transform ust, string ad, string metni, float boyut, Color renk, TextAlignmentOptions hiza, float aralik)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ust, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metni;
        t.fontSize = boyut;
        t.color = renk;
        t.alignment = hiza;
        t.characterSpacing = aralik;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1500f, boyut * 1.5f);
        return t;
    }

    static Image Resim(Transform ust, string ad, Color renk, Sprite sprite)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.transform.SetParent(ust, false);
        var im = go.AddComponent<Image>();
        im.sprite = sprite;
        im.color = renk;
        im.raycastTarget = false;
        if (sprite != null || ad == "Zemin" || ad == "Bayrak") Doldur((RectTransform)go.transform);
        return im;
    }

    static void Doldur(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static void Dizilis(RectTransform r, Vector2 capa, Vector2 pivot, Vector2 konum, Vector2 boyut)
    {
        r.anchorMin = r.anchorMax = capa;
        r.pivot = pivot;
        r.anchoredPosition = konum;
        r.sizeDelta = boyut;
    }

    // ekran oranı / pencere değişse de kenar boşluğu sabit
    void Yerlestir()
    {
        float yarim = kok.rect.width * 0.5f;
        solX = -Mathf.Min(760f, yarim - 90f);
        float genis = Mathf.Min(1520f, yarim * 2f - 180f);
        var orta = new Vector2(0.5f, 0.5f);
        Dizilis(baslik.rectTransform, orta, new Vector2(0f, 0.5f), new Vector2(solX, 250f), new Vector2(1200f, 46f));
        for (int i = 0; i < 2; i++) baslikHayalet[i].rectTransform.pivot = new Vector2(0f, 0.5f);
        cizgi.rectTransform.anchorMin = cizgi.rectTransform.anchorMax = orta;
        cizgi.rectTransform.pivot = new Vector2(0f, 0.5f);
        cizgi.rectTransform.sizeDelta = new Vector2(genis, 2f);
        cizgi.rectTransform.anchoredPosition = new Vector2(solX, 210f);
        for (int i = 0; i < satirlar.Length; i++)
            Dizilis(satirlar[i].rectTransform, orta, new Vector2(0f, 0.5f), new Vector2(solX, 120f - i * 80f), new Vector2(1400f, 54f));
        Dizilis(kayitNokta.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -56f), new Vector2(20f, 20f));
        Dizilis(kayitYazi.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -50f), new Vector2(300f, 36f));
        Dizilis(zamanKodu.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(500f, 36f));
        Dizilis(sinyalYazi.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f, 48f), new Vector2(360f, 30f));
        for (int i = 0; i < cubuklar.Length; i++)
            Dizilis(cubuklar[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(60f + 232f + i * 9f, 52f), new Vector2(5f, 6f + i * 4f));
        Dizilis(atlaYazi.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 44f), new Vector2(600f, 30f));
    }

    // ---------------- zaman ----------------
    void Update()
    {
        if (!basladi)
        {
            basladi = true;
            bas = Time.time;
            if (ses != null && ses.clip != null) ses.Play();
            return;
        }
        gecenSure = Time.time - bas;
        Yerlestir();
        if (gecis) { GecisGuncelle(); return; }
        if (!menuyeGecildi && gecenSure > 0.6f && Input.anyKeyDown) { Gec(true); return; }
        Zaman(gecenSure);
        if (gecenSure >= TMenu) Gec(false);
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void Zaman(float t)
    {
        // çıtırtı / bozulma yoğunluğu
        float cz = 0f;
        for (int k = 0; k < Cizirti.Length; k++)
            if (t >= Cizirti[k].x && t < Cizirti[k].x + Cizirti[k].y) cz = k == Cizirti.Length - 1 ? 1.5f : 1f;

        bool yaziVar = t < TKes;
        bool kelimeler = t >= TKelime1 && t < TBoom + 0.02f;

        // metin grubu: titreme
        float titre = Mathf.PerlinNoise(t * 31f, 1.7f) > 0.87f ? 0.45f : 0f;
        metinGrubu.alpha = Mathf.Clamp01(1f - titre - cz * Random.Range(0f, 0.65f));
        metinGrubu.gameObject.SetActive(yaziVar || kelimeler);
        if (logKok.gameObject.activeSelf != yaziVar) logKok.gameObject.SetActive(yaziVar);
        float sarsin = sarsinti > 0.01f ? sarsinti : 0f;
        sarsinti = Mathf.Max(0f, sarsinti - Time.deltaTime * 60f);
        metin.anchoredPosition = sarsin > 0f ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * sarsin : Vector2.zero;

        // başlık + çizgi
        float ba = Mathf.Clamp01((t - TBaslik) / 0.25f);
        if (yaziVar)
        {
            baslik.color = new Color(Amber.r, Amber.g, Amber.b, 0.92f * ba);
            for (int i = 0; i < 2; i++)
            {
                var h = baslikHayalet[i];
                float o = (i == 0 ? -1f : 1f) * (3f + 9f * cz);
                h.rectTransform.anchoredPosition = new Vector2(solX + o, 250f);
                h.color = new Color(h.color.r, h.color.g, h.color.b, cz > 0f ? 0.55f * ba : 0f);
            }
            cizgi.rectTransform.localScale = new Vector3(Yumusak((t - TBaslik - 0.1f) / 0.6f), 1f, 1f);
        }

        // kayıt göstergesi, zaman kodu, sinyal
        float kr = Mathf.Clamp01((t - TBaslik) / 0.2f);
        bool nokta = Mathf.Repeat(t, 1.2f) < 0.7f;
        kayitNokta.color = new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, nokta ? 0.95f * kr : 0.12f * kr);
        kayitYazi.color = new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0.8f * kr);
        zamanKodu.color = new Color(0.72f, 0.78f, 0.85f, 0.95f * kr);
        int sn = 3 * 3600 + 46 * 60 + 58 + Mathf.FloorToInt(t);
        zamanKodu.text = (sn / 3600 % 24).ToString("00") + ":" + (sn / 60 % 60).ToString("00") + ":" + (sn % 60).ToString("00") + ":" + Mathf.FloorToInt(Mathf.Repeat(t, 1f) * 24f).ToString("00");
        sinyalYazi.color = new Color(Soluk.r, Soluk.g, Soluk.b, (Mathf.Repeat(t, 2.4f) < 1.7f ? 0.7f : 0.25f) * kr);
        if (t >= cubukSonra)
        {
            cubukSonra = t + 0.16f;
            for (int i = 0; i < cubuklar.Length; i++)
            {
                float h = Random.value < 0.35f ? 5f : 6f + Random.Range(0f, 1f) * (i + 1) * 5f;
                cubuklar[i].rectTransform.sizeDelta = new Vector2(5f, Mathf.Min(h, 6f + i * 4f + 4f));
                cubuklar[i].color = new Color(Soluk.r, Soluk.g, Soluk.b, (i < 2 ? 0.75f : (Random.value < 0.5f ? 0.65f : 0.15f)) * kr);
            }
        }
        atlaYazi.color = new Color(Soluk.r, Soluk.g, Soluk.b, 0.42f * Yumusak((t - 2.2f) / 0.8f));

        // daktilo satırları
        int aktif = -1;
        for (int i = 0; i < satirlar.Length; i++) if (t >= TSatir[i]) aktif = i;
        bool imlec = Mathf.Repeat(t, 0.5f) < 0.3f;
        for (int i = 0; i < satirlar.Length; i++)
        {
            if (t < TSatir[i] || !yaziVar) continue;
            string tam = SatirOn + SatirZaman[i] + SatirAra + SatirMetin[i];
            int n = Mathf.Min(tam.Length, Mathf.FloorToInt((t - TSatir[i]) * YazmaHizi) + 1);
            bool kirmizi = i == 3 && t >= TSonKirmizi;
            // imleç sadece son yazılan satırda; yazarken hep açık, bitince yanıp söner
            bool imlecBu = i == aktif && (imlec || n < tam.Length);
            // tuş sesi: yeni harf yazıldıkça
            if (n > satirSayac[i] && satirSayac[i] >= 0 && tam[n - 1] != ' ') Tik();
            if (n != satirSayac[i] || imlecBu != satirImlec[i] || kirmizi != satirKirmizi[i])
            {
                satirSayac[i] = n; satirImlec[i] = imlecBu; satirKirmizi[i] = kirmizi;
                satirlar[i].text = Satirla(tam, i, n, kirmizi, imlecBu);
            }
            // çıtırtıda satır yana kayar
            float kayma = cz > 0f && Random.value < 0.6f ? Random.Range(-1f, 1f) * 26f * cz : 0f;
            satirlar[i].rectTransform.anchoredPosition = new Vector2(solX + kayma, 120f - i * 80f);
        }

        // kelimeler
        KelimeGuncelle(kelime1, k1Hayalet, kelimeKonum1, t - TKelime1, t >= TKelime1 && t < TBoom + 0.02f, 1.55f);
        KelimeGuncelle(kelime2, k2Hayalet, kelimeKonum2, t - TKelime2, t >= TKelime2 && t < TBoom + 0.02f, 1.7f);
        if (t >= TKelime1 && t - Time.deltaTime < TKelime1) sarsinti = 26f;
        if (t >= TKelime2 && t - Time.deltaTime < TKelime2) sarsinti = 38f;
        if (t >= TKelime2 && t < TBoom) sarsinti = Mathf.Max(sarsinti, 1f + 6f * Mathf.Pow((t - TKelime2) / (TBoom - TKelime2), 2f));

        // final patlaması: tek, çok kısa hafif parlama, sonra siyah
        float bf = t >= TBoom ? 0.09f * Mathf.Exp(-(t - TBoom) / 0.045f) : 0f;
        bayrak.color = new Color(1f, 0.96f, 0.9f, bf);

        // kırmızı alarm: kalp atışıyla
        float al = t < TKes ? 0.04f + 0.14f * Mathf.Clamp01((t - 2f) / 8.6f) : 0.08f;
        foreach (float b in atimlar)
        {
            if (t >= b) al += 0.34f * Mathf.Exp(-(t - b) / 0.11f);
            if (t >= b + Dub) al += 0.22f * Mathf.Exp(-(t - b - Dub) / 0.10f);
        }
        if (t >= TKelime1) al += 0.5f * Mathf.Exp(-(t - TKelime1) / 0.25f);
        if (t >= TKelime2) al += 0.5f * Mathf.Exp(-(t - TKelime2) / 0.25f) + 0.3f * Mathf.Pow(Mathf.Clamp01((t - TKelime2) / (TBoom - TKelime2)), 2f);
        if (t >= TBoom) al = 0f;
        alarm.color = new Color(0.85f, 0.05f, 0.03f, Mathf.Clamp01(al));

        // gren, tarama çizgileri, yırtık şeritler
        float grenYogun = 0.032f + 0.06f * cz + (t >= TKes && t < TKelime1 ? 0.02f : 0f);
        gren.color = new Color(1f, 1f, 1f, grenYogun);
        if (t >= grenSonra)
        {
            grenSonra = t + 1f / 14f;
            gren.uvRect = new Rect(Random.value, Random.value, kok.rect.width / 230f * (Random.value < 0.5f ? 1f : -1f), kok.rect.height / 230f * (Random.value < 0.5f ? 1f : -1f));
        }
        tarama.uvRect = new Rect(0f, Mathf.Repeat(t * 0.03f, 1f), 1f, kok.rect.height / 4f);
        tarama.color = new Color(1f, 1f, 1f, 0.8f + 0.2f * Mathf.PerlinNoise(t * 7f, 0.2f));
        for (int i = 0; i < yirtiklar.Length; i++)
        {
            var y = yirtiklar[i];
            if (cz <= 0f) { y.color = new Color(1f, 1f, 1f, 0f); continue; }
            var rt = y.rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(0f, Random.Range(2f, 11f));
            rt.anchoredPosition = new Vector2(0f, Random.Range(-480f, 480f));
            y.color = Random.value < 0.35f ? new Color(Amber.r, Amber.g, Amber.b, Random.Range(0.08f, 0.16f)) : new Color(1f, 1f, 1f, Random.Range(0.04f, 0.11f));
        }
    }

    string Satirla(string tam, int i, int n, bool kirmizi, bool imlec)
    {
        var sb = new StringBuilder();
        int a = SatirOn.Length, b = a + SatirZaman[i].Length + SatirAra.Length;
        Ekle(sb, tam, 0, Mathf.Min(n, a), "B0832A");
        Ekle(sb, tam, a, Mathf.Min(n, b), "8E9BA9");
        Ekle(sb, tam, b, n, kirmizi ? "FF4033" : "EAF0F5");
        if (imlec) sb.Append("<color=#FFAF1F>_</color>");
        return sb.ToString();
    }

    static void Ekle(StringBuilder sb, string tam, int bas, int son, string renk)
    {
        if (son <= bas) return;
        sb.Append("<color=#").Append(renk).Append('>').Append(tam, bas, son - bas).Append("</color>");
    }

    // vuruşla gelir: büyükten oturur, kırmızı / mavi hayalet ayrılıp kapanır
    void KelimeGuncelle(TextMeshProUGUI k, TextMeshProUGUI[] hayalet, Vector2 konum, float s, bool var, float baslangicOlcek)
    {
        if (k.gameObject.activeSelf != var)
        {
            k.gameObject.SetActive(var);
            foreach (var h in hayalet) h.gameObject.SetActive(var);
        }
        if (!var) return;
        float u = Yumusak(s / 0.16f);
        float olcek = Mathf.Lerp(baslangicOlcek, 1f, u * u * (3f - 2f * u));
        Color ana = new Color(k.color.r, k.color.g, k.color.b, Mathf.Clamp01(s / 0.04f));
        k.color = ana;
        k.rectTransform.localScale = Vector3.one * olcek;
        float ayr = 4f + 26f * Mathf.Exp(-s * 5f);
        float hayaletAlfa = 0.55f * Mathf.Exp(-s * 2.4f) + (Mathf.Repeat(s * 0.9f, 3f) < 0.1f ? 0.18f : 0f);
        for (int i = 0; i < 2; i++)
        {
            hayalet[i].rectTransform.anchoredPosition = konum + new Vector2((i == 0 ? -1f : 1f) * ayr, 0f);
            hayalet[i].rectTransform.localScale = Vector3.one * olcek;
            hayalet[i].color = new Color(hayalet[i].color.r, hayalet[i].color.g, hayalet[i].color.b, hayaletAlfa * ana.a);
        }
    }

    void Tik()
    {
        if (tikKaynagi == null || tikler == null) return;
        var c = tikler[Random.Range(0, tikler.Length)];
        if (c == null) return;
        tikKaynagi.pitch = Random.Range(0.93f, 1.1f);
        tikKaynagi.PlayOneShot(c, Random.Range(0.28f, 0.4f));
    }

    // ---------------- geçiş ----------------
    // menüye: başlık animasyonu şimdi başlar, müzik yavaşça girer, siyah çekilir
    void Gec(bool atla)
    {
        if (menuyeGecildi) return;
        menuyeGecildi = true;
        atlandi = atla;
        gecis = true;
        gecisBas = Time.time;
        Cursor.visible = true;
        bitince?.Invoke();
        bitince = null;
        if (menuMuzik != null)
        {
            menuMuzik.volume = 0f;
            menuMuzik.Play();
        }
        if (atla)
        {
            // yarıda kesilen sesler hızla kısılır
            metinGrubu.gameObject.SetActive(false);
            alarm.color = new Color(0.85f, 0.05f, 0.03f, 0f);
            bayrak.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    void GecisGuncelle()
    {
        float s = Time.time - gecisBas;
        float sure = atlandi ? 0.6f : 1.5f;
        float u = Mathf.Clamp01(s / sure);
        zemin.color = new Color(0f, 0f, 0f, 1f - Yumusak(u));
        efektGrubu.alpha = 1f - Yumusak(u * 1.15f);
        if (atlandi && ses != null) ses.volume = 0.9f * (1f - Yumusak(s / 0.4f));
        if (menuMuzik != null) menuMuzik.volume = menuSesi * Yumusak(s / (atlandi ? 1.5f : 3.5f));
        // atlama tuşunun aynı karedeki gönderme olayı bitsin, sonra düğme gezinmesi geri gelsin
        if (s > 0.3f) NavGeriVer();
        if (u >= 1f)
        {
            // görüntü bitti; müziğin girişi ve patlamanın ses kuyruğu kendi sönümünde bitsin (atlanınca zaten kısıldı)
            tuval.enabled = false;
            bool muzikTamam = menuMuzik == null || s >= (atlandi ? 1.5f : 3.5f);
            if (muzikTamam && (ses == null || atlandi || !ses.isPlaying)) Destroy(gameObject);
        }
    }

    void NavGeriVer()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) es.sendNavigationEvents = navAcikti || es.sendNavigationEvents;
        navAcikti = false;
    }

    void OnDestroy()
    {
        NavGeriVer();
        if (etkin == this) etkin = null;
        Cursor.visible = true;
    }

    // ---------------- üretilen görseller ----------------
    // kenarları koyu, ortası şeffaf (vinyet); renk Image.color ile
    static Sprite KenarSpritesi()
    {
        if (kenarSprite != null) return kenarSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Yumusak((r - 0.45f) / 0.95f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        kenarSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return kenarSprite;
    }

    static Sprite daire;
    static Sprite BasitDaire()
    {
        if (daire != null) return daire;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * 8f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        daire = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return daire;
    }

    // film gürültüsü: koyu ağırlıklı gri; uvRect her karede kaydırılır
    static Texture2D GrenDokusu()
    {
        if (grenDokusu != null) return grenDokusu;
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        var r = new System.Random(7);
        for (int i = 0; i < px.Length; i++)
        {
            float v = Mathf.Pow((float)r.NextDouble(), 2.6f);
            byte b = (byte)Mathf.RoundToInt(v * 255f);
            px[i] = new Color32(b, b, b, 255);
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        grenDokusu = tex;
        return tex;
    }

    // 4 piksellik tarama çizgisi deseni
    static Texture2D TaramaDokusu()
    {
        if (taramaDokusu != null) return taramaDokusu;
        var tex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        tex.SetPixels32(new[] { new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 46), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0) });
        tex.Apply(false, true);
        taramaDokusu = tex;
        return tex;
    }
}
