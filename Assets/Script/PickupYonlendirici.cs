using UnityEngine;

// PlayerCapsule > Capsule objesine ekle (CapsuleCollider'in oldugu obje).
// Gercek govde temasi burada olusuyor - silahin kendi objesinde collider
// OLMAMALI, cunku OnTriggerEnter sadece collider'in bulundugu objenin
// KENDI scriptlerinde tetiklenir. Bu script temasi yakalayip, o an
// AKTIF olan silahin zaten yazili olan kutu-alma koduna havale ediyor.
public class PickupYonlendirici : MonoBehaviour
{
    public GameManager gameManager;

    private void OnTriggerEnter(Collider other)
    {
        foreach (GameObject silah in gameManager.Weapons)
        {
            Ak47 ak = silah.GetComponent<Ak47>();
            if (ak != null && ak.silahAktif) { ak.KutuTemasi(other); return; }

            Pompalı pompali = silah.GetComponent<Pompalı>();
            if (pompali != null && pompali.silahAktif) { pompali.KutuTemasi(other); return; }

            Magnum magnum = silah.GetComponent<Magnum>();
            if (magnum != null && magnum.silahAktif) { magnum.KutuTemasi(other); return; }

            Sniper sniper = silah.GetComponent<Sniper>();
            if (sniper != null && sniper.silahAktif) { sniper.KutuTemasi(other); return; }
        }
    }
}