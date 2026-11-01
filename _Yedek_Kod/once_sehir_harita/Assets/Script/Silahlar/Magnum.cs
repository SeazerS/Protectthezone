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

    // Ates klibi (AtesEt_Gercekci) kollari / tabancayi zaten kaldiriyor; kodla sadece hafif ek vurus. Agir kalibre:
    // nisan ~3.4 derece kalkar, cogu geri iner.
    [Header("Geri Tepme")]
    public GeriTepme tepme = new GeriTepme
    {
        dikey = 3.4f, dikeyRastgele = 0.4f, yatay = 0.6f, toparlanma = 0.85f, darbe = 1.8f, darbeYatma = 1.2f,
        geri = 0.02f, yukari = 0.006f, aci = 3.5f, yanAci = 0.6f, yatma = 1.2f, vurusSuresi = 0.045f, oturmaSuresi = 0.35f,
        namluBoyu = 1.1f, izAraligi = 1,
    };
    protected override GeriTepme Tepme => tepme;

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
