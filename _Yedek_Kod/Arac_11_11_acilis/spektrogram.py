import wave, numpy as np, sys
try:
    import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
except Exception as e:
    print("matplotlib yok:", e); sys.exit(0)
w = wave.open(sys.argv[1], "rb"); sr = w.getframerate(); ch = w.getnchannels(); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0; w.close()
x = x.reshape(-1, ch).mean(axis=1)
fig, ax = plt.subplots(2, 1, figsize=(15, 8), sharex=True, gridspec_kw={"height_ratios": [1, 2]})
tt = np.arange(len(x)) / sr
ax[0].plot(tt[::40], x[::40], lw=0.5); ax[0].set_ylim(-1, 1); ax[0].set_ylabel("genlik")
for a in (1.3, 2.4, 4.1, 5.8, 7.7, 10.6, 11.5, 12.5, 14.0, 14.9): ax[0].axvline(a, color="r", lw=0.6)
ax[1].specgram(x, NFFT=2048, Fs=sr, noverlap=1536, cmap="magma", vmin=-130, vmax=-30); ax[1].set_ylim(0, 6000); ax[1].set_ylabel("Hz"); ax[1].set_xlabel("sn")
plt.tight_layout(); plt.savefig(sys.argv[2], dpi=70)
print("yazildi", sys.argv[2])
