using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class GranatePoint : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] GranateBoxPoint;
    public GameObject GranateBox;
    public int GranatetBoxTime;

    [SerializeField] bool _granateBoxtaken;
    bool waitingToSpawn;

    public bool GranateBoxtaken
    {
        get { return _granateBoxtaken; }
        set
        {
            _granateBoxtaken = value;
            if (value == false && waitingToSpawn == false)
            {
                StartCoroutine(SpawnAfterDelay());
            }
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        GranateBoxtaken = false;
    }

    IEnumerator SpawnAfterDelay()
    {
        waitingToSpawn = true;
        yield return new WaitForSeconds(GranatetBoxTime);

        int index = Random.Range(0, GranateBoxPoint.Length);
        Instantiate(GranateBox, GranateBoxPoint[index].transform.position, Quaternion.identity);
        waitingToSpawn = false;
        GranateBoxtaken = true;
    }
}