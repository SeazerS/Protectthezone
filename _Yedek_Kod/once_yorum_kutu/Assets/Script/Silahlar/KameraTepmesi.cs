using UnityEngine;

// Silahlarin kamera geri tepmesi (FirstPersonController okur, kendisi ekler).
//  - Kalkis: her atista nisan yukari (ve silahin desenine gore yana) kalkar. Oyuncunun bakisina gercekten eklenir:
//    taramaliyla uzun seri atista namlu tirmanir, fareyle asagi cekerek telafi edilir. Kalkis bir anda degil
//    ~45 ms'lik hizli bir vurusla uygulanir.
//  - Toparlanma: atis bitince kalkisin bir kismi kendiliginden geri iner (omuz silahi geri oturtur). Oyuncunun
//    fareyle zaten telafi ettigi kisim geri indirilmez, yani nisan asagi kacmaz.
//  - Darbe: nisani kaydirmayan kisa bir sarsma (yay), atisin "vurus" hissi.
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

    Vector2 bekleyen;          // henuz uygulanmamis kalkis (x: yukari derece, y: saga derece)
    Vector2 geriDonecek;       // atis bitince geri inecek pay
    float sonAtis = -10f;
    Vector3 darbe, darbeHiz;   // (yukari, saga, yatma) derece

    // Nisani kaydirmayan sarsma (derece): kamera hedefinin donusune eklenir.
    public Vector3 Darbe => darbe;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // dikey / yatay: nisanin kalkisi (derece). toparlanma: atis bitince bunun ne kadari geri iner (0-1).
    // darbeDerece / darbeYatma: gecici sarsma.
    public void Tep(float dikey, float yatay, float toparlanma, float darbeDerece, float darbeYatma)
    {
        bekleyen += new Vector2(dikey, yatay);
        geriDonecek += new Vector2(dikey, yatay) * Mathf.Clamp01(toparlanma);
        sonAtis = Time.time;
        float w = 2f * Mathf.PI * darbeFrekansi;
        darbeHiz += new Vector3(darbeDerece, Random.Range(-0.35f, 0.35f) * darbeDerece, Random.Range(-1f, 1f) * darbeYatma) * (w * 1.6f);
    }

    // Oyuncunun bu kareki bakis degisimi (derece; asagi / saga pozitif). Telafi edilen kalkis geri indirilmez.
    public void OyuncuBakti(float asagi, float saga)
    {
        if (asagi > 0f && geriDonecek.x > 0f) geriDonecek.x = Mathf.Max(0f, geriDonecek.x - asagi);
        if (geriDonecek.y != 0f && Mathf.Sign(saga) == -Mathf.Sign(geriDonecek.y))
            geriDonecek.y = Mathf.Sign(geriDonecek.y) * Mathf.Max(0f, Mathf.Abs(geriDonecek.y) - Mathf.Abs(saga));
    }

    // Bu karede bakisa eklenecek degisim (x: yukari, y: saga; derece). FirstPersonController her karede bir kez cagirir.
    public Vector2 Tuket(float dt)
    {
        if (dt <= 0f) return Vector2.zero;

        Vector2 uygula = bekleyen * (1f - Mathf.Exp(-dt / Mathf.Max(0.001f, vurusSuresi)));
        bekleyen -= uygula;

        if (Time.time - sonAtis > toparlanmaGecikmesi && geriDonecek != Vector2.zero)
        {
            Vector2 don = geriDonecek * (1f - Mathf.Exp(-dt / Mathf.Max(0.01f, toparlanmaSuresi)));
            if (geriDonecek.sqrMagnitude < 1e-4f) don = geriDonecek;
            geriDonecek -= don;
            uygula -= don;
        }

        // Darbe: sonumlu yay. Dusuk kare hizinda patlamasin diye 8 ms'lik alt adimlarla.
        float w = 2f * Mathf.PI * darbeFrekansi;
        int adim = Mathf.CeilToInt(dt / 0.008f);
        float h = dt / adim;
        for (int i = 0; i < adim; i++)
        {
            darbeHiz += (-w * w * darbe - 2f * darbeSonumu * w * darbeHiz) * h;
            darbe += darbeHiz * h;
        }
        return uygula;
    }
}
