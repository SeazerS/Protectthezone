using UnityEngine;

// süresi dolunca havuza geri dön
public class HavuzluEfekt : MonoBehaviour
{
    ParticleSystem prefab;
    ParticleSystem kendisi;
    float bitisZamani;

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
