using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// oyun içi HUD'un yeni yüzü (13.11 gece): sahnedeki panellere dokunmadan çalışma anında yeniden biçimlendirir — daha büyük sayılar,
// amber aksan çizgileri, savunma panelinde jeneratör başına mini çubuk (hasar hangi jeneratördeyse görünsün), dalga ilerleme şeridi,
// mermi panelinde silah adı + şarjör pimleri, kaynak satırlarında etiket + tuş rozeti (kit artık E ile jeneratörde onarım).
// GameManager.Start kurar; kaldırmak için Kur çağrısını sil (sahne eski haliyle kalır)
public class HudGorunum : MonoBehaviour
{
    public static HudGorunum Aktif { get; private set; }
    // ElektrikSebekesi "ŞEBEKE x/N" yazısını buraya koyar (savunma panelinde, jeneratör satırlarının altı)
    public static Vector2 SebekeYeri = new Vector2(82f, -104f);
    public static float SebekeGenisligi = 500f;
    public static bool Kuruldu => Aktif != null;

    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Metin = new Color(0.918f, 0.941f, 0.961f), Soluk = new Color(0.557f, 0.608f, 0.663f);
    // 23.11: "iyi" rengi neon yeşilden soluk adaçayı yeşiline (gece atmosferine uysun; SavunmaIsaretleri / SavunmaBariRenk ile aynı)
    static readonly Color Iyi = new Color(0.60f, 0.78f, 0.58f), Orta = new Color(1f, 0.69f, 0.13f), Kritik = new Color(1f, 0.35f, 0.30f);
    static readonly Color Zemin = new Color(0.04f, 0.06f, 0.08f, 0.82f);
    // kaynak satırı simgeleri tek renk (eskiden kırmızı anahtar, yeşil bomba)
    static readonly Color Simge = new Color(0.80f, 0.84f, 0.88f);

    GameManager gm;
    TMP_FontAsset font;
    Sprite duz, cerceve, rozet, rozetCerceve;

    // jeneratör satırları
    class JenSatiri { public SavunmaNoktasi nokta; public RectTransform kok; public Image rozet, dolgu, uyari; public TextMeshProUGUI harf, yuzde; public float pop; public int sonYuzde = 100; }
    readonly List<JenSatiri> jenler = new List<JenSatiri>();
    RectTransform jenKok;
    bool jenKuruldu;

    // dalga şeridi
    Image dalgaDolgu;
    // kalan düşman yazısı sayı değişince kurulur (her kare ToString çöp üretiyordu)
    int sonDusman;
    string sonDusmanYazi;

    // mermi paneli
    TextMeshProUGUI silahAdi, kalan;
    RectTransform pimKok;
    readonly List<Image> pimler = new List<Image>();
    SilahTemel sonSilah;
    int sonKalan = -1, sonSarjor = -1;

    // kaynak satırları
    TextMeshProUGUI kitSayi;
    int sonKit = -1;
    float kitPop;

    public static void Kur(GameManager gm)
    {
        if (Aktif != null || gm == null) return;
        var go = new GameObject("HudGorunum");
        var h = go.AddComponent<HudGorunum>();
        h.gm = gm;
        try { h.Yap(); }
        catch (System.Exception e) { Debug.LogWarning("HudGorunum kurulamadi: " + e.Message); }
    }

    void Awake() { Aktif = this; }
    void OnDestroy() { if (Aktif == this) Aktif = null; }

    void Yap()
    {
        var canvas = gm.EnemyCounter != null ? gm.EnemyCounter.canvas.rootCanvas : FindObjectOfType<Canvas>().rootCanvas;
        font = gm.EnemyCounter != null ? gm.EnemyCounter.font : TMP_Settings.defaultFontAsset;
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel != null) { rozet = gorsel.rozet; rozetCerceve = gorsel.rozetCerceve; }
        Transform kok = canvas.transform;

        SavunmaPaneli(kok.Find("AttackBar") as RectTransform);
        DalgaPaneli(kok.Find("EnemyCountSp") as RectTransform);
        MermiPaneli(kok.Find("Panel") as RectTransform, kok.Find("Ammo") as RectTransform);
        KaynakSatirlari(kok.Find("Hud") as RectTransform);
        KosuCubugu(kok as RectTransform);
    }

    // ---------------------------------------------------------------- koşu nefesi (19.11; 21.11 yeniden: kullanıcı "ekranın çok ortasında, daha uygun yere,
    // daha güzel ve dikkat çekici olsun"): sol alttaki kaynak sütununun üstünde kart (NEFES etiketi, koşu simgesi, kalın çubuk + parlak uç, yüzde).
    // Dolu ve koşulmuyorsa görünmez; koşarken amber, azalınca turuncu / kızıl, tükenince kızıl nabız + YORGUN + kenar parlaması + kısa sarsıntı
    RectTransform kosuKok, kosuGovde;
    Image kosuZemin, kosuDolgu, kosuUc, kosuEsik, kosuKenar;
    TextMeshProUGUI kosuYazi, kosuYuzde, kosuSimge;
    CanvasGroup kosuGrup;
    float kosuAlfa, kosuPop, kosuSarsinti;
    bool kosuYorgunOnceki;
    const float KosuEn = 206f, KosuBoy = 12f, KosuSol = -84f, KosuCubukY = -9f;

    void KosuCubugu(RectTransform kok)
    {
        if (kok == null) return;
        // kaynak sütununun (Hud: bomba / kit / fener satırları + ikmal yazısı) üstüne; o panel yoksa sol alta
        RectTransform hud = Rt(kok, "Hud");
        kosuKok = hud != null
            ? Yerlestir(Yeni("KosuNefesi", hud), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 270f), new Vector2(266f, 50f))
            : Yerlestir(Yeni("KosuNefesi", kok), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 310f), new Vector2(266f, 50f));
        kosuGrup = kosuKok.gameObject.AddComponent<CanvasGroup>();
        kosuGrup.alpha = 0f;
        kosuGrup.blocksRaycasts = false;
        Sprite panelSprite = null;
        var ornekSatir = hud != null ? Rt(hud, "Bomb_Panel") : null;
        if (ornekSatir != null && ornekSatir.TryGetComponent(out Image ornekIm)) panelSprite = ornekIm.sprite;
        // sarsıntı ve büyüme için iç gövde
        kosuGovde = Yerlestir(Yeni("Govde", kosuKok), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(266f, 50f));
        kosuZemin = Resim("Zemin", kosuGovde, panelSprite, Zemin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(266f, 50f));
        kosuKenar = Resim("Kenar", kosuGovde, cerceve, new Color(Kritik.r, Kritik.g, Kritik.b, 0f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(266f, 50f));
        Resim("Aksan", kosuGovde, null, Amber, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(7f, 0f), new Vector2(3f, 34f));
        kosuSimge = Yazi("Simge", kosuGovde, "»", 30f, Amber, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-108f, 1f), new Vector2(34f, 40f));
        kosuSimge.fontStyle = FontStyles.Bold;
        kosuYazi = Yazi("Etiket", kosuGovde, Dil.T("NEFES"), 12f, Amber, TextAlignmentOptions.MidlineLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(KosuSol, 12f), new Vector2(140f, 16f), 4f);
        kosuYazi.fontStyle = FontStyles.Bold;
        kosuYuzde = Yazi("Yuzde", kosuGovde, "100", 15f, Metin, TextAlignmentOptions.MidlineRight, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(KosuSol + KosuEn, 12f), new Vector2(70f, 18f), 1f);
        kosuYuzde.fontStyle = FontStyles.Bold;
        Resim("CubukZemin", kosuGovde, duz, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(KosuSol, KosuCubukY), new Vector2(KosuEn, KosuBoy));
        kosuDolgu = Resim("Dolgu", kosuGovde, duz, Amber, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(KosuSol, KosuCubukY), new Vector2(KosuEn, KosuBoy));
        kosuUc = Resim("Uc", kosuGovde, null, new Color(1f, 1f, 1f, 0.9f), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(KosuSol + KosuEn, KosuCubukY), new Vector2(3f, KosuBoy));
        // yorgunken koşunun geri geldiği eşik çizgisi
        kosuEsik = Resim("Esik", kosuGovde, null, new Color(1f, 1f, 1f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(KosuSol + KosuEn * 0.35f, KosuCubukY), new Vector2(2f, KosuBoy + 6f));
        kosuEsik.enabled = false;
    }

    // test: çubuk görünür mü, doluluk
    public bool KosuCubuguGorunur => kosuGrup != null && kosuGrup.alpha > 0.5f;
    public float KosuCubuguDoluluk => kosuDolgu != null ? kosuDolgu.rectTransform.sizeDelta.x / KosuEn : 1f;

    void KosuGuncelle()
    {
        if (kosuKok == null) return;
        var fpc = StarterAssets.FirstPersonController.Aktif;
        float oran = fpc != null ? fpc.Dayaniklilik : 1f;
        bool yorgun = fpc != null && fpc.Yorgun;
        bool gizle = GameManager.isGamePaused || BossGirisi.Oynuyor || SonVurusKamerasi.Suruyor || ZaferSahnesi.Aktif || GirisSahnesi.Oynuyor;
        bool goster = !gizle && fpc != null && (oran < 0.995f || fpc.Kosuyor);
        // duraklatmada deltaTime 0 (unscaled ile söner), batch'te unscaled güvenilmez (deltaTime ile)
        float dt = Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime);
        kosuAlfa = Mathf.MoveTowards(kosuAlfa, goster ? 1f : 0f, dt * (goster ? 6f : 2f));
        kosuGrup.alpha = kosuAlfa;
        if (yorgun && !kosuYorgunOnceki) { kosuPop = 1f; kosuSarsinti = 1f; }
        kosuYorgunOnceki = yorgun;
        kosuPop = Mathf.MoveTowards(kosuPop, 0f, dt * 3f);
        kosuSarsinti = Mathf.MoveTowards(kosuSarsinti, 0f, dt * 1.6f);
        if (kosuAlfa <= 0f) return;
        kosuGovde.localScale = Vector3.one * (1f + 0.12f * kosuPop);
        kosuGovde.anchoredPosition = kosuSarsinti > 0f
            ? new Vector2(Mathf.Sin(Time.unscaledTime * 61f) * 4f * kosuSarsinti, Mathf.Cos(Time.unscaledTime * 47f) * 2f * kosuSarsinti) : Vector2.zero;
        float dolu = KosuEn * Mathf.Clamp01(oran);
        kosuDolgu.rectTransform.sizeDelta = new Vector2(dolu, KosuBoy);
        kosuUc.rectTransform.anchoredPosition = new Vector2(KosuSol + dolu, KosuCubukY);
        kosuUc.enabled = dolu > 4f;
        // 12.12 yorgun kartı duyulan nefesle atar (göğüs dolunca parlar); nefes yoksa eski sayaç
        float nabiz = OyuncuNefesi.Etkin != null ? OyuncuNefesi.Gogus : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
        Color renk = yorgun ? Color.Lerp(Kritik, Color.white, 0.4f * nabiz) : oran < 0.3f ? Color.Lerp(Orta, Kritik, (0.3f - oran) / 0.3f) : Amber;
        kosuDolgu.color = renk;
        kosuSimge.color = renk;
        string etiket = Dil.T(yorgun ? "YORGUN" : fpc.Kosuyor ? "KOŞU" : "NEFES");
        if (kosuYazi.text != etiket) kosuYazi.text = etiket;
        kosuYazi.color = yorgun ? new Color(Kritik.r, Kritik.g, Kritik.b, 0.6f + 0.4f * nabiz) : Amber;
        string yuzde = Mathf.RoundToInt(oran * 100f).ToString();
        if (kosuYuzde.text != yuzde) kosuYuzde.text = yuzde;
        kosuYuzde.color = yorgun ? Kritik : Metin;
        if (kosuEsik.enabled != yorgun) kosuEsik.enabled = yorgun;
        kosuKenar.color = new Color(Kritik.r, Kritik.g, Kritik.b, yorgun ? 0.35f + 0.45f * nabiz : 0f);
    }

    // ---------------------------------------------------------------- ortak
    static void Aksan(RectTransform panel, float kalinlik = 3f)
    {
        var rt = Yeni("Aksan", panel);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(14f, -kalinlik); rt.offsetMax = new Vector2(-14f, 0f);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = Amber;
        im.raycastTarget = false;
    }

    static RectTransform Yeni(string ad, Transform ust)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static RectTransform Yerlestir(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 konum, Vector2 boy)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boy;
        return rt;
    }

    Image Resim(string ad, Transform ust, Sprite s, Color c, Vector2 anchor, Vector2 pivot, Vector2 konum, Vector2 boy)
    {
        var rt = Yerlestir(Yeni(ad, ust), anchor, pivot, konum, boy);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = c;
        im.raycastTarget = false;
        if (s != null && s.border.sqrMagnitude > 0f) im.type = Image.Type.Sliced;
        return im;
    }

    TextMeshProUGUI Yazi(string ad, Transform ust, string metin, float boy, Color c, TextAlignmentOptions hiza, Vector2 anchor, Vector2 pivot, Vector2 konum, Vector2 alan, float aralik = 0f)
    {
        var rt = Yerlestir(Yeni(ad, ust), anchor, pivot, konum, alan);
        var y = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) y.font = font;
        y.text = metin;
        y.fontSize = boy;
        y.color = c;
        y.alignment = hiza;
        y.characterSpacing = aralik;
        y.enableWordWrapping = false;
        y.raycastTarget = false;
        return y;
    }

    static void Boyut(TextMeshProUGUI t, float boy, bool kalin = false)
    {
        if (t == null) return;
        t.enableAutoSizing = false;
        t.fontSize = boy;
        if (kalin) t.fontStyle |= FontStyles.Bold;
        t.enableWordWrapping = false;
    }

    static TextMeshProUGUI Tmp(Transform ust, string ad) { var t = ust != null ? ust.Find(ad) : null; return t != null ? t.GetComponent<TextMeshProUGUI>() : null; }
    static RectTransform Rt(Transform ust, string ad) { var t = ust != null ? ust.Find(ad) : null; return t as RectTransform; }

    // ---------------------------------------------------------------- savunma paneli (sol üst)
    void SavunmaPaneli(RectTransform panel)
    {
        if (panel == null) return;
        panel.sizeDelta = new Vector2(600f, 126f);
        var im = panel.GetComponent<Image>();
        if (im != null) im.color = Zemin;
        var cr = Rt(panel, "Cerceve");
        if (cr != null && cr.TryGetComponent(out Image crIm)) cerceve = crIm.sprite;
        Aksan(panel);

        var ikon = Rt(panel, "Image");
        if (ikon != null) { ikon.anchoredPosition = new Vector2(16f, -14f); ikon.sizeDelta = new Vector2(52f, 52f); }
        var etiket = Tmp(panel, "Etiket");
        if (etiket != null)
        {
            Boyut(etiket, 21f);
            etiket.rectTransform.anchoredPosition = new Vector2(82f, -11f);
            etiket.rectTransform.sizeDelta = new Vector2(400f, 26f);
            etiket.color = Amber;
            etiket.characterSpacing = 6f;
        }
        var yuzde = Tmp(panel, "Yuzde");
        if (yuzde != null)
        {
            Boyut(yuzde, 40f, true);
            yuzde.rectTransform.anchoredPosition = new Vector2(440f, -4f);
            yuzde.rectTransform.sizeDelta = new Vector2(146f, 46f);
            yuzde.alignment = TextAlignmentOptions.TopRight;
            yuzde.color = Metin;
        }
        var arka = Rt(panel, "BackGround");
        if (arka != null) { arka.anchoredPosition = new Vector2(82f, -48f); arka.sizeDelta = new Vector2(504f, 24f); if (arka.TryGetComponent(out Image ai)) duz = ai.sprite; }
        var on = Rt(panel, "Front");
        if (on != null) { on.anchoredPosition = new Vector2(85f, -51f); on.sizeDelta = new Vector2(498f, 18f); if (duz == null && on.TryGetComponent(out Image oi)) duz = oi.sprite; }
        // çubuğun rengi sahnede kayıtlı (neon yeşil): paletle aynı olsun
        if (on != null && on.TryGetComponent(out SavunmaBariRenk sbr)) { sbr.iyi = Iyi; sbr.orta = Orta; sbr.kritik = Kritik; }
        // %10 çentikleri çubuğun üstünde
        if (arka != null)
        {
            for (int k = 1; k < 10; k++)
            {
                var c = Resim("Centik" + k, arka, null, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(3f + 498f * k / 10f, 0f), new Vector2(2f, 14f));
                c.transform.SetAsLastSibling();
            }
        }
        jenKok = Yerlestir(Yeni("Jeneratorler", panel), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -80f), new Vector2(504f, 20f));
    }

    // jeneratör satırları: SavunmaNoktasi'ler Start'ta harflenir, ilk karede kurulur
    void JenKur()
    {
        if (jenKuruldu || jenKok == null) return;
        var liste = new List<SavunmaNoktasi>();
        foreach (var s in SavunmaNoktasi.Hepsi) if (s != null) liste.Add(s);
        if (liste.Count == 0) return;
        jenKuruldu = true;
        SavunmaNoktasi.GorevleriDagit();
        liste.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        int n = liste.Count;
        float gen = n == 1 ? 504f : Mathf.Min(252f, 504f / n);
        for (int i = 0; i < n; i++)
        {
            var j = new JenSatiri { nokta = liste[i] };
            j.kok = Yerlestir(Yeni("Jen_" + i, jenKok), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * gen, 0f), new Vector2(gen - 8f, 20f));
            j.rozet = Resim("Rozet", j.kok, rozet, new Color(0.08f, 0.1f, 0.12f, 0.95f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
            Resim("RozetCerceve", j.kok, rozetCerceve, Amber, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
            string h = string.IsNullOrEmpty(liste[i].harf) ? ((char)('A' + i)).ToString() : liste[i].harf;
            j.harf = Yazi("Harf", j.kok, h, 14f, Metin, TextAlignmentOptions.Center, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 24f));
            j.harf.fontStyle = FontStyles.Bold;
            // yan yana satırlarda uyarı üçgeni satırın içinde kalsın (sonraki satırın rozetinin altına giriyordu)
            float barGen = gen - 8f - 32f - 52f - (n > 1 ? 18f : 0f);
            var zemin = Resim("Zemin", j.kok, duz, new Color(1f, 1f, 1f, 0.12f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(barGen, 10f));
            j.dolgu = Resim("Dolgu", zemin.transform, duz, Iyi, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(barGen, 10f));
            j.dolgu.type = Image.Type.Filled;
            j.dolgu.fillMethod = Image.FillMethod.Horizontal;
            // hangi hat: A ışık, B ikmal (çubuğun içinde küçük yazı)
            var rol = Yazi("Rol", zemin.transform, liste[i].GorevKisa, 9f, new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(barGen - 8f, 12f), 3f);
            rol.fontStyle = FontStyles.Bold;
            rol.outlineWidth = 0.25f;
            rol.outlineColor = new Color32(0, 0, 0, 220);
            // pivot sağda: değer değişince yazı zıplarken sağa, uyarı üçgeninin üstüne büyüyordu; şimdi yerinde büyür
            j.yuzde = Yazi("Yuzde", j.kok, Dil.F("%{0}", 100), 14f, Metin, TextAlignmentOptions.MidlineRight, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(32f + barGen + 52f, 0f), new Vector2(48f, 20f));
            // saldırı altında: kızıl uyarı üçgeni (ok ucu sprite'ı)
            var g = SavunmaGorselleri.Al();
            j.uyari = Resim("Uyari", j.kok, g != null ? g.uc : null, Kritik, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f + barGen + 54f, 0f), new Vector2(14f, 14f));
            j.uyari.enabled = false;
            jenler.Add(j);
        }
    }

    void JenGuncelle()
    {
        if (!jenKuruldu) { JenKur(); return; }
        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
        foreach (var j in jenler)
        {
            if (j.nokta == null) continue;
            float can = j.nokta.KendiCan;
            Color c = can >= 0.5f ? Color.Lerp(Orta, Iyi, Mathf.InverseLerp(0.5f, 1f, can)) : can >= 0.25f ? Color.Lerp(Kritik, Orta, Mathf.InverseLerp(0.25f, 0.5f, can)) : Kritik;
            j.dolgu.fillAmount = Mathf.Max(0.01f, can);
            j.dolgu.color = c;
            int y = Mathf.CeilToInt(can * 100f);
            // yazı yalnız değer değişince kurulur (her kare yeni string çöp üretiyordu)
            if (y != j.sonYuzde) { j.sonYuzde = y; j.yuzde.text = Dil.F("%{0}", y); j.pop = 1f; }
            j.pop = Mathf.MoveTowards(j.pop, 0f, Time.unscaledDeltaTime * 3f);
            j.yuzde.color = Color.Lerp(Metin, c, 0.6f);
            j.yuzde.rectTransform.localScale = Vector3.one * (1f + 0.25f * j.pop);
            bool saldiri = j.nokta.SaldiranSayisi > 0 || Time.time - j.nokta.SonVurus < 1.5f;
            j.uyari.enabled = saldiri;
            if (saldiri) j.uyari.color = Color.Lerp(Kritik, Color.white, 0.4f * nabiz);
            j.harf.color = saldiri ? Color.Lerp(Kritik, Color.white, 0.5f) : (can < 0.25f ? Kritik : Metin);
            j.rozet.color = saldiri ? new Color(0.35f, 0.04f, 0.03f, 0.95f) : new Color(0.08f, 0.1f, 0.12f, 0.95f);
        }
    }

    // ---------------------------------------------------------------- dalga / kalan düşman (sağ üst)
    void DalgaPaneli(RectTransform panel)
    {
        if (panel == null) return;
        panel.sizeDelta = new Vector2(370f, 106f);
        var im = panel.GetComponent<Image>();
        if (im != null) im.color = Zemin;
        Aksan(panel);
        var sayac = Tmp(panel, "EnemyCounter");
        var dalga = Tmp(panel, "Stage");
        var ed = Tmp(panel, "EtiketDalga");
        var eds = Tmp(panel, "EtiketDusman");
        foreach (var t in new[] { sayac, dalga })
        {
            if (t == null) continue;
            Boyut(t, 54f, true);
            t.rectTransform.sizeDelta = new Vector2(170f, 56f);
            t.rectTransform.anchoredPosition = new Vector2(t.rectTransform.anchoredPosition.x < 0f ? -90f : 90f, -8f);
            t.color = Metin;
        }
        foreach (var t in new[] { ed, eds })
        {
            if (t == null) continue;
            Boyut(t, 15f);
            t.rectTransform.sizeDelta = new Vector2(170f, 22f);
            t.rectTransform.anchoredPosition = new Vector2(t.rectTransform.anchoredPosition.x < 0f ? -90f : 90f, 30f);
            t.color = Amber;
            t.characterSpacing = 5f;
        }
        var ayirac = Rt(panel, "Ayirac");
        if (ayirac != null) ayirac.sizeDelta = new Vector2(2f, 62f);
        // alttaki şerit: dalgada kalan düşman payı
        var zemin = Resim("DalgaSeridi", panel, duz, new Color(1f, 1f, 1f, 0.12f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(330f, 5f));
        dalgaDolgu = Resim("Dolgu", zemin.transform, duz, Amber, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(330f, 5f));
        dalgaDolgu.type = Image.Type.Filled;
        dalgaDolgu.fillMethod = Image.FillMethod.Horizontal;
    }

    void DalgaGuncelle()
    {
        if (dalgaDolgu == null) return;
        float o = Mathf.Clamp01(gm.KalanOran);
        dalgaDolgu.fillAmount = o;
        dalgaDolgu.color = Color.Lerp(Iyi, Amber, Mathf.Clamp01(o * 1.5f));
        // haberleşme (B ikmal hattı) kesikse düşman sayısı okunmaz
        if (gm.EnemyCounter != null)
        {
            bool var = SavunmaNoktasi.HaberlesmeVar;
            int kd = gm.KalanDusman;
            if (kd != sonDusman || sonDusmanYazi == null) { sonDusman = kd; sonDusmanYazi = kd.ToString(); }
            string m = var ? sonDusmanYazi : (Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.3f ? "?" : "--");
            if (gm.EnemyCounter.text != m) gm.EnemyCounter.text = m;
            gm.EnemyCounter.color = var ? Metin : Kritik;
        }
    }

    // ---------------------------------------------------------------- mermi paneli (sağ alt)
    void MermiPaneli(RectTransform panel, RectTransform ammoIkon)
    {
        if (panel == null) return;
        panel.sizeDelta = new Vector2(390f, 124f);
        var im = panel.GetComponent<Image>();
        if (im != null) im.color = Zemin;
        Aksan(panel);
        kalan = Tmp(panel, "Kalan_Mermi");
        var slash = Tmp(panel, "Slash");
        var toplam = Tmp(panel, "Toplam_Mermi");
        if (kalan != null)
        {
            Boyut(kalan, 74f, true);
            kalan.rectTransform.sizeDelta = new Vector2(190f, 84f);
            kalan.rectTransform.anchoredPosition = new Vector2(-142f, 4f);
            kalan.alignment = TextAlignmentOptions.MidlineRight;
            kalan.color = Metin;
        }
        if (slash != null) { Boyut(slash, 34f); slash.rectTransform.anchoredPosition = new Vector2(-126f, -6f); slash.color = Soluk; }
        if (toplam != null) { Boyut(toplam, 32f); toplam.rectTransform.sizeDelta = new Vector2(104f, 50f); toplam.rectTransform.anchoredPosition = new Vector2(-112f, -6f); toplam.color = Soluk; }
        silahAdi = Yazi("SilahAdi", panel, "", 15f, Amber, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(200f, 22f), 6f);
        // şarjör pimleri: panelin altında bir sıra
        pimKok = Yerlestir(Yeni("Pimler", panel), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 12f), new Vector2(354f, 12f));
        if (ammoIkon != null)
        {
            ammoIkon.anchoredPosition = new Vector2(-398f, 94f);
            ammoIkon.sizeDelta = new Vector2(30f, 60f);
        }
    }

    static string SilahGorunenAd(SilahTemel s)
    {
        if (s == null) return "";
        if (s is Balta) return "BALTA";
        if (s is Pompalı) return "POMPALI";
        if (s is Magnum) return "MAGNUM";
        if (s is Sniper) return "SNIPER";
        if (s is Ak47) return "KELEŞ";
        return (s.SilahAdı ?? "").ToUpperInvariant();
    }

    SilahTemel SeciliSilah()
    {
        if (gm.Weapons == null) return null;
        foreach (var w in gm.Weapons)
        {
            if (w == null) continue;
            var s = w.GetComponent<SilahTemel>();
            if (s != null && s.silahAktif) return s;
        }
        return null;
    }

    void MermiGuncelle()
    {
        if (pimKok == null) return;
        var s = SeciliSilah();
        if (s != sonSilah)
        {
            sonSilah = s;
            if (silahAdi != null) silahAdi.text = Dil.T(SilahGorunenAd(s));
            sonSarjor = -1;
        }
        bool balta = s is Balta;
        if (pimKok.gameObject.activeSelf == balta) pimKok.gameObject.SetActive(!balta);
        if (silahAdi != null && silahAdi.gameObject.activeSelf == balta) silahAdi.gameObject.SetActive(!balta);
        if (s == null || balta) return;
        int kap = s.SarjorKapasitesi, k = s.SarjordakiMermi;
        if (kap != sonSarjor)
        {
            sonSarjor = kap;
            int n = Mathf.Clamp(kap, 0, 40);
            for (int i = pimler.Count; i < n; i++)
                pimler.Add(Resim("Pim" + i, pimKok, duz, Amber, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 12f)));
            float adim = n > 0 ? Mathf.Min(14f, 354f / n) : 0f;
            for (int i = 0; i < pimler.Count; i++)
            {
                bool var = i < n;
                if (pimler[i].gameObject.activeSelf != var) pimler[i].gameObject.SetActive(var);
                if (var) { pimler[i].rectTransform.anchoredPosition = new Vector2(i * adim, 0f); pimler[i].rectTransform.sizeDelta = new Vector2(Mathf.Min(6f, adim - 2f), 12f); }
            }
            sonKalan = -1;
        }
        if (k != sonKalan)
        {
            sonKalan = k;
            for (int i = 0; i < pimler.Count && i < Mathf.Clamp(kap, 0, 40); i++)
                pimler[i].color = i < k ? Amber : new Color(1f, 1f, 1f, 0.14f);
        }
        if (kalan != null)
        {
            // şarjörün son dörtte biri: sayı kızıl nabız atar
            bool az = kap > 0 && k <= Mathf.Max(1, kap / 4);
            float nabiz = az ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
            kalan.color = az ? Color.Lerp(Kritik, Color.white, 0.35f * nabiz) : (k == 0 ? Kritik : Metin);
        }
    }

    // ---------------------------------------------------------------- kaynak satırları (sol alt): onarım kiti, bomba; fener ElFeneri kopyalar. Tuş rozetleri Tuslar'dan (TusRozeti, ayarda değişince güncellenir)
    void KaynakSatirlari(RectTransform hud)
    {
        if (hud == null) return;
        hud.sizeDelta = new Vector2(266f, 136f);
        var kit = Rt(hud, "Health_Panel");
        var bomba = Rt(hud, "Bomb_Panel");
        if (kit != null) { kit.anchoredPosition = new Vector2(0f, 76f); Satir(kit, Dil.T("ONARIM KİTİ"), Tuslar.Eylem.Etkilesim, AnahtarSprite()); kitSayi = Tmp(kit, "Health_Counter"); }
        if (bomba != null) { bomba.anchoredPosition = new Vector2(0f, 0f); Satir(bomba, Dil.T("BOMBA"), Tuslar.Eylem.Bomba, null); }
        // ikmal satırı: sonraki kutulara kalan süre (fener satırının üstü); arkasında okunurluk zemini (yazıdan önce, altta kalsın)
        ikmalZemin = Resim("IkmalZemin", hud, null, new Color(0.04f, 0.06f, 0.08f, 0.72f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 230f), new Vector2(10f, 28f));
        ikmalYazi = Yazi("Ikmal", hud, "", 16f, Metin, TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(6f, 232f), new Vector2(560f, 24f), 2f);
        ikmalYazi.outlineWidth = 0.2f;
        ikmalYazi.outlineColor = new Color32(0, 0, 0, 200);
    }

    TextMeshProUGUI ikmalYazi;
    Image ikmalZemin;

    static string Sn(float s) { int k = Mathf.CeilToInt(Mathf.Max(0f, s)); return (k / 60) + ":" + (k % 60).ToString("00"); }

    // ikmal yazısına giren değerlerin son hali: saniyeler, hat, hız yüzdesi aynıysa metin yeniden kurulmaz (her kare liste + string çöpü çıkıyordu)
    int sonIkmalA = int.MinValue, sonIkmalK, sonIkmalB, sonIkmalHiz;
    bool sonIkmalHat;

    void IkmalGuncelle()
    {
        if (ikmalYazi == null) return;
        bool hat = SavunmaNoktasi.HaberlesmeVar;
        float a = gm.AmmoBox != null ? gm.AmmoBox.KalanSure : -1f;
        float k = gm.HealthBox != null ? gm.HealthBox.KalanSure : -1f;
        float b = gm.GranateBoxSpawner != null ? gm.GranateBoxSpawner.KalanSure : -1f;
        float hiz = SavunmaNoktasi.IkmalHizi;
        int ia = a >= 0f ? Mathf.CeilToInt(a) : -1, ik = k >= 0f ? Mathf.CeilToInt(k) : -1, ib = b >= 0f ? Mathf.CeilToInt(b) : -1;
        int ih = hiz < 0.99f ? Mathf.RoundToInt(hiz * 100f) : -1;
        if (hat != sonIkmalHat || ia != sonIkmalA || ik != sonIkmalK || ib != sonIkmalB || ih != sonIkmalHiz)
        {
            sonIkmalHat = hat; sonIkmalA = ia; sonIkmalK = ik; sonIkmalB = ib; sonIkmalHiz = ih;
            string m;
            if (!hat) m = "<color=#FF5A4D>" + Dil.T("İKMAL HATTI KESİK  ·  sinyal yok") + "</color>";
            else
            {
                var p = new List<string>();
                if (a >= 0f) p.Add(Dil.F("MERMİ {0}", Sn(a)));
                if (k >= 0f) p.Add(Dil.F("KİT {0}", Sn(k)));
                if (b >= 0f) p.Add(Dil.F("BOMBA {0}", Sn(b)));
                if (p.Count == 0) m = "";
                else m = "<color=#FFAF1F>" + Dil.T("İKMAL") + "</color>  " + string.Join("  ·  ", p) + (hiz < 0.99f ? "  <color=#FF5A4D>(" + Dil.F("yavaş %{0}", ih) + ")</color>" : "");
            }
            if (ikmalYazi.text != m)
            {
                ikmalYazi.text = m;
                // parlak duvarın (Şehir'deki beton) önünde okunmuyordu: yazının arkasında yarı saydam koyu zemin (TMP <mark> yazıyı üstten örtüyor)
                if (ikmalZemin != null && m.Length > 0) ikmalZemin.rectTransform.sizeDelta = new Vector2(ikmalYazi.GetPreferredValues(m).x + 18f, 28f);
            }
        }
        bool goster = !string.IsNullOrEmpty(ikmalYazi.text) && !GameManager.isGamePaused;
        if (ikmalYazi.enabled != goster) ikmalYazi.enabled = goster;
        if (ikmalZemin != null && ikmalZemin.enabled != goster) ikmalZemin.enabled = goster;
    }

    void Satir(RectTransform satir, string etiket, Tuslar.Eylem tus, Sprite ikonSprite)
    {
        satir.sizeDelta = new Vector2(266f, 62f);
        var im = satir.GetComponent<Image>();
        if (im != null) im.color = Zemin;
        var ikon = Rt(satir, "Image");
        if (ikon != null)
        {
            ikon.anchoredPosition = new Vector2(30f, 0f);
            ikon.sizeDelta = new Vector2(34f, 34f);
            if (ikon.TryGetComponent(out Image ii))
            {
                if (ikonSprite != null) { ii.sprite = ikonSprite; ii.preserveAspect = true; }
                ii.color = Simge;
            }
        }
        TextMeshProUGUI sayi = null;
        foreach (var t in satir.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t.name.EndsWith("_Counter")) sayi = t;
        if (sayi != null)
        {
            Boyut(sayi, 34f, true);
            sayi.rectTransform.anchoredPosition = new Vector2(58f, 7f);
            sayi.rectTransform.sizeDelta = new Vector2(100f, 40f);
            sayi.alignment = TextAlignmentOptions.MidlineLeft;
            sayi.color = Metin;
        }
        // etiket tuş rozetinden ÖNCE dursun (ElFeneri kopyada en son küçük yazıyı tuş sanıyor)
        var e = Yazi("Etiket", satir, etiket, 12f, Soluk, TextAlignmentOptions.MidlineLeft, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(58f, -16f), new Vector2(150f, 18f), 4f);
        var tusRt = Rt(satir, "Tus");
        if (tusRt != null)
        {
            e.transform.SetSiblingIndex(tusRt.GetSiblingIndex());
            tusRt.anchoredPosition = new Vector2(-14f, 0f);
            tusRt.sizeDelta = new Vector2(40f, 40f);
            if (tusRt.TryGetComponent(out Image ti)) ti.color = new Color(0.1f, 0.12f, 0.15f, 0.95f);
            Resim("TusCerceve", tusRt, cerceve, Amber, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            var harf = Tmp(tusRt, "Harf");
            if (harf != null) { Boyut(harf, 20f, true); TusRozeti.Bagla(harf, tus); harf.color = Amber; harf.transform.SetAsLastSibling(); }
            RozetKaydet(satir);
        }
    }

    // tuş rozeti: uzun atama (FARE 4, SOL CTRL, PAGEDOWN) 40'lık rozetten taşıyordu: rozet sola doğru genişler, yazı gerekirse küçülüp
    // iki satıra iner; satırdaki sayı / fener durumu yazısı da rozete kadar uzanır
    readonly List<RectTransform> rozetSatirlari = new List<RectTransform>();
    readonly List<string> rozetMetinleri = new List<string>();

    void RozetKaydet(RectTransform satir)
    {
        var tusRt = Rt(satir, "Tus");
        var harf = Tmp(tusRt, "Harf");
        if (harf == null || rozetSatirlari.Contains(satir)) return;
        var hr = harf.rectTransform;
        hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one;
        hr.offsetMin = new Vector2(4f, 2f); hr.offsetMax = new Vector2(-4f, -2f);
        harf.alignment = TextAlignmentOptions.Center;
        harf.enableWordWrapping = true;
        harf.lineSpacing = -20f;
        harf.fontSizeMax = 20f; harf.fontSizeMin = 10f; harf.enableAutoSizing = true;
        rozetSatirlari.Add(satir);
        rozetMetinleri.Add(null);
    }

    void RozetGuncelle()
    {
        for (int i = 0; i < rozetSatirlari.Count; i++)
        {
            var satir = rozetSatirlari[i];
            var tusRt = satir != null ? Rt(satir, "Tus") : null;
            var harf = Tmp(tusRt, "Harf");
            if (harf == null || harf.text == rozetMetinleri[i]) continue;
            rozetMetinleri[i] = harf.text;
            float w = Mathf.Clamp(harf.GetPreferredValues(harf.text, 999f, 40f).x + 12f, 40f, 76f);
            float d = w - tusRt.sizeDelta.x;
            if (Mathf.Abs(d) > 0.5f)
            {
                // sağ kenar yerinde kalır
                tusRt.anchoredPosition -= new Vector2(d * (1f - tusRt.pivot.x), 0f);
                tusRt.sizeDelta = new Vector2(w, tusRt.sizeDelta.y);
                var cer = Rt(tusRt, "TusCerceve");
                if (cer != null) cer.sizeDelta = new Vector2(w, cer.sizeDelta.y);
            }
            float rozetSol = SatirdaX(satir, tusRt, 0f);
            foreach (var t in satir.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (!t.name.EndsWith("_Counter")) continue;
                var r = t.rectTransform;
                float yeni = Mathf.Max(40f, rozetSol - 8f - SatirdaX(satir, r, 0f));
                float fark = yeni - r.sizeDelta.x;
                // sol kenar yerinde kalır
                r.anchoredPosition += new Vector2(fark * r.pivot.x, 0f);
                r.sizeDelta = new Vector2(yeni, r.sizeDelta.y);
            }
        }
    }

    // çocuğun sol (0) / sağ (1) kenarı, satırın sol kenarından uzaklık
    static float SatirdaX(RectTransform satir, RectTransform c, float u)
    {
        var rc = c.rect;
        Vector3 p = satir.InverseTransformPoint(c.TransformPoint(new Vector3(Mathf.Lerp(rc.xMin, rc.xMax, u), 0f, 0f)));
        return p.x - satir.rect.xMin;
    }

    void KaynakGuncelle()
    {
        if (kitSayi == null) return;
        int k = gm.OnarimKiti;
        if (k != sonKit) { if (sonKit >= 0) kitPop = 1f; sonKit = k; }
        kitPop = Mathf.MoveTowards(kitPop, 0f, Time.unscaledDeltaTime * 3f);
        kitSayi.rectTransform.localScale = Vector3.one * (1f + 0.3f * kitPop);
        kitSayi.color = k == 0 ? Kritik : Metin;
    }

    // ElFeneri'nin kopyaladığı satır: etiketi "EL FENERİ"
    bool fenerDuzeltildi;
    void FenerSatiri()
    {
        if (fenerDuzeltildi || gm.HealthCounter == null) return;
        var hud = gm.HealthCounter.transform.parent != null ? gm.HealthCounter.transform.parent.parent : null;
        var f = hud != null ? hud.Find("Fener_Panel") : null;
        if (f == null) return;
        fenerDuzeltildi = true;
        var e = Tmp(f, "Etiket");
        if (e != null) e.text = Dil.T("EL FENERİ");
        var ikon = Rt(f, "Image");
        if (ikon != null) ikon.sizeDelta = new Vector2(34f, 34f);
        // durum yazısı (EN "CHARGING 99%") tuş rozetine taşıyordu: rozete kadar uzanır (RozetGuncelle), yine sığmazsa küçülür
        foreach (var t in f.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t.name.EndsWith("_Counter")) YaziSigdir.Sigdir(t, 0.7f);
        RozetKaydet(f as RectTransform);
    }

    // onarım kiti simgesi: açık ağızlı anahtar (kodla)
    static Sprite anahtarSprite;
    public static Sprite AnahtarSprite()
    {
        if (anahtarSprite != null) return anahtarSprite;
        const int n = 48;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                // 45 derece: sap sol alttan sağ üste
                float a = (u + v) * 0.7071f, b = (v - u) * 0.7071f;
                float alfa = 0f;
                if (a > -0.78f && a < 0.3f && Mathf.Abs(b) < 0.13f) alfa = 1f;                           // sap
                float ka = a - 0.52f, kb = b;
                float r = Mathf.Sqrt(ka * ka + kb * kb);
                if (r < 0.36f) alfa = 1f;                                                                  // kafa
                if (r < 0.36f && Mathf.Abs(kb) < 0.12f && ka > 0.05f) alfa = 0f;                           // ağız
                float ha = a + 0.62f;
                if (Mathf.Sqrt(ha * ha + b * b) < 0.24f) alfa = 1f;                                        // kapalı halka
                if (Mathf.Sqrt(ha * ha + b * b) < 0.1f) alfa = 0f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        anahtarSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        anahtarSprite.name = "AnahtarSimgesi";
        return anahtarSprite;
    }

    void LateUpdate()
    {
        if (gm == null) return;
        JenGuncelle();
        DalgaGuncelle();
        MermiGuncelle();
        KaynakGuncelle();
        IkmalGuncelle();
        FenerSatiri();
        RozetGuncelle();
        KosuGuncelle();
    }
}
