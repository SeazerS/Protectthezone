"""acilis girisinin sesi (numpy, ses karti / hoparlor gerekmez). zaman cizelgesi Script/AcilisGirisi.cs ile AYNI olmali.
cikti: Resources/Acilis/acilis_ses.wav (18 sn, 44.1 kHz stereo) + tik_0..2.wav
kullanim: python ses_uret.py <cikti klasoru>
"""
import sys, os, wave
import numpy as np

SR = 44100
CIKTI = sys.argv[1] if len(sys.argv) > 1 else "."
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1103)

# ---- zaman cizelgesi (AcilisGirisi.cs) ----
T_BASLIK = 1.3
T_KES, T_K1, T_K2, T_BOOM = 10.6, 11.5, 12.5, 14.0
CIZIRTI = [(3.3, .14), (5.0, .12), (6.9, .16), (8.8, .12), (9.5, .10), (10.45, .15)]
ATIM_BAS, ATIM_ARA0, ATIM_ARA1, DUB = 2.0, 1.35, 0.80, 0.24
T_TOPLAM = 18.0
N = int(SR * T_TOPLAM)
t = np.arange(N) / SR


def smooth(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def filtre(x, lo=None, hi=None):
    """FFT ile sifir fazli band suzgeci (kenarlar yumusak)."""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1.0 / SR)
    m = np.ones_like(f)
    if lo: m *= smooth((f - lo * 0.7) / (lo * 0.6))
    if hi: m *= 1.0 - smooth((f - hi * 0.8) / (hi * 0.4))
    return np.fft.irfft(X * m, len(x))


def gurultu(n, lo=None, hi=None):
    return filtre(rng.standard_normal(n), lo, hi)


def pencere(t0, t1, yumusak=0.03):
    """t0-t1 arasi 1, kenarlari yumusak"""
    return smooth((t - t0) / yumusak) * (1.0 - smooth((t - t1) / yumusak))


def yerlestir(hedef, x, t0, kazanc=1.0):
    i = int(t0 * SR)
    j = min(len(hedef), i + len(x))
    if i < len(hedef) and j > i:
        hedef[i:j] += x[: j - i] * kazanc


def yanki_tepki(sure, tau, hi=4500, tohum=0):
    r = np.random.default_rng(tohum)
    n = int(sure * SR)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR / tau)
    ir = filtre(ir, 120, hi)
    ir[: int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR))
    return ir / np.sqrt(np.sum(ir ** 2))


def yanki(x, ir):
    n = len(x) + len(ir)
    boy = 1 << (n - 1).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, boy) * np.fft.rfft(ir, boy), boy)[: len(x)]
    return y


# ---------------- katmanlar (mono) ----------------
def drone():
    x = np.zeros(N)
    for i, f in enumerate([36.71, 55.0, 73.42]):
        for det in (-0.35, 0.35):
            ph = 2 * np.pi * (f + det) * t
            x += (np.sin(ph) * 0.5 + 0.22 * np.sin(2 * ph + 0.7)) / (i + 1)
    f2 = 77.78 + 4.0 * smooth((t - 3) / 8)
    x += 0.2 * np.sin(2 * np.pi * np.cumsum(f2) / SR) * smooth((t - 3.0) / 4)
    x *= 0.8 + 0.2 * np.sin(2 * np.pi * 0.09 * t)
    x = filtre(x, 25, 420)
    env = smooth(t / 3.2) ** 1.4 * (0.62 + 0.38 * smooth((t - 3) / 7.0))
    return x * env * pencere(0, T_KES, 0.025)


def kesintiden_sonra():
    """T_KES ile T_BOOM arasi: elektrik uguldamasi + cok alcak ton, giderek yukselir"""
    x = np.sin(2 * np.pi * 41.2 * t) * 0.5 + np.sin(2 * np.pi * 82.4 * t) * 0.18
    x += (np.sin(2 * np.pi * 100 * t) * 0.07 + np.sin(2 * np.pi * 300 * t) * 0.02) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * t))
    env = (0.35 + 0.65 * smooth((t - T_KES) / (T_BOOM - T_KES)))
    return x * env * pencere(T_KES + 0.04, T_BOOM, 0.02)


def kalp():
    """kalp atisi: lub-dub, sikliklasir ve guclenir; zamanlar kodla ayni formul"""
    out = np.zeros(N)
    atimlar = []
    ta = ATIM_BAS
    while ta < T_KES - 0.25:
        atimlar.append(ta)
        p = ATIM_ARA0 + (ATIM_ARA1 - ATIM_ARA0) * np.clip((ta - ATIM_BAS) / (T_KES - ATIM_BAS), 0, 1)
        ta += p
    for k, ta in enumerate(atimlar):
        guc = 0.34 + 0.56 * np.clip((ta - ATIM_BAS) / (T_KES - ATIM_BAS), 0, 1)
        for ofset, amp, f0 in ((0.0, 1.0, 66.0), (DUB, 0.72, 76.0)):
            n = int(0.34 * SR)
            tt = np.arange(n) / SR
            f = 34.0 + (f0 - 34.0) * np.exp(-tt / 0.045)
            ses = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.075)
            tik = gurultu(n, None, 900) * np.exp(-tt / 0.012) * 0.5
            yerlestir(out, (ses + tik) * amp * guc, ta + ofset)
    return out, atimlar


def siren():
    f = 650.0 + 150.0 * np.sin(2 * np.pi * 0.12 * t - np.pi / 2)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)
    x = filtre(x, 320, 1500)
    env = smooth((t - 0.6) / 2.8) * (1.0 - 0.6 * smooth((t - 8.5) / 2.0))
    x = x * env * pencere(0.5, T_KES, 0.025)
    # uzak, yankili: tekrarlar
    cikis = x.copy()
    for k, (gec, kaz) in enumerate(((0.37, 0.5), (0.74, 0.3), (1.11, 0.18))):
        d = int(gec * SR)
        cikis[d:] += x[:-d] * kaz
    return cikis


def statik():
    x = np.zeros(N)
    # surekli ince hisilti
    x += gurultu(N, 2500, 9000) * 0.05 * pencere(T_BASLIK - 0.2, T_KES, 0.2)
    # cizirtilar: bas, sure
    olaylar = [(0.8, 0.12), (T_BASLIK, 0.34)] + CIZIRTI
    for bas, sure in olaylar:
        n = int(sure * SR)
        g = gurultu(n, 500, 7000)
        kapi = (rng.random(n // 130 + 1) > 0.42).astype(float)
        kapi = np.repeat(kapi, 130)[:n]
        zarf = np.sin(np.pi * np.arange(n) / n) ** 0.5
        # ince vizilti: modulasyonlu 120 Hz
        buzz = np.sign(np.sin(2 * np.pi * 120 * np.arange(n) / SR)) * 0.05
        yerlestir(x, (g * kapi * 1.0 + buzz) * zarf, bas, 0.55)
    # son cizirti: guc kesilir gibi alcalan ton
    bas, sure = CIZIRTI[-1]
    n = int(0.34 * SR)
    tt = np.arange(n) / SR
    f = 900.0 * np.exp(-tt / 0.07) + 45.0
    yerlestir(x, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.14) * 0.22, bas)
    return x


def acil_ton():
    """acil durum yayin tonu: 853 + 960 Hz, bozuk / telsizden gelir gibi"""
    n = int(0.62 * SR)
    tt = np.arange(n) / SR
    x = np.sin(2 * np.pi * 853 * tt) + np.sin(2 * np.pi * 960 * tt)
    x = np.tanh(2.2 * x * 0.5) / 2.2 * 2.0
    x = filtre(x, 500, 3800) + gurultu(n, 800, 5000) * 0.1
    zarf = smooth(tt / 0.02) * (1.0 - smooth((tt - 0.46) / 0.15))
    out = np.zeros(N)
    yerlestir(out, x * zarf, T_BASLIK + 0.04, 0.11)
    return out


def darbe_katmani(t0, amp, buyuk=False):
    """sub dususu + govde + metal cinlama (yanki sonradan eklenir)"""
    sure = 3.0 if buyuk else 1.8
    n = int(sure * SR)
    tt = np.arange(n) / SR
    f0, f1, tau = (78.0, 21.0, 0.28) if buyuk else (95.0, 28.0, 0.14)
    f = f1 + (f0 - f1) * np.exp(-tt / tau)
    sub = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / (1.1 if buyuk else 0.5))
    govde = gurultu(n, 40, 1400 if buyuk else 2200) * np.exp(-tt / (0.25 if buyuk else 0.12)) * 0.7
    catlak = gurultu(n, 900, 7000) * np.exp(-tt / 0.035) * (0.55 if buyuk else 0.4)
    metal = np.zeros(n)
    for r, a, tc in ((1.0, 1.0, 1.4), (1.504, 0.7, 1.0), (2.136, 0.5, 0.8), (2.81, 0.35, 0.6), (3.9, 0.2, 0.4)):
        metal += np.sin(2 * np.pi * 148 * r * tt + r) * a * np.exp(-tt / tc)
    metal *= 0.09 * smooth(tt / 0.004)
    out = np.zeros(N)
    yerlestir(out, (sub + govde + catlak + metal) * amp, t0)
    return out


def yukselis():
    """T_K2 -> T_BOOM: suzgeci taramali gurultu + yukselen ton, birden kesilir"""
    ilk, son = T_K2 + 0.15, T_BOOM
    n = int((son - ilk) * SR)
    tt = np.arange(n) / SR
    u = tt / (son - ilk)
    # durum degiskenli suzgec (Chamberlin), merkez frekans ustel
    ham = rng.standard_normal(n)
    fc = 250.0 * (4500.0 / 250.0) ** u
    q = 0.22
    alt = band = 0.0
    cikis = np.empty(n)
    for i in range(n):
        f = 2.0 * np.sin(np.pi * fc[i] / SR)
        alt += f * band
        yuksek = ham[i] - alt - q * band
        band += f * yuksek
        cikis[i] = band
    cikis /= np.max(np.abs(cikis)) + 1e-9
    zarf = u ** 2.0
    ton_f = 110.0 * (880.0 / 110.0) ** u
    ton = np.sin(2 * np.pi * np.cumsum(ton_f) / SR) + 0.8 * np.sin(2 * np.pi * np.cumsum(ton_f * 1.06) / SR)
    ton *= (0.6 + 0.4 * np.sin(2 * np.pi * (6.0 + 12.0 * u) * tt))
    govde = cikis * 0.42 + ton * 0.14
    govde *= zarf * smooth((son - ilk - tt) / 0.012)
    out = np.zeros(N)
    yerlestir(out, govde, ilk)
    return out


def tik(f, tohum, sure=0.045):
    r = np.random.default_rng(tohum)
    n = int(sure * SR)
    tt = np.arange(n) / SR
    tik_ = filtre(r.standard_normal(n), 1800, 9000) * np.exp(-tt / 0.0035)
    blip = np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.007)
    alt = np.sin(2 * np.pi * 190 * tt) * np.exp(-tt / 0.012) * 0.5
    x = tik_ * 0.55 + blip * 0.45 + alt
    return x / (np.max(np.abs(x)) + 1e-9) * 0.7


def stereo_yap(mono, gecikme_ms=0.0, tohum=0):
    """mono katmani iki kanala hafif farkli ver (derinlik)"""
    sol = mono.copy()
    d = int(gecikme_ms / 1000.0 * SR)
    sag = np.roll(mono, d) if d else mono.copy()
    return np.stack([sol, sag], axis=1)


def yaz(yol, x, kanal):
    x = np.clip(x, -1.0, 1.0)
    pcm = (x * 32767.0).astype('<i2')
    with wave.open(yol, 'wb') as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())


if __name__ == '__main__':
    # katmanlar
    def db(x): return 20 * np.log10(x + 1e-9)

    def rms_hedef(x, hedef_db):
        m = np.abs(x) > np.max(np.abs(x)) * 0.01
        return x * (10 ** (hedef_db / 20.0) / (np.sqrt(np.mean(x[m] ** 2)) + 1e-12))

    def tepe_hedef(x, hedef_db):
        return x * (10 ** (hedef_db / 20.0) / (np.max(np.abs(x)) + 1e-12))

    dr = rms_hedef(drone(), -29)
    ku = rms_hedef(kesintiden_sonra(), -30)
    kalp_, atimlar = kalp()
    kalp_ = tepe_hedef(kalp_, -10)
    si = rms_hedef(siren(), -38)
    st = tepe_hedef(statik(), -15)
    ac = tepe_hedef(acil_ton(), -16)
    yk = tepe_hedef(yukselis(), -11)
    dar1 = darbe_katmani(T_K1, 0.9)
    dar2 = darbe_katmani(T_K2, 1.0)
    boom = darbe_katmani(T_BOOM, 1.6, True)

    # yanki: darbeler ve boom salon yanki alir
    ir_kisa = yanki_tepki(1.6, 0.45, 5000, 1)
    ir_uzun = yanki_tepki(3.4, 0.95, 4200, 2)
    ir_uzun_r = yanki_tepki(3.4, 0.95, 4200, 3)
    ir_kisa_r = yanki_tepki(1.6, 0.45, 5000, 4)
    dar = dar1 + dar2
    dar_sol = dar + 0.55 * yanki(dar, ir_kisa)
    dar_sag = dar + 0.55 * yanki(dar, ir_kisa_r)
    boom_sol = boom + 0.9 * yanki(boom, ir_uzun)
    boom_sag = boom + 0.9 * yanki(boom, ir_uzun_r)
    # darbe / boom tepeleri: ilk iki darbe -5 dBFS, boom -1.5 dBFS civari
    k_dar = 10 ** (-5.0 / 20.0) / (np.max(np.abs(np.concatenate([dar_sol, dar_sag]))) + 1e-12)
    k_boom = 10 ** (-1.8 / 20.0) / (np.max(np.abs(np.concatenate([boom_sol, boom_sag]))) + 1e-12)
    dar_sol *= k_dar; dar_sag *= k_dar; boom_sol *= k_boom; boom_sag *= k_boom
    sir_yank = si + 0.4 * yanki(si, ir_kisa)

    sol = dr + ku + kalp_ + sir_yank + st + ac + yk + dar_sol + boom_sol
    sag = (np.roll(dr, 28) + np.roll(ku, 19) + np.roll(kalp_, 5) + np.roll(sir_yank, 90) + np.roll(st, 410) + np.roll(ac, 7)
           + np.roll(yk, 31) + dar_sag + boom_sag)
    mix = np.stack([sol, sag], axis=1)

    # son tepe: yumusak sinirlama
    guc = 1.0
    mix = np.tanh(mix * guc) / np.tanh(guc) * 0.92
    mix *= (1.0 - smooth((t - 17.2) / 0.8))[:, None]   # son 0.8 sn uzun sonum
    mix *= smooth(t / 0.5)[:, None]
    yaz(os.path.join(CIKTI, "acilis_ses.wav"), mix, 2)
    for i, f in enumerate((2300.0, 2700.0, 2050.0)):
        k = tik(f, 40 + i)
        yaz(os.path.join(CIKTI, f"tik_{i}.wav"), k, 1)

    # rapor
    def db(x): return 20 * np.log10(x + 1e-9)
    print(f"acilis_ses: {T_TOPLAM:.0f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms (dBFS): " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(T_TOPLAM))))
    print("kalp atimlari (kod ayni formulu kullaniyor): " + ", ".join(f"{a:.2f}" for a in atimlar))

