import sys, os
from PIL import Image, ImageDraw

# kullanim: oran_sayfa.py <cikti.jpg> <hucre_genislik> <klasor1> <klasor2> ... ; her klasorden g_*.png sirayla bir satir
cikti, gen = sys.argv[1], int(sys.argv[2])
satirlar = []
for k in sys.argv[3:]:
    dosyalar = sorted(f for f in os.listdir(k) if f.startswith('g_') and f.endswith('.png'))
    satir = []
    for d in dosyalar:
        im = Image.open(os.path.join(k, d)).convert('RGB')
        im = im.resize((gen, int(im.height * gen / im.width)), Image.LANCZOS)
        ImageDraw.Draw(im).text((4, 3), os.path.basename(k) + ' ' + d[2:7], fill=(255, 220, 120))
        satir.append(im)
    satirlar.append(satir)
yuk = sum(max(i.height for i in s) for s in satirlar)
sayfa = Image.new('RGB', (gen * max(len(s) for s in satirlar), yuk), (30, 30, 30))
y = 0
for s in satirlar:
    for i, im in enumerate(s):
        sayfa.paste(im, (i * gen, y))
    y += max(i.height for i in s)
sayfa.save(cikti, quality=88)
print(cikti, sayfa.size)
