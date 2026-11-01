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

    // Sadece GameManager yokken (sahnede tek basina test) kullanilan yedek miktarlar; oyunda miktar asamadan
    // (StageData.kutuMermi) ve silah secimi oyuncunun yedegine gore GameManager'dan gelir.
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

    // Start is called before the first frame update
    void Start()
    {
        // Icerik hemen belirlenir - eskiden 2 sn icinde alinan kutu bos cikiyordu.
        // Hangi silahin kutusu: yedegi en az olan silah daha olasi; miktar asamaya gore artar (ileride zombiler dayanikli).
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
