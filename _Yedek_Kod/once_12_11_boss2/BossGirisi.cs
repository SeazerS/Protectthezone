using System.Collections.Generic;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// boss gelince kısa sinematik: kamera boss'a gider, yere vurup doğrulur, adı yazılır, sözünü söyler, kükrer; sonra oyuncuya döner
[DefaultExecutionOrder(120)]
public class BossGirisi : MonoBehaviour
{
    public static BossGirisi Aktif { get; private set; }
    public static bool Oynuyor => Aktif != null && Aktif.basladi && !Aktif.devredildi;
    // seçilen çekimler (test kaydı okuyor)
    public string Rapor { get; private set; } = "";
    // testler (batch) sinematiği atlar; kayıt aracı açar
    public static bool BatchtaOyna;

    // sinematik sürerken dünya bu hızda akar, boss gerçek hızında
    const float DunyaHizi = 0.2f;
    // ilk kesme (oyuncu kamerasından siyaha, sonra boss) ve yakın çekime geçiş
    const float ABas = 0.25f, BBas = 3.0f;
    // giriş animasyonunun bu noktasında beden durur, konuşurken yürür gibi sallanmasın
    const float TutmaNoktasi = 0.86f;

    static readonly Color Kor = new Color(1f, 0.36f, 0.12f);

    BossZombi boss;
    Dusman dusman;
    Animator animator;
    System.Action bitince;
    Transform bas, cene, gogus, kalca;
    float boy = 2.7f;
    Vector3 ileri = Vector3.forward;

    Camera kamera;
    CinemachineBrain brain;
    bool brainAcikti, sonIsleme0;
    float fov0;
    UniversalAdditionalCameraData kameraVerisi;

    GirisArayuzu arayuz;
    Volume hacim;
    ChromaticAberration sapma;
    DepthOfField alan;
    Light anaIsik, kenarIsik;
    float gece;

    AudioSource sozKaynagi, efektKaynagi;
    AudioClip soz, kukreme, darbeAlt;
    float[] zarf;
    const float ZarfHizi = 60f;
    float sozSure = 1.6f;

    class GizliTuval { public CanvasGroup grup; public bool eklendi; public float alfa; }
    readonly List<GizliTuval> tuvaller = new List<GizliTuval>();
    readonly List<Renderer> gizliler = new List<Renderer>();
    readonly List<bool> gizliDurum = new List<bool>();

    struct Cekim { public Vector3 k0, k1; public float fov0, fov1; public bool tele; }
    Cekim genis, yakin;

    float zaman, sozBas, kukremeBas, cikis;
    bool devredildi, bitti, atlandi, girisVerildi, introyaGirdi, tutuldu, sozCaldi, kukredi, zamanBizde;
    float atlaZamani, devirZamani;
    float titreme, flas, kafaAgirlik, ceneAci;
    Vector3 bakis;
    int sonCekim = -1;
    float animHiz0 = 1f, tozHiz0 = 1f;
    Quaternion ceneAcik = Quaternion.identity;
    bool ceneVar;
    int maske;

    // zombiler binaların içinde doğuyor: boss kapıdan çıkıp açık havaya gelince ve iki çekim için de iyi kamera yeri
    // bulununca başlar; vurulursa / 10 sn dolarsa o an bulunamıyorsa sinematik yok, eski duyuru
    bool basladi, vuruldu;
    float bekleme, sonrakiBakis;
    Vector3 dogma;

    // sinematik kurulursa true; kurulamazsa çağıran eski girişi oynatır
    public static bool Hazirla(BossZombi b, System.Action bitince)
    {
        if (Aktif != null || b == null || Camera.main == null) return false;
        if (GirisSahnesi.Oynuyor) return false;
        if (Application.isBatchMode && !BatchtaOyna) return false;
        var g = new GameObject("BossGirisi").AddComponent<BossGirisi>();
        Aktif = g;
        g.bitince = bitince;
        g.boss = b;
        g.dusman = b.GetComponent<Dusman>();
        g.animator = b.GetComponent<Animator>();
        g.dogma = b.transform.position;
        g.kamera = Camera.main;
        g.maske = ~((1 << 2) | (1 << 5) | (1 << 8));
        try
        {
            g.EngelleriTopla();
            g.KemikleriBul();
            g.CeneOlc();
            g.YuzHesapla();
        }
        catch (System.Exception e)
        {
            // hazırlanamadıysa boss eski girişle gelsin
            Debug.LogWarning("Boss girişi hazırlanamadı: " + e);
            Aktif = null;
            Destroy(g.gameObject);
            return false;
        }
        if (g.dusman != null) g.dusman.CanDegisti += g.Vuruldu;
        return true;
    }

    // kapı / duvar modüllerinin çoğunun çarpıştırıcısı yok, fizik ışını onları görmüyor: doğma yerinin çevresindeki
    // çarpıştırıcısız ince duvarlar ve orta boy eşyalar bir kez toplanıyor (koca bina kutuları yanıltır, onlar hariç)
    readonly List<Bounds> engeller = new List<Bounds>();
    readonly List<string> engelAdlari = new List<string>();

    void EngelleriTopla()
    {
        Vector3 m = boss.transform.position;
        foreach (MeshRenderer r in FindObjectsOfType<MeshRenderer>())
        {
            if (!r.enabled) continue;
            Bounds b = r.bounds;
            if (b.SqrDistance(m) > 35f * 35f) continue;
            if (r.transform.IsChildOf(boss.transform) || r.GetComponentInParent<Dusman>() != null) continue;
            Collider c = r.GetComponentInParent<Collider>();
            if (c != null && !c.isTrigger) continue;
            Vector3 s = b.size;
            float enAz = Mathf.Min(s.x, Mathf.Min(s.y, s.z)), enCok = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            if (enCok < 0.8f) continue;
            if (enAz > 0.6f && enCok > 4.5f) continue;
            engeller.Add(b);
            engelAdlari.Add(r.name);
        }
    }

    bool EngelYakin(Vector3 p, float r)
    {
        foreach (Bounds b in engeller) if (b.SqrDistance(p) < r * r) return true;
        foreach (Collider c in Physics.OverlapSphere(p, r, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(c) && c.GetComponentInParent<Dusman>() == null) return true;
        return false;
    }

    void Vuruldu(float can, float azami) => vuruldu = true;

    void Bekle()
    {
        if (boss == null || dusman == null || dusman.OlduMu)
        {
            // sinematik başlamadan öldü: duyuru yok
            bitince = null;
            Bitir();
            return;
        }
        // duraklatma / oyun sonu: bekle
        if (GameManager.isGamePaused || Time.timeScale <= 0f) return;
        bekleme += Time.unscaledDeltaTime;
        if (Time.unscaledTime < sonrakiBakis && !vuruldu) return;
        sonrakiBakis = Time.unscaledTime + 0.15f;
        Vector3 d = boss.transform.position - dogma;
        d.y = 0f;
        // kapının dibinde değil: başının üstü açık, göğsünün çevresinde ~1 m duvar / kasa yok
        Vector3 gog = boss.transform.position + Vector3.up * 1.5f;
        bool hazir = AcikHava(gog) && (d.magnitude > 2.5f || bekleme > 1.2f) && !EngelYakin(gog, bekleme > 5f ? 0.6f : 1.1f);
        bool doldu = vuruldu || bekleme > 10f;
        if (!hazir && !doldu) return;
        ileri = YolYonu();
        if (CekimleriSec(true)) Basla();
        else if (doldu) Iptal();
    }

    // iyi çekim yok: sinematiksiz eski giriş (uyarı sesi, duyuru, can barı)
    void Iptal()
    {
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(k.bossGeliyor, 0.9f);
        System.Action f = bitince;
        bitince = null;
        Bitir();
        if (f != null) f();
    }

    bool AcikHava(Vector3 p)
    {
        foreach (RaycastHit hit in Physics.RaycastAll(p, Vector3.up, 15f, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(hit.collider)) return false;
        return true;
    }

    void Basla()
    {
        basladi = true;
        try { Kur(); }
        catch (System.Exception e)
        {
            Debug.LogWarning("Boss girişi kurulamadı, atlanıyor: " + e);
            Sonlandir();
        }
    }

    // ---------------------------------------------------------------- kurulum
    void Kur()
    {
        if (kamera == null) kamera = Camera.main;
        if (kamera == null) throw new System.Exception("kamera yok");

        Time.timeScale = DunyaHizi;
        zamanBizde = true;
        GameManager.isGamePaused = true;

        dusman.Durdur(true);
        dusman.zararGormezMi = true;
        // ilk kesmeye kadar donuk: hızlı yürüyüş adımları ses / toz çıkarmasın
        if (animator != null)
        {
            animHiz0 = animator.speed;
            animator.speed = 0f;
        }
        if (boss.toz != null)
        {
            var m = boss.toz.main;
            tozHiz0 = m.simulationSpeed;
            m.simulationSpeed = tozHiz0 / DunyaHizi;
        }

        // seçilen yöne dönünce yüz yeri biraz değişir: çekimleri yeniden ara, olmazsa bekleme sırasında bulunanlar kalır
        Cekim g0 = genis, y0 = yakin;
        Vector3 kk0 = kukremeKonum, i0 = ileri;
        string r0 = Rapor;
        boss.transform.rotation = Quaternion.LookRotation(ileri);
        if (!CekimleriSec(false)) { genis = g0; yakin = y0; kukremeKonum = kk0; Rapor = r0; ileri = i0; }

        brain = kamera.GetComponent<CinemachineBrain>();
        if (brain != null)
        {
            brainAcikti = brain.enabled;
            brain.enabled = false;
        }
        fov0 = kamera.fieldOfView;
        kameraVerisi = kamera.GetUniversalAdditionalCameraData();
        sonIsleme0 = kameraVerisi.renderPostProcessing;
        kameraVerisi.renderPostProcessing = true;

        var gm = GameManager.Instance;
        if (gm != null && gm.gunSistemi != null) gece = gm.gunSistemi.GeceAgirligi;
        TuvalleriGizle();
        GorselleriTopla();
        GirdiyiSifirla();

        TMP_FontAsset font = gm != null && gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        arayuz = new GirisArayuzu(font) { vurguRengi = Kor };

        SesKur();
        sozBas = BBas + 0.45f;
        kukremeBas = sozBas + sozSure + 0.25f;
        cikis = kukremeBas + 1.7f;

        EfektKur();
        IsikKur();
        ArayuzGuncelle();
    }

    static Transform Bul(Transform kok, params string[] adlar)
    {
        foreach (string ad in adlar)
            foreach (Transform t in kok.GetComponentsInChildren<Transform>(true))
                if (t.name == ad) return t;
        return null;
    }

    void KemikleriBul()
    {
        bas = Bul(boss.transform, "Head");
        cene = Bul(boss.transform, "Jaw");
        gogus = Bul(boss.transform, "Chest", "Spine");
        kalca = Bul(boss.transform, "Hips");
        var r = boss.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (r.Length > 0)
        {
            Bounds b = r[0].bounds;
            foreach (var s in r) b.Encapsulate(s.bounds);
            if (b.size.y > 1f) boy = b.size.y;
        }
    }

    // boss gideceği yola bakar (kamera adayları bu yöne göre); önü kapalıysa CekimleriSec çevirir
    Vector3 YolYonu()
    {
        Vector3 bp = boss.transform.position;
        Vector3 hedef = dusman.Hedef != null ? dusman.Hedef.transform.position : kamera.transform.position;
        Vector3 yon = hedef - bp;
        var yol = new NavMeshPath();
        if (NavMesh.CalculatePath(bp, hedef, NavMesh.AllAreas, yol))
        {
            foreach (Vector3 k in yol.corners)
            {
                Vector3 d = k - bp;
                d.y = 0f;
                if (d.sqrMagnitude > 1.5f * 1.5f) { yon = d; break; }
            }
        }
        yon.y = 0f;
        if (yon.sqrMagnitude < 0.01f) yon = boss.transform.forward;
        return yon.normalized;
    }

    // kükremedeki en açık çene = konuşurken çenenin açılma yönü
    void CeneOlc()
    {
        if (cene == null || animator == null || animator.runtimeAnimatorController == null) return;
        AnimationClip roar = null;
        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
            if (c != null && c.name == "Roar") { roar = c; break; }
        if (roar == null) return;

        var kemikler = boss.GetComponentsInChildren<Transform>(true);
        var kp = new Vector3[kemikler.Length];
        var kr = new Quaternion[kemikler.Length];
        for (int i = 0; i < kemikler.Length; i++) { kp[i] = kemikler[i].localPosition; kr[i] = kemikler[i].localRotation; }

        roar.SampleAnimation(boss.gameObject, 0f);
        Quaternion dinlenme = cene.localRotation, acik = dinlenme;
        float enBuyuk = 0f;
        for (int i = 1; i <= 30; i++)
        {
            roar.SampleAnimation(boss.gameObject, roar.length * i / 30f);
            float a = Quaternion.Angle(dinlenme, cene.localRotation);
            if (a > enBuyuk) { enBuyuk = a; acik = cene.localRotation; }
        }
        // sahnede pozu geri koy (animatör zaten üstüne yazar, sarkan zincirler zıplamasın)
        for (int i = 0; i < kemikler.Length; i++) kemikler[i].SetLocalPositionAndRotation(kp[i], kr[i]);
        ceneVar = enBuyuk > 4f;
        if (ceneVar) ceneAcik = Quaternion.Inverse(dinlenme) * acik;
    }

    void SesKur()
    {
        soz = Resources.Load<AudioClip>("BossGirisi/boss_soz");
        kukreme = Resources.Load<AudioClip>("BossGirisi/boss_kukreme");
        darbeAlt = Resources.Load<AudioClip>("BossGirisi/boss_darbe");
        TextAsset z = Resources.Load<TextAsset>("BossGirisi/boss_soz_zarf");
        if (z != null)
        {
            string[] s = z.text.Split(new[] { ' ', '\n', '\r', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            zarf = new float[s.Length];
            for (int i = 0; i < s.Length; i++) float.TryParse(s[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out zarf[i]);
        }
        // süre: zarfta son hecenin bittiği yer (yankı kuyruğu kükremeyi geciktirmesin)
        int son = -1;
        if (zarf != null) for (int i = 0; i < zarf.Length; i++) if (zarf[i] > 0.05f) son = i;
        if (son > 12) sozSure = (son + 1) / ZarfHizi + 0.1f;
        else if (soz != null && soz.length > 0.2f) sozSure = soz.length;

        SesKutuphanesi k = SesKutuphanesi.Al();
        sozKaynagi = Kaynak(k);
        efektKaynagi = Kaynak(k);
    }

    AudioSource Kaynak(SesKutuphanesi k)
    {
        var a = gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        a.priority = 0;
        a.ignoreListenerPause = false;
        if (k != null) a.outputAudioMixerGroup = k.efektGrubu;
        return a;
    }

    void TuvalleriGizle()
    {
        // tuvali kapatmak olmaz (bazı kodlar yazı.canvas'a bakıyor), saydam yapıyoruz
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || !c.enabled) continue;
            CanvasGroup g = c.GetComponent<CanvasGroup>();
            var t = new GizliTuval { eklendi = g == null };
            t.grup = g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
            t.alfa = t.grup.alpha;
            t.grup.alpha = 0f;
            tuvaller.Add(t);
        }
    }

    // silahlar, kollar, bomba kameranın çocuğu; kamera boss'a gidince kadraja girmesin
    void GorselleriTopla()
    {
        var liste = new HashSet<Renderer>(kamera.GetComponentsInChildren<Renderer>(true));
        var oyuncu = FindObjectOfType<FirstPersonController>();
        if (oyuncu != null) liste.UnionWith(oyuncu.GetComponentsInChildren<Renderer>(true));
        var gm = GameManager.Instance;
        if (gm != null && gm.Weapons != null)
            foreach (GameObject w in gm.Weapons)
                if (w != null) liste.UnionWith(w.GetComponentsInChildren<Renderer>(true));
        foreach (Renderer r in liste)
        {
            if (r == null) continue;
            gizliler.Add(r);
            gizliDurum.Add(r.enabled);
            r.enabled = false;
        }
    }

    static void GirdiyiSifirla()
    {
        var girdi = FindObjectOfType<StarterAssetsInputs>();
        if (girdi == null) return;
        girdi.jump = false;
        girdi.sprint = false;
        girdi.move = Vector2.zero;
        girdi.look = Vector2.zero;
    }

    // kafa kemiğinin kökü boyunda: yüzün ortası kafaya / çeneye bağlı köşelerin ortası (kafa uzayında saklanır)
    Vector3 yuzYerel;
    bool yuzVar;

    void YuzHesapla()
    {
        if (bas == null) return;
        var b = new Bounds();
        bool ilk = true;
        foreach (SkinnedMeshRenderer smr in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh m = smr.sharedMesh;
            if (m == null || !m.isReadable) continue;
            Transform[] kemik = smr.bones;
            var secili = new bool[kemik.Length];
            bool bulundu = false;
            for (int i = 0; i < kemik.Length; i++)
                if (kemik[i] != null && (kemik[i] == bas || kemik[i] == cene)) { secili[i] = true; bulundu = true; }
            if (!bulundu) continue;
            BoneWeight[] w = m.boneWeights;
            if (w.Length != m.vertexCount) continue;
            var pisir = new Mesh();
            smr.BakeMesh(pisir);
            Vector3[] v = pisir.vertices;
            for (int i = 0; i < v.Length && i < w.Length; i++)
            {
                BoneWeight a = w[i];
                float g = (secili[a.boneIndex0] ? a.weight0 : 0f) + (secili[a.boneIndex1] ? a.weight1 : 0f)
                        + (secili[a.boneIndex2] ? a.weight2 : 0f) + (secili[a.boneIndex3] ? a.weight3 : 0f);
                if (g < 0.6f) continue;
                Vector3 p = smr.transform.TransformPoint(v[i]);
                if (ilk) { b = new Bounds(p, Vector3.zero); ilk = false; }
                else b.Encapsulate(p);
            }
            Destroy(pisir);
        }
        if (ilk || b.size.y < 0.1f) return;
        yuzYerel = bas.InverseTransformPoint(b.center);
        yuzVar = true;
    }

    float Olcek => Mathf.Clamp(boy / 2.7f, 0.6f, 2f);
    Vector3 YuzNoktasi() => yuzVar ? bas.TransformPoint(yuzYerel) : BasNoktasi() + Vector3.up * 0.25f * Olcek;
    Vector3 kukremeKonum;

    // ---------------------------------------------------------------- çekimler
    // iki çekim için de yer bulunduysa true (yedek: oyuncu gözünden uzun odak / tepeden)
    bool CekimleriSec(bool donebilir)
    {
        Vector3 bp = boss.transform.position;
        Vector3 yuz = YuzNoktasi();
        Vector3 gov = GenisHedef();
        float olcek = Olcek;

        // geniş: alçaktan, önden-yandan; boy baştan ayağa kadrajda (yüz, göğüs, kalça görünmeli).
        // önü kapalıysa (cepheye yakın şeritte yürüyor) yan / arka da aranır, boss kameranın olduğu açık tarafa döner
        Vector3 kal = kalca != null ? kalca.position : bp + Vector3.up * boy * 0.45f;
        float[] acilar = donebilir
            ? new[] { 24f, -24f, 38f, -38f, 12f, -12f, 55f, -55f, 0f, 75f, -75f, 100f, -100f, 125f, -125f, 150f, -150f, 180f }
            : new[] { 24f, -24f, 38f, -38f, 12f, -12f, 55f, -55f, 0f, 75f, -75f };
        if (Ara(bp, 0.5f, false, acilar, new[] { 5.4f * olcek, 6.2f * olcek, 4.6f * olcek, 3.9f * olcek }, new[] { gov, yuz, kal }, out Vector3 k))
        {
            genis.k0 = k;
            genis.k1 = Yaklas(k, gov, 0.12f, 0.12f);
            genis.fov0 = 42f; genis.fov1 = 37f;
            float a = Aci(k, bp);
            if (donebilir && Mathf.Abs(a) > 60f)
            {
                float don = a - Mathf.Sign(a) * 24f;
                ileri = Quaternion.Euler(0f, don, 0f) * ileri;
                yuz = bp + Quaternion.Euler(0f, don, 0f) * (yuz - bp);
            }
        }
        else genis = Yedek(yuz, 0.9f);

        // yakın: yüz, göz hizasının biraz altından
        if (Ara(bp, yuz.y - 0.12f * olcek, true, new[] { 14f, -14f, 26f, -26f, 0f, 40f, -40f, 60f, -60f },
                new[] { 2.6f * olcek, 3.0f * olcek, 2.3f * olcek, 3.5f * olcek }, new[] { yuz }, out k))
        {
            yakin.k0 = k;
            yakin.k1 = Yaklas(k, yuz, 0.08f, 0f);
            yakin.fov0 = 31f; yakin.fov1 = 28f;
        }
        else yakin = Yedek(yuz, 0.38f);

        // kükrerken öne atılıyor: kamera geri itilir
        kukremeKonum = yakin.k1;
        Vector3 geri = yakin.k1 - yuz;
        geri.y = 0f;
        if (!yakin.tele && geri.sqrMagnitude > 0.01f)
        {
            foreach (float u in new[] { 1.5f, 1.0f, 0.6f })
            {
                Vector3 p = yakin.k1 + geri.normalized * u * olcek + Vector3.up * 0.25f * olcek;
                if (Bos(p, 0.3f) && Gorur(p, yuz)) { kukremeKonum = p; break; }
            }
        }

        Rapor = string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "boy {0:F2} yuz {8:F2} m{9} | genis {1} {2:F1} m aci {3:F0} | yakin {4} {5:F1} m aci {6:F0} | kukreme geri {10:F1} m | cene {7}",
            boy, genis.tele ? "YEDEK" : "alt-aci", Vector3.Distance(genis.k0, bp), Aci(genis.k0, bp),
            yakin.tele ? "YEDEK" : "yuz", Vector3.Distance(yakin.k0, yuz), Aci(yakin.k0, bp), ceneVar ? "var" : "yok",
            yuz.y - bp.y, yuzVar ? "" : " (tahmin)", Vector3.Distance(kukremeKonum, yakin.k1));
        return !genis.tele && !yakin.tele;
    }

    float Aci(Vector3 k, Vector3 merkez)
    {
        Vector3 d = k - merkez;
        d.y = 0f;
        return Vector3.SignedAngle(ileri, d, Vector3.up);
    }

    // test kaydı için: son aramada adayların neden elendiği (zemin yok / başka kat / dolu / görmüyor)
    public static string SonNeden = "";

    // merkezin çevresinde (gidiş yönüne göre açı / uzaklık) boş, zemini olan ve hedefleri gören ilk yer
    bool Ara(Vector3 merkez, float yukseklik, bool mutlak, float[] acilar, float[] uzakliklar, Vector3[] hedefler, out Vector3 sonuc)
    {
        float enIyi = float.MaxValue;
        sonuc = Vector3.zero;
        int zeminYok = 0, kat = 0, dolu = 0, gormez = 0;
        for (int ai = 0; ai < acilar.Length; ai++)
        {
            for (int ui = 0; ui < uzakliklar.Length; ui++)
            {
                Vector3 yon = Quaternion.Euler(0f, acilar[ai], 0f) * ileri;
                Vector3 p = merkez + yon * uzakliklar[ui];
                p.y = merkez.y + 2.5f;
                if (!Zemin(p, out Vector3 zemin)) { zeminYok++; continue; }
                p.y = mutlak ? Mathf.Max(yukseklik, zemin.y + 0.35f) : zemin.y + yukseklik;
                // zemin boss'un ayağından çok aşağıda / yukarıda: başka kat, çatı vb.
                if (Mathf.Abs(zemin.y - merkez.y) > 1.2f) { kat++; continue; }
                if (!Bos(p, 0.3f)) { dolu++; continue; }
                bool gorur = true;
                foreach (Vector3 h in hedefler) if (!Gorur(p, h)) { gorur = false; if (gormez == 0) ilkEngel = NeKesiyor(p, h); break; }
                if (!gorur) { gormez++; continue; }
                float puan = ai * 1.0f + ui * 1.4f;
                if (puan < enIyi) { enIyi = puan; sonuc = p; }
            }
        }
        if (enIyi == float.MaxValue) SonNeden = "zemin yok " + zeminYok + ", kat " + kat + ", dolu " + dolu + ", gormez " + gormez + " (ilk: " + ilkEngel + ")";
        return enIyi < float.MaxValue;
    }

    string ilkEngel = "";

    string NeKesiyor(Vector3 p, Vector3 h)
    {
        var s = new System.Text.StringBuilder();
        Vector3 d = h - p;
        float u = d.magnitude;
        foreach (RaycastHit hit in Physics.RaycastAll(p, d / u, u, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(hit.collider) && hit.collider.GetComponentInParent<Dusman>() == null) s.Append(hit.collider.name).Append(" L").Append(hit.collider.gameObject.layer).Append(' ');
        foreach (RaycastHit hit in Physics.RaycastAll(h, -d / u, u, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(hit.collider) && hit.collider.GetComponentInParent<Dusman>() == null) s.Append("ters:").Append(hit.collider.name).Append(' ');
        var isin = new Ray(p, d / u);
        for (int i = 0; i < engeller.Count; i++)
            if (engeller[i].IntersectRay(isin, out float t) && t < u - 0.25f) s.Append("cizim:").Append(engelAdlari[i]).Append(' ');
        return s.ToString();
    }

    // aşağıdaki ilk zemin; boss ve öbür zombiler sayılmaz (sokak zombiyle dolunca kafalarına yer sanıyordu)
    bool Zemin(Vector3 p, out Vector3 nokta)
    {
        nokta = p;
        float enYakin = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(p, Vector3.down, 6f, maske, QueryTriggerInteraction.Ignore))
        {
            if (BossunMu(hit.collider) || hit.collider.GetComponentInParent<Dusman>() != null) continue;
            if (hit.distance < enYakin) { enYakin = hit.distance; nokta = hit.point; }
        }
        return enYakin < float.MaxValue;
    }

    Vector3 Yaklas(Vector3 k, Vector3 hedef, float oran, float yuksel)
    {
        Vector3 d = hedef - k;
        d.y = 0f;
        Vector3 p = k + d * oran + Vector3.up * yuksel;
        return Bos(p, 0.25f) && Gorur(p, hedef) ? p : k;
    }

    // yer bulunamazsa oyuncunun gözünden, uzun odakla; o da görmüyorsa tepeden
    Cekim Yedek(Vector3 hedef, float kadraj)
    {
        var c = new Cekim { tele = true };
        Vector3 goz = kamera.transform.position;
        float u = Vector3.Distance(goz, hedef);
        if (Gorur(goz, hedef))
        {
            c.k0 = goz;
            c.k1 = goz + (hedef - goz) * 0.02f;
        }
        else
        {
            c.k0 = boss.transform.position + Vector3.up * (boy + 3.5f) + ileri * 4f;
            if (!Bos(c.k0, 0.3f)) c.k0 = goz;
            c.k1 = c.k0;
            u = Vector3.Distance(c.k0, hedef);
        }
        float fov = Mathf.Clamp(2f * Mathf.Atan(boy * kadraj / Mathf.Max(1f, u)) * Mathf.Rad2Deg, 7f, 45f);
        c.fov0 = fov * 1.08f;
        c.fov1 = fov;
        return c;
    }

    bool BossunMu(Collider c) => c != null && c.transform.IsChildOf(boss.transform);

    bool Bos(Vector3 p, float r)
    {
        foreach (Collider c in Physics.OverlapSphere(p, r, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(c)) return false;
        foreach (Bounds b in engeller) if (b.SqrDistance(p) < r * r) return false;
        return true;
    }

    // iki yönden: kamera bir binanın içine düşerse duvarın arka yüzü ışını kesmiyor; çarpıştırıcısız duvarlar ayrıca
    bool Gorur(Vector3 p, Vector3 h) => Acik(p, h) && Acik(h, p) && !EngelKesiyor(p, h);

    bool EngelKesiyor(Vector3 p, Vector3 h)
    {
        Vector3 d = h - p;
        float u = d.magnitude;
        if (u < 0.01f) return false;
        var isin = new Ray(p, d / u);
        foreach (Bounds b in engeller)
            if (b.IntersectRay(isin, out float t) && t < u - 0.25f) return true;
        return false;
    }

    bool Acik(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float u = d.magnitude;
        if (u < 0.01f) return true;
        // öbür zombiler engel sayılmaz: ağır çekimde kadrajdan geçerler
        foreach (RaycastHit hit in Physics.RaycastAll(a, d / u, u, maske, QueryTriggerInteraction.Ignore))
            if (!BossunMu(hit.collider) && hit.collider.GetComponentInParent<Dusman>() == null) return false;
        return true;
    }

    Vector3 BasNoktasi() => bas != null ? bas.position : boss.transform.position + Vector3.up * boy * 0.9f;
    Vector3 GenisHedef() => gogus != null && bas != null
        ? Vector3.Lerp(gogus.position, YuzNoktasi(), 0.35f)
        : boss.transform.position + Vector3.up * boy * 0.62f;

    // ---------------------------------------------------------------- görünüm
    void EfektKur()
    {
        var go = new GameObject("BossGirisiEfekti");
        go.transform.SetParent(transform, false);
        hacim = go.AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.priority = 60f;
        hacim.weight = 0f;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();

        var renk = profil.Add<ColorAdjustments>(false);
        renk.postExposure.Override(0.1f + 0.45f * gece);
        renk.contrast.Override(16f);
        renk.saturation.Override(-18f);
        var beyaz = profil.Add<WhiteBalance>(false);
        beyaz.temperature.Override(-8f);
        var vin = profil.Add<Vignette>(false);
        vin.intensity.Override(0.42f);
        vin.smoothness.Override(0.45f);
        var tane = profil.Add<FilmGrain>(false);
        tane.type.Override(FilmGrainLookup.Medium3);
        tane.intensity.Override(0.22f);
        tane.response.Override(0.8f);
        sapma = profil.Add<ChromaticAberration>(false);
        sapma.intensity.Override(0.08f);
        alan = profil.Add<DepthOfField>(false);
        alan.mode.Override(DepthOfFieldMode.Bokeh);
        alan.focusDistance.Override(6f);
        alan.focalLength.Override(55f);
        alan.aperture.Override(3.2f);
        hacim.profile = profil;
    }

    void IsikKur()
    {
        // ön ışık kamerayla gelir, boss gece de görünsün; arkadan soğuk kenar ışığı
        anaIsik = new GameObject("BossAnaIsik").AddComponent<Light>();
        anaIsik.transform.SetParent(transform, false);
        anaIsik.type = LightType.Spot;
        anaIsik.spotAngle = 55f;
        anaIsik.range = 30f;
        anaIsik.color = new Color(1f, 0.88f, 0.76f);
        anaIsik.intensity = 1f;
        anaIsik.shadows = LightShadows.None;

        kenarIsik = new GameObject("BossKenarIsik").AddComponent<Light>();
        kenarIsik.transform.SetParent(transform, false);
        kenarIsik.type = LightType.Directional;
        kenarIsik.color = new Color(0.55f, 0.68f, 1f);
        kenarIsik.intensity = Mathf.Lerp(0.35f, 1.3f, gece);
        kenarIsik.shadows = LightShadows.None;
        anaIsik.enabled = kenarIsik.enabled = false;
    }

    // ---------------------------------------------------------------- akış
    void Update()
    {
        if (!basladi || bitti || devredildi || atlandi || zaman < 0.6f) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            atlandi = true;
            atlaZamani = zaman;
            if (sozKaynagi != null) sozKaynagi.Stop();
        }
    }

    // gerçek zaman: dünya yavaşken de (kayıtta da) sinematik kendi hızında
    static float GercekDt() => Time.timeScale > 0.001f ? Time.deltaTime / Time.timeScale : Time.unscaledDeltaTime;

    void LateUpdate()
    {
        if (bitti) return;
        if (!basladi) { Bekle(); return; }
        try { Adim(); }
        catch (System.Exception e)
        {
            Debug.LogWarning("Boss girişi hata verdi, atlanıyor: " + e);
            Sonlandir();
        }
    }

    void Adim()
    {
        float dt = Mathf.Min(GercekDt(), 0.05f);
        zaman += dt;

        if (!devredildi)
        {
            // oyun bitti / zamanı başkası aldı / boss yok oldu: hemen bırak
            if (!Mathf.Approximately(Time.timeScale, DunyaHizi) || boss == null || dusman == null || dusman.OlduMu)
            {
                zamanBizde = false;
                Devret();
                Bitir();
                return;
            }
            Akis();
            KameraUygula(dt);
            KemikUygula(dt);
            foreach (Renderer r in gizliler) if (r != null) r.enabled = false;
            float son = atlandi ? atlaZamani + 0.22f : cikis + 0.28f;
            if (zaman >= son) Devret();
        }
        else if (zaman >= devirZamani + 0.75f)
        {
            Bitir();
            return;
        }
        flas = Mathf.MoveTowards(flas, 0f, dt * 3.5f);
        ArayuzGuncelle();
    }

    void Akis()
    {
        // ajan ağa geç oturduysa da yürümesin
        dusman.Durdur(true);
        if (!girisVerildi && zaman >= ABas)
        {
            girisVerildi = true;
            if (animator != null)
            {
                animator.speed = 1f / DunyaHizi;
                if (!string.IsNullOrEmpty(boss.girisTetikleyici)) animator.SetTrigger(boss.girisTetikleyici);
            }
            SesKutuphanesi k = SesKutuphanesi.Al();
            if (k != null && k.bossGeliyor != null) efektKaynagi.PlayOneShot(k.bossGeliyor, 0.9f);
            titreme = Mathf.Max(titreme, 0.45f);
            anaIsik.enabled = kenarIsik.enabled = true;
        }

        if (animator != null && girisVerildi && !tutuldu && !atlandi)
        {
            AnimatorStateInfo d = animator.GetCurrentAnimatorStateInfo(0);
            if (d.IsName("Intro"))
            {
                introyaGirdi = true;
                if (d.normalizedTime >= TutmaNoktasi || animator.IsInTransition(0)) Tut();
            }
            else if (introyaGirdi || zaman > ABas + 3.2f) Tut();
        }

        if (!sozCaldi && zaman >= sozBas && !atlandi)
        {
            sozCaldi = true;
            if (soz != null) { sozKaynagi.clip = soz; sozKaynagi.volume = 1f; sozKaynagi.Play(); }
        }

        if (!kukredi && zaman >= kukremeBas && !atlandi)
        {
            kukredi = true;
            if (animator != null)
            {
                animator.speed = 1f / DunyaHizi;
                animator.SetTrigger("Ciglik");
            }
            if (kukreme != null) efektKaynagi.PlayOneShot(kukreme, 0.8f);
            titreme = Mathf.Max(titreme, 0.75f);
            flas = Mathf.Max(flas, 0.25f);
        }
    }

    void Tut()
    {
        tutuldu = true;
        animator.speed = 0f;
    }

    // boss yere vurunca / adım atınca (BossZombi animasyon olaylarından)
    public void Darbe(float guc)
    {
        if (!basladi || devredildi) return;
        titreme = Mathf.Max(titreme, guc);
        if (guc >= 0.8f)
        {
            flas = Mathf.Max(flas, 0.45f);
            if (darbeAlt != null) efektKaynagi.PlayOneShot(darbeAlt, 1f);
            // yağmurlu haritada yere vuruşla gök de çakar
            if (guc >= 1f && YagmurluHava.Aktif != null) YagmurluHava.Aktif.Cak(1f, true);
        }
    }

    static float Gurultu(float tohum, float x) => Mathf.PerlinNoise(tohum * 12.9898f, x) * 2f - 1f;

    void KameraUygula(float dt)
    {
        if (zaman < ABas) return;
        bool yakinda = zaman >= BBas;
        Cekim c = yakinda ? yakin : genis;
        int ci = yakinda ? 1 : 0;
        bool yeni = ci != sonCekim;
        sonCekim = ci;

        float u = yakinda ? (zaman - BBas) / Mathf.Max(0.5f, kukremeBas - BBas) : (zaman - ABas) / (BBas - ABas);
        u = Mathf.Clamp01(u);
        float e = 1f - (1f - u) * (1f - u);
        Vector3 konum = Vector3.Lerp(c.k0, c.k1, e);
        float fov = Mathf.Lerp(c.fov0, c.fov1, e);

        Vector3 hedef = yakinda ? YuzNoktasi() : GenisHedef();
        // kükreme: boss öne atılır, kamera sarsılarak geri itilir, kadraj genişler
        if (yakinda && kukredi)
        {
            float g = Mathf.Clamp01((zaman - kukremeBas - 0.1f) / 0.5f);
            g = 1f - (1f - g) * (1f - g) * (1f - g);
            konum = Vector3.Lerp(konum, kukremeKonum, g);
            fov += 7f * g;
            hedef = Vector3.Lerp(hedef, GenisHedef(), 0.4f * g);
        }
        bakis = yeni ? hedef : Vector3.Lerp(bakis, hedef, 1f - Mathf.Exp(-7f * dt));

        // elde çekim: yavaş salınım + darbe titremesi
        float t = zaman;
        float tit = titreme * titreme;
        float el = c.tele ? 0.12f : 0.35f;
        Vector3 sars = new Vector3(Gurultu(1f, t * 0.6f), Gurultu(2f, t * 0.5f), Gurultu(3f, t * 0.4f)) * el;
        sars += new Vector3(Gurultu(4f, t * 23f), Gurultu(5f, t * 21f), Gurultu(6f, t * 19f)) * (2.4f * tit);
        Vector3 yon = bakis - konum;
        Quaternion don = Quaternion.LookRotation(yon.sqrMagnitude > 1e-4f ? yon : ileri, Vector3.up) * Quaternion.Euler(sars.x, sars.y, sars.z);
        Vector3 kayma = new Vector3(Gurultu(7f, t * 0.7f), Gurultu(8f, t * 0.6f), 0f) * 0.012f + Random.insideUnitSphere * 0.03f * tit;
        kamera.transform.SetPositionAndRotation(konum + kayma, don);
        kamera.fieldOfView = fov;
        titreme = Mathf.MoveTowards(titreme, 0f, dt * 1.4f);

        hacim.weight = 1f;
        alan.focusDistance.value = Mathf.Max(0.5f, yon.magnitude);
        alan.focalLength.value = yakinda ? 70f : 50f;
        sapma.intensity.value = Mathf.Clamp01(0.08f + titreme * 0.7f);

        // ön ışık kameranın sağ üstünden boss'a; şiddet uzaklığın karesiyle, yakın çekimde boss yanmasın
        Vector3 ip = konum + don * new Vector3(0.9f, 0.6f, 0f);
        anaIsik.transform.SetPositionAndRotation(ip, Quaternion.LookRotation(bakis - ip));
        float d2 = (bakis - ip).sqrMagnitude;
        anaIsik.intensity = Mathf.Clamp(Mathf.Lerp(0.45f, 0.95f, gece) * d2, 1f, 60f);
        Vector3 arka = boss.transform.position - konum;
        arka.y = 0f;
        if (arka.sqrMagnitude > 0.01f) kenarIsik.transform.rotation = Quaternion.LookRotation((-arka.normalized + Vector3.down * 0.55f).normalized);
    }

    // kafa yakın çekimde kameraya döner, çene sözle oynar
    void KemikUygula(float dt)
    {
        float hedefAgirlik = zaman >= BBas - 0.15f && !kukredi && !atlandi ? 1f : 0f;
        kafaAgirlik = Mathf.MoveTowards(kafaAgirlik, hedefAgirlik, dt * (hedefAgirlik > 0f ? 2.2f : 3.5f));
        if (bas != null && kafaAgirlik > 0.001f)
        {
            Vector3 yon = kamera.transform.position - bas.position;
            Quaternion d = Quaternion.FromToRotation(boss.transform.forward, yon.normalized);
            d = Quaternion.RotateTowards(Quaternion.identity, d, 26f);
            float w = kafaAgirlik * kafaAgirlik * (3f - 2f * kafaAgirlik);
            bas.rotation = Quaternion.Slerp(Quaternion.identity, d, w * 0.85f) * bas.rotation;
        }

        float acik = 0f;
        float st = zaman - sozBas;
        if (sozCaldi && !atlandi && st >= 0f && st <= sozSure)
        {
            if (zarf != null && zarf.Length > 0) acik = zarf[Mathf.Clamp(Mathf.FloorToInt(st * ZarfHizi), 0, zarf.Length - 1)];
            else acik = 0.5f + 0.5f * Mathf.Sin(st * 17f);
        }
        ceneAci = Mathf.Lerp(ceneAci, acik, 1f - Mathf.Exp(-dt * 28f));
        if (ceneVar && cene != null && ceneAci > 0.001f)
            cene.localRotation = cene.localRotation * Quaternion.Slerp(Quaternion.identity, ceneAcik, Mathf.Clamp01(ceneAci) * 0.75f);
    }

    // ---------------------------------------------------------------- arayüz
    void ArayuzGuncelle()
    {
        if (arayuz == null) return;
        float serit = devredildi ? 1f - Mathf.SmoothStep(0f, 1f, (zaman - devirZamani) / 0.6f) : Mathf.SmoothStep(0f, 1f, zaman / 0.35f);
        arayuz.Serit(serit);

        float karart;
        if (devredildi) karart = 1f - Mathf.SmoothStep(0f, 1f, (zaman - devirZamani - 0.05f) / 0.55f);
        else if (atlandi) karart = Mathf.Clamp01((zaman - atlaZamani) / 0.2f);
        else if (zaman < ABas) karart = zaman / ABas;
        else if (zaman >= cikis) karart = Mathf.Clamp01((zaman - cikis) / 0.28f);
        else karart = 1f - Mathf.SmoothStep(0f, 1f, (zaman - ABas) / 0.45f);
        // vuruşta ekran kor rengiyle bir an parlar
        if (flas > karart) arayuz.Karart(flas, 1f, new Color(1f, 0.78f, 0.55f));
        else arayuz.Karart(karart, 0f, Color.black);

        bool yazi = !atlandi && !devredildi;
        float gb = ABas + 0.95f, gs = BBas + 0.05f - gb;
        float gt = zaman - gb;
        bool adGorunur = yazi && gt >= 0f && gt <= gs;
        arayuz.Gorev(adGorunur ? "BÜYÜK TEHDİT" : null, adGorunur ? boss.bossAdi : null, boss.unvan, adGorunur ? gt : -1f, gs);

        float vb = sozBas - 0.05f, vs = kukremeBas + 1.1f - vb;
        float vt = zaman - vb;
        bool sozGorunur = yazi && vt >= 0f && vt <= vs && !string.IsNullOrEmpty(boss.soz);
        arayuz.Vurgu(sozGorunur ? boss.soz : null, sozGorunur ? vt : -1f, vs);
        arayuz.YaziZemini(0f);
        arayuz.Atla(yazi ? Mathf.Clamp01((zaman - 1.0f) / 0.5f) * 0.7f : 0f);
    }

    // ---------------------------------------------------------------- bitiş
    // siyahta: kamerayı, arayüzü, silahı, zamanı geri ver; boss yürüsün
    void Devret()
    {
        if (devredildi) return;
        devredildi = true;
        devirZamani = zaman;

        if (brain != null) brain.enabled = brainAcikti;
        if (kamera != null)
        {
            kamera.fieldOfView = fov0;
            if (kameraVerisi != null) kameraVerisi.renderPostProcessing = sonIsleme0;
        }
        foreach (GizliTuval t in tuvaller)
        {
            if (t.grup == null) continue;
            if (t.eklendi) Destroy(t.grup);
            else t.grup.alpha = t.alfa;
        }
        tuvaller.Clear();
        for (int i = 0; i < gizliler.Count; i++)
            if (gizliler[i] != null) gizliler[i].enabled = gizliDurum[i];
        gizliler.Clear();
        GirdiyiSifirla();

        if (animator != null) animator.speed = animHiz0;
        if (boss != null && boss.toz != null)
        {
            var m = boss.toz.main;
            m.simulationSpeed = tozHiz0;
        }
        if (dusman != null) dusman.zararGormezMi = false;
        if (atlandi)
        {
            if (sozKaynagi != null) sozKaynagi.Stop();
            if (efektKaynagi != null) efektKaynagi.Stop();
        }

        if (hacim != null)
        {
            Destroy(hacim.profile);
            Destroy(hacim.gameObject);
        }
        if (anaIsik != null) Destroy(anaIsik.gameObject);
        if (kenarIsik != null) Destroy(kenarIsik.gameObject);

        if (zamanBizde)
        {
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
            // silah ele aşağıdan, karartma açılırken gelsin
            if (SilahDegistirme.Instance != null) SilahDegistirme.Instance.ElineAl(0.3f);
        }

        System.Action f = bitince;
        bitince = null;
        if (f != null) f();
    }

    void Bitir()
    {
        if (bitti) return;
        bitti = true;
        if (dusman != null) dusman.CanDegisti -= Vuruldu;
        if (arayuz != null) arayuz.Yok();
        arayuz = null;
        Destroy(gameObject, 4f);
        enabled = false;
        if (Aktif == this) Aktif = null;
    }

    void Sonlandir()
    {
        try { Devret(); }
        catch (System.Exception e) { Debug.LogWarning("Boss girişi devri sırasında hata: " + e); }
        if (zamanBizde)
        {
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
        }
        System.Action f = bitince;
        bitince = null;
        if (f != null) f();
        Bitir();
    }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        if (dusman != null) dusman.CanDegisti -= Vuruldu;
        if (!devredildi)
        {
            if (brain != null) brain.enabled = brainAcikti;
            if (zamanBizde)
            {
                Time.timeScale = 1f;
                GameManager.isGamePaused = false;
            }
            if (arayuz != null) arayuz.Yok();
        }
    }
}
