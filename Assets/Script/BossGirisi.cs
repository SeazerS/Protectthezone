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
    const float ABas = 0.25f, BBas = 3.6f;
    // kayıt aracı sinematiğin seslerini (ad, şiddet) buradan duyar
    public static System.Action<string, float> SesOlayi;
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
    AudioClip soz, kukreme, darbeAlt, yukselis, vurguSes, gumleme, kalpSes, lambaSes, ugultu;
    LensDistortion bukulme;
    ColorAdjustments renkAyari;
    float bukulmeDarbe, yumruk;

    // yere vuruş anı (sinematik saatiyle) ve yeri; olay gelmezse tahmini anda kendimiz vururuz
    float darbeAni = -1f, darbeTahmini = 1.25f;
    Vector3 darbeNoktasi;
    bool yukselisCaldi, vurguCaldi, yakinSesCaldi;
    ParticleSystem halka, sicrama, buhar, gozPs;
    Material halkaMat, sicramaMat, gozMat;
    Light darbeIsigi, gozIsigi;
    float darbeIsikAni = -10f;
    readonly List<ParticleSystem> hizlananlar = new List<ParticleSystem>();
    readonly List<GameObject> gecici = new List<GameObject>();

    // gözler: modelin kendi göz malzemesi kızıl yanar, üstünde parıltı
    SkinnedMeshRenderer gozRend;
    int gozSira = -1;
    readonly List<Vector3> gozYerel = new List<Vector3>();
    MaterialPropertyBlock gozMpb;
    float gozIsik;

    // "son ışık da sönecek": çevredeki lambalar titrer, vuruşta yakındakiler patlar, kükremede hepsi söner; devirden sonra geri yanar
    class Lamba { public SokakLambasi s; public float uzak, gecikme, tohum, patlamaAni; public bool patladi; }
    readonly List<Lamba> lambalar = new List<Lamba>();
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
            g.DarbeAniBul();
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
        // 25.11: kayıp ağır çekiminde de başlamasın (kayıp perdesini gizleyip duyuru yapıyordu)
        if (GameManager.isGamePaused || Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.OyunBitti)) return;
        // karantinada önce gece çöksün
        if (BossAtmosferi.GeceIniyor && !vuruldu) return;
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
        // video sürerken boss dışındaki zombiler donar (yürümez, vurmaz, yeni zombi doğmaz); devirde kaldıkları yerden sürer
        Dusman.DunyayiDondur(true, dusman);
        // 08.12 konuşurken arkada zombiler duyuluyordu: zombi / alarm / siren susar, hava kısılır, yalnız boss kalır
        SesKapisi.Sinematik(true);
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
        // yakın çekimde önce gözler yanar, sonra konuşur
        sozBas = BBas + 0.6f;
        kukremeBas = sozBas + sozSure + 0.25f;
        cikis = kukremeBas + 1.8f;

        EfektKur();
        IsikKur();
        LambalariTopla();
        EkEfektKur();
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
        // 05.12: İngilizcede boss İngilizce konuşur (fragmanla aynı ses: "Quarantine is over... The execution begins.")
        string sozAd = Dil.Ingilizce && Resources.Load<AudioClip>("BossGirisi/boss_soz_en") != null ? "BossGirisi/boss_soz_en" : "BossGirisi/boss_soz";
        soz = Resources.Load<AudioClip>(sozAd);
        kukreme = Resources.Load<AudioClip>("BossGirisi/boss_kukreme");
        darbeAlt = Resources.Load<AudioClip>("BossGirisi/boss_darbe");
        yukselis = Resources.Load<AudioClip>("BossGirisi/boss_yukselis");
        vurguSes = Resources.Load<AudioClip>("BossGirisi/boss_vurgu");
        gumleme = Resources.Load<AudioClip>("BossGirisi/boss_gumleme");
        kalpSes = Resources.Load<AudioClip>("BossGirisi/boss_kalp");
        lambaSes = Resources.Load<AudioClip>("BossGirisi/boss_lamba");
        ugultu = Resources.Load<AudioClip>("BossGirisi/boss_ugultu");
        TextAsset z = Resources.Load<TextAsset>(sozAd + "_zarf");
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

    void Cal(AudioClip c, float ses)
    {
        if (c == null || efektKaynagi == null) return;
        efektKaynagi.PlayOneShot(c, ses);
        SesOlayi?.Invoke(c.name, ses);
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
        silah0 = AktifSilah();
    }

    // video başlarken eldeki silah (devirde görünürlük buna göre düzeltilir)
    SilahTemel silah0;

    static SilahTemel AktifSilah()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Weapons == null) return null;
        foreach (GameObject w in gm.Weapons)
        {
            SilahTemel s = w != null ? w.GetComponent<SilahTemel>() : null;
            if (s != null && s.silahAktif) return s;
        }
        return null;
    }

    // video başlarken süren silah değişimi videoda tamamlanıyor: kayıtlı durum eski silahı açık, yenisini kapalı bırakıyordu
    void SilahGorunumunuDuzelt()
    {
        SilahTemel simdi = AktifSilah();
        if (silah0 == null || simdi == null || simdi == silah0) return;
        foreach (Renderer r in silah0.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        foreach (Renderer r in simdi.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
    }

    // bitis: basılı tutulan W / Shift yeniden okunur (PlayerInput yalnız değer değişince mesaj yolluyor, bırakıp yeniden basmak gerekiyordu)
    static void GirdiyiSifirla(bool bitis = false)
    {
        var girdi = FindObjectOfType<StarterAssetsInputs>();
        if (girdi == null) return;
        girdi.jump = false;
        girdi.sprint = false;
        girdi.move = Vector2.zero;
        girdi.look = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        if (!bitis) return;
        try
        {
            var pi = girdi.GetComponent<UnityEngine.InputSystem.PlayerInput>();
            if (pi == null || pi.actions == null) return;
            var m = pi.actions.FindAction("Move");
            var s = pi.actions.FindAction("Sprint");
            if (m != null) girdi.move = m.ReadValue<Vector2>();
            if (s != null) girdi.sprint = s.IsPressed();
        }
        catch (System.Exception e)
        {
            // devir yarıda kalmasın: okunamazsa sıfır kalır
            Debug.LogWarning("Boss girişi: basılı tuşlar okunamadı: " + e.Message);
        }
#endif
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
            if (gozSira < 0) GozHesapla(smr, pisir);
            Destroy(pisir);
        }
        if (ilk || b.size.y < 0.1f) return;
        yuzYerel = bas.InverseTransformPoint(b.center);
        yuzVar = true;
        // doğarken kafa dik, gövdeyle aynı yöne bakıyor: yüzün önü kafa uzayında
        yuzIleriYerel = bas.InverseTransformDirection(boss.transform.forward);
    }

    Vector3 yuzIleriYerel = Vector3.zero;

    // modelde göz ayrı malzeme (EB_Goz): kızıl yakılır; iki gözün ortası kafa uzayında (parıltı için)
    void GozHesapla(SkinnedMeshRenderer smr, Mesh pisir)
    {
        Material[] ms = smr.sharedMaterials;
        for (int i = 0; i < ms.Length && i < pisir.subMeshCount; i++)
        {
            if (ms[i] == null || !ms[i].name.Contains("Goz")) continue;
            gozRend = smr;
            gozSira = i;
            int[] ucgen = pisir.GetTriangles(i);
            Vector3[] v = pisir.vertices;
            Vector3 sol = Vector3.zero, sag = Vector3.zero;
            int ns = 0, nr = 0;
            foreach (int k in ucgen)
            {
                Vector3 p = smr.transform.TransformPoint(v[k]);
                if (boss.transform.InverseTransformPoint(p).x < 0f) { sol += p; ns++; }
                else { sag += p; nr++; }
            }
            if (ns > 0) gozYerel.Add(bas.InverseTransformPoint(sol / ns));
            if (nr > 0) gozYerel.Add(bas.InverseTransformPoint(sag / nr));
            return;
        }
    }

    // giriş klibinde yere vuruş olayının zamanı: yükselen ses tam vuruşta bitsin
    void DarbeAniBul()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        foreach (AnimationClip c in animator.runtimeAnimatorController.animationClips)
        {
            if (c == null) continue;
            foreach (AnimationEvent e in c.events)
                if (e.functionName == "YereVur") { darbeTahmini = ABas - 0.02f + e.time; return; }
        }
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

        // yakın: yüz, göz hizasından (daha alçaktan maskenin üst kenarı gözleri örtüyor)
        float kamY = yuz.y - 0.12f * olcek;
        if (gozYerel.Count > 0 && bas != null)
        {
            float gy = 0f;
            foreach (Vector3 g in gozYerel) gy += bas.TransformPoint(g).y;
            kamY = gy / gozYerel.Count - 0.02f * olcek;
        }
        if (Ara(bp, kamY, true, new[] { 14f, -14f, 26f, -26f, 0f, 40f, -40f, 60f, -60f },
                new[] { 2.6f * olcek, 3.0f * olcek, 2.3f * olcek, 3.5f * olcek }, new[] { yuz }, out k))
        {
            yakin.k0 = k;
            yakin.k1 = Yaklas(k, yuz, 0.2f, 0f);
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
            yuz.y - bp.y, yuzVar ? "" : " (tahmin)", Vector3.Distance(kukremeKonum, yakin.k1))
            + " | goz " + gozYerel.Count + (gozRend != null ? " " + gozRend.name + "#" + gozSira : " yok");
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

    // ---------------------------------------------------------------- önüne geçen zombiler
    // 14.12 kadrajda öbür zombiler boss'un önüne geçmesin: kamerayla boss arasına giren zombi sinematik boyunca gizlenir, devirde geri gelir
    class Kapatan { public Dusman d; public Renderer[] govde, hepsi; public bool gizli; }
    readonly List<Kapatan> kapatanlar = new List<Kapatan>();
    readonly List<Vector3> bossNoktalari = new List<Vector3>();
    bool kapatanHazir;
    // test kaydı okuyor
    public int GizlenenZombi { get; private set; }

    // ilk kesmede (ekran tam siyahken) bir kez: çekimlerin geçeceği bütün yerlerden bakılır, çekim ortasında zombi kaybolmaz
    void KapatanlariHazirla()
    {
        kapatanHazir = true;
        var set = new HashSet<Dusman>();
        foreach (Dusman d in Dusman.Hepsi) if (d != null) set.Add(d);
        foreach (Dusman d in FindObjectsOfType<Dusman>()) set.Add(d);
        foreach (Dusman d in set)
        {
            if (d == dusman || d.transform.IsChildOf(boss.transform)) continue;
            var govde = new List<Renderer>();
            foreach (Renderer r in d.GetComponentsInChildren<Renderer>(true))
                if (r is SkinnedMeshRenderer || r is MeshRenderer) govde.Add(r);
            if (govde.Count > 0) kapatanlar.Add(new Kapatan { d = d, govde = govde.ToArray(), hepsi = d.GetComponentsInChildren<Renderer>(true) });
        }
        // çekimlerin geçeceği yerler (geniş, yakın, kükremede geri itiliş) ve o anki bakış hedefleri
        Vector3 gov = GenisHedef(), yuz = YuzNoktasi();
        float yG = YatayYariAci(genis.fov0), yY = YatayYariAci(yakin.fov0 + 7f);
        for (int i = 0; i <= 4; i++)
        {
            KapatanlariGizle(Vector3.Lerp(genis.k0, genis.k1, i / 4f), gov, yG);
            KapatanlariGizle(Vector3.Lerp(yakin.k0, yakin.k1, i / 4f), yuz, yY);
        }
        for (int i = 1; i <= 3; i++) KapatanlariGizle(Vector3.Lerp(yakin.k1, kukremeKonum, i / 3f), Vector3.Lerp(yuz, gov, 0.4f), yY);
    }

    static float YatayYariAci(float fov) => Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;

    void BossNoktalariniTopla(Vector3 kam)
    {
        bossNoktalari.Clear();
        Vector3 bp = boss.transform.position;
        Vector3 gov = GenisHedef();
        bossNoktalari.Add(YuzNoktasi());
        bossNoktalari.Add(BasNoktasi());
        bossNoktalari.Add(gov);
        bossNoktalari.Add(kalca != null ? kalca.position : bp + Vector3.up * boy * 0.45f);
        bossNoktalari.Add(bp + Vector3.up * 0.15f * Olcek);
        Vector3 d = gov - kam;
        d.y = 0f;
        if (d.sqrMagnitude > 1e-4f)
        {
            Vector3 sag = Vector3.Cross(Vector3.up, d.normalized) * 0.4f * Olcek;
            bossNoktalari.Add(gov + sag);
            bossNoktalari.Add(gov - sag);
        }
        // kükremede öne atılır, kollar açılır: gövde kutusunun köşeleri de (merkeze %40 çekik)
        var rs = boss.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            for (int i = 0; i < 8; i++)
                bossNoktalari.Add(b.center + Vector3.Scale(b.extents * 0.6f, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
        }
    }

    void KapatanlariGizle(Vector3 kam, Vector3 bakis, float yatayYari)
    {
        BossNoktalariniTopla(kam);
        Vector3 ileriB = bakis - kam;
        foreach (Kapatan z in kapatanlar)
        {
            if (z.gizli || z.d == null || !Sinir(z.govde, out Bounds b)) continue;
            // ışın kalın: kutu her yandan 10 cm şişer
            b.Expand(0.2f);
            // kameraya 0.5 m'den yakın ve kadrajda olan da kapatır
            bool kapatir = false;
            if (b.SqrDistance(kam) < 0.5f * 0.5f)
            {
                Vector3 m = b.center - kam;
                float aci = Vector3.Angle(ileriB, m) - Mathf.Atan2(b.extents.magnitude, Mathf.Max(0.05f, m.magnitude)) * Mathf.Rad2Deg;
                kapatir = b.Contains(kam) || aci < yatayYari;
            }
            for (int i = 0; !kapatir && i < bossNoktalari.Count; i++)
            {
                Vector3 yon = bossNoktalari[i] - kam;
                float u = yon.magnitude;
                if (u < 0.05f) continue;
                if (b.IntersectRay(new Ray(kam, yon / u), out float t) && t < u - 0.1f) kapatir = true;
            }
            if (!kapatir) continue;
            z.gizli = true;
            GizlenenZombi++;
            foreach (Renderer r in z.hepsi)
            {
                if (r == null) continue;
                gizliler.Add(r);
                gizliDurum.Add(r.enabled);
                r.enabled = false;
            }
        }
    }

    static bool Sinir(Renderer[] rs, out Bounds b)
    {
        b = default;
        bool bulundu = false;
        foreach (Renderer r in rs)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!bulundu) { b = r.bounds; bulundu = true; }
            else b.Encapsulate(r.bounds);
        }
        return bulundu;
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
        renk.colorFilter.Override(Color.white);
        renkAyari = renk;
        // vuruşta ve kükremede görüntü bir an bükülür
        bukulme = profil.Add<LensDistortion>(false);
        bukulme.intensity.Override(0f);
        bukulme.scale.Override(1f);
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

    // ---------------------------------------------------------------- ek efektler
    void LambalariTopla()
    {
        Vector3 bp = boss.transform.position;
        foreach (SokakLambasi s in FindObjectsOfType<SokakLambasi>())
        {
            // jeneratör projektörleri (savunulan ışık) sönmez
            if (s == null || s.hepYanik) continue;
            Vector3 p = s.isiklar.Length > 0 && s.isiklar[0] != null ? s.isiklar[0].transform.position : s.transform.position;
            Vector3 d = p - bp;
            d.y = 0f;
            float u = d.magnitude;
            if (u > 60f) continue;
            lambalar.Add(new Lamba { s = s, uzak = u, gecikme = Random.Range(0f, 0.2f) + u * 0.012f, tohum = Random.value * 50f });
        }
    }

    void EkEfektKur()
    {
        Material kivilcimMat = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        Material halkaKaynak = Resources.Load<Material>("Efektler/Malzeme/namlu_halka_Ek");
        Material tozKaynak = Resources.Load<Material>("Efektler/Malzeme/DustPuffParticle_D");

        // şok dalgası: yerde genişleyen halka
        if (halkaKaynak != null)
        {
            halkaMat = new Material(halkaKaynak);
            halka = YeniPs("BossHalka", halkaMat, ParticleSystemRenderMode.HorizontalBillboard, 8);
            var bo = halka.sizeOverLifetime;
            bo.enabled = true;
            bo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.06f, 0f, 3.2f), new Keyframe(1f, 1f, 0.15f, 0f)));
            var rk = halka.colorOverLifetime;
            rk.enabled = true;
            rk.color = Solma(0.05f, 0.35f);
        }
        // yağmurlu haritada vuruş suyu sıçratır; 02.12 kışta kar savurur (beyaz, kısa iz, yavaş düşer)
        if (kivilcimMat != null && YagmurluHava.Aktif != null)
        {
            bool kis = YagmurluHava.KisAktif;
            sicramaMat = new Material(kivilcimMat);
            Renk(sicramaMat, kis ? new Color(0.92f, 0.94f, 0.97f, 1f) : new Color(0.75f, 0.85f, 1f, 1f));
            sicrama = YeniPs("BossSicrama", sicramaMat, ParticleSystemRenderMode.Stretch, 300);
            var ana = sicrama.main;
            ana.gravityModifier = kis ? 0.8f : 1.6f;
            var r = sicrama.GetComponent<ParticleSystemRenderer>();
            r.velocityScale = kis ? 0.02f : 0.05f;
            r.lengthScale = 1f;
        }
        // kükremede ağızdan buhar
        if (tozKaynak != null)
        {
            buhar = YeniPs("BossBuhar", new Material(tozKaynak), ParticleSystemRenderMode.Billboard, 160);
            var ts = buhar.textureSheetAnimation;
            ts.enabled = true;
            ts.numTilesX = ts.numTilesY = 2;
            ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 3.99f);
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            var bo = buhar.sizeOverLifetime;
            bo.enabled = true;
            bo.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.8f));
            var rk = buhar.colorOverLifetime;
            rk.enabled = true;
            rk.color = Solma(0.1f, 0.6f);
            var hiz = buhar.limitVelocityOverLifetime;
            hiz.enabled = true;
            hiz.drag = 1.6f;
        }
        // göz parıltısı
        if (kivilcimMat != null && gozYerel.Count > 0)
        {
            gozMat = new Material(kivilcimMat);
            Texture2D t = ParlamaDokusu();
            foreach (string ad in new[] { "_BaseMap", "_MainTex", "_EmissionMap" }) if (gozMat.HasProperty(ad)) gozMat.SetTexture(ad, t);
            // kıvılcım malzemesinin beyaz ışıması parıltıyı beyaza çeviriyordu: renk sadece parçacıktan
            if (gozMat.HasProperty("_EmissionColor")) gozMat.SetColor("_EmissionColor", Color.black);
            gozMat.DisableKeyword("_EMISSION");
            // parçacık rengi 1'i geçemiyor: parlaklık malzemeden (ışıma ile hale)
            Renk(gozMat, new Color(2.6f, 2.6f, 2.6f, 1f));
            gozPs = YeniPs("BossGozParlamasi", gozMat, ParticleSystemRenderMode.Billboard, 4);
        }

        darbeIsigi = NoktaIsik("BossDarbeIsigi", new Color(1f, 0.62f, 0.32f), 14f * Olcek);
        gozIsigi = NoktaIsik("BossGozIsigi", new Color(1f, 0.05f, 0.02f), 0.7f * Olcek);
    }

    Light NoktaIsik(string ad, Color renk, float menzil)
    {
        var l = new GameObject(ad).AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.type = LightType.Point;
        l.color = renk;
        l.range = menzil;
        l.intensity = 0f;
        l.shadows = LightShadows.None;
        l.enabled = false;
        return l;
    }

    // efekt parçacıkları sinematik saatine yakın akar: dünya 0.2x iken bunlar gerçek hızın ~0.6'sı (ağır çekim havası)
    ParticleSystem YeniPs(string ad, Material m, ParticleSystemRenderMode mod, int azami)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(transform, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.playOnAwake = false;
        ana.startSpeed = 0f;
        ana.startLifetime = 1f;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = azami;
        ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        ana.simulationSpeed = 0.6f / DunyaHizi;
        var em = ps.emission;
        em.enabled = false;
        var sh = ps.shape;
        sh.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = mod;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        hizlananlar.Add(ps);
        ps.Play();
        return ps;
    }

    static ParticleSystem.MinMaxGradient Solma(float gir, float cik)
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, gir), new GradientAlphaKey(1f, cik), new GradientAlphaKey(0f, 1f) });
        return new ParticleSystem.MinMaxGradient(g);
    }

    static void Renk(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // hazır efekt prefabı büyütülüp yavaşlatılır (oyunun mermi isabeti tozu / taşları, jeneratör kıvılcımı)
    void Buyuk(GameObject kalip, Vector3 p, Quaternion d, float olcek, float omur, float koyuluk = 1f)
    {
        GameObject g = Instantiate(kalip, p, d);
        g.transform.localScale = kalip.transform.localScale * olcek;
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true))
        {
            var ana = ps.main;
            // ışıklar altında beyaz bulut olup boss'u örtmesin
            if (koyuluk < 1f)
            {
                var sc = ana.startColor;
                if (sc.mode == ParticleSystemGradientMode.Color) sc.color = Koyu(sc.color, koyuluk);
                else if (sc.mode == ParticleSystemGradientMode.TwoColors) { sc.colorMin = Koyu(sc.colorMin, koyuluk); sc.colorMax = Koyu(sc.colorMax, koyuluk); }
                ana.startColor = sc;
            }
            ana.loop = false;
            ana.stopAction = ParticleSystemStopAction.None;
            ana.simulationSpeed = ana.simulationSpeed * 0.6f / DunyaHizi;
            ana.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            hizlananlar.Add(ps);
            ps.Play(false);
        }
        gecici.Add(g);
        Destroy(g, omur);
    }

    static Color Koyu(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

    void Halka(Vector3 p, float boyut, float omur, Color c)
    {
        if (halka == null) return;
        var e = new ParticleSystem.EmitParams
        {
            applyShapeToPosition = false,
            position = p + Vector3.up * 0.08f,
            startSize = boyut,
            startLifetime = omur * 0.6f,
            startColor = c,
        };
        halka.Emit(e, 1);
    }

    // yere vuruş: toz, taş, kıvılcım, şok dalgası, su, çatlak, ışık, yakın lambalar patlar, gök çakar
    void YereVurus(Vector3 nokta)
    {
        darbeAni = zaman;
        if (Zemin(nokta + Vector3.up * 1.5f, out Vector3 z)) nokta = z;
        darbeNoktasi = nokta;
        Cal(gumleme, 0.95f);
        bukulmeDarbe = 1f;
        if (YagmurluHava.Aktif != null) YagmurluHava.Aktif.Cak(1f, true);

        var isabet = Resources.Load<GameObject>("Efektler/Isabet_Beton");
        if (isabet != null) Buyuk(isabet, nokta + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.up), 4.2f * Olcek, 8f, 0.4f);
        var gv = GirisVarliklari.Al();
        if (gv != null && gv.kivilcim != null) Buyuk(gv.kivilcim, nokta + Vector3.up * 0.1f, Quaternion.identity, 1.6f, 6f);
        Halka(nokta, 16f * Olcek, 1.0f, new Color(1f, 0.84f, 0.66f, 0.8f));
        Halka(nokta, 8f * Olcek, 0.65f, new Color(1f, 0.72f, 0.48f, 0.95f));
        if (sicrama != null) Sicrat(nokta);
        Catlak(nokta);
        if (darbeIsigi != null)
        {
            darbeIsigi.transform.position = nokta + Vector3.up * 0.7f;
            darbeIsigi.enabled = true;
            darbeIsikAni = zaman;
        }
    }

    void Sicrat(Vector3 p)
    {
        var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < 150; i++)
        {
            Vector2 c = Random.insideUnitCircle.normalized;
            Vector3 yon = new Vector3(c.x, 0f, c.y);
            e.position = p + yon * Random.Range(0.2f, 2.4f) * Olcek + Vector3.up * 0.05f;
            e.velocity = yon * Random.Range(1.5f, 6f) + Vector3.up * Random.Range(2.5f, 6.5f);
            e.startSize = Random.Range(0.025f, 0.06f);
            e.startLifetime = Random.Range(0.4f, 0.8f);
            e.startColor = new Color(0.82f, 0.9f, 1f, Random.Range(0.2f, 0.5f));
            sicrama.Emit(e, 1);
        }
    }

    // vuruşun bıraktığı çatlak (oyun boyunca yerde kalır)
    void Catlak(Vector3 p)
    {
        Material kaynak = Resources.Load<Material>("Efektler/Malzeme/KursunIzi_Beton");
        if (kaynak == null) return;
        var m = new Material(kaynak);
        m.SetTexture("_BaseMap", CatlakDokusu());
        m.SetTextureScale("_BaseMap", Vector2.one);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
        m.DisableKeyword("_NORMALMAP");
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(g.GetComponent<Collider>());
        g.name = "BossCatlagi";
        g.transform.SetPositionAndRotation(p + Vector3.up * 0.025f, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
        g.transform.localScale = Vector3.one * 3.8f * Olcek;
        var mr = g.GetComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

    static Texture2D catlakDoku, parlamaDoku;

    static Texture2D CatlakDokusu()
    {
        if (catlakDoku != null) return catlakDoku;
        const int n = 256;
        var a = new float[n * n];
        var r = new System.Random(1211);
        void Nokta(float x, float y, float yari, float guc)
        {
            int x0 = Mathf.FloorToInt(x - yari - 1), x1 = Mathf.CeilToInt(x + yari + 1), y0 = Mathf.FloorToInt(y - yari - 1), y1 = Mathf.CeilToInt(y + yari + 1);
            for (int j = Mathf.Max(0, y0); j <= Mathf.Min(n - 1, y1); j++)
                for (int i = Mathf.Max(0, x0); i <= Mathf.Min(n - 1, x1); i++)
                {
                    float d = Mathf.Sqrt((i - x) * (i - x) + (j - y) * (j - y));
                    float v = Mathf.Clamp01(yari + 0.5f - d) * guc;
                    if (v > a[j * n + i]) a[j * n + i] = v;
                }
        }
        void Kol(float x, float y, float aci, float uzun, float kalin, int derin)
        {
            float adim = 1.5f;
            for (float s = 0f; s < uzun; s += adim)
            {
                aci += ((float)r.NextDouble() - 0.5f) * 0.5f;
                x += Mathf.Cos(aci) * adim;
                y += Mathf.Sin(aci) * adim;
                float k = kalin * (1f - s / uzun * 0.85f);
                Nokta(x, y, k, 0.95f);
                if (derin > 0 && r.NextDouble() < 0.025)
                    Kol(x, y, aci + (r.NextDouble() < 0.5 ? -1f : 1f) * (0.5f + (float)r.NextDouble() * 0.6f), (uzun - s) * 0.55f, k * 0.7f, derin - 1);
            }
        }
        // ortada ezilmiş çukur
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float d = Mathf.Sqrt((i - n / 2f) * (i - n / 2f) + (j - n / 2f) * (j - n / 2f)) / (n * 0.16f);
                a[j * n + i] = Mathf.Clamp01(1f - d * d) * 0.75f;
            }
        int kollar = 10;
        for (int k = 0; k < kollar; k++)
        {
            float aci = k / (float)kollar * Mathf.PI * 2f + (float)r.NextDouble() * 0.4f;
            Kol(n / 2f + Mathf.Cos(aci) * 14f, n / 2f + Mathf.Sin(aci) * 14f, aci, n * (0.3f + 0.17f * (float)r.NextDouble()), 2.6f, 2);
        }
        var px = new Color32[n * n];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(16, 14, 12, (byte)(255 * Mathf.Clamp01(a[i])));
        catlakDoku = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "BossCatlak" };
        catlakDoku.SetPixels32(px);
        catlakDoku.Apply(true, true);
        return catlakDoku;
    }

    static Texture2D ParlamaDokusu()
    {
        if (parlamaDoku != null) return parlamaDoku;
        const int n = 64;
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float v = Mathf.Clamp01(1f - d);
                v = v * v * v + Mathf.Exp(-d * d / 0.004f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(v)));
            }
        parlamaDoku = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BossGozParlama" };
        parlamaDoku.SetPixels32(px);
        parlamaDoku.Apply(false, true);
        return parlamaDoku;
    }

    // ---------------------------------------------------------------- lambalar
    void LambaUygula()
    {
        foreach (Lamba l in lambalar)
        {
            if (l.s == null) continue;
            float k;
            float z = zaman;
            if (devredildi)
            {
                // güç geri geliyor: titreyerek, uzaktakiler önce
                float g = z - devirZamani - 0.6f - l.gecikme - (60f - l.uzak) * 0.006f;
                k = g >= 1f ? 1f : g <= 0f ? 0f : Titrek(l, z, 1f - g);
            }
            else if (l.patladi)
            {
                // patlarken bir an parlar
                k = z - l.patlamaAni < 0.07f ? 3f : 0f;
            }
            else if (darbeAni >= 0f && l.uzak < 17f * Olcek && z >= darbeAni + l.gecikme)
            {
                l.patladi = true;
                l.patlamaAni = z;
                LambaPatlat(l);
                k = 3f;
            }
            else if (kukredi && z >= kukremeBas + 0.15f + l.gecikme)
            {
                // kükremeyle son ışıklar da söner
                float s = z - kukremeBas - 0.15f - l.gecikme;
                k = s < 0.4f ? Titrek(l, z, 0.9f) : 0f;
            }
            else
            {
                // boss yaklaşınca titrer, vuruştan sonra karanlık çöker
                float yakin = Mathf.Clamp01(1.15f - l.uzak / 40f);
                float sonuk = darbeAni >= 0f ? Mathf.Lerp(0.9f, 0.35f, Mathf.Clamp01((z - darbeAni) / 1.5f)) : 1f;
                k = sonuk * Mathf.Lerp(1f, Titrek(l, z, 0.5f), yakin);
            }
            l.s.disCarpan = k;
        }
    }

    // arızalı lamba: çoğu an yanık, ara sıra düşer
    static float Titrek(Lamba l, float z, float siddet)
    {
        float n = Mathf.PerlinNoise(z * 9f + l.tohum, l.tohum);
        float d = Mathf.PerlinNoise(z * 2.6f, l.tohum + 7f);
        if (d < 0.2f + 0.35f * siddet) return n < 0.5f ? 0.04f : 0.45f;
        return Mathf.Lerp(0.7f, 1.05f, n);
    }

    int patlayan;

    void LambaPatlat(Lamba l)
    {
        Vector3 p = l.s.isiklar.Length > 0 && l.s.isiklar[0] != null ? l.s.isiklar[0].transform.position : l.s.transform.position + Vector3.up * 3f;
        var gv = GirisVarliklari.Al();
        if (gv != null && gv.kivilcim != null) Buyuk(gv.kivilcim, p, Quaternion.identity, 0.9f, 5f);
        // aynı anda birkaç patlama sesi yeter
        if (patlayan++ < 3) Cal(lambaSes, Mathf.Lerp(0.55f, 0.3f, l.uzak / 20f));
    }

    void LambalariBirak()
    {
        foreach (Lamba l in lambalar) if (l.s != null) l.s.disCarpan = 1f;
        lambalar.Clear();
    }

    // ---------------------------------------------------------------- gözler
    void GozUygula(float dt)
    {
        float hedef = !atlandi && zaman >= BBas + 0.15f ? 1f : 0f;
        // dövüşte kızıl kalır, daha sönük
        if (devredildi) hedef = 0.4f;
        gozIsik = Mathf.MoveTowards(gozIsik, hedef, dt * (hedef > gozIsik ? 3f : 1.5f));
        float yan = gozIsik;
        float s = zaman - (BBas + 0.15f);
        if (!devredildi && s >= 0f && s < 0.4f) yan *= s < 0.06f ? 1f : s < 0.13f ? 0.1f : s < 0.19f ? 0.85f : s < 0.25f ? 0.15f : 1f;
        // çok parlak olursa ton eşleme beyaza çeviriyor: koyu kan rengi, ölçülü
        float guc = yan * (0.75f + 0.8f * ceneAci + (kukredi && !devredildi ? 0.8f : 0f));

        if (gozRend != null && gozSira >= 0 && gozIsik > 0.001f)
        {
            if (gozMpb == null) gozMpb = new MaterialPropertyBlock();
            gozRend.GetPropertyBlock(gozMpb, gozSira);
            gozMpb.SetColor("_EmissionColor", new Color(1f, 0.025f, 0.01f) * Mathf.Max(0.5f, guc));
            gozMpb.SetColor("_BaseColor", new Color(0.9f, 0.12f, 0.08f));
            // ön ışığın parlak yansıması kızılı beyaza boğuyordu
            gozMpb.SetFloat("_Smoothness", 0f);
            gozMpb.SetFloat("_GlossMapScale", 0f);
            gozMpb.SetFloat("_Metallic", 0f);
            gozRend.SetPropertyBlock(gozMpb, gozSira);
        }

        bool gorunur = !devredildi && bas != null && gozIsik > 0.01f;
        if (gozIsigi != null)
        {
            gozIsigi.enabled = gorunur;
            if (gorunur)
            {
                gozIsigi.transform.position = YuzNoktasi() + boss.transform.forward * 0.25f * Olcek;
                gozIsigi.intensity = 0.15f * yan * (1f + ceneAci);
            }
        }
        if (gozPs != null)
        {
            if (!gorunur) { gozPs.Clear(); return; }
            Vector3 kam = kamera.transform.position;
            if (gozParca == null) gozParca = new ParticleSystem.Particle[4];
            int n = 0;
            foreach (Vector3 gy in gozYerel)
            {
                if (n >= gozParca.Length) break;
                Vector3 p = bas.TransformPoint(gy);
                // parıltı göz kapağının içinde kalmasın: kameraya doğru az öne
                p += (kam - p).normalized * 0.12f * Olcek;
                gozParca[n].position = p;
                gozParca[n].startSize = 0.2f * Olcek * (0.9f + 0.3f * ceneAci);
                gozParca[n].startColor = new Color(1f, 0.05f, 0.02f, Mathf.Clamp01(yan));
                gozParca[n].remainingLifetime = 1f;
                gozParca[n].startLifetime = 1f;
                n++;
            }
            gozPs.SetParticles(gozParca, n);
        }
    }

    ParticleSystem.Particle[] gozParca;

    void BuharUfle(float dt)
    {
        if (buhar == null || bas == null) return;
        buharBirikim += dt * 90f;
        int n = (int)buharBirikim;
        buharBirikim -= n;
        Vector3 agiz = YuzNoktasi() + boss.transform.forward * 0.25f * Olcek - Vector3.up * 0.12f * Olcek;
        Vector3 yon = Vector3.Slerp(boss.transform.forward, (kamera.transform.position - agiz).normalized, 0.45f);
        var e = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < n; i++)
        {
            e.position = agiz + Random.insideUnitSphere * 0.08f * Olcek;
            e.velocity = (yon + Random.insideUnitSphere * 0.35f).normalized * Random.Range(1.8f, 4.8f) * Olcek;
            e.startSize = Random.Range(0.22f, 0.5f) * Olcek;
            e.startLifetime = Random.Range(0.7f, 1.2f);
            e.rotation = Random.Range(0f, 360f);
            e.startColor = new Color(0.82f, 0.84f, 0.88f, Random.Range(0.22f, 0.45f));
            buhar.Emit(e, 1);
        }
    }

    float buharBirikim;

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
            if (zaman >= ABas && !kapatanHazir) KapatanlariHazirla();
            foreach (Renderer r in gizliler) if (r != null) r.enabled = false;
            float son = atlandi ? atlaZamani + 0.22f : cikis + 0.28f;
            if (zaman >= son) Devret();
        }
        // devirden sonra lambalar titreyerek geri yanana kadar bekler
        else if (zaman >= devirZamani + 3.4f || boss == null)
        {
            Bitir();
            return;
        }
        LambaUygula();
        if (bas != null) GozUygula(dt);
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
            if (k != null) Cal(k.bossGeliyor, 0.55f);
            titreme = Mathf.Max(titreme, 0.45f);
            anaIsik.enabled = kenarIsik.enabled = true;
        }

        // gerilim yükselir, tam yere vuruşta biter; olay gelmezse tahmini anda biz vururuz
        if (!yukselisCaldi && !atlandi && zaman >= Mathf.Max(0.05f, darbeTahmini - 1.15f))
        {
            yukselisCaldi = true;
            Cal(yukselis, 0.7f);
        }
        if (darbeAni < 0f && girisVerildi && zaman >= darbeTahmini + 0.6f && !atlandi)
            YereVurus(boss.transform.position + boss.transform.forward * Olcek);
        if (!vurguCaldi && darbeAni >= 0f && zaman >= darbeAni + 0.18f && !atlandi)
        {
            vurguCaldi = true;
            Cal(vurguSes, 0.85f);
        }
        if (!yakinSesCaldi && zaman >= BBas && !atlandi)
        {
            yakinSesCaldi = true;
            Cal(ugultu, 0.5f);
            Cal(kalpSes, 0.7f);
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
            if (soz != null) { sozKaynagi.clip = soz; sozKaynagi.volume = 1f; sozKaynagi.Play(); SesOlayi?.Invoke("boss_soz", 1f); }
        }

        if (!kukredi && zaman >= kukremeBas && !atlandi)
        {
            kukredi = true;
            if (animator != null)
            {
                animator.speed = 1f / DunyaHizi;
                animator.SetTrigger("Ciglik");
            }
            Cal(kukreme, 0.8f);
            Cal(gumleme, 0.6f);
            titreme = Mathf.Max(titreme, 0.75f);
            flas = Mathf.Max(flas, 0.25f);
            bukulmeDarbe = 1.25f;
            Halka(boss.transform.position, 12f * Olcek, 0.9f, new Color(0.85f, 0.9f, 1f, 0.55f));
        }
        // kükrerken ağzından buhar
        if (kukredi && !atlandi && zaman - kukremeBas < 0.7f) BuharUfle(GercekDt());
    }

    void Tut()
    {
        tutuldu = true;
        animator.speed = 0f;
    }

    // boss yere vurunca / adım atınca (BossZombi animasyon olaylarından)
    public void Darbe(float guc) => Darbe(guc, boss != null ? boss.transform.position + boss.transform.forward * Olcek : transform.position);

    public void Darbe(float guc, Vector3 nokta)
    {
        if (!basladi || devredildi) return;
        titreme = Mathf.Max(titreme, guc);
        if (guc < 0.8f) return;
        flas = Mathf.Max(flas, 0.45f);
        Cal(darbeAlt, 1f);
        if (guc >= 1f && darbeAni < 0f) YereVurus(nokta);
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
        // vuruşta kadraj bir an içeri çarpar
        float vur = darbeAni >= 0f && zaman >= darbeAni ? Mathf.Exp(-(zaman - darbeAni) * 5f) : 0f;
        if (!yakinda) fov -= 5f * vur;

        // elde çekim: yavaş salınım + darbe titremesi
        float t = zaman;
        float tit = titreme * titreme;
        float el = c.tele ? 0.12f : 0.35f;
        Vector3 sars = new Vector3(Gurultu(1f, t * 0.6f), Gurultu(2f, t * 0.5f), Gurultu(3f, t * 0.4f)) * el;
        sars += new Vector3(Gurultu(4f, t * 23f), Gurultu(5f, t * 21f), Gurultu(6f, t * 19f)) * (2.4f * tit);
        // yakın çekimde kadraj yavaşça yana yatar (tedirginlik)
        if (yakinda) sars.z += 4f * e;
        Vector3 yon = bakis - konum;
        Quaternion don = Quaternion.LookRotation(yon.sqrMagnitude > 1e-4f ? yon : ileri, Vector3.up) * Quaternion.Euler(sars.x, sars.y, sars.z);
        Vector3 kayma = new Vector3(Gurultu(7f, t * 0.7f), Gurultu(8f, t * 0.6f), 0f) * 0.012f + Random.insideUnitSphere * 0.03f * tit;
        kamera.transform.SetPositionAndRotation(konum + kayma, don);
        kamera.fieldOfView = fov;
        titreme = Mathf.MoveTowards(titreme, 0f, dt * 1.4f);

        hacim.weight = 1f;
        alan.focusDistance.value = Mathf.Max(0.5f, yon.magnitude);
        alan.focalLength.value = yakinda ? 70f : 50f;
        sapma.intensity.value = Mathf.Min(0.55f, 0.08f + titreme * 0.3f + bukulmeDarbe * 0.15f);
        // dışa bükülme: köşeler ekrandan taşar, kenarda siyah kalmaz
        bukulme.intensity.value = 0.32f * bukulmeDarbe;
        bukulme.scale.value = 1f;
        bukulmeDarbe = Mathf.MoveTowards(bukulmeDarbe, 0f, dt * 2.4f);
        // gözler yanınca renk kızıla kayar, kükremede bir an kan rengi
        float kizil = gozIsik * 0.05f + (kukredi ? Mathf.Exp(-(zaman - kukremeBas) * 3f) * 0.18f : 0f);
        renkAyari.colorFilter.value = new Color(1f, 1f - kizil, 1f - kizil * 1.1f);
        if (darbeIsigi != null && darbeIsigi.enabled)
        {
            float di = zaman - darbeIsikAni;
            darbeIsigi.intensity = 5f * Mathf.Exp(-di / 0.12f);
            if (di > 0.9f) darbeIsigi.enabled = false;
        }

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
            // giriş pozunda kafa öne eğik: yüzün gerçek önü kameraya çevrilir (gözler maskenin üstünden görünsün)
            Vector3 yon = kamera.transform.position - YuzNoktasi();
            Vector3 onu = yuzIleriYerel.sqrMagnitude > 0.01f ? bas.TransformDirection(yuzIleriYerel) : boss.transform.forward;
            Quaternion d = Quaternion.FromToRotation(onu, yon.normalized);
            d = Quaternion.RotateTowards(Quaternion.identity, d, 42f);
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
        // ad, yere vuruştan hemen sonra ortada
        float gb = darbeAni >= 0f ? darbeAni + 0.18f : darbeTahmini + 0.6f, gs = BBas + 0.05f - gb;
        float gt = zaman - gb;
        bool adGorunur = yazi && gt >= 0f && gt <= gs;
        arayuz.DevAd(adGorunur ? Dil.T("BÜYÜK TEHDİT") : null, adGorunur ? Dil.T(boss.bossAdi) : null, Dil.T(boss.unvan), adGorunur ? gt : -1f, gs);

        float vb = sozBas - 0.05f, vs = kukremeBas + 1.1f - vb;
        float vt = zaman - vb;
        bool sozGorunur = yazi && vt >= 0f && vt <= vs && !string.IsNullOrEmpty(boss.soz);
        arayuz.Vurgu(sozGorunur ? Dil.T(boss.soz) : null, sozGorunur ? vt : -1f, vs);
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
        SilahGorunumunuDuzelt();
        GirdiyiSifirla(true);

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
        if (darbeIsigi != null) darbeIsigi.enabled = false;
        // ağır çekim için hızlandırılan parçacıklar normal hıza
        foreach (ParticleSystem ps in hizlananlar)
        {
            if (ps == null) continue;
            var m = ps.main;
            m.simulationSpeed *= DunyaHizi / 0.6f;
        }
        hizlananlar.Clear();

        Dusman.DunyayiDondur(false);
        SesKapisi.Sinematik(false);
        if (zamanBizde)
        {
            Time.timeScale = 1f;
            GameManager.isGamePaused = false;
            // ara sahnede alt-tab yapıldıysa imleç serbest kalmasın
            var gmi = GameManager.Instance;
            if (gmi != null && !gmi.OyunBitti) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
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
        LambalariBirak();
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
            // ara sahnede alt-tab yapıldıysa imleç serbest kalmasın
            var gmi = GameManager.Instance;
            if (gmi != null && !gmi.OyunBitti) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
        System.Action f = bitince;
        bitince = null;
        if (f != null) f();
        Bitir();
    }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        LambalariBirak();
        foreach (Material m in new[] { halkaMat, sicramaMat, gozMat }) if (m != null) Destroy(m);
        if (dusman != null) dusman.CanDegisti -= Vuruldu;
        if (!devredildi)
        {
            if (basladi) { Dusman.DunyayiDondur(false); SesKapisi.Sinematik(false); }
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
