# -*- coding: utf-8 -*-
# 12.12 balta incelemesi (F, Koreografi 2) için iki yeni ses ailesi. Hepsi projenin kendi üretilmiş kliplerinden dilim + gürültü gövdesi
# (sinüs / nota / bip YOK; ses_uret2.py'deki hisirti / suz / gurultu fikirleri):
#   balta_eldiven_1-3 : eldiven sap sargısında kısa hışırtı (kavrama / gevşeme / açılma); balta_cek'in gerçek tıkı -18 dB
#   balta_oturma_1-2  : havadaki balta avuca oturunca kısa tok vuruş; carpma_ahsap gövdesi eldivenle sönümlü + iki parmak tıkı
#                       + centikli artık + silah_indir deri katmanı
# python -B ses_uret_balta_his.py <proje kok> [-cikti <klasor>] [-kutuphane]
#   -cikti <klasor> : deneme klasörüne yazar (.meta yazılmaz)
#   -kutuphane      : SesKutuphanesi.asset'e baltaEldiven / baltaOturma dizilerini yazar (Unity KAPALIYKEN; alanlar varsa dokunmaz)
# SES DINLENMEDI: düzeyler, spektrogram ve ton ölçüleriyle ayarlandı.
import io, math, os, re, sys, uuid, wave
import numpy as np

arg = sys.argv[1:]
PROJE = arg[0]
DENEME = "-cikti" in arg
C = arg[arg.index("-cikti") + 1] if DENEME else os.path.join(PROJE, "Assets", "Audio", "Uretilen")
U = os.path.join(PROJE, "Assets", "Audio", "Uretilen")
os.makedirs(C, exist_ok=True)
SR = 44100


def oku(ad):
    # projenin kendi 16 bit wav'i (gerekirse 44.1k'ya, tek kanala)
    with wave.open(os.path.join(U, ad + ".wav"), "rb") as w:
        n, sw, ch, sr = w.getnframes(), w.getsampwidth(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    assert sw == 2, ad + ": 16 bit degil"
    x = np.frombuffer(d, "<i2").astype(np.float64) / 32768
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    if sr != SR: x = np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
    return x


def suz(x, alt=None, ust=None):
    # sıfır dolgulu: süzgecin ön çınlaması klibin sonuna sarmasın (ses_uret2'deki dairesel sürümde sonda 90 Hz kuyruk kalıyordu)
    n = len(x); N = 2 * n
    X = np.fft.rfft(x, N); f = np.fft.rfftfreq(N, 1 / SR); g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, N)[:n]


def gurultu(n, r): return r.standard_normal(n)


def hisirti(sure, alt, ust, tepeler, r):
    # bantlı gürültü, Gauss loblarıyla kabarır, 60 Hz altı titrek tanelerle pürüzlenir
    t = np.arange(int(SR * sure)) / SR
    z = np.zeros_like(t)
    for (m, w, g) in tepeler: z += g * np.exp(-((t - m) / w) ** 2)
    z *= 0.6 + 0.4 * np.abs(suz(gurultu(len(t), r), None, 60)) / 0.05
    return suz(gurultu(len(t), r), alt, ust) * np.clip(z, 0, 3)


def dilim(x, bas, sure, atak=0.0005, sonum=0.01):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, min(len(y) // 2, int(atak * SR))), max(1, min(len(y) // 2, int(sonum * SR)))
    y[:na] *= np.linspace(0, 1, na); y[-ns:] *= np.linspace(1, 0, ns)
    return y


def perde(x, oran):
    # oran > 1 = tiz ve kısa
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


def boy(x, n):
    return x[:n] if len(x) >= n else np.pad(x, (0, n - len(x)))


def zarf(n, tau, atak=0.0015, son=0.0):
    # doğrusal atak, üstel sönüm, sonda yükseltilmiş kosinüs kapanış
    t = np.arange(n) / SR
    z = np.exp(-t / tau) * np.minimum(t / atak, 1.0)
    k = min(n, int(son * SR))
    if k > 1: z[-k:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, k))
    return z


def kenar(n, giris, cikis):
    # baş ve sonda yükseltilmiş kosinüs
    z = np.ones(n)
    a, b = int(giris * SR), int(cikis * SR)
    if a > 1: z[:a] = 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, a))
    if b > 1: z[-b:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, b))
    return z


def modlar(x, ust=2600, esik=15.0):
    # kaynaktaki dar mod çizgileri (uzun klipte tepe / ±1/3 oktav medyanı > esik dB)
    N = 1 << 17
    S = np.abs(np.fft.rfft(x * np.hanning(len(x)), N)); f = np.fft.rfftfreq(N, 1 / SR)
    i = np.where((f >= 60) & (f <= ust))[0]
    bul = []
    for j in i:
        if S[j] > S[j - 1] and S[j] >= S[j + 1]:
            k = (f >= f[j] * 2 ** (-1 / 3)) & (f <= f[j] * 2 ** (1 / 3))
            if 20 * np.log10(S[j] / (np.median(S[k]) + 1e-12)) > esik: bul.append(float(f[j]))
    return bul


def centik(x, merkez, gen, derin):
    # dar Gauss çentikler (keleş kovanındaki 7.2 kHz çizgisi gibi); sıfır dolgulu, dairesel taşma yok
    n = len(x); N = 2 * n
    X = np.fft.rfft(x, N); f = np.fft.rfftfreq(N, 1 / SR)
    for m in merkez: X *= 1 - derin * np.exp(-0.5 * ((f - m) / gen) ** 2)
    return np.fft.irfft(X, N)[:n]


def tepe1(x): return x / (np.abs(x).max() + 1e-12)


def etkin_db(x):
    # ses_olc.py tanımı: 50 ms pencereler, en güçlü pencerenin %1'i üstü
    w = int(0.05 * SR); k = len(x) // w
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) if k > 0 else np.array([np.sqrt(np.mean(x ** 2))])
    e = pr[pr > pr.max() * 0.01]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


def guidler():
    g = set()
    for kok, _, dosyalar in os.walk(os.path.join(PROJE, "Assets")):
        for d in dosyalar:
            if d.endswith(".meta"):
                m = re.search(r"guid: ([0-9a-f]{32})", io.open(os.path.join(kok, d), encoding="utf-8", errors="ignore").read(400))
                if m: g.add(m.group(1))
    return g


VAR = None


def meta_yaz(yol):
    # balta_cek.wav.meta kopyası, GUID uuid4 (Assets'te benzersiz); düzeyler betikte olduğu için normalize kapalı
    global VAR
    m = yol + ".meta"
    if os.path.exists(m): return False
    if VAR is None: VAR = guidler()
    g = uuid.uuid4().hex
    while g in VAR: g = uuid.uuid4().hex
    VAR.add(g)
    t = io.open(os.path.join(U, "balta_cek.wav.meta"), "rb").read().decode("utf-8")
    t = re.sub(r"guid: [0-9a-f]{32}", "guid: " + g, t, count=1).replace("  normalize: 1", "  normalize: 0")
    io.open(m, "wb").write(t.encode("utf-8"))
    return True


def yaz(ad, x, etkin, tepe_db):
    # DC, 25 Hz yüksek geçiren, hedef etkin düzey, tavanın 0.7'si üstünde tanh yumuşak kırpma, 4 ms son kapanış
    # DC önce: sıfır dolgulu süzgeçten sonra ortalama çıkarmak sessiz kuyruğa sabit kayma (0 Hz çizgisi) bırakıyordu
    x = x - np.mean(x)
    x = suz(x, 25, None)
    x = x * 10 ** ((etkin - etkin_db(x)) / 20)
    s = 10 ** (tepe_db / 20)
    x = np.where(np.abs(x) > s * 0.7, np.sign(x) * (s * 0.7 + s * 0.3 * np.tanh((np.abs(x) - s * 0.7) / (s * 0.3))), x)
    u = min(len(x), int(0.004 * SR)); x[-u:] *= np.linspace(1, 0, u)
    yol = os.path.join(C, ad + ".wav")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(np.round(np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    yeni = False if DENEME else meta_yaz(yol)
    print("%-16s %5.3f sn  etkin %6.1f dB  tepe %5.1f dBFS%s" % (ad, len(x) / SR, etkin_db(x), 20 * math.log10(np.abs(x).max() + 1e-12), "  (yeni meta)" if yeni else ""))


def kutuphane():
    # SesKutuphanesi.asset: baltaSuzme satırının hemen ardına iki dizi (satır sonları korunur; alanlar varsa dokunmaz)
    kilit = os.path.join(PROJE, "Temp", "UnityLockfile")
    if os.path.exists(kilit):
        try: open(kilit, "a").close()
        except OSError: print("Unity acik (Temp\\UnityLockfile kilitli): once Unity'yi kapat"); sys.exit(1)
    p = os.path.join(PROJE, "Assets", "Resources", "SesKutuphanesi.asset")
    s = io.open(p, "rb").read().decode("utf-8")
    nl = "\r\n" if "\r\n" in s else "\n"
    if "baltaEldiven:" in s or "baltaOturma:" in s:
        print("kutuphane: zaten var"); return

    def ref(ad):
        t = io.open(os.path.join(U, ad + ".wav.meta"), encoding="utf-8").read()
        return "{fileID: 8300000, guid: %s, type: 3}" % re.search(r"guid: ([0-9a-f]{32})", t).group(1)
    satirlar = ["  baltaEldiven:"] + ["  - " + ref("balta_eldiven_%d" % i) for i in (1, 2, 3)]
    satirlar += ["  baltaOturma:"] + ["  - " + ref("balta_oturma_%d" % i) for i in (1, 2)]
    m = re.search(r"  baltaSuzme: \{[^\r\n]*\}\r?\n", s)
    assert m, "baltaSuzme satiri bulunamadi"
    s = s[:m.end()] + nl.join(satirlar) + nl + s[m.end():]
    io.open(p, "wb").write(s.encode("utf-8"))
    print("kutuphane: yazildi", len(satirlar), "satir")


cek = oku("balta_cek")
indir = oku("silah_indir")

# ---------------------------------------------------------------- eldiven hışırtısı (3 çeşit)
# (son süre sn, perde oranı, tohum): oran > 1 tiz ve kısa; ham süre = süre x oran ki perdeden sonra tam süre kalsın
ELDIVEN = [(0.12, 0.92, 1), (0.11, 1.00, 2), (0.13, 1.08, 3)]
# balta_cek'teki gerçek tık (0.045): 1.5 kHz üstü
tik = tepe1(suz(dilim(cek, 0.035, 0.025, 0.0005, 0.005), 1500, None))
for i, (sure, oran, tohum) in enumerate(ELDIVEN, 1):
    r = np.random.default_rng(tohum)
    k1, k2 = r.uniform(-0.010, 0.010, 2)
    tepeler = [((0.030 + k1) * oran, 0.020 * oran, 1.0), ((0.075 + k2) * oran, 0.025 * oran, 0.6)]
    x = tepe1(hisirti(sure * oran, 600, 4500, tepeler, r))
    koy(x, tik, 0.012 * oran, 10 ** (-18 / 20))
    n = int(round(sure * SR))
    x = boy(perde(x, oran), n) * kenar(n, 0.008, 0.030)
    yaz("balta_eldiven_%d" % i, x, -30.0, -14.0)

# ---------------------------------------------------------------- avuca oturma vuruşu (2 çeşit)
# carpma_ahsap'ın gövdesi sentez mod çizgileri (197 / 472 / 836 / 1301 Hz, ses_olc pay_db 68-72): ilk tarifte (90 ms, 22 ms sönüm)
# ses_incele payı 0.43, yedekte (60 ms, 15 ms) 0.40 çıktı, yani çınlıyordu. Şimdi eldiven sönümü: gövde 5 ms'de söner, iki parmak tıkı
# (farklı perde) ardından gelir, 15 ms'lik kuyruk yalnız mod çizgileri çentiklenmiş artıktan (300 Hz üstü; altında çentik
# kenarı 50-60 ms'de -53 dB iz bırakıyordu); gövde ve tıklarda 140 Hz altı kesik
OTURMA = [("carpma_ahsap_2", 0.85, 0.13), ("carpma_ahsap_1", 0.80, 0.12)]
PARMAK = [(0.009, 1.12, 0.45), (0.021, 0.93, 0.30)]   # (gecikme sn, perde, kazanç)
GOVDE_SONUM, KUYRUK_SONUM, KUYRUK_PAY, ALT_KESIM, KUYRUK_ALT = 0.005, 0.015, 0.25, 140, 300
CENTIK_GEN, CENTIK_DERIN = 40.0, 0.99
deri = suz(dilim(indir, 0.035, 0.025, 0.0005, 0.005), 1500, None)
deri = deri * zarf(len(deri), 0.012, 0.0005, 0.005)
for i, (kay, oran, sure) in enumerate(OTURMA, 1):
    src = oku(kay)
    n = int(round(sure * SR))
    md = [m * oran for m in modlar(src)]
    print("%s mod cizgileri (x%.2f): %s" % (kay, oran, ", ".join("%.0f" % m for m in md)))

    def govde(o):
        return boy(suz(perde(dilim(src, 0.0, 0.060, 0.0005, 0.01), o), None, 2200), n)
    g = govde(oran)
    x = tepe1(suz(g * zarf(n, GOVDE_SONUM, 0.001), ALT_KESIM, None))
    for (dt, po, k) in PARMAK:
        koy(x, tepe1(suz(govde(oran * po) * zarf(n, GOVDE_SONUM * 0.8, 0.0008), ALT_KESIM, None)), dt, k)
    x += KUYRUK_PAY * tepe1(suz(centik(g * zarf(n, KUYRUK_SONUM), md, CENTIK_GEN, CENTIK_DERIN), KUYRUK_ALT, None))
    koy(x, deri, 0.001, 10 ** (-10 / 20) * np.abs(x).max() / (np.abs(deri).max() + 1e-12))
    x *= zarf(n, 1e9, 0.0015, 0.040)
    yaz("balta_oturma_%d" % i, x, -22.0, -8.0)

if "-kutuphane" in arg:
    if DENEME: print("kutuphane: -cikti ile yazilmaz")
    else: kutuphane()
