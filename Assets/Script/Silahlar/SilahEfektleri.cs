using UnityEngine;

// iz mermisi ve isabet efektleri
public static class SilahEfektleri
{
    const string Klasor = "Efektler/";
    public const float IsabetSuresi = 6f;

    static ParticleSystem iz;
    static ParticleSystem isabetBeton, isabetMetal, isabetAhsap;
    static bool isabetYuklendi;

    // renk: jeneratör desteğinde iz mavi-beyaz
    public static void Iz(Vector3 bas, Vector3 son, float hiz = 340f, Color? renk = null)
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
        if (renk.HasValue) e.startColor = renk.Value;
        iz.Emit(e, 1);
    }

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
        // 02.12 kış: karlı yüzeyde beton tozu ve delik yok, mermi kara gömülür
        if (tur == YuzeySesi.Tur.Beton && KarEfektleri.Karli(hit.normal))
        {
            KarEfektleri.Puf(hit.point, hit.normal, 1f);
            return;
        }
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
        // 02.12: gece metale çarpan mermi etrafı bir an kor rengine boyar
        if (tur == YuzeySesi.Tur.Metal && Random.value < 0.6f) KivilcimIsigi(hit.point + hit.normal * 0.12f, 0.7f);
    }

    // 02.12 sekme: yüzeyden seken kızgın kısa iz + seken yöne savrulan kıvılcım + kor ışığı (betonda da kıvılcım)
    static readonly Color SekmeRengi = new Color(1f, 0.58f, 0.24f, 1f);

    public static void SekmeEfekti(Vector3 nokta, Vector3 normal, Vector3 bas, Vector3 son, Vector3 yon, bool metal)
    {
        if (!isabetYuklendi)
        {
            isabetBeton = Resources.Load<ParticleSystem>(Klasor + "Isabet_Beton");
            isabetMetal = Resources.Load<ParticleSystem>(Klasor + "Isabet_Metal");
            isabetAhsap = Resources.Load<ParticleSystem>(Klasor + "Isabet_Ahsap");
            isabetYuklendi = true;
        }
        // kıvılcım demeti seken yöne (metal isabet efekti kendi ileri yönüne saçıyor)
        if (isabetMetal != null) EfektHavuzu.Oynat(isabetMetal, nokta + normal * 0.02f, Quaternion.LookRotation(Vector3.Slerp(normal, yon, 0.6f)), IsabetSuresi);
        KivilcimIsigi(nokta + normal * 0.15f, metal ? 1f : 0.75f);
        IzKisa(bas, son, 190f, SekmeRengi);
    }

    // yüzeyden çıkan kısa iz (Iz 2.5 m altını ve namludan ilk 0.6 m'yi atlıyor)
    static void IzKisa(Vector3 bas, Vector3 son, float hiz, Color renk)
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
        if (uzunluk < 0.8f) return;
        var e = new ParticleSystem.EmitParams
        {
            position = bas,
            velocity = d / uzunluk * hiz,
            startLifetime = Mathf.Max(0.02f, uzunluk / hiz),
            applyShapeToPosition = false,
            startColor = renk,
        };
        iz.Emit(e, 1);
    }

    // kısa kor ışığı havuzu: üç nokta ışığı sırayla (gece kıvılcım çevresini bir an boyar)
    const int IsikAdet = 3;
    const float IsikSuresi = 0.075f;
    static Light[] isiklar;
    static float[] isikBas, isikGuc;
    static int isikSira;

    public static void KivilcimIsigi(Vector3 konum, float guc = 1f)
    {
        if (isiklar == null || isiklar[0] == null) IsikKur();
        int i = isikSira;
        isikSira = (isikSira + 1) % IsikAdet;
        isiklar[i].transform.position = konum;
        isikBas[i] = Time.time;
        isikGuc[i] = guc;
        isiklar[i].enabled = true;
    }

    static void IsikKur()
    {
        var kok = new GameObject("KivilcimIsiklari");
        kok.AddComponent<IsikSurucu>();
        isiklar = new Light[IsikAdet];
        isikBas = new float[IsikAdet];
        isikGuc = new float[IsikAdet];
        for (int i = 0; i < IsikAdet; i++)
        {
            var l = new GameObject("Kivilcim" + i).AddComponent<Light>();
            l.transform.SetParent(kok.transform, false);
            l.type = LightType.Point;
            l.range = 3.2f;
            l.color = new Color(1f, 0.6f, 0.28f);
            l.shadows = LightShadows.None;
            l.intensity = 0f;
            l.enabled = false;
            isiklar[i] = l;
            isikBas[i] = -10f;
        }
    }

    sealed class IsikSurucu : MonoBehaviour
    {
        void Update()
        {
            for (int i = 0; i < IsikAdet; i++)
            {
                Light l = isiklar[i];
                if (l == null || !l.enabled) continue;
                float t = (Time.time - isikBas[i]) / IsikSuresi;
                if (t >= 1f || t < 0f) { l.enabled = false; continue; }
                l.intensity = 2.6f * isikGuc[i] * (1f - t) * (1f - t) * Random.Range(0.8f, 1.1f);
            }
        }
    }
}
