using UnityEngine;

[CreateAssetMenu(fileName = "Stage_", menuName = "Oyun/Stage Data")]
public class StageData : ScriptableObject
{
    [Header("Zorluk")]
    public int totalEnemyCount = 10;
    public float spawnInterval = 3f;
    public int enemiesPerSpawn = 1;

    [Header("Zombi carpanlari (1 = prefabin kendi degeri)")]
    [Tooltip("Ileriki asamalarda zombileri dayanikli yapmak icin, orn. 1.5")]
    public float canCarpani = 1f;
    public float hizCarpani = 1f;
    [Tooltip("Savunma noktasina ulasan zombinin verdigi hasar carpani.")]
    public float hasarCarpani = 1f;

    [Header("Bu asamada spawn olabilecek zombi prefablari")]
    public GameObject[] enemyPrefabs;

    [Header("Boss (istege bagli)")]
    [Tooltip("Bu asamada bir kez gelecek boss prefabi (orn. enes_baba). Bos = boss yok.")]
    public GameObject bossPrefab;
    [Tooltip("Normal zombilerin bu orani spawn olunca boss gelir (0 = dalga basinda, 1 = en sonda).")]
    [Range(0f, 1f)] public float bossSpawnOrani = 0.5f;

    [Header("Kutu spawn sureleri")]
    public int healBoxInterval = 20;
    public float ammoBoxInterval = 4f;
    public int granateBoxInterval = 25;
}