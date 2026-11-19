# bir WAV'in 50 ms'lik zarfi (RMS dBFS): python zarf.py <wav>
import sys
import numpy as np
sys.path.insert(0, '.')
from ses_olc import wav_oku
x, sr, k, b = wav_oku(sys.argv[1])
m = x.mean(axis=1)
adim = int(sr * 0.05)
for i in range(0, len(m), adim):
    p = m[i:i + adim]
    r = np.sqrt((p ** 2).mean()) if len(p) else 0
    print(f'{i / sr:5.2f}s {20 * np.log10(max(r, 1e-9)):6.1f}  ' + '#' * max(0, int((20 * np.log10(max(r, 1e-9)) + 60) / 2)))
