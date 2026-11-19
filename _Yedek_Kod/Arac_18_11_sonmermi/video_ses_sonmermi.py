"""son mermi videosu icin ses: SonMermiTest video kipinin ses_olaylari.txt dosyasindaki anlara klipleri yerlestirir.
olaylar: ates <sn> <silah klibi yolu>, donma <sn>, ucus <sn>, isabet <sn>, sting <sn>  (sn = videodaki saniye)
oyundaki gibi: atis sesi ilk 0.1 sn net, sonra dunya bogulur (alcak gecis); ucus sesi 0.27 sn'de acilir, isabette kesilir.
kullanim: python video_ses_sonmermi.py <kare klasoru> <cikti.wav> <proje kok> <ffmpeg.exe>
"""
import os, subprocess, sys, tempfile, wave
import numpy as np

SR = 44100
FPS = 30.0
klasor, cikti, kok, ffmpeg = sys.argv[1:5]


def oku(yol):
    if not yol.lower().endswith(".wav"):
        gecici = os.path.join(tempfile.mkdtemp(), "c.wav")
        subprocess.run([ffmpeg, "-y", "-loglevel", "error", "-i", yol, "-ar", str(SR), "-ac", "2", gecici], check=True)
        yol = gecici
    w = wave.open(yol, "rb"); ch = w.getnchannels(); sr = w.getframerate(); sw = w.getsampwidth()
    ham = w.readframes(w.getnframes()); w.close()
    if sw != 2 or sr != SR:
        gecici = os.path.join(tempfile.mkdtemp(), "c.wav")
        subprocess.run([ffmpeg, "-y", "-loglevel", "error", "-i", yol, "-ar", str(SR), "-ac", "2", "-sample_fmt", "s16", gecici], check=True)
        return oku(gecici)
    x = np.frombuffer(ham, dtype="<i2").astype(np.float32) / 32768.0
    x = x.reshape(-1, ch)
    if ch == 1: x = np.repeat(x, 2, axis=1)
    return x


def alcak(x, hz):
    X = np.fft.rfft(x, axis=0); f = np.fft.rfftfreq(len(x), 1.0 / SR)
    m = 1.0 / np.sqrt(1.0 + (f / hz) ** 4)
    return np.fft.irfft(X * m[:, None], len(x), axis=0).astype(np.float32)


def koy(mix, x, t, k=1.0):
    i = int(round(t * SR)); j = min(len(mix), i + len(x))
    if 0 <= i < len(mix): mix[i:j] += x[: j - i] * k


n_kare = len([f for f in os.listdir(klasor) if f.startswith("f_") and f.endswith(".jpg")])
sure = n_kare / FPS; N = int(round(sure * SR))
mix = np.zeros((N, 2), dtype=np.float32)
olay = {}
for satir in open(os.path.join(klasor, "ses_olaylari.txt"), encoding="utf-8"):
    p = satir.split()
    if len(p) >= 2: olay[p[0]] = (float(p[1]), p[2] if len(p) > 2 else "")
zafer = os.path.join(kok, "Assets", "Resources", "Zafer")
t_isabet = olay.get("isabet", (sure, ""))[0]

if "ates" in olay and olay["ates"][1]:
    a = oku(os.path.join(kok, olay["ates"][1]))
    n0 = int(0.1 * SR); bog = alcak(a, 650.0)
    g = np.clip((np.arange(len(a)) - n0) / (0.12 * SR), 0, 1)[:, None]
    koy(mix, a * (1 - g) + bog * g * 0.8, olay["ates"][0], 0.8)
if "donma" in olay:
    koy(mix, oku(os.path.join(zafer, "sonmermi_donma.wav")), olay["donma"][0], 0.95)
if "ucus" in olay:
    u = oku(os.path.join(zafer, "sonmermi_ucus.wav"))
    t0 = olay["ucus"][0]
    zarf = np.clip(np.arange(len(u)) / (0.27 * SR), 0, 1)[:, None] * 0.85
    kes = int(max(0.0, t_isabet - t0) * SR)
    if kes < len(u): zarf[kes:] = 0; zarf[max(0, kes - 400):kes] *= np.linspace(1, 0, min(400, kes))[:, None]
    koy(mix, u * zarf, t0)
if "isabet" in olay:
    koy(mix, oku(os.path.join(zafer, "sonmermi_isabet.wav")), t_isabet, 1.0)
if "sting" in olay:
    koy(mix, oku(os.path.join(zafer, "zafer_sting.wav")), olay["sting"][0], 0.9)

tepe = np.max(np.abs(mix)) + 1e-9
if tepe > 0.98: mix *= 0.98 / tepe
pcm = (np.clip(mix, -1, 1) * 32767.0).astype("<i2")
with wave.open(cikti, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print(f"video {sure:.2f} sn ({n_kare} kare), olaylar: " + ", ".join(f"{k} {v[0]:.2f}" for k, v in olay.items()))
