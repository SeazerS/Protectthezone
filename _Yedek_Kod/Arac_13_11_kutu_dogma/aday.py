import sys, math
from PIL import Image, ImageDraw

# adaylar: x;y;z;yolBati;yolDogu;gorunen;sinira;kenar
dok, ust, aday, cikti = sys.argv[1:5]
satirlar = open(dok, encoding="utf-8", errors="replace").read().splitlines()
kam = [s for s in satirlar if s.startswith("kamera;")][0].split(";")
cx, cz, yari, px = float(kam[1]), float(kam[3]), float(kam[4]), int(kam[5])
im = Image.open(ust).convert("RGB")
d = ImageDraw.Draw(im)
def P(x, z): return ((x - cx) / (2 * yari) * px + px / 2, px / 2 - (z - cz) / (2 * yari) * px)
A = []
for s in open(aday).read().splitlines():
    p = [float(v) for v in s.split(";")]
    A.append(p)
iyi = []
for p in A:
    x, y, z, yb, yd, gor, sin, ken = p
    yol = [v for v in (yb, yd) if v > 0]
    if not yol: continue
    m = min(yol)
    r = (255, 0, 0) if gor > 0 else (0, 255, 0)
    if sin <= 14 and gor == 0 and 65 <= m <= 165:
        r = (255, 0, 255); iyi.append(p)
    a, b = P(x, z)
    d.ellipse([a - 5, b - 5, a + 5, b + 5], fill=r)
for s in satirlar:
    q = s.split(";")
    if q[0] == "hedef":
        a, b = P(float(q[2]), float(q[4])); d.ellipse([a - 20, b - 20, a + 20, b + 20], outline=(255, 230, 0), width=6)
    if q[0] == "dogma" and len(q) > 5:
        a, b = P(float(q[3]), float(q[5])); d.ellipse([a - 20, b - 20, a + 20, b + 20], outline=(0, 255, 255), width=6)
im.resize((1024, 1024), Image.LANCZOS).save(cikti, quality=90)
print("aday", len(A), "uygun", len(iyi))
for p in sorted(iyi, key=lambda p: math.atan2(p[2] - (-5), p[0] - 18)):
    print(" ".join(f"{v:.1f}" for v in p))
