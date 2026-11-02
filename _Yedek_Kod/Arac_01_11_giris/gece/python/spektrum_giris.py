import sys, wave
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt

yol, cikti = sys.argv[1], sys.argv[2]
with wave.open(yol) as w:
    sr = w.getframerate()
    n = w.getnframes()
    ch = w.getnchannels()
    ham = np.frombuffer(w.readframes(n), dtype='<i2').astype(np.float64) / 32768.0
y = ham.reshape(-1, ch).T
mono = y.mean(axis=0)

fig, ax = plt.subplots(3, 1, figsize=(14, 9), gridspec_kw={'height_ratios': [1, 2, 1]})
t = np.arange(len(mono)) / sr
pencere = int(0.05 * sr)
rms = np.sqrt(np.convolve(mono ** 2, np.ones(pencere) / pencere, mode='same'))
ax[0].plot(t, 20 * np.log10(rms + 1e-6), lw=0.8)
ax[0].set_ylim(-70, 0); ax[0].set_ylabel('RMS dB'); ax[0].grid(alpha=0.3)
ax[1].specgram(mono, NFFT=4096, Fs=sr, noverlap=3072, cmap='magma', vmin=-130, vmax=-30)
ax[1].set_ylim(0, 8000); ax[1].set_ylabel('Hz')
sol, sag = y[0], y[1]
ax[2].plot(t[::40], sol[::40], lw=0.3); ax[2].plot(t[::40], sag[::40], lw=0.3, alpha=0.6); ax[2].set_ylim(-1, 1); ax[2].set_ylabel('dalga')
for a in ax:
    for tt in (4.4, 8.0, 12.0, 12.3, 13.6, 15.4, 19.2, 21.8):
        a.axvline(tt, color='c', lw=0.5, alpha=0.6)
plt.tight_layout()
plt.savefig(cikti, dpi=70)
print('kaydedildi', cikti, 'tepe', np.max(np.abs(y)), 'dc', np.mean(y, axis=1))
