using System.Globalization;
using UnityEngine;

// harita rekorları ve toplamlar (PlayerPrefs): ana menü satırı, harita kartı rozeti, oyun sonu paneli
public static class Rekorlar
{
    const string ToplamOldurmeAnahtari = "Toplam_Oldurme";
    const string ToplamZaferAnahtari = "Toplam_Zafer";

    static string Anahtar(string harita, string ne) => "Rekor_" + harita + "_" + ne;

    public static int ToplamOldurme => PlayerPrefs.GetInt(ToplamOldurmeAnahtari);
    public static int ToplamZafer => PlayerPrefs.GetInt(ToplamZaferAnahtari);
    // haritada görülen en ileri dalga
    public static int Dalga(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Dalga"));
    // en iyi zafer süresi (sn, bütün denemelerin toplamı); 0 = henüz yok
    public static int Sure(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Sure"));
    public static int Zafer(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Zafer"));

    public static void Oldurme() => PlayerPrefs.SetInt(ToplamOldurmeAnahtari, ToplamOldurme + 1);

    public static void DalgaGoruldu(string harita, int dalga)
    {
        if (dalga > Dalga(harita)) PlayerPrefs.SetInt(Anahtar(harita, "Dalga"), dalga);
    }

    // zafer sayılır; süre rekoru kırıldıysa true
    public static bool Kazanildi(string harita, int sn)
    {
        PlayerPrefs.SetInt(Anahtar(harita, "Zafer"), Zafer(harita) + 1);
        PlayerPrefs.SetInt(ToplamZaferAnahtari, ToplamZafer + 1);
        int eski = Sure(harita);
        bool rekor = sn > 0 && (eski == 0 || sn < eski);
        if (rekor) PlayerPrefs.SetInt(Anahtar(harita, "Sure"), sn);
        PlayerPrefs.Save();
        return rekor;
    }

    public static string SureYazisi(int sn) => (sn / 60).ToString("00") + ":" + (sn % 60).ToString("00");

    // 1284 -> "1.284"
    public static string Sayi(int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
}
