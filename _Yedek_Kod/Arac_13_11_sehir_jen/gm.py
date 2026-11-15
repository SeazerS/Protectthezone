import glob
from PIL import Image
fs = sorted(glob.glob("X:/jen/giris/*giris_*.jpg"))
W, H = 640, 360
m = Image.new("RGB", (W * 2, H * 5))
for i, f in enumerate(fs[:10]):
    m.paste(Image.open(f).resize((W, H)), ((i % 2) * W, (i // 2) * H))
m.save("X:/jen/giris/giris_montaj.jpg", quality=86)
