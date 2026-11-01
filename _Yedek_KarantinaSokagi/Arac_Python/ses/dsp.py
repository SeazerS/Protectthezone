# Ses sentezi icin kucuk DSP arac kutusu (numpy + scipy). Tum sinyaller float64, -1..1, sr=44100.
import numpy as np
from scipy import signal
import wave

SR = 44100
rng = np.random.default_rng(20261029)


def tohum(s):
    global rng
    rng = np.random.default_rng(s)


def sure(sn):
    return int(round(sn * SR))


def zaman(n):
    return np.arange(n) / SR


def beyaz(n):
    return rng.standard_normal(n)


def pembe(n):
    # 1/f gurultu (FFT ile sekillendirme)
    x = rng.standard_normal(n)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = 1.0
    X /= np.sqrt(f)
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)


def kahverengi(n, kacak=0.999):
    x = rng.standard_normal(n)
    y = signal.lfilter([1.0], [1.0, -kacak], x)
    y -= np.mean(y)
    return y / (np.std(y) + 1e-12)


def _sos(tur, f, derece=4):
    nyq = SR / 2
    if isinstance(f, (list, tuple)):
        w = [max(1.0, min(v, nyq * 0.98)) / nyq for v in f]
    else:
        w = max(1.0, min(f, nyq * 0.98)) / nyq
    return signal.butter(derece, w, btype=tur, output='sos')


def alcak(x, f, derece=4):
    return signal.sosfilt(_sos('lowpass', f, derece), x)


def yuksek(x, f, derece=4):
    return signal.sosfilt(_sos('highpass', f, derece), x)


def bant(x, f1, f2, derece=4):
    return signal.sosfilt(_sos('bandpass', [f1, f2], derece), x)


def rezonans(x, f, q):
    # tek tepe (peaking) - dar bant gecirgen
    b, a = signal.iirpeak(min(f, SR / 2 * 0.95) / (SR / 2), q)
    return signal.lfilter(b, a, x)


def zarf_ust(n, atak, bozunma):
    """atak (sn) lineer, sonra ustel bozunma (sn, 1/e)."""
    t = zaman(n)
    z = np.exp(-np.maximum(0, t - atak) / max(bozunma, 1e-4))
    if atak > 0:
        z = np.where(t < atak, t / atak, z)
    return z


def adsr(n, a, d, s, r):
    na, nd, nr = sure(a), sure(d), sure(r)
    ns = max(0, n - na - nd - nr)
    z = np.concatenate([np.linspace(0, 1, max(na, 1), endpoint=False),
                        np.linspace(1, s, max(nd, 1), endpoint=False),
                        np.full(ns, s),
                        np.linspace(s, 0, max(nr, 1))])
    return z[:n] if len(z) >= n else np.pad(z, (0, n - len(z)))


def yumusak_rastgele(n, hiz_hz, yumusaklik=4):
    """0..1 arasi yavas degisen rastgele egri (ruzgar sertligi, titreme...)."""
    adim = max(1, int(SR / max(hiz_hz, 0.01)))
    k = n // adim + 3
    noktalar = rng.random(k)
    x = np.interp(np.arange(n), np.arange(k) * adim, noktalar)
    for _ in range(yumusaklik):
        x = alcak(x, hiz_hz * 2, 2)
    x -= x.min()
    return x / (x.max() + 1e-12)


def ir_olustur(sure_sn, rt60_alcak, rt60_yuksek, on_gecikme=0.01, stereo=False, yogunluk=1.0):
    """Sentetik oda/sokak yansima tepkisi: banda gore farkli bozunan gurultu."""
    n = sure(sure_sn)
    kanallar = 2 if stereo else 1
    cikti = []
    bantlar = [(20, 300, rt60_alcak), (300, 1500, (rt60_alcak + rt60_yuksek) / 2), (1500, 8000, rt60_yuksek),
               (8000, 18000, rt60_yuksek * 0.6)]
    t = zaman(n)
    for _ in range(kanallar):
        ir = np.zeros(n)
        for f1, f2, rt in bantlar:
            g = bant(beyaz(n), f1, f2, 2)
            ir += g * np.exp(-6.9 * t / max(rt, 0.05))
        pd = sure(on_gecikme)
        ir = np.concatenate([np.zeros(pd), ir])[:n]
        ir *= yogunluk
        ir /= np.sqrt(np.sum(ir ** 2)) + 1e-12
        cikti.append(ir)
    return np.stack(cikti) if stereo else cikti[0]


def yansit(x, ir, islak=0.35, son_yumusat=True):
    """x mono -> (ir mono: mono, ir stereo: stereo). son_yumusat: kuru sinyalin sonu yansimaya girmeden
    sonumlenir - aksi halde kesik son yansimada 'tik' gibi duyulur."""
    if son_yumusat:
        x = np.asarray(x, dtype=np.float64).copy()
        k = max(sure(0.02), len(x) // 10)
        x[-k:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, k))
    if ir.ndim == 1:
        y = signal.fftconvolve(x, ir)[:len(x) + len(ir) - 1]
        kuru = np.pad(x, (0, len(y) - len(x)))
        return (1 - islak) * kuru + islak * y * (np.std(kuru) / (np.std(y) + 1e-12) if np.std(y) > 0 else 1)
    kanallar = []
    for c in range(ir.shape[0]):
        y = signal.fftconvolve(x, ir[c])
        kuru = np.pad(x, (0, len(y) - len(x)))
        olcek = np.std(kuru) / (np.std(y) + 1e-12)
        kanallar.append((1 - islak) * kuru + islak * y * olcek)
    return np.stack(kanallar)


def uzaklastir(x, mesafe_m, ir=None, islak=0.55):
    """Uzak ses: hava emilimi (alcak geciren), seviye, yansima."""
    kesim = float(np.clip(9000 * (30.0 / max(mesafe_m, 30.0)) ** 0.8, 900, 9000))
    y = alcak(x, kesim, 2)
    y = alcak(y, kesim * 1.4, 2)
    if ir is not None:
        y = yansit(y, ir, islak)
    return y


def yumusak_kirp(x, surus=1.5):
    return np.tanh(x * surus) / np.tanh(surus)


def normalle_tepe(x, db=-1.0):
    tepe = np.max(np.abs(x)) + 1e-12
    return x * (10 ** (db / 20) / tepe)


def normalle_rms(x, db=-20.0, tepe_sinir_db=-1.0):
    rms = np.sqrt(np.mean(x ** 2)) + 1e-12
    y = x * (10 ** (db / 20) / rms)
    tepe = np.max(np.abs(y))
    sinir = 10 ** (tepe_sinir_db / 20)
    if tepe > sinir:
        y *= sinir / tepe
    return y


def kenar_yumusat(x, giris=0.005, cikis=0.02):
    x = x.copy()
    ni, nc = sure(giris), sure(cikis)
    if x.ndim == 1:
        if ni > 0: x[:ni] *= np.linspace(0, 1, ni)
        if nc > 0: x[-nc:] *= np.linspace(1, 0, nc)
    else:
        if ni > 0: x[:, :ni] *= np.linspace(0, 1, ni)
        if nc > 0: x[:, -nc:] *= np.linspace(1, 0, nc)
    return x


def dongu_yap(x, gecis_sn):
    """Sonundaki gecis_sn'lik kismi basina karistirip dikissiz dongu yapar (esit guc)."""
    g = sure(gecis_sn)
    if x.ndim == 1:
        bas, son, orta = x[:g], x[-g:], x[g:-g]
        t = np.linspace(0, np.pi / 2, g)
        karisik = bas * np.sin(t) + son * np.cos(t)
        return np.concatenate([karisik, orta])
    return np.stack([dongu_yap(x[c], gecis_sn) for c in range(x.shape[0])])


def dc_sil(x):
    return yuksek(x, 18, 2) if x.ndim == 1 else np.stack([yuksek(c, 18, 2) for c in x])


def kaydet(yol, x):
    x = np.asarray(x)
    if x.ndim == 1:
        veri = x[:, None]
    else:
        veri = x.T
    veri = np.clip(veri, -1, 1)
    pcm = (veri * 32767).astype('<i2')
    with wave.open(yol, 'wb') as w:
        w.setnchannels(veri.shape[1])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def modal(n, modlar, vurus_gurultu=0.0, vurus_bant=(2000, 9000), vurus_sure=0.004):
    """modlar: [(frekans, genlik, bozunma_sn)] - metal/ahsap darbe."""
    t = zaman(n)
    y = np.zeros(n)
    for f, a, d in modlar:
        faz = rng.random() * 2 * np.pi
        y += a * np.sin(2 * np.pi * f * t + faz) * np.exp(-t / d)
    if vurus_gurultu > 0:
        k = sure(vurus_sure * 6)
        g = bant(beyaz(k), *vurus_bant, 2) * np.exp(-zaman(k) / vurus_sure)
        y[:k] += vurus_gurultu * g / (np.max(np.abs(g)) + 1e-12)
    return y


def sinus_tarama(n, f0, f1, egri=1.0, harmonikler=((1, 1.0),)):
    t = zaman(n)
    oran = (t / t[-1]) ** egri if n > 1 else t
    f = f0 + (f1 - f0) * oran
    faz = 2 * np.pi * np.cumsum(f) / SR
    return sum(a * np.sin(h * faz) for h, a in harmonikler)
