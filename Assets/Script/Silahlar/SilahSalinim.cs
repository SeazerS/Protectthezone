using StarterAssets;
using UnityEngine;

// silah eli: bakınca hafif gecikir, yürürken sallanır, inişte çöker (kamera -> SilahSalinim -> SilahKoku)
public class SilahSalinim : MonoBehaviour
{
    [Header("Bakis gecikmesi")]
    [Tooltip("Kamera donus hizina (derece/sn) gore silahin ters yone kaymasi: metre / (derece/sn).")]
    public float bakisKonum = 0.00006f;
    [Tooltip("Ayni sekilde donmesi: derece / (derece/sn).")]
    public float bakisAci = 0.012f;
    public float bakisYatma = 0.009f;
    [Tooltip("Ust sinir: konum (metre) ve aci (derece).")]
    public float azamiKonum = 0.02f;
    public float azamiAci = 3.5f;
    [Tooltip("Silahin kamerayi yakalama hizi (1/sn).")]
    public float yakalama = 11f;

    [Header("Yurume")]
    [Tooltip("Adim frekansi (adim/sn) yurumede; kosuda 1.3 kati.")]
    public float adimFrekansi = 1.85f;
    public float adimKonum = 0.0065f;
    public float adimAci = 0.5f;
    [Tooltip("Durunca ufak nefes salinimi (metre).")]
    public float nefesKonum = 0.001f;

    [Header("Inis")]
    public float inisCokmesi = 0.035f;
    public float inisSertligi = 160f;
    public float inisSonumu = 14f;

    // 18.11: shift ile koşu pozu: silah tutuş yerinin çevresinde döner, göğse doğru iner (namlu sola-aşağı), adımlar büyür, görüş biraz açılır
    [Header("Kosu (shift)")]
    [Tooltip("Donme merkezi kamera uzayinda (sag el tutusu civari, metre).")]
    public Vector3 kosuMerkez = new Vector3(0.16f, -0.2f, 0.35f);
    [Tooltip("Kosu pozunda kayma (metre) ve donus (derece: asagi egim, sola donus, yatma).")]
    public Vector3 kosuKayma = new Vector3(-0.02f, -0.02f, -0.03f);
    public Vector3 kosuAci = new Vector3(0f, -24f, 26f);
    [Tooltip("Kosuda adim frekansi / genligi carpani.")]
    public float kosuAdimFrekansi = 1.45f, kosuAdimGenligi = 2.4f;
    [Tooltip("Kosarken gorus acisi ne kadar acilir (derece).")]
    public float kosuFov = 6f;
    float kosuAgirlik;
    // balta kolları kamera uzayında kendi pozunu kuruyor: aynı koşu dönüşünü oradan uygular
    public static float KosuAgirligi { get; private set; }
    public static SilahSalinim Etkin { get; private set; }
    // test: koşu ağırlığını zorla (-1 = kapalı)
    public static float TestKosu = -1f;

    // kamera uzayındaki bir pozu (balta kolları) silahın bu karedeki yerine taşır, koşu ağırlığı kadar: yürürken balta eskisi gibi
    // kameraya sabit, koşarken silahlarla aynı poz ve adım
    public void KosuDonusu(ref Vector3 konum, ref Quaternion donus, ref Vector3 dirsek)
    {
        float w = KosuAgirligi;
        if (w <= 0.001f) return;
        Vector3 lp = transform.localPosition;
        Quaternion lr = transform.localRotation;
        konum = Vector3.Lerp(konum, lp + lr * konum, w);
        donus = Quaternion.Slerp(donus, lr * donus, w);
        dirsek = Vector3.Slerp(dirsek, lr * dirsek, w);
    }

    void OnDestroy() { if (Etkin == this) { Etkin = null; KosuAgirligi = 0f; } }

    FirstPersonController fps;
    CharacterController govde;
    Transform kamera;
    Quaternion oncekiKamera;
    Vector2 donusHizi;
    Vector2 bakisSuzgec;
    float faz, nefesFaz, hareket, inis, inisHiz, havadaSure;
    bool kuruldu;

    void Start()
    {
        kamera = transform.parent;
        fps = FindObjectOfType<FirstPersonController>();
        govde = fps != null ? fps.GetComponent<CharacterController>() : null;
        if (kamera != null) oncekiKamera = kamera.rotation;
        kuruldu = true;
        Etkin = this;
    }

    void LateUpdate()
    {
        if (!kuruldu || kamera == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        // dürbünde model gizli; yine de kıs
        float carpan = 1f / Mathf.Max(1f, Sniper.ZoomOrani);

        // kamera dönüş hızı (yaw, pitch) derece/sn
        Quaternion q = kamera.rotation;
        // fark kameranın kendi ekseninde: dünya ekseninde alınınca yukarı-aşağı bakış gecikmesi sadece kuzeye bakarken doğruydu (doğu / batıda yok, güneyde ters)
        Quaternion fark = Quaternion.Inverse(oncekiKamera) * q;
        oncekiKamera = q;
        Vector3 e = fark.eulerAngles;
        float yaw = Mathf.DeltaAngle(0f, e.y) / dt;
        float pitch = Mathf.DeltaAngle(0f, e.x) / dt;
        donusHizi = new Vector2(Mathf.Clamp(yaw, -900f, 900f), Mathf.Clamp(pitch, -900f, 900f));
        bakisSuzgec = Vector2.Lerp(bakisSuzgec, donusHizi, 1f - Mathf.Exp(-yakalama * dt));

        Vector3 konum = new Vector3(-bakisSuzgec.x * bakisKonum, bakisSuzgec.y * bakisKonum * 0.7f, 0f);
        konum = Vector3.ClampMagnitude(konum, azamiKonum);
        Vector3 aci = new Vector3(bakisSuzgec.y * bakisAci * 0.7f, -bakisSuzgec.x * bakisAci, bakisSuzgec.x * bakisYatma);
        aci = Vector3.ClampMagnitude(aci, azamiAci);

        // yürüme: gerçek hız
        float hiz = 0f;
        bool yerde = fps == null || fps.Grounded;
        if (govde != null)
        {
            Vector3 v = govde.velocity;
            v.y = 0f;
            hiz = v.magnitude;
        }
        float hedefHareket = yerde && fps != null ? Mathf.Clamp01(hiz / Mathf.Max(0.1f, fps.MoveSpeed)) : 0f;
        hareket = Mathf.MoveTowards(hareket, hedefHareket, dt * 4f);
        // koşu pozu: girerken biraz yavaş, ateşe / nişana dönerken hızlı
        bool kosuyor = fps != null && fps.Kosuyor;
        float hedefKosu = TestKosu >= 0f ? TestKosu : kosuyor ? 1f : 0f;
        kosuAgirlik = TestKosu >= 0f ? TestKosu : Mathf.MoveTowards(kosuAgirlik, hedefKosu, dt * (hedefKosu > kosuAgirlik ? 4.5f : 9f));
        float kw = kosuAgirlik * kosuAgirlik * (3f - 2f * kosuAgirlik);
        KosuAgirligi = kw;
        float kosu = Mathf.Lerp(fps != null && hiz > fps.MoveSpeed * 1.15f ? 1.3f : 1f, kosuAdimFrekansi, kw);
        // kamera salınımı ve ayak sesiyle aynı adım (HareketHissi, 21.11); yoksa kendi sayacı
        if (HareketHissi.Etkin != null) faz = HareketHissi.Etkin.Faz;
        else faz += dt * Mathf.PI * 2f * adimFrekansi * kosu * Mathf.Max(0.3f, hareket);
        float yanGenlik = adimKonum * hareket * kosu * Mathf.Lerp(1f, kosuAdimGenligi, kw);
        konum.x += Mathf.Sin(faz) * yanGenlik * 0.8f;
        konum.y += (Mathf.Cos(faz * 2f) * 0.5f - 0.5f) * yanGenlik;
        aci.z += Mathf.Sin(faz) * adimAci * hareket * Mathf.Lerp(1f, 2.6f, kw);
        aci.x += Mathf.Cos(faz * 2f) * adimAci * 0.35f * hareket * Mathf.Lerp(1f, 2.6f, kw);
        // koşarken silah adımla bir sağa bir sola savrulur
        aci.y += Mathf.Sin(faz) * 2.2f * kw * hareket;
        if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.KosuFov = kosuFov * kw;
        // yorgunken nefes derin ve hızlı (19.11: koşu yorgunluğu)
        float yorgun = fps != null ? fps.Yorgunluk : 0f;
        if (OyuncuNefesi.Etkin != null)
        {
            // 12.12 silah da duyulan nefesle oynar; ayrı sayaç yok, balta incelemesinde söner
            float g = (OyuncuNefesi.Gogus * 2f - 1f) * OyuncuNefesi.GorselCarpan, d = OyuncuNefesi.Genlik;
            konum.y += g * nefesKonum * Mathf.Lerp(1f - hareket, 3.5f, d);
            aci.x -= g * 0.35f * d;
        }
        else
        {
            // faz birikir: hız yorgunlukla değişirken Time.time ile çarpınca geçiş boyunca silah titriyordu (HareketHissi'ndeki kamera nefesiyle aynı düzeltme)
            nefesFaz += dt * Mathf.Lerp(1.3f, 2.6f, yorgun);
            konum.y += Mathf.Sin(nefesFaz) * nefesKonum * Mathf.Lerp(1f - hareket, 3.5f, yorgun);
            aci.x += Mathf.Sin(Time.time * 2.6f) * 0.35f * yorgun;
        }

        // iniş: havada geçen süreye göre çöküş, yay ile toparlanır
        if (!yerde) havadaSure += dt;
        else if (havadaSure > 0.08f)
        {
            inisHiz -= inisCokmesi * Mathf.Clamp01(havadaSure / 0.5f) * 30f;
            havadaSure = 0f;
        }
        else havadaSure = 0f;
        float ivme = -inisSertligi * inis - inisSonumu * inisHiz;
        inisHiz += ivme * dt;
        inis += inisHiz * dt;
        konum.y += inis;
        aci.x += inis * 60f;

        // koşu pozu tutuşun çevresinde: önce sallanma, üstüne koşu dönüşü
        Quaternion salinim = Quaternion.Euler(aci * carpan);
        Vector3 yer = konum * carpan;
        if (kw > 0.001f)
        {
            Quaternion r = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(kosuAci), kw);
            yer = kosuMerkez + r * (yer - kosuMerkez) + kosuKayma * kw;
            salinim = r * salinim;
        }
        transform.localPosition = yer;
        transform.localRotation = salinim;
    }
}
