using Cinemachine;
using UnityEngine;

// atışta kamera kalkışı ve sarsma; ağır silahlarda görüş açısı ve konum vuruşu
public class KameraTepmesi : MonoBehaviour
{
    public static KameraTepmesi Instance { get; private set; }

    [Tooltip("Her atisin kalkisi bu surede (sn) uygulanir. Uzun = yumusak itme, kisa = sert sarsinti.")]
    public float vurusSuresi = 0.07f;
    [Tooltip("Son atistan bu kadar sonra (sn) toparlanma baslar.")]
    public float toparlanmaGecikmesi = 0.11f;
    [Tooltip("Toparlanmanin zaman sabiti (sn): kucuk = hizli geri iner.")]
    public float toparlanmaSuresi = 0.16f;
    [Tooltip("Darbe yayinin frekansi (Hz) ve sonumu (0-1).")]
    public float darbeFrekansi = 9f;
    [Range(0.1f, 1f)] public float darbeSonumu = 0.55f;

    [Header("Agir silah vurusu")]
    [Tooltip("Gorus acisi vurusunun tepeye cikis suresi (sn).")]
    public float fovSuresi = 0.06f;
    [Tooltip("Kameranin omuza itilmesinin tepeye cikis suresi (sn) ve sonumu (1 = sekmesiz).")]
    public float konumSuresi = 0.045f;
    [Range(0.2f, 1f)] public float konumSonumu = 0.7f;
    [Tooltip("Tam travmada sarsinti (derece: egim, donus, yatma) ve titresim frekansi (Hz).")]
    public Vector3 sarsintiAcisi = new Vector3(1.4f, 1.1f, 2.2f);
    public float sarsintiFrekansi = 16f;
    [Tooltip("Travmanin saniyede sonmesi.")]
    public float travmaSonmesi = 1.8f;
    [Tooltip("Durbunde gorsel sarsma zoom^-bu kadar kuculur; nisan kalkisi aynen kalir.")]
    public float durbunSarsmaUssu = 0.6f;
    [Tooltip("Sarsma, gorus acisi ve konum vuruslarinin genel carpani (0 = kapali; nisan kalkisi etkilenmez).")]
    [Range(0f, 1f)] public float efektCarpani = 1f;

    Vector2 bekleyen;
    Vector2 geriDonecek;
    float sonAtis = -10f;
    float simdikiVurus = -1f;
    // ağır silahta yumuşak dönüş: toplam borç, ödenen, başlangıç; hızı sıfırdan başlıyor, sonraki atıştan önce oturuyor
    Vector2 yumusakBorc, yumusakOdenen;
    float yumusakBas = -10f, yumusakGecikme, yumusakSure = 0.06f;
    Vector3 darbe, darbeHiz;
    float fov, fovHiz, konum, konumHiz, travma;

    CinemachineVirtualCamera sanalKamera;
    bool kameraArandi, fovYazildi;
    float tabanFov;

    // görünen sarsma: nişanı kaydırmaz, sadece kamera hedefine
    public Vector3 Darbe { get; private set; }
    // kamera hedefinin bakış yönündeki ofseti (geri ve biraz aşağı)
    public Vector3 KonumOfseti => new Vector3(0f, -0.2f * konum, -konum) * efektCarpani;
    public float SonAtistanBeri => Time.time - sonAtis;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // donus > 0: yumuşak (kritik sönümlü) dönüş, gecikme sonra başlar; 0: keleşteki eski üstel dönüş
    // yatmaYonu: 0 = rastgele yatma, +-1 = o yöne (pompalıda hangi namlu)
    public void Tep(float dikey, float yatay, float toparlanma, float darbeDerece, float darbeYatma,
                    float vurus = 0f, float donus = 0f, float gecikme = 0f, float yatmaYonu = 0f)
    {
        simdikiVurus = vurus > 0f ? vurus : -1f;
        Vector2 kalkis = new Vector2(dikey, yatay);
        bekleyen += kalkis;
        if (donus > 0f)
        {
            // kalan borç + yeni pay, sayaç baştan
            yumusakBorc = yumusakBorc - yumusakOdenen + kalkis * Mathf.Clamp01(toparlanma);
            yumusakOdenen = Vector2.zero;
            yumusakBas = Time.time;
            yumusakGecikme = gecikme;
            yumusakSure = donus;
        }
        else geriDonecek += kalkis * Mathf.Clamp01(toparlanma);
        sonAtis = Time.time;
        float w = 2f * Mathf.PI * darbeFrekansi;
        float yatma = yatmaYonu != 0f ? Mathf.Sign(yatmaYonu) * Random.Range(0.7f, 1f) : Random.Range(-1f, 1f);
        darbeHiz += new Vector3(darbeDerece, Random.Range(-0.35f, 0.35f) * darbeDerece, yatma * darbeYatma) * (w * 1.6f);
    }

    // sadece görüntü sarsılır, nişan ve toparlanma zamanı değişmez (sürgü tıkırtısı gibi)
    public void Titret(float egim, float yatma)
    {
        float w = 2f * Mathf.PI * darbeFrekansi;
        darbeHiz += new Vector3(egim, 0f, Random.Range(-1f, 1f) * yatma) * (w * 1.6f);
    }

    // görüş açısı (derece, + = açılır), omuza itme (metre) ve travma (0-1) vuruşu
    public void Vur(float fovDerece, float geriMetre, float sarsma)
    {
        if (fovDerece != 0f) fovHiz += fovDerece * 2.718f / Mathf.Max(0.01f, fovSuresi);
        if (geriMetre != 0f) konumHiz += geriMetre * 2.718f / Mathf.Max(0.01f, konumSuresi);
        if (sarsma > 0f) travma = Mathf.Min(1f, travma + sarsma);
    }

    public void OyuncuBakti(float asagi, float saga)
    {
        if (asagi > 0f && geriDonecek.x > 0f) geriDonecek.x = Mathf.Max(0f, geriDonecek.x - asagi);
        if (geriDonecek.y != 0f && Mathf.Sign(saga) == -Mathf.Sign(geriDonecek.y))
            geriDonecek.y = Mathf.Sign(geriDonecek.y) * Mathf.Max(0f, Mathf.Abs(geriDonecek.y) - Mathf.Abs(saga));

        // yumuşak dönüşte de oyuncunun telafisi iki kez geri alınmasın: kalan borç küçülür, eğri aynı oranda devam eder
        Vector2 kalan = yumusakBorc - yumusakOdenen;
        if (kalan == Vector2.zero) return;
        Vector2 yeni = kalan;
        if (asagi > 0f && kalan.x > 0f) yeni.x = Mathf.Max(0f, kalan.x - asagi);
        if (kalan.y != 0f && Mathf.Sign(saga) == -Mathf.Sign(kalan.y)) yeni.y = Mathf.Sign(kalan.y) * Mathf.Max(0f, Mathf.Abs(kalan.y) - Mathf.Abs(saga));
        if (yeni == kalan) return;
        float f = YumusakEgri(Time.time);
        float k = 1f - f;
        if (k < 1e-3f) { yumusakBorc = yumusakOdenen = Vector2.zero; return; }
        yumusakBorc = yeni / k;
        yumusakOdenen = yumusakBorc * f;
    }

    // 0 -> 1: gecikmeden sonra kritik sönümlü dönüş
    float YumusakEgri(float zaman)
    {
        float u = Mathf.Max(0f, (zaman - yumusakBas - yumusakGecikme) / Mathf.Max(0.005f, yumusakSure));
        return 1f - (1f + u) * Mathf.Exp(-u);
    }

    public Vector2 Tuket(float dt)
    {
        if (dt <= 0f) return Vector2.zero;

        float vurus = simdikiVurus > 0f ? simdikiVurus : vurusSuresi;
        Vector2 uygula = bekleyen * (1f - Mathf.Exp(-dt / Mathf.Max(0.001f, vurus)));
        bekleyen -= uygula;

        if (Time.time - sonAtis > toparlanmaGecikmesi && geriDonecek != Vector2.zero)
        {
            Vector2 don = geriDonecek * (1f - Mathf.Exp(-dt / Mathf.Max(0.01f, toparlanmaSuresi)));
            if (geriDonecek.sqrMagnitude < 1e-4f) don = geriDonecek;
            geriDonecek -= don;
            uygula -= don;
        }

        if (yumusakBorc != Vector2.zero)
        {
            float f = YumusakEgri(Time.time);
            Vector2 hedef = yumusakBorc * f;
            uygula -= hedef - yumusakOdenen;
            yumusakOdenen = hedef;
            if (f > 0.9995f) yumusakBorc = yumusakOdenen = Vector2.zero;
        }

        float w = 2f * Mathf.PI * darbeFrekansi;
        float wf = 1f / Mathf.Max(0.01f, fovSuresi);
        float wk = 1f / Mathf.Max(0.01f, konumSuresi);
        int adim = Mathf.CeilToInt(dt / 0.008f);
        float h = dt / adim;
        for (int i = 0; i < adim; i++)
        {
            darbeHiz += (-w * w * darbe - 2f * darbeSonumu * w * darbeHiz) * h;
            darbe += darbeHiz * h;
            fovHiz += (-wf * wf * fov - 2f * wf * fovHiz) * h;
            fov += fovHiz * h;
            konumHiz += (-wk * wk * konum - 2f * konumSonumu * wk * konumHiz) * h;
            konum += konumHiz * h;
        }

        travma = Mathf.Max(0f, travma - travmaSonmesi * dt);
        Vector3 titresim = Vector3.zero;
        if (travma > 0f)
        {
            float s = travma * travma, z = Time.time * sarsintiFrekansi;
            titresim = s * new Vector3(sarsintiAcisi.x * (Mathf.PerlinNoise(3.1f, z) * 2f - 1f),
                                       sarsintiAcisi.y * (Mathf.PerlinNoise(17.7f, z) * 2f - 1f),
                                       sarsintiAcisi.z * (Mathf.PerlinNoise(41.3f, z) * 2f - 1f));
        }
        // dürbünde görüntü büyüdüğü için sarsma da büyüyor; kısıyoruz
        float olcek = Mathf.Pow(1f / Mathf.Max(1f, Sniper.ZoomOrani), durbunSarsmaUssu);
        Darbe = (darbe + titresim * efektCarpani) * olcek;
        // 08.12 bomba sersemliği: nişan salınımı, dürbünde zoom kadar küçük
        Vector3 salinim = SersemEtkisi.Salinim;
        if (salinim != Vector3.zero) Darbe += salinim / Mathf.Max(1f, Sniper.ZoomOrani);

        FovUygula();
        return uygula;
    }

    // vuruş sanal kameranın görüş açısına ekleniyor, bitince eski değerine dönüyor
    void FovUygula()
    {
        if (!kameraArandi)
        {
            kameraArandi = true;
            sanalKamera = FindObjectOfType<CinemachineVirtualCamera>();
        }
        if (sanalKamera == null) return;
        if (Mathf.Abs(fov) < 0.002f && Mathf.Abs(fovHiz) < 0.01f && KosuFov < 0.01f)
        {
            if (fovYazildi)
            {
                sanalKamera.m_Lens.FieldOfView = tabanFov;
                fovYazildi = false;
            }
            return;
        }
        if (!fovYazildi) tabanFov = sanalKamera.m_Lens.FieldOfView;
        sanalKamera.m_Lens.FieldOfView = Mathf.Clamp(tabanFov + fov * efektCarpani + KosuFov, 5f, 170f);
        fovYazildi = true;
    }

    // shift ile koşarken görüş biraz açılır (SilahSalinim yazar, derece)
    [System.NonSerialized] public float KosuFov;
    // hareket hissi (21.11): adım salınımı / darbeleri; FirstPersonController.CameraRotation Darbe ve KonumOfseti'ne ekler (HareketHissi yazar)
    // 12.12 inceleme: atılan baltayı baş hafifçe izler (yalnız görünen bakış; SilahInceleme yazar, nişan ve Darbe'ye karışmaz)
    [System.NonSerialized] public Vector3 EkDarbe, EkKonum, IncelemeBakis;
}
