using UnityEngine;

// 02.12: sert yüzeye sıyırarak gelen mermi seker: kızgın kısa iz, kıvılcım, kor ışığı, vızıltı. Dik gelen mermi nadiren seker.
// Yalnız görüntü ve ses; hasar vermez (dengeyi bozmasın)
public static class Sekme
{
    // oyuncu (8) ve Ignore Raycast (2, kovanlar) dışında her şey
    static readonly int Maske = Physics.DefaultRaycastLayers & ~((1 << 2) | (1 << 8));
    static float sonSes = -10f;

    // test için: son seken mermi sayısı (beton / metal)
    public static int Sayac { get; private set; }

    // pay: saçmada tane payı (1/6): sekme olasılığı da küçülür
    public static bool Dene(RaycastHit hit, Vector3 yon, float pay = 1f)
    {
        if (hit.collider == null || yon.sqrMagnitude < 1e-6f) return false;
        YuzeySesi y = hit.collider.GetComponentInParent<YuzeySesi>();
        YuzeySesi.Tur tur = y != null ? y.tur : YuzeySesi.Tur.Beton;
        bool metal = tur == YuzeySesi.Tur.Metal;
        if (!metal && tur != YuzeySesi.Tur.Beton) return false;
        // 02.12 kış: kara giren mermi sekmez
        if (!metal && KarEfektleri.Karli(hit.normal)) return false;

        yon.Normalize();
        float siyirma = 1f - Mathf.Clamp01(Vector3.Dot(-yon, hit.normal));
        float s2 = siyirma * siyirma;
        float olasilik = (metal ? Mathf.Lerp(0.06f, 0.85f, s2) : Mathf.Lerp(0.025f, 0.6f, s2)) * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(pay));
        if (Random.value > olasilik) return false;

        // yansıyan yön, yüzey boyunca dağılır, biraz da yüzeyden kalkar
        Vector3 r = Vector3.Reflect(yon, hit.normal);
        r = Quaternion.AngleAxis(Random.Range(-16f, 16f), hit.normal) * r;
        r = (r + hit.normal * Random.Range(0.04f, 0.3f) * (1.2f - siyirma)).normalized;
        Vector3 bas = hit.point + hit.normal * 0.03f;
        float uzun = Random.Range(4f, 13f);
        Vector3 son = Physics.Raycast(bas, r, out RaycastHit h2, uzun, Maske, QueryTriggerInteraction.Ignore) ? h2.point : bas + r * uzun;
        SilahEfektleri.SekmeEfekti(hit.point, hit.normal, bas, son, r, metal);
        Sayac++;

        var k = SesKutuphanesi.Al();
        // seride vızıltılar üst üste yığılmasın
        if (k != null && Time.time - sonSes > 0.07f)
        {
            sonSes = Time.time;
            SesCalar.Cal(k.sekme, hit.point, metal ? 0.6f : 0.5f, 0.9f, 1.12f, 2.5f, 60f);
        }
        return true;
    }
}
