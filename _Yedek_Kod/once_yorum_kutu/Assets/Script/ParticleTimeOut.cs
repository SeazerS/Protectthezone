using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParticleTimeOut : MonoBehaviour
{
    // Start is called before the first frame update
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
