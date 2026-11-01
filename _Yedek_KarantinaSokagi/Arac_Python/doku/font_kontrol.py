# Indirilen fontlarda Turkce harflerin gercekten cizilip cizilmedigini kontrol eder (eksik glif = bos/kutu).
import sys, glob, os
from PIL import ImageFont

harfler = 'İŞĞÜÖÇışğüöç'
for p in sorted(glob.glob(os.path.join(sys.argv[1], '*.ttf'))):
    f = ImageFont.truetype(p, 64)
    eksik = []
    bos = f.getmask('￿').getbbox()  # eksik glif ornegi (notdef)
    bos_boyut = f.getbbox('￿')
    for h in harfler:
        m = f.getmask(h)
        bb = m.getbbox()
        # eksik glif notdef ile ayni boyutta kutu cizer ya da hic cizmez
        if bb is None or f.getbbox(h) == bos_boyut:
            eksik.append(h)
    print(f'{os.path.basename(p):22s} eksik: {"".join(eksik) if eksik else "yok"}')
