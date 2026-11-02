using UnityEngine;

// gece yanan lambalar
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
    // dışarıdan söndürme / titretme (giriş sahnesindeki karartma), 1 = dokunma
    [System.NonSerialized] public float disCarpan = 1f;
    [Tooltip("Lambanin aydinlattigi alan kameradan bu kadar (m) uzaktaysa isik soner, son 15 m'de yumusakca kisilir; ampul parlamasi kalir. 0 = hep yanar.")]
    public float isikMesafesi = 45f;
    // test icin kapatilabilir
    public static bool mesafeKirpma = true;
    static Transform kamera;

    [Header("Ses (istege bagli)")]
    [Tooltip("Yanikken calan elektrik vizirtisi (3B dongu); sesi lambanin parlakligini izler.")]
    public AudioSource vizilti;
    [Tooltip("Titrek lamba sonup yanarken calan cizirtilar.")]
    public AudioClip[] cizirtilar = new AudioClip[0];

    float viziltiSes;
    bool yanikti;
    bool ilkKare = true;
    float sonCizirti, sonukBaslangic;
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
        if (vizilti != null)
        {
            viziltiSes = vizilti.volume;
            vizilti.volume = 0f;
        }
        Uygula();
    }

    void Update() => Uygula();

    void Uygula()
    {
        float gece = hepYanik ? 1f : (gun != null ? gun.GeceAgirligi : 1f);
        float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yanmaEsigi - 0.15f, yanmaEsigi + 0.15f, gece));
        if (titrek && k > 0f) k *= Titreme();
        k *= Mathf.Max(0f, disCarpan);
        Sesler(k);

        for (int i = 0; i < isiklar.Length; i++)
        {
            if (isiklar[i] == null) continue;
            // uzaktaki lambanın ışığı görünmüyor ama her pikselde hesaplanıyordu: uzakta söner, ampul yine parlar
            float m = k > 0.01f ? MesafeCarpani(isiklar[i]) : 0f;
            isiklar[i].intensity = tamYogunluk[i] * k * m;
            isiklar[i].enabled = k * m > 0.01f;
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

    void Sesler(float k)
    {
        if (vizilti != null)
        {
            vizilti.volume = viziltiSes * k;
            if (k > 0.01f && !vizilti.isPlaying) vizilti.Play();
            else if (k <= 0.01f && vizilti.isPlaying) vizilti.Pause();
        }
        bool yanik = k > 0.3f;
        if (!yanik && yanikti) sonukBaslangic = Time.time;
        if (titrek && !ilkKare && yanik && !yanikti && Time.time - sonukBaslangic > 0.2f && cizirtilar.Length > 0 && Time.time >= sonCizirti)
        {
            sonCizirti = Time.time + Random.Range(2.5f, 6f);
            Vector3 p = isiklar.Length > 0 && isiklar[0] != null ? isiklar[0].transform.position : transform.position;
            SesCalar.Cal(cizirtilar, p, 0.5f, 0.9f, 1.15f, 1.5f, 16f);
        }
        yanikti = yanik;
        ilkKare = false;
    }

    // giriş sinematiğinde hep tam
    float MesafeCarpani(Light l)
    {
        if (!mesafeKirpma || isikMesafesi <= 0f || GirisSahnesi.Oynuyor) return 1f;
        if (kamera == null)
        {
            Camera c = Camera.main;
            if (c == null) return 1f;
            kamera = c.transform;
        }
        float uzak = Vector3.Distance(kamera.position, l.transform.position) - l.range;
        return Mathf.Clamp01(Mathf.InverseLerp(isikMesafesi, isikMesafesi - 15f, uzak));
    }

    float Titreme()
    {
        float t = Time.time * 7f + tohum;
        float n = Mathf.PerlinNoise(t, tohum);
        if (Mathf.PerlinNoise(Time.time * 0.6f, tohum + 3f) < 0.28f) return n < 0.55f ? 0.04f : 0.55f;
        return Mathf.Lerp(0.78f, 1.05f, n);
    }
}
