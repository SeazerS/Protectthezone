# 15.12 kullanici: "sesle ilgili gereken gercekci testleri yap, sonra ben de bakacagim".
# NefesTest N40_gercekci kaydindan (gercekci.csv her kare, olaylar.csv nefes olaylari, ortam.csv dongu kaynaklari) oyundaki sesi
# GERCEK kliplerle, kaydedilen ses / perde / kazanc egrileriyle cevrimdisi kurar (kopyada ses kapali, oyun sessiz kalir) ve olcer:
#   K1 nefes / adim duzey dengesi (durum basina), K2 yagmurda duyulabilirlik, K3 tekrar, K4 bosluk, K5 cakisma, K6 duzey surekliligi,
#   K7 tukenis vurgusu, K8 tini surekliligi, K9 ritim (adima kilit, soluk hizi), K10 gecisler (kosuya baslama, durunca).
# Duzey olcusu ITU BS.1770 K agirlikli (yaklasik), 100 ms pencere. Hepsi ayni mikser grubunda (efekt): goreli duzeyler gecerli.
# Cikti: <rapor>\rapor.txt, karisim.wav (nefes + adim + ortam), nefes_adim.wav (ortamsiz), zaman.png. SES DINLENMEDI.
# kullanim: python -I ses_gercekci.py <NefesTest cikti klasoru> <proje kok> <rapor klasoru>
import os, sys, csv, re, wave
import numpy as np

BURASI = os.path.dirname(os.path.abspath(__file__))
ARAC = os.path.dirname(BURASI)
sys.path.insert(0, os.path.join(ARAC, "Arac_14_12_nefes_gercek"))
import nefes_cozumle as nc   # wav_oku (her bicim -> 44.1 kHz mono)

SR = 44100
rng = np.random.default_rng(15122026)


def oku_csv(yol):
    with open(yol, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def klip_dizini(kok):
    d = {}
    for k, _, ds in os.walk(os.path.join(kok, "Assets")):
        for a in ds:
            if a.lower().endswith(".wav"):
                d.setdefault(os.path.splitext(a)[0], os.path.join(k, a))
    return d


_onbellek = {}


def klip(ad, dizin):
    if ad not in _onbellek:
        _onbellek[ad] = nc.wav_oku(dizin[ad]) if ad in dizin else None
    return _onbellek[ad]


def perdele(y, p):
    if abs(p - 1) < 1e-4:
        return y
    return np.interp(np.arange(0, len(y) - 1, p), np.arange(len(y)), y)


def k_agirlik(x):
    """BS.1770 on suzgeci (yaklasik, sifir fazli): 38 Hz yuksek geciren + 1.5 kHz ustu +4 dB raf"""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.maximum(np.fft.rfftfreq(n, 1 / SR), 1e-3)
    X *= 1 / np.sqrt(1 + (38 / f) ** 4) * 10 ** (4 / 20 / (1 + (1500 / f) ** 2))
    return np.fft.irfft(X, n)


def lpf_zamanla(x, T0, t_kare, kesim_kare, Q=1.0):
    """OyuncuNefesi ton suzgeci (Unity AudioLowPassFilter, 2 kutup, Q 1): kare kare kesim, STFT'de genlik carpimi"""
    n_fft, hop = 2048, 512
    w = np.sqrt(np.hanning(n_fft + 1)[:n_fft])
    xp = np.pad(x, (n_fft, n_fft))
    k = (len(xp) - n_fft) // hop + 1
    f = np.fft.rfftfreq(n_fft, 1 / SR)
    out = np.zeros(len(xp))
    top = np.zeros(len(xp))
    for i in range(k):
        a = i * hop
        s = xp[a:a + n_fft]
        if not s.any():
            top[a:a + n_fft] += w ** 2
            continue
        fc = float(np.interp(T0 + (a + n_fft / 2 - n_fft) / SR, t_kare, kesim_kare))
        r = f / max(fc, 50.0)
        H = 1 / np.sqrt((1 - r ** 2) ** 2 + (r / Q) ** 2)
        out[a:a + n_fft] += np.fft.irfft(np.fft.rfft(s * w) * H, n_fft) * w
        top[a:a + n_fft] += w ** 2
    return (out / np.maximum(top, 1e-6))[n_fft:n_fft + len(x)]


def duzey_dizisi(xk, pen=0.1, adim=0.02):
    w, h = int(pen * SR), int(adim * SR)
    k = max(1, (len(xk) - w) // h)
    c = np.concatenate([[0.0], np.cumsum(xk ** 2)])
    e = (c[np.arange(k) * h + w] - c[np.arange(k) * h]) / w
    return 10 * np.log10(e + 1e-12), adim


def main():
    kay, kok, rapor = sys.argv[1], os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3])
    os.makedirs(rapor, exist_ok=True)
    dizin = klip_dizini(kok)
    G = oku_csv(os.path.join(kay, "gercekci.csv"))
    OR = oku_csv(os.path.join(kay, "ortam.csv"))
    OL = [o for o in oku_csv(os.path.join(kay, "olaylar.csv")) if o["sahne"] == "N40_gercekci"]
    sonuc = open(os.path.join(kay, "sonuc.txt"), encoding="utf-8", errors="replace").read()
    m = re.search(r"N40 adim sesi: ses ([\d.]+), kosuHizi ([\d.]+), klipler ([^,]+),", sonuc)
    adim_ses, kosu_hizi = (float(m.group(1)), float(m.group(2))) if m else (0.5, 7.0)
    adim_klip = m.group(3).split() if m else ["Footstep01", "Footstep02", "Footstep03", "Footstep04"]

    kare = np.array([int(r["kare"]) for r in G])
    zt = np.array([float(r["zaman"]) for r in G])
    T0, T1 = zt[0], zt[-1] + 1.5
    N = int((T1 - T0) * SR)
    sat = lambda t: int(round((t - T0) * SR))
    durum = [r["durum"] for r in G]
    ix = {k: i for i, k in enumerate(kare)}
    log = ["15.12 GERCEKCI SES TESTI (ses_gercekci.py). SES DINLENMEDI. Oturum %.1f sn, %d kare, %d nefes olayi" % (zt[-1] - zt[0], len(G), len(OL))]

    # ---------------------------------------------------------------- nefes: olay -> kaynak, kaynagin kare kare ses egrisi
    B = np.zeros(N)
    BE = np.zeros(N)   # efor kaynagi (3): ton suzgeci yok
    kaynak_bas = {i: [] for i in range(4)}
    olay_kay = []
    for o in OL:
        k = int(o["kare"])
        aday = []
        for dk in (1, 2, 0):
            j = ix.get(k + dk)
            if j is None:
                continue
            aday = [i for i in range(4) if G[j]["k%d" % i] == o["klip"]]
            if aday:
                break
        if not aday:
            olay_kay.append(None)
            continue
        if len(aday) > 1:
            jo = ix.get(k - 1)
            yeni = [i for i in aday if jo is None or G[jo]["k%d" % i] != o["klip"]]
            aday = yeni or aday
        i = aday[0]
        kaynak_bas[i].append((float(o["oyunZamani"]), k, o))
        olay_kay.append(i)
    eslesmeyen = sum(1 for x in olay_kay if x is None)
    tek = {}   # olay -> (bas ornegi, son ornegi, kaynak)
    for i, bl in kaynak_bas.items():
        vi = np.array([float(r["v%d" % i]) for r in G])
        for n_, (ts, k, o) in enumerate(bl):
            y = klip(o["klip"], dizin)
            if y is None:
                continue
            y = perdele(y, float(o["perde"]))
            t_son = bl[n_ + 1][0] if n_ + 1 < len(bl) else T1
            a = sat(ts)
            b = min(N, a + len(y), sat(t_son))
            if b <= a:
                continue
            tt = T0 + np.arange(a, b) / SR
            j1 = ix.get(k + 1, ix.get(k, 0))
            g = np.interp(tt, zt[j1:], vi[j1:])
            (BE if i == 3 else B)[a:b] += y[: b - a] * g
            # duyulur son: kazanc 0'a indiyse (susturma / sonme) orada biter
            sifir = np.where(g <= 1e-4)[0]
            b2 = a + (sifir[0] if len(sifir) else b - a)
            # sonus suresi: kazancin sondan geriye %90'ina cikan yerden sifira (kesilen nefeste kopma mi, sonme mi)
            son_s = float("nan")
            if len(sifir):
                gr = g[max(0, sifir[0] - int(0.4 * SR)):sifir[0]]
                if len(gr):
                    ust = np.where(gr >= 0.9 * gr.max())[0]
                    son_s = (len(gr) - ust[-1]) / SR if len(ust) else float("nan")
            tek[id(o)] = (a, b2, i, son_s)

    # 15.12 ton suzgeci (kayitta kesim sutunu varsa) nefes kaynaklarina; efor acik
    kesim = np.array([float(r.get("kesim") or 22000) for r in G])
    if "kesim" in G[0]:
        B = lpf_zamanla(B, T0, zt, kesim)
    B = B + BE

    # ---------------------------------------------------------------- adimlar: sayac artan kareler
    F = np.zeros(N)
    adimlar = []
    son = -1
    adim = np.array([int(r["adim"]) for r in G])
    for j in range(1, len(G)):
        if adim[j] > adim[j - 1]:
            hiz = float(G[j]["hiz"])
            c = int(rng.integers(len(adim_klip)))
            if c == son and len(adim_klip) > 1:
                c = (c + 1) % len(adim_klip)
            son = c
            y = klip(adim_klip[c], dizin)
            if y is None:
                continue
            y = perdele(y, rng.uniform(0.92, 1.08))
            v = adim_ses * (1.0 if hiz > kosu_hizi else 0.8) * rng.uniform(0.85, 1.0)
            a = sat(zt[j])
            b = min(N, a + len(y))
            F[a:b] += y[: b - a] * v
            adimlar.append((zt[j], durum[j], hiz, a))

    # ---------------------------------------------------------------- ortam donguleri (2B: ses; 3B: log / dogrusal yuvarlanma, dinleyici mesafesi)
    A = np.zeros(N)
    cx = np.array([[float(r["cx"]), float(r["cy"]), float(r["cz"])] for r in G])
    # iz: ayni ad + klip bir anda tek kaynaksa (helikopter gibi hareket eden) tek iz, konum zamanla degisir; coksa (lambalar) konuma gore ayri iz
    ad_klip = {}
    for r in OR:
        ad_klip.setdefault((r["ad"], r["klip"]), []).append(r)
    gruplar = {}
    for (ad, kl), rs in ad_klip.items():
        tekil = max(sum(1 for q in rs if q["kare"] == k) for k in set(q["kare"] for q in rs)) == 1
        for r in rs:
            gruplar.setdefault((ad, kl) if tekil else (ad, kl, r["x"], r["y"], r["z"]), []).append(r)
    ortam_ozet = {}
    tt = T0 + np.arange(N) / SR
    for anahtar, rs in sorted(gruplar.items()):
        ad, kl = anahtar[0], anahtar[1]
        y = klip(kl, dizin)
        r0 = rs[0]
        uzay, mn, mx, egri, grup = float(r0["uzay"]), float(r0["min"]), float(r0["max"]), r0["egri"], r0["grup"]
        if y is None or r0["sessiz"] == "1" or grup.lower().startswith("muz"):
            ortam_ozet.setdefault((ad, kl, "atlandi"), []).append(0.0)
            continue
        y = perdele(y, float(r0["perde"]))
        ses_t = np.array([float(q["zaman"]) for q in rs])
        ses_v = np.array([float(q["ses"]) for q in rs])
        # kaydin oldugu sure disinda kaynak yok (helikopter 5 sn gecti); 30 karelik anlik goruntu araligi kadar pay
        g = np.interp(tt, ses_t, ses_v) * ((tt >= ses_t[0] - 0.5) & (tt <= ses_t[-1] + 0.5))
        if uzay > 0.01:
            pz = np.array([[float(q["x"]), float(q["y"]), float(q["z"])] for q in rs])
            pk_ = np.stack([np.interp(zt, ses_t, pz[:, c]) for c in range(3)], axis=1)
            d = np.linalg.norm(cx - pk_, axis=1)
            d_t = np.interp(tt, zt, d)
            if egri.lower().startswith("lin"):
                att = np.clip(1 - (d_t - mn) / max(mx - mn, 1e-3), 0, 1)
            else:
                att = mn / np.clip(d_t, mn, mx)
            g = g * ((1 - uzay) + uzay * att)
        bas = int(rng.integers(len(y)))
        dongu = np.resize(np.roll(y, -bas), N)
        A += dongu * g
        ortam_ozet.setdefault((ad, kl, "uzay %.0f" % uzay), []).append(float(np.mean(g)))
    ortam_log = ["  %-18s %-24s %-8s iz %3d, ort kazanc toplam %.3f" % (a, k, u, len(v), sum(v)) for (a, k, u), v in sorted(ortam_ozet.items(), key=lambda kv: -sum(kv[1]))]

    # ---------------------------------------------------------------- yazim: karisim (tek kazanc, tepe -1 dBFS), ortamsiz
    def yaz(yol, x, kaz):
        q = np.clip(np.round(x * kaz * 32767), -32768, 32767).astype("<i2")
        with wave.open(yol, "wb") as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(q.tobytes())
    M = B + F + A
    tepe = float(np.abs(M).max())
    kaz = 10 ** (-1 / 20) / max(tepe, 1e-9)
    yaz(os.path.join(rapor, "karisim.wav"), M, kaz)
    yaz(os.path.join(rapor, "nefes_adim.wav"), B + F, kaz)
    log.append("karisim tepe %.1f dBFS (oyun kazanciyla); dosyalara %.1f dB eklendi (ayni kazanc iki dosyada)" % (20 * np.log10(tepe + 1e-12), 20 * np.log10(kaz)))
    log.append("ortam donguleri:")
    log += ortam_log
    log.append("adim %d, nefes olayi %d (kaynaga eslesmeyen %d)" % (len(adimlar), len(OL), eslesmeyen))

    # ---------------------------------------------------------------- olcum
    LB, st = duzey_dizisi(k_agirlik(B))
    LF, _ = duzey_dizisi(k_agirlik(F))
    LA, _ = duzey_dizisi(k_agirlik(A))
    pk = lambda L, a, b: float(L[max(0, a // int(st * SR)):max(a // int(st * SR) + 1, min(len(L), b // int(st * SR)))].max())
    ort_ = lambda L, a, b: 10 * np.log10(np.mean(10 ** (L[max(0, a // int(st * SR)):max(a // int(st * SR) + 1, min(len(L), b // int(st * SR)))] / 10)))

    ev = []
    for o in OL:
        if id(o) not in tek:
            continue
        a, b2, i, son_s = tek[id(o)]
        ced = float(o["cekirdek"])
        bc = min(b2, a + max(int(ced * SR), int(0.1 * SR)))
        # kesik: cekirdegin yarisindan once susturulmus (kosuya kalkis, tukenis, inceleme kesmesi); duzey / tini olcusune girmez
        kesik = (b2 - a) < 0.5 * max(ced, 0.15) * SR
        ev.append(dict(o=o, a=a, b=b2, bc=bc, t=float(o["oyunZamani"]), kova=o["kova"], klip=o["klip"], durum=o["durum"], tur=o["tur"],
                       ver=o["verme"] == "1", tepe=pk(LB, a, bc), amb=ort_(LA, a, bc), oran=int(o["oran"]), adimda=o["adimda"] == "1", kesik=kesik,
                       son_s=son_s, cekirdekte_kesildi=b2 < a + ced * SR - int(0.05 * SR)))
    log.append("kesik (cekirdegin yarisindan once susturulan) nefes %d: %s" % (sum(e["kesik"] for e in ev), " ".join("%.1f/%s" % (e["t"] - T0, e["kova"]) for e in ev if e["kesik"])))
    tam = [e for e in ev if not e["kesik"]]
    durumlar = ["Sakin", "Yuruyus", "Kosu", "Tukenme", "Toparlanma"]
    adim_tepe = {d: [pk(LF, a, a + int(0.15 * SR)) for (t, dd, h, a) in adimlar if dd == d] for d in durumlar}
    tum_adim = [pk(LF, a, a + int(0.15 * SR)) for (t, dd, h, a) in adimlar]
    yur_adim = np.median(adim_tepe["Yuruyus"]) if adim_tepe["Yuruyus"] else np.median(tum_adim)
    sonuc_k = []

    def kapi(ad, ok, metin):
        sonuc_k.append((ad, ok))
        log.append("%s %s %s" % ("TAMAM" if ok else "HATA ", ad, metin))

    log.append("---- K1 nefes / adim duzey dengesi (K agirlikli 100 ms tepe; adim yoksa yuruyus adimi referans)")
    # 15.12 kullanici "nefesin yogunlugunu dusur": hedefler 3 dB asagi (ilk: yuruyus -12..-3, kosu -6..3, tukenme -3..9, toparlanma -8..6)
    hedef = {"Yuruyus": (-15, -5), "Kosu": (-9, 0), "Tukenme": (-6, 6), "Toparlanma": (-11, 3)}
    for d in durumlar:
        ve = [e["tepe"] for e in tam if e["durum"] == d and e["ver"]]
        al = [e["tepe"] for e in tam if e["durum"] == d and not e["ver"] and e["tur"] == "Al"]
        ref = np.median(adim_tepe[d]) if len(adim_tepe[d]) >= 4 else yur_adim
        if not ve:
            continue
        dv, da = np.median(ve) - ref, (np.median(al) - ref if al else float("nan"))
        if d in hedef:
            lo, hi = hedef[d]
            kapi("K1_" + d, lo <= dv <= hi, "veris %.1f dB, alis %.1f dB (adima gore; hedef veris %d..%d); veris %d, alis %d, adim %d" % (dv, da, lo, hi, len(ve), len(al), len(adim_tepe[d])))
        else:
            log.append("BILGI K1_%s veris %.1f dB, alis %.1f dB (yuruyus adimina gore); veris %d" % (d, dv, da, len(ve)))

    log.append("---- K2 ortamda (yagmur...) duyulabilirlik: nefes tepe - ortam ortalama (ayni pencere)")
    # yuruyus verisi yagmurda yine duyulmali (-6 alti maskelenir); kosu / tukenme kisildi (15.12): ortamin en cok 3 dB alti
    for d, esik in (("Yuruyus", -6.0), ("Kosu", -3.0), ("Tukenme", -3.0)):
        x = [e["tepe"] - e["amb"] for e in tam if e["durum"] == d and e["ver"]]
        if x:
            kapi("K2_" + d, np.median(x) >= esik, "veris / ortam ortanca %.1f dB, en kotu %.1f (kapi ortanca >= %.0f; -6 alti maskelenir)" % (np.median(x), min(x), esik))

    log.append("---- K3 tekrar")
    for kv in ("l1_ver", "l1_al", "l2_ver", "l2_al", "l3_ver", "l3_al"):
        se = [e for e in ev if e["kova"] == kv]
        s = [e["klip"] for e in se]
        if len(s) < 3:
            continue
        # ard arda: ayni klip 8 sn icinde yeniden (26 sn sonra baska bir kosuda yeniden calmasi tekrar sayilmaz)
        ard = sum(1 for p, q in zip(se, se[1:]) if p["klip"] == q["klip"] and q["t"] - p["t"] < 8.0)
        az = min((len(set(s[i:i + 6])) for i in range(max(1, len(s) - 5))), default=0)
        kapi("K3_" + kv, ard == 0 and az >= min(3, len(set(s))), "%d olay, ard arda ayni %d, 6'lik pencerede en az farkli %d, farkli toplam %d" % (len(s), ard, az, len(set(s))))

    log.append("---- K4 bosluk (bir nefesin duyulur sonundan sonrakinin basina)")
    sinir = {"Kosu": 0.6, "Tukenme": 0.6, "Toparlanma": 1.2, "Yuruyus": 1.6, "Sakin": 3.0}
    evs = sorted(ev, key=lambda e: e["a"])
    for d, s_ in sinir.items():
        gap = [(evs[i + 1]["a"] - max(e["b"] for e in evs[:i + 1])) / SR for i in range(len(evs) - 1) if evs[i + 1]["durum"] == d and evs[i]["durum"] == d]
        if gap:
            uzun = [g for g in gap if g > s_]
            kapi("K4_" + d, len(uzun) == 0, "en uzun %.2f sn, %.2f sn ustu %d (kapi 0); ortanca %.2f" % (max(gap), s_, len(uzun), np.median(gap)))

    log.append("---- K5 cakisma (iki nefes ayni anda, ikisi de 10 dB icinde duyulur)")
    cak = 0.0
    for i in range(len(evs) - 1):
        e, f = evs[i], evs[i + 1]
        if f["a"] < e["b"]:
            a, b = f["a"], min(e["b"], f["b"])
            if b - a > int(0.08 * SR):
                le, lf = pk(LB, a, b), f["tepe"]
                # onceki klibin o andaki kendi duzeyi (cekirdek sonrasi kuyruk mu?)
                kuy = e["bc"] < a
                if not kuy:
                    cak += (b - a) / SR
    kapi("K5", cak <= 1.0, "cekirdekler ustuste %.2f sn toplam (kapi <= 1.0; kuyruklar sayilmaz)" % cak)

    log.append("---- K6 duzey surekliligi (ayni durumda ardisik verisler)")
    for d in ("Yuruyus", "Kosu", "Tukenme", "Toparlanma"):
        v = [e["tepe"] for e in evs if e["durum"] == d and e["ver"] and not e["kesik"] and e["kova"] not in ("rahatlama",)]
        if len(v) >= 3:
            sicra = [abs(p - q) for p, q in zip(v, v[1:])]
            kapi("K6_" + d, sum(1 for s in sicra if s > 6) <= max(1, len(sicra) // 10), "ardisik fark en cok %.1f dB, 6 dB ustu %d / %d" % (max(sicra), sum(1 for s in sicra if s > 6), len(sicra)))

    log.append("---- K7 tukenis vurgusu (onceki 4 nefesin ortancasina gore)")
    for i, e in enumerate(evs):
        if e["kova"] == "tukenis":
            onc = [q["tepe"] for q in evs[max(0, i - 4):i]]
            if onc:
                dv = e["tepe"] - np.median(onc)
                kapi("K7", -1 <= dv <= 9, "tukenis %.1f dB (kapi -1..+9: belirgin ama patlamaz)" % dv)

    log.append("---- K8 tini surekliligi (cekirdek spektral agirlik merkezi)")
    def merkez(a, b):
        x = B[a:b]
        if len(x) < 1024:
            return float("nan")
        X = np.abs(np.fft.rfft(x * np.hanning(len(x))))
        f = np.fft.rfftfreq(len(x), 1 / SR)
        return float((X * f).sum() / (X.sum() + 1e-12))
    for e in evs:
        e["mer"] = merkez(e["a"], e["bc"])
    for d in ("Yuruyus", "Kosu", "Tukenme", "Toparlanma"):
        c = [e["mer"] for e in evs if e["durum"] == d and e["ver"] and not e["kesik"] and not np.isnan(e["mer"])]
        if len(c) >= 3:
            oran = [max(p, q) / min(p, q) for p, q in zip(c, c[1:])]
            kapi("K8_" + d, max(oran) <= 1.6, "merkez %d-%d Hz (ortanca %d), ardisik oran en cok %.2f (kapi <= 1.6)" % (min(c), max(c), np.median(c), max(oran)))

    log.append("---- K9 ritim: adima kilit ve soluk hizi")
    kil = [e for e in evs if e["oran"] > 0 and e["tur"] in ("Al", "Ver")]
    if kil:
        ad_t = np.array([a for (_, _, _, a) in adimlar])
        yakin = sum(1 for e in kil if len(ad_t) and np.min(np.abs(ad_t - e["a"])) <= int(0.07 * SR))
        kapi("K9_kilit", yakin / len(kil) >= 0.9, "adima kilitli nefeslerin %d/%d'i bir adimin 70 ms icinde basliyor (kapi >= %%90)" % (yakin, len(kil)))
    aralik = {"Sakin": (10, 22), "Yuruyus": (14, 32), "Kosu": (30, 62), "Tukenme": (40, 66)}
    al = [e for e in evs if e["tur"] == "Al" or e["kova"] in ("tukenis", "yakala")]
    for d, (lo, hi) in aralik.items():
        per = [(al[i + 1]["a"] - al[i]["a"]) / SR for i in range(len(al) - 1) if al[i]["durum"] == d and al[i + 1]["durum"] == d]
        if per:
            bpm = 60 / np.median(per)
            kapi("K9_hiz_" + d, lo <= bpm <= hi, "%.1f soluk/dk (%d dongu; kapi %d-%d)" % (bpm, len(per), lo, hi))

    log.append("---- K10 gecisler")
    ko = np.array([int(r["kosuyor"]) for r in G])
    for j in range(1, len(G)):
        if ko[j] and not ko[j - 1]:
            ilk = next((e for e in evs if e["t"] >= zt[j] - 1e-3 and e["kova"] in ("l2_al", "l3_al")), None)
            if ilk is not None:
                # alis kesilmez: kosu uzun sakin alisin basinda baslarsa alis + kisa veris + kalkis alisi (en cok ~1.8 sn)
                kapi("K10_kalkis", ilk["t"] - zt[j] <= 2.0, "kosuya basladiktan %.2f sn sonra ilk kosu alisi (kapi <= 2.0; alis kesilmez kurali)" % (ilk["t"] - zt[j]))
    hz = np.array([float(r["hiz"]) for r in G])
    dbs = np.array([int(r.get("durbun") or 0) for r in G])
    for j in range(1, len(G)):
        # durduktan sonraki 4 sn'de durbun acildiysa tutus sessizligi beklenir, olcu disi
        if hz[j] < 0.3 and hz[j - 1] >= 0.3 and not dbs[j:j + 120].any():
            sonra = [e for e in evs if zt[j] <= e["t"] < zt[j] + 4]
            kapi("K10_durus_%.0f" % (zt[j] - T0), len(sonra) >= 2, "durduktan sonraki 4 sn'de %d nefes (kapi >= 2: nefes birden kesilmesin)" % len(sonra))

    # ---------------------------------------------------------------- 15.12 ince ayar anlari
    if "durbun" in G[0]:
        log.append("---- K11 durbun: acilista sessiz ic cekis, tutusta sessizlik, birakista veris")
        db_ = np.array([int(r["durbun"]) for r in G])
        tutf = np.array([int(r["tut"]) for r in G])
        acilis = [j for j in range(1, len(G)) if db_[j] and not db_[j - 1]]
        for n_, j in enumerate(acilis):
            k_ = next((m for m in range(j, len(G)) if not db_[m]), len(G) - 1)
            ic = [e for e in evs if zt[j] - 1e-3 <= e["t"] <= zt[k_] + 1.0]
            ilk = ic[0] if ic else None
            # acilista bir alis suruyorsa yeni 'tut' calinmaz, o alis tutulur (DurbunVurusu AlinanNefes)
            suren = next((e for e in evs if e["tur"] == "Al" and e["t"] < zt[j] and e["bc"] / SR + T0 > zt[j]), None)
            if suren is not None:
                ilk = dict(suren, t=zt[j])
            tut_ok = ilk is not None and (ilk["kova"] == "tut" or suren is not None) and ilk["t"] - zt[j] <= 0.15
            tk = [m for m in range(j, k_ + 1) if tutf[m]]
            tut_s = (len(tk) / 30.0) if tk else 0.0
            arada = [e for e in ic if tk and zt[tk[0]] + 0.05 < e["t"] < zt[tk[-1]] - 0.05]
            sessiz = pk(LB, sat(zt[tk[0]]) + int(0.1 * SR), sat(zt[tk[-1]])) if len(tk) > 6 else float("nan")
            bk = next((e for e in ic if e["kova"] == "birak"), None)
            kapi("K11_durbun%d" % (n_ + 1), tut_ok and not arada and bk is not None and (np.isnan(sessiz) or sessiz <= ilk["tepe"] - 15),
                 "ilk nefes %s %.2f sn sonra (kapi 'tut' <= 0.15), tutus %.1f sn, tutusta nefes %d (kapi 0), tutusta nefes izi %.1f dB (tut tepesi %.1f; kapi 15 dB alti), birakis %s"
                 % (ilk["kova"] if ilk else "-", (ilk["t"] - zt[j]) if ilk else float("nan"), tut_s, len(arada), sessiz, ilk["tepe"] if ilk else float("nan"),
                    ("%.2f sn (kapanisa gore %+.2f)" % (bk["t"] - zt[j], bk["t"] - zt[k_])) if bk else "YOK"))
    yerde = np.array([int(r["yerde"]) for r in G])
    kalkis = [j for j in range(1, len(G)) if yerde[j - 1] and not yerde[j] and float(G[j]["hiz"]) > 0.5]
    if kalkis:
        log.append("---- K12 ziplama: kalkista efor solugu")
        eforlu = sum(1 for j in kalkis if any(e["kova"].startswith("efor") and abs(e["t"] - zt[j]) <= 0.15 for e in evs))
        kapi("K12", eforlu >= max(1, round(0.66 * len(kalkis))), "kalkis %d, 0.15 sn icinde efor %d" % (len(kalkis), eforlu))
    if "kesim" in G[0]:
        log.append("---- K13 ton: burundan (yuruyus) boguk, agizdan (kosu) acik")
        dz = np.array(durum)
        ky, kk = np.median(kesim[dz == "Yuruyus"]), np.median(kesim[dz == "Kosu"])
        my = [e["mer"] for e in evs if e["durum"] == "Yuruyus" and e["ver"] and not e["kesik"] and e["kova"].startswith("l1")]
        mk = [e["mer"] for e in evs if e["durum"] == "Kosu" and e["ver"] and not e["kesik"]]
        oran = np.median(my) / np.median(mk) if my and mk else float("nan")
        kapi("K13", kk >= 1.5 * ky and oran <= 0.92, "suzgec yuruyus %d Hz, kosu %d Hz (kapi kosu >= 1.5 kat); veris merkezi yuruyus / kosu %.2f (kapi <= 0.92)" % (ky, kk, oran))

    log.append("---- K14 kopma: cekirdeginde kesilen nefesin sonusu (kopma < 0.1 sn)")
    kes_ = [e for e in evs if e["cekirdekte_kesildi"] and not np.isnan(e["son_s"])]
    kopma = [e for e in kes_ if e["son_s"] < 0.1]
    kapi("K14", len(kopma) == 0, "cekirdekte kesilen %d, kopan (< 0.1 sn) %d: %s; sonusler %s" % (
        len(kes_), len(kopma), " ".join("%.1f/%s" % (e["t"] - T0, e["kova"]) for e in kopma) or "-", " ".join("%.2f" % e["son_s"] for e in kes_) or "-"))
    log.append("---- K15 pompa: yururken / kosarken nefes kazancindaki adim cukuru")
    kz = np.array([float(r["kazanc"]) for r in G])
    for d in ("Yuruyus", "Kosu"):
        m_ = (np.array(durum) == d) & (dbs == 0)
        if m_.any():
            cukur = 20 * np.log10(max(kz[m_].min(), 1e-6))
            kapi("K15_" + d, cukur >= -0.8, "kazanc en alt %.2f dB (kapi >= -0.8; adim kismasi uzun veriste pompalamasin)" % cukur)

    hata = sum(1 for _, ok in sonuc_k if not ok)
    log.append("SONUC %d kapi, %d hata" % (len(sonuc_k), hata))

    # ---------------------------------------------------------------- olay tablosu + zaman cizgisi
    tab = ["t,durum,tur,kova,klip,tepe_dB,ortam_dB,merkez_Hz,adima_kilit"]
    for e in evs:
        tab.append("%.2f,%s,%s,%s,%s,%.1f,%.1f,%.0f,%d" % (e["t"] - T0, e["durum"], e["tur"], e["kova"], e["klip"], e["tepe"], e["amb"], e["mer"], e["oran"] > 0))
    open(os.path.join(rapor, "olaylar_olcum.csv"), "w", encoding="utf-8", newline="\n").write("\n".join(tab) + "\n")
    try:
        import matplotlib
        matplotlib.use("Agg")
        import matplotlib.pyplot as plt
        fig, ax = plt.subplots(1, 1, figsize=(18, 4.5))
        t = np.arange(len(LB)) * st
        ax.plot(t, LA, lw=0.6, color="gray", label="ortam")
        ax.plot(t, LF, lw=0.6, color="tab:blue", label="adim")
        ax.plot(t, LB, lw=0.8, color="tab:red", label="nefes")
        renk = {"Sakin": "#dddddd", "Yuruyus": "#cfe8cf", "Kosu": "#f5d7a8", "Tukenme": "#f2b3b3", "Toparlanma": "#d9c9ef"}
        dz = durum[0]; t0 = zt[0]
        for j in range(1, len(G) + 1):
            if j == len(G) or durum[j] != dz:
                ax.axvspan(t0 - T0, (zt[j] if j < len(G) else zt[-1]) - T0, color=renk.get(dz, "white"), alpha=0.5, lw=0)
                ax.text(t0 - T0, -12, dz, fontsize=7)
                if j < len(G):
                    dz, t0 = durum[j], zt[j]
        ax.set_ylim(-75, -10); ax.legend(loc="lower right"); ax.set_xlabel("sn")
        fig.tight_layout(); fig.savefig(os.path.join(rapor, "zaman.png"), dpi=70); plt.close(fig)
    except Exception as x:
        log.append("cizim yok: %s" % x)
    open(os.path.join(rapor, "rapor.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(log) + "\n")
    print("\n".join(log))
    sys.exit(1 if hata else 0)


if __name__ == "__main__":
    main()
