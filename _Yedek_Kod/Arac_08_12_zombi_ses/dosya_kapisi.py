# -*- coding: utf-8 -*-
# 08.12 zombi dongulerinin dosya kapisi (Fable C): her dongu icin
#   bicim (44.1 kHz / 16 bit / stereo, L=R), uzunluk 6-10 sn ve tur icinde hepsi ayri, turler arasi ortak dosya yok (icerik ozeti),
#   tepe <= -1 dBFS, kanal basina duz RMS ve etkin RMS Normal.wav'in +-1.5 dB'si,
#   dikis: her parca siniri + sarma noktasi (son -> bas) icin 5 kHz ustu patlama puani (cevredeki sinyalli pencerelerin ortancasina gore <= 6 dB;
#          cevre sessizse dikis duzeyi <= -60 dBFS); dedektorun kendisi kasitli sert ek ile denenir (TIK yakalanmali),
#   ton_olc.py (27.11, oldugu gibi): yerel tepe <= 15 dB, sabit ton orani <= 0.02; spektro.py (23.11): PNG (goz: yatay cizgi yok).
# python dosya_kapisi.py <proje kok> <rapor klasoru>   (rapor klasorunde zombi_ses_uret.py'nin dikisler.json'u olmali)
import os, sys, json, wave, math, csv, subprocess, hashlib
import numpy as np

P = sys.argv[1] if len(sys.argv) > 1 else r"E:\ptz_snap_C"
R = sys.argv[2] if len(sys.argv) > 2 else r"E:\ptz_out\c_08_12\dosya"
SR = 44100
A27 = os.path.join(P, "_Yedek_Kod", "Arac_27_11_ses")
A23 = os.path.join(P, "_Yedek_Kod", "Arac_23_11_ses2")
NORMAL = os.path.join("Assets", "Audio", "Enemy", "Normal.wav")
satir, hata = [], 0


def L(s):
    satir.append(s); print(s)


def kontrol(ok, s):
    global hata
    if not ok:
        hata += 1
    L(("TAMAM " if ok else "HATA  ") + s)


def oku(yol):
    with wave.open(yol, "rb") as w:
        n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
        ham = w.readframes(n)
    x = np.frombuffer(ham, "<i2").astype(np.float64) / 32768.0
    return x.reshape(-1, ch), ch, sw, sr, hashlib.md5(ham).hexdigest()


def db(v):
    return 20 * math.log10(max(float(v), 1e-12))


def etkin(m):
    w = int(0.05 * SR); k = len(m) // w
    pr = np.sqrt(np.mean(m[:k * w].reshape(k, w) ** 2, axis=1))
    e = pr[pr > pr.max() * 0.01]
    return db(math.sqrt(float(np.mean(e ** 2))))


def tiz(y):
    S = np.fft.rfft(y); f = np.fft.rfftfreq(len(y), 1 / SR)
    S[f < 5000] = 0
    return np.fft.irfft(S, len(y))


def prms(z, c, w):
    i = np.arange(c - w, c + w) % len(z)
    return math.sqrt(float(np.mean(z[i] ** 2)))


def dikis_puani(y, h, j):
    w = int(0.002 * SR)
    e = prms(h, j, w)
    ref = []
    for c in range(j - int(0.06 * SR), j + int(0.06 * SR), w):
        if abs(c - j) < int(0.006 * SR):
            continue
        if db(prms(y, c, w)) > -60:
            ref.append(prms(h, c, w))
    if not ref:
        return db(e), None
    return db(e), db(e / max(float(np.median(ref)), 1e-12))


def dikis_gecer(duzey, puan):
    return (puan is None and duzey <= -60) or (puan is not None and (puan <= 6.0 or duzey <= -60))


def main():
    with open(os.path.join(R, "dikisler.json"), encoding="utf-8") as fh:
        D = json.load(fh)
    n, _, _, _, n_ozet = oku(os.path.join(P, NORMAL))
    n_rms = db(math.sqrt(np.mean(n[:, 0] ** 2))); n_et = etkin(n[:, 0])
    L("Normal.wav: kanal basina RMS %.2f dB, etkin %.2f dB, tepe %.2f dBFS, %.2f sn" % (n_rms, n_et, db(np.abs(n).max()), len(n) / SR))

    # dedektor denemesi: Normal'in uzun obeginde iki ayri yer sert (yumusatmasiz) eklenir -> TIK yakalanmali; ayni yerde 40 ms yumusak ek -> gecmeli
    m = n[:, 0]
    a, b = m[int(4.6 * SR):int(5.1 * SR)], m[int(6.0 * SR):int(6.5 * SR)]
    sert = np.concatenate([a, b, np.zeros(SR // 2)])
    k = int(0.04 * SR); r = 0.5 * (1 - np.cos(np.pi * np.arange(k) / (k - 1)))
    yum = np.concatenate([a[:-k], a[-k:] * r[::-1] + b[:k] * r, b[k:], np.zeros(SR // 2)])
    d1, p1 = dikis_puani(sert, tiz(sert), len(a))
    d2, p2 = dikis_puani(yum, tiz(yum), len(a) - k // 2)
    kontrol(not dikis_gecer(d1, p1), "dedektor: sert ek TIK olarak yakalandi (duzey %.1f dBFS, puan %s dB)" % (d1, "-" if p1 is None else "%.1f" % p1))
    kontrol(dikis_gecer(d2, p2), "dedektor: 40 ms capraz gecisli ek gecti (duzey %.1f dBFS, puan %s dB)" % (d2, "-" if p2 is None else "%.1f" % p2))
    dn, pn = dikis_puani(m, tiz(m), 0)
    L("BILGI Normal.wav'in kendi sarma noktasi (kayit sonu kesik, bas sessiz): duzey %.1f dBFS, puan %s dB" % (dn, "-" if pn is None else "%.1f" % pn))

    ozetler, uzunluk = {}, {}
    csv_satir = [{"dosya": NORMAL}]
    for ad, v in sorted(D.items()):
        yol = os.path.join(P, v["dosya"])
        x, ch, sw, sr, oz = oku(yol)
        csv_satir.append({"dosya": v["dosya"]})
        tur = v["tur"]
        sure = len(x) / SR
        uzunluk.setdefault(tur, []).append(round(sure, 2))
        ozetler.setdefault(oz, []).append(ad)
        kontrol(ch == 2 and sw == 2 and sr == SR and np.array_equal(x[:, 0], x[:, 1]), "%s: bicim %d kanal %d bit %d Hz, L=R" % (ad, ch, 8 * sw, sr))
        kontrol(6.0 <= sure <= 10.0, "%s: uzunluk %.2f sn (6-10)" % (ad, sure))
        tepe = db(np.abs(x).max())
        kontrol(tepe <= -1.0, "%s: tepe %.2f dBFS (<= -1)" % (ad, tepe))
        rms = db(math.sqrt(np.mean(x[:, 0] ** 2))); et = etkin(x[:, 0])
        kontrol(abs(rms - n_rms) <= 1.5 and abs(et - n_et) <= 1.5, "%s: RMS %.2f dB (Normal %+.2f), etkin %.2f dB (Normal %+.2f)" % (ad, rms, rms - n_rms, et, et - n_et))
        y = x[:, 0]; h = tiz(y)
        noktalar = [0] + sorted({p["bas"] for p in v["parcalar"]} | {p["son"] % len(y) for p in v["parcalar"]})
        kotu, enk = [], (-999.0, None, 0)
        for j in noktalar:
            d, p = dikis_puani(y, h, j)
            if not dikis_gecer(d, p):
                kotu.append("%.3f sn (%.1f dBFS, %s dB)" % (j / SR, d, "-" if p is None else "%.1f" % p))
            if p is not None and p > enk[0]:
                enk = (p, d, j)
        kontrol(not kotu, "%s: %d dikis (sarma dahil) tiksiz%s; en yuksek puan %s" % (
            ad, len(noktalar), (" -> TIK: " + ", ".join(kotu)) if kotu else "",
            "-" if enk[1] is None else "%.1f dB @%.3f sn (%.1f dBFS)" % (enk[0], enk[2] / SR, enk[1])))
        ds, ss = db(prms(y, 0, int(0.002 * SR))), abs(y[0] - y[-1])
        L("      sarma: bas/son ornek farki %.5f, sarma penceresi %.1f dBFS" % (ss, ds))
    for tur, u in sorted(uzunluk.items()):
        kontrol(len(u) >= 2 and len(set(u)) == len(u), "%s: %d dongu, uzunluklar %s (hepsi ayri)" % (tur, len(u), u))
    kontrol(all(len(v) == 1 for v in ozetler.values()) and n_ozet not in ozetler, "12 dosyanin icerigi birbirinden ve Normal.wav'dan farkli (md5)")

    # ton_olc (27.11, degistirilmeden)
    yol_csv = os.path.join(R, "olcum_zombi.csv")
    with open(yol_csv, "w", newline="", encoding="utf-8") as fh:
        w = csv.DictWriter(fh, fieldnames=["dosya"]); w.writeheader(); w.writerows(csv_satir)
    subprocess.run([sys.executable, os.path.join(A27, "ton_olc.py"), P, yol_csv], capture_output=True, text=True)
    ton = {r["dosya"]: r for r in csv.DictReader(open(os.path.join(R, "ton.csv"), encoding="utf-8"))}
    for r0 in csv_satir:
        t = ton.get(r0["dosya"])
        if t is None:
            kontrol(False, "ton_olc sonucu yok: " + r0["dosya"]); continue
        yerel, oran = float(t["tepe_yerel_db"]), float(t["sabit_ton_orani"])
        ad = os.path.splitext(os.path.basename(r0["dosya"]))[0]
        if r0["dosya"] == NORMAL:
            L("BILGI ton_olc Normal.wav (kaynak): yerel tepe %.1f dB, sabit ton %.2f" % (yerel, oran))
        else:
            kontrol(yerel <= 15.0 and oran <= 0.02, "%s: ton_olc yerel tepe %.1f dB (<= 15), sabit ton %.2f (~0) @%s Hz" % (ad, yerel, oran, t["ton_hz"]))

    # spektro (23.11, degistirilmeden): goz kontrolu
    png = os.path.join(R, "spektro_zombi.png")
    dosyalar = [os.path.join(P, NORMAL)] + [os.path.join(P, v["dosya"]) for _, v in sorted(D.items())]
    subprocess.run([sys.executable, os.path.join(A23, "spektro.py"), png] + dosyalar, capture_output=True, text=True)
    L("spektrogram: " + png + (" (var)" if os.path.exists(png) else " (YOK)"))
    L("BITTI hata=%d" % hata)
    with open(os.path.join(R, "kapi.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(satir) + "\n")


main()
