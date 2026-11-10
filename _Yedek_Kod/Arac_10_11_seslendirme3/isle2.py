# secilen ham seslendirmeyi oyun klibine cevirir (44.1 kHz, 16 bit mono) ve son hali Whisper ile tekrar denetler.
# komuta: hafif telsiz rengi (200 Hz - 6 kHz, yumusak sikistirma, az doygunluk, kisa squelch), anlasilirlik once.
# spiker: tok + parlak, sikistirma, dogal sonumlu salon yankisi (gurultu tepki, tarak suzgec YOK: metalik yapiyordu).
# kullanim: python -I isle2.py <cikti> <secim.json> [<secim.json> ...]   ses calmaz.
import json, os, sys, uuid, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, sentez

sys.stdout.reconfigure(encoding="utf-8")
SR = 44100
rng = np.random.default_rng(20261110)


def biquad(x, b, a):
    b0, b1, b2 = b; a0, a1, a2 = a
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros_like(x); x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        v = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, x[i], y1, v
        y[i] = v
    return y


def lp(x, fc, q=0.707):
    w = 2 * np.pi * fc / SR; a = np.sin(w) / (2 * q); c = np.cos(w)
    return biquad(x, ((1 - c) / 2, 1 - c, (1 - c) / 2), (1 + a, -2 * c, 1 - a))


def hp(x, fc, q=0.707):
    w = 2 * np.pi * fc / SR; a = np.sin(w) / (2 * q); c = np.cos(w)
    return biquad(x, ((1 + c) / 2, -(1 + c), (1 + c) / 2), (1 + a, -2 * c, 1 - a))


def tepe(x, fc, db, q=1.0):
    A = 10 ** (db / 40); w = 2 * np.pi * fc / SR; a = np.sin(w) / (2 * q); c = np.cos(w)
    return biquad(x, (1 + a * A, -2 * c, 1 - a * A), (1 + a / A, -2 * c, 1 - a / A))


def alt_raf(x, fc, db):
    A = 10 ** (db / 40); w = 2 * np.pi * fc / SR; c = np.cos(w); s = np.sin(w); al = s / 2 * np.sqrt(2)
    k = 2 * np.sqrt(A) * al
    b = (A * ((A + 1) - (A - 1) * c + k), 2 * A * ((A - 1) - (A + 1) * c), A * ((A + 1) - (A - 1) * c - k))
    a = ((A + 1) + (A - 1) * c + k, -2 * ((A - 1) + (A + 1) * c), (A + 1) + (A - 1) * c - k)
    return biquad(x, b, a)


def zarf(x, atak, birakma):
    y = np.zeros_like(x); e = 0.0
    ka, kb = np.exp(-1 / (atak * SR)), np.exp(-1 / (birakma * SR))
    ax = np.abs(x)
    for i in range(len(x)):
        k = ka if ax[i] > e else kb
        e = k * e + (1 - k) * ax[i]; y[i] = e
    return y


def sikistir(x, esik_db, oran, atak=0.004, birakma=0.12):
    e_db = 20 * np.log10(zarf(x, atak, birakma) + 1e-9)
    kazanc = -np.maximum(0, e_db - esik_db) * (1 - 1 / oran)
    return x * 10 ** (kazanc / 20)


def etkin_rms(x):
    k = int(0.02 * SR)
    r = np.sqrt(np.convolve(x ** 2, np.ones(k) / k, "same"))
    esik = r.max() * 0.1
    return np.sqrt(np.mean(x[r > esik] ** 2)) if np.any(r > esik) else 1e-9


def kirp(x, on=0.08, son=0.18):
    k = int(0.01 * SR)
    r = np.sqrt(np.convolve(x ** 2, np.ones(k) / k, "same"))
    ac = np.nonzero(r > r.max() * 0.03)[0]       # -30 dB: yumusak baslangic (ç, s, f) kesilmesin
    if not len(ac): return x
    return x[max(0, ac[0] - int(on * SR)):min(len(x), ac[-1] + int(son * SR))]


def pembe(n):
    X = np.fft.rfft(rng.standard_normal(n))
    f = np.arange(len(X)); f[0] = 1
    return np.fft.irfft(X / np.sqrt(f), n)


def squelch(sure, acilis):
    n = int(sure * SR); t = np.arange(n) / SR
    g = hp(lp(rng.standard_normal(n), 4200), 900)
    z = np.exp(-t / 0.014) if acilis else (1 - np.exp(-t / 0.003)) * np.exp(-t / 0.016)
    return g / (np.max(np.abs(g)) + 1e-9) * z


def telsiz(x):
    x = kirp(x, 0.06, 0.15)
    y = hp(hp(x, 200), 200)
    y = lp(lp(y, 5600), 7000)
    y = tepe(y, 2300, 3.0, 0.9)
    y = tepe(y, 450, -2.0, 0.8)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = sikistir(y, -24, 3.0)
    y = sikistir(y, -18, 4.0, 0.002, 0.06)       # ikinci kat: hece tepeleri (telsiz sesi sikisiktir)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = 0.65 * y + 0.35 * np.tanh(1.6 * y) / np.tanh(1.6)        # az doygunluk: telsiz hoparloru
    # tasiyici gurultusu: cok alcak, iletim boyunca
    g = hp(lp(pembe(len(y)), 5000), 300)
    g = g / (np.sqrt(np.mean(g ** 2)) + 1e-9) * etkin_rms(y) * 10 ** (-40 / 20)
    y = y + g
    bas = squelch(0.07, True) * etkin_rms(y) * 1.4
    son = squelch(0.06, False) * etkin_rms(y) * 1.0
    a = len(bas) + int(0.025 * SR)
    aralik = (a, a + len(y))
    y = np.concatenate([bas, np.zeros(int(0.025 * SR)), y, np.zeros(int(0.02 * SR)), son])
    return y, -14.0, aralik     # eski klipler -12, efektler -15/-17: catismada kaybolmasin


def salon(n_sure=1.3, rt60=1.0):
    n = int(n_sure * SR); t = np.arange(n) / SR
    ir = rng.standard_normal(n) * np.exp(-6.91 * t / rt60)
    ir = hp(lp(ir, 4500), 220)
    ir[:int(0.028 * SR)] = 0.0                     # on gecikme
    return ir / (np.sqrt(np.sum(ir ** 2)) + 1e-9)


def katla(x, h):
    n = len(x) + len(h) - 1; m = 1 << int(np.ceil(np.log2(n)))
    return np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(h, m), m)[:n]


def spiker(x):
    x = kirp(x, 0.03, 0.12)
    y = hp(x, 80)
    y = alt_raf(y, 150, 1.5)
    y = tepe(y, 3500, 3.0, 0.9)                  # netlik (ünsüzler)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = sikistir(y, -20, 3.0)
    y = sikistir(y, -14, 3.0, 0.002, 0.06)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = sikistir(y, -9, 8.0, 0.0005, 0.03)       # hizli tepe sikistirici: anons sesi tok ve esit (son sinirlayici az calissin)
    kuru = np.concatenate([y, np.zeros(int(0.9 * SR))])
    # kisa, az salon: fazlasi heceleri bulandiriyordu ("Çifte darbe" -> "Çift edar be", olculdu)
    islak = katla(kuru, salon(1.0, 0.7))[:len(kuru)]
    islak = islak / (etkin_rms(islak) + 1e-9) * etkin_rms(y) * 10 ** (-18 / 20)
    out = kuru + islak
    # yankinin kuyrugu yumusak bitsin
    k = int(0.5 * SR); out[-k:] *= np.linspace(1, 0, k) ** 2
    return out, -13.0, (0, len(y))


SINIRLAMA = {}


def sinirla(y, tavan, ileri=0.005, birakma=0.06):
    # ileriyi goren tepe sinirlayici: kazanc 5 ms once iner, 60 ms'de geri gelir (kirpma / bozulma yok)
    from numpy.lib.stride_tricks import sliding_window_view
    k = int(ileri * SR)
    g = np.minimum(1.0, tavan / (np.abs(y) + 1e-12))
    gp = np.concatenate([g, np.ones(k)])
    g = sliding_window_view(gp, k + 1).min(axis=1)[:len(y)]
    kb = np.exp(-1 / (birakma * SR)); e = 1.0; out = np.empty_like(g)
    for i in range(len(g)):
        e = g[i] if g[i] < e else kb * e + (1 - kb) * g[i]
        out[i] = e
    return y * out, 20 * np.log10(out.min())


def seviye(y, hedef_db, ad="", aralik=None):
    # seviye sadece konusma araligindan olculur (spiker yankı kuyrugu ortalamayi dusurup kazanci sisiriyordu)
    y = y - np.mean(y)
    a, b = aralik if aralik else (0, len(y))
    olc = lambda z: etkin_rms(z[a:b]) + 1e-9
    tavan = 10 ** (-1.0 / 20)
    kazanc = 10 ** (hedef_db / 20) / olc(y)
    for _ in range(4):
        z, en_cok = sinirla(y * kazanc, tavan)
        if en_cok < -6.0:                        # sinirlayici 6 dB'den fazla calismasin: hedeften feragat
            kazanc *= 10 ** ((en_cok + 6.0) / 20); continue
        fark = hedef_db - 20 * np.log10(olc(z))
        if fark < 0.4: break
        kazanc *= 10 ** (min(fark, 2.0) / 20)
    z, en_cok = sinirla(y * kazanc, tavan)
    if en_cok < -6.0:
        kazanc *= 10 ** ((en_cok + 6.0) / 20)
        z, en_cok = sinirla(y * kazanc, tavan)
    y = z
    SINIRLAMA[ad] = round(float(en_cok), 1)
    n = int(0.004 * SR); y[:n] *= np.linspace(0, 1, n)
    n = int(0.02 * SR); y[-n:] *= np.linspace(1, 0, n)
    return y


META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conserveMemory: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  preloadAudioData: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

def isle(yol_ham, karakter, ad):
    # yanki tepkisi / tasiyici gurultusu her satir+aday icin sabit: ayni giris -> ayni klip (denetlenen = yazilan)
    global rng
    import zlib
    rng = np.random.default_rng(zlib.crc32(os.path.basename(yol_ham).encode("utf-8")))
    x, sr = asr.oku_wav(yol_ham)
    x = asr.ornekle(x, sr, SR)
    y, hedef, aralik = telsiz(x) if karakter == "komuta" else spiker(x)
    return seviye(y, hedef, ad, aralik)


if __name__ == "__main__":
    # --hepsi: secimi ISLENMIS hal uzerinden yap (her aday islenir, Whisper'a verilir); yoksa ham secim kullanilir
    hepsi = "--hepsi" in sys.argv
    # --rapor <rapor.json>: onceki --hepsi turunun secimlerini kullan (sadece son hal yeniden yazilip denetlenir)
    onceki = {}
    if "--rapor" in sys.argv:
        i = sys.argv.index("--rapor"); onceki = json.load(open(sys.argv[i + 1], encoding="utf-8")); del sys.argv[i:i + 2]
    argv = [a for a in sys.argv if a != "--hepsi"]
    CIKTI = argv[1]; os.makedirs(CIKTI, exist_ok=True)
    tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
    rapor = {}
    for sy in argv[2:]:
        secim = json.load(open(sy, encoding="utf-8"))
        kok = os.path.dirname(sy)
        for ad, s in secim.items():
            if ad in onceki: s["secilen"] = onceki[ad]["secilen"]
            if hepsi and ad not in onceki:
                en = None
                for a in s["adaylar"]:
                    y = isle(os.path.join(kok, "ham", f"{ad}__{a['n']}.wav"), s["karakter"], ad)
                    yz, gv = tan.yaz(y, SR)
                    hh = asr.hata_orani(s["metin"], yz)
                    print(f"   {ad} aday #{a['n']} islenmis hata {hh:4.2f} lp {gv:6.2f} | {yz}", flush=True)
                    if en is None or (hh, -gv) < (en[0], -en[1]): en = (hh, gv, a["n"], y, SINIRLAMA[ad])
                s["secilen"] = en[2]; y = en[3]; SINIRLAMA[ad] = en[4]
            else:
                y = isle(os.path.join(kok, "ham", f"{ad}__{s['secilen']}.wav"), s["karakter"], ad)
            yol = os.path.join(CIKTI, ad + ".wav")
            with wave.open(yol, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            if not os.path.exists(yol + ".meta"):
                open(yol + ".meta", "w", encoding="utf-8", newline="\n").write(META.format(guid=uuid.uuid4().hex))
            yazi, guven = tan.yaz(y, SR)
            h = asr.hata_orani(s["metin"], yazi)
            rapor[ad] = {"metin": s["metin"], "secilen": s["secilen"], "yazi": yazi, "hata": round(h, 3), "lp": round(guven, 3), "sure": round(len(y) / SR, 2),
                         "tepe_db": round(20 * np.log10(np.max(np.abs(y)) + 1e-9), 1), "rms_db": round(20 * np.log10(etkin_rms(y)), 1),
                         "sinirlama_db": SINIRLAMA.get(ad)}
            print(f"{ad:18s} hata {h:4.2f} lp {guven:6.2f} sure {len(y) / SR:4.1f} sn  rms {rapor[ad]['rms_db']} tepe {rapor[ad]['tepe_db']} sinir {SINIRLAMA.get(ad)} dB | {yazi}", flush=True)
    json.dump(rapor, open(os.path.join(CIKTI, "rapor.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
