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
    public float spawnInterval = 2f;
    public int maxBoxCount = 3;
    int activeBoxCount;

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

        List<int> uygunNoktalar = new List<int>();
        for (int i = 0; i < Point.Count; i++)
        {
            if (!noktalar.Contains(i))
            {
                uygunNoktalar.Add(i);
            }
        }
        if (uygunNoktalar.Count == 0) return;

        int index = uygunNoktalar[Random.Range(0, uygunNoktalar.Count)];
        noktalar.Add(index);
        activeBoxCount++;

        GameObject objem = Instantiate(OlusanObje, Point[index].gameObject.transform.position, Point[index].gameObject.transform.rotation);
        objem.transform.GetComponentInChildren<MermiKutusu>().noktasi = index;
    }

    public void NoktaSil(int silinecekNokta)
    {
        if (noktalar.Contains(silinecekNokta))
        {
            noktalar.Remove(silinecekNokta);
            activeBoxCount--;
            StartCoroutine(RespawnAfterDelay());
        }
    }
}