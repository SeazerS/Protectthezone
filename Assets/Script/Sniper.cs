using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class Sniper : MonoBehaviour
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

    [Header("Diğer")]
    public Animator Animatorum;
    public GameObject Scope;
    public GameObject Crosshair;
    public Vector2 Yakınlık;

    MermiPoint mermiPoint;

    public string SilahAdı;



    void Start()
    {
        toplamMermi = PlayerPrefs.GetInt(SilahAdı + "_Mermi");
        SilahBaşlangıc();
        SarjorDoldurupYazdırma("NormalYaz");

        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();

        Yakınlık = benimCam.sensorSize;

        atesEdebilirMi = true;

    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı)
        {
            if (kalanMermi != 0 && sarjorMermi != 0)
            {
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
                Animatorum.Play("MermiDegistirme");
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


        if (Input.GetKeyDown(KeyCode.Mouse1))
        {
            Nisan(true);
            benimCam.cullingMask = ~(1 - 7);

        }
        else if (Input.GetKeyUp(KeyCode.Mouse1))
        {
            Nisan(false);
            benimCam.cullingMask = -1;
        }
    }

    public void Nisan(bool durum)
    {
        if (durum)
        {
            Scope.SetActive(durum);
            Crosshair.SetActive(!durum);
            Animatorum.SetBool("Zoom", durum);
            benimCam.sensorSize = new Vector2(36f, 90f);
        }
        else
        {
            Scope.SetActive(durum);
            Crosshair.SetActive(!durum);
            Animatorum.SetBool("Zoom", durum);
            benimCam.sensorSize = Yakınlık;
        }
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
                PlayerPrefs.SetInt("Pompali_Mermi", PlayerPrefs.GetInt("Pompali_Mermi") + mermiSayisi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
            case "Magnum":
                PlayerPrefs.SetInt("Magnum_Mermi", PlayerPrefs.GetInt("Magnum_Mermi") + mermiSayisi);
                SarjorDoldurupYazdırma("NormalYaz");
                break;
            case "Sniper":
                toplamMermi += mermiSayisi;
                PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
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

            if (kalanMermi <= sarjorMermi && toplamMermi != 0)
            {
                SarjorDoldurupYazdırma("MermiVar");
            }
            else
            {
                SarjorDoldurupYazdırma("MermiYok");
            }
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
