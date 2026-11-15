using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// boss gelince: karantinada gece çöker, iki haritada da sis koyulaşır, görüntü kızarır, alttan uğultu gelir, lambalar titrer
[DefaultExecutionOrder(150)]
public class BossAtmosferi : MonoBehaviour
{
    public static BossAtmosferi Aktif { get; private set; }
    // gece inerken boss sinematiği başlamasın
    public static bool GeceIniyor => Aktif != null && Aktif.saatGecisi;

    const float GeceSaati = 22.5f;
    const float GirisSuresi = 3.5f, CikisSuresi = 4f;
    const float Kalp = 1.6f;

    readonly List<Dusman> bosslar = new List<Dusman>();
    GeceGunduzSistemi gun;
    bool saatGecisi, saatDurduydu, saatBizde, zombiGecesiBizde;
    float saat0, saatFark, gecisSuresi, gecisAn;
    float agirlik, sesAgirlik;
    bool bitiyor;

    Volume hacim;
    VolumeProfile profil;
    Vignette vin;
    AudioSource ugultu;
    float sonrakiSimsek;

    class Lamba { public SokakLambasi s; public float tohum, bozuk; }
    readonly List<Lamba> lambalar = new List<Lamba>();
    bool lambaYazdi;

    // son yazdığımız değerler: kimse geri yazmadıysa üstüne bir daha basmayalım
    Color tabanGok, tabanUfuk, tabanZemin, tabanSis, yazGok, yazSis;
    float tabanSisYog, yazSisYog;
    bool yazildi;

    public static void Baslat(Dusman boss)
    {
        if (boss == null) return;
        if (Aktif == null) Aktif = new GameObject("BossAtmosferi").AddComponent<BossAtmosferi>();
        Aktif.Ekle(boss);
    }

    void Ekle(Dusman d)
    {
        if (bosslar.Contains(d)) return;
        bosslar.Add(d);
        d.Oldu += BossOldu;
        bitiyor = false;
    }

    void Awake()
    {
        var gm = GameManager.Instance;
        gun = gm != null && gm.gunSistemi != null ? gm.gunSistemi : FindObjectOfType<GeceGunduzSistemi>();

        // tek gece-gündüz olan harita karantina; şehir zaten hep akşam
        if (gun != null && YagmurluHava.Aktif == null)
        {
            saatDurduydu = gun.saatDursun;
            gun.saatDursun = true;
            saatBizde = true;
            // zombilerin gece gücü boss gelmeden önceki gibi kalsın, sadece görüntü kararsın
            if (gun.zombiGecesi < 0f)
            {
                gun.zombiGecesi = gun.GeceAgirligi;
                zombiGecesiBizde = true;
            }
            saat0 = gun.Saat;
            saatFark = gun.GeceAgirligi > 0.97f ? 0f : Mathf.Repeat(GeceSaati - saat0, 24f);
            if (saatFark > 0.05f)
            {
                saatGecisi = true;
                gecisSuresi = Mathf.Lerp(2.5f, 5f, saatFark / 14f);
            }
        }

        HacimKur();
        foreach (SokakLambasi s in FindObjectsOfType<SokakLambasi>())
        {
            // jeneratör projektörleri titremez
            if (s == null || s.hepYanik) continue;
            lambalar.Add(new Lamba { s = s, tohum = Random.value * 50f, bozuk = Random.value < 0.4f ? 1f : 0.35f });
        }

        AudioClip klip = Resources.Load<AudioClip>("Atmosfer/boss_gerilim");
        if (klip != null)
        {
            ugultu = SesCalar.DonguKaynagi(gameObject, klip, 0f, false);
            if (ugultu != null)
            {
                var k = SesKutuphanesi.Al();
                if (k != null && k.muzikGrubu != null) ugultu.outputAudioMixerGroup = k.muzikGrubu;
                ugultu.Play();
            }
        }
        sonrakiSimsek = 3f;
    }

    void HacimKur()
    {
        var go = new GameObject("BossAtmosferiHacmi");
        go.transform.SetParent(transform, false);
        hacim = go.AddComponent<Volume>();
        hacim.isGlobal = true;
        // boss girişinin kendi hacmi (60) sinematikte üstte kalsın
        hacim.priority = 50f;
        hacim.weight = 0f;
        profil = ScriptableObject.CreateInstance<VolumeProfile>();
        var renk = profil.Add<ColorAdjustments>(false);
        renk.postExposure.Override(-0.12f);
        renk.contrast.Override(14f);
        renk.saturation.Override(-16f);
        renk.colorFilter.Override(new Color(1f, 0.86f, 0.84f));
        vin = profil.Add<Vignette>(false);
        vin.color.Override(new Color(0.22f, 0f, 0f));
        vin.intensity.Override(0.3f);
        vin.smoothness.Override(0.5f);
        var tane = profil.Add<FilmGrain>(false);
        tane.type.Override(FilmGrainLookup.Medium2);
        tane.intensity.Override(0.14f);
        var sapma = profil.Add<ChromaticAberration>(false);
        sapma.intensity.Override(0.08f);
        hacim.profile = profil;
    }

    void BossOldu()
    {
        foreach (Dusman d in bosslar) if (d != null && !d.OlduMu) return;
        bitiyor = true;
    }

    void Update()
    {
        // duraklatınca durur, boss girişinin ağır çekiminde gerçek hızda
        float dt = Time.timeScale > 0.001f ? Time.unscaledDeltaTime : 0f;
        bool sinematik = BossGirisi.Oynuyor;

        if (saatGecisi && gun != null)
        {
            gecisAn += dt;
            float t = Mathf.Clamp01(gecisAn / gecisSuresi);
            gun.Saat = saat0 + saatFark * Mathf.SmoothStep(0f, 1f, t);
            if (t >= 1f) saatGecisi = false;
        }

        float hedef = bitiyor ? 0f : 1f;
        agirlik = Mathf.MoveTowards(agirlik, hedef, dt / (bitiyor ? CikisSuresi : GirisSuresi));
        hacim.weight = agirlik;

        if (ugultu != null)
        {
            // menüde / oyun bitince sussun, sinematikte boss'un sesleri öne çıksın
            bool sus = GameManager.isGamePaused && !sinematik;
            float sh = sus ? 0f : agirlik * (sinematik ? 0.45f : 1f);
            sesAgirlik = Mathf.MoveTowards(sesAgirlik, sh, Time.unscaledDeltaTime / 1.2f);
            ugultu.volume = 0.55f * sesAgirlik;
        }

        // kalp atışı uğultudaki vuruşlarla aynı anda kenarları koyulaştırır
        float faz = ugultu != null && ugultu.isPlaying ? ugultu.time : Time.unscaledTime;
        vin.intensity.value = 0.27f + 0.07f * KalpAtisi(faz % Kalp);

        Simsek(dt, sinematik);
        Lambalar(dt);

        if (bitiyor && agirlik <= 0f && !saatGecisi) Kapat();
    }

    // lub-dub: 0 ve 0.3 sn'de iki vuruş
    static float KalpAtisi(float t)
    {
        float a = t < 0f ? 0f : Mathf.Exp(-t / 0.12f);
        float b = t < 0.3f ? 0f : 0.7f * Mathf.Exp(-(t - 0.3f) / 0.14f);
        return Mathf.Clamp01(a + b);
    }

    // yağmurlu haritada şimşek sıklaşır
    void Simsek(float dt, bool sinematik)
    {
        if (YagmurluHava.Aktif == null || bitiyor || sinematik || BossGirisi.Aktif != null) return;
        sonrakiSimsek -= dt;
        if (sonrakiSimsek > 0f) return;
        sonrakiSimsek = Random.Range(7f, 15f);
        YagmurluHava.Aktif.Cak(Random.Range(0.55f, 1f), Random.value < 0.35f);
    }

    void Lambalar(float dt)
    {
        // giriş sinematiği lambaları kendisi yönetiyor
        if (BossGirisi.Aktif != null) return;
        Vector3 bp = Vector3.zero;
        bool bossVar = false;
        foreach (Dusman d in bosslar)
            if (d != null && !d.OlduMu) { bp = d.transform.position; bossVar = true; break; }

        float z = Time.time;
        foreach (Lamba l in lambalar)
        {
            if (l.s == null) continue;
            float yakin = 0f;
            if (bossVar)
            {
                Vector3 p = l.s.isiklar.Length > 0 && l.s.isiklar[0] != null ? l.s.isiklar[0].transform.position : l.s.transform.position;
                p.y = bp.y;
                // boss yaklaştıkça lamba bozulur
                yakin = Mathf.Clamp01(1.3f - Vector3.Distance(p, bp) / 16f);
            }
            float siddet = Mathf.Max(l.bozuk, yakin) * agirlik;
            l.s.disCarpan = siddet > 0.01f ? Mathf.Lerp(1f, Titrek(l, z, Mathf.Max(0.3f, yakin)), siddet) : 1f;
        }
        lambaYazdi = true;
    }

    static float Titrek(Lamba l, float z, float siddet)
    {
        float n = Mathf.PerlinNoise(z * 8f + l.tohum, l.tohum);
        float d = Mathf.PerlinNoise(z * 0.9f, l.tohum + 7f);
        if (d < 0.12f + 0.3f * siddet) return n < 0.5f ? 0.03f : 0.4f;
        return Mathf.Lerp(0.72f, 1.03f, n);
    }

    // gece-gündüz her karede ışığı / sisi yeniden yazıyor, biz onların üstüne kararıyoruz
    void LateUpdate()
    {
        float w = agirlik;
        if (w <= 0.001f) return;

        if (!yazildi || RenderSettings.ambientSkyColor != yazGok || RenderSettings.fogColor != yazSis || !Mathf.Approximately(RenderSettings.fogDensity, yazSisYog))
        {
            tabanGok = RenderSettings.ambientSkyColor;
            tabanUfuk = RenderSettings.ambientEquatorColor;
            tabanZemin = RenderSettings.ambientGroundColor;
            tabanSis = RenderSettings.fogColor;
            tabanSisYog = RenderSettings.fogDensity;
        }

        Color carp = Color.Lerp(Color.white, new Color(0.8f, 0.58f, 0.58f), w);
        RenderSettings.ambientSkyColor = tabanGok * carp;
        RenderSettings.ambientEquatorColor = tabanUfuk * carp;
        RenderSettings.ambientGroundColor = tabanZemin * carp;
        RenderSettings.fogColor = Color.Lerp(tabanSis, new Color(0.13f, 0.035f, 0.03f), 0.5f * w);
        RenderSettings.fogDensity = tabanSisYog * Mathf.Lerp(1f, 1.25f, w);
        yazGok = RenderSettings.ambientSkyColor;
        yazSis = RenderSettings.fogColor;
        yazSisYog = RenderSettings.fogDensity;
        yazildi = true;

        // karantinada ay kızıl
        if (YagmurluHava.Aktif == null && gun != null && gun.gunes != null && gun.GeceAgirligi > 0.5f)
            gun.gunes.color = Color.Lerp(gun.gunes.color, new Color(0.62f, 0.24f, 0.22f), 0.55f * w);
    }

    void Kapat()
    {
        if (gun != null)
        {
            // şehirde saat zaten hep duruyor (YagmurluHava), ona dokunma
            if (saatBizde) gun.saatDursun = saatDurduydu;
            if (zombiGecesiBizde) gun.zombiGecesi = -1f;
        }
        if (lambaYazdi) foreach (Lamba l in lambalar) if (l.s != null) l.s.disCarpan = 1f;
        lambalar.Clear();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        foreach (Dusman d in bosslar) if (d != null) d.Oldu -= BossOldu;
        if (profil != null) Destroy(profil);
        if (Aktif == this) Aktif = null;
    }
}
