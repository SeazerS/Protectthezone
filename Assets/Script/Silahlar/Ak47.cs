using TMPro;
using UnityEngine;
using StarterAssets;

public class Ak47 : MonoBehaviour
{
    GameManager gameManager;
    Health health;
    MermiPoint mermiPoint;
    int kovanSırası;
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
    public FirstPersonController playerController;
    public float minSpread = 0f;
    public float maxSpread = 4f;
    public float spreadPerShot = 0.6f;
    public float spreadRecoverySpeed = 3f;
    public float movementSpreadBonus = 2.5f;
    float currentSpread;

    [Header("Prosedürel Geri Tepme")]
    public float recoilKickDistance = 0.1f;
    public float maxRecoilOffset = 0.4f;
    public float recoilRecoverySpeed = 1f;
    float currentRecoilOffset;
    float lastAppliedRecoilOffset;

    [Header("Silah (geri tepen obje)")]
    public Transform recoilTarget;
    public Vector3 recoilTargetAxis = new Vector3(0f, 0f, -1f);

    [Header("El (kemik kökü - eksen/ölçek farklı olabilir, dene ayarla)")]
    public Transform recoilHands;
    public Vector3 recoilHandsAxis = new Vector3(0f, 0f, -1f);
    public float recoilHandsScale = 1f;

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

    [Header("Diğer")]
    private GranatePoint granatePoint;
    public AudioManager audioManager;
    public Camera benimCam;
    public Animator Animatorum;
    public string SilahAdı;
    public float power;

    [Header("Kovan")]
    public GameObject Kovan_Point;
    public GameObject[] Kovan_Prefab;

    [Header("Olu_Kovan")]
    public GameObject Olu_Kovan_Point;
    public GameObject Olu_Kovan_Prefab;




    void Start()
    {
        toplamMermi = PlayerPrefs.GetInt(SilahAdı + "_Mermi");
        kovanSırası = 0;
        SilahBaşlangıc();

        mermiPoint = GameObject.Find("MermiYerleri").GetComponent<MermiPoint>();

        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();

        granatePoint = gameManager.GranateBoxSpawner;

        atesEdebilirMi = true;
        baslatildiMi = true;

        SetGorunurluk(silahAktif);
    }

    // GameManager buradan cagirir: bu silah artik ekranda ve girdiye tepki veriyor.
    // Animator'a KASITLI olarak dokunmuyoruz - obje hic pasiflesmedigi icin
    // Animator arka planda calismaya devam etti, zaten dogru yerde.
    public void SilahaGec()
    {
        silahAktif = true;
        SetGorunurluk(true);

        // Reload devam ediyorsa (baska silaha gecip hizlica geri donuldugunde
        // oldugu gibi), "animasyon zaten bitmis" hissi vermek icin klibin sonuna
        // atla. Animator hic durmadigi icin bu guvenli - calisan bir seyi
        // hizlandiriyoruz, donmus bir seyi degil.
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
    // Animator CALISMAYA DEVAM EDER (obje pasiflesmiyor) - reload yarida
    // kesilmis olsa bile arka planda normal sekilde bitip idle'a gecer.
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

    // Update is called once per frame
    void Update()
    {
        if (!silahAktif) return;

        currentRecoilOffset = Mathf.MoveTowards(currentRecoilOffset, 0f, recoilRecoverySpeed * Time.deltaTime);

        if (Input.GetKey(KeyCode.Mouse0) && atesEdebilirMi && Time.time > ıcerideAtesSıklıgı && !GameManager.isGamePaused)
        {
            if (kalanMermi != 0 && sarjorMermi != 0)
            {

                AtesEt();
                SarjorDoldurupYazdırma("NormalYaz");

                if (kovanSırası <= 5)
                {
                    Kovan_Prefab[kovanSırası].gameObject.SetActive(true);
                    Kovan_Prefab[kovanSırası].transform.position = Kovan_Point.transform.position;
                    Rigidbody rb = Kovan_Prefab[kovanSırası].GetComponent<Rigidbody>();
                    rb.AddRelativeForce(new Vector3(10f, 5f, 1f) * 60f);
                    kovanSırası++;
                }
                else
                {
                    kovanSırası = 0;
                }


                ıcerideAtesSıklıgı = Time.time + dısarıdaAtesSıklıgı;
            }
            else
            {
                bosSesi.Play();
            }
        }
        else if (!Input.GetKey(KeyCode.Mouse0) && !GameManager.isGamePaused)
        {
            currentSpread = Mathf.Max(currentSpread - spreadRecoverySpeed * Time.deltaTime, minSpread);
        }

        if (Input.GetKeyDown(KeyCode.R) && atesEdebilirMi)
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
                // Ayni kutu-alma mantigini (KutuTemasi) burada da kullaniyoruz -
                // boylece E ile bakip alma ve uzerine yururek alma AYNI kodu
                // paylasiyor, iki kere yazilmiyor.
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
        // GetComponentInParent kullaniyoruz - MermiKutusu scripti/tag'i
        // Collider'in KENDI objesinde mi, ust (bos) objede mi oldugu onemli
        // degil, ikisinde de calisir.
        MermiKutusu kutu = other.GetComponentInParent<MermiKutusu>();
        if (kutu != null)
        {
            Debug.Log("Mermi Kutusu Alındı");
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
            return;
        }

        if (other.CompareTag("Granate"))
        {
            MermiAlmaSesi.Play();
            PlayerPrefs.SetInt("Bomba", PlayerPrefs.GetInt("Bomba") + 1);
            gameManager.GranadeCounter.text = PlayerPrefs.GetInt("Bomba").ToString();
            granatePoint.GranateBoxtaken = false;
            Destroy(other.gameObject);
        }
    }

    void LateUpdate()
    {
        if (!silahAktif) return;

        float delta = currentRecoilOffset - lastAppliedRecoilOffset;

        // Silah: Animator pozisyonuna dokunmuyor, o yüzden fark biriktirmek doğru çalışıyor.
        if (recoilTarget != null)
        {
            recoilTarget.localPosition += recoilTargetAxis.normalized * delta;
        }

        // Eller: NefesAI bu objenin pozisyonunu her karede kendi mutlak değerine sıfırlıyor
        // (nefes sallanması buradan geliyor). Fark eklemek yerine, o karede Animator'ın
        // bıraktığı temiz zemine, TOPLAM geri tepme payını direkt ekliyoruz.
        if (recoilHands != null)
        {
            recoilHands.localPosition += recoilHandsAxis.normalized * currentRecoilOffset * recoilHandsScale;
        }

        lastAppliedRecoilOffset = currentRecoilOffset;
    }

    void SilahTuru(string silahTuru, int mermiSayisi)
    {
        switch (silahTuru)
        {
            case "Keles":
                toplamMermi += mermiSayisi;
                PlayerPrefs.SetInt(SilahAdı + "_Mermi", toplamMermi);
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

        kalanMermi--;

        bool hareketli = playerController == null || playerController.IsMoving;

        float movementBonus = hareketli ? movementSpreadBonus : 0f;
        float effectiveSpread = currentSpread + movementBonus;
        Vector3 atesYonu = Quaternion.AngleAxis(Random.Range(-effectiveSpread, effectiveSpread), benimCam.transform.up) * benimCam.transform.forward;
        atesYonu = Quaternion.AngleAxis(Random.Range(-effectiveSpread, effectiveSpread), benimCam.transform.right) * atesYonu;

        currentSpread = Mathf.Min(currentSpread + spreadPerShot, maxSpread);

        currentRecoilOffset = Mathf.Min(currentRecoilOffset + recoilKickDistance, maxRecoilOffset);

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