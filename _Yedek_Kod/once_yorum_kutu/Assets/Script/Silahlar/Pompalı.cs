using System.Collections;
using Cinemachine;
using UnityEngine;

// Ortak davranis SilahTemel'de (geri tepme, namlu efekti dahil). Burada sadece pompaliya ozel kisimlar:
// sacmalar ve ekran sarsintisi.
public class Pompalı : SilahTemel
{
    Cinemachine3rdPersonFollow the3rd;

    [Header("Sacma (Pellet)")]
    public int pelletCount = 6;
    public float pelletSpreadAngle = 3f;

    [Header("Pompali")]
    public GameObject Olu_Kovan_Point2;
    public CinemachineVirtualCamera VirtualCam;

    // Eskiden: namlu 2.5 derece kalkip 4.5 cm geri gidiyordu, kamera hic oynamiyordu (cok hafif). Simdi omuza sert
    // vurus: silah + kollar 7.5 cm geri, namlu 8 derece kalkar ve hafif yatar; nisan ~4 derece kalkip cogu geri iner,
    // kamera kisa bir darbeyle sarsilir.
    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 3f, dikeyRastgele = 0.5f, yatay = 0.8f, toparlanma = 0.8f, darbe = 0.7f, darbeYatma = 0.3f,
        geri = 0.075f, yukari = 0.012f, aci = 8f, yanAci = 0.8f, yatma = 1.2f, vurusSuresi = 0.05f, oturmaSuresi = 0.45f,
        merkez = new Vector3(0.247f, -0.413f, 0.296f),
        namluBoyu = 1.45f, izAraligi = 3, izBoyu = 0.3f,
    };
    protected override GeriTepme Tepme => tepme;

    protected override void Start()
    {
        base.Start();
        if (VirtualCam != null)
        {
            the3rd = VirtualCam.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        }
    }

    // Eskiden her atista omuz kamerasi rastgele +-5 cm sallaniyordu (kamera darbesinin ustune ekran titriyordu);
    // simdi cok hafif ve kisa (0 = hic sarsinti).
    [Tooltip("Atis aninda omuz kamerasinin rastgele sarsilma genligi (metre); 0 = kapali.")]
    public float ekranSarsintisi = 0.01f;

    protected override void AtesSonrasi()
    {
        if (the3rd != null && ekranSarsintisi > 0f) StartCoroutine(ScreenShake(0.06f, ekranSarsintisi));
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

        GameObject kovanNoktasi = (kalanMermi / 2 >= 1) ? Olu_Kovan_Point : Olu_Kovan_Point2;

        Vector3 kaynak = benimCam.transform.position;
        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 sacmaYonu = SapmaliYon(pelletSpreadAngle);
            if (Physics.Raycast(kaynak, sacmaYonu, out RaycastHit hit, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                IsabetIsle(hit, kaynak, sacmaYonu);
                IzCiz(hit.point);
            }
            else IzCiz(kaynak + sacmaYonu * menzil);
        }

        // Her atista TEK kovan (eskiden sacma basina bir tane cikiyordu).
        KovanCikar(kovanNoktasi, benimCam.transform.forward);
    }
}
