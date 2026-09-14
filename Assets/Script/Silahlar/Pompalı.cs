using Cinemachine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class Pompalı : MonoBehaviour
{
    GameManager gameManager;
    Health health;
    MermiPoint mermiPoint;
    Cinemachine3rdPersonFollow the3rd;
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

    [Header("Sacma (Pellet)")]
    public int pelletCount = 6;
    public float pelletSpreadAngle = 3f;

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
    public GameObject Olu_Kovan_Point2;
    public GameObject Olu_Kovan_Prefab;

    [Header("Diğer")]
    private GranatePoint granatePoint;
    public AudioManager audioManager;
    public Animator Animatorum;
    public string SilahAdı;
    public float power;
    public CinemachineVirtualCamera VirtualCam;
    public Camera benimCam;



    void Start()
    {
        toplamMermi = PlayerPrefs.GetInt(SilahAdı + "_Mermi");
        SilahBaşlangıc();

        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();

        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();

        the3rd = VirtualCam.GetCinemachineComponent<Cinemachine3rdPersonFollow>();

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

                StartCoroutine(ScreenShake(.1f, .05f));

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

        if (Input.GetKeyDown(KeyCode.E) && !GameManager.isGamePaused)
        {
            RaycastHit hit;
            if (Physics.Raycast(benimCam.transform.position, benimCam.transform.forward, out hit, 5))
            {
                KutuTemasi(hit.collider);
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
    }

    // Artik Unity'nin kendi OnTriggerEnter'i degil - Capsule'daki
    // PickupYonlendirici bu silah AKTIFKEN buraya havale ediyor.
    public void KutuTemasi(Collider other)
    {
        MermiKutusu kutu = other.GetComponentInParent<MermiKutusu>();
        if (kutu != null)
        {
            MermiAlmaSesi.Play();
            SilahTuru(kutu.Olusan_Silah, kutu.Olusan_Mermisi);
            mermiPoint.NoktaSil(kutu.noktasi);
            Destroy(kutu.gameObject);
            return;
        }

        if (other.GetComponentInParent<Health>() != null || other.CompareTag("Saglık"))
        {
            MermiAlmaSesi.Play();
            health = GameObject.Find("HealBoxPoint").GetComponent<Health>();
            PlayerPrefs.SetInt("Saglık", PlayerPrefs.GetInt("Saglık") + 1);
            health.healBoxtaken = false;
            gameManager.HealthCounter.text = PlayerPrefs.GetInt("Saglık").ToString();
            Destroy(other.gameObject);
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
                    KalanMermi.text = kalanMermi.ToString();
                    ToplamMermi.text = toplamMermi.ToString();
                }
                break;

        }
    }

    IEnumerator ScreenShake(float duration, float magnitude)
    {
        float elapsed = 0f;

        Vector3 originalOffset = the3rd.ShoulderOffset;

        while (elapsed < duration)
        {
            float x = Random.Range(-magnitude, magnitude);
            float y = Random.Range(-magnitude, magnitude);

            the3rd.ShoulderOffset = originalOffset + new Vector3(x, y, 0f);

            elapsed += Time.deltaTime;

            yield return null;
        }

        the3rd.ShoulderOffset = originalOffset;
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

        GameObject kovanNoktasi = (kalanMermi / 2 >= 1) ? Olu_Kovan_Point : Olu_Kovan_Point2;

        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 sacmaYonu = Quaternion.AngleAxis(Random.Range(-pelletSpreadAngle, pelletSpreadAngle), benimCam.transform.up) * benimCam.transform.forward;
            sacmaYonu = Quaternion.AngleAxis(Random.Range(-pelletSpreadAngle, pelletSpreadAngle), benimCam.transform.right) * sacmaYonu;

            RaycastHit hit;

            if (Physics.Raycast(benimCam.transform.position, sacmaYonu, out hit, menzil) && !GameManager.isGamePaused)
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
                    Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
                }
                else
                {
                    Instantiate(Mermiİzi, hit.point, Quaternion.LookRotation(hit.normal));
                }
            }

            Instantiate(Olu_Kovan_Prefab, kovanNoktasi.transform.position, Quaternion.LookRotation(sacmaYonu));
        }

    }
}