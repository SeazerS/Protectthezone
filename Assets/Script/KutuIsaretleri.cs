using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// mermi, kit ve bomba kutularını ekranda gösteriyor, kutu ekran dışındaysa kenarda ok çıkıyor
public class KutuIsaretleri : MonoBehaviour
{
    enum Tur { Mermi, Kit, Bomba }

    class Isaret
    {
        public Tur tur;
        public GameObject hedef;
        public MermiKutusu mermi;
        public Vector2 konum;
        public bool yanKenar, ustKenar;
        public RectTransform kok, govde, ok, dalga;
        public Image rozet, cerceve, ikon, okResim, dalgaResim;
        public TextMeshProUGUI yazi;
        public float dogus, genislik;
        // son yazı ve girdileri
        public string metin;
        public int mMetre;
        public bool mAdli;
        public Dil.Kod mDil;
    }

    static readonly string[] Ad = { "MERMİ", "ONARIM KİTİ", "BOMBA" };
    // yeni kutu: bu kadar saniye işaret nabız atar, adı yazar
    const float YeniSure = 4.5f;

    // 23.11: açık mavi / neon yeşil / turuncu yerine paletten: mermi sıcak kemik, kit adaçayı, bomba amber
    static readonly Color[] Renk = { new Color(0.86f, 0.82f, 0.72f), new Color(0.60f, 0.78f, 0.58f), new Color(1f, 0.69f, 0.12f) };
    // 02.12: mermide de renkli fotoğraf yerine silahın şablon silueti, hepsi koyu zeminde kendi renginde
    static readonly Color KoyuZemin = new Color(0.04f, 0.06f, 0.08f, 0.75f);
    const float Boy = 50f;
    const float Kenar = 64f;
    const float YakindaGizle = 5f;
    const float YaziY = -Boy * 0.5f - 16f;

    readonly List<Isaret> isaretler = new List<Isaret>();
    readonly List<Vector2> engeller = new List<Vector2>();
    Transform savunmaIsaretleri;
    RectTransform alan;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;
    Sprite kitSimgesi, bombaSimgesi;

    public static KutuIsaretleri Kur(RectTransform ust, TMP_FontAsset font)
    {
        var rt = new GameObject("KutuIsaretleri", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var k = rt.gameObject.AddComponent<KutuIsaretleri>();
        k.alan = rt;
        k.font = font;
        k.canvas = ust.GetComponentInParent<Canvas>().rootCanvas;
        // kit ve bomba simgelerini HUD'daki sayaçlardan al
        foreach (var im in k.canvas.GetComponentsInChildren<Image>(true))
        {
            if (im.sprite == null) continue;
            string ad = im.sprite.name.ToLowerInvariant();
            if (k.kitSimgesi == null && (ad.Contains("medkit") || ad.Contains("anahtar"))) k.kitSimgesi = im.sprite;
            if (k.bombaSimgesi == null && ad.Contains("grenade")) k.bombaSimgesi = im.sprite;
        }
        return k;
    }

    void Ekle(Tur tur, GameObject hedef, MermiKutusu mermi, SavunmaGorselleri g)
    {
        for (int n = 0; n < isaretler.Count; n++) if (isaretler[n].hedef == hedef) return;
        isaretler.Add(Olustur(tur, hedef, mermi, g));
    }

    bool Gecerli(Isaret i, GameManager gm)
    {
        if (i.hedef == null || !i.hedef.activeInHierarchy) return false;
        switch (i.tur)
        {
            case Tur.Mermi: return i.mermi != null && i.mermi.isActiveAndEnabled;
            case Tur.Kit: return gm != null && gm.HealthBox != null && gm.HealthBox.AktifKutu == i.hedef;
            default: return gm != null && gm.GranateBoxSpawner != null && gm.GranateBoxSpawner.AktifKutu == i.hedef;
        }
    }

    void LateUpdate()
    {
        var gorsel = SavunmaGorselleri.Al();
        if (gorsel == null) return;
        var gm = GameManager.Instance;
        foreach (var k in MermiKutusu.Hepsi)
            if (k != null) Ekle(Tur.Mermi, k.gameObject, k, gorsel);
        if (gm != null && gm.HealthBox != null && gm.HealthBox.AktifKutu != null) Ekle(Tur.Kit, gm.HealthBox.AktifKutu, null, gorsel);
        if (gm != null && gm.GranateBoxSpawner != null && gm.GranateBoxSpawner.AktifKutu != null) Ekle(Tur.Bomba, gm.GranateBoxSpawner.AktifKutu, null, gorsel);

        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        // ikmal / haberleşme hattı (B) kesikse kutu işaretleri gelmez
        bool gizle = kam == null || GameManager.isGamePaused || !SavunmaNoktasi.HaberlesmeVar;
        Vector2 yari = alan.rect.size * 0.5f - new Vector2(Kenar, Kenar);

        for (int n = isaretler.Count - 1; n >= 0; n--)
        {
            var i = isaretler[n];
            if (!Gecerli(i, gm)) { Destroy(i.kok.gameObject); isaretler.RemoveAt(n); continue; }

            Vector3 dunya = i.hedef.transform.position + Vector3.up * 1.2f;
            float uzaklik = gizle ? 0f : Vector3.Distance(kam.transform.position, dunya);
            // dibindeyken kutu zaten görünüyor, işaret kalabalık yapmasın
            bool aktif = !gizle && uzaklik > YakindaGizle;
            Vector3 ekran = aktif ? kam.WorldToScreenPoint(dunya) : Vector3.zero;
            // 02.12: mermi kutusu ekrandayken yakında kendi etiketi (MermiEtiketi) okunuyor, işaret ancak etiket sönerken devralır
            float etiketPayi = 1f;
            if (aktif && i.tur == Tur.Mermi && ekran.z > 0f && ekran.x > 0f && ekran.x < kam.pixelWidth && ekran.y > 0f && ekran.y < kam.pixelHeight)
            {
                float u = Mathf.Clamp01((uzaklik - MermiEtiketi.UzakTam) / (MermiEtiketi.UzakSon - MermiEtiketi.UzakTam));
                etiketPayi = u * u * (3f - 2f * u);
                if (etiketPayi <= 0.001f) aktif = false;
            }
            if (i.kok.gameObject.activeSelf != aktif) i.kok.gameObject.SetActive(aktif);
            if (!aktif) continue;

            bool arkada = ekran.z < 0f;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran,
                canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 yerel);
            if (arkada) yerel = -yerel;
            bool disarida = arkada || Mathf.Abs(yerel.x) > yari.x || Mathf.Abs(yerel.y) > yari.y;
            if (disarida)
            {
                Vector2 yon = yerel.sqrMagnitude < 1f ? Vector2.down : yerel.normalized;
                float t = Mathf.Min(yari.x / Mathf.Max(0.0001f, Mathf.Abs(yon.x)), yari.y / Mathf.Max(0.0001f, Mathf.Abs(yon.y)));
                yerel = yon * t;
                i.ok.anchoredPosition = yon * (Boy * 0.5f + 12f);
                i.ok.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f);
            }
            i.konum = yerel;
            i.yanKenar = disarida && Mathf.Abs(yerel.x) >= yari.x - 1f;
            i.ustKenar = disarida && !i.yanKenar;
            if (i.ok.gameObject.activeSelf != disarida) i.ok.gameObject.SetActive(disarida);

            // mermi kutusunda içindeki silahın şablon silueti (kutu doğunca belli oluyor)
            Sprite simge = i.tur == Tur.Mermi ? i.mermi.Olusan_Silah_Resmi : i.tur == Tur.Kit ? kitSimgesi : bombaSimgesi;
            if (i.ikon.sprite != simge) i.ikon.sprite = simge;
            i.ikon.enabled = simge != null;

            // yeni doğan kutu: işaret büyüyüp küçülür, çevresinden dalga yayılır
            float yas = Time.unscaledTime - i.dogus;
            float yeni = yas < YeniSure ? 1f - yas / YeniSure : 0f;
            float nabiz = yeni * (0.5f + 0.5f * Mathf.Sin(yas * Mathf.PI * 2f * 1.4f));
            i.govde.localScale = Vector3.one * (1f + 0.32f * nabiz);
            bool dalgaVar = yeni > 0f;
            if (i.dalga.gameObject.activeSelf != dalgaVar) i.dalga.gameObject.SetActive(dalgaVar);
            if (dalgaVar)
            {
                float u = Mathf.Repeat(yas, 0.9f) / 0.9f;
                i.dalga.localScale = Vector3.one * Mathf.Lerp(1f, 2.3f, u);
                Color dc = Renk[(int)i.tur];
                dc.a = (1f - u) * (1f - u) * Mathf.Min(1f, yeni * 1.6f) * etiketPayi;
                i.dalgaResim.color = dc;
            }

            float alfa = Mathf.Max(yeni, disarida ? 0.9f : Mathf.Lerp(0.7f, 0.95f, Mathf.InverseLerp(8f, 30f, uzaklik))) * etiketPayi;
            Color c = Renk[(int)i.tur]; c.a = alfa;
            i.cerceve.color = c;
            i.okResim.color = c;
            i.ikon.color = c;
            i.rozet.color = new Color(KoyuZemin.r, KoyuZemin.g, KoyuZemin.b, KoyuZemin.a * alfa);
            i.yazi.color = new Color(0.92f, 0.94f, 0.96f, alfa);
            // 17.12: yazı yalnız metre / ad / dil değişince kurulur (her karede her kutu için yeniden kuruluyordu)
            int m = Mathf.RoundToInt(uzaklik);
            bool adli = yeni > 0f;
            if (i.metin == null || m != i.mMetre || adli != i.mAdli || Dil.Aktif != i.mDil)
            {
                string metin = adli ? Dil.T(Ad[(int)i.tur]) + " · " + m + " m" : m + " m";
                i.metin = metin; i.mMetre = m; i.mAdli = adli; i.mDil = Dil.Aktif;
                if (i.yazi.text != metin) { i.yazi.text = metin; i.genislik = i.yazi.GetPreferredValues(metin).x; }
            }
        }
        Ayir(yari);
        // kenardaki kutunun yazısı ("ONARIM KİTİ · 47 m") ekranın dışına taşıp kesiliyordu: son konuma göre içeri kayar
        float sinir = alan.rect.width * 0.5f - 10f;
        foreach (var i in isaretler)
        {
            if (!i.kok.gameObject.activeSelf) continue;
            float olcek = Mathf.Max(0.01f, i.govde.localScale.x), yarim = i.genislik * olcek * 0.5f, x = i.konum.x;
            float kayma = Mathf.Clamp(x, -sinir + yarim, sinir - yarim) - x;
            i.yazi.rectTransform.anchoredPosition = new Vector2(kayma / olcek, YaziY);
        }
    }

    // kenara yığılan işaretler birbirinin ve savunma işaretlerinin üstüne binmesin, kenar boyunca kaydır
    void Ayir(Vector2 yari)
    {
        const float En = Boy + 22f, Boyu = Boy + 30f;
        if (savunmaIsaretleri == null && transform.parent != null) savunmaIsaretleri = transform.parent.Find("SavunmaIsaretleri");
        engeller.Clear();
        if (savunmaIsaretleri != null)
            foreach (RectTransform c in savunmaIsaretleri) if (c.gameObject.activeSelf) engeller.Add(c.anchoredPosition);

        for (int tur = 0; tur < 6; tur++)
        {
            for (int a = 0; a < isaretler.Count; a++)
            {
                var i = isaretler[a];
                if (!i.kok.gameObject.activeSelf) continue;
                for (int b = 0; b < isaretler.Count + engeller.Count; b++)
                {
                    bool engel = b >= isaretler.Count;
                    if (!engel && (b == a || !isaretler[b].kok.gameObject.activeSelf)) continue;
                    Vector2 o = engel ? engeller[b - isaretler.Count] : isaretler[b].konum;
                    Vector2 fark = i.konum - o;
                    if (Mathf.Abs(fark.x) >= En || Mathf.Abs(fark.y) >= Boyu) continue;
                    // üst / alt kenardakiler yana, diğerleri yukarı-aşağı kayar
                    if (i.ustKenar)
                    {
                        float it = (En - Mathf.Abs(fark.x)) * (engel ? 1f : 0.5f) * (fark.x >= 0f ? 1f : -1f);
                        i.konum.x += it;
                        if (!engel) isaretler[b].konum.x -= it;
                    }
                    else
                    {
                        float it = (Boyu - Mathf.Abs(fark.y)) * (engel ? 1f : 0.5f) * (fark.y >= 0f ? 1f : -1f);
                        i.konum.y += it;
                        if (!engel) isaretler[b].konum.y -= it;
                    }
                }
                i.konum.x = Mathf.Clamp(i.konum.x, -yari.x, yari.x);
                i.konum.y = Mathf.Clamp(i.konum.y, -yari.y, yari.y);
            }
        }
        foreach (var i in isaretler) if (i.kok.gameObject.activeSelf) i.kok.anchoredPosition = i.konum;
    }

    Isaret Olustur(Tur tur, GameObject hedef, MermiKutusu mermi, SavunmaGorselleri g)
    {
        var i = new Isaret { tur = tur, hedef = hedef, mermi = mermi, dogus = Time.unscaledTime };
        i.kok = Obje(tur + "Isareti", alan, Vector2.zero);
        i.govde = Obje("Govde", i.kok, Vector2.zero);
        i.dalgaResim = Resim("Dalga", i.govde, g.rozetCerceve, Boy, Vector2.zero);
        i.dalga = i.dalgaResim.rectTransform;
        i.rozet = Resim("Rozet", i.govde, g.rozet, Boy, Vector2.zero);
        i.cerceve = Resim("Cerceve", i.govde, g.rozetCerceve, Boy, Vector2.zero);
        i.ikon = Resim("Simge", i.govde, null, Boy * (tur == Tur.Mermi ? 0.8f : 0.58f), Vector2.zero);
        i.okResim = Resim("Ok", i.govde, g.ok, 22f, Vector2.zero);
        i.ok = i.okResim.rectTransform;
        i.ok.gameObject.SetActive(false);

        var yrt = Obje("Yazi", i.govde, new Vector2(0f, YaziY));
        yrt.sizeDelta = new Vector2(230f, 26f);
        i.yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) i.yazi.font = font;
        i.yazi.fontSize = 17f;
        i.yazi.characterSpacing = 3f;
        i.yazi.alignment = TextAlignmentOptions.Center;
        i.yazi.outlineWidth = 0.2f;
        i.yazi.outlineColor = new Color32(0, 0, 0, 200);
        i.yazi.raycastTarget = false;
        i.yazi.enableWordWrapping = false;
        return i;
    }

    static RectTransform Obje(string ad, Transform ust, Vector2 konum)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = konum;
        return rt;
    }

    static Image Resim(string ad, Transform ust, Sprite sp, float boy, Vector2 konum)
    {
        var rt = Obje(ad, ust, konum);
        rt.sizeDelta = new Vector2(boy, boy);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp;
        im.preserveAspect = true;
        im.raycastTarget = false;
        return im;
    }
}
