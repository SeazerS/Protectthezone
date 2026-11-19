"""kullanicinin WinterAp logosunu (siyah fonlu resim) marka karti icin katmanlara ayirir:
amblem (W + gozler), gozler (parlak cyan yariklar), amblem_koyu (enerjisiz hali), amblem_kenar (elektrik kenar parlamasi), yazi (WinterAp krom yazi),
ayrica isinlar / flare / kivilcim dokulari. kullanim: python logo_isle.py <kaynak resim> <unity cikti> <masaustu cikti>
"""
import os, sys
import numpy as np
from PIL import Image, ImageFilter

KAYNAK, UNITY, MASA = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(UNITY, exist_ok=True); os.makedirs(MASA, exist_ok=True)
OLCEK = 2


def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)


def kaydet(arr, yol):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA").save(yol, optimize=True)


src = Image.open(KAYNAK).convert("RGB")
src = src.resize((src.width * OLCEK, src.height * OLCEK), Image.LANCZOS)
src = src.filter(ImageFilter.UnsharpMask(radius=2, percent=60, threshold=2))
a = np.asarray(src).astype(np.float32)
H, W, _ = a.shape
# siyah fon -> saydam: en parlak kanala gore yumusak esik
mx = a.max(axis=2)
alfa = smooth((mx - 8) / 42.0)
rgba = np.concatenate([a, (alfa * 255)[..., None]], axis=2)
kaydet(rgba, os.path.join(MASA, "winterap_logo_saydam.png"))

# amblem / yazi ayrimi: satir alfa toplami, %50-%72 arasinda en bos satir
satir = alfa.sum(axis=1)
y0, y1 = int(H * 0.5), int(H * 0.74)
bos = y0 + int(np.argmin(satir[y0:y1]))
print("ayrim satiri", bos, "/", H)
amb = rgba[:bos].copy(); yz = rgba[bos:].copy()


def kirp(arr, pay=12):
    m = arr[..., 3] > 6
    ys, xs = np.where(m)
    y0_, y1_, x0_, x1_ = max(0, ys.min() - pay), min(arr.shape[0], ys.max() + pay), max(0, xs.min() - pay), min(arr.shape[1], xs.max() + pay)
    return arr[y0_:y1_, x0_:x1_]


amb = kirp(amb); yz = kirp(yz)
# amblemi kare tuvale ortala (donme / olcek icin)
n = max(amb.shape[0], amb.shape[1]) + 60
kare = np.zeros((n, n, 4), dtype=np.float32)
oy, ox = (n - amb.shape[0]) // 2, (n - amb.shape[1]) // 2
kare[oy:oy + amb.shape[0], ox:ox + amb.shape[1]] = amb
amb = kare
kaydet(amb, os.path.join(UNITY, "amblem.png"))
kaydet(yz, os.path.join(UNITY, "yazi.png"))
kaydet(amb, os.path.join(MASA, "winterap_amblem_saydam.png"))
kaydet(yz, os.path.join(MASA, "winterap_yazi_saydam.png"))

# gozler: amblemin orta bandinda parlak cyan (g yuksek, b yuksek, r dusuk) pikseller
r, g, b, al = amb[..., 0], amb[..., 1], amb[..., 2], amb[..., 3]
hh, ww = al.shape
yy, xx = np.mgrid[0:hh, 0:ww]
# gozler: orta bantta, ortadaki tepe ucgeni haric, cyan-beyaz (yesil ve mavi cok yuksek) pikseller
bant = (yy > hh * 0.40) & (yy < hh * 0.57) & (xx > ww * 0.24) & (xx < ww * 0.76) & ~((xx > ww * 0.42) & (xx < ww * 0.58))
goz = (g > 185) & (b > 215) & (al > 100) & bant
gozm = Image.fromarray((goz * 255).astype(np.uint8), "L").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.5))
gozm = np.asarray(gozm).astype(np.float32) / 255.0
gy, gx = np.where(goz)
print("goz pikseli", int(goz.sum()), "merkez (normalize) x %.3f y %.3f" % (gx.mean() / ww, gy.mean() / hh) if len(gx) else "yok")
gozler = amb.copy(); gozler[..., 3] = al * gozm
# gozlere parlama: genis cyan halo
halo = np.asarray(Image.fromarray((gozm * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(22))).astype(np.float32) / 255.0
gl = np.zeros_like(amb); gl[..., 0] = 120; gl[..., 1] = 230; gl[..., 2] = 255; gl[..., 3] = halo * 255 * 0.9
kaydet(gl, os.path.join(UNITY, "goz_halo.png"))
kaydet(gozler, os.path.join(UNITY, "gozler.png"))
# enerjisiz amblem: koyu, mavi tonlu, gozler kapali (ayni alfa)
lum = 0.299 * r + 0.587 * g + 0.114 * b
koyu = np.zeros_like(amb)
koyu[..., 0] = lum * 0.10; koyu[..., 1] = lum * 0.16; koyu[..., 2] = lum * 0.30
koyu[..., 3] = al * (1 - gozm * 0.85)
kaydet(koyu, os.path.join(UNITY, "amblem_koyu.png"))
# elektrik kenar parlamasi: alfa kenari (gradyan) + blur, cyan
ka = Image.fromarray(al.astype(np.uint8), "L")
kenar = np.asarray(ka.filter(ImageFilter.FIND_EDGES)).astype(np.float32) / 255.0
kenar = np.asarray(Image.fromarray((np.clip(kenar * 3, 0, 1) * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(3))).astype(np.float32) / 255.0
ke = np.zeros_like(amb); ke[..., 0] = 90; ke[..., 1] = 200; ke[..., 2] = 255; ke[..., 3] = np.clip(kenar * 1.6, 0, 1) * 255
kaydet(ke, os.path.join(UNITY, "amblem_kenar.png"))
# dis parlama (amblem alfasinin genis blur'u)
dis = np.asarray(ka.filter(ImageFilter.GaussianBlur(40))).astype(np.float32) / 255.0
dp = np.zeros_like(amb); dp[..., 0] = 40; dp[..., 1] = 140; dp[..., 2] = 255; dp[..., 3] = dis * 255 * 0.8
kaydet(dp, os.path.join(UNITY, "amblem_parlama.png"))

# isinlar: acisal modulasyonlu radyal doku (arkada yavas doner)
N = 1024; yy, xx = np.mgrid[0:N, 0:N]; cx = cy = N / 2
ang = np.arctan2(yy - cy, xx - cx); rr = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / (N / 2)
isin = (np.sin(ang * 9 + 0.3) ** 2) ** 6 * 0.6 + (np.sin(ang * 5 - 1.1) ** 2) ** 10 * 0.5
isin *= np.clip(1 - rr, 0, 1) ** 1.2 * smooth((rr - 0.05) / 0.2)
ir = np.zeros((N, N, 4), dtype=np.float32); ir[..., 0] = 60; ir[..., 1] = 150; ir[..., 2] = 255; ir[..., 3] = np.clip(isin, 0, 1) * 255
kaydet(ir, os.path.join(UNITY, "isinlar.png"))
# anamorfik flare: yatay ince parlama
Wf, Hf = 1024, 96; yy, xx = np.mgrid[0:Hf, 0:Wf]
fx = 1 - abs(xx - Wf / 2) / (Wf / 2); fy = 1 - abs(yy - Hf / 2) / (Hf / 2)
fl = np.clip(fx, 0, 1) ** 2.2 * np.clip(fy, 0, 1) ** 1.6
fr = np.zeros((Hf, Wf, 4), dtype=np.float32); fr[..., 0] = 170; fr[..., 1] = 240; fr[..., 2] = 255; fr[..., 3] = fl * 255
kaydet(fr, os.path.join(UNITY, "flare.png"))
# kivilcim (kucuk parlak nokta) + yumusak radyal parlama
for ad, boy, guc in (("kivilcim", 32, 1.2), ("parlama", 512, 2.4)):
    yy, xx = np.mgrid[0:boy, 0:boy]; rr = np.sqrt((xx - boy / 2) ** 2 + (yy - boy / 2) ** 2) / (boy / 2)
    p = np.clip(1 - rr, 0, 1) ** guc
    im = np.zeros((boy, boy, 4), dtype=np.float32); im[..., :3] = 255; im[..., 3] = p * 255
    kaydet(im, os.path.join(UNITY, ad + ".png"))
# masaustu onizleme: koyu fonda amblem + yazi
on = Image.new("RGBA", (1920, 1080), (4, 8, 16, 255))
am = Image.fromarray(np.clip(amb, 0, 255).astype(np.uint8), "RGBA"); am = am.resize((640, int(640 * am.height / am.width)), Image.LANCZOS)
yi = Image.fromarray(np.clip(yz, 0, 255).astype(np.uint8), "RGBA"); yi = yi.resize((760, int(760 * yi.height / yi.width)), Image.LANCZOS)
on.alpha_composite(am, ((1920 - am.width) // 2, 150)); on.alpha_composite(yi, ((1920 - yi.width) // 2, 150 + am.height + 40))
on.convert("RGB").save(os.path.join(MASA, "onizleme_kart.png"))
print("amblem", amb.shape, "yazi", yz.shape)
