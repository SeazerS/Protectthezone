using UnityEngine;

// silahın kodla oynayan küçük parçaları: keleş sürgüsü, pompalı horozları (animatör bunlara yazmıyor; her karede tabandan kuruyoruz)
public class SilahMekanik : MonoBehaviour
{
    [Header("Surgu (keles)")]
    [Tooltip("Atista surgunun geri kayma mesafesi (metre).")]
    public float surguMesafesi = 0.045f;
    public float surguGeriSuresi = 0.03f;
    public float surguIleriSuresi = 0.07f;
    [Tooltip("Sarjor degisiminde surgu cekme ani (klip basindan sn); 0 = yok.")]
    public float sarjorSurguAni = 1.45f;

    [Header("Horozlar (pompali)")]
    [Tooltip("Kurulu horozun geri yatma acisi (derece).")]
    public float horozAcisi = 34f;
    public float horozDusmeSuresi = 0.025f;
    public float horozKurmaSuresi = 0.4f;
    [Tooltip("Sarjor degisiminde horozlarin kurulmaya basladigi an (sn).")]
    public float horozKurmaAni = 0.2f;

    class Horoz
    {
        public Transform t;
        public Quaternion taban;
        public float bas = 1f, hedef = 1f, ani = -10f, sure = 0.01f;

        public float Deger
        {
            get
            {
                float u = (Time.time - ani) / Mathf.Max(0.001f, sure);
                if (u <= 0f) return bas;
                if (u >= 1f) return hedef;
                return Mathf.Lerp(bas, hedef, u * u * (3f - 2f * u));
            }
        }

        public void Ayarla(float yeniHedef, float yeniSure, float gecikme = 0f)
        {
            bas = Deger;
            hedef = yeniHedef;
            sure = yeniSure;
            ani = Time.time + gecikme;
        }
    }

    Transform kok, surgu;
    Vector3 surguTaban;
    float surguAni = -10f, sarjorAni = -10f;
    readonly Horoz sol = new Horoz(), sag = new Horoz();

    void Awake()
    {
        kok = transform;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Surgu") { surgu = t; surguTaban = t.localPosition; }
            else if (t.name == "HorozSol") { sol.t = t; sol.taban = t.localRotation; }
            else if (t.name == "HorozSag") { sag.t = t; sag.taban = t.localRotation; }
        }
    }

    // yon: pompalıda +1 sağ namlu, -1 sol; diğerlerinde 0
    public void Ates(float yon)
    {
        surguAni = Time.time;
        if (yon > 0f) sag.Ayarla(0f, horozDusmeSuresi);
        else if (yon < 0f) sol.Ayarla(0f, horozDusmeSuresi);
    }

    public void SarjorBasladi()
    {
        sarjorAni = Time.time;
        sol.Ayarla(1f, horozKurmaSuresi, horozKurmaAni);
        sag.Ayarla(1f, horozKurmaSuresi, horozKurmaAni + 0.06f);
    }

    // 24.11 inceleme (pompalı): başparmak kurulu horozları yavaşça indirir, sonra eski hallerine geri kurar (boş namlunun horozu inik kalır)
    float solOnce = 1f, sagOnce = 1f;
    public void IncelemeHorozIndir(float sure)
    {
        solOnce = sol.Deger; sagOnce = sag.Deger;
        sol.Ayarla(solOnce * 0.3f, sure);
        sag.Ayarla(sagOnce * 0.3f, sure, 0.06f);
    }
    public void IncelemeHorozKur(float sure, float arada)
    {
        sol.Ayarla(solOnce, sure);
        sag.Ayarla(sagOnce, sure, arada);
    }
    // 08.12 horoz kurulup yerine oturdu mu; hiç kıpırdamadıysa (boş namlunun inik horozu) hep hayır
    public bool IncelemeHorozOturdu(bool sagMi)
    {
        Horoz h = sagMi ? sag : sol;
        return (sagMi ? sagOnce : solOnce) > 0.05f && Time.time >= h.ani + h.sure;
    }

    // 08.12 inceleme kurması (keleş): kol sesin çekme tıkında geri gelir, bırakma tıkına kadar geride durur, yaylanıp yerine çarpar
    float kurmaAni = -10f, kurmaCikis = 0.02f, kurmaBekle, kurmaInis = 0.02f;
    public void IncelemeKurma(float gecikme, float cikis, float bekle, float inis)
    {
        kurmaAni = Time.time + gecikme;
        kurmaCikis = Mathf.Max(0.001f, cikis); kurmaBekle = Mathf.Max(0f, bekle); kurmaInis = Mathf.Max(0.001f, inis);
    }
    // inceleme kesilince kol geride beklemez, hemen bırakılır
    public void IncelemeKurmaKes()
    {
        float tk = Time.time - kurmaAni;
        if (tk < kurmaCikis) kurmaAni = -10f;
        else if (tk < kurmaCikis + kurmaBekle) kurmaAni = Time.time - kurmaCikis - kurmaBekle;
    }

    float KurmaZarfi(float t)
    {
        if (t < kurmaCikis) { float a = t / kurmaCikis; return 1f - (1f - a) * (1f - a); }
        if (t < kurmaCikis + kurmaBekle) return 1f;
        float v = Mathf.Clamp01((t - kurmaCikis - kurmaBekle) / kurmaInis);
        return 1f - v * v;
    }

    public void SarjorBitti()
    {
        sol.Ayarla(1f, 0.01f);
        sag.Ayarla(1f, 0.01f);
    }

    void LateUpdate()
    {
        if (surgu != null)
        {
            float u = 0f;
            float t = Time.time - surguAni;
            if (t >= 0f && t < surguGeriSuresi + surguIleriSuresi) u = Zarf(t, surguGeriSuresi, surguIleriSuresi);
            if (sarjorSurguAni > 0f)
            {
                float ts = Time.time - sarjorAni - sarjorSurguAni;
                if (ts >= 0f && ts < 0.36f) u = Mathf.Max(u, Zarf(ts, 0.14f, 0.22f));
            }
            float tk = Time.time - kurmaAni;
            if (tk >= 0f && tk < kurmaCikis + kurmaBekle + kurmaInis) u = Mathf.Max(u, KurmaZarfi(tk));
            // geri = silah kökünün (kamera hizalı) -ileri yönü, sürgünün üst düğümünün uzayında
            Vector3 geri = surgu.parent.InverseTransformVector(-kok.forward * surguMesafesi);
            surgu.localPosition = surguTaban + geri * u;
        }
        HorozYaz(sol);
        HorozYaz(sag);
    }

    static float Zarf(float t, float cikis, float inis)
    {
        if (t < cikis) { float u = t / cikis; return 1f - (1f - u) * (1f - u); }
        float v = Mathf.Clamp01((t - cikis) / inis);
        return 1f - v * v * (3f - 2f * v);
    }

    void HorozYaz(Horoz h)
    {
        if (h.t == null) return;
        // kök sağ ekseni etrafında geriye yatar (pivot = düğüm orijini, SilahModelKurulum öyle kurdu)
        Vector3 eksen = h.t.parent.InverseTransformDirection(kok.right);
        h.t.localRotation = Quaternion.AngleAxis(-horozAcisi * h.Deger, eksen) * h.taban;
    }
}
