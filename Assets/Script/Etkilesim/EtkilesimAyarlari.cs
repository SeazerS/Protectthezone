using UnityEngine;

// sahne eşyalarıyla etkileşim ayarları (Resources/EtkilesimAyarlari): patlayan varil efektleri, sesleri
[CreateAssetMenu(fileName = "EtkilesimAyarlari", menuName = "Oyun/Etkilesim Ayarlari")]
public class EtkilesimAyarlari : ScriptableObject
{
    [Header("Patlayan varil / gaz tupu")]
    [Tooltip("Alev alan varilin ustunde yanan ates (Prefab/Ates/Ates_Kucuk).")]
    public GameObject alev;
    [Tooltip("Patlamadan sonra yerde kalan ates + yanik izi (Prefab/Ates/Ates_Zemin).")]
    public GameObject zeminAtesi;
    public AudioClip alevAlma;
    public AudioClip tislama;
    [Tooltip("Yerdeki ates yanarken cıtırtı (dongu).")]
    public AudioClip atesSesi;
    [Tooltip("Zemin atesi bu kadar sn yanar.")]
    public float zeminAtesiSuresi = 7f;

    [Header("Kirmizi varil")]
    public float varilCani = 50f;
    public float varilYaricapi = 4.5f;
    public float varilFitili = 1.6f;
    [Tooltip("Boss / devin aldigi hasar = bombaHasari x bu.")]
    public float varilBossCarpani = 0.6f;

    [Header("Gaz tupu")]
    public float tupCani = 35f;
    public float tupYaricapi = 3.6f;
    public float tupFitili = 0.9f;
    public float tupBossCarpani = 0.4f;

    static EtkilesimAyarlari ornek;
    public static EtkilesimAyarlari Al()
    {
        if (ornek == null) ornek = Resources.Load<EtkilesimAyarlari>("EtkilesimAyarlari");
        return ornek;
    }
}

// GameManager.Start çağırır: oyuncu eşyaları itsin, kırmızı varil ve gaz tüpleri patlasın
public static class Etkilesim
{
    public static void Kur()
    {
        var oyuncu = Object.FindObjectOfType<DusmeKorumasi>();
        if (oyuncu != null && oyuncu.GetComponent<OyuncuItme>() == null) oyuncu.gameObject.AddComponent<OyuncuItme>();

        // oyuncunun gövdesi eşyaya girince fizik onu çok sert itip deviriyordu: yavaş ayrılsın, gerisini OyuncuItme yapsın
        foreach (var rb in Object.FindObjectsOfType<Rigidbody>())
            if (!rb.isKinematic && rb.CompareTag("DevrilenObje")) rb.maxDepenetrationVelocity = 1.2f;

        var ayar = EtkilesimAyarlari.Al();
        foreach (var c in Object.FindObjectsOfType<Collider>())
        {
            var go = c.gameObject;
            if (c.isTrigger || go.GetComponent<PatlayanVaril>() != null) continue;
            // harita kurucuları eşyayı model adıyla koyuyor
            bool varil = go.name.StartsWith("Barrel_01"), tup = go.name.StartsWith("propane_tank");
            if (!varil && !tup) continue;
            var p = go.AddComponent<PatlayanVaril>();
            p.tup = tup;
            if (ayar == null) continue;
            p.can = tup ? ayar.tupCani : ayar.varilCani;
            p.yaricap = tup ? ayar.tupYaricapi : ayar.varilYaricapi;
            p.fitil = tup ? ayar.tupFitili : ayar.varilFitili;
            p.bossCarpani = tup ? ayar.tupBossCarpani : ayar.varilBossCarpani;
        }
    }
}
