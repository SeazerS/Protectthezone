# Uretilen WAV'larin spektrogram + dalga formu kontakt sayfasi (gorsel kontrol icin).
import sys, os, glob, wave
import numpy as np
from scipy import signal
from PIL import Image, ImageDraw, ImageFont

klasorler = sys.argv[1:-1]
cikti = sys.argv[-1]
dosyalar = []
for k in klasorler:
    dosyalar += sorted(glob.glob(os.path.join(k, '*.wav')))

G, Y = 360, 200
sutun = 4
satir = (len(dosyalar) + sutun - 1) // sutun
sayfa = Image.new('RGB', (sutun * G, satir * (Y + 22)), (12, 12, 16))
d = ImageDraw.Draw(sayfa)
try:
    font = ImageFont.truetype('arial.ttf', 13)
except Exception:
    font = ImageFont.load_default()

for i, p in enumerate(dosyalar):
    with wave.open(p) as w:
        sr = w.getframerate(); ch = w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float64) / 32768
    if ch > 1:
        x = x.reshape(-1, ch).mean(axis=1)
    f, t, S = signal.spectrogram(x, sr, nperseg=1024, noverlap=768)
    S = 10 * np.log10(S + 1e-12)
    S = np.clip((S - (S.max() - 80)) / 80, 0, 1)
    # log frekans ekseni 40 Hz - 16 kHz
    hedef_f = np.geomspace(40, 16000, Y - 60)
    satirlar = np.array([np.interp(hedef_f, f, S[:, j]) for j in range(S.shape[1])]).T
    img = (np.stack([satirlar ** 0.8, satirlar ** 1.6, satirlar ** 3.0], -1) * 255).astype(np.uint8)[::-1]
    spek = Image.fromarray(img).resize((G - 10, Y - 60))
    ox, oy = (i % sutun) * G, (i // sutun) * (Y + 22)
    sayfa.paste(spek, (ox + 5, oy + 22))
    # dalga formu (zarf)
    n = len(x)
    parca = max(1, n // (G - 10))
    zarf = np.abs(x[:parca * (G - 10)]).reshape(-1, parca).max(axis=1)
    for j, v in enumerate(zarf):
        h = int(v * 34)
        d.line([(ox + 5 + j, oy + Y - 2 - h), (ox + 5 + j, oy + Y - 2)], fill=(90, 200, 120) if v < 0.98 else (255, 60, 60))
    d.text((ox + 6, oy + 4), f'{os.path.basename(p)[:-4]}  {n / sr:.1f}s', fill=(230, 230, 230), font=font)
sayfa.save(cikti)
print('kaydedildi', cikti, len(dosyalar), 'dosya')
