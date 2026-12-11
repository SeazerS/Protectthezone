# 08.12 inceleme paftasi: seri karelerini isaretli dizer (kirmizi = olcum isareti, yesil = inceleme basi / sonu).
# python pafta0812.py <kare klasoru> <seri onek> <cikti onek> [sutun=6] [satir=5] [kirp=1]
# kirp=1: sol ust gokyuzu / HUD atilir (x %25-100, y %15-100), silah bolgesi buyur.
import csv, glob, os, sys
from PIL import Image, ImageDraw

klasor, onek, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
sutun = int(sys.argv[4]) if len(sys.argv) > 4 else 6
satir = int(sys.argv[5]) if len(sys.argv) > 5 else 5
kirp = (sys.argv[6] if len(sys.argv) > 6 else "1") == "1"

olcum = {}
p = os.path.join(klasor, "olcum.csv")
if os.path.exists(p):
    for r in csv.DictReader(open(p, encoding="utf-8")):
        olcum[f"{r['seri']}_{int(r['i']):03d}"] = r

dosyalar = sorted(glob.glob(os.path.join(klasor, onek + "_[0-9][0-9][0-9].jpg")))
if not dosyalar:
    raise SystemExit("kare yok: " + onek)
TW = 384
ornek = Image.open(dosyalar[0])
W, H = ornek.size
kutu = (int(W * 0.25), int(H * 0.15), W, H) if kirp else (0, 0, W, H)
TH = int(TW * (kutu[3] - kutu[1]) / (kutu[2] - kutu[0]))
ETIKET = 30
sayfa_boy = sutun * satir
for s in range(0, len(dosyalar), sayfa_boy):
    grup = dosyalar[s:s + sayfa_boy]
    rows = (len(grup) + sutun - 1) // sutun
    pafta = Image.new("RGB", (sutun * TW, rows * (TH + ETIKET)), (12, 12, 14))
    d = ImageDraw.Draw(pafta)
    for i, f in enumerate(grup):
        ad = os.path.basename(f)[:-4]
        im = Image.open(f).convert("RGB").crop(kutu).resize((TW, TH))
        x, y = (i % sutun) * TW, (i // sutun) * (TH + ETIKET)
        pafta.paste(im, (x, y + ETIKET))
        r = olcum.get(ad, {})
        isr = r.get("isaret", "")
        t = r.get("inc_t", "")
        ana = [z for z in isr.split("|") if z and z not in ("BAS", "SON")]
        renk = (230, 40, 30) if ana else ((60, 200, 90) if isr else None)
        if renk:
            d.rectangle([x + 1, y + ETIKET + 1, x + TW - 2, y + ETIKET + TH - 2], outline=renk, width=4)
        no = ad[len(onek) + 1:]
        d.text((x + 4, y + 2), f"{no} t {t}", fill=(255, 190, 60))
        if isr:
            d.text((x + 4, y + 15), isr[:48], fill=renk or (200, 200, 200))
    hedef = f"{cikti}_{s // sayfa_boy + 1}.jpg"
    pafta.save(hedef, quality=84)
    print(hedef, len(grup))
