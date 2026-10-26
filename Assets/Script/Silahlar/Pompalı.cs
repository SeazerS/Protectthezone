using System.Collections;
using Cinemachine;
using UnityEngine;

// Ortak davranis SilahTemel'de. Burada sadece pompaliya ozel kisimlar:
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

    protected override void Start()
    {
        base.Start();
        if (VirtualCam != null)
        {
            the3rd = VirtualCam.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        }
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
}
