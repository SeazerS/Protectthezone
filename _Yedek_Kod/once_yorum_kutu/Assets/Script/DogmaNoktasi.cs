using UnityEngine;

// Dusman dogma noktasina istege bagli boy siniri: bu noktadan en fazla bu boydaki zombi cikar (kapi yuksekligi -
// dev zombi lentonun icinden gecmesin). Bilesen olmayan noktada sinir yok. GameManager uygun noktayi secer;
// hicbir nokta uymazsa herhangi birini kullanir.
public class DogmaNoktasi : MonoBehaviour
{
    [Tooltip("Bu noktadan cikabilecek en uzun zombi (NavMeshAgent boyu x olcek, metre). 0 = sinirsiz.")]
    public float azamiBoy = 0f;
}
