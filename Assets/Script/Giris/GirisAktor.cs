using UnityEngine;
using UnityEngine.AI;

// girişte yürüyen zombi: kendi navmesh yolunda, ilerlemeyi animasyonun kök hareketi veriyor (ayak kaymasın)
public class GirisAktor : MonoBehaviour
{
    public Animator animator;
    public AudioSource ciglikSesi;
    // 1 = klibin kendi hızı; zombiye göre biraz değişiyor
    public float adimHizi = 1f;
    public bool vardi, oldu;
    // önü kapanınca yavaşlama (yönetmen her kare yazıyor)
    [System.NonSerialized] public float sikisma = 1f;

    Vector3[] nokta;
    float[] kum;
    float uzunluk, alinan;
    Vector3 bakilacak;
    bool bakiyor, duruyor, kosacak;
    Transform bas;
    ZeminOturtma zemin;
    // klibin gövdeye göre yürüdüğü yön: yan yan yürüyen kliplerde gövde yola göre çevriliyor
    Vector3 yerelOrtalama;
    Vector3 itme;
    float yaricap = 0.35f;

    public float Kalan => uzunluk - alinan;
    public float Yaricap => yaricap;
    public Vector3 Yon { get; private set; }
    // son saniyelerdeki gerçek yürüme hızı (m/sn)
    public float Hiz => new Vector2(yerelOrtalama.x, yerelOrtalama.z).magnitude;

    public static GirisAktor Olustur(GameObject prefab, Vector3[] yol, float baslangic)
    {
        // etkin olmayan bir kapta açıyoruz: Dusman'ın Awake / OnEnable'ı çalışmasın
        var kap = new GameObject("GirisKap");
        kap.SetActive(false);
        GameObject o = Instantiate(prefab, yol[0], Quaternion.identity, kap.transform);
        o.name = prefab.name + "_giris";

        // Dusman'a bağlı olanlar önce silinmeli
        var ciglikci = o.GetComponent<CiglikliKosucu>();
        AudioSource ciglik = ciglikci != null ? ciglikci.ciglikSesi : null;
        NavMeshAgent ajan = o.GetComponent<NavMeshAgent>();
        float r = ajan != null ? ajan.radius * Mathf.Abs(o.transform.lossyScale.x) : 0.35f;
        // hulk gibi kendi vuruş klibi olanların zamanı Dusman silinmeden alınır
        Dusman d = o.GetComponent<Dusman>();
        float ozelSure = d != null ? d.ozelVurusSuresi : 0f, ozelAn = d != null ? d.ozelVurusAni : 0f;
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
        a.yaricap = r;
        a.ozelSure = ozelSure;
        a.ozelAn = ozelAn;
        a.YolKur(yol, baslangic);

        o.SetActive(true);
        if (a.animator != null)
        {
            a.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // kök hareketini OnAnimatorMove okuyor, transforma kendisi uygulamıyor
            a.animator.applyRootMotion = true;
            a.animator.Update(0f);
            // animasyon her zombide aynı adımda başlamasın
            a.animator.Play(a.animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
        }
        a.zemin = o.GetComponent<ZeminOturtma>();
        if (a.zemin == null) a.zemin = o.AddComponent<ZeminOturtma>();

        // havlamalar aynı anda başlayıp birbirine girmesin
        foreach (AudioSource s in o.GetComponentsInChildren<AudioSource>(true))
        {
            if (s == ciglik || s.clip == null || !s.loop) continue;
            s.pitch = Random.Range(0.9f, 1.08f);
            s.time = Random.value * s.clip.length * 0.95f;
            s.volume *= 0.7f;
        }
        a.Yerlestir(0f);
        return a;
    }

    static void Sil<T>(GameObject o) where T : Component
    {
        T c = o.GetComponent<T>();
        if (c != null) DestroyImmediate(c);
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

    public void Ciglik()
    {
        duruyor = kosacak = true;
        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetTrigger("Ciglik");
        }
        if (ciglikSesi != null) ciglikSesi.Play();
    }

    // 0 = iki elle önden vuruş, 1 = pençe (animatörde VurusTuru varsa; yönetmen seçer)
    public int VurusTuru { get; private set; }
    // her vuruşta tempo ve ayna değişir (VurusCesitKurulum: Ayna / VurusHizi), hepsi aynı kolla aynı anda vurmasın
    float hizCarpan = 1f;
    bool aynaVar;
    // darbenin indiği an ve bir vuruşun sürdüğü zaman (sn): pençe savrulup öne atıldığı için uzun
    float ozelSure, ozelAn;
    public float DarbeAni => (ozelAn > 0f ? ozelAn : VurusTuru == 1 ? 0.85f : 0.5f) / hizCarpan;
    public float VurusSuresi => (ozelSure > 0f ? ozelSure : VurusTuru == 1 ? 2.45f : 1.05f) / hizCarpan;

    public void VurusSec(int tur)
    {
        if (animator == null) return;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Int && p.name == "VurusTuru")
            {
                VurusTuru = tur;
                animator.SetInteger("VurusTuru", tur);
            }
            if (p.type == AnimatorControllerParameterType.Bool && p.name == "Ayna") aynaVar = true;
        }
    }

    public void Vur()
    {
        if (animator == null || oldu) return;
        hizCarpan = Random.Range(0.85f, 1.2f);
        animator.speed = hizCarpan;
        if (aynaVar) animator.SetBool("Ayna", Random.value < 0.5f);
        animator.SetTrigger("Vur");
    }

    // patlamada yere yığılır, kök hareketi ve itmeyle savrulur
    public void Ol(Vector3 itmeHizi)
    {
        if (oldu) return;
        oldu = true;
        itme = itmeHizi;
        itme.y = 0f;
        if (zemin != null) zemin.yerde = true;
        if (animator != null)
        {
            animator.speed = Random.Range(0.95f, 1.15f);
            animator.SetTrigger("Death");
        }
        SesiKes();
    }

    // klip eventleri: Dusman olmadığı için burada karşılıyoruz
    public void CiglikBitti() { }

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

    void OnAnimatorMove()
    {
        if (animator == null) return;
        float dt = Time.deltaTime;
        Vector3 d = animator.deltaPosition;
        d.y = 0f;
        if (dt > 0f)
        {
            Vector3 yerel = Quaternion.Inverse(transform.rotation) * (d / dt);
            yerelOrtalama = Vector3.Lerp(yerelOrtalama, yerel, 1f - Mathf.Exp(-dt / 0.9f));
        }
        if (oldu)
        {
            // ölü: kök hareketi serbest, itme sönüyor
            Vector3 p = transform.position + d + itme * dt;
            itme *= Mathf.Exp(-dt / 0.25f);
            if (NavMesh.SamplePosition(p, out NavMeshHit h, 1f, NavMesh.AllAreas)) p.y = h.position.y;
            transform.position = p;
            return;
        }
        if (duruyor || vardi) return;
        Vector3 yon = Yon.sqrMagnitude > 0.5f ? Yon : transform.forward;
        alinan = Mathf.Min(uzunluk, alinan + Mathf.Max(0f, Vector3.Dot(d, yon)));
    }

    public void Adim(float dt)
    {
        if (oldu) return;
        // çığlık bitip koşu klibine geçince yola devam
        if (kosacak && animator != null && (animator.GetCurrentAnimatorStateInfo(0).IsName("Run") || animator.GetNextAnimatorStateInfo(0).IsName("Run")))
            duruyor = kosacak = false;
        vardi = uzunluk - alinan < 0.03f;
        if (animator != null && !vardi && !duruyor) animator.speed = adimHizi * sikisma;
        Yerlestir(dt);
    }

    void Yerlestir(float dt)
    {
        Vector3 ileri;
        Vector3 p = Nokta(alinan, out ileri);
        Yon = ileri;
        transform.position = p;

        Quaternion hedef;
        if (bakiyor && uzunluk - alinan < 0.4f)
        {
            Vector3 b = bakilacak - p;
            b.y = 0f;
            if (b.sqrMagnitude < 1e-4f) return;
            hedef = Quaternion.LookRotation(b);
        }
        else
        {
            // klip yana kayarak yürüyorsa gövdeyi o kadar çevir, hareket yolun üstünde kalsın
            float sapma = yerelOrtalama.sqrMagnitude > 0.04f ? Mathf.Atan2(yerelOrtalama.x, yerelOrtalama.z) * Mathf.Rad2Deg : 0f;
            hedef = Quaternion.LookRotation(ileri) * Quaternion.Euler(0f, -Mathf.Clamp(sapma, -40f, 40f), 0f);
        }
        transform.rotation = dt <= 0f ? hedef : Quaternion.RotateTowards(transform.rotation, hedef, 120f * dt);
    }
}
