# ham TTS (16 kHz) -> oyun klibi (44.1 kHz): komuta satirlari telsiz (bant, kirilma, parazit, squelch), seri satirlari spiker (sikistirma, hafif oda)
import numpy as np, wave, os, sys, json, uuid, glob

SR = 44100
rng = np.random.default_rng(20261109)
HAM, CIKTI = sys.argv[1], sys.argv[2]


def oku(yol):
    w = wave.open(yol); n = w.getnframes(); sr = w.getframerate(); ch = w.getnchannels(); sw = w.getsampwidth()
    d = np.frombuffer(w.readframes(n), dtype='<i2' if sw == 2 else '<i4').astype(float)
    if ch > 1: d = d.reshape(-1, ch).mean(axis=1)
    return d / (32768.0 if sw == 2 else 2147483648.0), sr


def yeniden_ornekle(x, sr):
    if sr == SR: return x
    t_eski = np.arange(len(x)) / sr
    t_yeni = np.arange(int(len(x) * SR / sr)) / SR
    return np.interp(t_yeni, t_eski, x)


def biquad(x, b, a):
    b0, b1, b2 = b; a0, a1, a2 = a
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros_like(x); x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        v = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, x[i], y1, v
        y[i] = v
    return y


def alcak_gec(x, fc, q=0.707):
    w0 = 2 * np.pi * fc / SR; a = np.sin(w0) / (2 * q); c = np.cos(w0)
    return biquad(x, ((1 - c) / 2, 1 - c, (1 - c) / 2), (1 + a, -2 * c, 1 - a))


def yuksek_gec(x, fc, q=0.707):
    w0 = 2 * np.pi * fc / SR; a = np.sin(w0) / (2 * q); c = np.cos(w0)
    return biquad(x, ((1 + c) / 2, -(1 + c), (1 + c) / 2), (1 + a, -2 * c, 1 - a))


def tepe(x, fc, kazanc_db, q=1.0):
    A = 10 ** (kazanc_db / 40); w0 = 2 * np.pi * fc / SR; a = np.sin(w0) / (2 * q); c = np.cos(w0)
    return biquad(x, (1 + a * A, -2 * c, 1 - a * A), (1 + a / A, -2 * c, 1 - a / A))


def zarf(x, atak=0.003, birakma=0.08):
    y = np.zeros_like(x); e = 0.0
    ka, kb = np.exp(-1 / (atak * SR)), np.exp(-1 / (birakma * SR))
    ax = np.abs(x)
    for i in range(len(x)):
        k = ka if ax[i] > e else kb
        e = k * e + (1 - k) * ax[i]; y[i] = e
    return y


def sikistir(x, esik_db=-18, oran=4.0, makyaj_db=6.0):
    e = zarf(x, 0.004, 0.12) + 1e-9
    e_db = 20 * np.log10(e)
    fazla = np.maximum(0, e_db - esik_db)
    kazanc_db = -fazla * (1 - 1 / oran) + makyaj_db
    return x * 10 ** (kazanc_db / 20)


def doyur(x, k):
    return np.tanh(x * k) / np.tanh(k)


def gurultu(n): return rng.standard_normal(n)


def pembe(n):
    # basit pembe gurultu: beyazin kumulatif filtresi
    b = gurultu(n)
    y = np.zeros(n); s = np.zeros(7)
    katsayi = [0.99886, 0.99332, 0.96900, 0.86650, 0.55000, -0.7616]
    for i in range(n):
        w = b[i]
        s[0] = katsayi[0] * s[0] + w * 0.0555179; s[1] = katsayi[1] * s[1] + w * 0.0750759
        s[2] = katsayi[2] * s[2] + w * 0.1538520; s[3] = katsayi[3] * s[3] + w * 0.3104856
        s[4] = katsayi[4] * s[4] + w * 0.5329522; s[5] = katsayi[5] * s[5] - w * 0.0168980
        y[i] = (s[:6].sum() + s[6] + w * 0.5362) * 0.11; s[6] = w * 0.115926
    return y


def squelch(sure, acilis):
    n = int(sure * SR); t = np.arange(n) / SR
    x = gurultu(n)
    x = yuksek_gec(alcak_gec(x, 3800), 900)
    z = np.exp(-t / (0.012 if acilis else 0.02)) if acilis else (1 - np.exp(-t / 0.004)) * np.exp(-t / 0.018)
    return x / (np.max(np.abs(x)) + 1e-9) * z


def telsiz(x):
    # sessizlikleri kirp (bas / son 60 ms pay)
    e = zarf(x, 0.002, 0.05)
    ac = np.nonzero(e > 0.01)[0]
    if len(ac):
        x = x[max(0, ac[0] - int(0.06 * SR)):min(len(x), ac[-1] + int(0.12 * SR))]
    # bant: 280 - 3400 Hz, 1.8 kHz'de bir tepe (telsiz hoparloru)
    y = yuksek_gec(x, 280); y = yuksek_gec(y, 280)
    y = alcak_gec(y, 3400); y = alcak_gec(y, 3400)
    y = tepe(y, 1800, 4.0, 1.2)
    y = sikistir(y, -20, 5.0, 8.0)
    y = doyur(y, 2.4)
    # tasiyici acikken hafif parazit, konusma zarfiyla biraz artan
    e2 = zarf(y, 0.003, 0.15)
    par = yuksek_gec(alcak_gec(pembe(len(y)), 3400), 400)
    par = par / (np.max(np.abs(par)) + 1e-9) * (0.010 + 0.02 * np.clip(e2 / (np.max(e2) + 1e-9), 0, 1))
    y = y + par
    # squelch: baslangicta "pşt", sonda kisa kapanis tiki
    bas, son = squelch(0.09, True) * 0.5, squelch(0.07, False) * 0.35
    bos = np.zeros(int(0.03 * SR))
    y = np.concatenate([bas, bos, y, bos, son])
    return y


def spiker(x):
    e = zarf(x, 0.002, 0.05)
    ac = np.nonzero(e > 0.01)[0]
    if len(ac):
        x = x[max(0, ac[0] - int(0.03 * SR)):min(len(x), ac[-1] + int(0.25 * SR))]
    y = yuksek_gec(x, 110)
    y = tepe(y, 3000, 3.0, 1.0)
    y = tepe(y, 180, 2.5, 1.0)
    y = sikistir(y, -16, 6.0, 7.0)
    y = doyur(y, 1.5)
    # kisa oda: uc tarak + sonum
    kuyruk = np.zeros(len(y) + int(0.35 * SR)); kuyruk[:len(y)] = y
    oda = np.zeros_like(kuyruk)
    for gec, geri in ((0.023, 0.42), (0.031, 0.38), (0.041, 0.33)):
        d = int(gec * SR); z = np.zeros_like(kuyruk)
        for i in range(d, len(kuyruk)):
            z[i] = kuyruk[i - d] + geri * z[i - d]
        oda += z
    oda = alcak_gec(oda, 4500) * 0.12
    y = kuyruk + oda
    return y


META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conserveMemory: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  preloadAudioData: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

os.makedirs(CIKTI, exist_ok=True)
for yol in sorted(glob.glob(os.path.join(HAM, '*.wav'))):
    ad = os.path.splitext(os.path.basename(yol))[0]
    x, sr = oku(yol)
    x = yeniden_ornekle(x, sr)
    stil = 'spiker' if ad.startswith('seri_') or ad in ('kafadan', 'uzak_atis') else 'komuta'
    y = spiker(x) if stil == 'spiker' else telsiz(x)
    y = y - np.mean(y)
    y = y * (10 ** (-2.0 / 20) / (np.max(np.abs(y)) + 1e-9))
    n_c = int(0.01 * SR); y[-n_c:] *= np.linspace(1, 0, n_c)
    hedef = os.path.join(CIKTI, ad + '.wav')
    pcm = (np.clip(y, -1, 1) * 32767).astype('<i2')
    with wave.open(hedef, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    meta = hedef + '.meta'
    if not os.path.exists(meta):
        open(meta, 'w', encoding='utf-8', newline='\n').write(META.format(guid=uuid.uuid4().hex))
    rms = np.sqrt(np.mean(y ** 2))
    print(json.dumps({'ad': ad, 'stil': stil, 'sure_sn': round(len(y) / SR, 2), 'rms_db': round(20 * np.log10(rms + 1e-9), 1)}))
