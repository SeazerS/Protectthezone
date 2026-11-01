# Kursun izi dokulari (RGBA, duz alfa): beton / metal / ahsap, her biri 2x2 = 4 varyant (512x512).
# Kullanim: iz_doku.py <hedef_klasor>
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

hedef = sys.argv[1]
os.makedirs(hedef, exist_ok=True)
rng = np.random.default_rng(30102026)
N = 256


def gurultu(boyut, olcek, tohum):
    # basit deger gurultusu: dusuk cozunurluklu rastgele izgara, bikubik buyutme
    g = np.random.default_rng(tohum).random((olcek, olcek))
    img = Image.fromarray((g * 255).astype(np.uint8)).resize((boyut, boyut), Image.BICUBIC)
    return np.asarray(img).astype(float) / 255.0


def koordinat():
    y, x = np.mgrid[0:N, 0:N].astype(float)
    u, v = (x - N / 2 + 0.5) / (N / 2), (y - N / 2 + 0.5) / (N / 2)
    return u, v, np.sqrt(u * u + v * v), np.arctan2(v, u)


def yaricap_bozulmasi(a, tohum, kuvvet):
    g = np.random.default_rng(tohum)
    s = np.zeros_like(a)
    for k in (2, 3, 5, 7):
        s += np.sin(k * a + g.uniform(0, 6.28)) * g.uniform(0.4, 1.0) / k
    return 1.0 + kuvvet * s


def ciz_catlaklar(alfa_img, renk_img, adet, uzunluk, a0, r0, tohum, renk, alfa, kalinlik=1):
    g = np.random.default_rng(tohum)
    d = ImageDraw.Draw(alfa_img); c = ImageDraw.Draw(renk_img)
    for i in range(adet):
        a = g.uniform(0, 2 * math.pi) if a0 is None else a0 + g.uniform(-0.5, 0.5)
        r = r0
        x, y = N / 2 + math.cos(a) * r, N / 2 + math.sin(a) * r
        uz = g.uniform(0.4, 1.0) * uzunluk * N / 2
        adim = 5
        for s in range(int(uz / adim)):
            a += g.uniform(-0.35, 0.35)
            x2, y2 = x + math.cos(a) * adim, y + math.sin(a) * adim
            k = max(1, int(kalinlik * (1 - s * adim / uz)))
            d.line([(x, y), (x2, y2)], fill=int(alfa * 255), width=k)
            c.line([(x, y), (x2, y2)], fill=tuple(int(v * 255) for v in renk), width=k)
            x, y = x2, y2


def beton(tohum):
    u, v, r, a = koordinat()
    boz = yaricap_bozulmasi(a, tohum, 0.35)
    r0 = 0.085
    delik = np.clip((r0 * boz - r) / 0.02 + 0.5, 0, 1)
    krater = np.clip((r0 * 1.9 * boz - r) / 0.04 + 0.5, 0, 1) * (1 - delik)
    hale_r = 0.36
    gur = gurultu(N, 12, tohum + 1) * 0.6 + gurultu(N, 40, tohum + 2) * 0.4
    hale = np.clip(1 - r / hale_r, 0, 1) ** 1.3 * np.clip(gur * 1.5 - 0.2, 0, 1) * 0.7
    renk = np.zeros((N, N, 3)); alfa = np.zeros((N, N))
    # acik gri-bej toz / dokuntu halesi
    renk[:] = np.array([0.70, 0.67, 0.62]); alfa = hale
    # krater: koyu kahve-gri
    k_renk = np.array([0.20, 0.18, 0.16])
    renk = renk * (1 - krater[..., None]) + k_renk * krater[..., None]
    alfa = np.maximum(alfa, krater * 0.92)
    d_renk = np.array([0.02, 0.02, 0.02])
    renk = renk * (1 - delik[..., None]) + d_renk * delik[..., None]
    alfa = np.maximum(alfa, delik)
    ar = Image.fromarray((alfa * 255).astype(np.uint8)); rr = Image.fromarray((renk * 255).astype(np.uint8), 'RGB')
    ciz_catlaklar(ar, rr, 5 + tohum % 4, 0.52, None, r0 * N / 2 * 1.1, tohum + 3, (0.10, 0.09, 0.08), 0.62, 2)
    # kucuk parcalar
    g = np.random.default_rng(tohum + 4); d = ImageDraw.Draw(ar); c = ImageDraw.Draw(rr)
    for i in range(14):
        a2 = g.uniform(0, 6.28); rr2 = g.uniform(0.15, 0.4) * N / 2
        x, y = N / 2 + math.cos(a2) * rr2, N / 2 + math.sin(a2) * rr2
        s = g.uniform(1.5, 3.5)
        d.ellipse([x - s, y - s, x + s, y + s], fill=200); c.ellipse([x - s, y - s, x + s, y + s], fill=(60, 56, 52))
    return np.asarray(rr).astype(float) / 255, np.asarray(ar).astype(float) / 255


def metal(tohum):
    u, v, r, a = koordinat()
    boz = yaricap_bozulmasi(a, tohum, 0.18)
    r0 = 0.06
    delik = np.clip((r0 * boz - r) / 0.012 + 0.5, 0, 1)
    jant = np.clip((r0 * 1.9 * boz - r) / 0.02 + 0.5, 0, 1) * (1 - delik)
    is_ = np.clip(1 - r / 0.34, 0, 1) ** 1.6 * (0.55 + 0.45 * gurultu(N, 10, tohum + 1))
    renk = np.zeros((N, N, 3)); alfa = np.zeros((N, N))
    renk[:] = np.array([0.05, 0.05, 0.05]); alfa = is_ * 0.55                       # is halesi
    renk = renk * (1 - jant[..., None]) + np.array([0.62, 0.62, 0.64]) * jant[..., None]
    alfa = np.maximum(alfa, jant * 0.95)                                         # parlak ezilmis kenar
    renk = renk * (1 - delik[..., None]) + np.array([0.015, 0.015, 0.015]) * delik[..., None]
    alfa = np.maximum(alfa, delik)
    ar = Image.fromarray((alfa * 255).astype(np.uint8)); rr = Image.fromarray((renk * 255).astype(np.uint8), 'RGB')
    ciz_catlaklar(ar, rr, 6, 0.3, None, r0 * N / 2 * 1.5, tohum + 3, (0.8, 0.8, 0.82), 0.55, 1)   # cizikler / catlak parilti
    return np.asarray(rr).astype(float) / 255, np.asarray(ar).astype(float) / 255


def ahsap(tohum):
    u, v, r, a = koordinat()
    boz = yaricap_bozulmasi(a, tohum, 0.3)
    r0 = 0.07
    delik = np.clip((r0 * boz - r) / 0.015 + 0.5, 0, 1)
    yan = np.clip((r0 * 1.8 * boz - r) / 0.03 + 0.5, 0, 1) * (1 - delik)
    renk = np.zeros((N, N, 3)); alfa = np.zeros((N, N))
    gur = gurultu(N, 14, tohum + 1)
    renk[:] = np.array([0.20, 0.12, 0.07]); alfa = np.clip(1 - r / 0.3, 0, 1) ** 1.4 * (0.4 + 0.6 * gur) * 0.55
    renk = renk * (1 - yan[..., None]) + np.array([0.12, 0.07, 0.04]) * yan[..., None]
    alfa = np.maximum(alfa, yan * 0.85)
    renk = renk * (1 - delik[..., None]) + np.array([0.02, 0.012, 0.008]) * delik[..., None]
    alfa = np.maximum(alfa, delik)
    ar = Image.fromarray((alfa * 255).astype(np.uint8)); rr = Image.fromarray((renk * 255).astype(np.uint8), 'RGB')
    # kiymik cizgileri: lif yonune (yatay) yakin, acik tahta rengi
    g2 = np.random.default_rng(tohum + 5); d = ImageDraw.Draw(ar); c = ImageDraw.Draw(rr)
    for i in range(16):
        a0 = (0 if g2.random() < 0.5 else math.pi) + g2.uniform(-0.45, 0.45)
        r1 = r0 * N / 2 * g2.uniform(0.9, 1.6); uz = g2.uniform(0.12, 0.4) * N / 2
        x1, y1 = N / 2 + math.cos(a0) * r1, N / 2 + math.sin(a0) * r1
        x2, y2 = x1 + math.cos(a0) * uz, y1 + math.sin(a0) * uz
        d.line([(x1, y1), (x2, y2)], fill=int(g2.uniform(150, 230)), width=int(g2.integers(1, 3)))
        c.line([(x1, y1), (x2, y2)], fill=(int(g2.uniform(170, 215)), int(g2.uniform(125, 160)), int(g2.uniform(80, 110))), width=int(g2.integers(1, 3)))
    return np.asarray(rr).astype(float) / 255, np.asarray(ar).astype(float) / 255


for ad, f in (('iz_beton', beton), ('iz_metal', metal), ('iz_ahsap', ahsap)):
    atlas = np.zeros((2 * N, 2 * N, 4), dtype=np.uint8)
    for k in range(4):
        rgb, a = f(100 + k * 17 + (7 if ad == 'iz_metal' else 13 if ad == 'iz_ahsap' else 0))
        # Unity UV (0,0) sol alt: dokunun ust satirlari goruntunun ustunde. 2x2: k -> (sutun, satir)
        s, c = k // 2, k % 2
        blok = np.dstack([(rgb * 255).astype(np.uint8), (np.clip(a, 0, 1) * 255).astype(np.uint8)])
        atlas[s * N:(s + 1) * N, c * N:(c + 1) * N] = blok
    img = Image.fromarray(atlas, 'RGBA')
    # kenarlarda saydam piksellerin rengi kirlenmesin: alfa 0 olan yerlerde rengi komsudan yay (bulanik kopya)
    bulanik = img.filter(ImageFilter.GaussianBlur(3))
    ra, ga, ba, aa = [np.asarray(b).astype(float) for b in img.split()]
    rb, gb, bb, ab = [np.asarray(b).astype(float) for b in bulanik.split()]
    m = (aa < 8)
    ra[m], ga[m], ba[m] = rb[m], gb[m], bb[m]
    out = Image.fromarray(np.dstack([ra, ga, ba, aa]).astype(np.uint8), 'RGBA')
    out.save(os.path.join(hedef, ad + '.png'))
    print(ad, out.size)
