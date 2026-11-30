using UnityEngine;

// süresi dolunca havuza geri dön
public class HavuzluEfekt : MonoBehaviour
{
    ParticleSystem prefab;
    ParticleSystem kendisi;
    float bitisZamani;
    // parçacıklar yerel uzayda mı (kemiğe bağlanınca açılır)
    [System.NonSerialized] public bool Yerel;

    public void Hazirla(ParticleSystem kaynak)
    {
        prefab = kaynak;
        kendisi = GetComponent<ParticleSystem>();
    }

    public void Baslat(float sure)
    {
        bitisZamani = Time.time + sure;
    }

    void Update()
    {
        if (Time.time >= bitisZamani)
        {
            EfektHavuzu.IadeEt(prefab, kendisi);
        }
    }
}
