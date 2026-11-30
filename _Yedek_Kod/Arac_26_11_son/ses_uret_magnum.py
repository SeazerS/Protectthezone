# 26.11: magnum incelemesinde tetik korkuluğu etrafında 2 tur çevirme sesi. Sentez nota / çın YOK; oyundaki gerçek kayıtlardan dilimler:
#   balta_savur_1..3   (savuruş havası)       -> her turda bir "vuf", perde x1.55 (küçük, hızlı nesne), şiddet açısal hızla
#   metal_gicirti_1    (metal gıcırtısı)       -> korkuluk parmakta dönerken çok kısık sürtünme, 2-6 kHz
#   magnum_horoz       (horoz tıkı)            -> başta parmak korkuluğa girerken hafif metal tık (3 kHz üstü)
#   carpma_karton_1 + silah_kaldir_magnum      -> sonda kabza avuca oturur (yumuşak tok darbe + tutuş hışırtısı)
# Zamanlama SilahInceleme ile aynı: çevirme 0.9 sn, 720 derece, son hız payı 0.22; yakalama 0.9 sn'de (horoz tıkını kod ayrıca çalar).
# python ses_uret_magnum.py <proje kok>   -> Assets\Audio\Uretilen\magnum_cevir.wav (+ .meta)
import sys, os, wave, math
import numpy as np

SR = 44100
PROJE = sys.argv[1]
rng = np.random.default_rng(26112026)


def oku(yol):
    with wave.open(os.path.join(PROJE, yol), "rb") as w:
        n, sw, ch, sr = w.getnframes(), w.getsampwidth(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    x = np.frombuffer(d, "<i2").astype(np.float64) / 32768 if sw == 2 else np.frombuffer(d, "<i4").astype(np.float64) / 2147483648
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    if sr != SR: x = np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
    return x


def suz(x, alt=None, ust=None):
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)


def dilim(x, bas, sure, atak=0.005, sonum=0.03):
    a, b = int(bas * SR), min(len(x), int((bas + sure) * SR))
    y = x[a:b].copy()
    na, ns = max(1, int(atak * SR)), max(1, int(sonum * SR))
    y[:na] *= np.linspace(0, 1, na)
    y[-ns:] *= np.linspace(1, 0, ns)
    return y / (np.max(np.abs(y)) + 1e-9)


def perde(x, oran):
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if a < 0: x = x[-a:]; a = 0
    if b > a: tampon[a:b] += x[:b - a] * kazanc


savur = [oku(rf"Assets\Audio\Uretilen\balta_savur_{i}.wav") for i in (1, 2, 3)]
gicirti = oku(r"Assets\Audio\Karantina\metal_gicirti_1.wav")
horoz = oku(r"Assets\Audio\Uretilen\magnum_horoz.wav")
karton = oku(r"Assets\Audio\Uretilen\carpma_karton_1.wav")
kaldir = oku(r"Assets\Audio\Uretilen\silah_kaldir_magnum.wav")

CS, TUR, SON = 0.9, 2.0, 0.22
S = 360.0 * TUR
SURE = CS + 0.28
N = int(SR * SURE)
t = np.arange(N) / SR
u = np.clip(t / CS, 0, 1)
aci = S * ((1 - SON) * u * u * (3 - 2 * u) + SON * u)
w = np.where(t < CS, S / CS * ((1 - SON) * 6 * u * (1 - u) + SON), 0.0)   # derece / sn
wn = w / w.max()

y = np.zeros(N)
# her turun ortasında (namlu kulağın önünden geçerken) bir hava "vuf"u; tepe anı = açı 180 + 360k
for k in range(int(TUR)):
    i = int(np.searchsorted(aci, 180.0 + 360.0 * k))
    tp = i / SR
    kaynak = perde(savur[k % 3], 1.55)
    kaynak = suz(kaynak, 700, 7000)
    tepe = int(np.argmax(np.abs(kaynak))) / SR
    koy(y, kaynak / (np.max(np.abs(kaynak)) + 1e-9), tp - tepe, 0.55 * (0.45 + 0.55 * wn[i] ** 1.3))
# turlar arası hava gövdesi: savuruş kuyruğu uzatılıp açısal hızla zarflanır (çok kısık)
govde = suz(perde(dilim(savur[2], 0.05, 0.3, 0.02, 0.05), 0.4), 600, 4500)
govde = np.resize(govde, N)
y += govde / (np.max(np.abs(govde)) + 1e-9) * 0.1 * wn ** 1.5
# korkuluk parmakta sürtünür: lamba çızırtısı kırpıntıları (gıcırtı katmanı spektrogramda 2.7 / 4.5 kHz yatay çizgi bıraktı, çıkarıldı)
cizirti = oku(r"Assets\Audio\Karantina\lamba_cizirti_1.wav")
for k in range(10):
    bas = 0.04 + 0.8 * k / 10 + rng.uniform(-0.015, 0.015)
    par = suz(dilim(cizirti, rng.uniform(0.0, 0.2), 0.045, 0.003, 0.02), 2500, 9000)
    koy(y, par, bas, 0.05 * (0.4 + 0.6 * wn[min(N - 1, int(bas * SR))]))
# başta parmak korkuluğa girer: horozun ilk 25 ms'i, 3 kHz üstü, hafif
koy(y, suz(dilim(horoz, 0.0, 0.025, 0.001, 0.01), 3000), 0.005, 0.12)
# yakalama: kabza avuca oturur (karton darbesinin tok kısmı, 2.5 kHz altı) + tutuş hışırtısı
tok = suz(dilim(karton, 0.0, 0.12, 0.001, 0.05), 220, 2500)   # 86 Hz boğuk gövde kırpıldı (küçük tabanca avuca: orta frekans)
koy(y, tok / (np.max(np.abs(tok)) + 1e-9), CS - 0.005, 0.42)
koy(y, suz(dilim(kaldir, 0.04, 0.11, 0.003, 0.04), 1500, 9000), CS + 0.01, 0.16)

y = y / (np.max(np.abs(y)) + 1e-9)
y = np.tanh(1.3 * y) / math.tanh(1.3)
y = np.clip(y * 0.72, -1, 1)

cikti = os.path.join(PROJE, r"Assets\Audio\Uretilen")
with wave.open(os.path.join(cikti, "magnum_cevir.wav"), "wb") as f:
    f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR)
    f.writeframes((y * 32767).astype("<i2").tobytes())
meta_yol = os.path.join(cikti, "magnum_cevir.wav.meta")
if not os.path.exists(meta_yol):
    m = open(os.path.join(cikti, "balta_cek.wav.meta"), encoding="utf-8").read()
    m = m.replace("guid: 3140f382e586cec4f88b319bd3485e7d", "guid: 4c8d2a6e9f1b47e3a5d0c7b2e1f69a38")
    open(meta_yol, "w", encoding="utf-8", newline="\n").write(m)
seg = int(SR * 0.05)
env = [float(np.sqrt(np.mean(y[i:i + seg] ** 2))) for i in range(0, N, seg)]
X = np.abs(np.fft.rfft(y * np.hanning(N))); f = np.fft.rfftfreq(N, 1 / SR)
print(f"magnum_cevir.wav {SURE:.2f} s, spektral merkez {float(np.sum(f * X) / np.sum(X)):.0f} Hz, 50 ms rms:", " ".join(f"{e:.2f}" for e in env))
# nota ölçüsü: 2048'lik pencere ortalama spektrumu, en keskin tepe / medyan
P = np.zeros(1025); c = 0
for i in range(0, N - 2048, 512):
    P += np.abs(np.fft.rfft(y[i:i + 2048] * np.hanning(2048))) ** 2; c += 1
P /= max(c, 1)
print(f"tepe / medyan {float(np.max(P) / np.median(P)):.0f} (kabul edilenler ~200-1700; nota varsa yüz binler)")
