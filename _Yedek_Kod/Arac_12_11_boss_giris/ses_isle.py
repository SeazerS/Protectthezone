# boss girisi sesleri: soz (secilen aday -> dev canavar sesi), kukreme, yere vurus gumlemesi, cene zarfi. ses calmaz, dosya yazar.
# kullanim: python ses_isle.py <secilen_aday.wav> <cikti klasoru> [--sadece soz|kukreme|darbe]
import os, subprocess, sys, wave
import numpy as np
import parselmouth
from parselmouth.praat import call

SR = 44100
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
OYUN = r"c:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Audio\Enemy"
rng = np.random.default_rng(7)


def oku(yol, sr=SR):
    """her bicimi ffmpeg ile mono float'a cevirir"""
    p = subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-i", yol, "-ac", "1", "-ar", str(sr), "-f", "f32le", "-"], capture_output=True, check=True)
    return np.frombuffer(p.stdout, dtype="<f4").astype(np.float64)


def yaz(yol, x, sr=SR):
    x = np.asarray(x, dtype=np.float64)
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


def fft_suzgec(x, alt=None, ust=None, egim=24.0):
    """yumusak kenarli alcak / yuksek geciren (egim: oktav basina dB, yaklasik)"""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR) + 1e-6
    g = np.ones_like(f)
    if ust is not None:
        g *= 1 / np.sqrt(1 + (f / ust) ** (egim / 3))
    if alt is not None:
        g *= 1 / np.sqrt(1 + (alt / f) ** (egim / 3))
    return np.fft.irfft(X * g, n)


def raf(x, f0, kazanc_db, yukari=True):
    """basit raf esitleyici"""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR) + 1e-6
    k = 10 ** (kazanc_db / 20)
    u = 1 / (1 + (f0 / f) ** 2) if yukari else 1 / (1 + (f / f0) ** 2)
    return np.fft.irfft(X * (1 + (k - 1) * u), n)


def zarf_takip(x, atak=0.004, birak=0.08):
    a, b = np.exp(-1 / (atak * SR)), np.exp(-1 / (birak * SR))
    e = np.zeros_like(x); s = 0.0
    ax = np.abs(x)
    for i in range(len(x)):
        v = ax[i]
        s = a * s + (1 - a) * v if v > s else b * s + (1 - b) * v
        e[i] = s
    return e


def sikistir(x, esik_db=-18, oran=3.0, makyaj_db=4):
    e = zarf_takip(x) + 1e-9
    db = 20 * np.log10(e)
    asim = np.maximum(0, db - esik_db)
    kaz = -asim * (1 - 1 / oran) + makyaj_db
    return x * 10 ** (kaz / 20)


def yanki(x, sure=1.6, islak=0.2, on=0.012, seed=3):
    n = int(sure * SR)
    t = np.arange(n) / SR
    r = np.random.default_rng(seed).normal(0, 1, n) * np.exp(-t * 6.9 / sure)
    r = fft_suzgec(r, alt=120, ust=5000)
    r[: int(on * SR)] = 0
    r /= np.sqrt(np.sum(r ** 2)) + 1e-9
    L = 1 << int(np.ceil(np.log2(len(x) + n)))
    y = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(r, L), L)[: len(x) + n]
    out = np.concatenate([x, np.zeros(n)])
    # islak: kuru sesin enerjisine gore oran (0.25 = -12 dB)
    y *= np.sqrt(np.mean(x ** 2) / (np.mean(y ** 2) + 1e-12))
    return out + y * islak


def kirp_sessiz(x, esik=0.02, on=0.06, son=0.12):
    e = np.convolve(np.abs(x), np.ones(441) / 441, mode="same")
    i = np.where(e > esik * e.max())[0]
    if len(i) == 0:
        return x
    a = max(0, i[0] - int(on * SR)); b = min(len(x), i[-1] + int(son * SR))
    y = x[a:b].copy()
    k = int(0.01 * SR)
    y[:k] *= np.linspace(0, 1, k); y[-k * 4:] *= np.linspace(1, 0, k * 4)
    return y


def degistir(x, sr, bicim, perde, aralik=1.0, sure=1.0):
    """praat 'Change gender' (PSOLA): bicimlendirici kaydirma + yeni perde ortancasi"""
    s = parselmouth.Sound(x, sampling_frequency=sr)
    y = call(s, "Change gender", 60, 400, bicim, perde, aralik, sure)
    return y.values[0].astype(np.float64), int(y.sampling_frequency)


def yeniden_ornekle(x, sr_eski, sr_yeni=SR):
    if sr_eski == sr_yeni:
        return x
    n = int(len(x) * sr_yeni / sr_eski)
    return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)


def normal(x, tepe=0.89):
    return x * tepe / (np.abs(x).max() + 1e-9)


# ------------------------------------------------------------------ soz: dev canavar sesi
def soz_isle(yol):
    with wave.open(yol) as w:
        sr = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768
    x = kirp_sessiz(x)
    # ana katman: derin ve iri (bicim 0.84, perde ~66 Hz), hece hizi hafif yavas
    a, sa = degistir(x, sr, 0.84, 66, 0.85, 1.06)
    # alt katman: daha da derin, kaba (bicim 0.74, ~46 Hz), sadece govde frekanslari
    b, sb = degistir(x, sr, 0.74, 46, 0.7, 1.06)
    a = yeniden_ornekle(a, sa); b = yeniden_ornekle(b, sb)
    n = min(len(a), len(b)); a, b = a[:n], b[:n]
    b = fft_suzgec(b, ust=900)
    # hirilti: ust bantta doygun kopya
    h = np.tanh(fft_suzgec(a, alt=700) * 8) / 8
    govde = fft_suzgec(a, ust=180)
    y = a * 1.0 + b * 0.4 + h * 0.25 + govde * 0.5
    y = raf(y, 6500, -8, yukari=True)
    y = raf(y, 160, 3, yukari=False)
    y = sikistir(normal(y), esik_db=-16, oran=3, makyaj_db=3)
    # yanki fazla islak olunca (eski ayar) whisper sozu cozemiyordu: kuruya gore -13 dB
    y = yanki(normal(y), sure=1.3, islak=0.22)
    y = kirp_sessiz(y, esik=0.004, on=0.02, son=0.35)
    return normal(y, 0.9)


def cene_zarfi(y, hiz=60):
    """konusurken cene acikligi: hece enerjisi (60 Hz), 0..1"""
    adim = SR // hiz
    v = fft_suzgec(y, alt=150, ust=3000)
    e = np.array([np.sqrt(np.mean(v[i:i + adim] ** 2)) for i in range(0, len(v) - adim, adim)])
    e = e / (np.percentile(e, 97) + 1e-9)
    e = np.clip((e - 0.12) / 0.88, 0, 1) ** 0.8
    # 3 karelik yumusatma
    e = np.convolve(e, np.ones(3) / 3, mode="same")
    return e


# ------------------------------------------------------------------ kukreme
def kukreme_uret():
    ciglik = oku(os.path.join(OYUN, "Scream.mp3"))
    homur = oku(os.path.join(OYUN, "michael_t_p_l-zombie-uttering-1-408078.mp3"))

    def yavasla(x, oran):
        n = int(len(x) / oran)
        return np.interp(np.arange(n) * oran, np.arange(len(x)), x)

    a = yavasla(ciglik, 0.58)          # perde ~9.5 yarim ton asagi, uzar
    b = yavasla(homur, 0.5)
    sure = 2.5
    n = int(sure * SR)

    def sigdir(x):
        x = x[:n] if len(x) >= n else np.concatenate([x, np.zeros(n - len(x))])
        return x

    a, b = sigdir(kirp_sessiz(a, 0.03, 0.0, 0.2)), sigdir(kirp_sessiz(b, 0.03, 0.0, 0.2))
    t = np.arange(n) / SR
    # bogazdan hirlama: 34 Hz titresen alcak gurultu
    g = fft_suzgec(rng.normal(0, 1, n), alt=40, ust=420) * (0.55 + 0.45 * np.sin(2 * np.pi * 34 * t)) * 0.5
    # alt gumleme
    sub = np.sin(2 * np.pi * (48 - 14 * t / sure) * t) * np.exp(-t * 1.2) * 0.6
    zarf = np.minimum(1, t / 0.12) * np.clip((sure - t) / 0.9, 0, 1) ** 1.3
    y = (normal(a) * 0.9 + normal(b) * 0.55 + normal(g) * 0.4) * zarf + sub * np.minimum(1, t / 0.05)
    y = np.tanh(normal(y) * 1.8) / np.tanh(1.8)
    y = raf(y, 7000, -8, True)
    y = sikistir(y, esik_db=-14, oran=2.5, makyaj_db=2)
    y = yanki(y, sure=1.8, islak=0.22, seed=5)
    return normal(y, 0.9)


# ------------------------------------------------------------------ yere vurus gumlemesi
def darbe_uret():
    sure = 1.8
    n = int(sure * SR); t = np.arange(n) / SR
    boom = np.sin(2 * np.pi * (62 * np.exp(-t * 3.5) + 26) * t) * np.exp(-t * 2.6)
    vur = fft_suzgec(rng.normal(0, 1, n), alt=60, ust=2400) * np.exp(-t * 22) * 0.8
    # moloz: kucuk tikirtilar
    moloz = np.zeros(n)
    for _ in range(26):
        i = int(rng.uniform(0.03, 0.7) * SR); k = int(0.025 * SR)
        if i + k < n:
            moloz[i:i + k] += rng.normal(0, 1, k) * np.exp(-np.arange(k) / (0.006 * SR)) * rng.uniform(0.1, 0.35)
    moloz = fft_suzgec(moloz, alt=900, ust=6000)
    y = boom * 1.0 + vur + moloz
    y = np.tanh(normal(y) * 1.4)
    y = yanki(y, sure=1.2, islak=0.15, seed=9)
    return normal(y, 0.9)


if __name__ == "__main__":
    sec, cikti = sys.argv[1], sys.argv[2]
    sadece = sys.argv[sys.argv.index("--sadece") + 1] if "--sadece" in sys.argv else None
    os.makedirs(cikti, exist_ok=True)
    if sadece in (None, "soz"):
        y = soz_isle(sec)
        yaz(os.path.join(cikti, "boss_soz.wav"), y)
        z = cene_zarfi(y)
        open(os.path.join(cikti, "boss_soz_zarf.txt"), "w", encoding="ascii").write(" ".join("%.3f" % v for v in z))
        print("soz %.2f sn, zarf %d" % (len(y) / SR, len(z)))
    if sadece in (None, "kukreme"):
        y = kukreme_uret()
        yaz(os.path.join(cikti, "boss_kukreme.wav"), y)
        print("kukreme %.2f sn" % (len(y) / SR))
    if sadece in (None, "darbe"):
        y = darbe_uret()
        yaz(os.path.join(cikti, "boss_darbe.wav"), y)
        print("darbe %.2f sn" % (len(y) / SR))
