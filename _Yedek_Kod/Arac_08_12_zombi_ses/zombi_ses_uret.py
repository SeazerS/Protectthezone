# -*- coding: utf-8 -*-
# 08.12 zombi yuruyus sesleri (Fable karari C). Kullanici: "Zombiler yururken cikan sesleri de farklilastir. Hepsi ayni sesleri veriyor."
# Dort tur (polis = copzombie, asker = Warzombie / bombaci, kadin = Zombiegirl, izci kiz = Girlscout) icin ucer dongu, YALNIZ gercek kayitlardan:
#   Normal.wav (siradan homurtu, 5 obek), michael_t_p_l uttering (derin soz: askerde), Ghost_Run (kosucu solugu: kadin / izci kizda kisik).
# Islemler YALNIZ: kes / yeniden sirala / kenar yumusatma (capraz gecis) / hiz degistirme (pencereli sinc yeniden ornekleme) / EQ / kazanc
# (+ tepe sinirlayici = yumusak kazanc). PSOLA, bicimlendirici kaydirma, sentez, dis kaynak YOK.
# Tur perdesi oyunda (SesOrtami.ZombiSesleri): asker 0.86, polis 0.94, kadin 1.10, izci kiz 1.20, zombi basina +-%5; dosyalarda obek basina +-%4 hiz.
# Dongu sarmal kurulur: obekler sessizlikte biter, aralar sessiz, EQ ve sinirlayici dairesel (FFT / sarmal pencere): dikis (son -> bas) surekli.
# python zombi_ses_uret.py <proje kok> [<rapor klasoru>]
#   -> Assets\Resources\ZombiSes\<tur>\zombi_<tur>_<n>.wav (44.1 kHz, 16 bit, stereo L=R: Normal.wav gibi) + .meta (yoksa: Normal.wav.meta ayarlari,
#      yeni benzersiz GUID) + klasor .meta'lari; rapor\dikisler.json (kapi icin parca sinirlari), rapor\uretim.txt
import os, sys, json, wave, math, uuid, re, subprocess
import numpy as np

P = sys.argv[1] if len(sys.argv) > 1 else r"E:\ptz_snap_C"
R = sys.argv[2] if len(sys.argv) > 2 else r"E:\ptz_out\c_08_12\dosya"
SR = 44100
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
E = os.path.join(P, "Assets", "Audio", "Enemy")
CIKTI = os.path.join(P, "Assets", "Resources", "ZombiSes")
TEPE = 10 ** (-1.3 / 20)        # tepe -1.3 dBFS (kapi -1 dBFS; Vorbis payi)


def oku_wav(yol):
    with wave.open(yol, "rb") as w:
        n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
        x = np.frombuffer(w.readframes(n), "<i2").astype(np.float64) / 32768.0
    assert sw == 2 and sr == SR
    return x.reshape(-1, ch).mean(axis=1)


def oku_ff(yol):
    r = subprocess.run([FF, "-v", "error", "-i", yol, "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    return np.frombuffer(r.stdout, "<f4").astype(np.float64)


def db(v):
    return 20 * math.log10(max(float(v), 1e-12))


def etkin(m):
    # kanal basina etkin duzey (27.11 kaynak_duzelt.py ile ayni: 50 ms pencere, en yuksegin %1'i ustu)
    w = int(0.05 * SR); k = len(m) // w
    pr = np.sqrt(np.mean(m[:k * w].reshape(k, w) ** 2, axis=1))
    e = pr[pr > pr.max() * 0.01]
    return db(math.sqrt(float(np.mean(e ** 2))))


def hiz(x, oran, K=32):
    # oran > 1: hizli (kisa, tiz). Pencereli (Hann) sinc; hizlaninca bant oranla daralir (ortusme yok)
    if abs(oran - 1.0) < 1e-9:
        return x.copy()
    n_out = int(math.floor((len(x) - 1) / oran)) + 1
    t = np.arange(n_out) * oran
    i0 = np.floor(t).astype(np.int64)
    fr = t - i0
    kes = min(1.0, 1.0 / oran)
    xp = np.concatenate([np.zeros(K), x, np.zeros(K + 1)])
    y = np.zeros(n_out)
    for k in range(-K + 1, K + 1):
        u = fr - k
        w = 0.5 * (1 + np.cos(np.pi * np.clip(u / K, -1, 1)))
        y += xp[i0 + k + K] * (kes * np.sinc(kes * u) * w)
    return y


def yumusat(x, giris_ms, cikis_ms):
    x = x.copy()
    for ms, bas in ((giris_ms, True), (cikis_ms, False)):
        n = min(len(x) // 2, int(ms / 1000 * SR))
        if n < 2:
            continue
        r = 0.5 * (1 - np.cos(np.pi * np.arange(n) / (n - 1)))
        if bas:
            x[:n] *= r
        else:
            x[-n:] *= r[::-1]
    return x


# ---------------------------------------------------------------- kaynaklar
KAY = {
    "N": oku_wav(os.path.join(E, "Normal.wav")),
    "M": oku_ff(os.path.join(E, "michael_t_p_l-zombie-uttering-1-408078.mp3")),
    "G": oku_ff(os.path.join(E, "Ghost_Run.mp3")),
}
N_ETKIN = etkin(KAY["N"])

# parcalar: (kaynak, bas sn, son sn, giris ms, cikis ms). Normal obekleri sessizliklerden kesilir (1.39-1.64, 2.88-3.07, 4.07-4.35, 7.11-7.29: -50..-88 dBFS);
# uzun obek (4.35-7.11) 6.76-6.88 cukurundan (-33..-41 dBFS) ikiye ayrilir; son obek kaydin sonunda kesik: sonu 120 ms yumusatilir.
PARCA = {
    "N1": ("N", 0.03, 1.50, 10, 15),
    "N2": ("N", 1.58, 2.95, 10, 15),
    "N3": ("N", 3.02, 4.15, 10, 15),
    "N4": ("N", 4.30, 7.20, 10, 25),
    "N4a": ("N", 4.30, 6.84, 10, 70),
    "N4b": ("N", 6.79, 7.20, 40, 25),
    "N4k": ("N", 4.30, 5.56, 10, 160),
    "N5": ("N", 7.24, 8.098, 20, 120),
    # michael: tam soz, kisasi (0.64-0.66 cukuru), kuyrugu (0.84 cukurundan sonuna)
    "M": ("M", 0.05, 1.30, 10, 20),
    "Mk": ("M", 0.05, 0.68, 10, 70),
    "Mb": ("M", 0.83, 1.30, 30, 20),
    # Ghost_Run solugu: cukurlar 2.94 / 3.23 / 4.30 / 5.22 / 5.52
    "GB": ("G", 3.225, 4.30, 15, 30),
    "GC": ("G", 4.30, 5.225, 30, 30),
    "GD": ("G", 5.225, 5.52, 30, 30),
    "GF": ("G", 2.94, 3.235, 30, 15),
}
# Normal obekleri kendi duzeyinde; michael ve Ghost dilimleri Normal'in etkin duzeyine eslenir (tarifteki kazanc bunun ustune)
ESLE = {"N": False, "M": True, "G": True}

# tur: (uzunluk sn, [(parca, hiz, kazanc dB), ...]); obek sirasi her dongude farkli, uzunluklar 6-10 sn ve hepsi ayri
TARIF = {
    "polis": [
        (6.6, [("N3", 1.03, 0.0), ("N1", 0.97, -0.5), ("N5", 1.00, 0.5), ("N2", 1.02, 0.0), ("N4b", 1.00, -1.0)]),
        (8.0, [("N4a", 0.98, 0.0), ("N2", 0.97, -0.5), ("N1", 1.04, 0.0), ("N3", 1.00, 0.5)]),
        (9.5, [("N2", 1.00, 0.0), ("N5", 0.97, -0.5), ("N4", 1.02, 0.0), ("N1", 1.00, 0.5), ("N3", 0.98, -0.5)]),
    ],
    "asker": [
        (7.0, [("M", 1.00, 0.0), ("N2", 0.98, 0.0), ("N5", 1.00, -0.5), ("N3", 1.02, 0.0), ("Mb", 0.97, -1.0)]),
        (8.4, [("N1", 0.97, 0.0), ("Mk", 1.03, 0.0), ("N4a", 1.00, -0.5), ("M", 0.96, 0.5), ("N5", 0.98, 0.0)]),
        (9.8, [("N3", 0.98, 0.0), ("M", 1.03, 0.0), ("N4", 1.00, -0.5), ("Mk", 0.97, -0.5), ("N2", 1.02, 0.5), ("N5", 1.00, 0.0)]),
    ],
    "kadin": [
        (6.3, [("N1", 1.02, 0.0), ("GB", 1.00, -6.0), ("N3", 0.98, 0.0), ("N5", 1.00, -0.5), ("GD", 1.00, -7.0)]),
        (7.6, [("N4k", 1.00, 0.0), ("N2", 1.03, -0.5), ("GC", 0.97, -6.0), ("N3", 1.02, 0.0), ("N4b", 0.98, -1.0), ("N5", 1.03, 0.0)]),
        (9.0, [("N2", 0.98, 0.0), ("N4a", 1.02, -0.5), ("GF", 1.00, -6.5), ("N1", 0.97, 0.0), ("N5", 1.00, 0.5), ("GD", 1.02, -7.0)]),
    ],
    "izci": [
        (6.1, [("N5", 1.00, 0.0), ("N3", 1.03, 0.0), ("GC", 1.00, -5.0), ("N2", 0.98, -0.5), ("N4b", 1.00, -1.0)]),
        (7.2, [("N1", 0.98, 0.0), ("GF", 1.00, -5.5), ("N4k", 1.03, 0.0), ("N3", 0.97, -0.5), ("GD", 1.00, -6.0), ("N5", 1.02, 0.0)]),
        (8.7, [("N2", 1.02, 0.0), ("GB", 0.98, -5.0), ("N4a", 1.00, -0.5), ("N1", 1.03, 0.0), ("GD", 1.00, -6.0)]),
    ],
}

# tur EQ'su (dB; alt / ust raf, tepe, yuksek geciren). Asker gogusten ve koyu, polis notr, kadin ince, izci kiz en ince
EQ = {
    "asker": [("hp", 35, 0, 0), ("alt", 180, 3.0, 0), ("tepe", 350, 1.5, 0.8), ("ust", 3500, -3.0, 0)],
    "polis": [("hp", 35, 0, 0), ("tepe", 500, 1.0, 0.9), ("ust", 6000, -1.0, 0)],
    "kadin": [("hp", 140, 0, 0), ("alt", 300, -3.0, 0), ("tepe", 2500, 2.0, 0.7), ("ust", 6000, 1.0, 0)],
    "izci": [("hp", 200, 0, 0), ("alt", 400, -5.0, 0), ("tepe", 3000, 3.0, 0.6), ("ust", 6000, 1.5, 0)],
}


def eq_uygula(y, tur):
    n = len(y)
    f = np.fft.rfftfreq(n, 1 / SR)
    fs = np.maximum(f, 1.0)
    g = np.zeros_like(f)
    H = np.ones_like(f)
    for tip, fc, kaz, gen in EQ[tur]:
        if tip == "alt":
            g += kaz / (1 + (fs / fc) ** 2)
        elif tip == "ust":
            g += kaz * (fs / fc) ** 2 / (1 + (fs / fc) ** 2)
        elif tip == "tepe":
            g += kaz * np.exp(-0.5 * (np.log2(fs / fc) / gen) ** 2)
        elif tip == "hp":
            H = H / np.sqrt(1 + (fc / fs) ** 4)
    H = H * 10 ** (g / 20)
    H[0] = 0.0
    # dairesel (dongu periyodik): dikis surekli kalir
    return np.fft.irfft(np.fft.rfft(y) * H, n)


def sinirla(x, esik):
    # sarmal ileri bakan tepe sinirlayici: gereken kazancin 3 ms cevresindeki en kucugu, Hann ile yumusatilmis (her ornekte <= gereken)
    from numpy.lib.stride_tricks import sliding_window_view
    w = int(0.003 * SR)
    gerek = np.minimum(1.0, esik / np.maximum(np.abs(x), 1e-12))
    ped = np.concatenate([gerek[-2 * w:], gerek, gerek[:2 * w]])
    mn = sliding_window_view(ped, 2 * w + 1).min(axis=1)
    k = np.hanning(2 * w + 3)[1:-1]; k /= k.sum()
    sm = np.convolve(mn, k, mode="valid")
    return x * sm, float((sm < 0.9999).mean())


def parca_yap(ad, oran, kazanc):
    kay, a, b, gi, ci = PARCA[ad]
    x = KAY[kay][int(round(a * SR)):int(round(b * SR))]
    # parca basina DC: aralar tam sessiz kalsin (butun donguden silince aralara sabit -55 dBFS biniyordu)
    x = x - x.mean()
    if ESLE[kay]:
        x = x * 10 ** ((N_ETKIN - etkin(x)) / 20)
    x = hiz(x, oran)
    x = yumusat(x, gi, ci)
    return x * 10 ** (kazanc / 20)


def dongu_yap(tur, i, L, tarif):
    rng = np.random.default_rng(800 + 37 * i + sum(map(ord, tur)))
    parcalar = [parca_yap(ad, o, k) for ad, o, k in tarif]
    N = int(round(L * SR))
    toplam = sum(len(p) for p in parcalar)
    bos = N - toplam
    w = rng.uniform(0.6, 1.4, len(parcalar)); w /= w.sum()
    araliklar = np.floor(w * bos).astype(np.int64)
    araliklar[-1] += bos - araliklar.sum()
    y = np.zeros(N)
    t = 0
    sinirlar = []
    for (ad, o, k), p, g in zip(tarif, parcalar, araliklar):
        y[t:t + len(p)] += p
        sinirlar.append({"parca": ad, "bas": int(t), "son": int(t + len(p)), "hiz": o, "kazanc": k, "ara_sonra": round(float(g) / SR, 3)})
        t += len(p) + int(g)
    assert t == N, (t, N)
    return y, sinirlar, [float(g) / SR for g in araliklar], toplam / SR


def kazanc_ayarla(y, hedef_rms_db, hedef_etkin_db):
    # duz RMS ve etkin RMS'in Normal.wav'dan sapmasi esit dagilsin; sonra tepe sinirlayici; iki tur
    oran = 0.0
    for _ in range(3):
        d = ((hedef_rms_db - db(math.sqrt(np.mean(y ** 2)))) + (hedef_etkin_db - etkin(y))) / 2
        y = y * 10 ** (d / 20)
        if np.abs(y).max() > TEPE:
            y, oran = sinirla(y, TEPE)
    return y, oran


def guid_topla():
    g = set()
    for kok, _, ds in os.walk(os.path.join(P, "Assets")):
        for d in ds:
            if d.endswith(".meta"):
                try:
                    with open(os.path.join(kok, d), encoding="utf-8", errors="ignore") as fh:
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


def meta_yaz(yol, sablon, var, klasor=False):
    m = yol + ".meta"
    if os.path.exists(m):
        return "var"
    g = yeni_guid(var)
    if klasor:
        icerik = "fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % g
    else:
        icerik = re.sub(r"guid: [0-9a-f]{32}", "guid: " + g, sablon, count=1)
    with open(m, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(icerik)
    return g


def wav_yaz(yol, y):
    q = np.clip(np.round(y * 32767.0), -32768, 32767).astype("<i2")
    with wave.open(yol, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(np.repeat(q, 2).tobytes())


def main():
    os.makedirs(R, exist_ok=True)
    n_rms = db(math.sqrt(np.mean(KAY["N"] ** 2)))
    with open(os.path.join(E, "Normal.wav.meta"), encoding="utf-8") as fh:
        sablon = fh.read()
    var = guid_topla()
    rapor = ["08.12 zombi dongu uretimi (zombi_ses_uret.py). Normal.wav kanal basina RMS %.2f dB, etkin %.2f dB" % (n_rms, N_ETKIN)]
    os.makedirs(CIKTI, exist_ok=True)
    rapor.append("klasor meta ZombiSes: " + meta_yaz(CIKTI, sablon, var, True))
    hepsi = {}
    for tur, liste in TARIF.items():
        kl = os.path.join(CIKTI, tur)
        os.makedirs(kl, exist_ok=True)
        rapor.append("klasor meta %s: %s" % (tur, meta_yaz(kl, sablon, var, True)))
        for i, (L, tarif) in enumerate(liste, 1):
            y, sinirlar, aralik, ses_sure = dongu_yap(tur, i, L, tarif)
            assert min(aralik) >= 0.05 and max(aralik) <= 0.75, (tur, i, aralik)
            y = eq_uygula(y, tur)
            y, sinirli = kazanc_ayarla(y, n_rms, N_ETKIN)
            ad = "zombi_%s_%d" % (tur, i)
            yol = os.path.join(kl, ad + ".wav")
            wav_yaz(yol, y)
            g = meta_yaz(yol, sablon, var)
            hepsi[ad] = {"tur": tur, "dosya": os.path.relpath(yol, P), "uzunluk": L, "ornek": len(y), "parcalar": sinirlar}
            rapor.append("%-16s %.2f sn  obek %.2f sn  aralar %s  sira %s  sinirlanan %.3f%%  meta %s" % (
                ad, L, ses_sure, " ".join("%.2f" % a for a in aralik), "-".join(p for p, _, _ in tarif), 100 * sinirli, g))
    with open(os.path.join(R, "dikisler.json"), "w", encoding="utf-8") as fh:
        json.dump(hepsi, fh, ensure_ascii=False, indent=1)
    with open(os.path.join(R, "uretim.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(rapor) + "\n")
    print("\n".join(rapor))


main()
