using UnityEngine;

// Bir dalganin (asamanin) butun sayilari. Degerler elle de girilebilir; tutarli bir egri icin
// Oyun > Denge > Uygula (Assets/Editor/DengeKurulum.cs) butun asamalari tek tablodan yazar.
[CreateAssetMenu(fileName = "Stage_", menuName = "Oyun/Stage Data")]
public class StageData : ScriptableObject
{
    // Dalgada kesin olarak kac tane hangi zombi cikacagi. Rastgele secim yerine kesin sayi: her oyunda
    // ayni zorluk (eskiden agirlikli rastgele listeden cekiliyordu, bir oyunda 1 dev, digerinde 4 dev cikabiliyordu).
    [System.Serializable]
    public class TurSayisi
    {
        public GameObject prefab;
        [Tooltip("Bu dalgada kac tane.")]
        public int adet = 1;
        [Tooltip("Dalganin bu orani dogmadan bu tur gelmez (0 = en bastan gelebilir, 0.4 = ilk %40 dogduktan sonra). " +
                 "Guclu turler (parazit, dev) dalganin basinda gelmesin diye.")]
        [Range(0f, 1f)] public float enErkenOran = 0f;
    }

    [Header("Zorluk")]
    [Tooltip("Bilgi: turler listesindeki adetlerin toplami (turler bossa rastgele listeden bu kadar zombi dogar).")]
    public int totalEnemyCount = 10;
    public float spawnInterval = 3f;
    public int enemiesPerSpawn = 1;
    [Tooltip("Ayni anda sahnede yasayabilecek en fazla zombi (0 = sinirsiz). Sinir doluysa yeni zombi, biri olene kadar bekler.")]
    public int azamiCanli = 0;

    [Header("Zombi carpanlari (1 = prefabin kendi degeri)")]
    [Tooltip("Ileriki asamalarda zombileri dayanikli yapmak icin, orn. 1.5")]
    public float canCarpani = 1f;
    public float hizCarpani = 1f;
    [Tooltip("Savunma noktasina ulasan zombinin verdigi hasar carpani.")]
    public float hasarCarpani = 1f;

    [Header("Dalga bilesimi (kesin sayilar)")]
    [Tooltip("Hangi zombiden kac tane; sira karistirilir, enErkenOran kisiti uygulanir. Bos birakilirsa asagidaki rastgele liste kullanilir.")]
    public TurSayisi[] turler;

    [Header("Rastgele liste (turler bos ise)")]
    [Tooltip("Ayni prefab'i listeye birden fazla kez eklersen o tur daha sik gelir (agirlik gibi).")]
    public GameObject[] enemyPrefabs;

    [Header("Boss (istege bagli)")]
    [Tooltip("Bu asamada bir kez gelecek boss prefabi (orn. enes_baba). Bos = boss yok.")]
    public GameObject bossPrefab;
    [Tooltip("Normal zombilerin bu orani spawn olunca boss gelir (0 = dalga basinda, 1 = son zombiyle birlikte).")]
    [Range(0f, 1f)] public float bossSpawnOrani = 0.5f;
    [Tooltip("Boss'a canCarpani yerine uygulanan can carpani (1 = prefabin kendi cani). Gece bonusu bossa uygulanmaz.")]
    public float bossCanCarpani = 1f;
    [Tooltip("Boss'a hasarCarpani yerine uygulanan hasar carpani (1 = prefabin kendi yumruk hasari).")]
    public float bossHasarCarpani = 1f;

    [Header("Duyuru")]
    [Tooltip("Dalganin adi: dalga basinda 'DALGA X - ADI' diye buyuk yazilir (orn. PARAZIT SALGINI). Bos = sadece DALGA X.")]
    public string asamaAdi;
    [Tooltip("Dalga basinda 'DALGA X'in altinda kucuk yaziyla gosterilir (bos = alt yazi yok).")]
    public string duyuru;

    [Header("Kutular")]
    [Tooltip("Alinan saglik kitinden bu kadar saniye sonra yenisi dogar.")]
    public int healBoxInterval = 20;
    [Tooltip("Alinan mermi kutusunun yerine bu kadar saniye sonra yenisi dogar (haritada ayni anda en fazla MermiPoint.maxBoxCount kutu).")]
    public float ammoBoxInterval = 4f;
    [Tooltip("Alinan bomba kutusundan bu kadar saniye sonra yenisi dogar.")]
    public int granateBoxInterval = 25;
    [Tooltip("Mermi kutusundan cikan mermi, silah sirasiyla: Keles, Pompali, Magnum, Sniper. Hangi silahin kutusu cikacagi " +
             "oyuncunun yedegine gore secilir (yedegi azalan silah daha sik, GameManager.MermiKutusuIcerigi).")]
    public int[] kutuMermi = { 60, 6, 15, 5 };
    [Tooltip("Saglik kiti (Y) savunma cubugunun bu oranini doldurur (eskiden rastgele %9-30).")]
    [Range(0.05f, 1f)] public float saglikKitiOrani = 0.25f;

    // Dalgada dogacak normal zombi sayisi (turler varsa onlarin toplami).
    public int ToplamZombi
    {
        get
        {
            int toplam = 0;
            if (turler != null)
                foreach (TurSayisi t in turler) if (t != null && t.prefab != null && t.adet > 0) toplam += t.adet;
            return toplam > 0 ? toplam : totalEnemyCount;
        }
    }
}
