using System.Collections;
using System.Linq;
using Cinemachine;
using StarterAssets;
using UnityEngine;

// T ile el bombasi. Basinca silah asagi iner, kollar bombayla gelir, sol el pimi ceker, sag kol omuz ustune kurulur.
// T basili tutuldukca kurulu bekler ve bombanin gidecegi yol (yay + dusecegi nokta + patlama alani) gosterilir;
// birakinca firlatilir. Kisa basista kurulur kurulmaz atar. Bomba elden, kameranin baktigi yone biraz yukari ve
// oyuncunun hizini da alarak cikar (eskiden basin ustundeki noktadan ~60 m/s'lik duz bir mermi gibi cikiyordu).
// GameManager calisma aninda ekler; ayarlari kalici degistirmek icin bilesen GameManager objesine elle de eklenebilir.
[DefaultExecutionOrder(100)]   // silahlarin LateUpdate'inden (Pompali tepmesi) sonra
public class BombaAtici : MonoBehaviour
{
    public static BombaAtici Instance { get; private set; }

    // Bomba atilirken (silah inik) ates, sarjor, durbun ve silah degistirme kapali.
    public static bool Mesgul => Instance != null && Instance.durum != Durum.Bos;

    [Header("Firlatma")]
    [Tooltip("Elden cikis hizi (m/s). Duz bakista ~16 m, 30 derece yukari bakista ~33 m uzaga duser.")]
    public float atisHizi = 17f;
    [Tooltip("Bakis yonune eklenen yukari aci (derece): duz bakarken de yay cizsin.")]
    public float yukariAci = 10f;
    [Tooltip("Oyuncunun yatay hizinin bombaya gecen payi (kosarken atinca daha uzaga gider).")]
    [Range(0f, 1f)] public float oyuncuHiziPayi = 0.8f;
    [Tooltip("Bombaya gecen oyuncu hizinin ust siniri (m/s) - sahnedeki kosu hizi cok yuksek.")]
    public float oyuncuHiziSiniri = 8f;
    [Tooltip("Havadaki takla hizi (derece/sn).")]
    public float taklaHizi = 720f;
    [Tooltip("Iki atis arasi en az bekleme (sn).")]
    public float atisArasi = 0.15f;

    [Header("Animasyon")]
    [Tooltip("Kol hareketinin hiz carpani (1 = BombaKollari cizelgesi, ~1 sn).")]
    public float animasyonHizi = 1.1f;
    public float silahInisSuresi = 0.16f;
    public float silahKalkisSuresi = 0.3f;
    [Tooltip("Silahin geri kalkmaya basladigi an (kol cizelgesinde, sn).")]
    public float silahKalkisAni = 0.8f;
    [Tooltip("Silah inerken kameranin yan ekseni etrafinda donus (derece) ve asagi kayma (metre).")]
    public float silahInisAcisi = 40f;
    public float silahInisMesafesi = 0.06f;

    [Header("Yorunge (T basili tutulurken)")]
    public bool yorungeGoster = true;
    public Color yorungeRengi = new Color(1f, 0.686f, 0.122f, 0.85f);
    [Tooltip("Simulasyon suresi (sn).")]
    public float yorungeSuresi = 3f;

    [Header("Patlama sarsintisi")]
    public float sarsintiGucu = 0.22f;
    [Tooltip("Bu mesafeden (metre) uzaktaki patlama kamerayi sarsmaz.")]
    public float sarsintiMenzili = 28f;
    public float sarsintiSuresi = 0.55f;

    enum Durum { Bos, Hazirlik, Kurulu, Atis }
    Durum durum = Durum.Bos;

    GameManager gm;
    Transform kamera, silahKoku, oyuncuKoku;
    CharacterController oyuncu;
    Collider[] oyuncuCarpistiricilari = new Collider[0];
    BombaKollari kollar;
    Vector3 birakmaKonumu = new Vector3(0.15f, -0.05f, 0.5f);   // kamera uzayi; kollar varsa oradan hesaplanir
    Quaternion birakmaDonusu = Quaternion.identity;
    float bombaOlcegi = 1f, bombaYaricapi = 0.05f, havaDirenci = 0.05f, patlamaAlani = 5f;
    float kolZamani, silahInis, kuruluSure, sonrakiAtis;
    bool birakildi, silahKalkiyor;

    LineRenderer cizgi, hedefHalkasi, alanHalkasi;
    const int HalkaNokta = 48;

    Cinemachine3rdPersonFollow kameraTakip;
    Vector3 kameraDinlenme;
    Coroutine sarsinti;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (sarsinti != null && kameraTakip != null) kameraTakip.ShoulderOffset = kameraDinlenme;
    }

    void Start()
    {
        gm = GetComponent<GameManager>() != null ? GetComponent<GameManager>() : GameManager.Instance;
        if (gm == null || gm.benimCam == null) { enabled = false; return; }
        kamera = gm.benimCam.transform;

        var fps = FindObjectOfType<FirstPersonController>();
        oyuncu = fps != null ? fps.GetComponent<CharacterController>() : null;
        if (oyuncu != null)
        {
            oyuncuKoku = oyuncu.transform;
            oyuncuCarpistiricilari = oyuncuKoku.GetComponentsInChildren<Collider>(true);
        }

        // Silahlar ortak bir kokun altina: bomba atarken hepsi birlikte asagi indirilir. Kok kameranin tam
        // ustunde (birim donusum), yani silahlarin kameraya gore yeri ve kendi kodlari (tepme vb.) degismez.
        silahKoku = new GameObject("SilahKoku").transform;
        silahKoku.SetParent(kamera, false);
        foreach (GameObject w in gm.Weapons)
            if (w != null && w.transform.parent == kamera) w.transform.SetParent(silahKoku, true);

        KollariKur();
        BombaBilgisi();
        CizgileriKur();

        var sanalKamera = FindObjectOfType<CinemachineVirtualCamera>();
        if (sanalKamera != null)
        {
            kameraTakip = sanalKamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
            if (kameraTakip != null) kameraDinlenme = kameraTakip.ShoulderOffset;
        }
    }

    void KollariKur()
    {
        var prefab = Resources.Load<GameObject>("BombaKollari");
        if (prefab == null)
        {
            Debug.LogWarning("BombaAtici: Resources/BombaKollari yok (Oyun > Bomba > Kollari kur): bomba animasyonsuz atilacak.");
            return;
        }
        // Kollar silahlardaki kol modeliyle ayni yerde dursun: Pompali'nin kameraya gore yerlesimi.
        Transform ornek = gm.Weapons.Where(w => w != null).Select(w => w.transform).FirstOrDefault(w => w.GetComponent<Pompalı>() != null);
        if (ornek == null) ornek = gm.Weapons[0].transform;

        var go = Instantiate(prefab, kamera, false);
        go.name = "BombaKollari";
        go.transform.localPosition = ornek.localPosition;
        go.transform.localRotation = ornek.localRotation;
        go.transform.localScale = ornek.localScale;
        kollar = go.GetComponent<BombaKollari>();
        kollar.Hazirla();
        kollar.BirakmaNoktasi(out birakmaKonumu, out birakmaDonusu);
        if (kollar.eldekiBomba != null) bombaOlcegi = kollar.eldekiBomba.lossyScale.x;
        go.SetActive(false);
    }

    // Firlatilan bomba eldekiyle ayni boyda olur (prefab 2 kat buyuktu); yorunge hesabi icin yaricap ve direnc.
    void BombaBilgisi()
    {
        if (gm.Granate == null) return;
        if (kollar == null) bombaOlcegi = gm.Granate.transform.localScale.x;
        if (gm.Granate.TryGetComponent(out Granate g))
        {
            havaDirenci = g.havaDirenci;
            patlamaAlani = g.range;
        }
        if (gm.Granate.TryGetComponent(out CapsuleCollider kapsul)) bombaYaricapi = kapsul.radius * bombaOlcegi;
        else if (gm.Granate.TryGetComponent(out SphereCollider kure)) bombaYaricapi = kure.radius * bombaOlcegi;
    }

    void Update()
    {
        if (gm == null || GameManager.isGamePaused) return;

        if (durum == Durum.Bos)
        {
            if (Input.GetKeyDown(KeyCode.T) && Time.time >= sonrakiAtis)
            {
                if (Kaynaklar.Al(Kaynaklar.Bomba) > 0) Baslat();
                else
                {
                    var am = FindObjectOfType<AudioManager>();
                    if (am != null) am.ErrorSound();
                }
            }
            return;
        }

        if (!Input.GetKey(KeyCode.T)) birakildi = true;
        float dt = Time.deltaTime;

        silahInis = silahKalkiyor
            ? Mathf.MoveTowards(silahInis, 0f, dt / Mathf.Max(0.01f, silahKalkisSuresi))
            : Mathf.MoveTowards(silahInis, 1f, dt / Mathf.Max(0.01f, silahInisSuresi));

        if (kollar == null)
        {
            // prefab yoksa: silah iner inmez at, sonra kaldir
            if (!silahKalkiyor && silahInis >= 1f) { Birak(); silahKalkiyor = true; }
            if (silahKalkiyor && silahInis <= 0f) Bitir();
            return;
        }

        float onceki = kolZamani;
        float sinir = birakildi ? float.MaxValue : kollar.kurmaAni;
        kolZamani = Mathf.Min(kolZamani + dt * animasyonHizi, sinir);

        if (durum == Durum.Hazirlik && kolZamani >= kollar.kurmaAni) durum = birakildi ? Durum.Atis : Durum.Kurulu;
        if (durum == Durum.Kurulu)
        {
            kuruluSure += dt;
            if (birakildi) durum = Durum.Atis;
        }

        var kutuphane = SesKutuphanesi.Al();
        if (Gecti(onceki, kolZamani, kollar.pimAni) && kutuphane != null) SesCalar.Cal2B(kutuphane.bombaPim, 0.8f);
        if (Gecti(onceki, kolZamani, kollar.birakmaAni - 0.09f) && kutuphane != null) SesCalar.Cal2B(kutuphane.bombaFirlatma, 0.9f);
        if (Gecti(onceki, kolZamani, kollar.birakmaAni)) Birak();
        if (Gecti(onceki, kolZamani, silahKalkisAni)) silahKalkiyor = true;
        if (silahKalkiyor && silahInis <= 0f && kolZamani >= kollar.bitis) Bitir();
    }

    static bool Gecti(float once, float simdi, float an) => once < an && simdi >= an;

    void Baslat()
    {
        durum = Durum.Hazirlik;
        birakildi = false;
        silahKalkiyor = false;
        kuruluSure = 0f;
        // Kollar, silah yarisina kadar indikten sonra gelmeye baslar.
        kolZamani = -silahInisSuresi * 0.6f;
        if (kollar != null) kollar.BombaElde(true);
        if (gm.ChangeWeaponSound != null) gm.ChangeWeaponSound.Play();
    }

    void Bitir()
    {
        durum = Durum.Bos;
        silahInis = 0f;
        silahKoku.localPosition = Vector3.zero;
        silahKoku.localRotation = Quaternion.identity;
        if (kollar != null) kollar.gameObject.SetActive(false);
        YorungeGizle();
        sonrakiAtis = Time.time + atisArasi;
    }

    Vector3 AtisHizi()
    {
        Vector3 yon = Quaternion.AngleAxis(-yukariAci, kamera.right) * kamera.forward;
        Vector3 v = yon * atisHizi;
        if (oyuncu != null)
        {
            Vector3 o = oyuncu.velocity;
            o.y = 0f;
            v += Vector3.ClampMagnitude(o, oyuncuHiziSiniri) * oyuncuHiziPayi;
        }
        return v;
    }

    bool Oyuncunun(Collider c) => oyuncuKoku != null && c.transform.IsChildOf(oyuncuKoku);

    void Birak()
    {
        if (gm.Granate == null) return;
        Vector3 konum = kamera.TransformPoint(birakmaKonumu);
        Quaternion donus = kamera.rotation * birakmaDonusu;

        // Duvara dayanmisken el duvarin icinde kalabilir: bomba kamerayla el arasindaki engelin bu tarafinda dogar.
        Vector3 bas = kamera.position, fark = konum - bas;
        if (Physics.SphereCast(bas, bombaYaricapi, fark.normalized, out RaycastHit engel, fark.magnitude, ~0, QueryTriggerInteraction.Ignore)
            && !Oyuncunun(engel.collider))
        {
            konum = bas + fark.normalized * Mathf.Max(0f, engel.distance - 0.01f);
        }

        GameObject obje = Instantiate(gm.Granate, konum, donus);
        obje.transform.localScale = Vector3.one * bombaOlcegi;
        // pimi cekilmis bomba: halka + pim sol elde kaldi
        if (kollar != null && kollar.pimsizMesh != null && obje.TryGetComponent(out MeshFilter mf)) mf.sharedMesh = kollar.pimsizMesh;
        Vector3 takla = kamera.right * (taklaHizi * Mathf.Deg2Rad) + Random.insideUnitSphere * 2f;
        if (obje.TryGetComponent(out Granate bomba)) bomba.Firlat(AtisHizi(), takla, oyuncuCarpistiricilari);
        else if (obje.TryGetComponent(out Rigidbody rb))
        {
            rb.isKinematic = false;
            rb.velocity = AtisHizi();
        }

        if (kollar != null) kollar.BombaElde(false);
        gm.GranadeCounter.text = Kaynaklar.Ekle(Kaynaklar.Bomba, -1).ToString();
    }

    void LateUpdate()
    {
        if (durum == Durum.Bos || kamera == null) return;

        float e = silahInis * silahInis * (3f - 2f * silahInis);
        silahKoku.localRotation = Quaternion.Euler(silahInisAcisi * e, 0f, -8f * e);
        silahKoku.localPosition = new Vector3(0f, -silahInisMesafesi * e, 0f);

        if (kollar != null)
        {
            bool gorunur = kolZamani >= 0f && kolZamani < kollar.bitis;
            if (kollar.gameObject.activeSelf != gorunur) kollar.gameObject.SetActive(gorunur);
            if (gorunur)
            {
                kollar.Uygula(kolZamani);
                // Nisan alirken (kurulu beklerken) hafif nefes salinimi.
                if (durum == Durum.Kurulu)
                {
                    float g = Mathf.Clamp01(kuruluSure / 0.4f);
                    kollar.transform.localPosition += g * new Vector3(Mathf.Sin(kuruluSure * 1.3f) * 0.002f, Mathf.Sin(kuruluSure * 2.1f) * 0.003f, 0f);
                }
            }
        }

        if (yorungeGoster && durum == Durum.Kurulu) YorungeCiz();
        else YorungeGizle();
    }

    // ---- yorunge cizgisi + dusecegi nokta + patlama alani

    void CizgileriKur()
    {
        Material malzeme = kollar != null && kollar.yorungeMalzemesi != null ? kollar.yorungeMalzemesi : new Material(Shader.Find("Sprites/Default"));
        cizgi = Cizgi("BombaYorungesi", malzeme, 0.03f, false);
        var renk = new Gradient();
        renk.SetKeys(new[] { new GradientColorKey(yorungeRengi, 0f), new GradientColorKey(yorungeRengi, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(yorungeRengi.a, 0.08f), new GradientAlphaKey(yorungeRengi.a * 0.6f, 1f) });
        cizgi.colorGradient = renk;
        cizgi.positionCount = 0;

        hedefHalkasi = Cizgi("BombaHedefi", malzeme, 0.05f, true);
        hedefHalkasi.startColor = hedefHalkasi.endColor = yorungeRengi;
        alanHalkasi = Cizgi("BombaAlani", malzeme, 0.07f, true);
        Color alan = yorungeRengi;
        alan.a *= 0.45f;
        alanHalkasi.startColor = alanHalkasi.endColor = alan;
        YorungeGizle();
    }

    LineRenderer Cizgi(string ad, Material malzeme, float kalinlik, bool halka)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = malzeme;
        lr.useWorldSpace = true;
        lr.widthMultiplier = kalinlik;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.loop = halka;
        lr.positionCount = halka ? HalkaNokta : 0;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    void YorungeGizle()
    {
        if (cizgi == null) return;
        cizgi.enabled = false;
        hedefHalkasi.enabled = false;
        alanHalkasi.enabled = false;
    }

    // Bombanin fizik adimlariyla ayni hesap (yercekimi + hava direnci); ilk carptigi yerde durur.
    void YorungeCiz()
    {
        Vector3 p = kamera.TransformPoint(birakmaKonumu), v = AtisHizi();
        const float dt = 0.025f;
        int adim = Mathf.Min(150, Mathf.CeilToInt(yorungeSuresi / dt));
        cizgi.positionCount = adim + 1;
        int n = 0;
        cizgi.SetPosition(n++, p);
        bool vurdu = false;
        RaycastHit vurus = default;
        for (int i = 0; i < adim; i++)
        {
            v += Physics.gravity * dt;
            v *= 1f / (1f + havaDirenci * dt);
            Vector3 d = v * dt;
            if (Physics.SphereCast(p, bombaYaricapi, d.normalized, out vurus, d.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !Oyuncunun(vurus.collider))
            {
                cizgi.SetPosition(n++, p + d.normalized * vurus.distance);
                vurdu = true;
                break;
            }
            p += d;
            cizgi.SetPosition(n++, p);
        }
        cizgi.positionCount = n;
        cizgi.enabled = true;

        hedefHalkasi.enabled = alanHalkasi.enabled = vurdu;
        if (vurdu)
        {
            HalkaCiz(hedefHalkasi, vurus.point, vurus.normal, 0.3f, false);
            HalkaCiz(alanHalkasi, vurus.point, vurus.normal, patlamaAlani, true);
        }
    }

    // zemineOturt: buyuk halkanin her noktasi alttaki yuzeye indirilir (kaldirim, tumsek).
    static void HalkaCiz(LineRenderer lr, Vector3 merkez, Vector3 normal, float yaricap, bool zemineOturt)
    {
        Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.forward).normalized;
        Vector3 w = Vector3.Cross(normal, u);
        for (int i = 0; i < HalkaNokta; i++)
        {
            float a = i * Mathf.PI * 2f / HalkaNokta;
            Vector3 p = merkez + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * yaricap;
            if (zemineOturt && Physics.Raycast(p + normal * 1.5f, -normal, out RaycastHit h, 3f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
            lr.SetPosition(i, p + normal * 0.04f);
        }
    }

    // ---- patlama sarsintisi (Granate cagirir): oyuncu ne kadar yakinsa kamera o kadar sarsilir

    public void PatlamaSarsintisi(Vector3 konum)
    {
        if (kameraTakip == null || kamera == null) return;
        float yakinlik = Mathf.Clamp01(1f - Vector3.Distance(konum, kamera.position) / sarsintiMenzili);
        float guc = sarsintiGucu * yakinlik * yakinlik;
        if (guc < 0.004f) return;
        if (sarsinti != null) StopCoroutine(sarsinti);
        sarsinti = StartCoroutine(Sarsinti(guc));
    }

    IEnumerator Sarsinti(float guc)
    {
        float t = 0f, tohum = Random.value * 100f;
        while (t < sarsintiSuresi)
        {
            // sonda zarf sifira iner: baska bir sarsinti (Pompali) bu ani kaydetse bile kamera kayik kalmaz
            float zarf = Mathf.Exp(-4f * t / sarsintiSuresi) * (1f - t / sarsintiSuresi);
            float x = Mathf.PerlinNoise(tohum, t * 22f) * 2f - 1f;
            float y = Mathf.PerlinNoise(tohum + 17f, t * 22f) * 2f - 1f;
            kameraTakip.ShoulderOffset = kameraDinlenme + new Vector3(x, y, 0f) * (guc * zarf);
            t += Time.deltaTime;
            yield return null;
        }
        kameraTakip.ShoulderOffset = kameraDinlenme;
        sarsinti = null;
    }
}
