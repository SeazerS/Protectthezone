# -*- coding: utf-8 -*-
# 18.12 oyun simgesi (kullanici: "oyunun simgesini kendine ozgu olarak tasarla"): oyunun arayuz dili (pahli koyu levha, kemik beyazi,
# amber, kan kizili; gradyan / neon yok). Ortada sablon "Z" (bolge), capraz cizgisi jenerator simsegi; sag ust kosede levhayi yirtan
# uc pence izi (bolgeye saldiran zombiler). 4 kat buyuk cizilip kucultulur.
# python simge_uret.py <cikti.png> [<onizleme.png>]
import random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

N = 1024
K = 4
S = N * K
KEMIK = (236, 228, 208)
AMBER = (255, 176, 31)
AMBER_KOYU = (196, 120, 14)
KIZIL = (222, 72, 56)
KIZIL_KOYU = (96, 14, 12)
LEVHA = (17, 21, 27)
LEVHA_KENAR = (40, 46, 54)

def P(pts):
    return [(x * S, y * S) for x, y in pts]

def pahli(m, c):
    return [(m + c, m), (1 - m - c, m), (1 - m, m + c), (1 - m, 1 - m - c), (1 - m - c, 1 - m), (m + c, 1 - m), (m, 1 - m - c), (m, m + c)]

def maske(pts):
    im = Image.new("L", (S, S), 0)
    ImageDraw.Draw(im).polygon(P(pts), fill=255)
    return im

def pence(x0, y0, x1, y1, w):
    # sivri uclu, ortasi genis yirtik: uzun eksen boyunca ince-kalin-ince
    import math
    dx, dy = x1 - x0, y1 - y0
    L = math.hypot(dx, dy)
    ux, uy = dx / L, dy / L
    nx, ny = -uy, ux
    pts_a, pts_b = [], []
    for i in range(0, 21):
        t = i / 20
        k = math.sin(math.pi * t) ** 0.7 * (0.75 + 0.25 * t)
        cx, cy = x0 + dx * t, y0 + dy * t
        pts_a.append((cx + nx * w * k, cy + ny * w * k))
        pts_b.append((cx - nx * w * k * 0.55, cy - ny * w * k * 0.55))
    return pts_a + pts_b[::-1]

def uret():
    rnd = random.Random(1812)
    tuval = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # levha: pahli koyu, ince kenar; hafif doku (gren)
    levha_m = maske(pahli(0.035, 0.15))
    gren = Image.effect_noise((S // 8, S // 8), 22).resize((S, S), Image.BICUBIC)
    levha = Image.new("RGB", (S, S), LEVHA)
    levha = ImageChops.add(levha, Image.merge("RGB", [gren.point(lambda v: max(0, v - 118) // 6)] * 3))
    kenar_m = ImageChops.subtract(levha_m, maske(pahli(0.052, 0.143)))
    levha.paste(LEVHA_KENAR, (0, 0), kenar_m)
    # ic amber cizgi (arayuz levhalarindaki aksan)
    ic_m = ImageChops.subtract(maske(pahli(0.085, 0.128)), maske(pahli(0.097, 0.123)))
    levha.paste(AMBER_KOYU, (0, 0), ic_m)

    # pence izleri: sag ust kosede levhada derin yarik (koyu kizil ic, kizil kenar); Z'ye degmez. uzunluklar farkli (dogal)
    izler = [(0.625, 0.025, 0.975, 0.355, 0.034), (0.578, 0.068, 0.930, 0.398, 0.031), (0.722, 0.300, 0.885, 0.452, 0.026)]
    yarik = Image.new("L", (S, S), 0); kenar = Image.new("L", (S, S), 0)
    dy_, dk = ImageDraw.Draw(yarik), ImageDraw.Draw(kenar)
    for x0, y0, x1, y1, w in izler:
        dk.polygon(P(pence(x0, y0, x1, y1, w)), fill=255)
        dy_.polygon(P(pence(x0 + 0.006, y0 + 0.006, x1 - 0.008, y1 - 0.008, w * 0.55)), fill=255)
    kenar = ImageChops.multiply(kenar, levha_m)
    yarik = ImageChops.multiply(yarik, levha_m)
    levha.paste(KIZIL, (0, 0), kenar)
    levha.paste(KIZIL_KOYU, (0, 0), yarik)
    levha_alfa = levha_m
    tuval.paste(levha, (0, 0), levha_alfa)

    # sablon Z: ust / alt cubuk kemik beyazi, capraz amber simsek (cubuklardan sablon araligiyla ayri), dik inen gercek Z capraz
    z = Image.new("L", (S, S), 0); dz = ImageDraw.Draw(z)
    dz.polygon(P([(0.245, 0.215), (0.700, 0.215), (0.700, 0.325), (0.245, 0.325)]), fill=255)
    dz.polygon(P([(0.300, 0.675), (0.755, 0.675), (0.755, 0.785), (0.300, 0.785)]), fill=255)
    simsek = Image.new("L", (S, S), 0); ds = ImageDraw.Draw(simsek)
    # iki paralelkenar: ust parca sag ustten inip sola, alt parca biraz sagdan baslayip sol alta; aradaki basamak simsek kirigi
    ds.polygon(P([(0.555, 0.348), (0.700, 0.348), (0.525, 0.540), (0.380, 0.540)]), fill=255)
    ds.polygon(P([(0.475, 0.462), (0.645, 0.462), (0.445, 0.652), (0.300, 0.652)]), fill=255)
    simsek_m = simsek
    # golge (levhaya oturan boya: hafif koyu kenar, parlama degil)
    golge = ImageChops.lighter(z, simsek).filter(ImageFilter.GaussianBlur(K * 6))
    tuval.paste((0, 0, 0, 255), (0, 0), golge.point(lambda v: int(v * 0.45)))
    tuval.paste(KEMIK + (255,), (0, 0), z)
    # cubuklarin alt kenari koyu kemik (pah)
    zpah = ImageChops.subtract(z, z.transform(z.size, Image.AFFINE, (1, 0, 0, 0, 1, K * 9)))
    tuval.paste((176, 166, 144, 255), (0, 0), zpah)
    tuval.paste(AMBER + (255,), (0, 0), simsek_m)
    # simsegin alt kenari koyu amber (pah)
    pah = ImageChops.subtract(simsek_m, simsek_m.transform(simsek_m.size, Image.AFFINE, (1, 0, 0, 0, 1, K * 10)))
    tuval.paste(AMBER_KOYU + (255,), (0, 0), pah)
    # levha disi saydam kalsin
    a = tuval.getchannel("A")
    tuval.putalpha(ImageChops.multiply(a, levha_alfa))
    return tuval.resize((N, N), Image.LANCZOS)

def onizleme(im, yol):
    boy = [256, 128, 64, 48, 32, 24, 16]
    W = 40 + sum(b + 30 for b in boy) + 300
    H = 2 * (300 + 40)
    sayfa = Image.new("RGB", (W, H), (32, 32, 34))
    for satir, zemin in enumerate([(32, 32, 34), (240, 240, 240)]):
        y0 = satir * 340 + 20
        ImageDraw.Draw(sayfa).rectangle([0, y0 - 20, W, y0 + 320], fill=zemin)
        sayfa.paste(im.resize((300, 300), Image.LANCZOS), (20, y0), im.resize((300, 300), Image.LANCZOS))
        x = 350
        for b in boy:
            k = im.resize((b, b), Image.LANCZOS)
            sayfa.paste(k, (x, y0 + 300 - b), k)
            x += b + 30
    sayfa.save(yol)

if __name__ == "__main__":
    im = uret()
    im.save(sys.argv[1])
    if len(sys.argv) > 2:
        onizleme(im, sys.argv[2])
    print("tamam", im.size)
