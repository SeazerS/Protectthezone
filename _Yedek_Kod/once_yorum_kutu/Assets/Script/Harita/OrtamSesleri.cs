using System;
using UnityEngine;

// Karantina Sokagi ortam sesi: gunduz/gece ruzgar yataklari ve gece bocekleri gece agirligina gore karisir;
// uzak olaylar (gok gurultusu, siren, zombi inlemesi, metal gicirtisi, uzak silah, helikopter, telsiz) rastgele
// araliklarla oyuncunun cevresinde, uzakta (3B) calar. Kaynaklar SFX mixer grubuna bagli (ayarlardaki efekt sesi).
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
            // Yataklar ayni noktadan baslayip her oyunda ayni duyulmasin.
            k.timeSamples = UnityEngine.Random.Range(0, k.clip.samples);
            if (!k.isPlaying) k.Play();
        }
    }

    void Update()
    {
        float gece = gun != null ? gun.GeceAgirligi : 0f;
        Karistir(gunduzRuzgar, gunduzRuzgarSes * (1f - gece));
        Karistir(geceRuzgar, geceRuzgarSes * gece);
        // bocekler gece iyice basinca
        Karistir(geceBocekleri, bocekSes * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.85f, gece)));

        foreach (var o in olaylar)
        {
            if (Time.time < o.sonraki) continue;
            o.sonraki = Time.time + UnityEngine.Random.Range(o.minAralik, o.maxAralik);
            if (UnityEngine.Random.value > Agirlik(o.geceTercihi, gece)) continue;
            Cal(o);
        }
    }

    static void Karistir(AudioSource k, float hedef)
    {
        if (k == null) return;
        k.volume = Mathf.MoveTowards(k.volume, hedef, Time.deltaTime * 0.25f);
    }

    // geceTercihi: 0 sadece gunduz, 0.5 her zaman, 1 sadece gece.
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
        // Klipler zaten "uzak" islenmis; 3B mesafe sadece yon ve hafif kisilma icin.
        SesCalar.Cal(o.klipler, konum, o.ses, 0.94f, 1.06f, mesafe * 0.5f, mesafe * 3f);
    }
}
