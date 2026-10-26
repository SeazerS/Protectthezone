using UnityEngine;

// Oyuncu kaynaklarinin (mermi, saglik, bomba) PlayerPrefs anahtarlari tek
// yerde. Eskiden her scriptte elle yaziliyordu - bir harf hatasi sessizce
// ayri bir kayit acardi.
public static class Kaynaklar
{
    public const string Saglik = "Saglık";
    public const string Bomba = "Bomba";
    public const string EnIyiDalga = "EnIyiDalga";

    public static string MermiAnahtari(string silahAdi) => silahAdi + "_Mermi";

    public static int Al(string anahtar) => PlayerPrefs.GetInt(anahtar);

    public static void Ayarla(string anahtar, int deger) => PlayerPrefs.SetInt(anahtar, deger);

    public static int Ekle(string anahtar, int miktar)
    {
        int yeni = PlayerPrefs.GetInt(anahtar) + miktar;
        PlayerPrefs.SetInt(anahtar, yeni);
        return yeni;
    }
}
