# boss kukremesi onizleme videosu: kopya cekiminin kareleri + bossun kendi sesleri (ugultu, kukreme, gumleme, kalp) + yagmur
import os, sys, subprocess, wave
import numpy as np
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
P = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Resources\BossGirisi"
KARE = r"E:\ptz_out\fragman5\kukreme2"
CIKTI = sys.argv[1]
SR, FPS = 44100, 30
K0, K1, K_BAS, K_TEPE = 100, 304, 137, 175
tmp = os.path.join(os.path.dirname(os.path.abspath(__file__)), "onizleme_tmp")
os.makedirs(tmp, exist_ok=True)


def wav(ad):
    hedef = os.path.join(tmp, ad + ".wav")
    if not os.path.exists(hedef):
        subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", os.path.join(P, ad + ".wav"), "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
    w = wave.open(hedef, "rb"); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0; w.close()
    return x.reshape(-1, 2)


N = int((K1 - K0) / FPS * SR)
mix = np.zeros((N, 2), np.float32)


def ekle(x, t, g):
    i = int(t * SR); j = min(N, i + len(x))
    if j > i: mix[i:j] += x[: j - i] * g


t_bas, t_tepe = (K_BAS - K0) / FPS, (K_TEPE - K0) / FPS
ekle(wav("boss_ugultu"), t_bas - 0.1, 0.45)
ekle(wav("boss_kukreme"), t_tepe - 0.12, 1.0)
ekle(wav("boss_gumleme"), t_tepe - 0.05, 0.75)
ekle(wav("boss_kalp"), t_tepe + 0.15, 0.6)
r = np.random.default_rng(3)
g = r.normal(0, 1, (N, 2)).astype(np.float32)
k = np.ones(5) / 5
yag = np.stack([np.convolve(g[:, c], k, "same") - np.convolve(g[:, c], np.ones(40) / 40, "same") for c in range(2)], 1)
mix += yag * 0.06
mix *= 0.9 / max(1e-6, np.percentile(np.abs(mix), 99.8))
mix = np.tanh(mix * 1.1) / np.tanh(1.1)
n = int(0.4 * SR); mix[-n:] *= np.linspace(1, 0, n)[:, None]; mix[: int(0.2 * SR)] *= np.linspace(0, 1, int(0.2 * SR))[:, None]
ses = os.path.join(tmp, "ses.wav")
with wave.open(ses, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-start_number", str(K0), "-i", os.path.join(KARE, "f_%05d.jpg"),
                "-i", ses, "-frames:v", str(K1 - K0), "-vf", "scale=in_range=pc:out_range=tv,format=yuv420p,fade=t=out:st=%.2f:d=0.4" % ((K1 - K0) / FPS - 0.4),
                "-c:v", "libx264", "-preset", "slow", "-crf", "20", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", CIKTI], check=True)
print("yazildi", CIKTI)
