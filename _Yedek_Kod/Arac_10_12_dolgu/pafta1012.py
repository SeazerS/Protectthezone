# 10.12 dolgu isigi: keles / pompali / balta karanlikta isikli karelerini tek paftada yan yana dizer.
# python pafta1012.py <kare klasoru> <cikti.jpg>
import os, sys
from PIL import Image, ImageDraw

klasor, cikti = sys.argv[1], sys.argv[2]
adlar = ["keles", "pompali", "balta"]
TW, TH, ETIKET = 960, 540, 34
pafta = Image.new("RGB", (TW * len(adlar), TH + ETIKET), (12, 12, 14))
d = ImageDraw.Draw(pafta)
for i, ad in enumerate(adlar):
    f = os.path.join(klasor, ad + "_karanlik_isikli.jpg")
    etiket = ad + " - karanlik, dolgu isigi acik"
    if not os.path.exists(f):
        f = os.path.join(klasor, ad + "_karanlik_isikli_deneme.jpg")
        etiket = ad + " - karanlik, DENEME (oyunda dolgu kapali)"
    if not os.path.exists(f):
        continue
    im = Image.open(f).convert("RGB").resize((TW, TH))
    pafta.paste(im, (i * TW, ETIKET))
    d.text((i * TW + 12, 9), etiket, fill=(230, 220, 200))
pafta.save(cikti, quality=90)
print("ok", cikti)
