using System.Collections.Generic;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

// sniper: dürbün, nefes, sürgü ritmi, delip geçen mermi
public class Sniper : SilahTemel
{
    [Header("Sekme (Spread)")]
    [Tooltip("Durbunsuz (kalcadan) atis sapmasi, derece (14.11: 1.2 -> 4; nisan almadan cok kolay vuruluyordu). 30 m'de +-2 m.")]
    public float unscopedSpread = 4f;
    [Tooltip("Durbune yeni girmisken sapma; durbun oturunca (durbunOturma sn) sifira iner.")]
    public float scopedSpread = 0.15f;
    public float durbunOturma = 0.35f;

    [Header("Hareket Cezasi")]
    [Tooltip("Baslangic degerleri - Play modunda dene, scope'lu haldeki ceza kapali haline gore ORANTILI olarak daha agir olmali")]
    public FirstPersonController playerController;
    public float unscopedHareketCezasi = 3f;
    // dürbün kapalıyken kalçadan atışın sapması (nişangâh çizgileri); dürbünde nişangâh gizli
    public override float GorunenSapma => Scope != null && Scope.activeSelf ? 0f : unscopedSpread + unscopedHareketCezasi * HareketPayi();
    public float scopedHareketCezasi = 0.9f;

    [Header("Durbun")]
    public GameObject Scope;
    public GameObject Crosshair;
    public Vector2 Yakınlık;
    [Tooltip("Durbun sensor yuksekligi: 90 = yaklasik 3.75x (normal 24).")]
    public float durbunSensoru = 90f;
    [Tooltip("Durbune giris suresi (sn); cikis aninda.")]
    public float zoomSuresi = 0.12f;
    [Tooltip("Durbunde nisan kalkisi bu kadari: hedef camdan cikmasin, vurusu gor.")]
    public float durbunTepmesi = 0.75f;
    [Tooltip("Atista durbun cercevesi sarsilir: gorsel sarsma derecesi basina piksel.")]
    public float cerceveSarsmasi = 12f;

    [Header("El Sallantisi (durbunde)")]
    [Tooltip("Durbune girince, durup oturunca, yururken ve nefes tutarken sallanti carpani.")]
    public float girisSallantisi = 1f;
    public float oturmusSallanti = 0.6f;
    public float yuruyusSallantisi = 1.6f;
    public float nefesSallantisi = 0.15f;
    [Tooltip("Shift ile nefes tutma suresi (sn), bitince titreme suresi (sn).")]
    public float nefesSuresi = 4f;
    public float nefesCezasi = 1.5f;

    [Header("Delip Gecme")]
    [Tooltip("Mermi bu kadar zombiyi daha delip gecer; her delikte gucu bu orana iner.")]
    public int delmeSayisi = 1;
    [Range(0.1f, 1f)] public float delmeGucu = 0.75f;

    [Header("Surgu")]
    [Tooltip("Atistan sonra animasyon hizi: once tepmeyi tasir, sonra surgu tam ates hazir olmadan kilitlenir.")]
    public bool surguRitmi = true;
    [Tooltip("Surgu anlari (sn): kalkar, acma sesi, geri vurur, kapama sesi, kilitlenir.")]
    public float[] surguZamanlari = { 0.82f, 0.97f, 1.15f, 1.215f, 1.31f };
    [Range(0f, 1f)] public float surguSesi = 0.4f;

    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 2.4f, dikeyRastgele = 0.3f, yatay = 0.25f, toparlanma = 0.9f, darbe = 0.7f, darbeYatma = 0.9f,
        kameraVurusSuresi = 0.03f, kameraToparlanmaSuresi = 0.08f, kameraGecikme = 0.08f, fovVurus = 1.6f, konumVurus = 0.03f,
        geri = 0.04f, yukari = 0.008f, aci = 4f, yanAci = 0.3f, yatma = 1.2f, vurusSuresi = 0.035f, oturmaSuresi = 0.42f, sekme = 0.18f,
        merkez = new Vector3(0.275f, -0.293f, 0.215f),
        namluBoyu = 1.25f, izAraligi = 1, izBoyu = 0.55f,
    };
    protected override GeriTepme Tepme => tepme;
    protected override float SesPerdeSapmasi => 0.02f;
    protected override float SesPerdesi => 0.9f;
    protected override float SesBaslangici => 0.032f;
    protected override float YansimaSesi => 0.3f;
    protected override float YatmaYonu => 1f;
    protected override float IzHizi => 850f;
    protected override float AtesTamponu => 0.2f;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 16f, kafaSavrulma = 18f, itme = 0.2f, olumItmesi = 0.6f, olumSavrulma = 22f,
        sendeleme = 0.35f, sendelemeHizi = 0.3f, donma = 0.06f, durdurma = 0.045f, kafaDurdurma = 0.07f, isaretAgirligi = 1f,
    };
    public override VurusHissi Vurus => vurus;

    // dürbünün o anki büyütmesi (1 = normal); fare hassasiyeti buna göre düşüyor (magnum nişanı da yazıyor)
    public static float ZoomOrani { get; set; } = 1f;
    public static float AzamiZoom { get; private set; } = 3.75f;
    // test aracı için: batch modda fare yok, dürbünü bu tutuyor
    [System.NonSerialized] public static bool TestNisan;

    float zoomU, tamZoomZamani = -1f;
    bool durbunIstendi;
    CinemachineBasicMultiChannelPerlin sallanti;
    float tabanSallanti = -1f, sallantiCarpani = 1f;
    float nefesKalan, nefesCezaBitis = -1f;
    bool nefesTutuluyor;
    // 12.12 nefes sesi okur: tutuluyor mu, ceza sürüyor mu
    public bool NefesTutuluyor => isActiveAndEnabled && nefesTutuluyor;
    public bool NefesCezada => isActiveAndEnabled && Time.time < nefesCezaBitis;
    // 15.12 nefes sesi okur: dürbün açık mı (açılırken nefes yerleşir)
    public bool DurbunIstendi => isActiveAndEnabled && durbunIstendi;
    float atisZamani = -10f;
    int surguAdimi = 99;
    CharacterController oyuncuGovde;
    readonly List<RaycastHit> isabetler = new List<RaycastHit>();
    readonly HashSet<Dusman> delinen = new HashSet<Dusman>();

    // dürbün görüntüsü: içteki resim, kenar dolguları, atış gölgesi, nefes çubuğu
    RectTransform cerceve, resim, golge, nefesCubugu;
    Image nefesDolgu;
    CanvasGroup cerceveGrubu;
    TextMeshProUGUI ipucu;
    Vector2 resimTaban;
    float ipucuBitis;
    static int ipucuSayisi;
    int kameraMaskesi = -1;

    protected override void Start()
    {
        base.Start();
        if (benimCam != null) kameraMaskesi = benimCam.cullingMask;
        Yakınlık = benimCam.sensorSize;
        AzamiZoom = Yakınlık.y > 0.01f ? durbunSensoru / Yakınlık.y : 3.75f;
        nefesKalan = nefesSuresi;
        var sanal = FindObjectOfType<CinemachineVirtualCamera>();
        if (sanal != null) sallanti = sanal.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
        if (sallanti != null) tabanSallanti = sallanti.m_AmplitudeGain;
        DurbunGorseliKur();
    }

    // dolum sesi animasyonla baştan: sürgü açılır, kovan düşer, mermiler basılır, sürgü kapanır.
    // eski kar98 sesi 3.08. sn'deki olayda başlıyordu, sürgü açılışı sessiz kalıyordu; olay artık çalan sesi yeniden başlatmaz
    static AudioClip dolumKlibi;

    protected override void SarjorSesiBaslat()
    {
        if (dolumKlibi == null) dolumKlibi = Resources.Load<AudioClip>("Silah/sniper_dolum");
        if (dolumKlibi == null || sarjorSesi == null || !silahAktif) return;
        sarjorSesi.clip = dolumKlibi;
        sarjorSesi.volume = SarjorDuzeyi(dolumKlibi);
        sarjorSesi.Play();
    }

    public override void SilahaGec()
    {
        base.SilahaGec();
        if (Animatorum != null) Animatorum.speed = 1f;
    }

    public override void SilahiBirak()
    {
        silahAktif = false;
        surguAdimi = 99;
        if (Animatorum != null) Animatorum.speed = 1f;
        if (Scope != null && (Scope.activeSelf || zoomU > 0f))
        {
            Nisan(false);
        }

        base.SilahiBirak();
    }

    protected override void EkGirdi(bool durdu)
    {
        bool istenen = !durdu && !ElMesgul && (Input.GetMouseButton(1) || TestNisan);
        // son mermi kamerası oyuncu kamerasının maskesini saklayıp bitince geri veriyor: o sürerken dürbün açılıp kapanmasın (maske bozuluyor)
        if (Scope.activeSelf != istenen && !SonVurusKamerasi.Suruyor) Nisan(istenen);
        ZoomIlerlet();
        Sallanti(durdu);
        Surgu();
        SurguRitmi();
    }

    void Nisan(bool durum)
    {
        Scope.SetActive(durum);
        Crosshair.SetActive(!durum);
        Animatorum.SetBool("Zoom", durum);
        durbunIstendi = durum;
        tamZoomZamani = -1f;
        // dürbünde sadece sniper modeli (ZoomLayer) gizlensin; eski ~(1 - 7) yanlışlıkla UI dahil çoğu katmanı gizliyordu
        int zoomKatmani = LayerMask.NameToLayer("ZoomLayer");
        if (zoomKatmani < 0) zoomKatmani = 6;
        benimCam.cullingMask = durum ? kameraMaskesi & ~(1 << zoomKatmani) : kameraMaskesi;
        if (durum)
        {
            sallantiCarpani = girisSallantisi;
            if (ipucuSayisi < 3 && ipucu != null) { ipucuSayisi++; ipucuBitis = Time.unscaledTime + 3f; }
        }
        // silah bırakılınca bekletmeden normale dön
        if (!durum && !silahAktif) { zoomU = 0f; SensorUygula(); }
    }

    // zoom anında değil, kısa bir kayışla: girişte yavaşlayarak oturuyor
    void ZoomIlerlet()
    {
        float hedef = durbunIstendi ? 1f : 0f;
        if (Mathf.Approximately(zoomU, hedef))
        {
            if (durbunIstendi && tamZoomZamani < 0f) tamZoomZamani = Time.time;
            return;
        }
        // çıkış anında: çerçeve kapanınca büyütülmüş çıplak görüntü kalmasın; duraklatmada da zaman akmıyor
        zoomU = !durbunIstendi || Time.timeScale < 0.01f ? hedef : Mathf.MoveTowards(zoomU, hedef, Time.deltaTime / Mathf.Max(0.01f, zoomSuresi));
        SensorUygula();
    }

    float ZoomEgri => 1f - (1f - zoomU) * (1f - zoomU) * (1f - zoomU);

    void SensorUygula()
    {
        float e = ZoomEgri;
        float y = Mathf.Lerp(Yakınlık.y, durbunSensoru, e);
        benimCam.sensorSize = new Vector2(Yakınlık.x, y);
        ZoomOrani = Yakınlık.y > 0.01f ? y / Yakınlık.y : 1f;
        SallantiYaz();
        // dürbün görüntüsü açılırken biraz büyükten oturuyor
        if (cerceveGrubu != null) cerceveGrubu.alpha = Mathf.Clamp01(zoomU * 2f);
        if (cerceve != null) cerceve.localScale = Vector3.one * (Mathf.Lerp(1.12f, 1f, e) * cerceveTelafi);
    }

    // el sallantısı: ekranda normal görüşle aynı hız, dürbün oturunca azalır, yürürken ve nefes bitince artar
    void Sallanti(bool durdu)
    {
        if (!durbunIstendi || durdu)
        {
            nefesTutuluyor = false;
            nefesKalan = Mathf.Min(nefesSuresi, nefesKalan + Time.unscaledDeltaTime);
            NefesCiz();
            return;
        }
        float dt = Time.deltaTime;
        bool hareketli = HareketPayi() > 0.2f;
        bool cezali = Time.time < nefesCezaBitis;
        nefesTutuluyor = Input.GetKey(KeyCode.LeftShift) && !hareketli && !cezali && nefesKalan > 0f;
        if (nefesTutuluyor)
        {
            nefesKalan -= dt;
            if (nefesKalan <= 0f) { nefesKalan = 0f; nefesCezaBitis = Time.time + nefesCezasi; }
        }
        else if (!cezali) nefesKalan = Mathf.Min(nefesSuresi, nefesKalan + dt);

        float hedef = cezali ? 2f : nefesTutuluyor ? nefesSallantisi : hareketli ? yuruyusSallantisi
                    : (tamZoomZamani > 0f && Time.time - tamZoomZamani > 0.4f ? oturmusSallanti : girisSallantisi);
        float tau = nefesTutuluyor ? 0.15f : hareketli ? 0.2f : 0.35f;
        sallantiCarpani = Mathf.Lerp(sallantiCarpani, hedef, 1f - Mathf.Exp(-dt / tau));
        SallantiYaz();
        NefesCiz();
    }

    void SallantiYaz()
    {
        if (sallanti == null || tabanSallanti < 0f) return;
        float durbunde = tabanSallanti * (Yakınlık.y / Mathf.Max(1f, durbunSensoru)) * sallantiCarpani;
        sallanti.m_AmplitudeGain = Mathf.Lerp(tabanSallanti, durbunde, ZoomEgri);
    }

    // sniper eldeyken ortadaki artı yerine nokta
    static Sprite noktaResmi;
    Image nisanResmi;
    Sprite artiResmi;
    bool noktaAcik;

    void NoktaUygula(bool ac)
    {
        if (ac == noktaAcik || Crosshair == null) return;
        if (nisanResmi == null)
        {
            nisanResmi = Crosshair.GetComponent<Image>();
            if (nisanResmi == null) return;
            artiResmi = nisanResmi.sprite;
        }
        if (ac && noktaResmi == null) noktaResmi = NoktaUret();
        nisanResmi.sprite = ac ? noktaResmi : artiResmi;
        noktaAcik = ac;
    }

    // beyaz nokta, ince koyu kenar: açık duvarda da seçilsin
    static Sprite NoktaUret()
    {
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var p = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float ic = Mathf.Clamp01(4.2f - r);
                float dis = Mathf.Clamp01(6.2f - r) * 0.55f;
                float a = ic + dis * (1f - ic);
                p[y * n + x] = new Color(ic, ic, ic, a);
            }
        t.SetPixels(p);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    void OnDisable()
    {
        NoktaUygula(false);
        ZoomOrani = 1f;
        if (sallanti != null && tabanSallanti >= 0f) sallanti.m_AmplitudeGain = tabanSallanti;
    }

    // atıştan sonra animasyon önce tepmeyi taşıyor, sürgü tam hazır olmadan kilitleniyor
    void SurguRitmi()
    {
        if (Animatorum == null || !Animatorum.isInitialized) return;
        float hiz = 1f;
        if (surguRitmi && Animatorum.GetCurrentAnimatorStateInfo(0).IsName("AtesEt"))
        {
            float t = Time.time - atisZamani;
            hiz = t < 0.2f ? 1f : t < 0.8f ? 0.08f : 0.78f;
        }
        if (!Mathf.Approximately(Animatorum.speed, hiz)) Animatorum.speed = hiz;
    }

    // sürgü: kalkar, açılır (ses), geri vurur, kapanır (ses), kilitlenir (tok + omuza itme)
    void Surgu()
    {
        if (surguZamanlari == null || surguAdimi >= surguZamanlari.Length) return;
        // şarjör değişiyorsa sürgü sesleri onun üstünde çalmasın
        if (SarjorDegisiyor) { surguAdimi = 99; return; }
        float t = Time.time - atisZamani;
        if (t < surguZamanlari[surguAdimi]) return;
        SesKutuphanesi k = SesKutuphanesi.Al();
        var kamera = KameraTepmesi.Instance;
        switch (surguAdimi)
        {
            case 0: if (kamera != null) kamera.Titret(0f, 0.4f); break;
            case 1: if (k != null) SesCalar.Cal2B(k.surguAc, surguSesi); break;
            case 2: if (kamera != null) kamera.Titret(-0.25f, 0.2f); break;
            case 3: if (k != null) SesCalar.Cal2B(k.surguKapa, surguSesi); break;
            case 4:
                if (kamera != null) { kamera.Titret(0.35f, 0.3f); kamera.Vur(0f, 0.006f, 0f); }
                break;
        }
        surguAdimi++;
    }

    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        Vector2 k = base.TepmeYonu(seri, t);
        return Scope != null && Scope.activeSelf ? k * durbunTepmesi : k;
    }

    public override void AtesEt()
    {
        // dolumun sonunda kilit açılınca ateş edilirse sürgü kapanma sesi atıştan sonra çalmasın
        if (sarjorSesi != null && sarjorSesi.isPlaying && sarjorSesi.clip == dolumKlibi) sarjorSesi.Stop();
        AtesBaslat(true);
        atisZamani = Time.time;
        surguAdimi = kalanMermi > 0 ? 0 : 99;
        // atış sallantıyı biraz uyandırıyor, dürbün geri tepiyor
        sallantiCarpani = Mathf.Max(sallantiCarpani, 1.2f);
        golgeZamani = Time.time;
        golgeKayma = new Vector2(Random.Range(-6f, 6f), 24f);

        float hareket = HareketPayi();
        bool scopeAcik = Scope.activeSelf;
        float currentSpread;
        if (scopeAcik)
        {
            // dürbün oturunca nişan tam isabet; yeni girmişken biraz sapar
            float oturdu = tamZoomZamani < 0f ? 0f : Mathf.Clamp01((Time.time - tamZoomZamani) / Mathf.Max(0.01f, durbunOturma));
            currentSpread = Mathf.Lerp(scopedSpread, 0f, oturdu) + scopedHareketCezasi * hareket;
        }
        else currentSpread = unscopedSpread + unscopedHareketCezasi * hareket;

        DelenAtis(SapmaliYon(currentSpread));
    }

    // test: o anki sapma (derece)
    public float TestSapma(bool scopeAcik, float hareket)
    {
        if (scopeAcik) return scopedSpread + scopedHareketCezasi * hareket;
        return unscopedSpread + unscopedHareketCezasi * hareket;
    }

    // tuşa dokununca değil, gerçekten yürürken sapar (havada tam)
    float HareketPayi()
    {
        if (playerController == null) return 1f;
        if (oyuncuGovde == null) oyuncuGovde = playerController.GetComponent<CharacterController>();
        if (oyuncuGovde == null) return playerController.IsMoving ? 1f : 0f;
        if (!playerController.Grounded) return 1f;
        Vector3 v = oyuncuGovde.velocity;
        v.y = 0f;
        float oran = v.magnitude / Mathf.Max(0.1f, playerController.MoveSpeed);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, oran));
    }

    // mermi zombiyi delip arkasındakine de gider; duvarda durur
    void DelenAtis(Vector3 yon)
    {
        Vector3 kaynak = benimCam.transform.position;
        isabetler.Clear();
        isabetler.AddRange(Physics.RaycastAll(kaynak, yon, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
        isabetler.Sort((a, b) => a.distance.CompareTo(b.distance));
        delinen.Clear();

        float pay = 1f;
        int olen = 0, canli = 0;
        Vector3 son = kaynak + yon * menzil;
        foreach (RaycastHit hit in isabetler)
        {
            // kapsül ve uzuv isabet kutuları aynı zombi: bir kez sayılır
            Dusman d = hit.collider.GetComponentInParent<Dusman>();
            if (d != null && !delinen.Add(d)) continue;
            bool canliydi = d != null && !d.OlduMu;
            bool zombi = IsabetIsle(hit, kaynak, yon, pay);
            if (canliydi && d.OlduMu) olen++;
            son = hit.point;
            if (!zombi) break;
            // 25.11: ceset mermiyi tüketmez (arkadaki canlıya %75 gidiyor, delme hakkı cesette bitiyordu)
            if (!canliydi) continue;
            if (++canli > delmeSayisi) break;
            pay *= delmeGucu;
        }
        // tek mermiyle iki zombi: zaman biraz daha uzun ağırlaşıyor
        if (olen >= 2) ZamanDurdurma.Baslat(0.09f, 0.1f);
        IzCiz(son);
        KovanCikar(Olu_Kovan_Point, yon);
    }

    // ---- dürbün görüntüsü
    float golgeZamani = -10f;
    Vector2 golgeKayma;
    float cerceveTelafi = 1f;
    static Sprite golgeResmi, beyaz;

    void DurbunGorseliKur()
    {
        if (Scope == null) return;
        cerceve = Scope.transform as RectTransform;
        if (cerceve == null) return;
        // oyun içi tuval küçük çiziliyor; dürbün eski boyunda tam ekran kalsın
        cerceveTelafi = TuvalOlcegi.Telafi(cerceve);
        cerceveGrubu = Scope.GetComponent<CanvasGroup>();
        if (cerceveGrubu == null) cerceveGrubu = Scope.AddComponent<CanvasGroup>();
        cerceveGrubu.blocksRaycasts = false;
        Image ic = Scope.GetComponentInChildren<Image>(true);
        if (ic == null) return;
        resim = ic.rectTransform;
        resimTaban = resim.anchoredPosition;
        // resim tam ekran genişliğinde: kayınca ya da geniş ekranda kenarda dünya görünmesin
        Dolgu(resim, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(3000f, 0f));
        Dolgu(resim, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(3000f, 0f));
        Dolgu(resim, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(6000f, 2000f));
        Dolgu(resim, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(6000f, 2000f));

        // atış gölgesi: göz merceğe çarpıp geri çekiliyor, kenarda siyah hilal
        golge = YeniResim("AtisGolgesi", cerceve, GolgeResmi(), Color.black);
        golge.anchorMin = golge.anchorMax = new Vector2(0.5f, 0.5f);
        golge.sizeDelta = new Vector2(1180f, 1180f);
        golge.SetAsLastSibling();

        nefesCubugu = YeniResim("NefesCubugu", cerceve, Beyaz(), new Color(1f, 1f, 1f, 0.18f));
        nefesCubugu.anchorMin = nefesCubugu.anchorMax = new Vector2(0.5f, 0.5f);
        nefesCubugu.anchoredPosition = new Vector2(0f, -150f);
        nefesCubugu.sizeDelta = new Vector2(160f, 4f);
        RectTransform dolgu = YeniResim("Dolgu", nefesCubugu, Beyaz(), new Color(1f, 1f, 1f, 0.7f));
        dolgu.anchorMin = new Vector2(0f, 0f);
        dolgu.anchorMax = new Vector2(1f, 1f);
        dolgu.pivot = new Vector2(0f, 0.5f);
        dolgu.offsetMin = dolgu.offsetMax = Vector2.zero;
        nefesDolgu = dolgu.GetComponent<Image>();
        nefesCubugu.gameObject.SetActive(false);

        var gm = GameManager.Instance;
        var ipucuGo = new GameObject("NefesIpucu", typeof(RectTransform));
        ipucuGo.layer = Scope.layer;
        ipucu = ipucuGo.AddComponent<TextMeshProUGUI>();
        ipucu.rectTransform.SetParent(cerceve, false);
        ipucu.rectTransform.anchorMin = ipucu.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ipucu.rectTransform.anchoredPosition = new Vector2(0f, -185f);
        ipucu.rectTransform.sizeDelta = new Vector2(500f, 30f);
        if (gm != null && gm.EnemyCounter != null) ipucu.font = gm.EnemyCounter.font;
        ipucu.fontSize = 18f;
        ipucu.characterSpacing = 6f;
        ipucu.alignment = TextAlignmentOptions.Center;
        ipucu.raycastTarget = false;
        ipucu.text = Dil.T("SHIFT  NEFES TUT");
        ipucu.color = Color.clear;
    }

    void Dolgu(RectTransform ust, Vector2 min, Vector2 max, Vector2 pivot, Vector2 boyut)
    {
        RectTransform rt = YeniResim("KenarDolgu", ust, Beyaz(), Color.black);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = boyut;
    }

    static RectTransform YeniResim(string ad, Transform ust, Sprite sprite, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform));
        go.layer = ust.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = renk;
        img.raycastTarget = false;
        return rt;
    }

    static Sprite Beyaz()
    {
        if (beyaz != null) return beyaz;
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var p = new Color[16];
        for (int i = 0; i < 16; i++) p[i] = Color.white;
        t.SetPixels(p);
        t.Apply();
        beyaz = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        return beyaz;
    }

    // ortası şeffaf daire (yarıçap yarı boyun %78'i), dışı siyah
    static Sprite GolgeResmi()
    {
        if (golgeResmi != null) return golgeResmi;
        const int n = 256;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var p = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                p[y * n + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 0.81f, r)));
            }
        t.SetPixels(p);
        t.Apply();
        golgeResmi = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return golgeResmi;
    }

    // dürbün görüntüsü: atışta geri teper, gölge hilali kayıp kaybolur; nefes çubuğu
    protected override void LateUpdate()
    {
        base.LateUpdate();
        NoktaUygula(silahAktif);
        if (resim == null) return;
        bool acik = Scope.activeSelf;
        float t = Time.time - golgeZamani;
        // kritik sönümlü dönüş: 1 -> 0
        float k = t < 0f ? 0f : (1f + 16f * t) * Mathf.Exp(-16f * t);
        float kr = t < 0f ? 0f : (1f + 20f * t) * Mathf.Exp(-20f * t);
        Vector3 d = acik && KameraTepmesi.Instance != null ? KameraTepmesi.Instance.Darbe : Vector3.zero;
        // resim çoğu sahnede çerçevenin kendisi: küçük tuvalde kayma ve ölçek eski ekran boyunda kalsın
        float tel = resim == cerceve ? cerceveTelafi : 1f;
        resim.anchoredPosition = resimTaban + ((acik ? new Vector2(golgeKayma.x * 0.4f, 14f) * kr : Vector2.zero) + new Vector2(-d.y, d.x) * cerceveSarsmasi) * tel;
        resim.localScale = Vector3.one * ((acik ? 1f + 0.03f * kr : 1f) * tel);
        if (golge != null)
        {
            golge.sizeDelta = Vector2.one * (1180f - 200f * k);
            golge.anchoredPosition = golgeKayma * k;
        }
        if (ipucu != null)
        {
            float kalan = ipucuBitis - Time.unscaledTime;
            ipucu.color = new Color(1f, 1f, 1f, acik ? Mathf.Clamp01(kalan) * 0.55f : 0f);
        }
    }

    void NefesCiz()
    {
        if (nefesCubugu == null) return;
        bool cezali = Time.time < nefesCezaBitis;
        bool goster = durbunIstendi && (nefesTutuluyor || cezali || nefesKalan < nefesSuresi - 0.01f);
        if (nefesCubugu.gameObject.activeSelf != goster) nefesCubugu.gameObject.SetActive(goster);
        if (!goster) return;
        var rt = nefesDolgu.rectTransform;
        rt.anchorMax = new Vector2(Mathf.Clamp01(nefesKalan / Mathf.Max(0.01f, nefesSuresi)), 1f);
        nefesDolgu.color = cezali ? new Color(1f, 0.35f, 0.3f, 0.8f) : new Color(1f, 1f, 1f, nefesTutuluyor ? 0.85f : 0.45f);
    }
}
