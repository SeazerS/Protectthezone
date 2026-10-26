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
        foreach (GameObject silahObjesi in gameManager.Weapons)
        {
            SilahTemel silah = silahObjesi.GetComponent<SilahTemel>();
            if (silah != null && silah.silahAktif)
            {
                silah.KutuTemasi(other);
                return;
            }
        }
    }
}
