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

    // yerdeki bomba kutusu (ekran işareti buna bakıyor), alınınca null
    public GameObject AktifKutu { get; private set; }
    // sonraki bombaya kalan (sn), -1 = beklemiyor; ikmal hattı zayıfsa yavaş akar
    public float KalanSure { get; private set; } = -1f;

    public bool GranateBoxtaken
    {
        get { return _granateBoxtaken; }
        set
        {
            _granateBoxtaken = value;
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
        GranateBoxtaken = false;
    }

    // yeni bomba kutusu diğer kutulardan ve oyuncudan uzak bir yere
    IEnumerator SpawnAfterDelay()
    {
        waitingToSpawn = true;
        float kalan = GranatetBoxTime;
        while (kalan > 0f)
        {
            kalan -= Time.deltaTime * SavunmaNoktasi.IkmalHizi;
            KalanSure = kalan;
            yield return null;
        }
        KalanSure = -1f;

        int index = secici.Sec(GranateBoxPoint, null);
        if (index < 0) index = Random.Range(0, GranateBoxPoint.Length);
        Vector3 konum = GranateBoxPoint[index].transform.position;
        AktifKutu = Instantiate(GranateBox, konum, Quaternion.identity);
        KutuNoktaSecici.Isaretle(this, 0, konum);
        waitingToSpawn = false;
        _granateBoxtaken = true;
    }
}
