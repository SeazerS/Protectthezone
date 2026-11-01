# Menu + savunma belirginlestirme varliklari: ikonlar (mevcut UI_Yeni tarzinda, beyaz, 4x orneklem), jenerator
# cevresine konan tehlike seridi dokusu, menu dugme sesleri.
# Kullanim: python menu_varlik_uret.py <proje_kok>   (Pillow + numpy; ses icin ../ses/dsp.py)
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

KOK = sys.argv[1]
UI = os.path.join(KOK, 'Assets', 'Images', 'UI_Yeni')
SAV = os.path.join(KOK, 'Assets', 'Images', 'Savunma')
SES = os.path.join(KOK, 'Assets', 'Audio', 'Uretilen')
for d in (UI, SAV, SES):
    os.makedirs(d, exist_ok=True)
S = 4
W = (255, 255, 255, 255)
CL = (255, 255, 255, 0)


def tuval(w, h):
    return Image.new('RGBA', (w * S, h * S), CL)


def bitir(img, yol, w, h):
    img.resize((w, h), Image.LANCZOS).save(yol)
    print('yazildi', os.path.relpath(yol, KOK))


# ---- jenerator simgesi: govde cercevesi + tasima kolu + ayaklar + ortada simsek (1024 uzayi -> 256)
img = tuval(256, 256)
d = ImageDraw.Draw(img)
d.rounded_rectangle((150, 330, 874, 790), radius=80, fill=W)
d.rounded_rectangle((204, 384, 820, 736), radius=42, fill=CL)
for x in (290, 682):                                   # tasima kolunun ayaklari
    d.rounded_rectangle((x, 196, x + 52, 340), radius=20, fill=W)
d.rounded_rectangle((290, 170, 734, 226), radius=28, fill=W)   # kol
for x0 in (250, 664):                                  # ayaklar
    d.rounded_rectangle((x0, 770, x0 + 110, 858), radius=22, fill=W)
simsek = [(586, 410), (408, 592), (502, 592), (440, 716), (634, 520), (538, 520), (614, 410)]
d.polygon(simsek, fill=W)
bitir(img, os.path.join(UI, 'icon_jenerator.png'), 256, 256)

# ---- ekran disi yon oku (yukari bakar; kod cevirir)
img = tuval(128, 128)
d = ImageDraw.Draw(img)
d.polygon([(256, 40), (468, 420), (256, 330), (44, 420)], fill=W)
bitir(img, os.path.join(UI, 'isaret_ok.png'), 128, 128)

# ---- rozet cercevesi (halka) ve isaret ucu (asagi bakan kucuk ucgen)
img = tuval(64, 64)
d = ImageDraw.Draw(img)
d.ellipse((0, 0, 64 * S - 1, 64 * S - 1), fill=W)
d.ellipse((4 * S, 4 * S, 60 * S - 1, 60 * S - 1), fill=CL)
bitir(img, os.path.join(UI, 'ui_circle_stroke.png'), 64, 64)
img = tuval(32, 32)
d = ImageDraw.Draw(img)
d.polygon([(8, 16), (120, 16), (64, 108)], fill=W)
bitir(img, os.path.join(UI, 'isaret_uc.png'), 32, 32)

# ---- tehlike seridi cercevesi (yere): 45 derece sari / siyah seritler, asinmis boya, ici ve disi seffaf
N = 512
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
kenar = np.minimum(np.minimum(xx, N - 1 - xx), np.minimum(yy, N - 1 - yy))
bant = (kenar >= 10) & (kenar < 66)
serit = (((xx + yy) // 34) % 2) == 0
rng = np.random.default_rng(29)
gurultu = np.asarray(Image.fromarray((rng.random((N // 8, N // 8)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), np.float32) / 255
ince = rng.random((N, N)).astype(np.float32)
asinma = np.clip((gurultu - 0.18) * 2.2, 0, 1) * (0.75 + 0.25 * ince)
renk = np.zeros((N, N, 4), np.float32)
renk[..., 0] = np.where(serit, 0.96, 0.07)
renk[..., 1] = np.where(serit, 0.73, 0.07)
renk[..., 2] = np.where(serit, 0.06, 0.07)
yumusak = np.clip(np.minimum(kenar - 10, 66 - kenar) / 2.0, 0, 1)       # bant kenari 2 px yumusak
renk[..., 3] = np.where(bant, 0.93 * yumusak * np.clip(asinma + 0.25, 0, 1), 0)
Image.fromarray((renk * 255).astype(np.uint8), 'RGBA').save(os.path.join(SAV, 'savunma_zemin_rgba.png'))
print('yazildi Assets/Images/Savunma/savunma_zemin_rgba.png')

# ---- ana menu: soldan kararan gecis (dugmeler okunsun) ve kenar vinyeti (beyaz; Image rengiyle karartilir)
MENU = os.path.join(KOK, 'Assets', 'Images', 'Menu')
os.makedirs(MENU, exist_ok=True)
x = np.linspace(0, 1, 512, dtype=np.float32)
a = np.clip(1 - x / 0.78, 0, 1) ** 1.6
img = np.zeros((8, 512, 4), np.float32)
img[..., :3] = 1.0
img[..., 3] = a[None, :]
Image.fromarray((img * 255).astype(np.uint8), 'RGBA').save(os.path.join(MENU, 'menu_sol_karartma.png'))
yy, xx = np.mgrid[0:512, 0:512].astype(np.float32)
r = np.sqrt(((xx + 0.5) / 512 * 2 - 1) ** 2 + ((yy + 0.5) / 512 * 2 - 1) ** 2)
v = np.clip((r - 0.55) / (1.35 - 0.55), 0, 1)
v = v * v * (3 - 2 * v)
img = np.zeros((512, 512, 4), np.float32)
img[..., :3] = 1.0
img[..., 3] = v
Image.fromarray((img * 255).astype(np.uint8), 'RGBA').save(os.path.join(MENU, 'menu_vinyet.png'))
print('yazildi Assets/Images/Menu/menu_sol_karartma.png, menu_vinyet.png')

# ---- menu dugme sesleri (kisa, kuru): uzerine gelince tik, basinca tok onay
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'ses'))
from dsp import tohum, sure, zaman, beyaz, bant as bant_f, alcak, zarf_ust, normalle_tepe, kenar_yumusat, kaydet, modal

tohum(1029)
n = sure(0.045)
tik = bant_f(beyaz(n), 1800, 6500) * zarf_ust(n, 0.0008, 0.012)
tik = tik + 0.35 * np.sin(2 * np.pi * 2400 * zaman(n)) * zarf_ust(n, 0.0005, 0.008)
kaydet(os.path.join(SES, 'ui_uzerine.wav'), kenar_yumusat(normalle_tepe(tik, -6.0), 0.0005, 0.01))
n = sure(0.22)
govde = modal(n, [(180, 1.0, 0.09), (410, 0.5, 0.05), (980, 0.25, 0.025)], vurus_gurultu=0.5, vurus_bant=(900, 5000), vurus_sure=0.006)
kaydet(os.path.join(SES, 'ui_onay.wav'), kenar_yumusat(normalle_tepe(alcak(govde, 4000), -3.0), 0.001, 0.05))
print('yazildi ui_uzerine.wav, ui_onay.wav')
