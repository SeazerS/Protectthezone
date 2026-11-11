"""acilis girisi sesi, 3. surum (KORKU). 2. surumun katmanlari (ses_uret2.py) + korku katmanlari:
saklanan birinin hizlanan nefesi, tersine calinmis uzak zombi inlemesi, kameranin onunden gecen golge (hisirti),
guc kesilince kulak cinlamasi + tutulan nefes, karanlikta ani yuz icin keskin korku vurusu (kume + ciglik + sub).
zaman cizelgesi Script/AcilisGirisi.cs ile AYNI olmali (T_GOLGE, T_FISILTI, T_YUZ yeni).
kullanim: python ses_uret3.py <zombi kayitlari klasoru (wav)> <cikti klasoru>
"""
import os, sys
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\acilis2")
import ses_uret2 as v

SR, N, t = v.SR, v.N, v.t
T_GOLGE, T_FISILTI, T_YUZ = 7.0, 11.0, 11.6
rng = np.random.default_rng(1313)


def nefes():
    """yakindan, korkmus nefes: once yavas, sona dogru hizli ve kesik; kesilmede durur"""
    out = np.zeros(N)
    ta = 0.7
    while ta < v.T_KES - 0.35:
        u = float(np.clip((ta - 0.7) / (v.T_KES - 0.7), 0, 1))
        p = 2.5 - 1.55 * u
        for bas, sure, lo, hi, guc in ((0.0, 0.40 * p, 350, 2600, 0.75), (0.46 * p, 0.36 * p, 220, 1700, 1.0)):
            n = int(sure * SR)
            tt = np.arange(n) / SR
            g = v.gurultu(n, lo, hi)
            g = g + 0.6 * v.filtre(g, 550, 1300)          # agiz bosluguna benzer tepe
            zarf = np.sin(np.pi * tt / sure) ** (1.6 if bas == 0.0 else 0.8)
            # titrek nefes: sona dogru kesik kesik
            if u > 0.55: zarf *= 0.7 + 0.3 * np.sign(np.sin(2 * np.pi * (9 + 6 * u) * tt))
            v.yerlestir(out, g * zarf * guc * (0.45 + 0.55 * u), ta + bas)
        ta += p
    return out * v.pencere(0, v.T_KES, 0.01)


def karanlik_nefes():
    """kesilmeden sonra karanlikta: titrek tutulan nefes, yuzden hemen once ani soluk (gasp)"""
    out = np.zeros(N)
    n = int(0.42 * SR); tt = np.arange(n) / SR
    g = v.gurultu(n, 300, 2200) * np.sin(np.pi * tt / 0.42) ** 1.2 * (0.7 + 0.3 * np.sign(np.sin(2 * np.pi * 13 * tt)))
    v.yerlestir(out, g * 0.45, T_FISILTI + 0.05)
    n = int(0.16 * SR); tt = np.arange(n) / SR
    g = v.gurultu(n, 500, 4200) * (tt / 0.16) ** 0.6 * np.exp(-np.maximum(0, tt - 0.12) / 0.02)
    v.yerlestir(out, g * 1.0, T_YUZ - 0.17)
    return out


def ters_inleme(kayit, t0, uzunluk):
    """oyunun inleme kaydindan bir parca, TERS calinir, uzun yankiyla uzaktan gelir"""
    p, _, _ = v.en_yuksek(kayit, uzunluk)
    p = v.zarfla(p[::-1], 0.3, 0.05)
    sl, sr = v.uzak(p, 1100)
    a = np.zeros(N); b = np.zeros(N)
    v.yerlestir(a, sl, t0); v.yerlestir(b, sr, t0)
    return a, b


def golge():
    """kameranin onunden bir sey gecer: soldan saga hisirti + alcak gup"""
    n = int(0.5 * SR); tt = np.arange(n) / SR
    u = tt / 0.5
    g = v.gurultu(n, 120, 3000)
    # tepe frekansi ortada en yuksek (yaklasip uzaklasan)
    g = g * np.sin(np.pi * u) ** 1.5
    g = 0.6 * g + 0.4 * v.filtre(g, 150, 700)
    gup = np.sin(2 * np.pi * np.cumsum(70 * np.exp(-tt / 0.08) + 32) / SR) * np.exp(-tt / 0.18)
    sol = np.zeros(N); sag = np.zeros(N)
    v.yerlestir(sol, g * (1 - u) + gup * 0.5, T_GOLGE)
    v.yerlestir(sag, g * u + gup * 0.5, T_GOLGE)
    return sol, sag


def cinlama():
    """guc kesilince kulak cinlamasi: cok ince yuksek ton, kelimelere kadar soner"""
    f = 7600.0 + 40.0 * np.sin(2 * np.pi * 0.3 * t)
    x = np.sin(2 * np.pi * np.cumsum(f) / SR)
    env = v.smooth((t - v.T_KES) / 0.05) * (1.0 - v.smooth((t - (v.T_KES + 0.4)) / (v.T_K1 - v.T_KES - 0.4)))
    return x * env * (t >= v.T_KES)


def korku_vurusu():
    """karanlikta ani yuz: keskin uyumsuz yigin (yaylı benzeri) + gurultu patlamasi + sub"""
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
    out = np.zeros(N)
    v.yerlestir(out, x, T_YUZ)
    return out


if __name__ == "__main__":
    def db(x): return 20 * np.log10(x + 1e-9)

    normal = v.oku("Normal")
    dev = v.oku("michael_t_p_l-zombie-uttering-1-408078")
    ciglik = v.oku("Scream")
    vurus1, vurus2 = v.oku("jenerator_vurus_1"), v.oku("jenerator_vurus_2")
    sol = np.zeros(N); sag = np.zeros(N)

    def ekle(x, t0, k1=1.0, k2=1.0):
        a = np.zeros(N); v.yerlestir(a, x, t0); sol[:] += a * k1; sag[:] += a * k2

    def ekle_st(a, b, k=1.0):
        sol[:] += a * k; sag[:] += b * k

    K = v.KAMERALAR
    # kameralar: telsizden zombi sesleri (2. surumle ayni)
    k1, a0, a1 = v.en_yuksek(normal, K[0][1] - K[0][0])
    ekle(v.tepe(v.zarfla(v.radyo(k1), 0.004, 0.006), -15), K[0][0])
    k2, _, _ = v.en_yuksek(dev, K[1][1] - K[1][0])
    ekle(v.tepe(v.zarfla(v.radyo(k2, 3.5), 0.004, 0.006), -12.5), K[1][0])
    # karanlikta ani yuz: ciglik daha yuksek ve daha az telsiz
    k3, _, _ = v.en_yuksek(ciglik, 0.5)
    # uzak inlemeler + ters inlemeler
    u1, _, _ = v.en_yuksek(normal, 1.6, atla=(a0, a1))
    sl, sr = v.uzak(u1)
    aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, -27), 6.4); v.yerlestir(bb, v.tepe(sr, -27) * 0.55, 6.4); ekle_st(aa, bb)
    ta, tb = ters_inleme(normal, 2.6, 2.2); ekle_st(v.tepe(ta, -25) * 0.6, v.tepe(tb, -25))
    ta, tb = ters_inleme(dev, 8.0, 1.2); ekle_st(v.tepe(ta, -24), v.tepe(tb, -24) * 0.6)
    # bariyere vuruslar
    for t0, kay, seviye, hi in ((8.45, vurus1, -22, 1200), (9.85, vurus2, -19, 1600), (10.42, vurus1, -16, 2200)):
        q, _, _ = v.en_yuksek(kay, 0.9)
        sl, sr = v.uzak(v.zarfla(q, 0.002, 0.05), hi)
        aa = np.zeros(N); bb = np.zeros(N); v.yerlestir(aa, v.tepe(sl, seviye), t0); v.yerlestir(bb, v.tepe(sr, seviye) * 0.8, t0); ekle_st(aa, bb)

    # sentez katmanlari (2. surum) - acil yayin tonu daha alcak, gerilim katmani daha yuksek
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

    # kesilmeden onceki her sey (kamera sesleri, inlemeler, vuruslarin yanki kuyruklari dahil) 10.9 sn'de BIRDEN kesilir: karanlik sessiz olsun
    sol += dr + km + kalp_ + bp + sir_y + st + ac + nf + gs
    sag += (np.roll(dr, 28) + np.roll(km, 61) + np.roll(kalp_, 5) + np.roll(bp, 17) + np.roll(sir_y, 90)
            + np.roll(st, 410) + np.roll(ac, 7) + np.roll(nf, 11) + gr)
    kes = (1.0 - v.smooth((t - v.T_KES) / 0.012))
    sol *= kes; sag *= kes
    # ciglik (kamera 3) kesilmeden sonra: yeniden ekle
    yuz = np.zeros(N)
    v.yerlestir(yuz, v.tepe(v.zarfla(0.5 * v.radyo(k3, 2.0) + 0.5 * v.filtre(k3, 200, 6000), 0.002, 0.15), -7.5), T_YUZ)
    sol += yalniz + ku + yk + kn + cn + dl + bl + kvl + yuz
    sag += np.roll(yalniz, 3) + np.roll(ku, 19) + np.roll(yk, 31) + np.roll(kn, 9) + np.roll(cn, 3) + drr + br + kvr + yuz
    mix = np.stack([sol, sag], axis=1)
    mix = np.tanh(mix) / np.tanh(1.0) * 0.92
    mix *= (1.0 - v.smooth((t - 18.7) / 0.8))[:, None]
    mix *= v.smooth(t / 0.5)[:, None]

    v.yaz(os.path.join(v.CIKTI, "acilis_ses.wav"), mix, 2)
    for i, f in enumerate((2300.0, 2700.0, 2050.0)):
        v.yaz(os.path.join(v.CIKTI, f"tik_{i}.wav"), v.tik(f, 40 + i), 1)
    print(f"acilis_ses (korku): {v.T_TOPLAM:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
    print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(v.T_TOPLAM))))
    i0, i1 = int(v.T_KES * SR) + 2000, int(T_YUZ * SR) - 9000
    print(f"karanlik (kesilme -> yuz) rms {db(np.sqrt(np.mean(mix[i0:i1] ** 2))):.1f} dBFS; yuz ani tepe {db(np.max(np.abs(mix[int(T_YUZ*SR):int((T_YUZ+0.3)*SR)]))):.1f} dBFS")
