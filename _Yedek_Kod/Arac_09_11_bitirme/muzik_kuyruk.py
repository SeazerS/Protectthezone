import wave, sys, numpy as np, glob, os
for p in sorted(glob.glob(os.path.join(sys.argv[1], 'giris_muzik*.wav'))):
    w = wave.open(p); n = w.getnframes(); sr = w.getframerate(); ch = w.getnchannels(); sw = w.getsampwidth()
    d = np.frombuffer(w.readframes(n), dtype='<i2' if sw == 2 else '<i4').astype(float)
    if ch > 1: d = d.reshape(-1, ch).mean(axis=1)
    d /= 32768.0
    def rms(a, b): s = d[int(a*sr):int(b*sr)]; return 20*np.log10(np.sqrt(np.mean(s**2))+1e-9)
    L = n / sr
    print(os.path.basename(p), f"sure {L:.1f} sn", "21-22:", round(rms(21,22),1), "23-24:", round(rms(23,24),1), "son 1 sn:", round(rms(L-1,L),1), "son 0.1 sn:", round(rms(L-0.1,L),1))
