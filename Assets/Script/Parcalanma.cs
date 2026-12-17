using System.Collections.Generic;
using UnityEngine;

// zombide görünen hasar: kola yığılan hasar ya da ağır mermi kolu koparır, öldüren ağır vuruş bacağı koparır,
// kafadan öldüren ağır mermi kafayı patlatır, bomba uzuvları savurur. Kopan parça zombinin kendi derisinden (o anki pozuyla)
// kesilip fizikle uçar; kalan yerde et ve kemik ucu, kesikten nabız gibi kan; canı azalan zombiden kan damlar
[DefaultExecutionOrder(200)]
public class Parcalanma : MonoBehaviour
{
    const int SolKol = 0, SagKol = 1, SolBacak = 2, SagBacak = 3, Kafa = 4, Govde = 5;
    static readonly Vector3 Sonuk = new Vector3(0.0001f, 0.0001f, 0.0001f);

    Dusman d;
    SkinnedMeshRenderer[] deriler;
    Transform[][] deriKemikleri;
    readonly Transform[] ust = new Transform[4], alt = new Transform[4], uc = new Transform[4], omuz = new Transform[2];
    Transform kafa, boyun;
    bool hazir;

    readonly float[] birikim = new float[6];
    readonly bool[] ustKopuk = new bool[4], altKopuk = new bool[4];
    bool kafaYok;
    readonly List<Transform> sonuk = new List<Transform>();
    class Kesik { public Transform kap; public float bas, sonraki; }
    readonly List<Kesik> kesikler = new List<Kesik>();
    float sonDamla;
    readonly Dictionary<SkinnedMeshRenderer, bool> olcekli = new Dictionary<SkinnedMeshRenderer, bool>();

    // bu atışın isabetleri: pompalının saçmaları birlikte değerlendirilir
    readonly float[] kareHasar = new float[6];
    readonly int[] kareAdet = new int[6];
    readonly Transform[] kareKemik = new Transform[6];
    Vector3 kareYon;
    bool bekliyor, kareOldu;
    SilahTemel kareSilah;
    float kareMesafe;

    public int KopanSayisi { get; private set; }
    public bool KafaPatladi => kafaYok;

    void Awake()
    {
        d = GetComponent<Dusman>();
        var an = GetComponent<Animator>();
        if (an == null || !an.isHuman) { enabled = false; return; }
        Transform B(HumanBodyBones b) => an.GetBoneTransform(b);
        ust[SolKol] = B(HumanBodyBones.LeftUpperArm); alt[SolKol] = B(HumanBodyBones.LeftLowerArm); uc[SolKol] = B(HumanBodyBones.LeftHand);
        ust[SagKol] = B(HumanBodyBones.RightUpperArm); alt[SagKol] = B(HumanBodyBones.RightLowerArm); uc[SagKol] = B(HumanBodyBones.RightHand);
        ust[SolBacak] = B(HumanBodyBones.LeftUpperLeg); alt[SolBacak] = B(HumanBodyBones.LeftLowerLeg); uc[SolBacak] = B(HumanBodyBones.LeftFoot);
        ust[SagBacak] = B(HumanBodyBones.RightUpperLeg); alt[SagBacak] = B(HumanBodyBones.RightLowerLeg); uc[SagBacak] = B(HumanBodyBones.RightFoot);
        omuz[0] = B(HumanBodyBones.LeftShoulder);
        omuz[1] = B(HumanBodyBones.RightShoulder);
        kafa = B(HumanBodyBones.Head);
        boyun = B(HumanBodyBones.Neck);

        // yara ağları eklenmeden önce: sadece zombinin kendi derileri
        var liste = new List<SkinnedMeshRenderer>();
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh != null && r.sharedMesh.isReadable && r.bones != null && r.bones.Length > 0) liste.Add(r);
        deriler = liste.ToArray();
        deriKemikleri = new Transform[deriler.Length][];
        for (int i = 0; i < deriler.Length; i++) deriKemikleri[i] = deriler[i].bones;

        hazir = kafa != null && boyun != null && deriler.Length > 0;
        for (int i = 0; i < 4; i++) if (ust[i] == null || alt[i] == null || uc[i] == null || ust[i].parent == null) hazir = false;
        if (hazir) IsabetKutulari();
    }

    // ---------------------------------------------------------------- uzuv isabet kutuları
    // yürürken öne / yana açılan kol ve bacaklar zombinin kapsülünün dışında kalıyordu: oraya gelen mermi zombiyi ıskalıyordu.
    // kemiklere sadece mermi ışınlarının gördüğü kapsüller (ZombiIsabet katmanı hiçbir şeyle fiziksel çarpışmaz)
    // 8 StarterAssets oyuncu kapsülünün (adsız) katmanı, karışmasın
    public const int IsabetKatmani = 9;
    static bool katmanAyarli;
    // kafa ve göğüs kutuları (13.11 gece: öne eğik yürüyüşte / savuruşta kafa kapsülün dışında kalıyordu, mermi kafanın içinden
    // geçiyordu). test için kapatılabilir
    public static bool kafaKutusu = true;

    void IsabetKutulari()
    {
        if (!katmanAyarli)
        {
            katmanAyarli = true;
            for (int k = 0; k < 32; k++) Physics.IgnoreLayerCollision(IsabetKatmani, k, true);
        }
        var cc = GetComponent<CharacterController>();
        float olcek = cc != null ? Mathf.Clamp(cc.radius * Mathf.Abs(transform.lossyScale.x) / 0.33f, 0.8f, 1.6f) : 1f;
        for (int i = 0; i < 4; i++)
        {
            bool kol = i < 2;
            Kutu(ust[i], alt[i].position, (kol ? 0.075f : 0.1f) * olcek, 0f);
            // önkol eli, baldır ayağı da kapsasın
            Kutu(alt[i], uc[i].position, (kol ? 0.065f : 0.08f) * olcek, kol ? 0.1f : 0.06f);
        }
        if (!kafaKutusu) return;
        // kafa: derinin kafa kemiğine bağlı köşelerinin kemik uzayındaki kutusu (poz bağımsız); göğüs: omuz / kol / kafa hariç
        KemikKutusu(kafa, t => t == kafa || t.IsChildOf(kafa), 0.45f, 0.03f, "IsabetKutusu_Kafa");
        var an = GetComponent<Animator>();
        Transform gogus = an != null ? (an.GetBoneTransform(HumanBodyBones.UpperChest) ?? an.GetBoneTransform(HumanBodyBones.Chest)) : null;
        if (gogus != null)
            KemikKutusu(gogus, t => (t == gogus || t.IsChildOf(gogus)) && !t.IsChildOf(kafa) && t != kafa
                                    && !KolMu(t), 0.5f, 0.02f, "IsabetKutusu_Gogus");
    }

    bool KolMu(Transform t)
    {
        for (int i = 0; i < 2; i++)
        {
            if (omuz[i] != null && (t == omuz[i] || t.IsChildOf(omuz[i]))) return true;
            if (ust[i] != null && (t == ust[i] || t.IsChildOf(ust[i]))) return true;
        }
        return false;
    }

    // verilen kemiğe (ağırlıkla) bağlı deri köşelerinin kemik uzayındaki sınır kutusu -> kemiğin çocuğu BoxCollider (dünya ölçüsünde)
    // 17.12: kutu her zombi doğuşunda deri iki kez pişirilerek ölçülüyordu (türün ilkinde 10-18 ms takılma); ölçü ağ + kemik başına bir kez,
    // kemiğin kendi ölçeğine bölünmüş saklanır (boyu farklı zombide aynı oran)
    static readonly Dictionary<string, Bounds?> kutuOnbellek = new Dictionary<string, Bounds?>();

    string KutuAnahtari(Transform kemik, string ad)
    {
        var sb = new System.Text.StringBuilder(ad).Append('|').Append(kemik.name);
        foreach (var r in deriler) if (r != null && r.sharedMesh != null) sb.Append('|').Append(r.sharedMesh.GetInstanceID()).Append(':').Append(r.bones != null ? r.bones.Length : 0);
        return sb.ToString();
    }

    void KemikKutusu(Transform kemik, System.Func<Transform, bool> ait, float enAzAgirlik, float pay, string ad)
    {
        if (kemik == null) return;
        Vector3 olc = kemik.lossyScale;
        olc = new Vector3(Mathf.Max(1e-5f, Mathf.Abs(olc.x)), Mathf.Max(1e-5f, Mathf.Abs(olc.y)), Mathf.Max(1e-5f, Mathf.Abs(olc.z)));
        string anahtar = KutuAnahtari(kemik, ad);
        if (kutuOnbellek.TryGetValue(anahtar, out Bounds? kayit))
        {
            if (kayit.HasValue) KutuKur(kemik, new Bounds(Vector3.Scale(kayit.Value.center, olc), Vector3.Scale(kayit.Value.size, olc)), pay, ad);
            return;
        }
        Bounds b = default;
        bool var = false;
        // her zombi doğarken iki kez çalışıyor: ağırlıklar ağ başına bir kez (Veri), pişirme ağı ve köşe listesi ortak
        if (pisirAg == null) pisirAg = new Mesh { name = "ParcalanmaPisir" };
        Mesh bake = pisirAg;
        List<Vector3> pts = pv;
        Quaternion ters = Quaternion.Inverse(kemik.rotation);
        foreach (var r in deriler)
        {
            Mesh m = r != null ? r.sharedMesh : null;
            if (m == null) continue;
            AgVerisi veri = Veri(m);
            BoneWeight[] w = veri != null ? veri.w : null;
            Transform[] kemikler = r.bones;
            if (w == null || w.Length != m.vertexCount || kemikler == null) continue;
            var secili = new bool[kemikler.Length];
            bool herhangi = false;
            for (int i = 0; i < kemikler.Length; i++) { secili[i] = kemikler[i] != null && ait(kemikler[i]); herhangi |= secili[i]; }
            if (!herhangi) continue;
            r.BakeMesh(bake);
            bake.GetVertices(pts);
            if (pts.Count != w.Length) continue;
            // 1.2 ölçekli deri tuzağı (DusmanYuzeyi): hangi matris doğru
            bool? olcekli = DusmanYuzeyi.OlcekliMi(r, pts);
            Matrix4x4 M = (olcekli ?? true) ? r.transform.localToWorldMatrix : Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
            for (int i = 0; i < w.Length; i++)
            {
                float a = 0f;
                if (w[i].boneIndex0 < secili.Length && secili[w[i].boneIndex0]) a += w[i].weight0;
                if (w[i].boneIndex1 < secili.Length && secili[w[i].boneIndex1]) a += w[i].weight1;
                if (w[i].boneIndex2 < secili.Length && secili[w[i].boneIndex2]) a += w[i].weight2;
                if (w[i].boneIndex3 < secili.Length && secili[w[i].boneIndex3]) a += w[i].weight3;
                if (a < enAzAgirlik) continue;
                Vector3 yerel = ters * (M.MultiplyPoint3x4(pts[i]) - kemik.position);
                if (!var) { b = new Bounds(yerel, Vector3.zero); var = true; }
                else b.Encapsulate(yerel);
            }
        }
        // ölçülemeyen kutu saklanmaz: sonraki zombi eskisi gibi yeniden dener
        if (!var || b.size.magnitude < 0.05f) return;
        Vector3 ters1 = new Vector3(1f / olc.x, 1f / olc.y, 1f / olc.z);
        kutuOnbellek[anahtar] = new Bounds(Vector3.Scale(b.center, ters1), Vector3.Scale(b.size, ters1));
        KutuKur(kemik, b, pay, ad);
    }

    // kemiğin çocuğu BoxCollider (dünya ölçüsünde), b kemik yönünde dünya biriminde
    static void KutuKur(Transform kemik, Bounds b, float pay, string ad)
    {
        if (b.size.magnitude < 0.05f) return;
        var g = new GameObject(ad);
        g.layer = IsabetKatmani;
        g.transform.SetPositionAndRotation(kemik.position + kemik.rotation * b.center, kemik.rotation);
        g.transform.SetParent(kemik, true);
        Vector3 ls = kemik.lossyScale;
        g.transform.localScale = new Vector3(1f / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.z)));
        var bc = g.AddComponent<BoxCollider>();
        bc.center = Vector3.zero;
        bc.size = b.size + Vector3.one * (2f * pay);
    }

    static void Kutu(Transform kemik, Vector3 uc, float r, float uzat)
    {
        Vector3 yon = uc - kemik.position;
        float boy = yon.magnitude;
        if (boy < 0.02f) return;
        var g = new GameObject("IsabetKutusu");
        g.layer = IsabetKatmani;
        g.transform.SetPositionAndRotation(kemik.position, Quaternion.LookRotation(yon / boy));
        g.transform.SetParent(kemik, true);
        Vector3 ls = kemik.lossyScale;
        g.transform.localScale = new Vector3(1f / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.z)));
        var c = g.AddComponent<CapsuleCollider>();
        c.direction = 2;
        c.radius = r;
        c.height = boy + uzat + r;
        c.center = new Vector3(0f, 0f, (boy + uzat) * 0.5f);
    }

    // ---------------------------------------------------------------- isabet
    public static void Isabet(Dusman d, SilahTemel silah, Transform kemik, Vector3 nokta, Vector3 yon, float hasar, bool kafaMi, bool oldu, float mesafe)
    {
        if (d == null || kemik == null || hasar <= 0f) return;
        var p = d.GetComponent<Parcalanma>();
        if (p == null || !p.hazir) return;
        p.Ekle(silah, kemik, yon, hasar, kafaMi, oldu, mesafe);
    }

    void Ekle(SilahTemel silah, Transform kemik, Vector3 yon, float hasar, bool kafaMi, bool oldu, float mesafe)
    {
        if (!bekliyor)
        {
            bekliyor = true;
            System.Array.Clear(kareHasar, 0, kareHasar.Length);
            System.Array.Clear(kareAdet, 0, kareAdet.Length);
            System.Array.Clear(kareKemik, 0, kareKemik.Length);
            kareYon = Vector3.zero;
            kareOldu = false;
            kareSilah = silah;
            kareMesafe = mesafe;
        }
        int b = kafaMi ? Kafa : Bolge(kemik);
        kareHasar[b] += hasar;
        kareAdet[b]++;
        // uca en yakın vuruş: dirsekten aşağı gelen varsa oradan kopsun
        if (kareKemik[b] == null || (b < 4 && kemik.IsChildOf(alt[b]))) kareKemik[b] = kemik;
        birikim[b] += hasar;
        kareYon += yon;
        kareOldu |= oldu;
        kareMesafe = Mathf.Min(kareMesafe, mesafe);
    }

    int Bolge(Transform k)
    {
        for (int i = 0; i < 4; i++) if (k.IsChildOf(ust[i])) return i;
        if (k == omuz[0]) return SolKol;
        if (k == omuz[1]) return SagKol;
        if (k.IsChildOf(kafa)) return Kafa;
        return Govde;
    }

    void LateUpdate()
    {
        if (!hazir) return;
        if (bekliyor)
        {
            bekliyor = false;
            Degerlendir();
        }
        // kopan kemikler sönük kalsın
        for (int i = 0; i < sonuk.Count; i++) if (sonuk[i] != null) sonuk[i].localScale = Sonuk;
        if (kesikler.Count > 0) Kesikler();
        Damla();
    }

    // kurallar: canlıyken sadece kol kopar (bacaksız yürüme animasyonu yok); öldüren / cesede gelen ağır vuruş her uzvu koparır
    void Degerlendir()
    {
        SilahTemel s = kareSilah;
        bool sniper = s is Sniper, magnum = s is Magnum, pompali = s is Pompalı, balta = s is Balta;
        bool agirBalta = balta && ((Balta)s).AgirMi;
        bool cift = pompali && ((Pompalı)s).CiftAtis;
        bool olu = d == null || d.OlduMu;
        bool yakin = kareMesafe < (cift ? 9f : 6.5f);
        float can = d != null ? d.MaxCan : 100f;
        Vector3 yon = kareYon.sqrMagnitude > 1e-6f ? kareYon.normalized : -transform.forward;

        if (olu && !kafaYok && kareAdet[Kafa] > 0)
        {
            int n = kareAdet[Kafa];
            // balta kafayı patlatmaz, boyundan keser
            if (balta)
            {
                if (agirBalta || Random.value < 0.35f) KafaKes(yon, agirBalta ? 3.2f : 2.4f);
            }
            else
            {
                bool patlar = sniper || (magnum && Random.value < 0.7f) || (pompali && yakin && (n >= 2 || cift)) || kareHasar[Kafa] >= 90f;
                if (patlar) KafaPatlat(yon, sniper || cift ? 1.35f : 1f);
            }
        }

        int kopan = 0;
        for (int i = 0; i < 4; i++)
        {
            int n = kareAdet[i];
            if (n == 0 || ustKopuk[i]) continue;
            bool kol = i < 2;
            if (!kol && !olu) continue;
            bool agir = sniper || magnum || agirBalta || (pompali && yakin && n >= (cift ? 2 : 3));
            float h = kareHasar[i];
            // hafif balta öldürünce vurduğu uzvu yarı yarıya keser
            bool kes = olu
                ? (agir && h >= 25f) || h >= 60f || (balta && Random.value < 0.45f)
                : (agir && h >= can * 0.4f) || (birikim[i] >= can * 0.5f && h >= 12f);
            if (!kes) continue;
            bool asagidan = !altKopuk[i] && kareKemik[i] != null && kareKemik[i].IsChildOf(alt[i]);
            UzuvKes(i, asagidan, yon, olu ? 1.15f : 0.8f);
            kopan++;
        }
        // çift namlu yakından öldürdüyse saçmanın yırttığı bir kol daha
        if (olu && kareOldu && cift && yakin && kopan == 0 && Random.value < 0.5f)
        {
            int i = Random.value < 0.5f ? SolKol : SagKol;
            if (!ustKopuk[i]) UzuvKes(i, Random.value < 0.5f && !altKopuk[i], yon, 1.3f);
        }
    }

    // bomba / varil öldürdü: merkeze yakınsa uzuvlar savrulur
    public static void Patlama(Dusman d, Vector3 merkez, float yaricap)
    {
        if (d == null) return;
        var p = d.GetComponent<Parcalanma>();
        if (p == null || !p.hazir) return;
        float u = Vector3.Distance(merkez, d.GovdeSiniri.ClosestPoint(merkez)) / Mathf.Max(0.5f, yaricap);
        int adet = u < 0.3f ? Random.Range(2, 4) : u < 0.65f ? Random.Range(1, 3) : (Random.value < 0.35f ? 1 : 0);
        Vector3 yon = d.GovdeSiniri.center - merkez;
        yon.y = 0f;
        yon = (yon.sqrMagnitude > 1e-4f ? yon.normalized : Vector3.right) + Vector3.up * 0.7f;
        if (u < 0.25f && !p.kafaYok && Random.value < 0.3f) p.KafaPatlat(yon, 1.3f);
        int bas = Random.Range(0, 4);
        for (int k = 0; k < 4 && adet > 0; k++)
        {
            int i = (bas + k) % 4;
            if (p.ustKopuk[i]) continue;
            p.UzuvKes(i, Random.value < 0.45f && !p.altKopuk[i], yon, 1.7f);
            adet--;
        }
    }

    // ---------------------------------------------------------------- uzuv / kafa
    void UzuvKes(int i, bool asagidan, Vector3 yon, float hiz)
    {
        Transform kesilen = asagidan ? alt[i] : ust[i];
        Transform ebeveyn = kesilen != null ? kesilen.parent : null;
        if (ebeveyn == null) return;
        Transform cocuk = asagidan ? uc[i] : alt[i];
        Vector3 eklem = kesilen.position;
        Vector3 eksen = cocuk.position - eklem;
        if (eksen.sqrMagnitude < 1e-4f) eksen = eklem - ebeveyn.position;
        eksen.Normalize();

        var parcalar = Kes(kesilen, eklem, eksen, null, out float r);
        r = Mathf.Clamp(r, 0.025f, i < 2 ? 0.065f : 0.095f);
        Sondur(kesilen);
        altKopuk[i] = true;
        if (!asagidan) ustKopuk[i] = true;
        KopanSayisi++;

        // kalan yerde et + kemik ucu; kopan parçanın kesik ucunda da
        Vector3 disari = (eklem - ebeveyn.position).normalized;
        Transform kap = KesikKur(ebeveyn, eklem, disari, r);
        kesikler.Add(new Kesik { kap = kap, bas = Time.time });
        float kutle = i < 2 ? (asagidan ? 1.5f : 3f) : (asagidan ? 3f : 7f);
        foreach (var p in parcalar)
        {
            EtKur(p.transform, Quaternion.LookRotation(Vector3.back), r);
            Firlat(p, yon * hiz + disari * 0.6f, kutle, 1f);
        }
        KanEfekti.Fiskir(eklem, disari + Vector3.up * 0.3f);
        KanEfekti.Fiskir(eklem, yon);
        KanEfekti.ZeminLekesi(eklem, Random.Range(0.35f, 0.6f));
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.uzuvKopma, eklem, 0.85f, 0.9f, 1.08f, 3f, 45f);
        // kolu kopan zombi savunmaya daha zayıf vurur
        if (i < 2 && d != null && !d.OlduMu) d.dusmanPower *= 0.6f;
    }

    // balta: kafa boyundan kesilip bütün halinde uçar, boyunda kesik kalır
    void KafaKes(Vector3 yon, float hiz)
    {
        kafaYok = true;
        Vector3 eklem = kafa.position;
        Vector3 eksen = kafa.position - boyun.position;
        eksen = eksen.sqrMagnitude > 1e-6f ? eksen.normalized : Vector3.up;
        var parcalar = Kes(kafa, eklem, eksen, null, out float r);
        r = Mathf.Clamp(r, 0.04f, 0.075f);
        Sondur(kafa);
        KopanSayisi++;

        Transform kap = KesikKur(boyun, eklem, eksen, r);
        kesikler.Add(new Kesik { kap = kap, bas = Time.time });
        foreach (var p in parcalar)
        {
            EtKur(p.transform, Quaternion.LookRotation(Vector3.back), r);
            Firlat(p, yon * hiz + eksen * 1.4f + Vector3.up * 1.6f, 4.5f, 1.5f);
        }
        KanEfekti.Fiskir(eklem, eksen + Vector3.up * 0.3f);
        KanEfekti.Fiskir(eklem, yon + eksen * 0.5f);
        KanEfekti.ZeminLekesi(eklem + yon * 0.4f, Random.Range(0.55f, 0.85f));
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.uzuvKopma, eklem, 1f, 0.82f, 0.92f, 3f, 45f);
    }

    void KafaPatlat(Vector3 yon, float guc)
    {
        kafaYok = true;
        Vector3 boyunP = boyun.position, kafaP = kafa.position;
        Vector3 yukari = kafaP - boyunP;
        yukari = yukari.sqrMagnitude > 1e-6f ? yukari.normalized : Vector3.up;
        Vector3 merkez = kafaP + yukari * 0.09f;
        Vector3 ileri = Vector3.ProjectOnPlane(yon, yukari);
        ileri = ileri.sqrMagnitude > 1e-4f ? ileri.normalized : transform.forward;
        Vector3 yan = Vector3.Cross(yukari, ileri);
        // beş parça: kurşunun çıktığı yön en büyük hızla
        var tohum = new[] { (ileri + yukari * 0.3f).normalized, (-ileri + yukari * 0.5f).normalized, yan, -yan, yukari };
        var parcalar = Kes(kafa, merkez, yukari, tohum, out _);
        Sondur(kafa);
        KopanSayisi++;

        Transform kap = KesikKur(boyun, kafaP, yukari, 0.05f);
        kesikler.Add(new Kesik { kap = kap, bas = Time.time });
        for (int i = 0; i < parcalar.Count; i++)
        {
            var p = parcalar[i];
            // parçanın ortası hangi tohuma yakın: o yöne
            Vector3 dis = p.transform.TransformPoint(Merkez(p)) - merkez;
            Vector3 v = (dis.sqrMagnitude > 1e-4f ? dis.normalized : Random.onUnitSphere) * Random.Range(3.5f, 6f) * guc + yon * 2.5f * guc + Vector3.up * 1.5f;
            Firlat(p, v, 0.6f, 0f);
        }
        // et kırıntıları
        for (int i = 0; i < 5; i++)
        {
            var g = new GameObject("EtParcasi");
            g.transform.position = merkez + Random.insideUnitSphere * 0.06f;
            float boy = Random.Range(0.025f, 0.045f);
            var et = Parca("Et", g.transform, KureAg(), EtMalzemesi());
            et.localScale = new Vector3(boy, boy * Random.Range(0.6f, 1f), boy * Random.Range(0.7f, 1.2f));
            et.localRotation = Random.rotation;
            Firlat(g, Random.onUnitSphere * Random.Range(2f, 5f) + yon * 2f + Vector3.up * 2f, 0.15f, 0f);
        }
        for (int i = 0; i < tohum.Length; i++) KanEfekti.Fiskir(merkez, tohum[i] + yon * 0.5f);
        KanEfekti.ZeminLekesi(merkez + yon * 0.6f, Random.Range(0.7f, 1f));
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.kafaPatlama, merkez, 1f, 0.92f, 1.06f, 3f, 55f);
    }

    static Vector3 Merkez(GameObject g)
    {
        var mf = g.GetComponentInChildren<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.center : Vector3.zero;
    }

    void Sondur(Transform kemik)
    {
        kemik.localScale = Sonuk;
        if (!sonuk.Contains(kemik)) sonuk.Add(kemik);
        // kopan uzvun isabet kutuları da gitsin
        foreach (var c in kemik.GetComponentsInChildren<Collider>(true)) c.enabled = false;
    }

    // kesikten nabız gibi kan: önce sık, sonra seyrek
    void Kesikler()
    {
        float t = Time.time;
        bool olu = d == null || d.OlduMu;
        for (int i = kesikler.Count - 1; i >= 0; i--)
        {
            var k = kesikler[i];
            float omur = olu ? 1.8f : 3f;
            if (k.kap == null || t - k.bas > omur) { kesikler.RemoveAt(i); continue; }
            if (t < k.sonraki) continue;
            float u = (t - k.bas) / omur;
            k.sonraki = t + Mathf.Lerp(0.1f, 0.32f, u);
            Vector3 disari = k.kap.forward;
            KanEfekti.Fiskir(k.kap.position + disari * 0.02f, disari + Random.insideUnitSphere * 0.35f + Vector3.up * 0.2f);
            if (Random.value < 0.3f) KanEfekti.ZeminLekesi(k.kap.position, Random.Range(0.1f, 0.22f));
        }
    }

    // ağır yaralı zombi yürürken kan damlatır
    void Damla()
    {
        if (d == null || d.OlduMu || Time.time < sonDamla) return;
        float can = d.CanOrani;
        if (can > 0.45f || can <= 0f) return;
        sonDamla = Time.time + Mathf.Lerp(0.4f, 1.1f, can / 0.45f) * Random.Range(0.8f, 1.2f);
        Transform k = Random.value < 0.5f ? boyun : ust[Random.Range(0, 2)];
        KanEfekti.ZeminLekesi(k.position + Random.insideUnitSphere * 0.12f, Random.Range(0.07f, 0.14f));
    }

    // ---------------------------------------------------------------- deriden kesme
    sealed class AgVerisi { public BoneWeight[] w; public Vector2[] uv; public int[][] tri; }
    static readonly Dictionary<Mesh, AgVerisi> veriler = new Dictionary<Mesh, AgVerisi>();

    static AgVerisi Veri(Mesh m)
    {
        if (m == null) return null;
        if (veriler.TryGetValue(m, out var v)) return v;
        v = null;
        if (m.isReadable)
        {
            var w = m.boneWeights;
            if (w != null && w.Length == m.vertexCount)
            {
                v = new AgVerisi { w = w, uv = m.uv, tri = new int[m.subMeshCount][] };
                for (int s = 0; s < m.subMeshCount; s++) v.tri[s] = m.GetTriangles(s);
            }
        }
        veriler[m] = v;
        return v;
    }

    static Mesh pisirAg;
    static readonly List<Vector3> pv = new List<Vector3>(), pn = new List<Vector3>();
    static readonly List<Vector4> pt = new List<Vector4>();

    // derinin bu karedeki hali; DusmanYuzeyi gibi: ölçekli matris mi ölçeksiz mi, sınıra hangisi uyuyorsa
    Matrix4x4 Pisir(SkinnedMeshRenderer r)
    {
        if (pisirAg == null) pisirAg = new Mesh { name = "ParcalanmaPisir" };
        r.BakeMesh(pisirAg);
        pisirAg.GetVertices(pv);
        pisirAg.GetNormals(pn);
        pisirAg.GetTangents(pt);
        Transform tr = r.transform;
        if (!olcekli.TryGetValue(r, out bool o))
        {
            // kesin test (DusmanYuzeyi): bir köşe kemikle elle derilip karşılaştırılıyor
            bool? kesin = DusmanYuzeyi.OlcekliMi(r, pv);
            if (kesin.HasValue) o = kesin.Value;
            else
            {
                pisirAg.RecalculateBounds();
                Vector3 hedef = r.bounds.size;
                float fa = (DunyaSiniri(pisirAg.bounds, tr.localToWorldMatrix).size - hedef).sqrMagnitude;
                float fb = (DunyaSiniri(pisirAg.bounds, Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one)).size - hedef).sqrMagnitude;
                o = fa <= fb;
            }
            olcekli[r] = o;
        }
        return o ? tr.localToWorldMatrix : Matrix4x4.TRS(tr.position, tr.rotation, Vector3.one);
    }

    static Bounds DunyaSiniri(Bounds yerel, Matrix4x4 m)
    {
        Vector3 c = yerel.center, e = yerel.extents;
        var b = new Bounds(m.MultiplyPoint3x4(c - e), Vector3.zero);
        for (int i = 1; i < 8; i++)
            b.Encapsulate(m.MultiplyPoint3x4(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
        return b;
    }

    class Yapici
    {
        public readonly Dictionary<int, int> harita = new Dictionary<int, int>();
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        public readonly List<Vector4> t = new List<Vector4>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<List<int>> alt = new List<List<int>>();
        public readonly List<Material> mat = new List<Material>();
    }

    static float[] agirlik, sonukAgirlik;

    // kemiğin altındaki deriyi kopyala (bu karedeki poz); tohum varsa üçgenler o yönlere göre parçalara ayrılır.
    // dönen parçaların kökü merkezde, +z eksen yönünde; yaricap: kesik yüzeyindeki ortalama kalınlık
    List<GameObject> Kes(Transform kok, Vector3 merkez, Vector3 eksen, Vector3[] tohum, out float yaricap)
    {
        Quaternion donus = Quaternion.LookRotation(eksen, Mathf.Abs(eksen.y) > 0.9f ? transform.forward : Vector3.up);
        Matrix4x4 yerel = Matrix4x4.TRS(merkez, donus, Vector3.one).inverse;
        int parcaSayisi = tohum != null ? tohum.Length : 1;
        Vector3[] yerelTohum = null;
        if (tohum != null)
        {
            yerelTohum = new Vector3[tohum.Length];
            for (int i = 0; i < tohum.Length; i++) yerelTohum[i] = Quaternion.Inverse(donus) * tohum[i];
        }
        var kokler = new GameObject[parcaSayisi];
        float rToplam = 0f;
        int rSay = 0;

        for (int di = 0; di < deriler.Length; di++)
        {
            var r = deriler[di];
            if (r == null) continue;
            Transform[] kemikler = deriKemikleri[di];
            var sette = new bool[kemikler.Length];
            var sonukta = new bool[kemikler.Length];
            bool herhangi = false;
            for (int b = 0; b < kemikler.Length; b++)
            {
                Transform k = kemikler[b];
                if (k == null) continue;
                sette[b] = k.IsChildOf(kok);
                herhangi |= sette[b];
                foreach (var s in sonuk) if (s != kok && k.IsChildOf(s)) { sonukta[b] = true; break; }
            }
            if (!herhangi) continue;
            var veri = Veri(r.sharedMesh);
            if (veri == null) continue;
            Matrix4x4 M = Pisir(r);
            if (pv.Count != veri.w.Length) continue;
            Matrix4x4 T = yerel * M;
            Agirliklar(veri.w, sette, sonukta);

            var yapicilar = new Yapici[parcaSayisi];
            Material[] mats = r.sharedMaterials;
            for (int s = 0; s < veri.tri.Length; s++)
            {
                int[] tri = veri.tri[s];
                Material m = mats.Length > 0 ? mats[Mathf.Min(s, mats.Length - 1)] : null;
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2];
                    if (agirlik[a] + agirlik[b] + agirlik[c] < 1.5f) continue;
                    // daha önce kopmuş (sönük) kısım: sıfır alanlı, alma
                    if (sonukAgirlik[a] + sonukAgirlik[b] + sonukAgirlik[c] >= 1.5f) continue;
                    int p = 0;
                    if (yerelTohum != null)
                    {
                        Vector3 orta = T.MultiplyPoint3x4((pv[a] + pv[b] + pv[c]) / 3f);
                        float en = float.MinValue;
                        for (int q = 0; q < yerelTohum.Length; q++)
                        {
                            float dd = Vector3.Dot(orta, yerelTohum[q]);
                            if (dd > en) { en = dd; p = q; }
                        }
                    }
                    var y = yapicilar[p] ?? (yapicilar[p] = new Yapici());
                    int alti = y.mat.IndexOf(m);
                    if (alti < 0) { alti = y.mat.Count; y.mat.Add(m); y.alt.Add(new List<int>()); }
                    var liste = y.alt[alti];
                    liste.Add(Kose(y, a, T, veri, ref rToplam, ref rSay));
                    liste.Add(Kose(y, b, T, veri, ref rToplam, ref rSay));
                    liste.Add(Kose(y, c, T, veri, ref rToplam, ref rSay));
                }
            }

            for (int p = 0; p < parcaSayisi; p++)
            {
                var y = yapicilar[p];
                if (y == null || y.v.Count == 0) continue;
                if (kokler[p] == null)
                {
                    kokler[p] = new GameObject(tohum != null ? "KafaParcasi" : "KopanUzuv");
                    kokler[p].transform.SetPositionAndRotation(merkez, donus);
                    kokler[p].layer = 2;
                }
                var ag = new Mesh { name = "Kopan_" + r.name };
                if (y.v.Count > 65000) ag.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                ag.SetVertices(y.v);
                ag.SetNormals(y.n);
                if (y.t.Count == y.v.Count) ag.SetTangents(y.t);
                ag.SetUVs(0, y.uv);
                ag.subMeshCount = y.alt.Count;
                for (int s = 0; s < y.alt.Count; s++) ag.SetTriangles(y.alt[s], s);
                ag.RecalculateBounds();
                var go = new GameObject(r.name);
                go.layer = 2;
                go.transform.SetParent(kokler[p].transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = ag;
                var mr = go.AddComponent<MeshRenderer>();
                // 10.12 (kullanıcı: "zombi parçaları yere düşünce pembe"): gölge zombinin saydam malzeme kopyaları zombiyle birlikte siliniyor, parçalar
                // onları kullanınca boş malzemeyle pembe çiziliyordu; her parça (kök) malzemelerinin kendi kopyasını taşır ve parçayla birlikte siler
                var tutucu = kokler[p].GetComponent<KopanMalzeme>();
                if (tutucu == null) tutucu = kokler[p].AddComponent<KopanMalzeme>();
                var kendi = y.mat.ToArray();
                for (int q = 0; q < kendi.Length; q++) kendi[q] = tutucu.Al(kendi[q]);
                mr.sharedMaterials = kendi;
            }
        }
        yaricap = rSay > 0 ? rToplam / rSay : 0.05f;
        var sonuc = new List<GameObject>();
        foreach (var k in kokler) if (k != null) sonuc.Add(k);
        return sonuc;
    }

    static void Agirliklar(BoneWeight[] w, bool[] sette, bool[] sonukta)
    {
        if (agirlik == null || agirlik.Length < w.Length) { agirlik = new float[w.Length]; sonukAgirlik = new float[w.Length]; }
        for (int i = 0; i < w.Length; i++)
        {
            BoneWeight b = w[i];
            float s = 0f, o = 0f;
            Topla(b.boneIndex0, b.weight0, sette, sonukta, ref s, ref o);
            Topla(b.boneIndex1, b.weight1, sette, sonukta, ref s, ref o);
            Topla(b.boneIndex2, b.weight2, sette, sonukta, ref s, ref o);
            Topla(b.boneIndex3, b.weight3, sette, sonukta, ref s, ref o);
            agirlik[i] = s;
            sonukAgirlik[i] = o;
        }
    }

    static void Topla(int k, float w, bool[] sette, bool[] sonukta, ref float s, ref float o)
    {
        if (w <= 0f || k < 0 || k >= sette.Length) return;
        if (sette[k]) s += w;
        if (sonukta[k]) o += w;
    }

    static int Kose(Yapici y, int kaynak, Matrix4x4 T, AgVerisi veri, ref float rToplam, ref int rSay)
    {
        if (y.harita.TryGetValue(kaynak, out int i)) return i;
        i = y.v.Count;
        y.harita[kaynak] = i;
        Vector3 p = T.MultiplyPoint3x4(pv[kaynak]);
        y.v.Add(p);
        y.n.Add(kaynak < pn.Count ? T.MultiplyVector(pn[kaynak]).normalized : Vector3.up);
        if (kaynak < pt.Count)
        {
            Vector4 t = pt[kaynak];
            Vector3 tt = T.MultiplyVector(new Vector3(t.x, t.y, t.z)).normalized;
            y.t.Add(new Vector4(tt.x, tt.y, tt.z, t.w));
        }
        y.uv.Add(veri.uv != null && kaynak < veri.uv.Length ? veri.uv[kaynak] : Vector2.zero);
        // kesik yüzeyine yakın köşelerin eksene uzaklığı: kalınlık
        if (Mathf.Abs(p.z) < 0.03f) { rToplam += new Vector2(p.x, p.y).magnitude; rSay++; }
        return i;
    }

    // ---------------------------------------------------------------- et, kemik, fizik
    static Mesh kureAg, silindirAg;
    static Material etMat, kemikMat;
    static CharacterController oyuncu;

    static Mesh KureAg() => kureAg != null ? kureAg : kureAg = IlkelAg(PrimitiveType.Sphere);
    static Mesh SilindirAg() => silindirAg != null ? silindirAg : silindirAg = IlkelAg(PrimitiveType.Cylinder);

    static Mesh IlkelAg(PrimitiveType tip)
    {
        var g = GameObject.CreatePrimitive(tip);
        var m = g.GetComponent<MeshFilter>().sharedMesh;
        g.SetActive(false);
        Destroy(g);
        return m;
    }

    static Material EtMalzemesi()
    {
        if (etMat == null) etMat = Resources.Load<Material>("Efektler/Malzeme/Kan_Et") ?? Yedek(new Color(0.2f, 0.014f, 0.014f), 0.62f);
        return etMat;
    }

    static Material KemikMalzemesi()
    {
        if (kemikMat == null) kemikMat = Resources.Load<Material>("Efektler/Malzeme/Kemik") ?? Yedek(new Color(0.85f, 0.79f, 0.68f), 0.35f);
        return kemikMat;
    }

    static Material Yedek(Color c, float puruz)
    {
        var s = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(s != null ? s : Shader.Find("Standard"));
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", puruz);
        return m;
    }

    static Transform Parca(string ad, Transform ust, Mesh m, Material mat)
    {
        var g = new GameObject(ad);
        g.layer = 2;
        g.transform.SetParent(ust, false);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g.transform;
    }

    // kesik yüzeyi: yassı et yarım küresi, ortasından çıkan kısa kemik; +z dışarı bakar
    static void EtKur(Transform ust, Quaternion yon, float r)
    {
        var kap = new GameObject("Kesik").transform;
        kap.gameObject.layer = 2;
        kap.SetParent(ust, false);
        kap.localRotation = yon;
        // yassı ve biraz düzensiz: top gibi durmasın
        var et = Parca("Et", kap, KureAg(), EtMalzemesi());
        et.localPosition = new Vector3(0f, 0f, 0.06f * r);
        et.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
        et.localScale = new Vector3(1.9f * r * Random.Range(0.85f, 1.05f), 1.9f * r * Random.Range(0.75f, 0.95f), 0.5f * r);
        var kemik = Parca("Kemik", kap, SilindirAg(), KemikMalzemesi());
        kemik.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.forward);
        kemik.localPosition = new Vector3(0f, 0f, 0.5f * r);
        kemik.localScale = new Vector3(0.55f * r, 0.42f * r, 0.55f * r);
    }

    // gövdede kalan kesik: üst kemiğe bağlı, dünyada 1 ölçekli
    static Transform KesikKur(Transform ebeveyn, Vector3 eklem, Vector3 disari, float r)
    {
        var kok = new GameObject("KesikYeri").transform;
        kok.gameObject.layer = 2;
        kok.SetPositionAndRotation(eklem, Quaternion.LookRotation(disari));
        kok.SetParent(ebeveyn, true);
        Vector3 ls = ebeveyn.lossyScale;
        kok.localScale = new Vector3(1f / Mathf.Max(1e-5f, Mathf.Abs(ls.x)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.y)), 1f / Mathf.Max(1e-5f, Mathf.Abs(ls.z)));
        EtKur(kok, Quaternion.identity, r);
        return kok;
    }

    void Firlat(GameObject g, Vector3 hiz, float kutle, float donme)
    {
        var rb = g.AddComponent<Rigidbody>();
        rb.mass = kutle;
        rb.drag = 0.15f;
        rb.angularDrag = 0.6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        // çarpıştırıcı: bütün parçaların sınırı
        Bounds b = new Bounds();
        bool var_ = false;
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            var m = g.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var yb = DunyaSiniri(mb, m);
            if (!var_) { b = yb; var_ = true; } else b.Encapsulate(yb);
        }
        var kutu = g.AddComponent<BoxCollider>();
        kutu.center = var_ ? b.center : Vector3.zero;
        kutu.size = var_ ? Vector3.Max(b.size * 0.8f, Vector3.one * 0.04f) : Vector3.one * 0.06f;
        if (oyuncu == null)
        {
            var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
            if (fpc != null) oyuncu = fpc.GetComponent<CharacterController>();
        }
        // oyuncuyu ve zombinin kendi gövdesini itmesin (kapalı çarpıştırıcıyla çağrılınca Unity hata veriyor)
        if (oyuncu != null && oyuncu.enabled && oyuncu.gameObject.activeInHierarchy) Physics.IgnoreCollision(kutu, oyuncu);
        foreach (var c in GetComponentsInChildren<Collider>())
            if (c.enabled && c.gameObject.activeInHierarchy) Physics.IgnoreCollision(kutu, c);
        rb.velocity = hiz + Random.insideUnitSphere * 0.6f + Vector3.up * Random.Range(1f, 2.2f);
        rb.angularVelocity = Random.insideUnitSphere * Random.Range(6f, 12f) * (donme > 0f ? donme : 1.4f);
        g.AddComponent<KopanParca>();
    }
}

// kopan parçanın kendi malzeme kopyaları: kaynak zombi silinse de parça bozulmaz, parça silinince kopyalar da gider
public class KopanMalzeme : MonoBehaviour
{
    readonly List<(Material kaynak, Material kopya)> ciftler = new List<(Material, Material)>();

    public Material Al(Material kaynak)
    {
        if (kaynak == null) return null;
        foreach (var c in ciftler) if (c.kaynak == kaynak) return c.kopya;
        var kopya = new Material(kaynak) { name = kaynak.name };
        ciftler.Add((kaynak, kopya));
        return kopya;
    }

    void OnDestroy()
    {
        foreach (var c in ciftler) if (c.kopya != null) Destroy(c.kopya);
    }
}

// kopan parça: bir süre yerde kalır, sonra yere gömülüp silinir; ilk çarpmada ses + leke
public class KopanParca : MonoBehaviour
{
    static readonly List<KopanParca> hepsi = new List<KopanParca>();
    const int Sinir = 28;
    const float Omur = 10f, BatmaSuresi = 1.2f;
    float dogum, batma = -1f;
    bool carpti;

    void Start()
    {
        dogum = Time.time;
        hepsi.Add(this);
        // çok parça birikince en eskisi gider
        if (hepsi.Count > Sinir)
            foreach (var p in hepsi)
                if (p != null && p.batma < 0f) { p.Bat(); break; }
    }

    void Bat()
    {
        batma = Time.time;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    void Update()
    {
        if (batma < 0f)
        {
            if (Time.time - dogum > Omur) Bat();
            return;
        }
        transform.position += Vector3.down * (0.3f * Time.deltaTime / BatmaSuresi);
        if (Time.time - batma > BatmaSuresi) Destroy(gameObject);
    }

    void OnCollisionEnter(Collision c)
    {
        if (carpti || c.relativeVelocity.magnitude < 1.5f || c.contactCount == 0) return;
        carpti = true;
        var t = c.GetContact(0);
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.etDusme, t.point, Mathf.Clamp(c.relativeVelocity.magnitude / 8f, 0.25f, 0.8f), 0.85f, 1.1f, 2f, 30f);
        if (c.collider.attachedRigidbody == null && c.collider.GetComponentInParent<Dusman>() == null)
            KanEfekti.YuzeyLekesi(t.point, t.normal, Random.Range(0.18f, 0.35f));
    }

    void OnDestroy()
    {
        hepsi.Remove(this);
        foreach (var mf in GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Kopan_")) Destroy(mf.sharedMesh);
    }
}
