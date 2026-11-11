# referans / klip perde ve parlaklik olcusu: python ref_f0.py <wav ...>   (ses calmaz)
import sys, os, wave
import numpy as np, librosa

def oku(yol):
    try:
        with wave.open(yol, "rb") as w:
            sr, n, ch, sw = w.getframerate(), w.getnframes(), w.getnchannels(), w.getsampwidth()
            ham = w.readframes(n)
        if sw == 2:
            x = np.frombuffer(ham, dtype="<i2").astype(np.float32) / 32768
        else:
            raise ValueError
        if ch > 1: x = x.reshape(-1, ch).mean(1)
        return x, sr
    except Exception:
        import soundfile as sf
        x, sr = sf.read(yol, dtype="float32")
        if x.ndim > 1: x = x.mean(1)
        return x, sr

for yol in sys.argv[1:]:
    x, sr = oku(yol)
    if sr != 16000:
        x = librosa.resample(x, orig_sr=sr, target_sr=16000); sr = 16000
    f0, vf, vp = librosa.pyin(x, fmin=60, fmax=400, sr=sr, frame_length=1024, hop_length=160)
    f = f0[~np.isnan(f0)]
    if len(f) < 5:
        print(os.path.basename(yol), "sesli kare yok"); continue
    st = 12 * np.log2(f / np.median(f))
    cent = librosa.feature.spectral_centroid(y=x, sr=sr).mean()
    rms = 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9)
    print("%-44s f0 medyan %5.1f Hz  aralik(p90-p10) %4.1f yt  std %4.1f yt  parlaklik %5.0f Hz  sure %.1f sn  rms %.1f dB" % (
        os.path.basename(yol), np.median(f), np.percentile(st, 90) - np.percentile(st, 10), st.std(), cent, len(x) / sr, rms))
