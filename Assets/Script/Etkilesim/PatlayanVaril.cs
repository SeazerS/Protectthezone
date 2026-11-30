using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// kırmızı yakıt varili / gaz tüpü: vurulunca alev alır, kısa süre sonra patlar, yanındaki zombileri uçurur, yakın varili de tutuşturur
public class PatlayanVaril : MonoBehaviour
{
    public float can = 50f;
    public float yaricap = 4.5f;
    [Tooltip("Alev aldiktan sonra patlamaya kadar (sn).")]
    public float fitil = 1.6f;
    [Tooltip("Boss / devin aldigi hasar = bombaHasari x bu.")]
    public float bossCarpani = 0.6f;
    public float itme = 35f;
    public bool tup;

    public static readonly List<PatlayanVaril> Hepsi = new List<PatlayanVaril>();
    public bool Yaniyor => yaniyor;
    public bool Patladi => patladi;

    Renderer[] rs;
    bool yaniyor, patladi;
    GameObject alev;
    Light isik;
    AudioSource tislama;
    float tutusma, sure;

    void Awake() => rs = GetComponentsInChildren<Renderer>();

    void OnEnable()
    {
        if (!Hepsi.Contains(this)) Hepsi.Add(this);
    }

    void OnDisable() => Hepsi.Remove(this);

    public Bounds Sinir()
    {
        Bounds b = default;
        bool ilk = true;
        foreach (var r in rs)
        {
            if (r == null) continue;
            if (ilk) { b = r.bounds; ilk = false; }
            else b.Encapsulate(r.bounds);
        }
        if (ilk)
        {
            var c = GetComponent<Collider>();
            b = c != null ? c.bounds : new Bounds(transform.position, Vector3.one * 0.6f);
        }
        return b;
    }

    Vector3 Tepe()
    {
        Bounds b = Sinir();
        return new Vector3(b.center.x, b.max.y - 0.03f, b.center.z);
    }

    // mermi çarpınca (SilahTemel)
    public void Hasar(float miktar, Vector3 nokta)
    {
        if (yaniyor || patladi) return;
        can -= miktar;
        if (can <= 0f) Tutustur(fitil);
    }

    public void Tutustur(float gecikme)
    {
        if (patladi) return;
        if (yaniyor)
        {
            // zincirde yanmakta olan daha erken patlasın
            sure = Mathf.Min(sure, Time.time - tutusma + gecikme);
            return;
        }
        yaniyor = true;
        tutusma = Time.time;
        sure = gecikme;
        var ayar = EtkilesimAyarlari.Al();
        Vector3 tepe = Tepe();
        if (ayar != null && ayar.alev != null)
        {
            alev = Instantiate(ayar.alev, tepe, ayar.alev.transform.rotation);
            alev.transform.localScale = ayar.alev.transform.localScale * (tup ? 0.45f : 0.7f);
        }
        isik = new GameObject("VarilAlevIsigi").AddComponent<Light>();
        isik.type = LightType.Point;
        isik.range = 7f;
        isik.color = new Color(1f, 0.55f, 0.2f);
        isik.shadows = LightShadows.None;
        isik.intensity = 0f;
        if (ayar != null)
        {
            SesCalar.Cal(ayar.alevAlma, tepe, 0.9f, 0.9f, 1.1f, 3f, 50f);
            tislama = SesCalar.Cal(ayar.tislama, tepe, tup ? 0.9f : 0.65f, tup ? 1.1f : 0.85f, tup ? 1.25f : 0.95f, 2f, 35f);
        }
    }

    void LateUpdate()
    {
        if (!yaniyor || patladi) return;
        float gecen = Time.time - tutusma;
        Vector3 tepe = Tepe();
        // varil itilse / devrilse de alev üstünde dik yanar
        if (alev != null) alev.transform.position = tepe;
        if (isik != null)
        {
            isik.transform.position = tepe + Vector3.up * 0.35f;
            float art = Mathf.Clamp01(gecen / Mathf.Max(0.1f, sure));
            isik.intensity = (4f + 6f * art) * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 14f, 3.1f));
        }
        var ayar = EtkilesimAyarlari.Al();
        if (tislama != null && ayar != null && tislama.clip == ayar.tislama) tislama.transform.position = tepe;
        if (gecen >= sure) Patla();
    }

    void Patla()
    {
        if (patladi) return;
        patladi = true;
        yaniyor = false;
        Bounds b = Sinir();
        Vector3 merkez = b.center;
        var ayar = EtkilesimAyarlari.Al();
        if (tislama != null && ayar != null && tislama.clip == ayar.tislama) tislama.Stop();

        // bombanın patlama efekti ve sesi
        var gm = GameManager.Instance;
        var gr = gm != null && gm.Granate != null ? gm.Granate.GetComponent<Granate>() : null;
        if (gr != null && gr.BigExplosion != null)
        {
            var ps = Instantiate(gr.BigExplosion, merkez, gr.BigExplosion.transform.rotation);
            if (tup) ps.transform.localScale *= 0.75f;
            ps.Play();
            Destroy(ps.gameObject, 8f);
        }
        var kut = SesKutuphanesi.Al();
        if (kut != null) SesCalar.Cal(kut.bombaPatlamasi, merkez, 1f, tup ? 1.08f : 0.85f, tup ? 1.2f : 0.95f, 14f, 180f);
        if (BombaAtici.Instance != null) BombaAtici.Instance.PatlamaSarsintisi(merkez);

        // varil yok olur; önce kapat ki ışınlar ona takılmasın
        foreach (var r in rs) if (r != null) r.enabled = false;
        // üstüne yapışan kurşun izleri sonradan geliyor (rs'de yok): varil gidince havada asılı kalmasın
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        var ob = GetComponent<NavMeshObstacle>();
        if (ob != null) ob.enabled = false;
        var govde = GetComponent<Rigidbody>();
        if (govde != null) govde.isKinematic = true;
        if (alev != null) Destroy(alev);
        Physics.SyncTransforms();

        // 24.11 akşam: hasar modeli bombayla ortak (Patlama): dibindeki ölür, uzaklaştıkça azalır, sağ kalan sendeler ve yanar; boss / dev
        // bomba hasarının bir kısmını alır; duvar arkasına geçmez; yakındaki varil / tüp de alev alır
        Patlama.Uygula(merkez, new Patlama.Ayar
        {
            ad = tup ? "TÜP" : "VARİL",
            yaricap = yaricap, olumYaricapi = yaricap * 0.45f,
            hasarIc = 220f, hasarDis = 70f,
            bossCarpani = bossCarpani, bossKenar = 0.4f,
            itme = itme, itmeYukari = 1.2f,
            yanmaSure = 5f, gorusGerek = true,
        });
        Patlama.VarilleriTutustur(merkez, yaricap, 0.7f, this, 0.25f, 0.5f);

        GameObject zemin = null;
        if (ayar != null && ayar.zeminAtesi != null)
        {
            Vector3 yer = new Vector3(merkez.x, b.min.y, merkez.z);
            if (Physics.Raycast(merkez + Vector3.up * 0.3f, Vector3.down, out RaycastHit h, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) yer = h.point;
            zemin = Instantiate(ayar.zeminAtesi, yer, ayar.zeminAtesi.transform.rotation);
            if (tup) zemin.transform.localScale *= 0.7f;
            AtesAlani.Kur(zemin, tup ? 1.05f : 1.5f, ayar.zeminAtesiSuresi);
        }
        StartCoroutine(Flas(merkez));
        StartCoroutine(Sondur(zemin, ayar != null ? ayar.zeminAtesiSuresi : 0f));
    }

    IEnumerator Flas(Vector3 merkez)
    {
        if (isik == null)
        {
            isik = new GameObject("VarilPatlamaIsigi").AddComponent<Light>();
            isik.type = LightType.Point;
            isik.shadows = LightShadows.None;
        }
        isik.transform.position = merkez + Vector3.up * 0.8f;
        isik.range = yaricap * 3f;
        isik.color = new Color(1f, 0.62f, 0.3f);
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            isik.intensity = 60f * Mathf.Exp(-t * 7f);
            yield return null;
        }
        Destroy(isik.gameObject);
    }

    // yerdeki ateş bir süre yanar, söner; yanık izi kalır
    IEnumerator Sondur(GameObject zemin, float yanma)
    {
        AudioSource cit = null;
        var ayar = EtkilesimAyarlari.Al();
        if (zemin != null && ayar != null && ayar.atesSesi != null)
        {
            cit = SesCalar.DonguKaynagi(zemin, ayar.atesSesi, 0.45f, true);
            cit.minDistance = 2f;
            cit.maxDistance = 30f;
            cit.time = Random.Range(0f, ayar.atesSesi.length * 0.8f);
            cit.Play();
        }
        yield return new WaitForSeconds(yanma);
        if (zemin != null)
        {
            foreach (var ps in zemin.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                if (cit != null) cit.volume = 0.45f * (1f - t / 2.5f);
                yield return null;
            }
            var iz = zemin.transform.Find("YanikIzi");
            if (iz != null) iz.SetParent(null, true);
            Destroy(zemin);
        }
        Destroy(gameObject);
    }
}
