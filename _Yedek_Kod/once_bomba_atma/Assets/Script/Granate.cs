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

    [Header("Yerde Hareket (kayma/sekme)")]
    [Tooltip("Rigidbody surtunme direnci - yuksek deger daha hizli durmasini saglar.")]
    public float linearDrag = 1.5f;
    public float angularDrag = 1.5f;
    [Tooltip("Yer surtunmesi - 0 buz gibi kayar, 1 normal, daha yuksegi daha az kayar.")]
    public float yerSurtunmesi = 0.8f;
    [Tooltip("Sert yuzeye carpinca hafif sekme - 0 hic sekmez, 1 tam elastik.")]
    public float sekmeMiktari = 0.25f;

    public ParticleSystem BigExplosion;

    bool patladiMi;

    void Start()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.drag = linearDrag;
            rb.angularDrag = angularDrag;
        }

        Collider kendiCollider = GetComponent<Collider>();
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

        // Atan kisiyle (oyuncu) hic carpismasin - yoksa Instantiate edildigi
        // an, henuz uzaklasamadan kendi collider'ina takilip "attigim yerde
        // patliyor" sorununa yol aciyordu.
        GameObject oyuncu = GameObject.Find("Capsule");
        if (oyuncu != null)
        {
            Collider oyuncuCollider = oyuncu.GetComponent<Collider>();
            if (oyuncuCollider != null && kendiCollider != null)
            {
                Physics.IgnoreCollision(kendiCollider, oyuncuCollider, true);
            }
        }

        Invoke(nameof(Patla), fitilSuresi);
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

        Destroy(gameObject, 0.5f);
    }
}