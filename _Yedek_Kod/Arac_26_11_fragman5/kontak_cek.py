# cekim kontak sayfasi: her n karede bir kucuk resim, ustunde kare no + o anki seg; segmentler sayfalara bolunur
# python kontak_cek.py <cekim klasoru> [adim=10] [sutun=8] [-seg ad1,ad2]
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont

kl = sys.argv[1]
adim = int(sys.argv[2]) if len(sys.argv) > 2 and sys.argv[2].isdigit() else 10
sutun = int(sys.argv[3]) if len(sys.argv) > 3 and sys.argv[3].isdigit() else 8
sec = sys.argv[sys.argv.index("-seg") + 1].split(",") if "-seg" in sys.argv else None
kareler = sorted(glob.glob(os.path.join(kl, "f_*.jpg")))
n = len(kareler)
seg = []
for satir in open(os.path.join(kl, "olaylar.txt"), encoding="utf-8"):
    p = satir.rstrip("\n").split("|")
    if len(p) >= 3 and p[1] == "seg": seg.append((int(p[0]), p[2]))
seg.append((n, "SON"))
f = ImageFont.truetype("arial.ttf", 18)
for si in range(len(seg) - 1):
    a, ad = seg[si]; b = seg[si + 1][0]
    if sec and ad not in sec: continue
    idx = list(range(a, b, adim))
    if not idx: continue
    w, h = 320, 180
    sat = (len(idx) + sutun - 1) // sutun
    L = Image.new("RGB", (w * sutun, (h + 22) * sat), (20, 20, 20))
    d = ImageDraw.Draw(L)
    for j, i in enumerate(idx):
        im = Image.open(kareler[i]).resize((w, h))
        x, y = (j % sutun) * w, (j // sutun) * (h + 22)
        L.paste(im, (x, y + 22))
        d.text((x + 4, y + 2), f"{ad} {i}", fill=(255, 200, 80), font=f)
    yol = os.path.join(kl, f"kontak_{si:02d}_{ad}.jpg")
    L.save(yol, quality=80)
    print(yol, len(idx))
