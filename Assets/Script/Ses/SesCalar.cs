using UnityEngine;

// kısa sesler için AudioSource havuzu
public static class SesCalar
{
    const int Adet = 24;
    static AudioSource[] kaynaklar;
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
        return Baslat(k, klip, ses, Random.Range(minPerde, maxPerde));
    }

    public static AudioSource Cal2B(AudioClip klip, float ses = 1f)
    {
        if (klip == null) return null;
        AudioSource k = BosKaynak();
        k.spatialBlend = 0f;
        return Baslat(k, klip, ses, 1f);
    }

    // kutu alma gibi hep duyulması gereken 2B sesler: öncelik 0, ses kanalı dolunca bile yutulmaz (havuz ve silah kaynakları 128'di,
    // kalabalıkta kutu sesi bazen hiç çalmıyordu). PlayOneShot: üst üste alınan kutular birbirini kesmez
    static AudioSource onemli;

    public static void Onemli(AudioClip klip, float ses = 1f, float perde = 1f)
    {
        if (klip == null) return;
        if (kok == null) Kur();
        if (onemli == null)
        {
            var go = new GameObject("SesOnemli");
            go.transform.SetParent(kok, false);
            onemli = go.AddComponent<AudioSource>();
            onemli.playOnAwake = false;
            onemli.spatialBlend = 0f;
            onemli.priority = 0;
            onemli.dopplerLevel = 0f;
            var kutuphane = SesKutuphanesi.Al();
            if (kutuphane != null) onemli.outputAudioMixerGroup = kutuphane.efektGrubu;
        }
        onemli.pitch = perde;
        onemli.PlayOneShot(klip, ses);
    }

    // arayüz sesleri (düğme üstüne gelme / tık, duraklatma): AudioListener.pause açıkken de duyulur.
    // ESC menüsünde havuzdaki sesler susuyordu, düğmeler sessiz kalıyordu
    static AudioSource arayuz;

    public static void Arayuz(AudioClip klip, float ses = 1f, float perde = 1f)
    {
        if (klip == null) return;
        if (kok == null) Kur();
        if (arayuz == null)
        {
            var go = new GameObject("SesArayuz");
            go.transform.SetParent(kok, false);
            arayuz = go.AddComponent<AudioSource>();
            arayuz.playOnAwake = false;
            arayuz.spatialBlend = 0f;
            arayuz.priority = 0;
            arayuz.dopplerLevel = 0f;
            arayuz.ignoreListenerPause = true;
            var kutuphane = SesKutuphanesi.Al();
            if (kutuphane != null) arayuz.outputAudioMixerGroup = kutuphane.efektGrubu;
        }
        arayuz.pitch = perde;
        arayuz.PlayOneShot(klip, ses);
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
        AudioSource eski = kaynaklar[sira];
        sira = (sira + 1) % Adet;
        return eski;
    }

    static void Kur()
    {
        kok = new GameObject("SesHavuzu").transform;
        kaynaklar = new AudioSource[Adet];
        bitisler = new float[Adet];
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
        var kutuphane = SesKutuphanesi.Al();
        if (kutuphane != null) k.outputAudioMixerGroup = kutuphane.efektGrubu;
        return k;
    }
}
