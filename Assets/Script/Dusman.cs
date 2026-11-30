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
    [Tooltip("Normal zombinin vurus animasyonu icin Animator trigger'i (varsa Saldiri / Saldiri2 durumlari dogrudan oynatilir). Yoksa animasyonsuz vurur.")]
    public string vurusTetikleyici = "Vur";
    [Tooltip("Savunmaya varinca OLMEZ: oldurulene kadar vurus animasyonunu tekrarlayip her seferinde hasar verir. Vuruslar arasi ek bekleme (sn).")]
    public float vurusArasi = 0.25f;
    // hızlı vuruş (Zombi_Vurus) ve pençe (Zombie Attack) kliplerinin süresi
    const float VurusSuresi0 = 1.15f, VurusSuresi1 = 2.45f;
    // boss öfkelenince vuruş animasyonu bu kadar hızlı
    [System.NonSerialized] public float saldiriHizi = 1f;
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
    [Tooltip("0 degilse bu zombinin kendi vurus klibi var (Hulk yere vurusu): bir vurusun suresi (sn), iki vurus turunda da.")]
    public float ozelVurusSuresi = 0f;
    [Tooltip("Ozel klipte darbenin indigi an (sn).")]
    public float ozelVurusAni = 0f;
    SavunmaNoktasi savunma;
    bool hedefeGidiyor;
    bool vuruyor;
    bool tekVurusBekliyor;
    bool vurusAnimasyonuVar, aynaVar, vurusHiziVar;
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
    public GameObject Hedef => hedef;

    // herkes aynı koridordan gelmesin: her zombi kendi şeridinden (ZombiYolu), takılırsa sıradaki noktaya atlar
    readonly List<Vector3> serit = new List<Vector3>();
    int seritIndeksi;
    bool seritKuruldu;
    float takilmaBas = -1f;

    // sahnedeki zombiler (yankılar hedef ararken her atışta sahneyi taramasın)
    public static readonly List<Dusman> Hepsi = new List<Dusman>();

    // boss videosu sürerken boss dışındaki zombiler donar, video bitince kaldıkları yerden sürer (BossGirisi)
    public static bool DunyaDonuk { get; private set; }
    static Dusman donmayan;
    static float donmaBas, donmaToplam;
    // zombi saati: donukken ilerlemez, vuruş / takılma / sendeleme süreleri kaldığı yerden devam eder
    public static float Saat => Time.time - donmaToplam - (DunyaDonuk ? Time.time - donmaBas : 0f);

    public static void DunyayiDondur(bool dur, Dusman haric = null)
    {
        if (dur && DunyaDonuk) { donmayan = haric; return; }
        if (!dur && !DunyaDonuk) return;
        DunyaDonuk = dur;
        if (dur) { donmaBas = Time.time; donmayan = haric; }
        else { donmaToplam += Time.time - donmaBas; donmayan = null; }
        foreach (Dusman d in Hepsi.ToArray()) if (d != null) d.DonmaGuncelle();
    }

    bool donuk, donmaDurdu;
    float donmaAnimHizi = 1f;
    Vector3 donmaHizi;
    public bool Donuk => donuk;

    // donmaya girer / çıkar; true: bu zombi donuk
    bool DonmaGuncelle()
    {
        bool olmali = DunyaDonuk && this != donmayan && !olduMu;
        if (olmali == donuk) return donuk;
        donuk = olmali;
        bool ajan = dusman != null && dusman.enabled && dusman.isOnNavMesh;
        if (donuk)
        {
            if (animator != null) { donmaAnimHizi = animator.speed; animator.speed = 0f; }
            donmaDurdu = ajan && dusman.isStopped;
            donmaHizi = ajan ? dusman.velocity : Vector3.zero;
            if (ajan) { dusman.isStopped = true; dusman.velocity = Vector3.zero; }
        }
        else
        {
            if (animator != null) animator.speed = donmaAnimHizi;
            if (ajan)
            {
                dusman.isStopped = donmaDurdu;
                if (!donmaDurdu) dusman.velocity = donmaHizi;
            }
        }
        return donuk;
    }

    // donukken gelen hız değişikliği saklanır, çözülünce uygulanır
    void AnimHizi(float v)
    {
        if (donuk) donmaAnimHizi = v;
        else if (animator != null) animator.speed = v;
    }
    public void AnimHiziAyarla(float v) => AnimHizi(v);

    void Awake()
    {
        // Start'tan önce ölebiliyor (doğduğu karede bomba): bileşenler burada alınıyor
        dusman = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        characterController = GetComponent<CharacterController>();
        audioManager = GetComponent<AudioManager>();
    }

    public bool VuruyorMu => vuruyor;
    // vurduğu savunma noktası (bölge uyarısı sayıyor)
    public SavunmaNoktasi Savunma => savunma;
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
        // kol / bacak / kafa kopması (insansı iskelet, boss değil): derileri yara eklenmeden önce tanısın
        if (animator != null && animator.isHuman && GetComponent<BossZombi>() == null && GetComponent<Parcalanma>() == null)
            gameObject.AddComponent<Parcalanma>();
        // türe özel yetenek (polis yeleği, kadın gölgesi)
        ZombiOzellikleri.Uygula(this);
        // herkes aynı yürümesin: klip karışımı + ayna + gövde katmanı (21.11)
        ZombiYuruyus.Kur(this);
        // sesi uzakta söner, homurtular aynı ağızdan çıkmaz (27.11); boss haritanın her yerinden duyulsun
        if (GetComponent<BossZombi>() == null) SesOrtami.ZombiSesleri(this);

        // Start'tan önce öldüyse ajanı geri açma, ölüm klibinin hızını yürüyüş çarpanına çekme
        if (olduMu) return;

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
                // vuruş çeşidi: ayna (sol/sağ kol) ve tempo (VurusCesitKurulum)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == "Ayna") aynaVar = true;
                if (p.type == AnimatorControllerParameterType.Float && p.name == "VurusHizi") vurusHiziVar = true;
            }
        }

        YeniHizSec();
        // eşit öncelikte hepsi birbirini itiyordu; dev yol vermez
        dusman.avoidancePriority = bombaHasari > 0f ? 20 : Random.Range(35, 70);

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
    // hasar sayıları / can çubuğu ve parçalanma eşikleri
    public float MaxCan => maxHeal > 0f ? maxHeal : heal;
    // başın hemen üstü (kapsül başın çok üstüne çıkıyor: can çubuğu / öldürme yazısı oraya)
    Transform kafaKemigi;
    bool kafaArandi;
    public Vector3 KafaUstu
    {
        get
        {
            if (!kafaArandi)
            {
                kafaArandi = true;
                if (animator != null && animator.isHuman) kafaKemigi = animator.GetBoneTransform(HumanBodyBones.Head);
            }
            if (kafaKemigi != null) return kafaKemigi.position + Vector3.up * 0.3f * Mathf.Abs(transform.lossyScale.y);
            Bounds b = GovdeSiniri;
            return new Vector3(b.center.x, b.max.y, b.center.z);
        }
    }
    public float CanOrani => MaxCan > 0f ? Mathf.Clamp01(heal / MaxCan) : 0f;

    // sendeleme: yürüyüş kısa süre yavaşlıyor, animasyon hızı aynı kalıyor
    float sendelemeBitis = -1f, sendelemeHizi = 1f, yuruyusHizi;

    public void Sendele(float sure, float hizOrani)
    {
        if (olduMu || sure <= 0f) return;
        // bitince 0.25 sn bekle: üst üste vurarak kilitlenmesin
        if (sendelemeBitis < 0f && Saat - sonSendeleme < 0.25f) return;
        if (Saat >= sendelemeBitis) sendelemeHizi = 1f;
        sendelemeBitis = Mathf.Max(sendelemeBitis, Saat + sure);
        sendelemeHizi = Mathf.Min(sendelemeHizi, Mathf.Clamp(hizOrani, 0.1f, 1f));
    }
    float sonSendeleme = -10f;

    // el feneri kamaştırması (19.11): yüzüne ışık tutulan zombi başını çevirir, yavaşlar, o anki vuruşu iner; dev / boss etkilenmez
    float kamasmaBitis = -10f, kamasmaBagisik = -10f;
    public bool Kamasik => !olduMu && Saat < kamasmaBitis;
    public bool KamasabilirMi => basladiMi && !olduMu && !donuk && !zararGormezMi && bombaHasari <= 0f && Saat >= kamasmaBagisik;

    public bool Kamastir(float sure, float bagisiklik, Vector3 isik)
    {
        if (!KamasabilirMi || sure <= 0f) return false;
        kamasmaBitis = Saat + sure;
        kamasmaBagisik = Saat + sure + bagisiklik;
        Sendele(sure, 0.3f);
        // savuruşun ortasındaysa darbe jeneratöre inmez
        tekVurusBekliyor = false;
        if (Tepki != null)
        {
            Tepki.Vur(transform.position - isik, 7f, 0.05f, 26f, KafaUstu);
            Tepki.Dondur(0.15f, false);
        }
        return true;
    }

    // boss kükremesi (20.11): yakındaki zombi kısa süre kudurur, yürüyüşü (ve adımı) hızlanır; boss / dev etkilenmez
    float kudurmaBitis = -1f, kudurmaHizi = 1f;
    public bool Kudurmus => !olduMu && kudurmaBitis > 0f && Saat < kudurmaBitis;

    public bool Kudur(float sure, float carpan)
    {
        if (!basladiMi || olduMu || donuk || sure <= 0f || bombaHasari > 0f || GetComponent<BossZombi>() != null) return false;
        // jeneratöre vuran hızlanmıyor: kükreme kartındaki sayıya girmesin
        if (saldiriyor || vuruyor) return false;
        kudurmaBitis = Mathf.Max(kudurmaBitis, Saat + sure);
        kudurmaHizi = Mathf.Max(1f, carpan);
        return true;
    }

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
            AnimHizi(sabitAnimHizi > 0f ? sabitAnimHizi : hedefHiz / orijinalHiz);
        }
    }

    // 24.11 sersemlik (BossSersemleme: evre eşiğinde boss birkaç sn sersemler): yürümez, vuruşu hasar vermez, animasyon ağırlaşır;
    // bitince vuruyorsa vuruşa, yürüyorsa yürüyüşe döner. Zombi saatiyle (boss videosunda donarsa süre de durur)
    float sersemBitis = -1f;
    public bool Sersem => sersemBitis > 0f && Saat < sersemBitis;
    public float SersemKalan => Sersem ? sersemBitis - Saat : 0f;

    public void Sersemlet(float sure, float animHizi)
    {
        if (olduMu || sure <= 0f) return;
        sersemBitis = Saat + sure;
        Durdur(true);
        if (animator != null)
        {
            if (saldiriyor && !string.IsNullOrEmpty(saldiriBoolu)) animator.SetBool(saldiriBoolu, false);
            AnimHizi(animHizi);
        }
    }

    void SersemBitti()
    {
        sersemBitis = -1f;
        if (olduMu) return;
        if (saldiriyor)
        {
            if (animator != null) { AnimHizi(saldiriHizi); if (!string.IsNullOrEmpty(saldiriBoolu)) animator.SetBool(saldiriBoolu, true); }
            return;
        }
        Durdur(false);
        if (animator != null && orijinalHiz > 0.01f) AnimHizi(sabitAnimHizi > 0f ? sabitAnimHizi : yuruyusHizi / orijinalHiz);
    }

    void Update()
    {
        if (DonmaGuncelle()) return;
        if (olduMu) return;
        if (sersemBitis > 0f)
        {
            if (Saat < sersemBitis) { if (dusman != null && dusman.enabled && dusman.isOnNavMesh && !dusman.isStopped) Durdur(true); return; }
            SersemBitti();
        }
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
            bool suruyor = Saat < sendelemeBitis;
            dusman.speed = yuruyusHizi * (suruyor ? sendelemeHizi : 1f);
            if (!suruyor) { sendelemeBitis = -1f; sendelemeHizi = 1f; sonSendeleme = Saat; }
        }

        if (kudurmaBitis > 0f)
        {
            bool suruyor = Saat < kudurmaBitis;
            float taban = yuruyusHizi * (sendelemeBitis > 0f && Saat < sendelemeBitis ? sendelemeHizi : 1f);
            dusman.speed = taban * (suruyor ? kudurmaHizi : 1f);
            // vuruş donması (VurusTepkisi, hız 0) sürerken animasyonu ezme; kudurma da donma çözülünce biter
            bool vurusDonmasi = animator != null && animator.speed == 0f;
            // adım da hızlansın (kaymasın); sabit animasyon hızı olan koşucuda dokunma
            // sendeleme adıma girmez: kudurma sendelerken bitince animasyon yavaş kalıyordu
            if (animator != null && orijinalHiz > 0.01f && sabitAnimHizi <= 0f && !vurusDonmasi)
                AnimHizi(yuruyusHizi * (suruyor ? kudurmaHizi : 1f) / orijinalHiz);
            if (!suruyor && !vurusDonmasi) { kudurmaBitis = -1f; kudurmaHizi = 1f; }
        }

        if (Saat < sonrakiHedefGuncelleme) return;

        sonrakiHedefGuncelleme = Saat + hedefGuncellemeAraligi;

        if (!dusman.isOnNavMesh)
        {
            // yakında ağ yoksa daha uzağa bak: ağsız kalan zombi dalgayı bitirmiyordu
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas)
                || NavMesh.SamplePosition(transform.position, out hit, 25f, NavMesh.AllAreas))
            {
                dusman.Warp(hit.position);
            }
            else
            {
                return;
            }
        }

        Vector3 varis = hedefeGidiyor && savunma != null ? savunma.YuzeyNoktasi(transform.position) : VarisNoktasi();
        if (!hedefeGidiyor)
        {
            if (!seritKuruldu)
            {
                seritKuruldu = true;
                ZombiYolu.Kur(transform.position, varis, SeritKaymasi(), serit);
            }
            if (seritIndeksi < serit.Count)
            {
                Vector3 fark = serit[seritIndeksi] - transform.position;
                fark.y = 0f;
                bool duruyor = dusman.velocity.sqrMagnitude < 0.04f && !dusman.isStopped;
                if (duruyor && takilmaBas < 0f) takilmaBas = Saat;
                if (!duruyor) takilmaBas = -1f;
                // vardı ya da 1.5 sn takıldı: sıradaki
                if (fark.sqrMagnitude < 2.2f * 2.2f || (takilmaBas >= 0f && Saat - takilmaBas > 1.5f)) { seritIndeksi++; takilmaBas = -1f; }
                else varis = serit[seritIndeksi];
            }
        }
        // 25.11: hedef yerinde duruyorsa yol yeniden istenmez (40 zombi x 0.3 sn = saniyede ~130 yol hesabı, Şehir'de 76-117 m yollar)
        if ((varis - sonVaris).sqrMagnitude > 0.25f || (!dusman.hasPath && !dusman.pathPending) || dusman.isPathStale)
        {
            dusman.SetDestination(varis);
            sonVaris = varis;
        }
        if (!hedefeGidiyor) TakilmaKurtar();
    }

    Vector3 sonVaris = new Vector3(float.MaxValue, 0f, 0f);

    // son yol parçasında yerinde sayan zombi (yol kısmi / varil geçidi kapattı): önce başka varış noktası, sonra hedefin yanına ışınla
    float ilerlemeZamani = -1f;
    Vector3 ilerlemeKonumu;
    int kurtarma;

    void TakilmaKurtar()
    {
        bool bekliyor = zararGormezMi || dusman.isStopped || sendelemeBitis > Saat;
        if (ilerlemeZamani < 0f || bekliyor || (transform.position - ilerlemeKonumu).sqrMagnitude > 0.8f * 0.8f)
        {
            if (!bekliyor && ilerlemeZamani >= 0f && (transform.position - ilerlemeKonumu).sqrMagnitude > 0.8f * 0.8f) kurtarma = 0;
            ilerlemeZamani = Saat;
            ilerlemeKonumu = transform.position;
            return;
        }
        float gecen = Saat - ilerlemeZamani;
        if (kurtarma == 0 && gecen > 5f)
        {
            kurtarma = 1;
            Vector2 daire = Random.insideUnitCircle * Mathf.Max(0.5f, hedefRastgeleYaricap * 3f);
            hedefOfset = new Vector3(daire.x, 0f, daire.y);
            seritIndeksi = serit.Count;
            dusman.ResetPath();
        }
        else if (kurtarma == 1 && gecen > 12f)
        {
            kurtarma = 2;
            if (NavMesh.SamplePosition(VarisNoktasi(), out NavMeshHit yakin, 3f, NavMesh.AllAreas)) dusman.Warp(yakin.position);
            ilerlemeZamani = Saat;
            ilerlemeKonumu = transform.position;
        }
    }

    // şeridin yola dik kayması: beşte biri dümdüz gelir, dev az sapar
    float SeritKaymasi()
    {
        if (Random.value < 0.2f) return 0f;
        float en = bombaHasari > 0f ? 1.2f : 3.5f;
        return Random.Range(-en, en);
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

    // silah / balta hasarı türe özel süzgeçten geçer (polis yeleği); bomba, ateş ve yankı doğrudan
    IHasarSuzgeci[] suzgecler;
    public float HasarSuz(float hasar, Transform kemik, bool kafa, Vector3 nokta, bool yakinDovus)
    {
        if (suzgecler == null) suzgecler = GetComponents<IHasarSuzgeci>();
        foreach (var s in suzgecler) hasar = s.Suz(hasar, kemik, kafa, nokta, yakinDovus);
        return hasar;
    }

    // süzgeçlerden geçince kalacak hasar, yan etkisiz (son mermi kamerası öldürücü atışı önceden bilir)
    public float HasarTahmini(float hasar, Transform kemik, bool kafa)
    {
        if (suzgecler == null) suzgecler = GetComponents<IHasarSuzgeci>();
        foreach (var s in suzgecler) hasar = s.Tahmin(hasar, kemik, kafa);
        return hasar;
    }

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
        // son mermi uçarken hedef korunuyor: bomba / varil doğrudan öldürmesin (ölümü mermi isabetine ertelendi)
        if (zararGormezMi && SonVurusKamerasi.Suruyor) return;
        olduMu = true;
        // donukken ölen (yanma, varil) ölümünü oynasın
        donuk = false;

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
        if (gameManager != null) gameManager.EnemyCounterUpdate(oldurme, this);
        // son mermi kamerası ölümü ağır çekimde izliyor: ceset ZAFER yazısının altında silinmesin, kamera bitince silinir
        if (SonVurusKamerasi.Suruyor && gameObject.activeInHierarchy) StartCoroutine(KameraBitinceSil());
        else Destroy(gameObject, 4f);
    }

    IEnumerator KameraBitinceSil()
    {
        while (SonVurusKamerasi.Suruyor) yield return null;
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

    // savunmaya varınca vurmaya başla; öldürülene kadar vurmaya devam eder (04.11 akşam: eskiden bir vurup ölüyordu)
    IEnumerator Hedefte()
    {
        // süreler zombi saatiyle: boss videosunda donunca kaldığı yerden
        float bitis = Saat + azamiYaklasmaSuresi;
        takilmaSuresi = 0f;
        // 25.11: sersemken yaklaşma süresi işlemez (duran boss takıldı sayılıp jeneratörün önünde vurmaya başlıyordu)
        while (!olduMu && (Saat < bitis || Sersem) && !VurusMesafesinde()) yield return null;
        hedefeGidiyor = false;
        if (olduMu) yield break;

        if (hedefteSaldirir)
        {
            SaldiriyaBasla();
            yield break;
        }

        vuruyor = true;
        Durdur(true);
        // birlikte varanlar aynı anda savurmasın
        float ilkBekleme = Saat + Random.Range(0f, 0.45f);
        while (!olduMu && Saat < ilkBekleme) yield return null;
        while (!olduMu)
        {
            // çığlık atarken (dokunulmaz), donukken ve gözü kamaşmışken vuruş başlamasın
            while (!olduMu && (zararGormezMi || donuk || Sersem || Saat < kamasmaBitis)) yield return null;
            if (olduMu) yield break;
            // her turda vuruş türü yeniden: hep aynı savurmasın; ayna ve tempo da her vuruşta değişir
            int tur = vurusTuru >= 0 ? (Random.value < ikinciVurusOrani ? 1 : 0) : -1;
            float carpan = vurusHiziVar ? Random.Range(0.85f, 1.2f) : 1f;
            if (animator != null)
            {
                AnimHizi(saldiriHizi);
                if (vurusAnimasyonuVar)
                {
                    if (tur >= 0) animator.SetInteger("VurusTuru", tur);
                    if (aynaVar) animator.SetBool("Ayna", Random.value < 0.5f);
                    if (vurusHiziVar) animator.SetFloat("VurusHizi", carpan);
                    // trigger yerine durumu doğrudan başlat: aynı durumdayken de yeniden oynar
                    animator.CrossFadeInFixedTime(tur == 1 ? "Saldiri2" : "Saldiri", 0.12f, 0, 0f);
                }
            }
            tekVurusBekliyor = true;
            float bas = Saat;
            float ani = ozelVurusAni > 0f ? ozelVurusAni : tur == 1 ? ikinciVurusAni : vurusAni;
            float yedek = bas + ani / (saldiriHizi * carpan) + 0.3f;
            while (tekVurusBekliyor && !olduMu && Saat < yedek) yield return null;
            if (tekVurusBekliyor && !olduMu) Vurus();
            float klip = ozelVurusSuresi > 0f ? ozelVurusSuresi : tur == 1 ? VurusSuresi1 : VurusSuresi0;
            float sure = klip / (saldiriHizi * carpan) + vurusArasi + Random.Range(0f, 0.35f);
            while (!olduMu && Saat < bas + sure) yield return null;
        }
    }

    bool VurusMesafesinde()
    {
        if (savunma == null) return true;
        Vector3 yuzey = savunma.YuzeyNoktasi(transform.position);
        yuzey.y = transform.position.y;
        float yaricap = dusman != null ? dusman.radius * Mathf.Abs(transform.lossyScale.x) : 0.4f;
        float sinir = yaricap + vurusMesafesi;
        if ((yuzey - transform.position).sqrMagnitude <= sinir * sinir) return true;
        if (donuk || Sersem) return false;

        bool duruyor = dusman == null || !dusman.enabled || dusman.velocity.sqrMagnitude < 0.04f;
        takilmaSuresi = duruyor ? takilmaSuresi + Time.deltaTime : 0f;
        return takilmaSuresi > 0.6f;
    }

    void Vurus()
    {
        tekVurusBekliyor = false;
        gameManager.AttackHealtBar(dusmanPower, savunma);
        if (savunma != null) savunma.Vuruldu(VurusNoktasi(), gameObject);
        Vurdu?.Invoke();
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
            AnimHizi(saldiriHizi);
            if (!string.IsNullOrEmpty(saldiriBoolu)) animator.SetBool(saldiriBoolu, true);
        }
    }

    // boss öfkesi: vuruş animasyonu hızlanır
    public void SaldiriHiziAyarla(float hiz)
    {
        saldiriHizi = Mathf.Max(0.1f, hiz);
        if ((saldiriyor || vuruyor) && animator != null && !olduMu) AnimHizi(saldiriHizi);
    }

    // vuruş animasyonundaki event
    public void SaldiriVurusu()
    {
        // sersemken havaya savrulan yumruk jeneratöre işlemez
        if (olduMu || Sersem) return;
        if (tekVurusBekliyor)
        {
            Vurus();
            return;
        }
        if (!saldiriyor) return;
        gameManager.AttackHealtBar(dusmanPower, savunma);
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
        // donukken istenen durum saklanır, çözülünce uygulanır
        if (donuk) { donmaDurdu = dur; if (dur) donmaHizi = Vector3.zero; return; }
        dusman.isStopped = dur;
        if (dur) dusman.velocity = Vector3.zero;
    }
}