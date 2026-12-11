using UnityEngine;

// pompalıya özel: saçma deseni, yakından ağır vuruş; sağ tık iki namluyu birden ateşler
public class Pompalı : SilahTemel
{
    [Header("Sacma (Pellet)")]
    public int pelletCount = 6;
    public float pelletSpreadAngle = 3f;
    [Tooltip("Sacmalar diske esit yayilir (desen her atista doner); kapali = eski kare icinde rastgele.")]
    public bool desenliSacma = true;
    [Tooltip("Desendeki her sacmaya eklenen kucuk rastgele sapma (derece).")]
    public float desenSapmasi = 0.35f;

    [Header("Cift Namlu (sag tik)")]
    [Tooltip("Sag tik (ya da sag basiliyken sol tik): iki fisek birden, sacma sayisi iki kat. Her sacma bu kadar daha guclu.")]
    public float ciftGuc = 1.1f;
    [Tooltip("Cift atista tepme, zombi tepkisi (itme / savrulma) ve namlu alevi carpanlari.")]
    public float ciftTepme = 1.7f;
    public float ciftTepki = 1.3f;
    public float ciftAlev = 1.8f;
    [Tooltip("Cift atistan sonra sonraki atisa kadar bekleme carpani.")]
    public float ciftAraligi = 1.6f;
    [Tooltip("Iki namlunun deseni tek namludan bu kadar genis.")]
    public float ciftSacilma = 1.2f;

    [Header("Pompali")]
    public GameObject Olu_Kovan_Point2;
    [Tooltip("Silah + kollar bu kadar buyuk cizilir (kabza merkezi etrafinda; ekrandaki yeri degismez).")]
    public float boyut = 1.12f;
    bool boyutUygulandi;

    // 04.11 akşam: daha sert tekme, daha büyük alev, altına gümleme (sayılar PREFABDAKİ tepme bloğunda; tepme_yaz.py)
    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 4.6f, dikeyRastgele = 0.6f, yatay = 0.4f, toparlanma = 0.82f, darbe = 1.7f, darbeYatma = 1.9f,
        kameraVurusSuresi = 0.022f, kameraToparlanmaSuresi = 0.09f, kameraGecikme = 0.07f, fovVurus = 3.6f, konumVurus = 0.065f, sarsinti = 0.22f,
        geri = 0.12f, yukari = 0.02f, aci = 11f, yanAci = 0.8f, yatma = 2.3f, vurusSuresi = 0.03f, oturmaSuresi = 0.5f, sekme = 0.2f,
        merkez = new Vector3(0.248f, -0.214f, 0.298f),
        namluBoyu = 1.8f, izAraligi = 3, izBoyu = 0.34f,
    };
    protected override GeriTepme Tepme => tepme;
    protected override float SesPerdeSapmasi => 0.015f;
    protected override float SesPerdesi => namlu > 0 ? 1.015f : namlu < 0 ? 0.97f : 0.93f;
    protected override float YansimaSesi => 0.28f;
    // ateşlenen namlu gövdenin yanında: o yana sapıp yatıyor (çiftte ortadan)
    protected override float YatmaYonu => namlu;
    protected override float IzHizi => 420f;
    protected override float AtesTamponu => 0.15f;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 26f, kafaSavrulma = 20f, itme = 0.6f, olumItmesi = 1.25f, olumSavrulma = 32f,
        sendeleme = 0.45f, sendelemeHizi = 0.35f, mesafe = new Vector2(4f, 15f), uzaktaPay = 0.3f,
        donma = 0.07f, isaretAgirligi = 1f,
    };
    public override VurusHissi Vurus => vurus;
    // saçma demetinin yarıçapı: nişangâh çizgileri bunu gösterir
    public override float GorunenSapma => pelletSpreadAngle * 0.65f;

    // +1 sağ namlu, -1 sol, 0 ikisi birden; atışın başında seçiliyor (ses, tepme ve yatma aynı namludan), şarjör değişince sağdan başlar
    int namlu = -1;

    // son atış iki namlu muydu ve kaç saçma çıktı (parçalanma ve yankı kaydı bakıyor)
    public bool CiftAtis { get; private set; }
    public int SonSacma { get; private set; }
    bool ciftIstek;
    float ciftTampon;

    protected override void Start()
    {
        BoyutUygula();
        base.Start();
    }

    // kök kabza merkezinin (tepme.merkez, kamera uzayı) etrafında büyütülür: silah ekranda aynı yerde kalır, sadece irileşir
    void BoyutUygula()
    {
        if (boyutUygulandi || Mathf.Abs(boyut - 1f) < 0.001f) return;
        boyutUygulandi = true;
        Vector3 m = tepme.merkez;
        transform.localPosition = m + (transform.localPosition - m) * boyut;
        transform.localScale *= boyut;
    }

    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        return new Vector2(t.dikey + Random.Range(-t.dikeyRastgele, t.dikeyRastgele), namlu * 0.35f + Random.Range(-t.yatay, t.yatay));
    }

    public override void SarjorSound()
    {
        base.SarjorSound();
        namlu = -1;
    }

    public override void SilahaGec()
    {
        base.SilahaGec();
        // ilk oyunlarda sağ tıkı hatırlat
        GeriBildirimHUD.IpucuGoster("CiftNamlu", Dil.T("SAĞ TIK"), Dil.T("ÇİFT NAMLU: iki fişek birden, iki kat saçma"), 3);
    }

    // sağ tık: iki namlu birden (tek fişek kaldıysa tek namlu); sol tıka da erken basış tamponu gibi
    protected override void EkGirdi(bool durdu)
    {
        // onarımda ve zafer / kayıp sahnesinde de sağ tık ateşlemesin (sol tıkla aynı kilit)
        if (durdu || ElMesgul) { ciftTampon = 0f; return; }
        if (Input.GetKeyDown(KeyCode.Mouse1)) ciftTampon = Time.time + AtesTamponu;
        if (Time.time >= ciftTampon || !atesEdebilirMi || Time.time <= ıcerideAtesSıklıgı) return;
        ciftTampon = 0f;
        if (kalanMermi > 0 && sarjorMermi > 0)
        {
            ciftIstek = true;
            TetikCek();
            ciftIstek = false;
        }
        else if (otomatikSarjor && toplamMermi > 0) SarjorDegistirBaslat();
        else if (bosSesi != null) bosSesi.Play();
    }

    public override void AtesEt()
    {
        // sağ tık ya da sağ basılıyken sol tık; iki fişek yoksa tek namlu
        CiftAtis = (ciftIstek || Input.GetKey(KeyCode.Mouse1)) && kalanMermi >= 2;
        namlu = CiftAtis ? 0 : namlu == 0 ? 1 : -namlu;
        int sacma = CiftAtis ? pelletCount * 2 : pelletCount;
        SonSacma = sacma;
        if (CiftAtis)
        {
            tepmeCarpani = ciftTepme;
            tepkiCarpani = ciftTepki;
            atisAraligiCarpani = ciftAraligi;
            alevGucu = ciftAlev;
        }

        AtesBaslat(true);
        if (CiftAtis)
        {
            // ikinci fişek, iki horoz birden düşer, ikinci namlunun patlaması bir tık sonra
            kalanMermi--;
            if (Mekanik != null) { Mekanik.Ates(1f); Mekanik.Ates(-1f); }
            if (silahSesi != null && silahSesi.clip != null)
            {
                AudioSource ikinci = SesCalar.Cal2B(silahSesi.clip, silahSesi.volume * 0.9f);
                if (ikinci != null) { ikinci.pitch = 0.88f; ikinci.Stop(); ikinci.PlayDelayed(0.014f); }
            }
        }
        // atışın altına gümleme: göğüste hissedilsin
        SesKutuphanesi kut = SesKutuphanesi.Al();
        if (kut != null && kut.pompaliGumleme != null)
        {
            AudioSource g = SesCalar.Cal2B(kut.pompaliGumleme, CiftAtis ? 1f : 0.8f);
            if (g != null) g.pitch = CiftAtis ? Random.Range(0.8f, 0.86f) : Random.Range(0.93f, 1.05f);
        }

        GameObject kovanNoktasi = (kalanMermi / 2 >= 1) ? Olu_Kovan_Point : Olu_Kovan_Point2;

        Transform kam = benimCam.transform;
        Vector3 kaynak = kam.position;
        // ±açılı kareyle aynı alanda disk; ayçiçeği dizilişi, her atışta rastgele döner
        float yaricap = pelletSpreadAngle * (CiftAtis ? ciftSacilma : 1f) * 2f / Mathf.Sqrt(Mathf.PI);
        float donus = Random.value * 360f;
        float guc = CiftAtis ? ciftGuc : 1f;
        // desen SapmaliYon'dan geçmediği için boss kükremesinin korkusu pompalıyı etkilemiyordu: desenin merkezi korku kadar sapar (korku yokken tam ileri)
        Vector3 merkez = desenliSacma ? SapmaliYon(0f) : kam.forward;
        // tepki payı tek namlunun saçma sayısına göre: çiftte zombi iki kat savrulur
        vurusPayi = 1f / Mathf.Max(1, pelletCount);
        // önce bütün saçmalar atılır (son mermi kamerası toplam hasara bakıyor), sonra işlenir
        var yonler = new Vector3[sacma];
        var vurdu = new bool[sacma];
        var isabetler = new RaycastHit[sacma];
        for (int i = 0; i < sacma; i++)
        {
            Vector3 sacmaYonu;
            if (desenliSacma)
            {
                float r = yaricap * Mathf.Sqrt((i + 0.5f) / sacma);
                float a = (donus + i * 137.508f) * Mathf.Deg2Rad;
                float yatay = r * Mathf.Cos(a) + Random.Range(-desenSapmasi, desenSapmasi);
                float dikey = r * Mathf.Sin(a) + Random.Range(-desenSapmasi, desenSapmasi);
                sacmaYonu = Quaternion.AngleAxis(dikey, kam.right) * (Quaternion.AngleAxis(yatay, kam.up) * merkez);
            }
            else sacmaYonu = SapmaliYon(pelletSpreadAngle);
            yonler[i] = sacmaYonu;
            vurdu[i] = Physics.Raycast(kaynak, sacmaYonu, out isabetler[i], menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
        SacmaOnKontrol(kaynak, yonler, vurdu, isabetler, guc);
        for (int i = 0; i < sacma; i++)
        {
            if (vurdu[i])
            {
                IsabetIsle(isabetler[i], kaynak, yonler[i], guc);
                IzCiz(isabetler[i].point);
            }
            else IzCiz(kaynak + yonler[i] * menzil);
        }
        vurusPayi = 1f;
        // her zombiye kaç saçma geldiyse ona göre tek tepki
        TopluUygula(pelletCount);

        KovanCikar(kovanNoktasi, benimCam.transform.forward);
        if (CiftAtis) KovanCikar(kovanNoktasi == Olu_Kovan_Point ? Olu_Kovan_Point2 : Olu_Kovan_Point, benimCam.transform.forward);
    }
}
