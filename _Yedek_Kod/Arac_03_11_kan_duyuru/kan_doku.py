import os, sys, math
import numpy as np
from PIL import Image

# zombi mermi yarasi, kan akintisi, zemin / duvar lekesi, damla ve sis dokulari
cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
rng = np.random.default_rng(23)


def gurultu(n, dusuk, yuksek=None, tohum=0):
    r = np.random.default_rng(tohum)
    f = np.fft.fft2(r.standard_normal((n, n)))
    fy = np.fft.fftfreq(n)[:, None] * n
    fx = np.fft.fftfreq(n)[None, :] * n
    k = np.sqrt(fx * fx + fy * fy)
    filt = np.exp(-(k / dusuk) ** 2)
    if yuksek is not None: filt *= 1 - np.exp(-(k / yuksek) ** 2)
    g = np.real(np.fft.ifft2(f * filt))
    return (g - g.mean()) / (g.std() + 1e-9)


def acisal(n, tohum, harm=7, guc=0.3):
    # acıya göre yarıçap bozulması (düzgün daire olmasın)
    r = np.random.default_rng(tohum)
    yy, xx = np.mgrid[0:n, 0:n]
    th = np.arctan2(yy - n / 2, xx - n / 2)
    b = np.zeros_like(th)
    for h in range(2, harm + 2):
        b += r.normal(0, 1) / h * np.cos(h * th + r.uniform(0, 6.28))
    return 1 + guc * b / (np.abs(b).max() + 1e-9)


def yumusak(x, a, b):
    t = np.clip((x - a) / (b - a + 1e-9), 0, 1)
    return t * t * (3 - 2 * t)


def ustune(alt, ust):
    # alt / ust: RGBA float, normal alfa karışımı
    a = ust[..., 3:4]
    rgb = ust[..., :3] * a + alt[..., :3] * alt[..., 3:4] * (1 - a)
    aa = a + alt[..., 3:4] * (1 - a)
    out = np.concatenate([rgb / np.maximum(aa, 1e-6), aa], -1)
    return out


def katman(renk, alfa):
    n = alfa.shape
    r = np.zeros(n + (4,), np.float32)
    r[..., 0], r[..., 1], r[..., 2] = renk[0], renk[1], renk[2]
    r[..., 3] = np.clip(alfa, 0, 1)
    return r


def yara(n, tohum, buyuk):
    yy, xx = np.mgrid[0:n, 0:n]
    c = n / 2
    d = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / n
    g1 = gurultu(n, 14, 2, tohum)
    g2 = gurultu(n, 45, 10, tohum + 1)
    s = 1.45 if buyuk else 1.0
    rd = d / acisal(n, tohum, 8, 0.35 if buyuk else 0.22)
    hole, ring, halo = 0.035 * s, 0.085 * s, 0.30 * s
    img = katman((0, 0, 0), np.zeros((n, n)))
    # kan emmiş hale
    lek = gurultu(n, 9, 1.5, tohum + 7)
    ha = (1 - yumusak(rd * (1 - 0.18 * lek), ring * 0.8, halo)) ** 1.1 * 0.95
    img = ustune(img, katman((0.20, 0.012, 0.01), ha))
    # taze, ıslak kırmızı iç hale
    ta = (1 - yumusak(rd * (1 - 0.12 * lek), ring * 0.9, halo * 0.6)) * 0.9
    img = ustune(img, katman((0.42, 0.03, 0.02), ta))
    # yırtık et halkası
    ra = 1 - yumusak(rd, ring * 0.85, np.maximum(ring * 1.05 + 0.01 * g2, ring * 0.9))
    et = np.stack([0.40 + 0.08 * g2, 0.045 + 0.015 * g2, 0.035 + 0.01 * g2], -1)
    et = np.clip(et, 0, 1)
    img = ustune(img, np.concatenate([et, ra[..., None]], -1))
    # içe doğru koyulaşma ve delik
    ia = 1 - yumusak(rd, hole * 0.9, hole * 2.0)
    img = ustune(img, katman((0.10, 0.005, 0.005), ia * 0.9))
    img = ustune(img, katman((0.02, 0.0, 0.0), 1 - yumusak(rd, hole * 0.65, hole * 1.0)))
    # ince sıçrama noktaları
    for _ in range(int(rng.integers(10, 20))):
        ang = rng.uniform(0, 6.28)
        rr = rng.uniform(halo * 0.75, halo * 1.4) * n
        px, py = c + math.cos(ang) * rr, c + math.sin(ang) * rr
        rad = rng.uniform(1.5, 5.0) * (n / 256)
        dd = np.sqrt((xx - px) ** 2 + (yy - py) ** 2)
        img = ustune(img, katman((0.30, 0.02, 0.015), (1 - yumusak(dd, rad * 0.6, rad)) * 0.9))
    yuk = -1.0 * (1 - yumusak(rd, hole * 0.7, hole * 1.6)) + 0.45 * np.exp(-((rd - ring) / (ring * 0.25)) ** 2) + 0.08 * g2
    return img, yuk


def akinti(w, h, tohum):
    r = np.random.default_rng(tohum)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    img = katman((0, 0, 0), np.zeros((h, w)))
    yuk = np.zeros((h, w), np.float32)
    for k in range(r.integers(1, 3)):
        x0 = w / 2 + r.uniform(-w * 0.12, w * 0.12)
        boy = r.uniform(0.5, 0.82) * h
        g0 = r.uniform(0.11, 0.17) * w
        faz, gen = r.uniform(0, 6), r.uniform(1.5, 5.0)
        t = np.clip(yy / boy, 0, 1)
        merkez = x0 + np.sin(yy / h * 9 + faz) * gen + (yy / h) * r.uniform(-6, 6)
        gen_y = g0 * (1 - 0.55 * t) * (1 + 0.15 * np.sin(yy * 0.07 + faz))
        dx = np.abs(xx - merkez)
        ic = (yy < boy) * (1 - yumusak(dx, gen_y * 0.75, gen_y))
        # uçta damla
        dy = yy - boy
        damla_r = g0 * 0.85
        dd = np.sqrt((xx - (x0 + np.sin(boy / h * 9 + faz) * gen)) ** 2 + (dy * 0.85) ** 2)
        da = 1 - yumusak(dd, damla_r * 0.7, damla_r)
        a = np.clip(np.maximum(ic, da), 0, 1) * 0.95
        renk = np.stack([0.26 + 0.18 * np.exp(-(dx / (gen_y * 0.35 + 1e-3)) ** 2), np.full_like(dx, 0.018), np.full_like(dx, 0.014)], -1)
        img = ustune(img, np.concatenate([renk, a[..., None]], -1))
        yuk = np.maximum(yuk, a * (1 - (dx / (gen_y + 1e-3)) ** 2).clip(0, 1) * 0.6)
    # üst kenar yaraya karışsın
    img[..., 3] *= yumusak(yy, 0, h * 0.04)
    return img, yuk


def normal_haritasi(yuk, guc):
    gx = (np.roll(yuk, -1, 1) - np.roll(yuk, 1, 1)) * 0.5
    gy = (np.roll(yuk, -1, 0) - np.roll(yuk, 1, 0)) * 0.5
    nx, ny, nz = -gx * guc, gy * guc, np.ones_like(yuk)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    return np.stack([nx / l * 0.5 + 0.5, ny / l * 0.5 + 0.5, nz / l * 0.5 + 0.5], -1)


def kaydet(a, ad, mod="RGBA"):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), mod).save(os.path.join(cikti, ad))


# ---- yara atlası: 4x2 yara (256) -> 1024x512; akıntılar ayrı: 8 şerit (128x512) -> 1024x512
atlas = np.zeros((512, 1024, 4), np.float32)
yukA = np.zeros((512, 1024), np.float32)
for i in range(8):
    c, r = i % 4, i // 4
    img, yk = yara(256, 100 + i, i >= 6)
    atlas[r * 256:(r + 1) * 256, c * 256:(c + 1) * 256] = img
    yukA[r * 256:(r + 1) * 256, c * 256:(c + 1) * 256] = yk
bos = atlas[..., 3] < 0.01
atlas[bos, 0], atlas[bos, 1], atlas[bos, 2] = 0.15, 0.01, 0.01
kaydet(atlas, "kan_yara.png")
kaydet(normal_haritasi(yukA, 5.0), "kan_yara_n.png", "RGB")
ak = np.zeros((512, 1024, 4), np.float32)
yukK = np.zeros((512, 1024), np.float32)
for i in range(8):
    img, yk = akinti(128, 512, 200 + i)
    ak[:, i * 128:(i + 1) * 128] = img
    yukK[:, i * 128:(i + 1) * 128] = yk
# en alt satırlar boş kalsın (uzarken taban satırı tekrar ediliyor)
ak[-6:, :, 3] = 0
ak[:, :, 3] *= 1
bos = ak[..., 3] < 0.01
ak[bos, 0], ak[bos, 1], ak[bos, 2] = 0.15, 0.01, 0.01
kaydet(ak, "kan_akinti.png")
kaydet(normal_haritasi(yukK, 4.0), "kan_akinti_n.png", "RGB")
# ---- zemin / duvar lekesi: 2x2 (512)
M = 512
leke = np.zeros((1024, 1024, 4), np.float32)
for i in range(4):
    yy, xx = np.mgrid[0:M, 0:M].astype(np.float32)
    c = M / 2
    d = np.sqrt((xx - c) ** 2 + (yy - c) ** 2) / M
    rd = d / (acisal(M, 300 + i, 14, 0.22) * (1 + 0.06 * gurultu(M, 6, 1, 320 + i)))
    g = gurultu(M, 30, 4, 310 + i)
    havuz = 1 - yumusak(rd, 0.13 + 0.03 * i % 2, 0.15 + 0.03 * i % 2)
    img = katman((0.30, 0.016, 0.012), havuz * 0.94)
    # yön boyunca uzun damlalar
    yon = rng.uniform(0, 6.28)
    for _ in range(int(rng.integers(18, 34))):
        ang = yon + rng.normal(0, 0.7)
        rr = rng.uniform(0.16, 0.44) * M
        px, py = c + math.cos(ang) * rr, c + math.sin(ang) * rr
        rad = rng.uniform(2.5, 9) * (1 - rr / M)
        ux, uy = math.cos(ang), math.sin(ang)
        along = (xx - px) * ux + (yy - py) * uy
        across = -(xx - px) * uy + (yy - py) * ux
        uzun = rng.uniform(1.5, 3.5)
        dd = np.sqrt((along / uzun) ** 2 + across ** 2)
        img = ustune(img, katman((0.27, 0.014, 0.011), (1 - yumusak(dd, rad * 0.7, rad)) * 0.92))
    img[..., 0] = np.clip(img[..., 0] * (0.85 + 0.15 * g), 0, 1)
    cy, cx = (i // 2) * M, (i % 2) * M
    leke[cy:cy + M, cx:cx + M] = img
bos = leke[..., 3] < 0.01
leke[bos, 0], leke[bos, 1], leke[bos, 2] = 0.15, 0.01, 0.01
kaydet(leke, "kan_leke.png")

# ---- parçacık: damla ve sis
n = 64
yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
d = np.sqrt((xx - n / 2 + 0.5) ** 2 + (yy - n / 2 + 0.5) ** 2) / (n / 2)
a = 1 - yumusak(d, 0.6, 0.95)
parlak = np.exp(-(((xx - n * 0.38) ** 2 + (yy - n * 0.36) ** 2) / (n * 0.07) ** 2)) * 0.5
damla = np.stack([np.full_like(d, 0.55) + parlak, np.full_like(d, 0.05) + parlak * 0.4, np.full_like(d, 0.04) + parlak * 0.35, a], -1)
kaydet(damla, "kan_damla.png")
n = 128
yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
d = np.sqrt((xx - n / 2) ** 2 + (yy - n / 2) ** 2) / (n / 2)
g = gurultu(n, 10, 2, 400)
a = (1 - yumusak(d, 0.1, 1.0)) ** 1.6 * np.clip(0.75 + 0.35 * g, 0, 1)
sis = np.stack([np.full_like(d, 1.0), np.full_like(d, 1.0), np.full_like(d, 1.0), a], -1)
kaydet(sis, "kan_sis.png")
print("tamam")
