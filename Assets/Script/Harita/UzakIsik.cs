using UnityEngine;

// süs ışığı (park lambası, telefon kulübesi, trafik lambası): aydınlattığı yer kameradan uzaksa söner
[RequireComponent(typeof(Light))]
public class UzakIsik : MonoBehaviour
{
    [Tooltip("Isigin aydinlattigi alan kameradan bu kadar (m) uzaktaysa soner, son 10 m'de yumusakca kisilir.")]
    public float mesafe = 35f;

    Light isik;
    float tamYogunluk;
    static Transform kamera;

    void Awake()
    {
        isik = GetComponent<Light>();
        tamYogunluk = isik.intensity;
    }

    void LateUpdate()
    {
        if (kamera == null)
        {
            Camera c = Camera.main;
            if (c == null) return;
            kamera = c.transform;
        }
        // giriş sinematiğinde hep tam
        float m = 1f;
        if (SokakLambasi.mesafeKirpma && !GirisSahnesi.Oynuyor && !SonVurusKamerasi.Suruyor)
        {
            float uzak = Vector3.Distance(kamera.position, transform.position) - isik.range;
            m = Mathf.Clamp01(Mathf.InverseLerp(mesafe, mesafe - 10f, uzak));
        }
        isik.intensity = tamYogunluk * m;
        isik.enabled = m > 0.01f;
    }
}
