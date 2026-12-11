using System.Collections.Generic;
using TMPro;
using UnityEngine;

// tek bir yankı: kaydı hologram manken olarak oynatıyor; kayıttaki atış, şarjör ve bomba anlarını tekrarlıyor
public class Yanki : MonoBehaviour
{
    public static int ToplamIsabet, ToplamOldurme;   // test ve istatistik için
    // bu yankının sayıları (sağ üstteki satır) ve rezonansta geçen süre
    public int Isabet, Oldurme;
    public float RezonansSuresi;

    YankiProtokolu.Kayit kayit;
    GameManager gm;
    float bas, bitis = -1f;
    int kareIndeks, atisIndeks, bombaIndeks, sarjorIndeks;
    Color renk, govdeRengi;
    Material malzeme;
    Transform oyuncu;

    // beden: basit hologram manken; eklemler her karede hesaplanıp parçalar aralarına yerleşiyor (0 sol, 1 sağ)
    Transform govde, pelvis, boyun, kafa, vizor;
    readonly Transform[] omuz = new Transform[2], ustKol = new Transform[2], dirsek = new Transform[2], onKol = new Transform[2], el = new Transform[2];
    readonly Transform[] uyluk = new Transform[2], diz = new Transform[2], baldir = new Transform[2], ayak = new Transform[2];
    const float UstKolBoy = 0.3f, OnKolBoy = 0.28f, UylukBoy = 0.43f, BaldirBoy = 0.42f;

    // silah: oyundaki silah modellerinin hologram kopyası
    Transform silahKok, namlu;
    readonly GameObject[] silahlar = new GameObject[5];
    int aktifSilah = -1;
    static readonly float[] HedefBoy = { 0.88f, 0.95f, 0.28f, 1.15f, 0.6f };   // keleş, pompalı, magnum, sniper, balta (m)
    readonly float[] namluY = new float[5];   // namlu hattı model merkezinin ne kadar üstünde (şarjör merkezi aşağı çekiyor)
    float baltaSavurma = -10f;

    // silah hologramları sahnenin ilk dalgasında (silahlar dinlenirken) bir kez çıkarılıyor; şarjör / silah değiştirme anının pozu kalmasın
    static GameObject[] sablonlar;
    static readonly float[] sablonNamluY = new float[5];
    static GameManager sablonGm;

    LineRenderer iz, halka, isin, bag, dogusHalkasi;
    ParticleSystem kivilcim, dagilma;
    Light parlama;
    TextMeshPro etiket;

    // iz: koşarken arkada kalan kısa gölge kopyalar (hologram "kayıt" hissi)
    class Golge { public Transform kok; public Transform[] parcalar; public Material malzeme; public float bas = -10f; }
    readonly List<Golge> golgeler = new List<Golge>();
    Transform[] golgeKaynak;
    const float GolgeOmru = 0.5f;
    float sonGolge;

    float izBitis, sonSes, hedefBitis, yurumeFaz, hiz, tepme, sarjorBitis, firlatmaBas = -10f, dogusBas = -10f;
    Vector3 hedefYon, sonKonum, hareketYonu = Vector3.forward;
    bool oncekiRezonans;
    float rezonansBitisi = -10f;
    int rezonansVurgusu;
    bool rezonansSoylendi, rezonansSoyleBekliyor;

    // müdahale (16.11, kullanıcı: "jeneratöre vuran zombi olursa yankı ona dönüp vursun, sonra kaldığı yerden devam etsin; boss gelince
    // bossa odaklansın"): jeneratöre vuran zombi görüş alanındaysa kayıt durur (duraklama birikir), yankı elindeki silahla kendi
    // temposunda ona ateş eder, zombi düşünce kayıt kaldığı yerden sürer. boss sahadayken kayıttaki atışlar bossa yönelir, gövde ona döner
    Dusman mudahale, odak;
    float duraklama, mudahaleBas, mudahaleSonAtis, mudahaleGorunmez, sonMudahaleBitis = -10f, sonTarama;
    int mudahaleSilah;
    static int mudahaleVurgusu;
    const float MudahaleMenzili = 45f, MudahaleAzami = 12f, MudahaleArasi = 1.5f;
    public bool Mudahalede => mudahale != null;
    public Dusman MudahaleHedefi => mudahale;
    public Dusman Odak => odak;
    public float Duraklama => duraklama;

    static Mesh kure, kapsul, kup;
    static Material duzMalzeme;
    // ışın oyuncunun kapsülüne (katman 8) takılmasın
    static readonly int GorusMaskesi = Physics.DefaultRaycastLayers & ~(1 << 8);

    public bool Aktif => bitis < 0f;
    public bool Rezonans { get; private set; }
    public bool Kayip => kayit.kayip;
    public int Dalga => kayit.dalga;
    public Color Renk => renk;
    public float KalanSure => Mathf.Max(0f, kayit.Sure - (Time.time - bas - duraklama));
    public float KalanOran => kayit.Sure > 0f ? Mathf.Clamp01(KalanSure / kayit.Sure) : 0f;

    public static Yanki Olustur(YankiProtokolu.Kayit k, GameManager gm)
    {
        var go = new GameObject((k.kayip ? "KayipYanki_Dalga" : "Yanki_Dalga") + (k.dalga + 1));
        if (k.kareler.Count > 0) go.transform.SetPositionAndRotation(k.kareler[0].konum, Quaternion.Euler(0f, k.kareler[0].yaw, 0f));
        var y = go.AddComponent<Yanki>();
        y.kayit = k;
        y.gm = gm;
        y.bas = Time.time;
        // kaybedilen denemenin yankısı kırmızı
        y.renk = k.kayip ? new Color(1f, 0.28f, 0.22f) : new Color(0.15f, 0.62f, 1f);
        y.Kur();
        y.Dogus();
        YankiProtokolu.KosuYanki++;
        return y;
    }

    public void Son()
    {
        if (bitis >= 0f) return;
        bitis = Time.time;
        // sönerken bedeninden parçacıklara dağılıyor, sinyal kesiliyor
        if (dagilma != null) dagilma.Emit(180);
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.yankiSonme, transform.position + Vector3.up, 0.6f, 0.97f, 1.03f, 5f, 60f);
    }

    static void StatikKur()
    {
        if (kure != null && duzMalzeme != null) return;
        kure = IlkelMesh(PrimitiveType.Sphere);
        kapsul = IlkelMesh(PrimitiveType.Capsule);
        kup = IlkelMesh(PrimitiveType.Cube);
        duzMalzeme = new Material(Shader.Find("Sprites/Default"));
    }

    // kurulum
    void Kur()
    {
        StatikKur();
        var kaynak = Resources.Load<Material>("Efektler/Malzeme/YankiHologram");
        malzeme = kaynak != null ? new Material(kaynak) : new Material(duzMalzeme);
        govdeRengi = new Color(renk.r * 1.3f, renk.g * 1.3f, renk.b * 1.3f, 1f);
        if (malzeme.HasProperty("_Renk")) malzeme.SetColor("_Renk", govdeRengi);
        else malzeme.color = new Color(renk.r, renk.g, renk.b, 0.5f);

        var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (fpc != null) oyuncu = fpc.transform;

        MankenKur();
        GolgeKur();
        SilahKur();
        EfektKur();
        sonKonum = transform.position;
    }

    // sahaya çıkış: ekran kenarında mavi nabız, doğuş sesi, yerde açılan halka, bedenden parçacık
    void Dogus()
    {
        dogusBas = Time.time;
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(k.yankiDogus, 0.55f);
        if (gm != null && gm.Hud != null) gm.Hud.YankiFlas(1f);
        if (dagilma != null) dagilma.Emit(70);
    }

    static Mesh IlkelMesh(PrimitiveType tip)
    {
        var g = GameObject.CreatePrimitive(tip);
        var m = g.GetComponent<MeshFilter>().sharedMesh;
        // animasyon eventinden çağrılınca DestroyImmediate hata veriyor, küre/kapsül/küp orijinde kalıyordu
        g.SetActive(false);
        Destroy(g);
        return m;
    }

    // yüzsüz manken: küre kafa + vizör bandı, kapsül gövde ve uzuvlar, eklemlerde küre
    void MankenKur()
    {
        var kok = new GameObject("Beden").transform;
        kok.SetParent(transform, false);
        Transform P(string ad, Mesh m)
        {
            var g = new GameObject(ad);
            g.transform.SetParent(kok, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = malzeme;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return g.transform;
        }
        govde = P("Govde", kapsul);
        pelvis = P("Pelvis", kure);
        boyun = P("Boyun", kapsul);
        kafa = P("Kafa", kure);
        vizor = P("Vizor", kup);
        for (int i = 0; i < 2; i++)
        {
            string y = i == 0 ? "Sol" : "Sag";
            omuz[i] = P(y + "Omuz", kure);
            ustKol[i] = P(y + "UstKol", kapsul);
            dirsek[i] = P(y + "Dirsek", kure);
            onKol[i] = P(y + "OnKol", kapsul);
            el[i] = P(y + "El", kure);
            uyluk[i] = P(y + "Uyluk", kapsul);
            diz[i] = P(y + "Diz", kure);
            baldir[i] = P(y + "Baldir", kapsul);
            ayak[i] = P(y + "Ayak", kapsul);
        }
    }

    // gölge kopyalar: sadece büyük parçalar, dünyada sabit kalsın diye sahne kökünde
    void GolgeKur()
    {
        golgeKaynak = new[] { govde, pelvis, kafa, ustKol[0], ustKol[1], onKol[0], onKol[1], uyluk[0], uyluk[1], baldir[0], baldir[1] };
        for (int g = 0; g < 4; g++)
        {
            var golge = new Golge { kok = new GameObject("YankiGolgesi").transform, parcalar = new Transform[golgeKaynak.Length] };
            golge.malzeme = new Material(malzeme);
            golge.malzeme.SetFloat("_Belirme", 1000f);
            golge.malzeme.SetFloat("_TabanY", -1000f);
            golge.malzeme.SetFloat("_Bozulma", 0.6f);
            golge.malzeme.SetFloat("_Titreme", 0.3f);
            for (int i = 0; i < golgeKaynak.Length; i++)
            {
                var p = new GameObject(golgeKaynak[i].name);
                p.transform.SetParent(golge.kok, false);
                p.AddComponent<MeshFilter>().sharedMesh = golgeKaynak[i].GetComponent<MeshFilter>().sharedMesh;
                var r = p.AddComponent<MeshRenderer>();
                r.sharedMaterial = golge.malzeme;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                golge.parcalar[i] = p.transform;
            }
            golge.kok.gameObject.SetActive(false);
            golgeler.Add(golge);
        }
    }

    void GolgeBirak()
    {
        Golge g = golgeler[0];
        foreach (var x in golgeler) if (x.bas < g.bas) g = x;
        g.bas = Time.time;
        for (int i = 0; i < golgeKaynak.Length; i++)
        {
            g.parcalar[i].SetPositionAndRotation(golgeKaynak[i].position, golgeKaynak[i].rotation);
            g.parcalar[i].localScale = golgeKaynak[i].lossyScale;
        }
        g.kok.gameObject.SetActive(true);
    }

    void GolgeGuncelle(float sonum)
    {
        foreach (var g in golgeler)
        {
            if (!g.kok.gameObject.activeSelf) continue;
            float u = (Time.time - g.bas) / GolgeOmru;
            if (u >= 1f) { g.kok.gameObject.SetActive(false); continue; }
            g.malzeme.SetFloat("_Alfa", 0.4f * (1f - u) * sonum);
        }
    }

    void OnDestroy()
    {
        foreach (var g in golgeler)
        {
            if (g.kok != null) Destroy(g.kok.gameObject);
            if (g.malzeme != null) Destroy(g.malzeme);
        }
        if (malzeme != null) Destroy(malzeme);
    }

    // silah şablonları: SilahKoku'na göre (salınım ve silah değiştirme hareketi dışarıda), yoksa kameraya göre
    public static void SablonHazirla(GameManager gm)
    {
        if (gm == null || (sablonGm == gm && sablonlar != null)) return;
        StatikKur();
        sablonGm = gm;
        sablonlar = new GameObject[5];
        var kok = new GameObject("YankiSilahSablonlari");
        kok.SetActive(false);
        Transform kamera = gm.benimCam != null ? gm.benimCam.transform : null;
        Transform silahKoku = BombaAtici.Instance != null ? BombaAtici.Instance.SilahKoku : null;
        for (int i = 0; i < sablonlar.Length && i < gm.Weapons.Length; i++)
        {
            var w = gm.Weapons[i];
            if (w == null) continue;
            // balta kendi uzayında, gerçek boyda (sap y, ağız z, kavrama kökte)
            if (w.GetComponent<Balta>() != null) { sablonlar[i] = BaltaSablonu(w, kok.transform, i); continue; }
            Transform referans = silahKoku != null && w.transform.IsChildOf(silahKoku) ? silahKoku
                : kamera != null && w.transform.IsChildOf(kamera) ? kamera : w.transform;
            var model = new GameObject("Model" + i);
            model.transform.SetParent(kok.transform, false);
            var ic = new GameObject("Ic").transform;
            ic.SetParent(model.transform, false);
            Bounds sinir = new Bounds();
            bool var_ = false;
            foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true))
            {
                string ad = r.name.ToLowerInvariant();
                if (ad.Contains("kovan") || ad.Contains("shell") || ad.Contains("mermi") || ad.Contains("muzzle") || ad.Contains("efekt")) continue;
                if (!r.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null) continue;
                Matrix4x4 m = referans.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var p = new GameObject(r.name);
                p.transform.SetParent(ic, false);
                p.transform.localPosition = m.GetColumn(3);
                p.transform.localRotation = m.rotation;
                p.transform.localScale = m.lossyScale;
                p.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var pr = p.AddComponent<MeshRenderer>();
                pr.sharedMaterial = duzMalzeme;
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pr.receiveShadows = false;
                Bounds b = mf.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 kose = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    Vector3 d = m.MultiplyPoint3x4(kose);
                    if (!var_) { sinir = new Bounds(d, Vector3.zero); var_ = true; } else sinir.Encapsulate(d);
                }
            }
            if (!var_) { Destroy(model); continue; }
            // gerçek boya getir, ortası silah kökünde
            float olcek = HedefBoy[Mathf.Min(i, 3)] / Mathf.Max(0.05f, sinir.size.z);
            ic.localPosition = -sinir.center;
            model.transform.localScale = Vector3.one * olcek;
            sablonNamluY[i] = sinir.size.y * 0.25f * olcek;
            sablonlar[i] = model;
        }
    }

    static GameObject BaltaSablonu(GameObject w, Transform kok, int i)
    {
        var kollar = w.GetComponent<BaltaKollari>();
        MeshFilter mf = kollar != null && kollar.balta != null ? kollar.balta.GetComponent<MeshFilter>() : w.GetComponentInChildren<MeshFilter>(true);
        if (mf == null || mf.sharedMesh == null) return null;
        var model = new GameObject("Model" + i);
        model.transform.SetParent(kok, false);
        var p = new GameObject("Ic");
        p.transform.SetParent(model.transform, false);
        p.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        var pr = p.AddComponent<MeshRenderer>();
        pr.sharedMaterial = duzMalzeme;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
        sablonNamluY[i] = 0f;
        return model;
    }

    void SilahKur()
    {
        silahKok = new GameObject("Silah").transform;
        silahKok.SetParent(transform, false);
        silahKok.localPosition = new Vector3(0.15f, 1.3f, 0.35f);
        namlu = new GameObject("Namlu").transform;
        namlu.SetParent(silahKok, false);
        if (gm == null) return;
        SablonHazirla(gm);
        for (int i = 0; i < silahlar.Length; i++)
        {
            if (sablonlar == null || sablonlar[i] == null) continue;
            var model = Instantiate(sablonlar[i], silahKok, false);
            model.name = "Model" + i;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = malzeme;
            model.SetActive(false);
            namluY[i] = sablonNamluY[i];
            silahlar[i] = model;
        }
    }

    void EfektKur()
    {
        iz = Cizgi("Iz", 0.035f, 0.01f, true);
        iz.positionCount = 2;
        iz.enabled = false;

        halka = Cizgi("Halka", 0.03f, 0.03f, false);
        halka.loop = true;
        halka.positionCount = 32;
        for (int i = 0; i < 32; i++)
        {
            float a = i / 32f * Mathf.PI * 2f;
            halka.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.55f, 0.04f, Mathf.Sin(a) * 0.55f));
        }

        // doğarken yerde dışa açılan halka
        dogusHalkasi = Cizgi("DogusHalkasi", 0.09f, 0.09f, true);
        dogusHalkasi.loop = true;
        dogusHalkasi.positionCount = 40;
        dogusHalkasi.enabled = false;

        // jeneratörden gelen projeksiyon ışını ve rezonans bağı
        isin = Cizgi("Isin", 0.015f, 0.05f, true);
        isin.positionCount = 2;
        bag = Cizgi("Bag", 0.05f, 0.02f, true);
        bag.positionCount = 2;
        bag.enabled = false;

        kivilcim = Parcacik("Kivilcim", 0.15f, 0.35f, 2f, 6f, 0.03f, 0.08f, false);
        // sönme parçacıkları beden boyunca
        dagilma = Parcacik("Dagilma", 0.6f, 1.4f, 0.2f, 1.2f, 0.02f, 0.06f, true);
        dagilma.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        var sekil = dagilma.shape;
        sekil.shapeType = ParticleSystemShapeType.Box;
        sekil.scale = new Vector3(0.5f, 1.7f, 0.3f);
        var ana = dagilma.main;
        ana.gravityModifier = -0.15f;

        parlama = new GameObject("Parlama").AddComponent<Light>();
        parlama.transform.SetParent(namlu, false);
        parlama.type = LightType.Point;
        parlama.color = renk;
        parlama.range = 4f;
        parlama.intensity = 0f;
        parlama.shadows = LightShadows.None;

        var ego = new GameObject("Etiket");
        ego.transform.SetParent(transform, false);
        ego.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        etiket = ego.AddComponent<TextMeshPro>();
        if (gm != null && gm.EnemyCounter != null) etiket.font = gm.EnemyCounter.font;
        etiket.fontSize = 1.8f;
        etiket.characterSpacing = 6f;
        etiket.alignment = TextAlignmentOptions.Center;
        etiket.enableWordWrapping = false;
        etiket.rectTransform.sizeDelta = new Vector2(6f, 1f);
    }

    LineRenderer Cizgi(string ad, float bas, float son, bool dunya)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(transform, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.sharedMaterial = duzMalzeme;
        lr.useWorldSpace = dunya;
        lr.startWidth = bas;
        lr.endWidth = son;
        lr.startColor = lr.endColor = new Color(renk.r, renk.g, renk.b, 0.85f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    ParticleSystem Parcacik(string ad, float omur0, float omur1, float hiz0, float hiz1, float boy0, float boy1, bool cokluk)
    {
        var g = new GameObject(ad);
        g.transform.SetParent(transform, false);
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.duration = 1f;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(omur0, omur1);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(hiz0, hiz1);
        ana.startSize = new ParticleSystem.MinMaxCurve(boy0, boy1);
        ana.startColor = new Color(renk.r, renk.g, renk.b, 1f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = cokluk ? 400 : 200;
        var em = ps.emission;
        em.enabled = false;
        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Sphere;
        sekil.radius = 0.08f;
        var renkOmur = ps.colorOverLifetime;
        renkOmur.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(renk, 0f), new GradientColorKey(renk, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        renkOmur.color = gr;
        var pr = g.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = duzMalzeme;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    // oynatma
    void Update()
    {
        // boss videosunda yankı da donar, kaydı kaldığı yerden sürer
        if (Dusman.DunyaDonuk && Aktif) { duraklama += Time.deltaTime; return; }
        float t = Time.time - bas - duraklama;
        if (Aktif && mudahale == null && t > kayit.Sure + 0.2f) Son();
        float sonum = Aktif ? 1f : Mathf.Clamp01(1f - (Time.time - bitis) / 0.9f);
        if (!Aktif && sonum <= 0f && Time.time - bitis > 1.6f) { Destroy(gameObject); return; }

        var k = kayit.kareler;
        if (k.Count == 0) return;
        while (kareIndeks < k.Count - 2 && k[kareIndeks + 1].t <= t) kareIndeks++;
        var a = k[kareIndeks];
        var b = k[Mathf.Min(kareIndeks + 1, k.Count - 1)];
        float u = b.t > a.t ? Mathf.Clamp01((t - a.t) / (b.t - a.t)) : 0f;
        Vector3 konum = Vector3.Lerp(a.konum, b.konum, u);
        float yaw = Mathf.LerpAngle(a.yaw, b.yaw, u);
        // müdahalede / boss odağında gövde hedefe döner
        Dusman bakilan = mudahale != null ? mudahale : OdakGorunur() ? odak : null;
        if (bakilan != null)
        {
            Vector3 hy = bakilan.transform.position - konum;
            if (hy.sqrMagnitude > 0.01f) yaw = Mathf.MoveTowardsAngle(transform.eulerAngles.y, Mathf.Atan2(hy.x, hy.z) * Mathf.Rad2Deg, 540f * Time.deltaTime);
        }
        transform.SetPositionAndRotation(konum, Quaternion.Euler(0f, yaw, 0f));
        SilahSec(mudahale != null ? mudahaleSilah : a.silah);

        // hız ve hareket yönü (yan yürürken bacaklar da yana adım atsın)
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 fark = konum - sonKonum;
        fark.y = 0f;
        sonKonum = konum;
        float anlik = fark.magnitude / dt;
        hiz = Mathf.Lerp(hiz, Mathf.Min(anlik, 9f), 1f - Mathf.Exp(-dt * 8f));
        if (anlik > 0.3f) hareketYonu = Vector3.Slerp(hareketYonu, fark.normalized, 1f - Mathf.Exp(-dt * 10f));
        yurumeFaz += dt * (2.2f + hiz * 1.5f);

        // kayıttaki olaylar (müdahalede t durduğundan kayıttaki atışlar beklemede kalır)
        if (Aktif)
        {
            while (atisIndeks < kayit.atislar.Count && kayit.atislar[atisIndeks].t <= t) Ates(kayit.atislar[atisIndeks++]);
            while (sarjorIndeks < kayit.sarjorlar.Count && kayit.sarjorlar[sarjorIndeks] <= t) { sarjorIndeks++; sarjorBitis = Time.time + 1.4f; }
            while (bombaIndeks < kayit.bombalar.Count && kayit.bombalar[bombaIndeks].t <= t) BombaAt(kayit.bombalar[bombaIndeks++]);
            if (!GameManager.isGamePaused) MudahaleGuncelle(dt, konum);
        }

        // rezonans: oyuncu yankısının dibinde savaşıyor
        Vector3 oyuncuKonum = oyuncu != null ? oyuncu.position : new Vector3(9999f, 0f, 0f);
        Vector3 ofark = oyuncuKonum - konum;
        ofark.y = 0f;
        Rezonans = Aktif && !GameManager.isGamePaused && ofark.magnitude < YankiProtokolu.RezonansMesafesi;
        if (Rezonans != oncekiRezonans)
        {
            if (Rezonans) RezonansaGirdi(); else rezonansBitisi = Time.time;
            oncekiRezonans = Rezonans;
        }
        if (Rezonans) { RezonansSuresi += dt; YankiProtokolu.KosuRezonans += dt; }
        // doğuşta dipteyse ses beklesin: doğuş anonsu bitince hâlâ dipteyse söyler
        if (rezonansSoyleBekliyor && Time.time - bas > 10f) { if (Rezonans) RezonansSoyle(); else rezonansSoyleBekliyor = false; }

        float guc = YankiProtokolu.Guc();
        float zayiflik = Mathf.InverseLerp(1f, 0.55f, guc);
        float belirme = Aktif ? Mathf.Clamp01(t / 0.9f) * 2.4f : sonum * 2.4f;
        malzeme.SetFloat("_TabanY", konum.y);
        malzeme.SetFloat("_Belirme", belirme);
        malzeme.SetFloat("_Titreme", Mathf.Lerp(0.1f, 0.55f, zayiflik));
        malzeme.SetFloat("_Bozulma", Mathf.Lerp(0.12f, 0.9f, zayiflik) + (Rezonans ? 0f : 0.05f));
        malzeme.SetFloat("_Alfa", (Rezonans ? 0.8f : 0.6f) * sonum);
        // rezonansta beden de beyaza çalsın (anlatım "beyaz parlar" diyor)
        if (malzeme.HasProperty("_Renk")) malzeme.SetColor("_Renk", Rezonans ? Color.Lerp(govdeRengi, Color.white, 0.6f) : govdeRengi);

        tepme = Mathf.MoveTowards(tepme, 0f, dt * 9f);
        if (iz.enabled && Time.time > izBitis) iz.enabled = false;
        parlama.intensity = Mathf.MoveTowards(parlama.intensity, 0f, dt * 60f);
        Color rc = Rezonans ? Color.Lerp(renk, Color.white, 0.45f) : renk;
        halka.startColor = halka.endColor = new Color(rc.r, rc.g, rc.b, (Rezonans ? 0.9f : 0.55f) * sonum * Mathf.Clamp01(t / 0.9f));
        etiket.text = mudahale != null ? Dil.T("MÜDAHALE") : Rezonans ? Dil.T("REZONANS") : (kayit.kayip ? Dil.T("KAYIP YANKI") : Dil.F("YANKI - DALGA {0}", kayit.dalga + 1)) + (OdakGorunur() ? " · BOSS" : "");
        etiket.color = new Color(rc.r, rc.g, rc.b, 0.9f * sonum);

        DogusHalkasiGuncelle(konum);
        GolgeGuncelle(sonum);
        IsinGuncelle(guc, sonum);
        bag.enabled = Rezonans;
        if (Rezonans)
        {
            bag.SetPosition(0, konum + Vector3.up * 1.2f);
            bag.SetPosition(1, oyuncuKonum + Vector3.up * 0.1f);
            float nabiz = 0.45f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 6f));
            bag.startColor = new Color(rc.r, rc.g, rc.b, nabiz);
            bag.endColor = new Color(rc.r, rc.g, rc.b, 0.1f);
        }
    }

    // doğuş halkası: 1.1 sn'de 0.2 m'den 5 m'ye açılıp sönüyor
    void DogusHalkasiGuncelle(Vector3 konum)
    {
        float dg = Time.time - dogusBas;
        bool acik = dg >= 0f && dg < 1.1f;
        if (dogusHalkasi.enabled != acik) dogusHalkasi.enabled = acik;
        if (!acik) return;
        float u = dg / 1.1f;
        float r = Mathf.Lerp(0.2f, 5f, 1f - (1f - u) * (1f - u));
        for (int i = 0; i < dogusHalkasi.positionCount; i++)
        {
            float a = i / (float)dogusHalkasi.positionCount * Mathf.PI * 2f;
            dogusHalkasi.SetPosition(i, konum + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r));
        }
        dogusHalkasi.startColor = dogusHalkasi.endColor = new Color(renk.r, renk.g, renk.b, 0.85f * (1f - u));
    }

    // oyuncu yankının dibine geldi: çın, mavi nabız, ilk iki girişte ortada yazı (girip çıkınca tekrar tekrar çalmasın)
    void RezonansaGirdi()
    {
        if (Time.time - rezonansBitisi < 4f) return;
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(k.yankiRezonans, 0.5f);
        if (gm == null || gm.Hud == null) return;
        gm.Hud.YankiFlas(0.7f);
        if (rezonansVurgusu++ < 2) gm.Hud.YankiVurgu(Dil.T("REZONANS"), Dil.T("YANKIN %50 DAHA SERT VURUYOR"));
        // yankı oyuncunun dibinde doğunca "rezonans" satırı doğuş anonsundan önce çıkıyordu
        if (!rezonansSoylendi) { if (Time.time - bas > 10f) RezonansSoyle(); else rezonansSoyleBekliyor = true; }
    }

    void RezonansSoyle()
    {
        rezonansSoylendi = true;
        rezonansSoyleBekliyor = false;
    }

    // en yakın savunma noktası yankıyı yansıtıyor: jeneratör zayıfsa ışın da kesik kesik
    void IsinGuncelle(float guc, float sonum)
    {
        SavunmaNoktasi en = null;
        float enUz = float.MaxValue;
        foreach (var s in SavunmaNoktasi.Hepsi)
        {
            if (s == null) continue;
            float d = (s.transform.position - transform.position).sqrMagnitude;
            if (d < enUz) { enUz = d; en = s; }
        }
        isin.enabled = en != null && sonum > 0f;
        if (!isin.enabled) return;
        Bounds sb = en.GovdeSiniri;
        isin.SetPosition(0, new Vector3(sb.center.x, sb.max.y + 0.1f, sb.center.z));
        isin.SetPosition(1, transform.position + Vector3.up * 1.4f);
        float kesik = Random.value < Mathf.Lerp(0.02f, 0.35f, Mathf.InverseLerp(1f, 0.55f, guc)) ? 0f : 1f;
        float alfa = 0.16f * sonum * kesik * (Rezonans ? 1.6f : 1f);
        isin.startColor = new Color(renk.r, renk.g, renk.b, alfa * 0.6f);
        isin.endColor = new Color(renk.r, renk.g, renk.b, alfa);
    }

    void SilahSec(int i)
    {
        if (i == aktifSilah) return;
        aktifSilah = i;
        for (int k = 0; k < silahlar.Length; k++) if (silahlar[k] != null) silahlar[k].SetActive(k == i);
        float boy = HedefBoy[Mathf.Clamp(i, 0, HedefBoy.Length - 1)];
        namlu.localPosition = new Vector3(0f, 0.02f, boy * 0.5f);
    }

    // poz: eklem yerleri hesaplanıyor, parçalar aralarına
    void LateUpdate()
    {
        var kam = Camera.main;
        if (kam != null)
        {
            etiket.transform.rotation = Quaternion.LookRotation(etiket.transform.position - kam.transform.position);
            // yankı oyuncunun durduğu yerde doğunca yazı kameranın içinde dev görünüyordu
            Color ec = etiket.color;
            ec.a *= Mathf.InverseLerp(3.5f, 6f, Vector3.Distance(etiket.transform.position, kam.transform.position));
            etiket.color = ec;
        }

        var k = kayit.kareler;
        if (k.Count == 0) return;
        var a = k[kareIndeks];
        var b = k[Mathf.Min(kareIndeks + 1, k.Count - 1)];
        float pitch = Mathf.Lerp(a.pitch, b.pitch, b.t > a.t ? Mathf.Clamp01((Time.time - bas - duraklama - a.t) / (b.t - a.t)) : 0f);
        Vector3 bakis = Quaternion.Euler(-pitch, transform.eulerAngles.y, 0f) * Vector3.forward;
        Vector3 nisan = Time.time < hedefBitis ? hedefYon : bakis;
        bool firlatiyor = Time.time - firlatmaBas < 0.55f;
        bool sarjor = Time.time < sarjorBitis;
        bool tabanca = aktifSilah == 2;
        bool balta = aktifSilah == 4;
        bool tufek = !tabanca && !balta && !firlatiyor;

        Vector3 duz = Vector3.ProjectOnPlane(nisan, Vector3.up);
        duz = duz.sqrMagnitude > 1e-4f ? duz.normalized : transform.forward;
        Vector3 duzSag = Vector3.Cross(Vector3.up, duz);
        float yuru = Mathf.Clamp01(hiz / 3f);
        float kosu = Mathf.Clamp01((hiz - 3f) / 4f);
        float egim = Mathf.Asin(Mathf.Clamp(nisan.y, -1f, 1f)) * Mathf.Rad2Deg;

        // gövde: tüfekte yan duruş (sol omuz önde), tabancada karşıya dönük; koşarken öne eğik
        Quaternion govdeYon = Quaternion.LookRotation(duz) * Quaternion.Euler(0f, tufek ? 30f : 8f, 0f);
        Vector3 gs = govdeYon * Vector3.right;
        Vector3 omurga = Quaternion.AngleAxis(6f + kosu * 10f - egim * 0.2f, gs) * Vector3.up;
        Vector3 gi = Vector3.Cross(gs, omurga);

        Vector3 kok = transform.position;
        Vector3 pelvisC = kok + Vector3.up * (0.95f - 0.035f * yuru * Mathf.Abs(Mathf.Sin(yurumeFaz)));
        Vector3 boyunDibi = pelvisC + omurga * 0.5f;
        Vector3 omuzHatti = boyunDibi - omurga * 0.05f;
        Vector3 solOmuz = omuzHatti - gs * 0.19f, sagOmuz = omuzHatti + gs * 0.19f;

        govde.SetPositionAndRotation(pelvisC + omurga * 0.22f, Quaternion.LookRotation(gi, omurga));
        govde.localScale = new Vector3(0.34f, 0.28f, 0.21f);
        pelvis.SetPositionAndRotation(pelvisC - omurga * 0.03f, Quaternion.LookRotation(gi, omurga));
        pelvis.localScale = new Vector3(0.3f, 0.17f, 0.2f);

        // kafa nişana bakıyor, tüfekte yanak dipçiğe yaslı
        Vector3 kafaC = boyunDibi + Vector3.up * 0.17f;
        if (tufek) kafaC += gs * 0.05f + duz * 0.03f - Vector3.up * 0.05f;
        Quaternion kafaYon = Quaternion.LookRotation(nisan, Vector3.up);
        kafa.SetPositionAndRotation(kafaC, kafaYon);
        kafa.localScale = new Vector3(0.19f, 0.23f, 0.21f);
        vizor.SetPositionAndRotation(kafaC + kafaYon * new Vector3(0f, 0.02f, 0.085f), kafaYon);
        vizor.localScale = new Vector3(0.15f, 0.04f, 0.05f);
        Uzat(boyun, boyunDibi - omurga * 0.03f, kafaC - Vector3.up * 0.08f, 0.085f);

        // silah: dipçik sağ omuz cebinde, namlu hattı nişanda; tabanca iki elle omuz hizasında önde
        int si = Mathf.Clamp(aktifSilah, 0, 3);
        float boy = HedefBoy[si], hat = namluY[si];
        Quaternion nisanYon = Quaternion.LookRotation(nisan, Vector3.up);
        Vector3 silahYeri = tabanca
            ? omuzHatti + nisanYon * new Vector3(0f, 0.02f - hat, 0.5f)
            : sagOmuz + gi * 0.05f - gs * 0.1f + Vector3.up * 0.09f + nisan * (boy * 0.5f) - nisanYon * Vector3.up * hat;
        silahKok.gameObject.SetActive(!firlatiyor);
        if (balta)
        {
            // balta sağ elde, sap öne yatık; kayıttaki savuruşta arkadan öne iner
            float sv = Mathf.Clamp01((Time.time - baltaSavurma) / 0.3f);
            float aci = sv < 1f ? Mathf.Lerp(-80f, 90f, sv * sv * (3f - 2f * sv)) : 25f;
            silahYeri = sagOmuz + duz * 0.3f - Vector3.up * 0.2f + gs * 0.02f;
            silahKok.SetPositionAndRotation(silahYeri, Quaternion.AngleAxis(aci, gs) * Quaternion.LookRotation(duz, Vector3.up));
        }
        else SilahYerlestir(silahYeri, nisan, sarjor);

        // eller silahta: sağ el kabzada, sol el kundakta (uzun silahta da omuzdan yetişeceği yerde)
        Vector3 sp = silahKok.position;
        Quaternion sr = silahKok.rotation;
        float dipcik = -boy * 0.5f;
        Vector3 sagHedef = tabanca ? sp + sr * new Vector3(0f, hat - 0.1f, -0.075f) : sp + sr * new Vector3(0f, hat - 0.11f, dipcik + 0.29f);
        Vector3 solHedef = tabanca ? sp + sr * new Vector3(-0.03f, hat - 0.125f, -0.06f) : sp + sr * new Vector3(0f, hat - 0.075f, dipcik + Mathf.Min(0.64f * boy, 0.52f));
        if (balta)
        {
            sagHedef = sp;
            solHedef = solOmuz + govdeYon * new Vector3(-0.05f, -0.5f, 0.12f);
        }
        if (sarjor && !balta) solHedef = sp + sr * new Vector3(0f, hat - 0.22f, (tabanca ? -0.07f : 0.03f) + 0.03f * Mathf.Sin(Time.time * 9f));
        if (firlatiyor)
        {
            // bomba atışı: kol arkadan öne savruluyor
            float f = Mathf.Clamp01((Time.time - firlatmaBas) / 0.45f);
            sagHedef = sagOmuz + govdeYon * new Vector3(0.05f, 0.2f - 0.45f * f, -0.25f + 0.75f * f);
            solHedef = solOmuz + govdeYon * new Vector3(0.15f, -0.2f, 0.35f);
        }
        // dirsekler: tüfekte sağ dirsek yana açık, sol dirsek aşağı-dışa; tabancada ikisi de aşağı
        Kol(1, sagOmuz, sagHedef, tufek ? gs - Vector3.up * 0.4f : -Vector3.up + gs * 0.4f);
        Kol(0, solOmuz, solHedef, tufek ? -Vector3.up * 0.7f - gs * 0.7f : -Vector3.up - gs * 0.4f);

        // bacaklar: adım noktaları, tüfekte sol ayak önde
        float adim = Mathf.Clamp(hiz * 0.12f, 0f, 0.45f);
        Vector3 ayakYon = Vector3.ProjectOnPlane(gi, Vector3.up).normalized;
        for (int i = 0; i < 2; i++)
        {
            float taraf = i == 0 ? -1f : 1f;
            float faz = yurumeFaz + (i == 1 ? Mathf.PI : 0f);
            Vector3 kalcaP = pelvisC - omurga * 0.05f + gs * taraf * 0.1f;
            Vector3 taban = kok + duzSag * taraf * 0.13f + duz * (tufek ? -taraf * 0.1f : 0f);
            Vector3 bilek = taban + hareketYonu * Mathf.Sin(faz) * adim;
            bilek.y = kok.y + 0.08f + Mathf.Max(0f, Mathf.Cos(faz)) * Mathf.Min(0.15f, adim * 0.5f);
            Vector3 dizP = Dirsek(kalcaP, ref bilek, UylukBoy, BaldirBoy, gi + hareketYonu * 0.3f + gs * taraf * 0.1f);
            Uzat(uyluk[i], kalcaP, dizP, 0.12f);
            Nokta(diz[i], dizP, 0.09f);
            Uzat(baldir[i], dizP, bilek, 0.095f);
            Uzat(ayak[i], bilek - ayakYon * 0.04f, bilek + ayakYon * 0.15f - Vector3.up * 0.04f, 0.085f);
        }

        // koşarken arkada gölge bırak (belirme bitince)
        if (Aktif && hiz > 1.5f && Time.time - bas > 0.9f && Time.time - sonGolge > 0.13f)
        {
            sonGolge = Time.time;
            GolgeBirak();
        }
    }

    void Kol(int i, Vector3 omuzP, Vector3 hedef, Vector3 kutup)
    {
        Vector3 d = Dirsek(omuzP, ref hedef, UstKolBoy, OnKolBoy, kutup);
        Nokta(omuz[i], omuzP, 0.11f);
        Uzat(ustKol[i], omuzP, d, 0.085f);
        Nokta(dirsek[i], d, 0.075f);
        Uzat(onKol[i], d, hedef, 0.07f);
        Nokta(el[i], hedef, 0.08f);
    }

    // iki parçalı uzuv: dirseğin (dizin) yeri; uç yetişmiyorsa uzuv dümdüz uzanır
    static Vector3 Dirsek(Vector3 kok, ref Vector3 uc, float a, float b, Vector3 kutup)
    {
        Vector3 h = uc - kok;
        float d = Mathf.Clamp(h.magnitude, 0.02f, a + b - 0.001f);
        Vector3 yon = h.sqrMagnitude > 1e-6f ? h.normalized : Vector3.down;
        uc = kok + yon * d;
        float x = (a * a - b * b + d * d) / (2f * d);
        float y = Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        Vector3 dik = Vector3.ProjectOnPlane(kutup, yon);
        dik = dik.sqrMagnitude > 1e-6f ? dik.normalized : Vector3.Cross(yon, Vector3.right).normalized;
        return kok + yon * x + dik * y;
    }

    // iki eklem arasına kapsül
    static void Uzat(Transform p, Vector3 a, Vector3 b, float kalinlik)
    {
        Vector3 d = b - a;
        float l = d.magnitude;
        p.SetPositionAndRotation((a + b) * 0.5f, l > 1e-4f ? Quaternion.FromToRotation(Vector3.up, d / l) : Quaternion.identity);
        p.localScale = new Vector3(kalinlik, l * 0.5f + kalinlik * 0.25f, kalinlik);
    }

    static void Nokta(Transform p, Vector3 yer, float boy)
    {
        p.position = yer;
        p.localScale = new Vector3(boy, boy, boy);
    }

    void SilahYerlestir(Vector3 yer, Vector3 nisan, bool sarjor)
    {
        Quaternion yon = Quaternion.LookRotation(nisan, Vector3.up);
        if (sarjor) yon *= Quaternion.Euler(35f, 0f, 25f);
        yon *= Quaternion.Euler(-6f * tepme, 0f, 0f);
        silahKok.SetPositionAndRotation(yer - yon * Vector3.forward * (0.05f * tepme + (sarjor ? 0.12f : 0f)), yon);
    }

    // ---------------------------------------------------------------- müdahale / boss odağı
    bool OdakGorunur()
    {
        if (odak == null || odak.OlduMu || BossGirisi.Oynuyor) return false;
        Vector3 goz = transform.position + Vector3.up * 1.5f;
        Vector3 f = odak.transform.position + Vector3.up * 1.4f - goz;
        float m = f.magnitude;
        return m > 0.5f && m < 80f && Gorunur(goz, f / m, m, odak);
    }

    // jeneratöre vuran, görünür, en yakın sıradan zombi (boss odakla ayrı)
    Dusman SaldirganBul(Vector3 goz)
    {
        Dusman en = null;
        float enUzak = MudahaleMenzili;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu || d.zararGormezMi || !(d.VuruyorMu || d.SaldiriyorMu) || d == odak) continue;
            Vector3 f = d.transform.position + Vector3.up * 1.1f - goz;
            float m = f.magnitude;
            if (m >= enUzak || m < 0.5f || !Gorunur(goz, f / m, m, d)) continue;
            enUzak = m;
            en = d;
        }
        return en;
    }

    void MudahaleGuncelle(float dt, Vector3 konum)
    {
        Vector3 goz = konum + Vector3.up * 1.5f;
        if (Time.time >= sonTarama)
        {
            sonTarama = Time.time + 0.3f;
            if (odak == null || odak.OlduMu)
            {
                odak = null;
                foreach (var d in Dusman.Hepsi) if (d != null && !d.OlduMu && d.GetComponent<BossZombi>() != null) { odak = d; break; }
            }
            if (mudahale == null && Time.time - sonMudahaleBitis >= MudahaleArasi)
            {
                var hedef = SaldirganBul(goz);
                if (hedef != null) MudahaleBaslat(hedef);
            }
        }
        if (mudahale == null) return;

        // kayıt bekler
        duraklama += dt;
        Vector3 hp = VurusNoktasi(mudahale, false);
        Vector3 fark = hp - goz;
        float mesafe = fark.magnitude;
        bool gorunur = mesafe > 0.5f && mesafe < MudahaleMenzili + 8f && Gorunur(goz, fark / mesafe, mesafe, mudahale);
        mudahaleGorunmez = gorunur ? 0f : mudahaleGorunmez + dt;
        bool bitti = mudahale.OlduMu || mudahale.zararGormezMi || !(mudahale.VuruyorMu || mudahale.SaldiriyorMu) || mudahaleGorunmez > 1.2f || Time.time - mudahaleBas > MudahaleAzami;
        if (bitti) { MudahaleBitir(); return; }

        // nişan hedefte, kendi silahının temposunda ateş
        hedefYon = fark / mesafe;
        hedefBitis = Time.time + 0.1f;
        if (!gorunur || Time.time < mudahaleSonAtis) return;
        var s = gm != null && mudahaleSilah < gm.Weapons.Length && gm.Weapons[mudahaleSilah] != null ? gm.Weapons[mudahaleSilah].GetComponent<SilahTemel>() : null;
        float aralik = s != null ? Mathf.Max(0.09f, s.dısarıdaAtesSıklıgı) : 0.12f;
        float guc = s != null ? s.power : 20f;
        int sacma = s is Pompalı ? 6 : 1;
        mudahaleSonAtis = Time.time + aralik;
        Ates(new YankiProtokolu.Atis
        {
            t = 0f, yon = hedefYon, hasar = guc, menzil = Mathf.Max(30f, s != null ? s.menzil : 30), verilen = guc * sacma,
            sacma = sacma, silah = mudahaleSilah, yakin = false,
        }, mudahale);
    }

    void MudahaleBaslat(Dusman hedef)
    {
        mudahale = hedef;
        mudahaleBas = Time.time;
        mudahaleGorunmez = 0f;
        mudahaleSonAtis = Time.time + 0.25f;
        // baltayla uzaktan vuramaz: keleşe geçer; başka silah elindeyse o
        mudahaleSilah = aktifSilah < 0 || aktifSilah > 3 ? 0 : aktifSilah;
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.yankiRezonans, transform.position + Vector3.up * 1.4f, 0.35f, 1.15f, 1.25f, 3f, 40f);
        if (gm != null && gm.Hud != null)
        {
            gm.Hud.YankiFlas(0.5f);
            if (mudahaleVurgusu++ < 2) gm.Hud.YankiVurgu(Dil.T("MÜDAHALE"), Dil.T("YANKIN JENERATÖRE VURAN ZOMBİYE DÖNDÜ"));
            else gm.Hud.YankiEtiket(transform.position + Vector3.up * 2.3f, "<b>" + Dil.T("MÜDAHALE") + "</b>", Color.Lerp(renk, Color.white, 0.4f));
        }
    }

    void MudahaleBitir()
    {
        mudahale = null;
        sonMudahaleBitis = Time.time;
        hedefBitis = 0f;
    }

    // savaş: kayıttaki atış ıskaladıysa yankı da ıskalar, isabet ettiyse o hasarın payını vurur; tercih: müdahale hedefi; boss
    // sahadaysa ve görünüyorsa kayıttaki isabetli atış ona gider (odak)
    void Ates(YankiProtokolu.Atis a, Dusman tercih = null)
    {
        Vector3 goz = transform.position + Vector3.up * 1.5f;
        Vector3 yon = a.yon;
        Dusman hedef = null;
        // balta: yakındaki geniş yaydan biri
        float enIyi = Mathf.Cos((a.yakin ? 70f : 32f) * Mathf.Deg2Rad);
        Vector3 hedefNokta = Vector3.zero;
        if (tercih == null && !a.yakin && a.verilen > 0f && OdakGorunur())
        {
            Vector3 f = odak.transform.position + Vector3.up * 1.4f - goz;
            if (f.magnitude <= a.menzil) tercih = odak;
        }
        // dokunulmaz zombi (çığlık, son mermi kamerası) hedef olmasın: hasar işlemiyor ama mavi sayı ve isabet yazılıyordu
        if (tercih != null && !tercih.OlduMu && !tercih.zararGormezMi && a.verilen > 0f)
        {
            Vector3 p = VurusNoktasi(tercih, a.kafa);
            Vector3 f = p - goz;
            float m = f.magnitude;
            // kayıttaki Atis nesnesi değişmesin (TEKRAR OYNA'da aynı kayıt yeniden oynuyor): yön yerel
            if (m > 0.5f && m <= a.menzil + 8f && Gorunur(goz, f / m, m, tercih)) { hedef = tercih; hedefNokta = p; yon = f / m; }
        }
        if (hedef == null && a.verilen > 0f) foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu || d.zararGormezMi) continue;
            Vector3 p = VurusNoktasi(d, a.kafa);
            Vector3 f = p - goz;
            float m = f.magnitude;
            if (m > a.menzil || m < 0.5f) continue;
            // kayıttaki yöne yakın olan, eşitse yakındaki
            float puan = Vector3.Dot(f / m, yon) - m * 0.002f;
            if (puan <= enIyi || !Gorunur(goz, f / m, m, d)) continue;
            enIyi = puan;
            hedef = d;
            hedefNokta = p;
        }

        Vector3 son;
        if (hedef != null)
        {
            float hasar = a.verilen * HasarCarpani();
            hedef.EnemyHeal(hasar);
            HasarSayilari.YankiHasari(hedef, hedefNokta, hasar);
            ToplamIsabet++;
            Isabet++;
            YankiProtokolu.KosuIsabet++;
            if (hedef.OlduMu) Oldurdu(hedef.KafaUstu, 1, false);
            son = hedefNokta;
            kivilcim.transform.position = son;
            kivilcim.Emit(a.sacma > 1 ? 14 : 8);
        }
        else
        {
            son = Physics.Raycast(goz, yon, out RaycastHit h, a.menzil, GorusMaskesi, QueryTriggerInteraction.Ignore)
                ? h.point : goz + yon * a.menzil;
        }

        hedefYon = (son - goz).normalized;
        hedefBitis = Time.time + 0.35f;
        if (a.yakin)
        {
            // baltada iz ve namlu ışığı yok, hologram balta iner
            baltaSavurma = Time.time;
            parlama.intensity = 1.2f;
            AtesSesi(a);
            return;
        }
        tepme = 1f;
        iz.SetPosition(0, namlu.position);
        iz.SetPosition(1, son);
        iz.enabled = true;
        izBitis = Time.time + 0.05f;
        parlama.intensity = 3f;
        AtesSesi(a);
    }

    // yankının indirdiği zombi: üstünde mavi YANKI yazısı, kısık blip
    void Oldurdu(Vector3 nokta, int adet, bool bomba)
    {
        ToplamOldurme += adet;
        Oldurme += adet;
        YankiProtokolu.KosuOldurme += adet;
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            var s = SesCalar.Cal2B(k.yankiOldurme, 0.35f);
            if (s != null) s.pitch = Random.Range(0.95f, 1.08f);
        }
        if (gm == null || gm.Hud == null) return;
        string ad = bomba ? "YANKI BOMBASI" : mudahale != null ? "MÜDAHALE" : Rezonans ? "REZONANS" : kayit.kayip ? "KAYIP YANKI" : "YANKI";
        string metin = "<b>" + Dil.T(ad) + "</b>" + (adet >= 2 ? "  <size=135%><b>×" + adet + "</b></size>" : "");
        gm.Hud.YankiEtiket(nokta + (bomba ? Vector3.up * 2.4f : Vector3.zero), metin, Color.Lerp(renk, Color.white, 0.4f));
    }

    float HasarCarpani() => YankiProtokolu.HasarCarpani * YankiProtokolu.Guc() * (Rezonans ? YankiProtokolu.RezonansCarpani : 1f);

    // 19.11: yankının izi kalça hizasına gidiyordu; kayıttaki atış kafaya geldiyse kafa, yoksa göğüs
    static Vector3 VurusNoktasi(Dusman d, bool kafa)
    {
        float olcek = Mathf.Abs(d.transform.lossyScale.y);
        var an = d.GetComponentInChildren<Animator>();
        if (an != null && an.isHuman)
        {
            Transform k = kafa ? an.GetBoneTransform(HumanBodyBones.Head) : an.GetBoneTransform(HumanBodyBones.UpperChest);
            if (k == null && !kafa) k = an.GetBoneTransform(HumanBodyBones.Chest);
            if (k != null) return k.position + (kafa ? Vector3.up * 0.07f * olcek : Vector3.zero);
        }
        return kafa ? d.KafaUstu - Vector3.up * 0.3f * olcek : d.transform.position + Vector3.up * 1.3f * olcek;
    }

    bool Gorunur(Vector3 goz, Vector3 yon, float mesafe, Dusman d)
    {
        if (!Physics.Raycast(goz, yon, out RaycastHit h, mesafe + 0.5f, GorusMaskesi, QueryTriggerInteraction.Ignore)) return true;
        return h.collider.GetComponentInParent<Dusman>() == d || h.distance > mesafe - 0.6f;
    }

    // silahın kendi sesi, biraz pes ve kısık: yankı gibi
    void AtesSesi(YankiProtokolu.Atis a)
    {
        if (Time.time < sonSes || gm == null || a.silah < 0 || a.silah >= gm.Weapons.Length) return;
        sonSes = Time.time + 0.09f;
        var silah = gm.Weapons[a.silah] != null ? gm.Weapons[a.silah].GetComponent<SilahTemel>() : null;
        if (silah != null && silah.silahSesi != null) SesCalar.Cal(silah.silahSesi.clip, namlu.position, 0.3f, 0.8f, 0.86f, 3f, 45f);
    }

    // kayıttaki bomba: aynı yerden aynı hızla hologram bomba
    void BombaAt(YankiProtokolu.Bomba b)
    {
        firlatmaBas = Time.time;
        var go = new GameObject("YankiBombasi");
        go.transform.position = b.konum;
        var hb = go.AddComponent<HoloBomba>();
        hb.Baslat(this, b.hiz, malzeme, renk);
    }

    // hologram bomba: atılan bombanın yankısı, 2 sn sonra patlıyor
    class HoloBomba : MonoBehaviour
    {
        Yanki sahip;
        Vector3 hiz;
        float dogum;
        bool patladi;
        Transform govde, dalga;
        Material govdeMalzeme, dalgaMalzeme;
        Light isik;
        Color renk;
        LineRenderer halka;
        ParticleSystem parca;

        public void Baslat(Yanki y, Vector3 v, Material m, Color c)
        {
            sahip = y; hiz = v; renk = c; dogum = Time.time;
            // yankının malzemesi belirme yüksekliğiyle kırpılıyor, bombanınki ayrı
            govdeMalzeme = new Material(m);
            govdeMalzeme.SetFloat("_Belirme", 1000f);
            govdeMalzeme.SetFloat("_TabanY", -1000f);
            govde = Parca(govdeMalzeme, 0.12f);
            dalgaMalzeme = new Material(govdeMalzeme);
            dalga = Parca(dalgaMalzeme, 0.5f);
            dalga.gameObject.SetActive(false);
            isik = gameObject.AddComponent<Light>();
            isik.type = LightType.Point;
            isik.color = c;
            isik.range = 10f;
            isik.intensity = 0f;
            isik.shadows = LightShadows.None;
            // havada görünsün diye kısa iz
            var iz = govde.gameObject.AddComponent<TrailRenderer>();
            iz.sharedMaterial = duzMalzeme;
            iz.time = 0.25f;
            iz.startWidth = 0.08f;
            iz.endWidth = 0f;
            iz.startColor = new Color(c.r, c.g, c.b, 0.8f);
            iz.endColor = new Color(c.r, c.g, c.b, 0f);
            iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            parca = y.Parcacik("Patlama", 0.3f, 0.8f, 4f, 10f, 0.05f, 0.14f, true);
            parca.transform.SetParent(transform, false);
        }

        void OnDestroy()
        {
            if (govdeMalzeme != null) Destroy(govdeMalzeme);
            if (dalgaMalzeme != null) Destroy(dalgaMalzeme);
        }

        Transform Parca(Material m, float boy)
        {
            var g = new GameObject("Parca");
            g.transform.SetParent(transform, false);
            g.transform.localScale = Vector3.one * boy;
            g.AddComponent<MeshFilter>().sharedMesh = kure;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!patladi)
            {
                hiz += Physics.gravity * dt;
                hiz *= 1f - 0.05f * dt;
                Vector3 adim = hiz * dt;
                if (adim.sqrMagnitude > 1e-8f && Physics.Raycast(transform.position, adim.normalized, out RaycastHit h, adim.magnitude + 0.06f,
                        GorusMaskesi, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Dusman>() == null)
                {
                    transform.position = h.point + h.normal * 0.06f;
                    hiz = Vector3.Reflect(hiz, h.normal) * 0.3f;
                }
                else transform.position += adim;
                if (Time.time - dogum > 2f) Patla();
                return;
            }
            float t = (Time.time - dogum - 2f) / 0.45f;
            float u = Mathf.Clamp01(t);
            dalga.localScale = Vector3.one * Mathf.Lerp(0.5f, 10f, u);
            dalgaMalzeme.SetFloat("_Alfa", 0.9f * (1f - u));
            // yerde 5 m'ye açılan şok halkası
            float r = Mathf.Lerp(0.3f, 5f, 1f - (1f - u) * (1f - u));
            for (int i = 0; i < halka.positionCount; i++)
            {
                float a = i / (float)halka.positionCount * Mathf.PI * 2f;
                halka.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0.06f, Mathf.Sin(a) * r));
            }
            halka.startColor = halka.endColor = new Color(renk.r, renk.g, renk.b, 0.9f * (1f - u));
            isik.intensity = Mathf.MoveTowards(isik.intensity, 0f, dt * 25f);
            if (t > 1.6f) Destroy(gameObject);
        }

        void Patla()
        {
            patladi = true;
            govde.gameObject.SetActive(false);
            dalga.gameObject.SetActive(true);
            isik.intensity = 6f;
            parca.transform.position = transform.position;
            parca.Emit(90);
            var hg = new GameObject("Halka");
            hg.transform.SetParent(transform, false);
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit zemin, 4f, GorusMaskesi, QueryTriggerInteraction.Ignore))
                hg.transform.position = zemin.point;
            halka = hg.AddComponent<LineRenderer>();
            halka.sharedMaterial = duzMalzeme;
            halka.useWorldSpace = false;
            halka.loop = true;
            halka.positionCount = 40;
            halka.startWidth = halka.endWidth = 0.14f;
            halka.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float carpan = sahip != null ? sahip.HasarCarpani() / YankiProtokolu.TemelHasar : 1f;
            int olen = 0;
            foreach (var d in Dusman.Hepsi.ToArray())
            {
                if (d == null || d.OlduMu || d.zararGormezMi) continue;
                if (Vector3.Distance(d.transform.position + Vector3.up * 0.8f, transform.position) > 5f) continue;
                // gerçek bomba sıradan zombiyi tek seferde öldürür; yankı bombası biraz daha zayıf
                d.EnemyHeal((d.bombaHasari > 0f ? d.bombaHasari * 0.5f : 170f) * carpan);
                ToplamIsabet++;
                YankiProtokolu.KosuIsabet++;
                if (sahip != null) sahip.Isabet++;
                if (d.OlduMu) olen++;
            }
            if (olen > 0 && sahip != null) sahip.Oldurdu(transform.position, olen, true);
            var k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal(k.bombaPatlamasi, transform.position, 0.45f, 0.72f, 0.8f, 5f, 80f);
        }
    }
}
