using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MermiPoint : MonoBehaviour
{
    public List<GameObject> Point = new List<GameObject>();
    public GameObject OlusanObje;
    List<int> noktalar = new List<int>();   // su an kutusu duran nokta indeksleri

    public int gelenDeger;
    public float spawnInterval = 2f;
    public int maxBoxCount = 3;
    int activeBoxCount;
    readonly KutuNoktaSecici secici = new KutuNoktaSecici();

    void Start()
    {
        StartCoroutine(InitialFill());
    }

    IEnumerator InitialFill()
    {
        for (int i = 0; i < maxBoxCount; i++)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnOneBox();
        }
    }

    IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(spawnInterval);
        SpawnOneBox();
    }

    void SpawnOneBox()
    {
        if (activeBoxCount >= maxBoxCount) return;

        // Nokta: diger kutulardan uzak, oyuncudan uzak, uzun suredir kullanilmamis olan (KutuNoktaSecici).
        int index = secici.Sec(Point, noktalar);
        if (index < 0) return;
        noktalar.Add(index);
        activeBoxCount++;

        Transform nokta = Point[index].transform;
        GameObject objem = Instantiate(OlusanObje, nokta.position, nokta.rotation);
        objem.transform.GetComponentInChildren<MermiKutusu>().noktasi = index;
        KutuNoktaSecici.Isaretle(this, index, nokta.position);
    }

    public void NoktaSil(int silinecekNokta)
    {
        if (noktalar.Contains(silinecekNokta))
        {
            noktalar.Remove(silinecekNokta);
            activeBoxCount--;
            KutuNoktaSecici.Kaldir(this, silinecekNokta);
            StartCoroutine(RespawnAfterDelay());
        }
    }
}
