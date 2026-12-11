using System;
using UnityEngine;

// rüzgar, böcek ve uzaktan gelen rastgele sesler
public class OrtamSesleri : MonoBehaviour
{
    [Serializable]
    public class UzakOlay
    {
        public string ad;
        public AudioClip[] klipler;
        [Tooltip("Iki olay arasi sure (sn).")]
        public float minAralik = 20f, maxAralik = 60f;
        [Range(0f, 1f)] public float ses = 0.6f;
        [Tooltip("0 = sadece gunduz, 1 = sadece gece, 0.5 = her zaman.")]
        [Range(0f, 1f)] public float geceTercihi = 0.5f;
        [Tooltip("Rastgele konum icin oyuncudan uzaklik (m).")]
        public float minMesafe = 40f, maxMesafe = 90f;
        [Tooltip("Rastgele yon yerine zombilerin geldigi kuzeyden (+z).")]
        public bool kuzeyden;
        [Tooltip("Bos degilse olay bu noktalardan birinde calar (orn. telsiz kontrol noktasinda).")]
        public Transform[] sabitNoktalar = new Transform[0];
        [Tooltip("Sabit noktada calarken 3B ses mesafeleri (m).")]
        public float yakinMin = 1.5f, yakinMax = 20f;
        [NonSerialized] public float sonraki;
    }

    public AudioSource gunduzRuzgar, geceRuzgar, geceBocekleri;
    [Range(0f, 1f)] public float gunduzRuzgarSes = 0.55f, geceRuzgarSes = 0.6f, bocekSes = 0.45f;
    public UzakOlay[] olaylar = new UzakOlay[0];

    GeceGunduzSistemi gun;
    Transform dinleyici;
    // 25.11: rüzgâr hamlesi (OrtamYonetmeni) esnasında rüzgâr sesi kabarır, 1 = normal
    public static float HamleCarpani = 1f;
    // 02.12 kış: tipi hamlesinde (YagmurluHava) rüzgâr ayrıca kabarır, 1 = normal
    public static float TipiCarpani = 1f;

    void Start()
    {
        gun = FindObjectOfType<GeceGunduzSistemi>();
        var al = FindObjectOfType<AudioListener>();
        dinleyici = al != null ? al.transform : transform;
        foreach (var o in olaylar) o.sonraki = Time.time + UnityEngine.Random.Range(o.minAralik * 0.25f, o.maxAralik * 0.6f);
        foreach (var k in new[] { gunduzRuzgar, geceRuzgar, geceBocekleri })
        {
            if (k == null || k.clip == null) continue;
            k.volume = 0f;
            k.timeSamples = UnityEngine.Random.Range(0, k.clip.samples);
            if (!k.isPlaying) k.Play();
        }
    }

    void Update()
    {
        float gece = gun != null ? gun.GeceAgirligi : 0f;
        float hamle = Mathf.Max(1f, Mathf.Max(HamleCarpani, TipiCarpani)), hiz = hamle > 1.01f ? 0.8f : 0.25f;
        Karistir(gunduzRuzgar, Mathf.Min(1f, gunduzRuzgarSes * (1f - gece) * hamle), hiz);
        Karistir(geceRuzgar, Mathf.Min(1f, geceRuzgarSes * gece * hamle), hiz);
        Karistir(geceBocekleri, bocekSes * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, gece)), 0.25f);

        foreach (var o in olaylar)
        {
            if (Time.time < o.sonraki) continue;
            // boss girişinde uzak olay başlamaz, biraz sonraya kalır
            if (SesKapisi.Kapali) { o.sonraki = Time.time + UnityEngine.Random.Range(1f, 3f); continue; }
            o.sonraki = Time.time + UnityEngine.Random.Range(o.minAralik, o.maxAralik);
            if (UnityEngine.Random.value > Agirlik(o.geceTercihi, gece)) continue;
            // arama helikopteri tepedeyken ikinci bir uzak helikopter sesi çalmasın
            if (o.ad != null && o.ad.Contains("Helikopter") && OrtamYonetmeni.HelikopterUcuyor) continue;
            Cal(o);
        }
    }

    static void Karistir(AudioSource k, float hedef, float hiz)
    {
        if (k == null) return;
        k.volume = Mathf.MoveTowards(k.volume, hedef, Time.deltaTime * hiz);
    }

    static float Agirlik(float tercih, float gece)
    {
        if (tercih < 0.5f) return 1f - gece * (1f - 2f * tercih);
        return 1f - (1f - gece) * (2f * tercih - 1f);
    }

    void Cal(UzakOlay o)
    {
        if (o.sabitNoktalar != null && o.sabitNoktalar.Length > 0)
        {
            Transform t = o.sabitNoktalar[UnityEngine.Random.Range(0, o.sabitNoktalar.Length)];
            if (t != null) SesCalar.Cal(o.klipler, t.position, o.ses, 0.96f, 1.04f, o.yakinMin, o.yakinMax);
            return;
        }
        float aci = o.kuzeyden ? UnityEngine.Random.Range(-55f, 55f) : UnityEngine.Random.Range(0f, 360f);
        Vector3 yon = Quaternion.Euler(0f, aci, 0f) * Vector3.forward;
        float mesafe = UnityEngine.Random.Range(o.minMesafe, o.maxMesafe);
        Vector3 konum = dinleyici.position + yon * mesafe + Vector3.up * UnityEngine.Random.Range(3f, 15f);
        SesCalar.Cal(o.klipler, konum, o.ses, 0.94f, 1.06f, mesafe * 0.5f, mesafe * 3f);
    }
}
