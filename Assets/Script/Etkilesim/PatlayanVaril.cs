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
        if (kut != null) SesCalar.Cal(kut.bombaPatlamasi, merkez, 1f, tup ? 1.08f : 0.85f, tup ? 1.2f : 0.95f, 8f, 180f);
        if (BombaAtici.Instance != null) BombaAtici.Instance.PatlamaSarsintisi(merkez);

        // varil yok olur; önce kapat ki ışınlar ona takılmasın
        foreach (var r in rs) if (r != null) r.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        var ob = GetComponent<NavMeshObstacle>();
        if (ob != null) ob.enabled = false;
        var govde = GetComponent<Rigidbody>();
        if (govde != null) govde.isKinematic = true;
        if (alev != null) Destroy(alev);
        Physics.SyncTransforms();

        var vurulan = new HashSet<Dusman>();
        int olen = 0;
        foreach (var c in Physics.OverlapSphere(merkez, yaricap, ~0, QueryTriggerInteraction.Ignore))
        {
            var d = c.GetComponentInParent<Dusman>();
            if (d != null && !d.OlduMu && vurulan.Add(d) && Gorunur(merkez, d))
            {
                Carp(d, merkez);
                if (d.OlduMu) olen++;
            }
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic) rb.AddExplosionForce(itme, merkez, yaricap * 1.3f, 1.2f, ForceMode.Impulse);
        }
        GeriBildirimHUD.PatlamaOldurmesi(merkez, olen, tup ? "TÜP" : "VARİL");
        // yakındaki varil / tüp de alev alır
        foreach (var v in Hepsi.ToArray())
            if (v != this && !v.patladi && (v.Sinir().center - merkez).sqrMagnitude < yaricap * yaricap * 0.7f)
                v.Tutustur(Random.Range(0.25f, 0.5f));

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

    // dibindeki ölür, uzaklaştıkça hasar azalır; sağ kalan sendeler ve yanar. boss / dev bomba hasarının bir kısmını alır
    void Carp(Dusman d, Vector3 merkez)
    {
        float uzak = Vector3.Distance(merkez, d.GovdeSiniri.ClosestPoint(merkez));
        float u = Mathf.InverseLerp(yaricap * 0.45f, yaricap, uzak);
        bool sagdi = !d.OlduMu;
        if (d.bombaHasari > 0f) d.EnemyHeal(d.bombaHasari * bossCarpani * Mathf.Lerp(1f, 0.4f, u));
        else if (u <= 0f) d.Death();
        else d.EnemyHeal(Mathf.Lerp(220f, 70f, u));
        if (sagdi && d.OlduMu) Parcalanma.Patlama(d, merkez, yaricap);
        if (!d.OlduMu)
        {
            Vector3 yon = d.transform.position - merkez;
            if (d.Tepki != null) d.Tepki.Vur(yon, Mathf.Lerp(16f, 8f, u), Mathf.Lerp(0.35f, 0.1f, u), 10f, d.GovdeSiniri.center);
            d.Sendele(Mathf.Lerp(1f, 0.5f, u), 0.35f);
        }
        Yanma.Tutustur(d, Mathf.Lerp(5f, 3f, u), Yanma.Dps(d));
    }

    // duvar / araç arkasındaki zombiye geçmesin (tel çit Ignore Raycast, geçer)
    static bool Gorunur(Vector3 merkez, Dusman d)
    {
        Vector3 bas = merkez + Vector3.up * 0.3f;
        Vector3 hedef = d.GovdeSiniri.center;
        Vector3 fark = hedef - bas;
        if (fark.sqrMagnitude < 0.01f) return true;
        foreach (var h in Physics.RaycastAll(bas, fark.normalized, fark.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.attachedRigidbody != null || h.collider is CharacterController || h.collider.GetComponentInParent<Dusman>() != null) continue;
            return false;
        }
        return true;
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
