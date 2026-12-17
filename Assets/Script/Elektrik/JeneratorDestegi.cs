using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// jeneratörün dibinde ateş edince mermiler biraz daha sert vurur (16.11, kullanıcı: "jeneratörün yanında ateş edince bir tık fazla hasar,
// ufak efekt, süre ekleyebilirsin"): gövdeye 6 m yaklaşınca açılır, uzaklaşınca Zorluk.jeneratorDestekSuresi kadar sürüp söner.
// 21.11 (kullanıcı: "süreyi ayarla, çıkınca ne kadar süreceğini ayarla, silahın üstünde güçlendiğini gösteren efekt lazım"): ŞARJ modeli:
// dibinde dolumSuresi'nde dolar (hasar bonusu ilk kareden açık), uzaklaşınca jeneratorDestekSuresi'nde boşalır (ORTA 8 sn), çip çubuğu şarjı
// gösterir; eldeki silahın üstünde elektrik arkları / kıvılcım / mavi ışık (SilahGucEfekti) şarjla sıklaşır, uzaklaşınca seyrelip söner.
// Diğer görünür yanlar: mermi izi / namlu ışığı, zombide isabet kıvılcımı, jeneratörün çevresinde yerde ince halka.
// 23.11 (kullanıcı: "efektleri beğenmedim, bu atmosfere uygun olmalı"): neon mavi gitti. Renk sokak lambalarının sodyum sarısı (şebekenin rengi),
// silahta kısa devre çıtları + dökülen korlar (SilahGucEfekti), isabette kor saçılır, yerdeki halka aşınmış kesikli emniyet çizgisi, nabız atmaz;
// giriş sesi kontaktör klankı + trafo uğultusu. Çökmüş (canı sıfır) jeneratör destek vermez. GameManager.Start ekler
// 24.11 (kullanıcı: "jeneratörde silahlarımız güçlendiğinde daha efektif ve bu oyuna uygun bir sistem"): üç ek: (1) her jeneratörün tepesinde
// sodyum sarısı ÇALIŞMA LAMBASI (gölgeli spot): gece kısık yanar, oyuncu dibine girip şarj dolunca parlar (saha ışık adası olur), jeneratör
// hasarlıysa kırpışır, çökükse söner; (2) ŞOK: şebekeye bağlı mermi zombiye akım taşır, zombi bir an sendeler (dev / boss sadece görünür),
// gövdesi kor gibi kırpışır, vuruş yerinden ark atlar (ZombiSok); (3) hasar +%15 -> +%20 (Zorluk), girişte jeneratörün motoru devir alır
public class JeneratorDestegi : MonoBehaviour
{
    public static JeneratorDestegi Instance { get; private set; }
    // SilahTemel.IsabetIsle bununla çarpıyor
    public static float HasarCarpani => Instance != null && Instance.Aktif ? Zorluk.Simdiki.jeneratorDestek : 1f;
    public static bool Etkin => Instance != null && Instance.Aktif;
    public static readonly Color Renk = new Color(1f, 0.7f, 0.34f);
    const string RenkKodu = "#F2B45C";

    [Tooltip("Govde yuzeyine bu kadar (m, yatay) yakinken destek acik.")]
    public float yaricap = 6f;
    [Tooltip("21.11: dibine girince sarjin dolmasi (sn). Hasar bonusu ilk kareden acik; silah ustundeki arklar bu surede sarar.")]
    public float dolumSuresi = 1f;
    [Header("Calisma lambasi (24.11)")]
    [Tooltip("Gece kisik taban gucu ve sarj doluyken eklenen guc.")]
    public float lambaTaban = 3f, lambaDestek = 9f;
    [Header("Sok (24.11)")]
    [Tooltip("Sok olasiligi: taban + sarjla artan pay; kafada x1.5. Ayni zombiye en az bu kadar sn ara; sendeleme suresi.")]
    public float sokTaban = 0.3f, sokSarjPayi = 0.45f, sokAraligi = 1.4f, sokSuresi = 0.6f;
    // test: bu oturumda kaç şok
    public static int SokSayisi;

    GameManager gm;
    Transform oyuncu;
    GeceGunduzSistemi gun;
    float sarj, sure = 8f, sonTarama, sonKivilcim, acilis = -10f, sonTemizlik;
    bool icerde;
    SavunmaNoktasi yakin;
    SilahGucEfekti silahEfekti;
    // çalışma lambaları (jeneratör başına)
    class Lamba { public SavunmaNoktasi nokta; public Light isik; public Renderer cam; public MaterialPropertyBlock mpb; public float tohum; }
    readonly List<Lamba> lambalar = new List<Lamba>();
    Light sokIsigi;
    float sokIsikGucu;
    readonly Dictionary<Dusman, float> sokZamani = new Dictionary<Dusman, float>();
    static readonly int RenkId = Shader.PropertyToID("_BaseColor");

    public bool Aktif => sarj > 0f;
    public bool Icerde => icerde;
    public SavunmaNoktasi Yakin => yakin;
    // şarj (0-1): dibinde dolar, uzaklaşınca boşalır
    public float Sarj => sarj;
    // uzaklaşınca kalan süre (sn)
    public float Kalan => icerde ? sure : sarj * sure;

    // HUD çipi
    RectTransform cip, cizgi, dolgu;
    CanvasGroup grup;
    TextMeshProUGUI yazi;
    Image dolguResim, simge;
    float cipAlfa, cipGenislik = 330f;

    // yerdeki halkalar (jeneratör başına)
    LineRenderer[] halkalar;
    static Material halkaMat;

    // isabet kıvılcımı
    ParticleSystem kivilcim;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        gm = GetComponent<GameManager>() != null ? GetComponent<GameManager>() : GameManager.Instance;
        var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (fpc != null) oyuncu = fpc.transform;
        gun = FindObjectOfType<GeceGunduzSistemi>();
        CipKur();
        KivilcimKur();
        SokIsigiKur();
        silahEfekti = SilahGucEfekti.Kur();
    }

    void Update()
    {
        if (oyuncu == null || GameManager.isGamePaused) { CipGuncelle(); return; }
        sure = Mathf.Max(1f, Zorluk.Simdiki.jeneratorDestekSuresi);
        // silah efekti önce bağlansın ki ilk dolumdaki patlama eldeki silahı bulsun
        if (silahEfekti != null) silahEfekti.Guncelle(SilahTemel.Eldeki, sarj, icerde);
        if (Time.time >= sonTarama)
        {
            sonTarama = Time.time + 0.1f;
            Tara();
        }
        float dt = Time.deltaTime;
        sarj = icerde ? Mathf.Min(1f, sarj + dt / Mathf.Max(0.05f, dolumSuresi)) : Mathf.Max(0f, sarj - dt / sure);
        if (!icerde && sarj <= 0f) yakin = null;
        HalkalariGuncelle();
        LambalariGuncelle();
        sokIsikGucu *= Mathf.Exp(-dt / 0.08f);
        if (sokIsigi != null) { sokIsigi.intensity = sokIsikGucu; sokIsigi.enabled = sokIsikGucu > 0.03f; }
        if (Time.time - sonTemizlik > 5f) { sonTemizlik = Time.time; SokListesiniTemizle(); }
        CipGuncelle();
    }

    void Tara()
    {
        if (halkalar == null && SavunmaNoktasi.Hepsi.Count > 0) { HalkalariKur(); LambalariKur(); }
        SavunmaNoktasi en = null;
        float enUzak = float.MaxValue;
        Vector3 p = oyuncu.position;
        foreach (var sn in SavunmaNoktasi.Hepsi)
        {
            // çökmüş jeneratör aramaya girmez: iki jeneratör yan yanayken çökük olan daha yakınsa sağlamın desteği de kesiliyordu
            if (sn == null || !sn.isActiveAndEnabled || sn.KendiCan <= 0.05f) continue;
            Vector3 y = sn.YuzeyNoktasi(p + Vector3.up * 0.9f);
            float d = new Vector2(y.x - p.x, y.z - p.z).magnitude;
            if (d < enUzak) { enUzak = d; en = sn; }
        }
        bool simdi = en != null && enUzak <= yaricap && !GirisSahnesi.Oynuyor && !ZaferSahnesi.Aktif;
        if (simdi) yakin = en;
        if (simdi && !icerde && sarj <= 0f) Acildi(en);
        icerde = simdi;
    }

    // ilk giriş: kontaktör klankı + uğultu, silahta art arda üç çıt, çip belirir, ilk oyunlarda alt şeritte açıklama
    void Acildi(SavunmaNoktasi sn)
    {
        acilis = Time.time;
        var k = SesKutuphanesi.Al();
        if (k != null)
        {
            SesCalar.Onemli(k.jeneratorDestek, 0.55f);
            if (sn != null) SesCalar.Cal(k.elektrikCarpmasi, sn.GovdeSiniri.center, 0.35f, 1.05f, 1.2f, 2f, 25f);
        }
        if (silahEfekti != null) silahEfekti.Patla();
        // jeneratör de tepki verir: motor devir alır, tepesi çakar
        if (sn != null) sn.DestekVerdi();
        int yuzde = Mathf.RoundToInt((Zorluk.Simdiki.jeneratorDestek - 1f) * 100f);
        GeriBildirimHUD.IpucuGoster("JeneratorDestek", "", Dil.F("JENERATÖRÜN DİBİNDE MERMİLERİN %{0} DAHA SERT VURUYOR, AKIM ZOMBİYİ SENDELETİR  ·  uzaklaşınca {1} sn daha sürer", yuzde, Mathf.RoundToInt(sure)), 3, 5f);
    }

    // ---------------------------------------------------------------- çalışma lambası (24.11)
    void LambalariKur()
    {
        var g = SavunmaGorselleri.Al();
        foreach (var sn in SavunmaNoktasi.Hepsi)
        {
            if (sn == null) continue;
            Bounds b = sn.GovdeSiniri;
            var kok = new GameObject("CalismaLambasi_" + sn.name).transform;
            kok.SetParent(transform, false);
            // direk gövdenin bir köşesinde (döner lamba ortada), 1.5 m boy, başı sahaya dönük
            kok.position = new Vector3(b.max.x - 0.22f, b.max.y, b.min.z + 0.22f);
            const float boy = 1.5f;
            Parca(PrimitiveType.Cylinder, kok, new Vector3(0f, boy * 0.5f, 0f), new Vector3(0.028f, boy * 0.5f, 0.028f), g != null ? g.lambaGovdeMalzemesi : null);
            Parca(PrimitiveType.Cube, kok, new Vector3(0f, boy + 0.04f, 0.07f), new Vector3(0.26f, 0.09f, 0.17f), g != null ? g.lambaGovdeMalzemesi : null);
            var cam = Parca(PrimitiveType.Cube, kok, new Vector3(0f, boy - 0.015f, 0.07f), new Vector3(0.21f, 0.02f, 0.13f), g != null ? g.lambaCamMalzemesi : null);
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(kok, false);
            l.transform.localPosition = new Vector3(0f, boy - 0.06f, 0.07f);
            l.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            l.type = LightType.Spot;
            l.spotAngle = 118f;
            l.innerSpotAngle = 55f;
            l.range = 10f;
            l.color = Renk;
            l.intensity = 0f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.7f;
            l.renderMode = LightRenderMode.ForcePixel;
            lambalar.Add(new Lamba { nokta = sn, isik = l, cam = cam, mpb = new MaterialPropertyBlock(), tohum = Random.value * 10f });
        }
    }

    static Renderer Parca(PrimitiveType tur, Transform ebeveyn, Vector3 konum, Vector3 olcek, Material m)
    {
        var g = GameObject.CreatePrimitive(tur);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = konum;
        g.transform.localScale = olcek;
        var r = g.GetComponent<Renderer>();
        if (m != null) r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    void LambalariGuncelle()
    {
        if (lambalar.Count == 0) return;
        float gece = gun != null ? gun.GeceAgirligi : 1f;
        foreach (var la in lambalar)
        {
            if (la.isik == null || la.nokta == null) continue;
            float can = la.nokta.KendiCan;
            bool cokuk = can <= 0.05f;
            bool bu = Aktif && la.nokta == yakin;
            float taban = lambaTaban * Mathf.Lerp(0.25f, 1f, gece);
            float destek = bu ? lambaDestek * sarj : 0f;
            float titreme = 0.93f + 0.07f * Mathf.PerlinNoise(Time.time * 9f, la.tohum);
            // voltaj düşükse kırpışır, vuruşta kısa çöker
            if (can < 0.4f && Mathf.PerlinNoise(Time.time * 4f, la.tohum + 5f) > 0.68f) titreme *= 0.3f;
            if (Time.time - la.nokta.SonVurus < 0.4f) titreme *= 0.45f;
            float guc = cokuk ? 0f : (taban + destek) * titreme;
            la.isik.intensity = guc;
            la.isik.enabled = guc > 0.02f;
            if (la.cam != null)
            {
                la.mpb.SetColor(RenkId, Renk * (cokuk ? 0.05f : (0.9f + 0.25f * destek) * titreme));
                la.cam.SetPropertyBlock(la.mpb);
            }
        }
    }

    // test: jeneratörün çalışma lambası
    public Light LambaIsigi(SavunmaNoktasi sn)
    {
        foreach (var la in lambalar) if (la.nokta == sn) return la.isik;
        return null;
    }

    // ---------------------------------------------------------------- şok (24.11)
    void SokIsigiKur()
    {
        sokIsigi = new GameObject("SokIsigi").AddComponent<Light>();
        sokIsigi.transform.SetParent(transform, false);
        sokIsigi.type = LightType.Point;
        sokIsigi.range = 2.6f;
        sokIsigi.color = new Color(0.95f, 0.92f, 0.8f);
        sokIsigi.shadows = LightShadows.None;
        sokIsigi.intensity = 0f;
        sokIsigi.enabled = false;
    }

    void Sok(Dusman d, Vector3 nokta, bool kafa)
    {
        if (d == null || d.OlduMu || d.Donuk) return;
        if (sokZamani.TryGetValue(d, out float son) && Time.time - son < sokAraligi) return;
        float sans = Mathf.Min(0.95f, (sokTaban + sokSarjPayi * sarj) * (kafa ? 1.5f : 1f));
        if (Random.value > sans) return;
        sokZamani[d] = Time.time;
        // dev / boss sendelemez, akım yalnız görünür
        bool iri = d.bombaHasari > 0f;
        if (!iri)
        {
            d.Sendele(sokSuresi, 0.2f);
            if (d.Tepki != null) d.Tepki.Dondur(0.12f, false);
        }
        ZombiSok.Vur(d, nokta, iri ? 0.6f : 1f);
        Kivilcim(nokta, Vector3.up, 10);
        if (sokIsigi != null) { sokIsigi.transform.position = nokta + Vector3.up * 0.15f; sokIsikGucu = 3f; }
        var k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal(k.elektrikCarpmasi, nokta, 0.45f, 0.85f, 1.05f, 2f, 28f);
        SokSayisi++;
    }

    void SokListesiniTemizle()
    {
        var olu = new List<Dusman>();
        foreach (var kv in sokZamani) if (kv.Key == null || kv.Key.OlduMu || Time.time - kv.Value > 30f) olu.Add(kv.Key);
        foreach (var d in olu) sokZamani.Remove(d);
    }

    // ---------------------------------------------------------------- isabet efekti
    void KivilcimKur()
    {
        var mat = SilahGucEfekti.KorMalzemesi();
        if (mat == null) return;
        var go = new GameObject("DestekKivilcimi");
        go.transform.SetParent(transform, false);
        kivilcim = go.AddComponent<ParticleSystem>();
        kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = kivilcim.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.duration = 1f;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
        ana.startColor = Color.white;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 200;
        ana.gravityModifier = 1f;
        // beyaz sıcak çıkar, turuncuya döner, kızarıp söner
        var rk = kivilcim.colorOverLifetime;
        rk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 0.25f), new GradientColorKey(new Color(0.75f, 0.16f, 0.04f), 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
        rk.color = gr;
        var em = kivilcim.emission;
        em.enabled = false;
        var sh = kivilcim.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 35f;
        sh.radius = 0.04f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.04f;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // SilahTemel: destek açıkken zombiye gelen her mermi (kor + cızırtı); ölmediyse / bağışık değilse şok şansı (24.11)
    public static void Isabet(Dusman d, Vector3 nokta, Vector3 yon, bool kafa, bool olduVeyaBagisik)
    {
        var o = Instance;
        if (o == null || !o.Aktif) return;
        o.Kivilcim(nokta, -yon, 6);
        if (Time.time - o.sonKivilcim > 0.22f)
        {
            o.sonKivilcim = Time.time;
            var k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal(k.elektrikCarpmasi, nokta, 0.18f, 1.25f, 1.5f, 2f, 20f);
        }
        if (d != null && !olduVeyaBagisik) o.Sok(d, nokta, kafa);
    }

    public static void Isabet(Vector3 nokta, Vector3 yon) => Isabet(null, nokta, yon, false, true);

    void Kivilcim(Vector3 nokta, Vector3 yon, int adet)
    {
        if (kivilcim == null) return;
        kivilcim.transform.SetPositionAndRotation(nokta, Quaternion.LookRotation(yon + Random.insideUnitSphere * 0.3f));
        kivilcim.Emit(adet);
    }

    // ---------------------------------------------------------------- yerdeki halka
    void HalkalariKur()
    {
        halkalar = new LineRenderer[SavunmaNoktasi.Hepsi.Count];
        if (halkaMat == null)
        {
            // yere boyanmış kesikli emniyet çizgisi: 0.6 m dolu, 0.6 m boş
            var doku = new Texture2D(4, 1, TextureFormat.RGBA32, false) { name = "DestekHalkasi", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            doku.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 0), new Color32(255, 255, 255, 0) });
            doku.Apply(false, true);
            halkaMat = new Material(Shader.Find("Sprites/Default")) { name = "DestekHalkasi", mainTexture = doku };
            halkaMat.mainTextureScale = new Vector2(1f / 1.2f, 1f);
        }
        for (int i = 0; i < halkalar.Length; i++)
        {
            var sn = SavunmaNoktasi.Hepsi[i];
            if (sn == null) continue;
            Bounds b = sn.GovdeSiniri;
            var go = new GameObject("DestekHalkasi_" + sn.name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = halkaMat;
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.textureMode = LineTextureMode.Tile;
            lr.widthMultiplier = 0.07f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            // gövde sınırının yaricap kadar dışından dolanan yuvarlatılmış dikdörtgen
            const int kose = 10;
            lr.positionCount = kose * 4;
            float y = ZeminY(b) + 0.03f;
            Vector2[] merkezler = { new Vector2(b.max.x, b.max.z), new Vector2(b.min.x, b.max.z), new Vector2(b.min.x, b.min.z), new Vector2(b.max.x, b.min.z) };
            int n = 0;
            for (int k = 0; k < 4; k++)
                for (int j = 0; j < kose; j++)
                {
                    float a = (k * 90f + j * 90f / (kose - 1)) * Mathf.Deg2Rad;
                    lr.SetPosition(n++, new Vector3(merkezler[k].x + Mathf.Cos(a) * yaricap, y, merkezler[k].y + Mathf.Sin(a) * yaricap));
                }
            halkalar[i] = lr;
        }
    }

    static float ZeminY(Bounds b)
    {
        float en = b.min.y;
        foreach (var h in Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 0.6f, b.center.z), Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (h.collider.GetComponentInParent<SavunmaNoktasi>() == null && h.point.y <= b.min.y + 0.3f) { en = h.point.y; break; }
        return en;
    }

    void HalkalariGuncelle()
    {
        if (halkalar == null) return;
        for (int i = 0; i < halkalar.Length; i++)
        {
            var lr = halkalar[i];
            if (lr == null) continue;
            var sn = i < SavunmaNoktasi.Hepsi.Count ? SavunmaNoktasi.Hepsi[i] : null;
            bool bu = Aktif && sn == yakin;
            float cokuk = sn != null && sn.KendiCan <= 0.05f ? 0f : 1f;
            // nabız atan neon değil: içindeyken biraz belirginleşen, lamba gibi hafif kırpışan boya
            float a = bu ? (0.3f + 0.06f * Mathf.PerlinNoise(Time.time * 9f, i * 3.1f)) * Mathf.Lerp(0.5f, 1f, sarj) : 0.1f;
            lr.startColor = lr.endColor = new Color(Renk.r, Renk.g, Renk.b, a * cokuk);
        }
    }

    // ---------------------------------------------------------------- HUD çipi
    void CipKur()
    {
        var hud = GameObject.Find("GeriBildirimDuyuru");
        if (hud == null) return;
        TMP_FontAsset font = gm != null && gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        cip = Rt("JeneratorDestegi", hud.transform);
        cip.anchorMin = cip.anchorMax = new Vector2(0.5f, 0f);
        cip.pivot = new Vector2(0.5f, 0f);
        cip.anchoredPosition = new Vector2(0f, 186f);
        cip.sizeDelta = new Vector2(330f, 34f);
        grup = cip.gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;
        var z = cip.gameObject.AddComponent<Image>();
        z.color = new Color(0.05f, 0.045f, 0.035f, 0.66f);
        z.raycastTarget = false;

        var srt = Rt("Simge", cip);
        srt.anchorMin = new Vector2(0f, 0.5f); srt.anchorMax = new Vector2(0f, 0.5f); srt.pivot = new Vector2(0f, 0.5f);
        srt.anchoredPosition = new Vector2(10f, 1f);
        srt.sizeDelta = new Vector2(8f, 18f);
        simge = srt.gameObject.AddComponent<Image>();
        simge.color = Renk;
        simge.raycastTarget = false;

        var yrt = Rt("Yazi", cip);
        yrt.anchorMin = Vector2.zero; yrt.anchorMax = Vector2.one;
        yrt.offsetMin = new Vector2(26f, 5f); yrt.offsetMax = new Vector2(-10f, -1f);
        yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) yazi.font = font;
        yazi.fontSize = 15f;
        yazi.characterSpacing = 4f;
        yazi.alignment = TextAlignmentOptions.MidlineLeft;
        yazi.enableWordWrapping = false;
        yazi.raycastTarget = false;
        yazi.color = new Color(0.918f, 0.941f, 0.961f);
        yazi.outlineWidth = 0.15f;
        yazi.outlineColor = new Color32(0, 0, 0, 180);

        cizgi = Rt("Cizgi", cip);
        cizgi.anchorMin = new Vector2(0f, 0f); cizgi.anchorMax = new Vector2(1f, 0f); cizgi.pivot = new Vector2(0.5f, 0f);
        cizgi.offsetMin = new Vector2(8f, 2f); cizgi.offsetMax = new Vector2(-8f, 4.5f);
        var cz = cizgi.gameObject.AddComponent<Image>();
        cz.color = new Color(1f, 1f, 1f, 0.12f);
        cz.raycastTarget = false;
        dolgu = Rt("Dolgu", cizgi);
        dolgu.anchorMin = Vector2.zero; dolgu.anchorMax = new Vector2(1f, 1f); dolgu.pivot = new Vector2(0f, 0.5f);
        dolgu.offsetMin = dolgu.offsetMax = Vector2.zero;
        dolguResim = dolgu.gameObject.AddComponent<Image>();
        dolguResim.color = Renk;
        dolguResim.raycastTarget = false;
    }

    static RectTransform Rt(string ad, Transform ust)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        return rt;
    }

    string cipMetin;
    bool cipIcerde;
    int cipAnahtar, cipYuzde;
    Dil.Kod cipDil;

    void CipGuncelle()
    {
        if (grup == null) return;
        bool goster = Aktif && !GameManager.isGamePaused && !GirisSahnisi() && !ZaferSahnesi.Aktif;
        cipAlfa = Mathf.MoveTowards(cipAlfa, goster ? 1f : 0f, Time.unscaledDeltaTime * (goster ? 5f : 2.5f));
        grup.alpha = cipAlfa;
        // uzun ipucu iki-üç satıra kayınca çip onun üstüne kaçar; görünmezken yerine anında oturur
        float hedefY = Mathf.Max(186f, GeriBildirimHUD.IpucuUstKenar + 10f);
        float y = cipAlfa <= 0f ? hedefY : Mathf.MoveTowards(cip.anchoredPosition.y, hedefY, Time.unscaledDeltaTime * 330f);
        if (!Mathf.Approximately(y, cip.anchoredPosition.y)) cip.anchoredPosition = new Vector2(0f, y);
        if (cipAlfa <= 0f) { cipGenislik = 330f; if (!string.IsNullOrEmpty(yazi.text)) yazi.text = ""; return; }
        int yuzde = Mathf.RoundToInt((Zorluk.Simdiki.jeneratorDestek - 1f) * 100f);
        // 17.12: yazı her karede kuruluyordu; girdiler aynıysa kurulmaz (süre 0.05 sn dilimi: sınırları 0.1'e yuvarlamanın x.x5 sınırlarıyla çakışır)
        int anahtar = icerde ? (sarj < 0.999f ? 1 : 0) : Mathf.FloorToInt(Kalan * 20f);
        if (cipMetin == null || icerde != cipIcerde || anahtar != cipAnahtar || yuzde != cipYuzde || Dil.Aktif != cipDil)
        {
            cipIcerde = icerde; cipAnahtar = anahtar; cipYuzde = yuzde; cipDil = Dil.Aktif;
            cipMetin = icerde
                ? Dil.F("JENERATÖR DESTEĞİ  <color={0}>+%{1} HASAR · ŞOK</color>", RenkKodu, yuzde) + (sarj < 0.999f ? "  <color=#8E9BA9>" + Dil.T("şarj") + "</color>" : "")
                : Dil.F("JENERATÖR DESTEĞİ  <color={0}>+%{1} · ŞOK</color>  <color=#8E9BA9>{2:0.0} sn</color>", RenkKodu, yuzde, Kalan);
        }
        string m = cipMetin;
        if (yazi.text != m)
        {
            yazi.text = m;
            // yazı 330'luk levhadan taşıyordu (İngilizcede 150 px): levha yazıya göre genişler, sayı oynadıkça titremesin diye yalnız büyür
            cipGenislik = Mathf.Max(cipGenislik, Mathf.Min(760f, yazi.GetPreferredValues(m).x + 40f));
            if (!Mathf.Approximately(cip.sizeDelta.x, cipGenislik)) cip.sizeDelta = new Vector2(cipGenislik, 34f);
        }
        // çubuk şarjı gösterir: dibinde dolar, uzaklaşınca boşalır
        dolgu.anchorMax = new Vector2(Mathf.Max(0.001f, sarj), 1f);
        // açılışta çip bir an büyür, simge nabız atar
        float pop = Mathf.Clamp01(1f - (Time.time - acilis) / 0.35f);
        cip.localScale = Vector3.one * (1f + 0.08f * pop);
        simge.color = Color.Lerp(Renk * 0.7f, Renk, Mathf.PerlinNoise(Time.time * 11f, 0.2f));
    }

    static bool GirisSahnisi() => GirisSahnesi.Oynuyor;
}
