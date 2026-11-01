using UnityEngine;

// Bir silahin geri tepme ayarlari: kamera (nisan kalkisi + darbe) ve silah + kollarin gorsel tepmesi.
// Her silah kendi varsayilanlariyla tanimlar (Ak47, Pompali, Magnum, Sniper); Play'de Inspector'dan ayarlanabilir.
[System.Serializable]
public class GeriTepme
{
    [Header("Kamera (derece)")]
    [Tooltip("Her atista nisanin yukari kalkisi.")]
    public float dikey = 1f;
    [Tooltip("Dikey kalkisa eklenen rastgele pay (+-).")]
    public float dikeyRastgele = 0.15f;
    [Tooltip("Her atista yana kayma (+-). Taramalida seri boyunca desenle.")]
    public float yatay = 0.3f;
    [Tooltip("Atis bitince kalkisin kendiliginden geri inen payi (0-1).")]
    [Range(0f, 1f)] public float toparlanma = 0.6f;
    [Tooltip("Nisani kaydirmayan kisa kamera sarsmasi (derece).")]
    public float darbe = 0.8f;
    [Tooltip("Darbedeki rastgele yana yatma (derece).")]
    public float darbeYatma = 0.6f;

    [Header("Silah + kollar (gorsel, tek parca)")]
    [Tooltip("Omuza dogru geri itme (metre, tepe degeri).")]
    public float geri = 0.03f;
    [Tooltip("Geri itmeyle birlikte yukari kayma (metre).")]
    public float yukari = 0.004f;
    [Tooltip("Namlu kalkisi (derece), donme merkezi etrafinda.")]
    public float aci = 2f;
    [Tooltip("Her atista rastgele yana sapma (derece, +-).")]
    public float yanAci = 0.5f;
    [Tooltip("Her atista rastgele yana yatma (derece, +-).")]
    public float yatma = 1f;
    [Tooltip("Tepeye cikis suresi (sn).")]
    public float vurusSuresi = 0.05f;
    [Tooltip("Dinlenme pozuna oturma suresi (sn). Atis araligindan kisa olmali.")]
    public float oturmaSuresi = 0.3f;
    [Tooltip("Donme merkezi: kameranin uzayinda (metre). Varsayilan omuz / arka kabza civari.")]
    public Vector3 merkez = new Vector3(0.247f, -0.413f, 0.296f);

    [Header("Seri atis birikimi (taramali)")]
    [Tooltip("Seri atista silahin geriye / yukari kayip kalmasi: her atista eklenen pay (0-1).")]
    public float birikimArtisi = 0f;
    [Tooltip("Tam birikimde ek geri itme (metre) ve namlu kalkisi (derece).")]
    public float birikimGeri = 0.015f;
    public float birikimAci = 1.5f;

    [Header("Namlu efekti")]
    [Tooltip("Namlu alevi / duman / kivilcim boyu carpani.")]
    public float namluBoyu = 1f;
    [Tooltip("Her kacinci atista iz mermisi (0 = hic).")]
    public int izAraligi = 1;
    [Tooltip("Duvarda kalan kursun izi karosunun kenar uzunlugu (metre); delik ~%12'si.")]
    public float izBoyu = 0.36f;
}

// 0 -> 1: ta saniyede hizli ama yumusak yukselis (taban'dan baslar), sonra kritik sonumle (1+x)e^-x asmasiz oturma.
// Tepede egim 0, geri sekme yok. Yeni atis gelince zarfin o anki degerinden (taban) devam eder: ziplamaz.
public static class TepmeZarfi
{
    public static float Deger(float t, float ta, float tau, float taban)
    {
        if (t <= 0f) return taban;
        if (t < ta)
        {
            float u = t / ta;
            float yukselis = 0.5f * u * (2f - u) + 0.5f * u * u * (3f - 2f * u);
            return taban + (1f - taban) * yukselis;
        }
        float x = (t - ta) / tau;
        return (1f + x) * Mathf.Exp(-x);
    }
}
