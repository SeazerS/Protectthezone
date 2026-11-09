using TMPro;
using UnityEngine;
using UnityEngine.UI;

// F ile el feneri: yumuşak açılış (kısa titreme), kamerayı gecikmeli izler, yürüyüşte hafif salınır; dar ana huzme + geniş yayılma;
// ilk gece bir ipucu; sol altta kit / bomba satırının altında F göstergesi
public class ElFeneri : MonoBehaviour
{
    public KeyCode tus = KeyCode.F;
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

    Transform kamera;
    Quaternion donus;
    Light yayilma;
    CharacterController oyuncu;
    bool acik;
    float guc, acilisAni = -10f, faz;
    bool ipucuVerildi;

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

    void Ac(bool durum)
    {
        if (acik == durum) return;
        acik = durum;
        // açınca eski yönden süpürmesin
        if (acik) { kamera = Kamera(); donus = kamera.rotation; acilisAni = Time.time; }
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) SesCalar.Cal2B(acik ? k.fenerAc : k.fenerKapa, 0.6f);
    }

    void LateUpdate()
    {
        if (!GameManager.isGamePaused && !GirisSahnesi.Oynuyor && Input.GetKeyDown(tus)) Ac(!acik);
        Ipucu();

        float dt = Time.deltaTime;
        guc = Mathf.MoveTowards(guc, acik ? 1f : 0f, dt / Mathf.Max(0.01f, acik ? acilisSuresi : kapanisSuresi));
        bool gorunur = guc > 0.001f;
        if (isik.enabled != gorunur) isik.enabled = yayilma.enabled = gorunur;
        GostergeGuncelle();
        if (!gorunur) return;
        kamera = Kamera();

        // ampul ısınıyor: ilk 0.3 sn'de birkaç kısa sönme
        float titreme = 1f;
        if (titremeli && acik)
        {
            float s = Time.time - acilisAni;
            if (s < 0.32f) titreme = (s > 0.05f && s < 0.09f) || (s > 0.15f && s < 0.18f) || (s > 0.24f && s < 0.26f) ? 0.35f : 0.75f + 0.25f * Mathf.Clamp01(s / 0.32f);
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
        Vector3 yer = kamera.position + kamera.forward * 0.85f + kamera.right * 0.12f - kamera.up * 0.08f;
        isik.transform.SetPositionAndRotation(yer, donus);
        yayilma.transform.SetPositionAndRotation(yer, donus);
    }

    // ilk gece karanlığında fener kapalıysa bir kez hatırlat
    void Ipucu()
    {
        if (ipucuVerildi || acik || GameManager.isGamePaused || GirisSahnesi.Oynuyor) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.gunSistemi == null || !gm.gunSistemi.GeceMi) return;
        ipucuVerildi = true;
        GeriBildirimHUD.IpucuGoster("Fener", "F", "EL FENERİ  ·  karanlıkta aç", 3, 5f);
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
        if (tus != null) tus.text = this.tus.ToString();
        if (gostergeYazi != null)
        {
            gostergeYazi.text = "KAPALI";
            gostergeYazi.fontSize *= 0.6f;
            gostergeYazi.enableAutoSizing = false;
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

    void GostergeGuncelle()
    {
        if (gosterge == null) return;
        Color c = acik ? new Color(1f, 0.93f, 0.7f) : new Color(0.62f, 0.66f, 0.7f);
        if (gostergeIkon != null) gostergeIkon.color = c;
        if (gostergeYazi != null)
        {
            string m = acik ? "AÇIK" : "KAPALI";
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
        if (isik != null) Destroy(isik.gameObject);
        if (yayilma != null) Destroy(yayilma.gameObject);
    }
}
