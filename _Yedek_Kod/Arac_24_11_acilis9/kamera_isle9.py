"""acilis girisi 9. surum cilasi (24.11): KameraCekim9.cs'nin ham karelerini guvenlik kamerasi (kizilotesi gece) gorunumune cevirir.
8. surumden (kamera_isle8.py) farki: 1280x720 cikis (640x360 sensor), genis aci mercek bukulmesi (fici), klip boyu sabit otomatik seviye (titremesin),
yumusak omuz (8. surumde 0.85 ustu sert kirpilip yuz beyaz maskeye donuyordu), hafif kazanc nefesi + yuvarlanan parlak bant, kayit cihazinin
hareket kutulari (KameraCekim9 <ad>_kutu.txt; 3 karede bir guncellenir, kirmizi), arka.png = yayin ekraninin arkasina bulanik renkli gece sokagi.
kullanim: python -I kamera_isle9.py <kare klasoru> <cikti klasoru> <ffmpeg yolu>
"""
import os, sys, glob, subprocess, shutil
import numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageFont

KARE, CIKTI, FF = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(CIKTI, exist_ok=True)
SENSOR = (640, 360)
CIKIS = (1280, 720)
YEDEK = (960, 540)
rng = np.random.default_rng(2411)
YAZI = None
for f in (r"C:\Windows\Fonts\consolab.ttf", r"C:\Windows\Fonts\consola.ttf"):
    if os.path.exists(f):
        YAZI = ImageFont.truetype(f, 17); break
if YAZI is None: YAZI = ImageFont.load_default()


def fici_kaynak(h, w, k):
    """cikis pikseli -> kaynak pikseli (genis aci bukulmesi; koseler kaynak koselerine denk gelir)"""
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) / 2, (h - 1) / 2
    cd = np.sqrt(cx * cx + cy * cy)
    dx, dy = (xx - cx) / cd, (yy - cy) / cd
    m = (1 + k * (dx * dx + dy * dy)) / (1 + k)
    return cx + dx * m * cd, cy + dy * m * cd


def ornekle(a, sx, sy):
    h, w = a.shape[:2]
    x0 = np.clip(np.floor(sx).astype(np.int32), 0, w - 2); y0 = np.clip(np.floor(sy).astype(np.int32), 0, h - 2)
    fx = np.clip(sx - x0, 0, 1)[..., None]; fy = np.clip(sy - y0, 0, 1)[..., None]
    p00 = a[y0, x0]; p01 = a[y0, x0 + 1]; p10 = a[y0 + 1, x0]; p11 = a[y0 + 1, x0 + 1]
    return (p00 * (1 - fx) + p01 * fx) * (1 - fy) + (p10 * (1 - fx) + p11 * fx) * fy


def fici_ileri(px, py, w, h, k):
    """kaynak noktasi -> cikis noktasi (kutular icin; sabit nokta yinelemesi)"""
    cx, cy = (w - 1) / 2, (h - 1) / 2
    cd = np.sqrt(cx * cx + cy * cy)
    sx, sy = (px - cx) / cd, (py - cy) / cd
    dx, dy = sx, sy
    for _ in range(8):
        m = (1 + k * (dx * dx + dy * dy)) / (1 + k)
        dx, dy = sx / m, sy / m
    return cx + dx * cd, cy + dy * cd


def blur(y, r):
    return np.asarray(Image.fromarray((np.clip(y, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255.0


def vinyet(hh, ww, guc):
    yy, xx = np.mgrid[0:hh, 0:ww]
    r = np.sqrt(((xx - ww / 2) / (ww / 2)) ** 2 + ((yy - hh / 2) / (hh / 2)) ** 2)
    return 1.0 - guc * np.clip((r - 0.5) / 0.9, 0, 1) ** 1.6


def parlaklik(f):
    a = np.asarray(Image.open(f).convert("RGB").resize(SENSOR, Image.BILINEAR)).astype(np.float32) / 255.0
    return 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]


def kutular_oku(ad):
    yol = os.path.join(KARE, ad + "_kutu.txt")
    d = {}
    if not os.path.exists(yol): return d
    for s in open(yol, encoding="utf-8"):
        if s.startswith("#") or not s.strip(): continue
        k, no, pf, x0, y0, x1, y1, uz = s.split()
        d.setdefault(int(k), []).append((int(no), int(pf), float(x0), float(y0), float(x1), float(y1), float(uz)))
    return d


def klip(ad, yakin=False, k_fici=0.09, kutu_say=0, cikis_adi=None):
    cikis_adi = cikis_adi or ad
    kareler = sorted(glob.glob(os.path.join(KARE, f"{ad}_[0-9][0-9][0-9].jpg")))
    if not kareler: print("kare yok:", ad); return None
    # klip boyu sabit seviye: kare kare otomatik seviye titretiyordu
    ys = np.stack([parlaklik(f) for f in kareler[::3]])
    lo, hi = float(np.percentile(ys, 1.0)), float(np.percentile(ys, 99.4))
    w0, h0 = Image.open(kareler[0]).size
    sx, sy = fici_kaynak(h0, w0, k_fici)
    kutu = kutular_oku(ad)
    gecici = os.path.join(CIKTI, "_" + cikis_adi); os.makedirs(gecici, exist_ok=True)
    vin = vinyet(SENSOR[1], SENSOR[0], 0.6)
    son_kutu = []
    for i, f in enumerate(kareler):
        a = np.asarray(Image.open(f).convert("RGB")).astype(np.float32) / 255.0
        a = ornekle(a, sx, sy)
        im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize(SENSOR, Image.BILINEAR)
        a = np.asarray(im).astype(np.float32) / 255.0
        y = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
        # kazanc nefesi (kameranin otomatik kazanci hafif pompalar)
        kaz = 1.0 + 0.035 * np.sin(i * 0.9) + 0.02 * rng.standard_normal()
        y = np.clip((y - lo) / max(1e-4, hi - lo) * kaz, 0.0, 1.4) ** (0.74 if not yakin else 0.88)
        # yerel kontrast (govde okunsun); yakin cekimde cok hafif
        yb = blur(np.clip(y, 0, 1), 18)
        lk = 0.16 if not yakin else 0.06
        y = (1 - lk) * y + lk * np.clip(0.5 + (y - yb) * 2.0, 0, 1)
        # yumusak omuz: parlaklar beyaza yapisip duzlesmesin
        y = 1.0 - np.exp(-1.55 * np.clip(y, 0, None))
        y = y / (1.0 - np.exp(-1.55))
        # ayak: gece siyahlari soluk griye kaymasin
        y = np.clip((y - 0.05) / 0.95, 0, None) ** 1.18
        # parlak noktalarda halo (IR'da lamba / goz parlamasi yayilir)
        yh = blur(y, 4)
        y = y + 0.30 * np.clip(yh - 0.55, 0, 1)
        y = y * vin
        # yuvarlanan parlak bant + ara ara kayan birkac satir
        hh, ww = y.shape
        bant = (i * 11.0) % (hh + 120) - 60
        y = y * (1.0 + 0.05 * np.exp(-((np.arange(hh)[:, None] - bant) / 26.0) ** 2))
        if rng.random() < 0.25:
            y0 = int(rng.integers(0, hh - 10)); hb = int(rng.integers(2, 8)); dx = int(rng.integers(-10, 10))
            y[y0:y0 + hb] = np.roll(y[y0:y0 + hb], dx, axis=1)
        y = np.clip(y + rng.normal(0.0, 0.022, y.shape), 0.0, 1.0)
        rgb = np.stack([y * 0.80, y * 1.0, y * 0.87], axis=-1)
        im = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB").resize(CIKIS, Image.BILINEAR)
        # ince gren cikis cozunurlugunde
        b = np.asarray(im).astype(np.float32) / 255.0
        b = np.clip(b + rng.normal(0.0, 0.012, b.shape[:2])[..., None], 0, 1)
        im = Image.fromarray((b * 255).astype(np.uint8), "RGB")
        # kayit cihazinin hareket kutulari: 3 karede bir guncellenir (cihaz gecikmesi)
        if kutu_say > 0:
            if i % 3 == 0:
                son_kutu = []
                adaylar = [x for x in kutu.get(i, []) if (x[5] - x[3]) > 0.07]
                adaylar.sort(key=lambda x: -(x[5] - x[3]))
                for no, pf, x0, y0v, x1, y1v, uz in adaylar[:kutu_say]:
                    # viewport (sol alt 0) -> ham piksel (sol ust 0) -> bukulmus -> cikis
                    pts = [(x0, y0v), (x1, y0v), (x0, y1v), (x1, y1v), ((x0 + x1) / 2, y0v), ((x0 + x1) / 2, y1v), (x0, (y0v + y1v) / 2), (x1, (y0v + y1v) / 2)]
                    qs = [fici_ileri(px * (w0 - 1), (1 - py) * (h0 - 1), w0, h0, k_fici) for px, py in pts]
                    qx = [q[0] / w0 * CIKIS[0] for q in qs]; qy = [q[1] / h0 * CIKIS[1] for q in qs]
                    pay = 6
                    son_kutu.append((no, max(4, min(qx) - pay), max(4, min(qy) - pay), min(CIKIS[0] - 4, max(qx) + pay), min(CIKIS[1] - 4, max(qy) + pay)))
            d = ImageDraw.Draw(im)
            for j, (no, x0, y0v, x1, y1v) in enumerate(son_kutu):
                renk = (255, 72, 56)
                d.rectangle([x0, y0v, x1, y1v], outline=renk, width=2)
                etiket = f"HAREKET  #{no:02d}" if j == 0 else f"#{no:02d}"
                tw = d.textlength(etiket, font=YAZI)
                ty = y0v - 22 if y0v > 26 else y1v + 4
                d.rectangle([x0, ty, x0 + tw + 10, ty + 20], fill=(20, 6, 4))
                d.text((x0 + 5, ty + 1), etiket, fill=renk, font=YAZI)
        im.save(os.path.join(gecici, f"g_{i:03d}.png"))
    orta = os.path.join(gecici, f"g_{len(kareler)//2:03d}.png")
    Image.open(orta).resize(YEDEK, Image.LANCZOS).save(os.path.join(CIKTI, f"{cikis_adi}.png"), optimize=True)
    shutil.copy(orta, os.path.join(CIKTI, f"_{cikis_adi}_orta.png"))
    mp4 = os.path.join(CIKTI, f"{cikis_adi}.mp4")
    subprocess.run([FF, "-y", "-hide_banner", "-loglevel", "error", "-framerate", "30", "-i", os.path.join(gecici, "g_%03d.png"),
                    "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-profile:v", "high", "-preset", "slow", "-crf", "20",
                    "-g", "15", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv", "-movflags", "+faststart", "-an", mp4], check=True)
    # inceleme icin birkac kare kalsin
    for j in (0, len(kareler) // 3, 2 * len(kareler) // 3, len(kareler) - 1):
        shutil.copy(os.path.join(gecici, f"g_{j:03d}.png"), os.path.join(CIKTI, f"_{cikis_adi}_{j:03d}.png"))
    shutil.rmtree(gecici)
    print(cikis_adi, len(kareler), "kare ->", mp4, f"{os.path.getsize(mp4)/1024:.0f} KB, seviye {lo:.3f}-{hi:.3f}")
    return mp4


def arka():
    kareler = sorted(glob.glob(os.path.join(KARE, "arka_[0-9][0-9][0-9].jpg")))
    if not kareler: print("arka karesi yok"); return
    im = Image.open(kareler[-1]).convert("RGB")
    # yayin ekraninin arkasinda: renkli, agir bulanik (lambalar isik lekesi, binalar karaltı), koyu; oyunda ustune kirmizi nabiz biner
    k = im.resize((480, 270), Image.LANCZOS).filter(ImageFilter.GaussianBlur(5))
    a = np.asarray(k).astype(np.float32) / 255.0
    y = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
    a = a * 0.75 + y[..., None] * 0.25          # biraz soluk
    a = np.clip(a * 1.25, 0, 1) ** 1.15
    a = a * vinyet(270, 480, 0.75)[..., None]
    out = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "RGB").resize((960, 540), Image.BICUBIC)
    out.save(os.path.join(CIKTI, "arka.png"), optimize=True)
    print("arka:", os.path.basename(kareler[-1]), "-> arka.png, ort", f"{a.mean():.3f}")


klip("kam1", k_fici=0.10, kutu_say=3)
klip("kam2", k_fici=0.09, kutu_say=1)
klip("yuz", yakin=True, k_fici=0.06)
klip("yuz_b", yakin=True, k_fici=0.06)
arka()
