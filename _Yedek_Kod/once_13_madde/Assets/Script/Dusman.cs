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
    // Olum aninda (vurularak ya da savunma noktasina ulasarak) bir kez.
    public event System.Action Oldu;

    [Tooltip("0 = el bombasi tek seferde oldurur. 0'dan buyukse bomba bu kadar hasar verir (boss icin).")]
    public float bombaHasari = 0f;

    [Header("Hedefte Saldiri (boss)")]
    [Tooltip("Kapali: savunma noktasina ulasinca bir kez hasar verip olur (normal zombi). " +
             "Acik: orada durup saldiri animasyonuyla tekrar tekrar vurur.")]
    public bool hedefteSaldirir = false;
    [Tooltip("Animator'daki saldiri bool parametresi.")]
    public string saldiriBoolu = "Saldiri";
    // Her yumruk inisinde (Saldiri klibindeki SaldiriVurusu eventi).
    public event System.Action Vurdu;
    bool saldiriyor;
    Transform saldiriHedefi;
    public bool SaldiriyorMu => saldiriyor;

    [Header("Hareket")]
    [Tooltip("Zombinin hizi bu iki carpan arasinda rastgele secilir (1 = mevcut ortalama hiz). Animasyonun dogal kalmasi icin 0.8-1.2 gibi dar bir aralikta tutmak iyi olur.")]
    public float minHizCarpani = 0.85f;
    public float maxHizCarpani = 1.15f;
    public float hedefRastgeleYaricap = 0.35f;    // metre - hedefin etrafinda sapma; varis noktasi VarisNoktasi()'nda tetikleyici kutusunun icine kirpilir
    [Tooltip("Varis noktasi hedefin tetikleyici kutusunun kenarlarindan en az bu kadar icerde kalir (metre).")]
    public float kutuKenarPayi = 0.25f;

    float baseSpeed;   // zorluk carpanlariyla BUYUYEBILEN "su anki ortalama" hiz
    float orijinalHiz; // prefabin/Inspector'in ayarladigi, HIC degismeyen referans - animasyon oranini buna gore hesapliyoruz

    Vector3 hedefOfset;
    BoxCollider hedefKutusu; // hedefin "Hedef" tetikleyicisi (varsa)

    void Awake()
    {
        dusman = GetComponent<NavMeshAgent>();
    }

    public float hedefGuncellemeAraligi = 0.3f;
    float sonrakiHedefGuncelleme;

    void Start()
    {
        gameManager = GameManager.Instance != null
            ? GameManager.Instance
            : GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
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

        basladiMi = true;
        // Spawn aninda (Start'tan once) gelen zorluk carpanlari simdi uygulanir.
        if (bekleyenCan != 1f || bekleyenHiz != 1f || bekleyenHasar != 1f)
        {
            ZorlukAyarla(bekleyenCan, bekleyenHiz, bekleyenHasar);
        }
    }

    bool olduMu;
    public bool OlduMu => olduMu;

    bool basladiMi;
    float bekleyenCan = 1f, bekleyenHiz = 1f, bekleyenHasar = 1f;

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

        if (saldiriyor)
        {
            HedefeDon();
            return;
        }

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

        dusman.SetDestination(VarisNoktasi());
    }

    public void DusmanBelirtec(GameObject obj)
    {
        hedef = obj;
        hedefKutusu = obj != null ? obj.GetComponent<BoxCollider>() : null;
    }

    // Hedef + rastgele sapma, hedefin tetikleyici kutusunun icine kirpilmis hali. Kirpilmazsa sapma kutunun
    // onune dusen zombi (prefablarda yaricap 1.5 m, kutu sadece 1.72 m derin) oraya varip "geldim" diye
    // duruyor, tetikleyiciye hic girmeden yerinde yurumeye devam ediyordu. Yanlara dagilma korunur.
    Vector3 VarisNoktasi()
    {
        Vector3 nokta = hedef.transform.position + hedefOfset;
        if (hedefKutusu == null) return nokta;

        Transform t = hedefKutusu.transform;
        Vector3 yerel = t.InverseTransformPoint(nokta) - hedefKutusu.center;
        Vector3 yarim = hedefKutusu.size * 0.5f;
        Vector3 olcek = t.lossyScale;
        float sinirX = Mathf.Max(0f, yarim.x - kutuKenarPayi / Mathf.Max(0.0001f, Mathf.Abs(olcek.x)));
        float sinirZ = Mathf.Max(0f, yarim.z - kutuKenarPayi / Mathf.Max(0.0001f, Mathf.Abs(olcek.z)));
        yerel.x = Mathf.Clamp(yerel.x, -sinirX, sinirX);
        yerel.z = Mathf.Clamp(yerel.z, -sinirZ, sinirZ);
        return t.TransformPoint(yerel + hedefKutusu.center);
    }

    // Zorluga gore can/hiz/hasar carpanlarini disaridan (GameManager, StageData'ya
    // gore) ayarlamak icin. Instantiate'den hemen sonra cagrilabilir: baseSpeed
    // Start()'ta okundugu icin, Start'tan once gelen carpanlar saklanip orada uygulanir.
    public void ZorlukAyarla(float canCarpani, float hizCarpani, float hasarCarpani)
    {
        if (!basladiMi)
        {
            bekleyenCan *= canCarpani;
            bekleyenHiz *= hizCarpani;
            bekleyenHasar *= hasarCarpani;
            return;
        }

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
        Oldu?.Invoke();
        gameManager.EnemyCounterUpdate();
        Destroy(gameObject, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Hedef") || olduMu) return;

        if (hedefteSaldirir)
        {
            if (!saldiriyor) SaldiriyaBasla(other.transform);
            return;
        }

        gameManager.AttackHealtBar(dusmanPower);
        Death();
    }

    void SaldiriyaBasla(Transform hedefNoktasi)
    {
        saldiriyor = true;
        saldiriHedefi = hedefNoktasi;
        Durdur(true);
        if (animator != null && !string.IsNullOrEmpty(saldiriBoolu)) animator.SetBool(saldiriBoolu, true);
    }

    // Saldiri animasyonunda yumruklar yere indigi karedeki Animation Event.
    public void SaldiriVurusu()
    {
        if (olduMu || !saldiriyor) return;
        gameManager.AttackHealtBar(dusmanPower);
        Vurdu?.Invoke();
    }

    void HedefeDon()
    {
        if (saldiriHedefi == null) return;
        Vector3 yon = saldiriHedefi.position - transform.position;
        yon.y = 0f;
        if (yon.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(yon), 120f * Time.deltaTime);
    }

    // Giris animasyonu, saldiri gibi durumlarda ajani yerinde tutmak icin.
    public void Durdur(bool dur)
    {
        if (dusman == null || !dusman.enabled || !dusman.isOnNavMesh) return;
        dusman.isStopped = dur;
        if (dur) dusman.velocity = Vector3.zero;
    }
}