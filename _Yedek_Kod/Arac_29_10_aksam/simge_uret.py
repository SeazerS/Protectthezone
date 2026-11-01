# Oyun simgesi (exe / pencere): koyu karo + amber kalkan (UI_Yeni/icon_shield) + icinde koyu simsek (icon_jenerator'dan
# degil, kendi cizgisi). Kullanim: simge_uret.py <proje_kok> <cikti.png>
import sys, os
from PIL import Image, ImageDraw, ImageFilter

kok, cikti = sys.argv[1], sys.argv[2]
N = 1024
AMBER = (255, 175, 31, 255)
ZEMIN = (11, 17, 22, 255)

img = Image.new('RGBA', (N, N), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
d.rounded_rectangle([24, 24, N - 24, N - 24], radius=170, fill=ZEMIN)
d.rounded_rectangle([24, 24, N - 24, N - 24], radius=170, outline=(255, 175, 31, 90), width=10)

kalkan = Image.open(os.path.join(kok, 'Assets', 'Images', 'UI_Yeni', 'icon_shield.png')).convert('RGBA')
bb = kalkan.getchannel('A').getbbox()
kalkan = kalkan.crop(bb)
# simgedeki ic tik isaretini doldur: disaridan ulasilamayan her piksel kalkanin parcasi
dolu = kalkan.getchannel('A').point(lambda a: 255 if a > 40 else 0)
dolu = Image.merge('RGB', (dolu, dolu, dolu))
cerceveli = Image.new('RGB', (dolu.size[0] + 2, dolu.size[1] + 2), (0, 0, 0))
cerceveli.paste(dolu, (1, 1))
ImageDraw.floodfill(cerceveli, (0, 0), (255, 0, 0))
dis = cerceveli.crop((1, 1, dolu.size[0] + 1, dolu.size[1] + 1)).getchannel('G')   # dis: G=0, kalkan+ic: G=255 ya da 0?
r = cerceveli.crop((1, 1, dolu.size[0] + 1, dolu.size[1] + 1)).getchannel('R')
g = cerceveli.crop((1, 1, dolu.size[0] + 1, dolu.size[1] + 1)).getchannel('G')
# disarisi (255,0,0); kalkan (255,255,255); ic bosluk (0,0,0) -> disarisi olmayan her sey dolu
maske = Image.eval(Image.merge('RGB', (r, g, g)).convert('L'), lambda v: 0 if v == 76 else 255)
kenar = kalkan.getchannel('A')
from PIL import ImageChops
kalkan = Image.new('RGBA', kalkan.size, (255, 255, 255, 255))
kalkan.putalpha(ImageChops.lighter(maske, kenar))
olcek = 700 / max(kalkan.size)
kalkan = kalkan.resize((round(kalkan.size[0] * olcek), round(kalkan.size[1] * olcek)), Image.LANCZOS)
renkli = Image.new('RGBA', kalkan.size, AMBER)
renkli.putalpha(kalkan.getchannel('A'))
# hafif parlama
parlama = Image.new('RGBA', (N, N), (0, 0, 0, 0))
ox, oy = (N - kalkan.size[0]) // 2, (N - kalkan.size[1]) // 2 + 10
p = Image.new('RGBA', kalkan.size, (255, 175, 31, 110))
p.putalpha(kalkan.getchannel('A').point(lambda a: a * 110 // 255))
parlama.paste(p, (ox, oy), p)
parlama = parlama.filter(ImageFilter.GaussianBlur(40))
img = Image.alpha_composite(img, parlama)
img.alpha_composite(renkli, (ox, oy))

# kalkanin ortasina simsek (savunulan jenerator)
cx, cy, s = N // 2, N // 2 + 10, 1.0
simsek = [(cx + 40 * s, cy - 230 * s), (cx - 120 * s, cy + 30 * s), (cx - 5 * s, cy + 30 * s),
          (cx - 50 * s, cy + 230 * s), (cx + 120 * s, cy - 40 * s), (cx + 5 * s, cy - 40 * s)]
d = ImageDraw.Draw(img)
d.polygon(simsek, fill=ZEMIN)

img.resize((256, 256), Image.LANCZOS).save(cikti)
img.resize((64, 64), Image.LANCZOS).save(cikti.replace('.png', '_64.png'))
print('yazildi', cikti)
