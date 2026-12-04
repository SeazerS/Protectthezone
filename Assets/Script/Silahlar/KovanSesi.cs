using UnityEngine;

// 02.12: keleş kovanı yere düşünce pirinç sekmesi: ilk iki temas, yumuşak temas sessiz, seride tıkırtı yığılmasın
public class KovanSesi : MonoBehaviour
{
    int temas;
    static float sonCalma = -10f;

    // test için: çalan kovan sesi sayısı
    public static int Sayac { get; private set; }

    public void Firlatildi() => temas = 0;

    void OnCollisionEnter(Collision c)
    {
        if (temas >= 2 || c.contactCount == 0) return;
        // fırlarken oyuncunun gövdesine / silaha değince değil, zemine / duvara düşünce
        if (c.collider.gameObject.layer == 8 || c.collider.GetComponentInParent<CharacterController>() != null) return;
        float hiz = c.relativeVelocity.magnitude;
        if (hiz < 0.7f) return;
        temas++;
        if (Time.time - sonCalma < 0.05f) return;
        sonCalma = Time.time;
        var k = SesKutuphanesi.Al();
        if (k == null || k.kovanDusme == null || k.kovanDusme.Length == 0) return;
        float ses = (temas == 1 ? 0.34f : 0.17f) * Mathf.Clamp01(hiz / 3f + 0.35f);
        // 02.12 kış: kara düşen kovan gömülür, çınlaması boğuk ve kısık
        bool karda = KarEfektleri.Karli(c.GetContact(0).normal);
        if (karda) { ses *= 0.3f; temas = 2; }
        SesCalar.Cal(k.kovanDusme, c.GetContact(0).point, ses, karda ? 0.8f : 0.92f, karda ? 0.9f : 1.12f, 0.6f, 14f);
        Sayac++;
    }
}
