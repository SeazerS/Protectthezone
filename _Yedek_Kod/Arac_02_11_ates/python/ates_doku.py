import sys, os
import numpy as np
from PIL import Image

# ates_doku.py <ParticlePack Textures klasoru> <cikti klasoru (Assets/Images/Efekt)>
# alev kare dizilerinin alt kenarini yumusatir (yuzeye degdigi yerde kesik cizgi olmasin), kor / yanik / kivilcim dokularini uretir
kaynak, hedef = sys.argv[1], sys.argv[2]
rng = np.random.default_rng(7)


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def kaydet(a, ad):
    a = np.clip(a, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(hedef, ad), optimize=True)
    print(ad, a.shape)


def alev(dosya, ad, nx, ny, alt, yan):
    im = np.array(Image.open(os.path.join(kaynak, dosya))).astype(np.float32) / 255.0
    H, W = im.shape[:2]
    ch, cw = H // ny, W // nx
    fy = (ch - 1 - np.arange(ch)) / (ch - 1)          # hucre icinde 0 = alt kenar
    fx = np.minimum(np.arange(cw), cw - 1 - np.arange(cw)) / (cw - 1)
    maske = np.outer(ss(0.0, alt, fy), ss(0.0, yan, fx))
    im[..., 3] *= np.tile(maske, (ny, nx))
    kaydet(im, ad)


# ---------------------------------------------------------------- worley hucreleri (kor parcalari)
def worley(n, hucre, tohum, bukul=None):
    r = np.random.default_rng(tohum)
    nokta = r.random((hucre, hucre, 2)) * 0.8 + 0.1
    isi = r.random((hucre, hucre))
    y, x = np.mgrid[0:n, 0:n] / n * hucre
    if bukul is not None:
        x = x + bukul[0]; y = y + bukul[1]
    cx, cy = np.floor(x).astype(int), np.floor(y).astype(int)
    f1 = np.full((n, n), 9.0); f2 = np.full((n, n), 9.0); h = np.zeros((n, n))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            ix, iy = cx + dx, cy + dy
            jx, jy = ix % hucre, iy % hucre
            px = ix + nokta[jy, jx, 0]
            py = iy + nokta[jy, jx, 1]
            d = np.sqrt((px - x) ** 2 + (py - y) ** 2)
            yeni1 = d < f1
            f2 = np.where(yeni1, f1, np.minimum(f2, d))
            h = np.where(yeni1, isi[jy, jx], h)
            f1 = np.where(yeni1, d, f1)
    return f1, f2, h


def gurultu(n, olcek, tohum, oktav=4):
    r = np.random.default_rng(tohum)
    top = np.zeros((n, n)); g = 1.0; tg = 0
    for o in range(oktav):
        k = int(olcek * 2 ** o)
        a = r.random((k + 1, k + 1))
        img = Image.fromarray((a * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        top += np.array(img) / 255.0 * g
        tg += g; g *= 0.5
    return top / tg


def kor(n=512):
    g = gurultu(n, 6, 11)
    ince = gurultu(n, 24, 12, 3)
    ince2 = gurultu(n, 14, 13, 3)
    # parcalar duzgun petek olmasin: koordinatlari gurultuyle bukerek worley
    bx = (gurultu(n, 5, 14) - 0.5) * 2.2
    by = (gurultu(n, 5, 15) - 0.5) * 2.2
    f1, f2, h = worley(n, 11, 3, (bx, by))
    _, _, h2 = worley(n, 11, 4, (bx, by))
    yv, xv = np.mgrid[0:n, 0:n] / n
    r = np.sqrt((xv - 0.5) ** 2 + (yv - 0.5) ** 2) * 2
    kenar = f2 - f1
    # sadece bazi bolgelerin catlaklari kizgin
    catlak = (1 - ss(0.0, 0.09, kenar)) * ss(0.38, 0.62, g)
    # bazi parcalarin tamami icten yanar, kenari biraz daha koyu
    sicak = ss(0.62, 0.92, h) * (0.45 + 0.55 * ince) * ss(0.0, 0.14, kenar)
    # parca yuzeyinde ince kizil yariklar
    sirt = 1 - np.abs(2 * ince2 - 1)
    capak = ss(0.86, 0.97, sirt) * ss(0.2, 0.6, h)
    e = np.maximum(catlak * (0.5 + 0.5 * ince), np.maximum(sicak * 0.85, capak * 0.55))
    e *= 1 - 0.7 * ss(0.72, 1.0, r)                           # duvara dogru soguk
    # renk rampasi: koyu kirmizi -> turuncu -> sari
    E = np.zeros((n, n, 4)); E[..., 3] = 1
    k1 = np.array([0.32, 0.02, 0.0]); k2 = np.array([1.0, 0.3, 0.03]); k3 = np.array([1.0, 0.7, 0.28])
    t1 = np.clip(e / 0.45, 0, 1)[..., None]; t2 = np.clip((e - 0.45) / 0.55, 0, 1)[..., None]
    E[..., :3] = np.where((e < 0.45)[..., None], k1 * t1, k2 + (k3 - k2) * t2)
    E[..., :3] *= ss(0.08, 0.3, e)[..., None]
    # albedo: komur karasi, soguk parcalarin ustunde kul
    kul = ss(0.5, 0.78, g) * (1 - ss(0.35, 0.65, h)) * (1 - ss(0.0, 0.6, catlak)) * (0.6 + 0.4 * ince)
    A = np.zeros((n, n, 4)); A[..., 3] = 1
    komur = 0.02 + 0.04 * h2 + 0.025 * ince
    A[..., 0] = komur + kul * 0.3; A[..., 1] = komur * 0.92 + kul * 0.29; A[..., 2] = komur * 0.85 + kul * 0.27
    A[..., :3] = A[..., :3] * (1 - e[..., None] * 0.6) + np.array([0.18, 0.06, 0.02]) * e[..., None] * 0.6
    kaydet(A, "ates_kor_renk.png")
    kaydet(E, "ates_kor_isima.png")


def yanik(n=256):
    yv, xv = np.mgrid[0:n, 0:n] / n
    r = np.sqrt((xv - 0.5) ** 2 + (yv - 0.5) ** 2) * 2
    g = gurultu(n, 5, 21)
    a = (1 - ss(0.3, 1.0, r + (g - 0.5) * 0.55)) * (0.7 + 0.3 * g)
    Y = np.zeros((n, n, 4))
    Y[..., 0] = 0.06 + 0.05 * g; Y[..., 1] = 0.05 + 0.04 * g; Y[..., 2] = 0.045 + 0.035 * g; Y[..., 3] = a
    kaydet(Y, "ates_yanik.png")


def yuvarlak(n, us, ad, carp=1.0):
    yv, xv = (np.mgrid[0:n, 0:n] + 0.5) / n
    r = np.clip(np.sqrt((xv - 0.5) ** 2 + (yv - 0.5) ** 2) * 2, 0, 1)
    D = np.ones((n, n, 4)); D[..., 3] = np.clip((1 - r) ** us * carp, 0, 1)
    kaydet(D, ad)


alev("LargeFlame01.tif", "ates_alev.png", 8, 8, 0.2, 0.04)
alev("MedumFlame02.tif", "ates_alev_taban.png", 8, 8, 0.28, 0.05)
kor()
yanik()
yuvarlak(32, 1.6, "ates_kivilcim.png", 1.4)
