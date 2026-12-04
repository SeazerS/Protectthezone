using UnityEngine;

// yüzeye göre isabet ve çarpma sesi
public class YuzeySesi : MonoBehaviour
{
    public enum Tur { Beton, Metal, Ahsap, Plastik, Karton }
    public Tur tur = Tur.Metal;
    [Tooltip("Bu goreli hizin (m/s) altindaki carpismalar ses cikarmaz (yerde yuvarlanma, ufak temas).")]
    public float esikHiz = 1.2f;

    Rigidbody govde;
    float sonCarpma;

    static int sonKare = -1;
    static int kareSayisi;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
    }

    void OnCollisionEnter(Collision c)
    {
        if (govde == null || govde.isKinematic) return;
        float hiz = c.relativeVelocity.magnitude;
        if (hiz < esikHiz || Time.time - sonCarpma < 0.12f) return;
        sonCarpma = Time.time;

        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k == null) return;
        float ses = 0.25f + 0.75f * Mathf.Clamp01((hiz - esikHiz) / 6f);
        Vector3 nokta = c.contactCount > 0 ? c.GetContact(0).point : transform.position;
        SesCalar.Cal(CarpmaKlipleri(k), nokta, ses, 0.9f, 1.1f, 1.5f, 40f);
    }

    AudioClip[] CarpmaKlipleri(SesKutuphanesi k)
    {
        switch (tur)
        {
            case Tur.Metal: return k.carpmaMetal;
            case Tur.Ahsap: return k.carpmaAhsap;
            case Tur.Plastik: return k.carpmaPlastik;
            case Tur.Karton: return k.carpmaKarton;
            default: return k.isabetBeton;
        }
    }

    public static void MermiIsabeti(RaycastHit hit, bool dusmanMi)
    {
        if (Time.frameCount != sonKare)
        {
            sonKare = Time.frameCount;
            kareSayisi = 0;
        }
        if (++kareSayisi > 2) return;

        SesKutuphanesi k = SesKutuphanesi.Al();
        if (k == null) return;

        if (dusmanMi)
        {
            SesCalar.Cal(k.isabetEt, hit.point, 0.8f, 0.9f, 1.1f, 1.5f, 35f);
            return;
        }

        YuzeySesi y = hit.collider.GetComponentInParent<YuzeySesi>();
        Tur t = y != null ? y.tur : Tur.Beton;
        // 02.12 kış: karlı yüzeyde boğuk "pof" (KarEfektleri)
        if (t == Tur.Beton && KarEfektleri.Karli(hit.normal) && KarEfektleri.Isabet.Length > 0)
        {
            SesCalar.Cal(KarEfektleri.Isabet, hit.point, 0.7f, 0.9f, 1.1f, 1.5f, 35f);
            return;
        }
        AudioClip[] klipler;
        switch (t)
        {
            case Tur.Metal: klipler = k.isabetMetal; break;
            case Tur.Ahsap:
            case Tur.Karton: klipler = k.isabetAhsap; break;
            case Tur.Plastik: klipler = k.isabetAhsap; break;
            default: klipler = k.isabetBeton; break;
        }
        float perde = t == Tur.Plastik ? 1.3f : 1f;
        SesCalar.Cal(klipler, hit.point, 0.75f, 0.9f * perde, 1.1f * perde, 1.5f, 45f);
        // 02.12: sekme vızıltısı artık açıya bağlı, görüntüsüyle birlikte Sekme.Dene'de (rastgele %14 kaldırıldı)
    }
}
