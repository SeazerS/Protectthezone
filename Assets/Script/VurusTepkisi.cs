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

    // kol / bacak: 0 sol kol, 1 sağ kol, 2 sol bacak, 3 sağ bacak; vurulan kol savrulur, vurulan bacağın dizi bükülür
    readonly Transform[] uzuvUst = new Transform[4], uzuvAlt = new Transform[4];
    readonly Quaternion[] uzuvTabanUst = new Quaternion[4], uzuvTabanAlt = new Quaternion[4];
    readonly Vector3[] kolAci = new Vector3[2], kolHiz = new Vector3[2];
    readonly float[] dizAci = new float[2], dizHiz = new float[2];
    bool uzuvUygulandi;
    const float AzamiUzuv = 40f;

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
            uzuvUst[0] = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            uzuvAlt[0] = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            uzuvUst[1] = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            uzuvAlt[1] = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            uzuvUst[2] = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            uzuvAlt[2] = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            uzuvUst[3] = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            uzuvAlt[3] = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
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

    // vurulan uzuv: kol kurşunun gittiği yöne savrulur (önkol daha çok), bacakta diz bükülür ve zombi sendeler
    public void UzuvVur(Transform kemik, Vector3 yon, float derece, Dusman d)
    {
        if (!insansi || kemik == null || derece <= 0f) return;
        for (int i = 0; i < 4; i++)
        {
            if (uzuvUst[i] == null || uzuvAlt[i] == null || !kemik.IsChildOf(uzuvUst[i])) continue;
            float k = DarbeKazanci() * savrulmaCarpani * (kutle > 1f ? 0.4f : 1f);
            float aci = Mathf.Min(derece, AzamiUzuv) * k;
            if (i < 2)
            {
                Vector3 eksen = Vector3.Cross(uzuvAlt[i].position - uzuvUst[i].position, yon);
                if (eksen.sqrMagnitude < 1e-8f) return;
                kolHiz[i] += eksen.normalized * aci;
            }
            else
            {
                dizHiz[i - 2] += aci;
                if (kutle <= 1f && d != null && !d.OlduMu) d.Sendele(0.3f + derece * 0.012f, 0.4f);
            }
            return;
        }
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
        // boss videosunda zombi donukken vuruş duraklaması da bekler (animatörü açmasın)
        if (donmaBitis > 0f && dusman != null && dusman.Donuk) donmaBitis += Time.deltaTime;
        if (donmaBitis > 0f && Time.time >= donmaBitis)
        {
            // başkası (koşu, saldırı) hızı değiştirdiyse dokunma
            if (animator != null && animator.speed == 0f) animator.speed = donmaOlum ? 1f : kayitliHiz;
            donmaBitis = -1f;
        }
        // ekran dışında Animator kemikleri sıfırlamıyor: eklediğimizi geri alıyoruz ki birikmesin
        if (!uzuvUygulandi && !uygulandi) return;
        if (uzuvUygulandi)
        {
            for (int i = 0; i < 4; i++)
            {
                if (uzuvUst[i] != null) uzuvUst[i].localRotation = uzuvTabanUst[i];
                if (uzuvAlt[i] != null) uzuvAlt[i].localRotation = uzuvTabanAlt[i];
            }
            uzuvUygulandi = false;
        }
        if (uygulandi)
        {
            for (int i = 0; i < 5; i++) if (kemikler[i] != null) kemikler[i].localRotation = taban[i];
            uygulandi = false;
        }
        // tabanımız yürüyüş katmanının (ZombiYuruyus) üstünden alındı: geri alma ters sırayla bitsin, onun tabanı son yazılsın
        if (!yuruyusArandi) { yuruyusArandi = true; yuruyus = GetComponent<ZombiYuruyus>(); }
        if (yuruyus != null) yuruyus.YenidenGeriAl();
    }

    ZombiYuruyus yuruyus;
    bool yuruyusArandi;

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        // zaman durunca yaylar ilerlemez ama eğilme yerinde kalır (son mermi kamerasında poz sıçramasın)
        if (dt > 0f)
        {
            Yay(ref egilme, ref egilmeHiz, dt);
            Yay(ref kafaEgilme, ref kafaHiz, dt);
            YayTek(ref burulma, ref burulmaHiz, dt);
            for (int i = 0; i < 2; i++)
            {
                Yay(ref kolAci[i], ref kolHiz[i], dt);
                YayTek(ref dizAci[i], ref dizHiz[i], dt);
            }
            Itme(dt);
        }

        if (!insansi) return;
        UzuvUygula();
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

    void UzuvUygula()
    {
        bool var_ = false;
        for (int i = 0; i < 2; i++) if (kolAci[i].sqrMagnitude > 0.0004f || Mathf.Abs(dizAci[i]) > 0.02f) var_ = true;
        if (!var_) return;
        for (int i = 0; i < 4; i++)
        {
            if (uzuvUst[i] != null) uzuvTabanUst[i] = uzuvUst[i].localRotation;
            if (uzuvAlt[i] != null) uzuvTabanAlt[i] = uzuvAlt[i].localRotation;
        }
        uzuvUygulandi = true;
        Vector3 sag = transform.right;
        for (int i = 0; i < 2; i++)
        {
            float aci = Mathf.Min(kolAci[i].magnitude, AzamiUzuv);
            if (aci > 0.02f && uzuvUst[i] != null && uzuvAlt[i] != null)
            {
                Vector3 eksen = kolAci[i] / kolAci[i].magnitude;
                uzuvUst[i].rotation = Quaternion.AngleAxis(aci * 0.7f, eksen) * uzuvUst[i].rotation;
                uzuvAlt[i].rotation = Quaternion.AngleAxis(aci * 0.5f, eksen) * uzuvAlt[i].rotation;
            }
            // diz: geriye bükülür (yay geri salınınca da ters yöne fazla açılmasın)
            float diz = Mathf.Clamp(dizAci[i], -4f, AzamiUzuv);
            Transform u = uzuvUst[i + 2], a = uzuvAlt[i + 2];
            if (Mathf.Abs(diz) > 0.02f && u != null && a != null)
            {
                u.rotation = Quaternion.AngleAxis(-diz * 0.35f, sag) * u.rotation;
                a.rotation = Quaternion.AngleAxis(diz, sag) * a.rotation;
            }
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
