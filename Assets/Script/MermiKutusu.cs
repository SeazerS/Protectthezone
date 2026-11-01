using System.Collections;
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

    public List<Sprite> Silah_Resimleri = new List<Sprite>();

    public string Olusan_Silah;
    public int Olusan_Mermisi;
    public Sprite Olusan_Silah_Resmi;

    public Image Olusan_Silah_Image;
    public int noktasi;

    int gelenDeger;

    // ekrandaki kutu işaretleri bu listeden okuyor
    public static readonly List<MermiKutusu> Hepsi = new List<MermiKutusu>();

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.MermiKutusuIcerigi(out gelenDeger, out Olusan_Mermisi);
        }
        else
        {
            gelenDeger = Random.Range(0, Silah_Cesidi.Length);
            Olusan_Mermisi = Silah_Mermisi[gelenDeger];
        }
        Olusan_Silah = Silah_Cesidi[gelenDeger];
        Olusan_Silah_Resmi = Silah_Resimleri[gelenDeger];

        Olusan_Silah_Image.transform.gameObject.SetActive(false);
        StartCoroutine(Silah_Resmi_Çıkışı());
    }

    IEnumerator Silah_Resmi_Çıkışı()
    {
        yield return new WaitForSeconds(2f);
        Olusan_Silah_Image.transform.gameObject.SetActive(true);
        Olusan_Silah_Image.sprite = Olusan_Silah_Resmi;
    }
}
