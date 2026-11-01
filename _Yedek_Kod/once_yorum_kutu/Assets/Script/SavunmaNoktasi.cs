using System.Collections.Generic;
using UnityEngine;

// Zombilerin saldirdigi savunma noktasi (jenerator, elektrik kutusu). Dusman.cs bu bilesen varsa zombiyi
// govdenin onune kadar yurutup oyle vurdurur; vurusta kivilcim, metal darbe + elektrik sesi ve kisa bir isik
// cakmasi olur. Savunma cubugu kritik seviyeye inince ugultu tekler, govdeden ara ara kivilcim sacilir.
// Neyi savundugumuz oyunda gorunsun diye oyun basinda govdenin ustune doner uyari lambasi, etrafina yere sari-siyah
// tehlike seridi kurulur; ekrandaki isaret (SavunmaIsaretleri) buradaki listeyi okur.
public class SavunmaNoktasi : MonoBehaviour
{
    [Tooltip("Zombinin vuracagi govdenin carpistiricisi (jenerator kutusu). Verilirse yuzey buna gore bulunur.")]
    public Collider govdeCarpistirici;
    [Tooltip("Carpistirici yoksa: gorunen govde (model). Bos = bu objenin altindaki ilk Renderer.")]
    public Renderer govde;
    [Tooltip("Vurusta oynayan kivilcim efekti (EfektHavuzu ile, tek seferlik).")]
    public ParticleSystem kivilcimEfekti;
    [Tooltip("Vurusta cakan isik. Bos = calisma aninda mavimsi bir nokta isigi olusturulur.")]
    public Light cakmaIsigi;
    [Tooltip("Surekli calisan ugultu (3B dongu). Bos = sessiz.")]
    public AudioSource ugultu;
    [Tooltip("Savunma cubugu bu oranin altina inince ugultu tekler ve govde ara ara kivilcim sacar.")]
    [Range(0f, 1f)] public float arizaEsigi = 0.35f;

    [Header("Belirginlestirme (neyi savundugumuz oyunda gorunsun)")]
    [Tooltip("Ekrandaki isarette gorunen ad.")]
    public string ad = "SAVUNMA NOKTASI";
    [Tooltip("Ekranda govdenin ustunde simge + uzaklik; ekran disindaysa kenarda yon oku.")]
    public bool hudIsareti = true;
    [Tooltip("Govdenin ustunde doner uyari lambasi: amber; vurulunca ve savunma kritikken kirmizi, hizli.")]
    public bool donerLamba = true;
    [Tooltip("Doner lambanin iki isik konisinin gucu.")]
    public float lambaGucu = 30f;
    [Tooltip("Govdenin etrafina, yere sari-siyah tehlike seridi.")]
    public bool zeminIsareti = true;
    [Tooltip("Tehlike seridinin govde kenarindan tasma payi (m).")]
    public float zeminPayi = 0.9f;

    // Sahnedeki butun savunma noktalari (HUD isaretleri icin).
    public static readonly List<SavunmaNoktasi> Hepsi = new List<SavunmaNoktasi>();
    // En son vuruldugu an (Time.time); HUD isareti ve lamba kirmizi cakar.
    public float SonVurus { get; private set; } = -100f;

    float cakma;
    float sonrakiAriza;
    float teklemeBitis;
    float ugultuSes = 1f, ugultuPerde = 1f;

    Transform lambaDonen;
    Light[] lambaIsiklari;
    Renderer lambaCam;
    MaterialPropertyBlock mpb;
    float lambaAci;
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");
    static readonly Color Amber = new Color(1f, 0.52f, 0.08f);
    static readonly Color Kirmizi = new Color(1f, 0.1f, 0.05f);

    void Awake()
    {
        if (govde == null) govde = GetComponentInChildren<Renderer>();
        if (cakmaIsigi == null)
        {
            var isik = new GameObject("VurusIsigi").AddComponent<Light>();
            isik.transform.SetParent(transform, false);
            isik.type = LightType.Point;
            isik.range = 7f;
            isik.color = new Color(0.62f, 0.78f, 1f);
            isik.shadows = LightShadows.None;
            cakmaIsigi = isik;
        }
        cakmaIsigi.intensity = 0f;
        cakmaIsigi.enabled = false;
        if (ugultu != null)
        {
            ugultuSes = ugultu.volume;
            ugultuPerde = ugultu.pitch;
        }
    }

    void OnEnable()
    {
        if (!Hepsi.Contains(this)) Hepsi.Add(this);
    }

    void OnDisable()
    {
        Hepsi.Remove(this);
    }

    void Start()
    {
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel == null) return;
        if (donerLamba) LambaKur(gorsel);
        if (zeminIsareti && gorsel.zeminMalzemesi != null) ZeminIsaretiKur(gorsel);
    }

    // Govdenin dunya sinirlari (isaret ve lamba yerlesimi).
    public Bounds GovdeSiniri
    {
        get
        {
            if (govdeCarpistirici != null && govdeCarpistirici.enabled) return govdeCarpistirici.bounds;
            if (govde != null) return govde.bounds;
            return new Bounds(transform.position, Vector3.one);
        }
    }

    // Govdenin verilen noktaya en yakin yuzey noktasi (carpistirici varsa ona, yoksa modelin yerel sinir kutusuna gore).
    public Vector3 YuzeyNoktasi(Vector3 nereden)
    {
        if (govdeCarpistirici != null && govdeCarpistirici.enabled) return govdeCarpistirici.ClosestPoint(nereden);
        if (govde == null) return transform.position;
        Transform t = govde.transform;
        Bounds b = govde.localBounds;
        Vector3 yerel = t.InverseTransformPoint(nereden);
        yerel = Vector3.Max(b.min, Vector3.Min(b.max, yerel));
        return t.TransformPoint(yerel);
    }

    public void Vuruldu(Vector3 nokta, GameObject vuran)
    {
        SonVurus = Time.time;
        Vector3 disari = vuran != null ? vuran.transform.position - nokta : -transform.forward;
        disari.y = 0f;
        if (disari.sqrMagnitude < 0.0001f) disari = Vector3.forward;
        EfektHavuzu.Oynat(kivilcimEfekti, nokta, Quaternion.LookRotation(disari.normalized + Vector3.up * 0.4f), 1.5f);

        var kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null)
        {
            SesCalar.Cal(kutuphane.jeneratorVurus, nokta, 1f, 0.92f, 1.06f, 3f, 70f);
            SesCalar.Cal(kutuphane.elektrikCarpmasi, nokta, 0.9f, 0.9f, 1.1f, 2f, 45f);
        }
        Cak(nokta + disari.normalized * 0.4f, 1f);
        teklemeBitis = Time.time + 0.35f;
    }

    void Cak(Vector3 nokta, float guc)
    {
        cakmaIsigi.transform.position = nokta;
        cakma = Mathf.Max(cakma, guc);
        cakmaIsigi.enabled = true;
    }

    void Update()
    {
        if (cakma > 0f)
        {
            cakma -= Time.deltaTime * 5f;
            cakmaIsigi.intensity = Mathf.Max(0f, cakma) * 12f * Random.Range(0.5f, 1.5f);
            if (cakma <= 0f) cakmaIsigi.enabled = false;
        }

        float bar = GameManager.Instance != null ? GameManager.Instance.AttackHeal : 1f;
        bool arizali = bar > 0f && bar < arizaEsigi;
        LambaGuncelle(arizali);

        if (ugultu != null)
        {
            // Darbede ve ariza sirasinda motor bir an bogulur (ses/perde duser), sonra toparlanir.
            bool tekliyor = Time.time < teklemeBitis;
            float hedefSes = tekliyor ? ugultuSes * 0.35f : ugultuSes;
            float hedefPerde = tekliyor ? ugultuPerde * 0.82f : (arizali ? ugultuPerde * 0.94f : ugultuPerde);
            ugultu.volume = Mathf.MoveTowards(ugultu.volume, hedefSes, Time.deltaTime * 3f);
            ugultu.pitch = Mathf.MoveTowards(ugultu.pitch, hedefPerde, Time.deltaTime * 1.5f);
        }

        if (arizali && Time.time >= sonrakiAriza)
        {
            // Cubuk azaldikca daha sik.
            sonrakiAriza = Time.time + Random.Range(1.5f, 4.5f) * Mathf.Lerp(0.35f, 1f, bar / arizaEsigi);
            if (govdeCarpistirici == null && govde == null) return;
            Bounds b = govdeCarpistirici != null ? govdeCarpistirici.bounds : govde.bounds;
            Vector3 p = YuzeyNoktasi(b.center + Vector3.Scale(Random.onUnitSphere, b.extents * 1.5f));
            EfektHavuzu.Oynat(kivilcimEfekti, p, Quaternion.LookRotation(Random.onUnitSphere + Vector3.up), 1.5f);
            var kutuphane = SesKutuphanesi.Al();
            if (kutuphane != null) SesCalar.Cal(kutuphane.elektrikCarpmasi, p, 0.55f, 1f, 1.3f, 2f, 30f);
            Cak(p, 0.5f);
            teklemeBitis = Time.time + Random.Range(0.15f, 0.5f);
        }
    }

    // Govdenin ustunde: koyu metal taban + amber cam + birbirine ters bakan iki isik konisi (donerek duvarlari tarar).
    void LambaKur(SavunmaGorselleri gorsel)
    {
        Bounds b = GovdeSiniri;
        var kok = new GameObject("UyariLambasi_" + name).transform;
        kok.position = new Vector3(b.center.x, b.max.y, b.center.z);
        Parca(PrimitiveType.Cylinder, kok, new Vector3(0f, 0.03f, 0f), new Vector3(0.17f, 0.03f, 0.17f), gorsel.lambaGovdeMalzemesi);
        lambaCam = Parca(PrimitiveType.Cylinder, kok, new Vector3(0f, 0.115f, 0f), new Vector3(0.12f, 0.055f, 0.12f), gorsel.lambaCamMalzemesi);
        Parca(PrimitiveType.Sphere, kok, new Vector3(0f, 0.17f, 0f), new Vector3(0.12f, 0.07f, 0.12f), gorsel.lambaCamMalzemesi);
        lambaDonen = new GameObject("Donen").transform;
        lambaDonen.SetParent(kok, false);
        lambaDonen.localPosition = new Vector3(0f, 0.12f, 0f);
        lambaIsiklari = new Light[2];
        for (int i = 0; i < 2; i++)
        {
            var l = new GameObject("Koni" + i).AddComponent<Light>();
            l.transform.SetParent(lambaDonen, false);
            l.transform.localRotation = Quaternion.Euler(8f, i * 180f, 0f);
            l.type = LightType.Spot;
            l.spotAngle = 46f;
            l.innerSpotAngle = 18f;
            l.range = 16f;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            lambaIsiklari[i] = l;
        }
        mpb = new MaterialPropertyBlock();
        lambaAci = Random.Range(0f, 360f);
    }

    Renderer Parca(PrimitiveType tur, Transform ebeveyn, Vector3 konum, Vector3 olcek, Material m)
    {
        var g = GameObject.CreatePrimitive(tur);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = konum;
        g.transform.localScale = olcek;
        var r = g.GetComponent<Renderer>();
        if (m != null) r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    void LambaGuncelle(bool kritik)
    {
        if (lambaDonen == null) return;
        bool yeniVurus = Time.time - SonVurus < 0.7f;
        lambaAci = Mathf.Repeat(lambaAci + (kritik ? 430f : 160f) * Time.deltaTime, 360f);
        lambaDonen.localRotation = Quaternion.Euler(0f, lambaAci, 0f);
        Color c = kritik || yeniVurus ? Kirmizi : Amber;
        float guc = yeniVurus ? 1.7f : 1f;
        foreach (var l in lambaIsiklari)
        {
            l.color = c;
            l.intensity = lambaGucu * guc;
        }
        if (lambaCam != null)
        {
            // iki koni dondukce cam iki kez parlar
            float parilti = 1.6f + 1.4f * Mathf.Abs(Mathf.Sin(lambaAci * Mathf.Deg2Rad));
            mpb.SetColor(RenkId, c * (parilti * guc));
            lambaCam.SetPropertyBlock(mpb);
            foreach (Transform t in lambaCam.transform.parent)
                if (t != lambaCam.transform && t.TryGetComponent(out Renderer r) && r.sharedMaterial == lambaCam.sharedMaterial) r.SetPropertyBlock(mpb);
        }
    }

    // Govdenin altina, zemine (tetikleyici olmayan, govdeye ait olmayan ilk yuzey) serilen tehlike seridi cercevesi.
    void ZeminIsaretiKur(SavunmaGorselleri gorsel)
    {
        Bounds b = GovdeSiniri;
        Vector3 merkez = b.center;
        Vector2 boyut = new Vector2(b.size.x, b.size.z);
        float yaw = 0f;
        if (govdeCarpistirici is BoxCollider bc)
        {
            Transform t = bc.transform;
            merkez = t.TransformPoint(bc.center);
            Vector3 s = Vector3.Scale(bc.size, t.lossyScale);
            boyut = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.z));
            yaw = t.eulerAngles.y;
        }
        // govdenin kendi carpistiricilari atlanir; govde tabanina en yakin (en yuksek) yuzey zemin sayilir
        Transform govdeKok = govdeCarpistirici != null ? govdeCarpistirici.transform : (govde != null ? govde.transform : transform);
        float zemin = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(new Vector3(merkez.x, b.min.y + 0.6f, merkez.z), Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform == govdeKok || h.collider.transform.IsChildOf(govdeKok)) continue;
            if (h.point.y <= b.min.y + 0.3f && h.point.y > zemin) zemin = h.point.y;
        }
        if (float.IsNegativeInfinity(zemin)) zemin = b.min.y;
        float gx = boyut.x * 0.5f + zeminPayi, gz = boyut.y * 0.5f + zeminPayi;
        var m = new Mesh { name = "SavunmaZemini" };
        m.vertices = new[] { new Vector3(-gx, 0f, -gz), new Vector3(gx, 0f, -gz), new Vector3(-gx, 0f, gz), new Vector3(gx, 0f, gz) };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateBounds();
        var g = new GameObject("TehlikeSeridi_" + name);
        g.transform.SetPositionAndRotation(new Vector3(merkez.x, zemin + 0.016f, merkez.z), Quaternion.Euler(0f, yaw, 0f));
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = gorsel.zeminMalzemesi;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
