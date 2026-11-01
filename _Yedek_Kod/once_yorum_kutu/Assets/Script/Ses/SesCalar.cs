using UnityEngine;

// Kodla calan kisa sesler icin AudioSource havuzu: her ses icin yeni obje olusturmak yerine sahnedeki tek
// "SesHavuzu" objesinin kaynaklari sirayla kullanilir. Hepsi SesKutuphanesi.efektGrubu'na (SFX) baglidir,
// yani ayarlardaki efekt sesi kaydiricisi bunlari da etkiler. Sahne yeniden yuklenince havuz kendini kurar.
public static class SesCalar
{
    const int Adet = 24;
    static AudioSource[] kaynaklar;
    static float[] bitisler;
    static Transform kok;
    static int sira;

    // 3B ses: konumda, mesafeyle kisilarak.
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

    // 2B ses: arayuz / genel uyari (siren, boss duyurusu).
    public static AudioSource Cal2B(AudioClip klip, float ses = 1f)
    {
        if (klip == null) return null;
        AudioSource k = BosKaynak();
        k.spatialBlend = 0f;
        return Baslat(k, klip, ses, 1f);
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

    // Calmayan bir kaynak; hepsi doluysa en eski (sirayla) kullanilir.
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
            if (kutuphane != null) k.outputAudioMixerGroup = kutuphane.efektGrubu;
            kaynaklar[i] = k;
        }
    }

    // Donguyle calan, kodla acilip kapatilan 2B kaynak (alarm gibi). Sahibi objenin altina kurulur.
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
