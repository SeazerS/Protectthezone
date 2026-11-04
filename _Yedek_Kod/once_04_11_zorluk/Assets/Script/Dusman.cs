using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// zombi: hedefe yürü, varınca savunmaya vur
public class Dusman : MonoBehaviour
{
    Animator animator;
    NavMeshAgent dusman;
    GameObject hedef;
    GameManager gameManager;
    AudioManager audioManager;
    CharacterController characterController;

    public float heal = 100;
    float maxHeal;
    public float dusmanPower = 0.1f;

    public event System.Action<float, float> CanDegisti;
    public event System.Action Oldu;

    [Tooltip("0 = el bombasi tek seferde oldurur. 0'dan buyukse bomba bu kadar hasar verir (boss icin).")]
    public float bombaHasari = 0f;

    [Header("Hedefte Saldiri (boss)")]
    [Tooltip("Kapali: savunma noktasina ulasinca bir kez hasar verip olur (normal zombi). " +
             "Acik: orada durup saldiri animasyonuyla tekrar tekrar vurur.")]
    public bool hedefteSaldirir = false;
    [Tooltip("Animator'daki saldiri bool parametresi.")]
    public string saldiriBoolu = "Saldiri";
    public event System.Action Vurdu;
    bool saldiriyor;
    Transform saldiriHedefi;
    public bool SaldiriyorMu => saldiriyor;

    [Header("Savunma Noktasina Vurus")]
    [Tooltip("Normal zombinin tek vurus animasyonu icin Animator trigger'i. Animator'da yoksa animasyonsuz vurur.")]
    public string vurusTetikleyici = "Vur";
    [Tooltip("Savunma noktasinin govdesine (SavunmaNoktasi.govde) bu kadar yaklasinca vurur - metre, ajan yaricapina ek.")]
    public float vurusMesafesi = 0.45f;
    [Tooltip("Tetikleyiciye girdikten sonra govdeye en fazla bu kadar sure yaklasmaya calisir, sonra oldugu yerden vurur (saniye).")]
    public float azamiYaklasmaSuresi = 3f;
    [Tooltip("Vurus animasyonu baslayinca darbenin indigi an (saniye). Klipteki SaldiriVurusu eventi gelmezse bu sureyle vurulur.")]
    public float vurusAni = 0.6f;
    [Tooltip("Ikinci vurus animasyonunda (pence: savurup one atilir) darbenin indigi an (saniye).")]
    public float ikinciVurusAni = 0.85f;
    [Tooltip("Animator'da VurusTuru varsa zombilerin bu kadari ikinci vurusla (pence) vurur.")]
    [Range(0f, 1f)] public float ikinciVurusOrani = 0.5f;
    SavunmaNoktasi savunma;
    bool hedefeGidiyor;
    bool vuruyor;
    bool tekVurusBekliyor;
    bool vurusAnimasyonuVar;
    // 0 = iki elle önden vuruş, 1 = pençe (Animator'da VurusTuru parametresi varsa)
    int vurusTuru = -1;
    float takilmaSuresi;

    [Header("Hareket")]
    [Tooltip("Zombinin hizi bu iki carpan arasinda rastgele secilir (1 = mevcut ortalama hiz). Animasyonun dogal kalmasi icin 0.8-1.2 gibi dar bir aralikta tutmak iyi olur.")]
    public float minHizCarpani = 0.85f;
    public float maxHizCarpani = 1.15f;
    public float hedefRastgeleYaricap = 0.35f;
    [Tooltip("Varis noktasi hedefin tetikleyici kutusunun kenarlarindan en az bu kadar icerde kalir (metre).")]
    public float kutuKenarPayi = 0.25f;

    float baseSpeed;
    float orijinalHiz;

    Vector3 hedefOfset;
    BoxCollider hedefKutusu;

    // sahnedeki zombiler (yankılar hedef ararken her atışta sahneyi taramasın)
    public static readonly List<Dusman> Hepsi = new List<Dusman>();

    void Awake()
    {
        // Start'tan önce ölebiliyor (doğduğu karede bomba): bileşenler burada alınıyor
        dusman = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        characterController = GetComponent<CharacterController>();
        audioManager = GetComponent<AudioManager>();
    }

    public bool VuruyorMu => vuruyor;
    // >0: ApplyHiz animator hızını buna sabitler (çığlıkçının kendi koşu klibi var)
    [System.NonSerialized] public float sabitAnimHizi;

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    public float hedefGuncellemeAraligi = 0.3f;
    float sonrakiHedefGuncelleme;

    void Start()
    {
        gameManager = GameManager.Instance != null
            ? GameManager.Instance
            : GameObject.FindWithTag("Yonetici").GetComponent<GameManager>();
        if (GetComponent<ZeminOturtma>() == null) gameObject.AddComponent<ZeminOturtma>();
        Tepki = GetComponent<VurusTepkisi>();
        if (Tepki == null) Tepki = gameObject.AddComponent<VurusTepkisi>();

        dusman.enabled = true;

        baseSpeed = dusman.speed;
        if (baseSpeed <= 0.01f)
        {
            baseSpeed = 3.5f;
        }
        orijinalHiz = baseSpeed;
        maxHeal = heal;

        if (animator != null && !string.IsNullOrEmpty(vurusTetikleyici))
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Trigger && p.name == vurusTetikleyici) vurusAnimasyonuVar = true;
                // hepsi aynı vurmasın: zombi başına iki vuruştan biri
                if (p.type == AnimatorControllerParameterType.Int && p.name == "VurusTuru") vurusTuru = Random.value < ikinciVurusOrani ? 1 : 0;
            }
        }

        YeniHizSec();

        Vector2 daire = Random.insideUnitCircle * hedefRastgeleYaricap;
        hedefOfset = new Vector3(daire.x, 0f, daire.y);

        basladiMi = true;
        if (bekleyenCan != 1f || bekleyenHiz != 1f || bekleyenHasar != 1f)
        {
            ZorlukAyarla(bekleyenCan, bekleyenHiz, bekleyenHasar);
        }
    }

    bool olduMu;
    public bool OlduMu => olduMu;
    public VurusTepkisi Tepki { get; private set; }

    // sendeleme: yürüyüş kısa süre yavaşlıyor, animasyon hızı aynı kalıyor
    float sendelemeBitis = -1f, sendelemeHizi = 1f, yuruyusHizi;

    public void Sendele(float sure, float hizOrani)
    {
        if (olduMu || sure <= 0f) return;
        // bitince 0.25 sn bekle: üst üste vurarak kilitlenmesin
        if (sendelemeBitis < 0f && Time.time - sonSendeleme < 0.25f) return;
        if (Time.time >= sendelemeBitis) sendelemeHizi = 1f;
        sendelemeBitis = Mathf.Max(sendelemeBitis, Time.time + sure);
        sendelemeHizi = Mathf.Min(sendelemeHizi, Mathf.Clamp(hizOrani, 0.1f, 1f));
    }
    float sonSendeleme = -10f;

    // dürbün sürtünmesi gövdeyi buradan alıyor
    public Bounds GovdeSiniri => characterController != null && characterController.enabled
        ? characterController.bounds
        : new Bounds(transform.position + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));

    bool basladiMi;
    float bekleyenCan = 1f, bekleyenHiz = 1f, bekleyenHasar = 1f;

    void YeniHizSec()
    {
        ApplyHiz(baseSpeed * Random.Range(minHizCarpani, maxHizCarpani));
    }

    void ApplyHiz(float hedefHiz)
    {
        hedefHiz = Mathf.Max(0.1f, hedefHiz);
        yuruyusHizi = hedefHiz;
        dusman.speed = hedefHiz;

        if (animator != null && orijinalHiz > 0.01f)
        {
            animator.speed = sabitAnimHizi > 0f ? sabitAnimHizi : hedefHiz / orijinalHiz;
        }
    }

    void Update()
    {
        if (olduMu) return;
        if (hedef == null) return;

        if (saldiriyor || vuruyor)
        {
            HedefeDon();
            return;
        }

        // bazen hız 0'a düşüp zombi olduğu yerde kalıyordu
        if (dusman.speed < 0.1f)
        {
            YeniHizSec();
        }

        if (sendelemeBitis > 0f)
        {
            bool suruyor = Time.time < sendelemeBitis;
            dusman.speed = yuruyusHizi * (suruyor ? sendelemeHizi : 1f);
            if (!suruyor) { sendelemeBitis = -1f; sendelemeHizi = 1f; sonSendeleme = Time.time; }
        }

        if (Time.time < sonrakiHedefGuncelleme) return;

        sonrakiHedefGuncelleme = Time.time + hedefGuncellemeAraligi;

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

        dusman.SetDestination(hedefeGidiyor && savunma != null ? savunma.YuzeyNoktasi(transform.position) : VarisNoktasi());
    }

    public void DusmanBelirtec(GameObject obj)
    {
        hedef = obj;
        hedefKutusu = obj != null ? obj.GetComponent<BoxCollider>() : null;
    }

    // hedefi tetikleyici kutunun içine kırp, yoksa önünde takılıp kalıyor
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

    // dalganın can / hız / hasar çarpanları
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

    public void DisaridanHizUygula(float carpan)
    {
        ApplyHiz(baseSpeed * carpan);
    }

    // oldurme false: savunmaya vurup kendini bitiren zombi (öldürülen sayısına girmez)
    public void Death(bool oldurme = true)
    {
        if (olduMu) return;
        olduMu = true;

        // yürüyüş hızı çarpanıyla (paraziter 2-3 kat) ölüm hızlı oynamasın
        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetTrigger("Death");
        }
        if (characterController != null) characterController.enabled = false;
        if (dusman != null) dusman.enabled = false;
        // ceset 4 sn homurdanmasın
        foreach (AudioSource ses in GetComponents<AudioSource>())
        {
            if (!ses.loop) continue;
            ses.loop = false;
            ses.Stop();
        }
        if (audioManager != null) audioManager.PlayDeath();
        Oldu?.Invoke();
        if (gameManager == null) gameManager = GameManager.Instance;
        if (gameManager != null) gameManager.EnemyCounterUpdate(oldurme);
        Destroy(gameObject, 4f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Hedef") || olduMu || hedefeGidiyor || vuruyor || saldiriyor) return;

        hedefeGidiyor = true;
        saldiriHedefi = other.transform;
        savunma = other.GetComponentInParent<SavunmaNoktasi>();
        sonrakiHedefGuncelleme = 0f;
        StartCoroutine(Hedefte());
    }

    // savunmaya varınca vurmaya başla
    IEnumerator Hedefte()
    {
        float bitis = Time.time + azamiYaklasmaSuresi;
        takilmaSuresi = 0f;
        while (!olduMu && Time.time < bitis && !VurusMesafesinde()) yield return null;
        hedefeGidiyor = false;
        if (olduMu) yield break;

        if (hedefteSaldirir)
        {
            SaldiriyaBasla();
            yield break;
        }

        vuruyor = true;
        Durdur(true);
        if (animator != null)
        {
            animator.speed = 1f;
            if (vurusTuru >= 0) animator.SetInteger("VurusTuru", vurusTuru);
            if (vurusAnimasyonuVar) animator.SetTrigger(vurusTetikleyici);
        }
        tekVurusBekliyor = true;
        float yedek = Time.time + (vurusTuru == 1 ? ikinciVurusAni : vurusAni) + 0.3f;
        while (tekVurusBekliyor && !olduMu && Time.time < yedek) yield return null;
        if (tekVurusBekliyor && !olduMu) TekVurus();
    }

    bool VurusMesafesinde()
    {
        if (savunma == null) return true;
        Vector3 yuzey = savunma.YuzeyNoktasi(transform.position);
        yuzey.y = transform.position.y;
        float yaricap = dusman != null ? dusman.radius * Mathf.Abs(transform.lossyScale.x) : 0.4f;
        float sinir = yaricap + vurusMesafesi;
        if ((yuzey - transform.position).sqrMagnitude <= sinir * sinir) return true;

        bool duruyor = dusman == null || !dusman.enabled || dusman.velocity.sqrMagnitude < 0.04f;
        takilmaSuresi = duruyor ? takilmaSuresi + Time.deltaTime : 0f;
        return takilmaSuresi > 0.6f;
    }

    void TekVurus()
    {
        tekVurusBekliyor = false;
        gameManager.AttackHealtBar(dusmanPower);
        if (savunma != null) savunma.Vuruldu(VurusNoktasi(), gameObject);
        Death(false);
    }

    Vector3 VurusNoktasi()
    {
        Vector3 omuz = transform.position + Vector3.up * 1.1f * Mathf.Abs(transform.lossyScale.y);
        return savunma != null ? savunma.YuzeyNoktasi(omuz + transform.forward * 0.5f) : omuz + transform.forward * 0.6f;
    }

    void SaldiriyaBasla()
    {
        saldiriyor = true;
        Durdur(true);
        if (animator != null)
        {
            animator.speed = 1f;
            if (!string.IsNullOrEmpty(saldiriBoolu)) animator.SetBool(saldiriBoolu, true);
        }
    }

    // vuruş animasyonundaki event
    public void SaldiriVurusu()
    {
        if (olduMu) return;
        if (tekVurusBekliyor)
        {
            TekVurus();
            return;
        }
        if (!saldiriyor) return;
        gameManager.AttackHealtBar(dusmanPower);
        if (savunma != null) savunma.Vuruldu(VurusNoktasi(), gameObject);
        Vurdu?.Invoke();
    }

    void HedefeDon()
    {
        if (saldiriHedefi == null) return;
        Vector3 hedefKonum = savunma != null ? savunma.YuzeyNoktasi(transform.position) : saldiriHedefi.position;
        Vector3 yon = hedefKonum - transform.position;
        yon.y = 0f;
        if (yon.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(yon), (vuruyor ? 360f : 120f) * Time.deltaTime);
    }

    public void Durdur(bool dur)
    {
        if (dusman == null || !dusman.enabled || !dusman.isOnNavMesh) return;
        dusman.isStopped = dur;
        if (dur) dusman.velocity = Vector3.zero;
    }
}