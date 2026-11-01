using System.Collections;
using UnityEngine;

// enes_baba gibi boss zombilerin prefabina, Dusman.cs'in YANINA eklenir.
// Ekranin ustunde isimli can bari, giris sahnesi (yere vurup kukreme),
// agir isabetlerde ust govde sarsilmasi ve giris/olum duyurulari.
// Ofke (can yariya inince kukreyip kosma) icin ayni prefabda
// CiglikliKosucu kullaniliyor - burada tekrar yazilmadi.
[RequireComponent(typeof(Dusman))]
public class BossZombi : MonoBehaviour
{
    public string bossAdi = "ENES_BABA";

    [Header("Giris")]
    [Tooltip("Animator'daki giris trigger'i. Bos = giris animasyonu yok.")]
    public string girisTetikleyici = "Giris";
    [Tooltip("Giris animasyonu boyunca yerinde durma suresi (saniye).")]
    public float girisSuresi = 2.8f;

    [Header("Darbe Tepkisi")]
    [Tooltip("Bu kadar hasar birikince ust govde geri savrulur (Darbe trigger'i).")]
    public float darbeEsigi = 350f;
    public string darbeTetikleyici = "Darbe";

    [Header("Yumruk Sarsintisi")]
    public float sarsintiGucu = 0.12f;
    [Tooltip("Bu mesafeden (metre) uzaktaki oyuncunun kamerasi sarsilmaz.")]
    public float sarsintiMenzili = 30f;
    public float adimSarsintisi = 0.035f;

    [Header("Adim / Darbe Efektleri")]
    [Tooltip("Ayak sesi, yumruk, yere vurma ve dusus sesleri bundan calar (3B ses).")]
    public AudioSource efektSesi;
    public AudioClip adimKlibi;
    public AudioClip darbeKlibi;
    [Tooltip("Dunya uzayinda, kendiliginden yaymayan toz parcacik sistemi.")]
    public ParticleSystem toz;

    Transform solAyak, sagAyak, solEl, sagEl;
    bool solAdim = true;

    Dusman dusman;
    Animator animator;
    GeriBildirimHUD hud;
    float sonCan = -1f;
    float biriken;

    Cinemachine.Cinemachine3rdPersonFollow kameraTakip;
    Vector3 kameraDinlenme;
    Coroutine sarsinti;

    void Start()
    {
        dusman = GetComponent<Dusman>();
        animator = GetComponent<Animator>();
        dusman.CanDegisti += CanDegistiginde;
        dusman.Oldu += Olunce;
        dusman.Vurdu += Vurunca;

        sonCan = dusman.heal;

        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            switch (t.name)
            {
                case "Foot.L": solAyak = t; break;
                case "Foot.R": sagAyak = t; break;
                case "Hand.L": solEl = t; break;
                case "Hand.R": sagEl = t; break;
            }
        }

        // Pompalinin ekran sarsintisiyla ayni kamera bileseni.
        var sanalKamera = FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
        if (sanalKamera != null)
        {
            kameraTakip = sanalKamera.GetCinemachineComponent<Cinemachine.Cinemachine3rdPersonFollow>();
            if (kameraTakip != null) kameraDinlenme = kameraTakip.ShoulderOffset;
        }

        if (GameManager.Instance != null) hud = GameManager.Instance.Hud;
        if (hud != null)
        {
            hud.BossBariGoster(bossAdi);
            hud.Duyur(bossAdi + " GELDI!", 3f);
        }
        SesKutuphanesi kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null) SesCalar.Cal2B(kutuphane.bossGeliyor, 0.9f);

        if (!string.IsNullOrEmpty(girisTetikleyici) && animator != null)
        {
            StartCoroutine(Giris());
        }
    }

    IEnumerator Giris()
    {
        animator.SetTrigger(girisTetikleyici);
        // NavMeshAgent ilk karede henuz NavMesh'e oturmamis olabiliyor.
        yield return null;
        dusman.Durdur(true);
        yield return new WaitForSeconds(girisSuresi);
        if (!dusman.OlduMu && !dusman.SaldiriyorMu) dusman.Durdur(false);
    }

    void OnDestroy()
    {
        // Sarsinti yarida kesilirse kamera kaymis kalmasin.
        if (sarsinti != null && kameraTakip != null) kameraTakip.ShoulderOffset = kameraDinlenme;

        if (dusman != null)
        {
            dusman.CanDegisti -= CanDegistiginde;
            dusman.Oldu -= Olunce;
            dusman.Vurdu -= Vurunca;
        }
    }

    void CanDegistiginde(float guncel, float maksimum)
    {
        if (hud != null && maksimum > 0f) hud.BossCanGuncelle(guncel / maksimum);

        if (sonCan >= 0f && !dusman.OlduMu && animator != null && !string.IsNullOrEmpty(darbeTetikleyici))
        {
            biriken += Mathf.Max(0f, sonCan - guncel);
            if (biriken >= darbeEsigi)
            {
                biriken = 0f;
                animator.SetTrigger(darbeTetikleyici);
            }
        }
        sonCan = guncel;
    }

    // ------------------------------------------------------------ agirlik hissi
    // Animation Event'ler (Unity kurulumu kliplere ekliyor):
    //   Walk/Run -> AdimAt (her ayak basisi), Intro -> YereVur,
    //   Attack -> SaldiriVurusu (Dusman) -> Vurunca, Death -> Dusus.

    void Vurunca()
    {
        Vector3 yumruklar = solEl != null && sagEl != null ? (solEl.position + sagEl.position) * 0.5f : transform.position + transform.forward;
        Toz(yumruklar, 40);
        SesCal(darbeKlibi, 0.95f, 1.05f, 1f);
        Sars(sarsintiGucu, 0.3f);
    }

    public void AdimAt()
    {
        if (dusman != null && dusman.OlduMu) return;
        Transform ayak = solAdim ? solAyak : sagAyak;
        solAdim = !solAdim;
        if (ayak != null) Toz(ayak.position, 8);
        SesCal(adimKlibi, 0.85f, 1.1f, 0.8f);
        Sars(adimSarsintisi, 0.15f);
    }

    public void YereVur()
    {
        Vector3 yumruklar = solEl != null && sagEl != null ? (solEl.position + sagEl.position) * 0.5f : transform.position + transform.forward;
        Toz(yumruklar, 60);
        SesCal(darbeKlibi, 0.8f, 0.9f, 1f);
        Sars(sarsintiGucu * 1.4f, 0.45f);
    }

    public void Dusus()
    {
        Toz(transform.position + transform.forward * 1.2f, 70);
        SesCal(darbeKlibi, 0.65f, 0.7f, 1f);
        Sars(sarsintiGucu * 1.2f, 0.5f);
    }

    void Toz(Vector3 konum, int adet)
    {
        if (toz == null) return;
        konum.y = transform.position.y + 0.05f; // yerden kalksin
        var p = new ParticleSystem.EmitParams { position = konum, applyShapeToPosition = true };
        toz.Emit(p, adet);
    }

    void SesCal(AudioClip klip, float minPerde, float maxPerde, float ses)
    {
        if (efektSesi == null || klip == null) return;
        efektSesi.pitch = Random.Range(minPerde, maxPerde);
        efektSesi.PlayOneShot(klip, ses);
    }

    // Oyuncu ne kadar yakinsa kamera o kadar sarsilir.
    void Sars(float azamiGuc, float sure)
    {
        if (kameraTakip == null) return;
        float mesafe = Vector3.Distance(transform.position, Camera.main != null ? Camera.main.transform.position : transform.position);
        float guc = Mathf.Lerp(azamiGuc, 0f, mesafe / sarsintiMenzili);
        if (guc > 0.003f)
        {
            if (sarsinti != null) StopCoroutine(sarsinti);
            sarsinti = StartCoroutine(Sarsinti(sure, guc));
        }
    }

    IEnumerator Sarsinti(float sure, float guc)
    {
        float t = 0f;
        while (t < sure)
        {
            float k = guc * (1f - t / sure);
            kameraTakip.ShoulderOffset = kameraDinlenme + new Vector3(Random.Range(-k, k), Random.Range(-k, k), 0f);
            t += Time.deltaTime;
            yield return null;
        }
        kameraTakip.ShoulderOffset = kameraDinlenme;
        sarsinti = null;
    }

    void Olunce()
    {
        if (hud == null) return;
        hud.BossBariGizle();
        hud.Duyur(dusman.heal <= 0f ? bossAdi + " YENILDI!" : bossAdi + " SAVUNMAYI EZDI!", 3f);
    }
}
