import sys, os, wave, io
import numpy as np
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
SR = 44100
def oku(yol):
    with wave.open(yol, "rb") as w:
        n = w.getnframes(); sw = w.getsampwidth(); ch = w.getnchannels(); sr = w.getframerate()
        d = w.readframes(n)
    if sw == 2: x = np.frombuffer(d, "<i2").astype(np.float64) / 32768
    elif sw == 3:
        b = np.frombuffer(d, np.uint8).reshape(-1, 3)
        x = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int8).astype(np.int32) << 16)) / 8388608.0
    elif sw == 1: x = (np.frombuffer(d, np.uint8).astype(np.float64) - 128) / 128
    else: x = np.frombuffer(d, "<i4").astype(np.float64) / 2147483648
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr
def merkez(x, sr):
    X = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    f = np.fft.rfftfreq(len(x), 1 / sr)
    return float((X * f).sum() / (X.sum() + 1e-12))
def olaylar(x, sr, pencere=0.01):
    n = int(sr * pencere)
    k = len(x) // n
    e = np.sqrt((x[:k * n].reshape(k, n) ** 2).mean(axis=1))
    out = []
    for i in range(1, k - 1):
        if e[i] > 0.04 * e.max() + 1e-6 and e[i] > e[i - 1] * 1.8 and e[i] >= e[i + 1] * 0.7:
            out.append((i * pencere, e[i]))
    return out, e
for ad in [a for a in sys.argv[1:] if not a.startswith('-')]:
    x, sr = oku(ad)
    ol, e = olaylar(x, sr)
    tepe = np.abs(x).max(); rms = np.sqrt((x ** 2).mean())
    # tonal mi: en guclu spektral tepe / toplam
    X = np.abs(np.fft.rfft(x)) ** 2
    f = np.fft.rfftfreq(len(x), 1 / sr)
    i = int(np.argmax(X))
    band = X[max(0, i - 3):i + 4].sum() / (X.sum() + 1e-12)
    print(f"{os.path.basename(ad):28s} {len(x)/sr:5.2f} sn tepe {tepe:.2f} rms {rms:.3f} merkez {merkez(x, sr):6.0f} Hz  en guclu {f[i]:6.0f} Hz (pay {band:.2f})")
    if len(sys.argv) < 8 or "-olay" in sys.argv:
        print("     olaylar:", " ".join(f"{t:.2f}:{a:.2f}" for t, a in sorted(ol, key=lambda q: -q[1])[:10]))
