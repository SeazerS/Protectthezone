# -*- coding: utf-8 -*-
# 27.11 (kullanici: "oyun icindeki butun sesleri oyuna uygun, atmosfere uygun ayarla"). 23.11'de kalan son sentez "cin" sesleri yeniden:
# ton_olc.py'de saf sinus tepesi (yerel tepe > 25 dB, ayni frekansta suren) cikan oyun ici efektler. Hepsi oyundaki GERCEK kayitlardan
# dilim (keles / tabanca atisi, sarjor, surgu, kovan, ayak sesi / dusme, lamba citirtisi, jenerator) + gurultu govdesi; nota / cin yok.
#   isabet_metal_1-3   : mermi sac / varil: atis catlamasi + metal klank + kisa sac titremesi + alcak kovan halkasi (eski: 2-4 kHz saf sinus, 1.35 sn)
#   bomba_sekme_1-3    : dokme demir asfaltta: dusme gumu + donuk demir tik + cakil (eski: 1.2-1.6 kHz modal cin)
#   balta_duvar_1-2    : celik duvara: agir darbe + kisa celik klanki + siva / tas dokuntusu (eski: 750 / 1100 Hz modal cin)
#   bomba_firlat       : savurma hava + kumas + kasik tiki (eski: 2.8 kHz modal ting)
#   magnum_gumleme     : alt vurus + catirti, cerceve cinlamasi yerine kayittan klank (eski: 1180 / 2350 / 3100 Hz sinus)
#   Elektrik\sebeke_pop / sebeke_kesinti / sebeke_donus / onarim_anahtar_1-3 : ampul patlamasi, role, jenerator devri, circir (eski: sinus tink / ping / hum)
#   Zafer\sonmermi_donma / _ucus / _isabet : kulak cinlamasi (6.9 kHz sinus) -> basinc hisirtisi, yiv islik tonlari -> dar bant gurultu,
#                                             uyumsuz cam akoru -> yavaslatilmis gercek atis yankisi
# python ses_uret3.py <proje kok> <cikti klasoru>
import sys, os, wave, math
import numpy as np
from kaynak_oku import oku, SR

PROJE, C = sys.argv[1], sys.argv[2]
os.makedirs(C, exist_ok=True)
rng = np.random.default_rng(27112026)


def kayit(yol): return oku(os.path.join(PROJE, yol))


W = r"Assets\Audio\Weapons" + "\\"
kovan9 = kayit(W + "BLLTShel_Bullet case 9 mm on concrete 1 (ID 1355)_BigSoundBank.com.mp3")
kovan_d = kayit(W + "KovanDusmeSesi.wav")
reload1 = kayit(W + "dragon-studio-gun-reload-504026.mp3")
reload2 = kayit(W + "dragon-studio-gun-reload-2-511308.mp3")
reload3 = kayit(W + "freesounds-4u-gun-reload-2-395177.mp3")
sarjor = kayit(W + "Sarjordoldurma.wav")
surgu = kayit(W + "u_azd0z4ksl5-kar98_rechamber-506178.mp3")
tabanca = kayit(W + "Hand Gun 3.wav")
tufek = kayit(W + "ElevenLabs_Single_rifle_shot_echoing_in_an_indoor_shooting_range.mp3")
FA = r"Assets\Standard Assets\Characters\FirstPersonCharacter\Audio" + "\\"
dusme = kayit(FA + "Land.wav")
adim1, adim2 = kayit(FA + "Footstep01.wav"), kayit(FA + "Footstep02.wav")
cizirti1, cizirti2 = kayit(r"Assets\Audio\Karantina\lamba_cizirti_1.wav"), kayit(r"Assets\Audio\Karantina\lamba_cizirti_2.wav")
jen = kayit(r"Assets\Audio\Uretilen\jenerator_ugultu.wav")


# ---------------------------------------------------------------- yardimcilar (ses_uret2 ile ayni dil)
def suz(x, alt=None, ust=None):
    n = len(x)
    X = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)


def dilim(x, bas, sure, atak=0.001, sonum=0.02, norm=True):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, min(len(y) // 2, int(atak * SR))), max(1, min(len(y) // 2, int(sonum * SR)))
    y[:na] *= np.linspace(0, 1, na); y[-ns:] *= np.linspace(1, 0, ns)
    if norm: y /= np.max(np.abs(y)) + 1e-9
    return y


def perde(x, oran):
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def perde_rampa(x, o0, o1, egri=1.0):
    n = len(x)
    oran = o0 + (o1 - o0) * (np.linspace(0, 1, n) ** egri)
    konum = np.cumsum(oran); konum = konum[konum < n - 1]
    return np.interp(konum, np.arange(n), x)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


def gurultu(n): return rng.standard_normal(n)


def patlama(sure, alt, ust, sonum, atak=0.0005):
    t = np.arange(int(SR * sure)) / SR
    return suz(gurultu(len(t)), alt, ust) * np.exp(-t / sonum) * np.minimum(t / atak, 1.0)


def hisirti(sure, alt, ust, tepeler):
    t = np.arange(int(SR * sure)) / SR
    z = np.zeros_like(t)
    for (m, w, g) in tepeler: z += g * np.exp(-((t - m) / w) ** 2)
    z *= 0.6 + 0.4 * np.abs(suz(gurultu(len(t)), None, 60)) / 0.05
    return suz(gurultu(len(t)), alt, ust) * np.clip(z, 0, 3)


def tok(sure, f0, f1, sonum):
    # govde vurusu (perdesi hizla duser): nota degil, darbe
    t = np.arange(int(SR * sure)) / SR
    f = f1 + (f0 - f1) * np.exp(-t / 0.02)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / sonum) * np.minimum(t / 0.001, 1.0)


def oda(x, sure=0.2, kazanc=0.09):
    n = int(SR * sure)
    ir = suz(gurultu(n), 300, 6000) * np.exp(-np.arange(n) / (SR * sure / 4.5))
    ir /= math.sqrt(float(np.sum(ir * ir)))
    return np.pad(x, (0, n - 1)) + np.convolve(x, ir) * kazanc


def taneler(kaynak, adet, bas, bit, alt, ust, kazanc, sonum=1.0):
    # citirti / cakil / siva kirintisi: kayittan cok kisa taneler, zamanla sonen
    y = np.zeros(int(SR * (bit + 0.05)))
    for i in range(adet):
        tz = rng.uniform(bas, bit)
        u = rng.uniform(0.004, 0.012)
        p = rng.uniform(0.0, len(kaynak) / SR - u - 0.001)
        g = kazanc * rng.uniform(0.4, 1.0) * math.exp(-(tz - bas) / sonum)
        koy(y, suz(dilim(kaynak, p, u, 0.0005, 0.003), alt, ust), tz, g)
    return y


def etkin_db(x):
    w = int(0.05 * SR); k = max(1, len(x) // w)
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) if len(x) >= w else np.array([np.sqrt(np.mean(x ** 2))])
    e = pr[pr > pr.max() * 0.01]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


def yaz(ad, x, etkin=-20.0, tepe_db=-1.0, alt=None, sag=None):
    # etkin duzeye getir, tepe sinirini yumusak asma (tanh) ile tut; sag verilirse stereo
    kanallar = [x] if sag is None else [x, sag]
    n = max(len(k) for k in kanallar)
    # once DC / alt-ses kaymasi gider (Land.wav'da DC var; olcumu sasirtiyordu)
    kanallar = [suz(np.pad(k, (0, n - len(k))), 25, None) for k in kanallar]
    ort = sum(kanallar) / len(kanallar)
    g = 10 ** ((etkin - etkin_db(ort)) / 20)
    sinir = 10 ** (tepe_db / 20)
    cik = []
    for k in kanallar:
        k = k - np.mean(k)
        k = k * g
        k = np.where(np.abs(k) > sinir * 0.7, np.sign(k) * (sinir * 0.7 + sinir * 0.3 * np.tanh((np.abs(k) - sinir * 0.7) / (sinir * 0.3))), k)
        u = min(len(k), int(0.004 * SR)); k[-u:] *= np.linspace(1, 0, u)
        cik.append(k)
    klasor = os.path.join(C, alt) if alt else C
    os.makedirs(klasor, exist_ok=True)
    veri = np.stack(cik, axis=1) if len(cik) > 1 else cik[0]
    with wave.open(os.path.join(klasor, ad + ".wav"), "wb") as w:
        w.setnchannels(len(cik)); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(veri, -1, 1) * 32767).astype("<i2").tobytes())
    print("%-18s %5.2f sn  etkin %6.1f  tepe %5.1f dB" % (ad, n / SR, etkin_db(sum(cik) / len(cik)), 20 * math.log10(np.abs(veri).max() + 1e-12)))


# ---------------------------------------------------------------- kayittan dilimler
catlama = suz(dilim(tabanca, 0.036, 0.016, 0.0003, 0.006), 2000, None)      # atisin ilk catlamasi (darbe aninin kirbaci)
klank = dilim(reload2, 0.290, 0.09, 0.0005, 0.03)                          # keles kolu klanki (gercek metal)
klank2 = dilim(reload2, 1.004, 0.10, 0.0005, 0.04)
klank_ince = dilim(reload1, 0.934, 0.09, 0.0005, 0.03)
halka = dilim(kovan9, 0.266, 0.16, 0.0005, 0.06)                           # kovan halkasi (gercek pirinc)
tink = dilim(kovan9, 0.072, 0.03, 0.0003, 0.012)
tink_ince = dilim(kovan9, 0.197, 0.05, 0.0003, 0.02)
tink3 = dilim(kovan9, 0.336, 0.08, 0.0003, 0.03)
kovan_tik = dilim(kovan_d, 0.037, 0.05, 0.0003, 0.02)
gum = dilim(dusme, 0.077, 0.13, 0.0005, 0.05)                              # yere dusme gumu
gum1 = dilim(dusme, 0.007, 0.16, 0.0005, 0.06)
gum3 = dilim(dusme, 0.147, 0.07, 0.0005, 0.03)
surtme = dilim(adim2, 0.067, 0.07, 0.0005, 0.03)
adim_vur = dilim(adim1, 0.042, 0.06, 0.0005, 0.03)
tik_kucuk = dilim(reload1, 0.566, 0.016, 0.0003, 0.006)                    # kucuk mekanik tik
role = dilim(reload3, 0.516, 0.03, 0.0003, 0.012)                          # role / kuru tetik tiki
role2 = dilim(reload3, 0.605, 0.07, 0.0005, 0.03)
sarjor_tik = dilim(sarjor, 0.182, 0.045, 0.0003, 0.02)

# ================================================================ ISABET METAL (3)
for i, (pk, pk2, ph, sure) in enumerate(((1.25, 0.85, 0.45, 0.62), (1.45, 0.95, 0.52, 0.55), (1.1, 0.78, 0.4, 0.66)), 1):
    x = np.zeros(int(SR * sure))
    koy(x, catlama, 0.0, 0.55)
    koy(x, perde(klank, pk), 0.002, 1.0)
    koy(x, perde(klank_ince, pk2), 0.004, 0.55)
    hk = suz(perde(halka, ph), 900, 7000)
    hk *= np.exp(-np.arange(len(hk)) / (SR * 0.045))                          # pirinc halkasi asagi, kisa: cin olarak kalmasin
    koy(x, hk, 0.006, 0.14)
    t = np.arange(int(SR * 0.16)) / SR
    titre = suz(gurultu(len(t)), 1400, 6500) * np.exp(-t / 0.035) * (0.55 + 0.45 * np.sign(np.sin(2 * np.pi * rng.uniform(28, 42) * t)))
    koy(x, titre, 0.003, 0.22)
    koy(x, suz(perde(gum3, 1.7), 180, None), 0.0, 0.3)
    koy(x, taneler(cizirti1, 5, 0.01, 0.08, 2500, 9000, 0.12, 0.05), 0.0, 1.0)
    yaz("isabet_metal_%d" % i, oda(x, 0.18, 0.06), -21.0, -3.0)

# ================================================================ BOMBA SEKMESI (3): dokme demir asfaltta
for i, (pg, pt, sure) in enumerate(((1.7, 0.36, 0.42), (1.9, 0.4, 0.4), (1.55, 0.33, 0.45)), 1):
    x = np.zeros(int(SR * sure))
    koy(x, perde(gum, pg), 0.0, 1.0)
    koy(x, suz(perde(kovan_tik, pt), 300, 5000), 0.001, 0.5)                  # demir govdenin donuk tiki (pirinc kovan asagi)
    koy(x, perde(surtme, 1.25), 0.004, 0.45)
    koy(x, taneler(cizirti2, int(rng.integers(4, 8)), 0.004, 0.07, 3000, 10000, 0.16, 0.05), 0.0, 1.0)
    koy(x, tok(0.08, 200, 130, 0.02), 0.0, 0.25)
    yaz("bomba_sekme_%d" % i, oda(x, 0.2, 0.08), -23.0, -3.0)

# ================================================================ BALTA DUVARA (2)
for i, (pg, pk, sure) in enumerate(((1.2, 0.72, 0.5), (1.05, 0.62, 0.5)), 1):
    x = np.zeros(int(SR * sure))
    koy(x, perde(gum1, pg), 0.0, 1.0)
    koy(x, perde(adim_vur, 0.8), 0.0, 0.5)
    koy(x, perde(klank, pk)[:int(SR * 0.07)] * np.linspace(1, 0.2, int(SR * 0.07))[:len(perde(klank, pk)[:int(SR * 0.07)])], 0.001, 0.5)
    koy(x, tok(0.15, 150, 85, 0.035), 0.0, 0.35)
    koy(x, taneler(cizirti1, 9, 0.02, 0.28, 700, 6000, 0.3, 0.12), 0.0, 1.0)  # siva / tas dokuntusu
    t = np.arange(int(SR * 0.3)) / SR
    koy(x, suz(gurultu(len(t)), 1800, 7000) * np.exp(-t / 0.09) * np.minimum(t / 0.01, 1), 0.01, 0.1)
    yaz("balta_duvar_%d" % i, oda(x, 0.2, 0.07), -18.0, -1.0)

# ================================================================ BOMBA FIRLAT
x = np.zeros(int(SR * 0.36)); t = np.arange(len(x)) / SR
hava = gurultu(len(x))
parca = 30; y = np.zeros(len(x))
for k in range(parca):
    a, b = k * len(x) // parca, (k + 1) * len(x) // parca
    u = (a + b) / 2 / SR
    f = np.interp(u, [0, 0.09, 0.15, 0.25, 0.36], [350, 520, 1500, 700, 420])
    seg = suz(hava[max(0, a - 400):min(len(x), b + 400)], f / 1.6, f * 1.6)
    y[a:b] = seg[a - max(0, a - 400):a - max(0, a - 400) + (b - a)]
y *= np.exp(-((t - 0.15) / 0.065) ** 2)
koy(x, y / (np.max(np.abs(y)) + 1e-9), 0.0, 1.0)
koy(x, hisirti(0.2, 300, 3000, [(0.05, 0.04, 1.0)]), 0.0, 0.25)
koy(x, perde(tink, 0.7), 0.135, 0.22)                                            # kasik (kol) birakilir
koy(x, perde(sarjor_tik, 1.4), 0.14, 0.18)
yaz("bomba_firlat", x, -23.0, -6.0)

# ================================================================ MAGNUM GUMLEMESI (atisin altina)
n = int(SR * 0.42); t = np.arange(n) / SR; x = np.zeros(n)
f = 38 + 95 * np.exp(-t / 0.018)
x += np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.09)
x += 0.3 * np.sin(2 * np.pi * np.cumsum(f * 2.02) / SR) * np.exp(-t / 0.05)
x += suz(gurultu(n), 700, 6500) / 3.0 * np.exp(-t / 0.011) * 0.9
x += 0.4 * tok(0.42, 190, 165, 0.045)
koy(x, suz(perde(klank, 0.62), None, 5000), 0.002, 0.16)                          # cerceve / tambur: kayittan klank
koy(x, suz(perde(klank2, 0.7), None, 5000), 0.004, 0.08)
yaz("magnum_gumleme", x, -20.0, -2.0)

# ================================================================ ELEKTRIK
# ampul patlamasi: cat + cam kirintilari (kovan tinkleri) + kivilcim citirtisi + govde
x = np.zeros(int(SR * 0.55))
koy(x, patlama(0.05, 900, None, 0.01), 0.0, 1.0)
koy(x, perde(tink_ince, 0.85), 0.012, 0.35)
koy(x, perde(tink3, 0.95), 0.03, 0.25)
koy(x, perde(tink, 1.1), 0.055, 0.15)
koy(x, suz(cizirti1, 1800, 9000), 0.03, 0.5)
koy(x, suz(perde(gum3, 2.0), 150, None), 0.0, 0.35)
yaz("sebeke_pop", oda(x, 0.15, 0.06), -23.0, -2.5, alt="Elektrik")

# hat kesintisi: role + jenerator ugultusu duser + citirti
x = np.zeros(int(SR * 0.55)); t = np.arange(len(x)) / SR
koy(x, role, 0.0, 0.9)
koy(x, perde(role2, 0.9), 0.012, 0.4)
m = dilim(jen, 0.6, 0.6, 0.005, 0.05)
m = perde_rampa(m, 1.0, 0.4, 0.8)
tm = np.arange(len(m)) / SR
m *= np.exp(-tm / 0.17)
koy(x, suz(m, 60, 2500), 0.004, 0.7)
koy(x, suz(dilim(cizirti2, 0.08, 0.12, 0.001, 0.03), 2500, 9000), 0.02, 0.35)
yaz("sebeke_kesinti", x, -23.0, -4.4, alt="Elektrik")

# hat geri geldi: role + jenerator devri yukselir + ampul isinirken titrek citirti (ping yok)
x = np.zeros(int(SR * 0.9)); t = np.arange(len(x)) / SR
koy(x, role, 0.0, 0.9)
koy(x, perde(role2, 1.0), 0.015, 0.35)
m = dilim(jen, 1.0, 0.85, 0.01, 0.05)
m = perde_rampa(m, 0.5, 1.05, 0.6)
tm = np.arange(len(m)) / SR
m *= np.minimum(1, tm / 0.25) * np.exp(-np.maximum(0, tm - 0.45) / 0.25)
koy(x, suz(m, 50, 3000), 0.02, 0.6)
koy(x, taneler(cizirti1, 10, 0.06, 0.6, 1500, 6000, 0.25, 0.5), 0.0, 1.0)
koy(x, perde(sarjor_tik, 0.9), 0.3, 0.18)                                         # kontaktor oturur
yaz("sebeke_donus", oda(x, 0.2, 0.06), -19.5, -4.4, alt="Elektrik")

# circir anahtar: 7-9 kayittan tik + sonunda somun oturur (sinus tok yerine klank)
for k in range(3):
    x = np.zeros(int(SR * 0.42))
    adet = 7 + k
    for i in range(adet):
        tz = 0.02 + i * 0.026 * (1 + 0.05 * k) + rng.uniform(-0.002, 0.002)
        koy(x, perde(tik_kucuk, rng.uniform(1.5, 1.9) + 0.1 * k), tz, rng.uniform(0.6, 1.0))
        koy(x, suz(perde(tink, rng.uniform(1.3, 1.6)), 3000, None), tz + 0.001, 0.15)
    tz = 0.02 + adet * 0.026 * (1 + 0.05 * k) + 0.02
    koy(x, perde(klank, 0.75 + 0.05 * k)[:int(SR * 0.06)], tz, 0.7)
    koy(x, tok(0.1, 200 + 20 * k, 120, 0.025), tz, 0.35)
    yaz("onarim_anahtar_%d" % (k + 1), x, -22.0, -3.1, alt="Elektrik")


# ================================================================ SON MERMI (stereo, 18.11 sonmermi_ses.py'nin cinsiz hali)
def smooth(v):
    v = np.clip(v, 0.0, 1.0); return v * v * (3 - 2 * v)


def yanki_tepki(sure, tau, hi, tohum):
    r = np.random.default_rng(tohum); n = int(sure * SR)
    ir = suz(r.standard_normal(n) * np.exp(-np.arange(n) / SR / tau), 120, hi)
    ir[: int(0.004 * SR)] *= np.linspace(0, 1, int(0.004 * SR)); return ir / np.sqrt(np.sum(ir ** 2))


def yanki(x, ir):
    n = len(x) + len(ir); boy = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, boy) * np.fft.rfft(ir, boy), boy)[: len(x)]


def tepe(x, db): return x * (10 ** (db / 20.0) / (np.max(np.abs(x)) + 1e-12))


def yerlestir(h, x, t0, k=1.0): koy(h, x, t0, k)


def zarf_son(x, sure):
    n = int(sure * SR); x = x[:n] if len(x) >= n else np.pad(x, (0, n - len(x)))
    t = np.arange(n) / SR
    return x * smooth(t / 0.004) * (1.0 - smooth((t - (sure - 0.25)) / 0.24))


IR = yanki_tepki(3.0, 0.9, 7000, 5); IR_R = yanki_tepki(3.0, 0.9, 7000, 6)

# donma: derin alt vurus + ters cekilen hava + basinc hisirtisi (kulak dolmasi; sinus cinlama degil) + iki yavas kalp atisi
S = 2.6; N = int(S * SR); t = np.arange(N) / SR
sol = np.zeros(N); sag = np.zeros(N)
n = int(1.6 * SR); tt = np.arange(n) / SR
alt_ = np.sin(2 * np.pi * np.cumsum(62 * np.exp(-tt / 0.18) + 24) / SR) * np.exp(-tt / 0.55)
govde = suz(gurultu(n), 30, 400) * np.exp(-tt / 0.08) * 0.6
x = np.zeros(N); yerlestir(x, tepe(alt_ + govde, -4), 0.0)
sol += x + 0.3 * yanki(x, IR); sag += x + 0.3 * yanki(x, IR_R)
n = int(0.5 * SR); tt = np.arange(n) / SR
emis = suz(gurultu(n), 400, 9000) * (tt / 0.5) ** 3
x = np.zeros(N); yerlestir(x, tepe(emis, -16), 0.0)
x[:n] = x[:n][::-1]
sol += x * 0.9; sag += np.roll(x, 40)
basinc_l = suz(gurultu(N), 4500, 8500) * smooth(t / 0.2) * np.exp(-t / 1.4)
basinc_r = suz(gurultu(N), 4500, 8500) * smooth(t / 0.2) * np.exp(-t / 1.4)
sol += tepe(basinc_l, -33); sag += tepe(basinc_r, -34)
for ta, g in ((0.55, 1.0), (1.55, 0.8)):
    for ofs, amp, f0 in ((0.0, 1.0, 60.0), (0.26, 0.7, 70.0)):
        n = int(0.4 * SR); tt = np.arange(n) / SR
        k_ = np.sin(2 * np.pi * np.cumsum(30 + (f0 - 30) * np.exp(-tt / 0.05)) / SR) * np.exp(-tt / 0.09)
        x = np.zeros(N); yerlestir(x, k_ * amp * g, ta + ofs)
        sol += tepe(x, -12); sag += tepe(x, -12)
yaz("sonmermi_donma", zarf_son(np.tanh(sol * 1.1) * 0.92, S), -16.7, -4.5, alt="Zafer", sag=zarf_son(np.tanh(sag * 1.1) * 0.92, S))

# ucus: havayi yaran hisirti + yivden donen hava (dar bant gurultu, sinus degil) + alttan basinc
S = 2.6; N = int(S * SR); t = np.arange(N) / SR


def bant_kayan(ham, fc, q):
    c = np.empty(len(ham)); alt_b = band = 0.0
    for i in range(len(ham)):
        f_ = 2.0 * math.sin(math.pi * fc[i] / SR); alt_b += f_ * band; yuk = ham[i] - alt_b - q * band; band += f_ * yuk; c[i] = band
    return c / (np.max(np.abs(c)) + 1e-9)


c = bant_kayan(gurultu(N), 900 + 2600 * (t / S) ** 1.3, 0.35)
isl = bant_kayan(gurultu(N), 1450 + 600 * (t / S), 0.12) + 0.6 * bant_kayan(gurultu(N), 2210 + 900 * (t / S), 0.12)
isl *= 0.6 + 0.4 * np.sin(2 * np.pi * 26 * t)
dalga = suz(gurultu(N), 40, 140); dalga /= np.max(np.abs(dalga)) + 1e-9
gov = c * 0.7 + isl * 0.2 + dalga * 0.3
gov *= smooth(t / 0.12)
gs = gov + 0.15 * yanki(gov, IR); gd = np.roll(gov, 60) + 0.15 * yanki(gov, IR_R)
yaz("sonmermi_ucus", zarf_son(np.tanh(tepe(gs, -6) * 1.1) * 0.92, S), -22.1, -8.3, alt="Zafer", sag=zarf_son(np.tanh(tepe(gd, -6) * 1.1) * 0.92, S))

# isabet: islak et + kemik catirtisi + derin dusus + agir cekim kuyrugu (gercek tufek yankisi yarim hizda; cam akoru gitti)
S = 3.6; N = int(S * SR); t = np.arange(N) / SR
n = int(1.2 * SR); tt = np.arange(n) / SR
et = suz(gurultu(n), 120, 2600) * np.exp(-tt / 0.05) + suz(gurultu(n), 60, 500) * np.exp(-tt / 0.12) * 0.8
islak = suz(gurultu(n), 600, 5000) * np.exp(-tt / 0.03) * (0.6 + 0.4 * np.sign(np.sin(2 * np.pi * 38 * tt)))
kemik = np.zeros(n)
for k in range(5):
    i0 = int(rng.uniform(0.004, 0.05) * SR); L = 500
    kemik[i0:i0 + L] += suz(gurultu(L), 1800, 9000) * np.exp(-np.arange(L) / 120) * rng.uniform(0.6, 1.0)
dusus = np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.25) + 26) / SR) * np.exp(-tt / 0.6)
x = np.zeros(N)
yerlestir(x, tepe(et, -6), 0.0); yerlestir(x, tepe(islak, -10), 0.0); yerlestir(x, tepe(kemik, -9), 0.0); yerlestir(x, tepe(dusus, -5), 0.01)
kuy = perde(dilim(tufek, 0.25, 2.3, 0.05, 0.4, True), 0.5)[: N]
kuy = suz(kuy, 60, 1800) * smooth((np.arange(len(kuy)) / SR - 0.05) / 0.5)
yerlestir(x, tepe(kuy, -18), 0.1)
sol = x + 0.45 * yanki(x, IR); sag = np.roll(x, 25) + 0.45 * yanki(x, IR_R)
yaz("sonmermi_isabet", zarf_son(np.tanh(sol * 1.1) * 0.92, S), -18.9, -3.4, alt="Zafer", sag=zarf_son(np.tanh(sag * 1.1) * 0.92, S))
