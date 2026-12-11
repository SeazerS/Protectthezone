using System.Collections;
using StarterAssets;
using UnityEngine;

// bombacı asker: göğsünde bomba taşır, canı yarıya inince dişiyle pimi çekip bombayı havaya kaldırır ve jeneratöre koşar.
// vurulursa bomba elinden düşüp patlar (yanındakileri de götürür); jeneratöre varırsa dibine bırakır
[DefaultExecutionOrder(210)]
public class BombaciAsker : MonoBehaviour
{
    static PhysicMaterial askerBombaFizik;
    [Header("Esik")]
    [Tooltip("Can, maksimumun bu yuzdesinin altina inince pimi ceker.")]
    [Range(0.05f, 0.95f)] public float esikYuzde = 0.5f;

    [Header("Kosu")]
    [Tooltip("Pimi cektikten sonra kendi normal hizina gore kac kat hizli kosar.")]
    public float kosmaHizCarpani = 2.3f;
    [Tooltip("Kosu klibinin animasyon hizi.")]
    public float kosuAnimHizi = 1.15f;
    [Tooltip("Animator'daki kosu bool parametresi (Soldier.controller, BombaciKurulum ekliyor).")]
    public string kosmaBoolu = "Kos";

    [Header("Bomba")]
    [Tooltip("Bombanin boyu (m).")]
    public float bombaBoyu = 0.115f;
    public float patlamaYaricapi = 5.5f;
    [Tooltip("Vurulup elinden dusen bombanin patlamasina kadar (sn).")]
    public float dusmeFitili = 1.6f;
    [Tooltip("Jeneratorun dibine biraktigi bombanin patlamasina kadar (sn).")]
    public float birakmaFitili = 1.1f;
    [Tooltip("Jeneratore biraktigi bomba: savunmaya kendi vurusunun bu kati hasar.")]
    public float birakmaHasarKati = 3f;
    [Tooltip("Vurulup jeneratorun dibinde dusen bomba: vurusunun bu kati.")]
    public float dusmeHasarKati = 1f;

    [Header("Ses")]
    [Tooltip("Pimi cekerken kukreme (bos = yok). BombaciKurulum izci kizin cigligini koyuyor.")]
    public AudioClip kukreme;
    public float kukremePerdesi = 0.74f;

    // pimi çekme sırası (sn): göğse uzan, bombayı al, ağza götür, pimi dişle çek, havaya kaldır, koş
    const float UzanSonu = 0.3f, PimAni = 0.52f, AgizSonu = 0.62f, KaldirSonu = 0.95f;
    // göğüsteki bomba: göğüs kemiğinden zombinin sağ / yukarı / ileri ekseninde (m)
    static readonly Vector3 GogusOfseti = new Vector3(-0.12f, 0.04f, 0.15f);
    // insansı sağ elde (işaret - serçe) x (orta parmak) elin sırtına bakar
    const float AvucYonu = -1f;
    static readonly Color Kizil = new Color(1f, 0.06f, 0.02f);
    static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");

    enum Durum { Bos, Cekiyor, Kosuyor, Birakiyor, Birakti }
    // jeneratöre varınca kolu indirip bombayı dibine koyar
    const float BirakmaSuresi = 0.35f;
    float birakmaBas;
    Vector3 birakmaKonum, dipNokta;
    Durum durum;

    Dusman d;
    Animator an;
    Transform gogus, kafa, sagEl, sagOrta, sagIsaret, sagSerce, sagOmuz;
    // işaret, orta, yüzük, serçe: kök / orta / uç boğum
    readonly Transform[][] parmaklar = new Transform[4][];
    static readonly float[] Kivrim = { 12f, 55f, 85f };
    Transform bomba, pimKok;
    Renderer govdeR;
    Material parlak;
    Light isik;
    bool kuruldu, bekliyor, elde, pimCekildi, kosVar;
    float bas, ikAgirlik, olcek = 1f, elAlma = -1f;
    Vector3 ikHedef, dirsekHedef, kafaYerel, omuzYerel, gogusYerel;
    Vector3 elKonum, elHiz, sonKonum;
    Quaternion sonDonus, almaDonus;
    Vector3 almaKonum;

    public bool PimCekildi => pimCekildi;
    // pim çekme / bombayı taşıma sürüyor: ZombiYuruyus gövde ve kol katmanını bu sırada uygulamaz
    public bool Mesgul => durum != Durum.Bos && durum != Durum.Birakti;

    void Awake()
    {
        d = GetComponent<Dusman>();
        an = GetComponent<Animator>();
        if (an != null && an.isHuman)
        {
            gogus = an.GetBoneTransform(HumanBodyBones.UpperChest);
            if (gogus == null) gogus = an.GetBoneTransform(HumanBodyBones.Chest);
            if (gogus == null) gogus = an.GetBoneTransform(HumanBodyBones.Spine);
            kafa = an.GetBoneTransform(HumanBodyBones.Head);
            sagEl = an.GetBoneTransform(HumanBodyBones.RightHand);
            sagOrta = an.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            sagIsaret = an.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            sagSerce = an.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            sagOmuz = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
            var b = new[,]
            {
                { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
                { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
                { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
                { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal },
            };
            for (int i = 0; i < 4; i++)
                parmaklar[i] = new[] { an.GetBoneTransform(b[i, 0]), an.GetBoneTransform(b[i, 1]), an.GetBoneTransform(b[i, 2]) };
            foreach (var p in an.parameters)
                if (p.type == AnimatorControllerParameterType.Bool && p.name == kosmaBoolu) kosVar = true;
        }
    }

    // girişteki zombilerde Dusman yok: bomba sadece göğüste durur
    void OnEnable() { if (d != null) { d.CanDegisti += CanDegisti; d.Oldu += Oldu; } }
    void OnDisable() { if (d != null) { d.CanDegisti -= CanDegisti; d.Oldu -= Oldu; } }

    void OnDestroy()
    {
        if (parlak != null) Destroy(parlak);
        // pimi çekemeden öldüyse elden ayrılmış sönük bomba cesetle birlikte silinsin (sahnede kalıyordu)
        if (bomba != null) Destroy(bomba.gameObject);
    }

    void CanDegisti(float can, float azami)
    {
        if (durum != Durum.Bos || bekliyor || d.OlduMu || azami <= 0f || can <= 0f) return;
        // hemen değil, kare sonunda: pompalının saçmaları birlikte
        if (can / azami < esikYuzde) bekliyor = true;
    }

    void Oldu()
    {
        if (pimCekildi && durum != Durum.Birakti) Birak(false);
        ikAgirlik = 0f;
    }

    // ---------------------------------------------------------------- bomba modeli
    void Kur()
    {
        kuruldu = true;
        if (gogus == null) return;
        var kalip = Resources.Load<GameObject>("BombaKollari");
        Transform govdeK = kalip != null ? Bul(kalip.transform, "ElBombasi") : null;
        Transform pimK = kalip != null ? Bul(kalip.transform, "Pim") : null;
        var gmf = govdeK != null ? govdeK.GetComponent<MeshFilter>() : null;
        var gmr = govdeK != null ? govdeK.GetComponent<MeshRenderer>() : null;
        if (gmf == null || gmf.sharedMesh == null || gmr == null) return;

        olcek = Mathf.Abs(transform.lossyScale.y);
        Bounds b = gmf.sharedMesh.bounds;
        // modelin uzun ekseni z, tapa +z'de
        float s = bombaBoyu * olcek / Mathf.Max(1e-5f, b.size.z);
        bomba = new GameObject("AskerBombasi").transform;
        var govde = new GameObject("Govde").transform;
        govde.SetParent(bomba, false);
        govde.localScale = Vector3.one * s;
        govde.localPosition = -b.center * s;
        govde.gameObject.AddComponent<MeshFilter>().sharedMesh = gmf.sharedMesh;
        govdeR = govde.gameObject.AddComponent<MeshRenderer>();
        govdeR.sharedMaterials = gmr.sharedMaterials;

        var pmf = pimK != null ? pimK.GetComponent<MeshFilter>() : null;
        var pmr = pimK != null ? pimK.GetComponent<MeshRenderer>() : null;
        if (pmf != null && pmf.sharedMesh != null && pmr != null)
        {
            Vector3 pm = pmf.sharedMesh.bounds.center;
            pimKok = new GameObject("Pim").transform;
            pimKok.SetParent(bomba, false);
            pimKok.localPosition = (pm - b.center) * s;
            var pim = new GameObject("PimModel").transform;
            pim.SetParent(pimKok, false);
            pim.localScale = Vector3.one * s;
            pim.localPosition = -pm * s;
            pim.gameObject.AddComponent<MeshFilter>().sharedMesh = pmf.sharedMesh;
            pim.gameObject.AddComponent<MeshRenderer>().sharedMaterials = pmr.sharedMaterials;
        }

        isik = new GameObject("Isik").AddComponent<Light>();
        isik.transform.SetParent(bomba, false);
        isik.transform.localPosition = new Vector3(0f, 0f, bombaBoyu * olcek * 0.3f);
        isik.type = LightType.Point;
        isik.color = new Color(1f, 0.16f, 0.06f);
        isik.range = 0.9f * olcek;
        isik.shadows = LightShadows.None;
        isik.intensity = 0f;
        isik.enabled = false;

        // göğüs askısında: tapa yukarı, pim halkası dışarı
        Vector3 f = transform.forward, r = transform.right;
        bomba.SetPositionAndRotation(
            gogus.position + (r * GogusOfseti.x + Vector3.up * GogusOfseti.y + f * GogusOfseti.z) * olcek,
            Quaternion.LookRotation(Vector3.up, f));
        bomba.SetParent(gogus, true);
    }

    static Transform Bul(Transform t, string ad)
    {
        if (t.name == ad) return t;
        foreach (Transform c in t) { var x = Bul(c, ad); if (x != null) return x; }
        return null;
    }

    // ---------------------------------------------------------------- akış
    void Update()
    {
        if (d == null || an == null) return;
        if (durum == Durum.Bos) return;
        // boss videosunda donmuşken pim / koşu sırası da bekler
        if (d.Donuk) { bas += Time.deltaTime; birakmaBas += Time.deltaTime; elAlma += Time.deltaTime; return; }
        float t = Time.time - bas;
        // pimi çekemeden öldü: bomba elinde sönük kalır
        if (d.OlduMu) { ikAgirlik = 0f; return; }

        if (durum == Durum.Cekiyor)
        {
            if (!elde && t >= UzanSonu) EleAl();
            if (!pimCekildi && t >= PimAni) PimiCek();
            // jeneratörün dibindeyken çektiyse koşmadan bırakır
            if (pimCekildi && d.VuruyorMu) BirakmayaBasla();
            else if (t >= KaldirSonu) KosuyaGec();
        }
        else if (durum == Durum.Kosuyor && d.VuruyorMu) BirakmayaBasla();

        if (durum == Durum.Birakti)
        {
            ikAgirlik = Mathf.MoveTowards(ikAgirlik, 0f, Time.deltaTime * 4f);
            return;
        }
        if (durum == Durum.Birakiyor)
        {
            float tb = Time.time - birakmaBas;
            if (tb >= BirakmaSuresi) { Birak(true); return; }
            ikAgirlik = 1f;
            ikHedef = Vector3.Lerp(birakmaKonum, dipNokta + Vector3.up * 0.3f * olcek, Yumusak(tb / BirakmaSuresi));
            Parilti(t);
            return;
        }
        IkHesapla(t);
        Parilti(t);
    }

    void BirakmayaBasla()
    {
        durum = Durum.Birakiyor;
        birakmaBas = Time.time;
        birakmaKonum = sagEl.position;
        // jeneratörün dibi, zombinin olduğu taraf, zombinin ayak hizası
        Vector3 y = EnYakinSavunma(transform.position + Vector3.up * 0.5f * olcek, out _);
        Vector3 yon = transform.position - y;
        yon.y = 0f;
        dipNokta = y + (yon.sqrMagnitude > 1e-4f ? yon.normalized : -transform.forward) * 0.3f * olcek;
        dipNokta.y = transform.position.y;
        // jeneratörün dibinde koşmasın, yerinde vursun
        if (kosVar) an.SetBool(kosmaBoolu, false);
        d.sabitAnimHizi = 0f;
    }

    void Basla()
    {
        if (bomba == null || sagEl == null) return;
        durum = Durum.Cekiyor;
        bas = Time.time;
        gogusYerel = transform.InverseTransformPoint(bomba.position);
    }

    void EleAl()
    {
        elde = true;
        bomba.SetParent(null, true);
        almaKonum = bomba.position;
        almaDonus = bomba.rotation;
        elAlma = Time.time;
    }

    void PimiCek()
    {
        pimCekildi = true;
        Vector3 agiz = bomba.position;
        if (pimKok != null)
        {
            // pim dişte kalır, sonra yere düşer
            pimKok.SetParent(null, true);
            pimKok.gameObject.layer = 2;
            foreach (Transform c in pimKok) c.gameObject.layer = 2;
            var rb = pimKok.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.maxDepenetrationVelocity = 1f;
            rb.velocity = (transform.right * 0.6f + transform.forward * 0.8f + Vector3.up * 1.2f) * olcek;
            rb.angularVelocity = Random.insideUnitSphere * 20f;
            var c2 = pimKok.gameObject.AddComponent<SphereCollider>();
            c2.radius = 0.012f * olcek;
            OyuncuyuYoksay(c2);
            Destroy(pimKok.gameObject, 4f);
            pimKok = null;
        }
        var kut = SesKutuphanesi.Al();
        if (kut != null) SesCalar.Cal(kut.bombaPim, agiz, 1f, 0.95f, 1.05f, 2f, 30f);
        if (kukreme != null && kafa != null) SesCalar.Cal(kukreme, kafa.position, 0.9f, kukremePerdesi * 0.97f, kukremePerdesi * 1.03f, 3f, 45f);

        // tapa kızıl parlar: göğüsteki bomba ışık saçmasın, sadece pim çekilince
        if (govdeR != null)
        {
            parlak = new Material(govdeR.sharedMaterial);
            parlak.EnableKeyword("_EMISSION");
            govdeR.sharedMaterial = parlak;
        }
        if (isik != null) isik.enabled = true;

        GeriBildirimHUD.DunyaYazisi(d.KafaUstu, "<b>" + Dil.T("PİM ÇEKİLDİ") + "</b>", new Color(1f, 0.3f, 0.22f));
        GeriBildirimHUD.IpucuGoster("bombaci", Dil.T("BOMBACI"), Dil.T("pimi çekti: jeneratöre varmadan indir, bombası düştüğü yerde patlar"), 3, 5f);
    }

    void KosuyaGec()
    {
        durum = Durum.Kosuyor;
        if (d.OlduMu) return;
        if (kosVar) an.SetBool(kosmaBoolu, true);
        d.sabitAnimHizi = kosuAnimHizi;
        d.DisaridanHizUygula(kosmaHizCarpani);
        // hırıltısı hızlanıp yükselir
        foreach (var k in GetComponents<AudioSource>())
        {
            if (!k.loop) continue;
            k.pitch *= 1.12f;
            k.volume = Mathf.Min(1f, k.volume * 1.3f);
        }
    }

    // ---------------------------------------------------------------- bırakma
    void Birak(bool jenerator)
    {
        if (durum == Durum.Birakti || bomba == null) return;
        durum = Durum.Birakti;
        if (!elde) EleAl();

        Transform b = bomba;
        bomba = null;
        b.SetParent(null, true);
        b.position = sonKonum;
        b.rotation = sonDonus;
        b.gameObject.layer = 2;
        foreach (Transform c in b.GetComponentsInChildren<Transform>()) c.gameObject.layer = 2;

        var rb = b.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.45f;
        rb.drag = 0.5f;
        rb.angularDrag = 3f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.maxDepenetrationVelocity = 2f;
        var sc = b.gameObject.AddComponent<SphereCollider>();
        sc.radius = bombaBoyu * olcek * 0.32f;
        if (askerBombaFizik == null) askerBombaFizik = new PhysicMaterial("AskerBombasi") { dynamicFriction = 0.8f, staticFriction = 0.8f, bounciness = 0.2f };
        sc.material = askerBombaFizik;
        OyuncuyuYoksay(sc);

        // jeneratöre bırakırken dibine bırakır
        Vector3 hiz = jenerator ? (dipNokta - b.position) * 2f : elHiz * 0.3f;
        rb.velocity = Vector3.ClampMagnitude(hiz, 6f);
        rb.angularVelocity = Random.insideUnitSphere * 6f;

        var f = b.gameObject.AddComponent<Fitil>();
        f.patlamaAni = Time.time + (jenerator ? birakmaFitili : dusmeFitili);
        f.sure = jenerator ? birakmaFitili : dusmeFitili;
        f.yaricap = patlamaYaricapi * olcek;
        f.savunmaHasari = d.dusmanPower * (jenerator ? birakmaHasarKati : dusmeHasarKati);
        f.kredi = !jenerator;
        f.parlak = parlak;
        f.isik = isik;
        f.tapa = bombaBoyu * olcek * 0.5f;
        f.olcek = olcek;
        parlak = null;
        isik = null;
    }

    static Collider[] oyuncuCarpistiricilari;

    static void OyuncuyuYoksay(Collider c)
    {
        if (oyuncuCarpistiricilari == null || oyuncuCarpistiricilari.Length == 0 || oyuncuCarpistiricilari[0] == null)
        {
            var fps = FindObjectOfType<FirstPersonController>();
            oyuncuCarpistiricilari = fps != null ? fps.GetComponentsInChildren<Collider>(true) : new Collider[0];
        }
        foreach (var o in oyuncuCarpistiricilari) if (o != null) Physics.IgnoreCollision(c, o, true);
    }

    static Vector3 EnYakinSavunma(Vector3 p, out SavunmaNoktasi en)
    {
        en = null;
        Vector3 yer = p;
        float enAz = float.MaxValue;
        foreach (var s in SavunmaNoktasi.Hepsi)
        {
            if (s == null) continue;
            Vector3 y = s.YuzeyNoktasi(p);
            float m = (y - p).sqrMagnitude;
            if (m < enAz) { enAz = m; yer = y; en = s; }
        }
        return yer;
    }

    // ---------------------------------------------------------------- kol (IK) ve bomba yeri
    void IkHesapla(float t)
    {
        Vector3 f = transform.forward, r = transform.right, u = Vector3.up;
        float o = olcek;
        Vector3 kafaW = transform.TransformPoint(kafaYerel);
        Vector3 omuzW = transform.TransformPoint(omuzYerel);
        Vector3 gogusW = transform.TransformPoint(gogusYerel) + r * 0.04f * o - u * 0.05f * o;
        Vector3 agizW = kafaW + f * 0.17f * o - u * 0.12f * o + r * 0.03f * o;
        Vector3 kaldirW = kafaW + u * 0.26f * o + f * 0.1f * o + r * 0.17f * o;

        float w;
        if (t < UzanSonu)
        {
            w = Yumusak(t / UzanSonu);
            ikHedef = gogusW;
        }
        else if (t < AgizSonu)
        {
            w = 1f;
            ikHedef = Vector3.Lerp(gogusW, agizW, Yumusak((t - UzanSonu) / (AgizSonu - UzanSonu)));
        }
        else if (t < KaldirSonu)
        {
            w = 1f;
            ikHedef = Vector3.Lerp(agizW, kaldirW, Yumusak((t - AgizSonu) / (KaldirSonu - AgizSonu)));
        }
        else
        {
            // koşarken bomba havada sallanır
            w = 0.92f;
            ikHedef = kaldirW + u * (0.03f * Mathf.Sin(Time.time * 10f)) * o + f * (0.04f * Mathf.Sin(Time.time * 5f)) * o;
        }
        ikAgirlik = d.OlduMu ? 0f : w;
        bool yukarda = t >= AgizSonu;
        dirsekHedef = omuzW + r * 0.42f * o + (yukarda ? u * 0.02f : -u * 0.25f) * o - f * 0.12f * o;
    }

    static float Yumusak(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void OnAnimatorIK(int katman)
    {
        if (an == null || katman != 0) return;
        float w = durum == Durum.Bos ? 0f : ikAgirlik;
        an.SetIKPositionWeight(AvatarIKGoal.RightHand, w);
        an.SetIKHintPositionWeight(AvatarIKHint.RightElbow, w * 0.7f);
        if (w <= 0f) return;
        an.SetIKPosition(AvatarIKGoal.RightHand, ikHedef);
        an.SetIKHintPosition(AvatarIKHint.RightElbow, dirsekHedef);
    }

    void LateUpdate()
    {
        if (!kuruldu) Kur();
        if (bekliyor)
        {
            bekliyor = false;
            if (durum == Durum.Bos && d != null && !d.OlduMu) Basla();
        }
        if (kafa != null) kafaYerel = transform.InverseTransformPoint(kafa.position);
        if (sagOmuz != null) omuzYerel = transform.InverseTransformPoint(sagOmuz.position);
        if (bomba == null) return;

        if (elde && sagEl != null)
        {
            // kol koptuysa (Parcalanma kemiği söndürür) bomba düşer
            if (Mathf.Abs(sagEl.lossyScale.x) < 0.01f * olcek)
            {
                if (pimCekildi) Birak(false);
                else { durum = Durum.Bos; elde = false; ikAgirlik = 0f; Dusur(); }
                return;
            }
            float k = Yumusak((Time.time - elAlma) / 0.12f);
            // avuç bombayı tutacak yöne döner, parmaklar kapanır (ölünce animasyona kalır)
            float w = d != null && !d.OlduMu && durum != Durum.Bos ? Mathf.Min(ikAgirlik, 1f) : 0f;
            ElDuzelt(w, Time.time - bas);
            Parmaklar(w * k);
            AvucPozu(out Vector3 p, out Quaternion q);
            bomba.SetPositionAndRotation(Vector3.Lerp(almaKonum, p, k), Quaternion.Slerp(almaDonus, q, k));
        }

        float dt = Mathf.Max(1e-4f, Time.deltaTime);
        elHiz = Vector3.Lerp(elHiz, (bomba.position - elKonum) / dt, 0.5f);
        elKonum = bomba.position;
        sonKonum = bomba.position;
        sonDonus = bomba.rotation;
    }

    // avucun baktığı yön
    Vector3 AvucNormali()
    {
        Vector3 parmak = sagOrta != null ? sagOrta.position - sagEl.position : sagEl.up;
        Vector3 yan = sagIsaret != null && sagSerce != null ? sagIsaret.position - sagSerce.position : transform.right;
        return Vector3.Cross(yan, parmak).normalized * AvucYonu;
    }

    // tapa parmaklar yönünde, bomba avucun içinde
    void AvucPozu(out Vector3 p, out Quaternion q)
    {
        Vector3 parmak = sagOrta != null ? sagOrta.position - sagEl.position : sagEl.up * 0.09f * olcek;
        Vector3 normal = AvucNormali();
        p = sagEl.position + parmak * 0.55f + normal * bombaBoyu * olcek * 0.36f;
        q = Quaternion.LookRotation(parmak.normalized, -normal);
    }

    // ağza götürürken avuç yüze, havadayken öne bakar; parmaklar (tapa) yukarı
    void ElDuzelt(float w, float t)
    {
        if (w <= 0f || sagOrta == null || sagIsaret == null || sagSerce == null) return;
        Vector3 f = transform.forward, u = Vector3.up;
        Vector3 ist = t < AgizSonu ? -f : Vector3.Slerp(-f, (f + u * 0.35f).normalized, Yumusak((t - AgizSonu) / (KaldirSonu - AgizSonu)));
        Quaternion q = Quaternion.FromToRotation(AvucNormali(), ist);
        sagEl.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * sagEl.rotation;
        if (t < UzanSonu) return;
        Vector3 p = Vector3.ProjectOnPlane(sagOrta.position - sagEl.position, ist);
        Vector3 pIst = Vector3.ProjectOnPlane(u, ist);
        if (p.sqrMagnitude < 1e-8f || pIst.sqrMagnitude < 1e-8f) return;
        Quaternion q2 = Quaternion.FromToRotation(p, pIst);
        sagEl.rotation = Quaternion.Slerp(Quaternion.identity, q2, w * Yumusak((t - UzanSonu) / 0.2f)) * sagEl.rotation;
    }

    // parmaklar bombanın üstüne kapanır
    void Parmaklar(float w)
    {
        if (w <= 0f || sagOrta == null) return;
        Vector3 n = AvucNormali();
        Vector3 fp = (sagOrta.position - sagEl.position).normalized;
        foreach (var zincir in parmaklar)
        {
            if (zincir == null) continue;
            for (int k = 0; k < 3; k++)
            {
                Transform b = zincir[k];
                if (b == null) break;
                Transform c = k < 2 ? zincir[k + 1] : (b.childCount > 0 ? b.GetChild(0) : null);
                if (c == null) break;
                Vector3 yon = c.position - b.position;
                if (yon.sqrMagnitude < 1e-8f) break;
                float a = Kivrim[k] * Mathf.Deg2Rad;
                Quaternion q = Quaternion.FromToRotation(yon.normalized, fp * Mathf.Cos(a) + n * Mathf.Sin(a));
                b.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * b.rotation;
            }
        }
    }

    // pim çekilmeden kolu koptu: bomba sönük düşer
    void Dusur()
    {
        Transform b = bomba;
        bomba = null;
        b.SetParent(null, true);
        b.position = sonKonum;
        b.rotation = sonDonus;
        b.gameObject.layer = 2;
        foreach (Transform c in b.GetComponentsInChildren<Transform>()) c.gameObject.layer = 2;
        var rb = b.gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.45f;
        rb.maxDepenetrationVelocity = 2f;
        var sc = b.gameObject.AddComponent<SphereCollider>();
        sc.radius = bombaBoyu * olcek * 0.32f;
        OyuncuyuYoksay(sc);
        Destroy(b.gameObject, 6f);
    }

    // elde tutarken tapa yavaş nabızla kızarır
    void Parilti(float t)
    {
        if (!pimCekildi) return;
        float n = 0.5f + 0.5f * Mathf.Sin((t - PimAni) * Mathf.PI * 2f * 1.6f);
        if (isik != null) isik.intensity = 0.1f + 0.2f * n;
        if (parlak != null) parlak.SetColor(EmisyonId, Kizil * (0.25f + 0.55f * n));
    }

    // ---------------------------------------------------------------- yerdeki bomba: fitil yanar, patlar
    sealed class Fitil : MonoBehaviour
    {
        public float patlamaAni, sure, yaricap, savunmaHasari, tapa, olcek = 1f;
        public bool kredi;
        public Material parlak;
        public Light isik;

        ParticleSystem kivilcim;
        AudioSource tis;
        float sonSekme;
        bool patladi;

        void Start()
        {
            // yerde kızıl ışık halkası uzaktan seçilsin
            if (isik != null) isik.range = 2.5f * olcek;
            kivilcim = KivilcimKur();
            var ayar = EtkilesimAyarlari.Al();
            if (ayar != null && ayar.tislama != null)
            {
                tis = SesCalar.DonguKaynagi(gameObject, ayar.tislama, 0.5f, true);
                tis.pitch = 1.55f;
                tis.minDistance = 1.5f;
                tis.maxDistance = 25f;
                tis.Play();
            }
        }

        ParticleSystem KivilcimKur()
        {
            // boss girişindeki kıvılcım malzemesi
            Material m = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
            if (m == null) return null;
            var go = new GameObject("FitilKivilcimi");
            go.layer = 2;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, tapa);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var ana = ps.main;
            ana.duration = 1f;
            ana.loop = true;
            ana.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            ana.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            ana.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            ana.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.4f), new Color(1f, 0.4f, 0.12f));
            ana.gravityModifier = 0.6f;
            ana.simulationSpace = ParticleSystemSimulationSpace.World;
            ana.maxParticles = 80;
            ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var em = ps.emission;
            em.rateOverTime = 55f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 35f;
            sh.radius = 0.005f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.5f;
            ps.Play();
            return ps;
        }

        void Update()
        {
            if (patladi) return;
            // boss videosunda fitil de bekler
            if (Dusman.DunyaDonuk) { patlamaAni += Time.deltaTime; return; }
            float kalan = patlamaAni - Time.time;
            if (kalan <= 0f) { Patla(); return; }
            // patlamaya yaklaştıkça hızlanan kızıl yanıp sönme
            float u = 1f - Mathf.Clamp01(kalan / Mathf.Max(0.1f, sure));
            float faz = Mathf.Sin(Time.time * Mathf.PI * 2f * Mathf.Lerp(3f, 12f, u * u));
            float n = faz > 0f ? 1f : 0.15f;
            if (isik != null) isik.intensity = n * Mathf.Lerp(1.5f, 3f, u);
            if (parlak != null) parlak.SetColor(EmisyonId, Kizil * (0.15f + 0.85f * n));
        }

        void OnCollisionEnter(Collision c)
        {
            float hiz = c.relativeVelocity.magnitude;
            if (hiz < 1.2f || Time.time - sonSekme < 0.08f || patladi) return;
            sonSekme = Time.time;
            var kut = SesKutuphanesi.Al();
            if (kut != null) SesCalar.Cal(kut.bombaSekme, transform.position, Mathf.Clamp(hiz / 9f, 0.15f, 1f), 0.9f, 1.1f, 2f, 40f);
        }

        void OnDestroy()
        {
            if (parlak != null) Destroy(parlak);
        }

        void Patla()
        {
            patladi = true;
            Vector3 merkez = transform.position + Vector3.up * 0.15f;
            if (tis != null) tis.Stop();
            if (kivilcim != null) kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // oyuncunun bombasının patlaması ve sesi
            var gm = GameManager.Instance;
            var gr = gm != null && gm.Granate != null ? gm.Granate.GetComponent<Granate>() : null;
            if (gr != null && gr.BigExplosion != null)
            {
                var ps = Instantiate(gr.BigExplosion, merkez, gr.BigExplosion.transform.rotation);
                ps.Play();
                Destroy(ps.gameObject, 8f);
            }
            var kut = SesKutuphanesi.Al();
            if (kut != null) SesCalar.Cal(kut.bombaPatlamasi, merkez, 1f, 0.95f, 1.05f, 14f, 180f);
            if (BombaAtici.Instance != null) BombaAtici.Instance.PatlamaSarsintisi(merkez);
            // 08.12: yarıçaptaki oyuncu kısa süre sersemler (oyuncunun bombasıyla aynı kural)
            Patlama.OyuncuSersem(merkez, yaricap, true);

            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            var kendi = GetComponent<Rigidbody>();
            if (kendi != null) kendi.isKinematic = true;
            if (isik != null) isik.enabled = false;
            Physics.SyncTransforms();

            int olen = 0;
            foreach (var z in Dusman.Hepsi.ToArray())
            {
                if (z == null || z.OlduMu) continue;
                float uzak = Vector3.Distance(merkez, z.GovdeSiniri.ClosestPoint(merkez));
                if (uzak > yaricap || !Gorunur(merkez, z)) continue;
                Carp(z, merkez, uzak);
                if (z.OlduMu) olen++;
            }
            foreach (var c in Physics.OverlapSphere(merkez, yaricap, ~0, QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (rb != null && !rb.isKinematic) rb.AddExplosionForce(30f, merkez, yaricap * 1.2f, 1f, ForceMode.Impulse);
            }
            foreach (var v in PatlayanVaril.Hepsi.ToArray())
                if (v != null && !v.Patladi && (v.Sinir().center - merkez).sqrMagnitude < yaricap * yaricap * 0.6f) v.Tutustur(Random.Range(0.2f, 0.45f));

            // dibindeki jeneratör de yara alır; bar ortak, yan yana iki savunma noktası iki kez saymasın
            float enCok = 0f;
            SavunmaNoktasi enYakin = null;
            foreach (var s in SavunmaNoktasi.Hepsi.ToArray())
            {
                if (s == null) continue;
                Vector3 p = s.YuzeyNoktasi(merkez);
                float uzak = Vector3.Distance(p, merkez);
                if (uzak > yaricap) continue;
                float pay = Mathf.Lerp(1f, 0.2f, Mathf.InverseLerp(1.2f, yaricap, uzak));
                if (pay > enCok) { enCok = pay; enYakin = s; }
                s.Vuruldu(p, gameObject);
            }
            if (gm != null && savunmaHasari > 0f && enCok > 0f) gm.AttackHealtBar(savunmaHasari * enCok, enYakin);
            if (kredi) GeriBildirimHUD.PatlamaOldurmesi(merkez, olen, Dil.T("BOMBACI"));
            StartCoroutine(Flas(merkez));
            Destroy(gameObject, 0.8f);
        }

        // dibindeki ölür, uzaklaştıkça hasar azalır; dev / boss bomba hasarının bir kısmını alır
        void Carp(Dusman z, Vector3 merkez, float uzak)
        {
            float u = Mathf.InverseLerp(yaricap * 0.45f, yaricap, uzak);
            bool sagdi = !z.OlduMu;
            if (z.bombaHasari > 0f) z.EnemyHeal(z.bombaHasari * 0.6f * Mathf.Lerp(1f, 0.4f, u));
            else
            {
                float hasar = Mathf.Lerp(220f, 70f, u);
                // jeneratöre bıraktığının öldürdükleri oyuncuya yazılmaz
                if (u <= 0f || (!z.zararGormezMi && z.heal - hasar <= 0f)) z.Death(kredi);
                else z.EnemyHeal(hasar);
            }
            if (sagdi && z.OlduMu) Parcalanma.Patlama(z, merkez, yaricap);
            if (!z.OlduMu)
            {
                Vector3 yon = z.transform.position - merkez;
                if (z.Tepki != null) z.Tepki.Vur(yon, Mathf.Lerp(16f, 8f, u), Mathf.Lerp(0.35f, 0.1f, u), 10f, z.GovdeSiniri.center);
                z.Sendele(Mathf.Lerp(1f, 0.5f, u), 0.35f);
            }
        }

        // duvar / araç arkasındakine geçmesin
        static bool Gorunur(Vector3 merkez, Dusman z)
        {
            Vector3 bas = merkez + Vector3.up * 0.3f;
            Vector3 fark = z.GovdeSiniri.center - bas;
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
            var l = new GameObject("AskerBombasiFlas").AddComponent<Light>();
            Destroy(l.gameObject, 0.75f);
            l.type = LightType.Point;
            l.shadows = LightShadows.None;
            l.transform.position = merkez + Vector3.up * 0.8f;
            l.range = yaricap * 3f;
            l.color = new Color(1f, 0.62f, 0.3f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                l.intensity = 60f * Mathf.Exp(-t * 7f);
                yield return null;
            }
        }
    }
}
