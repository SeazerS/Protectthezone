# namlu alevi dokulari (numpy): yan alev, sok halkasi, yumusak duman; RGBA png
import sys, os
import numpy as np
from PIL import Image

cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
rng = np.random.default_rng(7)


def kaydet(ad, rgb, a):
    rgb = np.clip(rgb, 0, 1)
    a = np.clip(a, 0, 1)
    im = np.dstack([rgb, a[..., None]]) if rgb.ndim == 3 else np.dstack([rgb, rgb, rgb, a])
    Image.fromarray((im * 255).astype(np.uint8), "RGBA").save(os.path.join(cikti, ad + ".png"))
    print("yazildi", ad)


def gurultu(h, w, olcek, oktav=4):
    """basit deger gurultusu (0-1)"""
    top = np.zeros((h, w))
    gen = 1.0
    for o in range(oktav):
        n = max(2, int(olcek / (2 ** o)))
        kaba = rng.random((n + 1, n + 1))
        ys = np.linspace(0, n, h, endpoint=False)
        xs = np.linspace(0, n, w, endpoint=False)
        yi, xi = np.floor(ys).astype(int), np.floor(xs).astype(int)
        fy, fx = (ys - yi)[:, None], (xs - xi)[None, :]
        fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
        a = kaba[yi][:, xi]; b = kaba[yi][:, xi + 1]; c = kaba[yi + 1][:, xi]; d = kaba[yi + 1][:, xi + 1]
        top += gen * ((a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy)
        gen *= 0.5
    top /= (2 - 2 ** (1 - oktav))
    return top


# --- yan alev: 512x256, sol kenarda namlu agzi (parlak cekirdek), saga dogru koni; ic beyaz-sari, dis turuncu
h, w = 256, 512
y, x = np.mgrid[0:h, 0:w]
u = x / w                       # 0 agiz, 1 uc
v = (y - h / 2) / (h / 2)       # -1..1
genislik = 0.14 + 1.15 * u ** 0.6 * (1 - u) ** 0.5          # koni profili (agizda ince, ortada sisman, ucta sivri)
g = gurultu(h, w, 20, 4)
kenar = np.abs(v) / genislik + (g - 0.5) * (0.35 + 0.5 * u)
govde = np.clip(1 - kenar, 0, 1)
yogunluk = govde ** 0.9 * (1 - u) ** 0.6 * (0.65 + 0.35 * g)
cekirdek = np.clip(1 - np.abs(v) / (0.4 * (1 - u * 0.7)), 0, 1) ** 2 * (1 - u) ** 1.2
yogunluk = np.clip(yogunluk + cekirdek, 0, 1)
# ic sari -> dis turuncu kizil
ic = np.array([1.0, 0.92, 0.7]); dis = np.array([1.0, 0.45, 0.12])
renk = ic[None, None, :] * cekirdek[..., None] + dis[None, None, :] * (1 - cekirdek[..., None])
renk = renk * (0.5 + 0.5 * yogunluk[..., None])
alfa = yogunluk * (1 - np.exp(-6 * (1 - np.abs(v))))
kaydet("namlu_alev_yan", renk, alfa)

# --- sok halkasi 256x256: ince parlak halka, disa dogru yumusak
n = 256
y, x = np.mgrid[0:n, 0:n]
r = np.hypot(x - n / 2 + 0.5, y - n / 2 + 0.5) / (n / 2)
halka = np.exp(-((r - 0.72) / 0.09) ** 2) + 0.35 * np.exp(-((r - 0.5) / 0.2) ** 2)
halka *= (1 + 0.3 * (gurultu(n, n, 12, 3) - 0.5))
halka = np.clip(halka, 0, 1) * (r < 0.98)
renk = np.dstack([np.ones_like(halka), 0.85 + 0.1 * halka, 0.6 + 0.3 * halka])
kaydet("namlu_halka", renk, halka)

# --- duman 256x256: yumusak, lekeli top
d = gurultu(n, n, 10, 5)
top = np.clip(1 - r / 0.92, 0, 1) ** 1.3
duman = top * (0.45 + 0.75 * d)
duman = np.clip(duman, 0, 1)
renk = np.dstack([0.72 + 0.1 * d, 0.7 + 0.1 * d, 0.68 + 0.1 * d])
kaydet("namlu_duman", renk, duman * 0.9)

# --- kivilcim cizgisi 64x256 (uzun ince, basta parlak)
h, w = 64, 256
y, x = np.mgrid[0:h, 0:w]
u = x / w; v = (y - h / 2) / (h / 2)
k = np.clip(1 - np.abs(v) / (0.25 + 0.3 * (1 - u)), 0, 1) ** 2 * (1 - u) ** 0.7 * (u > 0.02)
renk = np.dstack([np.ones_like(k), 0.75 + 0.2 * (1 - u), 0.35 + 0.4 * (1 - u)])
kaydet("namlu_kivilcim", renk, k)
