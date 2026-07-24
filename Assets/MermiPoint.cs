using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MermiPoint : MonoBehaviour
{
    public List<GameObject> Point = new List<GameObject>();
    public GameObject OlusanObje;
    List<int> noktalar = new List<int>();

    public int gelenDeger;
    bool oluşturmaKontrol;
    void Start()
    {
        oluşturmaKontrol = true;
        StartCoroutine(PointTime());
    }

    IEnumerator PointTime()
    {
        while (true)
        {
            yield return new WaitForSeconds(2f);

            gelenDeger = Random.Range(0, Point.Count);

            if (!noktalar.Contains(gelenDeger))
            {
                noktalar.Add(gelenDeger);
            }
            else
            {
                gelenDeger = Random.Range(0, Point.Count);
                continue;
            }


            GameObject objem = Instantiate(OlusanObje, Point[gelenDeger].gameObject.transform.position, Point[gelenDeger].gameObject.transform.rotation);
            objem.transform.GetComponentInChildren<MermiKutusu>().noktasi = gelenDeger;

        }
    }

    public void NoktaSil(int silinecekNokta)
    {
        if (noktalar.Contains(silinecekNokta))
        {
            noktalar.Remove(silinecekNokta);
        }
    }
}
