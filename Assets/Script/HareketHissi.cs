using StarterAssets;
using UnityEngine;

// hareket hissi (21.11, kullanıcı: "move hissiyatı soyut değil hissedilir olsun"): kamera adımla salınır (iki adımda bir iniş, yana kayma, yatma),
// her basışta küçük bir darbe ve ayak sesi aynı anda; koşuya geçişte öne dalış, durunca oturma, dönerken hafif yatma, inişte çöküş;
// yorgun / yavaşken daha ağır ve seyrek adım; dururken nefes. KameraTepmesi.EkDarbe / EkKonum üzerinden kamera hedefine yazılır (nişan kaymaz).
// Silah salınımı (SilahSalinim) ve ayak sesi (OyuncuAdimSesi) aynı adım fazını kullanır. GameManager.Start oyuncuya ekler
[DefaultExecutionOrder(-10)]
public class HareketHissi : MonoBehaviour
{
    public static HareketHissi Etkin { get; private set; }
    // adım fazı (radyan): bir tam döngü iki adım, basışlar pi/2 ve 3pi/2'de
    public float Faz { get; private set; }
    public int AdimSayisi { get; private set; }
    public float Hareket { get; private set; }
    public Vector3 SonKonum { get; private set; }
    public Vector3 SonAci { get; private set; }
    // son inişin havada süresi ve çöküş gücü (test)
    public float SonHavadaSure { get; private set; }
    public float SonInisGucu { get; private set; }

    [Header("Adim (dongu / sn: bir dongu iki adim)")]
    public float yurumeFrekansi = 1.45f, kosuFrekansi = 1.95f;
    public float yurumeDikey = 0.022f, kosuDikey = 0.05f;
    public float yurumeYan = 0.011f, kosuYan = 0.02f;
    public float yurumeYatma = 0.55f, kosuYatma = 1.4f;
    [Tooltip("Her basista kameraya inen darbe (metre) ve egim (derece).")]
    public float basisKonum = 0.009f, basisEgim = 0.3f;

    [Header("Gecisler")]
    public float kosuDalisEgim = 1.1f, kosuDalisKonum = 0.02f;
    public float durusKonum = 0.014f, durusEgim = 0.5f;
    public float inisKonum = 0.05f, inisEgim = 2.4f;
    [Tooltip("Donus hizina gore yatma (derece / (derece/sn)) ve siniri (derece).")]
    public float donusYatma = 0.0035f, azamiDonusYatma = 1.3f;

    [Header("Yay")]
    public float yayFrekansi = 7f;
    [Range(0.3f, 1f)] public float yaySonumu = 0.75f;
    [Tooltip("Inis cokusu daha agir ve uzun: kendi yayi (Hz).")]
    public float inisYayFrekansi = 4f;
    float inisYay, inisYayHiz, nefesFaz;

    FirstPersonController fpc;
    CharacterController cc;
    KameraTepmesi tepme;
    OyuncuAdimSesi adimSesi;
    Transform kameraHedef;
    Vector3 yayKonum, yayKonumHiz, yayAci, yayAciHiz;
    float oncekiHiz, havadaSure, donusSuzgec, oncekiYaw;
    bool kosuyordu, yerdeydi = true;
    int sonAdimYarim;

    void OnEnable() { Etkin = this; }
    void OnDisable() { if (Etkin == this) Etkin = null; }

    void Start()
    {
        fpc = GetComponent<FirstPersonController>();
        cc = GetComponent<CharacterController>();
        tepme = GetComponent<KameraTepmesi>();
        adimSesi = GetComponent<OyuncuAdimSesi>();
        kameraHedef = fpc != null && fpc.CinemachineCameraTarget != null ? fpc.CinemachineCameraTarget.transform : null;
        oncekiYaw = kameraHedef != null ? kameraHedef.eulerAngles.y : transform.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (fpc == null || tepme == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f || GameManager.isGamePaused) return;
        // dürbünde görüntü büyür: salınım kısılır; genel efekt çarpanına uyar
        float carpan = tepme.efektCarpani / Mathf.Pow(Mathf.Max(1f, Sniper.ZoomOrani), 0.7f);
        Vector3 v = cc != null ? cc.velocity : Vector3.zero;
        v.y = 0f;
        float hiz = v.magnitude;
        bool yerde = fpc.Grounded;
        float hedef = yerde ? Mathf.Clamp01(hiz / Mathf.Max(0.1f, fpc.MoveSpeed)) : 0f;
        Hareket = Mathf.MoveTowards(Hareket, hedef, dt * 5f);
        bool kosu = fpc.Kosuyor;
        float kw = Mathf.Clamp01((hiz - fpc.MoveSpeed * 1.05f) / Mathf.Max(0.5f, fpc.SprintSpeed - fpc.MoveSpeed * 1.05f));
        float yorgun = fpc.Yorgunluk;
        float agir = Mathf.Max(yorgun, fpc.Yavas ? 0.8f : 0f);

        // adım fazı: hıza bağlı tempo; yorgun / yavaşken ağır ve seyrek
        float frekans = Mathf.Lerp(yurumeFrekansi, kosuFrekansi, kw) * Mathf.Lerp(1f, 0.86f, agir) * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(hiz / fpc.MoveSpeed));
        if (Hareket > 0.02f && yerde)
        {
            Faz += dt * Mathf.PI * 2f * frekans;
            int yarim = Mathf.FloorToInt((Faz - Mathf.PI * 0.5f) / Mathf.PI);
            if (yarim != sonAdimYarim)
            {
                sonAdimYarim = yarim;
                Basis(hiz, kw, agir);
            }
        }
        else sonAdimYarim = Mathf.FloorToInt((Faz - Mathf.PI * 0.5f) / Mathf.PI);

        // koşuya geçiş: öne dalış; sert durma: oturma
        if (kosu && !kosuyordu) Vur(new Vector3(0f, -kosuDalisKonum, 0.004f), new Vector3(-kosuDalisEgim, 0f, Random.Range(-0.4f, 0.4f)));
        kosuyordu = kosu;
        if (oncekiHiz > 2.5f && hiz < 0.6f)
        {
            float g = Mathf.Clamp01(oncekiHiz / fpc.SprintSpeed) * 1.5f;
            Vur(new Vector3(0f, -durusKonum * g, 0.006f), new Vector3(-durusEgim * g, 0f, 0f));
        }
        oncekiHiz = hiz;

        // iniş: havada geçen süreye göre çöküş
        if (!yerde) havadaSure += dt;
        else
        {
            if (!yerdeydi && havadaSure > 0.12f)
            {
                // sıradan bir zıplama (~0.35 sn havada) tam çöküş
                float g = Mathf.Clamp01(havadaSure / 0.35f);
                SonHavadaSure = havadaSure; SonInisGucu = g;
                // çöküş yavaş yayda (dizler bükülür), yatma darbesi hızlı yayda
                inisYayHiz -= inisKonum * g * (2f * Mathf.PI * inisYayFrekansi * 1.6f);
                Vur(Vector3.zero, new Vector3(-inisEgim * g * 0.4f, 0f, Random.Range(-1f, 1f) * 0.8f * g));
            }
            havadaSure = 0f;
        }
        yerdeydi = yerde;

        // dönerken hafif yatma
        float yaw = kameraHedef != null ? kameraHedef.eulerAngles.y : transform.eulerAngles.y;
        float donusHizi = Mathf.DeltaAngle(oncekiYaw, yaw) / dt;
        oncekiYaw = yaw;
        donusSuzgec = Mathf.Lerp(donusSuzgec, Mathf.Clamp(donusHizi, -600f, 600f), 1f - Mathf.Exp(-dt * 9f));
        float donusYat = Mathf.Clamp(-donusSuzgec * donusYatma, -azamiDonusYatma, azamiDonusYatma);

        Yay(ref yayKonum, ref yayKonumHiz, dt);
        Yay(ref yayAci, ref yayAciHiz, dt);
        {
            float w = 2f * Mathf.PI * inisYayFrekansi;
            int n = Mathf.CeilToInt(dt / 0.008f);
            float h = dt / n;
            for (int i = 0; i < n; i++) { inisYayHiz += (-w * w * inisYay - 2f * 0.85f * w * inisYayHiz) * h; inisYay += inisYayHiz * h; }
        }

        // adım salınımı: yan kayma sin, iniş cos(2 faz) (her basışta), yatma adımla
        float genlik = Mathf.Lerp(1f, 1.3f, agir) * Hareket;
        float dikey = Mathf.Lerp(yurumeDikey, kosuDikey, kw) * genlik;
        float yan = Mathf.Lerp(yurumeYan, kosuYan, kw) * genlik;
        float yatma = Mathf.Lerp(yurumeYatma, kosuYatma, kw) * genlik;
        Vector3 konum = new Vector3(Mathf.Sin(Faz) * yan, (Mathf.Cos(Faz * 2f) * 0.5f - 0.5f) * dikey, 0f);
        Vector3 aci = new Vector3((Mathf.Cos(Faz * 2f) * 0.5f - 0.5f) * yatma * 0.5f, 0f, Mathf.Sin(Faz) * yatma + donusYat);
        // 12.12 göğüs duyulan nefesle inip kalkar (balta incelemesinde söner); nefes yoksa eski sayaç
        if (OyuncuNefesi.Etkin != null)
        {
            float w = 1f - Hareket;
            w *= w;
            float nefes = w * (1f + 1.6f * OyuncuNefesi.Genlik) * OyuncuNefesi.GorselCarpan;
            float g = OyuncuNefesi.Gogus * 2f - 1f;
            konum.y += g * 0.0025f * nefes;
            aci.x += g * 0.12f * nefes;
        }
        else
        {
            // dururken nefes (yorgunken derin ve hızlı)
            float nefes = (1f - Hareket) * (1f + 2f * yorgun);
            float nefesHizi = Mathf.Lerp(1.6f, 3.2f, yorgun);
            // faz birikir: hız yorgunlukla değişirken Time.time ile çarpınca nefes sıçrıyordu
            nefesFaz += dt * nefesHizi;
            konum.y += Mathf.Sin(nefesFaz) * 0.0025f * nefes;
            aci.x += Mathf.Sin(nefesFaz + 0.4f) * 0.12f * nefes;
        }

        // iniş çöküşü: kamera iner, bakış hafif aşağı
        konum.y += inisYay;
        // EkDarbe.x artı = bakış yukarı (FPC: eğim - darbe.x); iniş, basış, dalış, duruş hepsi bakışı AŞAĞI iter (23.11: işaretler tersti)
        aci.x += inisYay * 45f;
        SonKonum = (konum + yayKonum) * carpan;
        SonAci = (aci + yayAci) * carpan;
        tepme.EkKonum = SonKonum;
        tepme.EkDarbe = SonAci;
    }

    void Basis(float hiz, float kw, float agir)
    {
        AdimSayisi++;
        float g = Mathf.Lerp(0.8f, 1.6f, kw) * Mathf.Lerp(1f, 1.35f, agir);
        Vur(new Vector3(0f, -basisKonum * g, 0f), new Vector3(-basisEgim * g, 0f, (AdimSayisi % 2 == 0 ? 1f : -1f) * 0.15f * g));
        if (adimSesi != null) adimSesi.Adim(hiz);
    }

    // kameraya anlık itki (metre, derece): yaylar yumuşakça geri getirir
    public void Vur(Vector3 konum, Vector3 aci)
    {
        float w = 2f * Mathf.PI * yayFrekansi;
        yayKonumHiz += konum * (w * 1.6f);
        yayAciHiz += aci * (w * 1.6f);
    }

    void Yay(ref Vector3 x, ref Vector3 hiz, float dt)
    {
        float w = 2f * Mathf.PI * yayFrekansi;
        int adim = Mathf.CeilToInt(dt / 0.008f);
        float h = dt / adim;
        for (int i = 0; i < adim; i++)
        {
            hiz += (-w * w * x - 2f * yaySonumu * w * hiz) * h;
            x += hiz * h;
        }
    }
}
