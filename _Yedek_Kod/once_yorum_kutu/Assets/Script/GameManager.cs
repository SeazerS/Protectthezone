using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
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
    [Tooltip("Tam gece spawn olan zombinin hiz carpani (gunduz 1). Bossa uygulanmaz.")]
    public float geceHizCarpani = 1.10f;
    [Tooltip("Tam gece spawn olan zombinin can carpani (gunduz 1). Bossa uygulanmaz.")]
    public float geceCanCarpani = 1.15f;
    [Tooltip("Bu haritada dogum araliklarinin carpani (1 = asamanin kendi degeri). Yolu uzun / oyuncusu hizli haritada " +
             "zombiler daha sik dogsun diye (orn. Sehir 0.85).")]
    public float dogumAralikCarpani = 1f;

    [Header("Dalga gecisi - savunma cubugu")]
    [Tooltip("Yeni dalga baslarken savunma cubugu TAM dolmaz: cubugun bu kadari eklenir (0.1 = %10). Cubuk 'Dusuk Can Esigi'nin " +
             "altindaysa asagidaki buyuk artis uygulanir; ilk dalgada ve kaybedip ayni dalgayi tekrar oynarken cubuk dolu baslar.")]
    [Range(0f, 1f)] public float asamaIyilesmeNormal = 0.10f;
    [Range(0f, 1f)] public float asamaIyilesmeDusukCan = 0.20f;
    [Tooltip("Dalga biterken cubuk bu oranin altindaysa 'Dusuk Can' artisi, degilse 'Normal' artis verilir.")]
    [Range(0f, 1f)] public float dusukCanEsigi = 0.5f;

    [Header("Baslangic kaynaklari (yeni oyun ve TEKRAR OYNA)")]
    [Tooltip("Silah sirasiyla (Keles, Pompali, Magnum, Sniper) baslangictaki yedek mermi.")]
    public int[] baslangicMermi = { 150, 18, 18, 10 };
    public int baslangicSaglikKiti = 1;
    public int baslangicBomba = 3;

    [Header("Tasima sinirlari")]
    [Tooltip("Silah sirasiyla yedek mermi ust siniri. Yedegi dolan silahin kutusu daha seyrek cikar, fazlasi alinmaz.")]
    public int[] azamiMermi = { 300, 36, 48, 25 };
    [Tooltip("Elde en fazla bu kadar saglik kiti; doluyken kutu yerde kalir.")]
    public int azamiSaglikKiti = 3;
    [Tooltip("Elde en fazla bu kadar bomba; doluyken kutu yerde kalir.")]
    public int azamiBomba = 5;
    // Kaynaklar PlayerPrefs'te silah adiyla (SilahAdı + "_Mermi") durur; sahnede silah atanmamissa bu adlar kullanilir.
    static readonly string[] VarsayilanSilahAdlari = { "Taramali", "Pompali", "Magnum", "Sniper" };

    [Header("Uyari Sesleri (klipler: Resources/SesKutuphanesi)")]
    [Tooltip("Savunma cubugu bu oranin altina inince alarm calar; iyilestirince ya da yeni dalgada susar.")]
    [Range(0f, 1f)] public float alarmEsigi = 0.3f;
    AudioSource alarmKaynagi;
    bool sirenBekliyor;

    [Header("Gorev")]
    [Tooltip("Oyunun ilk duyurusunda buyuk yazilir: neyi savundugumuz (dalga ve uyari altinda).")]
    public string gorevMetni = "SAVUNMA NOKTALARINI KORU";
    [Tooltip("Savunma cubugunun etiketi. Bos = sahnedeki yazi aynen kalir.")]
    public string savunmaEtiketi = "";
    [Tooltip("Duraklatma / oyun sonu panelindeki ANA MENU dugmesinin actigi sahne (Build Settings'te olmali).")]
    public string anaMenuSahnesi = "AnaMenu";
    bool ilkDuyuru = true;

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
    [Tooltip("Firlatilan bomba prefab'i. Atma (T), nisan ve animasyon: BombaAtici (calisma aninda eklenir).")]
    public GameObject Granate;
    public GameObject GranateFirePoint;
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
        // Duraklatmadan (sesler durdurulmusken) cikilip gelindiyse sesler acik baslasin.
        AudioListener.pause = false;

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

        // Ana menuden ya da TEKRAR OYNA ile gelince imlec serbest ve gorunur kaliyordu (StarterAssetsInputs imleci
        // sadece pencere odak kazaninca kilitliyor, sahne degisiminde degil): ilk zombi olene kadar ekranda geziyordu.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // El feneri (F) her haritada olsun: sahnede yoksa varsayilan ayarlarla kurulur (gece SampleScene'de de var).
        if (FindObjectOfType<ElFeneri>() == null) gameObject.AddComponent<ElFeneri>();
        // Bomba (T): kollarla atma animasyonu, basili tutunca nisan. Ayar icin bilesen elle de eklenebilir.
        if (GetComponent<BombaAtici>() == null) gameObject.AddComponent<BombaAtici>();
        // Haritada bir bosluk kalmis olsa bile oyuncu sonsuza dek dusmesin: son saglam zemine geri konur.
        var oyuncu = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (oyuncu != null && oyuncu.GetComponent<DusmeKorumasi>() == null) oyuncu.gameObject.AddComponent<DusmeKorumasi>();

        if (gunSistemi == null) gunSistemi = FindObjectOfType<GeceGunduzSistemi>();
        hud = GeriBildirimHUD.Olustur(EnemyCounter);

        if (!string.IsNullOrEmpty(savunmaEtiketi) && HealtBar != null && HealtBar.transform.parent != null)
        {
            Transform etiket = HealtBar.transform.parent.Find("Etiket");
            if (etiket != null && etiket.TryGetComponent(out TextMeshProUGUI etiketYazi)) etiketYazi.text = savunmaEtiketi;
        }

        currentStageIndex = savedStageIndex;
        LoadStage(currentStageIndex, 2f);

        StartCoroutine(EnemySpawnTime());
    }

    // Update is called once per frame
    void Update()
    {
        // Bomba atilirken silah inik: degistirilemez.
        if (!isGamePaused && !BombaAtici.Mesgul)
        {
            for (int i = 0; i < Weapons.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) WeaponsChanged(i);
            }

            // Fare tekerlegi: asagi = siradaki, yukari = onceki silah (1-4 sirasiyla, basa doner).
            // Dokunmatik yuzeyde bir kaydirma onlarca olay uretir; kisa bekleme her silahi tek tek gecmesin.
            float teker = Input.mouseScrollDelta.y;
            if (teker != 0f && Weapons.Length > 1 && Time.unscaledTime >= tekerBekleme)
            {
                tekerBekleme = Time.unscaledTime + 0.12f;
                WeaponsChanged((SeciliSilah() + (teker < 0f ? 1 : -1) + Weapons.Length) % Weapons.Length);
            }
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Ayarlar acikken ESC onu kapatir (kaydedilmemis degisiklikler geri alinir, KAPAT dugmesi gibi) -
            // eskiden ESC ayarlarda hicbir sey yapmiyordu. Oyun bittiyse ESC duraklatma panelini acmaz;
            // duraklatilmissa tekrar basinca oyuna doner.
            if (SettingsPanel.activeSelf) AyarlariKapat();
            else if (!oyunBittiMi)
            {
                if (PausePanel.activeSelf) ResumePanel();
                else PauseGame();
            }
        }
    }

    float tekerBekleme;

    int SeciliSilah()
    {
        for (int i = 0; i < Weapons.Length; i++)
        {
            SilahTemel silah = Weapons[i].GetComponent<SilahTemel>();
            if (silah != null && silah.silahAktif) return i;
        }
        return 0;
    }

    void AyarlariKapat()
    {
        if (TryGetComponent(out SettingsManager ayar)) ayar.RevertToSaved();
        CloseSettings();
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
    // kendi sayacina ekler (yedek ust sinirina kadar).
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
        if (silah != null) silah.MermiEkle(mermiSayisi, AzamiMermi(index));
    }

    int AzamiMermi(int index)
    {
        return azamiMermi != null && index < azamiMermi.Length && azamiMermi[index] > 0 ? azamiMermi[index] : int.MaxValue;
    }

    // Dogan mermi kutusunun icerigi: hangi silah (0 Keles, 1 Pompali, 2 Magnum, 3 Sniper) ve kac mermi.
    // Miktar asamadan (StageData.kutuMermi). Silah, oyuncunun yedegine gore agirlikli secilir: agirlik = 0.15 + eksik^2
    // (eksik = 1 - yedek / azami): yedegi bos silah, yarisi dolu silahtan ~3 kat, dolu silahtan ~8 kat olasi.
    // Eskiden tamamen rastgeleydi, mermisi biten silahin kutusu gelmeyebiliyordu.
    public void MermiKutusuIcerigi(out int silahIndeksi, out int adet)
    {
        int[] varsayilan = { 60, 6, 15, 5 };
        float[] agirlik = new float[4];
        float toplam = 0f;
        for (int i = 0; i < 4; i++)
        {
            float eksik = 0f;
            SilahTemel silah = i < Weapons.Length && Weapons[i] != null ? Weapons[i].GetComponent<SilahTemel>() : null;
            int azami = AzamiMermi(i);
            if (silah != null && azami < int.MaxValue) eksik = Mathf.Clamp01(1f - (float)silah.YedekMermi / azami);
            agirlik[i] = 0.15f + eksik * eksik;
            toplam += agirlik[i];
        }
        silahIndeksi = 3;
        float r = Random.value * toplam;
        for (int i = 0; i < 4; i++)
        {
            r -= agirlik[i];
            if (r <= 0f) { silahIndeksi = i; break; }
        }
        int[] tablo = currentStage != null && currentStage.kutuMermi != null && currentStage.kutuMermi.Length == 4 ? currentStage.kutuMermi : varsayilan;
        adet = Mathf.Max(1, tablo[silahIndeksi]);
    }

    // Y: saglik kiti. Asamanin iyilestirme orani kadar doldurur (eskiden rastgele %9-30). Kit yoksa ya da cubuk doluysa false.
    public bool SaglikKitiKullan()
    {
        if (Kaynaklar.Al(Kaynaklar.Saglik) <= 0 || AttackHeal >= 1f) return false;
        HealHealtBar(currentStage != null ? currentStage.saglikKitiOrani : 0.25f);
        return true;
    }

    // dalgaGecisi: bir onceki dalga yeni bitti (savunma cubugu kismen onarilir). false: oyun / sahne basladi (cubuk dolu).
    void LoadStage(int index, float bekleme, bool dalgaGecisi = false)
    {
        StageData stage = Stages[index];
        currentStage = stage;

        Enemys = stage.enemyPrefabs;
        DogumSirasiniKur(stage);
        enemyNumber = dogumSirasi.Count > 0 ? dogumSirasi.Count : stage.totalEnemyCount;
        dalgaToplam = enemyNumber;
        enemyOutTime = stage.spawnInterval * Mathf.Max(0.1f, dogumAralikCarpani);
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

        // Savunma cubugu: oyun / sahne baslarken (ilk dalga ya da kaybedip ayni dalgayi tekrar oynarken) dolu baslar.
        float onarilan = 0f;
        if (dalgaGecisi)
        {
            float onceki = Mathf.Clamp01(HealtBar.fillAmount);
            float artis = onceki < dusukCanEsigi ? asamaIyilesmeDusukCan : asamaIyilesmeNormal;
            HealtBar.fillAmount = Mathf.Clamp01(onceki + artis);
            onarilan = HealtBar.fillAmount - onceki;
        }
        else
        {
            HealtBar.fillAmount = 1f;
        }
        AttackHeal = HealtBar.fillAmount;
        AlarmGuncelle();

        dalgaBaslangic = Time.time + bekleme;
        sirenBekliyor = true; // zombiler gelmeye baslarken (EnemySpawnTime) calar
        RekoruGuncelle(index + 1);
        if (hud != null)
        {
            // "DALGA X - ADI" buyuk; asamanin kisa uyarisi (yeni zombi turu vb.) altinda kucuk yaziyla, dalga gecisinde
            // onarilan can da en altta. Oyunun ilk duyurusu gorevi soyler: neyi savundugumuz buyuk, dalga ve uyari altinda.
            bool uyariVar = !string.IsNullOrEmpty(stage.duyuru);
            bool gorev = ilkDuyuru && !string.IsNullOrEmpty(gorevMetni);
            string baslik = "DALGA " + (index + 1) + (string.IsNullOrEmpty(stage.asamaAdi) ? "" : " - " + stage.asamaAdi);
            string onarim = onarilan >= 0.005f
                ? "\n<size=40%><color=#7FD99A>SAVUNMA ONARILDI +%" + Mathf.RoundToInt(onarilan * 100f) + "</color></size>" : "";
            string metin = gorev
                ? gorevMetni + "\n<size=40%>" + baslik + (uyariVar ? ": " + stage.duyuru : "") + "</size>"
                : baslik + (uyariVar ? "\n<size=40%>" + stage.duyuru + "</size>" : "") + onarim;
            hud.Duyur(metin, Mathf.Max(uyariVar ? 3.5f : 2f, bekleme) + (gorev ? 1.5f : 0f));
            ilkDuyuru = false;
        }
    }

    // Dalganin kesin bilesimi (StageData.turler) karistirilmis sirayla; her dogumda bastan alinir. Bos = eski rastgele liste.
    readonly List<GameObject> dogumSirasi = new List<GameObject>();
    int siradakiDogum;
    int dalgaToplam;

    void DogumSirasiniKur(StageData stage)
    {
        dogumSirasi.Clear();
        siradakiDogum = 0;
        if (stage.turler == null) return;

        var liste = new List<StageData.TurSayisi>();
        foreach (StageData.TurSayisi t in stage.turler)
        {
            if (t == null || t.prefab == null) continue;
            for (int i = 0; i < t.adet; i++) liste.Add(t);
        }
        int n = liste.Count;
        if (n == 0) return;

        // Fisher-Yates karistirma.
        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (liste[i], liste[j]) = (liste[j], liste[i]);
        }
        // enErkenOran kisiti: dalganin basina dusen guclu tur, sonlardaki uygun bir zombiyle yer degistirir
        // (o zombi de kendi kisitina uymali).
        for (int i = 0; i < n; i++)
        {
            if (i >= liste[i].enErkenOran * n) continue;
            for (int j = n - 1; j > i; j--)
            {
                if (liste[j].enErkenOran * n <= i && liste[i].enErkenOran * n <= j)
                {
                    (liste[i], liste[j]) = (liste[j], liste[i]);
                    break;
                }
            }
        }
        foreach (StageData.TurSayisi t in liste) dogumSirasi.Add(t.prefab);
    }

    GameObject SiradakiZombi()
    {
        if (siradakiDogum < dogumSirasi.Count) return dogumSirasi[siradakiDogum++];
        return Enemys[Random.Range(0, Enemys.Length)];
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
            SesKutuphanesi kutuphane = SesKutuphanesi.Al();
            if (kutuphane != null) SesCalar.Cal2B(kutuphane.dalgaTemizlendi, 0.7f);

            if (currentStageIndex < Stages.Length - 1)
            {
                currentStageIndex++;
                savedStageIndex = currentStageIndex;
                LoadStage(currentStageIndex, asamaArasiBekleme, true);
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

            if (sirenBekliyor)
            {
                sirenBekliyor = false;
                SesKutuphanesi kutuphane = SesKutuphanesi.Al();
                if (kutuphane != null) SesCalar.Cal2B(kutuphane.dalgaSireni, 0.55f);
            }

            yield return new WaitForSeconds(enemyOutTime);
            if (Time.time < dalgaBaslangic) continue; // beklerken yeni dalga basladiysa

            int spawnedThisTick = 0;
            while (enemyNumber > 0 && spawnedThisTick < enemiesPerSpawn && CanliSiniriUygun())
            {
                DusmanOlustur(SiradakiZombi());
                enemyNumber--;
                spawnedThisTick++;
                dalgadaSpawnlanan++;
            }

            // Normal zombilerin belirli orani ciktiktan sonra boss bir kez gelir (oran 1 = son zombiyle birlikte).
            if (bossBekliyor && dalgadaSpawnlanan >= dalgaToplam * currentStage.bossSpawnOrani)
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

    // Kapidan cikan dogma noktalarinda (DogmaNoktasi.azamiBoy) zombinin boyu kontrol edilir: dev zombi kapi
    // lentosunun icinden gecmesin. Sinirsiz noktalar herkese uygun; hicbiri uymazsa herhangi biri.
    int UygunDogmaNoktasi(GameObject prefab)
    {
        float boy = ZombiBoyu(prefab);
        uygunNoktalar.Clear();
        for (int i = 0; i < EnemySpawnPoint.Length; i++)
        {
            DogmaNoktasi dn = EnemySpawnPoint[i].GetComponent<DogmaNoktasi>();
            if (dn == null || dn.azamiBoy <= 0f || boy <= dn.azamiBoy) uygunNoktalar.Add(i);
        }
        return uygunNoktalar.Count > 0 ? uygunNoktalar[Random.Range(0, uygunNoktalar.Count)] : Random.Range(0, EnemySpawnPoint.Length);
    }

    readonly List<int> uygunNoktalar = new List<int>();
    static readonly Dictionary<GameObject, float> zombiBoylari = new Dictionary<GameObject, float>();

    static float ZombiBoyu(GameObject prefab)
    {
        if (zombiBoylari.TryGetValue(prefab, out float boy)) return boy;
        NavMeshAgent ajan = prefab.GetComponent<NavMeshAgent>();
        boy = ajan != null ? ajan.height * prefab.transform.localScale.y : 2f;
        zombiBoylari[prefab] = boy;
        return boy;
    }

    void DusmanOlustur(GameObject prefab)
    {
        int EnemySp = UygunDogmaNoktasi(prefab);
        int EnemyAt = Random.Range(0, EnemyAttackPoint.Length);

        GameObject obje = Instantiate(prefab, EnemySpawnPoint[EnemySp].transform.position, Quaternion.identity);
        Dusman dusman = obje.GetComponent<Dusman>();
        dusman.DusmanBelirtec(EnemyAttackPoint[EnemyAt]);
        canliZombi++;

        // Asamanin kendi zorlugu x gece bonusu (gece agirligina gore yumusak gecis).
        // Boss'un cani ve yumruk hasari ayri carpanla ve gece bonusu olmadan: boss dalganin sonunda gelir,
        // o anki saat yuzunden %15 daha dayanikli olmasin (denge tablosundaki can kesin olsun).
        float gece = gunSistemi != null ? gunSistemi.GeceAgirligi : 0f;
        bool boss = prefab == currentStage.bossPrefab;
        float can = boss ? currentStage.bossCanCarpani : currentStage.canCarpani * Mathf.Lerp(1f, geceCanCarpani, gece);
        float hiz = boss ? currentStage.hizCarpani : currentStage.hizCarpani * Mathf.Lerp(1f, geceHizCarpani, gece);
        float hasar = boss ? currentStage.bossHasarCarpani : currentStage.hasarCarpani;
        dusman.ZorlukAyarla(can, hiz, hasar);
    }

    public void HealHealtBar(float healPower)
    {
        HealtBar.fillAmount = Mathf.Clamp01(HealtBar.fillAmount + healPower);
        AttackHeal = HealtBar.fillAmount;
        HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, -1).ToString();
        AlarmGuncelle();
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
        AlarmGuncelle();
    }

    // Savunma kritik seviyedeyken donguyle calan alarm.
    void AlarmGuncelle()
    {
        bool calsin = !oyunBittiMi && AttackHeal > 0f && AttackHeal < alarmEsigi;
        if (alarmKaynagi == null)
        {
            if (!calsin) return;
            SesKutuphanesi kutuphane = SesKutuphanesi.Al();
            alarmKaynagi = SesCalar.DonguKaynagi(gameObject, kutuphane != null ? kutuphane.savunmaAlarmi : null, 0.4f, false);
            if (alarmKaynagi == null) return;
        }
        if (calsin && !alarmKaynagi.isPlaying) alarmKaynagi.Play();
        else if (!calsin && alarmKaynagi.isPlaying) alarmKaynagi.Stop();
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
        // Oyun kazanildi: TEKRAR OYNA bastan (1. dalga) baslasin - eskiden son dalgadan (boss) devam ediyordu.
        savedStageIndex = 0;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AlarmGuncelle();
        BitisIstatistiginiYaz(WinPanel);
        WinPanel.SetActive(true);
        Time.timeScale = 0;
        isGamePaused = true;
    }

    void ResetPlayerResources()
    {
        // Baslangic mermileri Inspector'dan (baslangicMermi); anahtar silahin SilahAdı'ndan (Start calismadan once de okunur).
        for (int i = 0; i < 4; i++)
        {
            string ad = VarsayilanSilahAdlari[i];
            if (Weapons != null && i < Weapons.Length && Weapons[i] != null)
            {
                SilahTemel silah = Weapons[i].GetComponent<SilahTemel>();
                if (silah != null && !string.IsNullOrEmpty(silah.SilahAdı)) ad = silah.SilahAdı;
            }
            int mermi = baslangicMermi != null && i < baslangicMermi.Length ? baslangicMermi[i] : 0;
            PlayerPrefs.SetInt(Kaynaklar.MermiAnahtari(ad), Mathf.Max(0, mermi));
        }
        Kaynaklar.Ayarla(Kaynaklar.Saglik, Mathf.Max(0, baslangicSaglikKiti));
        Kaynaklar.Ayarla(Kaynaklar.Bomba, Mathf.Max(0, baslangicBomba));
    }

    public void RestartGame()
    {
        // Kaynaklari her denemede sifirlar, asama ilerlemesi (savedStageIndex) korunur.
        // Bu, sadece bu Play/build oturumu icinde gecerli - kapatip actiginda otomatik 1. asamaya doner.
        ResetPlayerResources();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Time.timeScale = 1;
        isGamePaused = false;
        AudioListener.pause = false;
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        // Editorde Application.Quit hicbir sey yapmaz (dugme calismiyor gibi gorunuyordu): Play modundan cikar.
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Duraklatma / oyun sonu panelindeki ANA MENU: oturum ilerlemesi ve kaynaklar sifirlanir, menuden yeni oyun baslar.
    public void AnaMenuyeDon()
    {
        if (!Application.CanStreamedLevelBeLoaded(anaMenuSahnesi))
        {
            Debug.LogWarning("Ana menu sahnesi '" + anaMenuSahnesi + "' Build Settings'te yok (Oyun > Menu ve Savunma > Hepsini kur).");
            return;
        }
        if (alarmKaynagi != null) alarmKaynagi.Stop();
        YeniOyunHazirla();
        SceneManager.LoadScene(anaMenuSahnesi);
    }

    // Menuden yeni oyun: 1. asamadan baslar; mermi / can kiti / bomba bir sonraki sahne acilisinda sifirlanir.
    public static void YeniOyunHazirla()
    {
        savedStageIndex = 0;
        kaynaklarHazirMi = false;
        isGamePaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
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
        // Zaman durunca zombi iniltileri, ortam sesleri, muzik calmaya devam ediyordu: hepsi birlikte duraklar.
        AudioListener.pause = true;
        if (alarmKaynagi != null) alarmKaynagi.Pause();
        PausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isGamePaused = true;
    }

    public void ResumePanel()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
        if (alarmKaynagi != null) alarmKaynagi.UnPause();
        PausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        isGamePaused = false;
    }
}
