using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class Health : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] HealBoxPoint;
    public GameObject HealBox;
    public bool healBoxtaken;
    public int HealtBoxTime;

    // Start is called before the first frame update
    void Start()
    {
        healBoxtaken = false;
        StartCoroutine(HealBoxActive());
    }

    IEnumerator HealBoxActive()
    {
        while (true)
        {
            yield return new WaitForSeconds(HealtBoxTime);

            if (healBoxtaken == false)
            {
                int index = Random.Range(0, HealBoxPoint.Length);
                Instantiate(HealBox, HealBoxPoint[index].transform.position, Quaternion.identity);
                healBoxtaken = true;
            }

        }
    }
}
