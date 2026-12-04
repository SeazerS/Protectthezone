using UnityEngine;

// silahın zombiye vuruşta bıraktığı his: savrulma, itme, sendeleme, öldürünce kısa duraklama
[System.Serializable]
public class VurusHissi
{
    [Header("Zombi tepkisi")]
    [Tooltip("Govdenin kursun yonune savrulmasi (derece). Pompalida tum sacmalarin toplami.")]
    public float savrulma = 4f;
    [Tooltip("Kafa vurusunda basin ek savrulmasi (derece).")]
    public float kafaSavrulma = 8f;
    [Tooltip("Canliyken geri itme (metre). Pompalida tum sacmalarin toplami.")]
    public float itme = 0f;
    [Tooltip("Oldurunce govdenin geri savrulmasi (metre) ve ek egilme (derece).")]
    public float olumItmesi = 0.25f;
    public float olumSavrulma = 10f;
    [Tooltip("Sendeleme: bu kadar sn yuruyus hizi su orana iner (0 = yok).")]
    public float sendeleme = 0f;
    [Range(0.1f, 1f)] public float sendelemeHizi = 0.5f;
    [Tooltip("Itme ve savrulma bu mesafeye kadar tam (metre), ikincisinde en aza iner (pompali). 0 = mesafe etkisi yok.")]
    public Vector2 mesafe = Vector2.zero;
    [Range(0f, 1f)] public float uzaktaPay = 0.3f;

    [Tooltip("Vurulan zombinin animasyonu bu kadar sn donar (vurus karesi); oldurunce de donup sonra duser. 0 = yok.")]
    public float donma = 0f;

    [Header("Seri isabet (02.12, taramali)")]
    [Tooltip("Ayni zombiye 0.4 sn arayla bu kadar ardisik isabet onu sarsar (iri savrulma + kisa sendeleme, sonra 1.4 sn bekler). 0 = yok.")]
    public int seriEsik = 0;
    public float seriSavrulma = 7f;
    public float seriSendeleme = 0.25f;
    [Range(0.1f, 1f)] public float seriSendelemeHizi = 0.65f;

    [Header("Oyuncuya his")]
    [Tooltip("Oldurucu vurusta tum oyun bir anlik agirlasir (sn); kafadan oldurunce ikincisi. Sadece sniper icin.")]
    public float durdurma = 0f;
    public float kafaDurdurma = 0f;
    [Tooltip("Vurus isaretinin agirligi (0 = ince, 1 = iri ve uzun).")]
    [Range(0f, 1f)] public float isaretAgirligi = 0.3f;

    public float MesafePayi(float m)
    {
        if (mesafe.y <= mesafe.x || mesafe.y <= 0f) return 1f;
        return Mathf.Lerp(1f, uzaktaPay, Mathf.InverseLerp(mesafe.x, mesafe.y, m));
    }
}
