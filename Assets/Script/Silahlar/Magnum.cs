using UnityEngine;
using StarterAssets;

// magnuma özel: bilekten kalkan ağır tek atış, ardından horozun kurulma tıkı
public class Magnum : SilahTemel
{
    [Header("Sekme (Spread)")]
    public FirstPersonController playerController;
    public float spreadAngle = 2.5f;

    [Header("Magnum Sesleri")]
    public AudioSource MermiKovanSesi;
    [Tooltip("Atistan bu kadar sn sonra horoz kurulur (tik sesi): ates hazir olmadan hemen once. 0 = yok.")]
    public float horozZamani = 0.42f;
    [Range(0f, 1f)] public float horozSesi = 0.35f;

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

    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 3f, dikeyRastgele = 0.3f, yatay = 0.12f, toparlanma = 0.88f, darbe = 0.9f, darbeYatma = 0.9f,
        kameraVurusSuresi = 0.025f, kameraToparlanmaSuresi = 0.06f, kameraGecikme = 0.05f, fovVurus = 1.3f, konumVurus = 0.012f,
        geri = 0.03f, yukari = 0.007f, aci = 9f, yanAci = 0.4f, yatma = 2.2f, vurusSuresi = 0.03f, oturmaSuresi = 0.32f, sekme = 0.3f,
        merkez = new Vector3(0.246f, -0.204f, 0.615f),
        birikimArtisi = 0.2f, birikimGeri = 0.008f, birikimAci = 2.5f,
        namluBoyu = 1.1f, izAraligi = 1, izBoyu = 0.46f,
    };
    protected override GeriTepme Tepme => tepme;
    protected override float SesPerdeSapmasi => 0.03f;
    protected override float YansimaSesi => 0.22f;
    protected override float YatmaYonu => 1f;
    protected override float IzHizi => 500f;
    protected override float AtesTamponu => 0.15f;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 12f, kafaSavrulma = 16f, itme = 0f, olumItmesi = 0.4f, olumSavrulma = 18f,
        sendeleme = 0.2f, sendelemeHizi = 0.35f, donma = 0.045f, isaretAgirligi = 0.75f,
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

    protected override bool SarjorSonundaKilidiAc => false;

    // tambur kovanlari: SilahModelKurulum her kovan dugumune "Kovan" cocugu koydu (dugumleri sarjor klibi oynatiyor)
    Transform[] kovanlar;
    Renderer[] kovanCizim;
    Vector3[] kovanKonum;
    Quaternion[] kovanDonus;
    Vector3[] kovanSavrulma;
    Vector3 yildizTabanKonum;
    float sarjorKlipBoyu = 2.75f;
    bool doldurmaYazdi;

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
        if (kovanlar == null || yildiz == null) return;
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

    // horoz ve tambur: animatör bunlara yazmıyor, her karede tabandan yeniden kuruyoruz
    protected override void LateUpdate()
    {
        base.LateUpdate();
        BosaltmaDoldurma();
        if (!mekanikHareket || horoz == null) return;
        float t = Time.time - atisAni;
        float bitis = Mathf.Max(kurmaBaslangici + 0.01f, horozZamani);
        float kurulu, tur;
        if (t < 0.02f) { kurulu = 1f - t / 0.02f; tur = 0f; }            // horoz düşüyor
        else if (t < kurmaBaslangici) { kurulu = 0f; tur = 0f; }
        else if (t < bitis)
        {
            float u = (t - kurmaBaslangici) / (bitis - kurmaBaslangici);
            u = u * u * (3f - 2f * u);
            kurulu = u; tur = u;
        }
        else { kurulu = 1f; tur = 0f; }                                  // tambur bir yuva döndü: görünüş aynı
        horoz.localRotation = horozTaban * Quaternion.Euler(-horozAcisi * kurulu, 0f, 0f);
        Quaternion donus = Quaternion.Euler(0f, 0f, -60f * tur);
        if (tambur != null) tambur.localRotation = tamburTaban * donus;
        if (yildiz != null) yildiz.localRotation = yildizTaban * donus;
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
    }

    public override void SilahiBirak()
    {
        horozAni = -1f;
        base.SilahiBirak();
    }

    protected override void EkGirdi(bool durdu)
    {
        // şarjör değişiyorsa horoz tıkı ve tambur dönüşü onun üstüne binmesin
        if (SarjorDegisiyor) { horozAni = -1f; atisAni = -10f; return; }
        if (horozAni < 0f || Time.time < horozAni) return;
        horozAni = -1f;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null && kalanMermi > 0) SesCalar.Cal2B(k.magnumHoroz, horozSesi);
    }

    public override void AtesEt()
    {
        AtesBaslat(true);

        TekAtis(SapmaliYon(spreadAngle * HareketPayi()));
        horozAni = horozZamani > 0f ? Time.time + horozZamani : -1f;
        atisAni = Time.time;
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
