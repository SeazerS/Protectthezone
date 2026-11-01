using System.Collections.Generic;
using UnityEngine;

// Kutu (mermi / saglik kiti / bomba) dogum noktasi secimi. Her kutu turunun kendi secicisi var ama hepsi sahnedeki
// TUM canli kutulara bakar: kutular haritada birbirinin ustune yigilmaz.
// Eskiden nokta tamamen rastgele seciliyordu - ayni yere arka arkaya, oyuncunun hemen yanina ya da haritanin bir
// kosesinde kumelenerek kutu cikabiliyordu. Simdi her bos aday nokta puanlanir:
//   + canli kutulara uzaklik            (kutular haritaya yayilir)
//   + noktanin en son ne zaman kullanildigi (uzun suredir kullanilmayan nokta daha olasi: butun noktalar sirayla gezilir)
//   + kucuk bir rastgelelik             (sira tahmin edilemez)
//   - oyuncuya cok yakin noktalar elenir (kutu oyuncunun ustune dogmaz; baska aday yoksa elenmez).
// Noktalarin kendisi Oyun > Harita > Kutu noktalarini dagit (Assets/Editor/Harita/KutuNoktalari.cs) ile haritaya esit yayilir.
public class KutuNoktaSecici
{
    public const float OyuncuyaEnYakin = 8f;     // metre
    const float UzaklikTavani = 40f;             // bu kadar uzaktaki kutu "yeterince uzak" sayilir
    const float BeklemeTavani = 120f;            // saniye: bu kadar suredir kullanilmayan nokta tam bonus alir
    const float UzaklikAgirligi = 1f, BeklemeAgirligi = 0.7f, RastgeleAgirligi = 0.3f;

    struct Kutu { public Object sahip; public int yuva; public Vector3 konum; }

    // Sahnedeki canli kutular (tum turler). Sahibi yok edilen (sahne yeniden yuklendi) kayitlar secimde ayiklanir.
    static readonly List<Kutu> canliKutular = new List<Kutu>();

    readonly List<float> sonKullanim = new List<float>();

    // Kutu dogdu: sahip = nokta yoneticisi, yuva = ayni yoneticinin kutusunu ayiran sayi (tek kutulu turlerde 0).
    public static void Isaretle(Object sahip, int yuva, Vector3 konum)
    {
        Kaldir(sahip, yuva);
        canliKutular.Add(new Kutu { sahip = sahip, yuva = yuva, konum = konum });
    }

    // Kutu alindi.
    public static void Kaldir(Object sahip, int yuva)
    {
        for (int i = canliKutular.Count - 1; i >= 0; i--)
            if (canliKutular[i].sahip == sahip && canliKutular[i].yuva == yuva) canliKutular.RemoveAt(i);
    }

    // noktalar: bu turun nokta listesi, dolu: su an kutusu duran nokta indeksleri (secilemez, bos olabilir).
    // Donus: secilen indeks, hic uygun nokta yoksa -1.
    public int Sec(IList<GameObject> noktalar, ICollection<int> dolu)
    {
        return Sec(noktalar, dolu, Time.time, OyuncuKonumu(out Vector3 oyuncu) ? oyuncu : (Vector3?)null, Random.value);
    }

    // Test / simulasyon icin: zaman, oyuncu konumu ve rastgele sayi disaridan verilir (rastgele: 0-1; her aday icin turetilir).
    public int Sec(IList<GameObject> noktalar, ICollection<int> dolu, float simdi, Vector3? oyuncu, float rastgeleTohum)
    {
        int n = noktalar.Count;
        while (sonKullanim.Count < n) sonKullanim.Add(float.NegativeInfinity);
        Temizle();

        int enIyi = -1;
        float enIyiPuan = float.NegativeInfinity;
        // Ilk gecis: oyuncudan yeterince uzak adaylar. Hic aday kalmazsa ikinci gecis hepsine bakar.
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
                // Aday basina kararli ama her secimde degisen sapma (ayni tohumla ayni sira, farkli tohumla farkli).
                float sapma = Mathf.Repeat(Mathf.Sin((i + 1) * 12.9898f + rastgeleTohum * 78.233f) * 43758.5453f, 1f);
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

    // Yatay mesafe (yukseklik farki onemsiz; ust kat / catida kutu da uzak sayilmasin diye y yok sayilir).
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
