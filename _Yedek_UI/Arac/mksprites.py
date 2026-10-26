"""Yeni UI icin duz (flat) sprite'lar uretir: PNG + .meta. 4x supersample. Hepsi beyaz (Image.color ile boyanir),
nisangah haric. python mksprites.py <cikti_klasoru>"""
import json
import math
import os
import sys
import uuid

from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
S = 4
W = (255, 255, 255, 255)
CL = (255, 255, 255, 0)
GUIDS_PATH = os.path.join(OUT, "guids.json")
guids = json.load(open(GUIDS_PATH)) if os.path.exists(GUIDS_PATH) else {}
borders = {}


def canvas(w, h, s=S):
    return Image.new("RGBA", (w * s, h * s), CL)


def finish(img, name, w, h, border=None):
    img = img.resize((w, h), Image.LANCZOS)
    img.save(os.path.join(OUT, name + ".png"))
    if border:
        borders[name] = border
    if name not in guids:
        guids[name] = uuid.uuid4().hex


def chamfer(w, h, c, inset=0.0, extra_cut=0.0):
    """Kesik koseli dikdortgen noktalari (supersample uzayinda)."""
    c = max(0.0, c + extra_cut)
    x0, y0, x1, y1 = inset, inset, w - inset, h - inset
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def sc(pts, s=S):
    return [(x * s, y * s) for x, y in pts]


def chamfer_fill(name, w, h, c, border):
    img = canvas(w, h)
    ImageDraw.Draw(img).polygon(sc(chamfer(w, h, c)), fill=W)
    finish(img, name, w, h, border)


def chamfer_stroke(name, w, h, c, t, border):
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    d.polygon(sc(chamfer(w, h, c)), fill=W)
    d.polygon(sc(chamfer(w, h, c, inset=t, extra_cut=-0.586 * t)), fill=CL)
    finish(img, name, w, h, border)


# ---------------------------------------------------------------- 9-slice sekiller
chamfer_fill("ui_panel", 96, 96, 14, 24)
chamfer_stroke("ui_panel_stroke", 96, 96, 14, 2, 24)
chamfer_fill("ui_chip", 64, 64, 8, 16)
chamfer_stroke("ui_chip_stroke", 64, 64, 8, 2, 16)

img = canvas(32, 32)
ImageDraw.Draw(img).rounded_rectangle((0, 0, 32 * S - 1, 32 * S - 1), radius=16 * S, fill=W)
finish(img, "ui_pill", 32, 32, 16)

img = canvas(64, 64)
ImageDraw.Draw(img).ellipse((0, 0, 64 * S - 1, 64 * S - 1), fill=W)
finish(img, "ui_circle", 64, 64)

# ------------------------------------------------------------------- ikonlar (1024 -> 256)
K = 4   # 1024 uzayi: canvas(256,256) zaten S=4 -> dogrudan 1024 px koordinatlari


def icon():
    return canvas(256, 256)


def ring(d, cx, cy, r_out, r_in):
    d.ellipse((cx - r_out, cy - r_out, cx + r_out, cy + r_out), fill=W)
    d.ellipse((cx - r_in, cy - r_in, cx + r_in, cy + r_in), fill=CL)


def thick_line(d, pts, width, fill=W):
    for a, b in zip(pts[:-1], pts[1:]):
        d.line([a, b], fill=fill, width=width)
    for p in pts:
        r = width / 2
        d.ellipse((p[0] - r, p[1] - r, p[0] + r, p[1] + r), fill=fill)


def bez(p0, p1, p2, n=24):
    return [((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0], (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]) for t in [i / n for i in range(n + 1)]]


# Ilk yardim cantasi: kutu cizgisi + sap + arti
img = icon()
d = ImageDraw.Draw(img)
d.rounded_rectangle((150, 300, 874, 860), radius=100, fill=W)
d.rounded_rectangle((202, 352, 822, 808), radius=60, fill=CL)
d.rounded_rectangle((380, 150, 644, 330), radius=50, fill=W)
d.rounded_rectangle((432, 202, 592, 340), radius=22, fill=CL)
d.rectangle((330, 535, 694, 625), fill=W)
d.rectangle((467, 400, 557, 760), fill=W)
finish(img, "icon_medkit", 256, 256)

# El bombasi
img = icon()
d = ImageDraw.Draw(img)
d.ellipse((512 - 310, 620 - 310, 512 + 310, 620 + 310), fill=W)
d.rounded_rectangle((430, 230, 594, 360), radius=34, fill=W)
d.polygon([(594, 250), (860, 185), (892, 262), (626, 336)], fill=W)
ring(d, 318, 250, 78, 42)
d.rectangle((392, 236, 440, 266), fill=W)
for y in (560, 700):
    d.rectangle((250, y, 774, y + 22), fill=CL)
for x in (432, 580):
    d.rectangle((x, 380, x + 22, 930), fill=CL)
finish(img, "icon_grenade", 256, 256)

# Duz dolgu (Filled cubuklar icin: sekilsiz beyaz kare)
img = canvas(8, 8)
ImageDraw.Draw(img).rectangle((0, 0, 8 * S, 8 * S), fill=W)
finish(img, "ui_flat", 8, 8)

# Mermi (kovan + ogive uc)
img = icon()
d = ImageDraw.Draw(img)
d.rounded_rectangle((372, 470, 652, 900), radius=36, fill=W)
left = bez((372, 490), (380, 260), (512, 110))
right = [(1024 - x, y) for x, y in reversed(left)]
d.polygon(left + right, fill=W)
d.rectangle((360, 520, 664, 548), fill=CL)
d.rectangle((360, 850, 664, 868), fill=CL)
finish(img, "icon_ammo", 256, 256)

# Kalkan (savunma noktasi) + tik
img = icon()
d = ImageDraw.Draw(img)
right = [(512, 100), (870, 220), (870, 520)] + bez((870, 520), (850, 760), (512, 930))[1:]
left = [(1024 - x, y) for x, y in reversed(right)]
d.polygon(right + left, fill=W)
thick_line(d, [(335, 520), (465, 650), (700, 385)], 84, CL)
finish(img, "icon_shield", 256, 256)

# Disli (ayarlar)
img = icon()
d = ImageDraw.Draw(img)
cx = cy = 512
d.ellipse((cx - 300, cy - 300, cx + 300, cy + 300), fill=W)
for k in range(8):
    a = math.radians(k * 45)
    ux, uy = math.cos(a), math.sin(a)
    px, py = -uy, ux
    r0, r1, hw = 270, 440, 80
    d.polygon([(cx + ux * r0 + px * hw, cy + uy * r0 + py * hw), (cx + ux * r1 + px * (hw - 18), cy + uy * r1 + py * (hw - 18)),
               (cx + ux * r1 - px * (hw - 18), cy + uy * r1 - py * (hw - 18)), (cx + ux * r0 - px * hw, cy + uy * r0 - py * hw)], fill=W)
d.ellipse((cx - 140, cy - 140, cx + 140, cy + 140), fill=CL)
finish(img, "icon_gear", 256, 256)

# Tik (toggle)
img = icon()
d = ImageDraw.Draw(img)
thick_line(d, [(210, 540), (440, 770), (830, 270)], 130)
finish(img, "icon_check", 256, 256)

# Duraklat
img = icon()
d = ImageDraw.Draw(img)
d.rounded_rectangle((300, 230, 450, 794), radius=40, fill=W)
d.rounded_rectangle((574, 230, 724, 794), radius=40, fill=W)
finish(img, "icon_pause", 256, 256)

# Kafatasi (kaybettin)
img = icon()
d = ImageDraw.Draw(img)
d.ellipse((222, 120, 802, 700), fill=W)
d.rounded_rectangle((340, 560, 684, 850), radius=60, fill=W)
d.ellipse((330, 400, 480, 550), fill=CL)
d.ellipse((544, 400, 694, 550), fill=CL)
d.polygon([(512, 560), (470, 640), (554, 640)], fill=CL)
for x in (436, 512, 588):
    d.rectangle((x - 9, 720, x + 9, 850), fill=CL)
finish(img, "icon_skull", 256, 256)

# Yildiz (kazandin)
img = icon()
d = ImageDraw.Draw(img)
pts = []
for k in range(10):
    a = math.radians(-90 + k * 36)
    r = 430 if k % 2 == 0 else 190
    pts.append((512 + r * math.cos(a), 540 + r * math.sin(a)))
d.polygon(pts, fill=W)
finish(img, "icon_star", 256, 256)

# Nisangah (renkli: beyaz + koyu kontur); 256 px
img = canvas(256, 256)
d = ImageDraw.Draw(img)
dark = (0, 0, 0, 150)
segs = [((128, 128 - 26), (128, 128 - 70)), ((128, 128 + 26), (128, 128 + 70)), ((128 - 26, 128), (128 - 70, 128)), ((128 + 26, 128), (128 + 70, 128))]
for (a, b) in segs:
    d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=dark, width=14 * S)
d.ellipse(((128 - 9) * S, (128 - 9) * S, (128 + 9) * S, (128 + 9) * S), fill=dark)
for (a, b) in segs:
    d.line([(a[0] * S, a[1] * S), (b[0] * S, b[1] * S)], fill=(255, 255, 255, 255), width=7 * S)
d.ellipse(((128 - 4.5) * S, (128 - 4.5) * S, (128 + 4.5) * S, (128 + 4.5) * S), fill=(255, 255, 255, 255))
finish(img, "ui_crosshair", 256, 256)

json.dump(guids, open(GUIDS_PATH, "w"), indent=1)
json.dump(borders, open(os.path.join(OUT, "borders.json"), "w"), indent=1)
print("sprite sayisi:", len(guids))
