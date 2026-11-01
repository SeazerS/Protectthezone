using UnityEngine;
using UnityEngine.AI;

// dürbünde nişan: hassasiyet zoom oranında düşüyor, yavaş ince harekette biraz daha incelir,
// nişangah zombinin üstündeyken biraz ağırlaşıyor (kendi kendine dönmez, hızlı savuruşa ve takibe karışmaz)
public class NisanYardimi : MonoBehaviour
{
    public static NisanYardimi Instance { get; private set; }

    [Tooltip("Durbunde hassasiyet zoom^-bu kadar olur: 1 = ekranda normal gorusle ayni his, 0 = hic dusmez.")]
    [Range(0f, 1f)] public float zoomEtkisi = 1f;
    [Tooltip("Cok yavas ince harekette hassasiyet bu orana iner (1 = egri kapali); hizli harekette 1.")]
    [Range(0.5f, 1f)] public float hassasEgri = 0.82f;
    [Tooltip("Durbunde nisangah zombinin ustundeyken hassasiyet bu orana iner (1 = kapali).")]
    [Range(0.2f, 1f)] public float surtunme = 0.65f;
    [Tooltip("Surtunmenin zombi kenarindan tasma payi (gercek derece; durbunde ~3.75 kati gorunur).")]
    public float surtunmePayi = 0.3f;
    [Tooltip("Bu acisal hizlarin (derece/sn) ustunde surtunme kaybolur: hizli savurus yapismaz.")]
    public Vector2 surtunmeHizi = new Vector2(10f, 16f);

    int hesapKaresi = -1;
    float sonCarpan = 1f, hiz, sonCagri;
    Camera kamera;
    Transform oyuncu;

    // son karedeki sürtünme (test ve hud için)
    public float Surtunmede { get; private set; }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // girdi: bu karenin fare hareketi (derece cinsinden, hassasiyet uygulanmamış)
    public float Carpan(Vector2 girdiDerece)
    {
        if (hesapKaresi == Time.frameCount) return sonCarpan;
        hesapKaresi = Time.frameCount;
        Surtunmede = 0f;
        float zoom = Sniper.ZoomOrani;
        if (zoom <= 1.01f) { hiz = 0f; return sonCarpan = 1f; }
        float c = Mathf.Pow(1f / zoom, zoomEtkisi) * SettingsManager.durbunHassasiyeti;
        // ekranda istenen açısal hız (derece/sn), 50 ms yumuşatılmış; fare durduğu karelerde de sönüyor
        float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
        float bosluk = Time.unscaledTime - sonCagri - dt;
        if (bosluk > 0f) hiz *= Mathf.Exp(-bosluk / 0.05f);
        sonCagri = Time.unscaledTime;
        float anlik = girdiDerece.magnitude * c / dt;
        hiz += (anlik - hiz) * (1f - Mathf.Exp(-dt / 0.05f));
        c *= Mathf.Lerp(hassasEgri, 1f, Duz(1f, 6f, hiz));
        // zoom oturunca sürtünme devreye giriyor
        if (zoom >= 0.9f * Sniper.AzamiZoom) c *= Surtunme(girdiDerece);
        return sonCarpan = c;
    }

    static float Duz(float a, float b, float x)
    {
        float s = Mathf.Clamp01((x - a) / (b - a));
        return s * s * (3f - 2f * s);
    }

    float Surtunme(Vector2 girdi)
    {
        if (surtunme >= 0.999f || GameManager.isGamePaused) return 1f;
        if (KameraTepmesi.Instance != null && KameraTepmesi.Instance.SonAtistanBeri < 0.3f) return 1f;
        if (kamera == null)
        {
            var gm = GameManager.Instance;
            kamera = gm != null && gm.benimCam != null ? gm.benimCam : Camera.main;
            if (kamera == null) return 1f;
        }
        if (oyuncu == null && KameraTepmesi.Instance != null) oyuncu = KameraTepmesi.Instance.transform;
        Vector3 o = kamera.transform.position, f = kamera.transform.forward;
        float enIyi = 0f;
        Vector3 enIyiNokta = Vector3.zero;
        Dusman enIyiDusman = null;
        foreach (var d in Dusman.Hepsi)
        {
            if (d == null || d.OlduMu) continue;
            Bounds b = d.GovdeSiniri;
            float r = Mathf.Max(0.2f, b.extents.x);
            // kalçadan başa gövde çizgisi
            Vector3 alt = new Vector3(b.center.x, b.min.y + b.size.y * 0.35f, b.center.z);
            Vector3 ust = new Vector3(b.center.x, b.max.y - 0.12f, b.center.z);
            Vector3 nokta = IsinaEnYakin(alt, ust, o, f);
            Vector3 v = nokta - o;
            float m = v.magnitude;
            if (m < 1.5f || m > 260f) continue;
            float aci = Vector3.Angle(f, v);
            float yaricap = Mathf.Atan2(r, m) * Mathf.Rad2Deg;
            float s = 1f - Mathf.InverseLerp(yaricap, yaricap + surtunmePayi, aci);
            if (s > enIyi) { enIyi = s; enIyiNokta = nokta; enIyiDusman = d; }
        }
        if (enIyi <= 0f) return 1f;
        // duvarın arkasındaki zombi sayılmaz
        if (Physics.Linecast(o, enIyiNokta, out RaycastHit h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && h.collider.GetComponentInParent<Dusman>() != enIyiDusman) return 1f;
        float k = enIyi * enIyi * (3f - 2f * enIyi);
        // hızlı savuruşta yapışmasın
        k *= 1f - Duz(surtunmeHizi.x, surtunmeHizi.y, hiz);
        // yürüyen zombiyi takip ederken ağırlaşmasın
        k *= 1f - 0.8f * Takip(enIyiDusman, enIyiNokta, o, girdi);
        Surtunmede = k;
        return Mathf.Lerp(1f, surtunme, k);
    }

    // zombinin ekrandaki yanal kayışıyla oyuncunun hareketi aynı yöndeyse 0-1
    float Takip(Dusman d, Vector3 nokta, Vector3 o, Vector2 girdi)
    {
        if (girdi.sqrMagnitude < 1e-8f) return 0f;
        var ajan = d.GetComponent<NavMeshAgent>();
        if (ajan == null || !ajan.enabled) return 0f;
        Vector3 bagil = ajan.velocity;
        var oyuncuGovde = oyuncu != null ? oyuncu.GetComponent<CharacterController>() : null;
        if (oyuncuGovde != null) bagil -= oyuncuGovde.velocity;
        Transform k = kamera.transform;
        float menzil = Mathf.Max(1f, Vector3.Distance(o, nokta));
        // ekrandaki açısal hız (derece/sn): sağ ve yukarı
        Vector2 w = new Vector2(Vector3.Dot(bagil, k.right), Vector3.Dot(bagil, k.up)) / menzil * Mathf.Rad2Deg;
        if (w.magnitude < 0.5f) return 0f;
        // oyuncunun bakış hareketi: girdi x sağa, y aşağı
        Vector2 bakis = new Vector2(girdi.x, -girdi.y);
        float cos = Vector2.Dot(w.normalized, bakis.normalized);
        return cos > 0f ? cos * Duz(0.5f, 2f, w.magnitude) : 0f;
    }

    // ab doğru parçasının o+f*t ışınına en yakın noktası
    static Vector3 IsinaEnYakin(Vector3 a, Vector3 b, Vector3 o, Vector3 f)
    {
        Vector3 u = b - a, w0 = a - o;
        float A = Vector3.Dot(u, u), B = Vector3.Dot(u, f), C = Vector3.Dot(f, f);
        float D = Vector3.Dot(u, w0), E = Vector3.Dot(f, w0);
        float payda = A * C - B * B;
        float s = payda > 1e-6f ? (B * E - C * D) / payda : 0f;
        return a + u * Mathf.Clamp01(s);
    }
}
