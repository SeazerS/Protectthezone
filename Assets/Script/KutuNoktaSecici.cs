using System.Collections.Generic;
using UnityEngine;

// kutunun çıkacağı nokta: diğer kutulardan uzak, oyuncudan en az 8 m, uzun süredir boş olan
public class KutuNoktaSecici
{
    public const float OyuncuyaEnYakin = 8f;
    const float UzaklikTavani = 40f;
    const float BeklemeTavani = 120f;
    const float UzaklikAgirligi = 1f, BeklemeAgirligi = 0.7f, RastgeleAgirligi = 0.3f;

    struct Kutu { public Object sahip; public int yuva; public Vector3 konum; }

    static readonly List<Kutu> canliKutular = new List<Kutu>();

    readonly List<float> sonKullanim = new List<float>();

    public static void Isaretle(Object sahip, int yuva, Vector3 konum)
    {
        Kaldir(sahip, yuva);
        canliKutular.Add(new Kutu { sahip = sahip, yuva = yuva, konum = konum });
    }

    public static void Kaldir(Object sahip, int yuva)
    {
        for (int i = canliKutular.Count - 1; i >= 0; i--)
            if (canliKutular[i].sahip == sahip && canliKutular[i].yuva == yuva) canliKutular.RemoveAt(i);
    }

    public int Sec(IList<GameObject> noktalar, ICollection<int> dolu)
    {
        return Sec(noktalar, dolu, Time.time, OyuncuKonumu(out Vector3 oyuncu) ? oyuncu : (Vector3?)null, Random.value);
    }

    // test için zaman ve oyuncu dışarıdan verilebiliyor
    public int Sec(IList<GameObject> noktalar, ICollection<int> dolu, float simdi, Vector3? oyuncu, float rastgeleTohum)
    {
        int n = noktalar.Count;
        while (sonKullanim.Count < n) sonKullanim.Add(float.NegativeInfinity);
        Temizle();

        int enIyi = -1;
        float enIyiPuan = float.NegativeInfinity;
        for (int gecis = 0; gecis < 2 && enIyi < 0; gecis++)
        {
            for (int i = 0; i < n; i++)
            {
                GameObject nokta = noktalar[i];
                if (nokta == null || (dolu != null && dolu.Contains(i))) continue;
                Vector3 p = nokta.transform.position;
                if (gecis == 0 && oyuncu.HasValue && Mesafe(p, oyuncu.Value) < OyuncuyaEnYakin) continue;

                float enYakin = UzaklikTavani;
                for (int k = 0; k < canliKutular.Count; k++) enYakin = Mathf.Min(enYakin, Mesafe(p, canliKutular[k].konum));

                float bekleme = Mathf.Clamp01((simdi - sonKullanim[i]) / BeklemeTavani);
                float sapma = Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + rastgeleTohum * 78.233f) * 43758.5453f, 1f);
                // uzaklık + bekleme süresi + biraz rastgelelik
                float puan = enYakin / UzaklikTavani * UzaklikAgirligi + bekleme * BeklemeAgirligi + sapma * RastgeleAgirligi;
                if (puan > enIyiPuan) { enIyiPuan = puan; enIyi = i; }
            }
        }
        if (enIyi >= 0) sonKullanim[enIyi] = simdi;
        return enIyi;
    }

    static void Temizle()
    {
        for (int i = canliKutular.Count - 1; i >= 0; i--)
            if (canliKutular[i].sahip == null) canliKutular.RemoveAt(i);
    }

    static float Mesafe(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static bool OyuncuKonumu(out Vector3 konum)
    {
        Camera kamera = GameManager.Instance != null && GameManager.Instance.benimCam != null ? GameManager.Instance.benimCam : Camera.main;
        konum = kamera != null ? kamera.transform.position : Vector3.zero;
        return kamera != null;
    }
}
