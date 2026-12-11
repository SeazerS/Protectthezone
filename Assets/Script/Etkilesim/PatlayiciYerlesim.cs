using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// 24.11 (kullanıcı: "karantina bölgesindeki patlayıcıları biraz daha oyun içine dahil et, işe yarar yerlerde olsunlar"): Karantina'daki varil /
// tüplerin dördü jeneratörlerin dibinde, dördü 90-140 m ötede (doğma noktası, avlu) duruyordu. Bütün zombi yolları kavşaktan sonra caddenin doğu
// yarısında tek şeride iniyor (Arac_24_11_patlayici ölçümü): patlayıcılar bu şeridin kenarına, oyuncunun 10-60 m önüne dizilir; iki yerde varil
// ile tüp yan yana (zincirleme patlar), üsteki iki tüp son çare olarak kalır. Sahne dosyası değişmez, oyun başında taşınır (eksik tür şablondan
// kopyalanır). Dalga geçişinde patlamış olanların yerine yenisi konur (ateşi sönünce), alt şeritte "İKMAL" yazar. Yanında 3+ zombi biriken
// patlayıcı işaretinde "FIRSAT" görünür (VarilIsaretleri), ilk oyunlarda bir kez ipucu. GameManager.Start kurar
public class PatlayiciYerlesim : MonoBehaviour
{
    struct Yer
    {
        public string ad; public bool tup; public Vector2 xz;
        public Yer(string ad, bool tup, float x, float z) { this.ad = ad; this.tup = tup; xz = new Vector2(x, z); }
    }

    // şerit: barikat önünde x ~2, z -18'de ~4, z -8'de ~5, kavşağa doğru ~6. Önce üs (yerindeki tüpleri alsın)
    static readonly Yer[] Karantina =
    {
        new Yer("us_sol_tup", true, -3.5f, -50.2f),
        new Yer("us_sag_tup", true, 3.5f, -50.2f),
        new Yer("sol_yakin", false, -4.4f, -43.0f),
        new Yer("barikat_onu", false, 0.2f, -35.0f),
        new Yer("zincir1_varil", false, 4.6f, -27.0f),
        new Yer("zincir1_tup", true, 1.6f, -25.4f),
        new Yer("orta", false, 1.4f, -19.0f),
        // şerit doğu kaldırımına yaslanıyor (x ~4.6); z -8'de park etmiş araba var: çift arabanın güneyinde, şeridin batısında
        new Yer("zincir2_varil", false, 2.6f, -11.6f),
        new Yer("zincir2_tup", true, 3.2f, -14.6f),
        new Yer("kavsak_yolu", false, 7.2f, 6.0f),
    };

    class Nokta { public Yer yer; public Vector3 konum; public float yaw; public PatlayanVaril v; public bool kopya; }

    public static PatlayiciYerlesim Instance { get; private set; }
    readonly List<Nokta> noktalar = new List<Nokta>();
    readonly Dictionary<PatlayanVaril, int> yakinZombi = new Dictionary<PatlayanVaril, int>();
    GameObject sablonVaril, sablonTup;
    float sonTarama, ikmalBitis = -1f, sonIkmalDenemesi;
    int ikmalSayisi;
    bool ipucuVerildi, firsatIpucu;

    // test
    public int NoktaSayisi => noktalar.Count;
    public int ToplamYenilenen { get; private set; }
    public string Ozet { get; private set; } = "";
    public IEnumerable<(string ad, Vector3 konum, PatlayanVaril v)> Noktalar { get { foreach (var n in noktalar) yield return (n.yer.ad, n.konum, n.v); } }

    public static void Kur(GameManager gm)
    {
        if (Instance != null || gm == null || SceneManager.GetActiveScene().name != "KarantinaSokagi") return;
        gm.gameObject.AddComponent<PatlayiciYerlesim>();
    }

    // varil işareti: yanında kaç zombi var (FIRSAT)
    public static int YakinZombi(PatlayanVaril v) => Instance != null && v != null && Instance.yakinZombi.TryGetValue(v, out int n) ? n : 0;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; GameManager.DalgaYuklendi -= DalgaYuklendi; }

    void Start()
    {
        Yerlestir();
        GameManager.DalgaYuklendi += DalgaYuklendi;
    }

    void Yerlestir()
    {
        var varil = new List<PatlayanVaril>();
        var tup = new List<PatlayanVaril>();
        foreach (var v in PatlayanVaril.Hepsi) if (v != null && !v.Patladi && !v.Yaniyor) (v.tup ? tup : varil).Add(v);
        // dalga arasında yenisi için şablon: pasif kökün altında kopya (Awake / OnEnable çalışmaz, listeye girmez)
        var kok = new GameObject("PatlayiciSablon");
        kok.SetActive(false);
        kok.transform.SetParent(transform, false);
        if (varil.Count > 0) sablonVaril = Instantiate(varil[0].gameObject, kok.transform);
        if (tup.Count > 0) sablonTup = Instantiate(tup[0].gameObject, kok.transform);
        int tasinan = 0, kopyalanan = 0;
        var sb = new System.Text.StringBuilder();
        foreach (var y in Karantina)
        {
            var liste = y.tup ? tup : varil;
            Vector3 hedef = new Vector3(y.xz.x, 0f, y.xz.y);
            PatlayanVaril sec = null;
            float enYakin = float.MaxValue;
            foreach (var v in liste)
            {
                float d = (new Vector2(v.transform.position.x, v.transform.position.z) - y.xz).sqrMagnitude;
                if (d < enYakin) { enYakin = d; sec = v; }
            }
            bool kopya = false;
            if (sec != null) liste.Remove(sec);
            else { sec = Kopyala(y.tup); kopya = true; }
            if (sec == null) continue;
            var n = new Nokta { yer = y, v = sec, kopya = kopya, yaw = Random.Range(0f, 360f) };
            n.konum = BosYer(y.xz, sec);
            Koy(n, sec);
            noktalar.Add(n);
            if (kopya) kopyalanan++; else tasinan++;
            sb.Append(y.ad).Append(kopya ? "(kopya) " : " ").Append(n.konum.ToString("F1")).Append("; ");
        }
        Physics.SyncTransforms();
        Ozet = $"{noktalar.Count} nokta: {tasinan} taşındı, {kopyalanan} kopya; kalan varil {varil.Count} tüp {tup.Count} | {sb}";
    }

    PatlayanVaril Kopyala(bool tup)
    {
        var s = tup ? sablonTup : sablonVaril;
        if (s == null) s = tup ? sablonVaril : sablonTup;
        if (s == null) return null;
        var go = Instantiate(s);
        go.name = (tup ? "propane_tank" : "Barrel_01") + "_Ikmal";
        go.SetActive(true);
        return go.GetComponent<PatlayanVaril>();
    }

    // zemine oturt, dik, rastgele yönde; fizik hızları sıfır
    static void Koy(Nokta n, PatlayanVaril v)
    {
        var t = v.transform;
        t.rotation = Quaternion.Euler(0f, n.yaw, 0f);
        Bounds b = v.Sinir();
        float taban = t.position.y - b.min.y;
        t.position = n.konum + Vector3.up * (taban + 0.01f);
        // yerinde dursun: zombi / mermi itip yoldan çıkarmasın (kaldırım kenarındaki dinamik varil sokağa düşüyordu)
        var rb = v.GetComponent<Rigidbody>();
        if (rb != null) { if (!rb.isKinematic) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } rb.isKinematic = true; rb.position = t.position; rb.rotation = t.rotation; }
    }

    // sokak zemini (kaldırım 0.15 - 0.17 yukarıda): önce sokakta aranır, olmazsa kaldırım
    const float SokakY = 0.08f;

    // istenen yere en yakın boş zemin: başka eşyaya / kaldırım kenarına / binaya girmesin, yürünebilir olsun (2.4 m'ye kadar arar)
    static Vector3 BosYer(Vector2 xz, PatlayanVaril v)
    {
        for (int gecis = 0; gecis < 2; gecis++)
        {
            Vector3 p = BosYerAra(xz, v, gecis == 0, out bool bulundu);
            if (bulundu) return p;
        }
        return BosYerAra(xz, v, false, out _);
    }

    static Vector3 BosYerAra(Vector2 xz, PatlayanVaril v, bool sadeceSokak, out bool bulundu)
    {
        bulundu = false;
        Bounds b = v.Sinir();
        Vector3 yarim = new Vector3(Mathf.Max(b.extents.x, b.extents.z) + 0.06f, b.extents.y, Mathf.Max(b.extents.x, b.extents.z) + 0.06f);
        Vector3 ilk = Vector3.zero; bool ilkVar = false;
        for (float r = 0f; r <= 2.41f; r += 0.4f)
        {
            int adim = r < 0.01f ? 1 : Mathf.Max(8, Mathf.RoundToInt(r * 10f));
            for (int k = 0; k < adim; k++)
            {
                float a = k * Mathf.PI * 2f / adim;
                float x = xz.x + Mathf.Cos(a) * r, z = xz.y + Mathf.Sin(a) * r;
                if (!Physics.Raycast(new Vector3(x, 4f, z), Vector3.down, out RaycastHit h, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider.GetComponentInParent<PatlayanVaril>() != null) continue;
                Vector3 p = h.point;
                if (!ilkVar) { ilk = p; ilkVar = true; }
                if (sadeceSokak && p.y > SokakY) continue;
                if (!NavMesh.SamplePosition(p, out NavMeshHit nh, 0.7f, NavMesh.AllAreas)) continue;
                bool dolu = false;
                foreach (var c in Physics.OverlapBox(p + Vector3.up * (yarim.y + 0.07f), yarim, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (c.transform.IsChildOf(v.transform)) continue;
                    dolu = true; break;
                }
                if (!dolu) { bulundu = true; return p; }
            }
        }
        return ilkVar ? ilk : new Vector3(xz.x, 0f, xz.y);
    }

    // ---------------------------------------------------------------- dalga arası ikmal
    void DalgaYuklendi(int index, bool dalgaGecisi)
    {
        if (index <= 0) return;
        ikmalBitis = Time.time + 25f;
        ikmalSayisi = 0;
        Ikmal(true);
    }

    // patlamış (ve ateşi sönüp yok olmuş) noktalara yenisi; dibinde zombi / eşya varsa sonra denenir
    void Ikmal(bool ilk)
    {
        int bu = 0;
        foreach (var n in noktalar)
        {
            if (n.v != null) continue;
            Vector3 merkez = n.konum + Vector3.up * 0.5f;
            bool dolu = false;
            foreach (var c in Physics.OverlapSphere(merkez, 0.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (c.attachedRigidbody != null || c.GetComponentInParent<Dusman>() != null || c is CharacterController) { dolu = true; break; }
            if (dolu) continue;
            var v = Kopyala(n.yer.tup);
            if (v == null) continue;
            n.v = v; n.kopya = true;
            Koy(n, v);
            bu++;
        }
        if (bu > 0) Physics.SyncTransforms();
        ikmalSayisi += bu;
        ToplamYenilenen += bu;
        if (bu > 0) GeriBildirimHUD.Bildir("", Dil.F("İKMAL  ·  {0} PATLAYICI YERİNE KONDU", ikmalSayisi), 3f);
    }

    void Update()
    {
        if (ikmalBitis > 0f)
        {
            if (Time.time > ikmalBitis) ikmalBitis = -1f;
            else if (Time.time - sonIkmalDenemesi > 1f) { sonIkmalDenemesi = Time.time; Ikmal(false); }
        }
        if (!ipucuVerildi && Time.timeSinceLevelLoad > 8f && !GirisSahnesi.Oynuyor && !GameManager.isGamePaused)
        {
            ipucuVerildi = true;
            GeriBildirimHUD.IpucuGoster("Patlayicilar", "", Dil.T("YOL BOYUNCA PATLAYICILAR VAR  ·  ZOMBİLER YANINDAN GEÇERKEN VUR  ·  YAN YANA OLANLAR ZİNCİRLEME PATLAR"), 3, 6f);
        }
        if (Time.time - sonTarama < 0.25f) return;
        sonTarama = Time.time;
        Tara();
    }

    // her patlayıcının patlama yarıçapının içinde kaç canlı zombi var
    void Tara()
    {
        yakinZombi.Clear();
        var oyuncu = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        foreach (var n in noktalar)
        {
            var v = n.v;
            if (v == null || v.Patladi || v.Yaniyor) continue;
            Vector3 c = v.Sinir().center;
            float r2 = v.yaricap * v.yaricap * 0.64f;
            int say = 0;
            foreach (var d in Dusman.Hepsi)
            {
                if (d == null || d.OlduMu) continue;
                if ((d.transform.position - c).sqrMagnitude < r2) say++;
            }
            if (say > 0) yakinZombi[v] = say;
            if (say >= 3 && !firsatIpucu && (oyuncu - c).sqrMagnitude < 65f * 65f)
            {
                firsatIpucu = true;
                GeriBildirimHUD.IpucuGoster("VarilFirsat", "", Dil.T("PATLAYICININ YANINDA ZOMBİ YIĞILDI  ·  ŞİMDİ VUR"), 3, 4f);
            }
        }
    }
}
