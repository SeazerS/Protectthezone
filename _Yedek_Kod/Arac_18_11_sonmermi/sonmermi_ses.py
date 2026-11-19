"""son mermi kamerasi sesleri (SonVurusKamerasi.cs): uc ayri klip, cunku ucus suresi mesafeye gore degisiyor.
sonmermi_donma.wav (2.6 sn): zaman donar: derin alt vurus + ters cekilen hava (emis) + kulak cinlamasi + iki yavas kalp atisi
sonmermi_ucus.wav  (2.6 sn): mermi ucusu: havayi yaran hisirti + donen ıslik (yivden), kod sesini ve perdesini surer
sonmermi_isabet.wav (3.6 sn): isabet: islak et darbesi + kemik catirtisi + derin dusus + agir cekim yankisi
kullanim: python sonmermi_ses.py <cikti klasoru>
"""
import os, sys, wave
import numpy as np

SR = 44100
CIKTI = sys.argv[1]; os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(2018)


def smooth(x):
    x = np.clip(x, 0.0, 1.0); return x * x * (3 - 2 * x)
def filtre(x, lo=None, hi=None):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1.0 / SR); m = np.ones_like(f)
    if lo: m *= smooth((f - lo * 0.7) / (lo * 0.6))
    if hi: m *= 1.0 - smooth((f - hi * 0.8) / (hi * 0.4))
    return np.fft.irfft(X * m, len(x))
def gurultu(n, lo=None, hi=None): return filtre(rng.standard_normal(n), lo, hi)
def yerlestir(h, x, t0, k=1.0):
    i = int(t0 * SR); j = min(len(h), i + len(x))
    if i < len(h) and j > i: h[i:j] += x[: j - i] * k
def tepe(x, db): return x * (10 ** (db / 20.0) / (np.max(np.abs(x)) + 1e-12))
def yanki_tepki(sure, tau, hi=6000, tohum=0):
    r = np.random.default_rng(tohum); n = int(sure * SR)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR / tau); ir = filtre(ir, 120, hi)
    ir[: int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR)); return ir / np.sqrt(np.sum(ir ** 2))
def yanki(x, ir):
    n = len(x) + len(ir); boy = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, boy) * np.fft.rfft(ir, boy), boy)[: len(x)]
def yaz(ad, sol, sag, sure):
    n = int(sure * SR)
    mix = np.stack([sol[:n], sag[:n]], axis=1)
    mix = np.tanh(mix * 1.1) * 0.92
    mix *= smooth(np.arange(n) / SR / 0.004)[:, None]
    mix *= (1.0 - smooth((np.arange(n) / SR - (sure - 0.25)) / 0.24))[:, None]
    pcm = (np.clip(mix, -1, 1) * 32767).astype("<i2")
    with wave.open(os.path.join(CIKTI, ad), "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    db = lambda v: 20 * np.log10(v + 1e-9)
    print(f"{ad}: {sure:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")


IR = yanki_tepki(3.0, 0.9, 7000, 5); IR_R = yanki_tepki(3.0, 0.9, 7000, 6)

# ---- donma ----
S = 2.6; N = int(S * SR); t = np.arange(N) / SR
sol = np.zeros(N); sag = np.zeros(N)
n = int(1.6 * SR); tt = np.arange(n) / SR
alt = np.sin(2 * np.pi * np.cumsum(62 * np.exp(-tt / 0.18) + 24) / SR) * np.exp(-tt / 0.55)
govde = gurultu(n, 30, 400) * np.exp(-tt / 0.08) * 0.6
x = np.zeros(N); yerlestir(x, tepe(alt + govde, -4), 0.0)
sol += x + 0.3 * yanki(x, IR); sag += x + 0.3 * yanki(x, IR_R)
# ters cekilen hava: yukselip birden kesilen gurultu (zaman ice cekilir)
n = int(0.5 * SR); tt = np.arange(n) / SR
emis = gurultu(n, 400, 9000) * (tt / 0.5) ** 3
emis = emis[::-1] * 0 + emis
x = np.zeros(N); yerlestir(x, tepe(emis, -16), 0.0)
x[:int(0.5 * SR)] = x[:int(0.5 * SR)][::-1]
sol += x * 0.9; sag += np.roll(x, 40)
# kulak cinlamasi: ince ton, yavas soner
cin = np.sin(2 * np.pi * np.cumsum(6900 + 30 * np.sin(2 * np.pi * 0.5 * t)) / SR) * smooth(t / 0.15) * np.exp(-t / 1.6)
sol += tepe(cin, -30); sag += tepe(cin, -31)
# iki yavas kalp atisi
for ta, g in ((0.55, 1.0), (1.55, 0.8)):
    for ofs, amp, f0 in ((0.0, 1.0, 60.0), (0.26, 0.7, 70.0)):
        n = int(0.4 * SR); tt = np.arange(n) / SR
        k = np.sin(2 * np.pi * np.cumsum(30 + (f0 - 30) * np.exp(-tt / 0.05)) / SR) * np.exp(-tt / 0.09)
        x = np.zeros(N); yerlestir(x, k * amp * g, ta + ofs)
        sol += tepe(x, -12) if np.max(np.abs(x)) > 0 else 0; sag += tepe(x, -12) if np.max(np.abs(x)) > 0 else 0
yaz("sonmermi_donma.wav", sol, sag, S)

# ---- ucus ----
S = 2.6; N = int(S * SR); t = np.arange(N) / SR
# havayi yaran hisirti: bant gecisli gurultu, merkez frekans yavas yukselir
ham = rng.standard_normal(N)
fc = 900 + 2600 * (t / S) ** 1.3
c = np.empty(N); alt_ = band = 0.0; q = 0.35
for i in range(N):
    f = 2.0 * np.sin(np.pi * fc[i] / SR); alt_ += f * band; yuk = ham[i] - alt_ - q * band; band += f * yuk; c[i] = band
c /= np.max(np.abs(c)) + 1e-9
# donen islik (yiv): iki yakin ton, hizli titresim (donus)
isl = (np.sin(2 * np.pi * np.cumsum(1450 + 600 * (t / S)) / SR) + 0.6 * np.sin(2 * np.pi * np.cumsum(2210 + 900 * (t / S)) / SR))
isl *= 0.6 + 0.4 * np.sin(2 * np.pi * 26 * t)
dalga = np.sin(2 * np.pi * np.cumsum(70 + 40 * (t / S)) / SR) * 0.5    # alttan basinc
gov = c * 0.7 + isl * 0.22 + dalga * 0.25
gov *= smooth(t / 0.12)
gs = gov + 0.15 * yanki(gov, IR); gd = np.roll(gov, 60) + 0.15 * yanki(gov, IR_R)
yaz("sonmermi_ucus.wav", tepe(gs, -6), tepe(gd, -6), S)

# ---- isabet ----
S = 3.6; N = int(S * SR); t = np.arange(N) / SR
n = int(1.2 * SR); tt = np.arange(n) / SR
et = gurultu(n, 120, 2600) * np.exp(-tt / 0.05) + gurultu(n, 60, 500) * np.exp(-tt / 0.12) * 0.8
islak = gurultu(n, 600, 5000) * np.exp(-tt / 0.03) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 38 * tt)))
kemik = np.zeros(n)
for k in range(5):
    i0 = int(rng.uniform(0.004, 0.05) * SR); L = 500
    kemik[i0:i0 + L] += gurultu(L, 1800, 9000) * np.exp(-np.arange(L) / 120) * rng.uniform(0.6, 1.0)
dusus = np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.25) + 26) / SR) * np.exp(-tt / 0.6)
x = np.zeros(N)
yerlestir(x, tepe(et, -6), 0.0); yerlestir(x, tepe(islak, -10), 0.0); yerlestir(x, tepe(kemik, -9), 0.0); yerlestir(x, tepe(dusus, -5), 0.01)
# agir cekim kuyrugu: asagi kayan uyumsuz cam / ugultu
kuy = np.zeros(N)
for f0 in (220.0, 233.0, 330.0):
    kuy += np.sin(2 * np.pi * np.cumsum(f0 * (1 - 0.25 * smooth(t / 2.5))) / SR)
kuy = filtre(kuy, 120, 2000) * smooth((t - 0.1) / 0.6) * np.exp(-t / 1.4)
x += tepe(kuy, -22)
sol = x + 0.45 * yanki(x, IR); sag = np.roll(x, 25) + 0.45 * yanki(x, IR_R)
yaz("sonmermi_isabet.wav", sol, sag, S)
