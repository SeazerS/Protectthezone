using UnityEngine;
using UnityEngine.AI;

public class Dusman : MonoBehaviour
{
    Animator animator;
    NavMeshAgent dusman;
    GameObject hedef;
    GameManager gameManager;
    AudioManager audioManager;
    CharacterController characterController;

    public float heal = 100;
    float maxHeal; // Start()'ta heal'in baslangic degeri olarak sabitlenir - yuzde hesaplari icin
    public float dusmanPower = 0.1f;

    // Ozel davranisli turler (ciglik atip kosan, vs.) bu event'e abone olup
    // can yuzdesini kendileri takip edebilir - Dusman.cs bu turleri bilmek
    // zorunda kalmaz.
    public event System.Action<float, float> CanDegisti; // (guncel, maksimum)

    [Header("Hareket")]
    [Tooltip("Zombinin hizi bu iki carpan arasinda rastgele secilir (1 = mevcut ortalama hiz). Animasyonun dogal kalmasi icin 0.8-1.2 gibi dar bir aralikta tutmak iyi olur.")]
    public float minHizCarpani = 0.85f;
    public float maxHizCarpani = 1.15f;
    public float hedefRastgeleYaricap = 0.35f;    // metre - hedefin etrafinda kucuk sapma (kucuk tutulmali, yoksa hedefin tetikleyici alanini kacirabilir)

    float baseSpeed;   // zorluk carpanlariyla BUYUYEBILEN "su anki ortalama" hiz
    float orijinalHiz; // prefabin/Inspector'in ayarladigi, HIC degismeyen referans - animasyon oranini buna gore hesapliyoruz

    Vector3 hedefOfset;

    void Awake()
    {
        dusman = GetComponent<NavMeshAgent>();
    }

    public float hedefGuncellemeAraligi = 0.3f;
    float sonrakiHedefGuncelleme;

    void Start()
    {
        gameManager = GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
        animator = gameObject.GetComponent<Animator>();
        characterController = gameObject.GetComponent<CharacterController>();
        audioManager = gameObject.GetComponent<AudioManager>();

        // Bazi prefablarda bilesenin kendisi kapali basliyordu - burada garanti
        // aciyoruz. (Awake() yerine burada yapiyoruz - NavMeshAgent'in ic sistemi
        // Awake() gibi cok erken bir anda bazen tam hazir olmuyor, toplu spawn
        // sirasinda .speed okumasi 0 donebiliyordu.)
        dusman.enabled = true;

        baseSpeed = dusman.speed;
        if (baseSpeed <= 0.01f)
        {
            // NavMeshAgent'in kendi hizi bir sebeple hala okunamadiysa (0 donduyse),
            // zombi tamamen hareketsiz kalmasin diye makul bir varsayilana dusuyoruz.
            baseSpeed = 3.5f;
        }
        orijinalHiz = baseSpeed;
        maxHeal = heal;

        // Ayni anda spawn olup ayni hedefe giden zombiler, ayni hiz + ayni nokta
        // yuzunden tek sira halinde yuruyor gibi gorunuyordu. Her zombiye kucuk
        // bir hiz farki ve hedefte kucuk bir sapma vererek dogallastiriyoruz.
        YeniHizSec();

        Vector2 daire = Random.insideUnitCircle * hedefRastgeleYaricap;
        hedefOfset = new Vector3(daire.x, 0f, daire.y);
    }

    bool olduMu;

    // baseSpeed (zorlukla buyuyebilen "su anki ortalama") etrafinda min-max
    // araliginda yeni bir hiz sececek, sonra uygulayacak.
    void YeniHizSec()
    {
        ApplyHiz(baseSpeed * Random.Range(minHizCarpani, maxHizCarpani));
    }

    // dusman.speed'i dogrudan verilen hedefe ayarlar, animator.speed'i de HEP
    // orijinalHiz'e (degismeyen referans) birebir orantili tutar - araya bir
    // kirpma koymuyoruz, cunku ikisi ayrisirsa (biri sinirlanip digeri
    // sinirlanmazsa) tam da "kayma" goruntusu ortaya cikiyor.
    void ApplyHiz(float hedefHiz)
    {
        hedefHiz = Mathf.Max(0.1f, hedefHiz);
        dusman.speed = hedefHiz;

        if (animator != null && orijinalHiz > 0.01f)
        {
            animator.speed = hedefHiz / orijinalHiz;
        }
    }

    void Update()
    {
        // Zombi oldukten sonra Destroy(gameObject, 4f) yuzunden obje 4 saniye
        // daha sahnede kaliyor - o sure boyunca Update calismaya devam edip
        // artik kapali olan agent'a SetDestination gondermeye calisiyordu.
        if (olduMu) return;
        if (hedef == null) return;

        // Start()'ta dogru sekilde ayarlanmis olsa bile, runtime'da Instantiate
        // edilen bazi ajanlarin hizi (tam nedenini tespit edemedigim bir NavMesh
        // ic surecinde) sonradan 0'a donebiliyordu. Her karede kontrol edip
        // gerekirse tekrar zorluyoruz - boylece ne zaman sifirlanirsa sifirlansin
        // zombi kalici olarak hareketsiz kalmiyor.
        if (dusman.speed < 0.1f)
        {
            YeniHizSec();
        }

        // Hedef sabit bir nokta oldugu icin her karede degil, duzenli
        // araliklarla SetDestination cagirmak yeterli ve daha hafif.
        if (Time.time < sonrakiHedefGuncelleme) return;

        sonrakiHedefGuncelleme = Time.time + hedefGuncellemeAraligi;

        // dusman.enabled artik Start()'ta garanti aciliyor, ama yine de gercekten
        // yerlesmemis (spawn noktasi NavMesh disinda kalmis) bir durum olursa
        // diye en yakin gecerli noktaya tasimayi deniyoruz.
        if (!dusman.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                dusman.Warp(hit.position);
            }
            else
            {
                return;
            }
        }

        dusman.SetDestination(hedef.transform.position + hedefOfset);
    }

    public void DusmanBelirtec(GameObject obj)
    {
        hedef = obj;
    }

    // Zorluga gore can/hiz/hasar carpanlarini disaridan (GameManager, StageData'ya
    // gore) ayarlamak icin. NOT: baseSpeed artik Start()'ta okunuyor - bu yuzden
    // ZorlukAyarla'yi Instantiate'den hemen sonra degil, bir sonraki karede
    // (ornegin bir coroutine ile bir frame bekleyip) cagirmak guvenli olur.
    public void ZorlukAyarla(float canCarpani, float hizCarpani, float hasarCarpani)
    {
        heal *= canCarpani;
        maxHeal *= canCarpani;
        baseSpeed *= hizCarpani;
        dusmanPower *= hasarCarpani;

        if (dusman != null)
        {
            YeniHizSec();
        }
    }

    // Ozel turlerin (ciglikli kosucu gibi) belli bir sure hasari tamamen
    // yok saydirmak icin. true oldugu surece EnemyHeal hicbir sey yapmaz.
    public bool zararGormezMi;

    public void EnemyHeal(float sılahGucu)
    {
        if (zararGormezMi) return;

        heal -= sılahGucu;

        CanDegisti?.Invoke(heal, maxHeal);

        if (heal <= 0)
        {
            Death();
        }
    }

    // Ozel turlerin (ciglikli kosucu gibi) disaridan "su hizda git" diyebilmesi
    // icin. carpan, bu zombinin KENDI baseSpeed'ine (zaten o turun animasyonuna
    // gore kalibre edilmis) oranlidir - orn. 1.8 = normal temposunun 1.8 kati.
    public void DisaridanHizUygula(float carpan)
    {
        ApplyHiz(baseSpeed * carpan);
    }

    public void Death()
    {
        // Ayni zombi birden fazla vurulup ikinci kez buraya dusebilir (ayni
        // karede birden fazla mermi/sacma isabet ederse) - tekrar calismasin,
        // yoksa EnemyCounterUpdate() iki kez sayip asama ilerlemesini bozar.
        if (olduMu) return;
        olduMu = true;

        animator.SetTrigger("Death");
        characterController.enabled = false;
        dusman.enabled = false;
        audioManager.PlayDeath();
        gameManager.EnemyCounterUpdate();
        Destroy(gameObject, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Hedef"))
        {
            gameManager.AttackHealtBar(dusmanPower);
            Death();
        }
    }
}