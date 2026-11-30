using UnityEngine;
using UnityEngine.AI;

// zombilerin ayakları yere gömülüyordu, iskeleti zemine oturtuyor
[DefaultExecutionOrder(-50)]
public class ZeminOturtma : MonoBehaviour
{
    [Tooltip("En fazla kaldirma / indirme (metre).")]
    public float azamiKaldirma = 0.8f;
    // yürüme ağı siperin yanında 40+ cm yüksek kalabiliyor (Şehir batı jeneratörü)
    public float azamiIndirme = 0.6f;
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
    Animator anim;
    int sonDurum;
    Transform kalca;
    Transform[] ayaklar = new Transform[0], parmaklar = new Transform[0];
    Parca[] parcalar = new Parca[0];
    float bilekYuksekligi, parmakYuksekligi, basamak;

    const int KovaSayisi = 10;
    // ayak başına: klibin köke göre ayak tabanı (yürüme ağı / kök yükselip alçalınca pencere bayatlamasın)
    readonly float[,] kovalar = new float[2, KovaSayisi];
    int kovaNo = -1;

    float kaldirma, ustY;
    bool basladi, yazildi;
    Vector3 sonTaban, sonYazilan;

    static readonly RaycastHit[] tampon = new RaycastHit[12];

    void Start()
    {
        dusman = GetComponent<Dusman>();
        Animator an = GetComponentInChildren<Animator>();
        anim = an;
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
        basamak = Mathf.Max(0.3f, 0.2f * L);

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
        if (kalca == null) return;
        // zaman durunca (duraklatma, son mermi kamerası) Animator kalçayı yine yazıyor: son kaldırma yerinde kalsın, zombi 40 cm aşağı iniyordu
        if (dt <= 0f)
        {
            if (!yazildi) return;
            Vector3 y0 = kalca.localPosition;
            Vector3 t0 = y0 == sonYazilan ? sonTaban : y0;
            Vector3 k0 = Vector3.up * kaldirma;
            if (kalca.parent != null) k0 = kalca.parent.InverseTransformVector(k0);
            kalca.localPosition = t0 + k0;
            sonTaban = t0;
            sonYazilan = kalca.localPosition;
            return;
        }

        Vector3 yerel = kalca.localPosition;
        Vector3 taban = yazildi && yerel == sonYazilan ? sonTaban : yerel;
        kalca.localPosition = taban;
        ustY = Mathf.Max(kalca.position.y, transform.position.y) + 0.6f;

        bool olu = yerde || (dusman != null && dusman.OlduMu);
        // animasyon değişince (yürüyüşten vuruşa) eski adımların en altı beklenmesin, vururken havada kalıyordu
        if (!olu && anim != null)
        {
            int durum = anim.GetCurrentAnimatorStateInfo(0).fullPathHash;
            if (durum != sonDurum)
            {
                sonDurum = durum;
                kovaNo = -1;
            }
        }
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
        int no = Mathf.FloorToInt(Time.time / (pencere / KovaSayisi));
        if (no != kovaNo)
        {
            if (kovaNo < 0 || no - kovaNo >= KovaSayisi)
                for (int k = 0; k < KovaSayisi; k++) kovalar[0, k] = kovalar[1, k] = float.PositiveInfinity;
            else
                for (int k = kovaNo + 1; k <= no; k++) kovalar[0, Kova(k)] = kovalar[1, Kova(k)] = float.PositiveInfinity;
            kovaNo = no;
        }

        float kok = transform.position.y;
        float enAlt = float.PositiveInfinity;
        // önce iki ayağın ve kökün altındaki yüzeyler; en alçak üst yüzey "yer"
        int kokSayisi = Yuzeyler(transform.position, yuzeyler[2]);
        float yer = kokSayisi > 0 ? Max(yuzeyler[2], kokSayisi) : float.PositiveInfinity;
        int ayakSayisi = Mathf.Min(ayaklar.Length, 2);
        for (int i = 0; i < ayakSayisi; i++)
        {
            Transform a = ayaklar[i];
            yuzeySayisi[i] = 0;
            if (a == null) continue;
            float tb = a.position.y - bilekYuksekligi;
            if (i < parmaklar.Length && parmaklar[i] != null) tb = Mathf.Min(tb, parmaklar[i].position.y - parmakYuksekligi);
            ayakTabani[i] = tb;
            yuzeySayisi[i] = Yuzeyler(a.position, yuzeyler[i]);
            if (yuzeySayisi[i] > 0) yer = Mathf.Min(yer, Max(yuzeyler[i], yuzeySayisi[i]));
        }
        for (int i = 0; i < ayakSayisi; i++)
        {
            Transform a = ayaklar[i];
            if (a == null) continue;
            // ayak siperin / trafonun içine girince tepesi zemin sayılmasın: görünen tabandan ve "yer"den
            // bir basamaktan yüksek yüzey engeldir (yürüme ağı siperin yanında yüksekte kalınca da)
            float tavan = Mathf.Min(ayakTabani[i] + kaldirma, yer) + basamak;
            float zemin = Sec(yuzeyler[i], yuzeySayisi[i], tavan, yer + basamak);
            if (float.IsNaN(zemin) && NavMesh.SamplePosition(a.position, out NavMeshHit ag, 2f, NavMesh.AllAreas)) zemin = ag.position.y;
            // pencere boyunca bu ayağın köke göre en altı (basarkenki yeri), zemin ise şimdiki
            kovalar[i, Kova(no)] = Mathf.Min(kovalar[i, Kova(no)], ayakTabani[i] - kok);
            float basan = float.PositiveInfinity;
            for (int k = 0; k < KovaSayisi; k++) basan = Mathf.Min(basan, kovalar[i, k]);
            if (float.IsNaN(zemin)) continue;
            enAlt = Mathf.Min(enAlt, basan + kok - zemin);
        }
        return float.IsInfinity(enAlt) ? kaldirma : -enAlt;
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

    // sol ayak, sağ ayak, kök
    static readonly float[][] yuzeyler = { new float[12], new float[12], new float[12] };
    static readonly int[] yuzeySayisi = new int[2];
    static readonly float[] ayakTabani = new float[2];

    // noktanın altındaki yüzey yükseklikleri (çok aşağıdaki alt kat / taban düzlemi hariç)
    // 25.11: oyuncu (8) ve uzuv isabet kutuları (9) ışına hiç girmesin (yalnız atılıyorlardı, tampon doluyordu)
    static int ZeminMaskesi => ~((1 << 8) | (1 << Parcalanma.IsabetKatmani));

    int Yuzeyler(Vector3 p, float[] cikti)
    {
        Vector3 bas = new Vector3(p.x, Mathf.Max(ustY, p.y + 0.6f), p.z);
        int n = Physics.RaycastNonAlloc(bas, Vector3.down, tampon, bas.y - p.y + 2.5f, ZeminMaskesi, QueryTriggerInteraction.Ignore);
        float dip = transform.position.y - 0.8f;
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            if (Atla(tampon[i].collider) || tampon[i].point.y < dip) continue;
            cikti[k++] = tampon[i].point.y;
        }
        return k;
    }

    // karakter kapsülleri ve yerde yuvarlanan kopmuş uzuvlar (Ignore Raycast katmanında, rigidbody'li) zemin sayılmaz
    // zombilerin uzuv isabet kutuları (ZombiIsabet) da
    static bool Atla(Collider c) => c is CharacterController || c.gameObject.layer == Parcalanma.IsabetKatmani || (c.gameObject.layer == 2 && c.attachedRigidbody != null);

    static float Max(float[] d, int n)
    {
        float m = float.NegativeInfinity;
        for (int i = 0; i < n; i++) m = Mathf.Max(m, d[i]);
        return m;
    }

    // tavanın altındaki en yüksek yüzey; hepsi üstteyse (ayak gömülmüş) sınırı aşmayan en alçağı
    static float Sec(float[] d, int n, float tavan, float sinir)
    {
        float alti = float.NegativeInfinity, ustu = float.PositiveInfinity;
        for (int i = 0; i < n; i++)
        {
            if (d[i] <= tavan) alti = Mathf.Max(alti, d[i]);
            else if (d[i] <= sinir) ustu = Mathf.Min(ustu, d[i]);
        }
        if (!float.IsNegativeInfinity(alti)) return alti;
        return float.IsPositiveInfinity(ustu) ? float.NaN : ustu;
    }

    float Zemin(Vector3 p)
    {
        Vector3 bas = new Vector3(p.x, Mathf.Max(ustY, p.y + 0.6f), p.z);
        int n = Physics.RaycastNonAlloc(bas, Vector3.down, tampon, bas.y - p.y + 2.5f, ZeminMaskesi, QueryTriggerInteraction.Ignore);
        float y = float.NaN, enYakin = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (Atla(tampon[i].collider)) continue;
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
