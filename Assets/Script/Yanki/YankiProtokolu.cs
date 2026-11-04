using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// YANKI PROTOKOLÜ: her dalgada oyuncu kaydediliyor, bir sonraki dalgada o kayıt hologram olarak geri gelip savaşıyor
public class YankiProtokolu : MonoBehaviour
{
    public class Kare { public float t; public Vector3 konum; public float yaw, pitch; public int silah; }
    // verilen: o atışın zombilere gerçekten verdiği hasar (ıskalanan atış 0: yankı da ıskalar)
    public class Atis { public float t; public Vector3 yon; public float hasar, menzil, verilen; public int sacma, silah, kare; }
    public class Bomba { public float t; public Vector3 konum, hiz; }

    public class Kayit
    {
        public int dalga;
        public bool kayip;
        public readonly List<Kare> kareler = new List<Kare>();
        public readonly List<Atis> atislar = new List<Atis>();
        public readonly List<Bomba> bombalar = new List<Bomba>();
        public readonly List<float> sarjorlar = new List<float>();
        public float Sure => kareler.Count > 0 ? kareler[kareler.Count - 1].t : 0f;
    }

    // static: kaybedip sahne yeniden yüklenince kayıtlar gitmesin
    static readonly Dictionary<int, Kayit> kayitlar = new Dictionary<int, Kayit>();
    static Kayit kayipKayit;
    static string kayitSahnesi;

    // yankı, isabet eden atışın hasarının bu kadarını vurur: ORTA %35, KOLAY %45, ZOR %29 (Zorluk.cs)
    public static float HasarCarpani => Zorluk.Simdiki.yanki;
    // yankı bombası bu güce göre ölçekleniyor
    public const float TemelHasar = 0.35f;
    // yankının dibinde savaşınca (rezonans) yankı bu kadar güçlü vuruyor
    public const float RezonansMesafesi = 7f, RezonansCarpani = 1.5f;
    const float KayitAraligi = 1f / 15f;

    GameManager gm;
    Kayit simdiki;
    float kayitBas, sonrakiKare;
    Transform oyuncu;
    Camera kam;
    readonly List<Yanki> yankilar = new List<Yanki>();

    RectTransform panel;
    Image kayitNokta;
    TextMeshProUGUI baslikYazi;
    readonly List<Satir> satirlar = new List<Satir>();
    class Satir { public RectTransform kok, dolgu; public TextMeshProUGUI ad, sure; public Image zemin, dolguResim; }

    // jeneratör zayıfladıkça yankılar da zayıflıyor
    public static float Guc()
    {
        var g = GameManager.Instance;
        return g != null ? Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(g.AttackHeal)) : 1f;
    }

    public static void Sifirla()
    {
        kayitlar.Clear();
        kayipKayit = null;
        kayitSahnesi = null;
    }

    void Awake()
    {
        gm = GetComponent<GameManager>();
        string sahne = SceneManager.GetActiveScene().name;
        // başka haritaya geçildiyse eski kayıtların yolları bu haritaya uymaz
        if (kayitSahnesi != sahne) { Sifirla(); kayitSahnesi = sahne; }
        SilahTemel.AtesEdildi += AtesKaydet;
        SilahTemel.Vuruldu += IsabetKaydet;
        SilahTemel.SarjorBasladi += SarjorKaydet;
        BombaAtici.Atildi += BombaKaydet;
    }

    void OnDestroy()
    {
        SilahTemel.AtesEdildi -= AtesKaydet;
        SilahTemel.Vuruldu -= IsabetKaydet;
        SilahTemel.SarjorBasladi -= SarjorKaydet;
        BombaAtici.Atildi -= BombaKaydet;
    }

    // GameManager her dalga başında çağırıyor, dönen sayı sahaya çıkan yankı
    public int DalgaBasladi(int dalga)
    {
        if (simdiki != null && simdiki.dalga != dalga && simdiki.kareler.Count > 15)
        {
            kayitlar[simdiki.dalga] = simdiki;
            if (kayipKayit != null && kayipKayit.dalga == simdiki.dalga) kayipKayit = null;
        }
        foreach (var y in yankilar) if (y != null) y.Son();
        yankilar.Clear();

        simdiki = new Kayit { dalga = dalga };
        kayitBas = Time.time;
        sonrakiKare = 0f;

        // tek yankı: bir önceki dalga; 1. dalga tekrar oynanıyorsa kaybedilen deneme
        Kayit secilen = kayitlar.TryGetValue(dalga - 1, out var k) ? k
            : kayipKayit != null && kayipKayit.dalga == dalga ? kayipKayit : null;
        if (secilen != null) yankilar.Add(Yanki.Olustur(secilen, gm));
        SonYankiKayip = secilen != null && secilen.kayip;
        return yankilar.Count;
    }

    // son dalga başında çıkan yankı kaybedilen denemenin mi (kırmızı)
    public bool SonYankiKayip { get; private set; }

    public void Kaybedildi()
    {
        if (simdiki != null && simdiki.kareler.Count > 15)
        {
            simdiki.kayip = true;
            kayipKayit = simdiki;
        }
        simdiki = null;
    }

    public void Bitti()
    {
        simdiki = null;
    }

    int SeciliSilah()
    {
        if (gm == null) return 0;
        for (int i = 0; i < gm.Weapons.Length; i++)
        {
            var s = gm.Weapons[i] != null ? gm.Weapons[i].GetComponent<SilahTemel>() : null;
            if (s != null && s.silahAktif) return i;
        }
        return 0;
    }

    void Update()
    {
        if (simdiki != null && !GameManager.isGamePaused)
        {
            if (oyuncu == null)
            {
                var fpc = FindObjectOfType<StarterAssets.FirstPersonController>();
                if (fpc != null) oyuncu = fpc.transform;
            }
            if (kam == null) kam = gm != null && gm.benimCam != null ? gm.benimCam : Camera.main;
            float t = Time.time - kayitBas;
            if (oyuncu != null && kam != null && t >= sonrakiKare)
            {
                sonrakiKare = t + KayitAraligi;
                Vector3 ileri = kam.transform.forward;
                simdiki.kareler.Add(new Kare
                {
                    t = t,
                    konum = oyuncu.position,
                    yaw = Mathf.Atan2(ileri.x, ileri.z) * Mathf.Rad2Deg,
                    pitch = Mathf.Asin(Mathf.Clamp(ileri.y, -1f, 1f)) * Mathf.Rad2Deg,
                    silah = SeciliSilah(),
                });
            }
        }
        PanelGuncelle();
    }

    void AtesKaydet(SilahTemel s)
    {
        if (simdiki == null || kam == null) return;
        int silah = -1;
        if (gm != null) for (int i = 0; i < gm.Weapons.Length; i++) if (gm.Weapons[i] == s.gameObject) silah = i;
        simdiki.atislar.Add(new Atis
        {
            t = Time.time - kayitBas,
            yon = kam.transform.forward,
            hasar = s.power,
            menzil = Mathf.Max(30f, s.menzil),
            sacma = s is Pompalı p ? p.pelletCount : 1,
            silah = silah,
            kare = Time.frameCount,
        });
    }

    // isabet aynı karede, tetikten hemen sonra geliyor (saçmalar ve delip geçen mermi toplanır)
    void IsabetKaydet(SilahTemel s, Dusman d, bool kafa, bool oldu, bool bagisik, float mesafe, float hasar)
    {
        if (simdiki == null || simdiki.atislar.Count == 0) return;
        Atis son = simdiki.atislar[simdiki.atislar.Count - 1];
        if (son.kare == Time.frameCount) son.verilen += hasar;
    }

    void SarjorKaydet(SilahTemel s)
    {
        if (simdiki != null) simdiki.sarjorlar.Add(Time.time - kayitBas);
    }

    void BombaKaydet(Vector3 konum, Vector3 hiz)
    {
        if (simdiki != null) simdiki.bombalar.Add(new Bomba { t = Time.time - kayitBas, konum = konum, hiz = hiz });
    }

    // sağ üstte yankı paneli: kayıt ışığı, rezonans, her yankının kalan süresi
    void PanelGuncelle()
    {
        if (panel == null && !PanelKur()) return;

        bool kayit = simdiki != null;
        bool rezonans = false;
        int sayi = 0;
        foreach (var y in yankilar)
        {
            if (y == null || !y.Aktif) continue;
            if (y.Rezonans) rezonans = true;
            sayi++;
        }
        panel.gameObject.SetActive(kayit || sayi > 0);

        string baslik = (rezonans ? "<color=#BFF6FF>REZONANS</color>   " : "") + (kayit ? "KAYIT" : "");
        if (baslikYazi.text != baslik) baslikYazi.text = baslik;
        kayitNokta.color = new Color(1f, 0.25f, 0.22f, kayit ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) : 0f);

        int n = 0;
        foreach (var y in yankilar)
        {
            if (y == null || !y.Aktif) continue;
            if (n >= satirlar.Count) satirlar.Add(SatirKur(n));
            var s = satirlar[n++];
            s.kok.gameObject.SetActive(true);
            Color c = y.Renk;
            string ad = y.Kayip ? "KAYIP" : "DALGA " + (y.Dalga + 1);
            if (s.ad.text != ad) s.ad.text = ad;
            s.ad.color = c;
            float kalan = y.KalanSure;
            string sure = Mathf.FloorToInt(kalan / 60f) + ":" + Mathf.FloorToInt(kalan % 60f).ToString("00");
            if (s.sure.text != sure) s.sure.text = sure;
            s.dolgu.sizeDelta = new Vector2(96f * y.KalanOran, s.dolgu.sizeDelta.y);
            s.dolguResim.color = y.Rezonans ? Color.Lerp(c, Color.white, 0.5f) : c;
        }
        for (int i = n; i < satirlar.Count; i++) satirlar[i].kok.gameObject.SetActive(false);
    }

    bool PanelKur()
    {
        if (gm == null || gm.EnemyCounter == null) return false;
        var canvas = gm.EnemyCounter.canvas.rootCanvas;
        panel = new GameObject("YankiPaneli", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.gameObject.layer = canvas.gameObject.layer;
        panel.SetParent(canvas.transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 1f);
        panel.anchoredPosition = new Vector2(-34f, -142f);
        panel.sizeDelta = new Vector2(300f, 26f);

        var gorsel = SavunmaGorselleri.Al();
        var nokta = Rt("Nokta", panel, new Vector2(1f, 1f), new Vector2(-6f, -13f), new Vector2(11f, 11f));
        kayitNokta = nokta.gameObject.AddComponent<Image>();
        kayitNokta.sprite = gorsel != null ? gorsel.rozet : null;
        kayitNokta.raycastTarget = false;
        baslikYazi = Yazi("Baslik", panel, new Vector2(1f, 1f), new Vector2(-20f, -13f), 16f, TextAlignmentOptions.MidlineRight);
        return true;
    }

    Satir SatirKur(int i)
    {
        var s = new Satir();
        float y = -40f - i * 22f;
        s.kok = Rt("Yanki" + i, panel, new Vector2(1f, 1f), new Vector2(0f, y), new Vector2(300f, 20f));
        s.kok.pivot = new Vector2(1f, 0.5f);
        s.ad = Yazi("Ad", s.kok, new Vector2(1f, 0.5f), new Vector2(-150f, 0f), 13f, TextAlignmentOptions.MidlineRight);
        var zemin = Rt("Zemin", s.kok, new Vector2(1f, 0.5f), new Vector2(-46f, 0f), new Vector2(96f, 5f));
        zemin.pivot = new Vector2(1f, 0.5f);
        s.zemin = zemin.gameObject.AddComponent<Image>();
        s.zemin.color = new Color(1f, 1f, 1f, 0.12f);
        s.zemin.raycastTarget = false;
        s.dolgu = Rt("Dolgu", zemin, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(96f, 5f));
        s.dolgu.pivot = new Vector2(0f, 0.5f);
        s.dolguResim = s.dolgu.gameObject.AddComponent<Image>();
        s.dolguResim.raycastTarget = false;
        s.sure = Yazi("Sure", s.kok, new Vector2(1f, 0.5f), new Vector2(-2f, 0f), 13f, TextAlignmentOptions.MidlineRight);
        return s;
    }

    static RectTransform Rt(string ad, Transform ust, Vector2 capa, Vector2 konum, Vector2 boyut)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        return rt;
    }

    TextMeshProUGUI Yazi(string ad, Transform ust, Vector2 capa, Vector2 konum, float boyut, TextAlignmentOptions hiza)
    {
        var rt = Rt(ad, ust, capa, konum, new Vector2(220f, 22f));
        rt.pivot = new Vector2(1f, 0.5f);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = gm.EnemyCounter.font;
        t.fontSize = boyut;
        t.characterSpacing = 4f;
        t.alignment = hiza;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 200);
        return t;
    }
}
