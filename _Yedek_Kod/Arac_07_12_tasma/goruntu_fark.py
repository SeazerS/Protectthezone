# 07.12 gece (Fable): ayni TasmaTest karelerinin eski / yeni kodda farki. Arka plan (yagmur, sis, kamera) hep oynar: yalniz sert farklar
# (kanal farki > ESIK) 24 px hucrelerde sayilir; hucrenin %8'inden fazlasi degistiyse hucre isaretlenir.
# python goruntu_fark.py <eski klasor> <yeni klasor> <cikti klasor> [desen=_16x9.jpg]
import os, re, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter

eski, yeni, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
desen = sys.argv[4] if len(sys.argv) > 4 else "_16x9.jpg"
ESIK, HUCRE, ORAN = 70, 24, 0.08
os.makedirs(cikti, exist_ok=True)

def ad(f): return re.sub(r"^\d+_", "", f)
e = {ad(f): f for f in os.listdir(eski) if f.endswith(desen)}
y = {ad(f): f for f in os.listdir(yeni) if f.endswith(desen)}
satirlar = []
for k in sorted(set(e) & set(y)):
    a = Image.open(os.path.join(eski, e[k])).convert("RGB")
    b = Image.open(os.path.join(yeni, y[k])).convert("RGB")
    if a.size != b.size:
        satirlar.append(f"{k}\tBOYUT {a.size} {b.size}"); continue
    f = ImageChops.difference(a.filter(ImageFilter.BoxBlur(1)), b.filter(ImageFilter.BoxBlur(1))).convert("L")
    m = f.point(lambda v: 255 if v > ESIK else 0)
    w, h = m.size
    px = m.load()
    hucreler = []
    for cy in range(0, h, HUCRE):
        for cx in range(0, w, HUCRE):
            n = t = 0
            for yy in range(cy, min(cy + HUCRE, h), 2):
                for xx in range(cx, min(cx + HUCRE, w), 2):
                    t += 1
                    if px[xx, yy]: n += 1
            if t and n / t > ORAN: hucreler.append((cx, cy))
    satirlar.append(f"{k}\t{len(hucreler)} hucre")
    if hucreler:
        c = Image.new("RGB", (w * 2, h))
        c.paste(a, (0, 0)); c.paste(b, (w, 0))
        d = ImageDraw.Draw(c)
        for cx, cy in hucreler:
            for ox in (0, w):
                d.rectangle([cx + ox, cy, cx + ox + HUCRE - 1, cy + HUCRE - 1], outline=(255, 0, 255))
        c.resize((w, h // 2)).save(os.path.join(cikti, k.replace(".jpg", "_fark.jpg")), quality=85)
open(os.path.join(cikti, "fark.txt"), "w", encoding="utf-8").write("\n".join(satirlar) + "\n")
print("\n".join(satirlar))
