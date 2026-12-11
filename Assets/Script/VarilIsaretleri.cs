using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 19.11: kullanıcı "patlayan objeleri oyun içinde belirt": kırmızı varil / gaz tüpünün üstünde amber tehlike üçgeni (kodla çizili) + uzaklık.
// Görüş içinde ve 55 m'den yakınsa; nişanlayınca "PATLAYICI", alev alınca kızıl nabız + "PATLIYOR!". En yakın 10 tanesi; dibindeyken gizli.
// Kutu / boss işaretleriyle aynı dil, kenarda ok yok (kalabalık yapmasın). GeriBildirimHUD.Kur kurar
public class VarilIsaretleri : MonoBehaviour
{
    class Isaret { public PatlayanVaril varil; public RectTransform kok, govde; public Image ikon, zemin; public TextMeshProUGUI yazi; public float alfa; }

    // 24.11: menzil 55 -> 70 (Karantina'da patlayıcılar yol boyunca 60 m'ye kadar dizili)
    const float Boy = 30f, Menzil = 70f, YakindaGizle = 3.5f, NisanYaricapi = 70f;
    const int EnCok = 10;
    static readonly Color Amber = new Color(1f, 0.69f, 0.12f), Kizil = new Color(1f, 0.25f, 0.15f);
    static readonly Color Zemin = new Color(0.04f, 0.06f, 0.08f, 0.6f);
    static Sprite ucgenSprite;

    readonly List<Isaret> isaretler = new List<Isaret>();
    readonly List<(PatlayanVaril v, float uzak)> siralama = new List<(PatlayanVaril, float)>();
    RectTransform alan;
    Canvas canvas;
    Camera kam;
    TMP_FontAsset font;

    public static VarilIsaretleri Kur(RectTransform ust, TMP_FontAsset font)
    {
        var rt = new GameObject("VarilIsaretleri", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = ust.gameObject.layer;
        rt.SetParent(ust, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var k = rt.gameObject.AddComponent<VarilIsaretleri>();
        k.alan = rt;
        k.font = font;
        k.canvas = ust.GetComponentInParent<Canvas>().rootCanvas;
        return k;
    }

    // test
    public int GorunenSayisi { get { int n = 0; foreach (var i in isaretler) if (i.kok.gameObject.activeSelf && i.alfa > 0.3f) n++; return n; } }
    public string Durum { get { var s = new System.Text.StringBuilder($"liste {isaretler.Count} sirali {siralama.Count} kam {(kam != null ? kam.name : "-")}: "); foreach (var i in isaretler) s.Append($"[{(i.kok.gameObject.activeSelf ? "a" : "-")} {i.alfa:F2} {i.kok.anchoredPosition:F0}] "); return s.ToString(); } }
    // iki dilde de: nişanlanan ("PATLAYICI · 12 m") ya da yanan ("PATLIYOR!") varilin yazısı
    public string NisanlananYazi { get { foreach (var i in isaretler) if (i.kok.gameObject.activeSelf && i.yazi.enabled && (i.yazi.text.StartsWith(Dil.T("PATLAYICI")) || i.yazi.text == Dil.T("PATLIYOR!"))) return i.yazi.text; return ""; } }

    void LateUpdate()
    {
        if (kam == null || !kam.isActiveAndEnabled) kam = Camera.main;
        // görev / dalga kartı açıkken üçgenler kartın yarı saydam zemininden görünüp yazısını kirletiyordu
        bool gizle = kam == null || GameManager.isGamePaused || BossGirisi.Oynuyor || SonVurusKamerasi.Suruyor || ZaferSahnesi.Aktif || GirisSahnesi.Oynuyor
                     || GeriBildirimHUD.DuyuruKartiAcik;

        // en yakın EnCok varil
        siralama.Clear();
        if (!gizle)
            foreach (var v in PatlayanVaril.Hepsi)
            {
                if (v == null || v.Patladi) continue;
                float u = Vector3.Distance(kam.transform.position, v.transform.position);
                if (u < Menzil) siralama.Add((v, u));
            }
        siralama.Sort((a, b) => a.uzak.CompareTo(b.uzak));
        if (siralama.Count > EnCok) siralama.RemoveRange(EnCok, siralama.Count - EnCok);

        for (int n = isaretler.Count - 1; n >= 0; n--)
        {
            var i = isaretler[n];
            if (i.varil == null || i.varil.Patladi) { Destroy(i.kok.gameObject); isaretler.RemoveAt(n); continue; }
            bool listede = false;
            foreach (var s in siralama) if (s.v == i.varil) { listede = true; break; }
            if (!listede && i.kok.gameObject.activeSelf) i.kok.gameObject.SetActive(false);
        }
        foreach (var s in siralama)
        {
            Isaret i = null;
            foreach (var x in isaretler) if (x.varil == s.v) { i = x; break; }
            if (i == null) { i = Olustur(s.v); isaretler.Add(i); }
            Guncelle(i, s.uzak);
        }
    }

    void Guncelle(Isaret i, float uzaklik)
    {
        Bounds b = i.varil.Sinir();
        Vector3 dunya = new Vector3(b.center.x, b.max.y + 0.35f, b.center.z);
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        bool aktif = ekran.z > 0f && uzaklik > YakindaGizle;
        Vector2 yerel = Vector2.zero;
        if (aktif)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(alan, ekran, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out yerel);
            Vector2 yari = alan.rect.size * 0.5f - new Vector2(30f, 30f);
            // ekran dışındaysa işaret yok (kenarda ok kalabalık yapıyor)
            if (Mathf.Abs(yerel.x) > yari.x || Mathf.Abs(yerel.y) > yari.y) aktif = false;
        }
        if (i.kok.gameObject.activeSelf != aktif) i.kok.gameObject.SetActive(aktif);
        if (!aktif) { i.alfa = 0f; return; }
        i.kok.anchoredPosition = yerel;

        bool yaniyor = i.varil.Yaniyor;
        bool nisanda = yerel.sqrMagnitude < NisanYaricapi * NisanYaricapi;
        // 24.11: yanında 3+ zombi varsa FIRSAT (PatlayiciYerlesim sayar)
        int yz = yaniyor ? 0 : PatlayiciYerlesim.YakinZombi(i.varil);
        bool firsat = yz >= 3;
        float hedefAlfa = yaniyor || firsat ? 1f : nisanda ? 1f : Mathf.Lerp(0.95f, 0.5f, Mathf.InverseLerp(12f, Menzil, uzaklik));
        i.alfa = Mathf.MoveTowards(i.alfa, hedefAlfa, Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime) * 4f);
        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (yaniyor ? 14f : firsat ? 8f : 3f));
        float olcek = yaniyor ? 1.25f + 0.15f * nabiz : firsat ? 1.2f + 0.1f * nabiz : nisanda ? 1.15f : Mathf.Lerp(1f, 0.8f, Mathf.InverseLerp(10f, Menzil, uzaklik));
        i.govde.localScale = new Vector3(olcek, olcek, 1f);
        Color c = yaniyor ? Color.Lerp(Kizil, Color.white, 0.5f * nabiz) : firsat ? Color.Lerp(Color.white, new Color(1f, 0.62f, 0.3f), nabiz) : Color.white;
        c.a = i.alfa;
        i.ikon.color = c;
        // 07.12: yakındaki her üçgenin "12 m" yazısı ve koyu levhası A / B etiketinin, sandık yazısının üstüne biniyordu: yazı + levha yalnız işe yaradığı an
        bool yaziVar = yaniyor || firsat || nisanda;
        i.zemin.color = new Color(Zemin.r, Zemin.g, Zemin.b, yaziVar ? Zemin.a * i.alfa : 0f);
        if (i.yazi.enabled != yaziVar) i.yazi.enabled = yaziVar;
        if (yaziVar)
        {
            string m = yaniyor ? Dil.T("PATLIYOR!") : firsat ? Dil.F("FIRSAT  ·  {0} ZOMBİ", yz) : nisanda ? Dil.F("PATLAYICI  ·  {0} m", Mathf.RoundToInt(uzaklik)) : Mathf.RoundToInt(uzaklik) + " m";
            if (i.yazi.text != m) i.yazi.text = m;
            i.yazi.color = yaniyor ? new Color(1f, 0.8f, 0.7f, i.alfa) : firsat ? new Color(1f, 0.78f, 0.45f, i.alfa) : new Color(0.95f, 0.9f, 0.8f, i.alfa);
        }
    }

    Isaret Olustur(PatlayanVaril v)
    {
        var i = new Isaret { varil = v };
        i.kok = Obje("VarilIsareti", alan, Vector2.zero);
        i.govde = Obje("Govde", i.kok, Vector2.zero);
        i.zemin = Resim("Zemin", i.govde, null, Boy + 10f, Vector2.zero);
        i.zemin.color = Zemin;
        i.ikon = Resim("Ucgen", i.govde, UcgenSprite(), Boy, new Vector2(0f, 1f));
        var yrt = Obje("Yazi", i.govde, new Vector2(0f, -Boy * 0.5f - 13f));
        yrt.sizeDelta = new Vector2(260f, 22f);
        i.yazi = yrt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) i.yazi.font = font;
        i.yazi.fontSize = 15f;
        i.yazi.fontStyle = FontStyles.Bold;
        i.yazi.characterSpacing = 3f;
        i.yazi.alignment = TextAlignmentOptions.Center;
        i.yazi.outlineWidth = 0.2f;
        i.yazi.outlineColor = new Color32(0, 0, 0, 210);
        i.yazi.raycastTarget = false;
        i.yazi.enableWordWrapping = false;
        i.yazi.enabled = false;
        return i;
    }

    // kodla çizilmiş tehlike üçgeni: amber dolgu, koyu kenar ve ünlem
    static Sprite UcgenSprite()
    {
        if (ucgenSprite != null) return ucgenSprite;
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[N * N];
        var amber = new Color32(255, 176, 31, 255);
        var koyu = new Color32(18, 14, 10, 255);
        // üçgen: tepe (32, 59), taban y 7, x 4..60
        float Kenar(float x, float y)
        {
            float dTaban = y - 7f;
            float dSol = ((x - 4f) * (59f - 7f) - (y - 7f) * (32f - 4f)) / Mathf.Sqrt((59f - 7f) * (59f - 7f) + (32f - 4f) * (32f - 4f));
            float dSag = ((60f - x) * (59f - 7f) - (y - 7f) * (60f - 32f)) / Mathf.Sqrt((59f - 7f) * (59f - 7f) + (60f - 32f) * (60f - 32f));
            return Mathf.Min(dTaban, Mathf.Min(dSol, dSag));
        }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float d = Kenar(fx, fy);
                float a = Mathf.Clamp01(d + 0.5f);
                Color32 c = d > 3.2f ? amber : koyu;
                // ünlem: çubuk ve nokta
                if (Mathf.Abs(fx - 32f) < 3.2f && fy > 25f && fy < 46f) c = koyu;
                if ((fx - 32f) * (fx - 32f) + (fy - 17f) * (fy - 17f) < 3.4f * 3.4f) c = koyu;
                c.a = (byte)(a * 255);
                px[y * N + x] = c;
            }
        t.SetPixels32(px);
        t.Apply();
        ucgenSprite = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return ucgenSprite;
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
