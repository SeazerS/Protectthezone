# 14.12 kullanici: "nefes sesi karda yurume gibi, nefesle alakasi yok; gerekirse internetten uygun ses bul". Uretilmis (gurultu) 79 klip yerine
# GERCEK kayitlar (CC0, OpenGameArt: Owlish Media "Sound Effects Pack" Human\breath-male / scared-breathing / gasp1 / freakedbreath,
# "breathing tired"). breath-male: ilk ~7.5 sn agir (nefes nefese), sonra giderek sakin; guclu soluklar veris, aralarindaki zayif soluklar alis.
# Agir bolgeler zarf vadilerinden tek soluklara bolunur. Uzunluk perdesiz granuler uzatmayla (nefes hava gurultusu, perde degismez) kovaya oturur.
# Duzey eski tablodaki etkin_db (cogu -20). Isaretler (on, tepe, son10, ver, ikinci) klibin zarfindan. Ayni adlar uzerine yazilir
# (meta / GUID degismez), eskiler rapor\eski'ye. SES DINLENMEDI.
# kullanim: python -I nefes_gercek.py <kaynak klasor (E:\ptz_indir_nefes)> <proje kok> <rapor klasor>
import os, sys, shutil
import numpy as np

BURASI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, BURASI)
sys.path.insert(0, os.path.join(os.path.dirname(BURASI), "Arac_12_12_nefes"))
import nefes_cozumle as nc   # wav_oku, zarf
import nefes_uret as nu      # bitir (25 Hz alcak kesim, etkin hedef, yumusak kirpma, yumusatma), wav_baytlari, etkin_db

SR = 44100


def env_db(x, pen=0.02, adim=0.005):
    return nc.zarf(x, pen, adim)


def kes(x, t0, t1):
    a, b = max(0, int(t0 * SR)), min(len(x), int(t1 * SR))
    return x[a:b].copy()


def olay_bul(x, esik_ust=8.0, bos=0.06, on_pay=0.04, son_pay=0.18, en_kisa=0.12):
    """yerel tabana gore olaylar; kuyruk tabana +3 dB inene kadar (en cok son_pay)"""
    db, ad = env_db(x)
    taban = float(np.percentile(db, 12))
    ust = db > taban + esik_ust
    seg, i = [], 0
    while i < len(ust):
        if ust[i]:
            j = i
            while j < len(ust) and ust[j]:
                j += 1
            seg.append([i, j])
            i = j
        else:
            i += 1
    bir = []
    for a, b in seg:
        if bir and (a - bir[-1][1]) * ad < bos:
            bir[-1][1] = b
        else:
            bir.append([a, b])
    out = []
    for a, b in bir:
        k = b
        while k < len(db) and db[k] > taban + 3 and (k - b) * ad < son_pay:
            k += 1
        t0, t1 = max(0.0, a * ad - on_pay), k * ad + 0.02
        if t1 - t0 < en_kisa:
            continue
        out.append(dict(t0=t0, t1=t1, tepe=float(db[a:b].max()), sure=t1 - t0))
    return out, taban


def vadi_bol(x, t0, t1, en_az=0.15, en_cok=1.0, derin=4.0):
    """sik nefeste uzun bolgeyi zarf vadilerinden tek soluklara boler"""
    y = kes(x, t0, t1)
    db, ad = env_db(y, 0.03, 0.005)
    k = 9
    yum = np.convolve(db, np.ones(k) / k, mode="same")
    vadi = [i for i in range(k, len(yum) - k) if yum[i] == yum[i - k:i + k + 1].min()]
    kes_n = [0] + vadi + [len(yum) - 1]
    out = []
    for a, b in zip(kes_n[:-1], kes_n[1:]):
        s = (b - a) * ad
        if s < en_az or s > en_cok:
            continue
        tepe = yum[a:b].max()
        if tepe - max(yum[a], yum[b]) < derin:
            continue
        out.append(dict(t0=t0 + a * ad, t1=t0 + b * ad, tepe=float(tepe), sure=s))
    return out


N_FFT, H_FFT = 1024, 256
PEN = np.sqrt(np.hanning(N_FFT + 1)[:N_FFT])   # analiz + sentez: Hann toplami sabit


def stft(x):
    x = np.pad(x, (N_FFT, N_FFT))
    k = (len(x) - N_FFT) // H_FFT + 1
    return np.array([np.fft.rfft(x[i * H_FFT:i * H_FFT + N_FFT] * PEN) for i in range(k)])


def istft(S, n, bas=N_FFT):
    out = np.zeros((len(S) - 1) * H_FFT + N_FFT)
    top = np.zeros_like(out)
    for i, s in enumerate(S):
        out[i * H_FFT:i * H_FFT + N_FFT] += np.fft.irfft(s, N_FFT) * PEN
        top[i * H_FFT:i * H_FFT + N_FFT] += PEN ** 2
    out = out / np.maximum(top, 1e-6)
    out = np.pad(out, (0, max(0, bas + n - len(out))))
    return out[bas:bas + n]


def cizgi_kirp(x, db):
    """yalniz dar tonal tepeler: komsu ortancanin db ustu kirpilir (ton kapisindan gecmeyen klip icin)"""
    S = stft(x)
    M = np.abs(S)
    yast = np.lib.stride_tricks.sliding_window_view(np.pad(M, ((0, 0), (8, 8)), mode="edge"), 17, axis=1)
    M2 = np.minimum(M, np.median(yast, axis=2) * 10 ** (db / 20))
    return istft(M2 * np.exp(1j * np.angle(S)), len(x))


def temizle(x, alfa=1.6, taban=0.08):
    """arka gurultu: en sessiz %10 pencerenin ortalama genligi cikarilir (spektral cikarma), faz korunur"""
    S = stft(x)
    M = np.abs(S)
    e = M.sum(axis=1)
    prof = M[e <= np.percentile(e, 10)].mean(axis=0)
    M2 = np.maximum(M - alfa * prof, taban * M)
    # dar tonal cizgiler (kaydin arka planinda ugultu / cinlama): komsu 17 kutunun ortancasindan 6 dB ustu kirpilir, genis nefes bantlari kalir
    # (8 dB'de l1_ver_6'da karelerin %6'sinda sabit cizgi kaliyordu)
    yast = np.lib.stride_tricks.sliding_window_view(np.pad(M2, ((0, 0), (8, 8)), mode="edge"), 17, axis=1)
    M2 = np.minimum(M2, np.median(yast, axis=2) * 10 ** (6 / 20))
    return istft(M2 * np.exp(1j * np.angle(S)), len(x))


def uzat(y, oran, tohum=1):
    """perdesiz uzatma: STFT genlikleri zamanda aradegerlenir, her pencereye rastgele faz (nefes = hava gurultusu; tane tekrari
    tarak / cinlama yapiyordu). Oran 1'e yakinsa dokunulmaz"""
    if abs(oran - 1) < 0.03 or len(y) < N_FFT:
        return y
    r = np.random.default_rng(tohum)
    M = np.abs(stft(y))
    k = len(M)
    t = np.arange(0, k - 1, 1 / oran)
    a = np.floor(t).astype(int)
    f = (t - a)[:, None]
    M2 = M[a] * (1 - f) + M[np.minimum(a + 1, k - 1)] * f
    S2 = M2 * np.exp(1j * r.uniform(0, 2 * np.pi, M2.shape))
    # dolgu (N_FFT) da uzadi: icerik N_FFT * oran'da baslar
    return istft(S2, int(len(y) * oran), bas=int(round(N_FFT * oran)))


def hizla(y, oran):
    """oran > 1: biraz hizli / ince (kucuk perde farki, cesitleme)"""
    if abs(oran - 1) < 1e-4:
        return y
    n = int(len(y) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(y)), y)


def boya(y, hedef_uz, tohum, perde=1.0):
    """olayi hedef uzunluga getirir: uzunsa yumusak kisaltma (kuyruktan), kisaysa granuler uzatma (en cok x2.4)"""
    y = hizla(y, perde)
    L = len(y) / SR
    if L > hedef_uz * 1.05:
        oran = max(0.8, hedef_uz / L)
        y = uzat(y, oran, tohum) if oran < 0.97 else y
        y = y[: int(hedef_uz * SR)]
    elif L < hedef_uz * 0.95:
        # en cok 1.8 kat: daha uzunu dogal nefes gibi durmaz (kisa kalan klip oyunda bosluk birakir, sorun degil)
        y = uzat(y, min(1.8, hedef_uz / L), tohum)
    return y


def isaretle(q):
    x = q.astype(float) / 32768
    db, ad = env_db(x, 0.02, 0.005)
    p = int(np.argmax(db))
    tepe = db[p]
    ust20 = np.where(db >= tepe - 20)[0]
    ust10 = np.where(db >= tepe - 10)[0]
    on = max(0.003, ust20[0] * ad)
    son10 = max(ust10[-1] * ad + 0.02, p * ad + 0.03)
    L = len(q) / SR
    return dict(on=on, tepe=max(on + 0.005, p * ad + 0.01), son10=min(son10, L - 0.005), L=L)


def main():
    kaynak, kok, rapor = sys.argv[1], os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3])
    os.makedirs(rapor, exist_ok=True)
    hedef = os.path.join(kok, "Assets", "Resources", "Nefes")
    eski = os.path.join(rapor, "eski")
    os.makedirs(eski, exist_ok=True)
    # tablo: ilk calistirmada eski uretilmis tablo yedeklenir, sonraki calistirmalar ondan okur (kova / sayi / etkin_db ayni kalir)
    if not os.path.exists(os.path.join(eski, "nefes_tablo.txt")):
        shutil.copy2(os.path.join(hedef, "nefes_tablo.txt"), os.path.join(eski, "nefes_tablo.txt"))
    eski_tablo = [l.split("\t") for l in open(os.path.join(eski, "nefes_tablo.txt"), encoding="utf-8").read().strip().split("\n")]
    bas = eski_tablo[0]
    satirlar = [dict(zip(bas, s)) for s in eski_tablo[1:]]
    kovalar = {}
    for s in satirlar:
        kovalar.setdefault(s["kova"], []).append(s)

    K = lambda *p: os.path.join(kaynak, *p)
    # her kayit kendi arka gurultusunden temizlenir (normalize edilince zayif soluklarda hisirti one cikiyordu)
    bm = temizle(nc.wav_oku(K("owlish", "Human", "breath-male.wav")))
    sc = temizle(nc.wav_oku(K("owlish", "Human", "scared-breathing.wav")))
    gp = temizle(nc.wav_oku(K("owlish", "Human", "gasp1.wav")))
    fr = temizle(nc.wav_oku(K("owlish", "Human", "freakedbreath.wav")))
    bt = temizle(nc.wav_oku(K("breathing_tired.wav")))

    # ---- havuzlar
    havuz = {k: [] for k in ("al_sakin", "ver_sakin", "al_agir", "ver_agir", "al_cok", "ver_cok", "soluk", "titrek")}

    def ekle(ad, x, o, kay):
        o = dict(o)
        o["x"], o["kay"], o["havuz"] = x, kay, ad
        havuz[ad].append(o)

    # breath-male: sakin bolumde (7.5 sn sonrasi) guclu soluklar veris; alis = guclu verisin ters cevrilmisi (yavas dolar, birden biter;
    # zayif ara soluklar normalize edilince hisirtiya donuyordu). agir bolum soluklara bolunur, sirayla alis / veris
    for o in olay_bul(bm, esik_ust=5.0)[0]:
        if o["t0"] >= 7.5 and o["tepe"] > -46:
            # birlesik (1.2 sn ustu) olay vadilerden bolunur
            for p in (vadi_bol(bm, o["t0"], o["t1"]) if o["sure"] > 1.2 else [o]):
                # 0.4 sn'den kisa parca sakin nefes olmaz (ic cekis 1.3 sn kaliyordu)
                if p["sure"] >= 0.4:
                    ekle("ver_sakin", bm, p, "bm")
    for o in havuz["ver_sakin"]:
        p = dict(o)
        p["ters"], p["havuz"], p["kay"] = True, "al_sakin", "bm-ters"
        havuz["al_sakin"].append(p)
    agir = []
    for o in olay_bul(bm, esik_ust=6.0, son_pay=0.08)[0]:
        if o["t0"] < 7.5:
            # temizlenince agir bolum tek uzun olaya birlesebiliyor: 7.6 sn'de kesilip vadilerden bolunur
            t1 = min(o["t1"], 7.6)
            agir += vadi_bol(bm, o["t0"], t1) if t1 - o["t0"] > 0.9 else [dict(o, t1=t1, sure=t1 - o["t0"])]
    for i, o in enumerate(sorted(agir, key=lambda q: q["t0"])):
        ekle("al_agir" if i % 2 == 0 else "ver_agir", bm, o, "bm")
    # titrek (kesik kesik nefes): temiz kayidin agir bolumunden 1.6-2 sn'lik ardisik soluklar
    for t0, t1 in ((0.09, 1.95), (1.5, 3.4), (3.55, 5.35), (5.18, 7.2)):
        ekle("titrek", bm, dict(t0=t0, t1=t1, tepe=0.0, sure=t1 - t0), "bm")
    # korkmus sik nefes: cok agir soluklar (yedek havuz)
    for o in olay_bul(sc, esik_ust=10.0, son_pay=0.1)[0]:
        for i, p in enumerate(vadi_bol(sc, o["t0"], o["t1"])):
            ekle("al_cok" if i % 2 == 0 else "ver_cok", sc, p, "sc")
    # soluk kesilmeleri
    for x, kay, e in ((gp, "gp", 8.0), (fr, "fr", 8.0), (bt, "bt", 6.0)):
        for o in olay_bul(x, esik_ust=e)[0]:
            ekle("soluk", x, o, kay)

    log = ["14.12 gercek nefes (nefes_gercek.py). SES DINLENMEDI. kaynaklar CC0: OpenGameArt Owlish Media Sound Effects Pack + breathing tired"]
    for k, v in havuz.items():
        log.append("havuz %-9s %2d: %s" % (k, len(v), " ".join("%s%.2f/%.2f" % (o["kay"], o["t0"], o["sure"]) for o in v)))

    # kova -> (havuz sirasi, hedef klip uzunlugu araligi)
    plan = {
        "l1_al": (["al_sakin"], (0.95, 1.45)),
        "l1_ver": (["ver_sakin"], (1.3, 2.0)),
        "l2_al": (["al_agir", "al_sakin"], (0.62, 0.95)),
        "l2_ver": (["ver_agir", "ver_sakin"], (0.75, 1.25)),
        # agir soluklar once temiz kayittan (breath-male ilk 7.5 sn); korkmus kayit (arka planda tonal cizgi var) yalniz yedek
        "l3_al": (["al_agir", "al_cok"], (0.42, 0.62)),
        "l3_ver": (["ver_agir", "ver_cok"], (0.55, 0.88)),
        "tukenis": (["soluk"], (0.52, 0.66)),
        "irkilme": (["soluk", "al_agir"], (0.4, 0.47)),
        "of": (["ver_agir", "ver_cok"], (0.38, 0.48)),
        "tut": (["soluk", "al_agir"], (0.26, 0.42)),
        # incelemede iki tur birakis: kisa (cekirdek < 0.75) ve uzun (Ver, >= 0.75); ikiser tane, uzunlar en uzun soluklardan
        "birak": (["ver_sakin", "ver_agir"], [1.0, 1.15, 1.5, 1.65]),
        "efor_al": (["al_agir", "soluk", "al_cok"], (0.23, 0.29)),
        "efor_hafif": (["ver_agir", "ver_cok"], (0.3, 0.35)),
        "efor_agir": (["ver_agir", "soluk", "ver_cok"], (0.55, 0.7)),
        "titrek": (["titrek"], (1.6, 2.0)),
    }
    kullanim = {}

    def uret(kova, adet, tohum0=0):
        sira, aralik = plan[kova]
        aday = [o for h in sira for o in havuz[h]]
        if not aday:
            raise SystemExit("havuz bos: " + kova)
        acik = isinstance(aralik, list)
        hedefler = np.array(aralik) if acik else np.linspace(aralik[0], aralik[1], adet)
        out = []
        for i, ht in enumerate(hedefler):
            # en az kullanilan, sonra uzunlugu hedefe yakin (uzatma orani kucuk) olay; ilk havuz tercih.
            # acik hedef listesinde (birakis) uzunluk once: 1.8 kat uzatmayla hedefe yetisebilen en yakin olay
            if acik:
                en = min(aday, key=lambda o: (o["sure"] * 1.8 < ht * 0.97, kullanim.get(id(o), 0), abs(np.log(max(o["sure"], 0.05) / ht))))
            else:
                en = min(aday, key=lambda o: (kullanim.get(id(o), 0), abs(np.log(max(o["sure"], 0.05) / ht)) + 0.3 * sira.index(o["havuz"])))
            n = kullanim.get(id(en), 0)
            kullanim[id(en)] = n + 1
            perde = [1.0, 0.97, 1.03, 0.95, 1.05][n % 5]
            ham = kes(en["x"], en["t0"], en["t1"])
            if en.get("ters"):
                ham = ham[::-1].copy()
            y = boya(ham, ht, tohum=1000 * tohum0 + 31 * i + 7 * n, perde=perde)
            out.append((y, "%s %.2f-%.2f (%.2f sn) -> %.2f sn x%.2f" % (en["kay"], en["t0"], en["t1"], en["sure"], len(y) / SR, perde)))
        return out

    def bitis(y, hedef_db):
        y = nu.bas_yumusat(y - y.mean(), 0.006)
        y = nu.son_yumusat(y, 0.04)
        q, kirp, _ = nu.bitir(y, hedef_db)
        return q

    uretilen = []
    for kova, satir in kovalar.items():
        adet = len(satir)
        hedef_db = float(np.median([float(s["etkin_db"]) for s in satir]))
        if kova == "yakala":
            # takilan solugu: kisa ilk cekis (0.12 sn) + 45 ms bosluk + asil cekis; ikinci = asil cekisin basi
            kisa = uret("efor_al", adet, 3)
            asil = uret("l3_al", adet, 4)
            for i in range(adet):
                a = kisa[i][0][: int(0.12 * SR)]
                a = nu.son_yumusat(a, 0.015)
                b = asil[i][0][: int(0.42 * SR)]
                bosluk = int(0.045 * SR)
                q = bitis(np.concatenate([a * 0.8, np.zeros(bosluk), b]), hedef_db)
                m = isaretle(q)
                m["on"] = min(m["on"], 0.01)
                m["ikinci"] = (len(a) + bosluk) / SR + 0.005
                m["ver"] = 0.0
                uretilen.append(("nefes_yakala_%d" % (i + 1), kova, q, m, kisa[i][1] + " + " + asil[i][1]))
            continue
        if kova == "rahatlama":
            # ic cekis: derin alis (~1.1 sn) + 0.12 sn ust + uzun veris (~1.9 sn); ver = verisin basi
            al = uret("l1_al", adet, 5)
            ver = uret("l1_ver", adet, 6)
            for i in range(adet):
                a = boya(al[i][0], 1.05 + 0.08 * i, 77 + i)
                b = boya(ver[i][0], 1.85 + 0.12 * i, 88 + i)
                ust = int(0.12 * SR)
                q = bitis(np.concatenate([a, np.zeros(ust), b * 1.15]), hedef_db)
                m = isaretle(q)
                m["ver"] = (len(a) + ust) / SR + 0.01
                m["son10"] = min(max(m["son10"], m["ver"] + 0.6), m["L"] - 0.005)
                m["ikinci"] = 0.0
                uretilen.append(("nefes_rahatlama_%d" % (i + 1), kova, q, m, al[i][1] + " + " + ver[i][1]))
            continue
        for i, (y, kay) in enumerate(uret(kova, adet, 1)):
            if kova == "birak" and i >= adet // 2:
                # uzun birakis: zarf yumusakca duzlestirilir (sona dogru en cok +8 dB), uzun sakin veris gibi; cekirdek uzar
                db_, ad_ = env_db(y, 0.05, 0.005)
                kaz = np.clip((db_.max() - db_) * 0.45, 0, 8) * (db_ > db_.max() - 30)
                kaz = np.interp(np.arange(len(y)) / SR, np.arange(len(kaz)) * ad_ + 0.025, kaz)
                y = y * 10 ** (kaz / 20)
                kay += " +duz"
            q = bitis(y, hedef_db)
            m = isaretle(q)
            m["ver"] = m["ikinci"] = 0.0
            uretilen.append(("nefes_%s_%d" % (kova, i + 1), kova, q, m, kay))

    # yazim
    satir_out = ["\t".join(bas)]
    tonlu = []
    for ad, kova, q, m, kay in uretilen:
        yol = os.path.join(hedef, ad + ".wav")
        assert os.path.exists(yol), "yeni ad olmaz (meta / GUID): " + ad
        if not os.path.exists(os.path.join(eski, ad + ".wav")):
            shutil.copy2(yol, os.path.join(eski, ad + ".wav"))
        open(yol, "wb").write(nu.wav_baytlari(q))
        xq = q.astype(float) / 32768
        # projenin ton olcusu (ton_olc.py): ortanca tepe / komsu > 11 dB ya da sabit tonal cizgi = cin; gecmezse dar tepeler adim adim kirpilir
        p, o = nu.ton_puani(xq)
        for db in (5.0, 4.0, 3.0):
            if p <= 10.5 and o <= 0.0:
                break
            hedef_db = float(np.median([float(s["etkin_db"]) for s in kovalar[kova]]))
            q = bitis(cizgi_kirp(xq, db), hedef_db)
            xq = q.astype(float) / 32768
            p, o = nu.ton_puani(xq)
            kay += " +cizgi%.0f" % db
        e = nu.etkin_db(xq)
        if p > 11.0 or o > 0.0:
            tonlu.append("%s %.1f dB oran %.2f" % (ad, p, o))
        satir_out.append("%s\t%s\t%.6f\t%.4f\t%.4f\t%.4f\t%.4f\t%.4f\t%d\t%.1f\t%.2f" % (
            ad, kova, m["L"], m["on"], m["tepe"], m["son10"], m["ver"], m["ikinci"], 0, p, e))
        log.append("%-22s %.3f sn cekirdek %.3f etkin %.2f ton %.1f/%.2f <- %s" % (ad, m["L"], m["son10"] - m["on"], e, p, o, kay))
    log.append("TON KAPISI (<= 11 dB, oran 0): " + ("hepsi gecti" if not tonlu else "GECMEYEN " + ", ".join(tonlu)))
    # NefesTest'in tablodan bekledikleri: 0 < on < tepe < son10 < uzunluk, rahatlama 'ver', yakala 'ikinci', uzun birakis (cekirdek >= 0.75)
    bozuk = [ad for ad, _, _, m, _ in uretilen if not (0 < m["on"] < m["tepe"] < m["son10"] < m["L"])]
    ver_yok = [ad for ad, k, _, m, _ in uretilen if k == "rahatlama" and m["ver"] <= 0]
    ik_yok = [ad for ad, k, _, m, _ in uretilen if k == "yakala" and m["ikinci"] <= 0]
    uzun_birak = [ad for ad, k, _, m, _ in uretilen if k == "birak" and m["son10"] - m["on"] >= 0.75]
    log.append("TABLO KAPISI: isaret sirasi bozuk %s, rahatlama ver yok %s, yakala ikinci yok %s, uzun birakis %d (%s)" % (
        bozuk or "0", ver_yok or "0", ik_yok or "0", len(uzun_birak), ", ".join(uzun_birak)))
    sira = {s["ad"]: i for i, s in enumerate(satirlar)}
    govde = sorted(satir_out[1:], key=lambda l: sira[l.split("\t")[0]])
    assert len(govde) == len(satirlar), "klip sayisi %d / %d" % (len(govde), len(satirlar))
    open(os.path.join(hedef, "nefes_tablo.txt"), "w", encoding="utf-8", newline="\n").write("\n".join([satir_out[0]] + govde) + "\n")
    log.append("yazildi %d klip" % len(govde))
    open(os.path.join(rapor, "gercek.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(log) + "\n")
    print("\n".join(log))


if __name__ == "__main__":
    main()
