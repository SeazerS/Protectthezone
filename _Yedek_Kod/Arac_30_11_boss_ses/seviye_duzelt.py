# -*- coding: utf-8 -*-
# islenmis sozun etkin duzeyini hedefe getirir (tepe 0.9'a normalize edilmisti ama govde -30 dB'de kalmisti: tek bir tepe baskindi);
# yumusak sinirlayici ile. python seviye_duzelt.py <girdi.wav> <cikti.wav> [hedef_db=-19]
import math, sys, wave
import numpy as np
gi, ci = sys.argv[1], sys.argv[2]
hedef = float(sys.argv[3]) if len(sys.argv) > 3 else -19.0
with wave.open(gi) as w:
    sr, ch = w.getframerate(), w.getnchannels()
    x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float64) / 32768
if ch > 1: x = x.reshape(-1, ch).mean(axis=1)


def etkin(v):
    wn = int(0.05 * sr); k = len(v) // wn
    pr = np.sqrt(np.mean(v[:k * wn].reshape(k, wn) ** 2, axis=1)); e = pr[pr > pr.max() * 0.01]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-9)


once = etkin(x)
y = x * 10 ** ((hedef - once) / 20)
diz, sinir = 0.7, 0.95
a = np.abs(y)
y = np.where(a > diz, np.sign(y) * (diz + (sinir - diz) * np.tanh((a - diz) / (sinir - diz))), y)
with wave.open(ci, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
print("etkin %.1f -> %.1f dB, tepe %.2f, sinirlanan %.2f%%" % (once, etkin(y), float(np.abs(y).max()), 100 * float((np.abs(x * 10 ** ((hedef - once) / 20)) > diz).mean())))
