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

    FirstPersonController fps;
    CharacterController govde;
    Transform kamera;
    Quaternion oncekiKamera;
    Vector2 donusHizi;
    Vector2 bakisSuzgec;
    float faz, hareket, inis, inisHiz, havadaSure;
    bool kuruldu;

    void Start()
    {
        kamera = transform.parent;
        fps = FindObjectOfType<FirstPersonController>();
        govde = fps != null ? fps.GetComponent<CharacterController>() : null;
        if (kamera != null) oncekiKamera = kamera.rotation;
        kuruldu = true;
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
        Quaternion fark = q * Quaternion.Inverse(oncekiKamera);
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
        float kosu = fps != null && hiz > fps.MoveSpeed * 1.15f ? 1.3f : 1f;
        faz += dt * Mathf.PI * 2f * adimFrekansi * kosu * Mathf.Max(0.3f, hareket);
        float yanGenlik = adimKonum * hareket * kosu;
        konum.x += Mathf.Sin(faz) * yanGenlik * 0.8f;
        konum.y += (Mathf.Cos(faz * 2f) * 0.5f - 0.5f) * yanGenlik;
        aci.z += Mathf.Sin(faz) * adimAci * hareket;
        aci.x += Mathf.Cos(faz * 2f) * adimAci * 0.35f * hareket;
        konum.y += Mathf.Sin(Time.time * 1.3f) * nefesKonum * (1f - hareket);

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

        transform.localPosition = konum * carpan;
        transform.localRotation = Quaternion.Euler(aci * carpan);
    }
}
