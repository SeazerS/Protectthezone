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
    static int savedStageIndex = 0; // gercek bellek: sadece bu oturum icinde yasiyor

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
    public GameObject PausePanel;

    public GameObject SettingsPanel;

    [Header("Granate")]
    public GameObject Granate;
    public GameObject GranateFirePoint;
    public Camera benimCam;

    public float AttackHeal;
    int remainingEnemy;

    public static bool isGamePaused = false;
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

        currentStageIndex = savedStageIndex;
        LoadStage(currentStageIndex);

        StartCoroutine(EnemySpawnTime());
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) && !isGamePaused) WeaponsChanged(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) && !isGamePaused) WeaponsChanged(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) && !isGamePaused) WeaponsChanged(2);
        if (Input.GetKeyDown(KeyCode.Alpha4) && !isGamePaused) WeaponsChanged(3);

        if (Input.GetKeyDown(KeyCode.T) && !isGamePaused)
        {
            GameObject obje = Instantiate(Granate, GranateFirePoint.transform.position, GranateFirePoint.transform.rotation);
            Vector3 Acı = Quaternion.AngleAxis(90f, benimCam.transform.forward) * benimCam.transform.forward;
            Rigidbody rb = obje.GetComponent<Rigidbody>();
            rb.AddForce(Acı * 5, ForceMode.Impulse);
            PlayerPrefs.SetInt("Bomba", PlayerPrefs.GetInt("Bomba") - 1);
            GranadeCounter.text = PlayerPrefs.GetInt("Bomba").ToString();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            PauseGame();
        }
    }

    // Weapons dizisinin sirasi: 0=Keles(Ak47), 1=Pompali, 2=Magnum, 3=Sniper.
    // Sira Inspector'da farkliysa buradaki GetComponent satirlarini ona gore degistir.
    void WeaponsChanged(int num)
    {
        // Artik hicbiri SetActive ile pasiflestirilmiyor - Animator'lari arka
        // planda calisir tutmak icin gorunurluk/girdi bayragiyla yonetiliyor.
        // Boylece reload yarida kesilse bile arka planda dogal sekilde bitip
        // idle'a geciyor, donuk kalmiyor.
        Ak47 keles = Weapons[0].GetComponent<Ak47>();
        Pompalı pompali = Weapons[1].GetComponent<Pompalı>();
        Magnum magnum = Weapons[2].GetComponent<Magnum>();
        Sniper sniper = Weapons[3].GetComponent<Sniper>();

        if (num == 0) keles.SilahaGec(); else keles.SilahiBirak();
        if (num == 1) pompali.SilahaGec(); else pompali.SilahiBirak();
        if (num == 2) magnum.SilahaGec(); else magnum.SilahiBirak();
        if (num == 3) sniper.SilahaGec(); else sniper.SilahiBirak();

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
            if (Time.timeScale != 0)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
        else
        {
            EnemyCounter.text = "0";

            if (currentStageIndex < Stages.Length - 1)
            {
                currentStageIndex++;
                savedStageIndex = currentStageIndex;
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

                GameObject obje = Instantiate(Enemys[Enemynum], EnemySpawnPoint[EnemySp].transform.position, EnemySpawnPoint[EnemySp].transform.rotation);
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
        isGamePaused = true;
    }

    void WinGame()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        WinPanel.SetActive(true);
        Time.timeScale = 0;
        isGamePaused = true;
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
        // Kaynaklari her denemede sifirlar, asama ilerlemesi (savedStageIndex) korunur.
        // Bu, sadece bu Play/build oturumu icinde gecerli - kapatip actiginda otomatik 1. asamaya doner.
        ResetPlayerResources();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Time.timeScale = 1;
        isGamePaused = false;
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    public void Settings()
    {
        SettingsPanel.SetActive(true);
        isGamePaused = true;

    }

    public void CloseSettings()
    {
        SettingsPanel.SetActive(false);
    }

    void PauseGame()
    {
        Time.timeScale = 0;
        PausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isGamePaused = true;
    }

    public void ResumePanel()
    {
        Time.timeScale = 1;
        PausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        isGamePaused = false;
    }

}