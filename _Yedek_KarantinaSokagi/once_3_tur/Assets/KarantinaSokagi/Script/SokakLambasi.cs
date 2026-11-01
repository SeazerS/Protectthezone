using UnityEngine;

// Karantina Sokagi: gece olunca yanan sokak lambasi / projektor. Gece agirligini GeceGunduzSistemi'nden okur,
// isiklarin Inspector'daki yogunlugunu "tam yanik" deger kabul eder.
public class SokakLambasi : MonoBehaviour
{
    public Light[] isiklar = new Light[0];
    [Tooltip("Ampul/cam gibi gece parlayan yuzeyler (renderer + o renderer'daki malzeme sirasi).")]
    public Renderer[] parlayanlar = new Renderer[0];
    public int[] parlayanSira = new int[0];
    public Color parlamaRengi = new Color(1f, 0.72f, 0.42f);
    public float parlamaGucu = 3f;
    [Tooltip("Gece agirligi bu degeri gecince yanar (0 = gunduz, 1 = tam gece).")]
    [Range(0f, 1f)] public float yanmaEsigi = 0.4f;
    [Tooltip("Bozuk lamba: titrer, ara sira soner.")]
    public bool titrek;
    [Tooltip("Gunduz de yanar (jeneratore bagli projektorler gibi).")]
    public bool hepYanik;

    float[] tamYogunluk;
    MaterialPropertyBlock mpb;
    float tohum;
    static GeceGunduzSistemi gun;
    static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        tamYogunluk = new float[isiklar.Length];
        for (int i = 0; i < isiklar.Length; i++) tamYogunluk[i] = isiklar[i] != null ? isiklar[i].intensity : 0f;
        mpb = new MaterialPropertyBlock();
        tohum = Random.value * 100f;
        if (gun == null) gun = FindObjectOfType<GeceGunduzSistemi>();
        Uygula();
    }

    void Update() => Uygula();

    void Uygula()
    {
        float gece = hepYanik ? 1f : (gun != null ? gun.GeceAgirligi : 1f);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yanmaEsigi - 0.15f, yanmaEsigi + 0.15f, gece));
        if (titrek && k > 0f) k *= Titreme();

        for (int i = 0; i < isiklar.Length; i++)
        {
            if (isiklar[i] == null) continue;
            isiklar[i].intensity = tamYogunluk[i] * k;
            isiklar[i].enabled = k > 0.01f;
        }
        for (int i = 0; i < parlayanlar.Length; i++)
        {
            if (parlayanlar[i] == null) continue;
            int sira = i < parlayanSira.Length ? parlayanSira[i] : 0;
            parlayanlar[i].GetPropertyBlock(mpb, sira);
            mpb.SetColor(EmisyonId, parlamaRengi * (parlamaGucu * k));
            parlayanlar[i].SetPropertyBlock(mpb, sira);
        }
    }

    float Titreme()
    {
        float t = Time.time * 7f + tohum;
        float n = Mathf.PerlinNoise(t, tohum);
        // ara sira bir an tamamen soner, sonra kendini toplar
        if (Mathf.PerlinNoise(Time.time * 0.6f, tohum + 3f) < 0.28f) return n < 0.55f ? 0.04f : 0.55f;
        return Mathf.Lerp(0.78f, 1.05f, n);
    }
}
