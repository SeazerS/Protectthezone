using UnityEngine;

// silah değiştirme animasyonu: eldeki aşağı-yana iner, görüşün altındayken yenisine geçilir, yenisi aşağıdan kalkıp oturur.
// BombaAtici'nin bütün silahları taşıyan SilahKoku'nu oynatır (bomba atışıyla aynı hareket dili).
[DefaultExecutionOrder(110)]
public class SilahDegistirme : MonoBehaviour
{
    public static SilahDegistirme Instance { get; private set; }

    // iniş, bekleme ve kalkışın ilk kısmı: ateş / şarjör değiştirme yok
    public static bool Mesgul => Instance != null && Instance.calisiyor && (Instance.iniyor || Instance.inis > Instance.atesEsigi);
    public static bool Suruyor => Instance != null && Instance.calisiyor;

    [Header("Sure (sn)")]
    public float inisSuresi = 0.18f;
    [Tooltip("Kalkis suresi; silaha gore carpilir (sniper agir, magnum hafif).")]
    public float kalkisSuresi = 0.3f;

    [Header("Hareket")]
    [Tooltip("Inerken kameranin yan ekseni etrafinda donus (derece): silah ~20 derecede gorusten cikiyor, hareketin cogu gorunsun diye fazla buyutme.")]
    public float inisAcisi = 34f;
    public float inisMesafesi = 0.09f;
    [Tooltip("Inerken / kalkarken yana yatma (derece).")]
    public float yatma = 12f;
    [Tooltip("Kalkisin sonunda namlu bu kadar (derece) yukari tasip oturur: agirlik hissi.")]
    public float oturma = 2.2f;
    [Tooltip("Kalkis bu orana inince (0 = tam elde) ates serbest.")]
    [Range(0f, 1f)] public float atesEsigi = 0.12f;

    GameManager gm;
    int eldeki = -1, hedef = -1;
    bool calisiyor, iniyor;
    // 0 = elde, 1 = tam aşağıda
    float inis, bekleme, kalkisSure = 0.27f;

    // tekerlek art arda çevrilince bir sonrakini bundan hesapla
    public int Hedef => calisiyor ? hedef : SeciliSilah();

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        gm = GetComponent<GameManager>() != null ? GetComponent<GameManager>() : GameManager.Instance;
        eldeki = hedef = SeciliSilah();
        // giriş yoksa (TEKRAR OYNA) silah ele aşağıdan gelsin; girişte devirde çağrılıyor
        if (!GirisSahnesi.Oynuyor) ElineAl(0.25f);
    }

    int SeciliSilah()
    {
        if (gm == null || gm.Weapons == null) return 0;
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            SilahTemel s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            if (s != null && s.silahAktif) return i;
        }
        return 0;
    }

    public void Degistir(int yeni)
    {
        if (gm == null || yeni < 0 || yeni >= gm.Weapons.Length || gm.Weapons[yeni] == null) return;
        if (!calisiyor)
        {
            eldeki = SeciliSilah();
            if (yeni == eldeki) return;
            calisiyor = true;
            iniyor = true;
            bekleme = 0f;
            hedef = yeni;
            SesIndir();
            return;
        }
        if (yeni == hedef) return;
        if (iniyor)
        {
            // inerken eldekine geri dönüldü: aşağı inmeden geri kalksın
            hedef = yeni;
            if (yeni == eldeki) KalkisaGec();
            return;
        }
        // kalkarken başka silah: kaldığı yerden yeniden insin
        hedef = yeni;
        // 25.11: ele alma beklemesindeyken (silah zaten aşağıda) iniş sesi çalmasın; bekleme sıfırlanır, kalkış sesi iki kez çalmıyordu
        bool asagida = bekleme > 0f || inis >= 0.999f;
        bekleme = 0f;
        inis = TersInis(Mathf.Pow(inis, 3f));
        iniyor = true;
        if (!asagida) SesIndir();
    }

    SilahTemel Silah(int i) => gm != null && i >= 0 && i < gm.Weapons.Length && gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;

    // 23.11 akşam: değişim sesi tek "klak" değil; iner (kayış / kumaş + toka), kalkarken silaha özgü kurma (keleş kolu, pompa, tambur, sürgü).
    // Balta kendi sesini çalar (baltaCek). Kütüphanede klip yoksa sahnedeki eski ChangeWeaponSound
    public static void SesIndir()
    {
        var k = SesKutuphanesi.Al();
        if (k != null && k.silahIndir != null) { SesCalar.Cal2B(k.silahIndir, 0.55f); return; }
        var gm = GameManager.Instance;
        if (gm != null && gm.ChangeWeaponSound != null) gm.ChangeWeaponSound.Play();
    }

    public static void SesKaldir(SilahTemel s)
    {
        if (s == null || s is Balta) return;
        var k = SesKutuphanesi.Al();
        if (k == null) return;
        AudioClip klip = s is Pompalı ? k.silahKaldirPompali : s is Magnum ? k.silahKaldirMagnum : s is Sniper ? k.silahKaldirSniper : k.silahKaldirKeles;
        if (klip != null) SesCalar.Cal2B(klip, 0.6f);
    }

    // eldeki silah aşağıda başlar, gecikmeden sonra kalkar (oyun başı / giriş sonu)
    public void ElineAl(float gecikme)
    {
        eldeki = hedef = SeciliSilah();
        calisiyor = true;
        iniyor = false;
        inis = 1f;
        bekleme = Mathf.Max(0f, gecikme);
        kalkisSure = kalkisSuresi * Carpan(eldeki);
    }

    void KalkisaGec()
    {
        // iniş eğrisinden kalkış eğrisine geçerken poz zıplamasın: aynı alçaklıkta devam
        float l = Mathf.SmoothStep(0f, 1f, inis);
        inis = Mathf.Pow(l, 1f / 3f);
        iniyor = false;
        kalkisSure = kalkisSuresi * Carpan(hedef);
    }

    // kalkış eğrisindeki alçaklık l = inis^3 olan noktanın iniş eğrisindeki karşılığı
    static float TersInis(float l)
    {
        float a = 0f, b = 1f;
        for (int i = 0; i < 16; i++)
        {
            float m = (a + b) * 0.5f;
            if (Mathf.SmoothStep(0f, 1f, m) < l) a = m; else b = m;
        }
        return (a + b) * 0.5f;
    }

    float Carpan(int i)
    {
        if (gm == null || i < 0 || i >= gm.Weapons.Length || gm.Weapons[i] == null) return 1f;
        SilahTemel s = gm.Weapons[i].GetComponent<SilahTemel>();
        if (s is Sniper) return 1.3f;
        if (s is Pompalı) return 1.15f;
        if (s is Magnum) return 0.85f;
        if (s is Balta) return 0.8f;
        return 1f;
    }

    void LateUpdate()
    {
        if (!calisiyor || gm == null) return;
        BombaAtici ba = BombaAtici.Instance;
        Transform kok = ba != null ? ba.SilahKoku : null;
        float dt = Time.deltaTime;

        if (iniyor)
        {
            inis = Mathf.MoveTowards(inis, 1f, dt / Mathf.Max(0.01f, inisSuresi));
            if (inis >= 1f)
            {
                // görüşün altında: silahı değiştir
                gm.SilahiAnindaDegistir(hedef);
                eldeki = hedef;
                iniyor = false;
                kalkisSure = kalkisSuresi * Carpan(eldeki);
                SesKaldir(Silah(eldeki));
            }
        }
        else if (bekleme > 0f)
        {
            bekleme -= dt;
            // ele alma (oyun başı / giriş sonu): silah kalkmaya başlarken kurma sesi
            if (bekleme <= 0f) SesKaldir(Silah(eldeki));
        }
        else
        {
            inis = Mathf.MoveTowards(inis, 0f, dt / Mathf.Max(0.01f, kalkisSure));
            if (inis <= 0f) calisiyor = false;
        }

        if (kok == null || BombaAtici.Mesgul) return;
        // iniş: yumuşak hızlanıp yavaşlama; kalkış: hızlı çıkış, yavaş oturma (+ sonda namlu hafif taşar)
        float l = iniyor ? Mathf.SmoothStep(0f, 1f, inis) : inis * inis * inis;
        float tasma = 0f;
        if (!iniyor && bekleme <= 0f)
        {
            float p = 1f - inis;
            tasma = Mathf.Sin(Mathf.PI * Mathf.Clamp01((p - 0.55f) / 0.45f)) * oturma;
        }
        kok.localRotation = Quaternion.Euler(inisAcisi * l - tasma, 0f, -yatma * l);
        kok.localPosition = new Vector3(0f, -inisMesafesi * l, -0.02f * l);
        if (!calisiyor)
        {
            kok.localRotation = Quaternion.identity;
            kok.localPosition = Vector3.zero;
        }
    }
}
