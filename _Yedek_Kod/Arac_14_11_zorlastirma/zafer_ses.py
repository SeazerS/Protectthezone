# zafer sesleri (14.11 gece): zafer_vurus (son zombi düşünce: derin darbe + yükselen pad), zafer_sting (ZAFER yazısı: majör akor vuruşu + çan arpeji)
import sys, os, math, wave, struct
import numpy as np

SR = 44100
cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)

def yaz(ad, x):
    x = np.clip(x / (np.max(np.abs(x)) + 1e-9) * 0.89, -1, 1)
    with wave.open(os.path.join(cikti, ad), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())

def t_of(sure): return np.arange(int(SR * sure)) / SR

def lowpass(x, kesim):
    # tek kutuplu, python döngüsüz: üstel ortalama (frekans yaklaşık)
    a = math.exp(-2 * math.pi * kesim / SR)
    y = np.empty_like(x); z = 0.0
    for i in range(len(x)):
        z = a * z + (1 - a) * x[i]; y[i] = z
    return y

def reverb(x, sure=1.6, kazanc=0.35):
    n = int(SR * sure)
    rng = np.random.default_rng(3)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * sure / 4.5))
    ir /= math.sqrt(float(np.sum(ir * ir))) * 3.0
    ir[0] = 1.0
    y = np.convolve(x, ir)
    return np.pad(x, (0, n - 1)) * (1 - kazanc) + y * kazanc

def saw(f, t, det=0.0):
    ph = (t * f * (1 + det)) % 1.0
    return 2 * ph - 1

# 1) ZAFER VURUŞU: alt darbe (60 -> 32 Hz), kısa gürültü patlaması, 0.3 sn sonra yükselen pad (A2 E3 A3 C#4), 3.2 sn
t = t_of(3.2)
f = 60 * np.exp(-t * 2.2) + 32
darbe = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 3.2)
rng = np.random.default_rng(7)
gurultu = rng.standard_normal(len(t)) * np.exp(-t * 18)
gurultu = lowpass(gurultu, 1800) * 2.5
pad = np.zeros_like(t)
for i, nota in enumerate([110.0, 164.81, 220.0, 277.18]):
    for det in (-0.006, 0.0, 0.006):
        pad += saw(nota, t, det) * (0.9 - i * 0.15)
pad = lowpass(pad, 900)
zarf = np.clip((t - 0.25) / 1.6, 0, 1) ** 1.6 * np.exp(-np.clip(t - 2.2, 0, None) * 2.5)
pad *= zarf * 0.22
vurus = darbe * 1.0 + gurultu * 0.5 + pad
vurus = reverb(vurus, 1.4, 0.3)
yaz("zafer_vurus.wav", vurus)

# 2) ZAFER STING: D majör vuruş (D3 A3 D4 F#4 A4, testere + kare karışımı), çan arpeji (D5 F#5 A5 D6), 4.5 sn
t = t_of(4.5)
akor = np.zeros_like(t)
for i, nota in enumerate([146.83, 220.0, 293.66, 369.99, 440.0]):
    for det in (-0.005, 0.0, 0.005):
        s = saw(nota, t, det)
        k = np.sign(np.sin(2 * np.pi * nota * (1 + det) * t)) * 0.35
        akor += (s + k) * (1.0 - i * 0.12)
akor = lowpass(akor, 1400)
zarf = np.minimum(t / 0.012, 1) * np.exp(-t * 1.1) * (1 - np.exp(-t * 60))
akor *= zarf * 0.5
# önce kısa bir hava (yükselen gürültü süpürmesi) 0.35 sn
rng = np.random.default_rng(11)
hava = rng.standard_normal(len(t)) * np.where(t < 0.35, (t / 0.35) ** 2, 0) * 0.35
hava = lowpass(hava, 2500)
# çan arpeji
can = np.zeros_like(t)
for i, nota in enumerate([587.33, 739.99, 880.0, 1174.66]):
    bas = 0.05 + i * 0.13
    tt = np.clip(t - bas, 0, None)
    ton = (np.sin(2 * np.pi * nota * tt) + 0.35 * np.sin(2 * np.pi * nota * 2.76 * tt) * np.exp(-tt * 6) + 0.2 * np.sin(2 * np.pi * nota * 4.07 * tt) * np.exp(-tt * 9))
    can += ton * np.exp(-tt * 2.2) * np.where(t >= bas, 1, 0) * (0.9 - i * 0.1)
sting = akor + can * 0.32
sting = np.concatenate([hava[: int(0.35 * SR)] * 0.8, sting])
sting = reverb(sting, 2.2, 0.38)
yaz("zafer_sting.wav", sting)
print("yazildi:", os.listdir(cikti))
