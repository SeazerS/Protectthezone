# 17.11: (1) KAYIP sesi "savunma coktu" uretir (jenerator sonmesi: elektrik catlagi + alt gumbur + alcalan ugultu + role tiklari + trafo ugultusu)
#        (2) MermiBitis.wav'i (bos silah tetik sesi; tam seviyede, 1651 ornek kirpilmisti, projenin en yuksek sesi) kisip yumusatir
# python kayip_ses_uret.py <proje kok>
import os, sys, shutil, wave, struct, random
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ses_olc import wav_oku

SR = 44100
kok = sys.argv[1]
rnd = np.random.default_rng(1711)

def lp(x, fc):
    # tek kutuplu alcak geciren (stabil, hizli): y[n] = y[n-1] + a (x[n] - y[n-1])
    a = 1 - np.exp(-2 * np.pi * fc / SR)
    y = np.empty_like(x); s = 0.0
    for i in range(len(x)):
        s += a * (x[i] - s); y[i] = s
    return y

def hp(x, fc): return x - lp(x, fc)

def yaz(yol, x, kanal=1, sr=SR):
    x = np.clip(x, -1, 1)
    v = (x * 32767).astype('<i2')
    with wave.open(yol, 'wb') as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(sr); w.writeframes(v.tobytes())

# ------------------------------------------------------------------ savunma_coktu.wav
S = 3.0
n = int(SR * S); t = np.arange(n) / SR
ses = np.zeros(n)

# 1) elektrik catlagi: yuksek geciren gurultu, cok kisa
c = hp(rnd.standard_normal(n), 1500) * np.exp(-t / 0.018) * (t < 0.12)
ses += 0.9 * c / max(1e-9, np.abs(c).max())

# 2) alt gumbur: 70 -> 38 Hz inen sinus
f = 38 + 32 * np.exp(-t / 0.25)
faz = 2 * np.pi * np.cumsum(f) / SR
ses += 0.85 * np.sin(faz) * np.exp(-t / 0.42) * np.clip((t - 0.02) / 0.02, 0, 1)

# 3) alcalan ugultu (motor / jenerator durur): frekans 380 Hz'den ~35 Hz'e, ust harmonikler once kaybolur
fm = 35 + 345 * np.exp(-t / 0.85)
fazm = 2 * np.pi * np.cumsum(fm) / SR
vinc = np.zeros(n)
for k in range(1, 6):
    vinc += np.sin(k * fazm) / k * np.exp(-t * (k - 1) * 0.9)
ses += 0.34 * vinc * np.exp(-t / 1.05) * np.clip((t - 0.03) / 0.04, 0, 1) * (t < 2.5)

# 4) role / sigorta tiklari
for ani, gen in ((0.42, 0.55), (0.78, 0.42), (1.22, 0.32)):
    m = (t >= ani) & (t < ani + 0.12)
    g = hp(rnd.standard_normal(n), 400) * m * np.exp(-(t - ani) / 0.012)
    ton = np.sin(2 * np.pi * 150 * (t - ani)) * m * np.exp(-(t - ani) / 0.03)
    ses += gen * (0.6 * g / max(1e-9, np.abs(g).max()) + 0.5 * ton)

# 5) trafo ugultusu (100 + 200 Hz) kuyrukta sonerek
ses += 0.13 * (np.sin(2 * np.pi * 100 * t) + 0.5 * np.sin(2 * np.pi * 200 * t)) * np.exp(-t / 1.3) * np.clip((t - 0.1) / 0.3, 0, 1)

# 6) alcak gurultu (genis gumbur kuyrugu)
r = lp(rnd.standard_normal(n), 260) * np.exp(-t / 0.8)
ses += 0.5 * r / max(1e-9, np.abs(r).max()) * 0.5

ses *= np.clip((S - t) / 0.25, 0, 1)                    # son 0.25 sn sonum
ses /= np.abs(ses).max(); ses *= 0.71                   # tepe -3 dBFS
rms = np.sqrt((ses ** 2).mean()); print(f'savunma_coktu: tepe -3.0 dBFS, rms {20 * np.log10(rms):.1f} dBFS')
cikti = os.path.join(kok, 'Assets', 'Resources', 'Kayip')
os.makedirs(cikti, exist_ok=True)
yaz(os.path.join(cikti, 'savunma_coktu.wav'), ses)
meta = os.path.join(cikti, 'savunma_coktu.wav.meta')
if not os.path.exists(meta):
    kaynak = open(os.path.join(kok, 'Assets', 'Resources', 'Zafer', 'zafer_sting.wav.meta'), encoding='utf-8').read()
    import re, uuid
    open(meta, 'w', encoding='utf-8', newline='\n').write(re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, kaynak, count=1))
    print('meta yazildi (yeni guid)')

# ------------------------------------------------------------------ MermiBitis.wav
yol = os.path.join(kok, 'Assets', 'Audio', 'Other', 'MermiBitis.wav')
yedek = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'orijinal', 'MermiBitis.wav')
if not os.path.exists(yedek):
    os.makedirs(os.path.dirname(yedek), exist_ok=True); shutil.copy2(yol, yedek)
x, sr, kanal, bit = wav_oku(yedek)           # her zaman orijinalden
x = x.copy()
# kirpilmis tepeleri yumusak sinirla, sonra seviyeyi RMS -20 dBFS civarina indir, sona kisa sonum
x = np.tanh(x * 1.6) / np.tanh(1.6)
rms0 = np.sqrt((x.mean(axis=1) ** 2).mean())
x *= (10 ** (-20 / 20)) / rms0
m = len(x); x *= np.clip((m - np.arange(m)) / (0.06 * sr), 0, 1)[:, None]
print(f'MermiBitis: tepe {20 * np.log10(np.abs(x).max()):.1f} dBFS, rms {20 * np.log10(np.sqrt((x.mean(axis=1) ** 2).mean())):.1f} dBFS')
yaz(yol, x if kanal > 1 else x[:, 0], kanal=kanal, sr=sr)
