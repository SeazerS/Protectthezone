using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParticleTimeOut : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(StartTimeOut());
    }

    IEnumerator StartTimeOut()
    {
        yield return new WaitForSeconds(3f);
        Destroy(gameObject);
    }
}
