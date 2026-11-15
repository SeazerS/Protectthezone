# boss girisi ek efekt sesleri (sentez, numpy; ses calinmaz): yukselis, vurgu (braam), gumleme, kalp, lamba patlamasi, ugultu
import os, sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(1211)
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
D1 = 36.71


def yumusat(x, n):
    n = max(1, int(n))
    return np.convolve(x, np.ones(n) / n, mode="same")


def zarf(n, atak, cikis):
    e = np.ones(n)
    na = max(1, int(atak * SR)); nc = max(1, int(cikis * SR))
    e[:na] = np.linspace(0, 1, na)
    e[-nc:] = np.minimum(e[-nc:], np.linspace(1, 0, nc))
    return e


def boom(g=1.0, f0=60, f1=27, dur=3.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt * 6)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * np.exp(-tt * 1.6) * (1 - np.exp(-tt * 600))
    y += yumusat(rng.normal(0, 1, n), 30) * np.exp(-tt * 9) * 0.9
    y += yumusat(rng.normal(0, 1, n), 6) * np.exp(-tt * 40) * 0.35
    return y * g


def kick(f0=96, f1=38, dur=0.7, g=1.0, tik=0.4):
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt * 24)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * np.exp(-tt * (5.0 / dur)) * (1 - np.exp(-tt * 900))
    y += yumusat(rng.normal(0, 1, n), 12) * np.exp(-tt * 160) * tik
    return y * g


def tikla(g=1.0):
    n = int(0.0025 * SR) + 200; tt = np.arange(n) / SR
    return rng.normal(0, 1, n) * np.exp(-tt * 1500) * g


def braam(dur=2.6, kok=D1, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for v, det in enumerate((0.0, 0.006, -0.006, 0.013, -0.011)):
        f = kok * (1 + det) * (1 + 0.004 * np.sin(2 * np.pi * 0.4 * tt + v))
        ph = np.cumsum(2 * np.pi * f / SR)
        for h in range(1, 22):
            acilma = np.clip((tt * 2.2 - h * 0.07), 0, 1)
            y += np.sin(ph * h + v) / h * acilma * (0.9 if h % 2 else 0.6)
        ph5 = np.cumsum(2 * np.pi * f * 1.5 / SR)
        for h in range(1, 10):
            y += np.sin(ph5 * h + v) / h * np.clip((tt * 2.0 - h * 0.1), 0, 1) * 0.35
    y = np.tanh(y * 0.35) * 1.4
    e = zarf(n, 0.04, dur * 0.45) * (0.6 + 0.4 * np.clip(tt / 0.8, 0, 1))
    y = y * e + np.sin(2 * np.pi * kok * 0.5 * tt) * e * 0.5
    return y * g * 0.5


def riser(dur=1.15):
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 55 * 2 ** (u ** 1.6 * 3.2)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * u ** 1.8 * 0.4 + np.sin(np.cumsum(2 * np.pi * f * 1.5 / SR)) * u ** 2.5 * 0.15
    g1 = rng.normal(0, 1, n)
    y += yumusat(g1, 40) * u ** 2 * 0.3 + (yumusat(g1, 2) - yumusat(g1, 10)) * u ** 3.5 * 0.35
    tk, ara = 0.0, dur / 7
    while tk < dur - 0.02:
        i = int(tk * SR); x = tikla(0.2 + 0.5 * tk / dur)
        y[i:i + len(x)] += x[: max(0, min(len(x), n - i))]
        ara *= 0.8; tk += max(0.03, ara)
    # sona dogru sertlesen, darbede kesilen (vuruşla birleşir)
    y[-int(0.012 * SR):] *= np.linspace(1, 0, int(0.012 * SR))
    return y


def kalp_seri(sure=3.4):
    n = int(sure * SR)
    y = np.zeros(n)
    t, ara = 0.05, 0.86
    while t < sure - 0.5:
        a = kick(70, 33, 0.38, 1.0, 0.05); b = kick(58, 29, 0.32, 0.62, 0.03)
        i = int(t * SR); y[i:i + len(a)] += a[: n - i]
        j = i + int(0.18 * SR); y[j:j + len(b)] += b[: max(0, n - j)]
        t += ara; ara *= 0.9
    return y


def lamba():
    """ampul patlamasi: pop + cam cinlamalari + elektrik citirtisi"""
    n = int(1.3 * SR); tt = np.arange(n) / SR
    y = rng.normal(0, 1, n) * np.exp(-tt * 260) * 0.9
    y += (yumusat(rng.normal(0, 1, n), 2) - yumusat(rng.normal(0, 1, n), 14)) * np.exp(-tt * 30) * 0.5
    for _ in range(14):
        b = rng.uniform(0.005, 0.35); fr = rng.uniform(2800, 8000)
        k = (tt > b)
        y += np.sin(2 * np.pi * fr * (tt - b)) * np.exp(-np.maximum(tt - b, 0) * rng.uniform(25, 60)) * k * rng.uniform(0.05, 0.16)
    cit = (rng.random(n) < 0.004).astype(float) * rng.normal(0, 1, n) * 3 * np.exp(-tt * 3.5)
    y += yumusat(cit, 3)
    return y


def ugultu(sure=4.5):
    n = int(sure * SR); tt = np.arange(n) / SR
    y = np.sin(2 * np.pi * D1 * tt) * 0.8 + np.sin(2 * np.pi * D1 * 2 * tt + 1) * 0.3 + np.sin(2 * np.pi * D1 * 3.01 * tt) * 0.12
    y *= 0.7 + 0.3 * np.sin(2 * np.pi * 0.35 * tt)
    g1 = rng.normal(0, 1, n)
    y += (yumusat(g1, 60) - yumusat(g1, 400)) * 0.6
    return y * zarf(n, 0.8, 1.5)


def yanki(x, wet=0.18, sure=2.2, seed=3):
    r = np.random.default_rng(seed)
    L = int(sure * SR); tt = np.arange(L) / SR
    ir = r.normal(0, 1, L) * np.exp(-tt * 3.2)
    ir = yumusat(ir, 3)
    N = len(x) + L
    X = np.fft.rfft(x, N); H = np.fft.rfft(ir, N)
    w = np.fft.irfft(X * H, N)
    w = w / (np.sqrt(np.mean(w ** 2)) + 1e-9) * np.sqrt(np.mean(x ** 2)) * wet * 4
    y = np.zeros(N); y[: len(x)] += x; y += w
    return y


def stereo(x, gen=0.0003):
    d = int(gen * SR)
    sag = np.concatenate([np.zeros(d), x[:-d]]) if d > 0 else x
    return np.stack([x, sag], 1)


def yaz(ad, x, tepe_db=-1.0):
    if x.ndim == 1: x = stereo(x)
    x = x / (np.max(np.abs(x)) + 1e-9) * 10 ** (tepe_db / 20)
    v = (np.clip(x, -1, 1) * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, ad + ".wav"), "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(v.tobytes())
    rms = 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
    print(f"{ad}: {len(x)/SR:.2f} sn, rms {rms:.1f} dBFS")


yaz("boss_yukselis", yanki(riser(), 0.15))
v = braam(2.8, D1, 1.0)
v[: int(2.2 * SR)] += boom(0.9, 90, 30, 2.2)
yaz("boss_vurgu", yanki(v, 0.2, 2.6))
yaz("boss_gumleme", yanki(boom(1.0, 55, 24, 3.2), 0.1))
yaz("boss_kalp", kalp_seri(), -3.0)
yaz("boss_lamba", yanki(lamba(), 0.22, 1.4), -2.0)
yaz("boss_ugultu", ugultu(), -4.0)
