# -*- coding: utf-8 -*-
# 02.12 kış sesleri. Hepsi oyundaki gerçek kayıtlardan dilim + gürültü gövdesi (sinüs / nota / bip YOK):
#   karda_adim_1-4 : karda ayak: Standard Assets ayak kaydının boğuk gövdesi (ayak kara gömülür) + ateş çıtırtısı kaydından sık taneli
#                    "kırç" (topuk + taban iki lob), 1-7 kHz; adım kayıtlarıyla aynı düzey
#   kar_isabet_1-3 : mermi kara gömülür: kısa tok gövde + yumuşak toz "pof" + kısa kırç
#   uzak_trafo_1-2 : uzakta trafo / hat patlar: lamba cızırtısı + şebeke patlaması (çatırtı) ardından uzak silah kaydının yavaşlatılmış,
#                    alçak geçirilmiş gümlemesi; gök gürültüsü gibi yuvarlanmaz
# python ses_uret_kis.py <proje kok> [cikti = Assets\Resources\Kis]
import hashlib, math, os, subprocess, sys, wave
import numpy as np

PROJE = sys.argv[1]
C = sys.argv[2] if len(sys.argv) > 2 else os.path.join(PROJE, "Assets", "Resources", "Kis")
os.makedirs(C, exist_ok=True)
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
SR = 44100
rng = np.random.default_rng(2122027)


def oku(yol):
    r = subprocess.run([FF, "-v", "error", "-i", os.path.join(PROJE, yol), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    return np.frombuffer(r.stdout, "<f4").astype(np.float64)


SA = "Assets\\Standard Assets\\Characters\\FirstPersonCharacter\\Audio\\"
adimlar = [oku(SA + "Footstep0%d.wav" % i) for i in range(1, 5)]
ates = oku("Assets\\Audio\\Karantina\\ates_citirti.wav")
cizirti = [oku("Assets\\Audio\\Karantina\\lamba_cizirti_%d.wav" % i) for i in (1, 2)]
uzak = oku("Assets\\Audio\\Karantina\\uzak_silah_1.wav")
uzak2 = oku("Assets\\Audio\\Karantina\\uzak_silah_2.wav")
pop = oku("Assets\\Resources\\Elektrik\\sebeke_pop.wav")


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


def lob(n, bas, atak, tau):
    # bas'ta başlayan yumuşak atak + üstel sönüm
    t = np.arange(n) / SR - bas
    e = np.where(t < 0, 0.0, np.exp(-np.maximum(t - atak, 0) / tau))
    return e * np.clip(t / atak, 0, 1)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


def ilk_yukselis(x, esik=0.2):
    i = np.argmax(np.abs(x) > esik * np.abs(x).max())
    return max(0, i - int(0.0008 * SR)) / SR


def yavasla(x, k):
    # k < 1: yavaş ve kalın (yeniden örnekleme)
    n = int(len(x) / k)
    return np.interp(np.arange(n) * k, np.arange(len(x)), x)


def norm(x):
    return x / (np.abs(x).max() + 1e-9)


def etkin_db(x):
    w = int(0.02 * SR); k = max(1, len(x) // w)
    pr = np.sqrt(np.mean(x[:k * w].reshape(k, w) ** 2, axis=1)) if len(x) >= w else np.array([np.sqrt(np.mean(x ** 2))])
    e = pr[pr > pr.max() * 0.03]
    return 20 * math.log10(math.sqrt(float(np.mean(e ** 2))) + 1e-12)


def meta_yaz(yol, uc_boyut):
    # yeni dosyaya sabit GUID'li .meta (Unity kapalıyken eklendi): normalize KAPALI (düzeyler burada), küçük klip ön yüklü
    m = yol + ".meta"
    if os.path.exists(m):
        return False
    g = hashlib.md5(("ptz_kis_02_12_" + os.path.basename(yol)).encode()).hexdigest()
    open(m, "w", encoding="utf-8", newline="\n").write(
        "fileFormatVersion: 2\nguid: %s\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n"
        "    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 1\n"
        "    quality: 1\n    conserveMemory: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  preloadAudioData: 1\n"
        "  loadInBackground: 0\n  ambisonic: 0\n  3D: %d\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n" % (g, 1 if uc_boyut else 0))
    return True


def yaz(ad, x, etkin, tepe_db, uc_boyut=True):
    x = suz(x, 30, None)
    x = x - np.mean(x)
    x = x * 10 ** ((etkin - etkin_db(x)) / 20)
    s = 10 ** (tepe_db / 20)
    x = np.where(np.abs(x) > s * 0.7, np.sign(x) * (s * 0.7 + s * 0.3 * np.tanh((np.abs(x) - s * 0.7) / (s * 0.3))), x)
    u = min(len(x), int(0.006 * SR)); x[-u:] *= np.linspace(1, 0, u)
    yol = os.path.join(C, ad + ".wav")
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())
    yeni = meta_yaz(yol, uc_boyut)
    print("%-16s %5.2f sn  etkin %6.1f  tepe %5.1f dB%s" % (ad, len(x) / SR, etkin_db(x), 20 * math.log10(np.abs(x).max() + 1e-12), "  (yeni meta)" if yeni else ""))


def kirc(n, dilim_say=7, alt=1100, ust=7000):
    # ateş çıtırtısı kaydından üst üste bindirilmiş kısa dilimler: sık, taneli kar kırçı
    t = np.zeros(n)
    for _ in range(dilim_say):
        d = dilim(ates, rng.uniform(0.3, 11.2), n / SR + 0.02, 0.001, 0.01)
        koy(t, suz(d, alt, ust), rng.uniform(0, 0.015), rng.uniform(0.55, 1.0))
    return norm(t)


print("taban: adim etkin %s dB" % ", ".join("%.1f" % etkin_db(a) for a in adimlar))

# ---------------------------------------------------------------- karda adım
for i in range(4):
    st = adimlar[i]
    t0 = ilk_yukselis(st)
    n = int(0.46 * SR)
    g = st[int(t0 * SR):int(t0 * SR) + n]
    g = np.pad(g, (0, n - len(g)))
    # ayak kara gömülür: sert topuk tıkı yok, tok ve boğuk
    govde = norm(suz(g, 45, 850)) * lob(n, 0.0, 0.006, 0.07)
    kr = kirc(n)
    nefes = norm(suz(rng.standard_normal(n), 1500, 5200))
    topuk = rng.uniform(0.0, 0.01)
    taban = 0.1 + rng.uniform(-0.015, 0.03)
    # iki kısa lob: topuk basar, taban ezer; 0.3 sn'de biter
    zr = lob(n, topuk, 0.01, 0.045) + 0.85 * lob(n, taban, 0.025, 0.06)
    kirci = (kr + 0.28 * nefes) * zr
    # 7 kHz üstü ikinci kez kısılır (karda tiz cızırtı değil, boğuk kırç)
    kirci = suz(kirci, None, 6500)
    y = 0.55 * govde + norm(kirci) * 0.85
    yaz("karda_adim_%d" % (i + 1), y, -20.5, -3.0, uc_boyut=False)

# ---------------------------------------------------------------- mermi kara gömülür
for i in range(3):
    st = adimlar[(i + 1) % 4]
    t0 = ilk_yukselis(st)
    n = int(0.32 * SR)
    g = st[int(t0 * SR):int(t0 * SR) + n]
    g = np.pad(g, (0, n - len(g)))
    tok = norm(suz(g, 50, 480)) * lob(n, 0.0, 0.002, 0.035)
    pof = norm(suz(rng.standard_normal(n), 280, 2400)) * lob(n, 0.003, 0.006, 0.08)
    kr = kirc(n, 5, 1500, 7500) * lob(n, 0.0, 0.003, 0.03)
    y = 0.75 * tok + 0.45 * pof + 0.55 * norm(kr)
    yaz("kar_isabet_%d" % (i + 1), y, -24.0, -4.0)

# ---------------------------------------------------------------- uzakta trafo patlar
for i, kaynak in enumerate([uzak, uzak2]):
    n = int(2.6 * SR)
    t = np.zeros(n)
    # ark: lamba cızırtısı + şebeke patlaması, uzaktan geldiği için tizi kısık
    koy(t, norm(suz(cizirti[i], 250, 3200)), 0.0, 0.5)
    koy(t, norm(suz(cizirti[1 - i], 250, 3200)), 0.11, 0.35)
    koy(t, norm(suz(pop, 250, 2600)), 0.05, 0.4)
    # patlama: uzak silah kaydının gövdesi + gerçek kuyruğu, yavaşlatılmış (iri), alçak geçirilmiş
    b = ilk_yukselis(kaynak, 0.3)
    gov = dilim(kaynak, b, 1.6, 0.002, 0.3)
    gov = suz(yavasla(gov, 0.85), 55, 520)
    # kaydın uzun alçak kuyruğu gök gürültüsü gibi sürmesin: hızlı söner
    gov = norm(gov * zarf(len(gov), 0.42, 0.004))
    koy(t, gov, 0.14, 1.0)
    yaz("uzak_trafo_%d" % (i + 1), t, -26.0, -6.0, uc_boyut=False)
