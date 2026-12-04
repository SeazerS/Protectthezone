using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 24.11 (kullanıcı: "oyun içindeki ışıklandırma sistemini düzenle"): gece ışığının yönetmeni, sahnelere dokunmadan çalışma anında.
// Teşhis (Arac_24_11_isik kareleri): gece ortam ışığı sahnede çok parlak (Karantina 0.30/0.34/0.47) ve gece hacminin pozlaması +1.15 EV:
// gece süt gibi düz, sokak lambalarının ışık gölü ortamın altında kalıyor, jeneratör sahası ayrı bir ada gibi okunmuyor, Şehir'de trafo
// tepesi patlıyordu (projektörlere yağmur çarpanı da biniyordu). Şimdi: gece ortamı yarıya iner (sis de), pozlama 0.55 / 0.6, kontrast
// biraz artar, parlama eşiği yükselir, sokak lambaları %35 güçlenir (projektör / araç farı hariç). Hacim profilleri kopyalanır (varlık
// dosyası değişmez). GameManager.Start kurar
public class IsikYonetmeni : MonoBehaviour
{
    public static IsikYonetmeni Aktif { get; private set; }

    [Tooltip("Gece ortam isigi carpani (sahnedeki degerin ustune); yagmurlu haritada ayri.")]
    public float geceOrtamCarpani = 0.5f;
    public float yagmurOrtamCarpani = 0.55f;
    [Tooltip("Sokak lambalarinin isik carpani (projektor / arac fari haric).")]
    public float lambaCarpani = 1.35f;
    [Tooltip("Gece / yagmur hacminin pozlamasi (EV; sahnede 1.15 / 1.1 idi).")]
    public float gecePozlama = 0.55f, yagmurPozlama = 0.6f;
    public float geceKontrast = 10f, yagmurKontrast = 16f;
    [Tooltip("Parlama (bloom) esigi ve gucu.")]
    public float geceParlamaEsigi = 1f, geceParlama = 0.5f, yagmurParlamaEsigi = 0.95f, yagmurParlama = 0.55f;
    [Tooltip("02.12 kis (Sehir): kar beyazi patlamasin diye pozlama biraz kisik, renk soguk ve soluk.")]
    public float kisPozlama = 0.58f, kisKontrast = 14f, kisDoygunluk = -40f, kisParlamaEsigi = 1.05f;
    public Color kisRenkFiltresi = new Color(0.9f, 0.95f, 1f);

    public bool Uygulandi { get; private set; }
    public string Ozet { get; private set; } = "";

    public static void Kur(GameManager gm)
    {
        if (Aktif != null) return;
        new GameObject("IsikYonetmeni").AddComponent<IsikYonetmeni>();
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; }
    void Start() { Uygula(); }

    void Uygula()
    {
        bool yagmur = YagmurluHava.Aktif != null;
        var sb = new System.Text.StringBuilder();
        var gun = FindObjectOfType<GeceGunduzSistemi>();
        if (gun != null)
        {
            float c = yagmur ? yagmurOrtamCarpani : geceOrtamCarpani;
            Color eski = gun.geceAmbient;
            gun.geceAmbient = eski * c;
            // sis de koyulaşır, biraz yoğunlaşır: sokağın uçları karanlığa gömülsün
            gun.geceFog = gun.geceFog * Mathf.Lerp(1f, c, 0.6f);
            gun.geceFogYog *= 1.15f;
            gun.Saat = gun.Saat;
            sb.Append($"ortam {eski} -> {gun.geceAmbient}; ");
        }
        foreach (var v in FindObjectsOfType<Volume>(true))
        {
            var kaynak = v.sharedProfile;
            if (kaynak == null) continue;
            bool gece = kaynak.name.Contains("GeceAtmosfer"), yag = kaynak.name.Contains("YagmurAtmosfer");
            if (!gece && !yag) continue;
            // profile: paylaşılanın kopyası (varlık dosyası değişmez)
            var p = v.profile;
            bool kis = yag && YagmurluHava.KisAktif;
            if (p.TryGet(out ColorAdjustments ca))
            {
                ca.postExposure.Override(kis ? kisPozlama : yag ? yagmurPozlama : gecePozlama);
                ca.contrast.Override(kis ? kisKontrast : yag ? yagmurKontrast : geceKontrast);
                if (kis)
                {
                    ca.saturation.Override(kisDoygunluk);
                    ca.colorFilter.Override(kisRenkFiltresi);
                }
            }
            if (p.TryGet(out Bloom b))
            {
                b.threshold.Override(kis ? kisParlamaEsigi : yag ? yagmurParlamaEsigi : geceParlamaEsigi);
                b.intensity.Override(yag ? yagmurParlama : geceParlama);
            }
            sb.Append($"{kaynak.name} pozlama {(yag ? yagmurPozlama : gecePozlama)}; ");
        }
        int n = 0;
        // yağmurlu haritada YagmurluHava zaten 1.35 vermiş: yarısı kadar daha
        float lc = yagmur ? Mathf.Lerp(1f, lambaCarpani, 0.5f) : lambaCarpani;
        foreach (var l in FindObjectsOfType<SokakLambasi>())
        {
            if (l.Projektor || l.kablosuz) continue;
            l.isikCarpani = lc;
            n++;
        }
        sb.Append($"{n} lamba x{lc:F2}");
        Ozet = sb.ToString();
        Uygulandi = true;
    }
}
