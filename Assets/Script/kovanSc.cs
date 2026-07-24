using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class kovanSc : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Yol"))
        {
            gameObject.SetActive(false);
        }
    }
}
