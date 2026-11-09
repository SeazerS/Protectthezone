using UnityEngine;

// hızlı koşunca kutuyu kaçırıyordu, gövdeyi tarayarak alıyoruz
public class PickupYonlendirici : MonoBehaviour
{
    public GameManager gameManager;

    [Tooltip("Kutuyu almak icin CharacterController govdesinin etrafinda ek mesafe (metre).")]
    public float ekAlimYaricapi = 0.35f;

    CharacterController govde;
    Vector3 oncekiKonum;
    bool konumHazir;
    readonly Collider[] tampon = new Collider[24];
    readonly RaycastHit[] vurusTamponu = new RaycastHit[24];

    const float EnFazlaSupurmeMesafesi = 4f;

    private void OnTriggerEnter(Collider other)
    {
        Ilet(other);
    }

    private void Awake()
    {
        govde = GetComponentInParent<CharacterController>();
    }

    private void LateUpdate()
    {
        if (govde == null || gameManager == null || GameManager.isGamePaused) return;

        Vector3 simdi = govde.transform.position;
        if (!konumHazir)
        {
            oncekiKonum = simdi;
            konumHazir = true;
        }

        Vector3 yol = simdi - oncekiKonum;
        float yolBoyu = yol.magnitude;

        float yaricap = govde.radius + ekAlimYaricapi;
        float yarimGovde = Mathf.Max(0f, govde.height * 0.5f - govde.radius);
        Vector3 yukari = govde.transform.up;

        Vector3 merkezSimdi = govde.transform.TransformPoint(govde.center);
        // zombi uzuv isabet kutuları tamponu doldurup kutuyu kaçırtmasın
        int maske = ~(1 << Parcalanma.IsabetKatmani);
        int n = Physics.OverlapCapsuleNonAlloc(merkezSimdi + yukari * yarimGovde, merkezSimdi - yukari * yarimGovde,
                                               yaricap, tampon, maske, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++) EsyayiAl(tampon[i]);

        if (yolBoyu > 0.001f && yolBoyu < EnFazlaSupurmeMesafesi)
        {
            Vector3 merkezOnce = merkezSimdi - yol;
            int m = Physics.CapsuleCastNonAlloc(merkezOnce + yukari * yarimGovde, merkezOnce - yukari * yarimGovde,
                                                yaricap, yol / yolBoyu, vurusTamponu, yolBoyu, maske,
                                                QueryTriggerInteraction.Collide);
            for (int i = 0; i < m; i++) EsyayiAl(vurusTamponu[i].collider);
        }

        oncekiKonum = simdi;
    }

    private void EsyayiAl(Collider c)
    {
        if (c == null || !c.isTrigger || !c.gameObject.activeInHierarchy) return;
        if (c.transform.IsChildOf(govde.transform)) return;

        bool esya;
        if (c.CompareTag("Granate")) esya = c.GetComponentInParent<Granate>() == null;
        else esya = c.CompareTag("Saglık") || c.GetComponentInParent<MermiKutusu>() != null;

        if (esya) Ilet(c);
    }

    private void Ilet(Collider other)
    {
        if (gameManager == null) return;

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
