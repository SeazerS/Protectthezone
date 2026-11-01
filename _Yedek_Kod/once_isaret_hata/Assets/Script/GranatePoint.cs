using System.Collections;
using UnityEngine;

public class GranatePoint : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] GranateBoxPoint;
    public GameObject GranateBox;
    public int GranatetBoxTime;

    [SerializeField] bool _granateBoxtaken;
    bool waitingToSpawn;
    readonly KutuNoktaSecici secici = new KutuNoktaSecici();

    public bool GranateBoxtaken
    {
        get { return _granateBoxtaken; }
        set
        {
            _granateBoxtaken = value;
            if (value == false)
            {
                KutuNoktaSecici.Kaldir(this, 0);
                if (waitingToSpawn == false) StartCoroutine(SpawnAfterDelay());
            }
        }
    }

    void Start()
    {
        GranateBoxtaken = false;
    }

    // yeni bomba kutusu diğer kutulardan ve oyuncudan uzak bir yere
    IEnumerator SpawnAfterDelay()
    {
        waitingToSpawn = true;
        yield return new WaitForSeconds(GranatetBoxTime);

        int index = secici.Sec(GranateBoxPoint, null);
        if (index < 0) index = Random.Range(0, GranateBoxPoint.Length);
        Vector3 konum = GranateBoxPoint[index].transform.position;
        Instantiate(GranateBox, konum, Quaternion.identity);
        KutuNoktaSecici.Isaretle(this, 0, konum);
        waitingToSpawn = false;
        _granateBoxtaken = true;
    }
}
