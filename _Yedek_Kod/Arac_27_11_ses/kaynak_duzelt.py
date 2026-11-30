# -*- coding: utf-8 -*-
# zombi seslerinin kanal basina etkin duzeyi (stereo klipte ses_olc'un tek kanala indirmesi +3 dB gosterir) ve Normal.mp3 -> Normal.wav:
# siradan zombilerin (polis, izci kiz, asker, kiz) homurtu dongusu -33 dB'de kaliyordu (kosucu -18, dev -18): yakinda bile duyulmuyordu.
# Kazanc + bagli (iki kanal ayni) yumusak tepe sinirlama; kenar yumusatma YOK (dongu dikissiz kalsin).
# python kaynak_duzelt.py <proje kok> <cikti klasoru>
import os, sys, wave, math
import numpy as np
from kaynak_oku import oku, SR

P, C = sys.argv[1], sys.argv[2]
E = os.path.join(P, "Assets", "Audio", "Enemy")
HEDEF = -22.0


def etkin(x):
    m = x.mean(axis=1) if x.ndim > 1 else x
    w = int(0.05 * SR); k = len(m) // w
    pr = np.sqrt(np.mean(m[:k * w].reshape(k, w) ** 2, axis=1))
    e = pr[pr > pr.max() * 0.01]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


for ad in ("Normal", "Ghost_Run", "Steps", "Death", "Scream", "michael_t_p_l-zombie-uttering-1-408078"):
    x = oku(os.path.join(E, ad + ".mp3"), 2)
    print("%-40s kanal basina etkin %6.1f dB  tepe %5.1f dB" % (ad, etkin(x), 20 * math.log10(np.abs(x).max())))

x = oku(os.path.join(E, "Normal.mp3"), 2)
g = 10 ** ((HEDEF - etkin(x)) / 20)
y = x * g
sinir, diz = 10 ** (-1 / 20), 0.75
a = np.abs(y).max(axis=1, keepdims=True)
esik = sinir * diz
oran = np.where(a > esik, (esik + (sinir - esik) * np.tanh((a - esik) / (sinir - esik))) / np.maximum(a, 1e-9), 1.0)
y = y * oran
os.makedirs(C, exist_ok=True)
with wave.open(os.path.join(C, "Normal.wav"), "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
print("Normal.wav: kazanc %+.1f dB, sonra etkin %.1f dB, tepe %.1f dB, sinirlanan ornek %.2f%%" % (
    20 * math.log10(g), etkin(y), 20 * math.log10(np.abs(y).max()), 100 * float((oran < 1).mean())))
