using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Granate : MonoBehaviour
{
    [Header("Patlama")]
    public float power = 40f;
    public float range = 5f;
    public float upForce = 1f;

    [Header("Fitil (Fuse)")]
    [Tooltip("Atildiktan kac saniye sonra patlayacagi - gercek oyunlardaki gibi TEMASLA degil SUREYLE patlar, yerde/duvarda seke seke ilerleyebilir.")]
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

    Rigidbody govde;
    Collider kendiCollider;
    bool patladiMi;
    bool firlatildi;
    bool yereDegdi;
    float sonSekmeSesi;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
        kendiCollider = GetComponent<Collider>();

        if (kendiCollider != null)
        {
            // Editor'de ayri bir Physic Material asseti aramak yerine,
            // dogrudan koddan olusturup atiyoruz - varsa mevcut atanani da
            // ezer, tum ayar buradan tek yerden yapiliyor.
            PhysicMaterial pm = new PhysicMaterial("GranatFizik");
            pm.dynamicFriction = yerSurtunmesi;
            pm.staticFriction = yerSurtunmesi;
            pm.bounciness = sekmeMiktari;
            kendiCollider.material = pm;
        }
    }

    // BombaAtici elden birakirken cagirir. Hiz dogrudan verilir (kutleden bagimsiz); surekli carpisma ince
    // duvarlarin icinden gecmesin diye. Atan kisinin carpistiricilari yoksayilir: elde dogarken oyuncunun
    // kapsulune takilip "attigim yerde patliyor" olmasin.
    public void Firlat(Vector3 hiz, Vector3 acisalHiz, Collider[] yoksay)
    {
        firlatildi = true;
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
        if (!firlatildi)
        {
            // Eski yol (sahneye elle konmus / baska koddan atilmis bomba): oyuncuyla carpismasin.
            if (govde != null)
            {
                govde.drag = linearDrag;
                govde.angularDrag = angularDrag;
            }
            GameObject oyuncu = GameObject.Find("Capsule");
            if (oyuncu != null)
            {
                Collider oyuncuCollider = oyuncu.GetComponent<Collider>();
                if (oyuncuCollider != null && kendiCollider != null)
                {
                    Physics.IgnoreCollision(kendiCollider, oyuncuCollider, true);
                }
            }
        }

        Invoke(nameof(Patla), fitilSuresi);
    }

    void OnCollisionEnter(Collision carpisma)
    {
        // Havada direnc yok denecek kadar az; ilk temastan sonra yerde kisa yuvarlanip durur.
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

        Vector3 explosionPos = transform.position;
        ParticleSystem objem = Instantiate(BigExplosion, transform.position, transform.rotation);
        objem.Play();

        // Patlama eskiden sessizdi.
        SesKutuphanesi kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null) SesCalar.Cal(kutuphane.bombaPatlamasi, explosionPos, 1f, 0.92f, 1.05f, 8f, 180f);
        if (BombaAtici.Instance != null) BombaAtici.Instance.PatlamaSarsintisi(explosionPos);

        Collider[] colliders = Physics.OverlapSphere(explosionPos, range);
        HashSet<Dusman> vurulanlar = new HashSet<Dusman>();

        foreach (Collider collider in colliders)
        {
            if (collider == null) continue;

            // Zombiler NavMeshAgent/CharacterController ile hareket ediyor, cogunda
            // Rigidbody yok - eskiden Rigidbody sarti yuzunden bomba onlari oldurmuyordu.
            Dusman enemy = collider.GetComponentInParent<Dusman>();
            if (enemy != null && vurulanlar.Add(enemy))
            {
                // Boss gibi dayanikli dusmanlar tek bombayla olmez, hasar alir.
                if (enemy.bombaHasari > 0f) enemy.EnemyHeal(enemy.bombaHasari);
                else enemy.Death();
            }

            Rigidbody rb = collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
            {
                rb.AddExplosionForce(power, explosionPos, range, upForce, ForceMode.Impulse);
            }
        }

        // Patlayan bomba hemen kaybolur (eskiden yarim saniye daha yerde duruyordu).
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        if (kendiCollider != null) kendiCollider.enabled = false;
        if (govde != null) govde.isKinematic = true;
        Destroy(gameObject, 0.5f);
    }
}
