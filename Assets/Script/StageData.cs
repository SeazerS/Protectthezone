using UnityEngine;

[CreateAssetMenu(fileName = "Stage_", menuName = "Oyun/Stage Data")]
public class StageData : ScriptableObject
{
    [Header("Zorluk")]
    public int totalEnemyCount = 10;
    public float spawnInterval = 3f;
    public int enemiesPerSpawn = 1;

    [Header("Bu asamada spawn olabilecek zombi prefablari")]
    public GameObject[] enemyPrefabs;

    [Header("Kutu spawn sureleri")]
    public int healBoxInterval = 20;
    public float ammoBoxInterval = 4f;
    public int granateBoxInterval = 25;
}