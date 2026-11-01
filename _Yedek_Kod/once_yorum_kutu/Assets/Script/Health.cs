using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    [Header("Digerleri")]
    public GameObject[] HealBoxPoint;
    public GameObject HealBox;
    public int HealtBoxTime;

    [SerializeField] bool _healBoxtaken;
    bool waitingToSpawn;
    readonly KutuNoktaSecici secici = new KutuNoktaSecici();

    public bool healBoxtaken
    {
        get { return _healBoxtaken; }
        set
        {
            _healBoxtaken = value;
            if (value == false)
            {
                KutuNoktaSecici.Kaldir(this, 0);   // kit alindi: yeri bos sayilir
                if (waitingToSpawn == false) StartCoroutine(SpawnAfterDelay());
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

        // Nokta: diger kutulardan uzak, oyuncudan uzak, uzun suredir kullanilmamis olan (KutuNoktaSecici).
        int index = secici.Sec(HealBoxPoint, null);
        if (index < 0) index = Random.Range(0, HealBoxPoint.Length);
        Vector3 konum = HealBoxPoint[index].transform.position;
        Instantiate(HealBox, konum, Quaternion.identity);
        KutuNoktaSecici.Isaretle(this, 0, konum);
        waitingToSpawn = false;
        _healBoxtaken = true;   // kutu yerde (setter'dan gecmez: kaydi silmesin)
    }
}
