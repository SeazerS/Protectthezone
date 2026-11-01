using UnityEngine;

// PlayerCapsule > Capsule objesine ekle (CapsuleCollider'in oldugu obje).
// Gercek govde temasi burada olusuyor - silahin kendi objesinde collider
// OLMAMALI, cunku OnTriggerEnter sadece collider'in bulundugu objenin
// KENDI scriptlerinde tetiklenir. Bu script temasi yakalayip, o an
// AKTIF olan silahin zaten yazili olan kutu-alma koduna havale ediyor.
//
// Sadece OnTriggerEnter'a guvenmek bomba kutusunu "bazen" kacirtiyordu:
//  - Oyuncu hizli kosuyor (sahnede MoveSpeed 20, SprintSpeed 50). Fizik 50 Hz'de adim atiyor,
//    yani adim basina 0.4 - 1 metre; kutunun tetikleyicisi ise sadece ~0.4 m genis. Oyuncu
//    tetikleyicinin ustunden iki fizik adimi arasinda atliyor ve "Enter" hic gelmiyor.
//  - "Capsule" collider'i yerden 0.5 m yukarida basliyor; yere yakin kucuk kutulara ancak
//    tam ustlerinden gecince degiyor.
// Bu yuzden her karede oyuncunun CharacterController govdesini (yerden basa kadar) bir onceki
// konumdan simdikine SUPUREREK tarayip oradaki kutulari da alıyoruz. OnTriggerEnter aynen duruyor.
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

    // Bir karede bu mesafeden fazla yer degistiren oyuncu isinlanmistir (yeniden dogus vb.);
    // aradaki yolu taramayiz, yoksa isinlanma yolundaki her kutu alinirdi.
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

        // Su an govdenin icinde kalan kutular (kutu oyuncunun uzerine dogdu, oyuncu durdu...).
        Vector3 merkezSimdi = govde.transform.TransformPoint(govde.center);
        int n = Physics.OverlapCapsuleNonAlloc(merkezSimdi + yukari * yarimGovde, merkezSimdi - yukari * yarimGovde,
                                               yaricap, tampon, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++) EsyayiAl(tampon[i]);

        // Bir onceki konumdan simdikine kadar govdenin sildigi hacim (fizik adimlari arasinda atlananlar).
        if (yolBoyu > 0.001f && yolBoyu < EnFazlaSupurmeMesafesi)
        {
            Vector3 merkezOnce = merkezSimdi - yol;
            int m = Physics.CapsuleCastNonAlloc(merkezOnce + yukari * yarimGovde, merkezOnce - yukari * yarimGovde,
                                                yaricap, yol / yolBoyu, vurusTamponu, yolBoyu, ~0,
                                                QueryTriggerInteraction.Collide);
            for (int i = 0; i < m; i++) EsyayiAl(vurusTamponu[i].collider);
        }

        oncekiKonum = simdi;
    }

    // Sadece bilinen alinabilir esyalar (tetikleyici kutular); duvar, zombi tetikleyicisi vb. degil.
    private void EsyayiAl(Collider c)
    {
        if (c == null || !c.isTrigger || !c.gameObject.activeInHierarchy) return;
        if (c.transform.IsChildOf(govde.transform)) return;

        bool esya;
        if (c.CompareTag("Granate")) esya = c.GetComponentInParent<Granate>() == null;   // atilmis bomba degil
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
