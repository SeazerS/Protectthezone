using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class Sniper : MonoBehaviour
{
    GameManager gameManager;
    Health health;
    MermiPoint mermiPoint;
    int toplamMermi;
    int kalanMermi;
    bool baslatildiMi;

    [Header("Silah Secili mi (GameManager kontrol eder)")]
    public bool silahAktif = true;

    [Header("Silah Özellikleri")]
    public bool atesEdebilirMi;
    private float ıcerideAtesSıklıgı;
    public float dısarıdaAtesSıklıgı;
    public int menzil;

    [Header("Sekme (Spread)")]
    public float unscopedSpread = 1.2f;
    public float scopedSpread = 0.15f;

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
    public int sarjorMermi;
    public int eksikMermi;
    public TextMeshProUGUI ToplamMermi;
    public TextMeshProUGUI KalanMermi;


    [Header("Olu_Kovan")]
    public GameObject Olu_Kovan_Point;
    public GameObject Olu_Kovan_Prefab;

    [Header("Diğer")]
    private GranatePoint granatePoint;
    public AudioManager audioManager;
    public Camera benimCam;
    public Animator Animatorum;
    public GameObject Scope;
    public GameObject Crosshair;
    public Vector2 Yakınlık;
    public string SilahAdı;
    public float power;




    void Start()
    {
        toplamMermi = PlayerPrefs.GetInt(SilahAdı + "_Mermi");
        SilahBaşlangıc();
        //SarjorDoldurupYazdırma("NormalYaz");

        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();

        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();

        granatePoint = gameManager.GranateBoxSpawner;

        Yakınlık = benimCam.sensorSize;

        atesEdebilirMi = true;
        baslatildiMi = true;

        SetGorunurluk(silahAktif);
    }

    // GameManager buradan cagirir: bu silah artik ekranda ve girdiye tepki veriyor.
    public void SilahaGec()
    {
        silahAktif = true;
        SetGorunurluk(true);

        // Reload devam ediyorsa, klibin sonuna atla - Animator hic durmadigi
        // icin bu guvenli (calisan bir seyi hizlandiriyoruz, donmus bir seyi degil).
        if (Animatorum.isInitialized)
        {
            var state = Animatorum.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("MermiDegistirme") && state.normalizedTime < 1f)
            {
                Animatorum.Play("MermiDegistirme", 0, 0.999f);
            }
        }

        SarjorDoldurupYazdırma("NormalYaz");
    }

    // GameManager buradan cagirir: bu silah artik ekranda degil, girdiyi yok sayar.
    public void SilahiBirak()
    {
        silahAktif = false;
        SetGorunurluk(false);
    }

    void SetGorunurluk(bool gorunur)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = gorunur;
        }
    }

    void OnEnable()
    {
        if (baslatildiMi)
        {
            SarjorDoldurupYazdırma("NormalYaz");
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!silahAktif) return;

        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı && !GameManager.isGamePaused)
        {
            if (kalanMermi != 0 && sarjorMermi != 0)
            {
                AtesEt();

                SarjorDoldurupYazdırma("NormalYaz");

                ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;
            }
            else
            {
                bosSesi.Play();
            }
        }

        if (Input.GetKeyDown(KeyCode.R) && atesEdebilirMi && !GameManager.isGamePaused)
        {
            if (kalanMermi < sarjorMermi && toplamMermi != 0)
            {
                Animatorum.Play("MermiDegistirme");
            }
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            RaycastHit hit;

            if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out hit, 5) && !GameManager.isGamePaused)
            {
                if (hit.transform.gameObject.CompareTag("MermiKutusu"))
                {
                    MermiAlmaSesi.Play();
                    SilahTuru(hit.transform.GetComponent<MermiKutusu>().Olusan_Silah, hit.transform.GetComponent<MermiKutusu>().Olusan_Mermisi);
                    mermiPoint.NoktaSil(hit.transform.GetComponent<MermiKutusu>().noktasi);
                    Destroy(hit.transform.parent.gameObject);
                }

                if (hit.transform.CompareTag("Saglık"))
                {
                    MermiAlmaSesi.Play();
                    health = GameObject.Find("HealBoxPoint").GetComponent<Health>();
                    PlayerPrefs.SetInt("Saglık", PlayerPrefs.GetInt("Saglık") + 1);
                    health.healBoxtaken = false;
                    gameManager.HealthCounter.text = PlayerPrefs.GetInt("Saglık").ToString();
                    Destroy(hit.transform.gameObject);
                }

                if (hit.transform.CompareTag("Granate"))
                {
                    MermiAlmaSesi.Play();
                    PlayerPrefs.SetInt("Bomba", PlayerPrefs.GetInt("Bomba") + 1);
                    gameManager.GranadeCounter.text = PlayerPrefs.GetInt("Bomba").ToString();
                    granatePoint.GranateBoxtaken = false;
                    Destroy(hit.transform.gameObject);
                }
            }
        }

        if (Input.GetKeyDown(KeyCode.Y) && !GameManager.isGamePaused)
        {
            if (PlayerPrefs.GetInt("Saglık") != 0 && gameManager.AttackHeal != 1)
            {
                gameManager.HealHealtBar(Random.Range(0.09f, 0.3f));
            }
            else
            {
                audioManager.ErrorSound();
            }
        }


        if (Input.GetMouseButtonDown(1) && !GameManager.isGamePaused)
        {
            Nisan(true);
        }
        else if (Input.GetMouseButtonUp(1) && !GameManager.isGamePaused)
        {
            Nisan(false);
        }

        void Nisan(bool durum)
        {
            if (durum)
            {
                Scope.SetActive(durum);
                Crosshair.SetActive(!durum);
                Animatorum.SetBool("Zoom", durum);
                benimCam.sensorSize = new Vector2(36f, 90f);
                benimCam.cullingMask = ~(1 - 7);
            }
            else
            {
                Scope.SetActive(durum);
                Crosshair.SetActive(!durum);
                Animatorum.SetBool("Zoom", durum);
                benimCam.sensorSize = Yakınlık;
                benimCam.cullingMask = -1;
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
    }

    public void SilahBaşlangıc()
    {
        if (toplamMermi <= sarjorMermi)
        {
            int olusanBirikim = kalanMermi + toplamMermi;
            if (olusanBirikim > sarjorMermi)
            {
                toplamMermi -= sarjorMermi - kalanMermi;
                kalanMermi = sarjorMermi;
                PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
            }
            else
            {
                kalanMermi = olusanBirikim;
                toplamMermi -= olusanBirikim - kalanMermi;
                PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
            }
        }
        else
        {
            kalanMermi = sarjorMermi;

            toplamMermi -= sarjorMermi - kalanMermi;

            PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
            kalanMermi = sarjorMermi;
        }

        ToplamMermi.text = toplamMermi.ToString();
        KalanMermi.text = kalanMermi.ToString();

    }

    public void SarjorDoldurupYazdırma(string tur)
    {
        switch (tur)
        {
            case "MermiVar":

                if (toplamMermi <= sarjorMermi)
                {
                    int olusanBirikim = kalanMermi + toplamMermi;
                    if (olusanBirikim > sarjorMermi)
                    {
                        toplamMermi -= sarjorMermi - kalanMermi;
                        kalanMermi = sarjorMermi;
                        PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    }
                    else
                    {
                        toplamMermi -= olusanBirikim - kalanMermi;
                        kalanMermi = olusanBirikim;
                        PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    }
                }
                else
                {
                    toplamMermi -= sarjorMermi - kalanMermi;
                    PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
                    kalanMermi = sarjorMermi;

                }

                if (silahAktif)
                {
                    ToplamMermi.text = toplamMermi.ToString();
                    KalanMermi.text = kalanMermi.ToString();
                }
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

                if (silahAktif)
                {
                    ToplamMermi.text = toplamMermi.ToString();
                    KalanMermi.text = kalanMermi.ToString();
                }

                break;

            case "NormalYaz":
                if (silahAktif)
                {
                    ToplamMermi.text = toplamMermi.ToString();
                    KalanMermi.text = kalanMermi.ToString();
                }
                break;

        }
    }

    public void SarjorSound()
    {
        // Ses sadece aktif silahtan calsin - mermi sayimi (SarjorDoldurupYazdirma
        // icindeki matematik) arka planda bile dogru islemeye devam etsin.
        if (silahAktif && !sarjorSesi.isPlaying)
        {
            sarjorSesi.Play();
        }

        if (kalanMermi < sarjorMermi && toplamMermi != 0)
        {
            SarjorDoldurupYazdırma("MermiVar");
        }
        else
        {
            SarjorDoldurupYazdırma("MermiYok");
        }
    }
    public void AtesEt()
    {

        AtesParticle.Play();
        silahSesi.Play();
        Animatorum.Play("AtesEt");

        kalanMermi--;

        float currentSpread = Scope.activeSelf ? scopedSpread : unscopedSpread;
        Vector3 atesYonu = Quaternion.AngleAxis(Random.Range(-currentSpread, currentSpread), benimCam.transform.up) * benimCam.transform.forward;
        atesYonu = Quaternion.AngleAxis(Random.Range(-currentSpread, currentSpread), benimCam.transform.right) * atesYonu;

        RaycastHit hit;

        if (Physics.Raycast(benimCam.transform.position, atesYonu, out hit, menzil) && !GameManager.isGamePaused)
        {

            if (hit.transform.CompareTag("Dusman"))
            {
                ParticleSystem kanEfekti = Instantiate(KanEfekct, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(kanEfekti.gameObject, 0.7f);

                hit.transform.GetComponent<Dusman>().EnemyHeal(power);
            }
            else if (hit.transform.CompareTag("DevrilenObje"))
            {
                Rigidbody rb = hit.transform.GetComponent<Rigidbody>();
                rb.AddForce(-hit.normal * 2f, ForceMode.Impulse);
                ParticleSystem mermiİzi = Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(mermiİzi.gameObject, 0.7f);
            }
            else
            {
                ParticleSystem mermiİzi = Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
                Destroy(mermiİzi.gameObject, 0.7f);
            }

            Instantiate(Olu_Kovan_Prefab, Olu_Kovan_Point.transform.position, Quaternion.LookRotation(atesYonu));

        }
    }
}