using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("Silah")]
    public GameObject[] Weapons;

    [Header("Ses")]
    public AudioSource ChangeWeaponSound;

    [Header("Asamalar")]
    public StageData[] Stages;
    public TextMeshProUGUI StageCounter; // opsiyonel, atamazsan sorun olmaz
    int currentStageIndex;

    [Header("Kutular")]
    public Health HealthBox;
    public MermiPoint AmmoBox;
    public GranatePoint GranateBoxSpawner;

    [Header("DusmanAyarları")]
    GameObject[] Enemys;               // artık StageData'dan geliyor, Inspector'dan gizlendi
    public GameObject[] EnemySpawnPoint;
    public GameObject[] EnemyAttackPoint;
    int enemyNumber;                   // artık StageData'dan geliyor
    float enemyOutTime;                // artık StageData'dan geliyor
    int enemiesPerSpawn;
    public TextMeshProUGUI EnemyCounter;

    [Header("Digerleri")]
    public Image HealtBar;

    public TextMeshProUGUI HealthCounter;
    public TextMeshProUGUI GranadeCounter;

    [Header("Paneller")]
    public GameObject GameOverPanel;
    public GameObject WinPanel;

    [Header("Granate")]
    public GameObject Granate;
    public GameObject GranateFirePoint;
    public Camera benimCam;

    public float AttackHeal;
    int remainingEnemy;

    // Start is called before the first frame update
    void Start()
    {
        AttackHeal = 1;
        if (!PlayerPrefs.HasKey("Oyunbasladımı"))
        {
            ResetPlayerResources();
            PlayerPrefs.SetInt("Oyunbasladımı", 1);
        }
        HealthCounter.text = PlayerPrefs.GetInt("Saglık").ToString();
        GranadeCounter.text = PlayerPrefs.GetInt("Bomba").ToString();

        currentStageIndex = PlayerPrefs.GetInt("SonAsama", 0);
        LoadStage(currentStageIndex);

        StartCoroutine(EnemySpawnTime());
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) WeaponsChanged(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) WeaponsChanged(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) WeaponsChanged(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) WeaponsChanged(3);

        if (Input.GetKeyDown(KeyCode.T))
        {
            GameObject obje = Instantiate(Granate, GranateFirePoint.transform.position, GranateFirePoint.transform.rotation);
            Vector3 Acı = Quaternion.AngleAxis(90f, benimCam.transform.forward) * benimCam.transform.forward;
            Rigidbody rb = obje.GetComponent<Rigidbody>();
            rb.AddForce(Acı * 5, ForceMode.Impulse);
            PlayerPrefs.SetInt("Bomba", PlayerPrefs.GetInt("Bomba") - 1);
            GranadeCounter.text = PlayerPrefs.GetInt("Bomba").ToString();
        }
    }

    void WeaponsChanged(int num)
    {
        foreach (GameObject Silah in Weapons)
        {
            Silah.SetActive(false);
        }
        Weapons[num].SetActive(true);
        ChangeWeaponSound.Play();
    }

    void LoadStage(int index)
    {
        StageData stage = Stages[index];

        Enemys = stage.enemyPrefabs;
        enemyNumber = stage.totalEnemyCount;
        enemyOutTime = stage.spawnInterval;
        enemiesPerSpawn = Mathf.Max(1, stage.enemiesPerSpawn);

        HealthBox.HealtBoxTime = stage.healBoxInterval;
        AmmoBox.spawnInterval = stage.ammoBoxInterval;
        GranateBoxSpawner.GranatetBoxTime = stage.granateBoxInterval;

        remainingEnemy = enemyNumber;
        EnemyCounter.text = enemyNumber.ToString();

        if (StageCounter != null)
        {
            StageCounter.text = (index + 1) + " / " + Stages.Length;
        }

        // Yeni asama, savunma noktasini tam can ile karsiliyor.
        // Hasarin asamalar arasi tasinmasini istersen bu iki satiri sil.
        HealtBar.fillAmount = 1f;
        AttackHeal = 1f;
    }

    public void EnemyCounterUpdate()
    {
        remainingEnemy--;
        if (remainingEnemy > 0)
        {
            EnemyCounter.text = remainingEnemy.ToString();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            EnemyCounter.text = "0";

            if (currentStageIndex < Stages.Length - 1)
            {
                currentStageIndex++;
                PlayerPrefs.SetInt("SonAsama", currentStageIndex);
                LoadStage(currentStageIndex);
            }
            else
            {
                WinGame();
            }
        }
    }

    IEnumerator EnemySpawnTime()
    {
        while (true)
        {
            yield return new WaitForSeconds(enemyOutTime);

            int spawnedThisTick = 0;
            while (enemyNumber > 0 && spawnedThisTick < enemiesPerSpawn)
            {
                int Enemynum = Random.Range(0, Enemys.Length);
                int EnemySp = Random.Range(0, EnemySpawnPoint.Length);
                int EnemyAt = Random.Range(0, EnemyAttackPoint.Length);

                GameObject obje = Instantiate(Enemys[Enemynum], EnemySpawnPoint[EnemySp].transform.position, Quaternion.identity);
                obje.GetComponent<Dusman>().DusmanBelirtec(EnemyAttackPoint[EnemyAt]);

                enemyNumber--;
                spawnedThisTick++;
            }
        }
    }

    public void HealHealtBar(float healPower)
    {
        HealtBar.fillAmount += healPower;
        AttackHeal = HealtBar.fillAmount;
        PlayerPrefs.SetInt("Saglık", PlayerPrefs.GetInt("Saglık") - 1);
        HealthCounter.text = PlayerPrefs.GetInt("Saglık").ToString();
    }

    public void AttackHealtBar(float dusmanPower)
    {
        HealtBar.fillAmount -= dusmanPower;
        AttackHeal = HealtBar.fillAmount;

        if (AttackHeal <= 0)
        {
            GameOver();
        }
    }

    void GameOver()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameOverPanel.SetActive(true);
        Time.timeScale = 0;
    }

    void WinGame()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        WinPanel.SetActive(true);
        Time.timeScale = 0;
    }

    void ResetPlayerResources()
    {
        PlayerPrefs.SetInt("Taramali_Mermi", 120);
        PlayerPrefs.SetInt("Pompali_Mermi", 30);
        PlayerPrefs.SetInt("Magnum_Mermi", 28);
        PlayerPrefs.SetInt("Saglık", 1);
        PlayerPrefs.SetInt("Bomba", 5);
        PlayerPrefs.SetInt("Sniper_Mermi", 20);
    }

    public void RestartGame()
    {
        // Kaynaklari her denemede sifirlar, asama ilerlemesini (checkpoint) korur.
        // Tamamen bastan basla istiyorsan PlayerPrefs.DeleteKey("SonAsama") da ekle.
        ResetPlayerResources();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Time.timeScale = 1;
    }

    public void ExitGame()
    {
        Application.Quit();
    }

}