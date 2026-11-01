# Namlu alevi dokulari (toplamali karisim icin: siyah zemin, parlaklik = alfa). Kullanim: namlu_doku.py <klasor>
import os, sys
import numpy as np
from PIL import Image

klasor = sys.argv[1]
os.makedirs(klasor, exist_ok=True)
rng = np.random.default_rng(30102026)
N = 256
y, x = np.mgrid[0:N, 0:N].astype(float)
u, v = (x - N / 2 + 0.5) / (N / 2), (y - N / 2 + 0.5) / (N / 2)
r = np.sqrt(u * u + v * v)
a = np.arctan2(v, u)


def renk(parlaklik):
    # beyaz-sari cekirdek -> turuncu -> koyu kirmizi kenar
    p = np.clip(parlaklik, 0, 1)
    R = np.clip(p * 1.6, 0, 1)
    G = np.clip(p * 1.25 - 0.08, 0, 1) ** 1.1
    B = np.clip(p * 1.3 - 0.45, 0, 1) ** 1.4
    return np.stack([R, G, B, p], -1)


def kaydet(ad, rgba):
    img = (np.clip(rgba, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(img, 'RGBA').save(os.path.join(klasor, ad))
    print(ad, img.shape)


# 1) karsidan alev yildizi: yumusak cekirdek + 7 duzensiz uzanti
cekirdek = np.exp(-(r / 0.16) ** 2)
uzanti = np.zeros_like(r)
for i in range(7):
    aci = i * 2 * np.pi / 7 + rng.uniform(-0.3, 0.3)
    boy = rng.uniform(0.55, 0.95)
    gen = rng.uniform(0.09, 0.16)
    fark = np.angle(np.exp(1j * (a - aci)))
    uzanti += np.exp(-(fark / gen) ** 2) * np.exp(-(r / boy) ** 2.2)
hale = np.exp(-(r / 0.42) ** 2) * 0.35
p = np.clip(cekirdek * 1.2 + uzanti * 0.8 + hale, 0, 1) * np.clip(1 - r, 0, 1) ** 0.6
kaydet('namlu_yildiz.png', renk(p))

# 2) yandan alev dili (uzatilmis parcacik icin; uzun ekseni dikey): dipte parlak, uca dogru incelip soner, puruzlu
t = (v + 1) / 2                      # 0 ust .. 1 alt
genislik = 0.08 + 0.32 * (1 - t) ** 0.7 * t ** 0.35
gurultu = np.zeros_like(r)
for k in (3, 6, 12):
    faz = rng.uniform(0, 2 * np.pi, 3)
    gurultu += np.sin(k * np.pi * t + faz[0]) * np.sin(k * 0.7 * np.pi * u + faz[1]) / k
govde = np.exp(-(u / genislik) ** 2) * (np.clip(t, 0, 1) ** 0.6) * np.clip(1.05 - t, 0, 1) ** 0.15
p = np.clip(govde * (1 + 0.35 * gurultu), 0, 1) * np.clip(1 - np.abs(u), 0, 1)
kaydet('namlu_alev.png', renk(p))
