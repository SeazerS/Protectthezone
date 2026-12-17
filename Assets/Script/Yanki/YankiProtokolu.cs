using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// YANKI PROTOKOLÜ: her dalgada oyuncu kaydediliyor, bir sonraki dalgada o kayıt hologram olarak geri gelip savaşıyor
public class YankiProtokolu : MonoBehaviour
{
    public class Kare { public float t; public Vector3 konum; public float yaw, pitch; public int silah; }
    // verilen: o atışın zombilere gerçekten verdiği hasar (ıskalanan atış 0: yankı da ıskalar)
    // kafa: o atış kafaya geldi (yankının izi de kafaya gider)
    public class Atis { public float t; public Vector3 yon; public float hasar, menzil, verilen; public int sacma, silah, kare; public bool yakin, kafa; }
    public class Bomba { public float t; public Vector3 konum, hiz; }

    public class Kayit
    {
        public int dalga;
        public bool kayip;
        public readonly List<Kare> kareler = new List<Kare>();
        public readonly List<Atis> atislar = new List<Atis>();
        public readonly List<Bomba> bombalar = new List<Bomba>();
        public readonly List<float> sarjorlar = new List<float>();
        public float Sure => kareler.Count > 0 ? kareler[kareler.Count - 1].t : 0f;
        public int IsabetliAtis { get { int n = 0; foreach (var a in atislar) if (a.verilen > 0f) n++; return n; } }
    }

    // static: kaybedip sahne yeniden yüklenince kayıtlar gitmesin
    static readonly Dictionary<int, Kayit> kayitlar = new Dictionary<int, Kayit>();
    static Kayit kayipKayit;
    static string kayitSahnesi;

    // bu koşuda sahaya çıkan yankıların toplamı (bitiş paneli): TEKRAR OYNA'da sürer, yeni oyunda sıfırlanır
    public static int KosuYanki, KosuIsabet, KosuOldurme;
    public static float KosuRezonans;

    // yankı, isabet eden atışın hasarının bu kadarını vurur (zorluğa göre, Zorluk.cs)
    public static float HasarCarpani => Zorluk.Simdiki.yanki;
    // yankı bombası bu güce göre ölçekleniyor
    public const float TemelHasar = 0.35f;
    // yankının dibinde savaşınca (rezonans) yankı bu kadar güçlü vuruyor
    public const float RezonansMesafesi = 7f, RezonansCarpani = 1.5f;
    const float KayitAraligi = 1f / 15f;
    static readonly Color Mavi = new Color32(0x6F, 0xE3, 0xFF, 0xFF);

    GameManager gm;
    Kayit simdiki;
    float kayitBas, sonrakiKare;
    Transform oyuncu;
    Camera kam;
    readonly List<Yanki> yankilar = new List<Yanki>();

    RectTransform panel;
    Image kayitNokta;
    TextMeshProUGUI baslikYazi, durumYazi;
    readonly List<Satir> satirlar = new List<Satir>();
    // m*: son kurulan yazıların girdileri (17.12: yazılar her karede yeniden kuruluyordu)
    class Satir { public RectTransform kok, dolgu; public TextMeshProUGUI ad, sure; public Image zemin, dolguResim; public int mAd = int.MinValue, mSure = int.MinValue; public Dil.Kod mDil; }
    // ekrandaki yankı işareti: uzaktaysa / ekran dışındaysa nerede olduğu (rezonans için yanına gidilsin)
    RectTransform isaretAlani;
    readonly List<Isaret> isaretler = new List<Isaret>();
    class Isaret { public RectTransform kok, elmas; public Image elmasResim; public TextMeshProUGUI yazi; public int mMetre = int.MinValue; public Dil.Kod mDil; }
    int durumAnahtar = -1;

    // ikmal / haberleşme hattı zayıfladıkça yankılar da zayıflıyor (14.11: ortak çubuk değil B jeneratörü)
    public static float Guc()
    {
        return Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(SavunmaNoktasi.IkmalGucu));
    }

    // kayipKalsin: 1. dalgada kaybedip TEKRAR OYNA; o deneme kırmızı yankı olarak dönsün
    public static void Sifirla(bool kayipKalsin = false)
    {
        kayitlar.Clear();
        if (!kayipKalsin)
        {
            kayipKayit = null;
            kayitSahnesi = null;
        }
        KosuYanki = KosuIsabet = KosuOldurme = 0;
        KosuRezonans = 0f;
    }

    void Awake()
    {
        gm = GetComponent<GameManager>();
        string sahne = SceneManager.GetActiveScene().name;
        // başka haritaya geçildiyse eski kayıtların yolları bu haritaya uymaz
        if (kayitSahnesi != sahne) { Sifirla(); kayitSahnesi = sahne; }
        SilahTemel.AtesEdildi += AtesKaydet;
        SilahTemel.Vuruldu += IsabetKaydet;
        SilahTemel.SarjorBasladi += SarjorKaydet;
        BombaAtici.Atildi += BombaKaydet;
    }

    void OnDestroy()
    {
        SilahTemel.AtesEdildi -= AtesKaydet;
        SilahTemel.Vuruldu -= IsabetKaydet;
        SilahTemel.SarjorBasladi -= SarjorKaydet;
        BombaAtici.Atildi -= BombaKaydet;
    }

    // GameManager dalga yüklenince (molanın başında) çağırıyor: önceki kaydı kapatır, gelecek yankıyı seçer; dönen sayı sahaya
    // çıkacak yankı. Yankı ve yeni kayıt molada değil, ilk zombiyle (DalgaBaslat) başlar: mola kayıtta yer almaz, yankı dalgayla gelir
    Kayit bekleyen;
    int bekleyenDalga;

    public int DalgaBasladi(int dalga)
    {
        // silah hologramları: sahnenin ilk dalgasında silahlar daha dinlenirken
        Yanki.SablonHazirla(gm);
        // sahne içinde sıfırlandıysa (yeni oyun) kayıt bu haritanın: TEKRAR OYNA'da kayıp kayıt silinmesin
        if (kayitSahnesi == null) kayitSahnesi = SceneManager.GetActiveScene().name;
        if (simdiki != null && simdiki.dalga != dalga && simdiki.kareler.Count > 15)
        {
            kayitlar[simdiki.dalga] = simdiki;
            if (kayipKayit != null && kayipKayit.dalga == simdiki.dalga) kayipKayit = null;
        }
        foreach (var y in yankilar) if (y != null) y.Son();
        yankilar.Clear();
        simdiki = null;
        bekleyenDalga = dalga;
        // YALNIZ kuralı: ne kayıt ne yankı
        if (Zorluk.Simdiki.yankiKapali) { bekleyen = null; SonOzet = ""; SonYankiKayip = false; return 0; }

        // tek yankı: bir önceki dalga; 1. dalga tekrar oynanıyorsa kaybedilen deneme
        Kayit secilen = kayitlar.TryGetValue(dalga - 1, out var k) ? k
            : kayipKayit != null && kayipKayit.dalga == dalga ? kayipKayit : null;
        bekleyen = secilen;
        SonOzet = "";
        if (secilen != null)
        {
            // dalga kartındaki satır: hangi kayıt geldi, ne kadar sürüyor, kaç isabet
            string sure = Dil.F("{0} KAYIT", Sure(secilen.Sure));
            // tekil anahtarlar İngilizcede "1 HIT" / "1 GRENADE" için
            int isabet = secilen.IsabetliAtis, bomba = secilen.bombalar.Count;
            SonOzet = secilen.kayip
                ? Dil.F("KAYBETTİĞİN DENEME KIRMIZI YANKI OLARAK YANINDA  ·  {0}", sure)
                : Dil.F("ÖNCEKİ DALGADAKİ SEN YANINDA  ·  {0}", sure) + "  ·  " + (isabet == 1 ? Dil.T("1 İSABET") : Dil.F("{0} İSABET", isabet))
                  + (bomba > 0 ? "  ·  " + (bomba == 1 ? Dil.T("1 BOMBA") : Dil.F("{0} BOMBA", bomba)) : "");
        }
        SonYankiKayip = secilen != null && secilen.kayip;
        return secilen != null ? 1 : 0;
    }

    // mola bitti, ilk zombi geliyor: kayıt başlar, seçilen yankı sahaya çıkar
    public void DalgaBaslat()
    {
        if (Zorluk.Simdiki.yankiKapali) return;
        if (simdiki == null)
        {
            simdiki = new Kayit { dalga = bekleyenDalga };
            kayitBas = Time.time;
            sonrakiKare = 0f;
        }
        if (bekleyen != null)
        {
            yankilar.Add(Yanki.Olustur(bekleyen, gm));
            bekleyen = null;
        }
    }

    // sahada yankı var mı (test)
    public int YankiSayisi { get { int n = 0; foreach (var y in yankilar) if (y != null && y.Aktif) n++; return n; } }
    public bool KayitSuruyor => simdiki != null;

    // son dalga başında çıkan yankı kaybedilen denemenin mi (kırmızı)
    public bool SonYankiKayip { get; private set; }
    // son dalga başında çıkan kaydın özeti (dalga kartı)
    public string SonOzet { get; private set; } = "";

    static string Sure(float sn)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(sn));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    public void Kaybedildi()
    {
        if (simdiki != null && simdiki.kareler.Count > 15)
        {
            simdiki.kayip = true;
            kayipKayit = simdiki;
        }
        simdiki = null;
    }

    public void Bitti()
    {
        simdiki = null;
    }

    int SeciliSilah()
    {
        if (gm == null) return 0;
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            if (s != null && s.silahAktif) return i;
        }
        return 0;
    }

    void Update()
    {
        if (simdiki != null && !GameManager.isGamePaused)
        {
            if (oyuncu == null)
            {
                var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
                if (fpc != null) oyuncu = fpc.transform;
            }
            if (kam == null) kam = gm != null && gm.benimCam != null ? gm.benimCam : Camera.main;
            float t = Time.time - kayitBas;
            if (oyuncu != null && kam != null && t >= sonrakiKare)
            {
                sonrakiKare = t + KayitAraligi;
                Vector3 ileri = kam.transform.forward;
                simdiki.kareler.Add(new Kare
                {
                    t = t,
                    konum = oyuncu.position,
                    yaw = Mathf.Atan2(ileri.x, ileri.z) * Mathf.Rad2Deg,
                    pitch = Mathf.Asin(Mathf.Clamp(ileri.y, -1f, 1f)) * Mathf.Rad2Deg,
                    silah = SeciliSilah(),
                });
            }
        }
        PanelGuncelle();
    }

    void AtesKaydet(SilahTemel s)
    {
        if (simdiki == null || kam == null) return;
        int silah = -1;
        if (gm != null) for (int i = 0; i < gm.Weapons.Length; i++) if (gm.Weapons[i] == s.gameObject) silah = i;
        bool yakin = s is Balta;
        simdiki.atislar.Add(new Atis
        {
            t = Time.time - kayitBas,
            yon = kam.transform.forward,
            hasar = s.power,
            menzil = yakin ? 2.8f : Mathf.Max(30f, s.menzil),
            sacma = s is Pompalı p ? p.SonSacma : 1,
            silah = silah,
            kare = Time.frameCount,
            yakin = yakin,
        });
    }

    // isabet aynı karede, tetikten hemen sonra geliyor (saçmalar ve delip geçen mermi toplanır); balta savuruş boyunca
    void IsabetKaydet(SilahTemel s, Dusman d, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        if (simdiki == null || simdiki.atislar.Count == 0) return;
        Atis son = simdiki.atislar[simdiki.atislar.Count - 1];
        if (son.kare == Time.frameCount || (son.yakin && s is Balta && Time.time - kayitBas - son.t < 0.45f))
        {
            son.verilen += hasar;
            if (kafa && hasar > 0f) son.kafa = true;
        }
    }

    void SarjorKaydet(SilahTemel s)
    {
        if (simdiki != null) simdiki.sarjorlar.Add(Time.time - kayitBas);
    }

    void BombaKaydet(Vector3 konum, Vector3 hiz)
    {
        if (simdiki != null) simdiki.bombalar.Add(new Bomba { t = Time.time - kayitBas, konum = konum, hiz = hiz });
    }

    // sağ üstte yankı paneli: başlık, kayıt ışığı, rezonans, her yankının indirdiği zombi ve kalan süresi; ekranda yankı işareti
    void PanelGuncelle()
    {
        if (panel == null && !PanelKur()) return;

        bool kayit = simdiki != null;
        bool rezonans = false;
        int sayi = 0;
        foreach (var y in yankilar)
        {
            if (y == null || !y.Aktif) continue;
            if (y.Rezonans) rezonans = true;
            sayi++;
        }
        // duraklatma / bitiş panelinin üstüne çıkmasın
        bool gorunur = (kayit || sayi > 0) && !GameManager.isGamePaused;
        if (panel.gameObject.activeSelf != gorunur) panel.gameObject.SetActive(gorunur);
        if (!gorunur)
        {
            foreach (var i in isaretler) if (i.kok.gameObject.activeSelf) i.kok.gameObject.SetActive(false);
            return;
        }

        int da = (rezonans ? 1 : 0) | (kayit ? 2 : 0) | ((int)Dil.Aktif << 2);
        if (da != durumAnahtar)
        {
            durumAnahtar = da;
            string durum = (rezonans ? "<color=#BFF6FF>" + Dil.T("REZONANS") + "</color>   " : "") + (kayit ? "<color=#FF6A5A>" + Dil.T("KAYIT") + "</color>" : "");
            if (durumYazi.text != durum) durumYazi.text = durum;
        }
        kayitNokta.color = kayit ? new Color(1f, 0.25f, 0.22f, 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f))) : new Color(Mavi.r, Mavi.g, Mavi.b, 0.55f);

        if (kam == null) kam = gm != null && gm.benimCam != null ? gm.benimCam : Camera.main;
        int n = 0;
        foreach (var y in yankilar)
        {
            if (y == null || !y.Aktif) continue;
            if (n >= satirlar.Count) satirlar.Add(SatirKur(n));
            var s = satirlar[n];
            s.kok.gameObject.SetActive(true);
            Color c = y.Renk;
            int adA = (y.Kayip ? -1 : y.Dalga) * 4096 + y.Oldurme;
            if (adA != s.mAd || Dil.Aktif != s.mDil)
            {
                s.mAd = adA; s.mDil = Dil.Aktif;
                string ad = (y.Kayip ? Dil.T("KAYIP") : Dil.F("DALGA {0}", y.Dalga + 1)) + (y.Oldurme > 0 ? "  <size=85%><color=#BFF6FF>" + (y.Oldurme == 1 ? Dil.T("1 ZOMBİ") : Dil.F("{0} ZOMBİ", y.Oldurme)) + "</color></size>" : "");
                if (s.ad.text != ad) s.ad.text = ad;
            }
            s.ad.color = c;
            float kalan = y.KalanSure;
            int dk = Mathf.FloorToInt(kalan / 60f), sn = Mathf.FloorToInt(kalan % 60f);
            if (dk * 100 + sn != s.mSure)
            {
                s.mSure = dk * 100 + sn;
                string sure = dk + ":" + sn.ToString("00");
                if (s.sure.text != sure) s.sure.text = sure;
            }
            s.dolgu.sizeDelta = new Vector2(96f * y.KalanOran, s.dolgu.sizeDelta.y);
            s.dolguResim.color = y.Rezonans ? Color.Lerp(c, Color.white, 0.5f) : c;
            if (kam != null) IsaretGuncelle(n, y);
            n++;
        }
        for (int i = n; i < satirlar.Count; i++) satirlar[i].kok.gameObject.SetActive(false);
        for (int i = n; i < isaretler.Count; i++) if (isaretler[i].kok.gameObject.activeSelf) isaretler[i].kok.gameObject.SetActive(false);
    }

    // yankı uzaktaysa ya da ekran dışındaysa kenarda elmas + mesafe; dibindeyken hologramın kendisi yeter
    void IsaretGuncelle(int n, Yanki y)
    {
        if (n >= isaretler.Count) isaretler.Add(IsaretKur(n));
        var i = isaretler[n];
        Vector3 dunya = y.transform.position + Vector3.up * 2.4f;
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        bool arkada = ekran.z < 0f;
        var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiKam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(isaretAlani, ekran, uiKam, out Vector2 yerel);
        if (arkada) yerel = -yerel;
        Vector2 yari = isaretAlani.rect.size * 0.5f - new Vector2(70f, 70f);
        bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || Mathf.Abs(yerel.y) > yari.y;
        Vector2 yon = Vector2.down;
        if (disarida)
        {
            yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
            float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), yari.y / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
            yerel = yon * t;
        }
        float uzaklik = Vector3.Distance(kam.transform.position, y.transform.position);
        bool goster = disarida || uzaklik > 14f;
        if (i.kok.gameObject.activeSelf != goster) i.kok.gameObject.SetActive(goster);
        if (!goster) return;
        i.kok.anchoredPosition = yerel;
        Color c = Color.Lerp(y.Renk, Color.white, 0.25f);
        float a = disarida ? 0.95f : Mathf.Lerp(0.5f, 0.9f, Mathf.InverseLerp(14f, 40f, uzaklik));
        i.elmasResim.color = new Color(c.r, c.g, c.b, a);
        // ekran dışındaysa elmas o yöne uzayan ok
        i.elmas.localRotation = disarida ? Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f) : Quaternion.Euler(0f, 0f, 45f);
        i.elmas.sizeDelta = disarida ? new Vector2(11f, 22f) : new Vector2(12f, 12f);
        int metre = Mathf.RoundToInt(uzaklik) * 2 + (y.Kayip ? 1 : 0);
        if (metre != i.mMetre || Dil.Aktif != i.mDil)
        {
            i.mMetre = metre; i.mDil = Dil.Aktif;
            string metin = Dil.F(y.Kayip ? "KAYIP YANKI  {0} m" : "YANKI  {0} m", Mathf.RoundToInt(uzaklik));
            if (i.yazi.text != metin) i.yazi.text = metin;
        }
        i.yazi.color = new Color(0.92f, 0.94f, 0.96f, a);
        i.yazi.rectTransform.anchoredPosition = disarida ? -yon * 30f : new Vector2(0f, -22f);
    }

    bool PanelKur()
    {
        if (gm == null || gm.EnemyCounter == null) return false;
        durumAnahtar = -1;
        var canvas = gm.EnemyCounter.canvas.rootCanvas;
        isaretAlani = new GameObject("YankiIsaretleri", typeof(RectTransform)).GetComponent<RectTransform>();
        isaretAlani.gameObject.layer = canvas.gameObject.layer;
        isaretAlani.SetParent(canvas.transform, false);
        isaretAlani.anchorMin = Vector2.zero;
        isaretAlani.anchorMax = Vector2.one;
        isaretAlani.offsetMin = isaretAlani.offsetMax = Vector2.zero;

        panel = new GameObject("YankiPaneli", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.gameObject.layer = canvas.gameObject.layer;
        panel.SetParent(canvas.transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 1f);
        panel.anchoredPosition = new Vector2(-34f, -142f);
        panel.sizeDelta = new Vector2(300f, 26f);

        var gorsel = SavunmaGorselleri.Al();
        var nokta = Rt("Nokta", panel, new Vector2(1f, 1f), new Vector2(-6f, -12f), new Vector2(11f, 11f));
        kayitNokta = nokta.gameObject.AddComponent<Image>();
        kayitNokta.sprite = gorsel != null ? gorsel.rozet : null;
        kayitNokta.raycastTarget = false;
        baslikYazi = Yazi("Baslik", panel, new Vector2(1f, 1f), new Vector2(-20f, -12f), 13f, TextAlignmentOptions.MidlineRight);
        baslikYazi.text = Dil.T("YANKI PROTOKOLÜ");
        baslikYazi.color = Mavi;
        baslikYazi.characterSpacing = 6f;
        durumYazi = Yazi("Durum", panel, new Vector2(1f, 1f), new Vector2(-2f, -34f), 14f, TextAlignmentOptions.MidlineRight);
        return true;
    }

    Satir SatirKur(int i)
    {
        var s = new Satir();
        float y = -58f - i * 22f;
        s.kok = Rt("Yanki" + i, panel, new Vector2(1f, 1f), new Vector2(0f, y), new Vector2(300f, 20f));
        s.kok.pivot = new Vector2(1f, 0.5f);
        s.ad = Yazi("Ad", s.kok, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), 13f, TextAlignmentOptions.MidlineRight);
        var zemin = Rt("Zemin", s.kok, new Vector2(1f, 0.5f), new Vector2(-46f, 0f), new Vector2(96f, 5f));
        zemin.pivot = new Vector2(1f, 0.5f);
        s.zemin = zemin.gameObject.AddComponent<Image>();
        s.zemin.color = new Color(1f, 1f, 1f, 0.12f);
        s.zemin.raycastTarget = false;
        s.dolgu = Rt("Dolgu", zemin, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(96f, 5f));
        s.dolgu.pivot = new Vector2(0f, 0.5f);
        s.dolguResim = s.dolgu.gameObject.AddComponent<Image>();
        s.dolguResim.raycastTarget = false;
        s.sure = Yazi("Sure", s.kok, new Vector2(1f, 0.5f), new Vector2(-2f, 0f), 13f, TextAlignmentOptions.MidlineRight);
        return s;
    }

    Isaret IsaretKur(int n)
    {
        var i = new Isaret();
        i.kok = Rt("YankiIsareti" + n, isaretAlani, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        i.elmas = Rt("Elmas", i.kok, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
        i.elmas.localRotation = Quaternion.Euler(0f, 0f, 45f);
        i.elmasResim = i.elmas.gameObject.AddComponent<Image>();
        i.elmasResim.sprite = MenuBasligi.Beyaz();
        i.elmasResim.raycastTarget = false;
        var kenar = i.elmas.gameObject.AddComponent<Outline>();
        kenar.effectColor = new Color(0f, 0f, 0f, 0.6f);
        kenar.effectDistance = new Vector2(1f, -1f);
        i.yazi = Yazi("Yazi", i.kok, new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), 13f, TextAlignmentOptions.Center);
        i.yazi.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        i.yazi.rectTransform.sizeDelta = new Vector2(240f, 22f);
        i.kok.gameObject.SetActive(false);
        return i;
    }

    static RectTransform Rt(string ad, Transform ust, Vector2 capa, Vector2 konum, Vector2 boyut)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        return rt;
    }

    TextMeshProUGUI Yazi(string ad, Transform ust, Vector2 capa, Vector2 konum, float boyut, TextAlignmentOptions hiza)
    {
        var rt = Rt(ad, ust, capa, konum, new Vector2(220f, 22f));
        rt.pivot = new Vector2(1f, 0.5f);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = gm.EnemyCounter.font;
        t.fontSize = boyut;
        t.characterSpacing = 4f;
        t.alignment = hiza;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 200);
        return t;
    }
}
