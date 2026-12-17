using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// silah şeridi (ekranın alt ortası): silah değiştirirken 1-5 yuvalarında hangi silahın olduğunu gösterir. Hedef yuva amber yanıp
// yukarı kalkar, her yuvada tuş, siluet, ad, şarjör / yedek (baltada can çubuğu), kırık balta çizili; 2.6 sn sonra söner.
// Tuş / tekerlek ile (GameManager.WeaponsChanged -> Goster) ve hedef değişince kendisi açılır; duraklatma / giriş / boss / zaferde gizli.
// GameManager.Start kurar; sahne değişmedi, hepsi kodla
public class SilahSeridi : MonoBehaviour
{
    public static SilahSeridi Aktif { get; private set; }

    const float GorunmeSuresi = 2.6f, SonmeSuresi = 0.35f, GelisSuresi = 0.14f;
    const float YuvaEn = 168f, YuvaBoy = 58f, Ara = 10f, Pah = 10;

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color Soluk = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Kritik = new Color(1f, 0.35f, 0.30f);
    static readonly Color Zemin = new Color(0.04f, 0.06f, 0.08f, 0.86f);

    class Yuva
    {
        public SilahTemel silah;
        public Balta balta;
        public RectTransform kok, govde;
        public Image levha, kenar, sekme, simge, tusZemin, canZemin, canDolgu;
        public TextMeshProUGUI tus, ad, mermi;
        public float vurgu;
        public string sonMetin;
        public bool sonKirik;
        // son yazının girdileri (şarjör / balta canı, yedek, dil)
        public int mA, mB;
        public Dil.Kod mDil;
    }

    GameManager gm;
    TMP_FontAsset font;
    RectTransform kok;
    CanvasGroup grup;
    readonly List<Yuva> yuvalar = new List<Yuva>();
    float alfa, gosterBitis = -1f;
    int sonHedef = -1;

    public static void Kur(GameManager gm)
    {
        if (Aktif != null || gm == null || gm.Weapons == null || gm.Weapons.Length == 0) return;
        var go = new GameObject("SilahSeridi");
        var s = go.AddComponent<SilahSeridi>();
        s.gm = gm;
        try { s.Yap(); }
        catch (System.Exception e) { Debug.LogWarning("SilahSeridi kurulamadi: " + e.Message); }
    }

    // tuşa basıldı / tekerlek çevrildi: aynı silah seçilse de şerit görünsün
    public static void Goster()
    {
        if (Aktif != null) Aktif.gosterBitis = Time.unscaledTime + GorunmeSuresi;
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; }

    void Yap()
    {
        var canvas = gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas : FindObjectOfType<Canvas>().rootCanvas;
        font = gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        int n = gm.Weapons.Length;
        kok = Yeni("SilahSeridi", canvas.transform);
        kok.anchorMin = kok.anchorMax = new Vector2(0.5f, 0f);
        kok.pivot = new Vector2(0.5f, 0f);
        kok.anchoredPosition = new Vector2(0f, 22f);
        kok.sizeDelta = new Vector2(n * YuvaEn + (n - 1) * Ara, YuvaBoy + 12f);
        grup = kok.gameObject.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;

        for (int i = 0; i < n; i++)
        {
            var w = gm.Weapons[i];
            var s = w != null ? w.GetComponent<SilahTemel>() : null;
            var y = new Yuva { silah = s, balta = s as Balta };
            y.kok = Yeni("Yuva" + i, kok);
            y.kok.anchorMin = y.kok.anchorMax = new Vector2(0f, 0f);
            y.kok.pivot = new Vector2(0f, 0f);
            y.kok.anchoredPosition = new Vector2(i * (YuvaEn + Ara), 0f);
            y.kok.sizeDelta = new Vector2(YuvaEn, YuvaBoy);
            // gövde: kalkıp büyüyen kısım (pivot alt orta)
            y.govde = Yeni("Govde", y.kok);
            y.govde.anchorMin = y.govde.anchorMax = new Vector2(0.5f, 0f);
            y.govde.pivot = new Vector2(0.5f, 0f);
            y.govde.sizeDelta = new Vector2(YuvaEn, YuvaBoy);
            y.levha = Resim("Levha", y.govde, MenuDugmesi.Pahli((int)Pah, 0f, 0f), Zemin, true);
            Ger(y.levha.rectTransform);
            y.kenar = Resim("Kenar", y.govde, MenuDugmesi.Pahli((int)Pah, 1.5f, 0f), new Color(Soluk.r, Soluk.g, Soluk.b, 0.35f), true);
            Ger(y.kenar.rectTransform);
            // alt şerit: seçilide amber
            y.sekme = Resim("Sekme", y.govde, null, new Color(Soluk.r, Soluk.g, Soluk.b, 0.25f), false);
            var sr = y.sekme.rectTransform;
            sr.anchorMin = new Vector2(0f, 0f); sr.anchorMax = new Vector2(1f, 0f); sr.pivot = new Vector2(0.5f, 0f);
            sr.offsetMin = new Vector2(Pah + 2f, 0f); sr.offsetMax = new Vector2(-2f, 3f);
            // tuş rozeti sol üst
            y.tusZemin = Resim("Tus", y.govde, null, new Color(0.12f, 0.15f, 0.19f, 1f), false);
            var tr = y.tusZemin.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 1f); tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(10f, -7f); tr.sizeDelta = new Vector2(20f, 20f);
            y.tus = Yazi("Harf", tr, (i + 1).ToString(), 13f, Amber, TextAlignmentOptions.Center);
            y.tus.fontStyle = FontStyles.Bold;
            Ger(y.tus.rectTransform);
            // siluet
            y.simge = Resim("Siluet", y.govde, SiluetSprite(s), new Color(Metin.r, Metin.g, Metin.b, 0.8f), false);
            var ir = y.simge.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 1f); ir.pivot = new Vector2(0f, 1f);
            ir.anchoredPosition = new Vector2(36f, -4f); ir.sizeDelta = new Vector2(62f, 26f);
            // ad (alt sol)
            y.ad = Yazi("Ad", y.govde, Dil.T(GorunenAd(s)), 12f, Soluk, TextAlignmentOptions.MidlineLeft);
            var ar = y.ad.rectTransform;
            ar.anchorMin = ar.anchorMax = new Vector2(0f, 0f); ar.pivot = new Vector2(0f, 0f);
            ar.anchoredPosition = new Vector2(12f, 7f); ar.sizeDelta = new Vector2(100f, 16f);
            y.ad.characterSpacing = 3f;
            // şarjör / yedek (sağ)
            y.mermi = Yazi("Mermi", y.govde, "", 17f, Metin, TextAlignmentOptions.MidlineRight);
            var mr = y.mermi.rectTransform;
            mr.anchorMin = mr.anchorMax = new Vector2(1f, 0.5f); mr.pivot = new Vector2(1f, 0.5f);
            mr.anchoredPosition = new Vector2(-12f, 2f); mr.sizeDelta = new Vector2(92f, 26f);
            y.mermi.fontStyle = FontStyles.Bold;
            if (y.balta != null)
            {
                // baltada mermi yerine can çubuğu
                y.canZemin = Resim("CanZemin", y.govde, null, new Color(1f, 1f, 1f, 0.12f), false);
                var cz = y.canZemin.rectTransform;
                cz.anchorMin = cz.anchorMax = new Vector2(1f, 0.5f); cz.pivot = new Vector2(1f, 0.5f);
                cz.anchoredPosition = new Vector2(-12f, -5f); cz.sizeDelta = new Vector2(56f, 5f);
                y.canDolgu = Resim("CanDolgu", cz, null, Amber, false);
                var cd = y.canDolgu.rectTransform;
                cd.anchorMin = Vector2.zero; cd.anchorMax = new Vector2(0f, 1f); cd.pivot = new Vector2(0f, 0.5f);
                cd.anchoredPosition = Vector2.zero; cd.sizeDelta = new Vector2(56f, 0f);
                mr.anchoredPosition = new Vector2(-12f, 8f);
                y.mermi.fontSize = 13f;
            }
            yuvalar.Add(y);
        }
        sonHedef = Hedef();
        Uygula(0f);
    }

    // giriş sinematiğinin teçhizat şeridi de aynı silüetleri kullanır
    public static Sprite SiluetAl(SilahTemel s) => SiluetSprite(s);

    static string GorunenAd(SilahTemel s)
    {
        if (s == null) return "BOŞ";
        if (s is Balta) return "BALTA";
        if (s is Pompalı) return "POMPALI";
        if (s is Magnum) return "MAGNUM";
        if (s is Sniper) return "SNIPER";
        if (s is Ak47) return "KELEŞ";
        return (s.SilahAdı ?? "").ToUpperInvariant();
    }

    int Hedef()
    {
        if (SilahDegistirme.Instance != null && SilahDegistirme.Suruyor) return SilahDegistirme.Instance.Hedef;
        for (int i = 0; i < yuvalar.Count; i++) if (yuvalar[i].silah != null && yuvalar[i].silah.silahAktif) return i;
        return 0;
    }

    void LateUpdate()
    {
        if (kok == null) return;
        float t = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        int hedef = Hedef();
        if (hedef != sonHedef) { sonHedef = hedef; gosterBitis = t + GorunmeSuresi; }
        bool gizle = GameManager.isGamePaused || GirisSahnesi.Oynuyor || BossGirisi.Oynuyor || ZaferSahnesi.Aktif
                     || (gm.GameOverPanel != null && gm.GameOverPanel.activeSelf) || (gm.WinPanel != null && gm.WinPanel.activeSelf);
        float hedefAlfa = !gizle && t < gosterBitis ? 1f : 0f;
        alfa = Mathf.MoveTowards(alfa, hedefAlfa, dt / (hedefAlfa > alfa ? GelisSuresi : SonmeSuresi));
        Uygula(dt);
    }

    void Uygula(float dt)
    {
        grup.alpha = alfa;
        kok.anchoredPosition = new Vector2(0f, 22f - 12f * (1f - alfa));
        // dar ekranda (4:3, 5:4) yan panellere (mermi 390, kaynaklar 266 + pay) değmesin: yeterince yer yoksa küçülür
        if (kok.parent is RectTransform ust)
        {
            float uygun = ust.rect.width - 2f * 460f;
            float o = Mathf.Clamp(uygun / Mathf.Max(1f, kok.sizeDelta.x), 0.6f, 1f);
            if (!Mathf.Approximately(kok.localScale.x, o)) kok.localScale = new Vector3(o, o, 1f);
        }
        if (alfa <= 0f && dt > 0f) return;
        for (int i = 0; i < yuvalar.Count; i++)
        {
            var y = yuvalar[i];
            bool secili = i == sonHedef;
            y.vurgu = Mathf.MoveTowards(y.vurgu, secili ? 1f : 0f, dt > 0f ? dt / 0.12f : 1f);
            float e = y.vurgu * y.vurgu * (3f - 2f * y.vurgu);
            bool kirik = y.balta != null && y.balta.Kirik;
            y.govde.localScale = Vector3.one * (1f + 0.08f * e);
            y.govde.anchoredPosition = new Vector2(0f, 8f * e);
            y.levha.color = Color.Lerp(Zemin, new Color(0.10f, 0.11f, 0.12f, 0.94f), e);
            y.kenar.color = Color.Lerp(new Color(Soluk.r, Soluk.g, Soluk.b, 0.35f), Amber, e);
            y.sekme.color = Color.Lerp(new Color(Soluk.r, Soluk.g, Soluk.b, 0.25f), Amber, e);
            y.tusZemin.color = Color.Lerp(new Color(0.12f, 0.15f, 0.19f, 1f), Amber, e);
            y.tus.color = Color.Lerp(Amber, new Color(0.06f, 0.08f, 0.1f), e);
            y.ad.color = Color.Lerp(Soluk, Metin, e);
            Color siluet = kirik ? new Color(Kritik.r, Kritik.g, Kritik.b, 0.55f) : Color.Lerp(new Color(Metin.r, Metin.g, Metin.b, 0.75f), Amber, e);
            y.simge.color = siluet;
            // yazılar: şarjör / yedek; baltada can
            // 17.12: yazı yalnız sayı / can / dil değişince kurulur (şerit açıkken her karede 5 yuva yeniden kuruluyordu)
            int a = int.MinValue, b = 0;
            if (y.silah != null && y.balta != null)
            {
                a = kirik ? -1 : y.balta.CanYuzdesi;
                float o = y.balta.CanOrani;
                y.canDolgu.rectTransform.sizeDelta = new Vector2(56f * o, 0f);
                y.canDolgu.color = kirik ? Kritik : o > 0.5f ? Amber : Color.Lerp(Kritik, Amber, Mathf.InverseLerp(0.15f, 0.5f, o));
            }
            else if (y.silah != null) { a = y.silah.SarjordakiMermi; b = y.silah.YedekMermi; }
            if (y.sonMetin == null || a != y.mA || b != y.mB || Dil.Aktif != y.mDil)
            {
                string m;
                if (y.silah == null) m = "";
                else if (y.balta != null) m = kirik ? "<color=#FF5A4D>" + Dil.T("KIRIK") + "</color>" : Dil.F("%{0}", a);
                else m = a + b <= 0 ? "<color=#FF5A4D>" + Dil.T("BOŞ") + "</color>" : a + "<size=70%><color=#8E9BA9> / " + b + "</color></size>";
                y.mA = a; y.mB = b; y.mDil = Dil.Aktif;
                if (m != y.sonMetin) { y.sonMetin = m; y.mermi.text = m; }
            }
            if (kirik != y.sonKirik)
            {
                y.sonKirik = kirik;
                y.ad.text = kirik ? "<s>" + Dil.T("BALTA") + "</s>" : Dil.T(GorunenAd(y.silah));
            }
            if (kirik) y.ad.color = Kritik;
        }
    }

    // ---------------------------------------------------------------- yardımcılar
    static RectTransform Yeni(string ad, Transform ust)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image Resim(string ad, Transform ust, Sprite s, Color c, bool dilimli)
    {
        var im = Yeni(ad, ust).gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (dilimli) im.type = Image.Type.Sliced;
        return im;
    }

    TextMeshProUGUI Yazi(string ad, Transform ust, string metin, float boy, Color c, TextAlignmentOptions hiza)
    {
        var y = Yeni(ad, ust).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = hiza;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        return y;
    }

    // ---------------------------------------------------------------- siluetler (96x40, namlu sağa; döndürülmüş kutu + daire birleşimi)
    static readonly Dictionary<string, Sprite> siluetler = new Dictionary<string, Sprite>();

    static float Kutu(Vector2 p, float cx, float cy, float yx, float yy, float aci)
    {
        float r = -aci * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        float dx = p.x - cx, dy = p.y - cy;
        float qx = Mathf.Abs(c * dx - s * dy) - yx, qy = Mathf.Abs(s * dx + c * dy) - yy;
        return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f);
    }

    static float Daire(Vector2 p, float cx, float cy, float r) => Vector2.Distance(p, new Vector2(cx, cy)) - r;

    // dışbükey çokgen (saat yönünün tersi), içi eksi
    static float Cokgen(Vector2 p, Vector2[] k)
    {
        float m = float.MinValue;
        for (int i = 0; i < k.Length; i++)
        {
            Vector2 a = k[i], d = k[(i + 1) % k.Length] - a;
            Vector2 n = new Vector2(d.y, -d.x).normalized;
            m = Mathf.Max(m, Vector2.Dot(p - a, n));
        }
        return m;
    }

    static Sprite SiluetSprite(SilahTemel s)
    {
        string ad = s is Balta ? "balta" : s is Pompalı ? "pompali" : s is Magnum ? "magnum" : s is Sniper ? "sniper" : "keles";
        if (siluetler.TryGetValue(ad, out var sp)) return sp;
        const int W = 96, H = 40;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Siluet_" + ad };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = 0f;
                // 2x2 örnekleme: ince parçalar yumuşak dursun
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        a += Mathf.Clamp01(0.5f - Siluet(ad, new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f))) * 0.25f;
                px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        sp = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        siluetler[ad] = sp;
        return sp;
    }

    static Vector2 Yerel(Vector2 merkez, Vector2 u, Vector2 v, float a, float b) => merkez + u * a + v * b;

    // imzalı uzaklık (içi eksi); birleşim = min
    static float Siluet(string ad, Vector2 p)
    {
        float d = float.MaxValue;
        switch (ad)
        {
            case "keles":
                d = Mathf.Min(d, Kutu(p, 50f, 21f, 20f, 4.5f, 0f));      // gövde
                d = Mathf.Min(d, Kutu(p, 82f, 23f, 12f, 1.6f, 0f));      // namlu
                d = Mathf.Min(d, Kutu(p, 75f, 26.5f, 8f, 1.3f, 0f));     // gaz tüpü
                d = Mathf.Min(d, Kutu(p, 18f, 19.5f, 12f, 3.5f, -6f));   // dipçik
                d = Mathf.Min(d, Kutu(p, 47f, 11f, 3.5f, 7f, 18f));      // şarjör (eğik)
                d = Mathf.Min(d, Kutu(p, 33f, 12.5f, 2.8f, 5f, -12f));   // kabza
                d = Mathf.Min(d, Kutu(p, 90f, 26f, 1f, 2.5f, 0f));       // arpacık
                break;
            case "pompali":
                d = Mathf.Min(d, Kutu(p, 66f, 25f, 26f, 2.2f, 0f));      // namlu
                d = Mathf.Min(d, Kutu(p, 62f, 21f, 22f, 1.5f, 0f));      // tüp
                d = Mathf.Min(d, Kutu(p, 38f, 22f, 10f, 5f, 0f));        // gövde
                d = Mathf.Min(d, Kutu(p, 56f, 19.5f, 7f, 3f, 0f));       // pompa
                d = Mathf.Min(d, Kutu(p, 16f, 20f, 13f, 4.5f, -5f));     // dipçik
                d = Mathf.Min(d, Kutu(p, 34f, 13f, 2.5f, 4.5f, -14f));   // kabza
                break;
            case "magnum":
                d = Mathf.Min(d, Kutu(p, 68f, 26f, 16f, 2.6f, 0f));      // namlu
                d = Mathf.Min(d, Kutu(p, 46f, 25f, 11f, 4f, 0f));        // çerçeve
                d = Mathf.Min(d, Daire(p, 46f, 24f, 6.5f));              // tambur
                d = Mathf.Min(d, Kutu(p, 32f, 14f, 3.5f, 7.5f, -22f));   // kabza
                d = Mathf.Min(d, Mathf.Max(Daire(p, 41f, 16.5f, 4.4f), -Daire(p, 41f, 16.5f, 2.8f))); // tetik korkuluğu
                d = Mathf.Min(d, Kutu(p, 33f, 30f, 2f, 2.5f, -20f));     // horoz
                break;
            case "sniper":
                d = Mathf.Min(d, Kutu(p, 78f, 23f, 18f, 1.6f, 0f));      // namlu
                d = Mathf.Min(d, Kutu(p, 46f, 22f, 16f, 4f, 0f));        // gövde
                d = Mathf.Min(d, Kutu(p, 48f, 30.5f, 10f, 2.6f, 0f));    // dürbün
                d = Mathf.Min(d, Kutu(p, 38f, 30.5f, 1.6f, 3.4f, 0f));   // dürbün uçları
                d = Mathf.Min(d, Kutu(p, 58f, 30.5f, 1.6f, 3.4f, 0f));
                d = Mathf.Min(d, Kutu(p, 48f, 26.5f, 6f, 1.6f, 0f));     // dürbün ayağı
                d = Mathf.Min(d, Kutu(p, 18f, 20.5f, 14f, 5f, -4f));     // dipçik
                d = Mathf.Min(d, Kutu(p, 50f, 15f, 4f, 3.5f, 0f));       // şarjör
                break;
            case "balta":
            {
                // sap sol alttan sağ üste; başın altından sağa doğru genişleyen ağız (yere bakan keskin kenar)
                const float aci = 24f;
                Vector2 u = new Vector2(Mathf.Cos(aci * Mathf.Deg2Rad), Mathf.Sin(aci * Mathf.Deg2Rad)), v = new Vector2(-u.y, u.x);
                Vector2 uc = new Vector2(62f, 31f);
                d = Mathf.Min(d, Kutu(p, uc.x - 24f * u.x, uc.y - 24f * u.y, 26f, 2.4f, aci));   // sap
                d = Mathf.Min(d, Kutu(p, uc.x + 1f * u.x, uc.y + 1f * u.y, 5f, 4.5f, aci));      // göz (başın sapa oturduğu yer)
                // ağız: gözde dar, uçta geniş (sap ekseninde u, dik eksende v; v eksi = aşağı sağ)
                var agiz = new[] { Yerel(uc, u, v, -3f, -2f), Yerel(uc, u, v, -9f, -17f), Yerel(uc, u, v, 15f, -17f), Yerel(uc, u, v, 5f, -2f) };
                d = Mathf.Min(d, Cokgen(p, agiz));
                break;
            }
        }
        return d;
    }
}
