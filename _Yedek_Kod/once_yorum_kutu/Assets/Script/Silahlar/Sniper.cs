using UnityEngine;
using StarterAssets;

// Ortak davranis SilahTemel'de. Burada sadece sniper'a ozel kisimlar: durbun
// ve durbune/harekete gore degisen sapma.
public class Sniper : SilahTemel
{
    [Header("Sekme (Spread)")]
    public float unscopedSpread = 1.2f;
    public float scopedSpread = 0.15f;

    [Header("Hareket Cezasi")]
    [Tooltip("Baslangic degerleri - Play modunda dene, scope'lu haldeki ceza kapali haline gore ORANTILI olarak daha agir olmali")]
    public FirstPersonController playerController;
    public float unscopedHareketCezasi = 1.8f;
    public float scopedHareketCezasi = 0.9f;

    [Header("Durbun")]
    public GameObject Scope;
    public GameObject Crosshair;
    public Vector2 Yakınlık;

    // Ates klibi (AtesEt_Gercekci) mekanizmayi (surgu) oynatiyor; kodla omuza vurus + nisan kalkisi (durbunde de).
    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 2f, dikeyRastgele = 0.3f, yatay = 0.4f, toparlanma = 0.85f, darbe = 0.45f, darbeYatma = 0.15f,
        geri = 0.035f, yukari = 0.006f, aci = 3f, yanAci = 0.3f, yatma = 0.5f, vurusSuresi = 0.05f, oturmaSuresi = 0.4f,
        namluBoyu = 1.25f, izAraligi = 1, izBoyu = 0.55f,
    };
    protected override GeriTepme Tepme => tepme;

    protected override void Start()
    {
        base.Start();
        Yakınlık = benimCam.sensorSize;
    }

    public override void SilahiBirak()
    {
        // Durbunle bakarken silah degistirilirse durbun/zoom ekranda takili kaliyordu.
        if (Scope != null && Scope.activeSelf)
        {
            Nisan(false);
        }

        base.SilahiBirak();
    }

    // Durbun sag tus BASILI oldugu surece acik. Eskiden sadece basma/birakma ani dinleniyordu: duraklatma menusu
    // acikken tus birakilinca "birakma" kaciyor, oyuna donunce durbun ekranda takili kaliyordu.
    // Bomba atilirken silah inik: durbun kapanir.
    protected override void EkGirdi(bool durdu)
    {
        bool istenen = !durdu && !BombaAtici.Mesgul && Input.GetMouseButton(1);
        if (Scope.activeSelf != istenen) Nisan(istenen);
    }

    void Nisan(bool durum)
    {
        Scope.SetActive(durum);
        Crosshair.SetActive(!durum);
        Animatorum.SetBool("Zoom", durum);

        if (durum)
        {
            benimCam.sensorSize = new Vector2(36f, 90f);
            benimCam.cullingMask = ~(1 - 7);
        }
        else
        {
            benimCam.sensorSize = Yakınlık;
            benimCam.cullingMask = -1;
        }
    }

    public override void AtesEt()
    {
        AtesBaslat(true);

        bool hareketli = playerController == null || playerController.IsMoving;
        bool scopeAcik = Scope.activeSelf;

        float currentSpread = scopeAcik ? scopedSpread : unscopedSpread;
        if (hareketli)
        {
            currentSpread += scopeAcik ? scopedHareketCezasi : unscopedHareketCezasi;
        }

        TekAtis(SapmaliYon(currentSpread));
    }
}
