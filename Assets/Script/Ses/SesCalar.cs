using UnityEngine;

// kısa sesler için AudioSource havuzu
public static class SesCalar
{
    const int Adet = 24;
    static AudioSource[] kaynaklar;
    static AudioLowPassFilter[] suzgecler;
    static float[] bitisler;
    static Transform kok;
    static int sira;

    public static AudioSource Cal(AudioClip[] klipler, Vector3 konum, float ses = 1f, float minPerde = 0.95f,
                                  float maxPerde = 1.05f, float minMesafe = 2f, float maxMesafe = 60f)
    {
        return Cal(SesKutuphanesi.Rastgele(klipler), konum, ses, minPerde, maxPerde, minMesafe, maxMesafe);
    }

    public static AudioSource Cal(AudioClip klip, Vector3 konum, float ses = 1f, float minPerde = 0.95f,
                                  float maxPerde = 1.05f, float minMesafe = 2f, float maxMesafe = 60f)
    {
        if (klip == null) return null;
        AudioSource k = BosKaynak();
        k.transform.position = konum;
        k.spatialBlend = 1f;
        k.minDistance = minMesafe;
        k.maxDistance = maxMesafe;
        // uzaktaki ses boğuk gelsin (27.11): 100 m'deki patlama da yanı başındaki gibi parlaktı
        Suzgec(k, SesOrtami.Dinleyici(out Vector3 d) ? SesOrtami.Kesim(Vector3.Distance(konum, d)) : 22000f);
        k.reverbZoneMix = 1f;
        return Baslat(k, klip, ses, Random.Range(minPerde, maxPerde));
    }

    // kuru: sokak yankısına girmez (vuruş tiki, geri sayım gibi arayüz geri bildirimi)
    // 08.12 perde çalmadan önce verilir, bitiş süresi de ona göre
    public static AudioSource Cal2B(AudioClip klip, float ses = 1f, bool kuru = false, float perde = 1f)
    {
        if (klip == null) return null;
        AudioSource k = BosKaynak();
        k.spatialBlend = 0f;
        Suzgec(k, 22000f);
        k.reverbZoneMix = kuru ? 0f : 1f;
        return Baslat(k, klip, ses, perde);
    }

    static void Suzgec(AudioSource k, float kesim)
    {
        int i = System.Array.IndexOf(kaynaklar, k);
        if (i < 0 || suzgecler[i] == null) return;
        bool acik = kesim < 20000f;
        suzgecler[i].enabled = acik;
        if (acik) suzgecler[i].cutoffFrequency = kesim;
    }

    // kutu alma gibi hep duyulması gereken 2B sesler: öncelik 0, ses kanalı dolunca bile yutulmaz (havuz ve silah kaynakları 128'di,
    // kalabalıkta kutu sesi bazen hiç çalmıyordu). PlayOneShot: üst üste alınan kutular birbirini kesmez
    // 23.11: tek kaynakta perde ortaktı, üst üste gelen iki ses (kutu + KAFA AVI 1.3 perde) birbirinin perdesini bozuyordu; dört kaynak sırayla
    static AudioSource[] onemli;
    static float[] onemliBitis;

    public static void Onemli(AudioClip klip, float ses = 1f, float perde = 1f)
    {
        if (klip == null) return;
        if (kok == null) Kur();
        // sahne değişince kaynaklar yok olur, dizi kalır
        if (onemli == null || onemli[0] == null) onemli = OncelikliKaynaklar("SesOnemli", 4, false, out onemliBitis);
        Oncelikli(onemli, onemliBitis, klip, ses, perde);
    }

    static AudioSource[] OncelikliKaynaklar(string ad, int adet, bool duraklatmadaCalar, out float[] bitis)
    {
        var dizi = new AudioSource[adet];
        bitis = new float[adet];
        var kutuphane = SesKutuphanesi.Al();
        for (int i = 0; i < adet; i++)
        {
            // ilki eski adıyla kalsın (testler GameObject.Find("SesArayuz") ile buluyor)
            var go = new GameObject(i == 0 ? ad : ad + i);
            go.transform.SetParent(kok, false);
            var k = go.AddComponent<AudioSource>();
            k.playOnAwake = false;
            k.spatialBlend = 0f;
            k.priority = 0;
            k.dopplerLevel = 0f;
            k.ignoreListenerPause = duraklatmadaCalar;
            // arayüz yankısız; kutu alma / destek hafif yankılı
            if (duraklatmadaCalar) k.bypassReverbZones = true;
            else k.reverbZoneMix = 0.35f;
            if (kutuphane != null) k.outputAudioMixerGroup = kutuphane.efektGrubu;
            dizi[i] = k;
        }
        return dizi;
    }

    // boş kaynak yoksa bitmesine en az kalan: perde yalnız o kaynağa yazılır
    static void Oncelikli(AudioSource[] dizi, float[] bitis, AudioClip klip, float ses, float perde)
    {
        int sec = 0;
        for (int i = 0; i < dizi.Length; i++)
        {
            if (Time.unscaledTime >= bitis[i]) { sec = i; break; }
            if (bitis[i] < bitis[sec]) sec = i;
        }
        dizi[sec].pitch = perde;
        dizi[sec].PlayOneShot(klip, ses);
        bitis[sec] = Mathf.Max(bitis[sec], Time.unscaledTime + klip.length / Mathf.Max(0.1f, Mathf.Abs(perde)));
    }

    // arayüz sesleri (düğme üstüne gelme / tık, duraklatma): AudioListener.pause açıkken de duyulur.
    // ESC menüsünde havuzdaki sesler susuyordu, düğmeler sessiz kalıyordu
    static AudioSource[] arayuz;
    static float[] arayuzBitis;

    public static void Arayuz(AudioClip klip, float ses = 1f, float perde = 1f)
    {
        if (klip == null) return;
        if (kok == null) Kur();
        if (arayuz == null || arayuz[0] == null) arayuz = OncelikliKaynaklar("SesArayuz", 3, true, out arayuzBitis);
        Oncelikli(arayuz, arayuzBitis, klip, ses, perde);
    }

    static AudioSource Baslat(AudioSource k, AudioClip klip, float ses, float perde)
    {
        k.clip = klip;
        k.volume = ses;
        k.pitch = perde;
        k.Play();
        bitisler[System.Array.IndexOf(kaynaklar, k)] = Time.unscaledTime + klip.length / Mathf.Max(0.1f, perde);
        return k;
    }

    static AudioSource BosKaynak()
    {
        if (kok == null) Kur();
        for (int i = 0; i < Adet; i++)
        {
            int j = (sira + i) % Adet;
            if (Time.unscaledTime >= bitisler[j] || !kaynaklar[j].isPlaying)
            {
                sira = (j + 1) % Adet;
                return kaynaklar[j];
            }
        }
        // hepsi dolu: sıradakini körlemesine kesmek yerine bitmesine en az kalanı al (9 sn'lik siren, boss kükremesi yarıda kesiliyordu)
        int enYakin = 0;
        for (int i = 1; i < Adet; i++) if (bitisler[i] < bitisler[enYakin]) enYakin = i;
        sira = (enYakin + 1) % Adet;
        return kaynaklar[enYakin];
    }

    static void Kur()
    {
        kok = new GameObject("SesHavuzu").transform;
        kaynaklar = new AudioSource[Adet];
        bitisler = new float[Adet];
        suzgecler = new AudioLowPassFilter[Adet];
        var kutuphane = SesKutuphanesi.Al();
        for (int i = 0; i < Adet; i++)
        {
            var go = new GameObject("Ses" + i);
            go.transform.SetParent(kok, false);
            var k = go.AddComponent<AudioSource>();
            k.playOnAwake = false;
            k.rolloffMode = AudioRolloffMode.Logarithmic;
            k.dopplerLevel = 0f;
            k.spread = 30f;
            // zombi / lamba / yağmur döngüleri kanalları doldurunca kısa efektler önce gitsin diye biraz öncelikli
            k.priority = 96;
            if (kutuphane != null) k.outputAudioMixerGroup = kutuphane.efektGrubu;
            kaynaklar[i] = k;
            var f = go.AddComponent<AudioLowPassFilter>();
            f.cutoffFrequency = 22000f;
            f.enabled = false;
            suzgecler[i] = f;
        }
    }

    public static AudioSource DonguKaynagi(GameObject sahip, AudioClip klip, float ses, bool ucBoyutlu)
    {
        if (klip == null || sahip == null) return null;
        var k = sahip.AddComponent<AudioSource>();
        k.clip = klip;
        k.loop = true;
        k.playOnAwake = false;
        k.volume = ses;
        k.spatialBlend = ucBoyutlu ? 1f : 0f;
        k.rolloffMode = AudioRolloffMode.Logarithmic;
        k.dopplerLevel = 0f;
        // 2B döngü (alarm, yağmur, gerilim, akım) yankısız
        if (!ucBoyutlu) k.bypassReverbZones = true;
        var kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null) k.outputAudioMixerGroup = kutuphane.efektGrubu;
        return k;
    }
}
