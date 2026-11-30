using UnityEngine;

// atılan bomba. 24.11 akşam: fitil pim çekilince yanar (BombaAtici pişirip kalan süreyi verir), havada patlarsa HAVA PATLAMASI
// (daha geniş, duvar arkasına da işler); hasar modeli ortak (Patlama): ölüm yarıçapı içinde ölüm, dışında azalan hasar + sendeleme + yanma
public class Granate : MonoBehaviour
{
    [Header("Patlama")]
    [Tooltip("Fizik cisimlerine itme (varil, parcalar).")]
    public float power = 40f;
    [Tooltip("Olum yaricapi (m): bu kadar yakindaki normal zombi olur, uzuvlari savrulur.")]
    public float range = 5f;
    public float upForce = 1f;
    [Tooltip("Olum yaricapi: range'in bu kadari (3.4 m / 5). Disinda kenara kadar azalan hasar.")]
    [Range(0.3f, 1f)] public float olumPayi = 0.68f;
    [Tooltip("Etki yaricapi: range x bu (5.6 m). Kenardaki zombi yaralanir, sendeler, yanar.")]
    public float kenarPayi = 1.12f;
    [Tooltip("Olum yaricapinin hemen disinda / kenarda verilen hasar.")]
    public float hasarIc = 220f, hasarDis = 90f;
    [Tooltip("Sag kalan bu kadar sn yanar.")]
    public float yanmaSuresi = 3.5f;
    [Tooltip("Havada patlayan bombanin yaricap carpani (pisirip gec birakinca).")]
    public float havaCarpani = 1.15f;
    [Tooltip("Altinda bu kadar yukseklikte zemin yoksa havada sayilir.")]
    public float havaYuksekligi = 1.1f;

    [Header("Fitil (Fuse)")]
    [Tooltip("Pim cekildikten sonra kac saniye sonra patlar. Elde tutulan sure de sayilir (BombaAtici pisirme), bomba yerde seke seke ilerleyebilir.")]
    public float fitilSuresi = 3f;

    [Header("Ucus")]
    [Tooltip("Havadaki direnc (Rigidbody drag). Kucuk tutulur: bomba, nisan alirken gosterilen yayi izler.")]
    public float havaDirenci = 0.05f;

    [Header("Yerde Hareket (kayma/sekme)")]
    [Tooltip("Yere ilk degdikten sonraki surtunme direnci - yuksek deger daha hizli durmasini saglar.")]
    public float linearDrag = 2.5f;
    [Tooltip("Atilan bombanin ilk carpmadan sonra kalan hiz payi. Agir dokme demir: asfaltta sekip nisan halkasindan uzaklasmasin.")]
    [Range(0f, 1f)] public float ilkCarpmadaKalan = 0.4f;
    public float angularDrag = 1.5f;
    [Tooltip("Yer surtunmesi - 0 buz gibi kayar, 1 normal, daha yuksegi daha az kayar.")]
    public float yerSurtunmesi = 0.8f;
    [Tooltip("Sert yuzeye carpinca hafif sekme - 0 hic sekmez, 1 tam elastik.")]
    public float sekmeMiktari = 0.25f;

    public ParticleSystem BigExplosion;

    public float OlumYaricapi => range * olumPayi;
    public float DisYaricap => range * kenarPayi;
    public bool Patladi => patladiMi;
    public bool HavadaPatladi { get; private set; }

    Rigidbody govde;
    Collider kendiCollider;
    bool patladiMi;
    bool firlatildi;
    bool yereDegdi;
    float sonSekmeSesi;
    float kalanFitil = -1f;

    static PhysicMaterial fizik;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
        kendiCollider = GetComponent<Collider>();

        if (kendiCollider != null)
        {
            // 25.11: her bombaya yeni fizik malzemesi yerine ortak olan (her atışta bir tane birikiyordu)
            if (fizik == null || fizik.bounciness != sekmeMiktari || fizik.dynamicFriction != yerSurtunmesi)
                fizik = new PhysicMaterial("GranatFizik") { dynamicFriction = yerSurtunmesi, staticFriction = yerSurtunmesi, bounciness = sekmeMiktari };
            kendiCollider.material = fizik;
        }
    }

    // BombaAtici elden bırakırken çağırıyor; fitilKalan: pim çekildiğinden beri yanan fitilin kalanı (sn)
    public void Firlat(Vector3 hiz, Vector3 acisalHiz, Collider[] yoksay, float fitilKalan = -1f)
    {
        firlatildi = true;
        kalanFitil = fitilKalan;
        if (kendiCollider != null && yoksay != null)
        {
            foreach (Collider c in yoksay)
            {
                if (c != null && c != kendiCollider) Physics.IgnoreCollision(kendiCollider, c, true);
            }
        }
        if (govde == null) return;
        govde.isKinematic = false;
        govde.interpolation = RigidbodyInterpolation.Interpolate;
        govde.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        govde.drag = havaDirenci;
        govde.angularDrag = 0.05f;
        govde.maxAngularVelocity = 30f;
        govde.velocity = hiz;
        govde.angularVelocity = acisalHiz;
    }

    void Start()
    {
        if (!firlatildi && govde != null)
        {
            govde.drag = linearDrag;
            govde.angularDrag = angularDrag;
        }
        float f = firlatildi && kalanFitil >= 0f ? kalanFitil : fitilSuresi;
        if (f <= 0.02f) Patla();
        else Invoke(nameof(Patla), f);
    }

    void OnCollisionEnter(Collision carpisma)
    {
        if (!yereDegdi && govde != null)
        {
            yereDegdi = true;
            govde.drag = linearDrag;
            govde.angularDrag = angularDrag;
            if (firlatildi)
            {
                govde.velocity *= ilkCarpmadaKalan;
                govde.angularVelocity *= ilkCarpmadaKalan;
            }
        }

        float hiz = carpisma.relativeVelocity.magnitude;
        if (hiz < 1.2f || Time.time - sonSekmeSesi < 0.08f || patladiMi) return;
        sonSekmeSesi = Time.time;
        SesKutuphanesi kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null)
        {
            Vector3 nokta = carpisma.contactCount > 0 ? carpisma.GetContact(0).point : transform.position;
            SesCalar.Cal(kutuphane.bombaSekme, nokta, Mathf.Clamp(hiz / 9f, 0.15f, 1f), 0.9f, 1.1f, 2f, 40f);
        }
    }

    void Patla()
    {
        if (patladiMi) return;
        patladiMi = true;
        CancelInvoke(nameof(Patla));

        Vector3 merkez = transform.position;
        bool havada = Patlama.Havada(merkez, havaYuksekligi);
        HavadaPatladi = havada;
        float carpan = havada ? havaCarpani : 1f;

        if (BigExplosion != null)
        {
            ParticleSystem ps = Instantiate(BigExplosion, merkez, transform.rotation);
            if (havada) ps.transform.localScale *= 1.15f;
            ps.Play();
            Destroy(ps.gameObject, 8f);
        }

        SesKutuphanesi kutuphane = SesKutuphanesi.Al();
        // 20 m'deki patlama silah atışından 10 dB zayıftı: tam ses mesafesi 8 -> 14 m (27.11)
        if (kutuphane != null) SesCalar.Cal(kutuphane.bombaPatlamasi, merkez, 1f, havada ? 0.98f : 0.92f, havada ? 1.1f : 1.05f, 14f, 180f);
        if (BombaAtici.Instance != null) BombaAtici.Instance.PatlamaSarsintisi(merkez, havada ? 1.2f : 1f);

        Patlama.Uygula(merkez, new Patlama.Ayar
        {
            ad = havada ? "HAVA PATLAMASI" : "BOMBA",
            yaricap = DisYaricap * carpan,
            olumYaricapi = OlumYaricapi * carpan,
            hasarIc = hasarIc, hasarDis = hasarDis,
            bossCarpani = 1f, bossKenar = 0.6f,
            itme = power, itmeYukari = upForce,
            yanmaSure = yanmaSuresi,
            gorusGerek = true,
        }, havada);
        // yakındaki kırmızı varil / gaz tüpü de alev alır
        Patlama.VarilleriTutustur(merkez, DisYaricap, 0.6f, null, 0.2f, 0.45f);

        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        if (kendiCollider != null) kendiCollider.enabled = false;
        if (govde != null) govde.isKinematic = true;
        Destroy(gameObject, 0.5f);
    }
}
