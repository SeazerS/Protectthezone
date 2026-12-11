using UnityEngine;
using StarterAssets;

// magnuma özel: el topu. tek tık = kurulu, isabetli atış; tetiği basılı tut = yelpaze (hızlı, dağınık, biraz zayıf);
// sağ tık = nişan (gez-arpacık, görüş biraz yakınlaşır); mermi bir zombiyi delip arkadakine geçer; tamburdaki son mermi daha sert
public class Magnum : SilahTemel
{
    [Header("Sekme (Spread)")]
    public FirstPersonController playerController;
    public float spreadAngle = 2.5f;

    [Header("Nisan (sag tik)")]
    [Tooltip("Nisanda arpacik tepesi gozun bu kadar altinda (metre). Arpacik modelden olculur; olculemezse namlu ekseni nisanGozHizasi kadar altta. Derinlik: tambur bel pozundan bu kadar ileride.")]
    public float nisanArpacikPayi = 0.004f;
    public float nisanGozHizasi = 0.035f;
    public float nisanDerinlik = 0.05f;
    [Tooltip("Tambur / namlu ucu bulunamazsa kullanilan sabit kayma (kamera uzayi, metre).")]
    public Vector3 nisanKaymasi = new Vector3(-0.246f, 0.125f, -0.08f);
    [Tooltip("Nisandayken kamera buyutmesi ve gecis suresi (sn).")]
    public float nisanBuyutme = 1.2f;
    public float nisanSuresi = 0.13f;
    [Tooltip("Nisandayken tepme carpani (daha siki tutus) ve sapma (derece).")]
    public float nisanTepmesi = 0.85f;
    public float nisanSapmasi = 0.12f;

    [Header("Yelpaze (tetigi basili tut)")]
    [Tooltip("Tetik basili kalinca sonraki atisa kadar bekleme carpani.")]
    public float yelpazeAraligi = 0.45f;
    [Tooltip("Yelpazede her atista eklenen sapma (derece) ve ust siniri.")]
    public float yelpazeSapmasi = 1.6f;
    public float yelpazeAzamiSapma = 7f;
    [Tooltip("Yelpaze atisinin hasar ve tepme carpani.")]
    public float yelpazeHasari = 0.85f;
    public float yelpazeTepmesi = 1.15f;

    [Header("Delip gecme / son mermi")]
    [Tooltip("Mermi bu kadar zombiyi daha delip gecer; her delikte gucu bu orana iner.")]
    public int delmeSayisi = 1;
    [Range(0.1f, 1f)] public float delmeGucu = 0.6f;
    [Tooltip("Tamburdaki son mermi: hasar, namlu alevi ve tepme carpani; sesi biraz pes.")]
    public float sonMermiHasari = 1.4f;
    public float sonMermiAlevi = 1.6f;
    public float sonMermiTepmesi = 1.25f;
    public Color sonMermiRengi = new Color(1f, 0.69f, 0.13f);

    [Header("Magnum Sesleri")]
    public AudioSource MermiKovanSesi;
    [Tooltip("Atistan bu kadar sn sonra horoz kurulur (tik sesi): ates hazir olmadan hemen once. 0 = yok.")]
    public float horozZamani = 0.42f;
    [Range(0f, 1f)] public float horozSesi = 0.35f;
    [Range(0f, 1f)] public float gumlemeSesi = 0.7f;

    [Header("Mekanik (horoz ve tambur)")]
    [Tooltip("Atista horoz duser; ardindan geri kurulurken tambur bir yuva (60 derece) doner. Animasyonda yok, kodla.")]
    public bool mekanikHareket = true;
    public float horozAcisi = 32f;
    [Tooltip("Kurulmanin basladigi an (sn); bitisi horozZamani.")]
    public float kurmaBaslangici = 0.3f;

    [Header("Bosaltma / doldurma (sarjor klibinin ustune, kodla)")]
    [Tooltip("Yildiz cubugu bu klip saniyeleri arasinda geri itilir (kovanlar bu sirada firlar).")]
    public Vector2 yildizItme = new Vector2(0.84f, 1.32f);
    [Tooltip("Yildiz cubugunun geri gelme mesafesi (metre).")]
    public float yildizMesafesi = 0.014f;
    [Tooltip("Firlayan kovanlar donup birbirinden ayrilsin (klip sn araligi).")]
    public bool kovanSavrulmasi = true;
    public Vector2 kovanUcusu = new Vector2(1.05f, 1.4f);
    [Tooltip("Yeni mermiler tek tek yuvaya girer: baslangic (klip sn), aralik, sure, mesafe (metre).")]
    public float doldurmaBasi = 1.64f;
    public float doldurmaAraligi = 0.06f;
    public float doldurmaSuresi = 0.11f;
    public float doldurmaMesafesi = 0.045f;

    [Header("Seri (6 atislik desen)")]
    [Tooltip("Ard arda atislarda dikey tepme carpani ve yana kayma (derece): ogrenilebilir bir S.")]
    public float[] seriDikey = { 1f, 1.08f, 1.15f, 1.2f, 1.2f, 1.2f };
    public float[] seriYatay = { 0.1f, 0.22f, 0.3f, 0.18f, -0.05f, -0.2f };

    // 09.11: el topu hissi (sayilar PREFABDAKI tepme blogunda; magnum_yaz.py)
    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 3.4f, dikeyRastgele = 0.3f, yatay = 0.12f, toparlanma = 0.88f, darbe = 1.25f, darbeYatma = 1.2f,
        kameraVurusSuresi = 0.025f, kameraToparlanmaSuresi = 0.06f, kameraGecikme = 0.05f, fovVurus = 2.4f, konumVurus = 0.028f, sarsinti = 0.12f,
        geri = 0.045f, yukari = 0.007f, aci = 11f, yanAci = 0.4f, yatma = 2.6f, vurusSuresi = 0.03f, oturmaSuresi = 0.36f, sekme = 0.3f,
        merkez = new Vector3(0.246f, -0.204f, 0.615f),
        birikimArtisi = 0.2f, birikimGeri = 0.008f, birikimAci = 2.5f,
        namluBoyu = 1.1f, izAraligi = 1, izBoyu = 0.46f,
    };
    protected override GeriTepme Tepme => tepme;
    protected override float SesPerdeSapmasi => 0.03f;
    protected override float SesPerdesi => sonMermiAtisi ? 0.9f : 1f;
    protected override float YansimaSesi => 0.22f;
    protected override float YatmaYonu => 1f;
    protected override float IzHizi => 500f;
    protected override float AtesTamponu => 0.15f;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 20f, kafaSavrulma = 22f, itme = 0.3f, olumItmesi = 0.85f, olumSavrulma = 28f,
        sendeleme = 0.3f, sendelemeHizi = 0.35f, donma = 0.06f, kafaDurdurma = 0.05f, isaretAgirligi = 0.9f,
    };
    public override VurusHissi Vurus => vurus;

    CharacterController oyuncuGovde;

    // ard arda atışta öğrenilebilir desen: önce sağa-yukarı kıvrılır, sonra geri döner
    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        int uzunluk = seriDikey != null && seriYatay != null ? Mathf.Min(seriDikey.Length, seriYatay.Length) : 0;
        int i = Mathf.Min(seri, uzunluk - 1);
        float dikey = (t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele)) * (i >= 0 ? seriDikey[i] : 1f);
        float yatay = (i >= 0 ? seriYatay[i] : 0f) + Random.Range(-t.yatay, t.yatay);
        return new Vector2(dikey, yatay);
    }

    float horozAni = -1f;
    Transform horoz, tambur, yildiz;
    Quaternion horozTaban, tamburTaban, yildizTaban;
    float atisAni = -10f;
    // bu atışın horoz zamanlaması (yelpazede hızlı)
    float kurmaBas = 0.3f, kurmaBitis = 0.42f;

    protected override bool SarjorSonundaKilidiAc => false;

    // tambur kovanlari: SilahModelKurulum her kovan dugumune "Kovan" cocugu koydu (dugumleri sarjor klibi oynatiyor)
    Transform[] kovanlar;
    bool ozelModel;
    Renderer[] kovanCizim;
    Vector3[] kovanKonum;
    Quaternion[] kovanDonus;
    Vector3[] kovanSavrulma;
    Vector3 yildizTabanKonum;
    float sarjorKlipBoyu = 2.75f;
    bool doldurmaYazdi;

    // test aracı için: batch modda fare yok
    [System.NonSerialized] public static bool TestNisan, TestTetik;

    // nişan
    public float NisanOrani => nisanU;
    float nisanU;
    bool nisanIstek;
    Vector2 sensorTaban;
    GameObject nisangah;
    bool nisangahGizlendi;

    // yelpaze / son mermi
    bool tetikBirakildi = true, sonMermiAtisi;
    int yelpazeSayisi;
    float sonAtis = -10f;
    public bool SonAtisYelpaze { get; private set; }
    public int YelpazeSayisi => yelpazeSayisi;
    // nişandayken nişangâh zaten gizli; yelpaze açıldıkça çizgiler de açılır
    public override float GorunenSapma => spreadAngle * HareketPayi() + Mathf.Min(yelpazeAzamiSapma, yelpazeSayisi * yelpazeSapmasi);
    Color mermiYaziRengi;
    bool mermiRengiAlindi, turuncuYazildi;
    readonly System.Collections.Generic.List<RaycastHit> isabetler = new System.Collections.Generic.List<RaycastHit>();
    readonly System.Collections.Generic.HashSet<Dusman> delinen = new System.Collections.Generic.HashSet<Dusman>();

    protected override void Start()
    {
        base.Start();
        var liste = new System.Collections.Generic.List<Transform>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "hammer") { horoz = t; horozTaban = t.localRotation; }
            else if (t.name == "chamber") { tambur = t; tamburTaban = t.localRotation; }
            else if (t.name == "popper") { yildiz = t; yildizTaban = t.localRotation; yildizTabanKonum = t.localPosition; }
            else if (t.name == "Kovan" && t.parent != null && t.parent.name.StartsWith("Magnum_Bos_Kovan")) liste.Add(t);
        }
        liste.Sort((a, b) => string.CompareOrdinal(a.parent.name, b.parent.name));
        kovanlar = liste.ToArray();
        // kovan çocukları özel tasarımın (SilahModelKurulum) parçası: yoksa orijinal model, onun kendi klibi her şeyi oynatır, kod üstüne binmesin
        ozelModel = kovanlar.Length > 0;
        kovanCizim = new Renderer[kovanlar.Length];
        kovanKonum = new Vector3[kovanlar.Length];
        kovanDonus = new Quaternion[kovanlar.Length];
        kovanSavrulma = new Vector3[kovanlar.Length];
        for (int i = 0; i < kovanlar.Length; i++)
        {
            kovanCizim[i] = kovanlar[i].GetComponent<Renderer>();
            kovanKonum[i] = kovanlar[i].localPosition;
            kovanDonus[i] = kovanlar[i].localRotation;
            // her kovana sabit bir donme ekseni ve hizi (derece / klip sn)
            kovanSavrulma[i] = new Vector3(Mathf.Sin(i * 2.1f + 0.4f), Mathf.Cos(i * 1.7f), Mathf.Sin(i * 3.3f + 1f)).normalized * (520f + 140f * (i % 3));
        }
        if (Animatorum != null && Animatorum.runtimeAnimatorController != null)
            foreach (AnimationClip k in Animatorum.runtimeAnimatorController.animationClips)
                if (k != null && k.name.StartsWith("MermiDegistirme")) { sarjorKlipBoyu = k.length; break; }
        if (benimCam != null) sensorTaban = benimCam.sensorSize;
        var sniper = FindObjectOfType<Sniper>(true);
        if (sniper != null) nisangah = sniper.Crosshair;
        kurmaBas = kurmaBaslangici;
        kurmaBitis = horozZamani;
    }

    public override void SilahaGec()
    {
        base.SilahaGec();
        tetikBirakildi = true;
        GeriBildirimHUD.IpucuGoster("MagnumNisan", Dil.T("SAĞ TIK"), Dil.T("NİŞAN AL   ·   TETİĞİ BASILI TUT: YELPAZE ATIŞ   ·   MERMİ DELİP GEÇER"), 3, 6f);
    }

    public override void SilahiBirak()
    {
        horozAni = -1f;
        NisanBirak();
        MermiRengi(false);
        base.SilahiBirak();
    }

    void OnDisable()
    {
        NisanBirak();
    }

    void NisanBirak()
    {
        nisanIstek = false;
        nisanU = 0f;
        if (benimCam != null && sensorTaban.y > 0.01f) benimCam.sensorSize = sensorTaban;
        Sniper.ZoomOrani = 1f;
        if (nisangahGizlendi && nisangah != null) { nisangah.SetActive(true); nisangahGizlendi = false; }
    }

    // sarjor klibindeyse klibin kacinci saniyesi, degilse -1
    float SarjorZamani()
    {
        if (!silahAktif || Animatorum == null || !Animatorum.isInitialized) return -1f;
        AnimatorStateInfo s = Animatorum.GetCurrentAnimatorStateInfo(0);
        if (!s.IsName("MermiDegistirme") || s.normalizedTime >= 1f) return -1f;
        return s.normalizedTime * sarjorKlipBoyu;
    }

    static float Pencere(float t, float bas, float son, float giris, float cikis)
    {
        if (t <= bas || t >= son) return 0f;
        float a = Mathf.Clamp01((t - bas) / giris), b = Mathf.Clamp01((son - t) / cikis);
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
    }

    // klip kovanlari sadece geri atip gizliyordu: yildiz cubugu itsin, kovanlar donerek dagilsin, yeniler tek tek yuvaya girsin
    void BosaltmaDoldurma()
    {
        if (!ozelModel || kovanlar == null || yildiz == null) return;
        float t = SarjorZamani();
        if (t < 0f)
        {
            if (!doldurmaYazdi) return;
            doldurmaYazdi = false;
            yildiz.localPosition = yildizTabanKonum;
            for (int i = 0; i < kovanlar.Length; i++)
            {
                kovanlar[i].localPosition = kovanKonum[i];
                kovanlar[i].localRotation = kovanDonus[i];
                if (kovanCizim[i] != null) kovanCizim[i].enabled = silahAktif;
            }
            return;
        }
        doldurmaYazdi = true;
        Vector3 geri = -yildiz.forward;
        float itme = Pencere(t, yildizItme.x, yildizItme.y, 0.08f, 0.12f);
        yildiz.localPosition = yildizTabanKonum + yildiz.parent.InverseTransformVector(geri * (yildizMesafesi * itme));
        Vector3 merkez = yildiz.position;
        for (int i = 0; i < kovanlar.Length; i++)
        {
            Transform k = kovanlar[i];
            k.localPosition = kovanKonum[i];
            k.localRotation = kovanDonus[i];
            bool gorunur = true;
            if (kovanSavrulmasi && t > kovanUcusu.x && t < kovanUcusu.y)
            {
                float u = (t - kovanUcusu.x) / (kovanUcusu.y - kovanUcusu.x);
                Vector3 disa = Vector3.ProjectOnPlane(k.position - merkez, geri).normalized;
                k.position += disa * (0.05f * u * u);
                k.rotation = Quaternion.AngleAxis(kovanSavrulma[i].magnitude * u * (kovanUcusu.y - kovanUcusu.x), kovanSavrulma[i].normalized) * k.rotation;
            }
            else if (t >= doldurmaBasi - 0.05f)
            {
                float bas = doldurmaBasi + i * doldurmaAraligi;
                if (t < bas) gorunur = false;
                else if (t < bas + doldurmaSuresi)
                {
                    float v = Mathf.SmoothStep(0f, 1f, (t - bas) / doldurmaSuresi);
                    k.position += geri * (doldurmaMesafesi * (1f - v));
                }
            }
            if (kovanCizim[i] != null) kovanCizim[i].enabled = gorunur;
        }
    }

    // nişan hedefi, nişana girerken bel pozundan hesaplanır: namlu ekseni kameranın ileri yönüne paralel ve göz hizasının biraz altında,
    // silah dik (yan yatmaz). Kök uzayı değil, üst (kamera hizalı) uzay: kök ölçeği karışmasın
    Vector3 hipKonum, nisanHedefKonum;
    Quaternion hipDonus, nisanHedefDonus;
    bool nisanHedefHazir;

    void NisanHedefiHesapla()
    {
        // tepme sürerken nişana girilince bel pozu tepmeli okunuyordu, tepme oturunca gez-arpacık o kadar kayık kalıyordu
        KokuTabanaAl();
        Transform ust = transform.parent;
        hipKonum = transform.localPosition;
        hipDonus = transform.localRotation;
        if (tambur == null || AtesParticle == null || ust == null)
        {
            nisanHedefKonum = hipKonum + nisanKaymasi;
            nisanHedefDonus = hipDonus;
            return;
        }
        Vector3 tamburUst = ust.InverseTransformPoint(tambur.position);
        Vector3 eksenUst = ust.InverseTransformDirection(AtesParticle.transform.position - tambur.position).normalized;
        Quaternion duzelt = Quaternion.FromToRotation(eksenUst, Vector3.forward);
        // yatma: silahın üstü yukarı baksın
        Vector3 silahUstu = Vector3.ProjectOnPlane(duzelt * (hipDonus * Vector3.up), Vector3.forward);
        if (silahUstu.sqrMagnitude > 1e-4f) duzelt = Quaternion.FromToRotation(silahUstu.normalized, Vector3.up) * duzelt;
        nisanHedefDonus = duzelt * hipDonus;
        Vector3 tamburRel = duzelt * (tamburUst - hipKonum);
        float arpacik = NamluUstu(duzelt, tamburUst, ust);
        NisanGozHizasiSon = arpacik > 0.005f && arpacik < 0.2f ? arpacik + nisanArpacikPayi : nisanGozHizasi;
        nisanHedefKonum = new Vector3(0f, -NisanGozHizasiSon, tamburUst.z + nisanDerinlik) - tamburRel;
    }

    // nişanda namlu ekseninin gözün ne kadar altında durduğu (arpacık tepesi göz hizasında)
    public float NisanGozHizasiSon { get; private set; }

    // gez / arpacık tepesi (modelde aim_back / aim_front): namlu ekseninden yukarı en uzak nokta, nişan hizalı çerçevede.
    // adlı parça yoksa tamburun önündeki parçaların (namlu) tepesi
    float NamluUstu(Quaternion duzelt, Vector3 tamburUst, Transform ust)
    {
        float adli = float.MinValue, onde = float.MinValue;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            string ad = r.name.ToLowerInvariant();
            bool nisangah = ad.Contains("aim") || ad.Contains("sight") || ad.Contains("arpac") || ad.StartsWith("gez");
            Bounds b = r.localBounds;
            Vector3 merkez = duzelt * (ust.InverseTransformPoint(r.transform.TransformPoint(b.center)) - tamburUst);
            if (!nisangah && merkez.z < 0.02f) continue;
            float enUst = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 kose = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1));
                float y = (duzelt * (ust.InverseTransformPoint(r.transform.TransformPoint(kose)) - tamburUst)).y;
                if (y > enUst) enUst = y;
            }
            if (nisangah) adli = Mathf.Max(adli, enUst); else onde = Mathf.Max(onde, enUst);
        }
        return adli > -1e5f ? adli : onde;
    }

    // nişan: silah kökü gözün önüne kayar (tepmenin üstüne, SilahTemel yazıyor)
    protected override bool EkPoz(out Vector3 konum, out Quaternion donus)
    {
        donus = Quaternion.identity;
        konum = Vector3.zero;
        if (nisanU <= 0f) { nisanHedefHazir = false; return false; }
        if (!nisanHedefHazir) { NisanHedefiHesapla(); nisanHedefHazir = true; }
        float e = nisanU * nisanU * (3f - 2f * nisanU);
        konum = (nisanHedefKonum - hipKonum) * e;
        donus = Quaternion.Slerp(Quaternion.identity, nisanHedefDonus * Quaternion.Inverse(hipDonus), e);
        return true;
    }

    // test: namlu ekseni kamera uzayında ve tambur merkezi
    public Vector3 NamluEkseniKamera => transform.parent != null && tambur != null && AtesParticle != null
        ? transform.parent.InverseTransformDirection(AtesParticle.transform.position - tambur.position).normalized : Vector3.zero;
    public Vector3 TamburKamera => transform.parent != null && tambur != null ? transform.parent.InverseTransformPoint(tambur.position) : Vector3.zero;

    // horoz ve tambur: animatör bunlara yazmıyor, her karede tabandan yeniden kuruyoruz
    protected override void LateUpdate()
    {
        base.LateUpdate();
        BosaltmaDoldurma();
        MermiRengi(silahAktif && kalanMermi == 1 && !SarjorDegisiyor);
        if (!ozelModel || !mekanikHareket || horoz == null) return;
        float t = Time.time - atisAni;
        float bitis = Mathf.Max(kurmaBas + 0.01f, kurmaBitis);
        float kurulu, tur;
        if (t < 0.02f) { kurulu = 1f - t / 0.02f; tur = 0f; }            // horoz düşüyor
        else if (t < kurmaBas) { kurulu = 0f; tur = 0f; }
        else if (t < bitis)
        {
            float u = (t - kurmaBas) / (bitis - kurmaBas);
            u = u * u * (3f - 2f * u);
            kurulu = u; tur = u;
        }
        else { kurulu = 1f; tur = 0f; }                                  // tambur bir yuva döndü: görünüş aynı
        horoz.localRotation = horozTaban * Quaternion.Euler(-horozAcisi * kurulu, 0f, 0f);
        Quaternion donus = Quaternion.Euler(0f, 0f, -60f * tur);
        if (tambur != null) tambur.localRotation = tamburTaban * donus;
        if (yildiz != null) yildiz.localRotation = yildizTaban * donus;
    }

    // tamburda tek mermi kalınca sayı turuncu
    void MermiRengi(bool son)
    {
        if (KalanMermi == null) return;
        // sayı bütün silahların ortak yazısı, rengini HUD da her karede yazıyor: turuncuyu yazdıysam bir kez geri alırım, gerisine karışmam (elde değilken de her kare eziyordum)
        if (!son && !turuncuYazildi) return;
        if (!mermiRengiAlindi) { mermiYaziRengi = KalanMermi.color; mermiRengiAlindi = true; }
        Color hedef = son ? sonMermiRengi : mermiYaziRengi;
        if (KalanMermi.color != hedef) KalanMermi.color = hedef;
        turuncuYazildi = son;
    }

    public void SarjorSoundForMagnum()
    {
        // kilit burada açılıyor: mermiler de burada dolsun, yoksa erken ateş şarjörü yutuyordu
        SarjorDoldurupYazdırma("MermiVar");
        atesEdebilirMi = true;
        if (silahAktif && !MermiKovanSesi.isPlaying)
        {
            MermiKovanSesi.Play();
        }
        if (silahAktif) ElTitret(-0.3f, 0.25f);
    }

    protected override void EkGirdi(bool durdu)
    {
        // 25.11: tetik bırakılınca yelpaze sayacı da sıfır (nişangâh 4 yelpaze atışından sonra hep ~6 derece açık kalıyordu)
        if (!Input.GetKey(KeyCode.Mouse0) && !TestTetik) { tetikBirakildi = true; yelpazeSayisi = 0; }
        Nisan(durdu);
        // şarjör değişiyorsa horoz tıkı ve tambur dönüşü onun üstüne binmesin
        if (SarjorDegisiyor) { horozAni = -1f; atisAni = -10f; return; }
        if (horozAni < 0f || Time.time < horozAni) return;
        horozAni = -1f;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null && kalanMermi > 0) SesCalar.Cal2B(k.magnumHoroz, horozSesi);
    }

    // sağ tık basılıyken nişan; duraklatma / bomba / silah değişimi / onarım / zafer-kayıp sahnesi / şarjörde çıkar
    void Nisan(bool durdu)
    {
        // son mermi kamerası mermiyi atış anındaki namludan çıkarıyor: o sürerken nişan pozu olduğu gibi kalsın
        if (SonVurusKamerasi.Suruyor) return;
        nisanIstek = !durdu && !ElMesgul && !SarjorDegisiyor && (Input.GetMouseButton(1) || TestNisan);
        float hedef = nisanIstek ? 1f : 0f;
        if (!Mathf.Approximately(nisanU, hedef))
        {
            nisanU = Time.timeScale < 0.01f && !nisanIstek ? 0f : Mathf.MoveTowards(nisanU, hedef, Time.deltaTime / Mathf.Max(0.01f, nisanSuresi));
            if (benimCam != null && sensorTaban.y > 0.01f)
            {
                float e = nisanU * nisanU * (3f - 2f * nisanU);
                float buyutme = Mathf.Lerp(1f, nisanBuyutme, e);
                // bu kamerada (yatay sığdırma, dikey açıyı Cinemachine sabit tutuyor) sensör yüksekliği büyüyünce görüş yakınlaşır (dürbün 24 -> 90): bölünce 1.2x uzaklaşıyordu
                benimCam.sensorSize = new Vector2(sensorTaban.x, sensorTaban.y * buyutme);
                Sniper.ZoomOrani = buyutme;
            }
        }
        bool gizle = nisanU > 0.5f;
        if (nisangah != null && gizle != nisangahGizlendi)
        {
            nisangah.SetActive(!gizle);
            nisangahGizlendi = gizle;
        }
    }

    public override void AtesEt()
    {
        // tetik son atıştan beri hiç bırakılmadıysa yelpaze: hızlı ama dağınık ve biraz zayıf
        bool yelpaze = !tetikBirakildi && Time.time - sonAtis < 1.5f;
        yelpazeSayisi = yelpaze ? yelpazeSayisi + 1 : 0;
        SonAtisYelpaze = yelpaze;
        sonMermiAtisi = kalanMermi == 1;
        bool nisanda = nisanU > 0.5f;

        float sapma = nisanda ? nisanSapmasi : spreadAngle * HareketPayi() + Mathf.Min(yelpazeAzamiSapma, yelpazeSayisi * yelpazeSapmasi);
        float guc = (yelpaze ? yelpazeHasari : 1f) * (sonMermiAtisi ? sonMermiHasari : 1f);
        tepmeCarpani = (yelpaze ? yelpazeTepmesi : 1f) * (nisanda ? nisanTepmesi : 1f) * (sonMermiAtisi ? sonMermiTepmesi : 1f);
        tepkiCarpani = sonMermiAtisi ? 1.3f : 1f;
        atisAraligiCarpani = yelpaze || !tetikBirakildi ? yelpazeAraligi : 1f;
        alevGucu = sonMermiAtisi ? sonMermiAlevi : 1f;

        AtesBaslat(true);
        // atışın altına tok bir gümleme: el topu
        SesKutuphanesi kut = SesKutuphanesi.Al();
        if (kut != null && kut.magnumGumleme != null)
        {
            AudioSource g = SesCalar.Cal2B(kut.magnumGumleme, gumlemeSesi * (sonMermiAtisi ? 1.15f : 1f));
            if (g != null) g.pitch = sonMermiAtisi ? Random.Range(0.82f, 0.88f) : Random.Range(0.95f, 1.05f);
        }

        DelenAtis(SapmaliYon(sapma), guc);

        // horoz: yelpazede hemen ve hızlı kurulur
        float aralik = dısarıdaAtesSıklıgı * atisAraligiCarpani;
        kurmaBas = yelpaze ? 0.04f : kurmaBaslangici;
        kurmaBitis = yelpaze ? Mathf.Max(0.1f, aralik * 0.75f) : horozZamani;
        horozAni = horozZamani > 0f ? Time.time + kurmaBitis : -1f;
        atisAni = Time.time;
        sonAtis = Time.time;
        tetikBirakildi = false;
    }

    // mermi zombiyi delip arkasındakine de gider; duvarda durur
    void DelenAtis(Vector3 yon, float guc)
    {
        Vector3 kaynak = benimCam.transform.position;
        isabetler.Clear();
        isabetler.AddRange(Physics.RaycastAll(kaynak, yon, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
        isabetler.Sort((a, b) => a.distance.CompareTo(b.distance));
        delinen.Clear();

        float pay = guc;
        int canli = 0;
        Vector3 son = kaynak + yon * menzil;
        foreach (RaycastHit hit in isabetler)
        {
            // kapsül ve uzuv isabet kutuları aynı zombi: bir kez sayılır
            Dusman d = hit.collider.GetComponentInParent<Dusman>();
            if (d != null && !delinen.Add(d)) continue;
            bool canliydi = d != null && !d.OlduMu;
            bool zombi = IsabetIsle(hit, kaynak, yon, pay);
            son = hit.point;
            if (!zombi) break;
            // 25.11: ceset mermiyi tüketmez (uzuv kutuları ışında kalıyor, arkadaki canlıya güç azalarak gidiyordu)
            if (!canliydi) continue;
            if (++canli > delmeSayisi) break;
            pay *= delmeGucu;
        }
        IzCiz(son);
        KovanCikar(Olu_Kovan_Point, yon);
    }

    // tuşa dokununca değil, gerçekten yürürken sapar (havada tam)
    float HareketPayi()
    {
        if (playerController == null) return 1f;
        if (oyuncuGovde == null) oyuncuGovde = playerController.GetComponent<CharacterController>();
        if (oyuncuGovde == null) return playerController.IsMoving ? 1f : 0f;
        if (!playerController.Grounded) return 1f;
        Vector3 v = oyuncuGovde.velocity;
        v.y = 0f;
        float oran = v.magnitude / Mathf.Max(0.1f, playerController.MoveSpeed);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, oran));
    }
}
