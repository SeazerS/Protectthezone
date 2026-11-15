import sys, wave
import numpy as np

# bolge saldiri uyarisi: telsiz tinisinda iki tonlu iki bip (yuksek-alcak, yuksek-alcak), 0.62 sn
SR = 44100
out = sys.argv[1]
y = np.zeros(int(0.66 * SR), dtype=np.float64)

def ton(f, bas, sure, ses):
    n = int(sure * SR)
    t = np.arange(n) / SR
    # kare dalganin yumusak hali: temel + tek harmonikler
    s = np.sin(2 * np.pi * f * t) + 0.33 * np.sin(2 * np.pi * 3 * f * t) + 0.12 * np.sin(2 * np.pi * 5 * f * t)
    z = np.minimum(1, t / 0.006) * np.minimum(1, (sure - t) / 0.02)
    i = int(bas * SR)
    y[i:i + n] += s * z * ses

for k, b in enumerate([0.0, 0.32]):
    ton(1046.5, b + 0.00, 0.12, 0.5)
    ton(784.0, b + 0.135, 0.12, 0.5)

# telsiz: band gecirgen (300-3400 Hz) + hafif doygunluk + cizirti
F = np.fft.rfft(y)
fr = np.fft.rfftfreq(len(y), 1 / SR)
F *= 1 / (1 + (300 / np.maximum(fr, 1)) ** 4) / (1 + (fr / 3400) ** 4)
y = np.fft.irfft(F, len(y))
y = np.tanh(y * 1.6) / np.tanh(1.6)
rng = np.random.default_rng(13)
y += rng.normal(0, 0.01, len(y)) * (np.abs(y) > 0.02)
y *= 0.5 / np.max(np.abs(y))
w = wave.open(out, "wb")
w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
w.writeframes((y * 32767).astype(np.int16).tobytes())
w.close()
print(out, len(y) / SR, "sn tepe", np.max(np.abs(y)))
