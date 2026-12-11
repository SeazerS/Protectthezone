using System.Collections;
using UnityEngine;

// boss: can barı, giriş animasyonu, duyurular
[RequireComponent(typeof(Dusman))]
public class BossZombi : MonoBehaviour
{
    public string bossAdi = "CELLAT";

    [Header("Giris")]
    [Tooltip("Animator'daki giris trigger'i. Bos = giris animasyonu yok.")]
    public string girisTetikleyici = "Giris";
    [Tooltip("Giris animasyonu boyunca yerinde durma suresi (saniye).")]
    public float girisSuresi = 2.8f;

    [Header("Giris Sinematigi (BossGirisi)")]
    [Tooltip("Ad kartinda adin altindaki unvan.")]
    public string unvan = "KARANTİNANIN İNFAZCISI";
    [Tooltip("Yakin cekimde soyledigi soz. Ses Resources/BossGirisi/boss_soz; yaziyi degistirirsen ses ayni kalir.")]
    public string soz = "SON IŞIK DA SÖNECEK.";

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

        var sanalKamera = FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
        if (sanalKamera != null)
        {
            kameraTakip = sanalKamera.GetCinemachineComponent<Cinemachine.Cinemachine3rdPersonFollow>();
            if (kameraTakip != null) kameraDinlenme = kameraTakip.ShoulderOffset;
        }

        if (GameManager.Instance != null) hud = GameManager.Instance.Hud;

        // belli aralıkla kükrer, korku yayar (20.11)
        if (GetComponent<BossKukremesi>() == null) gameObject.AddComponent<BossKukremesi>();
        // evre çentiğinde birkaç saniye sersemler (24.11)
        sersem = GetComponent<BossSersemleme>();
        if (sersem == null) sersem = gameObject.AddComponent<BossSersemleme>();

        // hava kararır, sis kızarır; sinematik gece inince başlar
        BossAtmosferi.Baslat(dusman);

        // kamera boss'u gösterir; duyuru, can barı ve yürüyüş sinematiğin sonunda
        if (BossGirisi.Hazirla(this, SinematikBitti)) return;

        Duyur();
        SesKutuphanesi kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null) SesCalar.Cal2B(kutuphane.bossGeliyor, 0.9f);

        if (!string.IsNullOrEmpty(girisTetikleyici) && animator != null)
        {
            StartCoroutine(Giris());
        }
        else Serbest = true;
    }

    // giriş sinematiği / animasyonu bitti, sahada yürüyor (kükreme sayacı buradan başlar)
    public bool Serbest { get; private set; }

    void Duyur()
    {
        if (hud == null) return;
        hud.BossBariGoster(Dil.T(bossAdi));
        // bar %100 / EVRE 1 açılıyor: sinematik başlamadan yediği hasar da görünsün
        if (dusman != null)
        {
            hud.BossCanGuncelle(dusman.CanOrani);
            hud.BossEvre(Evre);
        }
        hud.Duyur(Dil.T("UYARI"), Dil.F("{0} GELDİ!", Dil.T(bossAdi)), Dil.T("Bombayla ve ağır silahla vur"), "", 3f, true);
    }

    void SinematikBitti()
    {
        if (this == null || dusman == null) return;
        Duyur();
        if (!dusman.OlduMu) StartCoroutine(SerbestBirak());
    }

    // giriş / kükreme bitmeden yürümesin (kayarak gelmesin)
    IEnumerator SerbestBirak()
    {
        float sinir = Time.time + 3f;
        while (!dusman.OlduMu && animator != null && Time.time < sinir)
        {
            AnimatorStateInfo d = animator.GetCurrentAnimatorStateInfo(0);
            if (!d.IsName("Intro") && !d.IsName("Roar") && !animator.IsInTransition(0)) break;
            yield return null;
        }
        if (!dusman.OlduMu && !dusman.SaldiriyorMu) dusman.Durdur(false);
        Serbest = true;
    }

    // giriş animasyonu bitene kadar yerinde bekliyor
    IEnumerator Giris()
    {
        animator.SetTrigger(girisTetikleyici);
        yield return null;
        dusman.Durdur(true);
        yield return new WaitForSeconds(girisSuresi);
        if (!dusman.OlduMu && !dusman.SaldiriyorMu) dusman.Durdur(false);
        Serbest = true;
    }

    void OnDestroy()
    {
        if (sarsinti != null && kameraTakip != null) kameraTakip.ShoulderOffset = Dinlenme;

        if (dusman != null)
        {
            dusman.CanDegisti -= CanDegistiginde;
            dusman.Oldu -= Olunce;
            dusman.Vurdu -= Vurunca;
        }
    }

    // dört evre (14.11 gece, "boss çok kolay ölüyor"): %75 YARALANDI (sürü çağırır, düzenli çağrı başlar), %50 ÖFKE (CiglikliKosucu
    // kükretir, koşturur; yumruk hızlanır ve sertleşir, çağırır), %25 SON GÜÇ (daha da hızlı / sert, çağırır, düzenli çağrı bir fazla).
    // Sayılar ve çağrı aralığı zorluğa göre (Zorluk.bossCagri / bossCagriAraligi).
    [Header("Ofke")]
    [Tooltip("Can yarinin / ceyregin altina inince yumruk animasyonu bu kadar hizlanir.")]
    public float ofkeHizi = 1.25f, sonGucHizi = 1.5f;
    [Tooltip("Yumruk hasari carpani (yarida / ceyrekte).")]
    public float ofkeHasari = 1.3f, sonGucHasari = 1.6f;
    [Tooltip("Yaralandiktan sonra bu kadar saniyede bir suru cagirir; zorlukta aralik varsa (Zorluk.bossCagriAraligi) o kullanilir.")]
    public float cagriAraligi = 30f;
    int cagriAsamasi;
    float tabanHasar = -1f, sonrakiCagri = -1f;
    public int Evre => cagriAsamasi;

    float CagriAraligi() { float a = Zorluk.Simdiki.bossCagriAraligi; return a > 0f ? a : cagriAraligi; }
    static int DuzenliAdet() { int[] c = Zorluk.Simdiki.bossCagri; return c != null && c.Length > 3 ? c[3] : 0; }

    // 24.11 (kullanıcı: "4 çizgi noktasına geldiğinde birkaç saniyelik duraksama, sersemlemiş gibi, ekranda süre, sonra ona göre ilerlesin"):
    // çentiğe inince önce sersemler (BossSersemleme), evrenin işi (sürü, öfke, duyuru, kükreme) sersemlik bitince. Sersemken bir çentik daha
    // geçilirse yeni sersemlik açılmaz; bitince ikisi birden uygulanır
    BossSersemleme sersem;
    int bekleyenAsama;

    void SuruKontrol(float oran)
    {
        int asama = oran < 0.25f ? 3 : oran < 0.5f ? 2 : oran < 0.75f ? 1 : 0;
        if (asama <= Mathf.Max(cagriAsamasi, bekleyenAsama)) return;
        bool yeni = bekleyenAsama <= cagriAsamasi;
        bekleyenAsama = asama;
        if (sersem == null || !yeni) { if (sersem == null) EvreUygula(asama); return; }
        // sendeler, yerinde yalpalar; bar altında geri sayım
        if (animator != null && !string.IsNullOrEmpty(darbeTetikleyici)) animator.SetTrigger(darbeTetikleyici);
        Toz(transform.position + transform.forward * 0.8f, 50);
        SesCal(darbeKlibi, 0.6f, 0.68f, 0.9f);
        Sars(sarsintiGucu * 0.8f, 0.35f);
        if (hud != null) hud.Duyur(Dil.T("FIRSAT"), Dil.F("{0} SERSEMLEDİ", Dil.T(bossAdi)), Dil.F("{0} saniye vuramıyor  ·  ağır silahla yüklen", Mathf.RoundToInt(sersem.Sure * 10f) / 10f), "", 2.2f, true);
        sersem.Baslat(() => EvreUygula(bekleyenAsama));
    }

    void EvreUygula(int asama)
    {
        if (dusman == null || dusman.OlduMu || asama <= cagriAsamasi) return;
        int[] cagri = Zorluk.Simdiki.bossCagri;
        int adet = 0;
        for (int i = cagriAsamasi; i < asama; i++) adet += cagri != null && i < cagri.Length ? cagri[i] : 0;
        cagriAsamasi = asama;
        if (tabanHasar < 0f) tabanHasar = dusman.dusmanPower;
        if (asama >= 2)
        {
            dusman.dusmanPower = tabanHasar * (asama == 2 ? ofkeHasari : sonGucHasari);
            dusman.SaldiriHiziAyarla(asama == 2 ? ofkeHizi : sonGucHizi);
        }
        // yaralandıktan sonra düzenli çağrı
        if (sonrakiCagri < 0f && DuzenliAdet() > 0 && CagriAraligi() > 0f) sonrakiCagri = Time.time + CagriAraligi();
        if (GameManager.Instance != null) GameManager.Instance.SuruCagir(adet, asama == 3);
        // sersemlikten kükreyerek toparlanır (öfke çentiğinde çığlığı CiglikliKosucu atıyor, ikinci kükreme olmasın)
        var ck = GetComponent<CiglikliKosucu>();
        var kk = GetComponent<BossKukremesi>();
        if (kk != null && (ck == null || !ck.Bekliyor)) kk.Zamanla(0.35f);
        if (hud == null) return;
        hud.BossEvre(asama);
        string ad = Dil.T(bossAdi);
        string baslik = asama == 1 ? Dil.F("{0} YARALANDI", ad) : asama == 2 ? Dil.F("{0} ÖFKELENDİ", ad) : Dil.F("{0} SON GÜCÜNÜ TOPLUYOR", ad);
        string alt = Dil.T(asama == 1 ? "Sürüsü peşinden geliyor" : asama == 2 ? "Daha hızlı ve sert vuruyor" : "Çıldırdı: durmadan vuruyor")
                     + (adet > 0 ? "  ·  " + Dil.F("sürüsünü çağırdı: {0} zombi", adet) : "");
        hud.Duyur(Dil.T("UYARI"), baslik, alt, "", 2.5f, true);
    }

    void Update()
    {
        if (sonrakiCagri < 0f || dusman == null || dusman.OlduMu) return;
        // sersemken düzenli çağrı sayacı da bekler
        if (dusman.Sersem) { sonrakiCagri += Time.deltaTime; return; }
        if (Time.time < sonrakiCagri) return;
        sonrakiCagri = Time.time + CagriAraligi();
        int adet = DuzenliAdet() + (cagriAsamasi >= 3 ? 1 : 0);
        if (adet <= 0 || GameManager.Instance == null) return;
        GameManager.Instance.SuruCagir(adet, cagriAsamasi >= 3);
        if (hud != null) hud.Duyur(Dil.T("UYARI"), Dil.F("{0} SÜRÜ ÇAĞIRDI", Dil.T(bossAdi)), Dil.F("{0} zombi daha geliyor", adet), "", 1.6f, true);
    }

    void CanDegistiginde(float guncel, float maksimum)
    {
        if (hud != null && maksimum > 0f) hud.BossCanGuncelle(guncel / maksimum);
        if (maksimum > 0f && guncel > 0f && !dusman.OlduMu) SuruKontrol(guncel / maksimum);

        if (sonCan >= 0f && guncel > 0f && !dusman.OlduMu && animator != null && !string.IsNullOrEmpty(darbeTetikleyici))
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
        if (BossGirisi.Aktif != null) BossGirisi.Aktif.Darbe(0.2f);
    }

    public void YereVur()
    {
        Vector3 yumruklar = solEl != null && sagEl != null ? (solEl.position + sagEl.position) * 0.5f : transform.position + transform.forward;
        Toz(yumruklar, 60);
        SesCal(darbeKlibi, 0.8f, 0.9f, 1f);
        Sars(sarsintiGucu * 1.4f, 0.45f);
        if (BossGirisi.Aktif != null) BossGirisi.Aktif.Darbe(1f, yumruklar);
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
        konum.y = transform.position.y + 0.05f;
        var p = new ParticleSystem.EmitParams { position = konum, applyShapeToPosition = true };
        toz.Emit(p, adet);
    }

    void SesCal(AudioClip klip, float minPerde, float maxPerde, float ses)
    {
        if (efektSesi == null || klip == null) return;
        efektSesi.pitch = Random.Range(minPerde, maxPerde);
        efektSesi.PlayOneShot(klip, ses);
    }

    // oyuncu ne kadar yakınsa o kadar sarsılır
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

    // boss bir patlamanın sarsıntısı sürerken doğunca sarsılmış omzu dinlenme sanıyordu: dinlenme bombacının sahne başında aldığı değer
    Vector3 Dinlenme => BombaAtici.Instance != null && BombaAtici.Instance.KameraDinlenmeVar ? BombaAtici.Instance.KameraDinlenme : kameraDinlenme;

    IEnumerator Sarsinti(float sure, float guc)
    {
        float t = 0f;
        while (t < sure)
        {
            // duraklatma / oyun sonu panelinin arkasında kamera titremesin
            float k = Time.deltaTime > 0f ? guc * (1f - t / sure) : 0f;
            kameraTakip.ShoulderOffset = Dinlenme + new Vector3(Random.Range(-k, k), Random.Range(-k, k), 0f);
            t += Time.deltaTime;
            yield return null;
        }
        kameraTakip.ShoulderOffset = Dinlenme;
        sarsinti = null;
    }

    void Olunce()
    {
        if (hud == null) return;
        hud.BossBariGizle();
        bool yenildi = dusman.heal <= 0f;
        hud.Duyur(Dil.T("BOSS"), Dil.F(yenildi ? "{0} YENİLDİ!" : "{0} SAVUNMAYI EZDİ!", Dil.T(bossAdi)), "", "", 3f, !yenildi);
    }
}
