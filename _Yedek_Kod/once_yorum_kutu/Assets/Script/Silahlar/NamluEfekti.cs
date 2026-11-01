using UnityEngine;

// Namlu agzi efekti (Resources/Efektler/NamluAlevi, Oyun > Silah > Efektleri kur): alev + bas alevi + kivilcim +
// duman + kisa isik parlamasi. SilahTemel calisma aninda silahin eski AtesParticle noktasina kurar.
public class NamluEfekti : MonoBehaviour
{
    public ParticleSystem[] parcaciklar;
    public Light isik;
    [Tooltip("Isik parlamasinin tepe siddeti ve suresi (sn).")]
    public float isikSiddeti = 3.5f;
    public float isikSuresi = 0.06f;

    float isikBaslangic = -1f;

    void Awake()
    {
        if (isik != null) isik.enabled = false;
    }

    // yon: namlunun baktigi yon (kameranin ileri yonu). Alev ve kivilcimlar o yone savrulur.
    public void Oynat(Quaternion yon)
    {
        transform.rotation = yon;
        foreach (ParticleSystem p in parcaciklar)
        {
            if (p == null) continue;
            p.Play(false);
        }
        if (isik != null)
        {
            isikBaslangic = Time.time;
            isik.enabled = true;
            isik.intensity = isikSiddeti;
        }
    }

    void Update()
    {
        if (isikBaslangic < 0f || isik == null) return;
        float t = (Time.time - isikBaslangic) / Mathf.Max(0.001f, isikSuresi);
        if (t >= 1f)
        {
            isik.enabled = false;
            isikBaslangic = -1f;
            return;
        }
        // hizli titrek sonme
        isik.intensity = isikSiddeti * (1f - t) * (1f - t) * Random.Range(0.9f, 1.05f);
    }
}
