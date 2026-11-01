using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Olu_Kovan_Sc : MonoBehaviour
{
    Rigidbody rb;
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.velocity = transform.forward * 500f;
        Destroy(gameObject, 2f);
    }
}
