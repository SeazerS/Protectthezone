import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

cikti = sys.argv[1]
font_yolu = sys.argv[2]
os.makedirs(cikti, exist_ok=True)
N = 1024
rng = np.random.default_rng(31)


def gurultu(n, dusuk, yuksek=None, ax=1.0, ay=1.0, tohum=None):
    """FFT ile filtrelenmis beyaz gurultu: kendiliginden dosenebilir. dusuk/yuksek = frekans bandi (dongu/doku)."""
    r = np.random.default_rng(tohum) if tohum is not None else rng
    w = r.standard_normal((n, n))
    f = np.fft.fft2(w)
    fy = np.fft.fftfreq(n)[:, None] * n * ay
    fx = np.fft.fftfreq(n)[None, :] * n * ax
    k = np.sqrt(fx * fx + fy * fy)
    filt = np.exp(-(k / dusuk) ** 2)
    if yuksek is not None:
        filt = filt * (1 - np.exp(-(k / yuksek) ** 2))
    g = np.real(np.fft.ifft2(f * filt))
    g -= g.mean()
    g /= (g.std() + 1e-9)
    return g


def kaydet(a, ad, mod="RGB"):
    a = np.clip(a, 0, 1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), mod).save(os.path.join(cikti, ad))


def sarmal_cizgi(ciz, p0, p1, renk, kalinlik):
    # dosenebilir olsun: 9 kaydirmayla ciz
    for dx in (-N, 0, N):
        for dy in (-N, 0, N):
            ciz.line([(p0[0] + dx, p0[1] + dy), (p1[0] + dx, p1[1] + dy)], fill=renk, width=kalinlik)


# ---------------------------------------------------------------- boya (notr acik gri, malzeme rengiyle boyanir)
dusuk = gurultu(N, 6, tohum=1)
orta = gurultu(N, 40, 12, tohum=2)
ince = gurultu(N, 300, 120, tohum=3)
# dikey akinti: x'te dar, y'de uzun
akinti = gurultu(N, 60, 4, ax=1.0, ay=9.0, tohum=4)
akinti2 = gurultu(N, 18, 2, ax=1.0, ay=6.0, tohum=5)

# kirik boya (pas) lekeleri
kirik_g = gurultu(N, 45, 10, tohum=6) + 0.35 * gurultu(N, 200, 60, tohum=7)
kirik = np.clip((kirik_g - 2.75) * 2.5, 0, 1)
kirik_kenar = np.clip((kirik_g - 2.45) * 2.5, 0, 1) - kirik

# cizikler
cz = Image.new("L", (N, N), 0)
ciz = ImageDraw.Draw(cz)
for i in range(130):
    x, y = rng.uniform(0, N, 2)
    aci = rng.normal(0.15, 0.6) if rng.random() < 0.6 else rng.uniform(0, math.pi)
    L = rng.uniform(8, 70)
    p1 = (x + math.cos(aci) * L, y + math.sin(aci) * L)
    sarmal_cizgi(ciz, (x, y), p1, int(rng.uniform(90, 255)), 1)
for i in range(18):
    x, y = rng.uniform(0, N, 2)
    aci = rng.uniform(0, math.pi)
    L = rng.uniform(60, 200)
    sarmal_cizgi(ciz, (x, y), (x + math.cos(aci) * L, y + math.sin(aci) * L), int(rng.uniform(120, 220)), 2)
cizik = np.asarray(cz, dtype=np.float32) / 255.0

boya = 0.74 + 0.035 * dusuk + 0.015 * orta + 0.008 * ince
kir = np.clip(0.5 + 0.5 * akinti, 0, 1) ** 4.0 * 0.11 + np.clip(akinti2 - 0.8, 0, None) * 0.03
boya = boya * (1 - kir)
pas = np.stack([0.30 + 0.05 * orta, 0.17 + 0.03 * orta, 0.10 + 0.02 * orta], -1)
astar = np.stack([0.40, 0.40, 0.38], -1) * np.ones((N, N, 1))
renk = np.stack([boya, boya, boya * 0.985], -1)
renk = renk * (1 - kirik_kenar[..., None] * 0.6) + astar * (kirik_kenar[..., None] * 0.6)
renk = renk * (1 - kirik[..., None]) + pas * kirik[..., None]
renk = renk * (1 - cizik[..., None] * 0.25) + 0.86 * cizik[..., None] * 0.25
# pas sizintisi: kirigin altina dogru (y artarken asagi)
siz = np.zeros((N, N), np.float32)
k = kirik.copy()
for s in range(1, 70):
    siz = np.maximum(siz, np.roll(k, s, axis=0) * (1 - s / 70.0) ** 1.5)
siz = np.asarray(Image.fromarray((siz * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255.0
siz *= np.clip(0.5 + 0.5 * gurultu(N, 80, 10, ax=1, ay=4, tohum=8), 0, 1)
renk = renk * (1 - siz[..., None] * 0.4) + pas * siz[..., None] * 0.4
kaydet(renk, "trafo_boya_d.png")

# normal: yukseklik = boya kalinligi - kirik - cizik + portakal kabugu
yuk = 0.6 * ince * 0.02 + 0.03 * orta * 0.2 - kirik * 0.5 - kirik_kenar * 0.15 - cizik * 0.25 + 0.15 * dusuk * 0.05
gx = (np.roll(yuk, -1, 1) - np.roll(yuk, 1, 1)) * 0.5
gy = (np.roll(yuk, -1, 0) - np.roll(yuk, 1, 0)) * 0.5
guc = 6.0
nx, ny, nz = -gx * guc, gy * guc, np.ones_like(yuk)
l = np.sqrt(nx * nx + ny * ny + nz * nz)
kaydet(np.stack([nx / l * 0.5 + 0.5, ny / l * 0.5 + 0.5, nz / l * 0.5 + 0.5], -1), "trafo_boya_n.png")

# metallic (R) + puruzsuzluk (A)
metal = np.clip(cizik * 0.8 + kirik_kenar * 0.25, 0, 1)
puruz = 0.40 + 0.05 * orta - kir * 0.55 + cizik * 0.2 - kirik * 0.28 - siz * 0.15
ms = np.stack([metal, np.ones_like(metal), np.zeros_like(metal), np.clip(puruz, 0.05, 0.9)], -1)
kaydet(ms, "trafo_boya_ms.png", "RGBA")


# ---------------------------------------------------------------- etiketler: 1024x512 atlas
W, H = 1024, 512
atlas = Image.new("RGB", (W, H), (200, 200, 200))
d = ImageDraw.Draw(atlas)


def F(boy):
    return ImageFont.truetype(font_yolu, boy)


def yazi_orta(d, cx, y, metin, font, renk):
    w = d.textlength(metin, font=font)
    d.text((cx - w / 2, y), metin, font=font, fill=renk)


# sol 512x512: TEHLIKE levhasi (beyaz zemin, kirmizi bant, sari-siyah ucgen, simsek)
d.rectangle([0, 0, 511, 511], fill=(236, 234, 226))
d.rectangle([10, 10, 501, 501], outline=(30, 30, 30), width=6)
d.rectangle([22, 22, 489, 112], fill=(196, 28, 24))
yazi_orta(d, 256, 30, "TEHLİKE", F(66), (250, 250, 250))
ucgen = [(256, 140), (420, 400), (92, 400)]
d.polygon(ucgen, fill=(20, 20, 20))
ic = [(256, 172), (392, 384), (120, 384)]
d.polygon(ic, fill=(250, 196, 18))
simsek = [(270, 205), (222, 300), (256, 300), (232, 370), (300, 268), (264, 268), (292, 205)]
d.polygon(simsek, fill=(18, 18, 18))
yazi_orta(d, 256, 414, "YÜKSEK GERİLİM", F(50), (20, 20, 20))
yazi_orta(d, 256, 466, "ÖLÜM TEHLİKESİ", F(26), (196, 28, 24))

# sag ust 512x256: isim plakasi (firca metal)
pl = gurultu(256, 200, 40, ax=0.08, ay=1.0, tohum=11)[:, :256]
pl_img = np.clip(0.62 + 0.05 * np.tile(pl, (1, 2))[:256, :512], 0, 1)
atlas.paste(Image.fromarray((np.stack([pl_img, pl_img, pl_img * 0.97], -1) * 255).astype(np.uint8)), (512, 0))
d.rectangle([520, 8, 1015, 247], outline=(40, 40, 40), width=4)
for (bx, by) in [(536, 24), (999, 24), (536, 231), (999, 231)]:
    d.ellipse([bx - 7, by - 7, bx + 7, by + 7], fill=(90, 90, 90), outline=(30, 30, 30))
d.text((560, 26), "DAĞITIM TRAFOSU", font=F(36), fill=(25, 25, 25))
d.line([(560, 72), (980, 72)], fill=(40, 40, 40), width=3)
satirlar = [("GÜÇ", "1000 kVA"), ("GERİLİM", "34,5 / 0,4 kV"), ("FREKANS", "50 Hz"), ("SOĞUTMA", "ONAN"), ("SERİ NO", "TR-1998-0417")]
for i, (a, b) in enumerate(satirlar):
    d.text((560, 84 + i * 31), a, font=F(22), fill=(45, 45, 45))
    d.text((760, 84 + i * 31), b, font=F(22), fill=(20, 20, 20))

# sag alt 512x256: sari-siyah tehlike seridi (capraz)
for x in range(512, 1024):
    for y in range(256, 512):
        pass
ser = np.zeros((256, 512, 3), np.float32)
yy, xx = np.mgrid[0:256, 0:512]
bant = ((xx + yy) // 64) % 2 == 0
ser[bant] = (0.98, 0.74, 0.08)
ser[~bant] = (0.06, 0.06, 0.06)
atlas.paste(Image.fromarray((ser * 255).astype(np.uint8)), (512, 256))

# eskitme: kir, cizik, pas noktalari, kenar karartma
a = np.asarray(atlas, dtype=np.float32) / 255.0
kirA = np.clip(0.5 + 0.5 * gurultu(1024, 30, 4, tohum=21)[:H, :W], 0, 1) ** 2.5
a = a * (1 - kirA[..., None] * 0.12) + np.array([0.28, 0.24, 0.18]) * kirA[..., None] * 0.12
pasA = np.clip((gurultu(1024, 120, 30, tohum=22)[:H, :W] - 3.0) * 2.0, 0, 1)
a = a * (1 - pasA[..., None]) + np.array([0.33, 0.18, 0.09]) * pasA[..., None]
cz2 = Image.new("L", (W, H), 0)
c2 = ImageDraw.Draw(cz2)
for i in range(160):
    x, y = rng.uniform(0, W), rng.uniform(0, H)
    ac = rng.uniform(0, math.pi)
    L = rng.uniform(5, 40)
    c2.line([(x, y), (x + math.cos(ac) * L, y + math.sin(ac) * L)], fill=int(rng.uniform(80, 200)), width=1)
czA = np.asarray(cz2, np.float32)[..., None] / 255.0
a = a * (1 - czA * 0.5) + 0.8 * czA * 0.5
kaydet(a, "trafo_etiket.png")
print("tamam", cikti)
