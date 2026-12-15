using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ana menü düğmesi: pahlı çelik levha (sol üst / sağ alt köşe kesik), solda renkli sekme, simge, sağda ok, dışarıda sıra numarası.
// üzerine gelince levha sağa kayar, sekme genişler, kenar amber yanar, ışık bandı geçer; OYNA amber levha + nefes alan hale + uyarı çizgisi.
// sahne değişmedi: eski yuvarlak zemin görünmez tıklama alanı olur, eski çerçeve kapanır; ana panel, SON OYUN çipi ve Geri düğmeleri giyer
public class MenuDugmesi : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    // 21.11: KucukBirincil (ayar panelindeki KAYDET: küçük amber levha), Menu / Kaydet / Sifirla simgeleri (duraklatma + ayar paneli)
    public enum Tur { Ana, Birincil, Cip, Kucuk, KucukBirincil }
    public enum Simge { Yok, Oyna, Ayarlar, Nasil, Sicil, Cikis, Geri, Menu, Kaydet, Sifirla }

    static readonly Color Amber = new Color32(0xFF, 0xAF, 0x1F, 0xFF);
    static readonly Color AmberAcik = new Color32(0xFF, 0xC8, 0x52, 0xFF);
    static readonly Color Celik = new Color32(0x8E, 0x9B, 0xA9, 0xFF);
    static readonly Color Metin = new Color32(0xEA, 0xF0, 0xF5, 0xFF);
    static readonly Color KoyuYazi = new Color32(0x0A, 0x11, 0x16, 0xFF);
    static readonly Color KoyuLevha = new Color(0.05f, 0.07f, 0.10f, 0.90f);
    const float GolgeBulanik = 12f;

    Tur tur;
    int sira;
    float kayma, sekmeEn;
    RectTransform govde, sekme, parilti, ok, hale;
    Image levha, kenar, sekmeResim, haleResim, ikon, okResim, basiliIsik, pariltiResim;
    TextMeshProUGUI yazi, numara, ikonYazi;
    CanvasGroup grup;
    Color levhaNormal, levhaVurgu, kenarNormal, kenarVurgu, sekmeNormal, sekmeVurgu, yaziNormal, yaziVurgu, ikonNormal, ikonVurgu, haleRenk, okRenk;
    float haleTaban, haleNefes, haleVurgu, yaziAralik;
    float h, p, pariltiBas = -10f, girisBas = -10f, sonrakiParilti = float.MaxValue, basiliFlas;
    bool uzerinde, basili;

    public static MenuDugmesi Kur(Button b, Tur tur, Simge simge, int sira, TMP_FontAsset font)
    {
        if (b == null) return null;
        if (b.TryGetComponent(out MenuDugmesi mevcut)) return mevcut;
        var m = b.gameObject.AddComponent<MenuDugmesi>();
        m.Giydir(b, tur, simge, sira, font);
        return m;
    }

    void Giydir(Button b, Tur tur, Simge simge, int sira, TMP_FontAsset font)
    {
        this.tur = tur;
        this.sira = sira;
        var rt = (RectTransform)transform;
        float en = rt.rect.width, boy = rt.rect.height;
        bool ana = tur == Tur.Ana || tur == Tur.Birincil, birincil = tur == Tur.Birincil || tur == Tur.KucukBirincil;
        int pah = ana ? 14 : 10;
        kayma = ana ? 12f : 6f;
        sekmeEn = ana ? 7f : 4f;

        // eski zemin görünmez ama tıklanır; eski çerçeve kapanır; renk geçişini biz yapıyoruz
        if (!TryGetComponent(out Image kok)) kok = gameObject.AddComponent<Image>();
        kok.sprite = null; kok.color = Color.clear; kok.raycastTarget = true;
        b.targetGraphic = kok;
        b.transition = Selectable.Transition.None;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        Transform eskiCerceve = transform.Find("Cerceve");
        if (eskiCerceve != null) eskiCerceve.gameObject.SetActive(false);
        if (TryGetComponent(out MenuDugmeSesi ses)) ses.cerceve = null;
        grup = gameObject.AddComponent<CanvasGroup>();
        yazi = GetComponentInChildren<TextMeshProUGUI>(true);

        // gövde: kayan kısım; mevcut çocuklar (yazı, çipteki üçgen) gövdeye taşınır
        govde = Kok("Govde", transform);
        var tasinacak = new List<Transform>();
        foreach (Transform c in transform) if (c != govde && c != eskiCerceve) tasinacak.Add(c);
        foreach (var c in tasinacak) c.SetParent(govde, false);

        // arkada gölge ve hale
        int pay = Mathf.CeilToInt(GolgeBulanik) + 1;
        var golge = Resim(govde, "Golge", Pahli(pah, 0f, GolgeBulanik), new Color(0f, 0f, 0f, 0.55f), true);
        golge.rectTransform.offsetMin = new Vector2(-pay + 5f, -pay - 8f);
        golge.rectTransform.offsetMax = new Vector2(pay + 5f, pay - 8f);
        haleResim = Resim(govde, "Hale", Yumusak(), Color.clear, false);
        hale = haleResim.rectTransform;
        hale.anchorMin = hale.anchorMax = new Vector2(0.5f, 0.5f);
        hale.offsetMin = hale.offsetMax = Vector2.zero;
        hale.sizeDelta = new Vector2(en + 150f, boy + 120f);

        // levha (maske): üst ışık, alt gölge, uyarı çizgileri, sol sekme, ışık bandı, basılı flaş
        levha = Resim(govde, "Levha", Pahli(pah, 0f, 0f), birincil ? Amber : KoyuLevha, true);
        levhaNormal = levha.color;
        levhaVurgu = birincil ? AmberAcik : new Color(0.09f, 0.12f, 0.16f, 0.94f);
        var maske = levha.gameObject.AddComponent<Mask>();
        maske.showMaskGraphic = true;
        var ust = Resim(levha.transform, "UstIsik", Gradyan(), new Color(1f, 1f, 1f, birincil ? 0.30f : 0.10f), false);
        ust.rectTransform.anchorMin = new Vector2(0f, 0.45f);
        ust.rectTransform.offsetMin = ust.rectTransform.offsetMax = Vector2.zero;
        var alt = Resim(levha.transform, "AltGolge", Gradyan(), new Color(0f, 0f, 0f, birincil ? 0.22f : 0.34f), false);
        alt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        alt.rectTransform.offsetMin = alt.rectTransform.offsetMax = Vector2.zero;
        alt.rectTransform.localScale = new Vector3(1f, -1f, 1f);
        if (birincil)
        {
            // sokaktaki sarı siyah bandın küçük yankısı: sağ uçta solan uyarı çizgileri
            var cizgi = Resim(levha.transform, "UyariCizgileri", UyariCizgileri(), new Color(0f, 0f, 0f, 0.18f), false);
            cizgi.rectTransform.anchorMin = new Vector2(0.52f, 0f);
            cizgi.rectTransform.offsetMin = cizgi.rectTransform.offsetMax = Vector2.zero;
        }
        sekmeResim = Resim(levha.transform, "Sekme", null, Color.white, false);
        sekme = sekmeResim.rectTransform;
        sekme.anchorMin = Vector2.zero; sekme.anchorMax = new Vector2(0f, 1f); sekme.pivot = new Vector2(0f, 0.5f);
        sekme.anchoredPosition = Vector2.zero; sekme.sizeDelta = new Vector2(sekmeEn, 0f);
        pariltiResim = Resim(levha.transform, "Parilti", Bant(), Color.clear, false);
        parilti = pariltiResim.rectTransform;
        parilti.anchorMin = parilti.anchorMax = new Vector2(0f, 0.5f);
        parilti.sizeDelta = new Vector2(ana ? 60f : 36f, boy * 2.6f);
        parilti.localRotation = Quaternion.Euler(0f, 0f, 22f);
        basiliIsik = Resim(levha.transform, "BasiliIsik", null, Color.clear, false);

        // kenar maske dışında, en üstte
        kenar = Resim(govde, "Kenar", Pahli(pah, 1.5f, 0f), Color.white, true);
        kenarNormal = birincil ? new Color(1f, 0.88f, 0.55f, 0.8f) : new Color(Celik.r, Celik.g, Celik.b, 0.40f);
        kenarVurgu = birincil ? new Color(1f, 0.96f, 0.82f, 1f) : new Color(Amber.r, Amber.g, Amber.b, 0.95f);
        sekmeNormal = birincil ? new Color(0f, 0f, 0f, 0.38f) : new Color(Celik.r, Celik.g, Celik.b, 0.6f);
        sekmeVurgu = birincil ? new Color(1f, 1f, 1f, 0.6f) : Amber;
        // yazı (ve çipteki üçgen) levhanın üstüne
        foreach (var c in tasinacak) c.SetAsLastSibling();

        if (yazi != null)
        {
            yaziNormal = birincil ? KoyuYazi : tur == Tur.Cip ? yazi.color : Metin;
            yaziVurgu = birincil ? KoyuYazi : Color.white;
            yaziAralik = yazi.characterSpacing;
            if (tur != Tur.Cip)
            {
                var yr = yazi.rectTransform;
                yr.anchorMin = Vector2.zero; yr.anchorMax = Vector2.one; yr.pivot = new Vector2(0.5f, 0.5f);
                float sol = sekmeEn + 18f + (simge == Simge.Yok ? 0f : 36f);
                yr.offsetMin = new Vector2(sol, 0f);
                yr.offsetMax = new Vector2(-(ana ? 44f : 16f), 0f);
                yazi.alignment = TextAlignmentOptions.MidlineLeft;
                yazi.color = yaziNormal;
            }
        }

        if (simge != Simge.Yok)
        {
            ikonNormal = birincil ? new Color(KoyuYazi.r, KoyuYazi.g, KoyuYazi.b, 0.85f) : new Color(Celik.r, Celik.g, Celik.b, 0.9f);
            ikonVurgu = birincil ? KoyuYazi : Amber;
            ikon = Resim(govde, "Simge", SimgeSprite(simge), ikonNormal, false);
            var ir = ikon.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            ir.anchoredPosition = new Vector2(sekmeEn + 18f + 12f, 0f);
            ir.sizeDelta = new Vector2(24f, 24f);
            if (simge == Simge.Geri) ir.localScale = new Vector3(-1f, 1f, 1f);
            // yazısız kare düğme (dişli): simge ortada
            if (yazi == null) { ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f); ir.anchoredPosition = Vector2.zero; }
            if (simge == Simge.Nasil)
            {
                ikonYazi = Yazi(ikon.transform, "Soru", "?", font, 15f, ikonNormal);
                ikonYazi.fontStyle = FontStyles.Bold;
                ikonYazi.alignment = TextAlignmentOptions.Center;
            }
        }

        if (ana)
        {
            okRenk = birincil ? KoyuYazi : Amber;
            okResim = Resim(govde, "Ok", Sevron(), Color.clear, false);
            ok = okResim.rectTransform;
            ok.anchorMin = ok.anchorMax = new Vector2(1f, 0.5f);
            ok.offsetMin = ok.offsetMax = Vector2.zero;
            ok.anchoredPosition = new Vector2(-24f, 0f);
            ok.sizeDelta = new Vector2(16f, 16f);
            // sıra numarası levhanın solunda, dışarıda
            numara = Yazi(govde, "Numara", (sira + 1).ToString("00"), font, 12f, new Color(Celik.r, Celik.g, Celik.b, 0.5f));
            var nr = numara.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0f, 0.5f); nr.pivot = new Vector2(1f, 0.5f);
            nr.anchoredPosition = new Vector2(-14f, 0f); nr.sizeDelta = new Vector2(40f, 20f);
            numara.alignment = TextAlignmentOptions.MidlineRight;
            numara.characterSpacing = 2f;
        }

        haleRenk = birincil ? new Color(1f, 0.62f, 0.15f) : Amber;
        haleTaban = birincil ? 0.14f : 0f;
        haleNefes = birincil ? 0.06f : 0f;
        haleVurgu = birincil ? 0.16f : 0.2f;
        if (birincil) sonrakiParilti = Time.unscaledTime + 1.2f;
        girisBas = Time.unscaledTime + sira * 0.05f;
        Uygula();
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
        h = Mathf.MoveTowards(h, uzerinde ? 1f : 0f, dt / 0.16f);
        p = Mathf.MoveTowards(p, basili ? 1f : 0f, dt / 0.07f);
        basiliFlas = Mathf.MoveTowards(basiliFlas, 0f, dt * 3f);
        // OYNA arada kendiliğinden parlar
        if (t >= sonrakiParilti) { pariltiBas = t; sonrakiParilti = t + Random.Range(5f, 8f); }
        Uygula();
    }

    void Uygula()
    {
        // 11.12: Play'e girerken kurulmamış düğme (önizleme kalıntısı) bir kare Update alıyordu (NullReference)
        if (govde == null || sekme == null || sekmeResim == null || kenar == null || levha == null) return;
        float t = Time.unscaledTime;
        float e = h * h * (3f - 2f * h);
        float g = Mathf.Clamp01((t - girisBas) / 0.32f);
        g = 1f - Mathf.Pow(1f - g, 3f);
        if (grup != null) grup.alpha = g;
        govde.anchoredPosition = new Vector2(kayma * e - 36f * (1f - g), 0f);
        govde.localScale = Vector3.one * (1f - 0.025f * p);
        sekme.sizeDelta = new Vector2(sekmeEn + (tur == Tur.Cip ? 4f : 10f) * e, 0f);
        sekmeResim.color = Color.Lerp(sekmeNormal, sekmeVurgu, e);
        kenar.color = Color.Lerp(kenarNormal, kenarVurgu, e);
        levha.color = Color.Lerp(levhaNormal, levhaVurgu, e * 0.7f);
        if (yazi != null)
        {
            yazi.characterSpacing = yaziAralik + 3f * e;
            if (tur != Tur.Cip) yazi.color = Color.Lerp(yaziNormal, yaziVurgu, e);
        }
        if (ikon != null)
        {
            ikon.color = Color.Lerp(ikonNormal, ikonVurgu, e);
            if (ikonYazi != null) ikonYazi.color = ikon.color;
        }
        if (okResim != null)
        {
            okResim.color = new Color(okRenk.r, okRenk.g, okRenk.b, e);
            ok.anchoredPosition = new Vector2(-24f + 6f * e, 0f);
        }
        if (numara != null) numara.color = Color.Lerp(new Color(Celik.r, Celik.g, Celik.b, 0.5f), Amber, e);
        float ha = haleTaban + haleNefes * (0.5f + 0.5f * Mathf.Sin(t * 1.7f)) + haleVurgu * e;
        haleResim.color = new Color(haleRenk.r, haleRenk.g, haleRenk.b, ha * g);
        // ışık bandı soldan sağa
        float u = (t - pariltiBas) / 0.55f;
        if (u >= 0f && u <= 1f)
        {
            float en = ((RectTransform)transform).rect.width;
            parilti.anchoredPosition = new Vector2(Mathf.Lerp(-40f, en + 40f, u), 0f);
            pariltiResim.color = new Color(1f, 1f, 1f, Mathf.Sin(u * Mathf.PI) * (tur == Tur.Birincil ? 0.38f : 0.26f));
        }
        else pariltiResim.color = Color.clear;
        basiliIsik.color = new Color(1f, 1f, 1f, 0.18f * basiliFlas + 0.06f * p);
    }

    // düzenleyicideki önizleme (Play yok): giriş animasyonu bitmiş, imleç üstünde değil
    public void SakinDurum()
    {
        girisBas = Time.unscaledTime - 5f;
        uzerinde = basili = false;
        h = p = 0f;
        if (govde != null) Uygula();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        uzerinde = true;
        if (Time.unscaledTime > pariltiBas + 0.6f) pariltiBas = Time.unscaledTime;
        if (KendiSesi) AnaMenu.Ses(false);
    }

    // duraklatma ve ayar paneli düğmelerinde ses bileşeni (MenuDugmeSesi) yok, sessiz kalıyorlardı: aynı sesleri levha çalar
    bool KendiSesi => !TryGetComponent(out MenuDugmeSesi _);
    // tıkta kendi sesini çalan düğme (DEVAM ET: GameManager.ResumePanel) için kapatılır
    [System.NonSerialized] public bool tikSesi = true;

    public void OnPointerClick(PointerEventData e)
    {
        if (tikSesi && KendiSesi && e.button == PointerEventData.InputButton.Left) AnaMenu.Ses(true);
    }

    public void OnPointerExit(PointerEventData e) { uzerinde = false; basili = false; }
    public void OnPointerDown(PointerEventData e) { basili = true; basiliFlas = 1f; }
    public void OnPointerUp(PointerEventData e) { basili = false; }

    // panel her açılışta soldan süzülerek gelir (sıraya göre gecikmeli)
    void OnEnable()
    {
        girisBas = Time.unscaledTime + sira * 0.05f;
        if (govde != null) Uygula();
    }

    void OnDisable()
    {
        uzerinde = basili = false;
        h = p = 0f;
        if (govde != null) Uygula();
    }

    // ---------------------------------------------------------------- küçük yardımcılar
    static RectTransform Kok(string ad, Transform ust)
    {
        var go = new GameObject(ad, typeof(RectTransform)) { layer = ust.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        Ger(rt);
        return rt;
    }

    static void Ger(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Image Resim(Transform ust, string ad, Sprite s, Color renk, bool dilimli)
    {
        var rt = Kok(ad, ust);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = s;
        im.color = renk;
        im.raycastTarget = false;
        if (dilimli) im.type = Image.Type.Sliced;
        return im;
    }

    static TextMeshProUGUI Yazi(Transform ust, string ad, string metin, TMP_FontAsset font, float boyut, Color renk)
    {
        var rt = Kok(ad, ust);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.color = renk;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    // ---------------------------------------------------------------- dokular (bir kez)
    static readonly Dictionary<string, Sprite> dokular = new Dictionary<string, Sprite>();

    static Sprite Doku(string ad, int w, int hh, System.Func<float, float, float> alfa, Vector4? kenar = null)
    {
        if (dokular.TryGetValue(ad, out var s)) return s;
        var tex = new Texture2D(w, hh, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "MenuDugme_" + ad };
        var px = new Color32[w * hh];
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(alfa(x + 0.5f, y + 0.5f))));
        tex.SetPixels32(px);
        tex.Apply(false, true);
        s = kenar.HasValue ? Sprite.Create(tex, new Rect(0, 0, w, hh), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, kenar.Value)
                           : Sprite.Create(tex, new Rect(0, 0, w, hh), new Vector2(0.5f, 0.5f), 100f);
        dokular[ad] = s;
        return s;
    }

    // dışbükey çokgene imzalı uzaklık (içi artı)
    static float Mesafe(Vector2[] k, Vector2 p)
    {
        float m = float.MaxValue;
        for (int i = 0; i < k.Length; i++)
        {
            Vector2 a = k[i], d = k[(i + 1) % k.Length] - a;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            m = Mathf.Min(m, Vector2.Dot(p - a, n));
        }
        return m;
    }

    static float Bant(float v, float a, float b) => Mathf.Clamp01(Mathf.Min(v - a, b - v) + 0.5f);

    // pahlı levha: 64 px kutu, sol üst / sağ alt köşe 'pah' px kesik; kalinlik > 0 sadece çerçeve, bulanik > 0 yumuşak gölge; 9 dilim
    // (silah şeridi de kullanır)
    public static Sprite Pahli(int pah, float kalinlik, float bulanik)
    {
        const int N = 64;
        int pay = Mathf.CeilToInt(bulanik) + 1, W = N + 2 * pay;
        var k = new[]
        {
            new Vector2(pay, pay), new Vector2(pay + N - pah, pay), new Vector2(pay + N, pay + pah),
            new Vector2(pay + N, pay + N), new Vector2(pay + pah, pay + N), new Vector2(pay, pay + N - pah),
        };
        return Doku($"pah{pah}_{kalinlik}_{bulanik}", W, W, (x, y) =>
        {
            float sd = Mesafe(k, new Vector2(x, y));
            if (bulanik > 0f) { float a = Mathf.Clamp01((sd + bulanik) / (2f * bulanik)); return a * a * (3f - 2f * a); }
            if (kalinlik > 0f) return Bant(sd, 0f, kalinlik);
            return Mathf.Clamp01(sd + 0.5f);
        }, Vector4.one * (pah + pay));
    }

    // üstte tam, altta sıfır
    static Sprite Gradyan() => Doku("gradyan", 4, 32, (x, y) => y / 32f);

    // ışık bandı: ortası parlak yumuşak şerit (yatayda)
    static Sprite Bant() => Doku("bant", 32, 4, (x, y) => Mathf.Pow(Mathf.Sin(x / 32f * Mathf.PI), 1.6f));

    // yumuşak daire (hale)
    static Sprite Yumusak() => Doku("yumusak", 64, 64, (x, y) =>
    {
        float dx = x / 32f - 1f, dy = y / 32f - 1f;
        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
        return a * a * a;
    });

    // 45° uyarı çizgileri, soldan sağa belirir
    static Sprite UyariCizgileri() => Doku("uyari", 160, 80, (x, y) =>
    {
        float s = (x + y) % 22f;
        float cizgi = Bant(s, 0f, 10f);
        float u = Mathf.Clamp01(x / 160f);
        return cizgi * u * u;
    });

    // sağa bakan ok (›)
    static Sprite Sevron() => Doku("sevron", 32, 32, (x, y) =>
    {
        var p = new Vector2(x, y);
        float d = Mathf.Min(Cizgi(p, new Vector2(11f, 25f), new Vector2(21f, 16f)), Cizgi(p, new Vector2(21f, 16f), new Vector2(11f, 7f)));
        return Mathf.Clamp01(1.4f - d + 0.5f);
    });

    static float Cizgi(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
        return Vector2.Distance(p, a + d * t);
    }

    static Sprite SimgeSprite(Simge s)
    {
        switch (s)
        {
            case Simge.Oyna:
            {
                var k = new[] { new Vector2(12f, 6f), new Vector2(42f, 24f), new Vector2(12f, 42f) };
                return Doku("oyna", 48, 48, (x, y) => Mathf.Clamp01(Mesafe(k, new Vector2(x, y)) + 0.5f));
            }
            case Simge.Ayarlar:
                // dişli: halka + 8 diş
                return Doku("disli", 48, 48, (x, y) =>
                {
                    float dx = x - 24f, dy = y - 24f, r = Mathf.Sqrt(dx * dx + dy * dy), aci = Mathf.Atan2(dy, dx);
                    float halka = Bant(r, 8.5f, 16.5f);
                    float dis = Mathf.Clamp01((Mathf.Cos(8f * aci) - 0.25f) * 5f) * Bant(r, 14f, 22f);
                    return Mathf.Max(halka, dis);
                });
            case Simge.Nasil:
                return Doku("halka", 48, 48, (x, y) =>
                {
                    float dx = x - 24f, dy = y - 24f;
                    return Bant(Mathf.Sqrt(dx * dx + dy * dy), 18f, 22f);
                });
            case Simge.Sicil:
            {
                // saat yönünün tersi: sol üst, sol orta, alt uç, sağ orta, sağ üst
                var k = new[] { new Vector2(5f, 44f), new Vector2(5f, 24f), new Vector2(24f, 3f), new Vector2(43f, 24f), new Vector2(43f, 44f) };
                var ic = new[] { new Vector2(10f, 39f), new Vector2(10f, 25f), new Vector2(24f, 10f), new Vector2(38f, 25f), new Vector2(38f, 39f) };
                // kalkan çerçevesi + içinde iki kısa yatay çizgi (sicil satırları)
                return Doku("sicil", 48, 48, (x, y) =>
                {
                    float dis = Mathf.Clamp01(Mesafe(k, new Vector2(x, y)) + 0.5f), icte = Mathf.Clamp01(Mesafe(ic, new Vector2(x, y)) + 0.5f);
                    float cerceve = dis * (1f - icte);
                    float satir = Bant(x, 16f, 32f) * Mathf.Max(Bant(y, 29f, 32f), Bant(y, 22f, 25f));
                    return Mathf.Max(cerceve, satir * icte);
                });
            }
            case Simge.Cikis:
                // güç simgesi: üstü açık halka + dik çubuk
                return Doku("guc", 48, 48, (x, y) =>
                {
                    float dx = x - 24f, dy = y - 24f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aci = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 90f));
                    float halka = Bant(r, 13f, 17.5f) * Mathf.Clamp01((aci - 38f) * 0.5f);
                    float cubuk = Mathf.Clamp01(2.3f - Mathf.Abs(dx) + 0.5f) * Bant(y, 25f, 44f);
                    return Mathf.Max(halka, cubuk);
                });
            case Simge.Geri:
                return Sevron();
            case Simge.Menu:
                // üç yatay çizgi
                return Doku("menu", 48, 48, (x, y) => Bant(x, 9f, 39f) * Mathf.Max(Bant(y, 11f, 16f), Mathf.Max(Bant(y, 21.5f, 26.5f), Bant(y, 32f, 37f))));
            case Simge.Kaydet:
                // onay işareti
                return Doku("onay", 48, 48, (x, y) =>
                {
                    var p = new Vector2(x, y);
                    float d = Mathf.Min(Cizgi(p, new Vector2(9f, 25f), new Vector2(19f, 13f)), Cizgi(p, new Vector2(19f, 13f), new Vector2(40f, 36f)));
                    return Mathf.Clamp01(2.6f - d + 0.5f);
                });
            case Simge.Sifirla:
            {
                // açık halka (sağ üstte boşluk) + ucunda yukarı bakan ok başı
                var ok = new[] { new Vector2(31f, 27f), new Vector2(46f, 27f), new Vector2(38.5f, 38f) };
                return Doku("sifirla", 48, 48, (x, y) =>
                {
                    float dx = x - 24f, dy = y - 24f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aci = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                    float halka = Bant(r, 13.5f, 17.5f) * (aci > 20f && aci < 80f ? 0f : 1f);
                    return Mathf.Max(halka, Mathf.Clamp01(Mesafe(ok, new Vector2(x, y)) + 0.5f));
                });
            }
            default:
                return null;
        }
    }
}
