using System.Collections.Generic;
using UnityEngine;

// 24.11 akşam (kullanıcı: "bomba mekaniğini daha güzel hale getir ve sistemi düzenle"): bomba / varil / tüp patlamasının ORTAK hasar modeli.
// Eskiden üç ayrı kopya vardı: bomba 5 m içindeki herkesi düz öldürüyordu, varil dibinde ölüm + uzaklaştıkça azalan hasar + yanma.
// Şimdi hepsi: ölüm yarıçapı içinde ölüm (uzuvlar savrulur), dışında kenara doğru azalan hasar + sendeleme + yanma; boss / dev bomba
// hasarının yakınlığa göre payını alır; SERSEM boss (evre çentiğindeki fırsat anı) x1.5 yer. Dalga hedefleri Oldurdu olayını dinler
public static class Patlama
{
    public struct Ayar
    {
        public string ad;               // HUD etiketi: BOMBA / HAVA PATLAMASI / VARİL / TÜP
        public float yaricap;           // etki yarıçapı (m)
        public float olumYaricapi;      // bu kadar yakındaki normal zombi ölür
        public float hasarIc, hasarDis; // ölüm yarıçapının hemen dışından kenara kadar hasar
        public float bossCarpani;       // boss / dev: bombaHasari x bu (dibinde)
        public float bossKenar;         // kenarda kalan pay (0.4 = kenarda dibindekinin %40'ı)
        public float itme, itmeYukari;  // fizik cisimleri (varil, parçalar)
        public float yanmaSure;         // vurulan bu kadar sn yanar (0 = yanmaz)
        public bool gorusGerek;         // duvar / araç arkasındakine geçmesin (havada patlayan bombaya uygulanmaz)
    }

    public struct Sonuc { public int olen, vurulan, bossVurus; public bool sersemVurus; }

    // merkez, ölen sayısı, etiket, havada mı
    public static event System.Action<Vector3, int, string, bool> Oldurdu;

    public const float SersemCarpani = 1.5f;
    static readonly Color SersemRengi = new Color(1f, 0.69f, 0.12f);

    public static Sonuc Uygula(Vector3 merkez, Ayar a, bool havada = false)
    {
        var s = new Sonuc();
        var vurulan = new HashSet<Dusman>();
        float r = Mathf.Max(0.1f, a.yaricap);
        foreach (var c in Physics.OverlapSphere(merkez, r, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c == null) continue;
            var d = c.GetComponentInParent<Dusman>();
            if (d != null && !d.OlduMu && vurulan.Add(d))
            {
                if (a.gorusGerek && !havada && !Gorunur(merkez, d)) continue;
                Carp(d, merkez, a, ref s);
            }
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic && a.itme > 0f) rb.AddExplosionForce(a.itme, merkez, r * 1.3f, a.itmeYukari, ForceMode.Impulse);
        }
        s.vurulan = vurulan.Count;
        // 08.12: yarıçaptaki oyuncu kısa süre sersemler (zombideki koşulla aynı: yarıçap + duvar arkası değil)
        OyuncuSersem(merkez, r, a.gorusGerek && !havada);
        // 02.12 kış: yerdeki patlama çevreye kar savurur
        if (!havada) KarEfektleri.Patlama(merkez, r);
        // etiket ekranda çevrilir; olaya kimlik olarak Türkçesi gider (DalgaHedefleri karşılaştırıyor)
        GeriBildirimHUD.PatlamaOldurmesi(merkez, s.olen, Dil.T(a.ad));
        Oldurdu?.Invoke(merkez, s.olen, a.ad, havada);
        return s;
    }

    static void Carp(Dusman d, Vector3 merkez, Ayar a, ref Sonuc s)
    {
        float uzak = Vector3.Distance(merkez, d.GovdeSiniri.ClosestPoint(merkez));
        float u = Mathf.InverseLerp(a.olumYaricapi, a.yaricap, uzak);
        bool sagdi = !d.OlduMu;
        if (d.bombaHasari > 0f)
        {
            // boss / dev tek patlamada ölmez; sersemken (evre çentiği) fırsat: x1.5
            float h = d.bombaHasari * a.bossCarpani * Mathf.Lerp(1f, a.bossKenar, u);
            if (d.Sersem)
            {
                h *= SersemCarpani;
                s.sersemVurus = true;
                GeriBildirimHUD.DunyaYazisi(d.KafaUstu + Vector3.up * 0.5f, Dil.F("SERSEM VURUŞU  ×{0:0.0}", SersemCarpani), SersemRengi);
            }
            d.EnemyHeal(h);
            s.bossVurus++;
        }
        else if (u <= 0f)
        {
            // son mermi kamerasının koruduğu zombiyi patlama öldürmesin (ölümü mermi isabetine ertelenmiş)
            if (!(SonVurusKamerasi.Suruyor && d.zararGormezMi)) d.Death();
        }
        else d.EnemyHeal(Mathf.Lerp(a.hasarIc, a.hasarDis, u));

        if (sagdi && d.OlduMu)
        {
            s.olen++;
            Parcalanma.Patlama(d, merkez, a.yaricap);
        }
        else if (!d.OlduMu)
        {
            Vector3 yon = d.transform.position - merkez;
            if (d.Tepki != null) d.Tepki.Vur(yon, Mathf.Lerp(16f, 8f, u), Mathf.Lerp(0.35f, 0.1f, u), 10f, d.GovdeSiniri.center);
            d.Sendele(Mathf.Lerp(1f, 0.5f, u), 0.35f);
        }
        // ceset de yanar (alev görüntüsü)
        if (a.yanmaSure > 0f) Yanma.Tutustur(d, Mathf.Lerp(a.yanmaSure, a.yanmaSure * 0.6f, u), Yanma.Dps(d));
    }

    // duvar / araç arkasındaki zombiye geçmesin (tel çit Ignore Raycast, geçer)
    public static bool Gorunur(Vector3 merkez, Dusman d)
    {
        Vector3 bas = merkez + Vector3.up * 0.3f;
        Vector3 hedef = d.GovdeSiniri.center;
        Vector3 fark = hedef - bas;
        if (fark.sqrMagnitude < 0.01f) return true;
        foreach (var h in Physics.RaycastAll(bas, fark.normalized, fark.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.attachedRigidbody != null || h.collider is CharacterController || h.collider.GetComponentInParent<Dusman>() != null) continue;
            return false;
        }
        return true;
    }

    // 08.12 (kullanıcı: "karakter bombanın etki alanında kalırsa ufak sersemlemeler yaşasın"): şiddet 1 - uzaklık / yarıçap; hasar yok
    public static void OyuncuSersem(Vector3 merkez, float yaricap, bool gorusGerek)
    {
        var fpc = StarterAssets.FirstPersonController.Aktif;
        if (fpc == null || yaricap <= 0f) return;
        var cc = fpc.GetComponent<CharacterController>();
        Vector3 yakin = cc != null && cc.enabled ? cc.bounds.ClosestPoint(merkez) : fpc.transform.position;
        float uzak = Vector3.Distance(merkez, yakin);
        if (uzak >= yaricap) return;
        if (gorusGerek && !OyuncuGorunur(merkez, cc != null ? cc.bounds.center : fpc.transform.position + Vector3.up, fpc.transform)) return;
        SersemEtkisi.Uygula(1f - uzak / yaricap);
    }

    // oyuncu ile patlama arasında duvar / araç var mı (zombi için Gorunur ile aynı kural; oyuncunun kendi kapsülleri engel değil)
    static bool OyuncuGorunur(Vector3 merkez, Vector3 hedef, Transform oyuncu)
    {
        Vector3 bas = merkez + Vector3.up * 0.3f;
        Vector3 fark = hedef - bas;
        if (fark.sqrMagnitude < 0.01f) return true;
        foreach (var h in Physics.RaycastAll(bas, fark.normalized, fark.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.attachedRigidbody != null || h.collider is CharacterController || h.collider.GetComponentInParent<Dusman>() != null) continue;
            if (h.collider.gameObject.layer == 8 || h.collider.transform.IsChildOf(oyuncu)) continue;
            return false;
        }
        return true;
    }

    // yakındaki varil / tüp de alev alır (zincirleme); pay: yarıçapın karesinin bu kadarı içinde
    public static void VarilleriTutustur(Vector3 merkez, float yaricap, float pay, PatlayanVaril haric, float enAz, float enCok)
    {
        foreach (var v in PatlayanVaril.Hepsi.ToArray())
            if (v != null && v != haric && !v.Patladi && (v.Sinir().center - merkez).sqrMagnitude < yaricap * yaricap * pay)
                v.Tutustur(Random.Range(enAz, enCok));
    }

    // patlama noktasının altında bu kadar yükseklikte zemin yoksa havada sayılır (zombi / fizik cismi zemin değildir: sürünün tepesinde patlayan bomba havadadır)
    public static bool Havada(Vector3 nokta, float yukseklik)
    {
        foreach (var h in Physics.RaycastAll(nokta, Vector3.down, yukseklik, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.attachedRigidbody != null || h.collider is CharacterController || h.collider.GetComponentInParent<Dusman>() != null) continue;
            return false;
        }
        return true;
    }
}
