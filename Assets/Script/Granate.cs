using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Granate : MonoBehaviour
{
    float power = 40f;
    float range = 5f;
    float upForce = 1f;

    public ParticleSystem BigExplosion;

    void OnCollisionEnter(Collision collision)
    {
        if (collision != null)
        {
            Explosion();
            Destroy(gameObject, .5f);
        }

    }

    void Explosion()
    {
        Vector3 explosionPos = transform.position;
        ParticleSystem objem = Instantiate(BigExplosion, transform.position, transform.rotation);
        objem.Play();

        Collider[] colliders = Physics.OverlapSphere(explosionPos, range);

        foreach (Collider collider in colliders)
        {
            Rigidbody rb = collider.GetComponent<Rigidbody>();

            if (collider != null && rb != null)
            {
                if (collider.CompareTag("Dusman"))
                {
                    Dusman enemy = collider.GetComponent<Dusman>();
                    if (enemy != null)
                    {
                        enemy.Death();
                    }
                }
                rb.AddExplosionForce(power, explosionPos, range, upForce, ForceMode.Impulse);
            }
        }
    }
}
