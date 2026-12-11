using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// G ile el feneri (24.11'e kadar F; tuş Ayarlar > TUŞLAR'dan değişir, Tuslar.Fener): yumuşak açılış (kısa titreme), kamerayı gecikmeli izler,
// yürüyüşte hafif salınır; dar ana huzme + geniş yayılma; ilk gece bir ipucu; sol altta kit / bomba satırının altında fener göstergesi.
// 19.11: kullanıcı "fener bir işe yaramıyor": huzmenin ortasında yakındaki zombinin gözü kamaşır (sendeler, o anki vuruşu iner, dev / boss hariç),
// gölge kadın karanlıkta mermiyi az alır (GolgeZombi); pil açıkken biter, kapalıyken dolar (sürekli açık kalmasın)
// 08.12: kamaştırma pilden %1 yer; jeneratörün ışıkları gölge kadını artık göstermez (GolgeZombi); yakındaki hedef nişangâhtaysa huzmede sayılır
public class ElFeneri : MonoBehaviour
{
    static string Tus => Tuslar.Ad(Tuslar.Eylem.Fener);
    [Tooltip("Bos = calisma aninda bu objenin altinda olusturulur.")]
    public Light isik;
    // (eski adı parlaklik: sahnelerde 45 kayıtlıydı, 4 m'de duvarı bembeyaz yakıyordu; yeni ad sahne dosyasına dokunmadan 24'e indirdi)
    public float huzmeGucu = 24f;
    public float menzil = 34f;
    public float aci = 42f;
    public Color renk = new Color(1f, 0.95f, 0.86f);
    [Tooltip("Fenerin kamerayi izleme yumusakligi (buyuk = daha siki).")]
    public float takip = 14f;
    public bool basta = false;

    [Header("Yayilma")]
    [Tooltip("Huzmenin disinda kalan genis, soluk isik (ana parlakligin orani) ve acisi.")]
    public float yayilmaOrani = 0.14f;
    public float yayilmaAcisi = 100f;

    [Header("Acilis / salinim")]
    public float acilisSuresi = 0.14f;
    public float kapanisSuresi = 0.08f;
    [Tooltip("Acilista kisa titreme (ampul isiniyor).")]
    public bool titremeli = true;
    [Tooltip("Yururken huzmenin salinimi (derece) ve yuruyus adim hizi.")]
    public float salinim = 0.5f;
    public float salinimHizi = 7f;

    [Header("Pil (19.11)")]
    [Tooltip("Dolu pille acik kalma suresi (sn).")]
    public float pilSuresi = 150f;
    [Tooltip("Kapaliyken bostan dolma suresi (sn).")]
    public float sarjSuresi = 30f;
    [Tooltip("Kapatinca sarja baslamadan once bekleme (sn).")]
    public float sarjGecikmesi = 1f;
    [Tooltip("Pil bitince bu orana dolana kadar acilmaz.")]
    public float acmaEsigi = 0.2f;
    [Tooltip("Pil bu oranin altindayken isik kisilir ve titrer.")]
    public float zayifPil = 0.2f;

    [Header("Kamastirma (19.11, 09.12 guclu ayar)")]
    [Tooltip("Awake'te 16'ya yazilir (sahne degeri gecmez).")]
    public float kamastirmaMenzili = 16f;
    [Tooltip("Huzme merkezinden bu aci (derece) icindeki zombi; yakinda kafanin boyu kadar genisler. Awake'te 12'ye yazilir.")]
    public float kamastirmaAcisi = 12f;
    [Tooltip("Zombi bu kadar sn huzmede kalinca gozu kamasir. Awake'te 0.15'e yazilir.")]
    public float kamasmaEsigi = 0.15f;
    [Tooltip("Kamasan zombi bu kadar sn yavaslar ve vuramaz. Awake'te 3'e yazilir.")]
    public float kamasmaSuresi = 3f;
    [Tooltip("Ayni zombi kamastiktan sonra bu kadar sn etkilenmez. Awake'te 1.3'e yazilir.")]
    public float kamasmaBagisikligi = 1.3f;
    [Tooltip("Her kamastirma pilden bu kadar yer. 08.12: sahnedeki %3 Awake'te %1'e yazilir.")]
    public float kamastirmaPili = 0.01f;

    public static ElFeneri Aktif { get; private set; }
    public float Pil { get; private set; } = 1f;
    public bool PilBitti => pilBitti;
    // test: bu oturumda kaç zombi kamaştı
    public static int KamastirmaSayisi;

    Transform kamera;
    Quaternion donus;
    Light yayilma;
    CharacterController oyuncu;
    bool acik, pilBitti;
    float guc, acilisAni = -10f, faz, sonAcik = -10f, sonUyari = -10f;
    bool ipucuVerildi;
    readonly Dictionary<Dusman, float> maruz = new Dictionary<Dusman, float>();
    readonly HashSet<Dusman> gorulen = new HashSet<Dusman>();
    readonly List<Dusman> anahtarlar = new List<Dusman>();
    // ışın oyuncunun kapsülüne (katman 8) takılmasın
    static readonly int GorusMaskesi = Physics.DefaultRaycastLayers & ~(1 << 8);

    // HUD göstergesi (kit / bomba satırının kopyası)
    RectTransform gosterge;
    Image gostergeIkon;
    TextMeshProUGUI gostergeYazi;
    static Sprite fenerSprite;

    // oyun kamerası: Camera.main sahne başında giriş kamerasını verebiliyor, fener o zaman sahnenin öbür ucunda kalıyordu
    Transform Kamera()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.benimCam != null) return gm.benimCam.transform;
        if (kamera == null || kamera == transform || !kamera.gameObject.activeInHierarchy) { var c = Camera.main; if (c != null) kamera = c.transform; }
        return kamera != null ? kamera : transform;
    }

    void Awake()
    {
        Aktif = this;
        KamastirmaSayisi = 0;
        // 08.12 (kullanıcı: "fener işe yaramıyor"): kamaştırma pili az yesin (sahnede %3 kayıtlı, kodu eziyordu)
        kamastirmaPili = 0.01f;
        // 09.12 (kullanıcı: "kamaştırma eski gücünde, güçlü ayarı yap"): orta menzile uzanır, çabuk tutar, uzun sürer; sahnedeki eski değerler ezilir
        kamastirmaMenzili = 16f;
        kamastirmaAcisi = 12f;
        kamasmaEsigi = 0.15f;
        kamasmaSuresi = 3f;
        kamasmaBagisikligi = 1.3f;
    }

    void Start()
    {
        kamera = Kamera();
        if (isik == null)
        {
            isik = new GameObject("ElFeneriIsigi").AddComponent<Light>();
            isik.type = LightType.Spot;
            isik.shadows = LightShadows.Soft;
            isik.shadowStrength = 0.85f;
        }
        isik.intensity = huzmeGucu;
        isik.range = menzil;
        isik.spotAngle = aci;
        isik.innerSpotAngle = aci * 0.4f;
        isik.color = renk;
        isik.transform.SetParent(null, true);

        // yayılma: gölgesiz, geniş, soluk; huzmenin kenarı keskin durmasın
        yayilma = new GameObject("ElFeneriYayilma").AddComponent<Light>();
        yayilma.type = LightType.Spot;
        yayilma.range = menzil * 0.55f;
        yayilma.spotAngle = yayilmaAcisi;
        yayilma.innerSpotAngle = yayilmaAcisi * 0.2f;
        yayilma.color = renk;
        yayilma.shadows = LightShadows.None;
        yayilma.intensity = 0f;

        var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
        if (fpc != null) oyuncu = fpc.GetComponent<CharacterController>();
        donus = kamera.rotation;
        acik = basta;
        guc = basta ? 1f : 0f;
        isik.enabled = yayilma.enabled = basta;
        GostergeKur();
    }

    public bool Acik => acik;

    // test: F'ye basmış gibi
    public void TestAc(bool durum) => Ac(durum);
    public void TestPil(float oran) { Pil = Mathf.Clamp01(oran); pilBitti = false; }

    void Ac(bool durum)
    {
        if (acik == durum) return;
        // pil bitmişse eşiğe dolana kadar açılmaz
        if (durum && pilBitti)
        {
            if (Time.time - sonUyari > 1.5f)
            {
                sonUyari = Time.time;
                GeriBildirimHUD.Bildir(Tus, Dil.F("fener pili bitti  ·  kapalıyken şarj oluyor  %{0}", Mathf.FloorToInt(Pil * 100f)), 2f);
            }
            SesKutuphanesi ks = SesKutuphanesi.Al();
            if (ks != null) SesCalar.Cal2B(ks.fenerKapa, 0.35f);
            return;
        }
        acik = durum;
        // açınca eski yönden süpürmesin
        if (acik) { kamera = Kamera(); donus = kamera.rotation; acilisAni = Time.time; }
        else sonAcik = Time.time;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(acik ? k.fenerAc : k.fenerKapa, 0.6f);
    }

    void LateUpdate()
    {
        if (!GameManager.isGamePaused && !GirisSahnesi.Oynuyor && Input.GetKeyDown(Tuslar.Fener)) Ac(!acik);
        Ipucu();

        float dt = Time.deltaTime;
        if (!GameManager.isGamePaused) PilGuncelle(dt);
        // 25.11: boss videosunda fener söner (aynı kamera çekimden çekime gidiyor, boss'un yüzünü önden aydınlatıyordu)
        bool yanar = acik && !BossGirisi.Oynuyor;
        guc = Mathf.MoveTowards(guc, yanar ? 1f : 0f, dt / Mathf.Max(0.01f, yanar ? acilisSuresi : kapanisSuresi));
        bool gorunur = guc > 0.001f;
        if (isik.enabled != gorunur) isik.enabled = yayilma.enabled = gorunur;
        GostergeGuncelle();
        if (!gorunur) { maruz.Clear(); return; }
        kamera = Kamera();

        // ampul ısınıyor: ilk 0.3 sn'de birkaç kısa sönme
        float titreme = 1f;
        if (titremeli && acik)
        {
            float s = Time.time - acilisAni;
            if (s < 0.32f) titreme = (s > 0.05f && s < 0.09f) || (s > 0.15f && s < 0.18f) || (s > 0.24f && s < 0.26f) ? 0.35f : 0.75f + 0.25f * Mathf.Clamp01(s / 0.32f);
        }
        // pil azalınca kısılır, ara ara göz kırpar
        if (Pil < zayifPil)
        {
            float z = Mathf.Clamp01(Pil / Mathf.Max(0.01f, zayifPil));
            titreme *= Mathf.Lerp(0.45f, 1f, z);
            if (Mathf.PerlinNoise(Time.time * 9f, 1.3f) > 0.62f + 0.2f * z) titreme *= 0.25f;
        }
        float e = guc * guc * (3f - 2f * guc) * titreme;
        isik.intensity = huzmeGucu * e;
        yayilma.intensity = huzmeGucu * yayilmaOrani * e;

        // yürürken huzme hafif salınır
        float hiz = oyuncu != null ? new Vector2(oyuncu.velocity.x, oyuncu.velocity.z).magnitude : 0f;
        faz += dt * salinimHizi * Mathf.Clamp01(hiz / 3f);
        float s1 = Mathf.Clamp01(hiz / 3f) * salinim;
        Quaternion hedef = kamera.rotation * Quaternion.Euler(Mathf.Sin(faz * 2f) * s1 * 0.6f, Mathf.Sin(faz) * s1, 0f);
        donus = Quaternion.Slerp(donus, hedef, 1f - Mathf.Exp(-takip * dt));
        // duvara dayanınca kaynak duvarın arkasına düşüyordu (önü kararıyor, ışık öbür tarafa sızıyordu): önü kapalıysa geri çek
        float ileri = 0.85f;
        if (Physics.Raycast(kamera.position, kamera.forward, out RaycastHit onu, 0.95f, GorusMaskesi, QueryTriggerInteraction.Ignore)) ileri = Mathf.Max(0.05f, onu.distance - 0.15f);
        Vector3 yer = kamera.position + kamera.forward * ileri + kamera.right * 0.12f - kamera.up * 0.08f;
        isik.transform.SetPositionAndRotation(yer, donus);
        yayilma.transform.SetPositionAndRotation(yer, donus);

        if (acik && guc > 0.6f && dt > 0f && !GameManager.isGamePaused && !ZaferSahnesi.Aktif && !Dusman.DunyaDonuk) Kamastirma(dt, yer, donus * Vector3.forward);
        else maruz.Clear();
    }

    // açıkken biter, kapalıyken (kısa beklemeden sonra) dolar; bitince söner
    void PilGuncelle(float dt)
    {
        if (acik)
        {
            Pil = Mathf.Max(0f, Pil - dt / Mathf.Max(1f, pilSuresi));
            if (Pil <= 0f) PilBitir();
        }
        else if (Time.time - sonAcik >= sarjGecikmesi)
        {
            Pil = Mathf.Min(1f, Pil + dt / Mathf.Max(1f, sarjSuresi));
            if (pilBitti && Pil >= acmaEsigi) pilBitti = false;
        }
    }

    void PilBitir()
    {
        if (!acik) return;
        pilBitti = true;
        acik = false;
        sonAcik = Time.time;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(k.fenerKapa, 0.6f);
        GeriBildirimHUD.Bildir(Tus, Dil.T("FENER PİLİ BİTTİ  ·  kapalıyken şarj olur"), 2.5f);
    }

    // huzmenin ortasında, menzil içinde ve önü açık zombi kamaşmaEsigi kadar ışıkta kalınca gözü kamaşır
    void Kamastirma(float dt, Vector3 kaynak, Vector3 ileri)
    {
        gorulen.Clear();
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || !d.KamasabilirMi) continue;
            Vector3 kafa = d.KafaUstu - Vector3.up * 0.3f * Mathf.Abs(d.transform.lossyScale.y);
            Vector3 fark = kafa - kaynak;
            float uzak = fark.magnitude;
            if (uzak > kamastirmaMenzili || uzak < 0.3f) continue;
            float sinir = kamastirmaAcisi + Mathf.Atan2(0.35f, uzak) * Mathf.Rad2Deg;
            if (Vector3.Angle(ileri, fark) > sinir) continue;
            // arkası dönük zombinin gözü kamaşmaz
            Vector3 yuz = d.transform.forward; yuz.y = 0f;
            Vector3 bana = -fark; bana.y = 0f;
            if (Vector3.Dot(yuz.normalized, bana.normalized) < -0.3f) continue;
            if (!OnuAcik(d, kaynak, fark / uzak, uzak)) continue;
            gorulen.Add(d);
            float m = (maruz.TryGetValue(d, out float x) ? x : 0f) + dt;
            if (m >= kamasmaEsigi)
            {
                m = 0f;
                if (d.Kamastir(kamasmaSuresi, kamasmaBagisikligi, kaynak))
                {
                    Pil = Mathf.Max(0f, Pil - kamastirmaPili);
                    KamastirmaSayisi++;
                    GeriBildirimHUD.DunyaYazisi(d.KafaUstu, "<size=75%>" + Dil.T("KAMAŞTI") + "</size>", new Color(1f, 0.95f, 0.72f));
                    GeriBildirimHUD.IpucuGoster("Kamastirma", Tus, Dil.T("KAMAŞTIRMA · feneri yüzüne tuttuğun zombi sendeler, vuruşu kesilir  ·  pil harcar"), 3, 5.5f);
                    if (Pil <= 0f) PilBitir();
                }
            }
            maruz[d] = m;
        }
        // huzmeden çıkan yavaş yavaş unutulur
        anahtarlar.Clear();
        anahtarlar.AddRange(maruz.Keys);
        foreach (var d in anahtarlar)
        {
            if (gorulen.Contains(d)) continue;
            float m = d != null ? maruz[d] - dt * 2f : 0f;
            if (m <= 0f) maruz.Remove(d); else maruz[d] = m;
        }
    }

    // gölge kadın: fener üstüne düşüyor mu (açık, huzme konisinde, menzilin 3/4'ünde, önü açık)
    public bool Aydinlatiyor(Dusman d, Vector3 nokta)
    {
        if (!acik || guc < 0.6f || isik == null || !isik.enabled) return false;
        Vector3 kaynak = isik.transform.position;
        Vector3 fark = nokta - kaynak;
        float uzak = fark.magnitude;
        if (uzak > menzil * 0.75f || uzak < 0.1f) return false;
        if (Vector3.Angle(isik.transform.forward, fark) <= aci * 0.5f && OnuAcik(d, kaynak, fark / uzak, uzak)) return true;
        // 08.12 fener omuzda: 2-3 m'deki hedef nişangâhın ortasındayken bile huzmenin açısı dışında kalıyordu, oyuncunun bakışı da sayılır
        var gm = GameManager.Instance;
        Camera kam = gm != null ? gm.benimCam : null;
        if (kam == null || !kam.isActiveAndEnabled) return false;
        Vector3 kk = kam.transform.position, f2 = nokta - kk;
        float u2 = f2.magnitude;
        if (u2 > menzil * 0.75f || u2 < 0.1f || Vector3.Angle(kam.transform.forward, f2) > aci * 0.5f) return false;
        return OnuAcik(d, kk, f2 / u2, u2);
    }

    // fener ile kafa arasında duvar / başka zombi yok mu
    static bool OnuAcik(Dusman d, Vector3 kaynak, Vector3 yon, float uzak)
    {
        if (!Physics.Raycast(kaynak, yon, out RaycastHit h, uzak, GorusMaskesi, QueryTriggerInteraction.Ignore)) return true;
        return h.collider.GetComponentInParent<Dusman>() == d;
    }

    // ilk gece karanlığında fener kapalıysa bir kez hatırlat
    void Ipucu()
    {
        if (ipucuVerildi || acik || GameManager.isGamePaused || GirisSahnesi.Oynuyor) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.gunSistemi == null || !gm.gunSistemi.GeceMi) return;
        ipucuVerildi = true;
        GeriBildirimHUD.IpucuGoster("Fener2", Tus, Dil.T("EL FENERİ  ·  yakındaki zombinin yüzüne tut: gözü kamaşır  ·  gölge kadın ışıkta tam hasar alır"), 3, 6f);
    }

    // ---------------------------------------------------------------- HUD göstergesi
    void GostergeKur()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.GranadeCounter == null || gm.HealthCounter == null) return;
        var bomba = gm.GranadeCounter.transform.parent as RectTransform;
        var kit = gm.HealthCounter.transform.parent as RectTransform;
        if (bomba == null || kit == null || bomba.parent == null) return;
        gosterge = Instantiate(bomba, bomba.parent);
        gosterge.name = "Fener_Panel";
        gosterge.SetSiblingIndex(kit.GetSiblingIndex());
        // kit -> bomba aralığı kadar kitin üstüne (altı ekran dışı kalıyordu)
        gosterge.anchoredPosition = kit.anchoredPosition - (bomba.anchoredPosition - kit.anchoredPosition);
        // sayı yerine durum yazısı; en büyük yazı sayı, küçük olan tuş rozeti
        TextMeshProUGUI tus = null;
        foreach (var t in gosterge.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (gostergeYazi == null || t.fontSize > gostergeYazi.fontSize) { if (gostergeYazi != null) tus = gostergeYazi; gostergeYazi = t; }
            else tus = t;
        }
        if (tus != null) TusRozeti.Bagla(tus, Tuslar.Eylem.Fener);
        if (gostergeYazi != null)
        {
            gostergeYazi.text = Dil.T("KAPALI");
            gostergeYazi.fontSize *= 0.6f;
            gostergeYazi.enableAutoSizing = false;
            gostergeYazi.richText = true;
        }
        // simge: en küçük kare resim (bomba simgesi) fener çizimine
        Image enKucuk = null;
        foreach (var im in gosterge.GetComponentsInChildren<Image>(true))
        {
            var r = im.rectTransform;
            if (im.gameObject == gosterge.gameObject || r.rect.width > 70f || r.rect.height > 70f) continue;
            if (enKucuk == null || r.rect.width * r.rect.height < enKucuk.rectTransform.rect.width * enKucuk.rectTransform.rect.height) enKucuk = im;
        }
        if (enKucuk != null)
        {
            gostergeIkon = enKucuk;
            gostergeIkon.sprite = FenerSprite();
            gostergeIkon.preserveAspect = true;
        }
    }

    // test: göstergedeki yazı
    public string GostergeMetni => gostergeYazi != null ? gostergeYazi.text : "";

    void GostergeGuncelle()
    {
        if (gosterge == null) return;
        int yuzde = Mathf.FloorToInt(Pil * 100f + 0.001f);
        bool zayif = Pil < zayifPil;
        Color c = pilBitti ? new Color(1f, 0.35f, 0.3f)
                : acik ? (zayif ? new Color(1f, 0.6f, 0.3f) : new Color(1f, 0.93f, 0.7f))
                : new Color(0.62f, 0.66f, 0.7f);
        if (gostergeIkon != null) gostergeIkon.color = c;
        if (gostergeYazi != null)
        {
            // dolu ve kapalıyken yüzde yok; açıkken / dolarken pil yüzdesi
            string m = pilBitti ? Dil.F("ŞARJ <size=70%>%{0}</size>", yuzde)
                     : acik ? Dil.F("AÇIK <size=70%>%{0}</size>", yuzde)
                     : yuzde >= 100 ? Dil.T("KAPALI") : Dil.F("KAPALI <size=70%>%{0}</size>", yuzde);
            if (gostergeYazi.text != m) gostergeYazi.text = m;
            gostergeYazi.color = c;
        }
    }

    // el feneri simgesi: gövde, baş ve üç ışın çizgisi (kodla)
    static Sprite FenerSprite()
    {
        if (fenerSprite != null) return fenerSprite;
        const int n = 48;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 45 derece: gövde sol alttan sağ üste
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float a = (u + v) * 0.7071f, b = (v - u) * 0.7071f;   // a: eksen boyu, b: eksene dik
                float alfa = 0f;
                if (a > -0.85f && a < -0.05f && Mathf.Abs(b) < 0.16f) alfa = 1f;                     // gövde
                if (a >= -0.05f && a < 0.22f && Mathf.Abs(b) < 0.16f + (a + 0.05f) * 0.9f) alfa = 1f;  // baş
                if (a >= 0.22f && a < 0.3f && Mathf.Abs(b) < 0.4f) alfa = 0.75f;                     // cam
                for (int k = -1; k <= 1; k++)
                {
                    float merkez = k * 0.3f;
                    if (a > 0.42f && a < 0.85f && Mathf.Abs(b - merkez - k * (a - 0.42f) * 0.5f) < 0.045f) alfa = Mathf.Max(alfa, 0.9f);
                }
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        fenerSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        fenerSprite.name = "FenerSimgesi";
        return fenerSprite;
    }

    void OnDestroy()
    {
        if (Aktif == this) Aktif = null;
        if (isik != null) Destroy(isik.gameObject);
        if (yayilma != null) Destroy(yayilma.gameObject);
    }
}
