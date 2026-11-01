# Karantina Sokagi icin uretilen dokular: yol boyasi, moloz/yaprak yamalari, leke, siva/tugla varyantlari.
# python uret_dokular.py <proje_kopyasi>
import os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance

proje = sys.argv[1]
K = os.path.join(proje, 'Assets', 'KarantinaSokagi')
HEDEF = os.path.join(K, 'Dokular', 'Uretilen')
os.makedirs(HEDEF, exist_ok=True)
rng = np.random.default_rng(20261028)

def gurultu(n, olcekler=(4, 8, 16, 32, 64), agirlik=None):
    """Katmanli deger gurultusu, 0..1, dikissiz (tile)."""
    toplam = np.zeros((n, n), np.float32); tw = 0
    for i, s in enumerate(olcekler):
        w = agirlik[i] if agirlik else 1.0 / (i + 1)
        g = rng.random((s, s)).astype(np.float32)
        g = np.tile(g, (3, 3))
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((n * 3, n * 3), Image.BICUBIC)
        a = np.asarray(im).astype(np.float32)[n:2 * n, n:2 * n] / 255.0
        toplam += a * w; tw += w
    t = toplam / tw
    return (t - t.min()) / (t.max() - t.min() + 1e-6)

def kaydet(rgb, alfa, ad):
    rgba = np.dstack([np.clip(rgb, 0, 1), np.clip(alfa, 0, 1)])
    Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(HEDEF, ad), optimize=True)

# 1) Asinmis yol boyasi (beyaz / sari): alfa kirpma ile parcali boya
n = 512
for ad, renk in (('yol_boyasi_beyaz_rgba.png', (0.86, 0.85, 0.80)), ('yol_boyasi_sari_rgba.png', (0.80, 0.62, 0.18))):
    g = gurultu(n, (6, 12, 24, 48, 96, 192))
    ince = gurultu(n, (64, 128, 256), (1, 1, 1))
    alfa = np.clip((g * 0.75 + ince * 0.25 - 0.30) * 3.0, 0, 1)
    ton = 0.88 + 0.12 * gurultu(n, (16, 64))
    rgb = np.dstack([np.full((n, n), c) * ton for c in renk])
    kaydet(rgb, alfa, ad)

# 2) Moloz ve yaprak yamalari: kaynak dokudan kesit + duzensiz leke alfasi (ortasi dolu, kenari yirtik)
def leke_alfa(n, sertlik=3.0, esik=0.42):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1) * 2 - 1
    r = np.sqrt(x * x + y * y)
    g = gurultu(n, (3, 6, 12, 24, 48))
    deger = (1.0 - r) * 0.9 + (g - 0.5) * 0.9
    return np.clip((deger - esik) * sertlik + 0.5, 0, 1)

for kaynak, cikti in (('concrete_debris', 'moloz_yama'), ('brown_mud_leaves_01', 'yaprak_yama')):
    klasor = os.path.join(K, 'Zemin', kaynak)
    diff = Image.open(os.path.join(klasor, '%s_diff_2k.jpg' % kaynak)).convert('RGB').resize((1024, 1024), Image.LANCZOS)
    nor = Image.open(os.path.join(klasor, '%s_nor_gl_2k.jpg' % kaynak)).convert('RGB').resize((1024, 1024), Image.LANCZOS)
    alfa = leke_alfa(1024, 2.6, 0.40)
    kaydet(np.asarray(diff).astype(np.float32) / 255.0, alfa, cikti + '_rgba.png')
    nor.save(os.path.join(HEDEF, cikti + '_nor_gl.jpg'), quality=92)
    ms = Image.open(os.path.join(klasor, '%s_ms.png' % kaynak)).convert('RGBA').resize((1024, 1024), Image.LANCZOS)
    ms.save(os.path.join(HEDEF, cikti + '_ms.png'), optimize=True)

# 3) Yag / su lekesi: koyu, yumusak kenarli, yari saydam (alfa harmanlama)
n = 512
y, x = np.mgrid[0:n, 0:n].astype(np.float32) / (n - 1) * 2 - 1
r = np.sqrt(x * x * 1.0 + y * y * 1.4)
g = gurultu(n, (3, 6, 12, 24))
alfa = np.clip((1.0 - r) * 1.2 + (g - 0.5) * 0.8 - 0.25, 0, 1) ** 1.4 * 0.75
rgb = np.dstack([np.full((n, n), c) for c in (0.035, 0.03, 0.028)]) * (0.8 + 0.4 * g[..., None])
kaydet(rgb, alfa, 'leke_rgba.png')

# 4) Siva ve tugla varyantlari (turuncu sivayi soldur / kirlet; tuglayi islendir)
def varyant(kaynak, cikti, doygunluk, parlaklik, sicaklik=(1.0, 1.0, 1.0), kir=0.0):
    im = Image.open(kaynak).convert('RGB')
    im = ImageEnhance.Color(im).enhance(doygunluk)
    im = ImageEnhance.Brightness(im).enhance(parlaklik)
    a = np.asarray(im).astype(np.float32) / 255.0
    a = a * np.array(sicaklik, np.float32)
    if kir > 0:
        n = a.shape[0]
        g = gurultu(n, (2, 4, 8, 16, 32))
        # asagidan yukari akan kir izleri: dikey uzatilmis gurultu
        dikey = np.asarray(Image.fromarray((gurultu(256, (8, 16, 32)) * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)).astype(np.float32) / 255.0
        dikey = np.asarray(Image.fromarray((dikey * 255).astype(np.uint8)).resize((n // 8, n), Image.BICUBIC).resize((n, n), Image.BICUBIC)).astype(np.float32) / 255.0
        k = np.clip((g * 0.6 + dikey * 0.4 - 0.45) * 2.0, 0, 1) * kir
        a = a * (1.0 - k[..., None] * 0.55)
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(cikti, quality=92)

ad = os.path.join(K, 'Dokular', 'modular_urban_apartments_facade')
siva = os.path.join(ad, 'modular_urban_apartments_facade_plaster_diff_2k.jpg')
varyant(siva, os.path.join(HEDEF, 'siva_soluk_diff_2k.jpg'), 0.28, 1.12, (1.0, 0.98, 0.95), 0.35)
varyant(siva, os.path.join(HEDEF, 'siva_kirli_diff_2k.jpg'), 0.18, 0.86, (0.97, 0.99, 1.02), 0.8)
varyant(siva, os.path.join(HEDEF, 'siva_hardal_diff_2k.jpg'), 0.55, 1.0, (1.02, 0.97, 0.82), 0.5)
fd = os.path.join(K, 'Dokular', 'modular_factory_facade')
tugla = os.path.join(fd, 'modular_factory_facade_brick_diff_2k.jpg')
varyant(tugla, os.path.join(HEDEF, 'tugla_isli_diff_2k.jpg'), 0.62, 0.72, (1.0, 0.98, 0.96), 0.9)
print('uretildi:', sorted(os.listdir(HEDEF)))
