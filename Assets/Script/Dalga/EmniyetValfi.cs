using UnityEngine;

// 26.11: tam AI director yerine iki dar emniyet valfi; dalga planı, rekorlar, yıldızlar değişmez, KÂBUS'ta ikisi de kapalı.
// 1) acil ikmal: savunma %40 altında + yedek mermi bitmiş + bomba yokken, sahada kutu yoksa sıradaki mermi kutusu en çok 12 sn erken gelir;
//    dalga başına bir kez, bildirimle (gizli kolaylaştırma değil)
// 2) kritik savunma (%25 altı): sahada aynı anda olabilecek zombi %10 az (GameManager.CanliSiniriUygun)
public class EmniyetValfi : MonoBehaviour
{
    public const float SavunmaEsigi = 0.4f, KritikEsik = 0.25f, ErkenSure = 12f;
    public const int YedekEsigi = 10;

    GameManager gm;
    int kullanilanDalga = -1;
    float sonrakiBakis;

    public static EmniyetValfi Aktif { get; private set; }
    // bu sahnede kaç kez acil ikmal verildi (test / denge)
    public int AcilIkmalSayisi { get; private set; }

    public static void Kur(GameManager gm)
    {
        if (gm == null) return;
        if (!gm.TryGetComponent(out EmniyetValfi v)) v = gm.gameObject.AddComponent<EmniyetValfi>();
        v.gm = gm;
        Aktif = v;
    }

    static bool Kapali => Zorluk.Secili == Zorluk.Seviye.Kabus;

    // canlı sınırından düşülecek zombi sayısı
    public static int SinirIndirimi(GameManager gm, int sinir)
    {
        if (Kapali || gm == null || gm.AttackHeal >= KritikEsik) return 0;
        return Mathf.Max(1, Mathf.RoundToInt(sinir * 0.1f));
    }

    void Update()
    {
        if (gm == null || Kapali || GameManager.isGamePaused || Time.time < sonrakiBakis) return;
        sonrakiBakis = Time.time + 1f;
        int dalga = gm.DalgaIndeksi;
        if (kullanilanDalga == dalga || gm.AttackHeal >= SavunmaEsigi) return;
        if (Kaynaklar.Al(Kaynaklar.Bomba) > 0 || ToplamYedek() > YedekEsigi) return;
        var mp = gm.AmmoBox;
        if (mp == null || !mp.isActiveAndEnabled || mp.AktifKutu > 0) return;
        if (mp.Hizlandir(ErkenSure) < 0.5f) return;
        kullanilanDalga = dalga;
        AcilIkmalSayisi++;
        GeriBildirimHUD.Bildir(Dil.T("İKMAL"), Dil.T("acil ikmal yolda  ·  mermi kutusu erken geliyor"), 3f);
    }

    // ateşli silahların yedek mermisi (balta hariç)
    int ToplamYedek()
    {
        int t = 0;
        if (gm.Weapons == null) return 0;
        foreach (var w in gm.Weapons)
            if (w != null && w.TryGetComponent(out SilahTemel s) && !(s is Balta)) t += s.YedekMermi;
        return t;
    }
}
