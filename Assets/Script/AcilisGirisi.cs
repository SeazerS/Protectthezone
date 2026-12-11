using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Random = UnityEngine.Random;

// oyun açılınca (unity logosundan sonra) ana menüden önce ~16 sn korku "son kayıt" (8. sürüm = 11.11'deki 3. sürümün geliştirilmişi, 18.11):
// telsiz çıtırtısı, daktilo satırları, güvenlik kamerası kesitleri (artık oyunun gerçek sahnesinde çekilmiş hareketli gece kamerası klipleri:
// StreamingAssets/Acilis/kam1.mp4, kam2.mp4, yuz.mp4; açılmazsa Resources/Acilis/kam1..yuz.png), yaklaşan hareket algılayıcı, önden geçen
// gerçek silüet (Resources/Acilis/golge.png), güç kesilmesi, karanlıkta yüz, PROTECT THE ZONE. (07.12'den beri iki dilde de oyunun adı). Yazılarda fosfor parlaması. Bir tuşla atlanır, oturumda bir kez.
// çekim / ses: _Yedek_Kod\Arac_18_11_acilis8 (KameraCekim.cs, kamera_isle8.py, ses_uret8.py)
// 24.11 cila (kullanıcı: "giriş ekranındaki video kısmını güzelleştir"): yazılar, çizelge ve ses aynı. Yayın artık bir tüp monitörde: açılışta tüp
// yanar, arkada bulanık gece sokağı (Resources/Acilis/arka), kırmızı nabız kenarlara itildi (ortada kara leke kalmıyordu), yuvarlak köşe + yuvarlanan
// parlak bant, sonda PROTECT THE ZONE. çizgiye çöküp söner (eski gri tam ekran parlama gitti). Kamera klipleri yeniden çekildi: _Yedek_Kod\Arac_24_11_acilis9
public class AcilisGirisi : MonoBehaviour
{
    // tüp: açılış (yanma) süresi, finalde kelimelerin çizgiye çökmesi
    const float TTupAcik = 0.45f, TCokme = 0.12f;
    // çizelge (sn); ses (Resources/Acilis/acilis_ses) aynı anlara göre üretildi: _Yedek_Kod\Arac_18_11_acilis8\ses_uret8.py
    const float TBaslik = 1.3f, TTakip = 7.5f, TSonKirmizi = 8.9f, TKes = 10.9f, TYalnizAtim = 12.3f, TKelime1 = 12.9f, TKelime2 = 13.9f, TBoom = 15.4f, TMenu = 16.3f;
    // önden geçen gölge, karanlıkta yazılan satır (yüz Kameralar[2]'de)
    const float TGolge = 7.0f, TGolgeSure = 0.45f, TFisilti = 11.0f;
    const string FisiltiMetni = "BENİ DUYAN VAR MI?";
    // çıtırtıda satırın yerine bir an görünen yazılar
    static readonly string[] Hayaletler = { "KAÇ", "HEPSİ ÖLDÜ", "ARKANA BAKMA", "BURADALAR", "SENİ GÖRÜYORLAR" };
    static readonly float[] TSatir = { 2.4f, 4f, 6f, 7.9f, 9.68f };
    // çıtırtı / bozulma anları (başlangıç, süre); sonuncusu güç kesilmesi
    static readonly Vector2[] Cizirti =
    {
        new Vector2(3.3f, .14f), new Vector2(5.05f, .1f), new Vector2(5.82f, .1f), new Vector2(7.4f, .12f), new Vector2(8.95f, .08f),
        new Vector2(9.47f, .1f), new Vector2(10.25f, .12f), new Vector2(10.6f, .1f), new Vector2(10.75f, .15f)
    };
    // güvenlik kamerası: başlangıç, bitiş, klip, yakınlaşma; sonuncusu karanlıkta bir anlık
    static readonly Vector4[] Kameralar = { new Vector4(5.1f, 5.85f, 0f, 0.05f), new Vector4(9f, 9.5f, 1f, 0.10f), new Vector4(11.6f, 11.74f, 2f, 0.12f) };
    static readonly string[] KameraAdi = { "KAM 04  ·  GÜNEY GİRİŞİ", "KAM 02  ·  SAVUNMA HATTI", "KAM 02  ·  SAVUNMA HATTI" };
    static readonly int[] KameraSaati = { 3 * 3600 + 58 * 60 + 41, 4 * 3600 + 10 * 60 + 52, 4 * 3600 + 12 * 60 + 30 };
    static readonly string[] KlipAdi = { "kam1", "kam2", "yuz" };
    // kalp atışı: ilk atım, aralık (yavaştan hızlıya), lub-dub farkı
    const float AtimBas = 2f, AtimAra0 = 1.3f, AtimAra1 = 0.55f, Dub = 0.24f;
    // hareket algılayıcı: mesafe kesilmeye kadar 140 m'den 12 m'ye iner, bip aralığı mesafeyle kısalır
    const float TakipUzak = 140f, TakipYakin = 12f;
    const float YazmaHizi = 34f;
    const float BaslikY = 290f, CizgiY = 250f, TakipY = -262f;

    const string SatirOn = "> ", SatirAra = "   ";
    static readonly string[] SatirZaman = { "03:47", "03:52", "04:01", "04:09", "04:12" };
    static readonly string[] SatirMetin =
    {
        "KARANTİNA ÇİTİ YIKILDI", "NÖBETÇİLERDEN SES GELMİYOR", "IŞIKLARI SÖNDÜRMEYİN. KARANLIKTA GÖRÜYORLAR", "TAKVİYE GELMEYECEK.",
        // güç kesilince yarıda kalır ("... SAKIN SES Ç")
        "SESİMİZİ DUYUYORLAR. SAKIN SES ÇIKARMAYIN"
    };
    const string BaslikMetni = "ACİL DURUM YAYINI  ·  SON KAYIT";
    const string BozukHarfler = "#%/?=+0123456789";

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
    RectTransform kok, metin, logKok, kameraKok, takipKok;
    CanvasGroup metinGrubu, efektGrubu;
    Image zemin, alarm, kenar, bayrak, cizgi, kayitNokta, takipNokta, kamNokta, golge;
    RawImage gren, tarama, kamResim;
    // 24.11: yayının arkasındaki sokak, yazı perdesi, tüp çerçevesi / bandı / çizgisi
    RawImage arka;
    Image perde, cerceve, bant, tup;
    Color kelimeRenk1, kelimeRenk2;
    TextMeshProUGUI baslik, sinyalYazi, zamanKodu, kayitYazi, atlaYazi, kelime1, kelime2, takipYazi, mesafeYazi, kamAdYazi, kamCanliYazi, kamSaatYazi, fisilti;
    int fisiltiSayac = -1;
    readonly int[] hayaletSecim = { -1, -1, -1, -1, -1 };
    readonly TextMeshProUGUI[] baslikHayalet = new TextMeshProUGUI[2], k1Hayalet = new TextMeshProUGUI[2], k2Hayalet = new TextMeshProUGUI[2];
    readonly TextMeshProUGUI[] satirlar = new TextMeshProUGUI[5];
    readonly int[] satirSayac = { -1, -1, -1, -1, -1 };
    readonly bool[] satirImlec = new bool[5], satirKirmizi = new bool[5];
    readonly Image[] cubuklar = new Image[4], yirtiklar = new Image[4], takipBolme = new Image[24], kamKose = new Image[8];
    readonly Texture2D[] kamDokular = new Texture2D[3];
    // güvenlik kamerası klipleri: hazırlanır, sırası gelince oynar; açılmazsa resim
    readonly VideoPlayer[] kamVideo = new VideoPlayer[3];
    readonly RenderTexture[] kamRT = new RenderTexture[3];
    readonly bool[] kamVideoHata = new bool[3];
    int kamAcik = -1;
    readonly List<Material> parlamalar = new List<Material>();
    AudioSource ses, tikKaynagi, menuMuzik, ruzgar;
    AudioClip[] tikler;
    float menuSesi, ruzgarSesi;
    readonly List<float> atimlar = new List<float>(), bipler = new List<float>();

    bool basladi, gecis, menuyeGecildi, atlandi, navAcikti, baslikBozuk;
    float bas, gecisBas, gecenSure, grenSonra, cubukSonra, sarsinti, canliGenislik;
    Vector2 sonBoyut = -Vector2.one;
    float solX = -760f;
    Vector2 kelimeKonum1, kelimeKonum2;

    static Sprite kenarSprite, daire, bulut, golgeSprite, alarmSprite, perdeSprite, cerceveSprite, bantSprite, cizgiSprite;
    static Texture2D grenDokusu, taramaDokusu;

    static float Mesafe(float t) => TakipUzak * Mathf.Exp(-Mathf.Log(TakipUzak / TakipYakin) / (TKes - TTakip) * Mathf.Max(0f, t - TTakip));
    static float SatirY(int i) => 160f - i * 78f;

    void Kur(TMP_FontAsset f, Action b)
    {
        font = f;
        bitince = b;
        etkin = this;

        // atım ve bip çizelgeleri (ses dosyasıyla aynı formül)
        for (float ta = AtimBas; ta < TKes - 0.25f; ta += Mathf.Lerp(AtimAra0, AtimAra1, Mathf.Clamp01((ta - AtimBas) / (TKes - AtimBas)))) atimlar.Add(ta);
        for (float tb = TTakip; tb < TKes - 0.03f; tb += 0.09f + 0.81f * Mathf.Pow(Mesafe(tb) / TakipUzak, 1.1f)) bipler.Add(tb);

        tuval = gameObject.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.ScreenSpaceOverlay;
        tuval.sortingOrder = 5000;
        var olcek = gameObject.AddComponent<CanvasScaler>();
        olcek.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        olcek.referenceResolution = new Vector2(1920f, 1080f);
        olcek.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        kok = (RectTransform)transform;

        zemin = Resim(kok, "Zemin", Color.black, null);
        // yayının arkasında karanlık sokak (bulanık, renkli); güç kesilince söner
        arka = new GameObject("Arka", typeof(RectTransform)).AddComponent<RawImage>();
        arka.transform.SetParent(kok, false);
        Doldur(arka.rectTransform);
        arka.texture = Resources.Load<Texture2D>("Acilis/arka");
        arka.color = new Color(1f, 1f, 1f, 0f);
        arka.raycastTarget = false;
        arka.gameObject.SetActive(arka.texture != null);
        // yazıların okunması için soldan koyu perde
        perde = Resim(kok, "Perde", new Color(0f, 0f, 0f, 0f), PerdeSpritesi());
        KameraKur();
        // kırmızı nabız kenarlarda (eskisi ekranın yarısını kaplayıp ortada kara bir leke bırakıyordu)
        alarm = Resim(kok, "Alarm", new Color(0.85f, 0.05f, 0.03f, 0f), AlarmSpritesi());

        var mg = new GameObject("Metin", typeof(RectTransform));
        metin = (RectTransform)mg.transform;
        metin.SetParent(kok, false);
        Doldur(metin);
        metinGrubu = mg.AddComponent<CanvasGroup>();
        metinGrubu.blocksRaycasts = false;
        MetinKur();
        // karanlıkta, güç kesildikten sonra yazılan tek satır
        fisilti = Yazi(kok, "Fisilti", "", 30f, new Color(0.9f, 0.22f, 0.16f, 0.85f), TextAlignmentOptions.Center, 10f);
        fisilti.rectTransform.sizeDelta = new Vector2(1200f, 50f);
        Parlat(fisilti, new Color(1f, 0.15f, 0.08f, 0.55f), 0.35f, 0.75f);
        fisilti.gameObject.SetActive(false);

        var eg = new GameObject("Efekt", typeof(RectTransform));
        var er = (RectTransform)eg.transform;
        er.SetParent(kok, false);
        Doldur(er);
        efektGrubu = eg.AddComponent<CanvasGroup>();
        efektGrubu.blocksRaycasts = false;
        // önden geçen gölge (yazıların üstünde, vinyetin altında): gerçek sahnede çekilmiş silüet, yoksa yumuşak leke
        golge = Resim(er, "Golge", new Color(0f, 0f, 0f, 0f), null);
        golge.sprite = GolgeSpritesi();
        golge.rectTransform.anchorMin = golge.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        golge.rectTransform.sizeDelta = golge.sprite == bulut ? new Vector2(1500f, 1900f) : new Vector2(2300f, 1294f);
        kenar = Resim(er, "Kenar", new Color(0f, 0f, 0f, 0.95f), KenarSpritesi());
        for (int i = 0; i < yirtiklar.Length; i++) yirtiklar[i] = Resim(er, "Yirtik" + i, new Color(1f, 1f, 1f, 0f), null);
        tarama = new GameObject("Tarama", typeof(RectTransform)).AddComponent<RawImage>();
        tarama.transform.SetParent(er, false);
        Doldur(tarama.rectTransform);
        tarama.texture = TaramaDokusu();
        tarama.raycastTarget = false;
        gren = new GameObject("Gren", typeof(RectTransform)).AddComponent<RawImage>();
        gren.transform.SetParent(er, false);
        Doldur(gren.rectTransform);
        gren.texture = GrenDokusu();
        gren.color = new Color(1f, 1f, 1f, 0.03f);
        gren.raycastTarget = false;
        // tüp: yavaşça yukarı yuvarlanan parlak bant, yuvarlak köşeler, açılış / kapanış çizgisi
        bant = Resim(er, "Bant", new Color(1f, 0.97f, 0.92f, 0f), null);
        bant.sprite = BantSpritesi();
        bant.rectTransform.anchorMin = new Vector2(0f, 0.5f); bant.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        bant.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        bant.rectTransform.sizeDelta = new Vector2(0f, 300f);
        cerceve = Resim(er, "Cerceve", Color.black, null);
        cerceve.sprite = CerceveSpritesi();
        cerceve.type = Image.Type.Sliced;
        cerceve.pixelsPerUnitMultiplier = 0.42f;
        Doldur(cerceve.rectTransform);
        tup = Resim(er, "Tup", new Color(1f, 0.97f, 0.9f, 0f), null);
        tup.sprite = CizgiSpritesi();
        tup.rectTransform.anchorMin = tup.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        tup.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        tup.gameObject.SetActive(false);
        bayrak = Resim(er, "Bayrak", new Color(1f, 0.96f, 0.9f, 0f), null);

        // zemin tıklamayı yutsun (altındaki menü düğmeleri çalışmasın)
        zemin.raycastTarget = true;
        // hepsi UI katmanında (kamera maskesi UI'yi çizmeyen sahnede de görünsün)
        foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;

        // sesler
        var k = SesKutuphanesi.Al();
        ses = gameObject.AddComponent<AudioSource>();
        ses.playOnAwake = false;
        ses.spatialBlend = 0f;
        ses.clip = Resources.Load<AudioClip>("Acilis/acilis_ses");
        ses.volume = 0.9f;
        if (k != null) ses.outputAudioMixerGroup = k.muzikGrubu;
        tikKaynagi = gameObject.AddComponent<AudioSource>();
        tikKaynagi.playOnAwake = false;
        tikKaynagi.spatialBlend = 0f;
        if (k != null) tikKaynagi.outputAudioMixerGroup = k.efektGrubu;
        tikler = new[] { Resources.Load<AudioClip>("Acilis/tik_0"), Resources.Load<AudioClip>("Acilis/tik_1"), Resources.Load<AudioClip>("Acilis/tik_2") };

        // menü müziği giriş bitince baştan başlasın; menü rüzgârı da giriş boyunca sussun (güç kesilince her şey susmalı), müzikle birlikte geri gelir
        foreach (var a in FindObjectsOfType<AudioSource>(true))
        {
            if (a == ses || a == tikKaynagi || a.clip == null) continue;
            if (menuMuzik == null && a.clip.name == "menu_muzik") { menuMuzik = a; menuSesi = a.volume; a.Stop(); }
            else if (ruzgar == null && a.clip.name == "ruzgar_gece") { ruzgar = a; ruzgarSesi = a.volume; a.Stop(); }
        }
        Cursor.visible = false;
        // atlama tuşu (enter / boşluk) alttaki menü düğmesine gitmesin
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) { navAcikti = es.sendNavigationEvents; es.sendNavigationEvents = false; es.SetSelectedGameObject(null); }
        Yerlestir();
        Zaman(0f);
    }

    // ---------------- kurulum ----------------
    // güvenlik kamerası: görüntü (klip / resim) + köşe çerçevesi + kamera adı / CANLI / saat
    void KameraKur()
    {
        var kg = new GameObject("Kamera", typeof(RectTransform));
        kameraKok = (RectTransform)kg.transform;
        kameraKok.SetParent(kok, false);
        Doldur(kameraKok);
        kamResim = new GameObject("Goruntu", typeof(RectTransform)).AddComponent<RawImage>();
        kamResim.transform.SetParent(kameraKok, false);
        Doldur(kamResim.rectTransform);
        kamResim.raycastTarget = false;
        for (int i = 0; i < kamDokular.Length; i++)
        {
            kamDokular[i] = Resources.Load<Texture2D>("Acilis/" + KlipAdi[i]);
            string yol = Path.Combine(Application.streamingAssetsPath, "Acilis", KlipAdi[i] + ".mp4");
            // klipler önceden hazırlanır; dosya yoksa / açılamazsa o kesit resimle gösterilir
            if (!File.Exists(yol)) { kamVideoHata[i] = true; continue; }
            int ix = i;
            var rt = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            rt.Create();
            kamRT[i] = rt;
            var vp = gameObject.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = true;
            vp.skipOnDrop = true;
            vp.source = VideoSource.Url;
            vp.url = yol;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = rt;
            vp.aspectRatio = VideoAspectRatio.Stretch;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.errorReceived += (p, m) => { kamVideoHata[ix] = true; Debug.LogWarning("Acilis girisi kamera klibi acilamadi (" + KlipAdi[ix] + "): " + m); };
            vp.Prepare();
            kamVideo[i] = vp;
        }
        for (int i = 0; i < kamKose.Length; i++) kamKose[i] = Resim(kameraKok, "Kose" + i, new Color(0.92f, 1f, 0.94f, 0.8f), null);
        kamAdYazi = Yazi(kameraKok, "KameraAdi", "", 26f, new Color(0.9f, 1f, 0.92f, 0.95f), TextAlignmentOptions.TopLeft, 6f);
        kamCanliYazi = Yazi(kameraKok, "Canli", Dil.T("CANLI"), 26f, new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0.95f), TextAlignmentOptions.TopRight, 6f);
        kamNokta = Resim(kameraKok, "CanliNokta", Kirmizi, BasitDaire());
        kamSaatYazi = Yazi(kameraKok, "KameraSaati", "", 26f, new Color(0.9f, 1f, 0.92f, 0.95f), TextAlignmentOptions.BottomLeft, 5f);
        Parlat(kamAdYazi, new Color(0.3f, 1f, 0.5f, 0.45f), 0.2f, 0.6f);
        Parlat(kamSaatYazi, new Color(0.3f, 1f, 0.5f, 0.45f), 0.2f, 0.6f);
        canliGenislik = kamCanliYazi.GetPreferredValues(kamCanliYazi.text).x;
        kameraKok.gameObject.SetActive(false);
    }

    void MetinKur()
    {
        // kesilmeden önceki her şey (yayın yazıları, kayıt göstergesi, hareket algılayıcı) tek kökte; kesilince topluca kapanır
        var lg = new GameObject("Log", typeof(RectTransform));
        logKok = (RectTransform)lg.transform;
        logKok.SetParent(metin, false);
        Doldur(logKok);

        baslik = Yazi(logKok, "Baslik", Dil.T(BaslikMetni), 30f, new Color(Amber.r, Amber.g, Amber.b, 0f), TextAlignmentOptions.MidlineLeft, 14f);
        Parlat(baslik, new Color(1f, 0.6f, 0.1f, 0.5f), 0.3f, 0.8f);
        for (int i = 0; i < 2; i++)
            baslikHayalet[i] = Yazi(logKok, "BaslikHayalet" + i, Dil.T(BaslikMetni), 30f, i == 0 ? new Color(1f, 0.15f, 0.1f, 0f) : new Color(0.1f, 0.85f, 1f, 0f), TextAlignmentOptions.MidlineLeft, 14f);
        // hayaletler başlığın altında kalsın
        foreach (var h in baslikHayalet) h.transform.SetSiblingIndex(baslik.transform.GetSiblingIndex());
        cizgi = Resim(logKok, "Cizgi", new Color(Amber.r, Amber.g, Amber.b, 0.55f), null);

        for (int i = 0; i < satirlar.Length; i++)
        {
            satirlar[i] = Yazi(logKok, "Satir" + i, "", 36f, Color.white, TextAlignmentOptions.MidlineLeft, 4f);
            Parlat(satirlar[i], new Color(0.9f, 0.95f, 1f, 0.28f), 0.2f, 0.7f);
        }

        sinyalYazi = Yazi(logKok, "Sinyal", Dil.T("SİNYAL ZAYIF"), 22f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.BottomLeft, 6f);
        for (int i = 0; i < cubuklar.Length; i++) cubuklar[i] = Resim(logKok, "Cubuk" + i, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), null);
        zamanKodu = Yazi(logKok, "ZamanKodu", "", 26f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.TopRight, 5f);
        kayitYazi = Yazi(logKok, "Kayit", Dil.T("KAYIT"), 26f, new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0f), TextAlignmentOptions.TopLeft, 6f);
        Parlat(kayitYazi, new Color(1f, 0.2f, 0.1f, 0.5f), 0.25f, 0.7f);
        kayitNokta = Resim(logKok, "KayitNokta", new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, 0f), BasitDaire());
        atlaYazi = Yazi(logKok, "Atla", Dil.T("ATLAMAK İÇİN BİR TUŞA BASIN"), 20f, new Color(Soluk.r, Soluk.g, Soluk.b, 0f), TextAlignmentOptions.BottomRight, 5f);

        // hareket algılayıcı: kırmızı nokta + HAREKET ALGILANDI + mesafe, altında yaklaştıkça dolan 24 bölme
        var tg = new GameObject("Takip", typeof(RectTransform));
        takipKok = (RectTransform)tg.transform;
        takipKok.SetParent(logKok, false);
        takipKok.anchorMin = takipKok.anchorMax = new Vector2(0.5f, 0.5f);
        takipKok.pivot = new Vector2(0f, 0.5f);
        takipKok.sizeDelta = new Vector2(672f, 80f);
        var sol = new Vector2(0f, 0.5f);
        takipNokta = Resim(takipKok, "Nokta", Kirmizi, BasitDaire());
        Dizilis(takipNokta.rectTransform, sol, sol, new Vector2(0f, 20f), new Vector2(16f, 16f));
        takipYazi = Yazi(takipKok, "Etiket", Dil.T("HAREKET ALGILANDI"), 24f, Kirmizi, TextAlignmentOptions.MidlineLeft, 8f);
        Parlat(takipYazi, new Color(1f, 0.2f, 0.1f, 0.5f), 0.25f, 0.7f);
        Dizilis(takipYazi.rectTransform, sol, sol, new Vector2(28f, 20f), new Vector2(420f, 34f));
        mesafeYazi = Yazi(takipKok, "Mesafe", "", 24f, Celik, TextAlignmentOptions.MidlineRight, 6f);
        Dizilis(mesafeYazi.rectTransform, sol, new Vector2(1f, 0.5f), new Vector2(672f, 20f), new Vector2(300f, 34f));
        for (int i = 0; i < takipBolme.Length; i++)
        {
            takipBolme[i] = Resim(takipKok, "Bolme" + i, new Color(Soluk.r, Soluk.g, Soluk.b, 0.12f), null);
            Dizilis(takipBolme[i].rectTransform, sol, sol, new Vector2(i * 28f, -22f), new Vector2(22f, 12f));
        }
        takipKok.gameObject.SetActive(false);

        // oyunun adı iki dilde de çevrilmez (genişlikler aşağıda yazıdan ölçülüyor)
        kelime1 = Yazi(metin, "Kelime1", "PROTECT THE", 170f, new Color(Celik.r, Celik.g, Celik.b, 0f), TextAlignmentOptions.Center, 6f);
        kelime2 = Yazi(metin, "Kelime2", "ZONE.", 170f, new Color(0.88f, 0.1f, 0.07f, 0f), TextAlignmentOptions.Center, 6f);
        Parlat(kelime1, new Color(0.85f, 0.92f, 1f, 0.35f), 0.25f, 0.85f);
        Parlat(kelime2, new Color(1f, 0.12f, 0.05f, 0.7f), 0.4f, 0.9f);
        kelimeRenk1 = kelime1.color; kelimeRenk2 = kelime2.color;
        for (int i = 0; i < 2; i++)
        {
            Color c = i == 0 ? new Color(1f, 0.1f, 0.05f, 0f) : new Color(0.1f, 0.85f, 1f, 0f);
            k1Hayalet[i] = Yazi(metin, "K1Hayalet" + i, kelime1.text, 170f, c, TextAlignmentOptions.Center, 6f);
            k2Hayalet[i] = Yazi(metin, "K2Hayalet" + i, kelime2.text, 170f, c, TextAlignmentOptions.Center, 6f);
            k1Hayalet[i].transform.SetSiblingIndex(kelime1.transform.GetSiblingIndex());
            k2Hayalet[i].transform.SetSiblingIndex(kelime2.transform.GetSiblingIndex());
        }
        // iki kelime yan yana, ortalı; toplam 1400'ü geçerse (tuval Expand: her oranda en az 1920 geniş, sonda %7 büyür) ikisi birlikte küçülür
        float w1 = kelime1.GetPreferredValues(kelime1.text).x, w2 = kelime2.GetPreferredValues(kelime2.text).x, aralik = 46f;
        float top = w1 + aralik + w2;
        if (top > 1400f)
        {
            float k = 1400f / top;
            foreach (var y in new[] { kelime1, kelime2, k1Hayalet[0], k1Hayalet[1], k2Hayalet[0], k2Hayalet[1] }) y.fontSize *= k;
            w1 *= k; w2 *= k; aralik *= k; top = w1 + aralik + w2;
        }
        kelimeKonum1 = new Vector2(-top * 0.5f + w1 * 0.5f, 0f);
        kelimeKonum2 = new Vector2(top * 0.5f - w2 * 0.5f, 0f);
        kelime1.rectTransform.anchoredPosition = kelimeKonum1;
        kelime2.rectTransform.anchoredPosition = kelimeKonum2;
        kelime1.gameObject.SetActive(false); kelime2.gameObject.SetActive(false);
        foreach (var h in k1Hayalet) h.gameObject.SetActive(false);
        foreach (var h in k2Hayalet) h.gameObject.SetActive(false);
    }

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

    // fosfor parlaması: yazının altına yumuşak renkli ışıma (TMP alt katman); malzeme kopyası girişle birlikte yok olur
    void Parlat(TextMeshProUGUI t, Color renk, float genisleme, float yumusaklik)
    {
        if (t == null || t.fontSharedMaterial == null || !t.fontSharedMaterial.HasProperty("_UnderlayColor")) return;
        var m = t.fontMaterial;
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", renk);
        m.SetFloat("_UnderlayOffsetX", 0f);
        m.SetFloat("_UnderlayOffsetY", 0f);
        m.SetFloat("_UnderlayDilate", genisleme);
        m.SetFloat("_UnderlaySoftness", yumusaklik);
        parlamalar.Add(m);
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
        var solOrta = new Vector2(0f, 0.5f);
        Dizilis(baslik.rectTransform, orta, solOrta, new Vector2(solX, BaslikY), new Vector2(1200f, 46f));
        for (int i = 0; i < 2; i++) baslikHayalet[i].rectTransform.pivot = solOrta;
        Dizilis(cizgi.rectTransform, orta, solOrta, new Vector2(solX, CizgiY), new Vector2(genis, 2f));
        for (int i = 0; i < satirlar.Length; i++)
            Dizilis(satirlar[i].rectTransform, orta, solOrta, new Vector2(solX, SatirY(i)), new Vector2(1400f, 54f));
        takipKok.anchoredPosition = new Vector2(solX, TakipY);
        Dizilis(kayitNokta.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -56f), new Vector2(20f, 20f));
        Dizilis(kayitYazi.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -50f), new Vector2(300f, 36f));
        Dizilis(zamanKodu.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(500f, 36f));
        Dizilis(sinyalYazi.rectTransform, Vector2.zero, Vector2.zero, new Vector2(60f, 48f), new Vector2(360f, 30f));
        for (int i = 0; i < cubuklar.Length; i++)
            Dizilis(cubuklar[i].rectTransform, Vector2.zero, Vector2.zero, new Vector2(292f + i * 9f, 52f), new Vector2(5f, 6f + i * 4f));
        Dizilis(atlaYazi.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 44f), new Vector2(600f, 30f));

        // kamera çerçevesi: dört köşe, yazılar köşelerin içinde
        const float m = 70f, uz = 70f, kal = 3f;
        Vector2[] capalar = { new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(1f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            Vector2 c = capalar[i];
            Vector2 yon = new Vector2(c.x < 0.5f ? 1f : -1f, c.y < 0.5f ? 1f : -1f);
            Dizilis(kamKose[i * 2].rectTransform, c, c, new Vector2(m * yon.x, m * yon.y), new Vector2(uz, kal));
            Dizilis(kamKose[i * 2 + 1].rectTransform, c, c, new Vector2(m * yon.x, m * yon.y), new Vector2(kal, uz));
        }
        Dizilis(kamAdYazi.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(m + 24f, -m - 18f), new Vector2(900f, 36f));
        Dizilis(kamCanliYazi.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-m - 24f, -m - 18f), new Vector2(300f, 36f));
        Dizilis(kamNokta.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-m - 24f - canliGenislik - 14f, -m - 24f), new Vector2(18f, 18f));
        Dizilis(kamSaatYazi.rectTransform, Vector2.zero, Vector2.zero, new Vector2(m + 24f, m + 18f), new Vector2(900f, 36f));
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
        // 25.11: yerleşim yalnız boyut değişince (her karede sinyal çubuklarını sabit boya sıfırlıyor, çubuk oynaması görünmüyordu)
        if (kok.rect.size != sonBoyut) { sonBoyut = kok.rect.size; Yerlestir(); }
        if (gecis) { GecisGuncelle(); return; }
        if (!menuyeGecildi && gecenSure > 0.6f && Input.anyKeyDown) { Gec(true); return; }
        Zaman(gecenSure);
        if (gecenSure >= TMenu) Gec(false);
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    static string Saat(int sn) => (sn / 3600 % 24).ToString("00") + ":" + (sn / 60 % 60).ToString("00") + ":" + (sn % 60).ToString("00");

    void Zaman(float t)
    {
        // çıtırtı / bozulma yoğunluğu
        float cz = 0f;
        for (int k = 0; k < Cizirti.Length; k++)
            if (t >= Cizirti[k].x && t < Cizirti[k].x + Cizirti[k].y) cz = k == Cizirti.Length - 1 ? 1.5f : 1f;

        // güvenlik kamerası (yayın o an kameraya geçer)
        int kam = -1;
        float ku = 0f;
        bool kamGecis = false;
        for (int k = 0; k < Kameralar.Length; k++)
        {
            Vector4 K = Kameralar[k];
            if (t >= K.x && t < K.y) { kam = k; ku = (t - K.x) / (K.y - K.x); }
            if (Mathf.Abs(t - K.x) < 0.06f || Mathf.Abs(t - K.y) < 0.06f) kamGecis = true;
        }
        KameraGuncelle(t, kam, ku);

        bool once = t < TKes;
        bool yaziVar = once && kam < 0;
        bool kelimeler = t >= TKelime1 && t < TBoom + TCokme;
        metinGrubu.gameObject.SetActive(yaziVar || kelimeler);
        if (logKok.gameObject.activeSelf != once) logKok.gameObject.SetActive(once);

        // gerilim: kalp atışı nabzı, kamera yavaşça içeri iter, vinyet daralır
        float u = Yumusak((t - 2f) / (TKes - 2f));
        float nabiz = 0f;
        if (once)
            foreach (float b in atimlar)
            {
                if (t >= b) nabiz += Mathf.Exp(-(t - b) / 0.11f);
                if (t >= b + Dub) nabiz += 0.65f * Mathf.Exp(-(t - b - Dub) / 0.10f);
            }
        float yalniz = 0f;
        if (t >= TYalnizAtim) yalniz += Mathf.Exp(-(t - TYalnizAtim) / 0.13f);
        if (t >= TYalnizAtim + Dub) yalniz += 0.65f * Mathf.Exp(-(t - TYalnizAtim - Dub) / 0.12f);
        // 21:9'da içeri itiş köşe yazılarını (zaman kodu, ATLA) ekran kenarına itiyordu: geniş / uzun tuvalde itiş o oranda az (16:9'da aynı)
        float itis = Mathf.Min(1f, Mathf.Min(1920f / Mathf.Max(1f, kok.rect.width), 1080f / Mathf.Max(1f, kok.rect.height)));
        metin.localScale = Vector3.one * (once ? 1f + 0.045f * u * itis : 1f);
        kenar.rectTransform.localScale = Vector3.one * (once ? Mathf.Lerp(1.3f, 1f, u) : 1f);
        ArkaGuncelle(t, kam, once, cz, nabiz, u);

        // metin grubu: titreme + sarsıntı (sona doğru kalp atışında)
        float titre = Mathf.PerlinNoise(t * 31f, 1.7f) > 0.87f ? 0.45f : 0f;
        metinGrubu.alpha = Mathf.Clamp01(1f - titre - cz * Random.Range(0f, 0.65f));
        if (once) sarsinti = Mathf.Max(sarsinti, nabiz * 5f * Yumusak((t - 7f) / (TKes - 7f)));
        float sarsin = sarsinti > 0.01f ? sarsinti : 0f;
        sarsinti = Mathf.Max(0f, sarsinti - Time.deltaTime * 60f);
        metin.anchoredPosition = sarsin > 0f ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * sarsin : Vector2.zero;

        // güç kesilmeden hemen önce harfler bozulur
        float bozuk = once ? 0.3f * Yumusak((t - (TKes - 0.5f)) / 0.5f) : 0f;

        // başlık + çizgi
        float ba = Mathf.Clamp01((t - TBaslik) / 0.25f);
        if (once)
        {
            baslik.color = new Color(Amber.r, Amber.g, Amber.b, 0.92f * ba);
            if (bozuk > 0f) { baslik.text = Boz(Dil.T(BaslikMetni), bozuk); baslikBozuk = true; }
            else if (baslikBozuk) { baslik.text = Dil.T(BaslikMetni); baslikBozuk = false; }
            for (int i = 0; i < 2; i++)
            {
                var h = baslikHayalet[i];
                float o = (i == 0 ? -1f : 1f) * (3f + 9f * cz);
                h.rectTransform.anchoredPosition = new Vector2(solX + o, BaslikY);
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
        zamanKodu.text = Saat(3 * 3600 + 46 * 60 + 58 + Mathf.FloorToInt(t)) + ":" + Mathf.FloorToInt(Mathf.Repeat(t, 1f) * 24f).ToString("00");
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
            if (t < TSatir[i] || !once) continue;
            string tam = SatirOn + SatirZaman[i] + SatirAra + Dil.T(SatirMetin[i]);
            int n = Mathf.Min(tam.Length, Mathf.FloorToInt((t - TSatir[i]) * YazmaHizi) + 1);
            bool kirmizi = i == 3 && t >= TSonKirmizi;
            // imleç sadece son yazılan satırda; yazarken hep açık, bitince yanıp söner
            bool imlecBu = i == aktif && (imlec || n < tam.Length);
            // tuş sesi: yeni harf yazıldıkça
            if (n > satirSayac[i] && satirSayac[i] >= 0 && tam[n - 1] != ' ') Tik();
            // çıtırtıda satır bir an başka bir şey söyler
            int hs = cz > 0f && n > SatirOn.Length + SatirZaman[i].Length + SatirAra.Length + 2 && Random.value < 0.45f ? Random.Range(0, Hayaletler.Length) : -1;
            if (n != satirSayac[i] || imlecBu != satirImlec[i] || kirmizi != satirKirmizi[i] || bozuk > 0f || hs != hayaletSecim[i])
            {
                satirSayac[i] = n; satirImlec[i] = imlecBu; satirKirmizi[i] = kirmizi; hayaletSecim[i] = hs;
                satirlar[i].text = Satirla(tam, i, n, kirmizi, imlecBu, bozuk, hs >= 0 ? Dil.T(Hayaletler[hs]) : null);
            }
            // çıtırtıda satır yana kayar
            float kayma = cz > 0f && Random.value < 0.6f ? Random.Range(-1f, 1f) * 26f * cz : 0f;
            satirlar[i].rectTransform.anchoredPosition = new Vector2(solX + kayma, SatirY(i));
        }

        TakipGuncelle(t, once);
        GolgeGuncelle(t);
        FisiltiGuncelle(t);

        // kelimeler: ağır ağır ekrana yaklaşır, arada ışık gider gibi titrer
        KelimeGuncelle(kelime1, k1Hayalet, kelimeKonum1, t - TKelime1, t >= TKelime1 && t < TBoom + TCokme, 1.55f);
        KelimeGuncelle(kelime2, k2Hayalet, kelimeKonum2, t - TKelime2, t >= TKelime2 && t < TBoom + TCokme, 1.7f);
        if (kelimeler)
        {
            float bk = 1f + 0.07f * Yumusak((t - TKelime1) / (TBoom - TKelime1));
            if (t < TBoom)
            {
                metin.localScale = Vector3.one * bk;
                if (Mathf.PerlinNoise(t * 13f, 7.3f) > 0.78f) metinGrubu.alpha *= 0.35f;
            }
            else
            {
                // patlamada tüp kapanır: kelimeler akkor beyaza döner ve yatay bir çizgiye ezilir
                float c = Yumusak((t - TBoom) / TCokme);
                metin.localScale = new Vector3(bk * (1f + 0.06f * c), bk * Mathf.Lerp(1f, 0.012f, c * c), 1f);
                metinGrubu.alpha = 1f;
                kelime1.color = Color.Lerp(kelimeRenk1, Color.white, 0.4f + 0.6f * c);
                kelime2.color = Color.Lerp(kelimeRenk2, new Color(1f, 0.9f, 0.85f), 0.3f + 0.7f * c);
            }
        }
        TupGuncelle(t);
        if (t >= TKelime1 && t - Time.deltaTime < TKelime1) sarsinti = 26f;
        if (t >= TKelime2 && t - Time.deltaTime < TKelime2) sarsinti = 38f;
        if (t >= TKelime2 && t < TBoom) sarsinti = Mathf.Max(sarsinti, 1f + 6f * Mathf.Pow((t - TKelime2) / (TBoom - TKelime2), 2f));

        // final patlaması: tam ekran beyaz parlama doğrusal renk uzayında gri bir kare veriyordu; parlamayı artık tüpün çizgisi taşıyor
        bayrak.color = new Color(1f, 0.96f, 0.9f, 0f);

        // kırmızı alarm: kalp atışıyla; kesilmeden sonra karanlıkta tek atım
        float al;
        if (once) al = 0.04f + 0.16f * u + nabiz * (0.22f + 0.18f * u);
        else if (t < TKelime1) al = 0.4f * yalniz;
        else
        {
            al = 0.08f + 0.5f * Mathf.Exp(-(t - TKelime1) / 0.25f);
            if (t >= TKelime2) al += 0.5f * Mathf.Exp(-(t - TKelime2) / 0.25f) + 0.3f * Mathf.Pow(Mathf.Clamp01((t - TKelime2) / (TBoom - TKelime2)), 2f);
        }
        if (t >= TBoom) al = 0f;
        // kamera görüntüsü kırmızıya boyanmasın, kenarda hafif kalsın
        if (kam >= 0) al *= 0.25f;
        // doğrusal renk uzayında düşük saydamlık bile kalın kırmızı bir çerçeve veriyordu: karesel; sakinken hafif, kalp atışında çakar
        al = Mathf.Clamp01(al);
        alarm.color = new Color(0.85f, 0.05f, 0.03f, Mathf.Clamp01(al * al * 1.6f + al * 0.15f));

        // gren (kamera geçişinde kar), tarama çizgileri, yırtık şeritler
        // güç kesilince zifiri karanlık: gren de neredeyse söner
        float grenYogun = 0.032f + 0.06f * cz + (!once && t < TKelime1 && kam < 0 ? -0.02f : 0f) + (kam >= 0 ? 0.05f : 0f);
        if (kamGecis) grenYogun = Mathf.Max(grenYogun, 0.5f);
        gren.color = new Color(1f, 1f, 1f, grenYogun);
        if (t >= grenSonra)
        {
            grenSonra = t + 1f / 14f;
            gren.uvRect = new Rect(Random.value, Random.value, kok.rect.width / 230f * (Random.value < 0.5f ? 1f : -1f), kok.rect.height / 230f * (Random.value < 0.5f ? 1f : -1f));
        }
        tarama.uvRect = new Rect(0f, Mathf.Repeat(t * 0.03f, 1f), 1f, kok.rect.height / 4f);
        tarama.color = new Color(1f, 1f, 1f, (kam >= 0 ? 1f : 0.8f) + (kam >= 0 ? 0f : 0.2f * Mathf.PerlinNoise(t * 7f, 0.2f)));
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

    // yayının arkası: bulanık sokak yavaşça yaklaşır, çıtırtıda kırpışır, güç kesilince söner; perde yazıların altını karartır
    void ArkaGuncelle(float t, int kam, bool once, float cz, float nabiz, float u)
    {
        if (arka.texture != null)
        {
            bool acik = once && kam < 0 && t > TTupAcik * 0.6f;
            if (arka.gameObject.activeSelf != acik) arka.gameObject.SetActive(acik);
            if (acik)
            {
                float k = Mathf.Lerp(0.75f, 1.05f, u) * Yumusak((t - TTupAcik * 0.6f) / 0.9f) * (1f + 0.08f * nabiz);
                if (cz > 0f) k *= Random.Range(0.25f, 1.25f);
                // lamba gibi hafif kırpışma
                k *= 0.93f + 0.07f * Mathf.PerlinNoise(t * 6f, 2.1f);
                arka.color = new Color(k, k * 0.97f, k * 0.95f, 1f);
                arka.rectTransform.localScale = Vector3.one * (1.04f + 0.09f * Yumusak(t / TKes));
                arka.rectTransform.anchoredPosition = new Vector2((Mathf.PerlinNoise(t * 0.25f, 0.3f) - 0.5f) * 30f, (Mathf.PerlinNoise(0.7f, t * 0.2f) - 0.5f) * 14f);
            }
        }
        float pa = once && kam < 0 ? 0.62f * Yumusak((t - 0.4f) / 1f) : 0f;
        perde.color = new Color(0f, 0f, 0f, pa);
        // tüpün yuvarlanan bandı (yalnız güç varken)
        bool bv = once;
        if (bant.gameObject.activeSelf != bv) bant.gameObject.SetActive(bv);
        if (bv)
        {
            float h = kok.rect.height;
            bant.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Repeat(t * 105f, h + 600f) - h * 0.5f - 300f);
            bant.color = new Color(1f, 0.97f, 0.92f, kam >= 0 ? 0.035f : 0.022f);
        }
    }

    // tüp: açılışta ortada bir çizgi yanar, ekrana açılır; finalde kelimeler çizgiye ezilir, çizgi noktaya küçülüp söner
    void TupGuncelle(float t)
    {
        float w = kok.rect.width, h = kok.rect.height;
        float alfa = 0f; Vector2 boy = Vector2.zero;
        if (t < TTupAcik)
        {
            float s = t / TTupAcik;
            if (s < 0.3f) { float a = Yumusak(s / 0.3f); boy = new Vector2(Mathf.Lerp(40f, w * 1.05f, a), 5f); alfa = 0.3f + 0.6f * a; }
            else { float a = Yumusak((s - 0.3f) / 0.7f); boy = new Vector2(w * 1.05f, Mathf.Lerp(5f, h * 1.1f, a * a)); alfa = 0.9f * (1f - a); }
        }
        else if (t >= TBoom + TCokme * 0.6f && t < TBoom + 0.75f)
        {
            float s = t - (TBoom + TCokme * 0.6f);
            if (s < 0.2f) { float a = Yumusak(s / 0.2f); boy = new Vector2(Mathf.Lerp(Mathf.Min(w, 1800f), 14f, a), Mathf.Lerp(6f, 10f, a)); alfa = 0.95f; }
            else { float a = (s - 0.2f) / 0.35f; boy = new Vector2(14f, 10f) * (1f - 0.5f * a); alfa = 0.95f * (1f - Yumusak(a)); }
        }
        bool var = alfa > 0.005f;
        if (tup.gameObject.activeSelf != var) tup.gameObject.SetActive(var);
        if (!var) return;
        tup.rectTransform.sizeDelta = boy;
        tup.color = new Color(1f, 0.97f, 0.9f, alfa);
    }

    // güvenlik kamerası: klip oynar (hazır değilse resim), yavaş yakınlaşma, ara ara dikey kayma / yatay titreme, ışık oynaması
    void KameraGuncelle(float t, int kam, float ku)
    {
        bool acik = kam >= 0;
        if (kameraKok.gameObject.activeSelf != acik) kameraKok.gameObject.SetActive(acik);
        if (kam != kamAcik)
        {
            if (kamAcik >= 0 && kamVideo[kamAcik] != null) kamVideo[kamAcik].Stop();
            kamAcik = kam;
            // hazır olmasa da Play: kendisi hazırlar (yavaş diskte o kesit hep resimde kalıyordu); kare gelene kadar resim görünür
            if (kam >= 0 && kamVideo[kam] != null && !kamVideoHata[kam]) kamVideo[kam].Play();
        }
        if (!acik) return;
        Vector4 K = Kameralar[kam];
        var vp = kamVideo[kam];
        bool klip = vp != null && !kamVideoHata[kam] && vp.isPlaying && vp.frame >= 1;
        kamResim.texture = klip ? (Texture)kamRT[kam] : kamDokular[kam];
        float w = 0.94f - K.w * ku;
        float oran = kok.rect.width / Mathf.Max(1f, kok.rect.height), resimOrani = 16f / 9f;
        float uw = w, uh = w;
        if (oran < resimOrani) uw = w * oran / resimOrani; else uh = w * resimOrani / oran;
        float jx = Random.value < 0.12f ? Random.Range(-0.012f, 0.012f) : 0f;
        float jy = Random.value < 0.06f ? Random.Range(-0.025f, 0.025f) : 0f;
        kamResim.uvRect = new Rect(0.5f - uw * 0.5f + jx, 0.5f - uh * 0.5f + jy, uw, uh);
        float parlak = 0.82f + 0.18f * Mathf.PerlinNoise(t * 17f, 4.2f);
        kamResim.color = new Color(parlak, parlak, parlak, kam == 2 ? 0.92f : 1f);
        kamAdYazi.text = Dil.T(KameraAdi[kam]);
        kamSaatYazi.text = Dil.F("KAYIT  {0}", Saat(KameraSaati[kam] + Mathf.FloorToInt(t - K.x)));
        kamNokta.color = new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, Mathf.Repeat(t, 0.8f) < 0.5f ? 0.95f : 0.15f);
    }

    // hareket algılayıcı: her bipte nokta ve bölmeler parlar, yaklaştıkça bölmeler dolar ve kızarır
    void TakipGuncelle(float t, bool once)
    {
        bool acik = once && t >= TTakip;
        if (takipKok.gameObject.activeSelf != acik) takipKok.gameObject.SetActive(acik);
        if (!acik) return;
        float d = Mesafe(t);
        float gir = Mathf.Clamp01((t - TTakip) / 0.25f) * (t < TTakip + 0.3f && Mathf.Repeat(t * 11f, 1f) > 0.6f ? 0.3f : 1f);
        float bip = 0f;
        foreach (float b in bipler) if (t >= b) bip = Mathf.Exp(-(t - b) / 0.09f);
        takipNokta.color = new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, (0.25f + 0.75f * bip) * gir);
        takipYazi.color = new Color(Kirmizi.r, Kirmizi.g, Kirmizi.b, (0.65f + 0.35f * bip) * gir);
        mesafeYazi.text = Dil.F("MESAFE  {0} M", Mathf.CeilToInt(d));
        Color mr = d < 40f ? Kirmizi : Celik;
        mesafeYazi.color = new Color(mr.r, mr.g, mr.b, 0.92f * gir);
        int dolu = Mathf.Clamp(Mathf.RoundToInt(takipBolme.Length * (1f - (d - TakipYakin) / (TakipUzak - TakipYakin))), 1, takipBolme.Length);
        for (int i = 0; i < takipBolme.Length; i++)
        {
            bool on = i < dolu;
            Color c = on ? (i >= 16 ? Kirmizi : Amber) : Soluk;
            takipBolme[i].color = new Color(c.r, c.g, c.b, (on ? 0.55f + 0.45f * bip : 0.12f) * gir);
        }
    }

    // kameranın önünden bir şey geçer: koca karanlık bir silüet soldan sağa, ekran sarsılır
    void GolgeGuncelle(float t)
    {
        float s = (t - TGolge) / TGolgeSure;
        bool var = s >= 0f && s <= 1f;
        if (golge.gameObject.activeSelf != var) golge.gameObject.SetActive(var);
        if (!var) return;
        float w = kok.rect.width;
        bool siluet = golge.sprite != bulut;
        // tuval 1080'den uzunsa (4:3, 5:4) silüetin kesik kenarı görünmesin: boyuna göre büyür (16:9'da aynı)
        float k = siluet ? Mathf.Max(1f, (kok.rect.height + 120f) / 1294f) : 1f;
        if (siluet) golge.rectTransform.sizeDelta = new Vector2(2300f, 1294f) * k;
        golge.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.5f - (siluet ? 1300f * k : 800f), w * 0.5f + (siluet ? 1300f * k : 800f), s), siluet ? -40f + 30f * Mathf.Sin(s * 3.14f) : -60f + 40f * Mathf.Sin(s * 3.14f));
        golge.color = new Color(0.01f, 0f, 0f, (siluet ? 0.97f : 0.93f) * Mathf.Min(1f, Mathf.Sin(s * Mathf.PI) * 1.4f));
        sarsinti = Mathf.Max(sarsinti, 9f * Mathf.Sin(s * Mathf.PI));
    }

    // güç kesildikten sonra karanlıkta tek satır yazılır, yüz gelince kaybolur
    void FisiltiGuncelle(float t)
    {
        float yuz = Kameralar[2].x;
        bool var = t >= TFisilti && t < yuz;
        if (fisilti.gameObject.activeSelf != var) fisilti.gameObject.SetActive(var);
        if (!var) return;
        string fm = Dil.T(FisiltiMetni);
        int n = Mathf.Min(fm.Length, Mathf.FloorToInt((t - TFisilti) * 26f) + 1);
        if (n > fisiltiSayac && fisiltiSayac >= 0 && fm[n - 1] != ' ') Tik();
        if (n == fisiltiSayac) return;
        fisiltiSayac = n;
        fisilti.text = fm.Substring(0, n) + "<color=#FF2A1F>_</color>";
    }

    static string Boz(string s, float oran)
    {
        var c = s.ToCharArray();
        for (int k = 0; k < c.Length; k++)
            if (c[k] != ' ' && Random.value < oran) c[k] = BozukHarfler[Random.Range(0, BozukHarfler.Length)];
        return new string(c);
    }

    string Satirla(string tam, int i, int n, bool kirmizi, bool imlec, float bozuk, string hayalet = null)
    {
        string gor = tam.Substring(0, n);
        if (bozuk > 0f) gor = Boz(gor, bozuk);
        var sb = new StringBuilder();
        int a = SatirOn.Length, b = a + SatirZaman[i].Length + SatirAra.Length;
        Ekle(sb, gor, 0, Mathf.Min(n, a), "B0832A");
        Ekle(sb, gor, a, Mathf.Min(n, b), "8E9BA9");
        if (hayalet != null) sb.Append("<color=#FF2A1F>").Append(hayalet).Append("</color>");
        else Ekle(sb, gor, b, n, kirmizi ? "FF4033" : "EAF0F5");
        if (imlec) sb.Append("<color=#FFAF1F>_</color>");
        return sb.ToString();
    }

    static void Ekle(StringBuilder sb, string s, int bas, int son, string renk)
    {
        if (son <= bas) return;
        sb.Append("<color=#").Append(renk).Append('>').Append(s, bas, son - bas).Append("</color>");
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
        if (ruzgar != null)
        {
            ruzgar.volume = 0f;
            ruzgar.Play();
        }
        foreach (var vp in kamVideo) if (vp != null && vp.isPlaying) vp.Stop();
        if (atla)
        {
            // yarıda kesilen sesler hızla kısılır
            metinGrubu.gameObject.SetActive(false);
            kameraKok.gameObject.SetActive(false);
            fisilti.gameObject.SetActive(false);
            golge.gameObject.SetActive(false);
            arka.gameObject.SetActive(false);
            perde.color = new Color(0f, 0f, 0f, 0f);
            bant.gameObject.SetActive(false);
            tup.gameObject.SetActive(false);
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
        if (ruzgar != null) ruzgar.volume = ruzgarSesi * Yumusak(s / (atlandi ? 1.5f : 3.5f));
        // atlama tuşunun aynı karedeki gönderme olayı bitsin, sonra düğme gezinmesi geri gelsin
        if (s > 0.3f) NavGeriVer();
        if (u >= 1f)
        {
            // görüntü bitti; müziğin girişi ve patlamanın ses kuyruğu kendi sönümünde bitsin (atlanınca zaten kısıldı)
            tuval.enabled = false;
            bool muzikTamam = (menuMuzik == null && ruzgar == null) || s >= (atlandi ? 1.5f : 3.5f);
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
        foreach (var rt in kamRT) if (rt != null) { rt.Release(); Destroy(rt); }
        foreach (var m in parlamalar) if (m != null) Destroy(m);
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
                float a = Yumusak((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.95f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        kenarSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return kenarSprite;
    }

    // kırmızı nabız maskesi: köşeleri yuvarlak dikdörtgen gibi kenarlara yapışır, ortanın büyük kısmı temiz
    static Sprite AlarmSpritesi()
    {
        if (alarmSprite != null) return alarmSprite;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs((x + 0.5f) / n * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                float r = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dy, 4f), 0.25f);
                float a = Mathf.Pow(Yumusak((r - 0.62f) / 0.4f), 1.3f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        alarmSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return alarmSprite;
    }

    // yazı perdesi: solda koyu, sağa doğru açılır
    static Sprite PerdeSpritesi()
    {
        if (perdeSprite != null) return perdeSprite;
        const int n = 64;
        var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n];
        for (int x = 0; x < n; x++) px[x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt((1f - Yumusak(((x + 0.5f) / n - 0.25f) / 0.6f)) * 255f));
        tex.SetPixels32(px);
        tex.Apply(false, true);
        perdeSprite = Sprite.Create(tex, new Rect(0, 0, n, 1), new Vector2(0.5f, 0.5f), 100f);
        return perdeSprite;
    }

    // tüp çerçevesi: ortası saydam yuvarlak köşeli dikdörtgen, dışı siyah (dilimli; köşe yarıçapı ekrana göre sabit)
    static Sprite CerceveSpritesi()
    {
        if (cerceveSprite != null) return cerceveSprite;
        const int n = 64, yc = 30;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // köşe dairesinin merkezine uzaklık (yalnız köşe bölgesinde)
                float cx = Mathf.Clamp(x + 0.5f, yc, n - yc), cy = Mathf.Clamp(y + 0.5f, yc, n - yc);
                float d = new Vector2(x + 0.5f - cx, y + 0.5f - cy).magnitude;
                float a = Mathf.Clamp01((d - (yc - 3f)) / 2.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cerceveSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(yc, yc, yc, yc));
        return cerceveSprite;
    }

    // yuvarlanan bant: dikeyde yumuşak tepe
    static Sprite BantSpritesi()
    {
        if (bantSprite != null) return bantSprite;
        const int n = 64;
        var tex = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n];
        for (int y = 0; y < n; y++) { float v = (y + 0.5f) / n * 2f - 1f; px[y] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Exp(-v * v * 4f) * 255f)); }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        bantSprite = Sprite.Create(tex, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), 100f);
        return bantSprite;
    }

    // tüp çizgisi: ortası akkor, kenarları yumuşak ışıma
    static Sprite CizgiSpritesi()
    {
        if (cizgiSprite != null) return cizgiSprite;
        const int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(Mathf.Exp(-dy * dy * 9f) * (1f - Mathf.Pow(Mathf.Abs(dx), 6f)));
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cizgiSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return cizgiSprite;
    }

    // önden geçen silüet: Resources/Acilis/golge.png (alfa = gövde); yoksa yumuşak kenarlı koyu leke
    static Sprite GolgeSpritesi()
    {
        if (golgeSprite != null) return golgeSprite;
        var tx = Resources.Load<Texture2D>("Acilis/golge");
        if (tx != null)
        {
            golgeSprite = Sprite.Create(tx, new Rect(0, 0, tx.width, tx.height), new Vector2(0.5f, 0.5f), 100f);
            return golgeSprite;
        }
        return BulutSpritesi();
    }

    static Sprite BulutSpritesi()
    {
        if (bulut != null) return bulut;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = 1f - Yumusak((Mathf.Sqrt(dx * dx + dy * dy) - 0.25f) / 0.75f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        bulut = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return bulut;
    }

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
            byte b = (byte)Mathf.RoundToInt(Mathf.Pow((float)r.NextDouble(), 2.6f) * 255f);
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
