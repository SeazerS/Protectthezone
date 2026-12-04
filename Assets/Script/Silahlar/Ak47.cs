using System.Collections.Generic;
using UnityEngine;
using StarterAssets;

// keleşe özel: seri atış deseni, sekme, kovanlar
// 02.12 his: her atış kendi kaynağında (önceki atışın kuyruğu kesilmez), sürgü çatı + göğüs vuruşu, seri bitince sokaktan dönen yankı,
// seri uzadıkça kamera titrer, uzun seriden sonra namlu tüter, kovanlar dönerek düşer ve yerde pirinç sesi çıkarır
public class Ak47 : SilahTemel
{
    int kovanSırası;

    [Header("Sekme (Spread)")]
    public FirstPersonController playerController;
    public float minSpread = 0f;
    public float maxSpread = 4f;
    public float spreadPerShot = 0.6f;
    public float spreadRecoverySpeed = 3f;
    public float movementSpreadBonus = 2.5f;
    [Tooltip("Rastgele dagilmanin carpani. Seri atisin asil zorlugu artik kamera kalkisi (namlu tirmanir, fareyle " +
             "asagi cekerek telafi edilir); rastgele dagilma eskisinin bu kadari.")]
    [Range(0f, 1f)] public float dagilmaCarpani = 0.45f;
    float currentSpread;

    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        // 02.12: görsel tepme, görüş açısı / omuz vuruşu ve seri birikimi biraz sert (nişan kalkışı aynı); prefabdaki değerler de bunlar
        dikey = 0.8f, dikeyRastgele = 0.12f, yatay = 0.45f, toparlanma = 0.65f, darbe = 0.14f, darbeYatma = 0.08f,
        fovVurus = 0.15f, konumVurus = 0.006f,
        geri = 0.021f, yukari = 0.003f, aci = 1.3f, yanAci = 0.25f, yatma = 0.5f, vurusSuresi = 0.035f, oturmaSuresi = 0.11f,
        birikimArtisi = 0.12f, birikimGeri = 0.024f, birikimAci = 1.9f,
        namluBoyu = 1f, izAraligi = 2, izBoyu = 0.38f,
    };
    protected override GeriTepme Tepme => tepme;
    float desenTohumu;

    [Header("Vurus Hissi")]
    public VurusHissi vurus = new VurusHissi
    {
        savrulma = 4f, kafaSavrulma = 11f, olumItmesi = 0.4f, olumSavrulma = 15f, isaretAgirligi = 0.3f,
        // 02.12: taramada aynı zombiye 4 ardışık mermi onu sarsar
        seriEsik = 4, seriSavrulma = 7f, seriSendeleme = 0.25f, seriSendelemeHizi = 0.65f,
    };
    public override VurusHissi Vurus => vurus;
    public override float GorunenSapma => (currentSpread + (playerController == null || playerController.IsMoving ? movementSpreadBonus : 0f)) * dagilmaCarpani;

    [Header("Kovan")]
    public GameObject Kovan_Point;
    public GameObject[] Kovan_Prefab;
    [Tooltip("Kovan havuzu (sahnedeki 6 kovan cogaltilir): seride kovan yere inmeden namluya geri isinlanmasin.")]
    public int kovanSayisi = 20;

    [Header("His (02.12)")]
    [Tooltip("Atis sesi bu kadar kaynakta sirayla calar: onceki atisin kuyrugu kesilmez.")]
    public int sesKaynagi = 4;
    [Tooltip("Her atista perde sapmasi (+-).")]
    public float atisPerdeSapmasi = 0.025f;
    [Tooltip("Surgu cati ve goguse vurusun duzeyi (atis sesine gore carpan).")]
    public float mekanikDuzeyi = 1f;
    public float govdeDuzeyi = 1f;
    [Tooltip("Seri bu kadar atisi bulunca bitiste sokak yankisi calar; tam seride tam guc.")]
    public int kuyrukEsigi = 3;
    public int kuyrukTamSeri = 15;
    public float kuyrukDuzeyi = 1f;
    [Tooltip("Seride kamera titresimi: ilk atista ve tam seride (derece, egim ve yatma).")]
    public Vector2 seriTitresimi = new Vector2(0.04f, 0.16f);
    public Vector2 seriYatmasi = new Vector2(0.05f, 0.28f);
    public int titresimTamSeri = 12;
    [Tooltip("Bu kadar atislik seriden sonra namlu tuter (0 = hic).")]
    public int dumanEsigi = 8;

    AudioSource[] atisKaynaklari, katmanlar;
    AudioSource kuyrukKaynak;
    int atisSirasi, katmanSirasi;
    int seri;
    float seriSon = -10f;
    ParticleSystem duman;
    float dumanBas = -10f, dumanSure, dumanGuc;
    CharacterController oyuncuGovde;

    // test için: son seri uzunluğu, çalan yankı sayısı
    public int Seri => seri;
    public static int KuyrukSayisi { get; private set; }

    protected override void Start()
    {
        base.Start();
        KovanHavuzu();
    }

    protected override void EkGirdi(bool durdu)
    {
        if (!Input.GetKey(KeyCode.Mouse0) && !durdu)
        {
            currentSpread = Mathf.Max(currentSpread - spreadRecoverySpeed * Time.deltaTime, minSpread);
        }
        // tetik bırakıldı (ya da mermi bitti): seri sonu
        if (seri > 0 && Time.time - seriSon > SeriAraligi) { SeriBitti(seri); seri = 0; }
        DumanGuncelle();
    }

    public override void SilahiBirak()
    {
        base.SilahiBirak();
        seri = 0;
        dumanBas = -10f;
        DumanGuncelle();
    }

    // bu kadar atışsız geçerse seri bitti (düşük kare hızında iki atış arası uzar)
    float SeriAraligi => Mathf.Max(dısarıdaAtesSıklıgı * 1.35f + 0.01f, dısarıdaAtesSıklıgı + 2.2f * Time.smoothDeltaTime);

    protected override void AtesSonrasi()
    {
        if (Kovan_Prefab == null || Kovan_Prefab.Length == 0) return;

        GameObject kovan = Kovan_Prefab[kovanSırası];
        kovanSırası = (kovanSırası + 1) % Kovan_Prefab.Length;
        if (kovan == null || Kovan_Point == null) return;
        kovan.SetActive(true);
        // dönüşü sıfırla: yere düşmüş kovan eski dönüşüyle rastgele yöne fırlıyordu; mermi ışını da kovana takılmasın
        kovan.transform.SetPositionAndRotation(Kovan_Point.transform.position, Kovan_Point.transform.rotation);
        kovan.layer = 2;
        Rigidbody rb = kovan.GetComponent<Rigidbody>();
        if (rb == null) return;
        // 02.12: eski kuvvet kovanı ~12 m/s'yle 10 m öteye atıyordu (yola değince yok olduğu için görünmüyordu): keleş kovanı 4-5.5 m/s ile
        // sağa-yukarı çıkar, 2-4 m öteye düşer; yürürken geride kalmasın, her kovan biraz başka yöne, dönerek
        Vector3 yerel = new Vector3(Random.Range(0.85f, 1.15f), 0.5f * Random.Range(0.8f, 1.25f), Random.Range(-0.05f, 0.2f));
        rb.velocity = OyuncuHizi() + Kovan_Point.transform.rotation * yerel.normalized * Random.Range(4f, 5.5f);
        rb.angularVelocity = Random.insideUnitSphere * 30f;
        if (kovan.TryGetComponent(out KovanSesi ses)) ses.Firlatildi();
    }

    Vector3 OyuncuHizi()
    {
        if (oyuncuGovde == null) oyuncuGovde = GetComponentInParent<CharacterController>();
        return oyuncuGovde != null ? oyuncuGovde.velocity : Vector3.zero;
    }

    // sahnedeki 6 kovan saniyede 10 atışta 0.6 sn'de bir yeniden kullanılıyordu: havada kaybolup namluya dönüyordu
    void KovanHavuzu()
    {
        if (Kovan_Prefab == null || Kovan_Prefab.Length == 0) return;
        var liste = new List<GameObject>();
        foreach (var k in Kovan_Prefab) if (k != null) liste.Add(k);
        if (liste.Count == 0) return;
        GameObject ornek = liste[0];
        while (liste.Count < kovanSayisi)
        {
            GameObject yeni = Instantiate(ornek, ornek.transform.parent);
            yeni.name = ornek.name + "_" + liste.Count;
            yeni.SetActive(false);
            liste.Add(yeni);
        }
        Kovan_Prefab = liste.ToArray();
        if (oyuncuGovde == null) oyuncuGovde = GetComponentInParent<CharacterController>();
        Material pirinc = null;
        foreach (var k in Kovan_Prefab)
        {
            // kovanSc kovanı yola değdiği an yok ediyordu (yerde hiç kovan kalmıyordu); havuz zaten sırayla geri alıyor
            if (k.TryGetComponent(out kovanSc eski)) Destroy(eski);
            if (!k.TryGetComponent(out KovanSesi _)) k.AddComponent<KovanSesi>();
            if (k.TryGetComponent(out Rigidbody rb)) rb.maxAngularVelocity = 50f;
            // yerde kalan kovan oyuncunun ayağına takılmasın
            if (oyuncuGovde != null) foreach (var c in k.GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(c, oyuncuGovde);
            // kovan malzemesi mat sarı plastik gibiydi: ışıkta parlayan pirinç (yalnız keleşin kovanları; asıl malzeme değişmez)
            foreach (var r in k.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("Shell")) continue;
                    if (pirinc == null)
                    {
                        pirinc = new Material(mats[i]) { name = "KelesKovan_Pirinc" };
                        var renk = new Color(0.8f, 0.6f, 0.27f);
                        if (pirinc.HasProperty("_BaseColor")) pirinc.SetColor("_BaseColor", renk);
                        if (pirinc.HasProperty("_Color")) pirinc.SetColor("_Color", renk);
                        if (pirinc.HasProperty("_Metallic")) pirinc.SetFloat("_Metallic", 0.85f);
                        if (pirinc.HasProperty("_Smoothness")) pirinc.SetFloat("_Smoothness", 0.62f);
                    }
                    mats[i] = pirinc;
                }
                r.sharedMaterials = mats;
            }
        }
        kovanSırası = 0;
    }

    // uzun seride namlu bir yöne kaçıyor
    protected override Vector2 TepmeYonu(int seri, GeriTepme t)
    {
        if (seri == 0) desenTohumu = Random.value * 100f;
        float dikeyCarpan = seri == 0 ? 0.55f : seri == 1 ? 0.8f : seri < 10 ? 1f : 0.65f;
        float desen = (Mathf.PerlinNoise(desenTohumu, seri * 0.33f) * 2f - 1f) * 1.6f * Mathf.Clamp01(seri / 5f);
        return new Vector2(t.dikey * dikeyCarpan + Random.Range(-t.dikeyRastgele, t.dikeyRastgele),
                           t.yatay * (desen + Random.Range(-0.15f, 0.15f)));
    }

    public override void AtesEt()
    {
        if (Time.time - seriSon > SeriAraligi) { if (seri > 0) SeriBitti(seri); seri = 0; }
        seri++;
        seriSon = Time.time;
        dumanBas = -10f;

        AtesBaslat(false);

        bool hareketli = playerController == null || playerController.IsMoving;
        float effectiveSpread = (currentSpread + (hareketli ? movementSpreadBonus : 0f)) * dagilmaCarpani;
        Vector3 atesYonu = SapmaliYon(effectiveSpread);

        currentSpread = Mathf.Min(currentSpread + spreadPerShot, maxSpread);

        TekAtis(atesYonu);
        SeriTitret();
    }

    // ---------------------------------------------------------------- ses
    // her atış sıradaki kaynakta: tek kaynakta baştan çalınca önceki atışın kuyruğu her 0.1 sn'de kesiliyordu (seri kesik kesik)
    protected override bool AtesSesiCal()
    {
        if (silahSesi == null || silahSesi.clip == null) return false;
        if (atisKaynaklari == null || atisKaynaklari.Length == 0 || atisKaynaklari[0] == null) KaynaklariKur();
        AudioSource k = atisKaynaklari[atisSirasi];
        atisSirasi = (atisSirasi + 1) % atisKaynaklari.Length;
        k.clip = silahSesi.clip;
        k.volume = silahSesi.volume * Random.Range(0.9f, 1f);
        k.pitch = 1f + Random.Range(-atisPerdeSapmasi, atisPerdeSapmasi);
        k.Play();

        var kut = SesKutuphanesi.Al();
        if (kut != null)
        {
            AudioSource katman = katmanlar[katmanSirasi];
            katmanSirasi = (katmanSirasi + 1) % katmanlar.Length;
            katman.pitch = Random.Range(0.95f, 1.06f);
            AudioClip m = SesKutuphanesi.Rastgele(kut.kelesMekanik);
            if (m != null && mekanikDuzeyi > 0f) katman.PlayOneShot(m, silahSesi.volume * mekanikDuzeyi * Random.Range(0.8f, 1f));
            if (kut.kelesGovde != null && govdeDuzeyi > 0f) katman.PlayOneShot(kut.kelesGovde, silahSesi.volume * govdeDuzeyi);
        }
        return true;
    }

    void KaynaklariKur()
    {
        int n = Mathf.Clamp(sesKaynagi, 1, 8);
        atisKaynaklari = new AudioSource[n];
        for (int i = 0; i < n; i++) atisKaynaklari[i] = KaynakKopya("KelesAtis" + i, 24);
        katmanlar = new[] { KaynakKopya("KelesKatman0", 40), KaynakKopya("KelesKatman1", 40) };
        kuyrukKaynak = KaynakKopya("KelesYanki", 60);
        // kayıt zaten yankılı: sokak yankısına yarım girsin
        kuyrukKaynak.reverbZoneMix = 0.5f;
    }

    AudioSource KaynakKopya(string ad, int oncelik)
    {
        var go = new GameObject(ad);
        go.transform.SetParent(silahSesi.transform, false);
        var k = go.AddComponent<AudioSource>();
        k.playOnAwake = false;
        k.outputAudioMixerGroup = silahSesi.outputAudioMixerGroup;
        k.spatialBlend = silahSesi.spatialBlend;
        k.reverbZoneMix = silahSesi.reverbZoneMix;
        k.bypassReverbZones = silahSesi.bypassReverbZones;
        k.bypassEffects = silahSesi.bypassEffects;
        k.bypassListenerEffects = silahSesi.bypassListenerEffects;
        k.dopplerLevel = 0f;
        k.priority = oncelik;
        return k;
    }

    // seri bitti: sokaktan dönen yankı (seri uzadıkça güçlü), uzun seriden sonra namlu tüter
    void SeriBitti(int n)
    {
        if (SonVurusKamerasi.Suruyor) return;
        var kut = SesKutuphanesi.Al();
        if (n >= kuyrukEsigi && kuyrukDuzeyi > 0f && kut != null && kut.kelesKuyruk != null && kut.kelesKuyruk.Length > 0)
        {
            if (kuyrukKaynak == null) KaynaklariKur();
            kuyrukKaynak.clip = SesKutuphanesi.Rastgele(kut.kelesKuyruk);
            kuyrukKaynak.pitch = Random.Range(0.96f, 1.03f);
            kuyrukKaynak.volume = silahSesi.volume * kuyrukDuzeyi * Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(kuyrukEsigi, kuyrukTamSeri, n));
            kuyrukKaynak.Play();
            KuyrukSayisi++;
        }
        if (dumanEsigi > 0 && n >= dumanEsigi) NamluDumani(n);
    }

    // ---------------------------------------------------------------- kamera
    // seri uzadıkça görüntü titrer (nişanı kaydırmaz, sadece görüntü)
    void SeriTitret()
    {
        var kam = KameraTepmesi.Instance;
        if (kam == null || SonVurusKamerasi.Suruyor) return;
        float b = Mathf.Clamp01((seri - 1) / (float)Mathf.Max(1, titresimTamSeri - 1));
        b = b * b * (3f - 2f * b);
        kam.Titret(Mathf.Lerp(seriTitresimi.x, seriTitresimi.y, b) * Random.Range(0.7f, 1.1f), Mathf.Lerp(seriYatmasi.x, seriYatmasi.y, b));
    }

    // ---------------------------------------------------------------- namlu dumanı
    void NamluDumani(int n)
    {
        if (AtesParticle == null) return;
        if (duman == null) duman = DumanKur();
        if (duman == null) return;
        float g = Mathf.InverseLerp(dumanEsigi, 30f, n);
        dumanGuc = Mathf.Lerp(0.55f, 1f, g);
        dumanSure = Mathf.Lerp(1.4f, 3f, g);
        dumanBas = Time.time;
        if (!duman.isPlaying) duman.Play();
    }

    void DumanGuncelle()
    {
        if (duman == null) return;
        float t = Time.time - dumanBas;
        var em = duman.emission;
        if (dumanBas < 0f || t > dumanSure) { em.rateOverTime = 0f; return; }
        float u = 1f - t / dumanSure;
        em.rateOverTime = 14f * dumanGuc * u * u;
    }

    ParticleSystem DumanKur()
    {
        var mat = Resources.Load<Material>("Efektler/Malzeme/namlu_duman_Saydam");
        if (mat == null) return null;
        var go = new GameObject("NamluDumani");
        go.transform.SetParent(AtesParticle.transform, false);
        go.layer = AtesParticle.gameObject.layer;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.playOnAwake = false;
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.scalingMode = ParticleSystemScalingMode.Shape;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        ana.startColor = new Color(0.8f, 0.8f, 0.78f, 0.18f);
        ana.gravityModifier = -0.03f;
        ana.maxParticles = 60;
        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Sphere;
        sekil.radius = 0.006f;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var boy = ps.sizeOverLifetime;
        boy.enabled = true;
        boy.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.2f));
        var renk = ps.colorOverLifetime;
        renk.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.5f, 0.55f), new GradientAlphaKey(0f, 1f) });
        renk.color = gr;
        var gur = ps.noise;
        gur.enabled = true;
        gur.strength = 0.06f;
        gur.frequency = 1.2f;
        gur.scrollSpeed = 0.4f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }
}
