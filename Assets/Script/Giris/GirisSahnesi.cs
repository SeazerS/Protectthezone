using System;
using System.Collections.Generic;
using Cinemachine;
using StarterAssets;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// oyun başında kısa sinematik: gece, zombiler savunma noktasına yürür, sonra oyuncu kamerasına geçilir
[DefaultExecutionOrder(100)]
public class GirisSahnesi : MonoBehaviour
{
    public static GirisSahnesi Aktif { get; private set; }
    public static bool Oynuyor { get; private set; }
    // devir anındaki sahne süresi, oyun süresinden düşülüyor
    public static float Sure { get; private set; }
    static bool oynandi;

    public static void Sifirla()
    {
        oynandi = false;
        Oynuyor = false;
        Sure = 0f;
    }

    // GameManager.Awake'te: giriş oynayacaksa true, kutu doğurucuları bu sırada bekletiliyor
    public static bool Hazirla(bool acik)
    {
        Oynuyor = acik && !oynandi && GirisPlani.Var();
        if (!Oynuyor) Sure = 0f;
        return Oynuyor;
    }

    public static void Baslat(GameManager yonetici, Action bitince)
    {
        GirisPlani plan = null;
        try { plan = GirisPlani.Al(yonetici); }
        catch (Exception e) { Debug.LogWarning("Giriş planı kurulamadı: " + e.Message); }
        if (plan == null || Camera.main == null)
        {
            Oynuyor = false;
            bitince();
            return;
        }
        oynandi = true;
        var g = new GameObject("GirisSahnesi").AddComponent<GirisSahnesi>();
        g.bitince = bitince;
        try { g.Kur(yonetici, plan); }
        catch (Exception e)
        {
            // kurulamadıysa oyun yine de başlasın
            Debug.LogWarning("Giriş sahnesi kurulamadı, atlanıyor: " + e);
            g.Sonlandir();
        }
    }

    class Kayit
    {
        public GirisAktor a;
        public SavunmaNoktasi sn;
        public Vector3 yuzey;
        public int durum;          // 0 yürüyor, 1 hedefte vuruyor
        public float sonraki;
        public bool ciglikci, bagirdi;
    }

    struct Vurus
    {
        public float zaman;
        public Kayit k;
    }

    GameManager gm;
    GirisPlani plan;
    Action bitince;
    Camera kamera;
    CinemachineBrain brain;
    bool brainAcikti;
    Vector2 sensor0;
    float odak0;
    bool fizik0;

    GirisArayuzu arayuz;
    // 17.11: canlı kamera bandı, operatör / tehdit / teçhizat kartları, başlık altı mod çipleri
    GirisKartlari kartlar;
    GirisEfektleri efekt;
    Volume hacim;
    Light dolgu;
    DepthOfField alan;
    ChromaticAberration sapma;
    AudioSource muzik;

    readonly List<Kayit> aktorler = new List<Kayit>();
    readonly List<Vurus> vurusKuyrugu = new List<Vurus>();
    class GizliTuval
    {
        public CanvasGroup grup;
        public bool eklendi;
        public float alfa;
    }

    readonly List<GizliTuval> gizlenenTuvaller = new List<GizliTuval>();
    readonly List<Renderer> silahGorselleri = new List<Renderer>();
    readonly List<Renderer> oyuncuGorselleri = new List<Renderer>();
    readonly List<bool> oyuncuGorselDurumu = new List<bool>();
    System.Random rnd = new System.Random(5);
    System.Random vurusRnd = new System.Random(11);

    float zaman;
    int kare;
    // kartta: siyah kart + başlık gösteriliyor (bir kez açılır)
    bool atlandi, devredildi, bitti, kesildi, kartta;
    float atlaZamani, devirZamani;
    float titreme;
    int sonCekim = -1;
    Vector3 takipNoktasi, konumTakipNoktasi;
    // girişten önceki saat, devirde geri konuyor
    float eskiSaat = -1f;

    public float Zaman => zaman;
    public Canvas ArayuzTuvali => arayuz != null ? arayuz.tuval : null;
    public GirisAktor AktorAl(int i) => i >= 0 && i < aktorler.Count ? aktorler[i].a : null;

    void Kur(GameManager yonetici, GirisPlani p)
    {
        gm = yonetici;
        plan = p;
        Aktif = this;

        kamera = Camera.main;
        GameManager.isGamePaused = true;

        brain = kamera.GetComponent<CinemachineBrain>();
        if (brain != null)
        {
            brainAcikti = brain.enabled;
            brain.enabled = false;
        }
        sensor0 = kamera.sensorSize;
        odak0 = kamera.focalLength;
        fizik0 = kamera.usePhysicalProperties;

        // tuvali kapatmak olmaz (bazı kodlar yazı.canvas'a bakıyor), saydam yapıyoruz
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || !c.enabled) continue;
            CanvasGroup g = c.GetComponent<CanvasGroup>();
            var kayit = new GizliTuval { eklendi = g == null };
            kayit.grup = g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
            kayit.alfa = kayit.grup.alpha;
            kayit.grup.alpha = 0f;
            gizlenenTuvaller.Add(kayit);
        }

        foreach (GameObject w in gm.Weapons)
            if (w != null) silahGorselleri.AddRange(w.GetComponentsInChildren<Renderer>(true));
        var oyuncu = FindObjectOfType<FirstPersonController>();
        if (oyuncu != null)
        {
            foreach (Renderer r in oyuncu.GetComponentsInChildren<Renderer>(true))
            {
                oyuncuGorselleri.Add(r);
                oyuncuGorselDurumu.Add(r.enabled);
                r.enabled = false;
            }
        }

        TMP_FontAsset font = gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        arayuz = new GirisArayuzu(font, plan.baslikAlti);
        // görev kartı, damga, kartlar seçilen zorluğun renginde
        arayuz.vurguRengi = Zorluk.Simdiki.renk;
        // ek katman kurulamazsa giriş yine oynasın (sadece o katman olmaz)
        try { kartlar = new GirisKartlari(arayuz.tuval.transform, font, plan, arayuz.SeritKesri, arayuz.KartKok, gm); }
        catch (Exception e) { Debug.LogWarning("Giriş kartları kurulamadı: " + e); kartlar = null; }

        EfektKur();
        efekt = new GirisEfektleri(plan);
        efekt.patladi = Patladi;
        if (plan.yagmur) efekt.Yagmur(kamera);
        AktorlerKur();
        ArayuzGuncelle();
    }

    // ---------------------------------------------------------------- görünüm
    void EfektKur()
    {
        var ek = kamera.GetUniversalAdditionalCameraData();
        ek.renderPostProcessing = true;

        var go = new GameObject("GirisEfekti");
        hacim = go.AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.priority = 50f;
        hacim.weight = 1f;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();

        var renk = profil.Add<ColorAdjustments>(false);
        renk.postExposure.Override(plan.pozlama);
        renk.contrast.Override(plan.kontrast);
        renk.saturation.Override(plan.doygunluk);
        renk.colorFilter.Override(plan.renkFiltresi);

        var beyaz = profil.Add<WhiteBalance>(false);
        beyaz.temperature.Override(plan.sicaklik);

        var vin = profil.Add<Vignette>(false);
        vin.intensity.Override(plan.vinyet);
        vin.smoothness.Override(0.5f);

        var tane = profil.Add<FilmGrain>(false);
        tane.type.Override(FilmGrainLookup.Medium3);
        tane.intensity.Override(plan.tane);
        tane.response.Override(0.8f);

        sapma = profil.Add<ChromaticAberration>(false);
        sapma.intensity.Override(0f);

        alan = profil.Add<DepthOfField>(false);
        alan.mode.Override(DepthOfFieldMode.Bokeh);
        alan.focusDistance.Override(10f);
        alan.focalLength.Override(70f);
        alan.aperture.Override(2.8f);
        alan.active = false;

        hacim.profile = profil;

        // ay ışığı: zombilerin kenarını arkadan soğuk çizer
        dolgu = new GameObject("GirisDolguIsigi").AddComponent<Light>();
        dolgu.type = LightType.Directional;
        dolgu.color = plan.dolguRengi;
        dolgu.intensity = plan.dolgu;
        dolgu.shadows = LightShadows.None;
        dolgu.transform.rotation = Quaternion.Euler(24f, plan.dolguYonu, 0f);
    }

    // ---------------------------------------------------------------- zombiler
    void AktorlerKur()
    {
        var prefablar = new Dictionary<string, GameObject>();
        foreach (StageData s in gm.Stages)
        {
            if (s == null || s.turler == null) continue;
            foreach (StageData.TurSayisi t in s.turler)
                if (t != null && t.prefab != null) prefablar[t.prefab.name] = t.prefab;
        }

        // kalabalığın geldiği yön: başlangıçların ortası
        Vector3 ort = Vector3.zero;
        foreach (GirisPlani.Aktor t in plan.aktorler) ort += new Vector3(t.bas.x, 0f, t.bas.y);
        ort /= Mathf.Max(1, plan.aktorler.Length);

        int n = plan.hedefler.Length;
        var savunmalar = new SavunmaNoktasi[n];
        var yuvalar = new List<Vector3>[n];
        var sira = new int[n];
        for (int i = 0; i < n; i++)
        {
            GameObject ap = gm.EnemyAttackPoint[Mathf.Clamp(plan.hedefler[i], 0, gm.EnemyAttackPoint.Length - 1)];
            savunmalar[i] = ap.GetComponentInParent<SavunmaNoktasi>();
            yuvalar[i] = Yuvalar(savunmalar[i], ap.transform.position, ort);
        }

        foreach (GirisPlani.Aktor t in plan.aktorler)
        {
            GameObject pf = null;
            foreach (var kv in prefablar) if (kv.Key.StartsWith(t.tur)) { pf = kv.Value; break; }
            int h = Mathf.Clamp(t.hedef, 0, n - 1);
            Vector3 yuva = yuvalar[h][Mathf.Min(sira[h]++, yuvalar[h].Count - 1)];
            Vector3 yuzey = savunmalar[h] != null ? savunmalar[h].YuzeyNoktasi(yuva + Vector3.up * 0.5f) : yuva;
            var k = new Kayit { sn = savunmalar[h], yuzey = yuzey, ciglikci = t.ciglikci };
            if (pf != null)
            {
                Vector3[] yol = Yol(new Vector3(t.bas.x, 0f, t.bas.y), yuva);
                k.a = GirisAktor.Olustur(pf, yol, 0f);
                k.a.adimHizi = t.hiz * (0.95f + 0.1f * (float)rnd.NextDouble());
                k.a.Bak(yuzey);
                // oyundaki gibi: kimi iki elle, kimi pençeyle vurur (ayrı tohum: asıl kurgunun sırası kaymasın)
                k.a.VurusSec(vurusRnd.NextDouble() < 0.5 ? 1 : 0);
            }
            aktorler.Add(k);
        }
    }

    // hedefin kalabalığa bakan yüzünde yan yana duracak yerler; arkada ikinci sıra
    static List<Vector3> Yuvalar(SavunmaNoktasi sn, Vector3 ap, Vector3 kalabalik)
    {
        Bounds b = sn != null ? sn.GovdeSiniri : new Bounds(ap, Vector3.one);
        Vector3 d = kalabalik - b.center;
        Vector3 n = Mathf.Abs(d.z) >= Mathf.Abs(d.x) ? new Vector3(0f, 0f, Mathf.Sign(d.z)) : new Vector3(Mathf.Sign(d.x), 0f, 0f);
        float derin = Mathf.Abs(n.x) * b.extents.x + Mathf.Abs(n.z) * b.extents.z;
        Vector3 yan = Vector3.Cross(Vector3.up, n);
        Vector3 merkez = new Vector3(b.center.x, b.min.y, b.center.z) + n * (derin + 0.75f);
        var liste = new List<Vector3>();
        float[] on = { 0f, 1.15f, -1.15f, 2.3f, -2.3f };
        float[] arka = { 0.6f, -0.6f, 1.75f, -1.75f, 2.9f, -2.9f };
        foreach (float k in on) liste.Add(Yere(merkez + yan * k));
        foreach (float k in arka) liste.Add(Yere(merkez + n * 1.1f + yan * k));
        foreach (float k in arka) liste.Add(Yere(merkez + n * 2.2f + yan * k));
        return liste;
    }

    static Vector3 Yere(Vector3 p)
    {
        return NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas) ? h.position : p;
    }

    public static Vector3[] Yol(Vector3 bas, Vector3 son)
    {
        if (NavMesh.SamplePosition(bas, out NavMeshHit a, 8f, NavMesh.AllAreas)) bas = a.position;
        if (NavMesh.SamplePosition(son, out NavMeshHit b, 3f, NavMesh.AllAreas)) son = b.position;
        var yol = new NavMeshPath();
        Vector3[] k = NavMesh.CalculatePath(bas, son, NavMesh.AllAreas, yol) && yol.corners.Length >= 2 ? yol.corners : new[] { bas, son };

        // köşeleri iki kez kes, zombiler dönüşte aniden savrulmasın
        var liste = new List<Vector3>(k);
        for (int tur = 0; tur < 2 && liste.Count >= 3; tur++)
        {
            var yeni = new List<Vector3> { liste[0] };
            for (int i = 0; i < liste.Count - 1; i++)
            {
                yeni.Add(Vector3.Lerp(liste[i], liste[i + 1], 0.25f));
                yeni.Add(Vector3.Lerp(liste[i], liste[i + 1], 0.75f));
            }
            yeni.Add(liste[liste.Count - 1]);
            liste = yeni;
        }
        // yumuşatılmış yol navmesh dışına taşıyorsa (duvar köşesi) köşeli yolu kullan
        for (int i = 1; i < liste.Count; i++)
            if (NavMesh.Raycast(liste[i - 1], liste[i], out NavMeshHit _, NavMesh.AllAreas)) return k;
        return liste.ToArray();
    }

    // ---------------------------------------------------------------- ses
    void MuzikBaslat()
    {
        AudioClip klip = Resources.Load<AudioClip>(plan.muzik);
        if (klip == null) return;
        var go = new GameObject("GirisMuzigi");
        muzik = go.AddComponent<AudioSource>();
        muzik.clip = klip;
        muzik.spatialBlend = 0f;
        muzik.volume = 0.9f;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) muzik.outputAudioMixerGroup = k.muzikGrubu;
        muzik.Play();
        Destroy(go, klip.length + 1f);
    }

    // ---------------------------------------------------------------- akış
    void Update()
    {
        // son 0.35 sn'de atlamak devri öne almıyor, geciktiriyor ve kartın altındaki son vuruşu kesiyordu: yok sayılır
        if (bitti || atlandi || devredildi || zaman < 1.0f || zaman >= plan.devirAni - 0.35f) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
        {
            atlandi = true;
            atlaZamani = zaman;
        }
    }

    float muzikZamani = -1f;

    void LateUpdate()
    {
        if (bitti) return;
        try { Adim(); }
        catch (Exception e)
        {
            Debug.LogWarning("Giriş sahnesi hata verdi, atlanıyor: " + e);
            Sonlandir();
        }
    }

    void Adim()
    {
        // devirden sonraki kararma duraklatmada da bitsin (ESC'ye basılınca siyah perde menünün üstünde donuyordu)
        float dt = Mathf.Min(devredildi ? Time.unscaledDeltaTime : Time.deltaTime, 0.05f);
        zaman += dt;
        kare++;
        // 25.11: ısınma kareleri / yavaş kareler görüntüyü müziğin gerisinde bırakıyordu (kesme müzikten geç düşüyordu): geride kalınca yetişir
        if (kare > 4 && !devredildi && !atlandi && muzik != null && muzik.isPlaying && muzikZamani >= 0f)
        {
            float hedef = muzikZamani + muzik.time;
            if (hedef > zaman + 0.03f) zaman = Mathf.Min(hedef, zaman + 0.25f);
        }

        // ilk karede (her şeyin Start'ı çalıştıktan sonra) gece yap; ekran siyahken efektleri bir kez çiz
        if (kare == 1)
        {
            if (gm.gunSistemi != null)
            {
                eskiSaat = gm.gunSistemi.Saat;
                gm.gunSistemi.Saat = plan.saat;
            }
            // önce kamera ilk çekime gitsin, ısınma efektleri onun önüne düşsün; müzik de zaman çizgisiyle aynı anda başlasın
            KameraUygula(dt);
            efekt.Isindir(kamera);
            MuzikBaslat();
            muzikZamani = zaman;
        }
        else if (kare == 4) efekt.IsinmaBitti();

        // silahlar kameranın çocuğu, başka yerden açılırsa diye her karede kapat
        foreach (Renderer r in silahGorselleri) if (r != null) r.enabled = false;

        if (!devredildi)
        {
            efekt.Guncelle(zaman, dt);
            AktorleriYurut(dt);
            KameraUygula(dt);
            if (kare <= 3)
            {
                alan.active = true;
                sapma.intensity.value = 0.05f;
            }
            float devir = atlandi ? atlaZamani + 0.35f : plan.devirAni;
            if (muzik != null && atlandi) muzik.volume = Mathf.Max(0f, 0.9f * (1f - (zaman - atlaZamani) / 0.35f));
            efekt.SonIsik();
            if (zaman >= devir) Devret();
        }
        else if (zaman >= devirZamani + 1.8f)
        {
            Bitir();
            return;
        }
        if (!devredildi && !atlandi && zaman >= plan.kesAni) kartta = true;
        ArayuzGuncelle();
    }

    void AktorleriYurut(float dt)
    {
        // siyaha kesilince havlamalar, vuruşlar ve patlamalar da susar, başlığın altında sadece müzik kalır
        if (!kesildi && zaman >= plan.kesAni)
        {
            kesildi = true;
            vurusKuyrugu.Clear();
            efekt.Sustur();
            foreach (Kayit k in aktorler)
                if (k.a != null) k.a.SesiKes();
        }

        Sikisma(dt);
        foreach (Kayit k in aktorler)
        {
            if (k.a == null || k.a.oldu) continue;

            if (k.ciglikci && !k.bagirdi && plan.ciglikAni >= 0f && zaman >= plan.ciglikAni)
            {
                k.bagirdi = true;
                k.a.Ciglik();
                titreme = Mathf.Max(titreme, 0.4f);
            }

            k.a.Adim(dt);

            if (k.durum == 0 && k.a.vardi)
            {
                k.durum = 1;
                k.sonraki = zaman + 0.35f * (float)rnd.NextDouble();
            }
            if (k.durum == 1 && !kesildi && zaman >= k.sonraki)
            {
                k.a.Vur();
                vurusKuyrugu.Add(new Vurus { zaman = zaman + k.a.DarbeAni, k = k });
                k.sonraki = zaman + k.a.VurusSuresi + 0.2f * (float)rnd.NextDouble();
            }
        }

        for (int i = vurusKuyrugu.Count - 1; i >= 0; i--)
        {
            if (zaman < vurusKuyrugu[i].zaman) continue;
            Kayit k = vurusKuyrugu[i].k;
            vurusKuyrugu.RemoveAt(i);
            if (k.a == null || k.sn == null || k.a.oldu) continue;
            Transform t = k.a.transform;
            k.sn.Vuruldu(k.yuzey + Vector3.up * 0.6f * Mathf.Abs(t.lossyScale.y), t.gameObject);
            titreme = Mathf.Max(titreme, 0.55f);
        }
        titreme = Mathf.Max(Mathf.MoveTowards(titreme, 0f, dt * 1.6f), efekt.Sarsinti);
    }

    // önündekine çok yaklaşan yavaşlar: üst üste binmesinler
    void Sikisma(float dt)
    {
        foreach (Kayit k in aktorler)
        {
            if (k.a == null || k.a.oldu) continue;
            float hedef = 1f;
            Vector3 p = k.a.transform.position;
            foreach (Kayit o in aktorler)
            {
                if (o == k || o.a == null || o.a.oldu) continue;
                Vector3 d = o.a.transform.position - p;
                d.y = 0f;
                float u = d.magnitude;
                float sinir = k.a.Yaricap + o.a.Yaricap + 0.7f;
                if (u > sinir || u < 1e-3f) continue;
                if (Vector3.Dot(d / u, k.a.Yon) < 0.35f) continue;
                hedef = Mathf.Min(hedef, Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(sinir * 0.55f, sinir, u)));
            }
            k.a.sikisma = Mathf.MoveTowards(k.a.sikisma, hedef, dt * 2.5f);
        }
    }

    // patlama: yakındakiler savrulup düşer
    void Patladi(Vector3 merkez, float yaricap, float itme)
    {
        if (yaricap <= 0f) return;
        foreach (Kayit k in aktorler)
        {
            if (k.a == null || k.a.oldu) continue;
            Vector3 d = k.a.transform.position - merkez;
            d.y = 0f;
            float u = d.magnitude;
            if (u > yaricap) continue;
            Vector3 yon = u > 0.05f ? d / u : UnityEngine.Random.insideUnitSphere;
            k.a.Ol(yon * itme * (1f - 0.5f * u / yaricap));
        }
    }

    // ---------------------------------------------------------------- kamera
    static float Gurultu(float tohum, float x)
    {
        return Mathf.PerlinNoise(tohum * 12.9898f, x) * 2f - 1f;
    }

    static Quaternion Bak(Vector3 yon)
    {
        return yon.sqrMagnitude < 1e-4f ? Quaternion.identity : Quaternion.LookRotation(yon, Vector3.up);
    }

    static float Egri(float u, GirisPlani.Hareket h)
    {
        u = Mathf.Clamp01(u);
        switch (h)
        {
            case GirisPlani.Hareket.Dogrusal: return u;
            case GirisPlani.Hareket.Yumusak: return 1f - (1f - u) * (1f - u);
            default: return u * u * (3f - 2f * u);
        }
    }

    void KameraUygula(float dt)
    {
        int ci = plan.cekimler.Length - 1;
        for (int i = 0; i < plan.cekimler.Length; i++)
            if (zaman < plan.cekimler[i].son) { ci = i; break; }
        GirisPlani.Cekim c = plan.cekimler[ci];
        bool yeniCekim = ci != sonCekim;

        float u = Mathf.Clamp01((zaman - c.bas) / Mathf.Max(0.01f, c.son - c.bas));
        float e = Egri(u, c.hareket);
        Vector3 konum = Vector3.Lerp(c.k0, c.k1, e);

        // zombiyle birlikte giden kamera: ofset zombinin yürüdüğü yöne göre
        GirisAktor kt = c.konumTakip >= 0 && c.konumTakip < aktorler.Count ? aktorler[c.konumTakip].a : null;
        if (kt != null)
        {
            Vector3 ileri = kt.Yon.sqrMagnitude > 0.5f ? kt.Yon : kt.transform.forward;
            Vector3 sag = Vector3.Cross(Vector3.up, ileri);
            Vector3 kp = kt.transform.position + sag * konum.x + Vector3.up * konum.y + ileri * konum.z;
            konumTakipNoktasi = yeniCekim ? kp : Vector3.Lerp(konumTakipNoktasi, kp, 1f - Mathf.Exp(-6f * dt));
            konum = konumTakipNoktasi;
        }

        Vector3 hedef;
        Quaternion bakis;
        if (c.takip >= 0 && c.takip < aktorler.Count && aktorler[c.takip].a != null)
        {
            Vector3 h = aktorler[c.takip].a.Bas() + c.takipOfset;
            takipNoktasi = yeniCekim ? h : Vector3.Lerp(takipNoktasi, h, 1f - Mathf.Exp(-10f * dt));
            hedef = takipNoktasi;
            bakis = Bak(hedef - konum);
        }
        else if ((c.b1 - c.b0).sqrMagnitude > 1f)
        {
            // bakış noktaları ayrıysa noktayı değil yönü karıştır, yoksa kamera yakın noktadan geçerken savruluyor
            bakis = Quaternion.Slerp(Bak(c.b0 - c.k0), Bak(c.b1 - c.k1), e);
            hedef = konum + bakis * Vector3.forward * Mathf.Lerp((c.b0 - c.k0).magnitude, (c.b1 - c.k1).magnitude, e);
        }
        else
        {
            hedef = c.b0;
            bakis = Bak(hedef - konum);
        }
        sonCekim = ci;

        // elde çekim: yavaş salınım + vuruş / patlama titremesi
        float t = zaman;
        float tit = titreme * titreme;
        Vector3 sars = new Vector3(Gurultu(1f, t * 0.7f), Gurultu(2f, t * 0.6f), Gurultu(3f, t * 0.5f)) * c.sarsinti;
        sars += new Vector3(Gurultu(4f, t * 23f), Gurultu(5f, t * 21f), Gurultu(6f, t * 19f)) * (2.2f * tit);
        float yatma = Mathf.Lerp(c.yatma0, c.yatma1, e);

        Vector3 yon = hedef - konum;
        Quaternion don = bakis * Quaternion.Euler(sars.x, sars.y, sars.z + yatma);
        kamera.transform.SetPositionAndRotation(konum + new Vector3(Gurultu(7f, t * 0.8f), Gurultu(8f, t * 0.7f), 0f) * (0.02f * c.sarsinti / 0.25f), don);
        kamera.fieldOfView = Mathf.Lerp(c.fov0, c.fov1, e);
        if (yeniCekim && zaman > 0.1f) efekt.Kesme();

        if (c.diyafram > 0f)
        {
            alan.active = true;
            alan.aperture.value = c.diyafram;
            alan.focusDistance.value = c.odak0 > 0f ? Mathf.Lerp(c.odak0, c.odak1 > 0f ? c.odak1 : c.odak0, e) : Mathf.Max(0.5f, yon.magnitude);
        }
        else alan.active = false;
        sapma.intensity.value = Mathf.Clamp01(titreme * 0.9f);
    }

    // ---------------------------------------------------------------- arayüz
    void ArayuzGuncelle()
    {
        float serit = Mathf.SmoothStep(0f, 1f, zaman / 0.9f);
        if (devredildi) serit = 1f - Mathf.SmoothStep(0f, 1f, (zaman - devirZamani) / 0.8f);
        arayuz.Serit(serit);

        bool baslikda = kartta;
        float karart;
        if (devredildi) karart = 1f - Mathf.SmoothStep(0f, 1f, (zaman - devirZamani - 0.3f) / 1.1f);
        else if (kartta) karart = 1f;
        else if (atlandi) karart = Mathf.Clamp01((zaman - atlaZamani) / 0.3f);
        else karart = 1f - Mathf.SmoothStep(0f, 1f, zaman / 1.1f);
        // kesme anında ekran önce patlıyor (haritanın rengiyle), sonra siyaha iniyor
        float flas = baslikda ? (1f - Mathf.Clamp01((zaman - plan.kesAni) / 0.16f)) * plan.kesmeFlasi.a : 0f;
        arayuz.Karart(karart, flas, plan.kesmeFlasi);

        // çekim yazıları: her biri kendi zamanıyla, giriş / çıkış hareketlerini arayüz yapıyor
        GirisPlani.Yazi gorev = null, damga = null, vurgu = null;
        if (!atlandi && !baslikda && !devredildi)
        {
            foreach (GirisPlani.Yazi y in plan.yazilar)
            {
                if (zaman < y.bas || zaman > y.son) continue;
                if (y.tur == GirisPlani.YaziTuru.Damga) damga = y;
                else if (y.tur == GirisPlani.YaziTuru.Vurgu) vurgu = y;
                else gorev = y;
            }
        }
        string saat = damga != null && gm.gunSistemi != null ? gm.gunSistemi.SaatiAl() : "";
        arayuz.Gorev(gorev?.ust, gorev?.alt, gorev?.aciklama, gorev != null ? zaman - gorev.bas : -1f, gorev != null ? gorev.son - gorev.bas : 1f);
        arayuz.Damga(damga?.ust, damga?.alt, saat, damga != null ? zaman - damga.bas : -1f, damga != null ? damga.son - damga.bas : 1f);
        arayuz.Vurgu(vurgu?.ust, vurgu != null ? zaman - vurgu.bas : -1f, vurgu != null ? vurgu.son - vurgu.bas : 1f);
        arayuz.YaziZemini(0f);

        float tb = zaman - plan.kesAni;
        float cikis = devredildi ? 1f - Mathf.Clamp01((zaman - devirZamani) / 0.4f) : 1f;
        if (baslikda && cikis > 0f)
        {
            float a = Mathf.Clamp01((tb - 0.15f) / 0.4f) * cikis;
            float alt = Mathf.Clamp01((tb - 1.0f) / 0.5f) * cikis;
            float cizgi = Mathf.SmoothStep(0f, 1f, (tb - 0.45f) / 0.8f);
            float olcek = Mathf.Lerp(1.07f, 1f, Mathf.SmoothStep(0f, 1f, tb / 2.6f));
            arayuz.Baslik("PROTECT THE ZONE", plan.baslikAlti, a, alt, cizgi, olcek);
        }
        else arayuz.Baslik("", "", 0f, 0f, 0f, 1f);

        float ipucu = atlandi || baslikda || devredildi ? 0f : Mathf.Clamp01((zaman - 1.4f) / 0.6f) * 0.8f;
        arayuz.Atla(ipucu);
        if (kartlar != null)
        {
            try { kartlar.Guncelle(zaman, !atlandi && !baslikda && !devredildi, baslikda && cikis > 0f, tb, cikis); }
            catch (Exception e) { Debug.LogWarning("Giriş kartları güncellenemedi: " + e); kartlar = null; }
        }
    }

    // ---------------------------------------------------------------- bitiş
    // siyahta: kamerayı, arayüzü, silahı, saati geri ver, oyuna devret
    void Devret()
    {
        if (devredildi) return;
        devredildi = true;
        devirZamani = zaman;
        Sure = Time.timeSinceLevelLoad;

        if (brain != null) brain.enabled = brainAcikti;
        if (kamera != null)
        {
            kamera.usePhysicalProperties = fizik0;
            kamera.sensorSize = sensor0;
            kamera.focalLength = odak0;
        }

        foreach (GizliTuval t in gizlenenTuvaller)
        {
            if (t.grup == null) continue;
            if (t.eklendi) Destroy(t.grup);
            else t.grup.alpha = t.alfa;
        }
        for (int i = 0; i < oyuncuGorselleri.Count; i++)
            if (oyuncuGorselleri[i] != null) oyuncuGorselleri[i].enabled = oyuncuGorselDurumu[i];
        if (gm != null && gm.Weapons != null)
        {
            foreach (GameObject w in gm.Weapons)
            {
                SilahTemel s = w != null ? w.GetComponent<SilahTemel>() : null;
                if (s != null && s.silahAktif) s.SilahaGec();
            }
        }
        // silah ele aşağıdan, karartma açılırken gelsin
        if (SilahDegistirme.Instance != null) SilahDegistirme.Instance.ElineAl(0.55f);
        silahGorselleri.Clear();

        // atlama tuşu (boşluk) zıplama olarak birikmesin: devirden hemen sonra kendi kendine zıplıyordu
        // move'a dokunulmaz: basılı tutulan yön tuşu yeni mesaj göndermiyor, sıfırlanınca bırakıp yeniden basana kadar yürünmüyordu
        var girdi = FindObjectOfType<StarterAssetsInputs>();
        if (girdi != null)
        {
            girdi.jump = false;
            girdi.look = Vector2.zero;
        }

        foreach (Kayit k in aktorler) if (k.a != null) Destroy(k.a.gameObject);
        aktorler.Clear();
        // atlandıysa müzik zaten sustu, nesnesi klip bitene kadar beklemesin
        if (atlandi && muzik != null) Destroy(muzik.gameObject);
        if (efekt != null) efekt.Temizle();
        if (gm != null && gm.gunSistemi != null && eskiSaat >= 0f) gm.gunSistemi.Saat = eskiSaat;
        if (hacim != null)
        {
            Destroy(hacim.profile);
            Destroy(hacim.gameObject);
        }
        if (dolgu != null) Destroy(dolgu.gameObject);

        GameManager.isGamePaused = false;
        Oynuyor = false;
        Action f = bitince;
        bitince = null;
        if (f != null) f();
    }

    void Bitir()
    {
        if (bitti) return;
        bitti = true;
        if (arayuz != null) arayuz.Yok();
        Destroy(gameObject);
    }

    // hata olursa her şeyi geri ver
    void Sonlandir()
    {
        try { Devret(); }
        catch (Exception e) { Debug.LogWarning("Giriş sahnesi devri sırasında hata: " + e); }
        Oynuyor = false;
        GameManager.isGamePaused = false;
        // devir yarıda kaldıysa bile oyun başlasın
        Action f = bitince;
        bitince = null;
        if (f != null) f();
        Bitir();
    }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        if (!devredildi) Oynuyor = false;
        // devirden sonraki 1.8 sn'de sahne kapanırsa da yazıların TMP abonelikleri bırakılsın (Bitir çalışmamış oluyor)
        if (!bitti && arayuz != null) arayuz.Yok();
    }
}
