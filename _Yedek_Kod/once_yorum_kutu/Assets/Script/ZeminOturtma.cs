using UnityEngine;
using UnityEngine.AI;

// Zombileri gorunen zemine oturtur. Mixamo animasyonlari farkli boy / oranlardaki modellere aktarilirken govde
// yuksekligi kaynak karakterinkinden geliyor (klip ayari "Original"): yururken Pumpkinhulk'un ayaklari 18-48 cm,
// Parasite / Zombiegirl / Girlscout'unkiler 5-20 cm zeminin icindeydi; olunce bazilarinin kalcasi, basi gomuluyordu.
// Animator'dan sonra tum iskelet (kalca kemigi) dikey kaydirilir:
//  - canliyken: son ~1 sn'deki en alttaki ayak tabani zemine degecek kadar (adim salinimi ve kosu sicramasi korunur),
//  - olurken / olunce: govde zemine gomulmeyecek, kol / bacaklar da mumkunse ustte kalacak kadar.
// Zemin her ayagin / kemigin altindan isinla olculur (kaldirim, egim). Yalnizca goruntu: ajan, carpistirici ve oyun
// mantigi degismez. Dusman.Start ekler.
[DefaultExecutionOrder(-50)]   // SarkacKemikler'den once: sallanan parcalar kaydirilmis pozdan simule edilir
public class ZeminOturtma : MonoBehaviour
{
    [Tooltip("En fazla kaldirma / indirme (metre).")]
    public float azamiKaldirma = 0.8f;
    public float azamiIndirme = 0.3f;
    [Tooltip("Canliyken izlenen sure (sn): bu suredeki en alttaki ayak tabani zemine oturur.")]
    public float pencere = 1.4f;

    struct Parca
    {
        public Transform t;
        public float yaricap;   // eklem merkezinden yuzeye (metre)
        public bool govde;      // kalca, omurga, gogus, bas: zemine kesinlikle girmez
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
        // Bilek ekleminin tabandan yuksekligi; parmak kemigi olmayan iskelette (boss) bilek biraz daha yuksekte sayilir.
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
        if (dt <= 0f || kalca == null) return;   // duraklatma: kalca son yazilan yerde kalir

        // Animator bu kare kalcayi yazmadiysa (ekran disinda culling) eski kaydirmanin ustune bir daha ekleme.
        Vector3 yerel = kalca.localPosition;
        Vector3 taban = yazildi && yerel == sonYazilan ? sonTaban : yerel;
        kalca.localPosition = taban;   // olcum kaydirilmamis pozda
        ustY = Mathf.Max(kalca.position.y, transform.position.y) + 0.6f;

        bool olu = dusman != null && dusman.OlduMu;
        float hedef = olu ? OluHedef() : CanliHedef();
        hedef = Mathf.Clamp(hedef, -azamiIndirme, azamiKaldirma);
        if (!basladi)
        {
            kaldirma = hedef;
            basladi = true;
        }
        else
        {
            // batma hemen giderilir (kaldirma hizli), indirme yavas: adim aralarinda titremez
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

    // Canli: son "pencere" saniyedeki en alttaki ayak tabani zemine (0) gelsin. Zaman kovalariyla kayan en kucuk.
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
            // yeni zaman dilimlerine gecildi: o dilimlerin kovalari bosaltilir (ilk karede / uzun aradan sonra hepsi)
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

    // Olu: govde kesinlikle ustte; uzuvlar da mumkunse ustte ama govdeyi 6 cm'den fazla havaya kaldirmadan.
    // Hicbir yer degmiyorsa (havada kalmis) en alttaki yer degene kadar indirilir; bir uzuv zemine girmisse
    // govde asagi itilmez.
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

    // Noktanin altindaki zemin yuksekligi; zombi / oyuncu kapsulleri (CharacterController) ve tetikleyiciler sayilmaz.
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
        // Carpistiricisi olmayan zemin (Karantina'daki avlu cimeni gibi): yurume agi (NavMesh) yuzeyi.
        if (float.IsNaN(y) && NavMesh.SamplePosition(p, out NavMeshHit ag, 2f, NavMesh.AllAreas)) y = ag.position.y;
        return y;
    }
}
