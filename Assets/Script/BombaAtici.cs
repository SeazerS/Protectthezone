using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// T ile bomba (Ayarlar > TUŞLAR, Tuslar.Bomba): basılı tutunca nişan çizgisi çıkıyor, bırakınca atıyor.
// 24.11 akşam (kullanıcı: "bomba mekaniğini daha güzel hale getir ve sistemi düzenle"):
//  - PİŞİRME: pim çekilince fitil yanar, basılı tutuldukça süre yenir (nişangâhın altında fitil halkası + saniye, elde cızırtı);
//    geç bırakılan bomba düşer düşmez ya da HAVADA patlar (daha geniş, duvar arkasına da işler); son 0.45 sn'de el kendiliğinden atar
//  - KISA ATIŞ: sağ tık basılıyken yüksek yaylı kısa atış (ayak dibi, köşe arkası)
//  - YÖRÜNGE: ilk çarpmadan sonra sekme / kayma da çizilir (soluk), halka durduğu yerde; patlama alanı halkası fitilin biteceği noktada
//    (pişirdikçe yol boyunca geri gelir, havadaysa havada)
//  - hasar modeli varille ortak (Patlama.cs), sersem bossa x1.5
[DefaultExecutionOrder(100)]
public class BombaAtici : MonoBehaviour
{
    public static BombaAtici Instance { get; private set; }

    public static bool Mesgul => Instance != null && Instance.durum != Durum.Bos;
    // bomba elden çıkınca: bırakma noktası ve hız (yankı kaydı dinliyor)
    public static event System.Action<Vector3, Vector3> Atildi;

    [Header("Firlatma")]
    [Tooltip("Elden cikis hizi (m/s). Duz bakista ~16 m, 30 derece yukari bakista ~33 m uzaga duser.")]
    public float atisHizi = 17f;
    [Tooltip("Bakis yonune eklenen yukari aci (derece): duz bakarken de yay cizsin.")]
    public float yukariAci = 10f;
    [Tooltip("Oyuncunun yatay hizinin bombaya gecen payi (kosarken atinca daha uzaga gider).")]
    [Range(0f, 1f)] public float oyuncuHiziPayi = 0.8f;
    [Tooltip("Bombaya gecen oyuncu hizinin ust siniri (m/s) - sahnedeki kosu hizi cok yuksek.")]
    public float oyuncuHiziSiniri = 8f;
    [Tooltip("Havadaki takla hizi (derece/sn).")]
    public float taklaHizi = 720f;
    [Tooltip("Iki atis arasi en az bekleme (sn).")]
    public float atisArasi = 0.15f;

    [Header("Kisa atis (sag tik basiliyken)")]
    [Tooltip("Yuksek yayli kisa atis: ayak dibi, kose arkasi (m/s).")]
    public float kisaAtisHizi = 8f;
    public float kisaYukariAci = 32f;

    [Header("Fitil (pisirme)")]
    [Tooltip("Pim cekilince fitil yanar; T basili tutuldukca sure yenir. Gec birakilan bomba havada / duser dusmez patlar.")]
    public bool pisirme = true;
    [Tooltip("Fitilin bu kadar saniyesi kalinca el kendiliginden atar.")]
    public float otomatikAtis = 0.45f;

    [Header("Animasyon")]
    [Tooltip("Kol hareketinin hiz carpani (1 = BombaKollari cizelgesi, ~1 sn).")]
    public float animasyonHizi = 1.1f;
    public float silahInisSuresi = 0.16f;
    public float silahKalkisSuresi = 0.3f;
    [Tooltip("Silahin geri kalkmaya basladigi an (kol cizelgesinde, sn).")]
    public float silahKalkisAni = 0.8f;
    [Tooltip("Silah inerken kameranin yan ekseni etrafinda donus (derece) ve asagi kayma (metre).")]
    public float silahInisAcisi = 40f;
    public float silahInisMesafesi = 0.06f;

    [Header("Yorunge (T basili tutulurken)")]
    public bool yorungeGoster = true;
    public Color yorungeRengi = new Color(1f, 0.686f, 0.122f, 0.85f);
    [Tooltip("Simulasyon suresi (sn).")]
    public float yorungeSuresi = 3.2f;

    [Header("Patlama sarsintisi")]
    public float sarsintiGucu = 0.22f;
    [Tooltip("Bu mesafeden (metre) uzaktaki patlama kamerayi sarsmaz.")]
    public float sarsintiMenzili = 28f;
    public float sarsintiSuresi = 0.55f;

    enum Durum { Bos, Hazirlik, Kurulu, Atis }
    Durum durum = Durum.Bos;

    GameManager gm;
    Transform kamera, silahKoku, oyuncuKoku;
    // bütün silahları taşıyan kök (silah değiştirme animasyonu da bunu oynatıyor)
    public Transform SilahKoku => silahKoku;
    CharacterController oyuncu;
    Collider[] oyuncuCarpistiricilari = new Collider[0];
    BombaKollari kollar;
    Vector3 birakmaKonumu = new Vector3(0.15f, -0.05f, 0.5f);
    Quaternion birakmaDonusu = Quaternion.identity;
    float bombaOlcegi = 1f, bombaYaricapi = 0.05f, havaDirenci = 0.05f, patlamaAlani = 5f, olumAlani = 3.4f, havaCarpani = 1.15f;
    float fitilSuresi = 3f, yerDirenci = 2.5f, ilkCarpmadaKalan = 0.4f, sekmeMiktari = 0.25f, havaYuksekligi = 1.1f;
    float kolZamani, silahInis, kuruluSure, sonrakiAtis;
    bool birakildi, silahKalkiyor, kisa;
    // fitil: pim çekildiği an (Time.time); -1 yanmıyor
    float fitilBas = -1f;

    LineRenderer cizgi, hedefHalkasi, alanHalkasi;
    const int HalkaNokta = 48;
    readonly List<Vector3> yorungeNoktalari = new List<Vector3>(260);

    Cinemachine3rdPersonFollow kameraTakip;
    Vector3 kameraDinlenme;
    Coroutine sarsinti;
    // boss sarsıntısı da omzu buna döndürür (sahne başında, sarsıntısız alınan değer)
    public bool KameraDinlenmeVar => kameraTakip != null;
    public Vector3 KameraDinlenme => kameraDinlenme;

    // fitil halkası (nişangâhın altında) ve cızırtı
    RectTransform fitilKok;
    Image fitilHalka, fitilZemin;
    TextMeshProUGUI fitilYazi;
    AudioSource fitilSesi;
    static readonly Color FitilAmber = new Color(1f, 0.69f, 0.12f), FitilKirmizi = new Color(1f, 0.33f, 0.26f);

    // test / HUD
    public float FitilKalan => fitilBas < 0f ? -1f : Mathf.Max(0f, fitilSuresi - (Time.time - fitilBas));
    public bool KisaAtis => kisa;
    public bool Kurulu => durum == Durum.Kurulu;
    public Vector3 TahminiDusus { get; private set; }
    public Vector3 TahminiPatlama { get; private set; }
    public bool TahminiHavada { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (sarsinti != null && kameraTakip != null) kameraTakip.ShoulderOffset = kameraDinlenme;
    }

    void Start()
    {
        gm = GetComponent<GameManager>() != null ? GetComponent<GameManager>() : GameManager.Instance;
        if (gm == null || gm.benimCam == null) { enabled = false; return; }
        kamera = gm.benimCam.transform;

        var fps = FindObjectOfType<FirstPersonController>();
        oyuncu = fps != null ? fps.GetComponent<CharacterController>() : null;
        if (oyuncu != null)
        {
            oyuncuKoku = oyuncu.transform;
            oyuncuCarpistiricilari = oyuncuKoku.GetComponentsInChildren<Collider>(true);
        }

        // kamera -> SilahSalinim (bakış gecikmesi / yürüyüş) -> SilahKoku (bomba ve silah değiştirme hareketi) -> silahlar
        var salinim = new GameObject("SilahSalinim").transform;
        salinim.SetParent(kamera, false);
        salinim.gameObject.AddComponent<SilahSalinim>();
        silahKoku = new GameObject("SilahKoku").transform;
        silahKoku.SetParent(salinim, false);
        foreach (GameObject w in gm.Weapons)
            if (w != null && w.transform.parent == kamera) w.transform.SetParent(silahKoku, true);

        KollariKur();
        BombaBilgisi();
        CizgileriKur();

        var sanalKamera = FindObjectOfType<CinemachineVirtualCamera>();
        if (sanalKamera != null)
        {
            kameraTakip = sanalKamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
            if (kameraTakip != null) kameraDinlenme = kameraTakip.ShoulderOffset;
        }
    }

    void KollariKur()
    {
        var prefab = Resources.Load<GameObject>("BombaKollari");
        if (prefab == null)
        {
            Debug.LogWarning("BombaAtici: Resources/BombaKollari yok (Oyun > Bomba > Kollari kur): bomba animasyonsuz atilacak.");
            return;
        }
        Transform ornek = gm.Weapons.Where(w => w != null).Select(w => w.transform).FirstOrDefault(w => w.GetComponent<Pompalı>() != null);
        if (ornek == null) ornek = gm.Weapons[0].transform;

        var go = Instantiate(prefab, kamera, false);
        go.name = "BombaKollari";
        go.transform.localPosition = ornek.localPosition;
        go.transform.localRotation = ornek.localRotation;
        go.transform.localScale = ornek.localScale;
        kollar = go.GetComponent<BombaKollari>();
        kollar.Hazirla();
        kollar.BirakmaNoktasi(out birakmaKonumu, out birakmaDonusu);
        if (kollar.eldekiBomba != null) bombaOlcegi = kollar.eldekiBomba.lossyScale.x;
        go.SetActive(false);
    }

    void BombaBilgisi()
    {
        if (gm.Granate == null) return;
        if (kollar == null) bombaOlcegi = gm.Granate.transform.localScale.x;
        if (gm.Granate.TryGetComponent(out Granate g))
        {
            havaDirenci = g.havaDirenci;
            patlamaAlani = g.DisYaricap;
            olumAlani = g.OlumYaricapi;
            havaCarpani = g.havaCarpani;
            fitilSuresi = g.fitilSuresi;
            yerDirenci = g.linearDrag;
            ilkCarpmadaKalan = g.ilkCarpmadaKalan;
            sekmeMiktari = g.sekmeMiktari;
            havaYuksekligi = g.havaYuksekligi;
        }
        if (gm.Granate.TryGetComponent(out CapsuleCollider kapsul)) bombaYaricapi = kapsul.radius * bombaOlcegi;
        else if (gm.Granate.TryGetComponent(out SphereCollider kure)) bombaYaricapi = kure.radius * bombaOlcegi;
    }

    void Update()
    {
        if (gm == null || GameManager.isGamePaused) return;

        if (durum == Durum.Bos)
        {
            if (Input.GetKeyDown(Tuslar.Bomba) && Time.time >= sonrakiAtis && !SilahDegistirme.Suruyor && !JeneratorOnarim.Mesgul && !ZaferSahnesi.Aktif)
            {
                if (Kaynaklar.Al(Kaynaklar.Bomba) > 0) Baslat();
                else
                {
                    // bomba yok: eski uyari sesi (kese sesi istenmedi, 04.11 gece geri alindi; klip kutuphanede duruyor)
                    if (AudioManager.Ana != null) AudioManager.Ana.ErrorSound();
                }
            }
            return;
        }

        if (!Input.GetKey(Tuslar.Bomba) && !TestBasili) birakildi = true;
        float dt = Time.deltaTime;

        silahInis = silahKalkiyor
            ? Mathf.MoveTowards(silahInis, 0f, dt / Mathf.Max(0.01f, silahKalkisSuresi))
            : Mathf.MoveTowards(silahInis, 1f, dt / Mathf.Max(0.01f, silahInisSuresi));

        // kısa atış: kuruluyken sağ tık (bırakınca o atışla gider)
        if (durum == Durum.Hazirlik || durum == Durum.Kurulu) kisa = Input.GetKey(KeyCode.Mouse1) || TestKisa;
        // pişirme: fitil bitmeden el kendiliğinden atar
        if (pisirme && fitilBas >= 0f && !birakildi && FitilKalan <= otomatikAtis) birakildi = true;

        if (kollar == null)
        {
            if (!silahKalkiyor && silahInis >= 1f) { Birak(); silahKalkiyor = true; }
            if (silahKalkiyor && silahInis <= 0f) Bitir();
            return;
        }

        float onceki = kolZamani;
        float sinir = birakildi ? float.MaxValue : kollar.kurmaAni;
        kolZamani = Mathf.Min(kolZamani + dt * animasyonHizi, sinir);

        if (durum == Durum.Hazirlik && kolZamani >= kollar.kurmaAni)
        {
            durum = birakildi ? Durum.Atis : Durum.Kurulu;
            if (durum == Durum.Kurulu) Ipuclari();
        }
        if (durum == Durum.Kurulu)
        {
            kuruluSure += dt;
            if (birakildi) durum = Durum.Atis;
        }

        var kutuphane = SesKutuphanesi.Al();
        if (Gecti(onceki, kolZamani, kollar.pimAni))
        {
            if (kutuphane != null) SesCalar.Cal2B(kutuphane.bombaPim, 0.8f);
            if (pisirme) FitilYak();
        }
        if (Gecti(onceki, kolZamani, kollar.birakmaAni - 0.09f) && kutuphane != null) SesCalar.Cal2B(kutuphane.bombaFirlatma, 0.9f);
        if (Gecti(onceki, kolZamani, kollar.birakmaAni)) Birak();
        // silah geri kalkarken kurma sesi (23.11)
        if (Gecti(onceki, kolZamani, silahKalkisAni)) { silahKalkiyor = true; SilahDegistirme.SesKaldir(SilahTemel.Eldeki); }
        if (silahKalkiyor && silahInis <= 0f && kolZamani >= kollar.bitis) Bitir();
    }

    static bool Gecti(float once, float simdi, float an) => once < an && simdi >= an;

    // ilk oyunlarda: pişirme ve kısa atış ipuçları (ipucu şeridi sıraya alır)
    void Ipuclari()
    {
        string tus = Tuslar.Ad(Tuslar.Eylem.Bomba);
        if (pisirme) GeriBildirimHUD.IpucuGoster("BombaPisir", Dil.F("{0} BASILI", tus), Dil.T("fitil yanıyor: geç bırakırsan bomba düşer düşmez, daha da geç bırakırsan HAVADA patlar (geniş alan)"), 3, 6f);
        GeriBildirimHUD.IpucuGoster("BombaKisa", Dil.T("SAĞ TIK"), Dil.T("basılı tutup bırak: kısa, yüksek atış (ayak dibi, köşe arkası)"), 3, 6f);
    }

    void Baslat()
    {
        durum = Durum.Hazirlik;
        birakildi = false;
        silahKalkiyor = false;
        kisa = false;
        kuruluSure = 0f;
        kolZamani = -silahInisSuresi * 0.6f;
        if (kollar != null) kollar.BombaElde(true);
        else if (pisirme) FitilYak();
        SilahDegistirme.SesIndir();
    }

    void Bitir()
    {
        durum = Durum.Bos;
        silahInis = 0f;
        silahKoku.localPosition = Vector3.zero;
        silahKoku.localRotation = Quaternion.identity;
        if (kollar != null) kollar.gameObject.SetActive(false);
        YorungeGizle();
        FitilSondur();
        sonrakiAtis = Time.time + atisArasi;
    }

    Vector3 AtisHizi()
    {
        float aci = kisa ? kisaYukariAci : yukariAci, hiz = kisa ? kisaAtisHizi : atisHizi;
        Vector3 yon = Quaternion.AngleAxis(-aci, kamera.right) * kamera.forward;
        Vector3 v = yon * hiz;
        if (oyuncu != null)
        {
            Vector3 o = oyuncu.velocity;
            o.y = 0f;
            v += Vector3.ClampMagnitude(o, oyuncuHiziSiniri) * (kisa ? oyuncuHiziPayi * 0.5f : oyuncuHiziPayi);
        }
        return v;
    }

    bool Oyuncunun(Collider c) => oyuncuKoku != null && c.transform.IsChildOf(oyuncuKoku);

    void Birak()
    {
        if (gm.Granate == null) return;
        Vector3 konum = kamera.TransformPoint(birakmaKonumu);
        Quaternion donus = kamera.rotation * birakmaDonusu;

        Vector3 bas = kamera.position, fark = konum - bas;
        if (Physics.SphereCast(bas, bombaYaricapi, fark.normalized, out RaycastHit engel, fark.magnitude, ~0, QueryTriggerInteraction.Ignore)
            && !Oyuncunun(engel.collider))
        {
            konum = bas + fark.normalized * Mathf.Max(0f, engel.distance - 0.01f);
        }

        GameObject obje = Instantiate(gm.Granate, konum, donus);
        obje.transform.localScale = Vector3.one * bombaOlcegi;
        if (kollar != null && kollar.pimsizMesh != null && obje.TryGetComponent(out MeshFilter mf)) mf.sharedMesh = kollar.pimsizMesh;
        Vector3 takla = kamera.right * (taklaHizi * Mathf.Deg2Rad) + Random.insideUnitSphere * 2f;
        Vector3 hiz = AtisHizi();
        // elde yanan fitilin kalanı bombaya geçer (pişirme kapalıysa prefabın süresi)
        float kalan = pisirme && fitilBas >= 0f ? Mathf.Max(0.02f, FitilKalan) : -1f;
        Atildi?.Invoke(konum, hiz);
        if (obje.TryGetComponent(out Granate bomba)) bomba.Firlat(hiz, takla, oyuncuCarpistiricilari, kalan);
        else if (obje.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.velocity = hiz;
        }

        if (kollar != null) kollar.BombaElde(false);
        FitilSondur();
        Kaynaklar.Ayarla(Kaynaklar.Bomba, Mathf.Max(0, Kaynaklar.Al(Kaynaklar.Bomba) - 1));
        gm.GranadeCounter.text = Kaynaklar.Al(Kaynaklar.Bomba).ToString();
    }

    void LateUpdate()
    {
        if (durum == Durum.Bos || kamera == null) return;

        float e = silahInis * silahInis * (3f - 2f * silahInis);
        silahKoku.localRotation = Quaternion.Euler(silahInisAcisi * e, 0f, -8f * e);
        silahKoku.localPosition = new Vector3(0f, -silahInisMesafesi * e, 0f);

        if (kollar != null)
        {
            bool gorunur = kolZamani >= 0f && kolZamani < kollar.bitis;
            if (kollar.gameObject.activeSelf != gorunur) kollar.gameObject.SetActive(gorunur);
            if (gorunur)
            {
                kollar.Uygula(kolZamani);
                if (durum == Durum.Kurulu)
                {
                    float g = Mathf.Clamp01(kuruluSure / 0.4f);
                    // fitil bitmeye yakın el titrer
                    float gerilim = fitilBas >= 0f ? Mathf.Clamp01(1f - FitilKalan / 1.2f) : 0f;
                    kollar.transform.localPosition += g * new Vector3(Mathf.Sin(kuruluSure * 1.3f) * 0.002f, Mathf.Sin(kuruluSure * 2.1f) * 0.003f, 0f)
                                                      + gerilim * new Vector3(Mathf.Sin(kuruluSure * 31f) * 0.0025f, Mathf.Sin(kuruluSure * 37f) * 0.002f, 0f);
                }
            }
        }

        // duraklatma panelinin arkasında nişan yayı kalmasın
        if (yorungeGoster && durum == Durum.Kurulu && !GameManager.isGamePaused) YorungeCiz();
        else YorungeGizle();
        FitilGuncelle();
    }

    // ---------------------------------------------------------------- fitil
    void FitilYak()
    {
        fitilBas = Time.time;
        if (fitilSesi == null)
        {
            fitilSesi = gameObject.AddComponent<AudioSource>();
            fitilSesi.playOnAwake = false;
            fitilSesi.loop = true;
            fitilSesi.spatialBlend = 0f;
            var ayar = EtkilesimAyarlari.Al();
            fitilSesi.clip = ayar != null ? ayar.tislama : null;
            // efekt ayarına bağlı değildi (ses kaydırıcısı kısmıyordu), yankısız
            var kut = SesKutuphanesi.Al();
            if (kut != null) fitilSesi.outputAudioMixerGroup = kut.efektGrubu;
            fitilSesi.bypassReverbZones = true;
        }
        if (fitilSesi.clip != null) { fitilSesi.volume = 0.22f; fitilSesi.pitch = 1.15f; fitilSesi.Play(); }
    }

    void FitilSondur()
    {
        fitilBas = -1f;
        if (fitilSesi != null && fitilSesi.isPlaying) fitilSesi.Stop();
        if (fitilKok != null && fitilKok.gameObject.activeSelf) fitilKok.gameObject.SetActive(false);
    }

    // nişangâhın altında: azalan halka + saniye; son saniyede kızıl, nabız
    void FitilGuncelle()
    {
        bool acik = pisirme && fitilBas >= 0f && durum != Durum.Bos && !GameManager.isGamePaused;
        if (!acik) { if (fitilKok != null && fitilKok.gameObject.activeSelf) fitilKok.gameObject.SetActive(false); return; }
        if (fitilKok == null && !FitilHalkasiKur()) return;
        if (!fitilKok.gameObject.activeSelf) fitilKok.gameObject.SetActive(true);
        float kalan = FitilKalan, oran = Mathf.Clamp01(kalan / Mathf.Max(0.1f, fitilSuresi));
        fitilHalka.fillAmount = oran;
        bool son = kalan <= 1.0f;
        Color c = son ? FitilKirmizi : FitilAmber;
        float nabiz = son ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f) : 0f;
        fitilHalka.color = Color.Lerp(c, Color.white, 0.35f * nabiz);
        fitilYazi.color = fitilHalka.color;
        fitilYazi.text = kalan.ToString("0.0");
        float olcek = 1f + 0.12f * nabiz;
        fitilKok.localScale = new Vector3(olcek, olcek, 1f);
        if (fitilSesi != null && fitilSesi.isPlaying) fitilSesi.pitch = 1.15f + 0.35f * (1f - oran);
    }

    bool FitilHalkasiKur()
    {
        var ust = GameObject.Find("GeriBildirimDuyuru");
        if (ust == null) return false;
        fitilKok = new GameObject("BombaFitili", typeof(RectTransform)).GetComponent<RectTransform>();
        fitilKok.gameObject.layer = ust.layer;
        fitilKok.SetParent(ust.transform, false);
        fitilKok.anchorMin = fitilKok.anchorMax = new Vector2(0.5f, 0.5f);
        fitilKok.anchoredPosition = new Vector2(0f, -54f);
        fitilKok.sizeDelta = new Vector2(44f, 44f);
        Sprite halka = HalkaSprite();
        fitilZemin = Halka("Zemin", halka, new Color(1f, 1f, 1f, 0.22f));
        fitilHalka = Halka("Dolgu", halka, FitilAmber);
        fitilHalka.type = Image.Type.Filled;
        fitilHalka.fillMethod = Image.FillMethod.Radial360;
        fitilHalka.fillOrigin = (int)Image.Origin360.Top;
        fitilHalka.fillClockwise = false;
        var y = new GameObject("Saniye", typeof(RectTransform)).GetComponent<RectTransform>();
        y.gameObject.layer = ust.layer;
        y.SetParent(fitilKok, false);
        y.anchorMin = y.anchorMax = new Vector2(0.5f, 0.5f);
        y.anchoredPosition = new Vector2(38f, 0f);
        y.sizeDelta = new Vector2(60f, 24f);
        fitilYazi = y.gameObject.AddComponent<TextMeshProUGUI>();
        if (gm.EnemyCounter != null) fitilYazi.font = gm.EnemyCounter.font;
        fitilYazi.fontSize = 17f;
        fitilYazi.fontStyle = FontStyles.Bold;
        fitilYazi.alignment = TextAlignmentOptions.MidlineLeft;
        fitilYazi.raycastTarget = false;
        fitilYazi.outlineWidth = 0.2f;
        fitilYazi.outlineColor = new Color32(0, 0, 0, 200);
        return true;
    }

    Image Halka(string ad, Sprite s, Color c)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = fitilKok.gameObject.layer;
        rt.SetParent(fitilKok, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        return im;
    }

    static Sprite halkaSprite;
    static Sprite HalkaSprite()
    {
        if (halkaSprite != null) return halkaSprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float m = n * 0.5f, r = n * 0.44f, kalin = n * 0.075f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(m, m)) - r);
                float a = Mathf.Clamp01(kalin - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        halkaSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        halkaSprite.name = "FitilHalkasi";
        return halkaSprite;
    }

    // ---------------------------------------------------------------- yörünge
    void CizgileriKur()
    {
        Material malzeme = kollar != null && kollar.yorungeMalzemesi != null ? kollar.yorungeMalzemesi : new Material(Shader.Find("Sprites/Default"));
        cizgi = Cizgi("BombaYorungesi", malzeme, 0.03f, false);
        cizgi.positionCount = 0;
        GradyanKur(1f);

        hedefHalkasi = Cizgi("BombaHedefi", malzeme, 0.05f, true);
        hedefHalkasi.startColor = hedefHalkasi.endColor = yorungeRengi;
        alanHalkasi = Cizgi("BombaAlani", malzeme, 0.07f, true);
        Color alan = yorungeRengi;
        alan.a *= 0.45f;
        alanHalkasi.startColor = alanHalkasi.endColor = alan;
        YorungeGizle();
    }

    // ilk çarpmadan sonrası soluk (sekme / kayma tahmini)
    float sonGradyanPayi = -1f;

    void GradyanKur(float carpmaPayi)
    {
        float p = Mathf.Clamp(carpmaPayi, 0.02f, 0.98f);
        // 25.11: çarpma payı değişmediyse yeni gradyan kurulmaz (nişan alırken her karede ayrılıyordu)
        if (Mathf.Abs(p - sonGradyanPayi) < 0.005f) return;
        sonGradyanPayi = p;
        var renk = new Gradient();
        float a = yorungeRengi.a;
        renk.SetKeys(new[] { new GradientColorKey(yorungeRengi, 0f), new GradientColorKey(yorungeRengi, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(a, 0.08f), new GradientAlphaKey(a * 0.8f, p - 0.01f), new GradientAlphaKey(a * 0.3f, p + 0.01f), new GradientAlphaKey(a * 0.12f, 1f) });
        cizgi.colorGradient = renk;
    }

    LineRenderer Cizgi(string ad, Material malzeme, float kalinlik, bool halka)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = malzeme;
        lr.useWorldSpace = true;
        lr.widthMultiplier = kalinlik;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.loop = halka;
        lr.positionCount = halka ? HalkaNokta : 0;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    void YorungeGizle()
    {
        if (cizgi == null) return;
        cizgi.enabled = false;
        hedefHalkasi.enabled = false;
        alanHalkasi.enabled = false;
    }

    // bombanın gideceği yol, fizikteki hesapla aynı; ilk çarpmadan sonra sekme / kayma tahmini (soluk), küçük halka durduğu yerde,
    // büyük halka (patlama alanı) fitilin biteceği noktada: pişirdikçe yol boyunca geri gelir, havadaysa havada
    void YorungeCiz()
    {
        Vector3 p = kamera.TransformPoint(birakmaKonumu), v = AtisHizi();
        const float dt = 0.025f;
        int adim = Mathf.Min(256, Mathf.CeilToInt(yorungeSuresi / dt));
        // şimdi bırakılsa: kolun kurulu pozdan elden çıkışa kadar geçen süre fitilden yenir
        float birakmaGecikmesi = kollar != null ? Mathf.Max(0f, (kollar.birakmaAni - kollar.kurmaAni) / Mathf.Max(0.01f, animasyonHizi)) : 0f;
        float fitil = pisirme && FitilKalan >= 0f ? Mathf.Max(0.02f, FitilKalan - birakmaGecikmesi) : -1f;
        yorungeNoktalari.Clear();
        yorungeNoktalari.Add(p);
        bool vurdu = false, yerde = false, patlamaBulundu = false;
        int carpmaIndeksi = -1, sekme = 0;
        float t = 0f;
        Vector3 patlama = p, dusus = p;
        for (int i = 0; i < adim; i++)
        {
            v += Physics.gravity * dt;
            v *= 1f / (1f + (yerde ? yerDirenci : havaDirenci) * dt);
            Vector3 d = v * dt;
            if (d.sqrMagnitude > 1e-8f && Physics.SphereCast(p, bombaYaricapi, d.normalized, out RaycastHit vurus, d.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !Oyuncunun(vurus.collider))
            {
                p += d.normalized * vurus.distance;
                yorungeNoktalari.Add(p);
                if (!vurdu) { vurdu = true; carpmaIndeksi = yorungeNoktalari.Count - 1; dusus = p; }
                // sekme: normal bileşeni küçülür, ilk çarpmada hız düşer (Granate.ilkCarpmadaKalan), sonra yer direnci
                Vector3 n = vurus.normal;
                float vn = Vector3.Dot(v, n);
                v = (v - n * vn) * (sekme == 0 ? ilkCarpmadaKalan : 0.85f) - n * vn * sekmeMiktari * (sekme == 0 ? ilkCarpmadaKalan : 0.85f);
                yerde = true;
                sekme++;
                if (v.magnitude < 0.35f || sekme > 5) { t += dt; if (!patlamaBulundu && fitil >= 0f) { patlama = p; patlamaBulundu = true; } break; }
            }
            else
            {
                p += d;
                yorungeNoktalari.Add(p);
            }
            t += dt;
            if (!patlamaBulundu && fitil >= 0f && t >= fitil) { patlama = p; patlamaBulundu = true; }
            if (yerde && v.magnitude < 0.25f) break;
        }
        int n2 = yorungeNoktalari.Count;
        cizgi.positionCount = n2;
        for (int i = 0; i < n2; i++) cizgi.SetPosition(i, yorungeNoktalari[i]);
        GradyanKur(vurdu && carpmaIndeksi > 0 ? carpmaIndeksi / (float)Mathf.Max(1, n2 - 1) : 1f);
        cizgi.enabled = true;

        Vector3 son = yorungeNoktalari[n2 - 1];
        if (!vurdu) dusus = son;
        if (!patlamaBulundu) patlama = son;
        bool havada = patlamaBulundu && Patlama.Havada(patlama, havaYuksekligi);
        TahminiDusus = dusus; TahminiPatlama = patlama; TahminiHavada = havada;

        hedefHalkasi.enabled = vurdu;
        alanHalkasi.enabled = vurdu || patlamaBulundu;
        if (vurdu)
        {
            // küçük halka: durduğu yer (zemine oturur)
            Vector3 zn = Vector3.up;
            if (Physics.Raycast(son + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 2f, ~0, QueryTriggerInteraction.Ignore)) { zn = h.normal; son = h.point; }
            HalkaCiz(hedefHalkasi, son, zn, 0.3f, false);
        }
        if (alanHalkasi.enabled)
        {
            // büyük halka: patlama alanı; havadaysa havada yatay (yakından koca elips görünmesin diye ölüm yarıçapı), yerdeyse zemine oturur
            float yaricap = havada ? olumAlani * havaCarpani : patlamaAlani;
            Vector3 merkez = patlama, normal = Vector3.up;
            if (!havada && Physics.Raycast(patlama + Vector3.up * 0.5f, Vector3.down, out RaycastHit hz, 2f, ~0, QueryTriggerInteraction.Ignore)) { merkez = hz.point; normal = hz.normal; }
            HalkaCiz(alanHalkasi, merkez, normal, yaricap, !havada);
            Color alan = havada ? FitilKirmizi : yorungeRengi;
            alan.a = yorungeRengi.a * (havada ? 0.4f : 0.45f);
            alanHalkasi.startColor = alanHalkasi.endColor = alan;
            alanHalkasi.widthMultiplier = havada ? 0.045f : 0.07f;
        }
    }

    static void HalkaCiz(LineRenderer lr, Vector3 merkez, Vector3 normal, float yaricap, bool zemineOturt)
    {
        Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.forward).normalized;
        Vector3 w = Vector3.Cross(normal, u);
        for (int i = 0; i < HalkaNokta; i++)
        {
            float a = i * Mathf.PI * 2f / HalkaNokta;
            Vector3 p = merkez + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * yaricap;
            if (zemineOturt && Physics.Raycast(p + normal * 1.5f, -normal, out RaycastHit h, 3f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
            lr.SetPosition(i, p + normal * 0.04f);
        }
    }

    // ---------------------------------------------------------------- sarsıntı
    // yakındaki patlamada kamera sarsılsın (carpan: hava patlaması daha sert)
    public void PatlamaSarsintisi(Vector3 konum, float carpan = 1f)
    {
        if (kameraTakip == null || kamera == null) return;
        float yakinlik = Mathf.Clamp01(1f - Vector3.Distance(konum, kamera.position) / sarsintiMenzili);
        float guc = sarsintiGucu * carpan * yakinlik * yakinlik;
        if (guc < 0.004f) return;
        if (sarsinti != null) StopCoroutine(sarsinti);
        sarsinti = StartCoroutine(Sarsinti(guc));
        // yakındaki patlama yalnız omzu oynatıyordu: görüş bir an açılır, görüntü titrer; aynı anda gelen ikinci patlama açıyı katlamaz, dürbünde zoom kadar küçük
        if (KameraTepmesi.Instance != null)
        {
            float y2c = yakinlik * yakinlik * carpan;
            float fov = Time.time - sonFovVurusu >= 0.15f ? 2.5f * y2c / Mathf.Max(1f, Sniper.ZoomOrani) : 0f;
            if (fov > 0.05f) sonFovVurusu = Time.time;
            KameraTepmesi.Instance.Vur(fov, 0f, 0.8f * y2c);
        }
    }

    float sonFovVurusu = -10f;

    IEnumerator Sarsinti(float guc)
    {
        float t = 0f, tohum = Random.value * 100f;
        while (t < sarsintiSuresi)
        {
            float zarf = Mathf.Exp(-4f * t / sarsintiSuresi) * (1f - t / sarsintiSuresi);
            float x = Mathf.PerlinNoise(tohum, t * 22f) * 2f - 1f;
            float y = Mathf.PerlinNoise(tohum + 17f, t * 22f) * 2f - 1f;
            kameraTakip.ShoulderOffset = kameraDinlenme + new Vector3(x, y, 0f) * (guc * zarf);
            t += Time.deltaTime;
            yield return null;
        }
        kameraTakip.ShoulderOffset = kameraDinlenme;
        sarsinti = null;
    }

    // test: tuş basılı / sağ tık basılı say; pişirme süresini ileri sar (fitil daha önce yanmış gibi)
    public static bool TestBasili, TestKisa;
    public void TestFitilIleriSar(float sn) { if (fitilBas >= 0f) fitilBas -= sn; }
    public void TestBaslat() { if (durum == Durum.Bos) Baslat(); }
}
