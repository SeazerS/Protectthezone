using UnityEngine;

// KÂBUS'a özgü: kafadan öldüren atış mermi iade eder (Zorluk.kafaAvi keleş mermisi; pompalı / magnum / sniper'da şarjör oranıyla 1),
// zombinin başında "+3 KAFA AVI" yazar. Balta ve bomba sayılmaz. GameManager.Start kurar, kural yoksa hiç eklenmez
public class KafaAvi : MonoBehaviour
{
    static readonly Color Renk = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    GameManager gm;
    // bu koşuda iade edilen toplam (bitiş paneli)
    public static int KosuIade;

    public static void Kur(GameManager gm)
    {
        if (gm == null || Zorluk.Simdiki.kafaAvi <= 0 || gm.GetComponent<KafaAvi>() != null) return;
        gm.gameObject.AddComponent<KafaAvi>().gm = gm;
    }

    public static void Sifirla() => KosuIade = 0;

    void OnEnable() { SilahTemel.Vuruldu += Vurus; }
    void OnDisable() { SilahTemel.Vuruldu -= Vurus; }

    // kaç mermi: keleş (şarjör 30) 3, pompalı / magnum / sniper 1
    public static int Iade(SilahTemel s)
    {
        if (s == null) return 0;
        return Mathf.Max(1, Mathf.RoundToInt(Zorluk.Simdiki.kafaAvi * Mathf.Max(1, s.sarjorMermi) / 30f));
    }

    void Vurus(SilahTemel s, Dusman d, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        if (!kafa || !oldu || bagisik || s == null || s is Balta || d == null || gm == null) return;
        int n = Iade(s);
        // doğrudan silaha (GameManager.MermiEkle kutu adlarıyla çalışıyor: "Taramali" silah adı oraya uymuyor); üst sınır taşıma sınırı
        int azami = int.MaxValue;
        for (int i = 0; i < gm.Weapons.Length; i++)
            if (gm.Weapons[i] == s.gameObject && gm.azamiMermi != null && i < gm.azamiMermi.Length && gm.azamiMermi[i] > 0) azami = gm.azamiMermi[i];
        // yedek taşıma sınırındaysa mermi eklenmiyor ya da azı ekleniyor: gerçekten eklenen sayılır, hiç eklenmediyse yazı da ses de yok
        int once = s.YedekMermi;
        s.MermiEkle(n, azami);
        n = s.YedekMermi - once;
        if (n <= 0) return;
        KosuIade += n;
        // başının üstünde ("KAFADAN" öldürme etiketinin üstüne gelmesin diye biraz daha yukarıda)
        Vector3 p = d.transform.position + Vector3.up * 2.4f;
        var an = d.GetComponent<Animator>();
        Transform kafaKemigi = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
        if (kafaKemigi != null) p = kafaKemigi.position + Vector3.up * 0.95f;
        GeriBildirimHUD.DunyaYazisi(p, Dil.F("+{0} KAFA AVI", n), Renk);
        GeriBildirimHUD.IpucuGoster("KafaAvi", "", Dil.T("KAFA AVI: kafadan öldüren her atış mermi iade eder, gövdeye sıkma"), 3, 5f);
        var k = SesKutuphanesi.Al();
        if (k != null && k.kutuMermiAl != null) SesCalar.Onemli(k.kutuMermiAl, 0.3f, 1.3f);
    }
}
