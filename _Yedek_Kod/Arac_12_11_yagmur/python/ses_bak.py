# spektrogram + dongu dikis kontrolu (ses calinmaz)
import sys, wave, os
import numpy as np
from PIL import Image


def oku(y):
    with wave.open(y) as w:
        n = w.getnframes(); c = w.getnchannels(); sr = w.getframerate()
        x = np.frombuffer(w.readframes(n), np.int16).reshape(-1, c) / 32768.0
    return x, sr


def spektro(x, sr, yol, sure=None):
    m = x.mean(1)
    if sure: m = m[: int(sure * sr)]
    N, H = 2048, 512
    pen = np.hanning(N)
    kare = [np.abs(np.fft.rfft(m[i:i + N] * pen)) for i in range(0, len(m) - N, H)]
    S = 20 * np.log10(np.array(kare).T + 1e-7)
    f = np.fft.rfftfreq(N, 1 / sr)
    # log frekans ekseni 30 Hz - 16 kHz
    hedef = np.geomspace(30, 16000, 300)
    idx = np.searchsorted(f, hedef)
    S = S[idx][::-1]
    S = np.clip((S + 100) / 80, 0, 1)
    Image.fromarray((S * 255).astype(np.uint8)).resize((min(1600, S.shape[1] * 2), 300)).save(yol)


klasor = sys.argv[1]
for ad in sorted(os.listdir(klasor)):
    if not ad.endswith(".wav"): continue
    x, sr = oku(os.path.join(klasor, ad))
    spektro(x, sr, os.path.join(klasor, ad[:-4] + "_spek.png"), sure=8)
    m = x.mean(1)
    pen = int(0.05 * sr)
    r = [np.sqrt(np.mean(m[i:i + pen] ** 2)) for i in range(0, len(m) - pen, pen)]
    print(ad, f"{len(m)/sr:.2f} sn  tepe {np.max(np.abs(x)):.3f}  rms {20*np.log10(np.sqrt(np.mean(m**2))):.1f} dB  50ms rms min/max {20*np.log10(min(r)+1e-9):.1f}/{20*np.log10(max(r)):.1f}")
    if "dongu" in ad:
        # dikis: son -> ilk ornek sicramasi ve dikis cevresi enerji
        sic = np.abs(x[0] - x[-1]).max()
        tipik = np.abs(np.diff(x, axis=0)).mean(0).max()
        bas = np.sqrt(np.mean(x[:pen] ** 2)); son = np.sqrt(np.mean(x[-pen:] ** 2))
        print("  dikis sicramasi", round(float(sic), 4), "tipik adim", round(float(tipik), 4), "bas/son rms dB", round(20*np.log10(bas), 1), round(20*np.log10(son), 1))
        # bantlara gore enerji
        X = np.abs(np.fft.rfft(m)); f = np.fft.rfftfreq(len(m), 1 / sr)
        for lo, hi in [(20, 150), (150, 600), (600, 2000), (2000, 6000), (6000, 16000)]:
            e = np.sum(X[(f >= lo) & (f < hi)] ** 2)
            print(f"  {lo}-{hi} Hz: {10*np.log10(e/np.sum(X**2)):.1f} dB")
