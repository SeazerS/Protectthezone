using UnityEngine;

// Zombilerin saldirdigi savunma noktasi (jenerator, elektrik kutusu). Dusman.cs bu bilesen varsa zombiyi
// govdenin onune kadar yurutup oyle vurdurur; vurusta kivilcim, metal darbe + elektrik sesi ve kisa bir isik
// cakmasi olur. Savunma cubugu kritik seviyeye inince ugultu tekler, govdeden ara ara kivilcim sacilir.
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

    float cakma;
    float sonrakiAriza;
    float teklemeBitis;
    float ugultuSes = 1f, ugultuPerde = 1f;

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
}
