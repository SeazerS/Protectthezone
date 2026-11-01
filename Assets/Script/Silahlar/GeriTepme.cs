using UnityEngine;

// her silahın tepme ayarları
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
    [Tooltip("Kalkisin uygulanma suresi (sn); 0 = kameranin varsayilani (0.07). Kisa = sert tekme.")]
    public float kameraVurusSuresi = 0f;
    [Tooltip("Yumusak (kritik sonumlu) donusun zaman sabiti (sn); 0 = keles gibi eski ustel donus. Sonraki atistan once oturmali.")]
    public float kameraToparlanmaSuresi = 0f;
    [Tooltip("Yumusak donus atistan bu kadar sn sonra baslar.")]
    public float kameraGecikme = 0.06f;
    [Tooltip("Gorus acisi vurusu (derece, + = acilir); 0 = yok.")]
    public float fovVurus = 0f;
    [Tooltip("Kameranin omuza itilmesi (metre); 0 = yok.")]
    public float konumVurus = 0f;
    [Tooltip("Travma sarsintisi (0-1, ust uste birikir); 0 = yok.")]
    public float sarsinti = 0f;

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
    [Tooltip("Donuste hafif ileri sekip oturma (0 = sekmesiz, keles boyle; 0.3 = revolver gibi).")]
    [Range(0f, 0.8f)] public float sekme = 0f;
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

public static class TepmeZarfi
{
    public static float Deger(float t, float ta, float tau, float taban, float sekme = 0f)
    {
        if (t <= 0f) return taban;
        if (t < ta)
        {
            float u = t / ta;
            float yukselis = 0.5f * u * (2f - u) + 0.5f * u * u * (3f - 2f * u);
            return taban + (1f - taban) * yukselis;
        }
        float x = (t - ta) / tau;
        if (sekme <= 0.001f) return (1f + x) * Mathf.Exp(-x);
        // az sönümlü yay: dinlenmeyi biraz geçip geri oturuyor
        float z = Sonum(sekme), wd = Mathf.Sqrt(1f - z * z);
        return Mathf.Exp(-z * x) * (Mathf.Cos(wd * x) + z / wd * Mathf.Sin(wd * x));
    }

    public static float Sonum(float sekme) => 1f - 0.75f * Mathf.Clamp(sekme, 0f, 0.8f);

    // zarf bu kadar tau sonra sıfır sayılır
    public static float BitisX(float sekme) => sekme <= 0.001f ? 9.5f : 9.5f / Sonum(sekme);
}
