# wav'lerin spektrogramini tek PNG'de dizer (dinleyemedigim icin goz kontrolu: yatay duz cizgi = surekli nota / bip).
# python spektro.py <cikti.png> a.wav b.wav ...
import sys, os, wave
import numpy as np
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt


def oku(yol):
    with wave.open(yol, "rb") as w:
        n, sw, ch, sr = w.getnframes(), w.getsampwidth(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    x = np.frombuffer(d, "<i2").astype(np.float64) / 32768 if sw == 2 else np.frombuffer(d, "<i4").astype(np.float64) / 2147483648
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


def spektrogram(x, sr, pencere=1024, adim=256):
    k = max(1, (len(x) - pencere) // adim + 1)
    w = np.hanning(pencere)
    S = np.stack([np.abs(np.fft.rfft(x[i * adim:i * adim + pencere] * w)) for i in range(k)], axis=1)
    return 20 * np.log10(S + 1e-6), np.fft.rfftfreq(pencere, 1 / sr), np.arange(k) * adim / sr


dosyalar = sys.argv[2:]
sutun = 4
satir = (len(dosyalar) + sutun - 1) // sutun
fig, eks = plt.subplots(satir, sutun, figsize=(5 * sutun, 3.2 * satir))
eks = np.atleast_2d(eks)
for i, yol in enumerate(dosyalar):
    ax = eks[i // sutun, i % sutun]
    x, sr = oku(yol)
    S, f, t = spektrogram(x, sr)
    ust = S.max()
    ax.imshow(S, origin="lower", aspect="auto", extent=[t[0], t[-1] if len(t) > 1 else 0.01, f[0], f[-1]], vmin=ust - 70, vmax=ust, cmap="magma")
    ax.set_yscale("symlog", linthresh=500)
    ax.set_ylim(30, sr / 2)
    ax.set_title(os.path.basename(yol) + f"  {len(x)/sr:.2f} sn", fontsize=9)
    ax.tick_params(labelsize=7)
for j in range(len(dosyalar), satir * sutun):
    eks[j // sutun, j % sutun].axis("off")
plt.tight_layout()
plt.savefig(sys.argv[1], dpi=80)
print("yazildi", sys.argv[1])
