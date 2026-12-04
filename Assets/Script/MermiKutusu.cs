using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MermiKutusu : MonoBehaviour
{
    string[] Silah_Cesidi =
    {
        "Keles",
        "Pompali",
        "Magnum",
        "Sniper"
    };

    int[] Silah_Mermisi =
    {
        60,
        6,
        15,
        5
    };

    // 02.12: eski renkli katalog fotoğrafları, sadece siluet bulunamazsa yedek
    public List<Sprite> Silah_Resimleri = new List<Sprite>();

    public string Olusan_Silah;
    public int Olusan_Mermisi;
    public Sprite Olusan_Silah_Resmi;

    public Image Olusan_Silah_Image;
    public int noktasi;

    int gelenDeger;
    public int SilahIndeksi => gelenDeger;

    // ekrandaki kutu işaretleri bu listeden okuyor
    public static readonly List<MermiKutusu> Hepsi = new List<MermiKutusu>();

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Start()
    {
        int indeks, adet;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.MermiKutusuIcerigi(out indeks, out adet);
        }
        else
        {
            indeks = Random.Range(0, Silah_Cesidi.Length);
            adet = Silah_Mermisi[indeks];
        }
        IcerikAyarla(indeks, adet);

        // 02.12: dönen renkli resim yerine kutu oturunca beliren şablon etiketi
        if (Olusan_Silah_Image != null) Olusan_Silah_Image.gameObject.SetActive(false);
        MermiEtiketi.Kur(this);
    }

    public void IcerikAyarla(int indeks, int adet)
    {
        gelenDeger = Mathf.Clamp(indeks, 0, Silah_Cesidi.Length - 1);
        Olusan_Silah = Silah_Cesidi[gelenDeger];
        Olusan_Mermisi = adet;
        Olusan_Silah_Resmi = Siluet(gelenDeger);
        if (Olusan_Silah_Resmi == null && gelenDeger < Silah_Resimleri.Count) Olusan_Silah_Resmi = Silah_Resimleri[gelenDeger];
    }

    // oyundaki silah modellerinden çıkarılmış şablon siluetleri (Resources/Arayuz/Siluet)
    static readonly string[] SiluetAdi = { "keles", "pompali", "magnum", "sniper" };
    static Sprite[] siluetler;

    public static Sprite Siluet(int indeks)
    {
        if (siluetler == null)
        {
            siluetler = new Sprite[SiluetAdi.Length];
            for (int i = 0; i < SiluetAdi.Length; i++) siluetler[i] = Resources.Load<Sprite>("Arayuz/Siluet/siluet_" + SiluetAdi[i]);
        }
        return indeks >= 0 && indeks < siluetler.Length ? siluetler[indeks] : null;
    }
}
