using System.Collections.Generic;
using UnityEngine;

// Pestamal, zincir, kemerden sarkan kafatasi gibi gevsek parcalara ikincil
// hareket: her kemigin ucu yay + yercekimi + sonumle (Verlet) simule edilir,
// kemik o uca dondurulur. Animator'un o kare verdigi poz "dinlenme" kabul
// edilir - yani animasyon bozulmaz, sadece ustune sallanma eklenir.
// Animator'dan SONRA calismasi icin LateUpdate.
public class SarkacKemikler : MonoBehaviour
{
    [System.Serializable]
    public class Zincir
    {
        [Tooltip("Zincirin ilk kemigi; alt cocuklari (tek cocuk zinciri) otomatik eklenir.")]
        public Transform kok;
        [Range(0.01f, 1f), Tooltip("Animasyon pozuna geri cekme gucu (kare basina).")]
        public float sertlik = 0.12f;
        [Range(0f, 1f), Tooltip("Hiz kaybi - yuksek deger sallanmayi cabuk sondurur.")]
        public float sonum = 0.15f;
        public float yercekimi = 4f;
        [Tooltip("Animasyon pozundan en fazla bu kadar (derece) sapabilir.")]
        public float azamiAci = 65f;
    }

    public Zincir[] zincirler;

    class Parca
    {
        public Transform kemik;
        public Vector3 yerelUc;   // kemik uzayinda ucun dinlenme konumu
        public float uzunluk;
        public Vector3 konum;     // simule edilen uc (dunya)
        public Vector3 onceki;
    }

    readonly List<List<Parca>> durum = new List<List<Parca>>();

    void Start()
    {
        Hazirla();
    }

    public void Hazirla()
    {
        durum.Clear();
        foreach (Zincir z in zincirler)
        {
            var liste = new List<Parca>();
            Transform k = z.kok;
            float sonUzunluk = 0.15f;
            while (k != null)
            {
                Transform cocuk = k.childCount > 0 ? k.GetChild(0) : null;
                Vector3 uc;
                if (cocuk != null)
                {
                    uc = cocuk.position;
                }
                else
                {
                    // son kemik: ebeveynden gelen yonu ayni uzunlukta devam ettir
                    Vector3 yon = k.parent != null ? (k.position - k.parent.position).normalized : Vector3.down;
                    uc = k.position + yon * sonUzunluk;
                }
                float uzunluk = Vector3.Distance(k.position, uc);
                if (uzunluk < 1e-4f) break;
                sonUzunluk = uzunluk;
                liste.Add(new Parca { kemik = k, yerelUc = k.InverseTransformPoint(uc), uzunluk = uzunluk, konum = uc, onceki = uc });
                k = cocuk;
            }
            durum.Add(liste);
        }
    }

    void LateUpdate()
    {
        Simule(Time.deltaTime);
    }

    public void Simule(float dt)
    {
        if (dt <= 0f) return; // oyun durduruldugunda donsun

        for (int z = 0; z < durum.Count; z++)
        {
            Zincir ayar = zincirler[z];
            foreach (Parca p in durum[z])
            {
                Vector3 kokKonum = p.kemik.position;
                Vector3 hedef = p.kemik.TransformPoint(p.yerelUc); // animasyonun istedigi uc

                Vector3 hiz = (p.konum - p.onceki) * (1f - ayar.sonum);
                p.onceki = p.konum;
                p.konum += hiz + Vector3.down * ayar.yercekimi * dt * dt + (hedef - p.konum) * ayar.sertlik;

                // uzunluk sabit + azami sapma
                Vector3 hedefYon = (hedef - kokKonum).normalized;
                Vector3 yeniYon = (p.konum - kokKonum).normalized;
                float aci = Vector3.Angle(hedefYon, yeniYon);
                if (aci > ayar.azamiAci)
                {
                    yeniYon = Vector3.Slerp(hedefYon, yeniYon, ayar.azamiAci / aci);
                }
                p.konum = kokKonum + yeniYon * p.uzunluk;

                p.kemik.rotation = Quaternion.FromToRotation(hedefYon, yeniYon) * p.kemik.rotation;
            }
        }
    }
}
