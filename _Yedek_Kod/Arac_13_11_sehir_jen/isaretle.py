import sys
from PIL import Image, ImageDraw
d = sys.argv[1]
satir = [l.strip().split(";") for l in open(d + "/dokum.txt", encoding="utf-8")]
kam = [s for s in satir if s[0] == "kamera"][0]
cx, cz, yari, px = float(kam[1]), float(kam[3]), float(kam[4]), int(kam[5])
im = Image.open(d + "/ust.png").convert("RGB")
dr = ImageDraw.Draw(im)
k = px / (2 * yari)
def P(x, z): return ((x - cx) * k + px / 2, px / 2 - (z - cz) * k)
renk = {"hedef": (255, 40, 40), "dogma": (255, 0, 255), "mermi": (80, 170, 255), "saglik": (60, 230, 90), "bomba": (255, 150, 40), "baslangic": (255, 255, 0)}
for s in satir:
    if s[0] not in renk: continue
    i = 2 if s[0] in ("hedef",) else (3 if s[0] == "dogma" else (1 if s[0] == "baslangic" else 2))
    x, z = float(s[i]), float(s[i + 2])
    a, b = P(x, z)
    r = 22 if s[0] in ("hedef", "baslangic") else 14
    dr.ellipse((a - r, b - r, a + r, b + r), outline=renk[s[0]], width=6)
# 10 m izgara
for g in range(-100, 110, 10):
    a, _ = P(g, 0); _, b = P(0, g)
    dr.line((a, 0, a, px), fill=(70, 70, 70), width=1)
    dr.line((0, b, px, b), fill=(70, 70, 70), width=1)
    dr.text((a + 3, 3), str(g), fill=(255, 255, 255))
    dr.text((3, b + 3), str(g), fill=(255, 255, 255))
im.save(d + "/isaretli.png")
im.crop((0, int(px * 0.55), px, px)).resize((1600, int(px * 0.45 * 1600 / px))).save(d + "/guney.png")
im.resize((1400, 1400)).save(d + "/isaretli_k.png")
