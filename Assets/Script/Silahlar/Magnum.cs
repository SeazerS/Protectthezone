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

    protected override void Start()
    {
        base.Start();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "hammer") { horoz = t; horozTaban = t.localRotation; }
            else if (t.name == "chamber") { tambur = t; tamburTaban = t.localRotation; }
            else if (t.name == "popper") { yildiz = t; yildizTaban = t.localRotation; }
        }
    }

    // horoz ve tambur: animatör bunlara yazmıyor, her karede tabandan yeniden kuruyoruz
    protected override void LateUpdate()
    {
        base.LateUpdate();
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
