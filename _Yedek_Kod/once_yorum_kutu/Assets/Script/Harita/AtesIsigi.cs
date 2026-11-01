using UnityEngine;

// Karantina Sokagi: varil atesinin titreyen turuncu isigi.
[RequireComponent(typeof(Light))]
public class AtesIsigi : MonoBehaviour
{
    public float temelYogunluk = 2.4f;
    public float oynama = 0.9f;
    public float hiz = 9f;
    [Tooltip("Isik kaynaginin alevle birlikte hafifce kaymasi (metre).")]
    public float kayma = 0.06f;

    Light isik;
    float tohum;
    Vector3 baslangic;

    void Start()
    {
        isik = GetComponent<Light>();
        tohum = Random.value * 50f;
        baslangic = transform.localPosition;
    }

    void Update()
    {
        float t = Time.time * hiz;
        float n = Mathf.PerlinNoise(t, tohum) * 0.7f + Mathf.PerlinNoise(t * 2.3f, tohum + 7f) * 0.3f;
        isik.intensity = Mathf.Max(0f, temelYogunluk + (n - 0.5f) * 2f * oynama);
        transform.localPosition = baslangic + new Vector3(Mathf.PerlinNoise(t * 0.5f, tohum + 1f) - 0.5f, 0f,
                                                           Mathf.PerlinNoise(t * 0.5f, tohum + 2f) - 0.5f) * (2f * kayma);
    }
}
