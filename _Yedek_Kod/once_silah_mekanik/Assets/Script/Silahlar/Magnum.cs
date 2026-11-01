using UnityEngine;
using StarterAssets;

// Ortak davranis SilahTemel'de. Burada sadece magnuma ozel kisimlar.
public class Magnum : SilahTemel
{
    [Header("Sekme (Spread)")]
    public FirstPersonController playerController;
    public float spreadAngle = 2.5f;

    [Header("Magnum Sesleri")]
    public AudioSource MermiKovanSesi;

    // Atesin kilidini sarjor eventi degil, SarjorSoundForMagnum aciyor.
    protected override bool SarjorSonundaKilidiAc => false;

    public void SarjorSoundForMagnum()
    {
        atesEdebilirMi = true;
        if (silahAktif && !MermiKovanSesi.isPlaying)
        {
            MermiKovanSesi.Play();
        }
    }

    public override void AtesEt()
    {
        AtesBaslat(true);

        bool hareketli = playerController == null || playerController.IsMoving;
        TekAtis(SapmaliYon(hareketli ? spreadAngle : 0f));
    }
}
