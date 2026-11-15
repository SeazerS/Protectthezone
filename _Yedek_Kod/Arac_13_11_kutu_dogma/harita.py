import sys
from PIL import Image, ImageDraw

# kullanim: harita.py <dokum.txt> <ust.png> <cikti.png> [ek_noktalar.txt]
dok, ust, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
ek = sys.argv[4] if len(sys.argv) > 4 else None
satirlar = open(dok, encoding="utf-8", errors="replace").read().splitlines()
kam = [s for s in satirlar if s.startswith("kamera;")][0].split(";")
cx, cz, yari, px = float(kam[1]), float(kam[3]), float(kam[4]), int(kam[5])
im = Image.open(ust).convert("RGB")
# karanlik goruntuyu ac
im = Image.eval(im, lambda v: min(255, int(v * 2.2)))
d = ImageDraw.Draw(im)

def P(x, z):
    return ((x - cx) / (2 * yari) * px + px / 2, px / 2 - (z - cz) / (2 * yari) * px)

renk = {"baslangic": (0, 255, 0), "hedef": (255, 230, 0), "dogma": (255, 30, 30), "mermi": (40, 160, 255), "bomba": (255, 140, 0), "saglik": (60, 255, 120), "yeni": (255, 0, 255)}
def ciz(tur, x, z, etiket=""):
    a, b = P(x, z)
    r = 18 if tur in ("dogma", "yeni", "hedef", "baslangic") else 11
    d.ellipse([a - r, b - r, a + r, b + r], outline=renk[tur], width=5)
    if etiket:
        d.text((a + r + 3, b - 8), etiket, fill=renk[tur])

for s in satirlar:
    p = s.split(";")
    if p[0] == "baslangic": ciz("baslangic", float(p[1]), float(p[3]), "OYUNCU")
    elif p[0] == "hedef": ciz("hedef", float(p[2]), float(p[4]), p[1])
    elif p[0] == "dogma" and len(p) > 5: ciz("dogma", float(p[3]), float(p[5]), "D" + p[1])
    elif p[0] in ("mermi", "bomba", "saglik"): ciz(p[0], float(p[2]), float(p[4]))
if ek:
    for s in open(ek, encoding="utf-8").read().splitlines():
        p = s.split(";")
        if len(p) >= 4: ciz(p[0], float(p[1]), float(p[3]), p[4] if len(p) > 4 else "")
# 20 m izgara
for gx in range(-60, 101, 20):
    a, _ = P(gx, 0); d.line([a, 0, a, px], fill=(70, 70, 70), width=1); d.text((a + 2, 2), str(gx), fill=(200, 200, 200))
for gz in range(-80, 81, 20):
    _, b = P(0, gz); d.line([0, b, px, b], fill=(70, 70, 70), width=1); d.text((2, b + 2), str(gz), fill=(200, 200, 200))
im.save(cikti)
im.resize((1024, 1024), Image.LANCZOS).save(cikti.replace(".png", "_k.jpg"), quality=90)
print(cikti)
