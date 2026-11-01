using UnityEngine;

// Silahlarin ortak efektleri (Resources/Efektler, Oyun > Silah > Efektleri kur):
//  - iz mermisi: namludan isabet noktasina hizla giden parlak cizgi (tek, dunya uzayinda parcacik sistemi),
//  - isabet: vurulan yuzeyin turune gore (YuzeySesi: beton / metal / ahsap) kivilcim, toz, moloz ve kursun izi.
//    Eskiden her silah tek bir efekt kullaniyordu (taramalida her yuzeye "metal" kivilcimi).
public static class SilahEfektleri
{
    const string Klasor = "Efektler/";
    // Isabet efektlerindeki kursun izi (decal) bu kadar sure yuzeyde kalir; havuz da o kadar bekler.
    public const float IsabetSuresi = 6f;

    static ParticleSystem iz;
    static ParticleSystem isabetBeton, isabetMetal, isabetAhsap;
    static bool isabetYuklendi;

    // Iz mermisi: bas (namlu) -> son (isabet / menzil sonu). Kisa mesafede cizilmez (namlu dibindeki duvar).
    public static void Iz(Vector3 bas, Vector3 son, float hiz = 340f)
    {
        if (iz == null)
        {
            var kalip = Resources.Load<ParticleSystem>(Klasor + "IzliMermi");
            if (kalip == null) return;
            iz = Object.Instantiate(kalip);
            iz.name = "IzliMermiler";
        }
        Vector3 d = son - bas;
        float uzunluk = d.magnitude;
        if (uzunluk < 2.5f) return;
        Vector3 yon = d / uzunluk;
        var e = new ParticleSystem.EmitParams
        {
            position = bas + yon * 0.6f,
            velocity = yon * hiz,
            startLifetime = Mathf.Max(0.02f, (uzunluk - 1.2f) / hiz),
            applyShapeToPosition = false,
        };
        iz.Emit(e, 1);
    }

    // Duvar / zemin isabeti: yuzeyin turune gore efekt (yoksa silahin kendi efekti) + kalici kursun izi (KursunIzi).
    public static void IsabetOynat(RaycastHit hit, Quaternion yuzey, ParticleSystem yedek, float izBoyu = 0.3f)
    {
        if (!isabetYuklendi)
        {
            isabetBeton = Resources.Load<ParticleSystem>(Klasor + "Isabet_Beton");
            isabetMetal = Resources.Load<ParticleSystem>(Klasor + "Isabet_Metal");
            isabetAhsap = Resources.Load<ParticleSystem>(Klasor + "Isabet_Ahsap");
            isabetYuklendi = true;
        }
        YuzeySesi y = hit.collider.GetComponentInParent<YuzeySesi>();
        YuzeySesi.Tur tur = y != null ? y.tur : YuzeySesi.Tur.Beton;
        ParticleSystem efekt;
        switch (tur)
        {
            case YuzeySesi.Tur.Metal: efekt = isabetMetal; break;
            case YuzeySesi.Tur.Ahsap:
            case YuzeySesi.Tur.Karton:
            case YuzeySesi.Tur.Plastik: efekt = isabetAhsap; break;
            default: efekt = isabetBeton; break;
        }
        if (efekt != null) EfektHavuzu.Oynat(efekt, hit.point, yuzey, IsabetSuresi);
        else EfektHavuzu.Oynat(yedek, hit.point, yuzey, 0.7f);
        KursunIzi.Birak(hit, tur, izBoyu);
    }
}
