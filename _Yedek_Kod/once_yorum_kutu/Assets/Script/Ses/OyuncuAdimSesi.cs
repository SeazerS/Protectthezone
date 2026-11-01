using UnityEngine;

// Oyuncunun ayak sesleri (eskiden yoktu): CharacterController'in yatay hizina gore adim araligi, kosarken
// adimlar uzar; yuksekten dusup yere inince inis sesi. Klipler SesKutuphanesi'nden (adimlar / inis).
[RequireComponent(typeof(CharacterController))]
public class OyuncuAdimSesi : MonoBehaviour
{
    [Tooltip("Yururken iki adim arasi yol (m).")]
    public float adimUzunlugu = 1.9f;
    [Tooltip("Kosarken iki adim arasi yol (m).")]
    public float kosuAdimUzunlugu = 2.7f;
    [Tooltip("Bu hizin (m/s) ustu kosu sayilir.")]
    public float kosuHizi = 7f;
    [Tooltip("Cok hizli hareket edilse bile iki adim arasi en az bu kadar sure (sn).")]
    public float enKisaAralik = 0.24f;
    [Range(0f, 1f)] public float ses = 0.5f;

    CharacterController cc;
    StarterAssets.FirstPersonController fpc;
    AudioSource kaynak;
    float yol;
    float sonAdim;
    float havadaSure;
    bool yerdeydi = true;
    int sonKlip = -1;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        fpc = GetComponent<StarterAssets.FirstPersonController>();
        kaynak = gameObject.AddComponent<AudioSource>();
        kaynak.playOnAwake = false;
        kaynak.spatialBlend = 0f;
        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k != null) kaynak.outputAudioMixerGroup = k.efektGrubu;
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        bool yerde = fpc != null ? fpc.Grounded : cc.isGrounded;
        if (yerde && !yerdeydi && havadaSure > 0.3f) Cal(SesKutuphanesi.Al()?.inis, 0.8f);
        havadaSure = yerde ? 0f : havadaSure + Time.deltaTime;
        yerdeydi = yerde;

        Vector3 v = cc.velocity;
        v.y = 0f;
        float hiz = v.magnitude;
        if (!yerde || hiz < 0.6f)
        {
            // Durup yeniden yurumeye baslayinca ilk adim cabuk gelsin.
            yol = Mathf.Max(yol, adimUzunlugu * 0.6f);
            return;
        }

        yol += hiz * Time.deltaTime;
        float adim = hiz > kosuHizi ? kosuAdimUzunlugu : adimUzunlugu;
        if (yol >= adim && Time.time - sonAdim >= enKisaAralik)
        {
            yol = 0f;
            sonAdim = Time.time;
            SesKutuphanesi k = SesKutuphanesi.Al();
            if (k == null || k.adimlar == null || k.adimlar.Length == 0) return;
            // Ayni klip ust uste gelmesin.
            int i = Random.Range(0, k.adimlar.Length);
            if (i == sonKlip && k.adimlar.Length > 1) i = (i + 1) % k.adimlar.Length;
            sonKlip = i;
            Cal(k.adimlar[i], hiz > kosuHizi ? 1f : 0.8f);
        }
    }

    void Cal(AudioClip klip, float carpan)
    {
        if (klip == null) return;
        kaynak.pitch = Random.Range(0.92f, 1.08f);
        kaynak.PlayOneShot(klip, ses * carpan * Random.Range(0.85f, 1f));
    }
}
