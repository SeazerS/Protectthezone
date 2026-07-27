using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class Keles : MonoBehaviour
{
    [Header("Silah Özellikleri")]
    public bool atesEdebilirMi;
    private float ıcerideAtesSıklıgı;
    public float dısarıdaAtesSıklıgı;
    public int menzil;

    public Camera benimCam;

    [Header("Ses Efekctleri")]
    public AudioSource silahSesi;
    public AudioSource sarjorSesi;
    public AudioSource bosSesi;
    public AudioSource MermiAlmaSesi;

    [Header("Particle Efekctler")]
    public ParticleSystem KanEfekct;
    public ParticleSystem Mermiİzi;
    public ParticleSystem AtesParticle;

    [Header("Şarjor")]
    int toplamMermi;
    int kalanMermi;
    public int sarjorMermi;
    public int eksikMermi;
    public TextMeshProUGUI ToplamMermi;
    public TextMeshProUGUI KalanMermi;

    [Header("Animasyon")]
    public Animator Animatorum;


    public GameObject Kovan_Point;
    public GameObject[] Kovan_Prefab;
    int kovanSırası;


    MermiPoint mermiPoint;

    public string SilahAdı;



    void Start()
    {
        toplamMermi = PlayerPrefs.GetInt(SilahAdı + "_Mermi");
        kovanSırası = 0;
        SilahBaşlangıc();
        SarjorDoldurupYazdırma("NormalYaz");

        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();

        atesEdebilirMi = true;

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı)
        {
            if (kalanMermi != 0 && sarjorMermi != 0)
            {
                AtesEt();

                if (kovanSırası <= 5 && SilahAdı != "Pompali")
                {
                    Kovan_Prefab[kovanSırası].gameObject.SetActive(true);
                    Kovan_Prefab[kovanSırası].transform.position = Kovan_Point.transform.position;
                    Rigidbody rb = Kovan_Prefab[kovanSırası].GetComponent<Rigidbody>();
                    rb.AddRelativeForce(new Vector3(-10f, 5f, 1f) * 60f);
                    kovanSırası++;
                }
                else
                {
                    kovanSırası = 0;
                }

                SarjorDoldurupYazdırma("NormalYaz");

                ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;
            }
            else
            {
                bosSesi.Play();
            }
        }

        if (Input.GetKeyDown(KeyCode.R) && atesEdebilirMi)
        {
            if (kalanMermi < sarjorMermi && toplamMermi != 0)
            {
                if (kalanMermi > 0)
                {
                    StartCoroutine(bekle());
                    SarjorDoldurupYazdırma("MermiVar");

                }
                else
                {
                    StartCoroutine(bekle());
                    SarjorDoldurupYazdırma("MermiYok");
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            RaycastHit hit;

            if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out hit, 5))
            {
                if (hit.transform.gameObject.CompareTag("MermiKutusu"))
                {
                    MermiAlmaSesi.Play();
                    SilahTuru(hit.transform.GetComponent<MermiKutusu>().Olusan_Silah, hit.transform.GetComponent<MermiKutusu>().Olusan_Mermisi);
                    mermiPoint.NoktaSil(hit.transform.GetComponent<MermiKutusu>().noktasi);
                    Destroy(hit.transform.parent.gameObject);

                }
            }
        }
    }

    IEnumerator bekle()
    {
        atesEdebilirMi = false;
        Animatorum.Play("MermiDegistirme");

        yield return new WaitForSeconds(1f);

        atesEdebilirMi = true;
    }

    void SilahTuru(string silahTuru, int mermiSayisi)
    {
        switch (silahTuru)
        {
            case "Keles":
                PlayerPrefs.SetInt("Taramali_Mermi", PlayerPrefs.GetInt("Taramali_Mermi") + mermiSayisi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
            case "Pompali":
                toplamMermi += mermiSayisi;
                PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
            case "Magnum":
                PlayerPrefs.SetInt("Magnum_Mermi", PlayerPrefs.GetInt("Magnum_Mermi") + mermiSayisi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
            case "Sniper":
                PlayerPrefs.SetInt("Sniper_Mermi", PlayerPrefs.GetInt("Sniper_Mermi") + mermiSayisi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
        }
    }

    void SilahBaşlangıc()
    {
        if (toplamMermi <= sarjorMermi)
        {
            kalanMermi = toplamMermi;
            toplamMermi = 0;
            PlayerPrefs.SetInt(SilahAdı + "_Mermi", 0);
        }
        else
        {
            kalanMermi = sarjorMermi;
            toplamMermi -= sarjorMermi;
            PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
        }
    }
    void SarjorDoldurupYazdırma(string tur)
    {
        switch (tur)
        {
            case "MermiVar":

                if (toplamMermi <= sarjorMermi)
                {
                    int olusanBirikim = kalanMermi + toplamMermi;
                    if (olusanBirikim > sarjorMermi)
                    {
                        kalanMermi = sarjorMermi;
                        toplamMermi -= olusanBirikim - sarjorMermi;
                        PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    }
                    else
                    {
                        kalanMermi += olusanBirikim;
                        toplamMermi = 0;
                        PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    }
                }
                else
                {
                    toplamMermi -= sarjorMermi - kalanMermi;
                    PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    kalanMermi = sarjorMermi;

                }

                ToplamMermi.text = toplamMermi.ToString();
                KalanMermi.text = kalanMermi.ToString();
                break;

            case "MermiYok":
                if (toplamMermi <= sarjorMermi)
                {
                    kalanMermi = toplamMermi;

                    toplamMermi = 0;

                }
                else
                {
                    toplamMermi -= sarjorMermi;
                    kalanMermi = sarjorMermi;
                }

                ToplamMermi.text = toplamMermi.ToString();
                KalanMermi.text = kalanMermi.ToString();

                break;

            case "NormalYaz":
                KalanMermi.text = kalanMermi.ToString();
                ToplamMermi.text = toplamMermi.ToString();
                break;

        }
    }

    public void SarjorSound()
    {
        if (!sarjorSesi.isPlaying)
        {
            sarjorSesi.Play();
        }
    }

    public void AtesEt()
    {

        AtesParticle.Play();
        silahSesi.Play();
        Animatorum.Play("AtesEt");

        kalanMermi--;

        RaycastHit hit;

        if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out hit, menzil))
        {

            if (hit.transform.CompareTag("Dusman"))
            {
                Instantiate(KanEfekct, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else if (hit.transform.CompareTag("DevrilenObje"))
            {
                Rigidbody rb = hit.transform.GetComponent<Rigidbody>();
                rb.AddForce(-hit.normal * 2f, ForceMode.Impulse);
                Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
            }
            else
            {
                Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
            }

        }
    }
}
