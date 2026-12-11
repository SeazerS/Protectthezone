using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// harita rekorları (zorluğa göre ayrı) ve toplamlar (PlayerPrefs): ana menü satırı, harita kartı rozeti, oyun sonu paneli, SİCİL
public static class Rekorlar
{
    const string ToplamOldurmeAnahtari = "Toplam_Oldurme";
    const string ToplamZaferAnahtari = "Toplam_Zafer";
    const string ToplamSureAnahtari = "Toplam_Sure";
    const string SeriAnahtari = "Rekor_Seri";
    const string SurumAnahtari = "RekorSurumu";
    public const string SonHaritaAnahtari = "SonHarita";
    static readonly string[] Neler = { "Dalga", "Sure", "Zafer" };
    public static readonly string[] Haritalar = { "KarantinaSokagi", "SampleScene" };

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
        foreach (string harita in Haritalar)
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
    // bütün koşuların toplam süresi (sn; 16.11 gece'den beri sayılıyor)
    public static int ToplamSure => PlayerPrefs.GetInt(ToplamSureAnahtari);
    // bütün koşulardaki en uzun öldürme serisi
    public static int EnUzunSeri => PlayerPrefs.GetInt(SeriAnahtari);
    // haritada görülen en ileri dalga
    public static int Dalga(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Dalga"));
    public static int Dalga(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Dalga", z));
    // en iyi zafer süresi (sn, bütün denemelerin toplamı); 0 = henüz yok
    public static int Sure(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Sure"));
    public static int Sure(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Sure", z));
    public static int Zafer(string harita) => PlayerPrefs.GetInt(Anahtar(harita, "Zafer"));
    public static int Zafer(string harita, Zorluk.Seviye z) => PlayerPrefs.GetInt(Anahtar(harita, "Zafer", z));

    public static void Oldurme() => PlayerPrefs.SetInt(ToplamOldurmeAnahtari, ToplamOldurme + 1);
    public static void SureEkle(int sn) { if (sn > 0) PlayerPrefs.SetInt(ToplamSureAnahtari, ToplamSure + sn); }
    public static void SeriGoruldu(int n) { if (n > EnUzunSeri) PlayerPrefs.SetInt(SeriAnahtari, n); }

    // herhangi bir zorlukta en az bir zafer (bölüm kilidi: Şehir, Karantina temizlenince açılır)
    public static bool Temizlendi(string harita)
    {
        for (int i = 0; i < Zorluk.Sayi; i++) if (Zafer(harita, (Zorluk.Seviye)i) > 0) return true;
        return false;
    }

    public static void DalgaGoruldu(string harita, int dalga)
    {
        if (dalga > Dalga(harita)) PlayerPrefs.SetInt(Anahtar(harita, "Dalga"), dalga);
    }

    // ---- nişanlar: ek kuralla kazanılan zafer (Zorluk.Kurallar)
    static string NisanAnahtari(Zorluk.Kural k) => "Nisan_" + k;
    public static bool Nisan(Zorluk.Kural k) => PlayerPrefs.GetInt(NisanAnahtari(k), 0) > 0;
    public static int NisanSayisi { get { int n = 0; foreach (var kb in Zorluk.Kurallar) if (Nisan(kb.kural)) n++; return n; } }
    // son zaferde ilk kez kazanılan nişanların adları (bitiş paneli)
    public static readonly List<string> SonKazanilanNisanlar = new List<string>();

    // zafer sayılır; süre rekoru kırıldıysa true. Açık ek kuralların nişanları da burada
    public static bool Kazanildi(string harita, int sn)
    {
        PlayerPrefs.SetInt(Anahtar(harita, "Zafer"), Zafer(harita) + 1);
        PlayerPrefs.SetInt(ToplamZaferAnahtari, ToplamZafer + 1);
        int eski = Sure(harita);
        bool rekor = sn > 0 && (eski == 0 || sn < eski);
        if (rekor) PlayerPrefs.SetInt(Anahtar(harita, "Sure"), sn);
        SonKazanilanNisanlar.Clear();
        foreach (var kb in Zorluk.Kurallar)
        {
            if (!Zorluk.KuralAcik(kb.kural) || Nisan(kb.kural)) continue;
            PlayerPrefs.SetInt(NisanAnahtari(kb.kural), 1);
            SonKazanilanNisanlar.Add(kb.nisan);
        }
        PlayerPrefs.Save();
        // ZOR zaferi kâbus kilidini açmış olabilir
        Zorluk.Yenile();
        return rekor;
    }

    // ---- 24.11 akşam: dalga yıldızları (harita × dalga; iki hedef = iki bit; zorluktan bağımsız) ve dalga süresi rekoru (zorluğa göre)
    public static readonly Dictionary<string, int> DalgaSayilari = new Dictionary<string, int> { ["KarantinaSokagi"] = 5, ["SampleScene"] = 6 };
    public const int DalgaBasinaYildiz = 2;
    static string YildizAnahtari(string harita, int dalga) => "Yildiz_" + harita + "_" + dalga;
    public static int Yildiz(string harita, int dalga) => PlayerPrefs.GetInt(YildizAnahtari(harita, dalga), 0);
    // yeni kazanılan yıldız sayısı döner
    public static int YildizKaydet(string harita, int dalga, int maske)
    {
        int eski = Yildiz(harita, dalga), yeni = eski | maske;
        if (yeni != eski) { PlayerPrefs.SetInt(YildizAnahtari(harita, dalga), yeni); PlayerPrefs.Save(); }
        return BitSayisi(yeni) - BitSayisi(eski);
    }
    public static int YildizToplam(string harita)
    {
        int t = 0;
        for (int i = 0; i < DalgaSayisi(harita); i++) t += BitSayisi(Yildiz(harita, i));
        return t;
    }
    public static int YildizAzami(string harita) => DalgaSayisi(harita) * DalgaBasinaYildiz;
    public static int DalgaSayisi(string harita) => DalgaSayilari.TryGetValue(harita, out int n) ? n : 0;
    static int BitSayisi(int x) { int n = 0; while (x != 0) { n += x & 1; x >>= 1; } return n; }

    static string DalgaSureAnahtari(string harita, int dalga) => "Rekor_" + harita + "_D" + (dalga + 1) + "_Sure_" + Zorluk.Secili;
    public static int DalgaSuresi(string harita, int dalga) => PlayerPrefs.GetInt(DalgaSureAnahtari(harita, dalga), 0);
    public static bool DalgaSuresiKaydet(string harita, int dalga, int sn)
    {
        int eski = DalgaSuresi(harita, dalga);
        if (sn <= 0 || (eski > 0 && sn >= eski)) return false;
        PlayerPrefs.SetInt(DalgaSureAnahtari(harita, dalga), sn);
        return true;
    }

    public static string SureYazisi(int sn) => (sn / 60).ToString("00") + ":" + (sn % 60).ToString("00");
    // 3 sa 12 dk gibi (sicil toplamı)
    public static string UzunSure(int sn) => sn >= 3600 ? Dil.F("{0} sa {1} dk", sn / 3600, sn % 3600 / 60) : sn >= 60 ? Dil.F("{0} dk {1} sn", sn / 60, sn % 60) : Dil.F("{0} sn", sn);

    // 1284 -> "1.284" (İngilizcede "1,284")
    public static string Sayi(int n)
    {
        string s = n.ToString("#,0", CultureInfo.InvariantCulture);
        return Dil.Ingilizce ? s : s.Replace(',', '.');
    }

    static readonly Color32[] MadalyaRenkleri =
    {
        new Color32(0xCD, 0x7F, 0x32, 0xFF), new Color32(0xC8, 0xD0, 0xD8, 0xFF), new Color32(0xFF, 0xC8, 0x3D, 0xFF), new Color32(0xE0, 0x29, 0x4A, 0xFF),
    };
    // harita × zorluk madalyası: bronz / gümüş / altın / kızıl
    public static Color Madalya(Zorluk.Seviye z) => MadalyaRenkleri[Mathf.Clamp((int)z, 0, MadalyaRenkleri.Length - 1)];
}

// RÜTBE: indirilen zombi + zaferlerden (zorluğa göre ağır) tecrübe; ana menüde rozet, bitiş panelinde "YENİ RÜTBE"
public static class Rutbe
{
    public static readonly (string ad, int esik)[] Basamaklar =
    {
        ("ÇAYLAK", 0), ("BEKÇİ", 400), ("NÖBETÇİ", 1000), ("AVCI", 2000), ("GAZİ", 3500), ("KOMUTAN", 5500), ("CELLAT AVCISI", 8000), ("EFSANE", 12000),
    };
    // zafer başına tecrübe: KOLAY / ORTA / ZOR / KÂBUS
    static readonly int[] ZaferPuani = { 100, 250, 500, 900 };

    public static int Tecrube
    {
        get
        {
            int t = Rekorlar.ToplamOldurme;
            foreach (string h in Rekorlar.Haritalar)
                for (int i = 0; i < Zorluk.Sayi; i++) t += Rekorlar.Zafer(h, (Zorluk.Seviye)i) * ZaferPuani[Mathf.Min(i, ZaferPuani.Length - 1)];
            return t;
        }
    }

    public static int Basamak(int tecrube)
    {
        int b = 0;
        for (int i = 0; i < Basamaklar.Length; i++) if (tecrube >= Basamaklar[i].esik) b = i;
        return b;
    }

    public static int Simdiki => Basamak(Tecrube);
    // rütbenin ekrandaki adı, seçili dilde (Basamaklar Türkçe kalır)
    public static string Ad(int basamak) => Dil.T(Basamaklar[Mathf.Clamp(basamak, 0, Basamaklar.Length - 1)].ad);
    // sonraki basamağın eşiği; en üstteyse -1
    public static int SonrakiEsik(int basamak) => basamak + 1 < Basamaklar.Length ? Basamaklar[basamak + 1].esik : -1;
    // bu basamakta ne kadar yol alındı (0-1; en üstte 1)
    public static float Ilerleme(int tecrube)
    {
        int b = Basamak(tecrube), sonraki = SonrakiEsik(b);
        if (sonraki < 0) return 1f;
        return Mathf.Clamp01((tecrube - Basamaklar[b].esik) / (float)(sonraki - Basamaklar[b].esik));
    }
}
