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

    protected override void EkGirdi(bool durdu)
    {
        if (durdu) return;

        if (Input.GetMouseButtonDown(1))
        {
            Nisan(true);
        }
        else if (Input.GetMouseButtonUp(1))
        {
            Nisan(false);
        }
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
