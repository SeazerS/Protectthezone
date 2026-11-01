using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Olu_Kovan_Sc : MonoBehaviour
{
    Rigidbody rb;
    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.velocity = transform.forward * 500f;
        Destroy(gameObject, 2f);
    }
}
