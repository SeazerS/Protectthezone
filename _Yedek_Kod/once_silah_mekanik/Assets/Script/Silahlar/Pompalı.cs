using System.Collections;
using Cinemachine;
using UnityEngine;

// Ortak davranis SilahTemel'de. Burada sadece pompaliya ozel kisimlar:
// sacmalar, ekran sarsintisi ve geri tepme.
public class Pompalı : SilahTemel
{
    Cinemachine3rdPersonFollow the3rd;

    [Header("Sacma (Pellet)")]
    public int pelletCount = 6;
    public float pelletSpreadAngle = 3f;

    [Header("Pompali")]
    public GameObject Olu_Kovan_Point2;
    public CinemachineVirtualCamera VirtualCam;

    // Eskiden tepme AtesEt klibindeydi: namlu, on eldeki silah kokunden 5.5 derece havaya kalkiyor, arka kisim
    // asagi iniyor, arka el hic kipirdamiyordu. Simdi silah + iki kol tek parca: once omuza dogru geri vurus,
    // arka kabza etrafinda hafif namlu kalkisi, sonra asmasiz yumusak donus. Play'de Inspector'dan ayarlanabilir.
    [Header("Geri Tepme (silah + kollar tek parca)")]
    [Tooltip("Omuza dogru geri itme (metre, tepe degeri).")]
    public float tepmeGeri = 0.045f;
    [Tooltip("Geri itmeyle birlikte hafif yukari kayma (metre).")]
    public float tepmeYukari = 0.004f;
    [Tooltip("Namlu kalkisi (derece). Donme, arka kabzadaki el cevresinde.")]
    public float tepmeAci = 2.5f;
    [Tooltip("Her atista rastgele yana sapma (derece, +-).")]
    public float tepmeYanAci = 0.5f;
    [Tooltip("Her atista rastgele yana yatma (derece, +-).")]
    public float tepmeYatma = 1.2f;
    [Tooltip("Namlu kalkisinin tepeye cikis suresi (sn). Geri vurus bunun ~%70'inde tepe yapar.")]
    public float tepmeVurusSuresi = 0.055f;
    [Tooltip("Dinlenme pozuna oturma suresi (sn). Atis araligindan (0.6 sn) kisa olmali.")]
    public float tepmeOturmaSuresi = 0.5f;
    [Tooltip("Donme merkezi: silahin bagli oldugu kameranin uzayinda (metre). Varsayilan: arka kabzadaki el.")]
    public Vector3 tepmeMerkezi = new Vector3(0.247f, -0.413f, 0.296f);

    Transform tepmeKoku;
    Vector3 kokKonum;
    Quaternion kokDonus;
    float tepmeBaslangic = -1f;
    float tabanOteleme, tabanDonme;      // yeni atis geldiginde zarfin o anki degeri (ziplamasin diye)
    float sonOteleme, sonDonme;
    float atisYan, atisYatma;

    protected override void Start()
    {
        base.Start();
        if (VirtualCam != null)
        {
            the3rd = VirtualCam.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        }

        // Animator'in koku: silah modeli ve kollar bunun cocugu. Klipler koku hic oynatmiyor, dinlenme pozu sabit.
        tepmeKoku = Animatorum != null ? Animatorum.transform : transform;
        kokKonum = tepmeKoku.localPosition;
        kokDonus = tepmeKoku.localRotation;
    }

    protected override void AtesSonrasi()
    {
        if (the3rd != null) StartCoroutine(ScreenShake(.1f, .05f));
    }

    IEnumerator ScreenShake(float duration, float magnitude)
    {
        float elapsed = 0f;
        Vector3 originalOffset = the3rd.ShoulderOffset;

        while (elapsed < duration)
        {
            float x = Random.Range(-magnitude, magnitude);
            float y = Random.Range(-magnitude, magnitude);
            the3rd.ShoulderOffset = originalOffset + new Vector3(x, y, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        the3rd.ShoulderOffset = originalOffset;
    }

    public override void AtesEt()
    {
        AtesBaslat(true);
        TepmeBaslat();

        GameObject kovanNoktasi = (kalanMermi / 2 >= 1) ? Olu_Kovan_Point : Olu_Kovan_Point2;

        Vector3 kaynak = benimCam.transform.position;
        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 sacmaYonu = SapmaliYon(pelletSpreadAngle);
            if (Physics.Raycast(kaynak, sacmaYonu, out RaycastHit hit, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                IsabetIsle(hit, kaynak, sacmaYonu);
            }
        }

        // Her atista TEK kovan (eskiden sacma basina bir tane cikiyordu).
        KovanCikar(kovanNoktasi, benimCam.transform.forward);
    }

    void TepmeBaslat()
    {
        tabanOteleme = sonOteleme;
        tabanDonme = sonDonme;
        atisYan = Random.Range(-tepmeYanAci, tepmeYanAci);
        atisYatma = Random.Range(-tepmeYatma, tepmeYatma);
        tepmeBaslangic = Time.time;
    }

    // Animator'dan sonra: silah + kollarin ortak kokunu dinlenme pozuna gore tasir/dondurur (sert govde).
    void LateUpdate()
    {
        if (tepmeKoku == null || tepmeBaslangic < 0f) return;

        float t = Time.time - tepmeBaslangic;
        float ta = Mathf.Max(0.005f, tepmeVurusSuresi);
        float tau = Mathf.Max(0.005f, tepmeOturmaSuresi / 6f);
        sonOteleme = TepmeZarfi(t, ta * 0.7f, tau * 0.8f, tabanOteleme);
        sonDonme = TepmeZarfi(t, ta, tau, tabanDonme);

        // Zarf ~binde bire inince tam dinlenme pozuna birak ve dur.
        if (t > ta + 9.5f * tau)
        {
            sonOteleme = sonDonme = 0f;
            tepmeBaslangic = -1f;
        }

        // Kamera uzayinda: burun yukari = -x donusu.
        Quaternion q = Quaternion.Euler(-tepmeAci * sonDonme, atisYan * sonDonme, atisYatma * sonDonme);
        Vector3 oteleme = new Vector3(0f, tepmeYukari, -tepmeGeri) * sonOteleme;
        tepmeKoku.localPosition = tepmeMerkezi + q * (kokKonum - tepmeMerkezi) + oteleme;
        tepmeKoku.localRotation = q * kokDonus;
    }

    // 0 -> 1: ta saniyede hizli ama yumusak yukselis (taban'dan baslar), sonra kritik sonumle (1+x)e^-x
    // asmasiz oturma. Tepede egim 0, geri sekme yok.
    static float TepmeZarfi(float t, float ta, float tau, float taban)
    {
        if (t <= 0f) return taban;
        if (t < ta)
        {
            float u = t / ta;
            float yukselis = 0.5f * u * (2f - u) + 0.5f * u * u * (3f - 2f * u);
            return taban + (1f - taban) * yukselis;
        }
        float x = (t - ta) / tau;
        return (1f + x) * Mathf.Exp(-x);
    }
}
