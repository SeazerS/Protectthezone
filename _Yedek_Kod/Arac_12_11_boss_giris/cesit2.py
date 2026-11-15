# canavar sesi: zincir asama asama (anlasilirlik olcumu icin): python cesit2.py <aday.wav> <cikti>
import os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ses_isle as S

yol, cikti = sys.argv[1], sys.argv[2]
os.makedirs(cikti, exist_ok=True)
with wave.open(yol) as w:
    sr = w.getframerate()
    x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768
x = S.kirp_sessiz(x)


def ps(bicim, perde, aralik=0.85, sure=1.0):
    y, s = S.degistir(x, sr, bicim, perde, aralik, sure)
    return S.yeniden_ornekle(y, s)


def esit(*k):
    n = min(len(a) for a in k)
    return [a[:n] for a in k]


def bitir(y, islak=0.0, sure=1.3):
    y = S.normal(y)
    if islak > 0:
        y = S.yanki(y, sure=sure, islak=islak)
    return S.normal(S.kirp_sessiz(y, esik=0.004, on=0.02, son=0.35), 0.9)


a, b = esit(ps(0.84, 66, 0.85, 1.06), S.fft_suzgec(ps(0.74, 46, 0.7, 1.06), ust=900))
grit = np.tanh(S.fft_suzgec(a, alt=700) * 8) / 8
govde = S.fft_suzgec(a, ust=180)
v = {}
v["w1_alt"] = bitir(a + b * 0.4)
v["w2_alt_yanki"] = bitir(a + b * 0.4, 0.22)
v["w3_hiri_govde_yanki"] = bitir(S.raf(S.raf(a + grit * 0.25 + govde * 0.5, 6500, -8), 160, 3, False), 0.22)
tam = S.raf(S.raf(a + b * 0.4 + grit * 0.25 + govde * 0.5, 6500, -8), 160, 3, False)
v["w4_tam"] = bitir(S.sikistir(S.normal(tam), -16, 3, 3), 0.22)
v["w5_tam_az_alt"] = bitir(S.sikistir(S.normal(S.raf(S.raf(a + b * 0.25 + grit * 0.2 + govde * 0.45, 6500, -8), 160, 3, False)), -16, 3, 3), 0.18)
for ad, y in v.items():
    S.yaz(os.path.join(cikti, ad + ".wav"), y)
    print(ad, "%.2f sn" % (len(y) / S.SR))
