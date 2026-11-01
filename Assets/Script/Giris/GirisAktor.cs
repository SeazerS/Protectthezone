using UnityEngine;
using UnityEngine.AI;

// girişte yürüyen zombi: yolu kodla takip ediyor, Dusman / ajan yok
public class GirisAktor : MonoBehaviour
{
    public Animator animator;
    public AudioSource ciglikSesi;
    public float tabanHiz = 1.5f;
    public float hiz, hedefHiz;
    public float yan;
    public bool vardi;
    public System.Action ciglikBitince;
    // varışta yoldan en fazla bu kadar yana durur (geniş kutuda yayılsınlar, jeneratörde dar)
    public float varisYani = 0.6f;
    bool serbest = true;

    Vector3[] nokta;
    float[] kum;
    float uzunluk, alinan;
    float ivme = 2.5f;
    Vector3 bakilacak;
    bool bakiyor;
    Transform bas;

    public float Kalan => uzunluk - alinan;

    public static GirisAktor Olustur(GameObject prefab, Vector3[] yol, float kalan, float yuruyus, float yanOfset)
    {
        // etkin olmayan bir kapta açıyoruz: Dusman'ın Awake / OnEnable'ı çalışmasın
        var kap = new GameObject("GirisKap");
        kap.SetActive(false);
        GameObject o = Instantiate(prefab, yol[0], Quaternion.identity, kap.transform);
        o.name = prefab.name + "_giris";

        // Dusman'a bağlı olanlar önce silinmeli
        var ciglikci = o.GetComponent<CiglikliKosucu>();
        AudioSource ciglik = ciglikci != null ? ciglikci.ciglikSesi : null;
        Sil<CiglikliKosucu>(o);
        Sil<BossZombi>(o);
        Sil<Dusman>(o);
        Sil<AudioManager>(o);
        Sil<NavMeshAgent>(o);
        Sil<CharacterController>(o);
        Sil<Rigidbody>(o);

        o.transform.SetParent(null, true);
        Destroy(kap);

        var a = o.AddComponent<GirisAktor>();
        a.animator = o.GetComponent<Animator>();
        a.ciglikSesi = ciglik;
        NavMeshAgent ajan = prefab.GetComponent<NavMeshAgent>();
        a.tabanHiz = ajan != null && ajan.speed > 0.1f ? ajan.speed : 1.5f;
        a.hedefHiz = a.hiz = yuruyus;
        a.yan = yanOfset;
        a.YolKur(yol, Mathf.Max(0f, YolUzunlugu(yol) - kalan));

        o.SetActive(true);
        // animasyon her zombide aynı adımda başlamasın
        if (a.animator != null)
        {
            a.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.animator.applyRootMotion = false;
            a.animator.Update(0f);
            a.animator.Play(a.animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
        }
        if (o.GetComponent<ZeminOturtma>() == null) o.AddComponent<ZeminOturtma>();

        // havlamalar aynı anda başlayıp birbirine girmesin
        foreach (AudioSource s in o.GetComponentsInChildren<AudioSource>(true))
        {
            if (s == ciglik || s.clip == null || !s.loop) continue;
            s.pitch = Random.Range(0.9f, 1.08f);
            s.time = Random.value * s.clip.length * 0.95f;
            s.volume *= 0.75f;
        }
        a.Yerlestir(0f);
        return a;
    }

    static void Sil<T>(GameObject o) where T : Component
    {
        T c = o.GetComponent<T>();
        if (c != null) DestroyImmediate(c);
    }

    static float YolUzunlugu(Vector3[] y)
    {
        float u = 0f;
        for (int i = 1; i < y.Length; i++) u += Vector3.Distance(y[i - 1], y[i]);
        return u;
    }

    void YolKur(Vector3[] y, float baslangic)
    {
        nokta = y;
        kum = new float[y.Length];
        for (int i = 1; i < y.Length; i++) kum[i] = kum[i - 1] + Vector3.Distance(y[i - 1], y[i]);
        uzunluk = kum[y.Length - 1];
        alinan = Mathf.Clamp(baslangic, 0f, uzunluk);
    }

    public Vector3 Nokta(float s, out Vector3 ileri)
    {
        s = Mathf.Clamp(s, 0f, uzunluk);
        int i = 1;
        while (i < kum.Length - 1 && kum[i] < s) i++;
        float u = kum[i] - kum[i - 1];
        float k = u > 1e-4f ? (s - kum[i - 1]) / u : 0f;
        ileri = nokta[i] - nokta[i - 1];
        ileri.y = 0f;
        ileri = ileri.sqrMagnitude > 1e-6f ? ileri.normalized : transform.forward;
        return Vector3.Lerp(nokta[i - 1], nokta[i], k);
    }

    public void Bak(Vector3 hedef)
    {
        bakilacak = hedef;
        bakiyor = true;
    }

    public void Dur()
    {
        hedefHiz = 0f;
    }

    public void Git(float yeniHiz)
    {
        hedefHiz = yeniHiz;
        serbest = true;
    }

    public void Ciglik()
    {
        hiz = hedefHiz = 0f;
        serbest = false;
        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetTrigger("Ciglik");
        }
        if (ciglikSesi != null) ciglikSesi.Play();
    }

    public void Vur()
    {
        hiz = hedefHiz = 0f;
        serbest = false;
        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetTrigger("Vur");
        }
    }

    // klip eventleri: Dusman olmadığı için burada karşılıyoruz
    public void CiglikBitti()
    {
        if (ciglikBitince != null) ciglikBitince();
    }

    public void SaldiriVurusu() { }

    public void SesiKes()
    {
        foreach (AudioSource s in GetComponentsInChildren<AudioSource>(true)) s.Stop();
    }

    public Vector3 Bas()
    {
        if (bas == null && animator != null && animator.isHuman) bas = animator.GetBoneTransform(HumanBodyBones.Head);
        return bas != null ? bas.position : transform.position + Vector3.up * 1.6f * transform.lossyScale.y;
    }

    public void Adim(float dt)
    {
        hiz = Mathf.MoveTowards(hiz, hedefHiz, ivme * dt);
        if (hiz > 0.01f) alinan = Mathf.Min(uzunluk, alinan + hiz * dt);
        vardi = uzunluk - alinan < 0.02f;
        Yerlestir(dt);

        // adım hızı yürüyüş hızına uysun; çığlık ve vuruş klipleri kendi hızında
        if (animator != null && serbest) animator.speed = Mathf.Clamp(hiz / tabanHiz, 0.5f, 2.2f);
    }

    void Yerlestir(float dt)
    {
        Vector3 ileri;
        Vector3 merkez = Nokta(alinan, out ileri);
        Vector3 sag = Vector3.Cross(Vector3.up, ileri);
        // varışa yaklaşırken yan sapma varisYani'na kadar sönüyor, hedefin önünde toplansınlar
        float k = Mathf.Clamp01((uzunluk - alinan) / 5f);
        float yanSimdi = Mathf.Lerp(Mathf.Clamp(yan, -varisYani, varisYani), yan, k);
        Vector3 p = merkez + sag * yanSimdi;
        if (Mathf.Abs(yanSimdi) > 0.05f && NavMesh.Raycast(merkez, p, out NavMeshHit vurus, NavMesh.AllAreas)) p = vurus.position;
        transform.position = p;

        Vector3 yon = bakiyor && uzunluk - alinan < 0.5f ? bakilacak - p : ileri;
        yon.y = 0f;
        if (yon.sqrMagnitude < 1e-4f) return;
        Quaternion hedef = Quaternion.LookRotation(yon);
        transform.rotation = dt <= 0f ? hedef : Quaternion.RotateTowards(transform.rotation, hedef, 170f * dt);
    }
}
