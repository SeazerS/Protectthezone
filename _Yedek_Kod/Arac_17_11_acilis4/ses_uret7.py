"""acilis girisi sesi, 7. surum "SEBEKE". zaman cizelgesi SebekeSinematik.cs ile AYNI olmali.
Oyunun kendi kayitlari (ffmpeg ile cozulur) + sentez: ruzgar, gece bocekleri (lambalar olunce susar), jenerator ugultusu (her lamba olumunde perde duser,
sonunda bogulur), lamba viziltisi, cizirtilar + patlama, karanlikta adimlar / inlemeler / metal gicirtisi, projektor elektrik ugultusu, kivilcim,
yaklasan suru, jenerator marsi + butun isiklarin ayni anda yanmasi (tok elektrik vurusu), korku vurusu + cigliklar + boss kukremesi + kosan zombi,
carpma, kesim sonrasi cinlama, pompali surgu (bizim cevabimiz), sonum.
kullanim: python ses_uret7.py <proje koku> <cikti klasoru>
"""
import os, sys, subprocess
import numpy as np

SR = 44100
PROJE = sys.argv[1]
CIKTI = sys.argv[2]
os.makedirs(CIKTI, exist_ok=True)
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
if not os.path.exists(FF): FF = "ffmpeg"
rng = np.random.default_rng(1707)

# ---- zaman cizelgesi (SebekeSinematik.cs) ----
T_PERDE = 1.4
LAMBALAR = {  # ad: (titreme baslar, olur, uzaklik m, buyuk)
    "Le": (1.5, 2.0, 68, False), "Ld": (3.0, 3.5, 57, False), "Lc": (4.4, 5.1, 39, True), "Lb": (6.0, 6.8, 22, True),
    "DuvarSag": (7.3, 7.95, 16, True), "DuvarSol": (8.25, 8.9, 12, True), "La": (9.2, 10.1, 4.5, True),
    "ProjSol": (10.6, 11.4, 4, True), "ProjSag": (11.75, 12.6, 4, True), "Arka": (12.9, 13.3, 12, False),
}
T_KIVILCIM, T_KICK, T_ISIK, T_SALDIRI, T_KES, T_SON = 14.0, 15.55, 15.75, 16.15, 16.8, 19.5
N = int(SR * T_SON)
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


def oku(yol_goreli, mono=True):
    """oyun kaydi (wav / mp3) -> float64, SR; mono ya da (n,2)"""
    yol = os.path.join(PROJE, "Assets", "Audio", yol_goreli)
    out = subprocess.run([FF, "-v", "error", "-i", yol, "-f", "f32le", "-ac", "2", "-ar", str(SR), "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(out, dtype=np.float32).reshape(-1, 2).astype(np.float64)
    return x.mean(axis=1) if mono else x


def yerlestir(hedef, x, t0, kazanc=1.0):
    i = int(t0 * SR)
    j = min(len(hedef), i + len(x))
    if i < len(hedef) and j > i:
        hedef[i:j] += x[: j - i] * kazanc


def zarfla(x, giris=0.008, cikis=0.02):
    n = len(x); e = np.ones(n)
    a, b = int(giris * SR), int(cikis * SR)
    if a: e[:a] = np.linspace(0, 1, a)
    if b: e[-b:] *= np.linspace(1, 0, b)
    return x * e


def tepe(x, db):
    return x * (10 ** (db / 20.0) / (np.max(np.abs(x)) + 1e-12))


def rms_hedef(x, db):
    m = np.abs(x) > np.max(np.abs(x)) * 0.01
    return x * (10 ** (db / 20.0) / (np.sqrt(np.mean(x[m] ** 2)) + 1e-12))


def perde(x, oran):
    """yeniden ornekleme ile perde / hiz (oran > 1 tiz + kisa)"""
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def dongu(x, sure, cap=0.25):
    """capraz gecisli dongu"""
    n = int(sure * SR); c = int(cap * SR)
    out = np.zeros(n); pos = 0; parca = len(x)
    while pos < n:
        seg = x.copy()
        if c and parca > 2 * c:
            seg[:c] *= np.linspace(0, 1, c); seg[-c:] *= np.linspace(1, 0, c)
        j = min(n, pos + parca)
        out[pos:j] += seg[: j - pos]
        pos += parca - c
    return out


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


IR_SOKAK = yanki_tepki(1.6, 0.4, 5200, 31)
IR_SOKAK_R = yanki_tepki(1.6, 0.4, 5200, 32)
IR_UZAK = yanki_tepki(3.0, 0.9, 2400, 21)
IR_UZAK_R = yanki_tepki(3.0, 0.9, 2400, 22)


def uzak(x, hi=900, kuru=0.3):
    y = filtre(x, 80, hi)
    pad = np.concatenate([y, np.zeros(int(3.0 * SR))])
    return kuru * pad + yanki(pad, IR_UZAK), kuru * pad + yanki(pad, IR_UZAK_R)


def yaz(yol, x, kanal):
    import wave
    pcm = (np.clip(x, -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(kanal); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())


def db(x): return 20 * np.log10(x + 1e-9)


# ---------------- katmanlar ----------------
sol = np.zeros(N); sag = np.zeros(N)
def ekle(x, k1=1.0, k2=1.0, kay=0): sol[:] += x * k1; sag[:] += np.roll(x, kay) * k2
def ekle_st(a, b, k=1.0):
    for hedef, x in ((sol, a), (sag, b)):
        m = min(N, len(x)); hedef[:m] += x[:m] * k

ruzgar = oku(r"Karantina\ruzgar_gece.wav", mono=False)
bocek = oku(r"Karantina\gece_bocekleri.wav", mono=False)
vizilti = oku(r"Karantina\lamba_vizilti.wav")
cizirti = [oku(r"Karantina\lamba_cizirti_1.wav"), oku(r"Karantina\lamba_cizirti_2.wav")]
jen = oku(r"Uretilen\jenerator_ugultu.wav")
ekutu = oku(r"Uretilen\elektrik_kutusu_ugultu.wav")
carpma_e = [oku(r"Uretilen\elektrik_carpma_1.wav"), oku(r"Uretilen\elektrik_carpma_2.wav"), oku(r"Uretilen\elektrik_carpma_3.wav")]
inleme = [oku(r"Karantina\uzak_inleme_%d.wav" % i) for i in (1, 2, 3, 4)]
gicirti = [oku(r"Karantina\metal_gicirti_1.wav"), oku(r"Karantina\metal_gicirti_2.wav")]
normal = oku(r"Enemy\Normal.mp3"); scream = oku(r"Enemy\Scream.mp3"); steps = oku(r"Enemy\Steps.mp3"); ghost = oku(r"Enemy\Ghost_Run.mp3")
dev = oku(r"Enemy\michael_t_p_l-zombie-uttering-1-408078.mp3")
boss = oku(r"Uretilen\boss_geliyor.wav")
surgu_ac = oku(r"Uretilen\surgu_ac.wav"); surgu_kapa = oku(r"Uretilen\surgu_kapa.wav")
siren = oku(r"Karantina\uzak_siren_1.wav")

# --- ortam: ruzgar hep, bocekler lambalar sonerken susar (10.1'de bizim lamba olunce tam sessiz) ---
w = np.zeros((N, 2))
w[: min(N, len(ruzgar))] = ruzgar[:N]
w_zarf = (0.7 + 0.3 * smooth(t / 6.0)) * (1.0 - 0.5 * smooth((t - 12.6) / 0.4)) * (1.0 - smooth((t - T_KES) / 0.3))
# ruzgar alcak gecisli (tiz hisirti olmasin), sessiz
ekle_st(rms_hedef(filtre(w[:, 0], None, 1800), -39) * w_zarf, rms_hedef(filtre(w[:, 1], None, 1800), -39) * w_zarf)
b = np.zeros((N, 2)); b[: min(N, len(bocek))] = bocek[:N]
b_zarf = (1.0 - smooth((t - 6.6) / 3.2))     # Lb olunce azalir, La'da biter
ekle_st(rms_hedef(b[:, 0], -43) * b_zarf, rms_hedef(b[:, 1], -43) * b_zarf)
# uzak siren: basta cok hafif, bir kez
sa, sb = uzak(zarfla(siren[: int(9 * SR)], 0.5, 1.5), 1400, 0.15)
ss = np.zeros(N); yerlestir(ss, tepe(sa, -36), 0.6); ss2 = np.zeros(N); yerlestir(ss2, tepe(sb, -36), 0.6)
ekle_st(ss, ss2)

# --- jenerator: ugultu dongusu, her lamba olumunde perde bir adim duser, 12.6'dan sonra bogulur, 13.3'te durur; 15.55 mars, 15.75 tam ---
olumler = sorted(v[1] for v in LAMBALAR.values())
jen_l = dongu(jen, T_SON, 0.3)
# perde kaymasi: zaman bagimli yeniden ornekleme (adim adim yavaslama)
hiz = np.ones(N)
for k, to in enumerate(olumler):
    hiz -= 0.012 * smooth((t - to) / 0.25)
hiz *= 1.0 - 0.35 * smooth((t - 12.6) / 0.7)                 # bogulma
hiz = np.where(t >= 13.3, 1.0, hiz)
faz = np.cumsum(hiz) ; faz = faz / faz[-1] * (N - 1)
jen_p = np.interp(faz, np.arange(N), jen_l)
jen_zarf = smooth(t / 0.8) * (1.0 - smooth((t - 12.6) / 0.7) * 0.6) * (1.0 - smooth((t - 13.1) / 0.25))
# bogulurken oksuruk: ugultuyu kesen bosluklar
for ta in (12.75, 12.95, 13.08):
    jen_zarf *= 1.0 - 0.9 * np.exp(-((t - ta) / 0.045) ** 2)
# mars + yeniden calisma
jen_zarf += smooth((t - T_ISIK + 0.08) / 0.12) * (1.0 - smooth((t - T_KES) / 0.4)) * 1.3
jen_s = rms_hedef(jen_p, -30) * jen_zarf
ekle(jen_s, 1.0, 0.9, 7)
# marş motoru: yukselen testere + dislilerin tikirtisi
n = int(0.35 * SR); tt = np.arange(n) / SR
f = 60 + 220 * (tt / 0.35) ** 0.7
mars = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)) * 0.4 + gurultu(n, 800, 5000) * 0.3 * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 28 * tt)))
mars = filtre(mars, 70, 4000) * np.sin(np.pi * tt / 0.35) ** 0.5
mm = np.zeros(N); yerlestir(mm, tepe(mars, -16), T_KICK); ekle(mm, 1.0, 0.85, 5)
# tutma: tok patlama + alcak vurus
n = int(0.5 * SR); tt = np.arange(n) / SR
tut = np.sin(2 * np.pi * np.cumsum(55 * np.exp(-tt / 0.12) + 38) / SR) * np.exp(-tt / 0.25) + gurultu(n, 60, 900) * np.exp(-tt / 0.06) * 0.8
tm = np.zeros(N); yerlestir(tm, tepe(tut, -10), T_ISIK - 0.06); ekle(tm, 1.0, 1.0, 3)

# --- lamba viziltisi: yakin lambalar duyulur; olunce susar ---
viz = dongu(vizilti, T_SON, 0.2)
for ad, (tb, to, d, buyuk) in LAMBALAR.items():
    if ad.startswith("Proj"): continue
    sev = -39 - 14 * np.log10(max(1.0, d / 4.5))
    if sev < -60: continue
    z = (1.0 - smooth((t - to) / 0.03))
    # titrerken kesik kesik
    tit = np.ones(N)
    m = (t >= tb) & (t < to)
    tit[m] = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * 37 * t[m]))
    z *= tit
    z += smooth((t - T_ISIK) / 0.05) * (1.0 - smooth((t - T_KES) / 0.1))
    pan = 0.5 + 0.5 * (1 if ad in ("DuvarSag", "La", "Lc", "Le", "ProjSag") else -1) * 0.5
    ekle(rms_hedef(viz, sev) * z, 1 - pan * 0.6, 0.4 + pan * 0.6, 11)
# projektor elektrik kutusu ugultusu
ek = dongu(ekutu, T_SON, 0.3)
pz = (1.0 - smooth((t - 12.6) / 0.03)) + smooth((t - T_ISIK) / 0.05) * (1.0 - smooth((t - T_KES) / 0.1))
m = (t >= 10.6) & (t < 12.6)
pz2 = np.ones(N); pz2[m] = 0.55 + 0.45 * np.sign(np.sin(2 * np.pi * 23 * t[m]))
ekle(rms_hedef(ek, -36) * pz * pz2, 1.0, 1.0, 9)

# --- lamba olumleri: cizirtilar + patlama (tink) + uzaktakiler yankili ---
def pop(buyuk):
    n = int(0.45 * SR); tt = np.arange(n) / SR
    x = sum(np.sin(2 * np.pi * f * tt) * a for f, a in ((2100.0, 1.0), (3300.0, 0.6), (5200.0, 0.4))) * np.exp(-tt / (0.05 if buyuk else 0.03))
    x += gurultu(n, 1500, 9000) * np.exp(-tt / 0.012) * (1.2 if buyuk else 0.8)
    x += np.sin(2 * np.pi * np.cumsum(90 * np.exp(-tt / 0.08) + 50) / SR) * np.exp(-tt / 0.15) * (0.9 if buyuk else 0.3)   # tok elektrik vurusu
    return x
for ad, (tb, to, d, buyuk) in LAMBALAR.items():
    sev = -7 - 14 * np.log10(max(1.0, d / 4.0))
    uz = d > 20
    if uz: sev += 9    # uzaktakiler yankiyla geliyor, uzak() zaten kisiyor; patlama duyulsun
    # cizirtilar titreme boyunca
    for k in range(3 if buyuk else 2):
        c = cizirti[k % 2]
        c = zarfla(filtre(c, 300, 9000), 0.003, 0.03)
        ta = tb + (to - tb) * (0.1 + 0.35 * k) + rng.uniform(-0.03, 0.03)
        x = np.zeros(N); yerlestir(x, tepe(c, sev - 4), ta)
        if uz:
            a, bb = uzak(x[: int((ta + 1.5) * SR)], 2600, 0.35); ekle_st(a, bb)
        else: ekle(x, 1.0, 0.9, 4)
    p = tepe(pop(buyuk), sev)
    x = np.zeros(N); yerlestir(x, p, to - 0.02)
    if uz:
        a, bb = uzak(x[: int((to + 2.0) * SR)], 3000, 0.4); ekle_st(a, bb)
    else:
        ekle(x + 0.35 * yanki(x, IR_SOKAK), 1.0, 0.9, 5)

# --- karanlikta figurler: her lamba olumunden sonra kisa bir sey ---
def adim_sesi(t0, sev, uzaklik):
    n = int(0.22 * SR)
    i0 = int(rng.uniform(0, len(steps) - n))
    p = zarfla(filtre(steps[i0:i0 + n], 90, 3200 if uzaklik < 10 else 1400), 0.004, 0.06)
    x = np.zeros(N); yerlestir(x, tepe(p, sev), t0)
    ekle(x + 0.3 * yanki(x, IR_SOKAK), 1.0, 0.9, 6)
def inilti(t0, sev, hi, kaynak=None):
    src = kaynak if kaynak is not None else inleme[int(rng.integers(0, 4))]
    x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(src, 100, hi), 0.05, 0.2), sev), t0)
    a, bb = uzak(x[: int((t0 + len(src) / SR + 1.5) * SR)], hi, 0.4); ekle_st(a, bb)
inilti(5.3, -30, 900)                               # dev, 39 m
adim_sesi(7.05, -30, 22); adim_sesi(7.2, -31, 22)
inilti(8.05, -26, 1400)
g = zarfla(filtre(gicirti[0][: int(1.6 * SR)], 150, 5000), 0.05, 0.3); x = np.zeros(N); yerlestir(x, tepe(g, -27), 9.0); ekle(x + 0.4 * yanki(x, IR_SOKAK), 0.6, 1.0, 8)
for ta in (10.2, 10.33, 10.5, 10.72, 10.95, 11.5, 11.7, 12.0, 12.2): adim_sesi(ta, -24 + rng.uniform(-3, 2), 6)
# dev hirilti yakindan (10.1'den sonra)
h, _, _ = (lambda x, s: (x[int(np.argmax(np.convolve(x ** 2, np.ones(int(s * SR)), "valid"))):][: int(s * SR)], 0, 0))(dev, 0.8)
x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(h, 120, 4500), 0.01, 0.1), -22), 10.35); ekle(x + 0.3 * yanki(x, IR_SOKAK), 1.0, 0.8, 5)

# --- karanlik 12.6-15.55: ruzgar + suru yaklasir (adimlar cogalir, inlemeler yakinlasir, barikat gicirdar), nefesimiz ---
ta = 13.0
while ta < T_KICK:
    u = (ta - 13.0) / (T_KICK - 13.0)
    adim_sesi(ta, -30 + 12 * u + rng.uniform(-2, 2), 8 - 6 * u)
    ta += 0.32 - 0.2 * u
for t0, sev in ((13.4, -28), (13.9, -24), (14.5, -21), (15.0, -18)):
    src = normal[int(rng.uniform(0, 3) * SR):][: int(1.4 * SR)]
    x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(src, 120, 2600), 0.05, 0.2), sev), t0)
    ekle(x + 0.35 * yanki(x, IR_SOKAK), 0.7 + 0.3 * rng.random(), 0.7 + 0.3 * rng.random(), int(rng.integers(3, 12)))
g = zarfla(filtre(gicirti[1][: int(2.4 * SR)], 120, 4000), 0.1, 0.5); x = np.zeros(N); yerlestir(x, tepe(g, -22), 14.55); ekle(x, 1.0, 0.7, 6)
# cok yakin, kuru bir nefes / hirilti (15.05)
x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(h, 90, 6000), 0.02, 0.15), -13), 15.05); ekle(x, 1.0, 0.8, 2)
# kivilcim (karanlikta irkiltir)
x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(carpma_e[0], 300, 12000), 0.001, 0.05), -4), T_KIVILCIM)
yerlestir(x, tepe(zarfla(filtre(carpma_e[2][: int(0.25 * SR)], 300, 12000), 0.001, 0.05), -12), T_KIVILCIM + 0.09)
ekle(x + 0.3 * yanki(x, IR_SOKAK), 0.6, 1.0, 3)
# bizim nefesimiz: 10'dan sonra duyulur, karanlikta tutulur, isikta kesik haykiris
def soluk(sure, lo, hi, guc, giris=1.6):
    n = int(sure * SR); tt = np.arange(n) / SR
    g = gurultu(n, lo, hi); g = g + 0.6 * filtre(g, 550, 1300)
    return g * np.sin(np.pi * tt / sure) ** giris * guc
nf = np.zeros(N)
ta = 9.4
while ta < 12.5:
    u = (ta - 9.4) / 3.1
    yerlestir(nf, soluk(0.42, 300, 2400, 0.35 + 0.35 * u), ta); yerlestir(nf, soluk(0.4, 200, 1600, 0.4 + 0.3 * u, 0.8), ta + 0.48)
    ta += 1.25 - 0.45 * u
yerlestir(nf, soluk(0.16, 600, 4500, 1.0, 0.5), 12.62)        # nefes tutulur
for ta in (14.05, 14.6, 15.1): yerlestir(nf, soluk(0.22, 300, 2800, 0.7, 0.8), ta)
yerlestir(nf, soluk(0.3, 500, 3500, 1.3, 0.6), T_ISIK + 0.1)   # irkilme
ekle(tepe(nf, -17), 1.0, 1.0, 11)

# --- gerilim: 9.2'den 12.6'ya yukselen alcak drone, projektor olunce kesilir (sessizlik vurusu) ---
n = N; ph = 2 * np.pi * np.cumsum(np.full(n, 46.0)) / SR
drone = (np.sin(ph) + 0.5 * np.sin(ph * 1.5 + 0.3) + 0.35 * np.sin(ph * 2.01)) * (0.8 + 0.2 * np.sin(2 * np.pi * 0.33 * t))
drone *= smooth((t - 9.2) / 2.6) * (1.0 - smooth((t - 12.6) / 0.08))
ekle(rms_hedef(drone, -30) * (drone != 0), 1.0, 1.0, 0)

# --- ISIK: korku vurusu + cigliklar + boss kukremesi + kosan zombi + saldiri + carpma ---
def korku_vurusu():
    n = int(1.6 * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for f in (55.0, 58.3, 61.7, 82.4, 110.0, 116.5, 164.8):
        for det in (-0.006, 0.0, 0.007):
            p = 2 * np.pi * f * (1 + det) * tt + rng.uniform(0, 6.28)
            for k in range(1, 10):
                y += (1.0 / k) * np.sin(k * p) * (1.0 / (1.0 + (k * f / 2200) ** 3))
    y *= np.exp(-tt / 0.7) * smooth(tt / 0.004)
    sub = np.sin(2 * np.pi * np.cumsum(70 * np.exp(-tt / 0.12) + 30) / SR) * np.exp(-tt / 0.6)
    return y / (np.max(np.abs(y)) + 1e-9) + 0.9 * sub
kv = np.zeros(N); yerlestir(kv, korku_vurusu(), T_ISIK); ekle(tepe(kv, -7), 1.0, 1.0, 9)
# butun lambalar ayni anda: tok elektrik "CUNK" + vizilti patlamasi
n = int(0.6 * SR); tt = np.arange(n) / SR
cunk = np.sin(2 * np.pi * np.cumsum(120 * np.exp(-tt / 0.05) + 60) / SR) * np.exp(-tt / 0.12) + gurultu(n, 2000, 9000) * np.exp(-tt / 0.03) * 0.7
x = np.zeros(N); yerlestir(x, tepe(cunk, -8), T_ISIK); ekle(x + 0.3 * yanki(x, IR_SOKAK), 1.0, 1.0, 4)
# cigliklar: suru cevap verir
c0 = scream[int(np.argmax(np.convolve(scream ** 2, np.ones(int(1.5 * SR)), "valid"))):][: int(1.5 * SR)]
for ta, oran, sev, k1, k2 in ((T_ISIK + 0.05, 1.0, -8, 1.0, 0.7), (T_ISIK + 0.18, 0.86, -11, 0.6, 1.0), (T_ISIK + 0.3, 1.14, -13, 0.9, 0.8), (T_ISIK + 0.55, 0.78, -15, 0.7, 1.0)):
    c = zarfla(filtre(perde(c0, oran), 150, 8000), 0.005, 0.2)
    x = np.zeros(N); yerlestir(x, tepe(c, sev), ta)
    ekle(x + 0.4 * yanki(x, IR_SOKAK), k1, k2, int(rng.integers(2, 9)))
# boss kukremesi (sokagin ortasi, 20 m)
bx = np.zeros(N); yerlestir(bx, tepe(zarfla(filtre(boss[: int(3.2 * SR)], 60, 3000), 0.02, 0.4), -12), T_ISIK + 0.1)
ekle(bx + 0.5 * yanki(bx, IR_SOKAK), 1.0, 1.0, 0)
# kosan zombi (parazit) yaklasir
gx = np.zeros(N); yerlestir(gx, tepe(zarfla(filtre(ghost[: int(1.1 * SR)], 120, 5000), 0.02, 0.1), -16), T_ISIK + 0.2); ekle(gx, 0.6, 1.0, 5)
# saldiri: polis uzerimize: hizli adimlar + hirilti; carpma: govde + barikata metal + tok vurus
for k, ta in enumerate(np.arange(T_SALDIRI, T_KES - 0.08, 0.11)):
    adim_sesi(ta, -18 + 8 * (k / 5.0), 2.0)
x = np.zeros(N); yerlestir(x, tepe(zarfla(filtre(h, 100, 7000), 0.01, 0.1), -8), T_SALDIRI + 0.12); ekle(x, 1.0, 0.9, 2)
n = int(0.7 * SR); tt = np.arange(n) / SR
carp = np.sin(2 * np.pi * np.cumsum(85 * np.exp(-tt / 0.05) + 40) / SR) * np.exp(-tt / 0.14) + gurultu(n, 80, 1800) * np.exp(-tt / 0.07) * 0.9
carp += gurultu(n, 1500, 7000) * np.exp(-tt / 0.02) * 0.5
cx = np.zeros(N); yerlestir(cx, tepe(carp, -4), T_KES - 0.03); ekle(cx, 1.0, 1.0, 3)
# kesim: dunya 0.3 sn'de susar (siyah), sonra sadece cinlama + 18.0 pompali surgu (cevabimiz) + sessizlik
kesim = 1.0 - smooth((t - T_KES - 0.04) / 0.3)
sol *= kesim; sag *= kesim
f = 6200.0 + 30.0 * np.sin(2 * np.pi * 0.4 * t)
cin = np.sin(2 * np.pi * np.cumsum(f) / SR) * smooth((t - T_KES) / 0.05) * (1.0 - smooth((t - 18.4) / 0.5))
ekle(rms_hedef(cin, -38) * (cin != 0), 1.0, 1.0, 2)
sx = np.zeros(N); yerlestir(sx, tepe(zarfla(surgu_ac, 0.002, 0.03), -7), 18.0); yerlestir(sx, tepe(zarfla(surgu_kapa, 0.002, 0.03), -6), 18.3)
ekle(sx + 0.3 * yanki(sx, IR_SOKAK), 1.0, 0.9, 3)

# ---------------- master ----------------
mix = np.stack([sol, sag], axis=1)
mix = np.tanh(mix * 1.1) * 0.95
mix *= (1.0 - smooth((t - (T_SON - 0.5)) / 0.4))[:, None]
mix *= smooth(t / 0.4)[:, None]
yaz(os.path.join(CIKTI, "acilis_ses.wav"), mix, 2)
print(f"acilis_ses (sebeke): {T_SON:.1f} sn, tepe {db(np.max(np.abs(mix))):.1f} dBFS, rms {db(np.sqrt(np.mean(mix ** 2))):.1f} dBFS")
print("saniye saniye rms: " + " ".join(f"{db(np.sqrt(np.mean(mix[int(s*SR):int((s+1)*SR)] ** 2))):.0f}" for s in range(int(T_SON))))
