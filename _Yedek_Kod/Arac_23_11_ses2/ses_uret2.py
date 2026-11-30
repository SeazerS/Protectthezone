# 23.11 aksam (kullanici: "oyun icindeki bazi sesler bu oyuna hala uygun degil, silah degisimde cikan ses bunlardan biri; benzerlerini
# de degistir"). Sentez "cin" / melodi / atari tiki olan butun geri bildirim sesleri yeniden: oyundaki GERCEK kayitlardan dilimler
# (sarjor, surgu, kovan, telsiz parazitleri, siren, jenerator) + gurultu govdesi. Hicbirinde nota yok.
#   silah_indir            : silah inerken kayis / kumas hisirtisi + toka tiki
#   silah_kaldir_keles     : keles kurma kolu (reload2 klanki + reload1 birakma)
#   silah_kaldir_pompali   : pompa geri / ileri (kar98 surgu dilimleri, pes)
#   silah_kaldir_magnum    : tambur kapanir + horoz
#   silah_kaldir_sniper    : surgu kaldir + kilitle
#   hata_bos               : bos tetik tiki (eski "error input" mp3'u yerine; menu kilidi, kit yok, kirik balta)
#   ui_uzerine / ui_onay   : ince metal tik / mandal klanki (eski sinus bip yerine)
#   vurus_tik / vurus_kafa / vurus_oldurme : kuru tik / kemik catirti + islak tok / agir gum (eski 2640 Hz tik, 1850 Hz cin yerine)
#   seri_basamak           : hava + agir vurus + metal carpma (2093 Hz cin gitti)
#   bomba_yok              : kese tokatlari + toka (inen iki nota gitti)
#   fener_ac / fener_kapa  : plastik anahtar klik (kayittan)
#   magnum_horoz / surgu_ac / surgu_kapa : kayittan (reload1 tiklari, kar98 surgusu)
#   yanki_dogus / rezonans / sonme / oldurme : telsiz paraziti + 50 Hz ugultu + role (akor / cam nota / blip gitti)
#   dalga_temizlendi       : telsiz squelch + sirenin durmasi (A3 akoru gitti)
#   savunma_alarmi         : endustriyel zil / vizilti (988 Hz kare bip gitti), 1 sn kusursuz dongu
#   bolge_uyari            : telsiz squelch patlamasi + tok (1047 Hz uc bip gitti)   -> Resources\Arayuz
#   onarim_tamam           : kapak + role + motor devri (1318 Hz cin gitti)            -> Resources\Elektrik
#   bomba_pim              : surtunme + gercek pirinc halka (kovan) (4150 Hz modal ting yerine)
# python ses_uret2.py <proje kok> <kaynak wav klasoru (44.1k mono: reload1-3, surgu, sarjor, kovan9, cizirti1)> <cikti klasoru>
import sys, os, wave, math
import numpy as np

SR = 44100
PROJE, K, C = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(C, exist_ok=True)
rng = np.random.default_rng(23112027)


def oku_yol(yol):
    with wave.open(yol, "rb") as w:
        n, sw, ch, sr = w.getnframes(), w.getsampwidth(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    if sw == 2: x = np.frombuffer(d, "<i2").astype(np.float64) / 32768
    elif sw == 3:
        b = np.frombuffer(d, np.uint8).reshape(-1, 3)
        x = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int8).astype(np.int32) << 16)) / 8388608.0
    else: x = np.frombuffer(d, "<i4").astype(np.float64) / 2147483648
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    if sr != SR: x = np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
    return x


def oku(ad): return oku_yol(os.path.join(K, ad + ".wav"))
def oku_proje(yol): return oku_yol(os.path.join(PROJE, yol))


def yaz(ad, x, tepe=0.85, sikistir=1.6, alt=None):
    x = x / (np.max(np.abs(x)) + 1e-9)
    if sikistir > 0: x = np.tanh(sikistir * x) / math.tanh(sikistir)
    x = np.clip(x * tepe, -1, 1)
    klasor = os.path.join(C, alt) if alt else C
    os.makedirs(klasor, exist_ok=True)
    with wave.open(os.path.join(klasor, ad + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    return x


def suz(x, alt=None, ust=None):
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)


def dilim(x, bas, sure, atak=0.002, sonum=0.02, norm=True):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, int(atak * SR)), max(1, int(sonum * SR))
    y[:na] *= np.linspace(0, 1, na)
    y[-ns:] *= np.linspace(1, 0, ns)
    if norm: y /= np.max(np.abs(y)) + 1e-9
    return y


def perde(x, oran):
    # oran > 1 = tiz ve kisa
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def perde_rampa(x, o0, o1, egri=1.0):
    # degisken hizli yeniden ornekleme: oran o0'dan o1'e kayar (siren durmasi, motor devri)
    n = len(x)
    oran = o0 + (o1 - o0) * (np.linspace(0, 1, n) ** egri)
    konum = np.cumsum(oran)
    konum = konum[konum < n - 1]
    return np.interp(konum, np.arange(n), x)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR)
    b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


def gurultu(n): return rng.standard_normal(n)


def patlama(sure, alt, ust, sonum, atak=0.0005):
    # bantli gurultu vurusu
    t = np.arange(int(SR * sure)) / SR
    return suz(gurultu(len(t)), alt, ust) * np.exp(-t / sonum) * np.minimum(t / atak, 1.0)


def hisirti(sure, alt, ust, tepeler):
    t = np.arange(int(SR * sure)) / SR
    z = np.zeros_like(t)
    for (m, w, g) in tepeler: z += g * np.exp(-((t - m) / w) ** 2)
    z *= 0.6 + 0.4 * np.abs(suz(gurultu(len(t)), None, 60)) / 0.05
    return suz(gurultu(len(t)), alt, ust) * np.clip(z, 0, 3)


def tok(sure, f0, f1, sonum):
    # tek bir govde vurusu (dusen perde): nota degil, darbe
    t = np.arange(int(SR * sure)) / SR
    f = f1 + (f0 - f1) * np.exp(-t / 0.02)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / sonum) * np.minimum(t / 0.001, 1.0)


def oda(x, sure=0.2, kazanc=0.09):
    n = int(SR * sure)
    ir = suz(gurultu(n), 300, 6000) * np.exp(-np.arange(n) / (SR * sure / 4.5))
    ir /= math.sqrt(float(np.sum(ir * ir)))
    y = np.convolve(x, ir)
    return np.pad(x, (0, n - 1)) + y * kazanc


def ugultu(t, titreme=1.0):
    kazanc = [1.0, 0.8, 0.5, 0.3, 0.35, 0.2, 0.22, 0.1, 0.12]
    y = np.zeros_like(t)
    for k, g in enumerate(kazanc, 1):
        y += g * np.sin(2 * np.pi * 50 * k * t + 0.7 * k)
    return np.tanh(2.2 * y / 2.0) * titreme


def tarama_bant(x, f0, f1, genislik=0.6, parca=40):
    # merkezi f0'dan f1'e kayan bant suzgeci (parcali): hava / parazit suzulmesi
    n = len(x)
    y = np.zeros(n)
    for i in range(parca):
        a, b = i * n // parca, (i + 1) * n // parca
        f = f0 * (f1 / f0) ** ((i + 0.5) / parca)
        seg = suz(x[max(0, a - 400):min(n, b + 400)], f / (1 + genislik), f * (1 + genislik))
        y[a:b] = seg[a - max(0, a - 400):a - max(0, a - 400) + (b - a)]
    return y


reload1, reload2, reload3 = oku("reload1"), oku("reload2"), oku("reload3")
surgu, sarjor, kovan9, cizirti = oku("surgu"), oku("sarjor"), oku("kovan9"), oku("cizirti1")
telsiz = [oku_proje(r"Assets\Audio\Karantina\telsiz_%d.wav" % i) for i in (1, 2, 3, 4)]
siren = oku_proje(r"Assets\Audio\Uretilen\dalga_sireni.wav")
jen = oku_proje(r"Assets\Audio\Uretilen\jenerator_ugultu.wav")

# sik kullanilan dilimler
klank = dilim(reload2, 0.285, 0.115)            # keles kolu / sarjor yuvasi klanki
birakma = dilim(reload1, 0.885, 0.09)           # kol birakma tiki
tik1 = dilim(reload1, 0.872, 0.025)             # kucuk mekanik tik
tik2 = dilim(reload3, 0.605, 0.07)              # kuru tetik / role tiki
kovan_tik = suz(dilim(kovan9, 0.068, 0.03), 1200, None)   # pirinc tik
kovan_halka = dilim(kovan9, 0.205, 0.11, 0.001, 0.05)     # pirinc halka cinlamasi (gercek)
tambur = dilim(sarjor, 0.17, 0.1)               # sarjor / tambur klaki
surgu_kaldir = dilim(surgu, 0.33, 0.23, 0.002, 0.04)
surgu_kilit = dilim(surgu, 0.70, 0.25, 0.002, 0.05)

# ============================================================ SILAH DEGISTIRME
# 1) iner: kayis / kumas + toka
x = np.zeros(int(SR * 0.34))
koy(x, hisirti(0.30, 300, 3200, [(0.05, 0.04, 1.0), (0.15, 0.05, 0.7)]), 0.0, 0.32)
koy(x, perde(suz(dilim(kovan9, 0.17, 0.03), 1500, None), 1.1), 0.08, 0.28)
koy(x, suz(perde(tambur, 0.6), None, 1500), 0.12, 0.45)
yaz("silah_indir", oda(x, 0.15, 0.06), 0.6)

# 2) keles kalkar: kurma kolu cekilir, birakilir
x = np.zeros(int(SR * 0.46))
koy(x, hisirti(0.14, 400, 3000, [(0.04, 0.04, 1.0)]), 0.0, 0.18)
koy(x, perde(klank, 1.0), 0.08, 0.9)
koy(x, perde(birakma, 0.95), 0.27, 0.65)
koy(x, tok(0.12, 150, 95, 0.03), 0.08, 0.35)
yaz("silah_kaldir_keles", oda(x), 0.8)

# 3) pompali kalkar: pompa geri, ileri (pes, agir)
x = np.zeros(int(SR * 0.52))
koy(x, hisirti(0.12, 300, 2500, [(0.04, 0.04, 1.0)]), 0.0, 0.15)
koy(x, perde(surgu_kaldir, 0.8), 0.05, 0.9)
koy(x, perde(surgu_kilit, 0.78), 0.26, 1.0)
koy(x, tok(0.14, 130, 80, 0.035), 0.26, 0.5)
yaz("silah_kaldir_pompali", oda(x), 0.85)

# 4) magnum kalkar: tambur kapanir, horoz
x = np.zeros(int(SR * 0.42))
koy(x, hisirti(0.12, 400, 3000, [(0.04, 0.035, 1.0)]), 0.0, 0.14)
koy(x, perde(tambur, 1.0), 0.06, 0.9)
koy(x, tok(0.1, 180, 120, 0.025), 0.06, 0.35)
koy(x, perde(tik1, 1.2), 0.21, 0.5)
koy(x, perde(birakma, 1.1), 0.235, 0.6)
koy(x, perde(kovan_tik, 0.9), 0.24, 0.25)
yaz("silah_kaldir_magnum", oda(x), 0.8)

# 5) sniper kalkar: surgu kaldir + kilitle (hafif, uzun)
x = np.zeros(int(SR * 0.54))
koy(x, hisirti(0.16, 300, 2600, [(0.05, 0.05, 1.0)]), 0.0, 0.16)
koy(x, perde(surgu_kaldir, 1.0), 0.05, 0.8)
koy(x, perde(surgu_kilit, 1.0), 0.29, 0.9)
yaz("silah_kaldir_sniper", oda(x), 0.8)

# ============================================================ HATA: bos tetik
x = np.zeros(int(SR * 0.24))
koy(x, perde(tik2, 1.1), 0.0, 1.0)
koy(x, tok(0.07, 220, 140, 0.015), 0.002, 0.45)
koy(x, perde(kovan_tik, 0.8), 0.06, 0.3)
yaz("hata_bos", oda(x, 0.12, 0.05), 0.7)

# ============================================================ ARAYUZ
x = np.zeros(int(SR * 0.05))
koy(x, perde(suz(dilim(kovan9, 0.068, 0.035, 0.0005, 0.015), 1200, 9000), 0.9), 0.0, 1.0)
koy(x, patlama(0.02, 600, 3000, 0.004), 0.0, 0.35)
yaz("ui_uzerine", x, 0.5, 1.2)
x = np.zeros(int(SR * 0.22))
koy(x, dilim(surgu, 0.73, 0.1, 0.001, 0.04), 0.0, 1.0)
koy(x, perde(kovan_tik, 0.9), 0.03, 0.4)
koy(x, tok(0.08, 180, 120, 0.02), 0.0, 0.35)
yaz("ui_onay", x, 0.7)

# ============================================================ VURUS GERI BILDIRIMI
# tik: kuru, kisa pirinc tiki + govde
x = np.zeros(int(SR * 0.06))
koy(x, perde(suz(dilim(kovan9, 0.068, 0.035, 0.0005, 0.015), 1000, 7000), 0.9), 0.0, 1.0)
koy(x, patlama(0.03, None, 900, 0.006), 0.0, 0.5)
yaz("vurus_tik", x, 0.65, 1.2)

# kafa: kemik catirtisi (mikro darbeler) + islak tok
x = np.zeros(int(SR * 0.2))
for bas, g, sonum in ((0.0, 1.0, 0.0025), (0.006, 0.75, 0.002), (0.015, 0.6, 0.0018), (0.028, 0.4, 0.0015), (0.045, 0.25, 0.0012)):
    koy(x, patlama(0.02, 1500, 9000, sonum, 0.0003), bas, g)
koy(x, patlama(0.08, None, 900, 0.02), 0.002, 0.9)
koy(x, tok(0.1, 190, 110, 0.03), 0.004, 0.5)
koy(x, hisirti(0.1, 500, 2500, [(0.02, 0.015, 1.0)]), 0.005, 0.25)
yaz("vurus_kafa", x, 0.75)

# oldurme: agir gum, govdesi gurultu
x = np.zeros(int(SR * 0.26))
koy(x, tok(0.24, 150, 55, 0.08), 0.0, 1.0)
koy(x, patlama(0.12, None, 600, 0.035), 0.0, 0.9)
koy(x, patlama(0.08, 300, 1400, 0.025), 0.0, 0.3)
koy(x, perde(kovan_tik, 0.7), 0.0, 0.25)
yaz("vurus_oldurme", x, 0.8)

# seri basamagi: hava + agir vurus + metal carpma (cin yok)
x = np.zeros(int(SR * 0.5))
hava = tarama_bant(gurultu(int(SR * 0.2)), 500, 2600, 0.5)
hava *= np.sin(np.linspace(0, np.pi, len(hava))) ** 1.3
koy(x, hava / (np.max(np.abs(hava)) + 1e-9), 0.0, 0.45)
koy(x, tok(0.26, 160, 50, 0.1), 0.19, 1.0)
koy(x, patlama(0.1, None, 500, 0.03), 0.19, 0.8)
koy(x, perde(klank, 0.75), 0.19, 0.6)
yaz("seri_basamak", oda(x, 0.25, 0.1), 0.8)

# bomba yok: kese tokatlari + toka (nota yok)
x = np.zeros(int(SR * 0.4))
for bas, g in ((0.0, 0.85), (0.13, 1.0)):
    koy(x, suz(tok(0.1, 170, 120, 0.03), None, 900), bas, 0.9 * g)
    koy(x, patlama(0.07, 1200, 5200, 0.012, 0.004), bas + 0.004, 0.3 * g)
koy(x, perde(suz(dilim(kovan9, 0.17, 0.03), 1500, None), 1.0), 0.15, 0.25)
yaz("bomba_yok", oda(x, 0.12, 0.05), 0.55)

# ============================================================ FENER (plastik anahtar)
x = np.zeros(int(SR * 0.09))
koy(x, perde(suz(tik2, 1200, None), 1.3), 0.0, 1.0)
koy(x, perde(kovan_tik, 1.4), 0.012, 0.5)
yaz("fener_ac", x, 0.5, 1.2)
x = np.zeros(int(SR * 0.09))
koy(x, perde(suz(tik2, 1000, None), 1.1), 0.0, 1.0)
yaz("fener_kapa", x, 0.5, 1.2)

# ============================================================ SILAH MEKANIGI (kayittan)
x = np.zeros(int(SR * 0.13))
koy(x, perde(tik1, 1.2), 0.0, 0.6)
koy(x, perde(birakma, 1.0), 0.03, 1.0)
koy(x, perde(kovan_tik, 1.5), 0.03, 0.15)
yaz("magnum_horoz", x, 0.7)
yaz("surgu_ac", dilim(surgu, 0.33, 0.28, 0.002, 0.04), 0.7)
yaz("surgu_kapa", dilim(surgu, 0.70, 0.26, 0.002, 0.05), 0.7)

# ============================================================ YANKI (telsiz paraziti + ugultu + role)
def parazit(i, bas, sure, alt=400, ust=5000):
    return suz(dilim(telsiz[i], bas, sure, 0.003, 0.02), alt, ust)

# dogus: ugultu kabarir, parazit kekeleyerek acilir, geri sarma suzulmesi, role
n = int(SR * 1.1); t = np.arange(n) / SR
x = np.zeros(n)
kabarma = np.where(t < 0.3, 0.5 - 0.5 * np.cos(np.pi * np.clip(t / 0.3, 0, 1)), 1.0) * np.where(t < 0.7, 1.0, np.exp(-(t - 0.7) / 0.18))
x += ugultu(t, 1 + 0.08 * np.sin(2 * np.pi * 6 * t)) * kabarma * 0.35
p = parazit(1, 0.2, 0.8)
kapi = np.where(np.arange(len(p)) / SR < 0.4, (np.sin(2 * np.pi * 22 * np.arange(len(p)) / SR) > 0.2).astype(float), 1.0)
koy(x, p * kapi * np.exp(-np.arange(len(p)) / (SR * 0.5)), 0.0, 0.5)
sar = perde_rampa(parazit(0, 1.0, 0.5, 300, 6000), 0.6, 1.7, 1.3)
sar *= np.sin(np.linspace(0, np.pi, len(sar))) ** 0.8
koy(x, sar, 0.1, 0.32)
koy(x, perde(tik2, 1.0), 0.62, 0.6)
koy(x, tok(0.25, 90, 60, 0.08), 0.0, 0.5)
yaz("yanki_dogus", oda(x, 0.3, 0.1), 0.7, 1.2)

# rezonans: parazit kabarip tizlesir, ugultu bozulur, citirti, derin vurus
n = int(SR * 0.72); t = np.arange(n) / SR
x = np.zeros(n)
p = tarama_bant(dilim(telsiz[2], 0.3, 0.7, 0.003, 0.03), 300, 4000, 0.7)
p *= np.clip(np.arange(len(p)) / (SR * 0.3), 0, 1) ** 1.5 * np.where(np.arange(len(p)) / SR < 0.5, 1.0, np.exp(-(np.arange(len(p)) / SR - 0.5) / 0.1))
koy(x, p / (np.max(np.abs(p)) + 1e-9), 0.0, 0.6)
surus = 1 + 3 * np.clip(t / 0.5, 0, 1)
x += np.tanh(surus * ugultu(t)) / np.tanh(surus) * np.clip(t / 0.15, 0, 1) * np.where(t < 0.5, 1.0, np.exp(-(t - 0.5) / 0.1)) * 0.3
for z in (0.28, 0.37, 0.45, 0.52, 0.58):
    koy(x, suz(dilim(cizirti, rng.uniform(0.02, 0.2), rng.uniform(0.03, 0.05), 0.001, 0.01), 1500, None), z, rng.uniform(0.25, 0.45))
koy(x, tok(0.2, 80, 50, 0.07), 0.12, 0.5)
yaz("yanki_rezonans", oda(x, 0.25, 0.08), 0.65, 1.2)

# sonme: sinyal kopar: parazit kesik kesik, ugultu duser, son tik, hisirti kuyrugu
n = int(SR * 0.85); t = np.arange(n) / SR
x = np.zeros(n)
p = dilim(telsiz[3], 0.3, 0.8, 0.003, 0.03)
tp = np.arange(len(p)) / SR
hiz = 14 + 70 * (tp / tp[-1]) ** 2
kapi = (np.sin(2 * np.pi * np.cumsum(hiz) / SR) > (0.1 + 0.7 * tp / tp[-1])).astype(float)
koy(x, suz(p, 500, 5000) * kapi * np.exp(-tp / 0.35), 0.0, 0.55)
f = 50 - 18 * np.clip(t / 0.6, 0, 1)
hum = np.zeros(n)
for k, g in ((1, 1.0), (2, 0.6), (3, 0.3), (5, 0.2)):
    hum += g * np.sin(2 * np.pi * np.cumsum(f * k) / SR)
x += np.tanh(1.5 * hum) * np.exp(-t / 0.22) * 0.35
koy(x, perde(kovan_tik, 0.9), 0.66, 0.4)
koy(x, perde(tik2, 0.9), 0.665, 0.5)
koy(x, patlama(0.2, 3000, 8000, 0.08, 0.002), 0.68, 0.12)
yaz("yanki_sonme", oda(x, 0.25, 0.08), 0.65, 1.2)

# oldurme: kisa parazit patlamasi + tok (blip yok)
x = np.zeros(int(SR * 0.17))
koy(x, parazit(0, 0.12, 0.06, 800, 6000), 0.0, 1.0)
koy(x, tok(0.08, 140, 90, 0.02), 0.0, 0.3)
yaz("yanki_oldurme", x, 0.55, 1.2)

# ============================================================ DALGA TEMIZLENDI: telsiz acilir, siren durur, telsiz kapanir
x = np.zeros(int(SR * 3.6))
koy(x, parazit(1, 0.73, 0.14, 600, 5000), 0.0, 0.6)
koy(x, perde(tik2, 1.0), 0.0, 0.3)
s = dilim(siren, 2.4, 2.0, 0.02, 0.05)
s = perde_rampa(s, 1.0, 0.55, 1.4)
ts = np.arange(len(s)) / SR
s *= np.exp(-ts / 1.6) * np.where(ts < 0.15, ts / 0.15, 1.0)
s = suz(s, 120, 2500)
koy(x, oda(s, 0.5, 0.35)[:len(x)], 0.25, 0.55)
koy(x, parazit(2, 1.89, 0.12, 600, 5000), 3.05, 0.5)
koy(x, perde(tik2, 0.9), 3.06, 0.25)
yaz("dalga_temizlendi", x, 0.7, 1.2)

# ============================================================ SAVUNMA ALARMI: endustriyel zil, 1 sn dongu (iki kisa vizilti)
n = SR * 1; t = np.arange(n) / SR
darbe = (np.sin(2 * np.pi * 118 * t) > 0.2).astype(float) * 2 - 1       # 118 Hz catirtili darbe treni
zil = suz(darbe, 450, 3200)
takirti = suz(gurultu(n), 1500, 5000) * (0.5 + 0.5 * (np.sin(2 * np.pi * 118 * t) > 0.6))
y = zil + 0.35 * takirti
kapi = np.zeros(n)
for a, b in ((0.0, 0.42), (0.5, 0.92)):
    ia, ib = int(a * SR), int(b * SR)
    k = ib - ia; kenar = int(0.006 * SR)
    seg = np.ones(k); seg[:kenar] = np.linspace(0, 1, kenar); seg[-kenar:] = np.linspace(1, 0, kenar)
    kapi[ia:ib] = seg
y *= kapi
yaz("savunma_alarmi", y, 0.7, 1.3)

# ============================================================ BOLGE UYARISI: telsiz squelch + role + tok  (Resources\Arayuz)
x = np.zeros(int(SR * 0.4))
koy(x, perde(tik2, 1.2), 0.0, 0.5)
koy(x, parazit(0, 0.11, 0.22, 600, 5000), 0.01, 0.8)
koy(x, tok(0.12, 130, 90, 0.03), 0.0, 0.5)
yaz("bolge_uyari", oda(x, 0.12, 0.05), 0.6, 1.2, alt="Arayuz")

# ============================================================ ONARIM TAMAM: kapak + role + motor devir alir (cin yok)  (Resources\Elektrik)
x = np.zeros(int(SR * 1.6))
koy(x, perde(klank, 0.7), 0.0, 0.9)
koy(x, tok(0.2, 95, 60, 0.05), 0.0, 0.8)
koy(x, patlama(0.08, None, 1200, 0.02), 0.0, 0.8)
koy(x, perde(tik2, 1.0), 0.18, 0.7)
motor = dilim(jen, 0.5, 1.5, 0.01, 0.05)
motor = perde_rampa(motor, 0.85, 1.25, 0.7)
tm = np.arange(len(motor)) / SR
motor *= np.clip(tm / 0.3, 0, 1) * np.exp(-np.maximum(0, tm - 0.65) / 0.35)
koy(x, motor, 0.22, 0.6)
yaz("onarim_tamam", oda(x, 0.3, 0.08), 0.72, 1.2, alt="Elektrik")

# ============================================================ BOMBA PIMI: surtunme + gercek pirinc halka
x = np.zeros(int(SR * 0.46)); t = np.arange(len(x)) / SR
ns = int(SR * 0.11); ts = np.arange(ns) / SR
puruz = (np.sin(2 * np.pi * np.cumsum(np.linspace(380, 520, ns)) / SR) > 0.6).astype(float)
puruz = suz(puruz, None, 3000)
zarf = np.clip(ts / 0.02, 0, 1) * np.clip((0.11 - ts) / 0.03, 0, 1)
x[:ns] += 0.5 * suz(gurultu(ns), 2600, 8500) * (0.35 + puruz) * zarf
koy(x, perde(kovan_halka, 0.55), 0.105, 1.0)
koy(x, perde(kovan_halka, 0.6), 0.19, 0.3)
koy(x, perde(kovan_halka, 0.5), 0.255, 0.18)
x += suz(gurultu(len(x)), None, 1800) * np.exp(-((t - 0.08) / 0.07) ** 2) * 0.1
yaz("bomba_pim", oda(x, 0.15, 0.08), 0.45, 1.2)

print("yazildi:", sorted(os.listdir(C)))
