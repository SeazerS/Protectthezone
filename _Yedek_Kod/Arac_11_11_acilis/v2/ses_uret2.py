"""acilis girisi sesi, 2. surum (daha gerilimli). zaman cizelgesi Script/AcilisGirisi.cs ile AYNI olmali.
yeniler: uyumsuz gerilim katmani (kume), hareket algilayici bipleri (yaklastikca hizlanir), oyunun kendi zombi kayitlari
(kamera goruntusunde telsizden, ortamda uzaktan yankili), bariyere uzak vuruslar, kesilmeden sonra tam sessizlik + karanlikta tek kalp atisi.
cikti: acilis_ses.wav (19.5 sn) + tik_0..2.wav
kullanim: python ses_uret2.py <zombi kayitlari klasoru (wav)> <cikti klasoru>
"""
import sys, os, wave
import numpy as np

SR = 44100
KAYNAK = sys.argv[1]
CIKTI = sys.argv[2]
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1103)

# ---- zaman cizelgesi (AcilisGirisi.cs) ----
T_BASLIK = 1.3
T_TAKIP = 7.5
T_KES, T_YALNIZ, T_K1, T_K2, T_BOOM = 10.9, 12.3, 12.9, 13.9, 15.4
CIZIRTI = [(3.3, .14), (5.05, .1), (5.82, .1), (7.4, .12), (8.95, .08), (9.47, .1), (10.25, .12), (10.6, .1), (10.75, .15)]
KAMERALAR = [(5.1, 5.85), (9.0, 9.5), (11.6, 11.74)]
ATIM_BAS, ATIM_ARA0, ATIM_ARA1, DUB = 2.0, 1.3, 0.55, 0.24
TAKIP_UZAK, TAKIP_YAKIN = 140.0, 12.0
T_TOPLAM = 19.5
N = int(SR * T_TOPLAM)
t = np.arange(N) / SR


def smooth(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def filtre(x, lo=None, hi=None):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1.0 / SR)
    m = np.ones_like(f)
    if lo: m *= smooth((f - lo * 0.7) / (lo * 0.6))
    if hi: m *= 1.0 - smooth((f - hi * 0.8) / (hi * 0.4))
    return np.fft.irfft(X * m, len(x))


def gurultu(n, lo=None, hi=None):
    return filtre(rng.standard_normal(n), lo, hi)


def pencere(t0, t1, yumusak=0.03):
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
    return np.fft.irfft(np.fft.rfft(x, boy) * np.fft.rfft(ir, boy), boy)[: len(x)]


def oku(ad):
    w = wave.open(os.path.join(KAYNAK, ad + ".wav"), "rb")
    ch, sr = w.getnchannels(), w.getframerate()
    x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    w.close()
    assert sr == SR, (ad, sr)
    return x.reshape(-1, ch).mean(axis=1)


def en_yuksek(x, sure, atla=None):
    """kaydin en gurultulu 'sure' saniyelik parcasi (atla: o araligi secme)"""
    n = int(sure * SR)
    c = np.concatenate([[0.0], np.cumsum(x ** 2)])
    w = c[n:] - c[:-n]
    if atla is not None:
        a0, a1 = atla
        w[max(0, a0 - n):a1] = -1
    i = int(np.argmax(w))
    return x[i:i + n].copy(), i, i + n


def zarfla(x, giris=0.008, cikis=0.02):
    n = len(x)
    e = np.ones(n)
    a, b = int(giris * SR), int(cikis * SR)
    if a: e[:a] = np.linspace(0, 1, a)
    if b: e[-b:] *= np.linspace(1, 0, b)
    return x * e


def tepe(x, db):
    return x * (10 ** (db / 20.0) / (np.max(np.abs(x)) + 1e-12))


def rms_hedef(x, db):
    m = np.abs(x) > np.max(np.abs(x)) * 0.01
    return x * (10 ** (db / 20.0) / (np.sqrt(np.mean(x[m] ** 2)) + 1e-12))


def radyo(x, surus=3.0):
    """kamera / telsiz: dar bant, dogal bozulma, kaba orneklem"""
    y = filtre(x, 380, 3000)
    y = y / (np.max(np.abs(y)) + 1e-9)
    y = np.tanh(surus * y) / np.tanh(surus)
    y = np.repeat(y[::3], 3)[:len(x)]
    y = filtre(y, 300, 3400)
    return y + gurultu(len(y), 1500, 6000) * 0.06


IR_UZAK = yanki_tepki(2.8, 0.8, 2500, 21)
IR_UZAK_R = yanki_tepki(2.8, 0.8, 2500, 22)


def uzak(x, hi=900):
    """ortamdan, uzaktan: alcak gecis + uzun yanki (stereo)"""
    y = filtre(x, 80, hi)
    pad = np.concatenate([y, np.zeros(int(2.8 * SR))])
    sol = 0.35 * pad + yanki(pad, IR_UZAK)
    sag = 0.35 * pad + yanki(pad, IR_UZAK_R)
    return sol, sag


# ---------------- katmanlar ----------------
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
    return x * env * pencere(0, T_KES, 0.012)


def kume():
    """uyumsuz gerilim katmani: yari ton + tritonlu yaylı benzeri yigin, suzgeci acilir, titremesi hizlanir; kesilmede birden biter"""
    bas, son = 4.0, T_KES
    i0, i1 = int(bas * SR), int(son * SR) + int(0.02 * SR)
    tt = t[i0:i1]
    u = np.clip((tt - bas) / (son - bas), 0, 1)
    fc = 260.0 + 1700.0 * u ** 1.5
    y = np.zeros(len(tt))
    for f in (110.0, 116.54, 155.56, 164.81):
        for det in (-0.004, 0.0035):
            ff = f * (1 + det)
            ph = 2 * np.pi * ff * tt + rng.uniform(0, 6.28)
            for k in range(1, 18):
                g = (1.0 / k) / (1.0 + (k * ff / fc) ** 4)
                y += g * np.sin(k * ph + k * 0.37)
    y *= 0.72 + 0.28 * np.sin(2 * np.pi * np.cumsum(4.0 + 5.0 * u) / SR)
    y *= smooth((tt - bas) / 2.5) * (0.35 + 0.65 * u ** 1.4)
    out = np.zeros(N)
    out[i0:i1] = y
    return out * pencere(0, T_KES, 0.01)


def kalp():
    out = np.zeros(N)
    atimlar = []
    ta = ATIM_BAS
    while ta < T_KES - 0.25:
        atimlar.append(ta)
        ta += ATIM_ARA0 + (ATIM_ARA1 - ATIM_ARA0) * np.clip((ta - ATIM_BAS) / (T_KES - ATIM_BAS), 0, 1)

    def atim(ta, guc):
        for ofset, amp, f0 in ((0.0, 1.0, 66.0), (DUB, 0.72, 76.0)):
            n = int(0.34 * SR)
            tt = np.arange(n) / SR
            f = 34.0 + (f0 - 34.0) * np.exp(-tt / 0.045)
            s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.075)
            k = gurultu(n, None, 900) * np.exp(-tt / 0.012) * 0.5
            yerlestir(out, (s + k) * amp * guc, ta + ofset)

    for ta in atimlar:
        atim(ta, 0.30 + 0.70 * np.clip((ta - ATIM_BAS) / (T_KES - ATIM_BAS), 0, 1) ** 1.2)
    yalniz = np.zeros(N)
    out_eski = out.copy()
    out[:] = 0
    atim(T_YALNIZ, 1.0)
    yalniz = out.copy()
    return out_eski, yalniz, atimlar


def bipler():
    """hareket algilayici: mesafe kisaldikca bip araligi kisalir, perde yukselir"""
    out = np.zeros(N)
    k = np.log(TAKIP_UZAK / TAKIP_YAKIN) / (T_KES - T_TAKIP)
    zamanlar = []
    tb = T_TAKIP
    while tb < T_KES - 0.03:
        d = TAKIP_UZAK * np.exp(-k * (tb - T_TAKIP))
        zamanlar.append(tb)
        f = 1050.0 + 420.0 * (1.0 - d / TAKIP_UZAK)
        n = int(0.16 * SR)
        tt = np.arange(n) / SR
        x = np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.045) + 0.35 * np.sin(2 * np.pi * 2 * f * tt) * np.exp(-tt / 0.02)
        x *= smooth(tt / 0.002)
        e = np.zeros(n + int(0.09 * SR))
        e[:n] += x
        e[int(0.09 * SR):] += x * 0.28
        yerlestir(out, e * (0.75 + 0.25 * (1.0 - d / TAKIP_UZAK)), tb)
        tb += 0.09 + 0.81 * (d / TAKIP_UZAK) ** 1.1
    return out * pencere(0, T_KES, 0.005), zamanlar


def siren():
    f = 650.0 + 150.0 * np.sin(2 * np.pi * 0.12 * t - np.pi / 2)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph)
    x = filtre(x, 320, 1500)
    env = smooth((t - 0.6) / 2.8) * (1.0 - 0.7 * smooth((t - 7.5) / 2.0))
    x = x * env * pencere(0.5, T_KES, 0.012)
    c = x.copy()
    for gec, kaz in ((0.37, 0.5), (0.74, 0.3), (1.11, 0.18)):
        d = int(gec * SR)
        c[d:] += x[:-d] * kaz
    return c * pencere(0, T_KES, 0.012)


def statik():
    x = np.zeros(N)
    x += gurultu(N, 2500, 9000) * 0.05 * pencere(T_BASLIK - 0.2, T_KES, 0.2)
    olaylar = [(0.8, 0.12), (T_BASLIK, 0.34)] + CIZIRTI + [(11.58, 0.18)]
    for bas, sure in olaylar:
        n = int(sure * SR)
        g = gurultu(n, 500, 7000)
        kapi = np.repeat((rng.random(n // 130 + 1) > 0.42).astype(float), 130)[:n]
        zarf = np.sin(np.pi * np.arange(n) / n) ** 0.5
        buzz = np.sign(np.sin(2 * np.pi * 120 * np.arange(n) / SR)) * 0.05
        guc = 0.75 if bas >= T_KES - 0.2 else 0.55
        yerlestir(x, (g * kapi + buzz) * zarf, bas, guc)
    # guc kesilmesi: alcalan vizilti
    bas, sure = CIZIRTI[-1]
    n = int(0.34 * SR)
    tt = np.arange(n) / SR
    f = 900.0 * np.exp(-tt / 0.07) + 45.0
    yerlestir(x, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.14) * 0.22, bas)
    return x


def acil_ton():
    n = int(0.62 * SR)
    tt = np.arange(n) / SR
    x = np.sin(2 * np.pi * 853 * tt) + np.sin(2 * np.pi * 960 * tt)
    x = np.tanh(2.2 * x * 0.5) / 2.2 * 2.0
    x = filtre(x, 500, 3800) + gurultu(n, 800, 5000) * 0.1
    zarf = smooth(tt / 0.02) * (1.0 - smooth((tt - 0.46) / 0.15))
    out = np.zeros(N)
    yerlestir(out, x * zarf, T_BASLIK + 0.04, 0.11)
    return out


def kelime_ugultu():
    """kelimelerin altinda alcak elektrik uguldamasi (kesilmeden sonraki sessizlikte YOK)"""
    x = np.sin(2 * np.pi * 41.2 * t) * 0.5 + np.sin(2 * np.pi * 82.4 * t) * 0.18
    x += (np.sin(2 * np.pi * 100 * t) * 0.07 + np.sin(2 * np.pi * 300 * t) * 0.02) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * t))
    env = 0.35 + 0.65 * smooth((t - T_K1) / (T_BOOM - T_K1))
    return x * env * pencere(T_K1 + 0.02, T_BOOM, 0.02)


def darbe_katmani(t0, amp, buyuk=False):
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
    ilk, son = T_K2 + 0.15, T_BOOM
    n = int((son - ilk) * SR)
    tt = np.arange(n) / SR
    u = tt / (son - ilk)
    ham = rng.standard_normal(n)
    fc = 250.0 * (4500.0 / 250.0) ** u
    q = 0.22
    alt = band = 0.0
    c = np.empty(n)
    for i in range(n):
        f = 2.0 * np.sin(np.pi * fc[i] / SR)
        alt += f * band
        yuk = ham[i] - alt - q * band
        band += f * yuk
        c[i] = band
    c /= np.max(np.abs(c)) + 1e-9
    ton_f = 110.0 * (880.0 / 110.0) ** u
    ton = np.sin(2 * np.pi * np.cumsum(ton_f) / SR) + 0.8 * np.sin(2 * np.pi * np.cumsum(ton_f * 1.06) / SR)
    ton *= 0.6 + 0.4 * np.sin(2 * np.pi * (6.0 + 12.0 * u) * tt)
    g = (c * 0.42 + ton * 0.14) * u ** 2.0 * smooth((son - ilk - tt) / 0.012)
    out = np.zeros(N)
    yerlestir(out, g, ilk)
    return out


def tik(f, tohum, sure=0.045):
    r = np.random.default_rng(tohum)
    n = int(sure * SR)
    tt = np.arange(n) / SR
    tk = filtre(r.standard_normal(n), 1800, 9000) * np.exp(-tt / 0.0035)
    blip = np.sin(2 * np.pi * f * tt) * np.exp(-tt / 0.007)
    alt = np.sin(2 * np.pi * 190 * tt) * np.exp(-tt / 0.012) * 0.5
    x = tk * 0.55 + blip * 0.45 + alt
    return x / (np.max(np.abs(x)) + 1e-9) * 0.7


def yaz(yol, x, kanal):
    pcm = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())


if __name__ == "__main__":
    def db(x): return 20 * np.log10(x + 1e-9)

    # ---- zombi kayitlari (oyunun kendi sesleri) ----
    normal = oku("Normal")                                   # siradan zombi inlemesi (4 zombi prefabinda)
    dev = oku("michael_t_p_l-zombie-uttering-1-408078")     # boss / dev sesi
    ciglik = oku("Scream")                                   # ciglik
    vurus1, vurus2 = oku("jenerator_vurus_1"), oku("jenerator_vurus_2")

    sol = np.zeros(N); sag = np.zeros(N)

    def ekle(x, t0, sol_k=1.0, sag_k=1.0):
        a = np.zeros(N); yerlestir(a, x, t0)
        sol[:] += a * sol_k; sag[:] += a * sag_k

    def ekle_st(sl, sr, t0):
        a = np.zeros(N); b = np.zeros(N)
        yerlestir(a, sl, t0); yerlestir(b, sr, t0)
        sol[:] += a; sag[:] += b

    # kamera 1: guney girisi, telsizden inleme
    k1, a0, a1 = en_yuksek(normal, KAMERALAR[0][1] - KAMERALAR[0][0])
    ekle(tepe(zarfla(radyo(k1), 0.004, 0.006), -15), KAMERALAR[0][0])
    # kamera 2: yakindan, dev sesi + inleme
    k2, _, _ = en_yuksek(dev, KAMERALAR[1][1] - KAMERALAR[1][0])
    ekle(tepe(zarfla(radyo(k2, 3.5), 0.004, 0.006), -12.5), KAMERALAR[1][0])
    # karanlikta anlik kamera: ciglik parcasi
    k3, _, _ = en_yuksek(ciglik, KAMERALAR[2][1] - KAMERALAR[2][0] + 0.04)
    ekle(tepe(zarfla(radyo(k3, 4.0), 0.003, 0.03), -11), KAMERALAR[2][0])
    # ortamdan uzak inlemeler (iki ayri parca, sol / sag)
    u1, _, _ = en_yuksek(normal, 1.6, atla=(a0, a1))
    sl, sr = uzak(u1)
    ekle_st(tepe(sl, -27) * 1.0, tepe(sr, -27) * 0.55, 6.5)
    u2, _, _ = en_yuksek(dev, 1.4)
    sl, sr = uzak(u2, 750)
    ekle_st(tepe(sl, -28) * 0.55, tepe(sr, -28) * 1.0, 8.3)
    # bariyere uzak vuruslar: giderek yakin ve sik
    for t0, kay, seviye, hi in ((8.45, vurus1, -23, 1200), (9.85, vurus2, -20, 1600), (10.42, vurus1, -18, 2200)):
        v, _, _ = en_yuksek(kay, 0.9)
        sl, sr = uzak(zarfla(v, 0.002, 0.05), hi)
        ekle_st(tepe(sl, seviye), tepe(sr, seviye) * 0.8, t0)

    # ---- sentez katmanlari ----
    dr = rms_hedef(drone(), -29)
    km = rms_hedef(kume(), -27)
    kalp_, yalniz, atimlar = kalp()
    kalp_ = tepe(kalp_, -8.5)
    yalniz = tepe(yalniz, -6.5)
    bp, bip_zaman = bipler()
    bp = tepe(bp, -17)
    si = rms_hedef(siren(), -39)
    st = tepe(statik(), -14)
    ac = tepe(acil_ton(), -16)
    ku = rms_hedef(kelime_ugultu(), -31)
    yk = tepe(yukselis(), -11)
    dar = darbe_katmani(T_K1, 0.9) + darbe_katmani(T_K2, 1.0)
    boom = darbe_katmani(T_BOOM, 1.6, True)
    ir_kisa, ir_kisa_r = yanki_tepki(1.6, 0.45, 5000, 1), yanki_tepki(1.6, 0.45, 5000, 4)
    ir_uzun, ir_uzun_r = yanki_tepki(3.4, 0.95, 4200, 2), yanki_tepki(3.4, 0.95, 4200, 3)
    dar_sol, dar_sag = dar + 0.55 * yanki(dar, ir_kisa), dar + 0.55 * yanki(dar, ir_kisa_r)
    boom_sol, boom_sag = boom + 0.9 * yanki(boom, ir_uzun), boom + 0.9 * yanki(boom, ir_uzun_r)
    kd = 10 ** (-5.0 / 20) / (np.max(np.abs(np.concatenate([dar_sol, dar_sag]))) + 1e-12)
    kb = 10 ** (-1.8 / 20) / (np.max(np.abs(np.concatenate([boom_sol, boom_sag]))) + 1e-12)
    dar_sol *= kd; dar_sag *= kd; boom_sol *= kb; boom_sag *= kb
    sir_y = si + 0.4 * yanki(si, ir_kisa)

    sol += dr + km + kalp_ + yalniz + bp + sir_y + st + ac + ku + yk + dar_sol + boom_sol
    sag += (np.roll(dr, 28) + np.roll(km, 61) + np.roll(kalp_, 5) + np.roll(yalniz, 3) + np.roll(bp, 17) + np.roll(sir_y, 90)
            + np.roll(st, 410) + np.roll(ac, 7) + np.roll(ku, 19) + np.roll(yk, 31) + dar_sag + boom_sag)
    mix = np.stack([sol, sag], axis=1)
    guc = 1.0
    mix = np.tanh(mix * guc) / np.tanh(guc) * 0.92
    mix *= (1.0 - smooth((t - 18.7) / 0.8))[:, None]
    mix *= smooth(t / 0.5)[:, None]

    yaz(os.path.join(CIKTI, "acilis_ses.wav"), mix, 2)
    for i, f in enumerate((2300.0, 2700.0, 2050.0)):
        yaz(os.path.join(CIKTI, f"tik_{i}.wav"), tik(f, 40 + i), 1)

    print(f"acilis_ses: {T_TOPLAM:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(T_TOPLAM))))
    print("kalp: " + ", ".join(f"{a:.2f}" for a in atimlar) + f" + karanlikta {T_YALNIZ}")
    print(f"bip ({len(bip_zaman)}): " + ", ".join(f"{b:.2f}" for b in bip_zaman))

