import sys
from PIL import Image
d = "X:/atmosfer/"
ad = ["000_kutu_gunduz", "014_kutu_gece", "003_boss_gecis", "007_boss_gecis", "011_boss_gecis", "013_boss_gece"]
W, H = 640, 360
m = Image.new("RGB", (W * 3, H * 2))
for i, a in enumerate(ad):
    im = Image.open(d + a + ".jpg").resize((W, H))
    m.paste(im, ((i % 3) * W, (i // 3) * H))
m.save(d + "montaj.jpg", quality=88)
c = Image.new("RGB", (480, 240))
for i, a in enumerate(["001_nisan_sniper", "002_nisan_ak"]):
    im = Image.open(d + a + ".jpg")
    x, y = im.width // 2, im.height // 2
    c.paste(im.crop((x - 60, y - 60, x + 60, y + 60)).resize((240, 240), Image.NEAREST), (i * 240, 0))
c.save(d + "nisan.png")
print("ok")
