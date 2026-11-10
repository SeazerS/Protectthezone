# UTMOS22 strong (SpeechMOS) dogallik tahmini, 1-5: robotik / dogal karsilastirmasi icin. ses calmaz.
# kullanim: python utmos.py <etiket> <wav kaliplari ...>   (tts_env, cpu)
import glob, os, sys, wave
os.environ.setdefault("TORCH_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "torch_hub"))
import numpy as np
import torch

sys.stdout.reconfigure(encoding="utf-8")
_m = None


def oku(yol):
    import struct
    b = open(yol, "rb").read()
    i, fmt, sr, ch, bit, veri = 12, None, None, None, None, None
    while i + 8 <= len(b):
        ad, boy = b[i:i + 4], struct.unpack("<I", b[i + 4:i + 8])[0]
        if ad == b"fmt ": fmt, ch, sr = struct.unpack("<HHI", b[i + 8:i + 16]); bit = struct.unpack("<H", b[i + 22:i + 24])[0]
        elif ad == b"data": veri = b[i + 8:i + 8 + boy]
        i += 8 + boy + (boy & 1)
    if fmt == 3: x = np.frombuffer(veri, dtype="<f4").astype(np.float32)
    else: x = np.frombuffer(veri, dtype="<i2").astype(np.float32) / 32768.0
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    return x, sr


def puan(x, sr):
    global _m
    if _m is None:
        _m = torch.hub.load("tarepan/SpeechMOS:v1.2.0", "utmos22_strong", trust_repo=True)
        _m.eval()
    with torch.inference_mode():
        return float(_m(torch.from_numpy(np.ascontiguousarray(x, dtype=np.float32))[None], sr).item())


if __name__ == "__main__":
    etiket = sys.argv[1]
    dosyalar = [d for a in sys.argv[2:] for d in sorted(glob.glob(a))]
    P = []
    for d in dosyalar:
        x, sr = oku(d)
        p = puan(x, sr)
        P.append(p)
        if os.environ.get("UTMOS_AYRINTI"): print(f"  {os.path.basename(d):32s} {p:.2f}")
    P = np.array(P)
    print(f"{etiket:30s} n={len(P):3d}  UTMOS ort {P.mean():.2f}  en dusuk {P.min():.2f}  en yuksek {P.max():.2f}")
