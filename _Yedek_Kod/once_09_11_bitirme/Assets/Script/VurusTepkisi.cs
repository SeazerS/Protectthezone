using UnityEngine;
using UnityEngine.AI;

// zombiye vuruş tepkisi: gövde ve baş kurşunun gittiği yöne savruluyor, ağır silahta geri itiliyor
// ZeminOturtma'dan (-50) önce: ölünce savrulan gövde yere gömülmesin
[DefaultExecutionOrder(-60)]
public class VurusTepkisi : MonoBehaviour
{
    [Tooltip("Govde yayinin frekansi (Hz) ve sonumu: dusuk sonum = hafif sallanip oturur.")]
    public float yayFrekansi = 3.5f;
    [Range(0.2f, 0.95f)] public float yaySonumu = 0.45f;
    [Tooltip("Egilmenin siniri (derece).")]
    public float azamiEgilme = 30f;

    // omurga, göğüs, üst göğüs, boyun, kafa
    readonly Transform[] kemikler = new Transform[5];
    static readonly float[] GovdePayi = { 0.2f, 0.3f, 0.2f, 0.12f, 0.18f };
    static readonly float[] KafaPayi = { 0f, 0f, 0f, 0.35f, 0.65f };
    static readonly float[] BurulmaPayi = { 0.35f, 0.35f, 0.3f, 0f, 0f };
    readonly Quaternion[] taban = new Quaternion[5];
    bool uygulandi, insansi;

    Vector3 egilme, egilmeHiz;       // dünya uzayında eksen * derece
    Vector3 kafaEgilme, kafaHiz;
    float burulma, burulmaHiz;       // dünya yukarı ekseni etrafında
    Vector3 itme;
    float kutle = 1f, savrulmaCarpani = 1f;

    NavMeshAgent ajan;
    Dusman dusman;
    Animator animator;
    float donmaBitis = -1f, sonDonma = -10f, kayitliHiz = 1f;
    bool donmaOlum;

    // boss ve dev zombi: sendelemez, itilmez
    public bool Agir => kutle > 1f;

    void Start()
    {
        ajan = GetComponent<NavMeshAgent>();
        dusman = GetComponent<Dusman>();
        animator = GetComponent<Animator>();
        if (animator != null && animator.isHuman)
        {
            insansi = true;
            kemikler[0] = animator.GetBoneTransform(HumanBodyBones.Spine);
            kemikler[1] = animator.GetBoneTransform(HumanBodyBones.Chest);
            kemikler[2] = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            kemikler[3] = animator.GetBoneTransform(HumanBodyBones.Neck);
            kemikler[4] = animator.GetBoneTransform(HumanBodyBones.Head);
        }
        else
        {
            // boss Generic: savrulma yok (kendi darbe animasyonu var), kafa vuruşu için adla bul
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (kemikler[4] == null && (t.name == "Head" || t.name.EndsWith(":Head"))) kemikler[4] = t;
                if (kemikler[3] == null && (t.name == "Neck" || t.name.EndsWith(":Neck"))) kemikler[3] = t;
            }
        }
        // boss ve dev zombi ağır: itilmez, sendelemez; iri olan az savrulur
        if (GetComponent<BossZombi>() != null) kutle = 6f;
        else if (dusman != null && dusman.bombaHasari > 0f) kutle = 4f;
        float r = dusman != null ? dusman.GovdeSiniri.extents.x : 0.37f;
        savrulmaCarpani = Mathf.Clamp(0.37f / Mathf.Max(0.05f, r), 0.35f, 1f);
    }

    // mermi görünen gövdenin hangi kemiğine geldi: kafa ve altı (çene, tepe) ya da boynun üst yarısı kafa sayılır
    public bool? KafaMi(Transform kemik, Vector3 nokta)
    {
        Transform kafa = kemikler[4], boyun = kemikler[3];
        if (kafa == null || kemik == null) return null;
        if (kemik == kafa || kemik.IsChildOf(kafa)) return true;
        if (boyun != null && kemik == boyun) return nokta.y >= Mathf.Lerp(boyun.position.y, kafa.position.y, 0.5f);
        return false;
    }

    // yon: kurşunun yönü, derece: gövde savrulması (tepe değeri), metre: geri itme, nokta: giriş (burulma için)
    public void Vur(Vector3 yon, float derece, float metre, float kafaDerece, Vector3 nokta)
    {
        yon.y = 0f;
        if (yon.sqrMagnitude < 1e-4f) return;
        yon.Normalize();
        Vector3 yan = Vector3.Cross(Vector3.up, yon);
        float k = DarbeKazanci() * savrulmaCarpani;
        egilmeHiz += yan * Mathf.Min(derece, azamiEgilme) * k;
        if (kafaDerece > 0f) kafaHiz += yan * Mathf.Min(kafaDerece, azamiEgilme) * k;
        // omuzdan girdiyse o omuz geri gider
        float r = dusman != null ? Mathf.Max(0.15f, dusman.GovdeSiniri.extents.x) : 0.35f;
        float yanal = Mathf.Clamp(Vector3.Dot(nokta - transform.position, yan) / r, -1f, 1f);
        burulmaHiz += -0.4f * Mathf.Min(derece, azamiEgilme) * yanal * k;
        if (kutle <= 1f) itme += yon * metre;
    }

    // tepe değeri istenen açı olsun diye yaya verilecek hız (az sönümlü yayın ilk tepesi)
    float DarbeKazanci()
    {
        float w = 2f * Mathf.PI * yayFrekansi, z = Mathf.Clamp(yaySonumu, 0.05f, 0.95f), wd = Mathf.Sqrt(1f - z * z);
        return w / Mathf.Exp(-z / wd * Mathf.Atan2(wd, z));
    }

    // vuruş karesi: animasyon bir an durur; öldüyse sonra ölüm normal hızda oynar
    public void Dondur(float sure, bool oldu)
    {
        if (animator == null) return;
        if (oldu) donmaOlum = true;
        if (sure > 0f && Time.time - sonDonma >= 0.12f)
        {
            if (donmaBitis < 0f) kayitliHiz = animator.speed;
            animator.speed = 0f;
            donmaBitis = Time.time + sure;
            sonDonma = Time.time;
        }
        else if (oldu && donmaBitis < 0f) animator.speed = 1f;
    }

    void Update()
    {
        if (donmaBitis > 0f && Time.time >= donmaBitis)
        {
            // başkası (koşu, saldırı) hızı değiştirdiyse dokunma
            if (animator != null && animator.speed == 0f) animator.speed = donmaOlum ? 1f : kayitliHiz;
            donmaBitis = -1f;
        }
        // ekran dışında Animator kemikleri sıfırlamıyor: eklediğimizi geri alıyoruz ki birikmesin
        if (!uygulandi) return;
        for (int i = 0; i < 5; i++) if (kemikler[i] != null) kemikler[i].localRotation = taban[i];
        uygulandi = false;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Yay(ref egilme, ref egilmeHiz, dt);
        Yay(ref kafaEgilme, ref kafaHiz, dt);
        YayTek(ref burulma, ref burulmaHiz, dt);
        Itme(dt);

        if (!insansi) return;
        if (egilme.sqrMagnitude < 0.0004f && kafaEgilme.sqrMagnitude < 0.0004f && Mathf.Abs(burulma) < 0.02f) return;
        for (int i = 0; i < 5; i++) if (kemikler[i] != null) taban[i] = kemikler[i].localRotation;
        uygulandi = true;

        float aci = Mathf.Min(egilme.magnitude, azamiEgilme);
        Vector3 eksen = aci > 1e-4f ? egilme.normalized : Vector3.right;
        float kAci = Mathf.Min(kafaEgilme.magnitude, azamiEgilme);
        Vector3 kEksen = kAci > 1e-4f ? kafaEgilme.normalized : Vector3.right;
        float bAci = Mathf.Clamp(burulma, -azamiEgilme, azamiEgilme);
        // kökten uca: dünya uzayında dönüşler zincir boyunca toplanıyor
        for (int i = 0; i < 5; i++)
        {
            Transform t = kemikler[i];
            if (t == null) continue;
            Quaternion q = Quaternion.AngleAxis(aci * GovdePayi[i], eksen);
            if (KafaPayi[i] > 0f) q = Quaternion.AngleAxis(kAci * KafaPayi[i], kEksen) * q;
            if (BurulmaPayi[i] > 0f) q = Quaternion.AngleAxis(bAci * BurulmaPayi[i], Vector3.up) * q;
            t.rotation = q * t.rotation;
        }
    }

    void Yay(ref Vector3 x, ref Vector3 v, float dt)
    {
        if (x.sqrMagnitude < 1e-6f && v.sqrMagnitude < 1e-4f) { x = v = Vector3.zero; return; }
        float w = 2f * Mathf.PI * yayFrekansi;
        int adim = Mathf.CeilToInt(dt / 0.008f);
        float h = dt / adim;
        for (int i = 0; i < adim; i++)
        {
            v += (-w * w * x - 2f * yaySonumu * w * v) * h;
            x += v * h;
        }
    }

    void YayTek(ref float x, ref float v, float dt)
    {
        if (Mathf.Abs(x) < 1e-3f && Mathf.Abs(v) < 1e-2f) { x = v = 0f; return; }
        float w = 2f * Mathf.PI * yayFrekansi;
        int adim = Mathf.CeilToInt(dt / 0.008f);
        float h = dt / adim;
        for (int i = 0; i < adim; i++)
        {
            v += (-w * w * x - 2f * yaySonumu * w * v) * h;
            x += v * h;
        }
    }

    // itme ~0.1 sn'de veriliyor; ölüde ajan kapalı, gövdeyi elle kaydırıyoruz (duvara girmesin)
    void Itme(float dt)
    {
        if (itme.sqrMagnitude < 1e-6f) return;
        Vector3 adim = itme * (1f - Mathf.Exp(-dt / 0.06f));
        itme -= adim;
        if (ajan != null && ajan.enabled && ajan.isOnNavMesh) { ajan.Move(adim); return; }
        Vector3 bas = transform.position + Vector3.up * 0.9f;
        // mermi geçiren tel çit (Ignore Raycast) de ceseti durdursun
        if (Physics.SphereCast(bas, 0.25f, adim.normalized, out RaycastHit h, adim.magnitude + 0.4f, Physics.DefaultRaycastLayers | 1 << 2, QueryTriggerInteraction.Ignore)
            && h.collider.GetComponentInParent<Dusman>() == null && !(h.collider is CharacterController))
        {
            itme = Vector3.zero;
            return;
        }
        transform.position += adim;
    }
}
