# -*- coding: utf-8 -*-
# 12.12 oyuncu nefesi: 79 seslendirmesiz (ses telleri titremeyen, yalniz hava) nefes klibi + nefes_tablo.txt uretir.
# Yalniz numpy; hicbir ses dosyasi okunmaz (A16). Prototip: scratch wf2\proto\nefes_lib.py + nefes_uret4.py.
#   python -I nefes_uret.py <hedef kok> <rapor>
#   <hedef kok> : proje koku; Assets\Resources\Nefes altina yazar (ilk calistirma scratch koke, Unity kapaliyken projeye)
#   <rapor>     : uretim.txt + eski\ (uzerine yazilan eski wav'ler)
# Sentez: kare basina karmasik Gauss STFT (1024 / 256, periyodik Hann), sablon (dB) + merkez hedefli egim, kemer zarf.
# Ayni ad + deneme hep ayni sesi verir (crc32 tohum). SES DINLENMEDI.
import os, sys, math, re, uuid, wave, zlib, shutil
import numpy as np

SR = 44100
NFFT, HOP = 1024, 256
F = np.fft.rfftfreq(NFFT, 1 / SR)
LF2 = np.log2(np.maximum(F, 1.0))
# egim bicimi: 1 kHz pivot, 300 Hz altinda ve 4 kHz ustunde duz. Koyulasma bas gurultu eklemesin (A9), parlaklik
# 10 kHz ustune tasmasin (A10); cozucu da ayni bicimi kullanir, merkez hedefi degismez
X1K = np.clip(LF2 - math.log2(1000.0), math.log2(0.3), math.log2(4.0))
CB = (F >= 100) & (F <= 7500)              # merkez bandi (FLEURS olcumuyle ayni)
TEPE_DBFS = -3.0                            # ornek tepesi siniri
TON_SINIR = 10.0                            # resmi ton_olc kapisi 11; uretici 10'da yeniden zar atar
KIRP_SINIR = 0.001                          # tanh devreye giren ornek orani en cok %0.1
DENEME = 8
KUYRUK = 0.15                               # son10: tepeden sonra zarfin %15'e indigi son an

# sablonlar (dB, f'ye gore). agiz: FLEURS 1/3 oktav profiline uydurma (rms 1.1 dB); digerleri cikarim
SABLON = dict(
    agiz=dict(lf_c=312, lf_s=4.3, hf_c=316, hf_s=4.9, plat=3.93, bumps=[(1593, 11.2, 0.345)]),
    agiz_ver=dict(lf_c=200, lf_s=4.0, hf_c=316, hf_s=5.4, plat=3.9, bumps=[(1450, 9.5, 0.36), (620, 4.0, 0.35)]),
    burun=dict(lf_c=280, lf_s=6.0, hf_c=316, hf_s=5.0, plat=3.6, bumps=[(1050, 8.0, 0.40), (2000, -4.0, 0.20)], hiss=(3300, 0.50), lp=6000),
    dudak=dict(lf_c=260, lf_s=5.0, hf_c=316, hf_s=3.2, plat=4.3, bumps=[(1700, 8.0, 0.40), (3600, 6.5, 0.55)]),
)

# tarif: sablon, a, b (kemer), mz (merkez bas/orta/son Hz), k (akis baglantisi), cp (cirpinti dB, lo, hi Hz), gogus, tau (kuyruk sn)
TARIF = {
    "burun_al":   dict(sab="burun",    a=(.40, .60), b=(.38, .55), mz=(1300, 1250, 1100), k=.20, cp=(.7, 3, 9),   gogus=0.0, tau=(.07, .10), hiss=(-12, -5), on=(.03, .05)),
    "burun_ver":  dict(sab="burun",    a=(.20, .32), b=(.65, .95), mz=(1050, 900, 750),   k=.20, cp=(.7, 3, 9),   gogus=0.0, tau=(.12, .18), hiss=(-16, -9), on=(.02, .04)),
    "kosu_al":    dict(sab="agiz",     a=(.28, .40), b=(.40, .55), mz=(1750, 1550, 1250), k=.30, cp=(1.2, 5, 12), gogus=0.0, tau=(.035, .05)),
    "agiz_al":    dict(sab="agiz",     a=(.22, .40), b=(.32, .50), mz=(1610, 1361, 1082), k=.20, cp=(.8, 4, 10),  gogus=0.0, tau=(.04, .07)),
    "kosu_ver":   dict(sab="agiz_ver", a=(.14, .22), b=(.60, .85), mz=(1600, 1250, 950),  k=.30, cp=(1.2, 5, 12), gogus=.30, tau=(.06, .09)),
    "agiz_ver":   dict(sab="agiz_ver", a=(.18, .28), b=(.60, .90), mz=(1400, 1100, 850),  k=.25, cp=(.8, 4, 10),  gogus=.25, tau=(.10, .15)),
    "solu_al":    dict(sab="agiz",     a=(.25, .40), b=(.40, .65), mz=(2000, 1800, 1450), k=.40, cp=(2.5, 7, 16), gogus=0.0, tau=(.025, .04)),
    "agir_al":    dict(sab="agiz",     a=(.30, .45), b=(.40, .60), mz=(1900, 1650, 1300), k=.35, cp=(1.8, 6, 14), gogus=0.0, tau=(.03, .05)),
    "solu_ver":   dict(sab="agiz_ver", a=(.12, .20), b=(.60, .90), mz=(1750, 1400, 1000), k=.40, cp=(2.5, 7, 16), gogus=.40, tau=(.05, .08), takilma=.30, bolunme=.15),
    "agir_ver":   dict(sab="agiz_ver", a=(.12, .20), b=(.65, .95), mz=(1650, 1300, 950),  k=.35, cp=(1.8, 6, 14), gogus=.45, tau=(.06, .10), takilma=.20),
    "tukenis":    dict(sab="agiz",     a=(.40, .45), b=(.95, 1.10), mz=(950, 1450, 2000), k=.30, cp=(1.8, 6, 14), gogus=0.0, tau=(.035, .05),
                       lf_kes=(350, 6.0)),
    "irkilme":    dict(sab="agiz",     a=(.40, .47), b=(.85, 1.20), mz=(1000, 1500, 2050), k=.30, cp=(1.5, 6, 14), gogus=0.0, tau=(.025, .035),
                       lf_kes=(350, 6.0)),
    "of":         dict(sab="agiz_ver", a=(.06, .10), b=(1.2, 1.6), mz=(1800, 1300, 900),  k=.30, cp=(1.5, 6, 14), gogus=.50, tau=(.05, .07), on=(.003, .006)),
    "titrek":     dict(sab="agiz_ver", a=(.18, .25), b=(.80, 1.00), mz=(1400, 1100, 850), k=.25, cp=(1.0, 4, 10), gogus=.30, tau=(.10, .14), titreme=True),
    "tut":        dict(sab="agiz",     a=(.40, .55), b=(.30, .45), mz=(1350, 1450, 1550), k=.25, cp=(1.0, 5, 12), gogus=0.0, sert_son=True),
    "birak":      dict(sab="dudak",    a=(.20, .26), b=(.38, .50), mz=(2300, 2000, 1700), k=.15, cp=(.6, 3, 8),   gogus=.25, tau=(.08, .12)),
    "efor_al":    dict(sab="agiz",     a=(.45, .53), b=(.40, .50), mz=(1300, 1700, 2000), k=.30, cp=(1.0, 5, 12), gogus=0.0, sert_son=True),
    "efor_hafif": dict(sab="dudak",    a=(.10, .16), b=(1.0, 1.4), mz=(2400, 1800, 1300), k=.30, cp=(1.0, 5, 12), gogus=.40, tau=(.04, .06), on=(.003, .006)),
    "efor_agir":  dict(sab="dudak",    a=(.08, .14), b=(1.1, 1.5), mz=(2300, 1700, 1200), k=.30, cp=(1.2, 5, 12), gogus=.55, tau=(.06, .09), on=(.003, .006)),
}
# 8.3'ten sapmalar (kapilar icin): efor gogus .5/1.0 -> .40/.55 ve of .6 -> .5 (<300 Hz payi -5'i asiyordu, A9; ses_incele payi A2),
# birak gogus 0 -> .25 (veris -12'den aciktaydi, A9); tukenis / irkilme / efor_al a-b araliginin hizli atakli ucu (A6);
# tukenis / irkilme 350 Hz alti ek 6 dB/oktav kesim (koyu baslangicta <300 Hz -10'u asiyordu, A9)

# kova: (ad, [(adet, cekirdek alt, ust, tarif), ...] alt araliklar, etkin dB). cekirdek = son10 - on (sn); varyant i kendi diliminden
KOVALAR = [
    ("l1_al",      [(6, .60, 1.20, "burun_al")], -20.0),
    ("l1_ver",     [(6, .80, 1.60, "burun_ver")], -20.0),
    ("l2_al",      [(6, .40, .80, ["kosu_al"] * 3 + ["agiz_al"] * 3)], -20.0),
    ("l2_ver",     [(6, .45, .95, ["kosu_ver"] * 3 + ["agiz_ver"] * 3)], -20.0),
    ("l3_al",      [(8, .26, .48, ["solu_al"] * 4 + ["agir_al"] * 4)], -20.0),
    ("l3_ver",     [(8, .30, .58, ["solu_ver"] * 4 + ["agir_ver"] * 4)], -20.0),
    ("yakala",     [(4, .36, .52, "yakala")], -20.0),          # parca araliklarinin toplami en cok 0.52
    ("tukenis",    [(3, .32, .46, "tukenis")], -20.0),         # tarif -19
    ("irkilme",    [(3, .22, .34, "irkilme")], -20.5),         # tarif -19
    ("of",         [(3, .14, .24, "of")], -21.0),              # tarif -19: kisa sivri patlamada -3 dBFS / %0.1 tanh ile tutmuyor
    ("rahatlama",  [(3, .75, 1.00, "rahatlama")], -20.0),      # cekirdek araligi: icine cekis parcasi
    ("titrek",     [(3, .90, 1.50, "titrek")], -21.5),         # tarif -20: titreme tepeleri yuzunden
    ("tut",        [(1, .17, .21, "tut"), (2, .26, .38, "tut")], -21.0),   # 1: balta atisi (Al 1.28 -> Tut 1.50) penceresine sigar
    ("birak",      [(2, .50, .65, "birak"), (2, .85, 1.05, "birak")], -20.0),
    ("efor_al",    [(3, .16, .26, "efor_al")], -19.0),
    ("efor_hafif", [(6, .10, .18, "efor_hafif")], -21.5),      # tarif -18 (A3 ile celisiyor; fark tabloda etkin_db)
    ("efor_agir",  [(4, .20, .32, "efor_agir")], -21.0),       # tarif -18
]
# tarifteki (sentez belgesi 8.3) etkin hedefi; -3 dBFS tepe + %0.1 tanh (A3) ile tutmayan sivri kovalar yukarida dusuruldu
TARIF_ETKIN = {"tukenis": -19.0, "irkilme": -19.0, "of": -19.0, "titrek": -20.0, "efor_hafif": -18.0, "efor_agir": -18.0}
ICE = {"l1_al", "l2_al", "l3_al", "yakala", "tukenis", "irkilme", "tut", "efor_al"}
DISA = {"l1_ver", "l2_ver", "l3_ver", "titrek", "birak", "of", "efor_hafif", "efor_agir"}
BILESIK = {"rahatlama"}

META_SABLON = ("fileFormatVersion: 2\nguid: %s\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n"
               "    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 1\n"
               "    quality: 1\n    conversionMode: 0\n    preloadAudioData: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n"
               "  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
KLASOR_META = ("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n"
               "  assetBundleName: \n  assetBundleVariant: \n")
METIN_META = ("fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n"
              "  assetBundleVariant: \n")


# ---------------------------------------------------------------- pencere / yumusatma (sin / cos yalniz burada)
def hann_periyodik(n):
    return np.hanning(n + 1)[:-1]


def giris_yumusat(t, on, e0):
    # on'dan onceki yumusak acilis (yarim kosinus)
    return e0 * 0.5 * (1 - np.cos(np.pi * np.clip(t / max(on, 1e-3), 0, 1)))


def son_yumusat(y, sure):
    u = int(sure * SR)
    if u > 0:
        y[-u:] *= np.linspace(1, 0, u)
    return y


def bas_yumusat(y, sure):
    u = int(sure * SR)
    if u > 0:
        y[:u] *= np.linspace(0, 1, u)
    return y


# ---------------------------------------------------------------- spektrum sablonu ve egim cozucu
def sablon_db(ad, warp=1.0, hiss_db=-10.0):
    s = SABLON[ad]
    lf = LF2 - math.log2(warp)
    L = -s["lf_s"] * np.maximum(0, math.log2(s["lf_c"]) - lf)
    hf = np.maximum(0, lf - math.log2(s["hf_c"]))
    L = L - s["hf_s"] * np.minimum(hf, s["plat"]) - 3.0 * np.maximum(0, hf - s["plat"])
    for c, g, w in s["bumps"]:
        L = L + g * np.exp(-0.5 * ((lf - math.log2(c)) / w) ** 2)
    if "hiss" in s:
        c, w = s["hiss"]
        L = L + hiss_db * np.exp(-0.5 * ((lf - math.log2(c)) / w) ** 2)
    if "lp" in s:
        L = L - 10 * np.maximum(0, LF2 - math.log2(s["lp"]))
    L = L - 12 * np.maximum(0, LF2 - math.log2(10000)) - 24 * np.maximum(0, math.log2(70) - LF2)
    L = L - 12 * np.maximum(0, LF2 - math.log2(7000))           # ek tiz egimi: >10 kHz payi -18 dB alti (A10)
    return L


TILT = np.linspace(-14, 10, 97)
_EGIM = TILT[:, None] * X1K[None, CB]


def egim_icin(L, hedef):
    # 100-7500 Hz guc merkezini hedefe getiren egim (dB/oktav, 1 kHz pivot)
    P = 10 ** ((L[CB][None, :] + _EGIM) / 10)
    c = (P * F[CB]).sum(axis=1) / P.sum(axis=1)
    return float(np.interp(hedef, c, TILT))


def yumusak_gurultu(rng, n, kesim_hz, fs):
    # Gauss suzgecli beyaz gurultu, beklenen std 1 (kisa kliplerde kendi std'sine bolmek patlatiyordu)
    sig = max(fs / (2 * math.pi * max(kesim_hz, 1e-3)), 1e-3)
    pay = int(4 * sig) + 2
    z = rng.standard_normal(n + 2 * pay)
    k = np.arange(-pay, pay + 1)
    g = np.exp(-0.5 * (k / sig) ** 2)
    g /= math.sqrt(float((g ** 2).sum()))
    return np.convolve(z, g, mode="valid")[:n]


def bant_gurultu(rng, n, lo, hi):
    X = np.fft.rfft(rng.standard_normal(n))
    f = np.fft.rfftfreq(n, 1 / SR)
    X[(f < lo) | (f > hi)] = 0
    y = np.fft.irfft(X, n)
    return y / (y.std() + 1e-12)


def sentez(n, L_kare, rng):
    win = hann_periyodik(NFFT)
    nfr = (n + NFFT) // HOP + 2
    y = np.zeros(nfr * HOP + NFFT)
    for k in range(nfr):
        tc = (k * HOP + NFFT / 2 - NFFT) / SR
        A = 10 ** (L_kare(min(max(tc, 0.0), n / SR)) / 20)
        Z = (rng.standard_normal(len(F)) + 1j * rng.standard_normal(len(F))) * A
        y[k * HOP:k * HOP + NFFT] += np.fft.irfft(Z, NFFT) * win
    return y[NFFT:NFFT + n] / math.sqrt(1.5)


def kemer(u, a, b):
    u = np.clip(u, 1e-6, 1 - 1e-6)
    e = u ** a * (1 - u) ** b
    return e / (((a / (a + b)) ** a) * ((b / (a + b)) ** b))


def u15_bul(a, b):
    # tepeden sonra kemerin %15'e indigi u (son10 = on + u15 * etkin)
    lo, hi = a / (a + b), 1 - 1e-9
    for _ in range(60):
        m = 0.5 * (lo + hi)
        if float(kemer(np.array([m]), a, b)[0]) >= KUYRUK:
            lo = m
        else:
            hi = m
    return lo


def nefes(rng, sablon, cekirdek, a, b, merkezler, k_akis=0.25, warp=1.0, on=0.02, tau=0.06, cirpinti=(1.0, 4, 12),
          hiss=(-12, -4), sablon2=None, morph=None, gogus=0.0, sert_son=False, lf_kes=None):
    """tek nefes. cekirdek = istenen son10 - on (sn). merkezler = 100-7500 Hz guc merkezi hedefi (bas, orta, son).
    k_akis: akis sapmasi basina merkez artisi (akis artinca tiz artar). donus: ornekler + isaretler (sn)"""
    r = rng
    etkin = cekirdek / u15_bul(a, b)
    ip = on + etkin * a / (a + b)
    t15_tahmin = on + cekirdek
    n = int((t15_tahmin + 0.03) * SR) if sert_son else int((on + etkin + 3.6 * tau) * SR)
    t = np.arange(n) / SR
    u = (t - on) / etkin
    arch = np.where((u > 0) & (u < 1), kemer(u, a, b), 0.0)
    after = np.where((t > ip) & (arch >= KUYRUK))[0]
    t15 = t[after[-1]] if len(after) else on + etkin
    tk = 0.006 if sert_son else tau          # sert son: girtlak kapanir, nefes kesilir
    tail = np.where(t > t15, KUYRUK * np.exp(-(t - t15) / tk), 0.0)
    env = np.where(t <= t15, arch, tail)
    e0 = float(kemer(np.array([0.004]), a, b)[0])
    env = np.where(t < on, giris_yumusat(t, on, e0), env)
    fr_hz = SR / HOP
    nk = n // HOP + 4
    jt = yumusak_gurultu(r, nk, 1.5, fr_hz) * 0.05 + yumusak_gurultu(r, nk, 5.0, fr_hz) * 0.08   # merkez gezinmesi
    jw = yumusak_gurultu(r, nk, 1.5, fr_hz) * 0.04 + r.uniform(-0.08, 0.08)                     # agiz bicimi
    c0, c1, c2 = merkezler
    ic = (t > on) & (t < on + etkin)
    qm = float(env[ic].mean()) if ic.any() else 0.5
    cache = {}

    def L_kare(tc):
        k = min(int(tc * fr_hz), nk - 1)
        uu = (tc - on) / etkin
        uc = min(max(uu, 0.0), 1.0)
        hedef = c0 * (c1 / c0) ** (2 * uc) if uc < 0.5 else c1 * (c2 / c1) ** (2 * uc - 1)
        q = float(np.interp(tc, t, env))
        hedef *= (1 + k_akis * (q - qm))
        if uu > 1 or tc > t15:
            hedef *= 0.8 + 0.2 * min(q / KUYRUK, 1.0)       # akis olurken kuyruk koyulasir
        hedef *= 1 + jt[k]
        w = warp * (1 + jw[k])
        h = hiss[0] + (hiss[1] - hiss[0]) * min(q, 1.0)
        L = sablon_db(sablon, w, h)
        if sablon2 is not None:
            m = float(np.clip((uc - morph[0]) / (morph[1] - morph[0]), 0, 1))
            if m > 0:
                L = (1 - m) * L + m * sablon_db(sablon2, w, h)
        if lf_kes is not None:
            L = L - lf_kes[1] * np.maximum(0, math.log2(lf_kes[0]) - LF2)     # agizdan hizli cekiste gogus tinlamaz
        key = (round(hedef, -1), round(w, 3), round(h, 0), sablon2 is not None and round(uc, 2))
        if key not in cache:
            cache[key] = egim_icin(L, hedef)
        return L + cache[key] * X1K

    x = sentez(n, L_kare, r)
    d, lo, hi = cirpinti
    fl = 10 ** (d * bant_gurultu(r, n, lo, hi) / 20) if d > 0 else 1.0
    y = x * env * fl
    if gogus > 0:
        y = y + bant_gurultu(r, n, 90, 260) * env ** 2 * gogus * (np.std(x) + 1e-12)   # gogus bandi
    return y, dict(on=float(on), tepe=float(ip), son10=float(t15), n=n)


def koy(buf, x, t, g=1.0):
    i = int(round(t * SR))
    if i < 0:
        x = x[-i:]
        i = 0
    j = min(len(buf), i + len(x))
    if j > i:
        buf[i:j] += x[:j - i] * g


def dip(y, tc, gen, derin=0.92):
    t = np.arange(len(y)) / SR
    return y * (1 - derin * np.exp(-0.5 * ((t - tc) / gen) ** 2))


# ---------------------------------------------------------------- duzey (proje tanimi) ve yazici
def etkin_db(x):
    # 50 ms pencereler, en yuksek pencerenin %1'i ustu (ses_olc.py ile ayni)
    w = int(0.05 * SR)
    k = len(x) // w
    if k < 1:
        return 20 * math.log10(math.sqrt(float(np.mean(x ** 2))) + 1e-12)
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1))
    e = pr[pr > pr.max() * 0.01]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


def yumusak_kirp(y, s):
    e = 0.7 * s
    return np.where(np.abs(y) > e, np.sign(y) * (e + 0.3 * s * np.tanh((np.abs(y) - e) / (0.3 * s))), y)


def bitir(y, hedef):
    # 25 Hz alcak kesim (FFT genligi), DC, etkin hedef, -3 dBFS ustune yumusak tanh, 4 ms son yumusatma
    pay = 8192                                   # sifir dolgu: suzgec dairesel olarak sondan basa / bastan sona sizmasin
    n = len(y)
    X = np.fft.rfft(np.pad(y, (pay, pay)))
    f = np.fft.rfftfreq(n + 2 * pay, 1 / SR)
    X *= 1 / np.sqrt(1 + (25 / np.maximum(f, 1e-3)) ** 4)
    y = np.fft.irfft(X, n + 2 * pay)[pay:pay + n]
    y = y - y.mean()
    s = 10 ** (TEPE_DBFS / 20)
    g = 10 ** ((hedef - etkin_db(y)) / 20)
    z = yumusak_kirp(y * g, s)
    for _ in range(6):
        e = etkin_db(z)
        if abs(e - hedef) < 0.01:
            break
        g *= 10 ** ((hedef - e) / 20)
        z = yumusak_kirp(y * g, s)
    kirp = float(np.mean(np.abs(y * g) > 0.7 * s))
    z = z - z.mean()
    z = bas_yumusat(z, 0.002)                 # 25 Hz suzgecin dairesel on-cinlamasi ilk ornegi kaldirmasin (on >= 3 ms)
    z = son_yumusat(z, 0.004)
    q = np.clip(np.round(z * 32767), -32768, 32767).astype("<i2")
    return q, kirp, y * g


def ton_puani(x):
    # ton_olc.py'nin aynisi (4096 / 2048, 120-9000 Hz, +-1/6 oktav medyan, 18 dB ustu sabit oran)
    N, hop = 4096, 2048
    if len(x) < N:
        return 0.0, 0.0
    pen = np.hanning(N)
    kar = np.array([x[i:i + N] * pen for i in range(0, len(x) - N, hop)])
    if len(kar) == 0:
        return 0.0, 0.0
    S = np.abs(np.fft.rfft(kar, axis=1))
    fr = np.fft.rfftfreq(N, 1 / SR)
    en = np.sqrt((kar ** 2).mean(axis=1))
    S = S[en > en.max() * 0.05]
    bant = np.where((fr > 120) & (fr < 9000))[0]
    p, hz = [], []
    for s in S:
        b = s[bant]
        i = int(np.argmax(b))
        f0 = fr[bant][i]
        kom = s[(fr >= f0 * 2 ** (-1 / 6)) & (fr <= f0 * 2 ** (1 / 6))]
        p.append(20 * np.log10(b[i] / max(np.median(kom), 1e-9)))
        hz.append(f0)
    p = np.array(p)
    hz = np.array(hz)
    tonlu = p > 18
    oran = float(((np.abs(hz - np.median(hz[tonlu])) < np.median(hz[tonlu]) * 0.03) & tonlu).mean()) if tonlu.any() else 0.0
    return float(np.median(p)), oran


def R(ad, deneme):
    return np.random.default_rng(zlib.crc32(("ptz_nefes_%s_%d" % (ad, deneme)).encode()))


# ---------------------------------------------------------------- klip tarifleri
def tek(r, tarif_ad, cekirdek):
    T = TARIF[tarif_ad]
    jit = r.uniform(0.92, 1.08, 3)
    on = r.uniform(*T.get("on", (0.012, 0.03)))
    tau = r.uniform(*T["tau"]) if "tau" in T else 0.006
    a, b = r.uniform(*T["a"]), r.uniform(*T["b"])
    y, m = nefes(r, T["sab"], cekirdek, a, b, tuple(np.array(T["mz"]) * jit), k_akis=T["k"], warp=r.uniform(0.985, 1.015),
                 on=on, tau=tau, cirpinti=T["cp"], gogus=T["gogus"], hiss=T.get("hiss", (-12, -4)), sert_son=T.get("sert_son", False),
                 lf_kes=T.get("lf_kes"))
    notlar = []
    if r.random() < T.get("takilma", 0):
        y = dip(y, m["on"] + r.uniform(0.45, 0.7) * cekirdek, r.uniform(0.010, 0.016))
        notlar.append("takilma")
    if r.random() < T.get("bolunme", 0):
        y = dip(y, m["on"] + r.uniform(0.3, 0.45) * cekirdek, 0.022, 0.97)
        notlar.append("bolunme")
    if T.get("titreme"):
        # titreme: 5-9 Hz bant gurultusu (duzenli salinim degil) + 2-3 kirilma
        y = y * 10 ** (3.5 * bant_gurultu(r, len(y), 5, 9) / 20)
        for j in range(int(r.integers(2, 4))):
            y = dip(y, m["on"] + (j + 1) / 4.0 * cekirdek + r.uniform(-0.04, 0.04), r.uniform(0.012, 0.025), 0.9)
        notlar.append("titreme")
    m.update(ver=0.0, ikinci=0.0, a=a, b=b)
    return y, m, notlar


def yakala(r, toplam):
    # takilan nefes: kisa ilk cekis + 35-60 ms bosluk + asil cekis; toplam = son10 - on
    # ilk cekis .10-.14, bosluk .035-.06, asil cekis .20-.32 ve toplami tutturur
    alt, ust = max(0.135, toplam - 0.32), min(0.20, toplam - 0.20)
    s = r.uniform(alt, ust) if ust > alt else 0.5 * (alt + ust)
    c1 = r.uniform(max(0.10, s - 0.06), min(0.14, s - 0.035))
    bos = s - c1
    c2 = toplam - s
    y1, m1 = nefes(r, "agiz", c1, r.uniform(0.45, 0.55), r.uniform(0.5, 0.7), (1200, 1500, 1800), 0.30,
                   on=0.005, tau=0.012, cirpinti=(1.5, 6, 14))
    on2 = 0.005
    y2, m2 = nefes(r, "agiz", c2, r.uniform(0.28, 0.36), r.uniform(0.45, 0.6), (2000, 1700, 1350), 0.35,
                   on=on2, tau=r.uniform(0.03, 0.045), cirpinti=(2.0, 7, 15))
    t2 = m1["son10"] + bos - on2
    buf = np.zeros(int((t2 + m2["n"] / SR) * SR) + 8)
    koy(buf, y1, 0, r.uniform(0.70, 0.85))
    koy(buf, y2, t2)
    m = dict(on=m1["on"], tepe=t2 + m2["tepe"], son10=t2 + m2["son10"], ver=0.0, ikinci=t2 + m2["on"],
             parca=(m1["son10"] - m1["on"], bos, m2["son10"] - m2["on"]))
    return buf, m, ["yakala"]


def rahatlama(r, c_ic, c_dis):
    # hak edilmis ic cekis: derin agiz icine cekis + kisa tepe + agizdan burna donen uzun veris
    yi, mi = nefes(r, "agiz", c_ic, 0.45, 0.35, (1500, 1350, 1150), 0.20, on=0.03, tau=0.03, cirpinti=(0.8, 4, 10),
                   lf_kes=(300, 6.0))
    on_d = 0.02
    ye, me = nefes(r, "agiz_ver", c_dis, r.uniform(0.16, 0.22), r.uniform(1.0, 1.2), (1450, 1000, 650), 0.25, on=on_d,
                   tau=0.18, cirpinti=(1.3, 3, 6), sablon2="burun", morph=(0.55, 0.90), gogus=0.4)
    ust = r.uniform(0.08, 0.16)
    tv = mi["son10"] + ust - on_d
    buf = np.zeros(int((tv + me["n"] / SR) * SR) + 8)
    koy(buf, yi, 0, r.uniform(0.75, 0.85))
    koy(buf, ye, tv)
    m = dict(on=mi["on"], tepe=tv + me["tepe"], son10=tv + me["son10"], ver=tv + me["on"], ikinci=0.0,
             parca=(mi["son10"] - mi["on"], ust, me["son10"] - me["on"]))
    return buf, m, ["rahatlama"]


# ---------------------------------------------------------------- kendi kapilari (nefes_olc.py ile ayni olcu, payli; yeniden zar icin)
A5_KOVA = {"l1_al", "l1_ver", "l2_al", "l2_ver", "l3_al", "l3_ver", "titrek", "birak"}
A6_KOVA = {"tukenis", "irkilme", "efor_al"}


def logparca(c0, c1, c2, u):
    return c0 * (c1 / c0) ** (2 * u) if u < 0.5 else c1 * (c2 / c1) ** (2 * u - 1)


def _welch(x, nps):
    nps = max(64, min(nps, len(x)))
    h = nps // 2
    w = np.hanning(nps)
    fr = [x[i:i + nps] * w for i in range(0, len(x) - nps + 1, h)] or [np.pad(x, (0, nps - len(x))) * w]
    P = np.mean(np.abs(np.fft.rfft(np.array(fr), axis=1)) ** 2, axis=0)
    return np.fft.rfftfreq(nps, 1 / SR), P


def _merkez(f, P):
    b = (f >= 100) & (f <= 7500)
    return float((f[b] * P[b]).sum() / (P[b].sum() + 1e-30))


def _parca(x, t0, t1):
    return x[max(0, int(t0 * SR)):max(int(t0 * SR) + 64, int(t1 * SR))]


def _bant(x, t0, t1):
    f, P = _welch(_parca(x, t0, t1), 2048)
    tum = P[f >= 20].sum() + 1e-30
    return 10 * math.log10(P[(f >= 20) & (f < 300)].sum() / tum + 1e-30), 10 * math.log10(P[f > 10000].sum() / tum + 1e-30)


def _bicim(x):
    hop, n = int(0.005 * SR), int(0.01 * SR)
    xp = np.pad(x, (0, n))
    e = np.array([np.sqrt(np.mean(xp[i:i + n] ** 2)) for i in range(0, len(x), hop)])
    e = np.array([np.median(e[max(0, i - 2):i + 3]) for i in range(len(e))])
    e = e / (e.max() + 1e-30)
    tt = np.arange(len(e)) * 0.005
    a10, a90 = np.where(e >= 0.1)[0], np.where(e >= 0.9)[0]
    t0, t1 = tt[a10[0]], tt[a10[-1]]
    eff = max(t1 - t0, 0.01)
    u = (tt[a10[0]:a10[-1] + 1] - t0) / eff
    ee = e[a10[0]:a10[-1] + 1]
    m = (u > 0.02) & (u < 0.98) & (ee > 0.05)
    c, *_ = np.linalg.lstsq(np.c_[np.ones(m.sum()), np.log(u[m]), np.log(1 - u[m])], np.log(ee[m]), rcond=None)
    return dict(a=float(c[1]), b=float(c[2]), atak=float(tt[a90[0]] - t0), birak=float(t1 - tt[a90[-1]]),
                tepe=float((tt[int(np.argmax(e))] - t0) / eff))


def oz_denetim(x, m, kova, tarif):
    # A5-A10'un klip basina payli kopyasi; gecmeyen deneme yeniden zar atar
    sorun = []
    on, s10 = m["on"], m["son10"]
    if kova == "rahatlama":
        lo_i, hi_i = _bant(x, on, m["ver"] - 0.10)
        lo_d, hi_d = _bant(x, m["ver"], s10)
        if lo_i > -10.2 or not -11.8 <= lo_d <= -5.2:
            sorun.append("A9 %.1f/%.1f" % (lo_i, lo_d))
        if max(hi_i, hi_d) > -18.5:
            sorun.append("A10 %.1f" % max(hi_i, hi_d))
        return sorun
    lo, hi = _bant(x, on, s10)
    if (kova in ICE and lo > -10.2) or (kova in DISA and not -11.8 <= lo <= -5.2):
        sorun.append("A9 %.1f" % lo)
    if hi > -18.5:
        sorun.append("A10 %.1f" % hi)
    L = s10 - on
    uc = [_merkez(*_welch(_parca(x, on + L * k / 3, on + L * (k + 1) / 3), 1024)) for k in range(3)]
    if kova in A5_KOVA:
        hedef = [logparca(*TARIF[tarif]["mz"], u) for u in (1 / 6, 0.5, 5 / 6)]
        if any(abs(a / b - 1) > 0.19 for a, b in zip(uc, hedef)):
            sorun.append("A5 " + "/".join("%.2f" % (a / b) for a, b in zip(uc, hedef)))
    if kova == "yakala":
        return sorun
    bc = _bicim(x)
    if (kova in A6_KOVA or tarif == "solu_al") and bc["atak"] > 0.12:
        sorun.append("A6 atak %.3f" % bc["atak"])
    if kova in A6_KOVA and uc[2] / uc[0] < 1.27:
        sorun.append("A6 son/bas %.2f" % (uc[2] / uc[0]))
    if tarif == "agiz_al" and not (0.28 <= bc["tepe"] <= 0.58 and 0.18 <= bc["a"] <= 0.55 and 0.23 <= bc["b"] <= 0.65):
        sorun.append("A7 %.2f/%.2f/%.2f" % (bc["a"], bc["b"], bc["tepe"]))
    if kova in DISA and (bc["tepe"] > 0.42 or bc["birak"] < 1.5 * max(bc["atak"], 1e-3)):
        sorun.append("A8 %.2f" % bc["tepe"])
    return sorun


UCB_GENIS = [125, 160, 200, 250, 315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000]


def iz(x, m):
    # A12 icin: mutlak zamanli 10 ms zarf ve cekirdegin 1/3 oktav bicimi (ortalamasi cikarilmis)
    hop, n = int(0.005 * SR), int(0.01 * SR)
    xp = np.pad(x, (0, n))
    z = np.array([np.sqrt(np.mean(xp[i:i + n] ** 2)) for i in range(0, len(x), hop)])
    f, P = _welch(_parca(x, m["on"], m["son10"]), 2048)
    u = np.array([10 * np.log10(P[(f >= fc * 2 ** (-1 / 6)) & (f < fc * 2 ** (1 / 6))].sum() + 1e-30) for fc in UCB_GENIS])
    return z, u - u.mean()


def farkli_mi(yeni, gecmis):
    # kova icindeki onceki varyantlardan ayirt edilebilir mi (zarf korelasyonu < 0.979, 1/3 oktav farki > 0.52 dB)
    z, u = yeni
    for z2, u2 in gecmis:
        n = max(len(z), len(z2))
        kor = float(np.corrcoef(np.pad(z, (0, n - len(z))), np.pad(z2, (0, n - len(z2))))[0, 1])
        if kor >= 0.979:
            return "A12 zarf %.3f" % kor
        if float(np.sqrt(np.mean((u - u2) ** 2))) <= 0.52:
            return "A12 bicim"
    return None


def aday_uret(kova, tarif, dilim, dilim_dis, ad, den):
    # bir deneme: sentez, yazici, ton ikizi, kendi kapilari; gecti = A12 disindaki her sey tamam
    r = R(ad, den)
    cek = r.uniform(*dilim)
    if tarif == "yakala":
        y, m, notlar = yakala(r, cek)
    elif tarif == "rahatlama":
        y, m, notlar = rahatlama(r, cek, r.uniform(*dilim_dis))
    else:
        y, m, notlar = tek(r, tarif, cek)
    q, kirp, _ = bitir(y, HEDEF[kova])
    xq = q.astype(float) / 32768
    p, o = ton_puani(xq)
    oz = oz_denetim(xq, m, kova, tarif)
    if p > TON_SINIR or o > 0.0:
        oz.append("ton %.1f/%.2f" % (p, o))
    if kirp > KIRP_SINIR:
        oz.append("tanh %.4f" % kirp)
    return dict(q=q, m=m, notlar=notlar, den=den, p=p, o=o, kirp=kirp, oz=oz, iz=iz(xq, m), gecti=not oz)


def kova_sec(kova, varyantlar):
    # her varyant icin en kucuk denemeyi secer; kova ici farklilik (A12) tutmazsa onceki varyantlara geri doner.
    # sonuc deterministik (ayni tohumlar, ayni sira); en cok 8 deneme (0..7)
    onbellek = {}

    def aday(i, den):
        if (i, den) not in onbellek:
            ad, tr, dilim, dis = varyantlar[i]
            onbellek[(i, den)] = aday_uret(kova, tr, dilim, dis, ad, den)
        return onbellek[(i, den)]

    adim = [0]

    def ara(i, secili):
        if i == len(varyantlar):
            return secili
        for den in range(DENEME):
            adim[0] += 1
            if adim[0] > 4000:
                return None
            c = aday(i, den)
            if not c["gecti"] or farkli_mi(c["iz"], [s["iz"] for s in secili]):
                continue
            sonuc = ara(i + 1, secili + [c])
            if sonuc:
                return sonuc
        return None

    sonuc = ara(0, [])
    if sonuc:
        return sonuc, []
    # cozum yok: her varyant icin ilk gecen (yoksa son) deneme, A12 notuyla; ana program cikis 1 verir
    secili, hata = [], []
    for i in range(len(varyantlar)):
        cs = [aday(i, d) for d in range(DENEME)]
        c = next((c for c in cs if c["gecti"] and not farkli_mi(c["iz"], [s["iz"] for s in secili])), None)
        if c is None:
            c = next((c for c in cs if c["gecti"]), cs[-1])
            f = farkli_mi(c["iz"], [s["iz"] for s in secili])
            c = dict(c, oz=c["oz"] + ([f] if f else []))
            hata.append(varyantlar[i][0])
        secili.append(c)
    return secili, hata


HEDEF = {k: e for k, _, e in KOVALAR}


# ---------------------------------------------------------------- dosya yazimi (meta yalniz yoksa)
def guid_topla(kok):
    g = set()
    for d, _, ds in os.walk(os.path.join(kok, "Assets")):
        for f in ds:
            if f.endswith(".meta"):
                try:
                    with open(os.path.join(d, f), encoding="utf-8", errors="ignore") as fh:
                        m = re.search(r"guid: ([0-9a-f]{32})", fh.read(400))
                    if m:
                        g.add(m.group(1))
                except OSError:
                    pass
    return g


def yeni_guid(var):
    while True:
        g = uuid.uuid4().hex
        if g not in var:
            var.add(g)
            return g


def wav_meta_sablonu(kok):
    # Unity'nin yazdigi Assets\Audio\Enemy\Normal.wav.meta (GUID yeri %s, normalize 0); yoksa ayni icerikli gomulu kopya
    yol = os.path.join(kok, "Assets", "Audio", "Enemy", "Normal.wav.meta")
    if not os.path.exists(yol):
        return META_SABLON, "gomulu"
    s = open(yol, encoding="utf-8").read().replace("\r\n", "\n")
    s = re.sub(r"guid: [0-9a-f]{32}", "guid: %s", s, count=1).replace("normalize: 1", "normalize: 0")
    if "AudioImporter:" not in s or "guid: %s" not in s or s.count("%") != 1:
        return META_SABLON, "gomulu"
    return s, yol


def meta_yaz(yol, sablon, var):
    m = yol + ".meta"
    if os.path.exists(m):
        return "var"
    with open(m, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(sablon % yeni_guid(var))
    return "yeni"


def wav_baytlari(q):
    import io
    b = io.BytesIO()
    with wave.open(b, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(q.tobytes())
    return b.getvalue()


def main():
    if len(sys.argv) < 3:
        print("kullanim: python -I nefes_uret.py <hedef kok> <rapor>")
        return 2
    kok, rapor = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
    os.makedirs(rapor, exist_ok=True)
    hedef = os.path.join(kok, "Assets", "Resources", "Nefes")
    satir = ["ad\tkova\tuzunluk\ton\ttepe\tson10\tver\tikinci\tdeneme\tton_db\tetkin_db"]
    log = ["12.12 nefes uretimi (nefes_uret.py). SES DINLENMEDI. hedef: " + hedef]
    klipler, hata = [], []
    for kova, araliklar, _e in KOVALAR:
        i = 0
        varyantlar = []
        for adet, lo, hi, tarif in araliklar:
            dil = np.linspace(lo, hi, adet + 1)
            for j in range(adet):
                i += 1
                tr = tarif[j] if isinstance(tarif, list) else tarif
                dis = None
                if tr == "rahatlama":
                    dd = np.linspace(1.30, 1.80, adet + 1)
                    dis = (dd[j], dd[j + 1])
                varyantlar.append(("nefes_%s_%d" % (kova, i), tr, (dil[j], dil[j + 1]), dis))
        secim, kotu = kova_sec(kova, varyantlar)
        hata += kotu
        for (ad, tr, _d, _s), c in zip(varyantlar, secim):
            q, m = c["q"], c["m"]
            xq = q.astype(float) / 32768
            e = etkin_db(xq)
            L = len(q) / SR
            klipler.append((ad, q))
            satir.append("%s\t%s\t%.6f\t%.4f\t%.4f\t%.4f\t%.4f\t%.4f\t%d\t%.1f\t%.2f" % (
                ad, kova, L, m["on"], m["tepe"], m["son10"], m["ver"], m["ikinci"], c["den"], c["p"], e))
            parca = (" parca " + "/".join("%.3f" % v for v in m["parca"])) if "parca" in m else ""
            log.append("%-22s %-10s %.3f sn cekirdek %.3f deneme %d ton %.1f oran %.2f tanh %.5f etkin %.2f %s%s" % (
                ad, tr, L, m["son10"] - m["on"], c["den"], c["p"], c["o"], c["kirp"], e, ",".join(c["notlar"] + c["oz"]), parca))
            print(log[-1])
    log.append("adet %d, toplam %.1f sn, yeniden deneme %d" % (len(klipler), sum(len(q) for _, q in klipler) / SR,
                                                                sum(1 for s in satir[1:] if s.split("\t")[8] != "0")))
    if hata:
        log.append("HATA: 8 denemede kapidan gecmeyen klip: " + ", ".join(hata))
        open(os.path.join(rapor, "uretim.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(log) + "\n")
        print(log[-1])
        return 1
    # yazim: once eski wav rapor\eski'ye, meta yalniz yoksa (GUID korunur)
    os.makedirs(hedef, exist_ok=True)
    var = guid_topla(kok)
    wav_sablon, kaynak = wav_meta_sablonu(kok)
    log.append("wav meta sablonu: " + kaynak)
    log.append("klasor meta Nefes: " + meta_yaz(hedef, KLASOR_META, var))
    eski = os.path.join(rapor, "eski")
    yeni_meta = 0
    for ad, q in klipler:
        yol = os.path.join(hedef, ad + ".wav")
        b = wav_baytlari(q)
        if os.path.exists(yol):
            # eskisi okunmadan rapor\eski'ye kopyalanir (uretici ses dosyasi okumaz)
            os.makedirs(eski, exist_ok=True)
            shutil.copy2(yol, os.path.join(eski, ad + ".wav"))
        with open(yol, "wb") as fh:
            fh.write(b)
        if meta_yaz(yol, wav_sablon, var) == "yeni":
            yeni_meta += 1
    ty = os.path.join(hedef, "nefes_tablo.txt")
    with open(ty, "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(satir) + "\n")
    log.append("tablo meta: " + meta_yaz(ty, METIN_META, var))
    log.append("yeni wav meta: %d" % yeni_meta)
    adlar = {ad for ad, _ in klipler}
    fazla = [f for f in os.listdir(hedef) if f.endswith(".wav") and f[:-4] not in adlar]
    if fazla:
        log.append("UYARI tabloda olmayan wav: " + ", ".join(fazla))
    open(os.path.join(rapor, "uretim.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(log) + "\n")
    print("\n".join(log[-5:]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
