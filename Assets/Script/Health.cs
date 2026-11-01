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

    // yerdeki kit kutusu (ekran işareti buna bakıyor), alınınca null
    public GameObject AktifKutu { get; private set; }

    public bool healBoxtaken
    {
        get { return _healBoxtaken; }
        set
        {
            _healBoxtaken = value;
            if (value == false)
            {
                AktifKutu = null;
                KutuNoktaSecici.Kaldir(this, 0);
                if (waitingToSpawn == false) StartCoroutine(SpawnAfterDelay());
            }
        }
    }

    void Start()
    {
        healBoxtaken = false;
    }

    // yeni kit kutusu diğer kutulardan ve oyuncudan uzak bir yere
    IEnumerator SpawnAfterDelay()
    {
        waitingToSpawn = true;
        yield return new WaitForSeconds(HealtBoxTime);

        int index = secici.Sec(HealBoxPoint, null);
        if (index < 0) index = Random.Range(0, HealBoxPoint.Length);
        Vector3 konum = HealBoxPoint[index].transform.position;
        AktifKutu = Instantiate(HealBox, konum, Quaternion.identity);
        KutuNoktaSecici.Isaretle(this, 0, konum);
        waitingToSpawn = false;
        _healBoxtaken = true;
    }
}
