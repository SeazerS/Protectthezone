using UnityEngine;
using UnityEngine.Rendering;

// Karantina Sokagi: GeceGunduzSistemi her karede tek renkli (Flat) ortam isigi yaziyor. Bu bilesen ayni rengi
// gok / ufuk / zemin degradesine cevirir: yukari bakan yuzeyler biraz aydinlik, yere yakin yuzeyler koyu kalir.
// Ayrica yansima kaynagini gokyuzu kuplerine baglar: sahnede isik pisirilmedigi icin varsayilan yansima bos (siyah)
// kaliyordu, bu da metal / cam yuzeyleri kapkara gosteriyordu.
// GeceGunduzSistemi'ne dokunmaz, onun Update'inden sonra (LateUpdate) calisir.
public class OrtamIsigiUyumu : MonoBehaviour
{
    public float gokCarpani = 1.15f;
    public float ufukCarpani = 0.85f;
    public float zeminCarpani = 0.5f;

    [Header("Yansima")]
    public Cubemap gunduzYansima;
    public Cubemap geceYansima;
    public float gunduzYansimaGucu = 1f;
    public float geceYansimaGucu = 0.7f;

    Color sonYazilan;
    bool yazildi;
    GeceGunduzSistemi gun;

    void Start() => gun = FindObjectOfType<GeceGunduzSistemi>();

    void LateUpdate()
    {
        Color c = RenderSettings.ambientSkyColor; // = GeceGunduzSistemi'nin bu kare yazdigi ambientLight
        if (!yazildi || c != sonYazilan)           // kimse yeniden yazmadiysa ust uste carpma
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = c * gokCarpani;
            RenderSettings.ambientEquatorColor = c * ufukCarpani;
            RenderSettings.ambientGroundColor = c * zeminCarpani;
            sonYazilan = RenderSettings.ambientSkyColor;
            yazildi = true;
        }

        if (gunduzYansima == null && geceYansima == null) return;
        float gece = gun != null ? gun.GeceAgirligi : 0f;
        var kup = gece > 0.5f ? (geceYansima != null ? geceYansima : gunduzYansima) : (gunduzYansima != null ? gunduzYansima : geceYansima);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        if (RenderSettings.customReflectionTexture != kup) RenderSettings.customReflectionTexture = kup;
        // gecis aninda (alacakaranlik ortasi) yansima da kisilir, gokyuzu degisimi gibi goze batmaz
        float k = Mathf.Abs(gece - 0.5f) * 2f;
        RenderSettings.reflectionIntensity = Mathf.Lerp(gunduzYansimaGucu, geceYansimaGucu, gece) * Mathf.Lerp(0.35f, 1f, k);
    }
}
