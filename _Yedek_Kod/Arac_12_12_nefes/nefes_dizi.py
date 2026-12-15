# -*- coding: utf-8 -*-
# 12.12 nefes dinleme paketi (yalniz cevrimdisi, Assets'e asla yazmaz). SES DINLENMEDI.
#   python -I nefes_dizi.py <hedef kok> <rapor> [adim kok]
#   girdi : <hedef kok>\Assets\Resources\Nefes\ (klipler + nefes_tablo.txt)
#           [adim kok]\Assets\Standard Assets\Characters\FirstPersonCharacter\Audio\Footstep01-04.wav (verilmezse <hedef kok>)
#   cikti : <rapor>\dinleme\ serit_<kova>.wav (varyantlar, 0.3 sn ara), dizi_toparlanma.wav (20 sn: tukenis -> soluma ->
#           donus -> yavaslayan derin nefes -> rahatlama -> burun), dizi_kosu.wav (12 sn: yuruyus N=8 -> kosu 6 -> 4),
#           dizi_olay.txt (olay listesi, pencere nefes hizlari, karisim kazanci)
# Zamanlama: sentez belgesi 2-3 (nefes_ref.py modeli + adim kilidi + serbest ritim + klip secimi) burada kopya; oyundaki
# OyuncuNefesi'nin birebir aynisi degil, dinleme icin. Duzeyler oyundaki gibi (nefes ses formulu, adim 0.5 x 0.8/1.0).
import os, sys, math, random, wave
import numpy as np

SR = 44100
DT = 1 / 30.0


def wav_oku(yol):
    with wave.open(yol, "rb") as w:
        n, ch, sw = w.getnframes(), w.getnchannels(), w.getsampwidth()
        d = w.readframes(n)
    x = np.frombuffer(d, "<i2").astype(float) / 32768.0
    return x.reshape(-1, ch).mean(axis=1) if ch > 1 else x


def wav_yaz(yol, y):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(np.clip(np.round(y * 32767), -32768, 32767).astype("<i2").tobytes())


def clamp01(x):
    return max(0.0, min(1.0, x))


def smooth(a, b, x):
    u = clamp01((x - a) / (b - a))
    return u * u * (3 - 2 * u)


class Dayaniklilik:
    # FirstPersonController yorgunluk kopyasi (7 sn bosalir, 11 sn dolar, 0.8 sn bekler, 0.35'te yorgunluk biter)
    def __init__(s):
        s.D, s.Y, s.son = 1.0, False, -10.0

    def adim(s, t, dt, harcar):
        if harcar:
            s.son = t
            s.D -= dt / 7.0
            if s.D <= 0:
                s.D, s.Y = 0.0, True
        elif t >= s.son + 0.8:
            s.D = min(1.0, s.D + dt / 11.0)
            if s.Y and s.D >= 0.35:
                s.Y = False


class Model:
    # NefesModeli (sentez belgesi 2.2) kopyasi
    def __init__(m):
        m.I, m.B, m.M, m.E, m.tepeB, m.A, m.Ahedef = 0.04, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0
        m.D0, m.Y0, m.sonKosu, m.kosu = 1.0, False, -99.0, False

    def adim(m, saat, dt, D, Y, kosuyor, hareket):
        dD = D - m.D0
        m.D0 = D
        harcar = dD < 0 and dD > -0.05
        m.kosu = kosuyor or harcar
        if m.kosu:
            m.sonKosu = saat
        if harcar:
            m.B += 0.075 * (0.5 + (1 - D)) * dt
        else:
            m.B -= m.B / ((13.0 if hareket > 0.3 else 10.0) * (1 + 0.8 * m.M)) * dt
        if Y and not m.Y0 and dD >= -0.05:
            m.B += 0.35
            m.M += 0.35
        m.Y0 = Y
        m.M -= m.M / 90.0 * dt
        m.E -= m.E / 2.0 * dt
        m.B, m.M, m.E = clamp01(m.B), clamp01(m.M), min(0.5, max(0.0, m.E))
        m.tepeB = max(m.tepeB, m.B)
        Tact = (0.50 + 0.40 * (1 - D)) if m.kosu else ((0.14 + 0.08 * hareket) if hareket > 0.3 else 0.04)
        Trec = clamp01(1.15 * (1 - D) * (0.55 + 0.45 * m.B) + 0.30 * m.B * m.M)
        T = max(Tact, Trec) + m.E
        if Y:
            T = max(T, 0.92)
        T = clamp01(T)
        m.I += (T - m.I) * (1 - math.exp(-dt / (0.8 if T > m.I else 2.0)))
        topar = m.tepeB >= 0.45 and not m.kosu and not Y
        if m.I >= 0.45 or Y or topar:
            m.Ahedef = 1.0
        elif m.I <= 0.34:
            m.Ahedef = 0.0
        m.A += (m.Ahedef - m.A) * (1 - math.exp(-dt / (0.8 if m.Ahedef > m.A else 2.5)))
        return topar

    def rahatlama_hakki(m, saat, D, Y, sonRah, sonIc):
        return (m.tepeB >= 0.45 and D >= 0.95 and m.B <= 0.40 and not m.kosu and saat - m.sonKosu >= 1.0 and not Y
                and m.I < 0.45 and saat - sonRah > 20.0 and saat - sonIc > 6.0)

    def rahatla(m):
        m.I = min(m.I, 0.25)
        m.tepeB = 0.0
        m.B = max(0.0, m.B - 0.12)


class Ritim:
    # serbest ve adima kilitli ritim, klip secimi (sentez belgesi 3)
    def __init__(s, tablo, rnd):
        s.tab, s.rnd = tablo, rnd
        s.kova = {}
        for ad, r in tablo.items():
            s.kova.setdefault(r["kova"], []).append(ad)
        s.kullanim = {}
        s.son_kova = {}
        s.olay = []
        s.faz, s.faz_son, s.cek_son = "Bos", 0.4, -1.0
        s.perde = 1.0
        s.tOut, s.tPause = 1.0, 0.3
        s.adimSayac, s.N, s.kenet_once = 0, 8, False
        s.yakalaSayac, s.enUzun, s.kalkis, s.burun, s.burun_ver = 99, False, False, False, False
        s.armed, s.sonRah, s.sonIc, s.ozel_bitis = False, -99.0, -99.0, 0.0

    def cek(s, ad):
        r = s.tab[ad]
        return r["son10"] - r["on"]

    def sec(s, kova, slot, tercih=None):
        L = s.kova[kova]
        aday = [a for a in L if 0.55 * slot <= s.cek(a) <= slot + 0.06] if slot else list(L)
        if not aday:
            aday = [min(L, key=lambda a: abs(s.cek(a) - slot))]
        son = s.son_kova.get(kova, [])
        if len(aday) > 2:
            aday = [a for a in aday if a not in son[-2:]] or aday
        if tercih == "EnUzun":
            a = max(aday, key=s.cek)
        else:
            if tercih == "Uzun":
                aday = [a for a in aday if s.cek(a) >= 0.6 * slot] or aday
            a = min(aday, key=lambda z: s.kullanim.get(z, -1e9)) if s.rnd.random() < 0.6 else s.rnd.choice(aday)
        s.son_kova.setdefault(kova, []).append(a)
        return a

    def cal(s, t, ad, ses, perde, tur, durum):
        s.kullanim[s.tab[ad]["ad"]] = t
        s.olay.append((t, ad, min(ses, 0.40), perde, tur, durum))
        s.cek_son = t + s.tab[ad]["son10"] / perde
        return s.cek(ad) / perde


def ses_duzeyi(I, D, durum, ice):
    v = 0.05 + 0.295 * I ** 1.1
    if durum == "Toparlanma":
        v += 0.10 * (1 - clamp01((D - 0.35) / 0.45))
    if durum == "Tukenme":
        v *= 1.08
    v = min(v, 0.345)
    return v * (0.80 if ice else 1.0)


def simule(senaryo, T, tablo, tohum):
    rnd = random.Random(tohum)
    st, m, R = Dayaniklilik(), Model(), Ritim(tablo, rnd)
    t, prevY, prevKos, tY, seviye3 = 0.0, False, False, None, False
    stepPh, adimAraligi, sonAdim, adimSay = 0.0, None, -9.0, 0
    adimlar, satir = [], []
    while t < T:
        istek, har = senaryo(t, st)
        kos = istek and not st.Y and st.D > 0 and har > 0.9
        st.adim(t, DT, kos)
        topar = m.adim(t, DT, st.D, st.Y, kos, har)
        yeniY, bitY = st.Y and not prevY, prevY and not st.Y
        if yeniY and tY is None:
            tY = t
        prevY = st.Y
        adimda = False
        if har > 0.3:
            yk = 1.0 if (st.Y or (tY is not None and t - tY < 5.9)) else 0.0
            stepPh += DT * 2 * (1.95 if kos else 1.45) * (1 - 0.14 * yk)
            if stepPh >= 1:
                stepPh -= 1
                adimda = True
                adimSay += 1
                ara = t - sonAdim
                if ara < 1.0:
                    adimAraligi = ara if adimAraligi is None else 0.5 * adimAraligi + 0.5 * ara
                sonAdim = t
                adimlar.append((t, kos))
        durum = "Tukenme" if st.Y else "Toparlanma" if topar else "Kosu" if m.kosu else "Yuruyus" if har > 0.3 else "Sakin"
        I = m.I
        if I >= 0.68:
            seviye3 = True
        elif I < 0.62:
            seviye3 = False
        sev = 3 if (st.Y or seviye3) else (2 if m.A >= 0.5 else 1)
        if R.kalkis:
            sev = max(sev, 2)
        if R.burun:
            sev = 1                 # rahatlamadan sonraki ilk nefes burundan (N7)
        if not R.armed and R.faz != "Ozel" and m.rahatlama_hakki(t, st.D, st.Y, R.sonRah, R.sonIc):
            R.armed = True
        bitti = R.cek_son - t <= 0.06
        P = 60.0 / (14 + 44 * I)

        def al_baslat(slot_in, slot_out, tPause):
            R.perde = rnd.uniform(0.97, 1.03)
            tercih = "EnUzun" if R.enUzun else ("Uzun" if durum == "Sakin" else None)
            R.enUzun = False
            kv = "l%d_al" % sev
            if durum == "Tukenme":
                # takilan nefes: sayac her ic cekiste azalir, yer varsa (>= 0.38 sn) yakala calar
                R.yakalaSayac -= 1
                if R.yakalaSayac <= 0 and slot_in >= 0.38:
                    R.yakalaSayac = rnd.randint(4, 7)
                    kv = "yakala"
            ad = R.sec(kv, slot_in, tercih)
            v = ses_duzeyi(I, st.D, durum, True) * 10 ** (rnd.uniform(-1.5, 1.5) / 20)
            c = R.cal(t, ad, v, R.perde, "Al", durum)
            R.faz, R.faz_son = "Al", t + max(slot_in, c - 0.06)
            R.tOut, R.tPause = slot_out, tPause
            R.kalkis = False
            R.burun_ver = R.burun
            R.burun = False

        def ver_baslat(slot):
            ad = R.sec("l%d_ver" % (1 if R.burun_ver else sev), slot)
            R.burun_ver = False
            v = ses_duzeyi(I, st.D, durum, False) * 10 ** (rnd.uniform(-1.5, 1.5) / 20)
            c = R.cal(t, ad, v, R.perde, "Ver", durum)
            R.faz, R.faz_son = "Ver", t + max(slot, c - 0.06)

        def rahatla_baslat():
            ad = R.sec("rahatlama", 0)
            R.cal(t, ad, 0.20, 1.0, "Ozel", durum)
            R.faz, R.ozel_bitis, R.armed = "Ozel", t + tablo[ad]["son10"] + 0.6, False

        def serbest_al():
            j = {"Tukenme": 0.15}.get(durum, 0.08)
            Pc = P * (1 + rnd.uniform(-j, j))
            pf = 0.22 * (1 - smooth(0.10, 0.40, I))
            q = 0.40 + 0.08 * I
            al_baslat(q * Pc * (1 - pf), (1 - q) * Pc * (1 - pf), Pc * pf)

        kenet = ((durum in ("Yuruyus", "Kosu") or (durum in ("Toparlanma", "Tukenme") and har > 0.3)) and adimSay >= 2
                 and adimAraligi is not None and t - sonAdim < 1.5 * adimAraligi + 0.1)
        N = R.N
        nIn = {3: 1, 4: 2, 6: 3, 8: 3}[N]
        if yeniY:
            # tukenis: HUD karti acildigi karede derin yutkunma, sonra serbest tukenme verisi
            R.perde = 1.0
            ad = R.sec("tukenis", 0)
            c = R.cal(t, ad, 0.34, 1.0, "Al", "Tukenme")
            Pc = P * (1 + rnd.uniform(-0.15, 0.15))
            R.faz, R.faz_son, R.tOut, R.tPause = "Al", t + c, 0.6 * Pc, 0.0
            R.yakalaSayac = rnd.choice([2, 3, 4])
        elif bitY:
            R.enUzun = True
        if kos and not prevKos and R.faz in ("Ver", "Bekle") and R.faz_son - t > 0.35:
            R.faz, R.adimSayac, R.kalkis = "Bekle", N, True
        prevKos = kos
        if yeniY:
            pass
        elif R.faz == "Ozel":
            if t >= R.ozel_bitis:
                m.rahatla()
                R.sonRah = R.sonIc = t
                R.faz, R.faz_son = "Bekle", t + rnd.uniform(0.15, 0.30)
                R.burun = True
        elif kenet:
            if not R.kenet_once:
                R.adimSayac = 0 if R.faz == "Al" else nIn
            if adimda:
                R.adimSayac += 1
                if R.faz == "Al" and R.adimSayac >= nIn and bitti:
                    ver_baslat((N - nIn) * adimAraligi)
                elif R.faz in ("Ver", "Bekle", "Bos") and R.adimSayac >= N and bitti:
                    if R.armed:
                        rahatla_baslat()
                    else:
                        secenek = [3, 4] if durum == "Tukenme" else [6, 8] if durum == "Yuruyus" else [4, 6, 8]
                        en = min(secenek, key=lambda n: abs(n * adimAraligi - P))
                        if N not in secenek or abs(en * adimAraligi - P) < 0.88 * abs(N * adimAraligi - P):
                            R.N = N = en
                        nIn = {3: 1, 4: 2, 6: 3, 8: 3}[N]
                        al_baslat(nIn * adimAraligi, (N - nIn) * adimAraligi, 0.0)
                        R.adimSayac = 0
        else:
            if R.faz == "Al" and t >= R.faz_son and bitti:
                if R.armed:
                    rahatla_baslat()
                else:
                    ver_baslat(R.tOut)
            elif R.faz == "Ver" and t >= R.faz_son and bitti:
                if R.tPause > 0.05:
                    R.faz, R.faz_son = "Bekle", t + R.tPause
                elif R.armed:
                    rahatla_baslat()
                else:
                    serbest_al()
            elif R.faz in ("Bekle", "Bos") and t >= R.faz_son and bitti:
                if R.armed:
                    rahatla_baslat()
                else:
                    serbest_al()
        R.kenet_once = kenet
        satir.append((t, st.D, st.Y, m.I, m.B, m.M, m.A, durum))
        t += DT
    return dict(olay=R.olay, adim=adimlar, satir=satir, tY=tY)


def isle(x, perde):
    if abs(perde - 1) < 1e-4:
        return x
    n = int(len(x) / perde)
    return np.interp(np.arange(n) * perde, np.arange(len(x)), x)


def koy(buf, x, t, g):
    i = int(round(t * SR))
    if i < 0:
        x, i = x[-i:], 0
    j = min(len(buf), i + len(x))
    if j > i:
        buf[i:j] += x[:j - i] * g


def isle_dizi(sim, bas, sure, klip, adim_klip, rnd):
    nefes, ayak = np.zeros(int(sure * SR)), np.zeros(int(sure * SR))
    for t, ad, v, p, tur, durum in sim["olay"]:
        if bas - 4 <= t < bas + sure:
            koy(nefes, isle(klip[ad], p), t - bas, v)
    # adim karesinde nefes kisilir (kosu 0.84 / yuruyus 0.89, 0.02 sn tut, 0.12 sn birak)
    n = int(sure / DT) + 2
    kis = np.ones(n)
    for t, kosu in sim["adim"]:
        if not (bas <= t < bas + sure):
            continue
        k = int((t - bas) / DT)
        taban = 0.84 if kosu else 0.89
        for i in range(k, min(n, k + 8)):
            dt_ = i * DT - (t - bas)
            g = taban if dt_ <= 0.02 else min(1.0, taban + (1 - taban) * (dt_ - 0.02) / 0.12)
            kis[i] = min(kis[i], g)
    son_i = -1
    for t, kosu in sim["adim"]:
        if not (bas <= t < bas + sure) or not adim_klip:
            continue
        i = rnd.randrange(len(adim_klip))
        if i == son_i and len(adim_klip) > 1:
            i = (i + 1) % len(adim_klip)
        son_i = i
        koy(ayak, isle(adim_klip[i], rnd.uniform(0.92, 1.08)), t - bas, 0.5 * (1.0 if kosu else 0.8) * rnd.uniform(0.85, 1.0))
    kis_ornek = np.interp(np.arange(len(nefes)) / SR, np.arange(n) * DT, kis)
    return nefes * kis_ornek + ayak


def pencere_bpm(olay, a, b, t0):
    # NefesTest tanimi: penceredeki her ic cekisin bir sonrakine olan suresinden 60/sure ortalamasi
    al = [t for t, ad, v, p, tur, d in olay if tur in ("Al", "Ozel")]
    h = [60.0 / (al[i + 1] - al[i]) for i in range(len(al) - 1) if a <= al[i] - t0 < b]
    return float(np.mean(h)) if h else None


def main():
    if len(sys.argv) < 3:
        print("kullanim: python -I nefes_dizi.py <hedef kok> <rapor> [adim kok]")
        return 2
    kok, rapor = os.path.abspath(sys.argv[1]), os.path.abspath(sys.argv[2])
    adim_kok = os.path.abspath(sys.argv[3]) if len(sys.argv) > 3 else kok
    cikti = os.path.join(rapor, "dinleme")
    if "\\assets\\" in (cikti.lower() + "\\") or "/assets/" in (cikti.lower() + "/"):
        print("dinleme paketi Assets altina yazilmaz: " + cikti)
        return 2
    os.makedirs(cikti, exist_ok=True)
    klasor = os.path.join(kok, "Assets", "Resources", "Nefes")
    tablo = {}
    satirlar = open(os.path.join(klasor, "nefes_tablo.txt"), encoding="utf-8").read().split("\n")
    for s in satirlar[1:]:
        if not s.strip():
            continue
        c = s.split("\t")
        tablo[c[0]] = dict(ad=c[0], kova=c[1], uzunluk=float(c[2]), on=float(c[3]), tepe=float(c[4]), son10=float(c[5]),
                           ver=float(c[6]), ikinci=float(c[7]))
    klip = {ad: wav_oku(os.path.join(klasor, ad + ".wav")) for ad in tablo}
    adim_klasor = os.path.join(adim_kok, "Assets", "Standard Assets", "Characters", "FirstPersonCharacter", "Audio")
    adim_klip = [wav_oku(os.path.join(adim_klasor, "Footstep0%d.wav" % i)) for i in range(1, 5)
                 if os.path.exists(os.path.join(adim_klasor, "Footstep0%d.wav" % i))]
    rapor_satir = ["12.12 nefes dinleme paketi (nefes_dizi.py). SES DINLENMEDI. adim sesi: %d klip (%s)" % (len(adim_klip), adim_klasor)]

    # kova seritleri
    kovalar = {}
    for ad, r in tablo.items():
        kovalar.setdefault(r["kova"], []).append(ad)
    for k, L in kovalar.items():
        bos = np.zeros(int(0.3 * SR))
        wav_yaz(os.path.join(cikti, "serit_%s.wav" % k), np.concatenate(sum([[bos, klip[a]] for a in L], []) + [bos]))
    rapor_satir.append("serit: %d kova" % len(kovalar))

    # 1) tukenme -> toparlanma (1. sn'de kosu baslar, yorgun olunca durur)
    def kos_dur(t, st, _d={"bitti": False}):
        if st.Y:
            _d["bitti"] = True
        return (t >= 1.0 and not _d["bitti"], 1.0 if (t >= 1.0 and not _d["bitti"]) else 0.0)
    s1 = simule(kos_dur, 32.0, tablo, 1)
    tY = s1["tY"]
    bas1 = tY - 0.5
    y1 = isle_dizi(s1, bas1, 20.0, klip, adim_klip, random.Random(11))
    # 2) yuruyus 3.4 sn (N=8) -> kosu 6.9 sn (yorulmadan; N=6, sonra N=4) -> dur
    s2 = simule(lambda t, st: (3.4 <= t < 10.3, 1.0 if t < 10.3 else 0.0), 12.0, tablo, 2)
    y2 = isle_dizi(s2, 0.0, 12.0, klip, adim_klip, random.Random(12))
    tepe = max(np.abs(y1).max(), np.abs(y2).max(), 1e-9)
    g = 10 ** (-3 / 20) / tepe
    wav_yaz(os.path.join(cikti, "dizi_toparlanma.wav"), y1 * g)
    wav_yaz(os.path.join(cikti, "dizi_kosu.wav"), y2 * g)
    rapor_satir.append("karisim kazanci (iki dizide ayni, oyundaki goreli duzey korunur): %+.1f dB" % (20 * math.log10(g)))

    for ad_, s, b, sure in (("dizi_toparlanma", s1, bas1, 20.0), ("dizi_kosu", s2, 0.0, 12.0)):
        rapor_satir.append("")
        rapor_satir.append("== %s.wav (dosya 0 = benzetim %.2f sn%s)" % (ad_, b, (", yorgunluk %.2f sn" % s["tY"]) if s["tY"] else ""))
        for t, a, v, p, tur, d in s["olay"]:
            if b <= t < b + sure:
                rapor_satir.append("  %6.2f  %-20s %-4s ses %.3f perde %.3f  %s" % (t - b, a, tur, v, p, d))
        rapor_satir.append("  adim sayisi %d" % sum(1 for t, k in s["adim"] if b <= t < b + sure))
    rapor_satir.append("")
    rapor_satir.append("toparlanma pencereleri (yorgunluga gore sn, nefes/dk): " + ", ".join(
        "[%g,%g) %s" % (a, b_, ("%.1f" % v) if v else "-") for a, b_ in ((0.5, 4.65), (4.65, 6.5), (6.5, 8), (8, 9.5), (9.5, 11.25), (15, 20))
        for v in [pencere_bpm(s1["olay"], a, b_, tY)]))
    rah = [t - tY for t, a, v, p, tur, d in s1["olay"] if tur == "Ozel" and a.startswith("nefes_rahatlama")]
    yak = [t - tY for t, a, v, p, tur, d in s1["olay"] if a.startswith("nefes_yakala")]
    rapor_satir.append("rahatlama (yorgunluga gore): %s; yakala: %s" % (["%.2f" % v for v in rah], ["%.2f" % v for v in yak]))
    with open(os.path.join(cikti, "dizi_olay.txt"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(rapor_satir) + "\n")
    print("\n".join(rapor_satir[:3] + rapor_satir[-2:]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
