using UnityEngine;

// namlu alevi + ışık
public class NamluEfekti : MonoBehaviour
{
    public ParticleSystem[] parcaciklar;
    public Light isik;
    [Tooltip("Isik parlamasinin tepe siddeti ve suresi (sn).")]
    public float isikSiddeti = 3.5f;
    public float isikSuresi = 0.06f;

    float isikBaslangic = -1f;
    Color temelRenk = Color.white;

    void Awake()
    {
        if (isik != null) { isik.enabled = false; temelRenk = isik.color; }
    }

    float guc = 1f;

    // guc > 1: pompalının çift namlusu gibi, ilk patlamaya ek parçacık ve daha parlak ışık; renk: jeneratör desteğinde mavi-beyaz
    public void Oynat(Quaternion yon, float yeniGuc = 1f, Color? renk = null)
    {
        transform.rotation = yon;
        guc = Mathf.Max(1f, yeniGuc);
        if (isik != null) isik.color = renk.HasValue ? Color.Lerp(temelRenk, renk.Value, 0.7f) : temelRenk;
        foreach (ParticleSystem p in parcaciklar)
        {
            if (p == null) continue;
            p.Play(false);
            if (guc > 1f && p.emission.burstCount > 0)
            {
                int ek = Mathf.RoundToInt(p.emission.GetBurst(0).count.constantMax * (guc - 1f));
                if (ek > 0) p.Emit(ek);
            }
        }
        if (isik != null)
        {
            isikBaslangic = Time.time;
            isik.enabled = true;
            isik.intensity = isikSiddeti * guc;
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
        isik.intensity = isikSiddeti * guc * (1f - t) * (1f - t) * Random.Range(0.9f, 1.05f);
    }
}
