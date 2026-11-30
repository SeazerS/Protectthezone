# -*- coding: utf-8 -*-
# bir kayittaki darbe anlari (5 ms pencere enerji sicramasi): zaman, tepe dB, spektral merkez, -20 dB'ye sonum suresi. Dilim secmek icin.
# python olay_bul.py a.wav b.wav ...
import sys, numpy as np
from kaynak_oku import oku, SR

for yol in sys.argv[1:]:
    x = oku(yol)
    w = int(0.005 * SR); k = len(x) // w
    e = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) + 1e-9
    d = 20 * np.log10(e)
    tepe = d.max()
    olaylar = []
    for i in range(2, k):
        if d[i] > tepe - 30 and d[i] - d[i - 2] > 9 and (not olaylar or i - olaylar[-1] > 8):
            olaylar.append(i)
    print("%s  %.2f sn  tepe %.1f dB  olay %d" % (yol.split("\\")[-1], len(x) / SR, 20 * np.log10(np.abs(x).max()), len(olaylar)))
    for i in olaylar[:14]:
        j = i
        while j < k - 1 and d[j] > d[i:i + 3].max() - 20: j += 1
        a = i * w; s = x[a:a + 2048]
        S = np.abs(np.fft.rfft(s * np.hanning(len(s)))); f = np.fft.rfftfreq(len(s), 1 / SR)
        print("   %.3f  %5.1f dB  merkez %5d Hz  sonum %3d ms" % (i * w / SR, d[i:i + 3].max(), int((S * f).sum() / S.sum()), (j - i) * 5))
