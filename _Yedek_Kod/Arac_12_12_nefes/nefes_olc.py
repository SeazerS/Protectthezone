# -*- coding: utf-8 -*-
# 12.12 nefes klipleri kabul kapilari A1-A17 (sentez belgesi 9.1). Kova tarifleri nefes_uret.py'den okunur (tek kaynak).
# Resmi araclar alt surecle: Arac_27_11_ses\ton_olc.py (A1, A15), Arac_23_11_efekt_ses\ses_incele.py (A2),
# Arac_23_11_ses2\spektro.py (A17 resmi; matplotlib ister).
#   python -I nefes_olc.py <hedef kok> <rapor>
#   cikti: <rapor>\kapilar.txt, olcum.csv (BOM'suz, ton_olc girdisi), ton.csv, olcum_klip.csv, kova\*.wav, spektro_kova_*.png
# Sira: nefes_uret.py -> nefes_dizi.py (A15 dizileri) -> nefes_olc.py. Bir kapi kalirsa cikis 1. SES DINLENMEDI.
import os, sys, re, csv, ast, math, wave, subprocess
import numpy as np

BURA = os.path.dirname(os.path.abspath(__file__))
ARAC = os.path.dirname(BURA)
TON_OLC = os.path.join(ARAC, "Arac_27_11_ses", "ton_olc.py")
SES_INCELE = os.path.join(ARAC, "Arac_23_11_efekt_ses", "ses_incele.py")
SPEKTRO = os.path.join(ARAC, "Arac_23_11_ses2", "spektro.py")
URET = os.path.join(BURA, "nefes_uret.py")
SR = 44100
BASLIK = ["ad", "kova", "uzunluk", "on", "tepe", "son10", "ver", "ikinci", "deneme", "ton_db", "etkin_db"]
# FLEURS turkce okuma oncesi nefes 1/3 oktav profili (dB, en yuksege gore; nefes_kaynak.md 5.1)
FL = {200: -8.3, 250: -9.9, 315: -6.0, 400: -8.6, 500: -7.4, 630: -6.7, 800: -9.5, 1000: -7.4, 1250: -2.6, 1600: 0.0,
      2000: -3.9, 2500: -8.9, 3150: -12.3, 4000: -13.0, 5000: -13.8, 6300: -11.8}
UCB16 = np.array(sorted(FL))
UCB_GENIS = np.array([125, 160, 200, 250, 315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000])
YASAK_ICERIK = ["zombi", "zombie", "uzak_inleme", "siren", "alarm", "heli"]
YASAK_AD = ["normal", "ghost_run", "steps", "death", "scream"]
PENCERE_FONK = {"hann_periyodik", "giris_yumusat", "son_yumusat"}
YASAK_KELIME = ["tik", "patlak", "modal", "tok", "ugultu"]


def uret_tarifleri():
    # uretecin tablolari (KOVALAR, TARIF, HEDEF ...) dosyadan calistirilarak alinir; __main__ degil, uretim yapmaz
    g = {"__name__": "nefes_uret_olcu"}
    with open(URET, encoding="utf-8") as fh:
        exec(compile(fh.read(), URET, "exec"), g)
    return g


def wav_oku(yol):
    with wave.open(yol, "rb") as w:
        n, ch, sw, sr = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
        d = w.readframes(n)
    x = np.frombuffer(d, "<i2").astype(float) / 32768.0
    if ch > 1:
        x = x.reshape(-1, ch).mean(axis=1)
    return x, sr, ch, sw


def wav_yaz(yol, y):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(np.clip(np.round(y * 32768), -32768, 32767).astype("<i2").tobytes())


def welch(x, nps):
    nps = max(64, min(nps, len(x)))
    h = nps // 2
    w = np.hanning(nps)
    fr = [x[i:i + nps] * w for i in range(0, len(x) - nps + 1, h)] or [np.pad(x, (0, nps - len(x))) * w]
    P = np.mean(np.abs(np.fft.rfft(np.array(fr), axis=1)) ** 2, axis=0)
    return np.fft.rfftfreq(nps, 1 / SR), P


def ucb(f, P, merkezler):
    out = []
    for fc in merkezler:
        m = (f >= fc * 2 ** (-1 / 6)) & (f < fc * 2 ** (1 / 6))
        out.append(10 * np.log10(P[m].sum() + 1e-30))
    return np.array(out)


def merkez(f, P):
    b = (f >= 100) & (f <= 7500)
    return float((f[b] * P[b]).sum() / (P[b].sum() + 1e-30))


def zarf(x):
    hop = int(0.005 * SR)
    n = int(0.01 * SR)
    xp = np.pad(x, (0, n))
    e = np.array([np.sqrt(np.mean(xp[i:i + n] ** 2)) for i in range(0, len(x), hop)])
    e = np.array([np.median(e[max(0, i - 2):i + 3]) for i in range(len(e))])
    return e / (e.max() + 1e-30), np.arange(len(e)) * 0.005


def bicim(x):
    # 10%-10% etkin bolgede: kemer uydurmasi a / b, atak 10->90, birakma 90->10, tepe konumu
    e, tt = zarf(x)
    a10 = np.where(e >= 0.1)[0]
    a90 = np.where(e >= 0.9)[0]
    t0, t1 = tt[a10[0]], tt[a10[-1]]
    eff = max(t1 - t0, 0.01)
    u = (tt[a10[0]:a10[-1] + 1] - t0) / eff
    ee = e[a10[0]:a10[-1] + 1]
    m = (u > 0.02) & (u < 0.98) & (ee > 0.05)
    A = np.c_[np.ones(m.sum()), np.log(u[m]), np.log(1 - u[m])]
    c, *_ = np.linalg.lstsq(A, np.log(ee[m]), rcond=None)
    return dict(eff=eff, a=float(c[1]), b=float(c[2]), atak=float(tt[a90[0]] - t0), birak=float(t1 - tt[a90[-1]]),
                tepe=float((tt[int(np.argmax(e))] - t0) / eff))


def parca(x, t0, t1):
    return x[max(0, int(t0 * SR)):max(int(t0 * SR) + 64, int(t1 * SR))]


def logparca(c0, c1, c2, u):
    return c0 * (c1 / c0) ** (2 * u) if u < 0.5 else c1 * (c2 / c1) ** (2 * u - 1)


def kosu(komut):
    r = subprocess.run(komut, capture_output=True)
    return r.returncode, r.stdout.decode("utf-8", "replace"), r.stderr.decode("utf-8", "replace")


class Kapi:
    def __init__(s):
        s.satir = []
        s.sonuc = {}

    def yaz(s, kimlik, gecti, ayrinti):
        s.sonuc[kimlik] = s.sonuc.get(kimlik, True) and bool(gecti)
        s.satir.append("%-4s %-6s %s" % (kimlik, "GECTI" if gecti else "KALDI", ayrinti))
        print(s.satir[-1])


def main():
    if len(sys.argv) < 3:
        print("kullanim: python -I nefes_olc.py <hedef kok> <rapor>")
        return 2
    kok, rapor = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
    os.makedirs(rapor, exist_ok=True)
    klasor = os.path.join(kok, "Assets", "Resources", "Nefes")
    G = uret_tarifleri()
    KOVALAR, TARIF, HEDEF = G["KOVALAR"], G["TARIF"], G["HEDEF"]
    ICE, DISA, TARIF_ETKIN = G["ICE"], G["DISA"], G.get("TARIF_ETKIN", {})
    K = Kapi()

    # ---------------- tablo
    ty = os.path.join(klasor, "nefes_tablo.txt")
    ham = open(ty, "rb").read()
    satirlar = ham.decode("utf-8").split("\n")
    if satirlar and satirlar[-1] == "":
        satirlar = satirlar[:-1]
    baslik = satirlar[0].split("\t")
    tablo = []
    for s in satirlar[1:]:
        c = s.split("\t")
        tablo.append(dict(ad=c[0], kova=c[1], uzunluk=float(c[2]), on=float(c[3]), tepe=float(c[4]), son10=float(c[5]),
                          ver=float(c[6]), ikinci=float(c[7]), deneme=int(c[8]), ton_db=float(c[9]), etkin_db=float(c[10])))
    # varyant -> tarif ve alt aralik (uretecin KOVALAR sirasiyla)
    bilgi = {}
    for kova, araliklar, _ in KOVALAR:
        i = 0
        for adet, lo, hi, tr in araliklar:
            for j in range(adet):
                i += 1
                bilgi["nefes_%s_%d" % (kova, i)] = dict(tarif=tr[j] if isinstance(tr, list) else tr, alt=(lo, hi, adet), kova=kova)
    X = {}
    for r in tablo:
        x, sr, ch, sw = wav_oku(os.path.join(klasor, r["ad"] + ".wav"))
        X[r["ad"]] = x
        r.update(sr=sr, ch=ch, sw=sw, n=len(x))
    kovalar = {}
    for r in tablo:
        kovalar.setdefault(r["kova"], []).append(r)

    # ---------------- A13 tablo butunlugu
    wavlar = sorted(f[:-4] for f in os.listdir(klasor) if f.lower().endswith(".wav"))
    sorun = []
    if ham[:3] == b"\xef\xbb\xbf":
        sorun.append("BOM var")
    if b"\r" in ham:
        sorun.append("CR var")
    if baslik != BASLIK:
        sorun.append("baslik %s" % baslik)
    if len(tablo) != 79 or len(wavlar) != 79 or sorted(r["ad"] for r in tablo) != wavlar:
        sorun.append("satir %d / wav %d / adlar esit %s" % (len(tablo), len(wavlar), sorted(r["ad"] for r in tablo) == wavlar))
    beklenen = {k: sum(a for a, *_ in ar) for k, ar, _ in KOVALAR}
    for k, n in beklenen.items():
        if len(kovalar.get(k, [])) != n:
            sorun.append("%s adet %d != %d" % (k, len(kovalar.get(k, [])), n))
    for r in tablo:
        if not (0 < r["on"] < r["tepe"] < r["son10"] < r["uzunluk"]):
            sorun.append(r["ad"] + " sira")
        if abs(r["uzunluk"] * SR - r["n"]) > 1.0:
            sorun.append(r["ad"] + " uzunluk %.6f != %d ornek" % (r["uzunluk"], r["n"]))
        if r["sr"] != SR or r["ch"] != 1 or r["sw"] != 2:
            sorun.append(r["ad"] + " bicim")
        if r["kova"] == "rahatlama" and not (r["on"] < r["ver"] < r["son10"]):
            sorun.append(r["ad"] + " ver yok")
        if r["kova"] == "yakala" and not (r["on"] < r["ikinci"] < r["son10"]):
            sorun.append(r["ad"] + " ikinci yok")
    # meta: her wav + tablo + klasor; GUID'ler tum Assets icinde tek
    guidler = {}
    for d, _, ds in os.walk(os.path.join(kok, "Assets")):
        for f in ds:
            if f.endswith(".meta"):
                try:
                    with open(os.path.join(d, f), encoding="utf-8", errors="ignore") as fh:
                        m = re.search(r"guid: ([0-9a-f]{32})", fh.read(400))
                    if m:
                        guidler.setdefault(m.group(1), []).append(os.path.join(d, f))
                except OSError:
                    pass
    bizim = [os.path.join(klasor, a + ".wav.meta") for a in wavlar] + [ty + ".meta", klasor + ".meta"]
    for mp in bizim:
        if not os.path.exists(mp):
            sorun.append("meta yok " + os.path.basename(mp))
            continue
        mt = open(mp, "rb").read().decode("utf-8")
        g = re.search(r"guid: ([0-9a-f]{32})", mt)
        if not g or len(guidler.get(g.group(1), [])) != 1:
            sorun.append("guid tek degil " + os.path.basename(mp))
        if mp.endswith(".wav.meta"):
            for anahtar in ("normalize: 0", "loadType: 0", "compressionFormat: 1", "quality: 1", "preloadAudioData: 0"):
                if anahtar not in mt:
                    sorun.append(os.path.basename(mp) + " " + anahtar + " yok")
        if "\r" in mt:
            sorun.append(os.path.basename(mp) + " CR")
    K.yaz("A13", not sorun, "79 satir = 79 wav, sira on<tepe<son10<uzunluk, uzunluk +-1 ornek, ver/ikinci, BOM/CR yok, meta+GUID tek (%d meta)%s"
          % (len(bizim), ("; SORUN: " + "; ".join(sorun[:12])) if sorun else ""))

    # ---------------- A14 adlar
    kotu = [a for a in wavlar if not re.match(r"^nefes_[a-z0-9_]+_\d+$", a) or any(y in a for y in YASAK_ICERIK) or a in YASAK_AD]
    K.yaz("A14", not kotu, "^nefes_[a-z0-9_]+_\\d+$, yasak ad yok%s" % ((" KOTU: " + ", ".join(kotu)) if kotu else ""))

    # ---------------- A3 duzey
    s = 10 ** (-3 / 20)
    a3 = {}
    sorun = []
    for r in tablo:
        x = X[r["ad"]]
        e = G["etkin_db"](x)
        tepe = 20 * math.log10(np.abs(x).max() + 1e-12)
        kirp = float(np.mean(np.abs(x) > 0.7 * s))
        dc = float(x.mean())
        r.update(etkin=e, tepe_dbfs=tepe, kirp=kirp, dc=dc)
        h = HEDEF[r["kova"]]
        ok = abs(e - h) <= 0.5 and tepe <= -3.0 and kirp <= 0.001 and abs(dc) < 1e-4 and abs(x[0]) < 1e-3 and abs(x[-1]) < 1e-3
        if not ok:
            sorun.append("%s etkin %.2f tepe %.2f kirp %.4f dc %.1e uc %.1e/%.1e" % (r["ad"], e, tepe, kirp, dc, x[0], x[-1]))
        b = a3.setdefault(r["kova"], [])
        b.append((e, tepe, kirp, dc))
    for k, L in a3.items():
        L = np.array(L)
        not_ = (" (tarif %.0f dB, %+.1f dB)" % (TARIF_ETKIN[k], HEDEF[k] - TARIF_ETKIN[k])) if k in TARIF_ETKIN else ""
        K.yaz("A3", True if not any(k in z for z in sorun) else False,
              "%-10s hedef %.1f%s etkin %.2f..%.2f, tepe en cok %.2f dBFS, tanh orani en cok %.4f, |DC| en cok %.1e"
              % (k, HEDEF[k], not_, L[:, 0].min(), L[:, 0].max(), L[:, 1].max(), L[:, 2].max(), np.abs(L[:, 3]).max()))
    if sorun:
        K.yaz("A3", False, "SORUN: " + "; ".join(sorun[:10]))

    # ---------------- spektral olculer (cekirdek = on..son10)
    for r in tablo:
        x = X[r["ad"]]
        c = parca(x, r["on"], r["son10"])
        f, P = welch(c, 2048)
        tum = P[f >= 20].sum()
        r["lo300"] = 10 * math.log10(P[(f >= 20) & (f < 300)].sum() / tum + 1e-30)
        r["hi10k"] = 10 * math.log10(P[f > 10000].sum() / tum + 1e-30)
        r["ucb16"] = ucb(f, P, UCB16)
        r["ucbg"] = ucb(f, P, UCB_GENIS)
        uc = []
        L = r["son10"] - r["on"]
        for k in range(3):
            ff, PP = welch(parca(x, r["on"] + L * k / 3, r["on"] + L * (k + 1) / 3), 1024)
            uc.append(merkez(ff, PP))
        r["ucluk"] = uc
        if r["kova"] != "rahatlama" and r["kova"] != "yakala":
            r.update(bicim(x))

    # ---------------- A4 FLEURS
    ag = [r for r in kovalar["l2_al"] if bilgi[r["ad"]]["tarif"] == "agiz_al"]
    fl = np.array([FL[int(v)] for v in UCB16])
    d = [float(np.sqrt(np.mean(((r["ucb16"] - r["ucb16"].max()) - fl) ** 2))) for r in ag]
    K.yaz("A4", np.median(d) <= 2.0 and max(d) <= 3.0, "l2_al agiz (%s) FLEURS 1/3 oktav uzakligi %s dB, ortanca %.2f (<=2.0), en cok %.2f (<=3.0)"
          % (",".join(r["ad"][-1] for r in ag), "/".join("%.2f" % v for v in d), np.median(d), max(d)))

    # ---------------- A5 merkez ucte birleri
    for k in ["l1_al", "l1_ver", "l2_al", "l2_ver", "l3_al", "l3_ver", "titrek", "birak"]:
        oran = []
        for r in kovalar[k]:
            mz = TARIF[bilgi[r["ad"]]["tarif"]]["mz"]
            hedef = [logparca(*mz, u) for u in (1 / 6, 0.5, 5 / 6)]
            oran.append([m / h for m, h in zip(r["ucluk"], hedef)])
        oran = np.array(oran)
        med = np.median(oran, axis=0)
        ok = np.all(np.abs(med - 1) <= 0.12) and np.all(np.abs(oran - 1) <= 0.20)
        K.yaz("A5", ok, "%-7s olculen/hedef ortanca bas/orta/son %s (+-12%%), varyant uc degerler %.2f..%.2f (+-20%%)"
              % (k, "/".join("%.2f" % v for v in med), oran.min(), oran.max()))

    # ---------------- A6 yukselen soluk / hizli atak
    for k, yuk in [("tukenis", True), ("irkilme", True), ("efor_al", True), ("l3_al", False)]:
        L = [r for r in kovalar[k] if k != "l3_al" or bilgi[r["ad"]]["tarif"] == "solu_al"]
        sb = [r["ucluk"][2] / r["ucluk"][0] for r in L]
        at = float(np.median([r["atak"] for r in L]))
        ok = at <= 0.12 and (not yuk or min(sb) >= 1.25)
        K.yaz("A6", ok, "%-8s son/bas merkez %s%s, ortanca atak %.3f sn (<=0.12)" % (
            k + (" solu" if k == "l3_al" else ""), "/".join("%.2f" % v for v in sb), " (>=1.25)" if yuk else " (tarif dusen, bilgi)", at))

    # ---------------- A7 kemer uydurma
    a7 = dict(a=np.median([r["a"] for r in ag]), b=np.median([r["b"] for r in ag]), tepe=np.median([r["tepe"] for r in ag]))
    K.yaz("A7", 0.18 <= a7["a"] <= 0.55 and 0.23 <= a7["b"] <= 0.65 and 0.28 <= a7["tepe"] <= 0.58,
          "l2_al agiz ortanca a %.2f [0.18,0.55], b %.2f [0.23,0.65], tepe konumu %.2f [0.28,0.58]" % (a7["a"], a7["b"], a7["tepe"]))

    # ---------------- A8 veris bicimi
    for k in ["l1_ver", "l2_ver", "l3_ver", "titrek", "birak", "of", "efor_hafif", "efor_agir"]:
        L = kovalar[k]
        tp = float(np.median([r["tepe"] for r in L]))
        ob = [r["birak"] / max(r["atak"], 1e-3) for r in L]
        K.yaz("A8", tp <= 0.35 and min(ob) >= 1.5, "%-10s ortanca tepe konumu %.2f (<=0.35), birakma/atak en az %.1f ortanca %.1f (>=1.5)"
              % (k, tp, min(ob), np.median(ob)))

    # ---------------- A9 alt bant, A10 ust bant
    for k, L in kovalar.items():
        if k == "rahatlama":
            lo_i, lo_d = [], []
            for r in L:
                x = X[r["ad"]]
                for (a, b), hedef in (((r["on"], r["ver"] - 0.10), lo_i), ((r["ver"], r["son10"]), lo_d)):
                    f, P = welch(parca(x, a, b), 2048)
                    hedef.append(10 * math.log10(P[(f >= 20) & (f < 300)].sum() / P[f >= 20].sum()))
            K.yaz("A9", max(lo_i) <= -10 and all(-12 <= v <= -5 for v in lo_d),
                  "%-10s icine cekis <300 Hz en cok %.1f dB (<=-10), veris %.1f..%.1f dB [-12,-5]" % (k, max(lo_i), min(lo_d), max(lo_d)))
            continue
        lo = [r["lo300"] for r in L]
        if k in ICE:
            K.yaz("A9", max(lo) <= -10, "%-10s ice   <300 Hz %.1f..%.1f dB (<=-10)" % (k, min(lo), max(lo)))
        elif k in DISA:
            K.yaz("A9", min(lo) >= -12 and max(lo) <= -5, "%-10s disa  <300 Hz %.1f..%.1f dB [-12,-5]" % (k, min(lo), max(lo)))
    hi = max(r["hi10k"] for r in tablo)
    K.yaz("A10", hi <= -18, ">10 kHz / toplam en cok %.1f dB (<=-18); kova en yuksekleri %s" % (
        hi, ", ".join("%s %.0f" % (k, max(r["hi10k"] for r in L)) for k, L in kovalar.items())))

    # ---------------- A11 sureler
    sorun = []
    ayrinti = []
    for kova, araliklar, _ in KOVALAR:
        L = kovalar[kova]
        i = 0
        for adet, lo, hi, tr in araliklar:
            sec = L[i:i + adet]
            i += adet
            if kova == "rahatlama":
                ic = [r["ver"] - r["on"] for r in sec]          # icine cekis + tepe
                dis = [r["son10"] - r["ver"] for r in sec]       # veris cekirdegi
                ok = all(0.83 * 0.98 <= v <= 1.16 * 1.02 for v in ic) and all(1.30 * 0.98 <= v <= 1.80 * 1.02 for v in dis)
                ayrinti.append("rahatlama ic+tepe %s, veris %s" % ("/".join("%.2f" % v for v in ic), "/".join("%.2f" % v for v in dis)))
                if not ok:
                    sorun.append("rahatlama parca")
                cek = sorted(dis)
                lo, hi = 1.30, 1.80
            else:
                cek = sorted(r["son10"] - r["on"] for r in sec)
                if any(not (lo * 0.98 <= v <= hi * 1.02) for v in cek):
                    sorun.append("%s %s aralik disi" % (kova, cek))
                if kova == "yakala":
                    p1 = [r["ikinci"] - r["on"] for r in sec]
                    p2 = [r["son10"] - r["ikinci"] for r in sec]
                    if not (all(0.135 * 0.98 <= v <= 0.20 * 1.02 for v in p1) and all(0.20 * 0.98 <= v <= 0.32 * 1.02 for v in p2)):
                        sorun.append("yakala parca")
                    ayrinti.append("yakala ilk+bosluk %s, asil %s" % ("/".join("%.3f" % v for v in p1), "/".join("%.3f" % v for v in p2)))
            bos = max(np.diff([lo] + cek + [hi])) if adet > 1 else 0.0
            sin_ = 2 * (hi - lo) / adet
            if adet > 1 and max(np.diff(cek)) > sin_:
                sorun.append("%s bosluk %.3f > %.3f" % (kova, max(np.diff(cek)), sin_))
            ayrinti.append("%s [%.2f,%.2f] %s" % (kova, lo, hi, "/".join("%.3f" % v for v in cek)))
    K.yaz("A11", not sorun, "cekirdekler aralikta +-2%%, komsu bosluk <= 2(ust-alt)/n%s" % ((" SORUN: " + "; ".join(sorun)) if sorun else ""))
    for a in ayrinti:
        K.satir.append("      " + a)

    # ---------------- A12 kova ici farklilik
    def zarf_mutlak(x):
        # mutlak zamanli (dosya basindan) 10 ms pencere / 5 ms adim dogrusal RMS zarfi; kisa olan sifirla uzatilir
        hop, n = int(0.005 * SR), int(0.01 * SR)
        xp = np.pad(x, (0, n))
        return np.array([np.sqrt(np.mean(xp[i:i + n] ** 2)) for i in range(0, len(x), hop)])
    en_zarf, en_ucb, en_xk = (0.0, ""), (99.0, ""), (0.0, "")
    for k, L in kovalar.items():
        Z = [zarf_mutlak(X[r["ad"]]) for r in L]
        for i in range(len(L)):
            for j in range(i + 1, len(L)):
                cift = "%s~%s" % (L[i]["ad"][6:], L[j]["ad"].rsplit("_", 1)[1])
                n = max(len(Z[i]), len(Z[j]))
                a, b = np.pad(Z[i], (0, n - len(Z[i]))), np.pad(Z[j], (0, n - len(Z[j])))
                v = float(np.corrcoef(a, b)[0, 1])
                if v > en_zarf[0]:
                    en_zarf = (v, cift)
                ua, ub = L[i]["ucbg"] - L[i]["ucbg"].mean(), L[j]["ucbg"] - L[j]["ucbg"].mean()
                v = float(np.sqrt(np.mean((ua - ub) ** 2)))
                if v < en_ucb[0]:
                    en_ucb = (v, cift)
                xa, xb = X[L[i]["ad"]], X[L[j]["ad"]]
                m = len(xa) + len(xb)
                cc = np.fft.irfft(np.fft.rfft(xa, m) * np.conj(np.fft.rfft(xb, m)), m)
                v = float(np.abs(cc).max() / math.sqrt((xa ** 2).sum() * (xb ** 2).sum()))
                if v > en_xk[0]:
                    en_xk = (v, cift)
    K.yaz("A12", en_zarf[0] < 0.98 and en_ucb[0] > 0.5 and en_xk[0] < 0.3,
          "kova ici ciftler: zarf korelasyonu en cok %.3f %s (<0.98), 1/3 oktav farki en az %.2f dB %s (>0.5), dalga capraz kor. "
          "en cok %.3f %s (<0.3)" % (en_zarf + en_ucb + en_xk))

    # ---------------- A16 kaynak temizligi
    kaynak = open(URET, encoding="utf-8").read()
    agac = ast.parse(kaynak)
    sorun = []
    izinli = set()
    for f in ast.walk(agac):
        if isinstance(f, ast.FunctionDef) and f.name in PENCERE_FONK:
            izinli.update(range(f.lineno, f.end_lineno + 1))
    for dugum in ast.walk(agac):
        if not isinstance(dugum, ast.Call):
            continue
        ad = dugum.func.attr if isinstance(dugum.func, ast.Attribute) else getattr(dugum.func, "id", "")
        if ad in ("sin", "cos", "sinh", "cosh") and dugum.lineno not in izinli:
            sorun.append("%s() pencere disi satir %d" % (ad, dugum.lineno))
        if ad == "open":
            kip = [a.value for a in dugum.args[1:2] if isinstance(a, ast.Constant)] + \
                  [k.value.value for k in dugum.keywords if k.arg == "mode" and isinstance(k.value, ast.Constant)]
            if any("b" in str(v) and "r" in str(v) for v in kip):
                sorun.append("ikili okuma satir %d" % dugum.lineno)
            if isinstance(dugum.func, ast.Attribute) and getattr(dugum.func.value, "id", "") == "wave" and any("r" in str(v) for v in kip):
                sorun.append("wave okuma satir %d" % dugum.lineno)
    for m in re.finditer(r"\b(sin|cos)\(", kaynak):
        s_ = kaynak.count("\n", 0, m.start()) + 1
        if s_ not in izinli:
            sorun.append("metinde %s( satir %d" % (m.group(1), s_))
    for kel in YASAK_KELIME:
        for m in re.finditer(r"\b%s\b" % kel, kaynak):
            sorun.append("'%s' satir %d" % (kel, kaynak.count("\n", 0, m.start()) + 1))
    for kel in ["ffmpeg", "soundfile", "librosa", "wavfile", "fromfile", "audioread", "pydub"]:
        if kel in kaynak:
            sorun.append("ses okuyucu '%s'" % kel)
    K.yaz("A16", not sorun, "uretec ses okumaz; sin/cos yalniz %s icinde; yasak kelime yok%s" % (
        "/".join(sorted(PENCERE_FONK)), (" SORUN: " + "; ".join(sorted(set(sorun)))) if sorun else ""))

    # ---------------- kova seritleri (A1 birlesik, A17)
    kd = os.path.join(rapor, "kova")
    os.makedirs(kd, exist_ok=True)
    seritler = []
    for k, L in kovalar.items():
        sil = np.zeros(int(0.05 * SR))
        y = np.concatenate(sum([[X[r["ad"]], sil] for r in L], []))
        yol = os.path.join(kd, "kova_%s.wav" % k)
        wav_yaz(yol, y)
        seritler.append(yol)
    dizi = [os.path.join(rapor, "dinleme", d) for d in ("dizi_toparlanma.wav", "dizi_kosu.wav")]
    olcum = os.path.join(rapor, "olcum.csv")
    with open(olcum, "w", encoding="utf-8", newline="") as fh:      # BOM'suz (ton_olc r["dosya"] okur)
        w = csv.writer(fh)
        w.writerow(["dosya"])
        for r in tablo:
            w.writerow([os.path.relpath(os.path.join(klasor, r["ad"] + ".wav"), kok)])
        for p in seritler + [d for d in dizi if os.path.exists(d)]:
            w.writerow([p])
    kod, out, err = kosu([sys.executable, "-I", TON_OLC, kok, olcum])
    ton = {}
    tc = os.path.join(rapor, "ton.csv")
    if kod == 0 and os.path.exists(tc):
        for t in csv.DictReader(open(tc, encoding="utf-8")):
            ton[os.path.normcase(os.path.abspath(os.path.join(kok, t["dosya"])))] = (float(t["tepe_yerel_db"]), float(t["sabit_ton_orani"]))

    def ton_al(p):
        return ton.get(os.path.normcase(os.path.abspath(p)))

    # ---------------- A1
    eksik, kotu = [], []
    for r in tablo:
        v = ton_al(os.path.join(klasor, r["ad"] + ".wav"))
        if v is None:
            eksik.append(r["ad"])
        else:
            r["ton_resmi"] = v
            if v[0] > 11.0 or v[1] > 0.0:
                kotu.append("%s %.1f/%.2f" % (r["ad"], *v))
    K.yaz("A1", kod == 0 and not eksik and not kotu, "ton_olc klip basina (79): %s%s%s" % (
        "cikis %d" % kod, (" EKSIK " + ",".join(eksik)) if eksik else "", (" KOTU " + "; ".join(kotu)) if kotu else ""))
    for k, L in kovalar.items():
        v = [r.get("ton_resmi", (99, 9)) for r in L]
        sv = ton_al(os.path.join(kd, "kova_%s.wav" % k)) or (99, 9)
        K.yaz("A1", max(a for a, _ in v) <= 11.0 and max(b for _, b in v) == 0 and sv[0] <= 11.0 and sv[1] == 0,
              "%-10s klip tepe_yerel en cok %.1f dB (ortanca %.1f), oran en cok %.2f; birlesik kova %.1f dB / %.2f"
              % (k, max(a for a, _ in v), np.median([a for a, _ in v]), max(b for _, b in v), sv[0], sv[1]))

    # ---------------- A15 diziler
    for d in dizi:
        v = ton_al(d) if os.path.exists(d) else None
        K.yaz("A15", v is not None and v[0] <= 11.0 and v[1] == 0.0, "%s %s" % (
            os.path.basename(d), ("ton_olc %.1f dB / %.2f (<=11 / 0.00)" % v) if v else "YOK (once nefes_dizi.py)"))

    # ---------------- A2 ses_incele pay
    uzun = [os.path.join(klasor, r["ad"] + ".wav") for r in tablo if r["n"] >= 0.25 * SR]
    kod, out, err = kosu([sys.executable, "-I", SES_INCELE] + uzun)
    pay = {}
    for s_ in out.splitlines():
        m = re.match(r"^(\S+)\s+([\d.]+) sn .*\(pay ([\d.]+)\)", s_)
        if m:
            pay[m.group(1)[:-4]] = float(m.group(3))
    for r in tablo:
        r["pay"] = pay.get(r["ad"])
    eksik = [os.path.basename(p)[:-4] for p in uzun if os.path.basename(p)[:-4] not in pay]
    pv = [v for v in pay.values()]
    K.yaz("A2", kod == 0 and not eksik and max(pv) <= 0.15, "ses_incele pay (%d klip >= 0.25 sn) en cok %.3f (<=0.15), ortanca %.3f%s"
          % (len(uzun), max(pv) if pv else -1, np.median(pv) if pv else -1, (" EKSIK " + ",".join(eksik)) if eksik else ""))

    # ---------------- A17 seritlerde yatay cizgi (otomatik vekil) + resmi spektro PNG
    en_kal, nerede = 0.0, ""
    for yol in seritler:
        y, *_ = wav_oku(yol)
        nf, hop = 1024, 256
        k_ = (len(y) - nf) // hop + 1
        w = np.hanning(nf)
        S = np.stack([np.abs(np.fft.rfft(y[i * hop:i * hop + nf] * w)) ** 2 for i in range(k_)])
        en = S.sum(axis=1)
        S = S[en > en.max() * 10 ** (-30 / 10)]
        f = np.fft.rfftfreq(nf, 1 / SR)
        bant = np.where((f >= 150) & (f <= 9000))[0]
        ust = []
        for i in bant:
            lo_, hi_ = np.searchsorted(f, f[i] * 2 ** (-1 / 6)), np.searchsorted(f, f[i] * 2 ** (1 / 6))
            ust.append(np.median(S[:, max(lo_, 1):max(hi_, lo_ + 3)], axis=1))
        ref = np.stack(ust, axis=1)
        kal = np.mean(S[:, bant] > 10 * ref, axis=0)
        if kal.max() > en_kal:
            en_kal, nerede = float(kal.max()), "%s @%d Hz" % (os.path.basename(yol), f[bant][int(np.argmax(kal))])
    pngler = []
    for parca_no, grup in enumerate((seritler[:9], seritler[9:])):
        png = os.path.join(rapor, "spektro_kova_%d.png" % (parca_no + 1))
        kod, out, err = kosu([sys.executable, "-I", SPEKTRO, png] + grup)
        pngler.append(png if kod == 0 else "HATA " + err.strip().splitlines()[-1] if err.strip() else "HATA")
    K.yaz("A17", en_kal < 0.2, "kova seritlerinde dar cizgi kaliciligi en cok %.3f (%s; <0.2, gurultude ~0.001); goz kontrolu: %s"
          % (en_kal, nerede, ", ".join(pngler)))

    # ---------------- ozet
    with open(os.path.join(rapor, "olcum_klip.csv"), "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["ad", "kova", "tarif", "uzunluk", "cekirdek", "etkin_db", "tepe_dbfs", "tanh_orani", "ton_resmi", "sabit_oran", "pay",
                    "lo300", "hi10k", "merkez_bas", "merkez_orta", "merkez_son", "a", "b", "tepe_konum", "atak", "birakma"])
        for r in tablo:
            tr = r.get("ton_resmi", (None, None))
            w.writerow([r["ad"], r["kova"], bilgi[r["ad"]]["tarif"], "%.4f" % r["uzunluk"], "%.4f" % (r["son10"] - r["on"]),
                        "%.2f" % r["etkin"], "%.2f" % r["tepe_dbfs"], "%.5f" % r["kirp"], tr[0], tr[1], r["pay"],
                        "%.1f" % r["lo300"], "%.1f" % r["hi10k"]] + ["%.0f" % v for v in r["ucluk"]] +
                       [("%.3f" % r[k]) if k in r else "" for k in ("a", "b", "tepe", "atak", "birak")])
    kalan = sorted(k for k, v in K.sonuc.items() if not v)
    K.satir.append("SONUC: " + ("HEPSI GECTI (%d kapi)" % len(K.sonuc) if not kalan else "KALAN: " + ", ".join(kalan)))
    K.satir.append("SES DINLENMEDI: olcu, spektrogram ve kodla.")
    with open(os.path.join(rapor, "kapilar.txt"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(K.satir) + "\n")
    print(K.satir[-2])
    return 0 if not kalan else 1


if __name__ == "__main__":
    sys.exit(main())
