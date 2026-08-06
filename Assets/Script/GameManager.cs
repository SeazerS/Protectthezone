using System.Collections;
using UnityEngine;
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

    [Header("Digerleri")]
    public float enemyOutTime;
    public Image HealtBar;
    public GameObject[] HealBoxPoint;
    public GameObject HealBox;
    public bool healBoxtaken;
    public int HealtBoxTime;

    float AttackHeal;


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
    }

    /*public void HealBoxActive()
    {
        if (!healBoxtaken)
        {
            int index = Random.Range(0, HealBoxPoint.Length);
            Instantiate(HealBox, HealBoxPoint[index].transform.position, Quaternion.identity);
            healBoxtaken = true;
        }
    }*/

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

        IEnumerator EnemySpawnTime()
        {

            while (true)
            {
                yield return new WaitForSeconds(enemyOutTime);

                int Enemynum = Random.Range(0, Enemys.Length);
                int EnemySp = Random.Range(0, EnemySpawnPoint.Length);
                int EnemyAt = Random.Range(0, EnemyAttackPoint.Length);

                GameObject obje = Instantiate(Enemys[Enemynum], EnemySpawnPoint[EnemySp].transform.position, Quaternion.identity);
                obje.GetComponent<Dusman>().DusmanBelirtec(EnemyAttackPoint[EnemyAt]);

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
        Debug.Log("OYUN BİTTİ");
    }

}
