"""acilis girisi 8. surum: KameraCekim.cs'nin ham karelerini gece kamerasi gorunumune cevirir, kisa mp4 klipler + fallback PNG + golge silueti uretir.
kam1 / kam2 / yuz: dusuk cozunurluklu sensor, otomatik seviye, yesilimsi monokrom, parlak yerler patlar, sensor gurultusu, satir titremesi, vinyet.
golge: siyah fonda aydinlatilmis figur -> alfa = parlaklik, siyah siluet, yatay hareket bulanikligi (RGBA PNG).
kullanim: python kamera_isle8.py <kare klasoru> <cikti klasoru (mp4 + png)> <ffmpeg yolu>
"""
import os, sys, glob, subprocess, shutil
import numpy as np
from PIL import Image, ImageFilter

KARE, CIKTI, FF = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(CIKTI, exist_ok=True)
SENSOR = (480, 270)
CIKIS = (960, 540)
rng = np.random.default_rng(808)


def vinyet(hh, ww, guc=0.6):
    yy, xx = np.mgrid[0:hh, 0:ww]
    r = np.sqrt(((xx - ww / 2) / (ww / 2)) ** 2 + ((yy - hh / 2) / (hh / 2)) ** 2)
    return 1.0 - guc * np.clip((r - 0.55) / 0.85, 0, 1) ** 1.5


def gece_kamerasi(im, k, yakin=False):
    im = im.resize(SENSOR, Image.BILINEAR).resize(CIKIS, Image.BILINEAR)
    a = np.asarray(im).astype(np.float32) / 255.0
    y = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
    # otomatik seviye (gece kamerasi kazanci): karanlik sahne gorunur, parlak yerler patlar
    lo, hi = np.percentile(y, 1.0), np.percentile(y, 99.3)
    y = np.clip((y - lo) / max(1e-4, hi - lo), 0.0, 1.0) ** (0.72 if not yakin else 0.85)
    # yerel kontrast (yuz / vucut okunsun); yakin cekimde yumusak
    yb = np.asarray(Image.fromarray((y * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(45))).astype(np.float32) / 255.0
    y = np.clip((0.75 if not yakin else 0.88) * y + (0.25 if not yakin else 0.12) * np.clip(0.5 + (y - yb) * 2.2, 0, 1), 0, 1)
    y = np.where(y > 0.85, 0.85 + (y - 0.85) * 0.5 + 0.08, y)
    # parlak yerlerde hafif halo (IR kamerada patlama)
    yh = np.asarray(Image.fromarray((np.clip(y, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))).astype(np.float32) / 255.0
    y = np.clip(y + 0.22 * np.clip(yh - 0.6, 0, 1), 0, 1)
    hh, ww = y.shape
    y = y * vinyet(hh, ww, 0.62)
    # satir titremesi (ara ara bir kac satir kayar) + sensor gurultusu + tarama cizgileri
    if rng.random() < 0.35:
        y0 = int(rng.integers(0, hh - 12)); h = int(rng.integers(3, 12)); dx = int(rng.integers(-14, 14))
        y[y0:y0 + h] = np.roll(y[y0:y0 + h], dx, axis=1)
    y = np.clip(y + rng.normal(0.0, 0.018, y.shape), 0.0, 1.0)   # hafif: oyunda ustune hareketli gren biniyor, dosya sismesin
    y[::4] *= 0.94
    rgb = np.stack([y * 0.80, y * 1.0, y * 0.86], axis=-1)
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB")


def klip(ad, yakin=False):
    kareler = sorted(glob.glob(os.path.join(KARE, f"{ad}_*.jpg")))
    if not kareler: print("kare yok:", ad); return
    gecici = os.path.join(CIKTI, "_" + ad); os.makedirs(gecici, exist_ok=True)
    for i, f in enumerate(kareler):
        gece_kamerasi(Image.open(f).convert("RGB"), i, yakin).save(os.path.join(gecici, f"g_{i:03d}.png"))
    # fallback resim: ortadaki kare
    shutil.copy(os.path.join(gecici, f"g_{len(kareler)//2:03d}.png"), os.path.join(CIKTI, f"{ad}.png"))
    mp4 = os.path.join(CIKTI, f"{ad}.mp4")
    subprocess.run([FF, "-y", "-hide_banner", "-loglevel", "error", "-framerate", "30", "-i", os.path.join(gecici, "g_%03d.png"),
                    "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-profile:v", "high", "-preset", "slow", "-crf", "22",
                    "-g", "15", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv", "-movflags", "+faststart", "-an", mp4], check=True)
    shutil.rmtree(gecici)
    print(ad, len(kareler), "kare ->", mp4, f"{os.path.getsize(mp4)/1024:.0f} KB")


def golge():
    kareler = sorted(glob.glob(os.path.join(KARE, "golge_*.jpg")))
    if not kareler: print("golge karesi yok"); return
    # figurun ortada oldugu kare: parlak piksellerin agirlik merkezi ekranin ortasina en yakin olan
    en_iyi, en_iyi_d = None, 9e9
    for f in kareler:
        a = np.asarray(Image.open(f).convert("L")).astype(np.float32) / 255.0
        m = a > 0.12
        if m.sum() < 500: continue
        cx = np.argwhere(m)[:, 1].mean() / a.shape[1]
        d = abs(cx - 0.5)
        if d < en_iyi_d: en_iyi, en_iyi_d = f, d
    if en_iyi is None: print("golge: figur bulunamadi"); return
    a = np.asarray(Image.open(en_iyi).convert("L")).astype(np.float32) / 255.0
    alfa = np.clip((a - 0.06) * 4.0, 0, 1)
    alfa = np.asarray(Image.fromarray((alfa * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(2))).astype(np.float32) / 255.0
    # yatay hareket bulanikligi (soldan saga gecen govde)
    alfa = np.asarray(Image.fromarray((alfa * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur((28, 1)))).astype(np.float32) / 255.0
    hh, ww = alfa.shape
    # altta aydinlanan barikat / zemin lekesini kes (figurun bas + govdesi kalir)
    y0, y1 = int(hh * 0.62), int(hh * 0.76)
    alfa[y0:y1] *= np.linspace(1, 0, y1 - y0)[:, None]; alfa[y1:] = 0
    rgba = np.zeros((hh, ww, 4), dtype=np.uint8)
    rgba[..., 3] = (alfa * 255).astype(np.uint8)
    out = Image.fromarray(rgba, "RGBA")
    # 16:9 kirp ve kucult (1024x576): figur ortada
    out = out.resize((1024, 576), Image.LANCZOS)
    out.save(os.path.join(CIKTI, "golge.png"), optimize=True)
    print("golge:", os.path.basename(en_iyi), "-> golge.png, kaplama", f"{alfa.mean():.3f}")


klip("kam1"); klip("kam2"); klip("yuz", yakin=True); golge()
