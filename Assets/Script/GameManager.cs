using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    // her yerden kolay ulaşmak için
    public static GameManager Instance { get; private set; }

    [Header("Silah")]
    public GameObject[] Weapons;

    [Header("Ses")]
    public AudioSource ChangeWeaponSound;

    [Header("Asamalar")]
    public StageData[] Stages;
    public TextMeshProUGUI StageCounter;
    [Tooltip("Bir dalga bitince sonrakinin ilk zombisi gelmeden once verilen molanin en azi (saniye). Asil sure zorluga gore (Zorluk.dalgaArasi: " +
             "KOLAY 30 / ORTA 24 / ZOR 16), buyuk olan kullanilir; ENTER ile atlanir.")]
    public float asamaArasiBekleme = 6f;
    int currentStageIndex;
    public int DalgaIndeksi => currentStageIndex;
    StageData currentStage;
    float dalgaBaslangic;
    static int savedStageIndex = 0;
    static bool kaynaklarHazirMi = false;
    // TEKRAR OYNA kaldığın dalgadan sürdürür: süre ve öldürme bütün denemelerin toplamı (rekor buna göre)
    static float oncekiDenemeler;
    static int oncekiOldurme;
    // koşu başındaki rütbe basamağı: bitişte yükseldiyse "YENİ RÜTBE" (16.11 gece)
    static int rutbeBasi = -1;

    [Header("Kutular")]
    public Health HealthBox;
    public MermiPoint AmmoBox;
    public GranatePoint GranateBoxSpawner;

    [Header("DusmanAyarları")]
    GameObject[] Enemys;
    public GameObject[] EnemySpawnPoint;
    public GameObject[] EnemyAttackPoint;
    [Tooltip("Bos degilse boss buradan dogar (Sehir: kuzeydeki T caddesinin ucu, ortadan ve uzaktan gelsin; Oyun > Sehir Haritasi > Boss cikis noktasi).")]
    public Transform bossDogmaNoktasi;
    int enemyNumber;
    float enemyOutTime;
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
    [Tooltip("Bu haritada zombinin savunmaya vurus hasari carpani. Sehir'de iki bolge 100 m arali: oyuncu kosup yetisene kadar " +
             "bar erimesin diye 0.7 (DengeKurulum.SahneHasarCarpani).")]
    public float savunmaHasarCarpani = 1f;


    [Header("Yanki Protokolu")]
    [Tooltip("Her dalga kaydedilir; bir sonraki dalgada o kayit hologram yanki olarak geri gelip savasir.")]
    public bool yankiProtokolu = true;
    YankiProtokolu yanki;
    YankiAnlatimi yankiAnlatimi;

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
    static readonly string[] VarsayilanSilahAdlari = { "Taramali", "Pompali", "Magnum", "Sniper" };

    [Header("Uyari Sesleri (klipler: Resources/SesKutuphanesi)")]
    [Tooltip("Savunma cubugu bu oranin altina inince alarm calar; iyilestirince ya da yeni dalgada susar.")]
    [Range(0f, 1f)] public float alarmEsigi = 0.3f;
    AudioSource alarmKaynagi;
    bool sirenBekliyor;

    [Header("Giris sahnesi")]
    [Tooltip("Oyun basinda kisa sinematik (zombiler jeneratore yuruyor). Menuden her yeni oyunda bir kez oynar, TEKRAR OYNA'da oynamaz; " +
             "oynarken bosluk / enter / esc / tik ile atlanir.")]
    public bool girisSahnesi = true;
    bool girisVar;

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
    int canliZombi;
    int toplamOldurme;

    public GeriBildirimHUD Hud => hud;

    public static bool isGamePaused = false;

    void Awake()
    {
        Instance = this;
        AudioListener.pause = false;
        alarmSessiz = PlayerPrefs.GetInt(AlarmSessizAnahtari, 0) == 1;

        if (!kaynaklarHazirMi)
        {
            ResetPlayerResources();
            kaynaklarHazirMi = true;
        }

        // kutu doğurucuların Start'ı dalga ayarları yazıldıktan sonra çalışsın (girişte de giriş bitince)
        girisVar = GirisSahnesi.Hazirla(girisSahnesi);
        KutuDogurucular(false);
    }

    // alt-tab: oyun kendiliğinden duraklasın
    void OnApplicationFocus(bool odak)
    {
        if (odak || Application.isBatchMode || oyunBittiMi || isGamePaused || GirisSahnesi.Oynuyor || ZaferSahnesi.Aktif) return;
        if (PausePanel == null || PausePanel.activeSelf || (SettingsPanel != null && SettingsPanel.activeSelf)) return;
        PauseGame();
    }

    void KutuDogurucular(bool acik)
    {
        if (HealthBox != null) HealthBox.enabled = acik;
        if (AmmoBox != null) AmmoBox.enabled = acik;
        if (GranateBoxSpawner != null) GranateBoxSpawner.enabled = acik;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        AttackHeal = 1;
        // önceki sahnede boss videosu yarıda kaldıysa zombiler donuk kalmasın
        Dusman.DunyayiDondur(false);
        HealthCounter.text = Kaynaklar.Al(Kaynaklar.Saglik).ToString();
        GranadeCounter.text = Kaynaklar.Al(Kaynaklar.Bomba).ToString();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (FindObjectOfType<ElFeneri>() == null) gameObject.AddComponent<ElFeneri>();
        // korku / sersemlik halkaları savaş ortasında üretilip takılıyordu: dokular şimdi, açılışta
        KorkuEtkisi.Isit();
        SersemEtkisi.Isit();
        // balta 5. silah: sahnelere dokunmadan Resources'tan (BombaAtici silahları SilahKoku'na taşımadan önce)
        BaltaEkle();
        if (GetComponent<BombaAtici>() == null) gameObject.AddComponent<BombaAtici>();
        // jeneratörün yanında E: onarım (kollu animasyon)
        if (GetComponent<JeneratorOnarim>() == null) gameObject.AddComponent<JeneratorOnarim>();
        // jeneratörün dibinde mermiler biraz daha sert (16.11)
        if (GetComponent<JeneratorDestegi>() == null) gameObject.AddComponent<JeneratorDestegi>();
        // kâbus: kafadan öldüren atış mermi iade eder (kural yoksa eklenmez)
        KafaAvi.Kur(this);
        // kaynaksız ve savunma çökmek üzereyken iki dar emniyet valfi (26.11, KÂBUS'ta kapalı)
        EmniyetValfi.Kur(this);
        silahDegistirme = GetComponent<SilahDegistirme>();
        if (silahDegistirme == null) silahDegistirme = gameObject.AddComponent<SilahDegistirme>();
        // G: silahı incele (CS:GO'daki gibi küçük gösteri; magnumda çevirme) (23.11)
        if (GetComponent<SilahInceleme>() == null) gameObject.AddComponent<SilahInceleme>();
        var oyuncu = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (oyuncu != null && oyuncu.GetComponent<DusmeKorumasi>() == null) oyuncu.gameObject.AddComponent<DusmeKorumasi>();
        // adımla salınan kamera, basış darbeleri, koşu dalışı, iniş çöküşü (21.11)
        if (oyuncu != null && oyuncu.GetComponent<HareketHissi>() == null) oyuncu.gameObject.AddComponent<HareketHissi>();
        // 12.12 oyuncunun nefesi: yorulunca nefes nefese, dinlenince düzelir; adım, balta, korku, incelemeyle
        if (oyuncu != null && oyuncu.GetComponent<OyuncuNefesi>() == null) oyuncu.gameObject.AddComponent<OyuncuNefesi>();
        // eşya itme, patlayan varil / tüp
        Etkilesim.Kur();
        // 24.11: Karantina'da patlayıcılar zombi yoluna, dalga arasında yenilenir
        PatlayiciYerlesim.Kur(this);
        KanEfekti.Isit();
        StartCoroutine(SesKutuphanesi.Isit());

        if (gunSistemi == null) gunSistemi = FindObjectOfType<GeceGunduzSistemi>();
        hud = GeriBildirimHUD.Olustur(EnemyCounter);
        // HUD'un yeni yüzü (sahnedeki panelleri çalışma anında biçimlendirir)
        HudGorunum.Kur(this);
        // 24.11 akşam: her dalganın iki yıldız hedefi (dalga panelinin altında), ödül + kalıcı yıldız, dalga arası karne
        hedefler = DalgaHedefleri.Kur(this);
        // silah değiştirirken alt ortada yuva şeridi (17.11)
        SilahSeridi.Kur(this);
        // duraklatma paneli ana menünün diliyle: pahlı çelik düğmeler, dişli (21.11)
        OyunMenuGorunum.Kur(this);
        // nişangâh canlı: gerçek sapmayla açılır, atışta teper, öldürünce kızarır (23.11)
        NisangahHissi.Kur();
        // lambalar / projektörler jeneratöre bağlı: savunma düştükçe sönerler
        ElektrikSebekesi.Kur(this);
        // gece ışığının yönetmeni: ortam / pozlama / lamba gücü (24.11)
        IsikYonetmeni.Kur(this);
        // gecenin canlı ayrıntıları: kül, güveler, nefes, arama helikopteri, ufuk çatışması, rüzgâr hamlesi (25.11)
        OrtamYonetmeni.Kur(this);

        if (!string.IsNullOrEmpty(savunmaEtiketi) && HealtBar != null && HealtBar.transform.parent != null)
        {
            Transform etiket = HealtBar.transform.parent.Find("Etiket");
            if (etiket != null && etiket.TryGetComponent(out TextMeshProUGUI etiketYazi)) etiketYazi.text = Dil.T(savunmaEtiketi);
        }

        // yankı protokolü: dalgayı kaydet, geçmiş dalgaları hologram olarak geri getir
        if (yankiProtokolu)
        {
            yanki = gameObject.AddComponent<YankiProtokolu>();
            yankiAnlatimi = gameObject.AddComponent<YankiAnlatimi>();
        }

        if (rutbeBasi < 0) rutbeBasi = Rutbe.Simdiki;
        currentStageIndex = savedStageIndex;
        if (girisVar) GirisSahnesi.Baslat(this, OyunBaslasin);
        else OyunBaslasin();
    }

    // giriş bitince (ya da hiç oynamıyorsa hemen)
    void OyunBaslasin()
    {
        LoadStage(currentStageIndex, 2f);
        KutuDogurucular(true);
        StartCoroutine(EnemySpawnTime());
        // giriş sırasında alt-tab yapıldıysa odak olayı girişte yutuldu: dalga oyuncu yokken başlamasın
        if (girisVar && !Application.isFocused && !Application.isBatchMode && PausePanel != null && !PausePanel.activeSelf) PauseGame();
    }

    void Update()
    {
        // bitiş sahnelerinde (zafer / kayıp / son mermi kamerası) silah değişmez: gizlenen silah geri görünüyordu
        if (!isGamePaused && !BombaAtici.Mesgul && !JeneratorOnarim.Mesgul && !ZaferSahnesi.Aktif && !oyunBittiMi)
        {
            for (int i = 0; i < Weapons.Length && i < 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) WeaponsChanged(i);
            }

            float teker = Input.mouseScrollDelta.y;
            if (teker != 0f && Weapons.Length > 1 && Time.unscaledTime >= tekerBekleme)
            {
                tekerBekleme = Time.unscaledTime + 0.12f;
                // değiştirme sürerken art arda çevrilirse hedeften devam; kırık balta atlanır
                int simdiki = silahDegistirme != null ? silahDegistirme.Hedef : SeciliSilah();
                int adim = teker < 0f ? 1 : -1;
                int yeni = (simdiki + adim + Weapons.Length) % Weapons.Length;
                if (KirikBaltaMi(yeni)) yeni = (yeni + adim + Weapons.Length) % Weapons.Length;
                WeaponsChanged(yeni);
            }
        }

        if (Input.GetKeyDown(Tuslar.Alarm) && !isGamePaused && !oyunBittiMi && !GirisSahnesi.Oynuyor && !BossGirisi.Oynuyor && !ZaferSahnesi.Aktif) AlarmSesiniDegistir();

        if (Input.GetKeyDown(KeyCode.Escape) && !TusAtama.Mesgul && !GirisSahnesi.Oynuyor && !BossGirisi.Oynuyor && !ZaferSahnesi.Aktif)
        {
            if (SettingsPanel.activeSelf) AyarlariKapat();
            else if (!oyunBittiMi)
            {
                if (PausePanel.activeSelf) ResumePanel();
                else PauseGame();
            }
        }
    }

    float tekerBekleme;

    // balta 5. silah (Resources'tan eklenir); canı var, kırılınca seçilemez
    public Balta Balta { get; private set; }
    int baltadanOnce;

    bool KirikBaltaMi(int i) => i >= 0 && i < Weapons.Length && Weapons[i] != null && Weapons[i].TryGetComponent(out Balta b) && b.Kirik;

    // balta kırıldı: ondan önce eldeki silaha dön
    public void KirikBaltayiBirak()
    {
        int hedef = baltadanOnce >= 0 && baltadanOnce < Weapons.Length && !KirikBaltaMi(baltadanOnce) ? baltadanOnce : 0;
        WeaponsChanged(hedef);
    }

    void BaltaEkle()
    {
        if (Weapons == null || Weapons.Length == 0) return;
        foreach (GameObject w in Weapons) if (w != null && w.TryGetComponent(out Balta mevcut)) { Balta = mevcut; return; }
        var kalip = Resources.Load<GameObject>("Balta");
        if (kalip == null) return;
        // kollar pompalınınkiyle aynı: onun yerine ve ölçüsüne
        GameObject ornek = System.Array.Find(Weapons, w => w != null && w.GetComponent<Pompalı>() != null);
        if (ornek == null) ornek = System.Array.Find(Weapons, w => w != null);
        var go = Instantiate(kalip, ornek.transform.parent, false);
        go.name = "Balta";
        go.transform.localPosition = ornek.transform.localPosition;
        go.transform.localRotation = ornek.transform.localRotation;
        go.transform.localScale = ornek.transform.localScale;
        var balta = go.GetComponent<Balta>();
        balta.silahAktif = false;
        balta.Bagla(ornek.GetComponent<SilahTemel>());
        Balta = balta;
        var liste = new List<GameObject>(Weapons) { go };
        Weapons = liste.ToArray();
    }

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

    // eldeki silah aşağı iner, alttayken yenisine geçilir, yenisi kalkar (SilahDegistirme)
    void WeaponsChanged(int num)
    {
        // tuşa basıldı: yuva şeridi görünsün (aynı silah ya da kırık balta seçilse de)
        SilahSeridi.Goster();
        // kırık balta seçilemez
        if (KirikBaltaMi(num)) { Weapons[num].GetComponent<Balta>().KirikUyari(); return; }
        int simdiki = SeciliSilah();
        if (num >= 0 && num < Weapons.Length && Weapons[num] != null && Weapons[num].GetComponent<Balta>() != null && simdiki != num) baltadanOnce = simdiki;
        if (silahDegistirme != null && silahDegistirme.isActiveAndEnabled)
        {
            silahDegistirme.Degistir(num);
            return;
        }
        SilahiAnindaDegistir(num);
        if (num >= 0 && num < Weapons.Length && Weapons[num] != null) SilahDegistirme.SesKaldir(Weapons[num].GetComponent<SilahTemel>());
    }

    SilahDegistirme silahDegistirme;

    // silahlar kapatılmıyor sadece gizleniyor, reload yarıda kalmasın
    public void SilahiAnindaDegistir(int num)
    {
        // zaten elindeki silah: şarjör değişimini bozmasın
        if (num >= 0 && num < Weapons.Length && Weapons[num] != null)
        {
            SilahTemel eldeki = Weapons[num].GetComponent<SilahTemel>();
            if (eldeki != null && eldeki.silahAktif) return;
        }
        for (int i = 0; i < Weapons.Length; i++)
        {
            SilahTemel silah = Weapons[i].GetComponent<SilahTemel>();
            if (silah == null) continue;
            if (i == num) silah.SilahaGec(); else silah.SilahiBirak();
        }
    }

    static int SilahIndeksi(string silahTuru)
    {
        switch (silahTuru)
        {
            case "Keles": return 0;
            case "Pompali": return 1;
            case "Magnum": return 2;
            case "Sniper": return 3;
            default: return -1;
        }
    }

    public void MermiEkle(string silahTuru, int mermiSayisi)
    {
        int index = SilahIndeksi(silahTuru);
        if (index < 0 || index >= Weapons.Length) return;

        SilahTemel silah = Weapons[index].GetComponent<SilahTemel>();
        if (silah != null) silah.MermiEkle(mermiSayisi, AzamiMermi(index));
    }

    // yedeği üst sınırda: kutu yerde kalsın
    public bool MermiDolu(string silahTuru)
    {
        int index = SilahIndeksi(silahTuru);
        if (index < 0 || index >= Weapons.Length || Weapons[index] == null) return false;
        SilahTemel silah = Weapons[index].GetComponent<SilahTemel>();
        return silah != null && silah.YedekMermi >= AzamiMermi(index);
    }

    int AzamiMermi(int index)
    {
        return azamiMermi != null && index < azamiMermi.Length && azamiMermi[index] > 0 ? azamiMermi[index] : int.MaxValue;
    }

    // dolu kutu uyarısı: "300 / 300"
    public string AzamiMermiYazisi(string silahTuru)
    {
        int index = SilahIndeksi(silahTuru);
        if (index < 0 || index >= Weapons.Length || Weapons[index] == null) return "";
        SilahTemel silah = Weapons[index].GetComponent<SilahTemel>();
        int azami = AzamiMermi(index);
        return silah != null && azami < int.MaxValue ? silah.YedekMermi + " / " + azami : "";
    }

    // mermisi azalan silahın kutusu daha sık çıksın; miktar zorluğa göre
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
        adet = Mathf.Max(1, Mathf.RoundToInt(tablo[silahIndeksi] * Zorluk.Simdiki.kutuMermi));
    }

    // onarım kiti (eski "can kiti"): Y ile her yerden değil, jeneratörün yanında E ile (JeneratorOnarim) harcanır
    public int OnarimKiti => Kaynaklar.Al(Kaynaklar.Saglik);

    public bool OnarimKitiKullan()
    {
        if (OnarimKiti <= 0) return false;
        HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, -1).ToString();
        return true;
    }

    // onarım daha başlamadan yarıda kaldıysa kit geri
    public void OnarimKitiIade()
    {
        HealthCounter.text = Kaynaklar.Ekle(Kaynaklar.Saglik, 1).ToString();
    }

    // dalgada kalan düşman payı (HUD şeridi)
    int dalgaBaslangicSayisi;
    public float KalanOran => dalgaBaslangicSayisi > 0 ? Mathf.Clamp01(remainingEnemy / (float)dalgaBaslangicSayisi) : 0f;
    public int KalanDusman => remainingEnemy;
    // kaldığı dalgadan sürüyor (TEKRAR OYNA): balta canı taşınır
    public static bool KosuSuruyor => savedStageIndex > 0;

    // 24.11: dalga yüklenince (index, dalga geçişi mi) - patlayıcı ikmali dinler
    public static event System.Action<int, bool> DalgaYuklendi;
    // 24.11 akşam: mola bitip ilk zombi doğmaya başlayınca (dalga hedefleri süreyi buradan sayar)
    public static event System.Action<int> DalgaBasladi;
    DalgaHedefleri hedefler;
    public DalgaHedefleri Hedefler => hedefler;

    // dalga yükleme; dalga geçişinde can tam dolmuyor
    void LoadStage(int index, float bekleme, bool dalgaGecisi = false)
    {
        StageData stage = Stages[index];
        currentStage = stage;
        Zorluk.Ayar z = Zorluk.Simdiki;

        Enemys = stage.enemyPrefabs;
        DogumSirasiniKur(stage);
        enemyNumber = dogumSirasi.Count > 0 ? dogumSirasi.Count : stage.totalEnemyCount;
        dalgaToplam = enemyNumber;
        enemyOutTime = stage.spawnInterval * Mathf.Max(0.1f, dogumAralikCarpani) * z.dogumAraligi;
        enemiesPerSpawn = Mathf.Max(1, stage.enemiesPerSpawn);

        HealthBox.HealtBoxTime = Mathf.RoundToInt(stage.healBoxInterval * z.kitAraligi);
        AmmoBox.spawnInterval = stage.ammoBoxInterval * z.kutuAraligi;
        GranateBoxSpawner.GranatetBoxTime = Mathf.RoundToInt(stage.granateBoxInterval * z.bombaAraligi);

        bossBekliyor = stage.bossPrefab != null;
        dalgadaSpawnlanan = 0;

        remainingEnemy = enemyNumber + (bossBekliyor ? 1 : 0);
        dalgaBaslangicSayisi = remainingEnemy;
        EnemyCounter.text = remainingEnemy.ToString();

        if (StageCounter != null)
        {
            StageCounter.text = (index + 1) + " / " + Stages.Length;
        }

        // 14.11: dalga geçişinde jeneratör canı artmıyor, olduğu gibi kalıyor (eskiden +%10 / +%20); onarım kitle E ile
        if (!dalgaGecisi)
        {
            SavunmaNoktasi.HasarSifirla();
            HealtBar.fillAmount = 1f;
        }
        AttackHeal = HealtBar.fillAmount;
        AlarmGuncelle();

        dalgaBaslangic = Time.time + bekleme;
        sirenBekliyor = true;
        // kaybedince "YENİ REKOR": daha önce oynanmış haritada önceki en iyi dalgayı geçti mi
        int oncekiRekor = Rekorlar.Dalga(Harita);
        RekoruGuncelle(index + 1);
        if (oncekiRekor > 0 && index + 1 > oncekiRekor) dalgaRekoru = true;
        int yankiSayisi = yanki != null ? yanki.DalgaBasladi(index) : 0;
        if (hedefler != null) hedefler.DalgaKur(index);
        if (hud != null)
        {
            bool uyariVar = !string.IsNullOrEmpty(stage.duyuru);
            bool gorev = ilkDuyuru && !string.IsNullOrEmpty(gorevMetni);
            // kart: küçük etiket, büyük başlık, açıklama, ek satırlar (GeriBildirimHUD / DuyuruKarti)
            string dalga = Dil.F("DALGA {0} / {1}", index + 1, Stages.Length);
            string ad = string.IsNullOrEmpty(stage.asamaAdi) ? Dil.F("DALGA {0}", index + 1) : Dil.T(stage.asamaAdi);
            string uyari = uyariVar ? Dil.T(stage.duyuru) : "";
            // 25.11: ek satırlar brifing tablosu ("ETİKET\tdeğer", DuyuruKarti hizalar); eskiden dalga adı, uyarı, yankı, hedef tek yığındı
            var ek = new System.Text.StringBuilder();
            void Satir(string e, string d) { if (ek.Length > 0) ek.Append('\n'); ek.Append(e).Append('\t').Append(d); }
            if (gorev) Satir(Dil.T("DALGA"), (index + 1) + " / " + Stages.Length + "  ·  " + ad);
            // yankı geldiyse hangi kayıt: süresi, isabeti; ilk dalgada kayıt başladığını söyle (yankı soğuk gri-mavi, kayıp kan kızılı)
            if (yankiSayisi > 0) Satir(Dil.T("YANKI"), (yanki.SonYankiKayip ? "<color=#DE4838>" : "<color=#C4E0E8>") + yanki.SonOzet + "</color>");
            else if (yanki != null && index == 0 && !z.yankiKapali) Satir(Dil.T("YANKI"), "<color=#C4E0E8>" + Dil.T("BU DALGA KAYDEDİLİYOR  ·  SONRAKİ DALGADA YANINDA") + "</color>");
            // dalganın yıldız hedefleri (24.11 akşam)
            string hedefSatiri = hedefler != null ? hedefler.KartSatiri() : "";
            if (hedefSatiri.Length > 0) Satir(Dil.T("HEDEF"), hedefSatiri);
            // kaybedip TEKRAR OYNA: yıpranmış balta bilendi (Balta.KayiptanDonus)
            int bilendi = Balta != null ? Balta.KayiptanBilendi() : -1;
            if (bilendi > 0) Satir(Dil.T("BALTA"), Dil.F("<color=#99C794>BİLENDİ  ·  %{0}</color>", bilendi));
            // mola uzun (20-30 sn): kart görüşü o kadar kapamasın, geri sayım ayrı (DalgaMolasi)
            float duyuruSuresi = Mathf.Max(uyariVar ? 3.5f : 2f, Mathf.Min(bekleme, 7f)) + (gorev ? 1.5f : 0f) + (yankiSayisi > 0 ? 1f : 0f);
            if (gorev) hud.Duyur(Dil.F("GÖREV  ·  {0}", Dil.T(z.ad)), Dil.T(gorevMetni), uyari, ek.ToString(), duyuruSuresi);
            else hud.Duyur(dalga, ad, uyari, ek.ToString(), duyuruSuresi, index == Stages.Length - 1);
            // ilk oyunlarda kontroller alt şeritte; tek satır 1600 px tutuyor, kit satırıyla silah adının üstüne taşıyordu: iki kısa ipucu, ikincisi sırada bekler
            if (ilkDuyuru)
            {
                GeriBildirimHUD.IpucuGoster("Kontroller", "", Dil.F("WASD hareket  ·  SHIFT koş  ·  1-4 silah  ·  5 balta  ·  {0} şarjör  ·  {1} bomba", Tuslar.Ad(Tuslar.Eylem.Sarjor), Tuslar.Ad(Tuslar.Eylem.Bomba)), 2, 6f);
                // 09.12 kısa tuşlar önde, onarım cümlesi sonda: ayraçtan dengeli iki satır olsun (eskiden ikinci satırda iki kısa çift kalıyordu)
                GeriBildirimHUD.IpucuGoster("Kontroller2", "", Dil.F("{0} kutu al  ·  {1} fener  ·  {2} silahı incele  ·  jeneratörün yanında {0} basılı tut: onar (kit harcar)", Tuslar.Ad(Tuslar.Eylem.Etkilesim), Tuslar.Ad(Tuslar.Eylem.Fener), Tuslar.Ad(Tuslar.Eylem.Incele)), 2, 6f);
            }
            ilkDuyuru = false;
            // ilk oyunlarda yankıyı kısa kartlarla anlat
            if (yankiAnlatimi != null) yankiAnlatimi.DalgaBasladi(index, yankiSayisi, yanki.SonYankiKayip, duyuruSuresi);
        }
        DalgaYuklendi?.Invoke(index, dalgaGecisi);
    }

    readonly List<GameObject> dogumSirasi = new List<GameObject>();
    int siradakiDogum;
    int dalgaToplam;

    // zombileri karıştır, güçlüler dalganın başında gelmesin
    void DogumSirasiniKur(StageData stage)
    {
        dogumSirasi.Clear();
        siradakiDogum = 0;
        if (stage.turler == null) return;

        var liste = new List<StageData.TurSayisi>();
        foreach (StageData.TurSayisi t in stage.turler)
        {
            if (t == null || t.prefab == null) continue;
            int adet = Zorluk.Adet(t.adet, t.guclu);
            for (int i = 0; i < adet; i++) liste.Add(t);
        }
        int n = liste.Count;
        if (n == 0) return;

        for (int i = n - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (liste[i], liste[j]) = (liste[j], liste[i]);
        }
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

    void RekoruGuncelle(int dalga) => Rekorlar.DalgaGoruldu(Harita, dalga);

    // rekorlar sahne adına göre tutulur (menüdeki harita kartlarıyla aynı ad)
    static string Harita => SceneManager.GetActiveScene().name;

    float KosuSuresi => oncekiDenemeler + Mathf.Max(0f, Time.timeSinceLevelLoad - GirisSahnesi.Sure);

    // son düşen zombi: zafer sahnesi onun ölümünü izletir
    Dusman sonOlen;
    // karartma hangi dalgada uygulandı (doğma döngüsü her tikte yeniden vermesin)
    int karartmaDalgasi = -1;

    // son dalganın son zombisi mi (öldürülünce zafer): son mermi kamerası atışı buna göre erteler
    public bool SonDusmanMi(Dusman d) => d != null && !d.OlduMu && !oyunBittiMi && Stages != null && currentStageIndex >= Stages.Length - 1 && remainingEnemy == 1;

    // oldurme false: savunmaya vurup kendini bitiren zombi öldürülmüş sayılmaz
    public void EnemyCounterUpdate(bool oldurme = true, Dusman kim = null)
    {
        // oyun bittikten sonra düşen son zombi dalgayı ilerletmesin (kaybedilen dalga atlanıyordu)
        if (oyunBittiMi) return;
        sonOlen = kim;
        if (oldurme)
        {
            toplamOldurme++;
            Rekorlar.Oldurme();
        }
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
            // 25.11: dalga sonu karenin sonunda işlenir. Öldüren isabetin / patlamanın / serinin olayları ölümden SONRA geliyor:
            // dalga burada kapanınca son öldürme kafa, bomba, seri hedeflerine sayılmıyordu
            dalgaSonuBekliyor = true;
        }
    }

    bool dalgaSonuBekliyor;
    // son dalganın son zombisi düştü, zafer bu karenin sonunda (son mermi kamerası buna bakar)
    public bool ZaferBekliyor => dalgaSonuBekliyor && Stages != null && currentStageIndex >= Stages.Length - 1;

    void LateUpdate()
    {
        if (!dalgaSonuBekliyor) return;
        dalgaSonuBekliyor = false;
        if (oyunBittiMi || remainingEnemy > 0) return;
        DalgaSonu();
    }

    void DalgaSonu()
    {
        {
            if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(false);
            SesKutuphanesi kutuphane = SesKutuphanesi.Al();
            if (kutuphane != null) SesCalar.Cal2B(kutuphane.dalgaTemizlendi, 0.7f);
            // yıldız hedefleri değerlendirilir, karne (24.11 akşam)
            string karne = hedefler != null ? hedefler.DalgaBitti(currentStageIndex) : "";

            if (currentStageIndex < Stages.Length - 1)
            {
                // dalganın son zombisi düşünce an kuru geçiyordu: zaman bir nefeslik ağırlaşır (görüş açısına dokunmaz)
                if (!SonVurusKamerasi.Suruyor) ZamanDurdurma.Baslat(0.30f, 0.35f);
                currentStageIndex++;
                savedStageIndex = currentStageIndex;
                // dalga arası mola zorluğa göre (KOLAY 30 / ORTA 24 / ZOR 16 sn): mermi topla, jeneratörü onar; ENTER ile atlanır
                float mola = Mathf.Max(asamaArasiBekleme, Zorluk.Simdiki.dalgaArasi);
                LoadStage(currentStageIndex, mola, true);
                StageData sonraki = Stages[currentStageIndex];
                DalgaMolasi.Baslat(mola, currentStageIndex + 1, string.IsNullOrEmpty(sonraki.asamaAdi) ? "" : sonraki.asamaAdi, sonraki.bossPrefab != null);
                DalgaMolasi.Karne(karne);
            }
            else
            {
                WinGame();
            }
        }
    }

    // zombi doğurma döngüsü, boss en sonda geliyor
    IEnumerator EnemySpawnTime()
    {
        while (true)
        {
            // oyun bitti: kayıp / zafer sahnesi sürerken yeni zombi (ya da boss) doğmasın, yankı kaydı yeniden açılmasın
            if (oyunBittiMi) yield break;
            while (Time.time < dalgaBaslangic)
            {
                // moladan ENTER ile çıkılır
                if (DalgaMolasi.AtlaIstendi()) dalgaBaslangic = Time.time;
                yield return null;
            }
            DalgaMolasi.Bitti();
            // karartma dalgası: şebeke çöker (ElektrikSebekesi), dalga temizlenince geri gelir; dalga başına bir kez
            if (karartmaDalgasi != currentStageIndex)
            {
                karartmaDalgasi = currentStageIndex;
                DalgaBasladi?.Invoke(currentStageIndex);
                if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.Karartma(currentStage != null && currentStage.karartma);
            }
            // yankı molada değil, ilk zombiyle sahaya çıkar; kayıt da o zaman başlar
            if (yanki != null) yanki.DalgaBaslat();

            if (sirenBekliyor)
            {
                sirenBekliyor = false;
                SesKutuphanesi kutuphane = SesKutuphanesi.Al();
                if (kutuphane != null) SesCalar.Cal2B(kutuphane.dalgaSireni, 0.55f);
            }

            yield return new WaitForSeconds(enemyOutTime);
            // boss videosunda yeni zombi doğmaz, video bitince sıra kaldığı yerden
            while (Dusman.DunyaDonuk) yield return null;
            if (oyunBittiMi) yield break;
            if (Time.time < dalgaBaslangic) continue;

            int spawnedThisTick = 0;
            while (enemyNumber > 0 && spawnedThisTick < enemiesPerSpawn && CanliSiniriUygun())
            {
                DusmanOlustur(SiradakiZombi());
                enemyNumber--;
                spawnedThisTick++;
                dalgadaSpawnlanan++;
            }

            if (bossBekliyor && dalgadaSpawnlanan >= dalgaToplam * currentStage.bossSpawnOrani)
            {
                bossBekliyor = false;
                DusmanOlustur(currentStage.bossPrefab);
            }
        }
    }

    bool CanliSiniriUygun()
    {
        int sinir = Mathf.RoundToInt(currentStage.azamiCanli * Zorluk.Simdiki.azamiCanli);
        if (sinir <= 0) return true;
        // savunma kritikteyken biraz nefes (EmniyetValfi, KÂBUS'ta yok)
        sinir = Mathf.Max(1, sinir - EmniyetValfi.SinirIndirimi(this, sinir));
        if (canliZombi >= sinir)
        {
            canliZombi = 0;
            var hepsi = Dusman.Hepsi;
            for (int i = 0; i < hepsi.Count; i++) if (hepsi[i] != null && !hepsi[i].OlduMu) canliZombi++;
        }
        return canliZombi < sinir;
    }

    // dev zombi alçak kapılardan çıkmasın; zombi oyuncunun dibinde ya da gözünün önünde belirmesin
    int UygunDogmaNoktasi(GameObject prefab)
    {
        float boy = ZombiBoyu(prefab);
        uygunNoktalar.Clear();
        for (int i = 0; i < EnemySpawnPoint.Length; i++)
        {
            DogmaNoktasi dn = EnemySpawnPoint[i].GetComponent<DogmaNoktasi>();
            if (dn == null || dn.azamiBoy <= 0f || boy <= dn.azamiBoy) uygunNoktalar.Add(i);
        }
        if (uygunNoktalar.Count == 0) return Random.Range(0, EnemySpawnPoint.Length);

        OyuncuyuBul();
        if (oyuncuT == null) return uygunNoktalar[Random.Range(0, uygunNoktalar.Count)];
        gorunmeyenNoktalar.Clear();
        foreach (int i in uygunNoktalar)
            if (!OyuncuGoruyor(EnemySpawnPoint[i].transform.position)) gorunmeyenNoktalar.Add(i);
        if (gorunmeyenNoktalar.Count > 0) return gorunmeyenNoktalar[Random.Range(0, gorunmeyenNoktalar.Count)];
        // hepsi göz önündeyse en uzaktaki
        int enUzak = uygunNoktalar[0];
        foreach (int i in uygunNoktalar)
            if ((EnemySpawnPoint[i].transform.position - oyuncuT.position).sqrMagnitude > (EnemySpawnPoint[enUzak].transform.position - oyuncuT.position).sqrMagnitude) enUzak = i;
        return enUzak;
    }

    const float DogmaYakinlik = 22f, DogmaGorus = 45f;

    bool OyuncuGoruyor(Vector3 p)
    {
        float d = Vector3.Distance(oyuncuT.position, p);
        if (d < DogmaYakinlik) return true;
        if (d > DogmaGorus) return false;
        Vector3 hedef = p + Vector3.up * 1.2f;
        Vector3 goz = benimCam != null ? benimCam.transform.position : oyuncuT.position + Vector3.up * 1.6f;
        if (benimCam != null)
        {
            // arkasında kalan nokta görülmüyor
            Vector3 vp = benimCam.WorldToViewportPoint(hedef);
            if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f) return false;
        }
        return !Physics.Linecast(goz, hedef, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    void OyuncuyuBul()
    {
        if (oyuncuT != null) return;
        var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (fpc != null) oyuncuT = fpc.transform;
    }

    readonly List<int> uygunNoktalar = new List<int>();
    readonly List<int> gorunmeyenNoktalar = new List<int>();
    static readonly Dictionary<GameObject, float> zombiBoylari = new Dictionary<GameObject, float>();

    static float ZombiBoyu(GameObject prefab)
    {
        if (zombiBoylari.TryGetValue(prefab, out float boy)) return boy;
        NavMeshAgent ajan = prefab.GetComponent<NavMeshAgent>();
        boy = ajan != null ? ajan.height * prefab.transform.localScale.y : 2f;
        zombiBoylari[prefab] = boy;
        return boy;
    }

    // gece doğan zombi biraz daha güçlü, bossa uygulanmıyor; zorluk çarpanları hepsine
    void DusmanOlustur(GameObject prefab)
    {
        bool boss = prefab == currentStage.bossPrefab;
        int EnemyAt = SavunmaNoktasiSec();
        // boss kendi noktasından (Şehir: kuzeyin ortası, uzaktan); yoksa diğerleri gibi
        Vector3 dogma = boss && bossDogmaNoktasi != null ? bossDogmaNoktasi.position : EnemySpawnPoint[UygunDogmaNoktasi(prefab)].transform.position;
        Quaternion yon = Quaternion.identity;
        if (boss && bossDogmaNoktasi != null)
        {
            Vector3 bak = EnemyAttackPoint[EnemyAt].transform.position - dogma;
            bak.y = 0f;
            if (bak.sqrMagnitude > 0.01f) yon = Quaternion.LookRotation(bak);
        }

        GameObject obje = Instantiate(prefab, dogma, yon);
        Dusman dusman = obje.GetComponent<Dusman>();
        dusman.DusmanBelirtec(EnemyAttackPoint[EnemyAt]);
        canliZombi++;

        Zorluk.Ayar z = Zorluk.Simdiki;
        float gece = gunSistemi != null ? gunSistemi.ZombiGecesi : 0f;
        float can = boss ? currentStage.bossCanCarpani * z.bossCan : currentStage.canCarpani * z.can * Mathf.Lerp(1f, geceCanCarpani, gece);
        float hiz = (boss ? currentStage.hizCarpani : currentStage.hizCarpani * Mathf.Lerp(1f, geceHizCarpani, gece)) * z.hiz;
        float hasar = (boss ? currentStage.bossHasarCarpani : currentStage.hasarCarpani) * z.hasar * savunmaHasarCarpani;
        dusman.ZorlukAyarla(can, hiz, hasar);
        // bombanın boss / deve hasarı (varil ve yanma da bundan hesaplanıyor)
        if (dusman.bombaHasari > 0f) dusman.bombaHasari *= boss ? z.bossBomba : z.devBomba;
    }

    // boss öfkelenince sürüsünü çağırıyor: dalganın sıradan türlerinden (son evrede bir parazit de olabilir), kalan sayısı da artıyor
    public void SuruCagir(int adet, bool parazitOlur = false)
    {
        if (oyunBittiMi || adet <= 0 || currentStage == null || currentStage.turler == null) return;
        // son mermi uçuştayken sürü gelirse kalan sayı artıyor, boss ölünce zafer gelmiyordu
        if (SonVurusKamerasi.Suruyor) return;
        var turler = new List<GameObject>();
        GameObject parazit = null;
        foreach (StageData.TurSayisi t in currentStage.turler)
        {
            if (t == null || t.prefab == null) continue;
            if (!t.guclu) turler.Add(t.prefab);
            else if (t.prefab.GetComponent<Dusman>() != null && t.prefab.GetComponent<Dusman>().bombaHasari <= 0f) parazit = t.prefab;
        }
        if (turler.Count == 0) return;
        for (int i = 0; i < adet; i++)
            DusmanOlustur(parazitOlur && parazit != null && i == 0 ? parazit : turler[Random.Range(0, turler.Count)]);
        remainingEnemy += adet;
        EnemyCounter.text = remainingEnemy.ToString();
    }

    // biraz akıl: az zombi yönelmiş ve oyuncudan uzak savunma noktası daha çekici
    Transform oyuncuT;

    int SavunmaNoktasiSec()
    {
        int n = EnemyAttackPoint.Length;
        if (n <= 1) return 0;
        OyuncuyuBul();
        var sayi = new int[n];
        foreach (Dusman d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu || d.Hedef == null) continue;
            int i = System.Array.IndexOf(EnemyAttackPoint, d.Hedef);
            if (i >= 0) sayi[i]++;
        }
        var agirlik = new float[n];
        float enUzak = 0.1f, toplam = 0f;
        for (int i = 0; i < n; i++)
            if (oyuncuT != null) enUzak = Mathf.Max(enUzak, Vector3.Distance(oyuncuT.position, EnemyAttackPoint[i].transform.position));
        for (int i = 0; i < n; i++)
        {
            float uzak = oyuncuT != null ? Vector3.Distance(oyuncuT.position, EnemyAttackPoint[i].transform.position) / enUzak : 1f;
            agirlik[i] = (0.6f + 0.8f * uzak) / (1f + 0.5f * sayi[i]);
            toplam += agirlik[i];
        }
        float r = Random.value * toplam;
        for (int i = 0; i < n; i++)
        {
            r -= agirlik[i];
            if (r <= 0f) return i;
        }
        return n - 1;
    }

    // çubuk = 1 - noktaların toplam hasarı (hasar hangi jeneratöre vurulduysa onda tutuluyor)
    void BarYenile()
    {
        if (SavunmaNoktasi.Hepsi.Count > 0) HealtBar.fillAmount = Mathf.Clamp01(1f - SavunmaNoktasi.ToplamHasar);
        AttackHeal = HealtBar.fillAmount;
    }

    // nokta: vurulan jeneratör (bilinmiyorsa eşit bölünür)
    public void AttackHealtBar(float dusmanPower, SavunmaNoktasi nokta = null)
    {
        // son mermi kamerasında zaman ağır akıyor: o sırada savunmaya hasar işlenmez (zafer anında kaybedilmesin); boss videosunda da
        if (SonVurusKamerasi.Suruyor || Dusman.DunyaDonuk) return;
        if (SavunmaNoktasi.Hepsi.Count > 0)
        {
            if (nokta != null && SavunmaNoktasi.Hepsi.Contains(nokta)) nokta.HasarEkle(dusmanPower);
            else SavunmaNoktasi.HasarBol(dusmanPower);
            BarYenile();
        }
        else
        {
            HealtBar.fillAmount -= dusmanPower;
            AttackHeal = HealtBar.fillAmount;
        }
        if (hud != null) hud.HasarAl();
        // 23.11: yakındaki jeneratöre inen yumruk omuzda hissedilsin: kısa tok kamera sarsıntısı, 3 m'de tam, 15 m'de biter
        var fpc = StarterAssets.FirstPersonController.Aktif;
        if (fpc != null && KameraTepmesi.Instance != null && !GirisSahnesi.Oynuyor)
        {
            Vector3 kaynak = nokta != null ? nokta.GovdeSiniri.center : fpc.transform.position;
            float k = Mathf.Clamp01(1f - (Vector3.Distance(fpc.transform.position, kaynak) - 3f) / 12f);
            if (k > 0.05f) KameraTepmesi.Instance.Titret(-0.45f * k, 0.6f * k);
        }
        // her vuruşta şebeke titrer, çubuk düştükçe lambalar söner
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.HasarAldi(dusmanPower);

        if (AttackHeal <= 0)
        {
            GameOver();
        }
        AlarmGuncelle();
    }

    // jeneratörün yanında onarım (JeneratorOnarim): sadece o noktanın hasarı kadar, az az; eklenen döner
    public float JeneratorOnar(SavunmaNoktasi nokta, float miktar)
    {
        if (oyunBittiMi || miktar <= 0f) return 0f;
        float eklenen;
        if (nokta != null && SavunmaNoktasi.Hepsi.Count > 0)
        {
            eklenen = nokta.Onar(miktar);
            BarYenile();
        }
        else
        {
            float onceki = Mathf.Clamp01(HealtBar.fillAmount);
            HealtBar.fillAmount = Mathf.Clamp01(onceki + miktar);
            AttackHeal = HealtBar.fillAmount;
            eklenen = AttackHeal - onceki;
        }
        AlarmGuncelle();
        return eklenen;
    }

    void AlarmGuncelle()
    {
        bool calsin = !oyunBittiMi && AttackHeal > 0f && AttackHeal < alarmEsigi;
        if (alarmKaynagi == null)
        {
            if (!calsin) return;
            SesKutuphanesi kutuphane = SesKutuphanesi.Al();
            // 27.11: 0.4'te sürekli çalan alarm silah seslerini bastırıyordu
            alarmKaynagi = SesCalar.DonguKaynagi(gameObject, kutuphane != null ? kutuphane.savunmaAlarmi : null, 0.28f, false);
            if (alarmKaynagi == null) return;
        }
        alarmKaynagi.mute = alarmSessiz;
        if (calsin && !alarmKaynagi.isPlaying)
        {
            alarmKaynagi.Play();
            if (!alarmSessiz) GeriBildirimHUD.IpucuGoster("AlarmSustur", Tuslar.Ad(Tuslar.Eylem.Alarm), Dil.F("SAVUNMA KRİTİK  ·  alarm sesini kapatmak için {0}", Tuslar.Ad(Tuslar.Eylem.Alarm)), 3, 6f);
        }
        else if (!calsin && alarmKaynagi.isPlaying) alarmKaynagi.Stop();
    }

    // 17.11: kritik savunma alarmı M ile kapanır / açılır, seçim hatırlanır; sadece SES susar, ekran kenarı nabzı sürer (AlarmFazi mute'tan etkilenmez)
    const string AlarmSessizAnahtari = "Alarm_Sessiz";
    bool alarmSessiz;
    public bool AlarmSessiz => alarmSessiz;

    public void AlarmSesiniDegistir()
    {
        alarmSessiz = !alarmSessiz;
        PlayerPrefs.SetInt(AlarmSessizAnahtari, alarmSessiz ? 1 : 0);
        PlayerPrefs.Save();
        AlarmGuncelle();
        GeriBildirimHUD.Bildir(Tuslar.Ad(Tuslar.Eylem.Alarm), alarmSessiz ? Dil.F("Alarm sesi kapalı  ·  tekrar açmak için {0}", Tuslar.Ad(Tuslar.Eylem.Alarm)) : Dil.T("Alarm sesi açık"), 2.5f);
    }

    // savunma çöktü: sayılar ve kayıtlar HEMEN yazılır, panel kısa bir çöküş sahnesinden sonra açılır (KayipSahnesi; 17.11)
    void GameOver()
    {
        if (oyunBittiMi) return;
        oyunBittiMi = true;
        kaybedildi = true;
        // kaybedilen deneme, tekrarında kırmızı "kayıp yankı" olarak yanında
        if (yanki != null) yanki.Kaybedildi();

        PanelleriKapat();
        if (hud != null) hud.SeriyiBitir();
        string rekorDegeri = Rekorlar.Dalga(Harita).ToString();
        BitisIstatistiginiYaz(GameOverPanel, Dil.F("EN İYİ DALGA · {0}", Dil.T(Zorluk.Simdiki.ad)), rekorDegeri);
        // sicil: bu denemenin süresi toplama, rütbe yükseldiyse panelde
        Rekorlar.SureEkle(Mathf.FloorToInt(KosuSuresi - oncekiDenemeler));
        string rutbe = RutbeDuyurusu();
        PlayerPrefs.Save();
        // sahne sürerken sayılar değişmesin: kaybedilen anın değerleri
        int dalgaNo = currentStageIndex + 1, olduren = oncekiOldurme + toplamOldurme, sure = Mathf.FloorToInt(KosuSuresi), seri = enUzunSeri;
        bool yeniRekor = dalgaRekoru;
        System.Action panel = () =>
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            PanelleriKapat();
            // yeni tam ekran kart; kurulamazsa sahnedeki eski panel
            if (!BitisPaneli.Goster(this, false, dalgaNo, Stages.Length, olduren, sure, seri, Dil.T("EN İYİ DALGA"), Dil.F("{0}. DALGA", rekorDegeri), yeniRekor, -1, rutbe))
                GameOverPanel.SetActive(true);
            Time.timeScale = 0;
            isGamePaused = true;
        };
        if (!KayipSahnesi.Baslat(this, panel)) panel();
    }

    public bool OyunBitti => oyunBittiMi;

    // HUD kritik savunma nabzı alarm döngüsüne bağlansın (0-1 döngü fazı; alarm çalmıyorsa -1)
    public float AlarmFazi => alarmKaynagi != null && alarmKaynagi.isPlaying && alarmKaynagi.clip != null
        ? Mathf.Repeat(alarmKaynagi.time / alarmKaynagi.clip.length, 1f) : -1f;

    // oyun sonu panelinde bu koşunun öldürme sayısı ve süresi (devam edilen denemeler dahil) + harita rekoru satırı
    void BitisIstatistiginiYaz(GameObject panel, string rekorEtiketi, string rekorDegeri)
    {
        if (panel == null) return;
        const string soluk = "<color=#8E9BA9>", parlak = "<color=#EAF0F5><b>", kapat = "</b></color>";

        Transform oldurme = panel.transform.Find("EnemyDeathCounter");
        if (oldurme != null && oldurme.TryGetComponent(out TextMeshProUGUI oldurmeYazi))
        {
            oldurmeYazi.text = soluk + Dil.T("ÖLDÜRÜLEN DÜŞMAN") + "</color><pos=330>" + parlak + (oncekiOldurme + toplamOldurme) + kapat;
        }

        Transform sure = panel.transform.Find("Time");
        if (sure != null && sure.TryGetComponent(out TextMeshProUGUI sureYazi))
        {
            sureYazi.text = soluk + Dil.T("SÜRE") + "</color><pos=330>" + parlak + Rekorlar.SureYazisi(Mathf.FloorToInt(KosuSuresi)) + kapat;
        }

        // rekor panelde ayrı satır: eskiden üstte duyuruydu, geniş ekranda panelin üstüne biniyordu
        RectTransform satir = EkSatir(panel.transform as RectTransform, oldurme as RectTransform, sure as RectTransform, "EnIyi");
        if (satir != null && satir.TryGetComponent(out TextMeshProUGUI rekorYazi))
        {
            rekorYazi.text = soluk + rekorEtiketi + "</color><pos=330>" + parlak + rekorDegeri + kapat;
        }
        RectTransform seriSatiri = EkSatir(panel.transform as RectTransform, oldurme as RectTransform, satir, "EnUzunSeri");
        if (seriSatiri != null && seriSatiri.TryGetComponent(out TextMeshProUGUI seriYazi))
        {
            seriYazi.text = soluk + Dil.T("EN UZUN SERİ") + "</color><pos=330>" + parlak + (enUzunSeri >= 2 ? "×" + enUzunSeri : "-") + kapat;
        }
    }

    // koşudaki en uzun öldürme serisi (TEKRAR OYNA'da sürüyor, baştan başlayınca sıfır)
    static int enUzunSeri;
    // bu koşuda haritanın dalga rekoru kırıldı mı (kaybedişte YENİ REKOR rozeti)
    static bool dalgaRekoru;
    bool kaybedildi;

    public static void SeriBitti(int n)
    {
        if (n > enUzunSeri) enUzunSeri = n;
        Rekorlar.SeriGoruldu(n);
    }

    // koşu başındaki rütbeden yukarı çıkıldıysa bitiş panelinde söylenir (bir kez)
    static string RutbeDuyurusu()
    {
        int simdi = Rutbe.Simdiki;
        if (rutbeBasi < 0 || simdi <= rutbeBasi) return null;
        rutbeBasi = simdi;
        return Dil.F("YENİ RÜTBE: {0}", Rutbe.Ad(simdi));
    }

    // alt satır kopyalanıp altına eklenir; panelin üst kenarı yerinde kalır, alttakiler bir satır iner
    static RectTransform EkSatir(RectTransform panel, RectTransform ust, RectTransform sure, string ad)
    {
        if (panel == null || ust == null || sure == null) return null;
        RectTransform satir = panel.Find(ad) as RectTransform;
        if (satir != null) return satir;
        // satır aralığı: öldürme -> süre
        Transform sureSatiri = panel.Find("Time");
        float adim = (sureSatiri != null ? ((RectTransform)sureSatiri).anchoredPosition.y : sure.anchoredPosition.y) - ust.anchoredPosition.y;
        float sinir = sure.anchoredPosition.y;
        panel.sizeDelta -= new Vector2(0f, adim);
        panel.anchoredPosition += new Vector2(0f, adim * 0.5f);
        foreach (Transform t in panel)
        {
            var c = t as RectTransform;
            if (c == null || c.anchorMin.y != 0.5f || c.anchorMax.y != 0.5f) continue;
            float y = c.anchoredPosition.y - adim * 0.5f;
            if (c.anchoredPosition.y < sinir - 1f) y += adim;
            c.anchoredPosition = new Vector2(c.anchoredPosition.x, y);
        }
        satir = Instantiate(sure, panel);
        satir.name = ad;
        satir.SetSiblingIndex(sure.GetSiblingIndex() + 1);
        satir.anchoredPosition = new Vector2(sure.anchoredPosition.x, sure.anchoredPosition.y + adim);
        return satir;
    }

    void WinGame()
    {
        if (oyunBittiMi) return;
        oyunBittiMi = true;
        savedStageIndex = 0;
        Balta.CaniSifirla();
        if (yanki != null) yanki.Bitti();
        AlarmGuncelle();
        if (hud != null) hud.SeriyiBitir();
        // süre ve rekor son zombinin düştüğü anda; panel, ölümü izleten kısa zafer sahnesinden sonra (14.11 gece)
        int sure = Mathf.FloorToInt(KosuSuresi);
        bool kabusOnce = Zorluk.KabusAcik;
        bool rekor = Rekorlar.Kazanildi(Harita, sure);
        kabusAcildi = !kabusOnce && Zorluk.KabusAcik;
        Rekorlar.SureEkle(Mathf.FloorToInt(KosuSuresi - oncekiDenemeler));
        // son mermiyle bittiyse: mermi kamerası ölümü ağır çekimde izletir, sonra panel; değilse (bomba / balta / ateş) eski zafer sahnesi
        if (SonVurusKamerasi.ZaferiBekle(() => ZaferPaneli(sure, rekor))) return;
        if (!ZaferSahnesi.Baslat(this, sonOlen, () => ZaferPaneli(sure, rekor))) ZaferPaneli(sure, rekor);
    }

    // bu zafer ZOR'un ilki miydi (kâbus kilidi şimdi açıldı): bitiş panelinde söylenir
    bool kabusAcildi;

    void ZaferPaneli(int sure, bool rekor)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PanelleriKapat();
        // rekor kırıldıysa etiket turuncu YENİ REKOR (satır panelden taşmasın diye değerin yanına değil); rekorlar zorluğa göre ayrı
        string zorluk = " · " + Dil.T(Zorluk.Simdiki.ad);
        string enIyi = Rekorlar.SureYazisi(Rekorlar.Sure(Harita));
        BitisIstatistiginiYaz(WinPanel, rekor ? "<color=#FFAF1F>" + Dil.T("YENİ REKOR") + zorluk + "</color>" : Dil.T("EN İYİ SÜRE") + zorluk, enIyi);
        // bölüm 1 ilk kez temizlendi: şehir açıldı (zaten şehirde kazanılmışsa söylenmez)
        string ekDuyuru = null;
        if (Harita == "KarantinaSokagi" && PlayerPrefs.GetInt("Bolum2Duyuruldu", 0) == 0 && !Rekorlar.Temizlendi("SampleScene"))
        {
            PlayerPrefs.SetInt("Bolum2Duyuruldu", 1);
            ekDuyuru = Dil.T("YENİ BÖLÜM AÇILDI: ŞEHİR MERKEZİ");
        }
        // ZOR ilk kez temizlendi: kâbus açıldı (menüde sadece kilit kalkıyordu, hiçbir yerde söylenmiyordu)
        if (kabusAcildi) ekDuyuru = (ekDuyuru != null ? ekDuyuru + "   ·   " : "") + Dil.T("YENİ ZORLUK AÇILDI: KÂBUS");
        // rütbe yükseldi / ek kural nişanı kazanıldı (sicil)
        string rutbe = RutbeDuyurusu();
        if (rutbe != null) ekDuyuru = (ekDuyuru != null ? ekDuyuru + "   ·   " : "") + rutbe;
        if (Rekorlar.SonKazanilanNisanlar.Count > 0)
            ekDuyuru = (ekDuyuru != null ? ekDuyuru + "   ·   " : "") + Dil.F("NİŞAN: {0}", string.Join(", ", Rekorlar.SonKazanilanNisanlar.ConvertAll(n => Dil.T(n))));
        // haritanın yıldız toplamı (24.11 akşam)
        string yildiz = hedefler != null ? hedefler.BitisSatiri() : null;
        if (yildiz != null) ekDuyuru = (ekDuyuru != null ? ekDuyuru + "   ·   " : "") + yildiz;
        if (!BitisPaneli.Goster(this, true, Stages.Length, Stages.Length, oncekiOldurme + toplamOldurme, sure, enUzunSeri,
                                Dil.T("EN İYİ SÜRE"), enIyi, rekor, Mathf.RoundToInt(Mathf.Clamp01(AttackHeal) * 100f), ekDuyuru))
            WinPanel.SetActive(true);
        Time.timeScale = 0;
        isGamePaused = true;
    }

    // oyun biterken aynı karede açık kalmış duraklatma / ayarlar paneli üstte kalmasın
    void PanelleriKapat()
    {
        if (PausePanel != null) PausePanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        AudioListener.pause = false;
    }

    // başlangıç mermi / kit / bomba (sahnedeki değerler ORTA)
    void ResetPlayerResources()
    {
        Zorluk.Ayar z = Zorluk.Simdiki;
        for (int i = 0; i < 4; i++)
        {
            string ad = VarsayilanSilahAdlari[i];
            if (Weapons != null && i < Weapons.Length && Weapons[i] != null)
            {
                SilahTemel silah = Weapons[i].GetComponent<SilahTemel>();
                if (silah != null && !string.IsNullOrEmpty(silah.SilahAdı)) ad = silah.SilahAdı;
            }
            int mermi = baslangicMermi != null && i < baslangicMermi.Length ? Mathf.RoundToInt(baslangicMermi[i] * z.baslangicMermi) : 0;
            PlayerPrefs.SetInt(Kaynaklar.MermiAnahtari(ad), Mathf.Max(0, mermi));
        }
        Kaynaklar.Ayarla(Kaynaklar.Saglik, Mathf.Max(0, baslangicSaglikKiti));
        Kaynaklar.Ayarla(Kaynaklar.Bomba, Mathf.Clamp(baslangicBomba + z.baslangicBomba, 0, Mathf.Max(1, azamiBomba)));
    }

    public void RestartGame()
    {
        // kaldığı dalgadan sürüyorsa bu deneme koşuya eklenir; baştan (1. dalga / zaferden sonra) ise sıfırlanır
        bool suruyor = savedStageIndex > 0;
        oncekiDenemeler = suruyor ? KosuSuresi : 0f;
        oncekiOldurme = suruyor ? oncekiOldurme + toplamOldurme : 0;
        if (!suruyor) enUzunSeri = 0;
        if (!suruyor) dalgaRekoru = false;
        if (!suruyor) rutbeBasi = -1;
        if (!suruyor) KafaAvi.Sifirla();
        // baştan: balta yeniden dolu; sürüyorsa kaldığı canla, kaybedip döndüyse en az %50-60 (25.11)
        if (!suruyor) Balta.CaniSifirla();
        else if (kaybedildi) Balta.KayiptanDonus();
        // 1. dalgada kaybedip baştan: kaybedilen deneme kırmızı yankı olarak dönsün (kazanınca her şey sıfır)
        if (!suruyor) YankiProtokolu.Sifirla(kaybedildi);
        ResetPlayerResources();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        Time.timeScale = 1;
        isGamePaused = false;
        AudioListener.pause = false;
    }

    // duraklatıp çıkılan / menüye dönülen denemenin süresi de sicile (biten oyunda GameOver / WinGame zaten yazdı)
    bool yaridaSureYazildi;
    void YaridaKalanSureyiYaz()
    {
        if (oyunBittiMi || yaridaSureYazildi) return;
        yaridaSureYazildi = true;
        Rekorlar.SureEkle(Mathf.FloorToInt(KosuSuresi - oncekiDenemeler));
    }

    public void ExitGame()
    {
        YaridaKalanSureyiYaz();
        PlayerPrefs.Save();
#if UNITY_EDITOR
        // editörde Quit çalışmıyor, play'den çık
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void AnaMenuyeDon()
    {
        // geçiş sürüyorsa ikinci tıklama yok sayılır
        if (SahneGecisi.Suruyor) return;
        if (!Application.CanStreamedLevelBeLoaded(anaMenuSahnesi))
        {
            Debug.LogWarning("Ana menu sahnesi '" + anaMenuSahnesi + "' Build Settings'te yok (Oyun > Menu ve Savunma > Hepsini kur).");
            return;
        }
        if (alarmKaynagi != null) alarmKaynagi.Stop();
        YaridaKalanSureyiYaz();
        // duraklatıp menüye dönülen koşunun öldürme / dalga kaydı kaybolmasın
        PlayerPrefs.Save();
        YeniOyunHazirla();
        // 14.12: eşzamanlı yükleme oyunu bir an donduruyordu (sonra menü geliyordu): ekran kararır, menü arkada yüklenir
        SahneGecisi.Yukle(anaMenuSahnesi);
    }

    // menüden yeni oyun: 1. dalgadan başla
    public static void YeniOyunHazirla()
    {
        savedStageIndex = 0;
        kaynaklarHazirMi = false;
        oncekiDenemeler = 0f;
        oncekiOldurme = 0;
        enUzunSeri = 0;
        dalgaRekoru = false;
        rutbeBasi = -1;
        KafaAvi.Sifirla();
        Balta.CaniSifirla();
        GirisSahnesi.Sifirla();
        YankiProtokolu.Sifirla();
        YankiAnlatimi.Sifirla();
        isGamePaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    public void Settings()
    {
        // bitiş kartı tuvalin en sonuna ekleniyor: ayarlar onun altında açılıp görünmüyordu
        SettingsPanel.transform.SetAsLastSibling();
        SettingsPanel.SetActive(true);
        isGamePaused = true;
    }

    public void CloseSettings()
    {
        SettingsPanel.SetActive(false);
    }

    // durdurunca sesler de dursun
    void PauseGame()
    {
        if (oyunBittiMi) return;
        Time.timeScale = 0;
        AudioListener.pause = true;
        if (alarmKaynagi != null) alarmKaynagi.Pause();
        PausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        isGamePaused = true;
        // duraklatmada da duyulan kısa arayüz sesi (alçak perde: kapanış hissi)
        var ks = SesKutuphanesi.Al();
        if (ks != null) SesCalar.Arayuz(ks.uiOnay, 0.4f, 0.88f);
    }

    public void ResumePanel()
    {
        if (oyunBittiMi) return;
        Time.timeScale = 1;
        AudioListener.pause = false;
        if (alarmKaynagi != null) alarmKaynagi.UnPause();
        var ks = SesKutuphanesi.Al();
        if (ks != null && PausePanel.activeSelf) SesCalar.Arayuz(ks.uiOnay, 0.4f, 1.12f);
        PausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        isGamePaused = false;
    }
}
