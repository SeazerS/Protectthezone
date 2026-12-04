# -*- coding: utf-8 -*-
# ses dosyasinin ozeti: sure, kanal, ornekleme, tepe / etkin duzey, ani yukselisler (atislar), 10 ms zarf; mp3 / ogg icin ffmpeg ile cozer.
# python ses_bak.py <ffmpeg.exe> <dosya> [<dosya> ...]
import os, subprocess, sys
import numpy as np

ff = sys.argv[1]


def oku(yol):
    p = subprocess.run([ff, "-v", "error", "-i", yol, "-f", "f32le", "-acodec", "pcm_f32le", "-ar", "48000", "-"], capture_output=True)
    q = subprocess.run([ff, "-i", yol], capture_output=True, text=True, errors="replace")
    ch = 2 if "stereo" in q.stderr else 1
    x = np.frombuffer(p.stdout, "<f4").astype(np.float64)
    if ch == 2:
        x = x[: len(x) // 2 * 2].reshape(-1, 2)
    else:
        x = x.reshape(-1, 1)
    return x, ch


def db(v):
    return 20 * np.log10(max(v, 1e-9))


for yol in sys.argv[2:]:
    x, ch = oku(yol)
    m = x.mean(axis=1)
    sr = 48000
    n = len(m)
    w = int(0.01 * sr)
    k = n // w
    z = np.sqrt(np.mean(m[: k * w].reshape(k, w) ** 2, axis=1))
    tepe = float(np.abs(x).max())
    etkin = z[z > z.max() * 0.03]
    # ani yukselis: 10 ms zarfta onceki 30 ms ortalamasina gore +9 dB
    atis = []
    for i in range(3, k):
        once = z[i - 3:i].mean() + 1e-6
        if z[i] > z.max() * 0.15 and z[i] / once > 2.8 and (not atis or i - atis[-1] > 4):
            atis.append(i)
    print("=== %s" % os.path.basename(yol))
    print("  sure %.3f sn, kanal %d, tepe %.1f dBFS, etkin %.1f dB, ilk ses %.0f ms" % (n / sr, ch, db(tepe), db(float(np.sqrt(np.mean(etkin ** 2)))) if len(etkin) else -99, 10 * int(np.argmax(z > z.max() * 0.05))))
    print("  atis benzeri yukselisler (ms):", [i * 10 for i in atis][:40], "adet", len(atis))
    if len(atis) > 1:
        print("  aralik ms:", list(np.diff([i * 10 for i in atis])[:30]))
    # 50 ms'lik kaba zarf (dB)
    w5 = 5
    k5 = k // w5
    z5 = z[: k5 * w5].reshape(k5, w5).max(axis=1)
    print("  zarf 50ms dB:", " ".join("%d" % round(db(v)) for v in z5[:80]))
