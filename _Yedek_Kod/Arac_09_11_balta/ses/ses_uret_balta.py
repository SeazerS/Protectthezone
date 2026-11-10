# Balta sesleri (sadece numpy): savurma, agir savurma, et, kemik, duvar, cekme. Cikti: son\ (ya da argv[1])
# Her klip sabit tohumla uretilir (zlib.crc32(ad#aday)); ayni numpy ile tekrar calistirinca ayni dosya cikar.
import sys, os, json, zlib, math, wave
import numpy as np

SR = 44100
KLASOR = os.path.dirname(os.path.abspath(__file__))


def n_(s): return int(round(s * SR))
def t_(n): return np.arange(n) / SR
def dbk(d): return 10.0 ** (d / 20.0)
def tohum(ad, aday=0): return zlib.crc32(f"{ad}#{aday}".encode("utf-8"))


# ---------------- temel DSP ----------------
def svf(x, fc, q=0.707, tur="bp"):
    # TPT durum degisken filtre; fc ve q ornek basina dizi olabilir. bp tepe kazanci 1
    x = np.asarray(x, dtype=np.float64)
    n = len(x)
    fc = np.clip(np.broadcast_to(np.asarray(fc, dtype=np.float64), (n,)), 5.0, 0.49 * SR)
    q = np.broadcast_to(np.asarray(q, dtype=np.float64), (n,))
    g = np.tan(np.pi * fc / SR)
    k = 1.0 / q
    a1 = 1.0 / (1.0 + g * (g + k))
    a2 = g * a1
    a3 = g * a2
    A1, A2, A3, X = a1.tolist(), a2.tolist(), a3.tolist(), x.tolist()
    ic1 = ic2 = 0.0
    o1 = [0.0] * n
    o2 = [0.0] * n
    for i in range(n):
        v3 = X[i] - ic2
        v1 = A1[i] * ic1 + A2[i] * v3
        v2 = ic2 + A2[i] * ic1 + A3[i] * v3
        ic1 = 2.0 * v1 - ic1
        ic2 = 2.0 * v2 - ic2
        o1[i] = v1
        o2[i] = v2
    bp = np.array(o1)
    lp = np.array(o2)
    if tur == "lp": return lp
    if tur == "bp": return bp * k
    if tur == "hp": return x - k * bp - lp
    raise ValueError(tur)


def bant(x, f1, f2, q=0.707):
    return svf(svf(x, f1, q, "hp"), f2, q, "lp")


def konvol(x, h):
    m = len(x) + len(h) - 1
    N = 1 << (m - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(h, N), N)[:m]


def birim(x):
    r = np.sqrt(np.mean(x ** 2))
    return x / (r + 1e-12)


def tepe1(x):
    return x / (np.max(np.abs(x)) + 1e-12)


def gurultu(n, rng, pembe=0.0):
    # beyaz ile pembe karisimi, birim RMS
    w = rng.standard_normal(n)
    if pembe <= 0: return birim(w)
    N = 1 << max(1, (n - 1).bit_length())
    X = np.fft.rfft(rng.standard_normal(N))
    f = np.fft.rfftfreq(N, 1.0 / SR)
    X[1:] /= np.sqrt(f[1:] / 1000.0)
    X[0] = 0
    p = birim(np.fft.irfft(X, N)[:n])
    return birim((1 - pembe) * w + pembe * p)


def tumsek(n, tepe, a=2.0, d=2.0):
    # 0'dan baslar, tepe oraninda 1, sonda tam 0
    i = np.arange(n) / max(1, n - 1)
    y = np.empty(n)
    m = i <= tepe
    y[m] = np.maximum(np.sin(0.5 * np.pi * i[m] / tepe), 0.0) ** a
    y[~m] = np.maximum(np.cos(0.5 * np.pi * (i[~m] - tepe) / (1 - tepe)), 0.0) ** d  # yuvarlama eksiye dusurup NaN yapiyordu
    return y


def egri(n, rng, adim, lo, hi):
    # log uzayda yumusak rastgele egri (kontrol noktasi her 'adim' saniyede)
    k = max(2, int(math.ceil(n / SR / adim)) + 2)
    nok = np.exp(rng.uniform(math.log(lo), math.log(hi), k))
    pos = np.arange(n) / SR / adim
    i0 = np.floor(pos).astype(int)
    u = pos - i0
    u = 0.5 - 0.5 * np.cos(np.pi * u)
    return np.exp(np.log(nok[i0]) * (1 - u) + np.log(nok[i0 + 1]) * u)


def ses_ekle(y, x, bas_s, k=1.0):
    i = n_(bas_s)
    if i >= len(y): return
    m = min(len(x), len(y) - i)
    y[i:i + m] += k * x[:m]


def modal_ir(n, modlar):
    # (f, genlik, tau) listesi -> darbe yaniti (sin faz 0: fiziksel rezonator)
    t = t_(n)
    h = np.zeros(n)
    for f, a, tau in modlar:
        if f < 0.47 * SR:
            h += a * np.sin(2 * np.pi * f * t) * np.exp(-t / tau)
    return h


def gum(n, f0, f1, tf, tau, atak=0.0015, h2=0.35, h3=0.12):
    # perdesi dusen tok darbe
    t = t_(n)
    f = f1 + (f0 - f1) * np.exp(-t / tf)
    ph = 2 * np.pi * np.cumsum(f) / SR
    env = np.exp(-t / tau) * np.minimum(1.0, t / atak)
    return (np.sin(ph) + h2 * np.sin(2 * ph) + h3 * np.sin(3 * ph)) * env


def kabarcik(n, f0, tau, sigma):
    # yukari kayan sonumlu sinus (sivi kabarcigi)
    t = t_(n)
    ph = 2 * np.pi * np.cumsum(f0 * (1 + sigma * t)) / SR
    return np.sin(ph) * np.exp(-t / tau)


def seyrek_darbe(n, rng, oran_hz, zarf):
    # Poisson darbe dizisi, yogunluk zarfla olceklenir, genlikler log-normal
    p = np.clip(oran_hz * zarf / SR, 0, 1)
    d = (rng.random(n) < p).astype(np.float64)
    return d * rng.lognormal(0.0, 0.6, n) * np.sign(rng.standard_normal(n))


def tane(n_t, rng, tau):
    t = t_(n_t)
    return rng.standard_normal(n_t) * np.exp(-t / tau)


def damla_zarf(n, rng, say, bas, tau, gmin, gmax):
    # ust uste binen yumusak "damla"lar: islak katmanin duzensiz nabzi
    y = np.zeros(n)
    for _ in range(say):
        ts = bas + rng.exponential(tau)
        g = rng.uniform(gmin, gmax)
        a = rng.uniform(0.4, 1.0) * math.exp(-(ts - bas) / (2.5 * tau))
        i0, L = n_(ts), max(4, n_(g))
        if i0 >= n: continue
        w = np.hanning(L) * a
        m = min(L, n - i0)
        y[i0:i0 + m] += w[:m]
    return y


def bitir(y, tepe_db, giris_ms=0.4, cikis_ms=25.0):
    y = svf(y, 18.0, 0.707, "hp")  # DC ve infrases
    y = y - np.mean(y)
    ni, nc = n_(giris_ms / 1000.0), n_(cikis_ms / 1000.0)
    if ni > 1: y[:ni] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(ni) / ni)
    if nc > 1: y[-nc:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(1, nc + 1) / nc)
    return y * (dbk(tepe_db) / (np.max(np.abs(y)) + 1e-12))


def doygun(x, surus):
    if surus <= 0: return x
    x = tepe1(x)
    return np.tanh(surus * x) / np.tanh(surus)


# ---------------- savurma (hafif / agir) ----------------
def savur(p, rng):
    # gecis modeli: hiz profili + en yakin gecis (1/r) + Doppler; bant hizla tizlesir
    D = p["sure"]
    n = n_(D)
    t = t_(n)
    s = tumsek(n, p["hiz_tepe"], p["hiz_a"], p["hiz_d"])
    s = np.maximum(s, p["taban"] * np.minimum(1.0, t / 0.012))
    x = (t - p["gecis"] * D) / p["gecis_w"]
    r = np.sqrt(1.0 + x * x)
    vr = x / r
    a = s ** p["us"] / r
    f = (p["f_min"] + (p["f_tepe"] - p["f_min"]) * s ** p["beta"]) * (1.0 - p["doppler"] * vr)
    ana = birim(svf(gurultu(n, rng, p["pembe"]), f, p["q"], "bp"))
    ust = birim(svf(gurultu(n, rng, p["pembe"]), np.minimum(f * p["ust_oran"], 15000.0), p["ust_q"], "bp"))
    fr = p["cirp_hz"] * (0.35 + 0.65 * s)
    cirp = 1.0 + p["cirp"] * np.sin(2 * np.pi * np.cumsum(fr) / SR + rng.uniform(0, 2 * np.pi))
    govde = svf(gurultu(n, rng, 1.0), p["govde_fc"] * (0.75 + 0.5 * s), p["govde_q"], "lp")
    if p["govde_hp"] > 0:
        govde = svf(govde, p["govde_hp"], 0.707, "hp")  # agirlik 150-300 Hz'de kalsin, alt bas patlama gibi duruyordu
    govde = birim(govde)
    # hava kuyrugu: iz turbulansi, zarfi geciktirip yayar
    k = n_(p["hava_yay"])
    ah = konvol(a, np.exp(-t_(k) / (p["hava_yay"] / 3)))[:n]
    ah = np.concatenate([np.zeros(n_(p["hava_gecik"])), ah])[:n]
    ah = ah / (ah.max() + 1e-12) * a.max()
    hava = birim(svf(svf(gurultu(n, rng, 0.0), p["hava_fc"], 0.707, "hp"), p["hava_fc"] * 2.2, 0.707, "lp"))
    y = (ana + p["ust_kat"] * ust) * a * cirp + p["govde_kat"] * govde * a ** p["govde_us"] * cirp + p["hava_kat"] * hava * ah
    if p.get("son_hava_kat", 0) > 0:
        # agir savurmanin sonundaki hava hucumu
        e = tumsek(n, p["son_hava_tepe"], 2.0, 1.5)
        y += p["son_hava_kat"] * a.max() * e * birim(svf(gurultu(n, rng, 0.3), egri(n, rng, 0.05, 1800, 3600), 0.9, "bp"))
    y = svf(svf(y, p["lp_son"], 0.707, "lp"), p["lp_son"], 0.707, "lp")
    return bitir(y, p["tepe_db"], giris_ms=0.0, cikis_ms=8.0)


# ---------------- et / kemik ----------------
def _darbe_govde(p, rng, n):
    y = np.zeros(n)
    # bicak tiki: cok kisa parlak patlama + bicak kenarinin kisa cinlamasi (et hemen sondurur)
    tk = n_(0.012)
    tik = svf(rng.standard_normal(tk) * np.exp(-t_(tk) / p["tik_tau"]), p["tik_hp"], 0.707, "hp")
    ses_ekle(y, p["tik_kat"] * tepe1(tik), 0.0)
    kf = p["kenar_f"]
    kenar = modal_ir(n_(0.04), [(kf, 1.0, p["kenar_tau"]), (kf * 1.61, 0.8, p["kenar_tau"] * 0.7),
                                (kf * 2.37, 0.6, p["kenar_tau"] * 0.5), (kf * 3.05, 0.4, p["kenar_tau"] * 0.35)])
    kenar = konvol(rng.standard_normal(n_(0.0008)), kenar)
    ses_ekle(y, p["kenar_kat"] * tepe1(kenar), 0.0)
    # tokat: genis orta bant gurultu, hizli sonum
    sp = n_(0.12)
    sap = bant(rng.standard_normal(sp), p["sap_f1"], p["sap_f2"]) * np.exp(-t_(sp) / p["sap_tau"])
    ses_ekle(y, p["sap_kat"] * tepe1(sap), 0.0004)
    # "tok": yogun dokuya giren bicagin kisa, perdesi dusen orta bant govdesi
    if p["tok_kat"] > 0:
        tn = n_(0.15)
        tt = t_(tn)
        ft = p["tok_f"] * (1 + p["tok_kayma"] * np.exp(-tt / 0.01))
        tok = svf(rng.standard_normal(tn), ft, p["tok_q"], "bp") * np.exp(-tt / p["tok_tau"]) * np.minimum(1.0, tt / 0.0008)
        ses_ekle(y, p["tok_kat"] * tepe1(tok), 0.0003)
    # et govdesi: gurultu tabanli tok gum + perdesi biraz dusen hafif rezonans (sinus tekmesi davul gibi duruyordu)
    gn = n_(0.3)
    tg = t_(gn)
    env = np.exp(-tg / p["gum_tau"]) * np.minimum(1.0, tg / 0.002)
    fcg = p["gum_fc"] * (1 + p["gum_kayma"] * np.exp(-tg / 0.012))
    lpn = svf(svf(rng.standard_normal(gn), fcg, 0.707, "lp"), fcg, 0.707, "lp")
    rez = svf(rng.standard_normal(gn), p["gum_f"] * (1 + 0.5 * np.exp(-tg / 0.02)), p["gum_q"], "bp")
    g = tepe1(lpn * env) + p["gum_rez"] * tepe1(rez * env)
    if p["gum_sin"] > 0:
        g = g + p["gum_sin"] * tepe1(gum(gn, p["gum_f"] * 1.8, p["gum_f"] * 0.7, 0.025, p["gum_tau"] * 0.8))
    ses_ekle(y, p["gum_kat"] * tepe1(g), 0.0008)
    return y


def _islak(p, rng, n):
    # hareketli rezonanslardan gecen damlali gurultu (cirpilma) + yogun kisa kabarciklar (serpinti)
    z = damla_zarf(n, rng, p["damla_say"], p["islak_bas"], p["islak_tau"], 0.006, 0.03)
    z = z / (z.max() + 1e-12)
    w = np.zeros(n)
    for j in range(p["rez_say"]):
        fc = egri(n, rng, p["rez_adim"], p["islak_fmin"], p["islak_fmax"])
        w += birim(svf(rng.standard_normal(n), fc, p["islak_q"], "bp")) * rng.uniform(0.6, 1.0)
    w = w * z
    kb = np.zeros(n)
    lf1, lf2 = math.log(p["kab_fmin"]), math.log(p["kab_fmax"])
    for _ in range(p["kabarcik_say"]):
        ts = p["islak_bas"] + rng.exponential(p["islak_tau"] * 0.7)
        tau = rng.uniform(0.0015, 0.005)
        c = kabarcik(n_(6 * tau), math.exp(rng.uniform(lf1, lf2)), tau, rng.uniform(10, 40))
        ses_ekle(kb, c * rng.lognormal(0.0, 0.5) * math.exp(-(ts - p["islak_bas"]) / (2 * p["islak_tau"])), ts)
    return tepe1(w) + p["kabarcik_kat"] * tepe1(kb + 1e-12)


def _cirpis(p, rng, n):
    # islak "slurp" taneleri: aralikli kisa taneler, her birinde hizla kayan iki formant (surekli gurultu patlama gibi duruyordu)
    y = np.zeros(n)
    ts = p["islak_bas"]
    for k in range(p["cirp_say"]):
        L = n_(rng.uniform(p["cirp_lmin"], p["cirp_lmax"]))
        tt = t_(L)
        e = np.minimum(1.0, tt / 0.003) * np.exp(-tt / (L / SR * 0.45))
        f1 = math.exp(rng.uniform(math.log(p["islak_fmin"]), math.log(p["islak_fmax"])))
        kay = math.exp(rng.uniform(-0.7, 0.7))
        fa = f1 * kay ** (tt / tt[-1])
        fb = fa * rng.uniform(1.8, 2.8)
        src = gurultu(L, rng, 0.5)
        g = svf(src, fa, p["cirp_q"], "bp") + 0.6 * svf(src, fb, p["cirp_q"], "bp")
        a = rng.lognormal(0.0, 0.35) * math.exp(-(ts - p["islak_bas"]) / p["islak_tau"])
        ses_ekle(y, a * tepe1(g * e), ts)
        ts += rng.uniform(p["cirp_bosluk"] * 0.5, p["cirp_bosluk"] * 1.5) + L / SR * 0.5
        if ts > p["sure"] * 0.85: break
    return tepe1(y + 1e-12)


def _serpinti(p, rng, n, bas=0.004):
    # kan serpintisi: yogun minik damlalar (tik + kisa tiz kabarcik)
    y = np.zeros(n)
    t = np.maximum(t_(n) - bas, 0)
    zarf = np.exp(-t / p["serp_tau"]) * (t_(n) >= bas)
    idx = np.nonzero(rng.random(n) < np.clip(p["serp_yog"] * zarf / SR, 0, 1))[0]
    lf1, lf2 = math.log(p["serp_fmin"]), math.log(p["serp_fmax"])
    for i in idx:
        tau = rng.uniform(0.0008, 0.0025)
        L = n_(6 * tau)
        c = kabarcik(L, math.exp(rng.uniform(lf1, lf2)), tau, rng.uniform(20, 80))
        c[:n_(0.0004)] += rng.standard_normal(n_(0.0004)) * 0.5
        a = rng.lognormal(0.0, 0.5) * zarf[i]
        m = min(L, n - i)
        y[i:i + m] += a * c[:m]
    return tepe1(svf(y, 700.0, 0.707, "hp") + 1e-12)


def _kum(rng, n, oran, tau, f1, f2, bas=0.0):
    t = np.maximum(t_(n) - bas, 0)
    d = seyrek_darbe(n, rng, oran, np.exp(-t / tau) * (t_(n) >= bas))
    g = konvol(d, tane(n_(0.0015), rng, 0.0003))[:n]
    return tepe1(bant(g, f1, f2) + 1e-12)


def _islak_hepsi(p, rng, n):
    y = np.zeros(n)
    if p["islak_kat"] > 0: y += p["islak_kat"] * _islak(p, rng, n)
    if p["cirp_kat"] > 0: y += p["cirp_kat"] * _cirpis(p, rng, n)
    if p["serp_kat"] > 0: y += p["serp_kat"] * _serpinti(p, rng, n)
    return y * p["islak_genel"]


def et(p, rng):
    n = n_(p["sure"])
    y = _darbe_govde(p, rng, n)
    y += _islak_hepsi(p, rng, n)
    y += p["kum_kat"] * _kum(rng, n, p["kum_yog"], p["kum_tau"], 1500.0, 6000.0)
    y = doygun(y, p["surus"])
    return bitir(y, p["tepe_db"], giris_ms=0.3, cikis_ms=p["cikis_ms"])


def _catirti(p, rng, n):
    # kemik catlaklari: yogun, cok kisa tik kumesi (2-6 kHz) + ana kirilma
    y = np.zeros(n)
    for _ in range(p["catir_say"]):
        ts = p["catir_bas"] + rng.exponential(p["catir_tau"])
        if ts > p["sure"] * 0.7: continue
        L = n_(0.006)
        f = rng.uniform(p["catir_fmin"], p["catir_fmax"])
        tau = rng.uniform(0.0003, 0.0015)
        c = rng.standard_normal(L) * np.exp(-t_(L) / (tau * 0.6)) + 1.5 * np.sin(2 * np.pi * f * t_(L)) * np.exp(-t_(L) / tau)
        a = rng.lognormal(0.0, 0.5) * math.exp(-(ts - p["catir_bas"]) / (3 * p["catir_tau"]))
        ses_ekle(y, a * c, ts)
    y = svf(y, 1500.0, 0.707, "hp")
    # ana kirilma: bir kac ms sonra keskin genis bantli "krak"
    L = n_(0.03)
    ana = svf(rng.standard_normal(L) * np.exp(-t_(L) / 0.0025), 900.0, 0.707, "hp")
    ana += modal_ir(L, [(p["krak_f"], 1.2, 0.004), (p["krak_f"] * 1.83, 0.8, 0.003), (p["krak_f"] * 2.71, 0.5, 0.002)])
    out = tepe1(y + 1e-12)
    ses_ekle(out, p["ana_krak_kat"] * tepe1(ana), p["ana_krak_gecik"])
    return out


def kemik(p, rng):
    n = n_(p["sure"])
    y = _darbe_govde(p, rng, n)
    y += _islak_hepsi(p, rng, n)
    y += p["catir_kat"] * _catirti(p, rng, n)
    y += p["ezil_kat"] * _kum(rng, n, p["ezil_yog"], p["ezil_tau"], 700.0, 2800.0, bas=p["catir_bas"])
    y = doygun(y, p["surus"])
    return bitir(y, p["tepe_db"], giris_ms=0.3, cikis_ms=p["cikis_ms"])


# ---------------- duvar (sert yuzey) ----------------
def duvar(p, rng):
    n = n_(p["sure"])
    y = np.zeros(n)
    f0 = p["f0"]
    modlar = []
    for i, r in enumerate(p["oranlar"]):
        f = f0 * r * (1 + rng.uniform(-0.01, 0.01))
        tau = p["tau0"] * (f0 / f) ** p["tau_us"]
        a = rng.uniform(0.5, 1.0) * (1.0 / (1 + i)) ** p["genlik_us"]
        modlar.append((f, a, tau))
        modlar.append((f * (1 + p["ayrik"] * rng.uniform(0.5, 1.5)), a * rng.uniform(0.5, 0.9), tau * 0.9))  # vuruntu cifti
    h = modal_ir(n, modlar)
    uy = max(2, n_(p["uyari_ms"] / 1000.0))
    metal = konvol(rng.standard_normal(uy) * np.hanning(uy), h)[:n]
    y += p["metal_kat"] * tepe1(metal)
    # sert tik
    tk = n_(0.01)
    tik = svf(rng.standard_normal(tk) * np.exp(-t_(tk) / 0.0008), 2500.0, 0.707, "hp")
    ses_ekle(y, p["tik_kat"] * tepe1(tik), 0.0)
    # duvarin tok gumu
    g = gum(n_(0.25), p["gum_f0"], p["gum_f1"], 0.012, p["gum_tau"], atak=0.0008)
    gn = svf(rng.standard_normal(n_(0.12)), 400.0, 0.8, "lp") * np.exp(-t_(n_(0.12)) / 0.015)
    ses_ekle(y, p["gum_kat"] * tepe1(g), 0.0005)
    ses_ekle(y, p["gum_kat"] * 0.6 * tepe1(gn), 0.0005)
    # kisa kumlu surtunme (bicak yuzeyde kayar) + kirinti tikleri
    sn = n_(p["sur_sure"])
    ts = t_(sn)
    sz = np.sin(np.pi * np.minimum(1, ts / (0.25 * p["sur_sure"])) / 2) * np.exp(-ts / (0.45 * p["sur_sure"]))
    puruz = konvol(seyrek_darbe(sn, rng, p["sur_yog"], np.ones(sn)), tane(n_(0.002), rng, 0.0004))[:sn]
    sur = bant(puruz + 0.25 * rng.standard_normal(sn), p["sur_f1"], p["sur_f2"]) * sz
    sur = svf(sur, egri(sn, rng, 0.02, p["sur_f1"] * 1.2, p["sur_f2"] * 0.8), 2.0, "bp") * 0.6 + sur * 0.4
    ses_ekle(y, p["sur_kat"] * tepe1(sur), p["sur_bas"])
    for _ in range(p["kirinti_say"]):
        L = n_(0.01)
        c = svf(rng.standard_normal(L) * np.exp(-t_(L) / 0.0006), 3000.0, 0.707, "hp")
        ses_ekle(y, p["kirinti_kat"] * rng.uniform(0.3, 1.0) * tepe1(c), p["sur_bas"] + rng.uniform(0.0, p["sur_sure"] * 1.3))
    y = doygun(y, p["surus"])
    return bitir(y, p["tepe_db"], giris_ms=0.2, cikis_ms=p["cikis_ms"])


# ---------------- cekme (kuskudan cikarma) ----------------
def cek(p, rng):
    n = n_(p["sure"])
    y = np.zeros(n)
    # deri/kumas: birkac yumusak "hisss" hareketi + seyrek kirisik tanecikler (tek duze gurultu "Static" sayiliyordu)
    ts = 0.0
    for k in range(p["his_say"]):
        L = n_(rng.uniform(0.7, 1.3) * p["his_uzun"])
        e = tumsek(L, rng.uniform(0.3, 0.5), 1.3, 1.6)
        fc = p["his_fc"] * math.exp(rng.uniform(-0.35, 0.35))
        # kumas lifleri: hizli titresen genlik (yumusatilmis gurultu) ile genis bant hisss
        tit = np.abs(svf(rng.standard_normal(L), p["his_tit_hz"], 0.707, "lp"))
        tit = tit / (tit.max() + 1e-12)
        sw = svf(gurultu(L, rng, 0.6), fc * (0.8 + 0.4 * e), p["his_q"], "bp") * e * (1 - p["his_tit"] + p["his_tit"] * tit)
        kr = konvol(seyrek_darbe(L, rng, p["his_yog"], e), tane(n_(0.003), rng, 0.0012))[:L]
        kr = bant(kr, 1200.0, 6000.0)
        g = tepe1(sw) + p["his_kirisik"] * tepe1(kr + 1e-12)
        ses_ekle(y, p["his_kat"] * rng.uniform(0.6, 1.0) * tepe1(g), ts)
        ts += p["his_ara"] * rng.uniform(0.7, 1.3)
    # bicak kiliftan kayar: titrek aralikli takil-kay darbeleri (fermuar/kazima dokusu) + az miktar celik rezonansi
    sn = n_(p["kazi_sure"])
    tt = t_(sn)
    sz = tumsek(sn, 0.6, 1.0, 0.8)
    darbe = np.zeros(sn)
    tk = 0.0
    while True:
        i = n_(tk)
        if i >= sn: break
        darbe[i] += sz[i] * rng.lognormal(0.0, 0.4)
        hiz = p["kazi_hiz"] * (0.6 + 0.4 * sz[i])
        tk += (1.0 / hiz) * (1 + p["kazi_titrek"] * rng.uniform(-1, 1))
    darbe += seyrek_darbe(sn, rng, p["kazi_yog"], sz) * 0.5
    puruz = konvol(darbe, tane(n_(0.002), rng, 0.00035))[:sn]
    kazi = bant(puruz + 0.3 * rng.standard_normal(sn) * sz, p["kazi_f1"], p["kazi_f2"])
    cf = p["kazi_cin_f"]
    mod = modal_ir(n_(0.12), [(cf, 1.0, p["kazi_tau"]), (cf * 1.48, 0.8, p["kazi_tau"] * 0.8), (cf * 1.93, 0.6, p["kazi_tau"] * 0.6),
                              (cf * 2.55, 0.45, p["kazi_tau"] * 0.45)])
    rez = konvol(kazi, mod)
    kazi = np.concatenate([tepe1(kazi) * (1 - p["kazi_rez"]), np.zeros(len(rez) - sn)]) + p["kazi_rez"] * tepe1(rez)
    ses_ekle(y, p["kazi_kat"] * tepe1(kazi), p["kazi_bas"])
    # kiliftan cikis: kisa parlak "cin" (+ tokanin ikinci kucuk sekmesi)
    cb = p["kazi_bas"] + p["kazi_sure"] * 0.85
    for kat, gec in ((1.0, 0.0), (p["cin2_kat"], p["cin2_gec"])):
        if kat <= 0: continue
        f = p["cin_f"] * rng.uniform(0.93, 1.07)
        # cok kismili, cabuk sonen cin (az kismili tiz ton "bip" sayiliyordu)
        h = modal_ir(n_(0.08), [(f * r, a, p["cin_tau"] * (1.0 / r) ** 0.8) for r, a in
                                ((1.0, 1.0), (1.37, 0.8), (1.92, 0.75), (2.41, 0.6), (2.93, 0.5), (3.52, 0.4), (4.27, 0.3))])
        c = konvol(rng.standard_normal(n_(0.0005)), h)
        c[:n_(0.001)] += 0.6 * rng.standard_normal(n_(0.001))
        ses_ekle(y, p["cin_kat"] * kat * tepe1(c), cb + gec)
    # sapi kavrama: avucun sapa yumusak, gurultulu tok carpmasi (sinusle davul gibi oluyordu)
    tn = n_(0.08)
    t2 = t_(tn)
    tut = svf(rng.standard_normal(tn), 700.0 * (1 + 1.5 * np.exp(-t2 / 0.004)), 0.9, "lp") * np.exp(-t2 / p["tut_tau"]) * np.minimum(1.0, t2 / 0.0015)
    ses_ekle(y, p["tut_kat"] * tepe1(tut), p["tut_bas"])
    y = doygun(y, p["surus"])
    return bitir(y, p["tepe_db"], giris_ms=1.0, cikis_ms=40.0)


TURLER = {"savur": savur, "et": et, "kemik": kemik, "duvar": duvar, "cek": cek}

# ---------------- taban tasarimlar ----------------
SAVUR_TABAN = dict(sure=0.32, hiz_tepe=0.43, hiz_a=1.3, hiz_d=1.3, taban=0.25, gecis=0.40, gecis_w=0.05,
                   f_min=500.0, f_tepe=2000.0, beta=0.9, doppler=0.2, q=1.4, pembe=0.8,
                   ust_oran=1.9, ust_q=1.6, ust_kat=0.15, cirp_hz=24.0, cirp=0.06,
                   govde_fc=240.0, govde_q=1.1, govde_kat=0.6, govde_us=1.2, govde_hp=120.0,
                   hava_fc=3000.0, hava_kat=0.06, hava_gecik=0.02, hava_yay=0.06, us=1.8, lp_son=4500.0, tepe_db=-3.0)

AGIR_TABAN = dict(SAVUR_TABAN, sure=0.5, hiz_tepe=0.47, hiz_a=1.4, hiz_d=1.1, taban=0.2, gecis=0.46, gecis_w=0.08,
                  f_min=220.0, f_tepe=1100.0, beta=1.0, doppler=0.18, q=1.3, pembe=0.7,
                  ust_oran=2.2, ust_q=1.4, ust_kat=0.25, cirp_hz=15.0, cirp=0.1,
                  govde_fc=240.0, govde_q=1.3, govde_kat=0.9, govde_us=1.1, govde_hp=130.0,
                  hava_fc=3000.0, hava_kat=0.12, hava_gecik=0.04, hava_yay=0.1, us=1.6, lp_son=6000.0,
                  son_hava_kat=0.22, son_hava_tepe=0.8)

ET_TABAN = dict(sure=0.42, tik_kat=0.55, tik_hp=2500.0, tik_tau=0.0012, kenar_f=2300.0, kenar_kat=0.25, kenar_tau=0.005,
                sap_kat=0.9, sap_f1=350.0, sap_f2=3500.0, sap_tau=0.012,
                tok_kat=0.0, tok_f=900.0, tok_q=2.0, tok_tau=0.02, tok_kayma=0.5,
                gum_kat=0.9, gum_fc=220.0, gum_kayma=0.0, gum_tau=0.05, gum_f=95.0, gum_q=1.5, gum_rez=0.5, gum_sin=0.0,
                islak_genel=1.0, islak_kat=0.6, islak_bas=0.006, islak_tau=0.09, islak_q=2.5, islak_fmin=400.0, islak_fmax=1300.0,
                rez_say=2, rez_adim=0.022, damla_say=12, kabarcik_say=90, kabarcik_kat=0.5, kab_fmin=600.0, kab_fmax=3000.0,
                cirp_kat=0.0, cirp_say=6, cirp_lmin=0.015, cirp_lmax=0.055, cirp_bosluk=0.02, cirp_q=5.0,
                serp_kat=0.0, serp_yog=500.0, serp_tau=0.07, serp_fmin=1000.0, serp_fmax=5000.0,
                kum_kat=0.15, kum_yog=900.0, kum_tau=0.05, surus=1.8, cikis_ms=40.0, tepe_db=-1.0)

KEMIK_TABAN = dict(ET_TABAN, sure=0.52, gum_fc=200.0, gum_tau=0.06, gum_kat=1.0,
                   catir_kat=0.9, catir_say=60, catir_bas=0.003, catir_tau=0.05, catir_fmin=2000.0, catir_fmax=6000.0,
                   krak_f=1700.0, ana_krak_kat=1.0, ana_krak_gecik=0.004,
                   ezil_kat=0.35, ezil_yog=700.0, ezil_tau=0.08, islak_kat=0.45)

DUVAR_TABAN = dict(sure=0.5, f0=760.0, oranlar=[1.0, 1.47, 2.09, 2.76, 3.39, 4.12, 5.40, 6.27, 7.51, 8.93],
                   ayrik=0.006, tau0=0.075, tau_us=0.9, genlik_us=0.35, uyari_ms=0.6, metal_kat=1.0,
                   tik_kat=0.5, gum_kat=0.55, gum_f0=190.0, gum_f1=85.0, gum_tau=0.03,
                   sur_kat=0.3, sur_bas=0.015, sur_sure=0.14, sur_f1=1800.0, sur_f2=7000.0, sur_yog=2500.0,
                   kirinti_say=6, kirinti_kat=0.18, surus=1.2, cikis_ms=40.0, tepe_db=-1.0)

CEK_TABAN = dict(sure=0.52, his_say=3, his_uzun=0.08, his_ara=0.06, his_fc=1600.0, his_q=0.6, his_yog=300.0, his_kirisik=0.3, his_kat=0.7,
                 his_tit=0.6, his_tit_hz=60.0,
                 kazi_bas=0.15, kazi_sure=0.15, kazi_hiz=250.0, kazi_titrek=0.3, kazi_yog=300.0, kazi_f1=1000.0, kazi_f2=8000.0,
                 kazi_cin_f=2900.0, kazi_tau=0.012,
                 kazi_rez=0.2, kazi_kat=0.8, cin_f=3600.0, cin_tau=0.012, cin_kat=0.5, cin2_kat=0.4, cin2_gec=0.035,
                 tut_bas=0.36, tut_tau=0.012, tut_kat=0.5, surus=0.0, tepe_db=-6.0)

# ---------------- secilen son klipler (aday_ara.py bu blogu yeniden yazar) ----------------
# SECIM BASLA
SECIM = {
    "balta_savur_1": ("savur", {'sure': 0.32729219941220045, 'hiz_tepe': 0.4194688047375646, 'hiz_a': 1.270160242336226, 'hiz_d': 1.1807010950653567, 'taban': 0.25, 'gecis': 0.40793606383305914, 'gecis_w': 0.05573486012561316, 'f_min': 466.9657576778015, 'f_tepe': 2166.4318254342174, 'beta': 0.9, 'doppler': 0.24987065997560443, 'q': 1.3683488455313335, 'pembe': 0.7153882075256579, 'ust_oran': 1.9, 'ust_q': 1.6, 'ust_kat': 0.14002004171418347, 'cirp_hz': 22.6579798930774, 'cirp': 0.04456179879374801, 'govde_fc': 228.10914544959866, 'govde_q': 1.1, 'govde_kat': 0.6376361625291345, 'govde_us': 1.2, 'govde_hp': 120.0, 'hava_fc': 3000.0, 'hava_kat': 0.05885030005298849, 'hava_gecik': 0.02, 'hava_yay': 0.06, 'us': 1.6401414357626516, 'lp_son': 4569.030164225089, 'tepe_db': -3.0}, 42102),
    "balta_savur_2": ("savur", {'sure': 0.2975491950683322, 'hiz_tepe': 0.38784264093466314, 'hiz_a': 1.3586557023349934, 'hiz_d': 1.491560572037313, 'taban': 0.25, 'gecis': 0.3721549666552131, 'gecis_w': 0.05593303957730488, 'f_min': 589.683681088864, 'f_tepe': 2554.9536951738896, 'beta': 0.9, 'doppler': 0.20569938054446468, 'q': 1.3651895222626167, 'pembe': 0.6832685921471402, 'ust_oran': 1.9, 'ust_q': 1.6, 'ust_kat': 0.14495134077444677, 'cirp_hz': 26.908983916898435, 'cirp': 0.044782633170076434, 'govde_fc': 242.61243565470102, 'govde_q': 1.1, 'govde_kat': 0.7179131211043532, 'govde_us': 1.2, 'govde_hp': 120.0, 'hava_fc': 3000.0, 'hava_kat': 0.05892524274976281, 'hava_gecik': 0.02, 'hava_yay': 0.06, 'us': 1.8392995444954265, 'lp_son': 4152.392276354598, 'tepe_db': -3.0}, 44700),
    "balta_savur_3": ("savur", {'sure': 0.3696786653983104, 'hiz_tepe': 0.46145560189388213, 'hiz_a': 1.1214851763028943, 'hiz_d': 1.191746326032667, 'taban': 0.25, 'gecis': 0.4131673181701033, 'gecis_w': 0.05127950909418752, 'f_min': 371.9718536104429, 'f_tepe': 1908.5431685993904, 'beta': 0.9, 'doppler': 0.24829956269408993, 'q': 1.395458885207244, 'pembe': 0.9315414480633288, 'ust_oran': 1.9, 'ust_q': 1.6, 'ust_kat': 0.12685117911825558, 'cirp_hz': 23.14687619511571, 'cirp': 0.054648370170123035, 'govde_fc': 218.81109887693248, 'govde_q': 1.1, 'govde_kat': 0.49378375504459027, 'govde_us': 1.2, 'govde_hp': 120.0, 'hava_fc': 3000.0, 'hava_kat': 0.07349199818059952, 'hava_gecik': 0.02, 'hava_yay': 0.06, 'us': 1.7372516358500099, 'lp_son': 4368.631846377345, 'tepe_db': -3.0}, 46402),
    "balta_agir_savur": ("savur", {'sure': 0.5026251653958776, 'hiz_tepe': 0.4644897941571309, 'hiz_a': 1.3939825754240163, 'hiz_d': 1.1728409297634825, 'taban': 0.2, 'gecis': 0.44350796698469935, 'gecis_w': 0.0939308681047009, 'f_min': 251.80616592811248, 'f_tepe': 1089.3744619924184, 'beta': 1.0, 'doppler': 0.17345869374045636, 'q': 1.3993121810491358, 'pembe': 0.6182091212246054, 'ust_oran': 2.2, 'ust_q': 1.4, 'ust_kat': 0.3000024660932328, 'cirp_hz': 17.450204641064083, 'cirp': 0.11006574012775626, 'govde_fc': 223.42136974009122, 'govde_q': 1.3, 'govde_kat': 1.1071244844742074, 'govde_us': 1.1, 'govde_hp': 130.0, 'hava_fc': 3000.0, 'hava_kat': 0.1051239422619683, 'hava_gecik': 0.04, 'hava_yay': 0.1, 'us': 1.5086164861447946, 'lp_son': 5823.340322411428, 'tepe_db': -3.0, 'son_hava_kat': 0.22, 'son_hava_tepe': 0.8}, 48200),
    "balta_et_1": ("et", {'sure': 0.44, 'tik_kat': 0.6745, 'tik_hp': 2700.5525, 'tik_tau': 0.0016, 'kenar_f': 2839.4243, 'kenar_kat': 0.103, 'kenar_tau': 0.0048, 'sap_kat': 1.241879345125939, 'sap_f1': 282.2984, 'sap_f2': 3894.4891, 'sap_tau': 0.0262, 'tok_kat': 1.3703892288172212, 'tok_f': 565.1105, 'tok_q': 2.3355, 'tok_tau': 0.0395, 'tok_kayma': 1.3558, 'gum_kat': 0.47844092200370614, 'gum_fc': 152.7059, 'gum_kayma': 2.7776, 'gum_tau': 0.0433, 'gum_f': 96.0434, 'gum_q': 1.2421, 'gum_rez': 0.6763, 'gum_sin': 0.0, 'islak_genel': 0.9862640552863179, 'islak_kat': 0.2514, 'islak_bas': 0.005897085145046408, 'islak_tau': 0.1739, 'islak_q': 2.3785, 'islak_fmin': 282.5293, 'islak_fmax': 1031.5254, 'rez_say': 2, 'rez_adim': 0.022, 'damla_say': 12, 'kabarcik_say': 21, 'kabarcik_kat': 0.6369, 'kab_fmin': 334.9797, 'kab_fmax': 2485.1491, 'cirp_kat': 0.2344, 'cirp_say': 4, 'cirp_lmin': 0.0157, 'cirp_lmax': 0.0835, 'cirp_bosluk': 0.0131, 'cirp_q': 4.8338, 'serp_kat': 0.2043, 'serp_yog': 228.0536, 'serp_tau': 0.0788, 'serp_fmin': 1443.1727, 'serp_fmax': 2459.4049, 'kum_kat': 0.046150814943407344, 'kum_yog': 900.0, 'kum_tau': 0.0864, 'surus': 1.2535440248872525, 'cikis_ms': 40.0, 'tepe_db': -1.0}, 4001),
    "balta_et_2": ("et", {'sure': 0.43162747714046956, 'tik_kat': 0.5497054985325663, 'tik_hp': 2700.5525, 'tik_tau': 0.0016, 'kenar_f': 2615.726176648014, 'kenar_kat': 0.10219670031981619, 'kenar_tau': 0.0048, 'sap_kat': 1.1225841728782298, 'sap_f1': 323.9213618025472, 'sap_f2': 3733.8647921254505, 'sap_tau': 0.027723803976557975, 'tok_kat': 0.8984311013620501, 'tok_f': 565.1105, 'tok_q': 2.3355, 'tok_tau': 0.0395, 'tok_kayma': 1.3558, 'gum_kat': 0.7004638750325312, 'gum_fc': 164.66331255215113, 'gum_kayma': 2.7776, 'gum_tau': 0.03805353224535649, 'gum_f': 105.67249953970563, 'gum_q': 1.2421, 'gum_rez': 0.791150878730567, 'gum_sin': 0.0, 'islak_genel': 0.9934050651015195, 'islak_kat': 0.20664892767780807, 'islak_bas': 0.0052403189731115, 'islak_tau': 0.1884683310893318, 'islak_q': 2.5395675915015503, 'islak_fmin': 282.5293, 'islak_fmax': 1031.5254, 'rez_say': 2, 'rez_adim': 0.022, 'damla_say': 12, 'kabarcik_say': 23, 'kabarcik_kat': 0.841212906664386, 'kab_fmin': 334.9797, 'kab_fmax': 2485.1491, 'cirp_kat': 0.2344, 'cirp_say': 4, 'cirp_lmin': 0.0157, 'cirp_lmax': 0.0835, 'cirp_bosluk': 0.0131, 'cirp_q': 4.8338, 'serp_kat': 0.2043, 'serp_yog': 228.0536, 'serp_tau': 0.0788, 'serp_fmin': 1443.1727, 'serp_fmax': 2459.4049, 'kum_kat': 0.09704398797840713, 'kum_yog': 900.0, 'kum_tau': 0.0864, 'surus': 1.293672477647447, 'cikis_ms': 40.0, 'tepe_db': -1.0}, 20502),
    "balta_et_3": ("et", {'sure': 0.43833798583009786, 'tik_kat': 0.6948362228552414, 'tik_hp': 2700.5525, 'tik_tau': 0.0016, 'kenar_f': 2979.5713566253917, 'kenar_kat': 0.08199314305828072, 'kenar_tau': 0.0048, 'sap_kat': 1.1000791277076838, 'sap_f1': 272.9397806428677, 'sap_f2': 4226.468871257155, 'sap_tau': 0.031067197501532202, 'tok_kat': 0.9719641023250989, 'tok_f': 565.1105, 'tok_q': 2.3355, 'tok_tau': 0.0395, 'tok_kayma': 1.3558, 'gum_kat': 0.7601721717768257, 'gum_fc': 168.90390655320505, 'gum_kayma': 2.7776, 'gum_tau': 0.037583119456689615, 'gum_f': 101.52537775635079, 'gum_q': 1.2421, 'gum_rez': 0.6145417258667869, 'gum_sin': 0.0, 'islak_genel': 0.5461801963085583, 'islak_kat': 0.2409795922549201, 'islak_bas': 0.010798006583729541, 'islak_tau': 0.1835202236722634, 'islak_q': 2.45480848850442, 'islak_fmin': 282.5293, 'islak_fmax': 1031.5254, 'rez_say': 2, 'rez_adim': 0.022, 'damla_say': 12, 'kabarcik_say': 17, 'kabarcik_kat': 0.7698427241286978, 'kab_fmin': 334.9797, 'kab_fmax': 2485.1491, 'cirp_kat': 0.2344, 'cirp_say': 4, 'cirp_lmin': 0.0157, 'cirp_lmax': 0.0835, 'cirp_bosluk': 0.0131, 'cirp_q': 4.8338, 'serp_kat': 0.2043, 'serp_yog': 228.0536, 'serp_tau': 0.0788, 'serp_fmin': 1443.1727, 'serp_fmax': 2459.4049, 'kum_kat': 0.237583127318631, 'kum_yog': 900.0, 'kum_tau': 0.0864, 'surus': 1.4165706772538245, 'cikis_ms': 40.0, 'tepe_db': -1.0}, 30901),
    "balta_kemik": ("kemik", {'sure': 0.45, 'tik_kat': 0.7294263397011338, 'tik_hp': 2700.5525, 'tik_tau': 0.0016, 'kenar_f': 2839.4243, 'kenar_kat': 0.103, 'kenar_tau': 0.0048, 'sap_kat': 1.1002457451828238, 'sap_f1': 282.2984, 'sap_f2': 3894.4891, 'sap_tau': 0.0262, 'tok_kat': 0.8023949163209094, 'tok_f': 565.1105, 'tok_q': 2.3355, 'tok_tau': 0.0395, 'tok_kayma': 1.3558, 'gum_kat': 0.6857734685417911, 'gum_fc': 152.7059, 'gum_kayma': 2.7776, 'gum_tau': 0.04111650554598744, 'gum_f': 96.0434, 'gum_q': 1.2421, 'gum_rez': 0.7529783431534622, 'gum_sin': 0.0, 'islak_genel': 0.6441784044484034, 'islak_kat': 0.2736682297979909, 'islak_bas': 0.0059, 'islak_tau': 0.1739, 'islak_q': 2.3785, 'islak_fmin': 282.5293, 'islak_fmax': 1031.5254, 'rez_say': 2, 'rez_adim': 0.022, 'damla_say': 12, 'kabarcik_say': 21, 'kabarcik_kat': 0.8127993551788072, 'kab_fmin': 334.9797, 'kab_fmax': 2485.1491, 'cirp_kat': 0.2344, 'cirp_say': 4, 'cirp_lmin': 0.0157, 'cirp_lmax': 0.0835, 'cirp_bosluk': 0.0131, 'cirp_q': 4.8338, 'serp_kat': 0.2546472186613968, 'serp_yog': 228.0536, 'serp_tau': 0.0788, 'serp_fmin': 1443.1727, 'serp_fmax': 5531.098316045571, 'kum_kat': 0.0462, 'kum_yog': 900.0, 'kum_tau': 0.0864, 'surus': 2.16873807088512, 'cikis_ms': 40.0, 'tepe_db': -1.0, 'catir_kat': 0.705308422079269, 'catir_say': 95, 'catir_bas': 0.003, 'catir_tau': 0.07238368231560627, 'catir_fmin': 2314.707976120042, 'catir_fmax': 6863.090560054699, 'krak_f': 1842.0195564977876, 'ana_krak_kat': 0.6149517085828377, 'ana_krak_gecik': 0.011946176724688912, 'ezil_kat': 0.5757157664714772, 'ezil_yog': 343.1654345209587, 'ezil_tau': 0.05899895410039909}, 62500),
    "balta_duvar_1": ("duvar", {'sure': 0.5, 'f0': 743.9515779626927, 'oranlar': [1.0, 1.47, 2.09, 2.76, 3.39, 4.12, 5.4, 6.27, 7.51, 8.93], 'ayrik': 0.005483777924715424, 'tau0': 0.07784219904232238, 'tau_us': 0.9049717903825386, 'genlik_us': 0.40144912457631526, 'uyari_ms': 0.6, 'metal_kat': 1.0402225563068108, 'tik_kat': 0.4129558143812615, 'gum_kat': 0.5237379250749651, 'gum_f0': 190.0, 'gum_f1': 85.0, 'gum_tau': 0.03, 'sur_kat': 0.317020664939653, 'sur_bas': 0.015, 'sur_sure': 0.1554815577720563, 'sur_f1': 1800.0, 'sur_f2': 7000.0, 'sur_yog': 2500.0, 'kirinti_say': 6, 'kirinti_kat': 0.16099251301688855, 'surus': 0.9996838313983283, 'cikis_ms': 40.0, 'tepe_db': -1.0}, 64100),
    "balta_duvar_2": ("duvar", {'sure': 0.5, 'f0': 1120.0, 'oranlar': [1.0, 1.59, 2.14, 2.65, 3.16, 3.6, 4.06, 4.65, 5.4], 'ayrik': 0.006, 'tau0': 0.06, 'tau_us': 0.9, 'genlik_us': 0.35, 'uyari_ms': 0.6, 'metal_kat': 1.0, 'tik_kat': 0.5, 'gum_kat': 0.55, 'gum_f0': 190.0, 'gum_f1': 85.0, 'gum_tau': 0.03, 'sur_kat': 0.2, 'sur_bas': 0.015, 'sur_sure': 0.14, 'sur_f1': 1800.0, 'sur_f2': 7000.0, 'sur_yog': 2500.0, 'kirinti_say': 6, 'kirinti_kat': 0.18, 'surus': 1.2, 'cikis_ms': 40.0, 'tepe_db': -1.0}, 66000),
    "balta_cek": ("cek", {'sure': 0.5616319187438898, 'his_say': 3, 'his_uzun': 0.08989579108592508, 'his_ara': 0.04144840277969574, 'his_fc': 789.4277561501551, 'his_q': 0.9071889309364449, 'his_yog': 98.31685364920598, 'his_kirisik': 0.38520045361606636, 'his_kat': 0.35, 'his_tit': 0.26802529650816415, 'his_tit_hz': 11.844590993295043, 'kazi_bas': 0.15042839787344536, 'kazi_sure': 0.18589457773283571, 'kazi_hiz': 427.24656461757337, 'kazi_titrek': 0.8864833834307901, 'kazi_yog': 156.48745552562846, 'kazi_f1': 1674.1766833029203, 'kazi_f2': 6573.84076146306, 'kazi_cin_f': 2084.4898227410185, 'kazi_tau': 0.005817812265925473, 'kazi_rez': 0.05438559313219496, 'kazi_kat': 0.7112280382290902, 'cin_f': 2990.8611911124826, 'cin_tau': 0.008011319421712002, 'cin_kat': 0.39305450114395685, 'cin2_kat': 0.24597226789269339, 'cin2_gec': 0.02120374721267066, 'tut_bas': 0.36, 'tut_tau': 0.018066505007815974, 'tut_kat': 0.3, 'surus': 0.0, 'tepe_db': -6.0}, 68701),
}
# SECIM BITTI


def uret(ad, tur=None, p=None, aday=None):
    if tur is None:
        tur, p, aday = SECIM[ad]
    rng = np.random.default_rng(tohum(ad, aday))
    return TURLER[tur](p, rng)


def wav_yaz(yol, y):
    pcm = np.round(np.clip(y, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    return pcm


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    cikti = sys.argv[1] if len(sys.argv) > 1 else os.path.join(KLASOR, "son")
    os.makedirs(cikti, exist_ok=True)
    for ad in SECIM:
        y = uret(ad)
        pcm = wav_yaz(os.path.join(cikti, ad + ".wav"), y)
        tepe = np.max(np.abs(pcm)) / 32768.0
        rms = math.sqrt(float(np.mean((pcm / 32768.0) ** 2)))
        print(json.dumps({"ad": ad, "sure_s": round(len(pcm) / SR, 3), "tepe_db": round(20 * math.log10(tepe), 2),
                          "rms_db": round(20 * math.log10(rms), 2), "son_ornek": int(pcm[-1]), "ilk_ornek": int(pcm[0])}))
