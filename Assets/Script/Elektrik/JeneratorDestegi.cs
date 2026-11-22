using TMPro;
using UnityEngine;
using UnityEngine.UI;

// jeneratörün dibinde ateş edince mermiler biraz daha sert vurur (16.11, kullanıcı: "jeneratörün yanında ateş edince bir tık fazla hasar,
// ufak efekt, süre ekleyebilirsin"): gövdeye 6 m yaklaşınca açılır, uzaklaşınca Zorluk.jeneratorDestekSuresi kadar sürüp söner.
// 21.11 (kullanıcı: "süreyi ayarla, çıkınca ne kadar süreceğini ayarla, silahın üstünde güçlendiğini gösteren efekt lazım"): ŞARJ modeli:
// dibinde dolumSuresi'nde dolar (hasar bonusu ilk kareden açık), uzaklaşınca jeneratorDestekSuresi'nde boşalır (ORTA 8 sn), çip çubuğu şarjı
// gösterir; eldeki silahın üstünde elektrik arkları / kıvılcım / mavi ışık (SilahGucEfekti) şarjla sıklaşır, uzaklaşınca seyrelip söner.
// Diğer görünür yanlar: mermi izi / namlu ışığı mavi-beyaz, zombide isabet kıvılcımı, jeneratörün çevresinde yerde ince halka.
// Çökmüş (canı sıfır) jeneratör destek vermez. GameManager.Start ekler
public class JeneratorDestegi : MonoBehaviour
{
    public static JeneratorDestegi Instance { get; private set; }
    // SilahTemel.IsabetIsle bununla çarpıyor
    public static float HasarCarpani => Instance != null && Instance.Aktif ? Zorluk.Simdiki.jeneratorDestek : 1f;
    public static bool Etkin => Instance != null && Instance.Aktif;
    public static readonly Color Renk = new Color(0.45f, 0.82f, 1f);

    [Tooltip("Govde yuzeyine bu kadar (m, yatay) yakinken destek acik.")]
    public float yaricap = 6f;
    [Tooltip("21.11: dibine girince sarjin dolmasi (sn). Hasar bonusu ilk kareden acik; silah ustundeki arklar bu surede sarar.")]
    public float dolumSuresi = 1f;

    GameManager gm;
    Transform oyuncu;
    float sarj, sure = 8f, sonTarama, sonKivilcim, acilis = -10f;
    bool icerde;
    SavunmaNoktasi yakin;
    SilahGucEfekti silahEfekti;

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
    float cipAlfa;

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
        CipKur();
        KivilcimKur();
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
        CipGuncelle();
    }

    void Tara()
    {
        if (halkalar == null && SavunmaNoktasi.Hepsi.Count > 0) HalkalariKur();
        SavunmaNoktasi en = null;
        float enUzak = float.MaxValue;
        Vector3 p = oyuncu.position;
        foreach (var sn in SavunmaNoktasi.Hepsi)
        {
            if (sn == null || !sn.isActiveAndEnabled) continue;
            Vector3 y = sn.YuzeyNoktasi(p + Vector3.up * 0.9f);
            float d = new Vector2(y.x - p.x, y.z - p.z).magnitude;
            if (d < enUzak) { enUzak = d; en = sn; }
        }
        bool simdi = en != null && enUzak <= yaricap && en.KendiCan > 0.05f && !GirisSahnesi.Oynuyor && !ZaferSahnesi.Aktif;
        if (simdi) yakin = en;
        if (simdi && !icerde && sarj <= 0f) Acildi(en);
        icerde = simdi;
    }

    // ilk giriş: dolum sesi, silah üstünde arklar bir anda sarar, çip belirir, ilk oyunlarda alt şeritte açıklama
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
        int yuzde = Mathf.RoundToInt((Zorluk.Simdiki.jeneratorDestek - 1f) * 100f);
        GeriBildirimHUD.IpucuGoster("JeneratorDestek", "", "JENERATÖRÜN DİBİNDE MERMİLERİN %" + yuzde + " DAHA SERT VURUYOR  ·  uzaklaşınca " + Mathf.RoundToInt(sure) + " sn daha sürer", 3, 5f);
    }

    // ---------------------------------------------------------------- isabet efekti
    void KivilcimKur()
    {
        var mat = Resources.Load<Material>("Efektler/Malzeme/MetalSparks_Ek");
        if (mat == null) return;
        var go = new GameObject("DestekKivilcimi");
        go.transform.SetParent(transform, false);
        kivilcim = go.AddComponent<ParticleSystem>();
        kivilcim.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = kivilcim.main;
        ana.loop = false;
        ana.playOnAwake = false;
        ana.duration = 1f;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
        ana.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(Renk, Color.white, 0.5f), Renk);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 200;
        ana.gravityModifier = 0.4f;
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

    // SilahTemel: destek açıkken zombiye gelen her mermi
    public static void Isabet(Vector3 nokta, Vector3 yon)
    {
        var o = Instance;
        if (o == null || !o.Aktif) return;
        if (o.kivilcim != null)
        {
            o.kivilcim.transform.SetPositionAndRotation(nokta, Quaternion.LookRotation(-yon + Random.insideUnitSphere * 0.3f));
            o.kivilcim.Emit(6);
        }
        if (Time.time - o.sonKivilcim > 0.22f)
        {
            o.sonKivilcim = Time.time;
            var k = SesKutuphanesi.Al();
            if (k != null) SesCalar.Cal(k.elektrikCarpmasi, nokta, 0.18f, 1.25f, 1.5f, 2f, 20f);
        }
    }

    // ---------------------------------------------------------------- yerdeki halka
    void HalkalariKur()
    {
        halkalar = new LineRenderer[SavunmaNoktasi.Hepsi.Count];
        if (halkaMat == null) halkaMat = new Material(Shader.Find("Sprites/Default")) { name = "DestekHalkasi" };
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
            lr.widthMultiplier = 0.06f;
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
            float a = bu ? (0.35f + 0.25f * Mathf.Abs(Mathf.Sin(Time.time * 4f))) * Mathf.Lerp(0.5f, 1f, sarj) : 0.09f;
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
        z.color = new Color(0.02f, 0.06f, 0.1f, 0.62f);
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

    void CipGuncelle()
    {
        if (grup == null) return;
        bool goster = Aktif && !GameManager.isGamePaused && !GirisSahnisi() && !ZaferSahnesi.Aktif;
        cipAlfa = Mathf.MoveTowards(cipAlfa, goster ? 1f : 0f, Time.unscaledDeltaTime * (goster ? 5f : 2.5f));
        grup.alpha = cipAlfa;
        if (cipAlfa <= 0f) return;
        int yuzde = Mathf.RoundToInt((Zorluk.Simdiki.jeneratorDestek - 1f) * 100f);
        string m = icerde
            ? "JENERATÖR DESTEĞİ  <color=#73D1FF>+%" + yuzde + " HASAR</color>" + (sarj < 0.999f ? "  <color=#8E9BA9>şarj</color>" : "")
            : "JENERATÖR DESTEĞİ  <color=#73D1FF>+%" + yuzde + "</color>  <color=#8E9BA9>" + Kalan.ToString("0.0") + " sn</color>";
        if (yazi.text != m) yazi.text = m;
        // çubuk şarjı gösterir: dibinde dolar, uzaklaşınca boşalır
        dolgu.anchorMax = new Vector2(Mathf.Max(0.001f, sarj), 1f);
        // açılışta çip bir an büyür, simge nabız atar
        float pop = Mathf.Clamp01(1f - (Time.time - acilis) / 0.35f);
        cip.localScale = Vector3.one * (1f + 0.08f * pop);
        simge.color = Color.Lerp(Renk, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 7f));
    }

    static bool GirisSahnisi() => GirisSahnesi.Oynuyor;
}
