using UnityEngine;

// Objenin yuzey malzemesi: mermi isabet sesi ve (Rigidbody'si varsa) devrilip carpma sesi buna gore secilir.
// Bu bilesen olmayan yuzeyler beton/asfalt sayilir. Devrilen variller, cop kutulari, sandiklar bu bilesenle
// carpinca tangirdar; arabalar, bariyerler, direkler isabet sesini metal/beton olarak belirler.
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

    // SilahTemel cagirir. Pompalinin 6 sacmasi ayni karede 6 ses cikarmasin diye karede en fazla 2 isabet sesi.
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

        // Sert yuzeyde ara sira sekme vizlamasi.
        if ((t == Tur.Beton || t == Tur.Metal) && Random.value < 0.14f)
        {
            SesCalar.Cal(k.sekme, hit.point, 0.45f, 0.85f, 1.15f, 2f, 50f);
        }
    }
}
