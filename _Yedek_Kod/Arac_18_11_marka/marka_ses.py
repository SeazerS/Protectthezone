"""WinterAp marka karti sesi, 2. surum "ATESLEME" (5.6 sn): karanlikta elektrik sarji (yukselen vizilti + ugultu, kenar citirtilari), 1.3'te ATESLEME
(elektrik catlamasi + derin vurus + metalik simsek + ters emis), kivilcim tikirtilari, yazi icin yukselen pad + isik supurmesi vinlamasi, "SUNAR" notasi, sonum.
zaman cizelgesi MarkaGirisi.cs ile AYNI. kullanim: python marka_ses.py <cikti klasoru>
"""
import os, sys, wave
import numpy as np

SR = 44100
CIKTI = sys.argv[1]; os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1912)
T_SARJ, T_ATES, T_YAZI, T_SUPUR, SUPUR_SURE, T_SUNAR, T_SONUM, T_SON = 0.35, 1.3, 1.7, 2.05, 0.75, 2.95, 4.35, 5.6
N = int(SR * T_SON); t = np.arange(N) / SR


def smooth(x):
    x = np.clip(x, 0.0, 1.0); return x * x * (3 - 2 * x)
def filtre(x, lo=None, hi=None):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1.0 / SR); m = np.ones_like(f)
    if lo: m *= smooth((f - lo * 0.7) / (lo * 0.6))
    if hi: m *= 1.0 - smooth((f - hi * 0.8) / (hi * 0.4))
    return np.fft.irfft(X * m, len(x))
def gurultu(n, lo=None, hi=None): return filtre(rng.standard_normal(n), lo, hi)
def yerlestir(hedef, x, t0, k=1.0):
    i = int(t0 * SR); j = min(len(hedef), i + len(x))
    if i < len(hedef) and j > i: hedef[i:j] += x[: j - i] * k
def tepe(x, db): return x * (10 ** (db / 20.0) / (np.max(np.abs(x)) + 1e-12))
def rms_hedef(x, db):
    m = np.abs(x) > np.max(np.abs(x)) * 0.01
    return x * (10 ** (db / 20.0) / (np.sqrt(np.mean(x[m] ** 2)) + 1e-12))
def yanki_tepki(sure, tau, hi=6000, tohum=0):
    r = np.random.default_rng(tohum); n = int(sure * SR)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR / tau); ir = filtre(ir, 150, hi)
    ir[: int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR)); return ir / np.sqrt(np.sum(ir ** 2))
def yanki(x, ir):
    n = len(x) + len(ir); boy = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, boy) * np.fft.rfft(ir, boy), boy)[: len(x)]
def yaz(yol, x, kanal):
    pcm = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())


IR = yanki_tepki(2.4, 0.7, 9000, 3); IR_R = yanki_tepki(2.4, 0.7, 9000, 4)
sol = np.zeros(N); sag = np.zeros(N)
def ekle(x, k1=1.0, k2=1.0, kay=0): sol[:] += x * k1; sag[:] += np.roll(x, kay) * k2

# sarj: derin ugultu (50 Hz + harmonikler) yukselir, uzerinde yukselen vizilti ve kenar citirtilari
sarj = smooth((t - T_SARJ) / (T_ATES - T_SARJ - 0.1))
ug = (np.sin(2 * np.pi * np.cumsum(48 + 14 * sarj) / SR) + 0.4 * np.sin(2 * np.pi * np.cumsum(96 + 28 * sarj) / SR) + 0.2 * np.sin(2 * np.pi * np.cumsum(144 + 42 * sarj) / SR))
ug *= (0.1 + 0.9 * sarj) * (t < T_ATES) * (1 - smooth((t - T_ATES + 0.03) / 0.03))
ekle(rms_hedef(ug, -22) * (ug != 0), 1.0, 1.0, 9)
viz = np.sin(2 * np.pi * np.cumsum(900 + 2600 * sarj ** 1.6) / SR) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * (40 + 160 * sarj) * t)))
viz = filtre(viz, 500, 9000) * sarj ** 1.3 * (t < T_ATES)
ekle(rms_hedef(viz, -30) * (viz != 0), 0.9, 1.0, 5)
ci = np.zeros(N)
ta = T_SARJ + 0.2
while ta < T_ATES - 0.03:
    n = int(rng.uniform(0.01, 0.05) * SR)
    yerlestir(ci, gurultu(n, 1500, 12000) * np.exp(-np.arange(n) / SR / 0.008) * rng.uniform(0.3, 1.0), ta)
    ta += rng.uniform(0.04, 0.16) * (1 - 0.6 * (ta - T_SARJ) / (T_ATES - T_SARJ))
ekle(tepe(ci, -14), 1.0, 0.8, 3)
# ters emis (ateslemeden hemen once sessizlige cekilme)
emis = gurultu(int(0.25 * SR), 200, 6000) * np.linspace(0, 1, int(0.25 * SR)) ** 2.5
ex = np.zeros(N); yerlestir(ex, tepe(emis, -14), T_ATES - 0.25); ekle(ex, 1.0, 1.0, 2)
# ATESLEME: elektrik catlamasi + derin vurus + metalik simsek + sub
n = int(0.9 * SR); tt = np.arange(n) / SR
catlak = gurultu(n, 800, 14000) * np.exp(-tt / 0.05)
for k in range(10):
    i0 = int(rng.uniform(0.0, 0.18) * SR); catlak[i0:i0 + 300] += gurultu(300, 2000, 16000) * 2.0
vurus = np.sin(2 * np.pi * np.cumsum(85 * np.exp(-tt / 0.08) + 38) / SR) * np.exp(-tt / 0.45) + gurultu(n, 40, 500) * np.exp(-tt / 0.12) * 0.7
sub = np.sin(2 * np.pi * np.cumsum(55 * np.exp(-tt / 0.3) + 28) / SR) * np.exp(-tt / 0.7)
ax = np.zeros(N); yerlestir(ax, tepe(catlak, -8), T_ATES); yerlestir(ax, tepe(vurus, -5), T_ATES + 0.005); yerlestir(ax, tepe(sub, -7), T_ATES + 0.01)
ekle(ax + 0.35 * yanki(ax, IR), 1.0, 1.0, 4)
n = int(2.8 * SR); tt = np.arange(n) / SR
sim = np.zeros(n)
for f, a, tau in ((1760.0, 1.0, 1.0), (2217.0, 0.8, 0.9), (2637.0, 0.7, 0.8), (3520.0, 0.5, 0.7), (4435.0, 0.35, 0.6), (1318.0, 0.6, 1.2), (880.0, 0.5, 1.4)):
    sim += a * np.sin(2 * np.pi * f * tt + rng.uniform(0, 6.28)) * np.exp(-tt / tau) * (1 + 0.12 * np.sin(2 * np.pi * 6.5 * tt))
sim *= smooth(tt / 0.008)
sx = np.zeros(N); yerlestir(sx, tepe(sim, -13), T_ATES + 0.02); ekle(sx + 0.6 * yanki(sx, IR), 1.0, 0.0)
sy = np.zeros(N); yerlestir(sy, tepe(sim, -13), T_ATES + 0.03); ekle(sy + 0.6 * yanki(sy, IR_R), 0.0, 1.0)
# kivilcim tikirtilari (ateslemeden sonra 1 sn)
kv = np.zeros(N)
for k in range(26):
    ta = T_ATES + rng.uniform(0.02, 1.0) ** 1.5; L = 260; f = rng.uniform(4500, 9500)
    yerlestir(kv, np.sin(2 * np.pi * f * np.arange(L) / SR) * np.exp(-np.arange(L) / 70) * rng.uniform(0.3, 1.0), ta)
ekle(tepe(kv, -19) + 0.4 * yanki(tepe(kv, -19), IR), 0.9, 1.0, 2)
# ateslemeden sonra surekli enerji ugultusu (alcak, nefes alan)
en = (np.sin(2 * np.pi * 62 * t) + 0.35 * np.sin(2 * np.pi * 124 * t + 0.4)) * (0.75 + 0.25 * np.sin(2 * np.pi * 0.38 * t))
en *= smooth((t - T_ATES) / 0.3) * (1 - smooth((t - T_SONUM) / (T_SON - T_SONUM)))
ekle(rms_hedef(en, -31) * (en != 0), 1.0, 1.0, 11)
# yazi: yukselen pad (mavi akor) + supurme vinlamasi (yukselen ince ton)
n = int(2.8 * SR); tt = np.arange(n) / SR
pad = np.zeros(n)
for f in (220.0, 329.6, 440.0, 554.4, 659.3):
    for det in (-0.004, 0.004):
        pad += np.sin(2 * np.pi * f * (1 + det) * tt + rng.uniform(0, 6.28)) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.6 * tt))
pad = filtre(pad, 150, 2600) * smooth(tt / 0.6) * (1.0 - smooth((tt - 1.9) / 0.8))
px = np.zeros(N); yerlestir(px, rms_hedef(pad, -27), T_YAZI); ekle(px + 0.5 * yanki(px, IR), 1.0, 0.95, 40)
n = int(SUPUR_SURE * SR); tt = np.arange(n) / SR; u = tt / SUPUR_SURE
sup = np.sin(2 * np.pi * np.cumsum(1500 * (4.0 ** u)) / SR) * np.sin(np.pi * u) ** 1.4 + gurultu(n, 2000, 10000) * np.sin(np.pi * u) ** 2 * 0.5
spx = np.zeros(N); yerlestir(spx, tepe(sup, -20), T_SUPUR); ekle(spx + 0.3 * yanki(spx, IR), 1.0, 0.6, 0); spy = np.zeros(N); yerlestir(spy, tepe(sup, -20), T_SUPUR + 0.02); ekle(spy, 0.0, 0.5, 0)
# "SUNAR": tek yumusak nota
n = int(1.4 * SR); tt = np.arange(n) / SR
nota = (np.sin(2 * np.pi * 880 * tt) + 0.4 * np.sin(2 * np.pi * 1760 * tt)) * np.exp(-tt / 0.7) * smooth(tt / 0.01)
nx = np.zeros(N); yerlestir(nx, tepe(nota, -22), T_SUNAR); ekle(nx + 0.6 * yanki(nx, IR), 1.0, 1.0, 3)

mix = np.stack([sol, sag], axis=1)
mix = np.tanh(mix * 1.05) * 0.95
mix *= (1.0 - smooth((t - (T_SON - 0.5)) / 0.45))[:, None]
mix *= smooth(t / 0.15)[:, None]
yaz(os.path.join(CIKTI, "marka_ses.wav"), mix, 2)
db = lambda x: 20 * np.log10(x + 1e-9)
print(f"marka_ses (atesleme): {T_SON:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
print("yarim saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR/2):int((s+1)*SR/2)] ** 2))):.0f}" for s in range(int(T_SON * 2))))
