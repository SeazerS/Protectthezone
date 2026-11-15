using System.Globalization;
using UnityEngine;

// harita rekorları (zorluğa göre ayrı) ve toplamlar (PlayerPrefs): ana menü satırı, harita kartı rozeti, oyun sonu paneli
public static class Rekorlar
{
    const string ToplamOldurmeAnahtari = "Toplam_Oldurme";
    const string ToplamZaferAnahtari = "Toplam_Zafer";
    const string SurumAnahtari = "RekorSurumu";
    static readonly string[] Neler = { "Dalga", "Sure", "Zafer" };

    static string Anahtar(string harita, string ne, Zorluk.Seviye z)
    {
        Gecis();
        return "Rekor_" + harita + "_" + ne + "_" + z;
    }

    static string Anahtar(string harita, string ne) => Anahtar(harita, ne, Zorluk.Secili);

    // zorluk gelmeden önceki rekorlar eski dengede kırıldı; o denge yeni KOLAY'a yakın (biraz zor), oraya taşınıyor
    static bool gecildi;
    static void Gecis()
    {
        if (gecildi) return;
        gecildi = true;
        if (PlayerPrefs.GetInt(SurumAnahtari, 0) >= 2) return;
        foreach (string harita in new[] { "KarantinaSokagi", "SampleScene" })
        {
            foreach (string ne in Neler)
            {
                string eski = "Rekor_" + harita + "_" + ne;
                if (!PlayerPrefs.HasKey(eski)) continue;
                string yeni = eski + "_" + Zorluk.Seviye.Kolay;
                if (!PlayerPrefs.HasKey(yeni)) PlayerPrefs.SetInt(yeni, PlayerPrefs.GetInt(eski));
                PlayerPrefs.DeleteKey(eski);
            }
        }
        PlayerPrefs.SetInt(SurumAnahtari, 2);
        PlayerPrefs.Save();
    }

    public static int ToplamOldurme => PlayerPrefs.GetInt(ToplamOldurmeAnahtari);
    public static int ToplamZafer => PlayerPrefs.GetInt(ToplamZaferAnahtari);
    // haritada görülen en ileri dalga
    public static int Dalga(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Dalga"));
    public static int Dalga(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Dalga", z));
    // en iyi zafer süresi (sn, bütün denemelerin toplamı); 0 = henüz yok
    public static int Sure(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Sure"));
    public static int Sure(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Sure", z));
    public static int Zafer(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Zafer"));
    public static int Zafer(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Zafer", z));

    public static void Oldurme() => PlayerPrefs.SetInt(ToplamOldurmeAnahtari, ToplamOldurme + 1);

    // herhangi bir zorlukta en az bir zafer (bölüm kilidi: Şehir, Karantina temizlenince açılır)
    public static bool Temizlendi(string harita) =>
        Zafer(harita, Zorluk.Seviye.Kolay) + Zafer(harita, Zorluk.Seviye.Orta) + Zafer(harita, Zorluk.Seviye.Zor) > 0;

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
