# -*- coding: utf-8 -*-
# 02.12 keleş hissi sesleri. Hepsi oyundaki gerçek kayıtlardan dilim + gürültü gövdesi (sinüs / nota / bip YOK):
#   keles_mekanik_1-3 : sürgü / kurma kolu metal çatı (şarjör kayıtlarındaki metal geçişleri), her atışta atışın ~16 dB altında
#   keles_govde        : atışın 170 Hz altı, kısa (göğüse tok vuruş)
#   keles_kuyruk_1-2   : seri bitince sokaktan dönen yankı: uzak silah kaydının gerçek kuyruğu + atışın gecikmeli boğuk kopyaları
#   sekme_1-3          : sıyırıp seken mermi: metal tik + atış çatlaması + geniş bant "fsssiuu" (gürültü, merkezi 5 -> 1.4 kHz iner; dar ton yok)
#   kovan_1-4          : boş kovan zemine düşüp sekerken (iki kovan kaydının tek tek sekmeleri, pirinç çınlaması kısa kesik)
# python ses_uret_keles.py <proje kok> [cikti klasoru = Assets\Audio\Uretilen]
import hashlib, math, os, subprocess, sys, wave
import numpy as np

PROJE = sys.argv[1]
C = sys.argv[2] if len(sys.argv) > 2 else os.path.join(PROJE, "Assets", "Audio", "Uretilen")
os.makedirs(C, exist_ok=True)
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
SR = 44100
rng = np.random.default_rng(2122026)


def oku(yol):
    r = subprocess.run([FF, "-v", "error", "-i", os.path.join(PROJE, yol), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    return np.frombuffer(r.stdout, "<f4").astype(np.float64)


W = "Assets\\Audio\\Weapons\\"
atis = oku(W + "Taramalises.wav")
uzak = oku("Assets\\Audio\\Karantina\\uzak_silah_1.wav")
reload1 = oku(W + "dragon-studio-gun-reload-504026.mp3")
reload3 = oku(W + "freesounds-4u-gun-reload-2-395177.mp3")
sarjor = oku(W + "Sarjordoldurma.wav")
kovan_d = oku(W + "KovanDusmeSesi.wav")
kovan9 = oku(W + "BLLTShel_Bullet case 9 mm on concrete 1 (ID 1355)_BigSoundBank.com.mp3")
metal = oku("Assets\\Audio\\Uretilen\\isabet_metal_1.wav")


def suz(x, alt=None, ust=None):
    n = len(x)
    X = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)


def dilim(x, bas, sure, atak=0.0005, sonum=0.01):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, min(len(y) // 2, int(atak * SR))), max(1, min(len(y) // 2, int(sonum * SR)))
    y[:na] *= np.linspace(0, 1, na); y[-ns:] *= np.linspace(1, 0, ns)
    return y


def zarf(n, tau, atak=0.0005):
    t = np.arange(n) / SR
    return np.exp(-t / tau) * np.minimum(t / atak, 1.0)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


def ilk_yukselis(x, esik=0.2):
    # tepeye göre ilk anlamlı örnek (dilimin başını geçişe oturtmak için)
    i = np.argmax(np.abs(x) > esik * np.abs(x).max())
    return max(0, i - int(0.0008 * SR)) / SR


def etkin_db(x):
    w = int(0.02 * SR); k = max(1, len(x) // w)
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) if len(x) >= w else np.array([np.sqrt(np.mean(x ** 2))])
    e = pr[pr > pr.max() * 0.03]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


def meta_yaz(yol):
    # yeni dosyaya sabit GUID'li .meta (Unity kapaliyken eklendi): normalize KAPALI (duzeyler burada ayarli), kucuk klip on yuklu, ADPCM
    m = yol + ".meta"
    if os.path.exists(m):
        return False
    g = hashlib.md5(("ptz_keles_02_12_" + os.path.basename(yol)).encode()).hexdigest()
    open(m, "w", encoding="utf-8", newline="\n").write(
        "fileFormatVersion: 2\nguid: %s\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n"
        "    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 1\n"
        "    quality: 1\n    conserveMemory: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  preloadAudioData: 1\n"
        "  loadInBackground: 0\n  ambisonic: 0\n  3D: 1\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n" % g)
    return True


def yaz(ad, x, etkin, tepe_db):
    x = suz(x, 25, None)
    x = x - np.mean(x)
    x = x * 10 ** ((etkin - etkin_db(x)) / 20)
    s = 10 ** (tepe_db / 20)
    x = np.where(np.abs(x) > s * 0.7, np.sign(x) * (s * 0.7 + s * 0.3 * np.tanh((np.abs(x) - s * 0.7) / (s * 0.3))), x)
    u = min(len(x), int(0.004 * SR)); x[-u:] *= np.linspace(1, 0, u)
    yol = os.path.join(C, ad + ".wav")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    yeni = meta_yaz(yol)
    print("%-16s %5.2f sn  etkin %6.1f  tepe %5.1f dB%s" % (ad, len(x) / SR, etkin_db(x), 20 * math.log10(np.abs(x).max() + 1e-12), "  (yeni meta)" if yeni else ""))


# ---------------------------------------------------------------- atış düzeyi (karşılaştırma tabanı)
print("taban: Taramalises etkin %.1f dB" % etkin_db(atis))

# ---------------------------------------------------------------- mekanik çat (şarjör kayıtlarındaki metal geçişler)
for i, (kay, bas) in enumerate([(reload1, 0.565), (reload3, 0.515), (reload1, 0.865)]):
    y = dilim(kay, bas, 0.09)
    y = y[int(ilk_yukselis(y) * SR):]
    y = suz(y, 900, 9000) * zarf(len(y), 0.022)
    if i == 2:
        s = dilim(sarjor, 0.17, 0.06)
        koy(y, suz(s, 1200, 8000) * zarf(len(s), 0.015), 0.004, 0.5 * np.abs(y).max() / (np.abs(s).max() + 1e-9))
    yaz("keles_mekanik_%d" % (i + 1), y, -27.0, -11.0)

# ---------------------------------------------------------------- göğüs vuruşu: atışın alt bandı
g = suz(atis[:int(0.32 * SR)], 35, 170)
g = g * zarf(len(g), 0.085, 0.002)
g = np.tanh(2.2 * g / (np.abs(g).max() + 1e-9)) / math.tanh(2.2)
yaz("keles_govde", g, -21.0, -6.0)

# ---------------------------------------------------------------- seri sonu yankısı
def kuyruk(gecikme, kazanc, gercek_bas, gercek_sure, tohum):
    r = np.random.default_rng(tohum)
    n = int(1.7 * SR)
    y = np.zeros(n)
    # sokaktan dönen boğuk kopyalar: her biri bir öncekinden koyu
    for j, (d, k) in enumerate(zip(gecikme, kazanc)):
        ust = 2600 * (0.78 ** j)
        koy(y, suz(atis, 140, ust) * r.uniform(0.85, 1.0), d, k)
    # gerçek dış mekân kuyruğu (uzak silah kaydında ilk atıştan sonraki yankı)
    gk = suz(dilim(uzak, gercek_bas, gercek_sure, 0.06, 0.3), 150, 2400)
    gk = gk / (np.abs(gk).max() + 1e-9) * np.abs(y).max() * 0.8
    koy(y, gk, 0.06, 1.0)
    # baş kısmı (doğrudan atış zaten çalıyor) yumuşak açılır, sonu söner
    t = np.arange(n) / SR
    y *= np.minimum(1.0, np.maximum(0.0, (t - 0.03) / 0.07)) * np.exp(-np.maximum(0.0, t - 0.55) / 0.42)
    return y


yaz("keles_kuyruk_1", kuyruk([0.075, 0.15, 0.24, 0.37, 0.53, 0.75], [0.46, 0.36, 0.27, 0.19, 0.12, 0.07], 0.32, 0.85, 11), -24.0, -9.0)
yaz("keles_kuyruk_2", kuyruk([0.095, 0.17, 0.29, 0.43, 0.61, 0.86], [0.42, 0.33, 0.25, 0.17, 0.11, 0.06], 2.43, 0.95, 12), -24.0, -9.0)

# ---------------------------------------------------------------- sekme: tik + çatlama + geniş bant iniş (dar çizgi yok)
def vizilti(sure, f0, f1, tau, bant, am, tohum):
    r = np.random.default_rng(tohum)
    n = int(sure * SR)
    t = np.arange(n) / SR
    z = r.standard_normal(n + 2048)
    pen, adim = 2048, 512
    cik = np.zeros(n + pen)
    pencere = np.hanning(pen)
    for a in range(0, n, adim):
        tm = a / SR
        fc = f1 + (f0 - f1) * math.exp(-tm / 0.14)
        X = np.fft.rfft(z[a:a + pen] * pencere)
        f = np.fft.rfftfreq(pen, 1 / SR)
        # yarım oktav geniş tepe: gürültü tonu değil, "vızz"
        g = np.exp(-0.5 * (np.log2(np.maximum(f, 1.0) / fc) / bant) ** 2)
        cik[a:a + pen] += np.fft.irfft(X * g, pen) * pencere
    cik = cik[:n]
    titrek = 1.0 + 0.32 * np.sin(2 * math.pi * am * t + r.uniform(0, 6.28)) * (0.6 + 0.4 * r.standard_normal(n).clip(-1, 1))
    son = np.clip((sure - t) / 0.15, 0.0, 1.0)
    return cik * np.exp(-t / tau) * np.minimum(t / 0.012, 1.0) * titrek * (0.5 - 0.5 * np.cos(np.pi * son))


for i, (f0, f1, tau, am) in enumerate([(5200, 1500, 0.20, 47), (4300, 1300, 0.26, 38), (5800, 1750, 0.16, 58)]):
    n = int(0.72 * SR)
    y = np.zeros(n)
    m = dilim(metal, ilk_yukselis(metal), 0.05)
    koy(y, suz(m, 1500, None) * zarf(len(m), 0.012), 0.0, 0.7 / (np.abs(m).max() + 1e-9))
    c = dilim(atis, ilk_yukselis(atis), 0.008)
    koy(y, suz(c, 3000, None), 0.0, 0.35 / (np.abs(c).max() + 1e-9))
    v = vizilti(0.66, f0, f1, tau, 0.42, am, 300 + i)
    koy(y, v, 0.006, 0.9 / (np.abs(v).max() + 1e-9))
    yaz("sekme_%d" % (i + 1), y, -21.0, -4.0)

# ---------------------------------------------------------------- kovan sekmeleri (çınlama kısa)
def centik(x, merkez, oran=0.02):
    # KovanDusmeSesi kaydinin tamaminda 7.2 kHz sabit cizgi var (kayit hatasi, 'cin' gibi): dar bantta sifirla
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / SR)
    for m in merkez:
        X *= 1 - np.exp(-0.5 * ((f - m) / (m * oran)) ** 2)
    return np.fft.irfft(X, len(x))


for i, (kay, bas, sure, oran) in enumerate([(kovan_d, 0.035, 0.16, 1.0), (kovan_d, 0.185, 0.16, 1.0), (kovan_d, 0.035, 0.16, 0.88), (kovan_d, 0.185, 0.16, 1.12)]):
    y = dilim(kay, bas, sure, 0.0005, 0.02)
    y = y[int(ilk_yukselis(y) * SR):]
    y = suz(centik(y, [7213, 10200, 10820, 14426], 0.03), 400, 12000) * zarf(len(y), 0.04)
    # perde kaydirma centikten SONRA (once yapinca 7.2 kHz cizgi kayip centikten kaciyordu)
    if oran != 1.0:
        y = np.interp(np.arange(int(len(y) / oran)) * oran, np.arange(len(y)), y)
    yaz("kovan_%d" % (i + 1), y, -26.0, -6.0)
