using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// YANKI PROTOKOLÜ: her dalgada oyuncu kaydediliyor, sonraki dalgalarda o kayıt hologram olarak geri gelip savaşıyor
public class YankiProtokolu : MonoBehaviour
{
    public class Kare { public float t; public Vector3 konum; public float yaw, pitch; }
    public class Atis { public float t; public Vector3 yon; public float hasar, menzil; public int sacma, silah; }

    public class Kayit
    {
        public int dalga;
        public bool kayip;
        public readonly List<Kare> kareler = new List<Kare>();
        public readonly List<Atis> atislar = new List<Atis>();
        public float Sure => kareler.Count > 0 ? kareler[kareler.Count - 1].t : 0f;
    }

    // static: kaybedip sahne yeniden yüklenince kayıtlar gitmesin
    static readonly Dictionary<int, Kayit> kayitlar = new Dictionary<int, Kayit>();
    static Kayit kayipKayit;
    static string kayitSahnesi;

    // yankı atışı oyuncununkinin %35'i (botla denendi: %45'te yankılar oyuncudan fazla öldürüyordu)
    public const float HasarCarpani = 0.35f;
    const float KayitAraligi = 1f / 15f;
    const int EnFazlaYanki = 4;

    GameManager gm;
    Kayit simdiki;
    float kayitBas, sonrakiKare;
    Transform oyuncu;
    Camera kam;
    readonly List<Yanki> yankilar = new List<Yanki>();
    RectTransform durumKok;
    Image durumNokta;
    TextMeshProUGUI durumYazi;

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
    }

    void OnDestroy()
    {
        SilahTemel.AtesEdildi -= AtesKaydet;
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

        // en yakın dalgalar önce, en fazla 4; kaybedilen deneme de yanında
        var liste = new List<Kayit>();
        if (kayipKayit != null && kayipKayit.dalga == dalga) liste.Add(kayipKayit);
        for (int d = dalga - 1; d >= 0 && liste.Count < EnFazlaYanki; d--)
            if (kayitlar.TryGetValue(d, out var k)) liste.Add(k);
        foreach (var k in liste) yankilar.Add(Yanki.Olustur(k, gm));
        return yankilar.Count;
    }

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
                });
            }
        }
        DurumGuncelle();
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
        });
    }

    // sağ üstte küçük durum: kayıt yanıp sönüyor, sahadaki yankı sayısı
    void DurumGuncelle()
    {
        if (durumKok == null)
        {
            if (gm == null || gm.EnemyCounter == null) return;
            var canvas = gm.EnemyCounter.canvas.rootCanvas;
            durumKok = new GameObject("YankiDurumu", typeof(RectTransform)).GetComponent<RectTransform>();
            durumKok.gameObject.layer = canvas.gameObject.layer;
            durumKok.SetParent(canvas.transform, false);
            durumKok.anchorMin = durumKok.anchorMax = durumKok.pivot = new Vector2(1f, 1f);
            durumKok.anchoredPosition = new Vector2(-34f, -142f);
            durumKok.sizeDelta = new Vector2(320f, 26f);

            var gorsel = SavunmaGorselleri.Al();
            var nokta = new GameObject("Nokta", typeof(RectTransform)).GetComponent<RectTransform>();
            nokta.SetParent(durumKok, false);
            nokta.anchorMin = nokta.anchorMax = new Vector2(1f, 0.5f);
            nokta.sizeDelta = new Vector2(11f, 11f);
            nokta.anchoredPosition = new Vector2(-6f, 0f);
            durumNokta = nokta.gameObject.AddComponent<Image>();
            durumNokta.sprite = gorsel != null ? gorsel.rozet : null;
            durumNokta.raycastTarget = false;

            var yazi = new GameObject("Yazi", typeof(RectTransform)).GetComponent<RectTransform>();
            yazi.SetParent(durumKok, false);
            yazi.anchorMin = Vector2.zero;
            yazi.anchorMax = Vector2.one;
            yazi.offsetMin = Vector2.zero;
            yazi.offsetMax = new Vector2(-20f, 0f);
            durumYazi = yazi.gameObject.AddComponent<TextMeshProUGUI>();
            durumYazi.font = gm.EnemyCounter.font;
            durumYazi.fontSize = 16f;
            durumYazi.characterSpacing = 4f;
            durumYazi.alignment = TextAlignmentOptions.MidlineRight;
            durumYazi.raycastTarget = false;
            durumYazi.enableWordWrapping = false;
            durumYazi.outlineWidth = 0.2f;
            durumYazi.outlineColor = new Color32(0, 0, 0, 200);
        }

        int sayi = 0;
        foreach (var y in yankilar) if (y != null && y.Aktif) sayi++;
        bool kayit = simdiki != null;
        durumKok.gameObject.SetActive(kayit || sayi > 0);
        string metin = (sayi > 0 ? "<color=#6FE3FF>YANKI x" + sayi + "</color>   " : "") + (kayit ? "KAYIT" : "");
        if (durumYazi.text != metin) durumYazi.text = metin;
        float yanip = kayit ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) : 0f;
        durumNokta.color = new Color(1f, 0.25f, 0.22f, yanip);
    }
}
