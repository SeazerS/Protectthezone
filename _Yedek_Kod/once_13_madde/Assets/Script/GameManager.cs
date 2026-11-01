using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    // Her zombi spawn oldugunda FindWithTag ile aranmasin diye.
    public static GameManager Instance { get; private set; }

    [Header("Silah")]
    public GameObject[] Weapons;

    [Header("Ses")]
    public AudioSource ChangeWeaponSound;

    [Header("Asamalar")]
    public StageData[] Stages;
    public TextMeshProUGUI StageCounter; // opsiyonel, atamazsan sorun olmaz
    [Tooltip("Bir dalga bitince sonrakinin ilk zombisi gelmeden once verilen mola (saniye).")]
    public float asamaArasiBekleme = 6f;
    int currentStageIndex;
    StageData currentStage;
    float dalgaBaslangic;
    static int savedStageIndex = 0; // gercek bellek: sadece bu oturum icinde yasiyor
    static bool kaynaklarHazirMi = false;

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

    [Header("Gece Zorlugu")]
    [Tooltip("Bos birakilirsa sahnede otomatik bulunur.")]
    public GeceGunduzSistemi gunSistemi;
    [Tooltip("Tam gece spawn olan zombinin hiz carpani (gunduz 1).")]
    public float geceHizCarpani = 1.15f;
    [Tooltip("Tam gece spawn olan zombinin can carpani (gunduz 1).")]
    public float geceCanCarpani = 1.25f;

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
    [Tooltip("Firlatma yonunun yukari yatirilma acisi (derece) - gercek bomba atisi gibi yay cizmesi icin.")]
    public float granateYukariAcisi = 25f;
    [Tooltip("Firlatma kuvveti - eski deger (5) cok zayifti, bombayi hemen ayaklarinin dibine dusuruyordu.")]
    public float granateFirlatmaKuvveti = 12f;
    public Camera benimCam;

    public float AttackHeal;
    int remainingEnemy;
    GeriBildirimHUD hud;
    bool oyunBittiMi;
    bool bossBekliyor;
    int dalgadaSpawnlanan;
    int canliZombi;      // dogmus ama henuz olmemis zombi sayisi - asamanin azamiCanli siniri icin
    int toplamOldurme;   // oyun sonu panelinde gosterilir (eskiden panelde sabit sahte sayi vardi)

    public GeriBildirimHUD Hud => hud;

    public static bool isGamePaused = false;

    void Awake()
    {
        Instance = this;

        // Asama ilerlemesi gibi kaynaklar da oturum basinda sifirlanir.
        // Awake'te yapiliyor ki silahlar Start'ta mermilerini okumadan once hazir olsun.
        if (!kaynaklarHazirMi)
        {
            ResetPlayerResources();
            kaynaklarHazirMi = true;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        AttackHeal = 1;
        HealthCounter.text = Kaynaklar.Al(Kaynaklar.Saglik).ToString();
        GranadeCounter.text = Kaynaklar.Al(Kaynaklar.Bomba).ToString();

        if (gunSistemi == null) gunSistemi = FindObjectOfType<GeceGunduzSistemi>();
        hud = GeriBildirimHUD.Olustur(EnemyCounter);

        currentStageIndex = savedStageIndex;
        LoadStage(currentStageIndex, 2f);

        StartCoroutine(EnemySpawnTime());
    }

    // Update is called once per frame
    void Update()
    {
        if (!isGamePaused)
        {
            for (int i = 0; i < Weapons.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) WeaponsChanged(i);
            }
        }

        if (Input.GetKeyDown(KeyCode.T) && !isGamePaused && Kaynaklar.Al(Kaynaklar.Bomba) > 0)
        {
            BombaAt();
        }

        // Oyun bittiyse ESC duraklatma panelini acmasin; duraklatilmissa
        // ESC tekrar basinca oyuna donsun.
        if (Input.GetKeyDown(KeyCode.Escape) && !oyunBittiMi)
        {
            if (PausePanel.activeSelf && !SettingsPanel.activeSelf) ResumePanel();
            else if (!PausePanel.activeSelf) PauseGame();
        }
    }

    void BombaAt()
    {
        GameObject obje = Instantiate(Granate, GranateFirePoint.transform.position, GranateFirePoint.transform.rotation);

        // Kamera yonune, yukari dogru bir aci ekliyoruz (vektor toplama).
        Vector3 Acı = (benimCam.transform.forward + Vector3.up * Mathf.Tan(granateYukariAcisi * Mathf.Deg2Rad)).normalized;

        Rigidbody rb = obje.GetComponent<Rigidbody>();

        // Prefab'ta Is Kinematic acik kalmis olsa bile firlatilan bomba fizige tepki versin.
        rb.isKinematic = false;
        rb.AddForce(Acı * granateFirlatmaKuvveti, ForceMode.Impulse);

        GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, -1).ToString();
    }

    // Weapons dizisinin sirasi: 0=Keles(Ak47), 1=Pompali, 2=Magnum, 3=Sniper.
    void WeaponsChanged(int num)
    {
        // Hicbiri SetActive ile pasiflestirilmiyor - Animator'lari arka planda
        // calisir tutmak icin gorunurluk/girdi bayragiyla yonetiliyor. Boylece
        // reload yarida kesilse bile arka planda dogal sekilde bitiyor.
        for (int i = 0; i < Weapons.Length; i++)
        {
            SilahTemel silah = Weapons[i].GetComponent<SilahTemel>();
            if (silah == null) continue;
            if (i == num) silah.SilahaGec(); else silah.SilahiBirak();
        }

        ChangeWeaponSound.Play();
    }

    // Kutudan cikan mermiyi, o an hangi silah elde olursa olsun DOGRU silahin
    // kendi sayacina ekler.
    public void MermiEkle(string silahTuru, int mermiSayisi)
    {
        int index;
        switch (silahTuru)
        {
            case "Keles": index = 0; break;
            case "Pompali": index = 1; break;
            case "Magnum": index = 2; break;
            case "Sniper": index = 3; break;
            default: return;
        }
        if (index >= Weapons.Length) return;

        SilahTemel silah = Weapons[index].GetComponent<SilahTemel>();
        if (silah != null) silah.MermiEkle(mermiSayisi);
    }

    void LoadStage(int index, float bekleme)
    {
        StageData stage = Stages[index];
        currentStage = stage;

        Enemys = stage.enemyPrefabs;
        enemyNumber = stage.totalEnemyCount;
        enemyOutTime = stage.spawnInterval;
        enemiesPerSpawn = Mathf.Max(1, stage.enemiesPerSpawn);

        HealthBox.HealtBoxTime = stage.healBoxInterval;
        AmmoBox.spawnInterval = stage.ammoBoxInterval;
        GranateBoxSpawner.GranatetBoxTime = stage.granateBoxInterval;

        // Boss da dalganin bir parcasi: o olmeden dalga bitmez.
        bossBekliyor = stage.bossPrefab != null;
        dalgadaSpawnlanan = 0;

        remainingEnemy = enemyNumber + (bossBekliyor ? 1 : 0);
        EnemyCounter.text = remainingEnemy.ToString();

        if (StageCounter != null)
        {
            StageCounter.text = (index + 1) + " / " + Stages.Length;
        }

        // Yeni asama, savunma noktasini tam can ile karsiliyor.
        // Hasarin asamalar arasi tasinmasini istersen bu iki satiri sil.
        HealtBar.fillAmount = 1f;
        AttackHeal = 1f;

        dalgaBaslangic = Time.time + bekleme;
        RekoruGuncelle(index + 1);
        if (hud != null)
        {
            // Asamanin kisa uyarisi (yeni zombi turu vb.) "DALGA X"in altinda kucuk yaziyla.
            bool uyariVar = !string.IsNullOrEmpty(stage.duyuru);
            string metin = "DALGA " + (index + 1) + (uyariVar ? "\n<size=40%>" + stage.duyuru + "</size>" : "");
            hud.Duyur(metin, Mathf.Max(uyariVar ? 3.5f : 2f, bekleme));
        }
    }

    void RekoruGuncelle(int dalga)
    {
        if (dalga > Kaynaklar.Al(Kaynaklar.EnIyiDalga))
        {
            Kaynaklar.Ayarla(Kaynaklar.EnIyiDalga, dalga);
        }
    }

    public void EnemyCounterUpdate()
    {
        toplamOldurme++;
        remainingEnemy--;
        if (canliZombi > 0) canliZombi--;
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
                LoadStage(currentStageIndex, asamaArasiBekleme);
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
            // Dalga arasi molada spawn yok.
            while (Time.time < dalgaBaslangic) yield return null;

            yield return new WaitForSeconds(enemyOutTime);
            if (Time.time < dalgaBaslangic) continue; // beklerken yeni dalga basladiysa

            int spawnedThisTick = 0;
            while (enemyNumber > 0 && spawnedThisTick < enemiesPerSpawn && CanliSiniriUygun())
            {
                DusmanOlustur(Enemys[Random.Range(0, Enemys.Length)]);
                enemyNumber--;
                spawnedThisTick++;
                dalgadaSpawnlanan++;
            }

            // Normal zombilerin belirli orani ciktiktan sonra boss bir kez gelir.
            if (bossBekliyor && dalgadaSpawnlanan >= currentStage.totalEnemyCount * currentStage.bossSpawnOrani)
            {
                bossBekliyor = false;
                DusmanOlustur(currentStage.bossPrefab);
            }
        }
    }

    // Asamanin azamiCanli siniri (0 = sinirsiz) doluysa bu turdaki dogum atlanir; sonraki turda tekrar denenir.
    bool CanliSiniriUygun()
    {
        int sinir = currentStage.azamiCanli;
        if (sinir <= 0) return true;
        // Sayac bir sebeple kaydiysa (Death cagrilmadan yok olan zombi) dogumlar kalici durmasin: gercek sayiyla dogrula.
        if (canliZombi >= sinir)
        {
            canliZombi = 0;
            foreach (Dusman d in FindObjectsOfType<Dusman>()) if (!d.OlduMu) canliZombi++;
        }
        return canliZombi < sinir;
    }

    void DusmanOlustur(GameObject prefab)
    {
        int EnemySp = Random.Range(0, EnemySpawnPoint.Length);
        int EnemyAt = Random.Range(0, EnemyAttackPoint.Length);

        GameObject obje = Instantiate(prefab, EnemySpawnPoint[EnemySp].transform.position, Quaternion.identity);
        Dusman dusman = obje.GetComponent<Dusman>();
        dusman.DusmanBelirtec(EnemyAttackPoint[EnemyAt]);
        canliZombi++;

        // Asamanin kendi zorlugu x gece bonusu (gece agirligina gore yumusak gecis).
        // Boss'un cani ayri carpanla: asama carpani zaten cok yuksek olan boss canini asiri uzatmasin.
        float gece = gunSistemi != null ? gunSistemi.GeceAgirligi : 0f;
        float can = prefab == currentStage.bossPrefab ? currentStage.bossCanCarpani : currentStage.canCarpani;
        dusman.ZorlukAyarla(
            can * Mathf.Lerp(1f, geceCanCarpani, gece),
            currentStage.hizCarpani * Mathf.Lerp(1f, geceHizCarpani, gece),
            currentStage.hasarCarpani);
    }

    public void HealHealtBar(float healPower)
    {
        HealtBar.fillAmount = Mathf.Clamp01(HealtBar.fillAmount + healPower);
        AttackHeal = HealtBar.fillAmount;
        HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, -1).ToString();
    }

    public void AttackHealtBar(float dusmanPower)
    {
        HealtBar.fillAmount -= dusmanPower;
        AttackHeal = HealtBar.fillAmount;
        if (hud != null) hud.HasarAl();

        if (AttackHeal <= 0)
        {
            GameOver();
        }
    }

    void GameOver()
    {
        if (oyunBittiMi) return; // ayni anda iki zombi vurursa
        oyunBittiMi = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BitisIstatistiginiYaz(GameOverPanel);
        GameOverPanel.SetActive(true);
        Time.timeScale = 0;
        isGamePaused = true;
        if (hud != null) hud.Duyur("EN IYI: DALGA " + Kaynaklar.Al(Kaynaklar.EnIyiDalga), 3600f);
    }

    // Oyun sonu panellerindeki "EnemyDeathCounter" ve "Time" yazilari sahnede sabit yer tutucuydu
    // ("256 Dusman", "3.25"); artik gercek degerler yaziliyor. Panelde bu adli yazi yoksa sessizce atlar.
    void BitisIstatistiginiYaz(GameObject panel)
    {
        if (panel == null) return;
        const string soluk = "<color=#8E9BA9>", parlak = "<color=#EAF0F5><b>", kapat = "</b></color>";

        Transform oldurme = panel.transform.Find("EnemyDeathCounter");
        if (oldurme != null && oldurme.TryGetComponent(out TextMeshProUGUI oldurmeYazi))
        {
            oldurmeYazi.text = soluk + "ÖLDÜRÜLEN DÜŞMAN</color><pos=330>" + parlak + toplamOldurme + kapat;
        }

        Transform sure = panel.transform.Find("Time");
        if (sure != null && sure.TryGetComponent(out TextMeshProUGUI sureYazi))
        {
            int sn = Mathf.FloorToInt(Time.timeSinceLevelLoad);
            sureYazi.text = soluk + "SÜRE</color><pos=330>" + parlak + (sn / 60).ToString("00") + ":" + (sn % 60).ToString("00") + kapat;
        }
    }

    void WinGame()
    {
        if (oyunBittiMi) return;
        oyunBittiMi = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        BitisIstatistiginiYaz(WinPanel);
        WinPanel.SetActive(true);
        Time.timeScale = 0;
        isGamePaused = true;
    }

    void ResetPlayerResources()
    {
        PlayerPrefs.SetInt("Taramali_Mermi", 120);
        PlayerPrefs.SetInt("Pompali_Mermi", 30);
        PlayerPrefs.SetInt("Magnum_Mermi", 28);
        PlayerPrefs.SetInt("Sniper_Mermi", 20);
        Kaynaklar.Ayarla(Kaynaklar.Saglik, 1);
        Kaynaklar.Ayarla(Kaynaklar.Bomba, 5);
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
