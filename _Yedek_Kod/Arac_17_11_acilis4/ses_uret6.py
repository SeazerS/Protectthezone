"""acilis girisi sesi, 6. surum "UYANIS". zaman cizelgesi UyanisSinematik.cs ile AYNI olmali.
Katmanlar: kulak cinlamasi + bogulmus (alcak gecis) uyanis, yavas kalp, inleyerek uyanma ve sig nefes, uzaktan hava saldirisi sireni (alarm isigiyla ayni periyot),
cesetten beslenen zombinin islak sesleri, uzak inlemeler, kalkarken kumas / cakil, tekmelenen teneke, zombinin donusu (hirilti), CIGLIK (oyunun kaydi, yakin, yankili),
surunun cevabi, kosu adimlari, carpma + isirik, bizim kesik haykirisimiz, kapaklar kapaninca islak yirtilma, kalp yavaslayip durur, cinlama.
kullanim: python ses_uret6.py <kaynak klasoru (wav: Normal, Scream, Steps, dev)> <cikti klasoru>
"""
import os, sys, wave
import numpy as np

SR = 44100
KAYNAK = sys.argv[1]
CIKTI = sys.argv[2]
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1706)

# ---- zaman cizelgesi (UyanisSinematik.cs) ----
T_GOZ1, T_KAPAN1, T_GOZ2, T_KALK1, T_KALK2 = 1.3, 2.0, 2.8, 7.6, 8.8
T_TENEKE, T_DONUS, T_CIGLIK, T_KOS, T_TEMAS, T_KAPAN, T_SON = 9.7, 9.9, 10.2, 11.0, 12.0, 12.05, 15.0
ALARM_PERIYOT, ALARM_ILK = 2.4, 3.1
T_TOPLAM = T_SON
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


IR_SOKAK = yanki_tepki(1.8, 0.45, 5200, 31)
IR_SOKAK_R = yanki_tepki(1.8, 0.45, 5200, 32)
IR_UZAK = yanki_tepki(3.4, 1.0, 2400, 21)
IR_UZAK_R = yanki_tepki(3.4, 1.0, 2400, 22)


def uzak(x, hi=900):
    y = filtre(x, 80, hi)
    pad = np.concatenate([y, np.zeros(int(3.4 * SR))])
    return 0.3 * pad + yanki(pad, IR_UZAK), 0.3 * pad + yanki(pad, IR_UZAK_R)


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


def inilti(t0, sure, f0, f1, guc):
    """bizim: yarali inilti (sesli, perdeli), nefesli"""
    n = int(sure * SR); tt = np.arange(n) / SR
    f = f0 + (f1 - f0) * tt / sure + 3.0 * np.sin(2 * np.pi * 5.5 * tt)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = sum(np.sin(k * ph) / k for k in range(1, 9)) * 0.3
    x = filtre(x, 90, 1800) + gurultu(n, 200, 2500) * 0.35
    x *= np.sin(np.pi * tt / sure) ** 1.3 * guc
    out = np.zeros(N); yerlestir(out, x, t0); return out


def nefes():
    out = np.zeros(N)
    out += inilti(T_GOZ1 - 0.1, 0.9, 140, 110, 0.6)
    out += inilti(T_GOZ2, 0.7, 150, 120, 0.5)
    ta = T_GOZ2 + 0.8
    while ta < T_KALK1 - 0.3:
        u = (ta - T_GOZ2) / (T_KALK1 - T_GOZ2)
        yerlestir(out, soluk(0.5, 300, 2400, 0.45 + 0.25 * u, 0.15), ta)
        yerlestir(out, soluk(0.45, 200, 1600, 0.55 + 0.25 * u, 0.2, 0.8), ta + 0.55)
        ta += 1.4 - 0.4 * u
    # kalkarken homurtu + zorlanma
    out += inilti(T_KALK1, 0.8, 120, 95, 0.9)
    out += inilti(T_KALK2, 0.6, 130, 100, 0.8)
    for ta in (T_KALK1 + 0.9, T_KALK2 + 0.7, 9.4):
        yerlestir(out, soluk(0.35, 300, 2600, 0.8, 0.0, 1.0), ta)
    # fark edildik: nefes tutulur, sonra panik
    yerlestir(out, soluk(0.14, 600, 4500, 1.2, 0.0, 0.5), T_DONUS + 0.05)
    for ta in (10.6, 10.95, 11.3, 11.6):
        yerlestir(out, soluk(0.2, 300, 2800, 0.9, 0.3, 0.8), ta)
    # carpma: kesik haykiris, sonra bogulma
    out += inilti(T_TEMAS - 0.05, 0.35, 320, 260, 1.4)
    out += inilti(T_TEMAS + 0.4, 0.6, 110, 70, 0.5)
    return out


def cinlama():
    f = 7600.0 + 40.0 * np.sin(2 * np.pi * 0.3 * t)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR)
    env = (1.0 - smooth((t - 1.0) / 5.0)) * 0.9 + 0.1
    env2 = smooth((t - T_KAPAN) / 0.3) * (1.0 - smooth((t - (T_SON - 1.2)) / 0.8))
    return x * np.maximum(env * (t < 6.5), env2 * 0.8)


def kalp():
    out = np.zeros(N)
    def atim(ta, guc):
        for ofset, amp, f0 in ((0.0, 1.0, 66.0), (0.24, 0.72, 76.0)):
            n = int(0.34 * SR); tt = np.arange(n) / SR
            f = 34.0 + (f0 - 34.0) * np.exp(-tt / 0.045)
            s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt / 0.075)
            k = gurultu(n, None, 900) * np.exp(-tt / 0.012) * 0.5
            yerlestir(out, (s + k) * amp * guc, ta + ofset)
    ta = 0.3
    while ta < T_TEMAS:
        u = float(np.clip((ta - T_KALK1) / (T_TEMAS - T_KALK1), 0, 1))
        atim(ta, 0.55 + 0.45 * u)
        ta += 1.05 - 0.55 * u
    atim(T_TEMAS + 0.02, 1.3)
    # kapandiktan sonra yavaslayip durur
    for ta, g in ((12.9, 1.0), (13.8, 0.75), (14.55, 0.45)):
        atim(ta, g)
    return out


def siren():
    """uzaktan hava saldirisi sireni: alarm isigiyla ayni periyotta inip cikar, yankili"""
    faz = 2 * np.pi * (t - ALARM_ILK) / ALARM_PERIYOT
    f = 520.0 + 170.0 * np.sin(faz - np.pi / 2)
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) + 0.4 * np.sin(2 * ph) + 0.15 * np.sin(3 * ph)
    x = filtre(x, 300, 1800) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.37 * t))
    env = smooth((t - 0.8) / 2.0)
    a, b = uzak(x * env, 1600)
    return a[:N], b[:N]


def beslenme():
    """cesetten beslenen zombi: islak cigneme / yirtma (gurultu patlamalari + cizirti), hirilti; kalkana kadar"""
    out = np.zeros(N)
    ta = 2.4
    while ta < T_TENEKE - 0.2:
        n = int(rng.uniform(0.12, 0.3) * SR); tt = np.arange(n) / SR
        g = gurultu(n, 200, 2600) * (np.sin(np.pi * tt / (n / SR)) ** 1.2)
        g *= 0.7 + 0.3 * np.sign(np.sin(2 * np.pi * rng.uniform(18, 40) * tt))
        yir = gurultu(n, 900, 6000) * np.exp(-tt / 0.03) * 0.6
        yerlestir(out, (g + yir) * rng.uniform(0.6, 1.0), ta)
        ta += rng.uniform(0.35, 0.8)
    return out


def hirilti(dev, t0, guc_db, sure=0.7):
    h, _, _ = en_yuksek(dev, sure)
    h = zarfla(filtre(h, 120, 4500), 0.01, 0.08)
    out = np.zeros(N); yerlestir(out, tepe(h, guc_db), t0); return out


def kumas(t0, sure, guc):
    n = int(sure * SR); tt = np.arange(n) / SR
    g = gurultu(n, 400, 6000) * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * rng.uniform(6, 11) * tt))) * np.sin(np.pi * tt / sure) ** 0.7
    cakil = gurultu(n, 800, 7000) * (rng.random(n) > 0.995) * 3.0
    out = np.zeros(N); yerlestir(out, (g + cakil) * guc, t0); return out


def teneke():
    """tekmelenen teneke: metalik tinlama + yerde yuvarlanma takirtisi"""
    out = np.zeros(N)
    n = int(0.5 * SR); tt = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * tt) * a for f, a in ((1180.0, 1.0), (1830.0, 0.7), (2640.0, 0.5), (3900.0, 0.35))) * np.exp(-tt / 0.08)
    x += gurultu(n, 1500, 8000) * np.exp(-tt / 0.01) * 0.8
    yerlestir(out, x, T_TENEKE)
    for k, (dt_, g) in enumerate(((0.22, 0.6), (0.4, 0.45), (0.55, 0.35), (0.68, 0.25), (0.78, 0.18))):
        yerlestir(out, x[:int(0.25 * SR)] * g, T_TENEKE + dt_)
    return out + 0.6 * yanki(out, IR_SOKAK)


def kosu(steps):
    """kosarak gelen zombi: hizli adimlar, yaklastikca yuksek"""
    out_l = np.zeros(N); out_r = np.zeros(N)
    p, _, _ = en_yuksek(steps, 0.25)
    p = filtre(p, 80, 3500)
    ta = T_KOS; k = 0
    while ta < T_TEMAS:
        u = (ta - T_KOS) / (T_TEMAS - T_KOS)
        x = zarfla(p, 0.003, 0.05) * (0.45 + 0.75 * u)
        yerlestir(out_l, x * (0.9 if k % 2 == 0 else 0.7), ta); yerlestir(out_r, x * (0.7 if k % 2 == 0 else 0.9), ta + 0.003)
        ta += 0.21; k += 1
    return out_l, out_r


def carpma():
    """temas: govdeye carpma + isirik; kapaklar kapaninca islak yirtilma"""
    out = np.zeros(N)
    n = int(0.6 * SR); tt = np.arange(n) / SR
    tok = np.sin(2 * np.pi * np.cumsum(75.0 * np.exp(-tt / 0.05) + 42.0) / SR) * np.exp(-tt / 0.12)
    govde = gurultu(n, 80, 1500) * np.exp(-tt / 0.07) * 0.9
    yerlestir(out, tok + govde, T_TEMAS)
    m = int(0.25 * SR); tm = np.arange(m) / SR
    isirik = gurultu(m, 300, 4000) * np.exp(-tm / 0.04) + gurultu(m, 2000, 9000) * np.exp(-tm / 0.015) * 0.8
    yerlestir(out, isirik * 0.9, T_TEMAS + 0.12)
    ta = T_KAPAN + 0.25
    while ta < 13.6:
        q = int(rng.uniform(0.15, 0.35) * SR); tq = np.arange(q) / SR
        g = gurultu(q, 150, 2500) * np.sin(np.pi * tq / (q / SR)) ** 1.1 * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * rng.uniform(15, 35) * tq)))
        yerlestir(out, g * rng.uniform(0.5, 0.9) * (1.0 - (ta - T_KAPAN) / 2.0), ta)
        ta += rng.uniform(0.25, 0.5)
    return out


def korku_vurusu():
    n = int(1.2 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for f in (110.0, 116.5, 123.5, 155.6, 164.8, 233.1):
        for det in (-0.006, 0.0, 0.007):
            ph = 2 * np.pi * f * (1 + det) * tt + rng.uniform(0, 6.28)
            for k in range(1, 12):
                y += (1.0 / k) * np.sin(k * ph) * (1.0 / (1.0 + (k * f / 2600) ** 3))
    y *= np.exp(-tt / 0.5) * smooth(tt / 0.004)
    sub = np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.1) + 26) / SR) * np.exp(-tt / 0.5)
    x = y / (np.max(np.abs(y)) + 1e-9) + 0.9 * sub
    out = np.zeros(N); yerlestir(out, x, T_TEMAS); return out


def bogulmus(x, w):
    """uyanis: once bogulmus (alcak gecis), w 0..1 ile acilir"""
    lp = filtre(x, None, 900)
    return lp * (1 - w) + x * w


if __name__ == "__main__":
    def db(x): return 20 * np.log10(x + 1e-9)

    normal = oku("Normal"); dev = oku("michael_t_p_l-zombie-uttering-1-408078"); ciglik = oku("Scream"); steps = oku("Steps")
    sol = np.zeros(N); sag = np.zeros(N)
    def ekle(x, k1=1.0, k2=1.0, kay=0): sol[:] += x * k1; sag[:] += np.roll(x, kay) * k2
    def ekle_st(a, b, k=1.0): sol[:] += a * k; sag[:] += b * k

    w = smooth((t - T_GOZ2) / 3.0)   # bogulmusluk acilir
    # ortam: siren (uzak), uzak inlemeler, beslenme
    sl, sr_ = siren(); sl = rms_hedef(sl, -34); sr_ = rms_hedef(sr_, -34)
    ekle_st(bogulmus(sl, w), bogulmus(sr_, w))
    p1, a0, a1 = en_yuksek(normal, 2.0); aralik = (a0, a1)
    for t0, dbv, k1, k2 in ((4.6, -26, 1.0, 0.6), (7.0, -24, 0.6, 1.0), (8.9, -23, 0.9, 0.9)):
        a, b = uzak(zarfla(p1, 0.1, 0.2), 1100); aa = np.zeros(N); bb = np.zeros(N); yerlestir(aa, tepe(a, dbv) * k1, t0); yerlestir(bb, tepe(b, dbv) * k2, t0); ekle_st(bogulmus(aa, w), bogulmus(bb, w))
    bs = tepe(beslenme(), -20); bs = bs + 0.35 * yanki(bs, IR_SOKAK)
    ekle(bogulmus(bs, w), 0.75, 1.0, 9)
    # zombinin ara hiriltilari (beslenirken)
    for t0 in (3.9, 6.2, 8.3): ekle(bogulmus(hirilti(dev, t0, -22, 0.6), w), 0.8, 1.0, 5)

    nf = tepe(nefes(), -14); ekle(nf, 1.0, 1.0, 11)
    cn = rms_hedef(cinlama(), -40); ekle(cn, 1.0, 1.0, 3)
    kp = tepe(kalp(), -8.5); ekle(kp, 1.0, 1.0, 5)
    km = tepe(kumas(T_KALK1, 1.0, 1.0) + kumas(T_KALK2, 0.8, 0.9) + kumas(T_TEMAS + 0.05, 0.4, 1.0), -22); ekle(km, 1.0, 0.9, 7)
    tn = tepe(teneke(), -16); ekle(tn, 1.0, 0.85, 4)
    # fark etti: hirilti, CIGLIK
    ekle(hirilti(dev, T_DONUS + 0.05, -12, 0.8), 1.0, 0.9, 6)
    c, _, _ = en_yuksek(ciglik, 1.6)
    c = zarfla(filtre(c, 150, 8000), 0.005, 0.2) / (np.max(np.abs(c)) + 1e-9)
    cg = np.zeros(N); yerlestir(cg, c, T_CIGLIK)
    cgl = cg + 0.45 * yanki(cg, IR_SOKAK); cgr = cg + 0.45 * yanki(cg, IR_SOKAK_R)
    kc = 10 ** (-3.5 / 20) / (np.max(np.abs(np.concatenate([cgl, cgr]))) + 1e-12)
    ekle_st(cgl * kc, cgr * kc)
    # suru cevap verir
    for t0, dbv, k1, k2 in ((10.7, -19, 1.0, 0.7), (10.9, -18, 0.6, 1.0), (11.3, -17, 0.9, 0.9), (11.7, -16, 1.0, 0.8)):
        q, _, _ = en_yuksek(normal, 1.0, atla=aralik)
        a, b = uzak(zarfla(q, 0.05, 0.1), 2000); aa = np.zeros(N); bb = np.zeros(N); yerlestir(aa, tepe(a, dbv) * k1, t0); yerlestir(bb, tepe(b, dbv) * k2, t0); ekle_st(aa, bb)
    kl, kr = kosu(steps); ekle_st(tepe(kl, -11), tepe(kr, -11))
    ekle(hirilti(dev, T_TEMAS - 0.35, -9, 0.5), 1.0, 1.0, 4)
    cr = tepe(carpma(), -6); ekle(cr + 0.3 * yanki(cr, IR_SOKAK), 1.0, 0.95, 6)
    kv = tepe(korku_vurusu(), -7); ekle(kv, 1.0, 1.0, 9)

    mix = np.stack([sol, sag], axis=1)
    mix = np.tanh(mix) / np.tanh(1.0) * 0.92
    mix *= (1.0 - smooth((t - (T_SON - 0.7)) / 0.6))[:, None]
    mix *= smooth(t / 0.3)[:, None]
    yaz(os.path.join(CIKTI, "acilis_ses.wav"), mix, 2)
    print(f"acilis_ses (uyanis): {T_TOPLAM:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(T_TOPLAM))))
