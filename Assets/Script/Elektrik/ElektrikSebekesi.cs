using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// jeneratörün beslediği şebeke: sahnedeki lambalar / projektörler / trafo ledleri jeneratöre bağlı. savunma çubuğu düştükçe
// uzaktan yakına sırayla sönerler (projektörler en son), her vuruşta voltaj düşer gibi titrerler, onarılınca sırayla geri gelirler.
// jeneratörden direklere kablolar çekilir (hangi lambanın bağlı olduğu görünsün). GameManager.Start kuruyor, sahneye dokunmuyor
public class ElektrikSebekesi : MonoBehaviour
{
    public static ElektrikSebekesi Aktif { get; private set; }

    class Tuketici
    {
        public SokakLambasi lamba;
        public Vector3 nokta;
        public int jen;            // beslendiği jeneratör (en yakın)
        public float oncelik;      // büyük = önce söner
        public bool acik = true;   // şebekeden güç alıyor mu
        public float durum = 1f;   // uygulanan çarpan (0-1), geçişlerde titrer
        public float gecisBas = -10f;
        public bool patlar, patladi;
        public float tohum;
        public List<LineRenderer> kablolar = new List<LineRenderer>();
    }

    [Tooltip("Lambalar bu uzakliktan (m) yakindaysa jeneratorden kablo cekilir; daha uzaktakiler yine sebekede ama kablosuz (yer alti).")]
    public float kabloMenzili = 70f;
    public float kabloEnUzun = 36f;
    public bool kablolar = true;

    readonly List<Tuketici> tuketiciler = new List<Tuketici>();
    readonly List<Vector3> jeneratorler = new List<Vector3>();
    // her jeneratörün kendi tüketicileri var: hangisi hasar aldıysa onun lambaları söner (SavunmaNoktasi.KendiCan)
    readonly List<SavunmaNoktasi> noktalar = new List<SavunmaNoktasi>();
    GameManager gm;
    int acikSayisi, hedefSayi;
    float sonDegisim, sonIpucu = -100f;
    float dusus;              // vuruşta voltaj düşmesi (0-1)
    bool ipucuVerildi;
    Transform kabloKoku;
    Material kabloMat;
    static AudioClip pop, kesinti, donus;
    static bool seslerArandi;

    // trafo ledleri (Şehir): yeşil güçle söner, kırmızı azalınca yanıp söner
    class Led { public Renderer r; public int jen; public int yesil = -1, kirmizi = -1; public Color yesilRenk, kirmiziRenk; public MaterialPropertyBlock mpb = new MaterialPropertyBlock(); }
    readonly List<Led> ledler = new List<Led>();
    static readonly int EmisyonId = Shader.PropertyToID("_EmissionColor");

    // HUD: savunma çubuğunun altında "ŞEBEKE 14 / 22"
    TextMeshProUGUI hudYazi;
    float hudVurgu;
    int hudSon = -1;
    bool hudIng;

    public int AcikSayisi => acikSayisi;
    public int Toplam => tuketiciler.Count;
    public float Guc => gm != null ? Mathf.Clamp01(gm.AttackHeal) : 1f;

    public static void Kur(GameManager gm)
    {
        if (Aktif != null || gm == null) return;
        var go = new GameObject("ElektrikSebekesi");
        var s = go.AddComponent<ElektrikSebekesi>();
        s.gm = gm;
        s.Topla();
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; if (kabloMat != null) Destroy(kabloMat); }

    void Topla()
    {
        // bütün lambalar IŞIK hattının jeneratörüne bağlı (14.11: A ışık, B ikmal)
        SavunmaNoktasi.GorevleriDagit();
        foreach (var sn in SavunmaNoktasi.Hepsi)
        {
            if (sn == null) continue;
            Bounds b = sn.GovdeSiniri;
            jeneratorler.Add(new Vector3(b.center.x, b.max.y, b.center.z));
            noktalar.Add(sn);
            LedBul(sn, noktalar.Count - 1);
        }
        if (jeneratorler.Count == 0 && gm.EnemyAttackPoint != null)
            foreach (var ap in gm.EnemyAttackPoint) if (ap != null) { jeneratorler.Add(ap.transform.position + Vector3.up * 2f); noktalar.Add(null); }

        foreach (var l in FindObjectsOfType<SokakLambasi>())
        {
            if (l == null || !l.isActiveAndEnabled) continue;
            bool isikVar = l.isiklar != null && System.Array.Exists(l.isiklar, x => x != null);
            bool parlayanVar = l.parlayanlar != null && l.parlayanlar.Length > 0 && l.parlamaGucu > 0f;
            if (!isikVar && !parlayanVar) continue;
            var t = new Tuketici { lamba = l, nokta = l.AmpulNoktasi, tohum = Random.value * 100f };
            float uzak = EnYakinJenerator(t.nokta, out t.jen);
            // ışık hattı hangi jeneratörse bütün lambalar onun (kablolar yine en yakından çekilir)
            var isik = SavunmaNoktasi.Gorevli(SavunmaNoktasi.Gorev.Isik);
            int isikIndeksi = isik != null ? noktalar.IndexOf(isik) : -1;
            if (isikIndeksi >= 0) t.jen = isikIndeksi;
            // uzaktakiler önce; projektör / jeneratöre bağlı ışık en son; bozuk (titrek) lamba erken; araç farı / tepe lambası kendi payıyla
            t.oncelik = uzak + (l.Projektor ? -1000f : 0f) + (l.titrek ? 18f : 0f) + l.sebekeOnceligi + Random.Range(-2f, 2f);
            t.patlar = Random.value < 0.3f;
            tuketiciler.Add(t);
        }
        tuketiciler.Sort((a, b) => b.oncelik.CompareTo(a.oncelik));
        acikSayisi = hedefSayi = tuketiciler.Count;
        if (kablolar) KablolariKur();
        HudKur();

    }

    float EnYakinJenerator(Vector3 p) => EnYakinJenerator(p, out _);

    float EnYakinJenerator(Vector3 p, out int indeks)
    {
        float en = float.MaxValue;
        indeks = 0;
        for (int i = 0; i < jeneratorler.Count; i++)
        {
            float d = Vector3.Distance(p, jeneratorler[i]);
            if (d < en) { en = d; indeks = i; }
        }
        return en == float.MaxValue ? 0f : en;
    }

    // jeneratörün kendi gücü: hasarı yoksa 1 (SavunmaNoktasi yoksa ortak çubuk)
    float JeneratorGucu(int j)
    {
        var sn = j >= 0 && j < noktalar.Count ? noktalar[j] : null;
        return sn != null ? sn.KendiCan : Guc;
    }

    int Hedef(int j, out int acik, out int toplam)
    {
        acik = 0; toplam = 0;
        foreach (var t in tuketiciler) if (t.jen == j) { toplam++; if (t.acik) acik++; }
        // karartma dalgası: jeneratör sağlam olsa da şebeke çökük
        if (karartma) return 0;
        // kâbusta eğri dik: yarı hasarda lambaların üçte biri (Zorluk.sebekeEgrisi)
        float g = Mathf.Pow(Mathf.Clamp01(JeneratorGucu(j)), Mathf.Max(0.2f, Zorluk.Simdiki.sebekeEgrisi));
        return g <= 0.001f ? 0 : Mathf.Min(toplam, Mathf.CeilToInt(toplam * g - 0.001f));
    }

    // KARARTMA dalgası (Şehir 3. dalga): bütün lambalar tek tek söner, dalga bitince jeneratör canına göre geri gelir
    bool karartma;
    public bool KarartmaVar => karartma;
    public void Karartma(bool ac)
    {
        if (karartma == ac) return;
        karartma = ac;
        hudSon = -1;
        sonDegisim = -10f;
        // yağmurlu haritada karartmada şimşekler sıklaşır
        if (YagmurluHava.Aktif != null) YagmurluHava.Aktif.SikSimsek(ac);
    }

    // test: jeneratörün kaç lambası yanıyor / kaç lambası var
    public string JeneratorDurumu(int j)
    {
        int h = Hedef(j, out int acik, out int toplam);
        return acik + "/" + toplam + " (hedef " + h + ")";
    }

    void LedBul(SavunmaNoktasi sn, int jen)
    {
        foreach (var r in sn.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            var led = new Led { r = r, jen = jen };
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (mats[i].name.StartsWith("Trafo_LedYesil")) { led.yesil = i; led.yesilRenk = mats[i].HasProperty(EmisyonId) ? mats[i].GetColor(EmisyonId) : Color.green * 2f; }
                if (mats[i].name.StartsWith("Trafo_LedKirmizi")) { led.kirmizi = i; led.kirmiziRenk = mats[i].HasProperty(EmisyonId) ? mats[i].GetColor(EmisyonId) : Color.red * 2f; }
            }
            if (led.yesil >= 0 || led.kirmizi >= 0) ledler.Add(led);
        }
    }

    // ---------------------------------------------------------------- kablolar
    void KablolariKur()
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null || jeneratorler.Count == 0) return;
        kabloMat = new Material(sh) { name = "SebekeKablosu" };
        kabloMat.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.035f));
        kabloMat.SetFloat("_Smoothness", 0.35f);
        kabloMat.SetFloat("_Metallic", 0f);
        kabloKoku = new GameObject("SebekeKablolari").transform;
        kabloKoku.SetParent(transform, false);

        // en küçük yayılan ağaç: jeneratörlerden başlar, direğe en yakın bağlı noktadan ilerler (Prim)
        var dugumler = new List<Vector3>(jeneratorler);
        var sahipler = new List<Tuketici>();
        foreach (var j in jeneratorler) sahipler.Add(null);
        var bagli = new List<bool>();
        foreach (var j in jeneratorler) bagli.Add(true);
        foreach (var t in tuketiciler)
        {
            if (t.lamba.kablosuz || EnYakinJenerator(t.nokta) > kabloMenzili) continue;
            dugumler.Add(t.nokta);
            sahipler.Add(t);
            bagli.Add(false);
        }
        int kalan = 0;
        for (int i = 0; i < bagli.Count; i++) if (!bagli[i]) kalan++;
        int adet = 0;
        while (kalan > 0)
        {
            float en = float.MaxValue; int a = -1, b = -1;
            for (int i = 0; i < dugumler.Count; i++)
            {
                if (!bagli[i]) continue;
                for (int j = 0; j < dugumler.Count; j++)
                {
                    if (bagli[j]) continue;
                    float d = Vector3.Distance(dugumler[i], dugumler[j]);
                    if (d < en && d <= kabloEnUzun && YolAcik(dugumler[i], dugumler[j])) { en = d; a = i; b = j; }
                }
            }
            if (b < 0) break;
            bagli[b] = true;
            kalan--;
            var lr = Kablo(dugumler[a], dugumler[b]);
            if (sahipler[a] != null) sahipler[a].kablolar.Add(lr);
            sahipler[b].kablolar.Add(lr);
            adet++;
        }

    }

    // sarkan kablo bina / çatıya girmesin: yol boyunca birkaç noktada bakılır
    bool YolAcik(Vector3 a, Vector3 b)
    {
        float sarkma = Sarkma(Vector3.Distance(a, b));
        Vector3 onceki = a;
        for (int i = 1; i <= 6; i++)
        {
            float u = i / 6f;
            Vector3 p = Vector3.Lerp(a, b, u) + Vector3.down * (sarkma * 4f * u * (1f - u));
            Vector3 d = p - onceki;
            if (Physics.Raycast(onceki, d.normalized, out RaycastHit h, d.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // lambanın / jeneratörün kendi parçası sayılmaz
                if (h.collider.GetComponentInParent<SokakLambasi>() == null && h.collider.GetComponentInParent<SavunmaNoktasi>() == null && i < 6) return false;
                if (i == 6 && h.distance < d.magnitude - 0.6f && h.collider.GetComponentInParent<SokakLambasi>() == null && h.collider.GetComponentInParent<SavunmaNoktasi>() == null) return false;
            }
            onceki = p;
        }
        return true;
    }

    static float Sarkma(float boy) => Mathf.Clamp(boy * 0.035f, 0.25f, 1.6f);

    LineRenderer Kablo(Vector3 a, Vector3 b)
    {
        var go = new GameObject("Kablo");
        go.transform.SetParent(kabloKoku, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = kabloMat;
        lr.useWorldSpace = true;
        lr.widthMultiplier = 0.035f;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = true;
        lr.textureMode = LineTextureMode.Stretch;
        const int n = 14;
        lr.positionCount = n + 1;
        float sarkma = Sarkma(Vector3.Distance(a, b));
        for (int i = 0; i <= n; i++)
        {
            float u = i / (float)n;
            lr.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (sarkma * 4f * u * (1f - u)));
        }
        return lr;
    }

    // ---------------------------------------------------------------- HUD
    void HudKur()
    {
        if (gm.HealtBar == null || gm.HealtBar.transform.parent == null) return;
        Transform panel = gm.HealtBar.transform.parent;
        Transform etiket = panel.Find("Etiket");
        var ornek = etiket != null ? etiket.GetComponent<TextMeshProUGUI>() : null;
        if (ornek == null) return;
        var rt = new GameObject("Sebeke", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = panel.gameObject.layer;
        rt.SetParent(panel, false);
        var bar = gm.HealtBar.rectTransform;
        rt.anchorMin = bar.anchorMin; rt.anchorMax = bar.anchorMax; rt.pivot = bar.pivot;
        // yeni HUD'da jeneratör satırlarının altında, eskisinde çubuğun hemen altında
        rt.anchoredPosition = HudGorunum.Kuruldu ? HudGorunum.SebekeYeri : bar.anchoredPosition + new Vector2(0f, -bar.sizeDelta.y - 2f);
        rt.sizeDelta = new Vector2(HudGorunum.Kuruldu ? HudGorunum.SebekeGenisligi : bar.sizeDelta.x, 16f);
        hudYazi = rt.gameObject.AddComponent<TextMeshProUGUI>();
        hudYazi.font = ornek.font;
        hudYazi.fontSize = Mathf.Max(12.5f, ornek.fontSize * 0.8f);
        hudYazi.characterSpacing = ornek.characterSpacing;
        hudYazi.alignment = TextAlignmentOptions.TopLeft;
        hudYazi.enableWordWrapping = false;
        hudYazi.raycastTarget = false;
        hudYazi.color = ornek.color;
        HudYaz();
    }

    void HudYaz()
    {
        if (hudYazi == null) return;
        int n = tuketiciler.Count;
        // dil değişince de yeniden yazılsın
        if (acikSayisi == hudSon && hudIng == Dil.Ingilizce) return;
        hudSon = acikSayisi;
        hudIng = Dil.Ingilizce;
        string renk = acikSayisi == n ? "#8E9BA9" : acikSayisi > n * 0.5f ? "#FFAF1F" : "#FF5A4D";
        if (karartma) hudYazi.text = Dil.F("<color=#FF5A4D>ŞEBEKE ÇÖKTÜ</color>  {0} / {1}  <color=#FF5A4D>KARARTMA</color>", acikSayisi, n);
        else hudYazi.text = "<color=" + renk + ">" + Dil.T("ŞEBEKE") + "</color>  " + acikSayisi + " / " + n + (acikSayisi < n ? "  <color=" + renk + ">" + Dil.F("{0} HAT KESİK", n - acikSayisi) + "</color>" : "");
    }

    // ---------------------------------------------------------------- akış
    // zombi vurdu: her lamba kısa bir an kısılır (voltaj düşer)
    public void HasarAldi(float miktar)
    {
        dusus = Mathf.Max(dusus, Mathf.Clamp(0.45f + miktar * 8f, 0.45f, 1f));
    }

    void Update()
    {
        if (gm == null) return;
        float dt = Time.deltaTime;
        bool giris = GirisSahnesi.Oynuyor;
        int n = tuketiciler.Count;
        // giriş sinematiğinde şebeke sinematiğin (karartma, lamba patlaması); bitince her jeneratörün kendi hasarı neyse o
        if (!giris)
        {
            // jeneratör jeneratör: kesintiler tek tek (büyük vuruşta art arda), geri geliş biraz daha ağır
            for (int j = 0; j < jeneratorler.Count; j++)
            {
                int hedef = Hedef(j, out int acik, out _);
                if (acik > hedef && Time.time - sonDegisim > 0.14f) Kes(j);
                else if (acik < hedef && Time.time - sonDegisim > 0.3f) Bagla(j);
            }
        }
        dusus = Mathf.MoveTowards(dusus, 0f, dt * 2.6f);
        float dusme = dusus > 0f ? 1f - dusus * (0.45f + 0.35f * Mathf.PerlinNoise(Time.time * 37f, 3f)) : 1f;

        for (int i = 0; i < n; i++)
        {
            var t = tuketiciler[i];
            if (t.lamba == null) continue;
            float gecen = Time.time - t.gecisBas;
            float hedef;
            if (t.acik)
            {
                // geri gelirken 0.6 sn ısınma titremesi
                hedef = gecen < 0.6f ? (Mathf.PerlinNoise(t.tohum, Time.time * 30f) < 0.5f ? 0.15f : 0.8f) * Mathf.Clamp01(gecen / 0.3f + 0.3f) : 1f;
                if (gecen >= 0.6f && gecen < 1f) hedef = Mathf.Lerp(0.8f, 1f, (gecen - 0.6f) / 0.4f);
            }
            else
            {
                // sönerken 0.45 sn cızırdayıp titrer (patlayan ampul: bir an parlar, kıvılcım)
                if (gecen < 0.45f) hedef = Mathf.PerlinNoise(t.tohum, Time.time * 26f) < 0.5f ? 0.05f : 0.6f;
                else if (t.patlar && gecen < 0.52f) { hedef = 2.5f; if (!t.patladi) Patlat(t); }
                else hedef = 0f;
            }
            t.durum = giris ? 1f : hedef;
            t.lamba.sebekeCarpani = giris ? 1f : t.durum * (t.acik ? dusme : 1f);
        }
        LedGuncelle();
        HudGuncelle();
    }

    void Kes(int j)
    {
        // o jeneratörün listede en öndeki (en uzak) açık lambası söner
        for (int i = 0; i < tuketiciler.Count; i++)
        {
            var t = tuketiciler[i];
            if (!t.acik || t.jen != j) continue;
            t.acik = false;
            t.patladi = false;
            t.gecisBas = Time.time;
            acikSayisi--;
            sonDegisim = Time.time;
            SesleriBul();
            if (kesinti != null) SesCalar.Cal(kesinti, t.nokta, 0.55f, 0.92f, 1.08f, 3f, 40f);
            hudVurgu = 1f;
            foreach (var k in t.kablolar) if (k != null) k.widthMultiplier = 0.035f;
            // karartmada kesinti hasardan değil, onarım da geri getirmez: "E ile onar" ipucu yanlış yönlendiriyordu
            if (!karartma) Ipucu();
            return;
        }
    }

    void Bagla(int j)
    {
        // o jeneratörün en yakın (listenin sonu) kapalı lambası geri gelir
        for (int i = tuketiciler.Count - 1; i >= 0; i--)
        {
            var t = tuketiciler[i];
            if (t.acik || t.jen != j) continue;
            t.acik = true;
            t.gecisBas = Time.time;
            acikSayisi++;
            sonDegisim = Time.time;
            SesleriBul();
            if (donus != null) SesCalar.Cal(donus, t.nokta, 0.5f, 0.95f, 1.05f, 3f, 35f);
            return;
        }
    }

    void Patlat(Tuketici t)
    {
        t.patladi = true;
        SesleriBul();
        if (pop != null) SesCalar.Cal(pop, t.nokta, 0.8f, 0.9f, 1.1f, 3f, 55f);
        ParticleSystem kivilcim = null;
        foreach (var sn in SavunmaNoktasi.Hepsi) if (sn != null && sn.kivilcimEfekti != null) { kivilcim = sn.kivilcimEfekti; break; }
        if (kivilcim != null) EfektHavuzu.Oynat(kivilcim, t.nokta, Quaternion.LookRotation(Vector3.down), 0.8f);
    }

    static void SesleriBul()
    {
        if (seslerArandi) return;
        seslerArandi = true;
        pop = Resources.Load<AudioClip>("Elektrik/sebeke_pop");
        kesinti = Resources.Load<AudioClip>("Elektrik/sebeke_kesinti");
        donus = Resources.Load<AudioClip>("Elektrik/sebeke_donus");
    }

    void Ipucu()
    {
        if (ipucuVerildi || Time.time - sonIpucu < 1f) return;
        ipucuVerildi = true;
        sonIpucu = Time.time;
        GeriBildirimHUD.IpucuGoster("Sebeke", "", Dil.F("JENERATÖR HASAR ALDIKÇA ŞEBEKE KESİLİYOR  ·  jeneratörün yanında <color=#FFAF1F><b>{0}</b></color> ile onar", Tuslar.Ad(Tuslar.Eylem.Etkilesim)), 3, 6f);
    }

    void LedGuncelle()
    {
        if (ledler.Count == 0) return;
        foreach (var l in ledler)
        {
            if (l.r == null) continue;
            // her trafonun ledi kendi jeneratörünün canını gösterir (ortak çubukta kalmıştı)
            float guc = JeneratorGucu(l.jen);
            float yesil = Mathf.Clamp01((guc - 0.12f) / 0.5f);
            float kirmizi = guc < 0.5f ? (Mathf.Repeat(Time.time, guc < 0.25f ? 0.35f : 0.9f) < (guc < 0.25f ? 0.17f : 0.3f) ? 1f : 0.08f) : 0f;
            if (l.yesil >= 0)
            {
                l.r.GetPropertyBlock(l.mpb, l.yesil);
                l.mpb.SetColor(EmisyonId, l.yesilRenk * yesil);
                l.r.SetPropertyBlock(l.mpb, l.yesil);
            }
            if (l.kirmizi >= 0)
            {
                l.r.GetPropertyBlock(l.mpb, l.kirmizi);
                l.mpb.SetColor(EmisyonId, l.kirmiziRenk * Mathf.Max(0.15f, kirmizi));
                l.r.SetPropertyBlock(l.mpb, l.kirmizi);
            }
        }
    }

    void HudGuncelle()
    {
        if (hudYazi == null) return;
        HudYaz();
        hudVurgu = Mathf.MoveTowards(hudVurgu, 0f, Time.unscaledDeltaTime * 2f);
        hudYazi.rectTransform.localScale = Vector3.one * (1f + 0.12f * hudVurgu);
        bool goster = !GameManager.isGamePaused && !GirisSahnesi.Oynuyor;
        if (hudYazi.enabled != goster) hudYazi.enabled = goster;
    }

    // test / dışarıdan: bütün şebekeyi anında çubuğa oturt
    public void HemenUygula()
    {
        for (int j = 0; j < jeneratorler.Count; j++)
        {
            int hedef = Hedef(j, out int acik, out _);
            while (acik > hedef) { Kes(j); acik--; sonDegisim = -10f; }
            while (acik < hedef) { Bagla(j); acik++; sonDegisim = -10f; }
        }
        foreach (var t in tuketiciler) t.gecisBas = -10f;
    }
}
