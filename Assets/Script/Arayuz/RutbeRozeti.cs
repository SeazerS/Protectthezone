using UnityEngine;
using UnityEngine.UI;

// rütbe rozeti (25.11 akşam yeniden): her basamak bir kez dokuya çizilir (kenarı yumuşak işaretli uzaklık), damgalı metal nişan:
// kalkan, koyu zemin, oyulmuş iç çizgi, şevronlar. Kademe büyüdükçe çevresi zenginleşir: bronz sade, gümüş çift çerçeve, altın defne dalları
// + kalkanın üstünde yıldız, kızıl çapraz cellat baltaları + üç yıldız, efsane kemik kalkan + tam altın defne + büyük yıldız.
// Hale / ışıltı yok (şablon dili). Kilitli basamak koyu silüet; terfide damga gibi iner (Damga).
public class RutbeRozeti : MonoBehaviour
{
    public int basamak = -1;
    Image resim;
    bool kilitli;
    float damgaBas = -1f, damgaGecikme;

    // dokunun eni / boyu (kalkan oranı)
    const int W = 128, H = 148;
    public const float En = W / (float)H;

    public static RutbeRozeti Kur(Transform ust, int basamak, float boy, Vector2 konum, Vector2? capa = null)
    {
        var go = new GameObject("RutbeRozeti", typeof(RectTransform)) { layer = ust.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa ?? new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(boy * En, boy);
        var r = go.AddComponent<RutbeRozeti>();
        r.resim = go.AddComponent<Image>();
        r.resim.raycastTarget = false;
        r.resim.preserveAspect = true;
        r.Ayarla(basamak);
        return r;
    }

    // kademe metali: 0-1 bronz, 2-3 gümüş, 4-5 altın, 6 kızıl, 7 efsane (kemik); yazılar da bu renkte
    public static Color KademeRengi(int b)
    {
        if (b >= 7) return new Color32(236, 228, 208, 255);
        if (b >= 6) return new Color32(210, 68, 56, 255);
        if (b >= 4) return new Color32(224, 176, 78, 255);
        if (b >= 2) return new Color32(184, 192, 200, 255);
        return new Color32(190, 122, 68, 255);
    }

    public void Ayarla(int b)
    {
        b = Mathf.Clamp(b, 0, Rutbe.Basamaklar.Length - 1);
        if (b == basamak) return;
        basamak = b;
        Boya();
    }

    // henüz kazanılmamış basamak: aynı nişan soluk gri metal (biçimi görünsün, hedef olsun)
    public void Kilitle(bool k)
    {
        if (kilitli == k) return;
        kilitli = k;
        Boya();
    }

    void Boya()
    {
        if (resim == null || basamak < 0) return;
        Doku(basamak);
        resim.sprite = kilitli ? griDokular[basamak] : dokular[basamak];
        resim.color = kilitli ? new Color(1f, 1f, 1f, 0.7f) : Color.white;
    }

    // terfi: büyükten çarparak iner, bir kez sekip oturur (zaman durmuşken de)
    public void Damga(float gecikme = 0f)
    {
        damgaBas = Time.unscaledTime;
        damgaGecikme = gecikme;
        transform.localScale = Vector3.zero;
    }

    void LateUpdate()
    {
        if (damgaBas < 0f) return;
        float t = Time.unscaledTime - damgaBas - damgaGecikme;
        if (t < 0f) return;
        const float inis = 0.2f;
        float s;
        if (t < inis) { float p = t / inis; s = Mathf.Lerp(1.8f, 1f, p * p); }
        else
        {
            float u = t - inis;
            s = 1f - 0.07f * Mathf.Exp(-u * 9f) * Mathf.Sin(u * 34f);
            if (u > 0.7f) { s = 1f; damgaBas = -1f; }
        }
        transform.localScale = new Vector3(s, s, 1f);
        if (!kilitli) resim.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / (inis * 0.6f)));
    }

    // ---------------------------------------------------------------- doku (basamak başına bir kez)
    static readonly Sprite[] dokular = new Sprite[8], griDokular = new Sprite[8];
    static readonly Color Kontur = new Color32(9, 10, 12, 235);
    static readonly Color Altin = new Color32(224, 176, 78, 255);

    static Sprite Doku(int b)
    {
        if (dokular[b] != null && griDokular[b] != null) return dokular[b];
        var c = new Cizim(W, H);
        Color metal = KademeRengi(b);
        Color zemin = Color.Lerp(metal, new Color(0.05f, 0.055f, 0.06f), 0.84f); zemin.a = 1f;
        bool ust = b >= 4;
        float cx = 64f, cy = ust ? 70f : 75f, gen = ust ? 80f : 106f, yuk = ust ? 98f : 130f;

        // kalkanın arkası
        if (b == 4 || b == 5)
        {
            Color dal = Color.Lerp(metal, Color.black, 0.1f); dal.a = 1f;
            Defne(c, 64f, 68f, 50f, 266f, 156f, 4, dal, 15f, 6.4f);
            Defne(c, 64f, 68f, 50f, 274f, 384f, 4, dal, 15f, 6.4f);
        }
        if (b == 6)
        {
            Balta(c, 100f, 12f, 22f, 116f, false);
            Balta(c, 28f, 12f, 106f, 116f, true);
        }
        if (b == 7)
        {
            Defne(c, 64f, 68f, 52f, 266f, 118f, 6, Altin, 16f, 6.8f);
            Defne(c, 64f, 68f, 52f, 274f, 422f, 6, Altin, 16f, 6.8f);
        }

        // kalkan: kontur, metal kenar, ince parlak çizgi, koyu zemin, oyulmuş iç çizgi (gümüş / efsane çift çerçeve)
        var ks = c.Alan(Kalkan(cx, cy, gen, yuk), 4f);
        c.Boya(ks, Kontur, -2.4f);
        c.Boya(ks, metal);
        c.Boya(ks, new Color(1f, 1f, 1f, 70f / 255f), 1.2f, 1.1f);
        float kenar = gen * 0.075f;
        c.Boya(ks, zemin, kenar);
        bool cift = b == 2 || b == 3 || b == 7;
        c.Boya(ks, new Color(metal.r, metal.g, metal.b, cift ? 1f : 0.45f), kenar + 3.4f, cift ? 2f : 1.3f);

        // amblem: çaylak tek çizgi, sonra 1-3 şevron
        Color em = b == 7 ? Altin : metal;
        if (b == 0) c.Cokgen(Dortgen(cx, cy + yuk * 0.06f, gen * 0.46f, gen * 0.11f, 0f), em);
        else
        {
            int n = Mathf.Min(3, b);
            float w = gen * 0.64f, h = gen * 0.2f, t = gen * (ust ? 0.12f : 0.11f), st = gen * (ust ? 0.19f : 0.175f);
            float boy = h + t + (n - 1) * st;
            float tepe = cy + boy / 2f + yuk * (ust ? 0.08f : 0.05f);
            for (int i = 0; i < n; i++) c.Cokgen(Sevron(cx, tepe - i * st, w, h, t), em);
        }

        // yıldızlar kalkanın üstünde (subay nişanı gibi): GAZİ 1, KOMUTAN 2, CELLAT AVCISI 3, EFSANE tek büyük altın
        if (ust)
        {
            int ns = b == 5 ? 2 : b == 6 ? 3 : 1;
            float r = b == 7 ? 12.5f : ns == 1 ? 10f : 9f;
            Color yr = b == 7 ? Altin : Color.Lerp(metal, Color.white, 0.15f); yr.a = 1f;
            for (int i = 0; i < ns; i++)
            {
                var ys = Yildiz(cx + (i - (ns - 1) * 0.5f) * 22f, b == 7 ? 133f : 133.5f, r);
                c.Cokgen(ys, Kontur, -2f);
                c.Cokgen(ys, yr);
            }
        }

        dokular[b] = Sprite.Create(c.Doku(false), new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        dokular[b].name = dokular[b].texture.name = "Rutbe_" + b;
        griDokular[b] = Sprite.Create(c.Doku(true), new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        griDokular[b].name = griDokular[b].texture.name = "Rutbe_" + b + "_Kilitli";
        return dokular[b];
    }

    // defne dalı: a0'dan (alt) a1'e yay; yapraklar dala teğet, uca doğru küçülür, iki yana dönüşümlü
    static void Defne(Cizim c, float ox, float oy, float r, float a0, float a1, int yaprak, Color renk, float boy, float en)
    {
        float yon = a1 > a0 ? 1f : -1f;
        var sap = Yay(ox, oy, r, 2.6f, a0, a1, 20);
        c.Cokgen(sap, Kontur, -1.5f);
        var yapraklar = new Vector2[yaprak][];
        for (int i = 0; i < yaprak; i++)
        {
            float t = (i + 0.6f) / yaprak;
            float a = (a0 + (a1 - a0) * t) * Mathf.Deg2Rad;
            float teg = a * Mathf.Rad2Deg + 90f * yon;
            float k = 1f - 0.3f * t;
            float yan = i % 2 == 0 ? -1f : 1f;
            float rr = r + yan * en * 0.75f * k;
            yapraklar[i] = Elips(ox + Mathf.Cos(a) * rr, oy + Mathf.Sin(a) * rr, boy * 0.5f * k, en * 0.5f * k, teg - yan * 32f * yon, 16);
        }
        foreach (var y in yapraklar) c.Cokgen(y, Kontur, -1.4f);
        c.Cokgen(sap, renk);
        foreach (var y in yapraklar) c.Cokgen(y, renk);
    }

    // cellat baltası: sap (x0,y0) alttan (x1,y1) üste; kavisli ağız üst uçta dışa bakar
    static void Balta(Cizim c, float x0, float y0, float x1, float y1, bool sag)
    {
        float dx = x1 - x0, dy = y1 - y0, L = Mathf.Sqrt(dx * dx + dy * dy);
        var u = new Vector2(dx / L, dy / L);
        var n = sag ? new Vector2(u.y, -u.x) : new Vector2(-u.y, u.x);
        var sap = Dortgen((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, L, 5.5f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
        var hb = new Vector2(x1, y1) - u * 12f;
        var boyun = new[] { hb - u * 8f - n * 3f, hb + u * 8f - n * 3f, hb + u * 6f + n * 9f, hb - u * 6f + n * 9f };
        Vector2 u1 = hb + u * 15f + n * 21f, u0 = hb - u * 15f + n * 21f, kont = hb + n * 29f;
        var egri = Bez(u1, kont, u0, 12);
        var agiz = new Vector2[egri.Length + 3];
        agiz[0] = hb + u * 6f + n * 8f;
        agiz[1] = u1;
        for (int i = 0; i < egri.Length; i++) agiz[2 + i] = egri[i];
        agiz[agiz.Length - 1] = hb - u * 6f + n * 8f;
        c.Cokgen(sap, Kontur, -1.8f);
        c.Cokgen(boyun, Kontur, -1.8f);
        c.Cokgen(agiz, Kontur, -1.8f);
        c.Cokgen(sap, new Color32(96, 70, 46, 255));
        c.Cokgen(boyun, new Color32(150, 156, 164, 255));
        c.Cokgen(agiz, new Color32(178, 184, 192, 255));
        // bilenmiş kenar
        c.Cokgen(agiz, new Color32(236, 238, 240, 210), 1.6f, 1.4f);
    }

    // ---------------------------------------------------------------- şekiller (doku pikseli, y yukarı)
    static Vector2[] Bez(Vector2 p0, Vector2 k, Vector2 p1, int n)
    {
        var o = new Vector2[n];
        for (int i = 1; i <= n; i++)
        {
            float t = i / (float)n, a = 1f - t;
            o[i - 1] = a * a * p0 + 2f * a * t * k + t * t * p1;
        }
        return o;
    }

    // kalkan: üstü düz, köşeleri pahlı, kenarlar ortadan aşağı kavisle sivri uca iner
    static Vector2[] Kalkan(float cx, float cy, float gen, float yuk)
    {
        float L = cx - gen / 2f, R = cx + gen / 2f, T = cy + yuk / 2f, B = cy - yuk / 2f;
        float pah = gen * 0.1f, omuz = T - yuk * 0.4f;
        var sagEgri = Bez(new Vector2(R, omuz), new Vector2(R, B + yuk * 0.2f), new Vector2(cx, B), 12);
        var solEgri = Bez(new Vector2(cx, B), new Vector2(L, B + yuk * 0.2f), new Vector2(L, omuz), 12);
        var p = new System.Collections.Generic.List<Vector2>(32)
        {
            new Vector2(L + pah, T), new Vector2(R - pah, T), new Vector2(R, T - pah), new Vector2(R, omuz)
        };
        p.AddRange(sagEgri);
        p.AddRange(solEgri);
        p.Add(new Vector2(L, T - pah));
        return p.ToArray();
    }

    // tepesi yukarı şevron (dikey kalınlık)
    static Vector2[] Sevron(float cx, float tepe, float gen, float yuk, float kalin) => new[]
    {
        new Vector2(cx, tepe), new Vector2(cx + gen / 2f, tepe - yuk), new Vector2(cx + gen / 2f, tepe - yuk - kalin),
        new Vector2(cx, tepe - kalin), new Vector2(cx - gen / 2f, tepe - yuk - kalin), new Vector2(cx - gen / 2f, tepe - yuk),
    };

    static Vector2[] Yildiz(float cx, float cy, float r)
    {
        var p = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = (90f + i * 36f) * Mathf.Deg2Rad, rr = i % 2 == 0 ? r : r * 0.42f;
            p[i] = new Vector2(cx + Mathf.Cos(a) * rr, cy + Mathf.Sin(a) * rr);
        }
        return p;
    }

    static Vector2[] Elips(float cx, float cy, float rx, float ry, float aci, int n)
    {
        float co = Mathf.Cos(aci * Mathf.Deg2Rad), si = Mathf.Sin(aci * Mathf.Deg2Rad);
        var p = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = 2f * Mathf.PI * i / n, x = Mathf.Cos(a) * rx, y = Mathf.Sin(a) * ry;
            p[i] = new Vector2(cx + x * co - y * si, cy + x * si + y * co);
        }
        return p;
    }

    static Vector2[] Dortgen(float cx, float cy, float w, float h, float aci)
    {
        float co = Mathf.Cos(aci * Mathf.Deg2Rad), si = Mathf.Sin(aci * Mathf.Deg2Rad);
        var k = new[] { new Vector2(-w / 2f, -h / 2f), new Vector2(w / 2f, -h / 2f), new Vector2(w / 2f, h / 2f), new Vector2(-w / 2f, h / 2f) };
        for (int i = 0; i < 4; i++) k[i] = new Vector2(cx + k[i].x * co - k[i].y * si, cy + k[i].x * si + k[i].y * co);
        return k;
    }

    // yay şeridi (dal sapı)
    static Vector2[] Yay(float ox, float oy, float r, float kalin, float a0, float a1, int n)
    {
        var p = new Vector2[(n + 1) * 2];
        for (int i = 0; i <= n; i++)
        {
            float a = (a0 + (a1 - a0) * i / n) * Mathf.Deg2Rad;
            p[i] = new Vector2(ox + Mathf.Cos(a) * (r + kalin / 2f), oy + Mathf.Sin(a) * (r + kalin / 2f));
            p[p.Length - 1 - i] = new Vector2(ox + Mathf.Cos(a) * (r - kalin / 2f), oy + Mathf.Sin(a) * (r - kalin / 2f));
        }
        return p;
    }

    // ---------------------------------------------------------------- küçük çizici: işaretli uzaklıkla kenar yumuşatma, "üstüne koy" karışımı
    sealed class Cizim
    {
        readonly int w, h;
        readonly Color[] px;

        public sealed class Uzaklik { public int x0, y0, x1, y1; public float[] d; }

        public Cizim(int w, int h) { this.w = w; this.h = h; px = new Color[w * h]; }

        public void Cokgen(Vector2[] p, Color c, float icPay = 0f, float halka = 0f) => Boya(Alan(p, Mathf.Max(0f, -icPay) + halka + 2f), c, icPay, halka);

        // çokgenin (pay kadar genişletilmiş) kutusundaki piksellerin işaretli uzaklığı (içeride eksi)
        public Uzaklik Alan(Vector2[] p, float pay)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var v in p) { minX = Mathf.Min(minX, v.x); minY = Mathf.Min(minY, v.y); maxX = Mathf.Max(maxX, v.x); maxY = Mathf.Max(maxY, v.y); }
            var u = new Uzaklik
            {
                x0 = Mathf.Max(0, Mathf.FloorToInt(minX - pay)), y0 = Mathf.Max(0, Mathf.FloorToInt(minY - pay)),
                x1 = Mathf.Min(w - 1, Mathf.CeilToInt(maxX + pay)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(maxY + pay)),
            };
            if (u.x1 < u.x0 || u.y1 < u.y0) { u.d = new float[0]; u.x1 = u.x0 - 1; return u; }
            u.d = new float[(u.x1 - u.x0 + 1) * (u.y1 - u.y0 + 1)];
            int k = 0;
            for (int y = u.y0; y <= u.y1; y++)
                for (int x = u.x0; x <= u.x1; x++)
                    u.d[k++] = Isaretli(p, x + 0.5f, y + 0.5f);
            return u;
        }

        static float Isaretli(Vector2[] p, float qx, float qy)
        {
            float d = float.MaxValue;
            bool ic = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                float ax = p[j].x, ay = p[j].y, ex = p[i].x - ax, ey = p[i].y - ay, wx = qx - ax, wy = qy - ay;
                float ee = ex * ex + ey * ey;
                float t = ee > 1e-9f ? Mathf.Clamp01((wx * ex + wy * ey) / ee) : 0f;
                float dx = wx - ex * t, dy = wy - ey * t;
                d = Mathf.Min(d, dx * dx + dy * dy);
                if ((ay > qy) != (p[i].y > qy) && qx < ex * (qy - ay) / ey + ax) ic = !ic;
            }
            d = Mathf.Sqrt(d);
            return ic ? -d : d;
        }

        // icPay > 0 içeri kaydırır (çerçeve), < 0 dışarı taşırır (kontur); halka > 0 yalnız o kalınlıkta şerit
        public void Boya(Uzaklik u, Color c, float icPay = 0f, float halka = 0f)
        {
            int k = 0;
            for (int y = u.y0; y <= u.y1; y++)
                for (int x = u.x0; x <= u.x1; x++, k++)
                {
                    float dd = u.d[k] + icPay;
                    float a = halka > 0f ? Mathf.Clamp01(halka * 0.5f + 0.5f - Mathf.Abs(dd)) : Mathf.Clamp01(0.5f - dd);
                    if (a > 0f) Koy(y * w + x, c, a);
                }
        }

        void Koy(int i, Color c, float a)
        {
            a *= c.a;
            Color d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 1e-5f) return;
            float kc = a / oa, kd = d.a * (1f - a) / oa;
            px[i] = new Color(c.r * kc + d.r * kd, c.g * kc + d.g * kd, c.b * kc + d.b * kd, oa);
        }

        // gri: parlaklık sıkıştırılmış soğuk çelik (kilitli basamak)
        public Texture2D Doku(bool gri)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            if (!gri) t.SetPixels(px);
            else
            {
                var g = new Color[px.Length];
                for (int i = 0; i < px.Length; i++)
                {
                    Color p = px[i];
                    float v = 0.14f + (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) * 0.5f;
                    g[i] = new Color(v * 0.96f, v * 0.99f, v * 1.04f, p.a);
                }
                t.SetPixels(g);
            }
            t.Apply(true, true);
            return t;
        }
    }
}
