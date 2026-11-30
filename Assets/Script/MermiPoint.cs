using System.Collections;
using System.Collections.Generic;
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
    readonly KutuNoktaSecici secici = new KutuNoktaSecici();

    // bekleyen kutuların kalan süreleri (HUD ikmal satırı en yakınını gösteriyor); ikmal hattı zayıfsa süre yavaş akar
    class Bekleyen { public float kalan; }
    readonly List<Bekleyen> bekleyenler = new List<Bekleyen>();
    public float KalanSure
    {
        get { float en = -1f; foreach (var b in bekleyenler) if (en < 0f || b.kalan < en) en = b.kalan; return en; }
    }
    public int AktifKutu => activeBoxCount;

    void Start()
    {
        StartCoroutine(InitialFill());
    }

    // ilk kutular çabuk gelsin (asıl aralık alındıktan sonra işler)
    IEnumerator InitialFill()
    {
        for (int i = 0; i < maxBoxCount; i++)
        {
            yield return Bekle(Mathf.Min(spawnInterval, 5f));
            SpawnOneBox();
        }
    }

    IEnumerator RespawnAfterDelay()
    {
        yield return Bekle(spawnInterval);
        SpawnOneBox();
    }

    // alındıktan sonra süre başlar; ikmal hattı hasarlıysa yavaş akar, duraklatmada durur
    IEnumerator Bekle(float sure)
    {
        var b = new Bekleyen { kalan = sure };
        bekleyenler.Add(b);
        while (b.kalan > 0f)
        {
            b.kalan -= Time.deltaTime * SavunmaNoktasi.IkmalHizi;
            yield return null;
        }
        bekleyenler.Remove(b);
    }

    // emniyet valfi: en yakın bekleyen kutunun süresinden düşer (en az 2 sn kalır), kazanılan süreyi döner
    public float Hizlandir(float sure)
    {
        Bekleyen en = null;
        foreach (var b in bekleyenler) if (en == null || b.kalan < en.kalan) en = b;
        if (en == null) return 0f;
        float yeni = Mathf.Max(2f, en.kalan - sure);
        float kazanc = en.kalan - yeni;
        en.kalan = yeni;
        return kazanc;
    }

    // boş noktalardan en uygununu seç
    void SpawnOneBox()
    {
        if (activeBoxCount >= maxBoxCount) return;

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
