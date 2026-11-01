using UnityEngine;
using UnityEngine.Rendering;

// ortam ışığını gök / zemin geçişine çeviriyor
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
        Color c = RenderSettings.ambientSkyColor;
        if (!yazildi || c != sonYazilan)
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
        float k = Mathf.Abs(gece - 0.5f) * 2f;
        RenderSettings.reflectionIntensity = Mathf.Lerp(gunduzYansimaGucu, geceYansimaGucu, gece) * Mathf.Lerp(0.35f, 1f, k);
    }
}
