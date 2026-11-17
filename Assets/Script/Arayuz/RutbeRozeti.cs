using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// rütbe rozeti: kalkan levha + şevronlar + yıldızlar; kademeye göre bronz / gümüş / altın / kızıl / efsane (menü, sicil, bitiş paneli).
// ÇAYLAK tek çizgi; BEKÇİ 1, NÖBETÇİ 2, AVCI 3 şevron; GAZİ / KOMUTAN / CELLAT AVCISI 3 şevron + 1 / 2 / 3 yıldız; EFSANE beyaz levha, altın yıldız, hale
public class RutbeRozeti : MonoBehaviour
{
    public int basamak = -1;
    float boy = 44f;
    Image hale;
    float haleTaban;
    readonly List<GameObject> parcalar = new List<GameObject>();

    public static RutbeRozeti Kur(Transform ust, int basamak, float boy, Vector2 konum, Vector2? capa = null)
    {
        var go = new GameObject("RutbeRozeti", typeof(RectTransform)) { layer = ust.gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(ust, false);
        rt.anchorMin = rt.anchorMax = capa ?? new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = new Vector2(boy * 0.86f, boy);
        var r = go.AddComponent<RutbeRozeti>();
        r.boy = boy;
        r.Ayarla(basamak);
        return r;
    }

    // kademe metali: 0-1 bronz, 2-3 gümüş, 4-5 altın, 6 kızıl, 7 efsane (beyaz)
    public static Color KademeRengi(int b)
    {
        if (b >= 7) return new Color32(0xF4, 0xF6, 0xFA, 0xFF);
        if (b >= 6) return new Color32(0xE0, 0x29, 0x4A, 0xFF);
        if (b >= 4) return new Color32(0xFF, 0xC8, 0x3D, 0xFF);
        if (b >= 2) return new Color32(0xC8, 0xD0, 0xD8, 0xFF);
        return new Color32(0xCD, 0x7F, 0x32, 0xFF);
    }

    public void Ayarla(int b)
    {
        b = Mathf.Clamp(b, 0, Rutbe.Basamaklar.Length - 1);
        if (b == basamak) return;
        basamak = b;
        foreach (var p in parcalar) if (p != null) UiYardim.Yok(p);
        parcalar.Clear();
        hale = null;
        Color metal = KademeRengi(b);
        Color koyu = Color.Lerp(metal, Color.black, 0.62f);
        koyu.a = 0.96f;
        float h = boy;

        // altın ve üstü: arkada sıcak hale (efsanede nefes alır)
        if (b >= 4)
        {
            haleTaban = b >= 7 ? 0.42f : 0.22f;
            hale = Resim("Hale", Yumusak(), new Color(metal.r, metal.g, metal.b, haleTaban), Vector2.zero, new Vector2(h * 2f, h * 2f));
        }
        Resim("Levha", Kalkan(false), koyu, Vector2.zero, new Vector2(h * 0.86f, h));
        Resim("Kenar", Kalkan(true), metal, Vector2.zero, new Vector2(h * 0.86f, h));
        Resim("IcKenar", Kalkan(true), new Color(metal.r, metal.g, metal.b, 0.3f), Vector2.zero, new Vector2(h * 0.7f, h * 0.82f));

        int sevron = Mathf.Min(3, b);
        int yildiz = Mathf.Clamp(b - 3, 0, 3);
        if (b == 0) Resim("Cizgi", Beyaz(), metal, new Vector2(0f, -h * 0.06f), new Vector2(h * 0.34f, h * 0.07f));
        float taban = yildiz > 0 ? -h * 0.36f : -h * 0.3f + (3 - sevron) * h * 0.07f;
        for (int i = 0; i < sevron; i++) Sevron(metal, taban + i * h * 0.14f, h);
        float yY = h * 0.22f;
        Color yildizRengi = b >= 7 ? new Color32(0xFF, 0xC8, 0x3D, 0xFF) : Color.Lerp(metal, Color.white, 0.25f);
        for (int i = 0; i < yildiz; i++)
        {
            float x = (i - (yildiz - 1) * 0.5f) * h * 0.25f;
            Resim("Yildiz" + i, Yildiz(), yildizRengi, new Vector2(x, yY), new Vector2(h * 0.22f, h * 0.22f));
        }
    }

    // ters V: tepesi üstte, iki kol
    void Sevron(Color c, float y, float h)
    {
        float kol = h * 0.3f, kalin = h * 0.07f, aci = 34f;
        float dx = kol * Mathf.Cos(aci * Mathf.Deg2Rad);
        var sol = Resim("SevronSol", Beyaz(), c, new Vector2(-dx * 0.5f, y), new Vector2(kol + kalin * 0.6f, kalin));
        sol.transform.localRotation = Quaternion.Euler(0f, 0f, aci);
        var sag = Resim("SevronSag", Beyaz(), c, new Vector2(dx * 0.5f, y), new Vector2(kol + kalin * 0.6f, kalin));
        sag.transform.localRotation = Quaternion.Euler(0f, 0f, -aci);
    }

    void LateUpdate()
    {
        if (hale == null) return;
        float t = Time.unscaledTime;
        Color c = hale.color;
        c.a = haleTaban * (basamak >= 7 ? 0.75f + 0.25f * Mathf.Sin(t * 2.2f) : 0.9f + 0.1f * Mathf.Sin(t * 1.6f));
        hale.color = c;
    }

    Image Resim(string ad, Sprite s, Color renk, Vector2 konum, Vector2 boyut)
    {
        var go = new GameObject(ad, typeof(RectTransform)) { layer = gameObject.layer };
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        var im = go.AddComponent<Image>();
        im.sprite = s;
        im.color = renk;
        im.raycastTarget = false;
        parcalar.Add(go);
        return im;
    }

    // ---------------------------------------------------------------- dokular (bir kez)
    static Sprite kalkanDolu, kalkanKenar, yildiz, yumusak, beyaz;

    static Sprite Beyaz()
    {
        if (beyaz != null) return beyaz;
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color32[16];
        for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px); tex.Apply();
        beyaz = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        return beyaz;
    }

    static Sprite Yumusak()
    {
        if (yumusak != null) return yumusak;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a * a * a));
            }
        tex.SetPixels32(px); tex.Apply();
        yumusak = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return yumusak;
    }

    // kalkan: üstü düz, köşeleri pahlı, altı sivri; kenar: 2 px'lik çerçeve
    static readonly Vector2[] KalkanNoktalari =
    {
        new Vector2(0.07f, 0.97f), new Vector2(0.93f, 0.97f), new Vector2(0.93f, 0.52f), new Vector2(0.5f, 0.03f), new Vector2(0.07f, 0.52f),
    };

    static Sprite Kalkan(bool kenar)
    {
        if (kenar && kalkanKenar != null) return kalkanKenar;
        if (!kenar && kalkanDolu != null) return kalkanDolu;
        const int W = 56, H = 64;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[W * H];
        var ic = Kucult(KalkanNoktalari, 0.09f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float a = 0f;
                for (int sy = 0; sy < 3; sy++)
                    for (int sx = 0; sx < 3; sx++)
                    {
                        var p = new Vector2((x + (sx + 0.5f) / 3f) / W, (y + (sy + 0.5f) / 3f) / H);
                        bool dis = Icinde(KalkanNoktalari, p), icte = Icinde(ic, p);
                        if (kenar ? dis && !icte : dis) a += 1f / 9f;
                    }
                px[y * W + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
        tex.SetPixels32(px); tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
        if (kenar) kalkanKenar = s; else kalkanDolu = s;
        return s;
    }

    // beş köşeli yıldız
    static Sprite Yildiz()
    {
        if (yildiz != null) return yildiz;
        const int n = 40;
        var noktalar = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = i % 2 == 0 ? 0.48f : 0.2f, a = (90f + i * 36f) * Mathf.Deg2Rad;
            noktalar[i] = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = 0f;
                for (int sy = 0; sy < 3; sy++)
                    for (int sx = 0; sx < 3; sx++)
                        if (Icinde(noktalar, new Vector2((x + (sx + 0.5f) / 3f) / n, (y + (sy + 0.5f) / 3f) / n))) a += 1f / 9f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * a));
            }
        tex.SetPixels32(px); tex.Apply();
        yildiz = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return yildiz;
    }

    static Vector2[] Kucult(Vector2[] p, float pay)
    {
        var merkez = Vector2.zero;
        foreach (var v in p) merkez += v;
        merkez /= p.Length;
        var k = new Vector2[p.Length];
        for (int i = 0; i < p.Length; i++) k[i] = merkez + (p[i] - merkez) * (1f - pay);
        return k;
    }

    static bool Icinde(Vector2[] poly, Vector2 p)
    {
        bool ic = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) ic = !ic;
        }
        return ic;
    }
}
