using UnityEngine;

// büyük zombi alçak kapıdan çıkmasın diye boy sınırı
public class DogmaNoktasi : MonoBehaviour
{
    [Tooltip("Bu noktadan cikabilecek en uzun zombi (NavMeshAgent boyu x olcek, metre). 0 = sinirsiz.")]
    public float azamiBoy = 0f;
}
