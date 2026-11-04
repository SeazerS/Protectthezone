using UnityEngine;
using UnityEngine.AI;

// zombilerin ayakları yere gömülüyordu, iskeleti zemine oturtuyor
[DefaultExecutionOrder(-50)]
public class ZeminOturtma : MonoBehaviour
{
    [Tooltip("En fazla kaldirma / indirme (metre).")]
    public float azamiKaldirma = 0.8f;
    public float azamiIndirme = 0.3f;
    [Tooltip("Canliyken izlenen sure (sn): bu suredeki en alttaki ayak tabani zemine oturur.")]
    public float pencere = 1.4f;
    // Dusman'sız ölüler için (giriş sahnesindeki zombiler)
    [System.NonSerialized] public bool yerde;

    struct Parca
    {
        public Transform t;
        public float yaricap;
        public bool govde;
    }

    Dusman dusman;
    Transform kalca;
    Transform[] ayaklar = new Transform[0], parmaklar = new Transform[0];
    Parca[] parcalar = new Parca[0];
    float bilekYuksekligi, parmakYuksekligi;

    const int KovaSayisi = 10;
    readonly float[] kovalar = new float[KovaSayisi];
    int kovaNo = -1;

    float kaldirma, ustY;
    bool basladi, yazildi;
    Vector3 sonTaban, sonYazilan;

    static readonly RaycastHit[] tampon = new RaycastHit[12];

    void Start()
    {
        dusman = GetComponent<Dusman>();
        Animator an = GetComponentInChildren<Animator>();
        bool insansi = an != null && an.isHuman;

        Transform K(HumanBodyBones b, string ad) => insansi ? an.GetBoneTransform(b) : Bul(ad);
        kalca = K(HumanBodyBones.Hips, "Hips");
        if (kalca == null || kalca == transform) { enabled = false; return; }

        Transform uyluk = K(HumanBodyBones.LeftUpperLeg, "Thigh.L"), diz = K(HumanBodyBones.LeftLowerLeg, "Shin.L");
        Transform solAyak = K(HumanBodyBones.LeftFoot, "Foot.L"), sagAyak = K(HumanBodyBones.RightFoot, "Foot.R");
        float L = uyluk != null && diz != null && solAyak != null
            ? Vector3.Distance(uyluk.position, diz.position) + Vector3.Distance(diz.position, solAyak.position)
            : 0.9f * Mathf.Abs(transform.lossyScale.y);
        ayaklar = new[] { solAyak, sagAyak };
        if (insansi) parmaklar = new[] { an.GetBoneTransform(HumanBodyBones.LeftToes), an.GetBoneTransform(HumanBodyBones.RightToes) };
        bool parmakVar = parmaklar.Length == 2 && parmaklar[0] != null && parmaklar[1] != null;
        bilekYuksekligi = (parmakVar ? 0.085f : 0.12f) * L;
        parmakYuksekligi = 0.025f * L;

        parcalar = new[]
        {
            P(kalca, 0.13f * L, true),
            P(K(HumanBodyBones.Spine, "Spine"), 0.13f * L, true),
            P(K(HumanBodyBones.Chest, "Chest"), 0.14f * L, true),
            P(K(HumanBodyBones.Head, "Head"), 0.11f * L, true),
            P(K(HumanBodyBones.LeftUpperArm, "UpperArm.L"), 0.06f * L, false),
            P(K(HumanBodyBones.RightUpperArm, "UpperArm.R"), 0.06f * L, false),
            P(K(HumanBodyBones.LeftLowerArm, "Forearm.L"), 0.05f * L, false),
            P(K(HumanBodyBones.RightLowerArm, "Forearm.R"), 0.05f * L, false),
            P(K(HumanBodyBones.LeftHand, "Hand.L"), 0.03f * L, false),
            P(K(HumanBodyBones.RightHand, "Hand.R"), 0.03f * L, false),
            P(uyluk, 0.08f * L, false),
            P(K(HumanBodyBones.RightUpperLeg, "Thigh.R"), 0.08f * L, false),
            P(diz, 0.06f * L, false),
            P(K(HumanBodyBones.RightLowerLeg, "Shin.R"), 0.06f * L, false),
            P(solAyak, 0.05f * L, false),
            P(sagAyak, 0.05f * L, false),
        };
        parcalar = System.Array.FindAll(parcalar, p => p.t != null);
    }

    static Parca P(Transform t, float r, bool govde) => new Parca { t = t, yaricap = r, govde = govde };

    Transform Bul(string ad)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == ad) return t;
        return null;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || kalca == null) return;

        Vector3 yerel = kalca.localPosition;
        Vector3 taban = yazildi && yerel == sonYazilan ? sonTaban : yerel;
        kalca.localPosition = taban;
        ustY = Mathf.Max(kalca.position.y, transform.position.y) + 0.6f;

        bool olu = yerde || (dusman != null && dusman.OlduMu);
        float hedef = olu ? OluHedef() : CanliHedef();
        hedef = Mathf.Clamp(hedef, -azamiIndirme, azamiKaldirma);
        if (!basladi)
        {
            kaldirma = hedef;
            basladi = true;
        }
        else
        {
            float sure = olu ? 0.06f : (hedef > kaldirma ? 0.05f : 0.3f);
            kaldirma += (hedef - kaldirma) * (1f - Mathf.Exp(-dt / sure));
        }

        Vector3 kayma = Vector3.up * kaldirma;
        if (kalca.parent != null) kayma = kalca.parent.InverseTransformVector(kayma);
        kalca.localPosition = taban + kayma;
        sonTaban = taban;
        sonYazilan = kalca.localPosition;
        yazildi = true;
    }

    float CanliHedef()
    {
        float enAlt = float.PositiveInfinity;
        for (int i = 0; i < ayaklar.Length; i++)
        {
            Transform a = ayaklar[i];
            if (a == null) continue;
            float zemin = Zemin(a.position);
            if (float.IsNaN(zemin)) continue;
            float taban = a.position.y - bilekYuksekligi;
            if (i < parmaklar.Length && parmaklar[i] != null) taban = Mathf.Min(taban, parmaklar[i].position.y - parmakYuksekligi);
            enAlt = Mathf.Min(enAlt, taban - zemin);
        }

        int no = Mathf.FloorToInt(Time.time / (pencere / KovaSayisi));
        if (no != kovaNo)
        {
            if (kovaNo < 0 || no - kovaNo >= KovaSayisi)
                for (int k = 0; k < KovaSayisi; k++) kovalar[k] = float.PositiveInfinity;
            else
                for (int k = kovaNo + 1; k <= no; k++) kovalar[Kova(k)] = float.PositiveInfinity;
            kovaNo = no;
        }
        kovalar[Kova(no)] = Mathf.Min(kovalar[Kova(no)], enAlt);

        float pencereEnAlt = float.PositiveInfinity;
        foreach (float k in kovalar) pencereEnAlt = Mathf.Min(pencereEnAlt, k);
        return float.IsInfinity(pencereEnAlt) ? kaldirma : -pencereEnAlt;
    }

    static int Kova(int no) => (no % KovaSayisi + KovaSayisi) % KovaSayisi;

    float OluHedef()
    {
        float govdeAciklik = float.PositiveInfinity, uzuvAciklik = float.PositiveInfinity;
        foreach (Parca p in parcalar)
        {
            float zemin = Zemin(p.t.position);
            if (float.IsNaN(zemin)) continue;
            float aciklik = p.t.position.y - p.yaricap - zemin;
            if (p.govde) govdeAciklik = Mathf.Min(govdeAciklik, aciklik);
            else uzuvAciklik = Mathf.Min(uzuvAciklik, aciklik);
        }
        if (float.IsInfinity(govdeAciklik) && float.IsInfinity(uzuvAciklik)) return kaldirma;
        float govdeIhtiyac = -govdeAciklik, uzuvIhtiyac = -uzuvAciklik;
        if (uzuvIhtiyac <= 0f) return Mathf.Max(govdeIhtiyac, uzuvIhtiyac);
        return Mathf.Max(govdeIhtiyac, Mathf.Min(uzuvIhtiyac, govdeIhtiyac + 0.06f), 0f);
    }

    float Zemin(Vector3 p)
    {
        Vector3 bas = new Vector3(p.x, Mathf.Max(ustY, p.y + 0.6f), p.z);
        int n = Physics.RaycastNonAlloc(bas, Vector3.down, tampon, bas.y - p.y + 2.5f, ~0, QueryTriggerInteraction.Ignore);
        float y = float.NaN, enYakin = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (tampon[i].collider is CharacterController) continue;
            if (tampon[i].distance < enYakin)
            {
                enYakin = tampon[i].distance;
                y = tampon[i].point.y;
            }
        }
        if (float.IsNaN(y) && NavMesh.SamplePosition(p, out NavMeshHit ag, 2f, NavMesh.AllAreas)) y = ag.position.y;
        return y;
    }
}
