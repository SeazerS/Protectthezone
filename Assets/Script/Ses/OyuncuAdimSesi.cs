using UnityEngine;

// ayak sesleri, koşunca aralık değişiyor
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
        // iniş kaydı adımlardan 13 dB yüksek (27.11): 0.8'de şarjör sesi kadar çıkıyordu
        if (yerde && !yerdeydi && havadaSure > 0.3f)
        {
            // 02.12 kış: kara iniş boğuk kırç
            var karda = YagmurluHava.KisAktif ? KarEfektleri.Adimlar : null;
            if (karda != null && karda.Length > 0) Cal(karda[Random.Range(0, karda.Length)], 1f);
            else Cal(SesKutuphanesi.Al()?.inis, 0.45f);
        }
        havadaSure = yerde ? 0f : havadaSure + Time.deltaTime;
        yerdeydi = yerde;

        // hareket hissi varsa adımı o söyler (kamera salınımıyla aynı anda, 21.11)
        if (HareketHissi.Etkin != null) return;

        Vector3 v = cc.velocity;
        v.y = 0f;
        float hiz = v.magnitude;
        if (!yerde || hiz < 0.6f)
        {
            yol = Mathf.Max(yol, adimUzunlugu * 0.6f);
            return;
        }

        yol += hiz * Time.deltaTime;
        float adim = hiz > kosuHizi ? kosuAdimUzunlugu : adimUzunlugu;
        if (yol >= adim && Time.time - sonAdim >= enKisaAralik)
        {
            yol = 0f;
            Adim(hiz);
        }
    }

    // bir adım sesi (HareketHissi her basışta çağırır)
    public void Adim(float hiz)
    {
        if (Time.timeScale == 0f || Time.time - sonAdim < 0.1f) return;
        sonAdim = Time.time;
        SesKutuphanesi k = SesKutuphanesi.Al();
        // 02.12 kış: karda ayak sesi (KarEfektleri, gerçek kayıtlardan)
        AudioClip[] klipler = YagmurluHava.KisAktif && KarEfektleri.Adimlar.Length > 0 ? KarEfektleri.Adimlar : k != null ? k.adimlar : null;
        if (klipler == null || klipler.Length == 0) return;
        int i = Random.Range(0, klipler.Length);
        if (i == sonKlip && klipler.Length > 1) i = (i + 1) % klipler.Length;
        sonKlip = i;
        Cal(klipler[i], hiz > kosuHizi ? 1f : 0.8f);
    }

    void Cal(AudioClip klip, float carpan)
    {
        if (klip == null) return;
        kaynak.pitch = Random.Range(0.92f, 1.08f);
        kaynak.PlayOneShot(klip, ses * carpan * Random.Range(0.85f, 1f));
    }
}
