# 14.12 kullanici: "ses ve yurumeyle alakali uyumsuzluk var, yorulmada cikan nefesle de; uyum yok, iyi bir dengeye oturt, gerekeni internetten indir".
# Onceki gercek set bes ayri kayittan (farkli kisi / mikrofon / oda) ve ters cevrilmis alislardan geliyordu; tukenis baska biriydi.
# Bu surum 79 klibin hepsini TEK sanatcinin tek seansindan uretir: VoiceBosch "BREATHING SOUNDS - Audio Pack" (Out of Breath, Male,
# CC BY-SA 4.0, https://voicebosch.itch.io/breathing-sounds-audio-pack). Alislar gercek alis (ters cevirme yok).
#   07 Exertion  : 16 veris + 16 alis, ~1.05 sn dongu (kosu nefesi)  -> l1 (yuruyus, yavaslatilmis + yumusak), l2 (kosu), efor
#   01/02 Recovery Moderate / Heavy : derin veris / alis            -> l1 yedegi, of, birak, rahatlama, efor_agir
#   03/05 Recovery Intense / Extreme : sik, sesli soluma            -> l3 (gec kosu, tukenme)
#   04 Pained Gasping : guclu soluk kesilmeleri                     -> tukenis, irkilme, yakala, tut
#   06 Pained Breathing : kesik kesik                               -> titrek
# Yuruyus (adim 0.35 sn, N=8): alis yuvasi 3 adim (~1.04 sn), veris 5 adim (~1.73 sn). Eski l1_ver cekirdekleri 0.56-0.80 idi,
# hicbiri yuvaya girmiyordu, oyun her veriste ayni klibi (l1_ver_5) caliyordu. Burada l1_ver cekirdekleri ~0.8-1.1, l1_al ~0.6-0.9.
# Ayni adlar uzerine yazilir (meta / GUID degismez); eskiler rapor\eski'ye. Ton ve tablo kapilari nefes_gercek.py ile ayni. SES DINLENMEDI.
# kullanim: python -I nefes_tek.py <kaynak klasor (E:\ptz_indir_nefes\voicebosch_breathing)> <proje kok> <rapor klasor> <ilk tablo>
#   <ilk tablo>: kova / sayi / etkin_db'nin alindigi ilk (12.12) tablo
import os, sys, shutil
import numpy as np

BURASI = os.path.dirname(os.path.abspath(__file__))
ARAC = os.path.dirname(BURASI)
sys.path.insert(0, os.path.join(ARAC, "Arac_14_12_nefes_gercek"))
sys.path.insert(0, os.path.join(ARAC, "Arac_12_12_nefes"))
import nefes_cozumle as nc   # wav_oku, olaylar
import nefes_uret as nu      # bitir, wav_baytlari, etkin_db, ton_puani, bas_yumusat, son_yumusat
import nefes_gercek as ng    # kes, vadi_bol, temizle, uzat, hizla, isaretle, cizgi_kirp, env_db, stft, istft

SR = 44100


def boya(y, hedef_uz, tohum, perde=1.0, azami=1.8):
    """olayi hedef uzunluga getirir: uzunsa yumusak kisaltma, kisaysa perdesiz uzatma (en cok 'azami' kat)"""
    y = ng.hizla(y, perde)
    L = len(y) / SR
    if L > hedef_uz * 1.05:
        oran = max(0.8, hedef_uz / L)
        y = ng.uzat(y, oran, tohum) if oran < 0.97 else y
        y = y[: int(hedef_uz * SR)]
    elif L < hedef_uz * 0.95:
        y = ng.uzat(y, min(azami, hedef_uz / L), tohum)
    return y


def yumusak(y, kirp_db=-6.0, kose=2000.0):
    """yuruyus nefesi burundan, sakin: 2 kHz ustu oktav basina -3 dB (en cok kirp_db) egim; uzatilmis soluk tislamasin"""
    S = ng.stft(y)
    f = np.fft.rfftfreq(ng.N_FFT, 1 / SR)
    g = np.clip(-3.0 * np.log2(np.maximum(f, 1.0) / kose), kirp_db, 0.0)
    return ng.istft(S * 10 ** (g / 20), len(y))


def sessiz_kirp(y, alt_db=-25.0):
    """olayin basindaki / sonundaki sessiz pay atilir (uzatilinca sessizlik de uzuyordu)"""
    w = int(0.03 * SR)
    e = np.sqrt(np.convolve(y ** 2, np.ones(w) / w, "same"))
    i = np.where(e >= e.max() * 10 ** (alt_db / 20))[0]
    return y[i[0]:i[-1] + 1].copy() if len(i) > w else y


def zarf_ver(L, atak=0.18, plato=0.2, son_db=-12.0, kuyruk=0.06):
    """veris: hizli dolar (yukselen kosinus), kisa tepe, sona dek dB'de dogrusal soner, son 60 ms kapanir"""
    t = np.arange(L) / SR
    T = L / SR
    g = np.ones(L)
    a = t < atak
    g[a] = 0.5 - 0.5 * np.cos(np.pi * t[a] / atak)
    d = t > atak + plato
    g[d] = 10 ** (son_db * (t[d] - atak - plato) / max(T - atak - plato, 1e-3) / 20)
    k = t > T - kuyruk
    g[k] *= 0.5 + 0.5 * np.cos(np.pi * (t[k] - (T - kuyruk)) / kuyruk)
    return g


def zarf_al(L, dolma=0.45, bas_db=-18.0, kapanis=0.1):
    """alis: yavas dolar (bas_db'den dB'de, egrisi yumusak), sonda kisa kapanir (alis birden durur)"""
    t = np.arange(L) / SR
    T = L / SR
    u = np.clip(t / (dolma * T), 0, 1)
    g = 10 ** (bas_db * (1 - (u * u * (3 - 2 * u))) / 20)
    k = t > T - kapanis
    g[k] *= 0.5 + 0.5 * np.cos(np.pi * (t[k] - (T - kapanis)) / kapanis)
    return g


def bicimle(y, hedef):
    """kaynagin 80 ms zarfi bolunur (doku kalir, ani basi / duz kutu gider), hedef zarf carpilir"""
    w = int(0.08 * SR)
    e = np.sqrt(np.convolve(y ** 2, np.ones(w) / w, "same"))
    e = np.maximum(e, e.max() * 10 ** (-24 / 20))
    return y / e * hedef * e.max()


def cekirdek_bolge(y):
    """isaretle ile ayni tanim: tepe -20 dB'ye ilk cikis ile tepe -10 dB'de son kalis arasi (duyulan govde)"""
    db, ad = ng.env_db(y, 0.02, 0.005)
    p = int(np.argmax(db))
    a = int(np.where(db >= db[p] - 20)[0][0] * ad * SR)
    b = int((np.where(db >= db[p] - 10)[0][-1] * ad + 0.02) * SR)
    return a, max(b, a + 2048)


def merkez(y):
    """cekirdegin spektral agirlik merkezi (Hz)"""
    a, b = cekirdek_bolge(y)
    s = y[a:b]
    X = np.abs(np.fft.rfft(s * np.hanning(len(s))))
    f = np.fft.rfftfreq(len(s), 1 / SR)
    return float((X * f).sum() / (X.sum() + 1e-12))


def tini_esle(y, hedef, azami=0.6):
    """15.12 gercekci test (K8): ardisik soluklar arasinda tini sicramasi. Egim suzgeci (f/1 kHz)^a ile cekirdegin merkezi hedefe cekilir;
    |a| <= azami (oktav basina en cok ~3.6 dB), uzunluk / zamanlama degismez"""
    n = len(y)
    Y = np.fft.rfft(y)
    f_tum = np.maximum(np.fft.rfftfreq(n, 1 / SR), 60.0)
    ca, cb = cekirdek_bolge(y)
    s = y[ca:cb]
    f = np.maximum(np.fft.rfftfreq(len(s), 1 / SR), 60.0)
    M = np.abs(np.fft.rfft(s * np.hanning(len(s))))
    mer = lambda a: float((M * (f / 1000) ** a * f).sum() / ((M * (f / 1000) ** a).sum() + 1e-12))
    lo, hi = -azami, azami
    if mer(lo) > hedef:
        a = lo
    elif mer(hi) < hedef:
        a = hi
    else:
        for _ in range(30):
            a = 0.5 * (lo + hi)
            lo, hi = (a, hi) if mer(a) < hedef else (lo, a)
    return np.fft.irfft(Y * (f_tum / 1000) ** a, n), a


def main():
    kaynak, kok, rapor, ilk_tablo = sys.argv[1], os.path.abspath(sys.argv[2]), os.path.abspath(sys.argv[3]), sys.argv[4]
    os.makedirs(rapor, exist_ok=True)
    hedef = os.path.join(kok, "Assets", "Resources", "Nefes")
    eski = os.path.join(rapor, "eski")
    os.makedirs(eski, exist_ok=True)
    if not os.path.exists(os.path.join(eski, "nefes_tablo.txt")):
        shutil.copy2(os.path.join(hedef, "nefes_tablo.txt"), os.path.join(eski, "nefes_tablo.txt"))
    tablo = [l.split("\t") for l in open(ilk_tablo, encoding="utf-8").read().strip().split("\n")]
    bas = tablo[0]
    satirlar = [dict(zip(bas, s)) for s in tablo[1:]]
    kovalar = {}
    for s in satirlar:
        kovalar.setdefault(s["kova"], []).append(s)

    # kayitlar studyoda temizlenmis (soluklar arasi -65 dB, bas / son sayisal sessizlik): ng.temizle yok; onun tonal cizgi kirpmasi
    # sesli soluklarin (tukenme, soluk kesilmesi) gogus sesini de siliyordu (tepe -11 -> -28 dB). Ton kapisi asagida klip basina
    K = lambda ad: nc.wav_oku(os.path.join(kaynak, ad))
    EX = K("07_exertion_breath.wav")
    RM = K("01_recovery_moderate_breath.wav")
    RH = K("02_recovery_heavy_breath.wav")
    RI = K("03_recovery_intense_breath.wav")
    PG = K("04_pained_gasping.wav")
    RX = K("05_recovery_extreme_breath.wav")
    PB = K("06_pained_breathing.wav")

    havuz = {k: [] for k in ("al_hafif", "ver_hafif", "al_orta", "ver_orta", "al_agir", "ver_agir", "soluk", "soluk_zayif", "titrek")}

    def ekle(ad, x, t0, t1, tepe, kay):
        havuz[ad].append(dict(x=x, t0=t0, t1=t1, sure=t1 - t0, tepe=tepe, kay=kay, havuz=ad))

    def bol(x):
        """nefes_cozumle olaylari (tepe-32 dB tabanli); on 0.04 sn, kuyruk 0.12 sn pay (komsuya degmeden)"""
        o, _, _ = nc.olaylar(x)
        out = []
        for i, e in enumerate(o):
            a = max(0.0, e["t0"] - 0.04, (o[i - 1]["t1"] + 0.01) if i else 0.0)
            b = min(len(x) / SR, e["t1"] + 0.12, (o[i + 1]["t0"] - 0.01) if i + 1 < len(o) else 99.0)
            out.append(dict(t0=a, t1=b, sure=b - a, tepe=e["tepe_db"]))
        return out

    # 07 / 01 / 02: guclu soluk veris, zayif soluk alis (tepe ortasindan ayrilir)
    for x, kay, al, ver in ((EX, "ex", "al_hafif", "ver_hafif"), (RM, "rm", "al_orta", "ver_orta"), (RH, "rh", "al_orta", "ver_orta")):
        o = bol(x)
        orta = 0.5 * (max(e["tepe"] for e in o) + min(e["tepe"] for e in o))
        for e in o:
            if e["sure"] >= 0.2:
                ekle(ver if e["tepe"] > orta else al, x, e["t0"], e["t1"], e["tepe"], kay)
    # 03 / 05: sik soluma; birlesik uzun olaylar vadilerden tek soluklara bolunur, sirayla alis / veris
    for x, kay in ((RI, "ri"), (RX, "rx")):
        parca = []
        for e in bol(x):
            parca += ng.vadi_bol(x, e["t0"], e["t1"], en_az=0.25, en_cok=0.9, derin=3.0) if e["sure"] > 0.95 else [e]
        for i, p in enumerate(sorted(parca, key=lambda q: q["t0"])):
            ekle("al_agir" if i % 2 == 0 else "ver_agir", x, p["t0"], p["t1"], p.get("tepe", 0.0), kay)
    # 04: guclu soluk kesilmeleri (tepe -15 dB ustu); zayiflar yedek; 0.2 sn'den kisalar ve 6.9 sn sonrasi (tik sesleri) yok
    for e in bol(PG):
        if e["t0"] > 6.9 or e["sure"] < 0.2:
            continue
        ekle("soluk" if e["tepe"] > -15 else "soluk_zayif", PG, e["t0"], e["t1"], e["tepe"], "pg")
    # 06: kesik kesik nefes, 1.6-2 sn'lik pencereler
    for t0, t1 in ((0.2, 2.05), (2.6, 4.45), (3.95, 5.9)):
        ekle("titrek", PB, t0, t1, 0.0, "pb")

    log = ["14.12 tek kaynak nefes (nefes_tek.py). SES DINLENMEDI. kaynak: VoiceBosch BREATHING SOUNDS (CC BY-SA 4.0), tek sanatci"]
    for k, v in havuz.items():
        log.append("havuz %-11s %2d: %s" % (k, len(v), " ".join("%s%.2f/%.2f" % (o["kay"], o["t0"], o["sure"]) for o in v)))

    # kova -> (havuz sirasi, hedef klip uzunlugu, en cok uzatma, yumusat)
    plan = {
        # yuruyus: kosu nefesinin ayni soluklari, sakin hizda ve yumusak; zarf asagida dogal alis / veris biciminde
        # (uzatilip duzlestirilince duz kutu oluyordu: ani bas, ayni siddet, ani son). alis cekirdegi ~0.8-1.1, veris ~1.1-1.5
        "l1_al": (["al_hafif", "al_orta"], (0.88, 1.18), 3.2, True),
        "l1_ver": (["ver_hafif", "ver_orta"], (1.3, 1.75), 4.0, True),
        "l2_al": (["al_hafif", "al_orta"], (0.62, 0.92), 1.8, False),
        "l2_ver": (["ver_hafif", "ver_orta"], (0.75, 1.15), 1.8, False),
        "l3_al": (["al_agir", "al_orta"], (0.42, 0.62), 1.6, False),
        "l3_ver": (["ver_agir", "ver_orta"], (0.55, 0.88), 1.6, False),
        # tukenme ani: en guclu soluk kesilmeleri, dogal uzunluklarina yakin (eskisi 0.84 sn'lik solugu 0.52'ye kirpiyordu)
        "tukenis": (["soluk"], (0.55, 0.8), 1.4, False),
        "yakala_kisa": (["soluk_zayif", "soluk"], (0.3, 0.45), 1.4, False),
        "irkilme": (["soluk", "soluk_zayif"], (0.4, 0.47), 1.6, False),
        "of": (["ver_orta", "ver_agir"], (0.38, 0.48), 1.6, False),
        "tut": (["soluk_zayif", "al_orta", "al_hafif"], (0.26, 0.42), 1.6, False),
        # incelemede iki tur birakis: kisa (cekirdek < 0.75) ve uzun (>= 0.75)
        "birak": (["ver_orta", "ver_hafif"], [1.0, 1.15, 1.5, 1.65], 2.6, False),
        "efor_al": (["al_hafif", "al_orta"], (0.23, 0.29), 1.6, False),
        "efor_hafif": (["ver_hafif"], (0.3, 0.35), 1.6, False),
        "efor_agir": (["ver_orta", "ver_agir"], (0.55, 0.7), 1.6, False),
        "titrek": (["titrek"], (1.6, 2.0), 1.3, False),
    }
    kullanim = {}

    def uret(kova, adet, tohum0=0):
        sira, aralik, azami, yum = plan[kova]
        aday = [o for h in sira for o in havuz[h]]
        if not aday:
            raise SystemExit("havuz bos: " + kova)
        acik = isinstance(aralik, list)
        hedefler = np.array(aralik) if acik else np.linspace(aralik[0], aralik[1], adet)
        out = []
        for i, ht in enumerate(hedefler):
            # en az kullanilan, sonra uzunlugu hedefe yakin (uzatma orani kucuk); ilk havuz tercih
            if acik:
                en = min(aday, key=lambda o: (o["sure"] * azami < ht * 0.97, kullanim.get(id(o), 0), abs(np.log(max(o["sure"], 0.05) / ht))))
            else:
                en = min(aday, key=lambda o: (kullanim.get(id(o), 0), abs(np.log(max(o["sure"], 0.05) / ht)) + 0.3 * sira.index(o["havuz"])))
            n = kullanim.get(id(en), 0)
            kullanim[id(en)] = n + 1
            perde = [1.0, 0.97, 1.03, 0.95, 1.05][n % 5]
            ham = ng.kes(en["x"], en["t0"], en["t1"])
            if yum:
                ham = sessiz_kirp(ham)
            y = boya(ham, ht, tohum=1000 * tohum0 + 31 * i + 7 * n, perde=perde, azami=azami)
            if yum:
                y = yumusak(y)
            out.append((y, "%s %.2f-%.2f (%.2f sn) -> %.2f sn x%.2f%s" % (en["kay"], en["t0"], en["t1"], en["sure"], len(y) / SR, perde, " yum" if yum else "")))
        return out

    def bitis(y, hedef_db):
        y = nu.bas_yumusat(y - y.mean(), 0.006)
        y = nu.son_yumusat(y, 0.04)
        q, _, _ = nu.bitir(y, hedef_db)
        return q

    # gercek kayitta alis verisin ~16 dB altinda; ikisi ayni duzeye cekilince yuruyuste alis verisle bir duyuluyordu: sakin / kosu alisi 4 / 3 dB kisik
    ALIS_KIS = {"l1_al": -4.0, "l2_al": -3.0}
    # tukenme ani once uretilir (en guclu soluklar ona; yakala sonra kalanlardan)
    once = ["tukenis", "irkilme"]
    uretilen = []
    for kova, satir in sorted(kovalar.items(), key=lambda kv: (once.index(kv[0]) if kv[0] in once else len(once))):
        adet = len(satir)
        hedef_db = float(np.median([float(s["etkin_db"]) for s in satir])) + ALIS_KIS.get(kova, 0.0)
        if kova == "yakala":
            # takilan soluk: kisa ilk cekis (0.12 sn) + 45 ms bosluk + asil cekis (agir alis); ilk cekis asilin tepesinin 2 dB altina
            # cekilir (soluk kesilmesi 10-15 dB guclu, cekirdek ilk cekiste bitiyordu: 0.11 sn)
            kisa = uret("yakala_kisa", adet, 3)
            asil = uret("l3_al", adet, 4)
            for i in range(adet):
                # 15.12 kullanici "takilma": 15 ms kesik + 45 ms sayisal sessizlik + ani giris kopma gibi duyuluyordu. Ilk cekis 45 ms'de soner,
                # 20 ms durus, asil cekis 30 ms'de girer, sonu 80 ms'de soner; ilk cekis asilin tepesinin 4 dB altinda
                a = nu.son_yumusat(kisa[i][0][: int(0.14 * SR)].copy(), 0.045)
                b = nu.son_yumusat(nu.bas_yumusat(asil[i][0][: int(0.42 * SR)].copy(), 0.03), 0.08)
                a = a * (np.abs(b).max() / max(np.abs(a).max(), 1e-9)) * 10 ** (-4 / 20)
                bosluk = int(0.02 * SR)
                q = bitis(np.concatenate([a, np.zeros(bosluk), b]), hedef_db)
                m = ng.isaretle(q)
                m["on"] = min(m["on"], 0.01)
                m["ikinci"] = (len(a) + bosluk) / SR + 0.005
                m["son10"] = min(max(m["son10"], m["ikinci"] + 0.3), m["L"] - 0.005)
                m["ver"] = 0.0
                uretilen.append(("nefes_yakala_%d" % (i + 1), kova, q, m, kisa[i][1] + " + " + asil[i][1]))
            continue
        if kova == "rahatlama":
            # ic cekis: derin alis (~1.1 sn, orta soluktan) + 0.12 sn ust + uzun, duzlestirilmis veris (~1.9 sn)
            for i in range(adet):
                al_ = sorted(havuz["al_orta"], key=lambda o: -o["sure"])[i % len(havuz["al_orta"])]
                ver_ = sorted(havuz["ver_orta"], key=lambda o: -o["sure"])[i % len(havuz["ver_orta"])]
                a = boya(sessiz_kirp(ng.kes(al_["x"], al_["t0"], al_["t1"])), 1.05 + 0.08 * i, 77 + i, azami=2.6)
                a = bicimle(a, zarf_al(len(a), dolma=0.55, bas_db=-20.0, kapanis=0.08))
                b = boya(sessiz_kirp(ng.kes(ver_["x"], ver_["t0"], ver_["t1"])), 1.85 + 0.12 * i, 88 + i, azami=3.6)
                # rahat verisi: guclu bas, uzun sonus (ic cekisin "ohh"u)
                b = bicimle(b, zarf_ver(len(b), atak=0.12, plato=0.15, son_db=-16.0, kuyruk=0.1))
                # kayitta alis verisin ~18 dB altinda: derin ic cekis duyulsun, verisin 5 dB altina
                a = a * np.sqrt(np.mean(b ** 2) / max(np.mean(a ** 2), 1e-12)) * 10 ** (-5 / 20)
                ust = int(0.12 * SR)
                q = bitis(np.concatenate([a, np.zeros(ust), b]), hedef_db)
                m = ng.isaretle(q)
                m["ver"] = (len(a) + ust) / SR + 0.01
                m["son10"] = min(max(m["son10"], m["ver"] + 0.6), m["L"] - 0.005)
                m["ikinci"] = 0.0
                uretilen.append(("nefes_rahatlama_%d" % (i + 1), kova, q, m, "%s%.2f + %s%.2f" % (al_["kay"], al_["t0"], ver_["kay"], ver_["t0"])))
            continue
        for i, (y, kay) in enumerate(uret(kova, adet, 1)):
            if (kova == "birak" and i >= adet // 2) or kova == "l1_ver":
                # uzun birakis ve yuruyus verisi: dogal veris zarfi (hizli dolma, uzun sonus); cekirdek yuvaya (5 adim ~1.7 sn) yaklasir
                y = bicimle(y, zarf_ver(len(y), atak=0.2 if kova == "l1_ver" else 0.12, plato=0.18, son_db=-12.0))
                kay += " +zarf_ver"
            elif kova == "l1_al":
                y = bicimle(y, zarf_al(len(y)))
                kay += " +zarf_al"
            q = bitis(y, hedef_db)
            m = ng.isaretle(q)
            m["ver"] = m["ikinci"] = 0.0
            uretilen.append(("nefes_%s_%d" % (kova, i + 1), kova, q, m, kay))

    satir_out = ["\t".join(bas)]
    tonlu = []
    son = []
    for ad, kova, q, m, kay in uretilen:
        xq = q.astype(float) / 32768
        # projenin ton olcusu: ortanca tepe / komsu > 11 dB ya da sabit tonal cizgi = cin; gecmezse dar tepeler adim adim kirpilir
        p, o = nu.ton_puani(xq)
        for db in (5.0, 4.0, 3.0):
            if p <= 10.5 and o <= 0.0:
                break
            hedef_db = float(np.median([float(s["etkin_db"]) for s in kovalar[kova]])) + ALIS_KIS.get(kova, 0.0)
            q = bitis(ng.cizgi_kirp(xq, db), hedef_db)
            xq = q.astype(float) / 32768
            p, o = nu.ton_puani(xq)
            kay += " +cizgi%.0f" % db
        son.append([ad, kova, q, m, kay, p, o])
    # 15.12 gercekci test K8: ardisik calan kovalarda (yuruyus / kosu / soluma) tini sicramasi. Ton kapisindan SONRA (cizgi kirpma sesli
    # soluklari parlatiyordu): cekirdek merkezi kova ortancasinin +-%12 disindaki klip sinira cekilir; ton kapisini bozarsa eskisi kalir
    for kv in ("l1_al", "l1_ver", "l2_al", "l2_ver", "l3_al", "l3_ver"):
        uy = [s for s in son if s[1] == kv]
        mm = [merkez(s[2].astype(float) / 32768) for s in uy]
        med = float(np.median(mm))
        for s, c in zip(uy, mm):
            if abs(c / med - 1) <= 0.12:
                continue
            y2, a = tini_esle(s[2].astype(float) / 32768, med * (1.12 if c > med else 0.88))
            hedef_db = float(np.median([float(r["etkin_db"]) for r in kovalar[kv]])) + ALIS_KIS.get(kv, 0.0)
            q2 = bitis(y2, hedef_db)
            p2, o2 = nu.ton_puani(q2.astype(float) / 32768)
            if p2 <= 11.0 and o2 <= 0.0:
                s[2], s[5], s[6] = q2, p2, o2
                s[4] += " tini %d->%d Hz (a %.2f)" % (c, merkez(q2.astype(float) / 32768), a)
            else:
                s[4] += " tini esleme ton kapisini bozdu (%.1f), eski kaldi" % p2
    for ad, kova, q, m, kay, p, o in son:
        yol = os.path.join(hedef, ad + ".wav")
        assert os.path.exists(yol), "yeni ad olmaz (meta / GUID): " + ad
        if not os.path.exists(os.path.join(eski, ad + ".wav")):
            shutil.copy2(yol, os.path.join(eski, ad + ".wav"))
        xq = q.astype(float) / 32768
        open(yol, "wb").write(nu.wav_baytlari(q))
        e = nu.etkin_db(xq)
        if p > 11.0 or o > 0.0:
            tonlu.append("%s %.1f dB oran %.2f" % (ad, p, o))
        satir_out.append("%s\t%s\t%.6f\t%.4f\t%.4f\t%.4f\t%.4f\t%.4f\t%d\t%.1f\t%.2f" % (
            ad, kova, m["L"], m["on"], m["tepe"], m["son10"], m["ver"], m["ikinci"], 0, p, e))
        log.append("%-22s %.3f sn cekirdek %.3f etkin %.2f ton %.1f/%.2f <- %s" % (ad, m["L"], m["son10"] - m["on"], e, p, o, kay))
    log.append("TON KAPISI (<= 11 dB, oran 0): " + ("hepsi gecti" if not tonlu else "GECMEYEN " + ", ".join(tonlu)))
    bozuk = [ad for ad, _, _, m, _ in uretilen if not (0 < m["on"] < m["tepe"] < m["son10"] < m["L"])]
    ver_yok = [ad for ad, k, _, m, _ in uretilen if k == "rahatlama" and m["ver"] <= 0]
    ik_yok = [ad for ad, k, _, m, _ in uretilen if k == "yakala" and m["ikinci"] <= 0]
    uzun_birak = [ad for ad, k, _, m, _ in uretilen if k == "birak" and m["son10"] - m["on"] >= 0.75]
    log.append("TABLO KAPISI: isaret sirasi bozuk %s, rahatlama ver yok %s, yakala ikinci yok %s, uzun birakis %d (%s)" % (
        bozuk or "0", ver_yok or "0", ik_yok or "0", len(uzun_birak), ", ".join(uzun_birak)))
    # yuruyus yuvasi (adim 0.346 sn): alis 3 adim, veris 5 adim; cekirdek [0.55 yuva, yuva + 0.06] icindeki klip sayisi
    for kova, n in (("l1_al", 3), ("l1_ver", 5)):
        yuva = n * 0.346
        c = [m["son10"] - m["on"] for ad, k, _, m, _ in uretilen if k == kova]
        log.append("YURUYUS YUVASI %s %.2f sn: cekirdekler %s, yuvaya giren %d/%d" % (
            kova, yuva, " ".join("%.2f" % v for v in c), sum(0.55 * yuva <= v <= yuva + 0.06 for v in c), len(c)))
    sira = {s["ad"]: i for i, s in enumerate(satirlar)}
    govde = sorted(satir_out[1:], key=lambda l: sira[l.split("\t")[0]])
    assert len(govde) == len(satirlar), "klip sayisi %d / %d" % (len(govde), len(satirlar))
    open(os.path.join(hedef, "nefes_tablo.txt"), "w", encoding="utf-8", newline="\n").write("\n".join([satir_out[0]] + govde) + "\n")
    log.append("yazildi %d klip" % len(govde))
    open(os.path.join(rapor, "tek.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(log) + "\n")
    print("\n".join(log))


if __name__ == "__main__":
    main()
