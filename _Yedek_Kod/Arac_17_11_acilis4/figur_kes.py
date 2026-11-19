"""fener isiginda cekilen zombi karelerinden (ZombiFenerCek.cs, siyah fon) oyuna girecek dokular:
  fener_zombi_uzak / orta / yakin.png  RGBA kesitler (alfa = parlaklik; karanlik fona bindirilecegi icin yeterli), uzak olan sonuk ve hafif bulanik
  fener_yuz.png                         1920x1080, asiri pozlanmis, hareketli, grenli bir anlik yuz
kullanim: python figur_kes.py <kare klasoru> <cikti klasoru> <uzak kare> <orta kare> <yakin kare> <yuz kare> [yuz_zoom] [yuz_dx] [yuz_dy]
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

kaynak, cikti = sys.argv[1], sys.argv[2]
adlar = sys.argv[3:7]
zoom = float(sys.argv[7]) if len(sys.argv) > 7 else 1.3
dx = float(sys.argv[8]) if len(sys.argv) > 8 else 0.0
dy = float(sys.argv[9]) if len(sys.argv) > 9 else 0.0
os.makedirs(cikti, exist_ok=True)
rng = np.random.default_rng(17)


def oku(ad):
    return np.asarray(Image.open(os.path.join(kaynak, ad + ".png")).convert("RGB"), np.float32) / 255.0


def kes(ad, cikti_ad, kazanc, bulanik, karanlik_esik=0.012):
    a = oku(ad)
    lum = a.max(axis=-1)
    alfa = np.clip((lum - karanlik_esik) / 0.07, 0, 1) ** 0.75
    # kucuk gurultu benekleri temizlensin: alfa maskesini hafif bulanikla yumusat
    am = Image.fromarray((alfa * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(1.0))
    alfa = np.asarray(am, np.float32) / 255.0
    ys, xs = np.nonzero(alfa > 0.08)
    pay = 24
    y0, y1 = max(0, ys.min() - pay), min(a.shape[0], ys.max() + pay)
    x0, x1 = max(0, xs.min() - pay), min(a.shape[1], xs.max() + pay)
    rgb = a[y0:y1, x0:x1] * kazanc
    al = alfa[y0:y1, x0:x1]
    # siyah fonlu kesitte kenar koyu kalir: alfali piksellerin rengini alfaya bolerek ac (premultiplied -> straight)
    rgb = np.clip(rgb / np.maximum(al[..., None], 0.35), 0, 1)
    im = Image.fromarray((np.concatenate([rgb, al[..., None]], axis=-1) * 255).astype(np.uint8), "RGBA")
    if bulanik > 0: im = im.filter(ImageFilter.GaussianBlur(bulanik))
    im.save(os.path.join(cikti, cikti_ad + ".png"), optimize=True)
    print(cikti_ad, im.size, "kaynak", ad, "kutu", (x0, y0, x1, y1))


def yuz(ad):
    a = oku(ad)
    h, w = a.shape[:2]
    # yakinlastir + kaydir
    cw, ch = int(w / zoom), int(h / zoom)
    cx, cy = int(w / 2 + dx - cw / 2), int(h / 2 + dy - ch / 2)
    cx = max(0, min(w - cw, cx)); cy = max(0, min(h - ch, cy))
    im = Image.fromarray((a[cy:cy + ch, cx:cx + cw] * 255).astype(np.uint8)).resize((1920, 1080), Image.LANCZOS)
    x = np.asarray(im, np.float32) / 255.0
    # asiri pozlama: fener yuze bir karis mesafede; beyaz patlar, golgeler kalir
    x = np.clip((x * 1.55 - 0.06) / 0.94, 0, 1) ** 0.9
    # hareket bulanikligi (ileri atilis): dikey kayma karisimi
    xb = (x + np.roll(x, 6, axis=0) + np.roll(x, -6, axis=0) + np.roll(x, 12, axis=0)) / 4.0
    x = 0.55 * x + 0.45 * xb
    # soguk-sicak kirik: fener sicak, golgeler mavimsi
    x = x * np.array([1.0, 0.92, 0.78], np.float32) + (1 - x) * np.array([0.0, 0.02, 0.05], np.float32)
    # vinyet + gren
    yy, xx = np.mgrid[0:1080, 0:1920]
    r = np.sqrt(((xx - 960) / 960) ** 2 + ((yy - 540) / 540) ** 2)
    x *= (1.0 - 0.75 * np.clip((r - 0.55) / 0.7, 0, 1) ** 1.3)[..., None]
    x = np.clip(x + rng.normal(0, 0.05, x.shape), 0, 1)
    Image.fromarray((x * 255).astype(np.uint8)).save(os.path.join(cikti, "fener_yuz.png"), optimize=True)
    print("fener_yuz.png kaynak", ad)


kes(adlar[0], "fener_zombi_uzak", 0.85, 1.0)
kes(adlar[1], "fener_zombi_orta", 0.85, 0.5)
kes(adlar[2], "fener_zombi_yakin", 1.05, 0.0)
yuz(adlar[3])
