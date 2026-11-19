"""acilis girisi sesi, 8. surum (3. surum KORKU'nun gelistirilmisi). 2. surumun sentez katmanlari (ses_uret2.py) + 3. surumun korku katmanlari +
oyunun GERCEK kayitlari: jenerator ugultusu (bolgenin jeneratoru, guc kesilince susar), lamba cizirtilari (cizirti anlari), gercek uzak siren,
uzak inlemeler, kamera 1'de ates citirtisi (telsizden), bariyer gicirtisi, boss kukremesi alttan (gerilim), guc kesilmesinde elektrik carpmasi.
zaman cizelgesi Script/AcilisGirisi.cs ile AYNI (ses_uret2.py sabitleri + T_GOLGE / T_FISILTI / T_YUZ).
kullanim: python ses_uret8.py <zombi kayitlari klasoru (wav)> <cikti klasoru>
"""
import os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import ses_uret2 as v

SR, N, t = v.SR, v.N, v.t
T_GOLGE, T_FISILTI, T_YUZ = 7.0, 11.0, 11.6
PROJE = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
rng = np.random.default_rng(1818)


def oku_yol(goreli):
    w = wave.open(os.path.join(PROJE, "Assets", "Audio", goreli), "rb")
    ch, sr = w.getnchannels(), w.getframerate()
    x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    w.close()
    assert sr == SR, (goreli, sr)
    return x.reshape(-1, ch).mean(axis=1)


def dongu(x, sure, cap=0.25):
    n = int(sure * SR); c = int(cap * SR)
    out = np.zeros(n); pos = 0; parca = len(x)
    while pos < n:
        seg = x.copy()
        if c and parca > 2 * c: seg[:c] *= np.linspace(0, 1, c); seg[-c:] *= np.linspace(1, 0, c)
        j = min(n, pos + parca); out[pos:j] += seg[: j - pos]; pos += parca - c
    return out


# ---- 3. surumun korku katmanlari ----
def nefes():
    out = np.zeros(N)
    ta = 0.7
    while ta < v.T_KES - 0.35:
        u = float(np.clip((ta - 0.7) / (v.T_KES - 0.7), 0, 1))
        p = 2.5 - 1.55 * u
        for bas, sure, lo, hi, guc in ((0.0, 0.40 * p, 350, 2600, 0.75), (0.46 * p, 0.36 * p, 220, 1700, 1.0)):
            n = int(sure * SR); tt = np.arange(n) / SR
            g = v.gurultu(n, lo, hi); g = g + 0.6 * v.filtre(g, 550, 1300)
            zarf = np.sin(np.pi * tt / sure) ** (1.6 if bas == 0.0 else 0.8)
            if u > 0.55: zarf *= 0.7 + 0.3 * np.sign(np.sin(2 * np.pi * (9 + 6 * u) * tt))
            v.yerlestir(out, g * zarf * guc * (0.45 + 0.55 * u), ta + bas)
        ta += p
    return out * v.pencere(0, v.T_KES, 0.01)


def karanlik_nefes():
    out = np.zeros(N)
    n = int(0.42 * SR); tt = np.arange(n) / SR
    g = v.gurultu(n, 300, 2200) * np.sin(np.pi * tt / 0.42) ** 1.2 * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 13 * tt)))
    v.yerlestir(out, g * 0.45, T_FISILTI + 0.05)
    n = int(0.16 * SR); tt = np.arange(n) / SR
    g = v.gurultu(n, 500, 4200) * (tt / 0.16) ** 0.6 * np.exp(-np.maximum(0, tt - 0.12) / 0.02)
    v.yerlestir(out, g * 1.0, T_YUZ - 0.17)
    return out


def ters_inleme(kayit, t0, uzunluk):
    p, _, _ = v.en_yuksek(kayit, uzunluk)
    p = v.zarfla(p[::-1], 0.3, 0.05)
    sl, sr = v.uzak(p, 1100)
    a = np.zeros(N); b = np.zeros(N)
    v.yerlestir(a, sl, t0); v.yerlestir(b, sr, t0)
    return a, b


def golge():
    n = int(0.5 * SR); tt = np.arange(n) / SR; u = tt / 0.5
    g = v.gurultu(n, 120, 3000) * np.sin(np.pi * u) ** 1.5
    g = 0.6 * g + 0.4 * v.filtre(g, 150, 700)
    gup = np.sin(2 * np.pi * np.cumsum(70 * np.exp(-tt / 0.08) + 32) / SR) * np.exp(-tt / 0.18)
    sol = np.zeros(N); sag = np.zeros(N)
    v.yerlestir(sol, g * (1 - u) + gup * 0.5, T_GOLGE); v.yerlestir(sag, g * u + gup * 0.5, T_GOLGE)
    return sol, sag


def cinlama():
    f = 7600.0 + 40.0 * np.sin(2 * np.pi * 0.3 * t)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR)
    env = v.smooth((t - v.T_KES) / 0.05) * (1.0 - v.smooth((t - (v.T_KES + 0.4)) / (v.T_K1 - v.T_KES - 0.4)))
    return x * env * (t >= v.T_KES)


def korku_vurusu():
    n = int(1.4 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for f in (110.0, 116.5, 123.5, 155.6, 164.8, 233.1, 246.9):
        for det in (-0.006, 0.0, 0.007):
            ph = 2 * np.pi * f * (1 + det) * tt + rng.uniform(0, 6.28)
            for k in range(1, 14):
                y += (1.0 / k) * np.sin(k * ph) * (1.0 / (1.0 + (k * f / 2600) ** 3))
    y *= np.exp(-tt / 0.55) * v.smooth(tt / 0.004)
    gp = v.gurultu(n, 300, 8000) * np.exp(-tt / 0.06)
    sub = np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.1) + 26) / SR) * np.exp(-tt / 0.5)
    x = y / (np.max(np.abs(y)) + 1e-9) + 0.6 * gp + 0.9 * sub
    out = np.zeros(N); v.yerlestir(out, x, T_YUZ); return out


if __name__ == "__main__":
    def db(x): return 20 * np.log10(x + 1e-9)

    normal = v.oku("Normal"); dev = v.oku("michael_t_p_l-zombie-uttering-1-408078"); ciglik = v.oku("Scream")
    vurus1, vurus2 = v.oku("jenerator_vurus_1"), v.oku("jenerator_vurus_2")
    jen = oku_yol(r"Uretilen\jenerator_ugultu.wav"); cizirti = [oku_yol(r"Karantina\lamba_cizirti_1.wav"), oku_yol(r"Karantina\lamba_cizirti_2.wav")]
    siren_g = oku_yol(r"Karantina\uzak_siren_1.wav"); inleme = [oku_yol(r"Karantina\uzak_inleme_%d.wav" % i) for i in (1, 2, 3, 4)]
    ates = oku_yol(r"Karantina\ates_citirti.wav"); gicirti = oku_yol(r"Karantina\metal_gicirti_1.wav"); boss = oku_yol(r"Uretilen\boss_geliyor.wav")
    carpma_e = oku_yol(r"Uretilen\elektrik_carpma_1.wav")
    sol = np.zeros(N); sag = np.zeros(N)

    def ekle(x, t0, k1=1.0, k2=1.0):
        a = np.zeros(N); v.yerlestir(a, x, t0); sol[:] += a * k1; sag[:] += a * k2

    def ekle_st(a, b, k=1.0):
        m = min(N, len(a)); sol[:m] += a[:m] * k; m = min(N, len(b)); sag[:m] += b[:m] * k

    K = v.KAMERALAR
    # kameralar: telsizden zombi sesleri + kamera 1'de ates citirtisi (bolgedeki varil)
    k1, a0, a1 = v.en_yuksek(normal, K[0][1] - K[0][0])
    ekle(v.tepe(v.zarfla(v.radyo(k1), 0.004, 0.006), -16), K[0][0])
    at, _, _ = v.en_yuksek(ates, K[0][1] - K[0][0])
    ekle(v.tepe(v.zarfla(v.radyo(at, 2.0), 0.004, 0.006), -20), K[0][0], 0.8, 1.0)
    k2, _, _ = v.en_yuksek(dev, K[1][1] - K[1][0])
    ekle(v.tepe(v.zarfla(v.radyo(k2, 3.5), 0.004, 0.006), -12.5), K[1][0])
    k3, _, _ = v.en_yuksek(ciglik, 0.5)
    # uzak inlemeler: gercek kayitlar + ters inlemeler
    u1, _, _ = v.en_yuksek(normal, 1.6, atla=(a0, a1))
    sl, sr = v.uzak(u1)
    aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, -27), 6.4); v.yerlestir(bb, v.tepe(sr, -27) * 0.55, 6.4); ekle_st(aa, bb)
    for t0, i, sev, k1_, k2_ in ((3.6, 0, -31, 1.0, 0.6), (5.0, 2, -30, 0.5, 1.0), (8.6, 3, -27, 0.9, 0.9)):
        sl, sr = v.uzak(v.zarfla(inleme[i], 0.05, 0.2), 1000)
        aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, sev) * k1_, t0); v.yerlestir(bb, v.tepe(sr, sev) * k2_, t0); ekle_st(aa, bb)
    ta, tb = ters_inleme(normal, 2.6, 2.2); ekle_st(v.tepe(ta, -25) * 0.6, v.tepe(tb, -25))
    ta, tb = ters_inleme(dev, 8.0, 1.2); ekle_st(v.tepe(ta, -24), v.tepe(tb, -24) * 0.6)
    # bariyere vuruslar + gicirti (giderek yakin)
    for t0, kay, seviye, hi in ((8.45, vurus1, -22, 1200), (9.85, vurus2, -19, 1600), (10.42, vurus1, -16, 2200)):
        q, _, _ = v.en_yuksek(kay, 0.9)
        sl, sr = v.uzak(v.zarfla(q, 0.002, 0.05), hi)
        aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, seviye), t0); v.yerlestir(bb, v.tepe(sr, seviye) * 0.8, t0); ekle_st(aa, bb)
    g = v.zarfla(v.filtre(gicirti[: int(1.8 * SR)], 150, 5000), 0.05, 0.3)
    sl, sr = v.uzak(g, 2600); aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, -24) * 0.7, 9.3); v.yerlestir(bb, v.tepe(sr, -24), 9.3); ekle_st(aa, bb)
    # bolgenin jeneratoru alttan ugular, guc kesilince BIRDEN susar
    jl = v.rms_hedef(dongu(jen, v.T_TOPLAM, 0.3), -36) * v.pencere(0, v.T_KES, 0.01) * v.smooth(t / 1.5)
    ekle(jl, 0.0, 1.0, 0.9)
    # gercek uzak siren (sentetik sirenin yanina, cok hafif, bir kez)
    sl, sr = v.uzak(v.zarfla(siren_g[: int(8 * SR)], 0.4, 1.0), 1500)
    aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, -33), 1.0); v.yerlestir(bb, v.tepe(sr, -33), 1.0); ekle_st(aa * v.pencere(0, v.T_KES, 0.01), bb * v.pencere(0, v.T_KES, 0.01))
    # cizirti anlarinda gercek lamba cizirtisi (sentetik statigin ustune)
    for k, (bas, sure) in enumerate(v.CIZIRTI):
        c = v.zarfla(v.filtre(cizirti[k % 2], 400, 9000), 0.003, 0.03)
        ekle(v.tepe(c, -19 if k < len(v.CIZIRTI) - 1 else -12), bas, 1.0 if k % 2 else 0.7, 0.7 if k % 2 else 1.0)
    # boss kukremesi cok alttan, 8.4'ten kesilmeye (gerilim katmaninin icinde)
    bs = v.zarfla(v.filtre(boss[: int(3.0 * SR)], 40, 500), 0.4, 0.3)
    bx = np.zeros(N); v.yerlestir(bx, v.tepe(bs, -24), 8.2); ekle(bx * v.pencere(0, v.T_KES, 0.01), 0.0, 1.0, 1.0)

    # sentez katmanlari (2. surum)
    dr = v.rms_hedef(v.drone(), -28)
    km = v.rms_hedef(v.kume(), -25.5)
    kalp_, yalniz, atimlar = v.kalp()
    kalp_ = v.tepe(kalp_, -8.5); yalniz = v.tepe(yalniz, -6.0)
    bp, _ = v.bipler(); bp = v.tepe(bp, -18)
    si = v.rms_hedef(v.siren(), -41)
    st = v.tepe(v.statik(), -14)
    ac = v.tepe(v.acil_ton(), -20)
    ku = v.rms_hedef(v.kelime_ugultu(), -30)
    yk = v.tepe(v.yukselis(), -10.5)
    # korku katmanlari
    nf = v.tepe(nefes(), -19)
    kn = v.tepe(karanlik_nefes(), -15)
    gs, gr = golge(); gs = v.tepe(gs, -12); gr = v.tepe(gr, -12)
    cn = v.rms_hedef(cinlama(), -46)
    kv = v.tepe(korku_vurusu(), -3.5)

    dar = v.darbe_katmani(v.T_K1, 0.9) + v.darbe_katmani(v.T_K2, 1.0)
    boom = v.darbe_katmani(v.T_BOOM, 1.6, True)
    ir_k, ir_kr = v.yanki_tepki(1.6, 0.45, 5000, 1), v.yanki_tepki(1.6, 0.45, 5000, 4)
    ir_u, ir_ur = v.yanki_tepki(3.4, 0.95, 4200, 2), v.yanki_tepki(3.4, 0.95, 4200, 3)
    dl, drr = dar + 0.55 * v.yanki(dar, ir_k), dar + 0.55 * v.yanki(dar, ir_kr)
    bl, br = boom + 0.9 * v.yanki(boom, ir_u), boom + 0.9 * v.yanki(boom, ir_ur)
    kvl, kvr = kv + 0.5 * v.yanki(kv, ir_k), kv + 0.5 * v.yanki(kv, ir_kr)
    kd = 10 ** (-5.0 / 20) / (np.max(np.abs(np.concatenate([dl, drr]))) + 1e-12)
    kb = 10 ** (-1.8 / 20) / (np.max(np.abs(np.concatenate([bl, br]))) + 1e-12)
    kk = 10 ** (-3.0 / 20) / (np.max(np.abs(np.concatenate([kvl, kvr]))) + 1e-12)
    dl *= kd; drr *= kd; bl *= kb; br *= kb; kvl *= kk; kvr *= kk
    sir_y = si + 0.4 * v.yanki(si, ir_k)

    # kesilmeden onceki her sey 10.9 sn'de BIRDEN kesilir: karanlik sessiz olsun
    sol += dr + km + kalp_ + bp + sir_y + st + ac + nf + gs
    sag += (np.roll(dr, 28) + np.roll(km, 61) + np.roll(kalp_, 5) + np.roll(bp, 17) + np.roll(sir_y, 90)
            + np.roll(st, 410) + np.roll(ac, 7) + np.roll(nf, 11) + gr)
    kes = (1.0 - v.smooth((t - v.T_KES) / 0.012))
    sol *= kes; sag *= kes
    # guc kesilmesi: gercek elektrik carpmasi (kisa, kesilme aninda)
    ce = v.tepe(v.zarfla(v.filtre(carpma_e, 200, 12000), 0.001, 0.08), -13)
    ekle(ce, v.T_KES - 0.04, 1.0, 0.85)
    # ciglik (kamera 3) kesilmeden sonra
    yuz = np.zeros(N)
    v.yerlestir(yuz, v.tepe(v.zarfla(0.5 * v.radyo(k3, 2.0) + 0.5 * v.filtre(k3, 200, 6000), 0.002, 0.15), -7.5), T_YUZ)
    sol += yalniz + ku + yk + kn + cn + dl + bl + kvl + yuz
    sag += np.roll(yalniz, 3) + np.roll(ku, 19) + np.roll(yk, 31) + np.roll(kn, 9) + np.roll(cn, 3) + drr + br + kvr + yuz
    mix = np.stack([sol, sag], axis=1)
    mix = np.tanh(mix * 1.05) * 0.95
    mix *= (1.0 - v.smooth((t - 18.7) / 0.8))[:, None]
    mix *= v.smooth(t / 0.5)[:, None]

    v.yaz(os.path.join(v.CIKTI, "acilis_ses.wav"), mix, 2)
    for i, f in enumerate((2300.0, 2700.0, 2050.0)):
        v.yaz(os.path.join(v.CIKTI, f"tik_{i}.wav"), v.tik(f, 40 + i), 1)
    print(f"acilis_ses (8. surum): {v.T_TOPLAM:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(v.T_TOPLAM))))
    i0, i1 = int(v.T_KES * SR) + 2000, int(T_YUZ * SR) - 9000
    print(f"karanlik (kesilme -> yuz) rms {db(np.sqrt(np.mean(mix[i0:i1] ** 2))):.1f} dBFS; yuz ani tepe {db(np.max(np.abs(mix[int(T_YUZ*SR):int((T_YUZ+0.3)*SR)]))):.1f} dBFS")
