using UnityEngine;

// F ile el feneri
public class ElFeneri : MonoBehaviour
{
    public KeyCode tus = KeyCode.F;
    [Tooltip("Bos = calisma aninda bu objenin altinda olusturulur.")]
    public Light isik;
    public float parlaklik = 45f;
    public float menzil = 45f;
    public float aci = 46f;
    public Color renk = new Color(1f, 0.95f, 0.86f);
    [Tooltip("Fenerin kamerayi izleme yumusakligi (buyuk = daha siki).")]
    public float takip = 14f;
    public bool basta = false;

    Transform kamera;
    Quaternion donus;

    void Start()
    {
        kamera = Camera.main != null ? Camera.main.transform : transform;
        if (isik == null)
        {
            isik = new GameObject("ElFeneriIsigi").AddComponent<Light>();
            isik.type = LightType.Spot;
            isik.intensity = parlaklik;
            isik.range = menzil;
            isik.spotAngle = aci;
            isik.innerSpotAngle = aci * 0.45f;
            isik.color = renk;
            isik.shadows = LightShadows.Soft;
            isik.shadowStrength = 0.85f;
        }
        isik.transform.SetParent(null, true);
        donus = kamera.rotation;
        isik.enabled = basta;
    }

    void LateUpdate()
    {
        if (!GameManager.isGamePaused && Input.GetKeyDown(tus))
        {
            isik.enabled = !isik.enabled;
            // açınca eski yönden süpürmesin
            if (isik.enabled) donus = kamera.rotation;
            SesKutuphanesi k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal2B(isik.enabled ? k.fenerAc : k.fenerKapa, 0.6f);
        }
        if (!isik.enabled) return;

        donus = Quaternion.Slerp(donus, kamera.rotation, 1f - Mathf.Exp(-takip * Time.deltaTime));
        isik.transform.SetPositionAndRotation(kamera.position + kamera.forward * 0.85f + kamera.right * 0.12f - kamera.up * 0.08f, donus);
    }

    void OnDestroy()
    {
        if (isik != null) Destroy(isik.gameObject);
    }
}
