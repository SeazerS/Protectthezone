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

    [Header("DusmanAyarları")]
    public GameObject[] Enemys;
    public GameObject[] EnemySpawnPoint;
    public GameObject[] EnemyAttackPoint;
    public int enemyNumber;
    public TextMeshProUGUI EnemyCounter;

    [Header("Digerleri")]
    public Image HealtBar;
    public GameObject[] HealBoxPoint;
    public GameObject HealBox;
    public bool healBoxtaken;
    public int HealtBoxTime;

    public float enemyOutTime;

    [Header("Paneller")]
    public GameObject GameOverPanel;
    public GameObject WinPanel;

    [Header("Granate")]
    public GameObject Granate;
    public GameObject GranatePoint;
    public Camera benimCam;


    float AttackHeal;
    int remainingEnemy;



    // Start is called before the first frame update
    void Start()
    {
        healBoxtaken = false;

        if (!PlayerPrefs.HasKey("Oyunbasladımı"))
        {
            PlayerPrefs.SetInt("Taramali_Mermi", 120);
            PlayerPrefs.SetInt("Pompali_Mermi", 30);
            PlayerPrefs.SetInt("Magnum_Mermi", 28);
            PlayerPrefs.SetInt("Sniper_Mermi", 20);

            PlayerPrefs.SetInt("Oyunbasladımı", 1);
        }
        StartCoroutine(EnemySpawnTime());
        StartCoroutine(HealBoxActive());

        remainingEnemy = enemyNumber;
        EnemyCounter.text = enemyNumber.ToString();
    }

    // Update is called once per frame
    void Update()
    {

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            //referans.SarjorDoldurupYazdırma("NormalYaz");
            WeaponsChanged(0);
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            //referans1.SarjorDoldurupYazdırma("NormalYaz");
            WeaponsChanged(1);
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            //referans2.SarjorDoldurupYazdırma("NormalYaz");
            WeaponsChanged(2);
        }
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            //referans3.SarjorDoldurupYazdırma("NormalYaz");
            WeaponsChanged(3);
        }

        if (Input.GetKeyDown(KeyCode.T))
        {
            GameObject obje = Instantiate(Granate, GranatePoint.transform.position, GranatePoint.transform.rotation);
            Vector3 Acı = Quaternion.AngleAxis(90f, benimCam.transform.forward) * benimCam.transform.forward;
            Rigidbody rb = obje.GetComponent<Rigidbody>();
            rb.AddForce(Acı * 3f, ForceMode.Impulse);
        }
    }
    IEnumerator HealBoxActive()
    {
        while (true)
        {
            yield return new WaitForSeconds(HealtBoxTime);

            if (healBoxtaken == false)
            {
                int index = Random.Range(0, HealBoxPoint.Length);
                Instantiate(HealBox, HealBoxPoint[index].transform.position, Quaternion.identity);
                healBoxtaken = true;
            }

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
            WinGame();
        }

    }

    IEnumerator EnemySpawnTime()
    {
        while (true)
        {
            yield return new WaitForSeconds(enemyOutTime);

            if (enemyNumber > 0)
            {
                int Enemynum = Random.Range(0, Enemys.Length);
                int EnemySp = Random.Range(0, EnemySpawnPoint.Length);
                int EnemyAt = Random.Range(0, EnemyAttackPoint.Length);

                GameObject obje = Instantiate(Enemys[Enemynum], EnemySpawnPoint[EnemySp].transform.position, Quaternion.identity);
                obje.GetComponent<Dusman>().DusmanBelirtec(EnemyAttackPoint[EnemyAt]);

                enemyNumber--;
            }
        }

    }

    public void HealHealtBar(float healPower)
    {
        HealtBar.fillAmount += healPower;
        AttackHeal = HealtBar.fillAmount;
        if (AttackHeal >= 1)
        {
            AttackHeal = 1;
        }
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

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Time.timeScale = 1;
    }

    public void ExitGame()
    {
        Application.Quit();
    }

}
