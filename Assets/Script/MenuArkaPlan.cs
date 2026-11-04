using UnityEngine;
using UnityEngine.UI;

// ana menü arka planını canlandırır: ateş parıltısı, dönen uyarı lambaları, yükselen kıvılcım, düşen kül,
// sürüklenen duman, uzakta patlama ışığı, fareyle hafif kayma. Noktalar menu_arkaplan.png'ye göre (0-1, sol alt)
public class MenuArkaPlan : MonoBehaviour
{
    static readonly Vector2 Ates = new Vector2(0.612f, 0.505f);
    static readonly Vector2[] Lambalar = { new Vector2(0.538f, 0.438f), new Vector2(0.946f, 0.437f) };
    // sağdaki duvar lambası arada bir bozuk gibi titrer
    static readonly Vector2 BozukLamba = new Vector2(0.96f, 0.663f);

    const int KivilcimSayisi = 42, KulSayisi = 26;

    RectTransform ap, kok;
    Image atesIsigi, yerIsigi, uzakFlas, bozuk;
    Image[] lamba, parlama;
    RawImage duman1, duman2;
    Parca[] kivilcim, kul;
    float sonrakiFlas, flas, bozukBitis;
    Vector2 paralaks, paralaksHiz;

    struct Parca { public RectTransform rt; public Image im; public Vector2 konum, hiz; public float omur, yas, boy, faz; }

    static Sprite yuvarlak, kor;
    static Texture2D dumanDoku;

    public static void Kur(RectTransform arkaPlan)
    {
        if (arkaPlan == null || arkaPlan.GetComponentInChildren<MenuArkaPlan>() != null) return;
        var go = new GameObject("Canlandirma", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(arkaPlan, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        // her kare oynayan parçalar menünün geri kalanını yeniden kurdurmasın
        go.AddComponent<Canvas>();
        go.AddComponent<MenuArkaPlan>().Hazirla(arkaPlan, rt);
    }

    void Hazirla(RectTransform arkaPlan, RectTransform kok)
    {
        ap = arkaPlan;
        this.kok = kok;
        if (yuvarlak == null) yuvarlak = YuvarlakSprite();
        if (kor == null) kor = YuvarlakSprite(true);
        if (dumanDoku == null) dumanDoku = DumanDokusu();

        duman1 = Duman("DumanUzak", new Vector2(0f, 0.36f), new Vector2(1f, 0.86f), new Color(0.62f, 0.68f, 0.8f, 0.10f));
        yerIsigi = Isik("AtesYer", new Vector2(Ates.x, 0.37f), 0.2f, 0.45f, new Color(1f, 0.45f, 0.14f, 0f));
        atesIsigi = Isik("AtesParilti", Ates, 0.2f, 1f, new Color(1f, 0.55f, 0.18f, 0f));
        uzakFlas = Isik("UzakFlas", new Vector2(0.66f, 0.58f), 0.55f, 0.5f, new Color(1f, 0.6f, 0.3f, 0f));
        lamba = new Image[Lambalar.Length];
        parlama = new Image[Lambalar.Length];
        for (int i = 0; i < Lambalar.Length; i++)
        {
            parlama[i] = Isik("LambaCizgi" + i, Lambalar[i], 0.09f, 0.07f, new Color(1f, 0.8f, 0.25f, 0f));
            lamba[i] = Isik("Lamba" + i, Lambalar[i], 0.035f, 1f, new Color(1f, 0.82f, 0.3f, 0f));
        }
        bozuk = Isik("BozukLamba", BozukLamba, 0.04f, 1f, new Color(0.85f, 0.9f, 1f, 0f));
        duman2 = Duman("DumanYer", new Vector2(0f, -0.02f), new Vector2(1f, 0.4f), new Color(0.5f, 0.55f, 0.66f, 0.09f));

        kivilcim = new Parca[KivilcimSayisi];
        for (int i = 0; i < kivilcim.Length; i++) { kivilcim[i] = YeniParca("Kivilcim"); KivilcimDogur(ref kivilcim[i], true); }
        kul = new Parca[KulSayisi];
        for (int i = 0; i < kul.Length; i++) { kul[i] = YeniParca("Kul"); KulDogur(ref kul[i], true); }
        sonrakiFlas = Time.time + Random.Range(3f, 6f);
    }

    Vector2 Boyut => kok.rect.size;

    Image Isik(string ad, Vector2 merkez, float yaricap, float basiklik, Color renk)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(kok, false);
        // yarıçap ekran yüksekliğine göre, genişlik oranla düzeltilir
        float en = yaricap * 1080f / 1920f;
        rt.anchorMin = merkez - new Vector2(en, yaricap * basiklik);
        rt.anchorMax = merkez + new Vector2(en, yaricap * basiklik);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = yuvarlak;
        im.color = renk;
        im.raycastTarget = false;
        return im;
    }

    RawImage Duman(string ad, Vector2 alt, Vector2 ust, Color renk)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(kok, false);
        rt.anchorMin = alt;
        rt.anchorMax = ust;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var ri = rt.gameObject.AddComponent<RawImage>();
        ri.texture = dumanDoku;
        ri.color = renk;
        ri.raycastTarget = false;
        ri.uvRect = new Rect(Random.value, 0f, 1.6f, 1f);
        return ri;
    }

    Parca YeniParca(string ad)
    {
        var rt = new GameObject(ad, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(kok, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = kor;
        im.raycastTarget = false;
        return new Parca { rt = rt, im = im };
    }

    // ateşten yükselir, rüzgârla sağa kayar
    void KivilcimDogur(ref Parca p, bool ilk)
    {
        Vector2 b = Boyut;
        p.konum = new Vector2(Ates.x * b.x + Random.Range(-85f, 85f), Ates.y * b.y + Random.Range(-30f, 35f));
        p.hiz = new Vector2(Random.Range(5f, 45f), Random.Range(50f, 130f));
        p.omur = Random.Range(1.6f, 4.2f);
        p.yas = ilk ? Random.Range(0f, p.omur) : 0f;
        p.boy = Random.Range(5f, 12f);
        p.faz = Random.Range(0f, 10f);
        p.im.color = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.45f), Random.value);
        if (ilk) p.konum += p.hiz * p.yas;
    }

    // bütün ekrana yavaşça yağan gri kül
    void KulDogur(ref Parca p, bool ilk)
    {
        Vector2 b = Boyut;
        p.konum = new Vector2(Random.Range(-0.1f, 1f) * b.x, ilk ? Random.Range(0f, 1f) * b.y : b.y + 10f);
        p.hiz = new Vector2(Random.Range(8f, 28f), -Random.Range(14f, 34f));
        p.omur = (p.konum.y + 20f) / -p.hiz.y;
        p.yas = 0f;
        p.boy = Random.Range(2.5f, 6f);
        p.faz = Random.Range(0f, 10f);
        float g = Random.Range(0.55f, 0.8f);
        p.im.color = new Color(g, g * 0.97f, g * 0.94f, 0f);
    }

    void Update()
    {
        float t = Time.time, dt = Mathf.Min(Time.deltaTime, 0.05f);

        // ateş: hızlı titreme + yavaş nefes
        float titre = Mathf.PerlinNoise(t * 7f, 0.3f) * 0.6f + Mathf.PerlinNoise(t * 1.3f, 5.1f) * 0.4f;
        SetA(atesIsigi, 0.12f + 0.22f * titre + flas * 0.15f);
        SetA(yerIsigi, 0.06f + 0.12f * titre + flas * 0.1f);

        // dönen uyarı lambası: keskin parlama turu
        for (int i = 0; i < lamba.Length; i++)
        {
            float donus = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t * 2f * Mathf.PI * 0.85f + i * 2.1f)), 6f);
            SetA(lamba[i], 0.2f + 0.65f * donus);
            SetA(parlama[i], 0.45f * donus);
        }

        // bozuk lamba: çoğu zaman yanık, arada kısa kesilmeler
        if (t > bozukBitis + Random.Range(2.5f, 7f) && Random.value < 0.02f) bozukBitis = t + Random.Range(0.2f, 0.7f);
        bool kesik = t < bozukBitis && Mathf.PerlinNoise(t * 30f, 1.7f) > 0.45f;
        SetA(bozuk, kesik ? 0.02f : 0.22f + 0.06f * Mathf.PerlinNoise(t * 4f, 9f));

        // sürünün arkasında uzak patlama
        if (t >= sonrakiFlas) { flas = 1f; sonrakiFlas = t + Random.Range(7f, 14f); }
        flas = Mathf.MoveTowards(flas, 0f, dt * 1.6f);
        SetA(uzakFlas, 0.3f * flas * flas);

        // duman iki katmanda ters hızla sürüklenir
        Rect u1 = duman1.uvRect; u1.x += dt * 0.012f; duman1.uvRect = u1;
        Rect u2 = duman2.uvRect; u2.x -= dt * 0.007f; duman2.uvRect = u2;
        SetA(duman1, 0.09f + 0.03f * Mathf.Sin(t * 0.21f));

        Vector2 b = Boyut;
        for (int i = 0; i < kivilcim.Length; i++)
        {
            ref Parca p = ref kivilcim[i];
            p.yas += dt;
            if (p.yas >= p.omur) KivilcimDogur(ref p, false);
            float k = p.yas / p.omur;
            p.hiz.y *= 1f - 0.25f * dt;
            p.konum += (p.hiz + new Vector2(Mathf.Sin(t * 3f + p.faz) * 18f, 0f)) * dt;
            float a = Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 1.6f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 9f, p.faz));
            Ciz(ref p, p.boy * (1f - 0.5f * k), a);
        }
        for (int i = 0; i < kul.Length; i++)
        {
            ref Parca p = ref kul[i];
            p.yas += dt;
            p.konum += (p.hiz + new Vector2(Mathf.Sin(t * 0.8f + p.faz) * 10f, 0f)) * dt;
            if (p.konum.y < -20f || p.konum.x > b.x + 20f) { KulDogur(ref p, false); continue; }
            Ciz(ref p, p.boy, Mathf.Clamp01(p.yas * 0.8f) * 0.35f);
        }
    }

    // AnaMenu.Update kaydırmayı yazdıktan sonra fareyle kayma eklenir
    void LateUpdate()
    {
        Vector2 fare = new Vector2(Input.mousePosition.x / Mathf.Max(1f, Screen.width), Input.mousePosition.y / Mathf.Max(1f, Screen.height));
        Vector2 hedef = (new Vector2(0.5f, 0.5f) - new Vector2(Mathf.Clamp01(fare.x), Mathf.Clamp01(fare.y))) * new Vector2(28f, 16f);
        paralaks = Vector2.SmoothDamp(paralaks, hedef, ref paralaksHiz, 0.45f, Mathf.Infinity, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        ap.anchoredPosition += paralaks;
    }

    static void Ciz(ref Parca p, float boy, float a)
    {
        p.rt.anchoredPosition = p.konum;
        p.rt.sizeDelta = new Vector2(boy, boy);
        Color c = p.im.color;
        c.a = a;
        p.im.color = c;
    }

    static void SetA(Graphic g, float a)
    {
        Color c = g.color;
        c.a = Mathf.Clamp01(a);
        g.color = c;
    }

    // yumuşak kenarlı daire; sert olanı küçük parçacıkta görünsün diye dolu
    static Sprite YuvarlakSprite(bool sert = false)
    {
        int n = sert ? 32 : 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "MenuIsik" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                a = sert ? Mathf.Sqrt(a) : a * a;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    // yatayda kendini tekrarlayan duman (değer gürültüsü, 5 kat)
    static Texture2D DumanDokusu()
    {
        const int W = 256, H = 128;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "MenuDuman" };
        var px = new Color32[W * H];
        var rnd = new System.Random(7);
        var izgara = new float[64 * 64];
        for (int i = 0; i < izgara.Length; i++) izgara[i] = (float)rnd.NextDouble();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (float)x / W, v = (float)y / H, toplam = 0f, gen = 0.5f;
                for (int o = 0, f = 4; o < 5; o++, f *= 2, gen *= 0.5f) toplam += Gurultu(u * f, v * f * 0.5f, f, izgara) * gen;
                // üstte ve altta söner, bant yumuşak dursun
                float kenar = Mathf.Sin(v * Mathf.PI);
                float a = Mathf.Clamp01((toplam - 0.32f) * 2.2f) * kenar;
                px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    static float Gurultu(float x, float y, int periyot, float[] izgara)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float D(int i, int j) => izgara[(((j % 64) + 64) % 64) * 64 + ((i % periyot) + periyot) % periyot];
        return Mathf.Lerp(Mathf.Lerp(D(x0, y0), D(x0 + 1, y0), fx), Mathf.Lerp(D(x0, y0 + 1), D(x0 + 1, y0 + 1), fx), fy);
    }
}
