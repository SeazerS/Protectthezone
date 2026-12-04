# -*- coding: utf-8 -*-
# kis sesleri icin kaynak kayitlarin olcusu: sure, etkin / tepe dB, tepe zamanlari, spektral agirlik merkezi
import math, os, subprocess, sys
import numpy as np
PROJE = sys.argv[1]
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
SR = 44100


def oku(yol):
    r = subprocess.run([FF, "-v", "error", "-i", os.path.join(PROJE, yol), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    return np.frombuffer(r.stdout, "<f4").astype(np.float64)


def etkin_db(x):
    w = int(0.02 * SR); k = max(1, len(x) // w)
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1))
    e = pr[pr > pr.max() * 0.03]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


for yol in sys.argv[2:]:
    x = oku(yol)
    w = int(0.01 * SR); k = len(x) // w
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1))
    tepeler = [i * 0.01 for i in range(1, k - 1) if pr[i] > pr[i - 1] and pr[i] >= pr[i + 1] and pr[i] > pr.max() * 0.35][:8]
    X = np.abs(np.fft.rfft(x)); f = np.fft.rfftfreq(len(x), 1 / SR)
    mer = float((X * f).sum() / (X.sum() + 1e-12))
    print("%-60s %5.2f sn etkin %6.1f tepe %6.1f dB merkez %5.0f Hz tepeler %s" % (os.path.basename(yol), len(x) / SR, etkin_db(x), 20 * math.log10(np.abs(x).max() + 1e-12), mer, ["%.2f" % t for t in tepeler]))
