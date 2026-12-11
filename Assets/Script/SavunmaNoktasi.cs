using System.Collections.Generic;
using UnityEngine;

// zombilerin vurduğu jeneratör / elektrik kutusu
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
    [Tooltip("Lamba buraya konur. Bos = govdenin tepesinin ortasi.")]
    public Transform lambaNoktasi;
    [Tooltip("Govdenin etrafina, yere sari-siyah tehlike seridi.")]
    public bool zeminIsareti = true;
    [Tooltip("Tehlike seridinin govde kenarindan tasma payi (m).")]
    public float zeminPayi = 0.9f;

    [Tooltip("Bolge harfi (A, B..). Bos = calisma aninda batidan doguya sirayla verilir, ad 'A BOLGESI' olur.")]
    public string harf = "";

    public static readonly List<SavunmaNoktasi> Hepsi = new List<SavunmaNoktasi>();
    public float SonVurus { get; private set; } = -100f;

    // iki jeneratör iki ayrı iş (14.11): batıdaki IŞIK HATTI (lambalar, projektörler), doğudaki İKMAL HATTI (kutu ikmali, haberleşme:
    // düşman sayısı, kutu işaretleri, yankı). Tek jeneratör ikisini de taşır
    public enum Gorev { Isik, Ikmal }
    public Gorev gorev;
    public bool ikiGorev;
    static bool gorevDagitildi;
    // ekranda görünen adlar: seçili dile çevrilmiş döner
    public string GorevKisa => Dil.T(ikiGorev ? "IŞIK + İKMAL" : gorev == Gorev.Isik ? "IŞIK" : "İKMAL");
    public string GorevAdi => Dil.T(ikiGorev ? "IŞIK + İKMAL HATTI" : gorev == Gorev.Isik ? "IŞIK HATTI" : "İKMAL HATTI");

    public static void GorevleriDagit()
    {
        var liste = new List<SavunmaNoktasi>();
        foreach (var s in Hepsi) if (s != null) liste.Add(s);
        if (liste.Count == 0) return;
        liste.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        for (int i = 0; i < liste.Count; i++)
        {
            liste[i].gorev = i % 2 == 0 ? Gorev.Isik : Gorev.Ikmal;
            liste[i].ikiGorev = liste.Count == 1;
        }
        gorevDagitildi = true;
    }

    public static SavunmaNoktasi Gorevli(Gorev g)
    {
        if (!gorevDagitildi) GorevleriDagit();
        foreach (var s in Hepsi) if (s != null && (s.ikiGorev || s.gorev == g)) return s;
        return null;
    }

    // hattın gücü (0-1): o jeneratörün kendi sağlığı; jeneratör yoksa ortak çubuk
    static float HatGucu(Gorev g)
    {
        var s = Gorevli(g);
        if (s != null) return s.KendiCan;
        return GameManager.Instance != null ? Mathf.Clamp01(GameManager.Instance.AttackHeal) : 1f;
    }

    public static float IsikGucu => HatGucu(Gorev.Isik);
    public static float IkmalGucu => HatGucu(Gorev.Ikmal);
    // ikmal hattı zayıfladıkça kutular daha geç gelir (hiç durmaz: en az %30 hız)
    public static float IkmalHizi => Mathf.Lerp(0.3f, 1f, IkmalGucu);
    // haberleşme: düşman sayısı / kutu işaretleri / yankı bu hattın altında kesilir
    public static bool HaberlesmeVar => IkmalGucu >= 0.3f;

    // bu noktanın aldığı hasar (bütün çubuğun oranı): çubuk = 1 - hepsinin toplamı; onarım sadece hasar alanı düzeltir
    public float Hasar { get; private set; }
    static int Sayi => Mathf.Max(1, Hepsi.Count);
    // hasar eşit dağılsaydı çubuk ne olurdu: bu noktanın kendi sağlığı (işaret rengi, arıza efektleri, şebeke)
    public float KendiCan => Mathf.Clamp01(1f - Hasar * Sayi);
    // çubuk payını (hasar, onarım) kendi can ölçeğine çevirir: ekrandaki yüzdeler HUD'daki jeneratör satırıyla aynı olsun
    public static float KendiOlcek(float cubukPayi) => cubukPayi * Sayi;
    public void HasarEkle(float miktar) { if (miktar > 0f) Hasar += miktar; }
    public float Onar(float miktar)
    {
        float e = Mathf.Clamp(miktar, 0f, Hasar);
        Hasar -= e;
        return e;
    }

    public static float ToplamHasar
    {
        get { float t = 0f; foreach (var s in Hepsi) if (s != null) t += s.Hasar; return t; }
    }


    // kaynağı belli olmayan hasar (bombacı dibinde iki nokta): eşit bölünür
    public static void HasarBol(float miktar)
    {
        foreach (var s in Hepsi) if (s != null) s.HasarEkle(miktar / Sayi);
    }

    public static void HasarSifirla()
    {
        foreach (var s in Hepsi) if (s != null) s.Hasar = 0f;
    }

    void OnDestroy()
    {
        gorevDagitildi = false;
    }
    // şu an buna vuran zombi sayısı (SavunmaIsaretleri her kare sayıyor)
    public int SaldiranSayisi { get; set; }

    // iki ve daha fazla savunma noktası varsa bölge harfi: batıdan doğuya A, B..
    public static void Harflendir()
    {
        var liste = new List<SavunmaNoktasi>();
        foreach (var s in Hepsi) if (s != null) liste.Add(s);
        if (liste.Count < 2) return;
        liste.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        for (int i = 0; i < liste.Count; i++)
        {
            if (!string.IsNullOrEmpty(liste[i].harf)) continue;
            liste[i].harf = ((char)('A' + i)).ToString();
            liste[i].ad = liste[i].harf + " BÖLGESİ";
        }
        GorevleriDagit();
    }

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

    public Bounds GovdeSiniri
    {
        get
        {
            if (govdeCarpistirici != null && govdeCarpistirici.enabled) return govdeCarpistirici.bounds;
            if (govde != null) return govde.bounds;
            return new Bounds(transform.position, Vector3.one);
        }
    }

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

    // onarım sırasında gövdede kıvılcım + kısa ışık (JeneratorOnarim)
    public void OnarimKivilcimi(Vector3 nokta, float guc)
    {
        Vector3 disari = nokta - GovdeSiniri.center;
        disari.y = 0f;
        if (disari.sqrMagnitude < 0.0001f) disari = -transform.forward;
        EfektHavuzu.Oynat(kivilcimEfekti, nokta, Quaternion.LookRotation(disari.normalized + Vector3.up * 0.6f), 0.7f * guc);
        Cak(nokta + disari.normalized * 0.3f, 0.5f * guc);
    }

    // onarım bitti: motor bir an yükselir, ışık beyaz-mavi çakar, tekleme biter
    float canlanmaBitis = -1f;

    public void Onarildi()
    {
        canlanmaBitis = Time.time + 1.4f;
        teklemeBitis = 0f;
        sonrakiAriza = Time.time + 6f;
        Bounds b = GovdeSiniri;
        Cak(new Vector3(b.center.x, b.max.y + 0.2f, b.center.z), 1.3f);
        if (kivilcimEfekti != null)
            EfektHavuzu.Oynat(kivilcimEfekti, new Vector3(b.center.x, b.max.y, b.center.z), Quaternion.LookRotation(Vector3.up), 1.2f);
    }

    // jeneratör desteği açılınca (24.11): motor bir an devir alır, tepesinde kısa bir çakım
    public void DestekVerdi()
    {
        canlanmaBitis = Mathf.Max(canlanmaBitis, Time.time + 0.9f);
        Bounds b = GovdeSiniri;
        Cak(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), 0.6f);
    }

    void Update()
    {
        if (cakma > 0f)
        {
            cakma -= Time.deltaTime * 5f;
            cakmaIsigi.intensity = Mathf.Max(0f, cakma) * 12f * Random.Range(0.5f, 1.5f);
            if (cakma <= 0f) cakmaIsigi.enabled = false;
        }

        // kendi hasarına göre arıza (ortak çubuk değil): vurulan jeneratör kıvılcım saçar, öteki sağlam kalır
        float bar = Hepsi.Count > 0 ? KendiCan : (GameManager.Instance != null ? GameManager.Instance.AttackHeal : 1f);
        // öteki ayaktayken kendi canı biten jeneratör sağlam gibi durmasın: lamba kızıl döner, motor boğulur, arada kıvılcım atar
        bool cokuk = Hepsi.Count > 1 && bar <= 0f;
        bool arizali = cokuk || (bar > 0f && bar < arizaEsigi);
        LambaGuncelle(arizali);

        if (ugultu != null)
        {
            bool tekliyor = !cokuk && Time.time < teklemeBitis;
            // onarımdan sonra motor bir an devir alır
            float canlanma = canlanmaBitis > Time.time ? Mathf.Sin(Mathf.Clamp01((canlanmaBitis - Time.time) / 1.4f) * Mathf.PI) : 0f;
            float hedefSes = tekliyor ? ugultuSes * 0.35f : (cokuk ? ugultuSes * 0.15f : ugultuSes) * (1f + 0.3f * canlanma);
            float hedefPerde = tekliyor ? ugultuPerde * 0.82f : (cokuk ? ugultuPerde * 0.6f : arizali ? ugultuPerde * 0.94f : ugultuPerde) * (1f + 0.22f * canlanma);
            ugultu.volume = Mathf.MoveTowards(ugultu.volume, hedefSes, Time.deltaTime * 3f);
            ugultu.pitch = Mathf.MoveTowards(ugultu.pitch, hedefPerde, Time.deltaTime * (canlanma > 0f ? 4f : 1.5f));
        }

        if (arizali && Time.time >= sonrakiAriza)
        {
            // çökükte seyrek kıvılcım
            sonrakiAriza = Time.time + (cokuk ? Random.Range(3f, 6f) : Random.Range(1.5f, 4.5f) * Mathf.Lerp(0.35f, 1f, bar / arizaEsigi));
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

    void LambaKur(SavunmaGorselleri gorsel)
    {
        Bounds b = GovdeSiniri;
        var kok = new GameObject("UyariLambasi_" + name).transform;
        kok.position = lambaNoktasi != null ? lambaNoktasi.position : new Vector3(b.center.x, b.max.y, b.center.z);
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
            float parilti = 1.6f + 1.4f * Mathf.Abs(Mathf.Sin(lambaAci * Mathf.Deg2Rad));
            mpb.SetColor(RenkId, c * (parilti * guc));
            lambaCam.SetPropertyBlock(mpb);
            foreach (Transform t in lambaCam.transform.parent)
                if (t != lambaCam.transform && t.TryGetComponent(out Renderer r) && r.sharedMaterial == lambaCam.sharedMaterial) r.SetPropertyBlock(mpb);
        }
    }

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
