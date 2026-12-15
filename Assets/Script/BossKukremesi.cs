using System.Collections;
using UnityEngine;

// 20.11 (kullanıcı: "boss sahneye gelince belli saniye geçince kükresin, korku yaysın"): boss belli aralıkla durur, oyuncuya döner ve kendi
// Roar animasyonuyla kükrer. Çene en açıkken şok dalgası: oyuncuda KORKU (nişan dağılır, nefes kesilir, ekran kalple kararır, görüntü titrer),
// lambalar titrer, yakındaki zombiler kudurur (hızlanır). Kükreme açılırken bossa sert ateş edilirse susar ve sendeler. Yankının dibindeysen
// (rezonans) korku yarıya iner. Öfke evresindeki kendi kükremesi (CiglikliKosucu) de aynı korkuyu yayar.
[RequireComponent(typeof(BossZombi))]
public class BossKukremesi : MonoBehaviour
{
    [Header("Zaman")]
    [Tooltip("Boss serbest kaldiktan (giris sinematigi / giris animasyonu bitince) bu kadar saniye sonra ilk kukreme.")]
    public float ilkGecikme = 12f;
    [Tooltip("Kukremeler arasi (sn). OFKE'de x0.8, SON GUC'te x0.65; KOLAY x1.35, ZOR x0.85, KABUS x0.72.")]
    public float aralik = 24f;
    [Tooltip("Oyuncu bundan uzaksa kukreme ertelenir.")]
    public float azamiMesafe = 60f;

    [Header("Korku (oyuncu)")]
    public float korkuMenzili = 45f;
    [Tooltip("Bu mesafenin icinde korku tam.")]
    public float tamKorkuMesafesi = 15f;
    public float korkuSuresi = 5f;
    [Tooltip("Korkunun tepesinde nisana eklenen sapma (derece).")]
    public float ekSapma = 2.5f;
    [Tooltip("Kukremede kosu nefesinden dusen pay (0-1). Yakinda 1 = nefes biter, YorgunEsigi'ne dolana kadar (~4 sn) kosulamaz.")]
    public float nefesKaybi = 1f;
    [Tooltip("21.11: kukremede oyuncu bu kadar saniye yavaslar (yakinda tam; son saniyede hiz geri gelir).")]
    public float yavaslamaSuresi = 3f;
    [Tooltip("Yavaslamada hiz carpani (yakinda; uzakta 0.85'e dogru yumusar).")]
    public float yavaslamaCarpani = 0.5f;

    [Header("Kudurma (zombiler)")]
    public float kudurmaMenzili = 35f, kudurmaSuresi = 6f, kudurmaHizi = 1.45f;

    [Header("Susturma")]
    [Tooltip("Kukreme acilirken (cene en acik ana kadar) max canin bu kadarini yerse susar.")]
    public float susturmaOrani = 0.06f;

    // test / istatistik: (boss, susturuldu mu)
    public static event System.Action<BossKukremesi, bool> Kukredi;
    // 12.12 kükreme açılırken (oyuncunun nefesi tutulur)
    public static event System.Action<BossKukremesi> KukremeBasladi;
    public bool Kukruyor { get; private set; }
    public int Sayi { get; private set; }
    public int SusturmaSayisi { get; private set; }
    // son kükremede etkilenen zombi sayısı ve oyuncunun aldığı korku (test)
    public int SonKudurma { get; private set; }
    public float SonKorku { get; private set; }

    Dusman dusman;
    BossZombi boss;
    Animator animator;
    Transform cene, kafa;
    float tepe = 1.0f, klipSure = 2.2f;
    bool ciglikVar;
    float sonraki = -1f;
    bool pencere;
    float pencereHasar, sonCan = -1f;
    AudioClip kukremeSes, gumleme, kalp, hirilti;
    LineRenderer halka;
    ParticleSystem buhar;

    void Start()
    {
        dusman = GetComponent<Dusman>();
        boss = GetComponent<BossZombi>();
        animator = GetComponent<Animator>();
        dusman.CanDegisti += CanDegisti;
        sonCan = dusman.heal;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Jaw") cene = t;
            else if (t.name == "Head") kafa = t;
        }
        if (animator != null) foreach (var p in animator.parameters) if (p.name == "Ciglik" && p.type == AnimatorControllerParameterType.Trigger) ciglikVar = true;
        kukremeSes = Resources.Load<AudioClip>("BossGirisi/boss_kukreme");
        gumleme = Resources.Load<AudioClip>("BossGirisi/boss_gumleme");
        kalp = Resources.Load<AudioClip>("BossGirisi/boss_kalp");
        hirilti = Resources.Load<AudioClip>("BossGirisi/boss_ugultu");
        KlipOlc();
        EfektKur();
    }

    void OnDestroy()
    {
        if (dusman != null) dusman.CanDegisti -= CanDegisti;
    }

    // Roar klibinin süresi ve çenenin en açık anı (şok dalgası o anda)
    void KlipOlc()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        AnimationClip roar = null;
        foreach (var c in animator.runtimeAnimatorController.animationClips) if (c != null && c.name == "Roar") { roar = c; break; }
        if (roar == null) return;
        klipSure = roar.length;
        tepe = roar.length * 0.45f;
        if (cene == null) return;
        var kemikler = GetComponentsInChildren<Transform>(true);
        var kp = new Vector3[kemikler.Length];
        var kr = new Quaternion[kemikler.Length];
        for (int i = 0; i < kemikler.Length; i++) { kp[i] = kemikler[i].localPosition; kr[i] = kemikler[i].localRotation; }
        roar.SampleAnimation(gameObject, 0f);
        Quaternion dinlenme = cene.localRotation;
        float enBuyuk = 0f;
        for (int i = 1; i <= 40; i++)
        {
            float t = roar.length * i / 40f;
            roar.SampleAnimation(gameObject, t);
            float a = Quaternion.Angle(dinlenme, cene.localRotation);
            if (a > enBuyuk) { enBuyuk = a; tepe = t; }
        }
        for (int i = 0; i < kemikler.Length; i++) kemikler[i].SetLocalPositionAndRotation(kp[i], kr[i]);
        // geçiş (0.15 sn) payı; en geç klibin %70'i
        tepe = Mathf.Clamp(tepe + 0.1f, 0.5f, klipSure * 0.7f);
    }

    void CanDegisti(float guncel, float maks)
    {
        if (pencere && sonCan > guncel) pencereHasar += sonCan - guncel;
        sonCan = guncel;
    }

    float Carpan()
    {
        float z = Zorluk.Secili == Zorluk.Seviye.Kolay ? 1.35f : Zorluk.Secili == Zorluk.Seviye.Zor ? 0.85f : Zorluk.Secili == Zorluk.Seviye.Kabus ? 0.72f : 1f;
        float e = boss.Evre >= 3 ? 0.65f : boss.Evre >= 2 ? 0.8f : 1f;
        return z * e;
    }

    // testler: bir sonraki kükremeyi şimdiden bu kadar saniye sonraya al
    public void Zamanla(float saniye) => sonraki = Dusman.Saat + saniye;

    Transform Oyuncu() => Camera.main != null ? Camera.main.transform : null;

    bool RoarOynuyor()
    {
        if (animator == null) return false;
        return animator.GetCurrentAnimatorStateInfo(0).IsName("Roar") || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName("Roar"));
    }

    void Update()
    {
        // animatör ekran dışında kemikleri yazmıyor: eklediğimiz eğilme birikmesin diye karenin başında geri al
        if (govdeYazildi)
        {
            govdeYazildi = false;
            if (omurga != null) omurga.localRotation = govdeTaban[0];
            if (gogus != null) gogus.localRotation = govdeTaban[1];
            if (boyun != null) boyun.localRotation = govdeTaban[2];
        }
        if (dusman == null || dusman.OlduMu || !boss.Serbest) return;
        if (sonraki < 0f) sonraki = Dusman.Saat + ilkGecikme;
        if (Kukruyor) return;
        // öfke evresindeki kendi kükremesi (CiglikliKosucu: dokunulmaz + Roar) de korku yayar
        if (dusman.zararGormezMi && RoarOynuyor()) { StartCoroutine(Kukre(true)); return; }
        if (Dusman.Saat < sonraki) return;
        if (!Uygun()) { sonraki = Dusman.Saat + 1f; return; }
        StartCoroutine(Kukre(false));
    }

    bool Uygun()
    {
        var gm = GameManager.Instance;
        if (GameManager.isGamePaused || (gm != null && gm.OyunBitti) || Dusman.DunyaDonuk || BossGirisi.Oynuyor || SonVurusKamerasi.Suruyor) return false;
        if (dusman.SaldiriyorMu || dusman.VuruyorMu || dusman.zararGormezMi || dusman.Sersem || RoarOynuyor()) return false;
        var o = Oyuncu();
        return o != null && Vector3.Distance(o.position, transform.position) <= azamiMesafe;
    }

    IEnumerator Kukre(bool dis)
    {
        Kukruyor = true;
        KukremeBasladi?.Invoke(this);
        Sayi++;
        float bas = Dusman.Saat;
        roarBas = bas;
        if (!dis)
        {
            dusman.Durdur(true);
            if (animator != null && ciglikVar) animator.SetTrigger("Ciglik");
            if (hirilti != null) SesCalar.Cal(hirilti, transform.position + Vector3.up * 2f, 0.7f, 0.8f, 0.85f, 6f, 70f);
            GeriBildirimHUD.DunyaYazisi(dusman.KafaUstu, Dil.T("<size=80%>KÜKRÜYOR</size>"), new Color(1f, 0.55f, 0.2f));
            pencere = true;
            pencereHasar = 0f;
        }
        while (Dusman.Saat - bas < tepe)
        {
            if (dusman == null || dusman.OlduMu) { Bitir(); yield break; }
            if (!dis) OyuncuyaDon();
            if (!dis && pencereHasar >= susturmaOrani * dusman.MaxCan) { Sustur(); yield break; }
            // 25.11: kükrerken sersemledi (evre çentiği): kükreme boğazında kalır, korku dalgası çıkmaz
            if (!dis && dusman.Sersem)
            {
                Bitir();
                roarBas = -10f;
                sonraki = Dusman.Saat + aralik * Carpan() * 0.6f;
                Kukredi?.Invoke(this, true);
                yield break;
            }
            yield return null;
        }
        pencere = false;
        Patla();
        while (Dusman.Saat - bas < klipSure && dusman != null && !dusman.OlduMu) yield return null;
        if (!dis && dusman != null && !dusman.OlduMu && !dusman.SaldiriyorMu && !dusman.VuruyorMu) dusman.Durdur(false);
        Bitir();
        sonraki = Dusman.Saat + aralik * Carpan();
        Kukredi?.Invoke(this, false);
    }

    void Bitir()
    {
        Kukruyor = false;
        pencere = false;
    }

    void OyuncuyaDon()
    {
        var o = Oyuncu();
        if (o == null) return;
        Vector3 y = o.position - transform.position;
        y.y = 0f;
        if (y.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(y), 160f * Time.deltaTime);
    }

    // açılırken yediği ateşle kükremesi boğazında kalır
    void Sustur()
    {
        SusturmaSayisi++;
        pencere = false;
        roarBas = -10f;
        if (animator != null)
        {
            animator.CrossFadeInFixedTime("Walk", 0.2f, 0);
            animator.SetTrigger(boss.darbeTetikleyici);
        }
        GeriBildirimHUD.DunyaYazisi(dusman.KafaUstu, Dil.T("<b>SUSTURULDU</b>"), new Color(0.55f, 0.95f, 1f));
        var hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
        if (hud != null) hud.Duyur(Dil.T("BOSS"), Dil.F("{0} SUSTURULDU", Dil.T(boss.bossAdi)), Dil.T("Kükremesi yarıda kesildi · korku yok"), "", 1.4f);
        StartCoroutine(Birak(0.6f));
        sonraki = Dusman.Saat + aralik * Carpan() * 0.6f;
        Kukredi?.Invoke(this, true);
    }

    IEnumerator Birak(float sn)
    {
        float b = Dusman.Saat;
        while (Dusman.Saat - b < sn) yield return null;
        Bitir();
        if (dusman != null && !dusman.OlduMu && !dusman.SaldiriyorMu && !dusman.VuruyorMu) dusman.Durdur(false);
    }

    // şok dalgası: ses, halka, buhar, kamera, lambalar, kudurma, korku
    void Patla()
    {
        Vector3 agiz = cene != null ? cene.position : kafa != null ? kafa.position : transform.position + Vector3.up * 2.5f;
        var o = Oyuncu();
        float mesafe = o != null ? Vector3.Distance(o.position, transform.position) : 999f;
        float yakinlik = 1f - Mathf.Clamp01((mesafe - tamKorkuMesafesi) / Mathf.Max(1f, korkuMenzili - tamKorkuMesafesi));

        if (kukremeSes != null) SesCalar.Cal2B(kukremeSes, Mathf.Lerp(0.5f, 1f, yakinlik));
        if (gumleme != null) SesCalar.Cal(gumleme, transform.position, 0.9f, 0.9f, 1f, 8f, 90f);
        halkaBas = Dusman.Saat;
        halkaMerkez = transform.position;
        if (buhar != null)
        {
            buhar.transform.SetPositionAndRotation(agiz, Quaternion.LookRotation(kafa != null ? kafa.forward : transform.forward));
            buhar.Emit(60);
        }
        if (ElektrikSebekesi.Aktif != null) ElektrikSebekesi.Aktif.HasarAldi(0.07f);
        GeriBildirimHUD.DunyaYazisi(dusman.KafaUstu, Dil.T("<b>KÜKREDİ</b>"), new Color(1f, 0.3f, 0.22f));

        // yakındaki zombiler kudurur
        int n = 0;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d == dusman || d.OlduMu) continue;
            if (Vector3.Distance(d.transform.position, transform.position) > kudurmaMenzili) continue;
            if (d.Kudur(kudurmaSuresi, kudurmaHizi)) n++;
        }
        SonKudurma = n;

        // oyuncu: menzilde ve (yakın ya da boss görünüyorsa) korkar; yankının dibindeyse yarısı
        float guc = 0f;
        bool rezonans = false;
        if (o != null && mesafe <= korkuMenzili)
        {
            guc = Mathf.Lerp(0.35f, 1f, yakinlik);
            if (mesafe > tamKorkuMesafesi && !Goruyor(o.position, agiz)) guc *= 0.5f;
            foreach (var y in FindObjectsOfType<Yanki>()) if (y != null && y.Aktif && y.Rezonans) { rezonans = true; break; }
            if (rezonans) guc *= 0.5f;
            KorkuEtkisi.Uygula(guc, korkuSuresi * Mathf.Lerp(0.6f, 1f, guc), ekSapma);
            var fpc = StarterAssets.FirstPersonController.Aktif;
            if (fpc != null)
            {
                fpc.NefesKes(nefesKaybi * guc);
                // bacaklar ağırlaşır (21.11)
                fpc.Yavaslat(Mathf.Lerp(1.2f, yavaslamaSuresi, guc), Mathf.Lerp(0.85f, yavaslamaCarpani, guc));
            }
            if (KameraTepmesi.Instance != null) KameraTepmesi.Instance.Vur(5f * guc, 0.06f * guc, 0.8f * guc);
            if (kalp != null) SesCalar.Cal2B(kalp, 0.75f * guc);
        }
        SonKorku = guc;

        var hud = GameManager.Instance != null ? GameManager.Instance.Hud : null;
        if (hud != null)
        {
            string alt = Dil.T(guc > 0f ? "Korku: nişanın titriyor, nefesin kesildi, bacakların ağırlaştı" : "Korku dalgası sana ulaşmadı");
            if (n > 0) alt += "  ·  " + Dil.F("{0} zombi kudurdu", n);
            if (rezonans) alt += "  ·  " + Dil.T("<color=#BFF6FF>YANKIN YANINDA: KORKU YARIYA İNDİ</color>");
            hud.Duyur(Dil.T("UYARI"), Dil.F("{0} KÜKREDİ", Dil.T(boss.bossAdi)), alt, "", 1.8f, true);
        }
    }

    bool Goruyor(Vector3 goz, Vector3 agiz)
    {
        Vector3 d = agiz - goz;
        float m = d.magnitude;
        if (m < 0.1f) return true;
        if (!Physics.Raycast(goz, d / m, out RaycastHit h, m, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        return h.collider.GetComponentInParent<BossZombi>() != null || h.distance > m - 1f;
    }

    // ---------------------------------------------------------------- animasyon: Roar klibinin üstüne gövde katmanı
    // açılırken geriye kasılır (göğüs şişer, baş kalkar), çene en açıkken öne atılır, sonra oturur; uzaktan da okunsun
    float roarBas = -10f;
    Transform omurga, gogus, boyun;
    readonly Quaternion[] govdeTaban = new Quaternion[3];
    bool govdeYazildi;
    const float GeriAci = 16f, OneAci = 12f;

    float Egilme(float t)
    {
        float T = tepe;
        if (t < 0f || t > klipSure) return 0f;
        if (t < T * 0.8f) { float u = t / (T * 0.8f); return -u * u * (3f - 2f * u); }
        if (t < T + 0.15f) { float u = (t - T * 0.8f) / (T * 0.2f + 0.15f); u = 1f - (1f - u) * (1f - u); return Mathf.Lerp(-1f, OneAci / GeriAci, u); }
        float s = (t - T - 0.15f) / Mathf.Max(0.1f, klipSure - T - 0.15f);
        return Mathf.Lerp(OneAci / GeriAci, 0f, s * s * (3f - 2f * s));
    }

    void GovdeKatmani()
    {
        if (roarBas < 0f || dusman == null || dusman.OlduMu) return;
        float e = Egilme(Dusman.Saat - roarBas);
        if (Mathf.Abs(e) < 0.001f) return;
        if (omurga == null)
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Spine") omurga = t;
                else if (t.name == "Chest") gogus = t;
                else if (t.name == "Neck") boyun = t;
            }
        if (omurga != null) govdeTaban[0] = omurga.localRotation;
        if (gogus != null) govdeTaban[1] = gogus.localRotation;
        if (boyun != null) govdeTaban[2] = boyun.localRotation;
        govdeYazildi = true;
        Vector3 sag = transform.right;
        float a = e * GeriAci;
        if (omurga != null) omurga.rotation = Quaternion.AngleAxis(a * 0.4f, sag) * omurga.rotation;
        if (gogus != null) gogus.rotation = Quaternion.AngleAxis(a * 0.6f, sag) * gogus.rotation;
        // baş hep biraz kalkık: kükreme yukarı / öne
        if (boyun != null) boyun.rotation = Quaternion.AngleAxis(-Mathf.Abs(e) * 7f, sag) * boyun.rotation;
    }

    // ---------------------------------------------------------------- görsel: yerde açılan şok halkası + ağızdan buhar
    float halkaBas = -10f;
    Vector3 halkaMerkez;
    const float HalkaSure = 0.9f, HalkaYaricap = 24f;

    // yumuşak yuvarlak parçacık (düz malzemeyle kare görünüyordu)
    static Texture2D yuvarlak;
    static Texture2D Yuvarlak()
    {
        if (yuvarlak != null) return yuvarlak;
        const int N = 64;
        yuvarlak = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var p = new Color32[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                p[y * N + x] = new Color(1f, 1f, 1f, a * a);
            }
        yuvarlak.SetPixels32(p);
        yuvarlak.Apply();
        return yuvarlak;
    }

    void EfektKur()
    {
        var hg = new GameObject("KukremeHalkasi");
        hg.transform.SetParent(transform, false);
        halka = hg.AddComponent<LineRenderer>();
        halka.useWorldSpace = true;
        halka.loop = true;
        halka.positionCount = 72;
        halka.widthMultiplier = 0.35f;
        halka.numCapVertices = 0;
        halka.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        halka.receiveShadows = false;
        halka.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        halka.enabled = false;

        var bg = new GameObject("KukremeBuhari");
        bg.transform.SetParent(transform, false);
        buhar = bg.AddComponent<ParticleSystem>();
        buhar.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = buhar.main;
        ana.playOnAwake = false;
        ana.loop = false;
        ana.duration = 1f;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        ana.startColor = new Color(0.8f, 0.82f, 0.85f, 0.35f);
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.gravityModifier = -0.05f;
        ana.maxParticles = 200;
        var em = buhar.emission;
        em.enabled = false;
        var sh = buhar.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 22f;
        sh.radius = 0.08f;
        var boy = buhar.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.2f)));
        var renk = buhar.colorOverLifetime;
        renk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0.4f, 0f), new GradientAlphaKey(0f, 1f) });
        renk.color = gr;
        var pr = bg.GetComponent<ParticleSystemRenderer>();
        var bm = new Material(Shader.Find("Sprites/Default"));
        bm.mainTexture = Yuvarlak();
        pr.sharedMaterial = bm;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        GovdeKatmani();
        if (halka == null) return;
        float u = (Dusman.Saat - halkaBas) / HalkaSure;
        bool acik = u >= 0f && u <= 1f;
        if (halka.enabled != acik) halka.enabled = acik;
        if (!acik) return;
        // ince, soluk şok halkası (ilk hali bossun altında dolu kızıl disk gibi duruyordu)
        float r = Mathf.Lerp(1.8f, HalkaYaricap, 1f - (1f - u) * (1f - u));
        for (int i = 0; i < halka.positionCount; i++)
        {
            float a = i / (float)halka.positionCount * Mathf.PI * 2f;
            halka.SetPosition(i, halkaMerkez + new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r));
        }
        halka.widthMultiplier = Mathf.Lerp(0.22f, 0.06f, u);
        halka.startColor = halka.endColor = new Color(1f, 0.55f, 0.45f, 0.5f * (1f - u) * (1f - u));
    }
}
