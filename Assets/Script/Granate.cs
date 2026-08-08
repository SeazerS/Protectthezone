using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Granate : MonoBehaviour
{
    public float power = 10f;
    public float range = 5f;
    public float upForce = 1f;

    private ParticleSystem BigExplosion;

    private void Start()
    {
        BigExplosion = GetComponent<ParticleSystem>();
    }

    void OnCollisionEnter(Collision collision)
    {
        if(collision != null)
        {
            Explosion();
            Destroy(gameObject,5f);
        }

    }

    void Explosion()
    {
        Vector3 explosionPos = transform.position;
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
                BigExplosion.Play();
                rb.AddExplosionForce(power, explosionPos, range, upForce, ForceMode.Impulse);
            }
        }
    }
}
