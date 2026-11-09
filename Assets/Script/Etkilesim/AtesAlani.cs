using UnityEngine;

// patlamadan sonra yerde yanan ateş: içine basan zombi tutuşur
public class AtesAlani : MonoBehaviour
{
    public float yaricap = 1.5f;
    [Tooltip("Ateşe değen zombi bu kadar sn daha yanar.")]
    public float yakma = 2.5f;

    float bitis, sonraki;
    static readonly Collider[] tampon = new Collider[64];

    public static AtesAlani Kur(GameObject zemin, float yaricap, float sure)
    {
        var a = zemin.AddComponent<AtesAlani>();
        a.yaricap = yaricap;
        a.bitis = Time.time + sure;
        return a;
    }

    void Update()
    {
        if (Time.time >= bitis) { enabled = false; return; }
        if (Time.time < sonraki) return;
        sonraki = Time.time + 0.3f;
        Vector3 o = transform.position;
        // uzuv isabet kutuları sayılmasın: bir zombi bir kez tutuşsun
        int n = Physics.OverlapSphereNonAlloc(o + Vector3.up * 0.6f, yaricap + 0.4f, tampon, ~(1 << Parcalanma.IsabetKatmani), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var d = tampon[i].GetComponentInParent<Dusman>();
            if (d == null || d.OlduMu) continue;
            // kenardan sıyıran değil, ateşin içine basan
            Vector3 p = d.transform.position - o;
            p.y = 0f;
            float r = yaricap + d.GovdeSiniri.extents.x * 0.5f;
            if (p.sqrMagnitude > r * r) continue;
            Yanma.Tutustur(d, yakma, Yanma.Dps(d));
        }
    }
}
