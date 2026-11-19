"""acilis girisi sesi, 4. surum (FENER kavrami). zaman cizelgesi Script/AcilisGirisi.cs ile AYNI olmali.
Katmanlar: korkmus nefes (gozleri gorunce tutulur, her kirpista soluk), damlayan su, fener tiki (oyunun fener_ac / fener_kapa klipleri),
elektrik viziltisi (acilis, kirpis donusleri, sonme, son), alcak drone, yukselen uyumsuz kume, kirpislarda kalp vurusu, uzaktan ters inlemeler,
yakindan hirlama, karanlikta islak ayak sesleri + ensede nefes, ani yuz icin korku vurusu + ciglik, kulak cinlamasi, son duvarda tas kazima.
kullanim: python ses_uret4.py <kaynak klasoru (wav: Normal, Scream, Steps, dev, fener_ac, fener_kapa)> <cikti klasoru>
"""
import os, sys, wave
import numpy as np

SR = 44100
KAYNAK = sys.argv[1]
CIKTI = sys.argv[2]
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1704)

# ---- zaman cizelgesi (AcilisGirisi.cs) ----
T_AC, T_GOZ, T_SONUM, T_KES = 1.1, 6.4, 9.95, 10.6
KIRP = [(7.3, 0.12), (8.35, 0.2), (9.4, 0.3)]
T_FISILTI, T_YUZ, T_YALNIZ, T_SON, T_SON_OL, T_MENU = 11.5, 12.6, 13.3, 14.2, 16.0, 16.3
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


IR_ODA = yanki_tepki(1.4, 0.32, 5200, 31)
IR_ODA_R = yanki_tepki(1.4, 0.32, 5200, 32)
IR_KORIDOR = yanki_tepki(3.2, 0.9, 2600, 21)
IR_KORIDOR_R = yanki_tepki(3.2, 0.9, 2600, 22)


def uzak(x, hi=900):
    """koridorun dibinden: alcak gecis + uzun yanki (stereo)"""
    y = filtre(x, 80, hi)
    pad = np.concatenate([y, np.zeros(int(3.2 * SR))])
    return 0.3 * pad + yanki(pad, IR_KORIDOR), 0.3 * pad + yanki(pad, IR_KORIDOR_R)


def yaz(yol, x, kanal):
    pcm = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ---------------- katmanlar ----------------
def soluk(sure, lo, hi, guc, titrek=0.0, giris=1.6):
    n = int(sure * SR); tt = np.arange(n) / SR
    g = gurultu(n, lo, hi)
    g = g + 0.6 * filtre(g, 550, 1300)
    zarf = np.sin(np.pi * tt / sure) ** giris
    if titrek > 0: zarf *= (1 - titrek) + titrek * np.sign(np.sin(2 * np.pi * 11 * tt))
    return g * zarf * guc


def nefes():
    """korkmus nefes: gozleri gorunce tutulur, her kirpista ani soluk, sonra panik; kesilince karanlikta titrek tutulan nefes"""
    out = np.zeros(N)
    ta = 0.4
    while ta < T_GOZ - 0.3:
        u = float(np.clip((ta - 0.4) / (T_GOZ - 0.4), 0, 1))
        p = 2.4 - 0.9 * u
        yerlestir(out, soluk(0.42 * p, 350, 2600, 0.7 * (0.5 + 0.5 * u)), ta)              # al
        yerlestir(out, soluk(0.36 * p, 220, 1700, 0.9 * (0.5 + 0.5 * u), 0.0, 0.8), ta + 0.47 * p)   # ver
        ta += p
    # gozler: nefes tutulur (T_GOZ..ilk kirpis) - hicbir sey
    # kirpis donusleri: ani soluk, sonra kesik kesik panik nefesi
    for k, (tk, sure) in enumerate(KIRP):
        tb = tk + sure
        yerlestir(out, soluk(0.16 + 0.03 * k, 500, 4200, 1.0 + 0.2 * k, 0.0, 0.5), tb + 0.02)
        sonraki = KIRP[k + 1][0] if k + 1 < len(KIRP) else T_KES
        ta = tb + 0.3
        while ta < sonraki - 0.2:
            yerlestir(out, soluk(0.22, 300, 2600, 0.8, 0.35), ta)
            yerlestir(out, soluk(0.2, 200, 1800, 0.9, 0.4, 0.8), ta + 0.26)
            ta += 0.55 - 0.08 * k
    out *= pencere(0, T_KES, 0.01)
    # karanlik: titrek, bastirilmis tutulan nefes; yuzden once ani soluk (gasp)
    for ta in (10.95, 11.7, 12.2):
        yerlestir(out, soluk(0.5, 250, 1800, 0.45, 0.5, 1.3), ta)
    yerlestir(out, soluk(0.17, 500, 4200, 1.1, 0.0, 0.5), T_YUZ - 0.15)
    # son: derin, yorgun nefes
    yerlestir(out, soluk(0.9, 200, 1600, 0.5, 0.2, 1.4), T_SON + 0.5)
    yerlestir(out, soluk(1.1, 150, 1200, 0.55, 0.15, 1.0), T_SON + 1.5)
    return out


def damla():
    out = np.zeros(N)
    for t0, f0 in ((0.55, 1900.0), (2.9, 1500.0), (5.2, 2200.0), (8.05, 1700.0), (11.05, 1400.0), (13.65, 1600.0), (15.1, 1300.0)):
        n = int(0.5 * SR); tt = np.arange(n) / SR
        f = f0 * np.exp(-tt / 0.03) * 0.5 + f0 * 0.5
        x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.06) + 0.3 * gurultu(n, 2000, 7000) * np.exp(-tt / 0.01)
        yerlestir(out, x, t0)
    sol = out + 0.8 * yanki(out, IR_ODA)
    sag = np.roll(out, 9) + 0.8 * yanki(out, IR_ODA_R)
    return sol, sag


def klik(kayit, t0, guc=1.0):
    out = np.zeros(N)
    yerlestir(out, kayit * guc, t0)
    return out


def vizilti():
    """elektrik viziltisi: acilis, kirpis donusleri, sonmede alcalan, sonda dengesiz; 50 Hz testere + ince gurultu"""
    taban = np.sign(np.sin(2 * np.pi * 50 * t)) * 0.25 + np.sin(2 * np.pi * 100 * t) * 0.35 + np.sin(2 * np.pi * 150 * t) * 0.2
    ince = gurultu(N, 2500, 8000) * 0.5
    env = np.zeros(N)
    # acilis kirpismasi
    env += pencere(T_AC, T_AC + 0.32, 0.01) * (0.5 + 0.5 * (rng.random(N) > 0.5))
    for tk, sure in KIRP:
        env += pencere(tk + sure, tk + sure + 0.1, 0.004) * 0.9
    # sonme: titreyip alcalan
    u = np.clip((t - T_SONUM) / (T_KES - T_SONUM), 0, 1)
    env += pencere(T_SONUM, T_KES, 0.006) * (0.4 + 0.5 * u) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * (14 + 30 * u ** 2) * t)))
    # son: zayif, dengesiz, sonunda olur
    env += pencere(T_SON, T_SON_OL, 0.008) * 0.45 * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 9 * t) + 0.4 * np.sin(2 * np.pi * 23 * t)))
    x = (taban + ince) * env
    # sonme sonunda perdesi duser (kondansator bosalir)
    n = int(0.3 * SR); tt = np.arange(n) / SR
    f = 700.0 * np.exp(-tt / 0.08) + 40.0
    dus = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.12) * 0.5
    yerlestir(x, dus, T_KES - 0.02)
    yerlestir(x, dus * 0.7, T_SON_OL - 0.02)
    return x


def drone():
    x = np.zeros(N)
    for i, f in enumerate([36.71, 55.0, 73.42]):
        for det in (-0.35, 0.35):
            ph = 2 * np.pi * (f + det) * t
            x += (np.sin(ph) * 0.5 + 0.22 * np.sin(2 * ph + 0.7)) / (i + 1)
    x *= 0.8 + 0.2 * np.sin(2 * np.pi * 0.09 * t)
    x = filtre(x, 25, 420)
    env = smooth(t / 3.0) * (0.55 + 0.45 * smooth((t - 4) / 6.0)) * pencere(0, T_KES, 0.015)
    env += 0.5 * pencere(T_SON, T_SON_OL + 0.4, 0.3)
    return x * env


def kume():
    """uyumsuz gerilim: gozler gorununce baslar, kesilmeye kadar sertlesir; sonda yok"""
    bas, son = T_GOZ - 0.4, T_KES
    i0, i1 = int(bas * SR), int(son * SR) + int(0.02 * SR)
    tt = t[i0:i1]
    u = np.clip((tt - bas) / (son - bas), 0, 1)
    fc = 240.0 + 1900.0 * u ** 1.6
    y = np.zeros(len(tt))
    for f in (110.0, 116.54, 155.56, 164.81):
        for det in (-0.004, 0.0035):
            ff = f * (1 + det)
            ph = 2 * np.pi * ff * tt + rng.uniform(0, 6.28)
            for k in range(1, 18):
                g = (1.0 / k) / (1.0 + (k * ff / fc) ** 4)
                y += g * np.sin(k * ph + k * 0.37)
    y *= 0.72 + 0.28 * np.sin(2 * np.pi * np.cumsum(3.0 + 6.0 * u) / SR)
    y *= smooth((tt - bas) / 1.6) * (0.3 + 0.7 * u ** 1.5)
    out = np.zeros(N)
    out[i0:i1] = y
    return out * pencere(0, T_KES, 0.01)


def atim(out, ta, guc):
    for ofset, amp, f0 in ((0.0, 1.0, 66.0), (0.24, 0.72, 76.0)):
        n = int(0.34 * SR)
        tt = np.arange(n) / SR
        f = 34.0 + (f0 - 34.0) * np.exp(-tt / 0.045)
        s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.075)
        k = gurultu(n, None, 900) * np.exp(-tt / 0.012) * 0.5
        yerlestir(out, (s + k) * amp * guc, ta + ofset)


def kalp():
    """gozlerden itibaren yavas, kirpislarda sert vurus; karanlikta tek atim"""
    out = np.zeros(N)
    ta = T_GOZ + 0.2
    while ta < T_KES - 0.3:
        u = (ta - T_GOZ) / (T_KES - T_GOZ)
        atim(out, ta, 0.35 + 0.35 * u)
        ta += 1.1 - 0.5 * u
    for k, (tk, sure) in enumerate(KIRP):
        atim(out, tk + sure + 0.01, 1.0 + 0.15 * k)
    yalniz = np.zeros(N)
    atim(yalniz, T_YALNIZ, 1.0)
    return out, yalniz


def ters(kayit, sure, atla=None):
    p, a0, a1 = en_yuksek(kayit, sure, atla)
    return zarfla(p[::-1], 0.3, 0.05), (a0, a1)


def adimlar(steps):
    """karanlikta islak, surunen ayak sesleri: oyunun adim kaydindan parcalar, alcak gecis + islak sapirti"""
    out_l = np.zeros(N); out_r = np.zeros(N)
    p, _, _ = en_yuksek(steps, 0.35)
    for k, t0 in enumerate((11.2, 11.85, 12.3)):
        n = len(p); tt = np.arange(n) / SR
        x = filtre(p, 60, 1400) * 1.0
        islak = gurultu(n, 300, 5000) * np.exp(-tt / 0.05) * 0.5 + gurultu(n, 100, 900) * (np.sin(np.pi * tt / (n / SR)) ** 2) * 0.3
        x = zarfla(x + islak, 0.004, 0.08)
        g = 0.55 + 0.25 * k
        yerlestir(out_l, x * g * (0.9 if k % 2 == 0 else 0.6), t0)
        yerlestir(out_r, x * g * (0.6 if k % 2 == 0 else 0.9), t0 + 0.004)
    return out_l + 0.5 * yanki(out_l, IR_ODA), out_r + 0.5 * yanki(out_r, IR_ODA_R)


def ense_nefesi():
    """hemen arkadan, kulaga: yavas, islak, alcak nefes (sag kanal agirlikli)"""
    n = int(0.55 * SR); tt = np.arange(n) / SR
    g = gurultu(n, 120, 1500) * (np.sin(np.pi * tt / 0.55) ** 1.4)
    g += 0.5 * filtre(g, 200, 500)
    g *= 0.8 + 0.2 * np.sign(np.sin(2 * np.pi * 7 * tt))
    out_l = np.zeros(N); out_r = np.zeros(N)
    yerlestir(out_l, g * 0.35, 12.12); yerlestir(out_r, g, 12.12)
    return out_l, out_r


def korku_vurusu(ciglik):
    """ani yuz: keskin uyumsuz yigin + gurultu patlamasi + sub + ciglik"""
    n = int(1.4 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for f in (110.0, 116.5, 123.5, 155.6, 164.8, 233.1, 246.9):
        for det in (-0.006, 0.0, 0.007):
            ph = 2 * np.pi * f * (1 + det) * tt + rng.uniform(0, 6.28)
            for k in range(1, 14):
                y += (1.0 / k) * np.sin(k * ph) * (1.0 / (1.0 + (k * f / 2600) ** 3))
    y *= np.exp(-tt / 0.55) * smooth(tt / 0.004)
    gp = gurultu(n, 300, 8000) * np.exp(-tt / 0.06)
    sub = np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.1) + 26) / SR) * np.exp(-tt / 0.5)
    x = y / (np.max(np.abs(y)) + 1e-9) + 0.6 * gp + 0.9 * sub
    out = np.zeros(N)
    yerlestir(out, x, T_YUZ)
    c, _, _ = en_yuksek(ciglik, 0.6)
    yerlestir(out, zarfla(filtre(c, 200, 7000), 0.002, 0.15) / (np.max(np.abs(c)) + 1e-9) * 1.1, T_YUZ + 0.01)
    return out


def cinlama():
    f = 7600.0 + 40.0 * np.sin(2 * np.pi * 0.3 * t)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR)
    env = smooth((t - T_YUZ - 0.1) / 0.05) * (1.0 - smooth((t - (T_YUZ + 0.5)) / (T_SON - T_YUZ - 0.5)))
    return x * env * (t >= T_YUZ)


def kazima():
    """son duvarda huzme kazinmis yazilarin ustunden gecerken ince tas kazima / surtme sesi"""
    out = np.zeros(N)
    for t0, sure in ((T_SON + 0.3, 0.5), (T_SON + 0.95, 0.4), (T_SON + 1.5, 0.3)):
        n = int(sure * SR); tt = np.arange(n) / SR
        g = gurultu(n, 1500, 9000) * (np.sin(np.pi * tt / sure) ** 1.3) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * (60 + 40 * tt / sure) * tt)))
        yerlestir(out, g, t0)
    return out


def kapi_gicirti():
    """kapi boslugu gorunurken uzaktan uzun bir menteşe gicirtisi"""
    n = int(1.6 * SR); tt = np.arange(n) / SR
    f = 1150.0 + 90.0 * np.sin(2 * np.pi * 1.7 * tt) + 40.0 * np.sin(2 * np.pi * 7.3 * tt)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.5 + 0.3 * np.sin(2 * np.pi * np.cumsum(f * 1.5) / SR)
    x *= np.sin(np.pi * tt / 1.6) ** 0.7 * (0.75 + 0.25 * np.sign(np.sin(2 * np.pi * 13 * tt)))
    out = np.zeros(N)
    yerlestir(out, x, 6.55)
    a, b = uzak(out, 2600)
    return a[:N], b[:N]


if __name__ == "__main__":
    def db(x): return 20 * np.log10(x + 1e-9)

    normal = oku("Normal")
    dev = oku("michael_t_p_l-zombie-uttering-1-408078")
    ciglik = oku("Scream")
    steps = oku("Steps")
    fener_ac, fener_kapa = oku("fener_ac"), oku("fener_kapa")
    sol = np.zeros(N); sag = np.zeros(N)

    def ekle(x, k1=1.0, k2=1.0, kay=0):
        sol[:] += x * k1; sag[:] += np.roll(x, kay) * k2

    def ekle_st(a, b, k=1.0):
        sol[:] += a * k; sag[:] += b * k

    # uzaktan ters inlemeler (koridorun dibi)
    p1, aralik = ters(normal, 2.0)
    a, b = uzak(p1, 900); aa = np.zeros(N); bb = np.zeros(N); yerlestir(aa, tepe(a, -24), 2.5); yerlestir(bb, tepe(b, -24) * 0.6, 2.5); ekle_st(aa, bb)
    p2, _ = ters(dev, 1.2)
    a, b = uzak(p2, 800); aa = np.zeros(N); bb = np.zeros(N); yerlestir(aa, tepe(a, -23) * 0.6, 5.3); yerlestir(bb, tepe(b, -23), 5.3); ekle_st(aa, bb)
    # gozler gorunurken uzaktan inleme (ileri), hemen yakinda degil
    p3, _, _ = en_yuksek(normal, 1.3, atla=aralik)
    a, b = uzak(zarfla(p3, 0.05, 0.1), 1100); aa = np.zeros(N); bb = np.zeros(N); yerlestir(aa, tepe(a, -21), T_GOZ + 0.3); yerlestir(bb, tepe(b, -21) * 0.8, T_GOZ + 0.3); ekle_st(aa, bb)
    # yakin figurden sonra yakindan hirlama (ters degil, oda yankisi)
    p4, _, _ = en_yuksek(dev, 0.9)
    h = zarfla(filtre(p4, 120, 4500), 0.01, 0.08); h = tepe(h, -13)
    hl = np.zeros(N); hr = np.zeros(N); yerlestir(hl, h + 0.4 * yanki(h, IR_ODA[:len(h)] if len(IR_ODA) > len(h) else IR_ODA), KIRP[2][0] + KIRP[2][1] + 0.25); yerlestir(hr, h * 0.85, KIRP[2][0] + KIRP[2][1] + 0.253); ekle_st(hl, hr)
    gl, gr = kapi_gicirti(); ekle_st(tepe(gl, -27), tepe(gr, -27))

    # fener tiklari (oyunun klipleri)
    ekle(klik(fener_ac, T_AC, 1.0), 1.0, 0.9, 3)
    for t0 in (10.78, 10.98, 11.16):
        ekle(klik(fener_ac, t0, 0.8), 1.0, 0.9, 3); ekle(klik(fener_kapa, t0 + 0.07, 0.7), 1.0, 0.9, 3)
    ekle(klik(fener_ac, T_SON, 1.0), 1.0, 0.9, 3)

    nf = tepe(nefes(), -17)
    dl, drr = damla(); dl = tepe(dl, -24); drr = tepe(drr, -24)
    vz = tepe(vizilti(), -21)
    dr = rms_hedef(drone(), -29)
    km = rms_hedef(kume(), -26)
    kp, yalniz = kalp(); kp = tepe(kp, -8.5); yalniz = tepe(yalniz, -6.5)
    al, ar = adimlar(steps); al = tepe(al, -12); ar = tepe(ar, -12)
    el, er = ense_nefesi(); el = tepe(el, -18); er = tepe(er, -14)
    kv = tepe(korku_vurusu(ciglik), -3.0)
    cn = rms_hedef(cinlama(), -46)
    kz = tepe(kazima(), -30)

    # kesilmeden onceki ortam (drone, kume, nefes, kalp ritmi) kesilince BIRDEN biter
    once = (1.0 - smooth((t - T_KES) / 0.015))
    ekle(dr * once, 1.0, 1.0, 28); ekle(km * once, 1.0, 1.0, 61); ekle(kp * once, 1.0, 1.0, 5)
    ekle(nf, 1.0, 1.0, 11); ekle_st(dl, drr); ekle(vz, 1.0, 0.95, 7)
    ekle_st(al, ar); ekle_st(el, er)
    ir_k, ir_kr = yanki_tepki(1.6, 0.45, 5000, 1), yanki_tepki(1.6, 0.45, 5000, 4)
    kvl, kvr = kv + 0.5 * yanki(kv, ir_k), kv + 0.5 * yanki(kv, ir_kr)
    kk = 10 ** (-2.5 / 20) / (np.max(np.abs(np.concatenate([kvl, kvr]))) + 1e-12)
    ekle_st(kvl * kk, kvr * kk)
    ekle(yalniz, 1.0, 1.0, 3); ekle(cn, 1.0, 1.0, 3); ekle(kz, 0.9, 1.0, 5)
    # drone sonda tekrar (once penceresi disinda)
    ekle(dr * (1.0 - once), 1.0, 1.0, 28)

    mix = np.stack([sol, sag], axis=1)
    mix = np.tanh(mix) / np.tanh(1.0) * 0.92
    mix *= (1.0 - smooth((t - 18.7) / 0.8))[:, None]
    mix *= smooth(t / 0.3)[:, None]
    yaz(os.path.join(CIKTI, "acilis_ses.wav"), mix, 2)
    print(f"acilis_ses (fener): {T_TOPLAM:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(T_TOPLAM))))
    i0, i1 = int(T_KES * SR) + 2000, int(T_YUZ * SR) - 9000
    print(f"karanlik (kesilme -> yuz) rms {db(np.sqrt(np.mean(mix[i0:i1] ** 2))):.1f} dBFS; yuz ani tepe {db(np.max(np.abs(mix[int(T_YUZ*SR):int((T_YUZ+0.3)*SR)]))):.1f} dBFS")
