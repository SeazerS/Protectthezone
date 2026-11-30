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
    [Tooltip("Sebekede sonme sirasina eklenir (m cinsinden): buyuk = daha erken soner. Arac farlari / polis tepe lambasi burada erken soner.")]
    public float sebekeOnceligi;
    [Tooltip("Spot isigi olsa da projektor sayilmasin (farlar): sebekede en son sonenlerden olmasin.")]
    public bool projektorDegil;
    [Tooltip("Jeneratorden buna kablo cekilmesin (arac isiklari).")]
    public bool kablosuz;
    // dışarıdan söndürme / titretme (giriş sahnesindeki karartma), 1 = dokunma
    [System.NonSerialized] public float disCarpan = 1f;
    // jeneratör şebekesi (ElektrikSebekesi): savunma düştükçe 0'a iner, onarılınca 1
    [System.NonSerialized] public float sebekeCarpani = 1f;
    // ışık yönetmeni (24.11): lambanın ışık gücü çarpanı (ampul parlaması değişmez)
    [System.NonSerialized] public float isikCarpani = 1f;
    // şu an ne kadar yanıyor (0-1)
    public float Parlaklik { get; private set; }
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
    float sonParlama = -1f;
    bool yanikti;
    bool ilkKare = true;
    float sonCizirti, sonukBaslangic;
    float[] tamYogunluk;
    float tohum;
    static GeceGunduzSistemi gun;
    static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");

    // 25.11: lamba başları yanmıyordu: lambalar statik birleştirilmiş ağda, özellik bloğundaki parlaklık ampule ulaşmıyor, ışık saçan lambanın
    // başı ölü duruyordu (bazı ampul malzemelerinde emisyon anahtarı da kapalı). Her lambaya ampul malzemesinin kendi kopyası takılır, parlaklık
    // doğrudan ona yazılır (varlık dosyası değişmez); uzak LOD seviyelerindeki aynı ampul de aynı kopyayı alır
    readonly System.Collections.Generic.List<Material> parlamaMalzemeleri = new System.Collections.Generic.List<Material>();
    readonly System.Collections.Generic.List<Color> parlamaPayi = new System.Collections.Generic.List<Color>();
    [Tooltip("Yanan fenerin cami ampulun bu kadari parlar.")]
    public float camPayi = 0.35f;

    Material Kopya(Material m)
    {
        var k = new Material(m) { name = m.name + " (" + name + ")" };
        k.EnableKeyword("_EMISSION");
        k.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return k;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Temizle() { kamera = null; gun = null; }

    void ParlamaKur()
    {
        var rs = new System.Collections.Generic.List<Renderer>(parlayanlar);
        var sl = new System.Collections.Generic.List<int>();
        for (int i = 0; i < rs.Count; i++) sl.Add(i < parlayanSira.Length ? parlayanSira[i] : 0);
        var lod = GetComponentInChildren<LODGroup>();
        if (lod != null)
        {
            int n0 = rs.Count;
            foreach (var l in lod.GetLODs())
                foreach (var r in l.renderers)
                {
                    if (r == null || rs.Contains(r)) continue;
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < n0; i++)
                    {
                        if (rs[i] == null) continue;
                        var kms = rs[i].sharedMaterials;
                        if (sl[i] < 0 || sl[i] >= kms.Length) continue;
                        int j = System.Array.IndexOf(ms, kms[sl[i]]);
                        if (j >= 0) { rs.Add(r); sl.Add(j); break; }
                    }
                }
        }
        var kopyalar = new System.Collections.Generic.Dictionary<Material, Material>();
        for (int i = 0; i < rs.Count; i++)
        {
            var r = rs[i];
            if (r == null) continue;
            var ms = r.sharedMaterials;
            int s = sl[i];
            if (s < 0 || s >= ms.Length || ms[s] == null) continue;
            var m = ms[s];
            if (!kopyalar.TryGetValue(m, out var kopya))
            {
                kopya = Kopya(m);
                kopyalar[m] = kopya;
                parlamaMalzemeleri.Add(kopya);
                parlamaPayi.Add(Color.white);
            }
            ms[s] = kopya;
            // fener camı neredeyse opak, gökyüzünü yansıtıp ampulü örtüyor: yanan fenerin camı da sıcak parlar (daha zayıf)
            for (int j = 0; j < ms.Length; j++)
            {
                if (j == s || ms[j] == null) continue;
                string ad = ms[j].name.ToLowerInvariant();
                if (!ad.Contains("glass") && !ad.Contains("cam")) continue;
                if (!kopyalar.TryGetValue(ms[j], out var cam))
                {
                    cam = Kopya(ms[j]);
                    kopyalar[ms[j]] = cam;
                    parlamaMalzemeleri.Add(cam);
                    // cam beyaza kaçmasın: sodyum sarısına çekilir
                    parlamaPayi.Add(new Color(camPayi, camPayi * 0.72f, camPayi * 0.4f, 1f));
                }
                ms[j] = cam;
            }
            r.sharedMaterials = ms;
        }
        parlayanlar = rs.ToArray();
        parlayanSira = sl.ToArray();
    }

    void OnDestroy()
    {
        foreach (var m in parlamaMalzemeleri) if (m != null) Destroy(m);
    }
    void Start()
    {
        if (parlayanlar != null && parlayanlar.Length > 0) ParlamaKur();
        tamYogunluk = new float[isiklar.Length];
        for (int i = 0; i < isiklar.Length; i++) tamYogunluk[i] = isiklar[i] != null ? isiklar[i].intensity : 0f;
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
        k *= Mathf.Max(0f, disCarpan) * Mathf.Max(0f, sebekeCarpani);
        Parlaklik = k;
        Sesler(k);

        for (int i = 0; i < isiklar.Length; i++)
        {
            if (isiklar[i] == null) continue;
            // uzaktaki lambanın ışığı görünmüyor ama her pikselde hesaplanıyordu: uzakta söner, ampul yine parlar
            float m = k > 0.01f ? MesafeCarpani(isiklar[i]) : 0f;
            isiklar[i].intensity = tamYogunluk[i] * k * m * isikCarpani;
            isiklar[i].enabled = k * m > 0.01f;
        }
        // 25.11: parlaklık değişmediyse ampul yeniden yazılmaz; lambanın kendi malzeme kopyasına (her karede bütün lambalar blok yazıyordu)
        if (Mathf.Abs(k - sonParlama) < 0.002f) return;
        sonParlama = k;
        Color e = parlamaRengi * (parlamaGucu * k);
        for (int i = 0; i < parlamaMalzemeleri.Count; i++) if (parlamaMalzemeleri[i] != null) parlamaMalzemeleri[i].SetColor(EmisyonId, new Color(e.r * parlamaPayi[i].r, e.g * parlamaPayi[i].g, e.b * parlamaPayi[i].b, 1f));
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
        // son mermi kamerası hedefe uçarken de tam (25.11: uzaktaki zombinin çevresindeki lambalar sönük kalıyordu)
        if (!mesafeKirpma || isikMesafesi <= 0f || GirisSahnesi.Oynuyor || SonVurusKamerasi.Suruyor) return 1f;
        if (kamera == null)
        {
            Camera c = Camera.main;
            if (c == null) return 1f;
            kamera = c.transform;
        }
        float uzak = Vector3.Distance(kamera.position, l.transform.position) - l.range;
        return Mathf.Clamp01(Mathf.InverseLerp(isikMesafesi, isikMesafesi - 15f, uzak));
    }

    // ampulün yeri: ışık varsa o, yoksa parlayan parçanın ortası, o da yoksa direğin tepesi (şebeke kablosu buraya bağlanır)
    public Vector3 AmpulNoktasi
    {
        get
        {
            if (isiklar != null) foreach (Light l in isiklar) if (l != null) return l.transform.position + Vector3.up * 0.12f;
            if (parlayanlar != null) foreach (Renderer r in parlayanlar) if (r != null) return r.bounds.center;
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return transform.position + Vector3.up * 3f;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return new Vector3(b.center.x, b.max.y - 0.2f, b.center.z);
        }
    }

    // projektör / jeneratöre bağlı ışık: şebekede en son söner
    public bool Projektor
    {
        get
        {
            if (projektorDegil) return false;
            if (hepYanik) return true;
            if (isiklar != null) foreach (Light l in isiklar) if (l != null && l.type == LightType.Spot) return true;
            return false;
        }
    }

    float Titreme()
    {
        float t = Time.time * 7f + tohum;
        float n = Mathf.PerlinNoise(t, tohum);
        if (Mathf.PerlinNoise(Time.time * 0.6f, tohum + 3f) < 0.28f) return n < 0.55f ? 0.04f : 0.55f;
        return Mathf.Lerp(0.78f, 1.05f, n);
    }
}
