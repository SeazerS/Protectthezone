using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class GranatePoint : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] GranateBoxPoint;
    public GameObject GranateBox;
    public bool GranateBoxtaken;
    public int GranatetBoxTime;

    // Start is called before the first frame update
    void Start()
    {
        GranateBoxtaken = false;
        StartCoroutine(GranateBoxActive());
    }

    IEnumerator GranateBoxActive()
    {
        while (true)
        {
            yield return new WaitForSeconds(GranatetBoxTime);

            if (GranateBoxtaken == false)
            {
                int index = Random.Range(0, GranateBoxPoint.Length);
                Instantiate(GranateBox, GranateBoxPoint[index].transform.position, Quaternion.identity);
                GranateBoxtaken = true;
            }

        }
    }
}
