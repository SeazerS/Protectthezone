using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class Health : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] HealBoxPoint;
    public GameObject HealBox;
    public int HealtBoxTime;

    [SerializeField] bool _healBoxtaken;
    bool waitingToSpawn;

    public bool healBoxtaken
    {
        get { return _healBoxtaken; }
        set
        {
            _healBoxtaken = value;
            if (value == false && waitingToSpawn == false)
            {
                StartCoroutine(SpawnAfterDelay());
            }
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        healBoxtaken = false;
    }

    IEnumerator SpawnAfterDelay()
    {
        waitingToSpawn = true;
        yield return new WaitForSeconds(HealtBoxTime);

        int index = Random.Range(0, HealBoxPoint.Length);
        Instantiate(HealBox, HealBoxPoint[index].transform.position, Quaternion.identity);
        waitingToSpawn = false;
        healBoxtaken = true;
    }
}