# 12.12 oyuncu nefesi: NefesModeli.cs'in Python esi (I, B, M, E, A, TepeB) + sade ritim zamanlayicisi; N17 tekrar oynatma tablosunu yazar.
# Kullanim:
#   python -I nefes_ref.py                -> bu klasore n17_girdi.csv / n17_beklenen.csv yazar, ozet basar
#   python -I nefes_ref.py <klasor>       -> CSV'leri o klasore yazar
#   python -I nefes_ref.py -ozet          -> yalniz tasarim ozetini (yay, hizlar, rahatlama anlari) basar
# Ses yok, Unity yok; yalniz standart kutuphane (numpy varsa float32 sapma denetimi de yapilir). SES DINLENMEDI.
import csv, math, os, random, sys

DT = 1 / 30.0


def clamp01(x): return max(0.0, min(1.0, x))


def smooth(a, b, x):
    u = clamp01((x - a) / (b - a)); return u * u * (3 - 2 * u)


class Stamina:  # FirstPersonController.YorgunlukGuncelle esi (7 / 11 / 0.8 / 0.35)
    def __init__(s): s.D = 1.0; s.Y = False; s.son = -10.0

    def step(s, t, dt, harcar):
        if harcar:
            s.son = t; s.D -= dt / 7.0
            if s.D <= 0: s.D = 0.0; s.Y = True
        elif t >= s.son + 0.8:
            s.D = min(1.0, s.D + dt / 11.0)
            if s.Y and s.D >= 0.35: s.Y = False


class Model:  # == NefesModeli.cs (saf, belirlenimci); sira ve sabitler birebir
    def __init__(m):
        m.I = 0.04; m.B = 0.0; m.M = 0.0; m.E = 0.0; m.tepeB = 0.0; m.A = 0.0; m.Ahedef = 0.0
        m.D0 = 1.0; m.Y0 = False; m.sonKosu = -99.0; m.kosu = False; m.kukremeYorgunu = False

    def ekle(m, dE, dB, dM=0.0):
        m.E = min(0.5, max(0.0, m.E + dE)); m.B = clamp01(m.B + dB); m.M = clamp01(m.M + dM)

    def esitle(m, D, Y):
        m.D0 = D; m.Y0 = Y

    def adim(m, saat, dt, D, Y, kosuyor, hareket, F=0.0, S=0.0, onarim=False, taban=0.0, yakin=False, korkuDurum=False):
        dD = D - m.D0; m.D0 = D
        harcar = (dD < 0) and (dD > -0.05)
        m.kosu = kosuyor or harcar
        if m.kosu: m.sonKosu = saat
        if harcar: m.B += 0.075 * (0.5 + (1 - D)) * dt
        else:
            tb = 13.0 if hareket > 0.3 else 10.0
            m.B -= m.B / (tb * (1 + 0.8 * m.M)) * dt
        if Y and not m.Y0:
            if dD < -0.05: m.kukremeYorgunu = True   # kukreme nefesi kesti: borcu kukreme yazar, hirilti yok
            else: m.B += 0.35; m.M += 0.35
        if not Y: m.kukremeYorgunu = False
        m.Y0 = Y
        m.M -= m.M / 90.0 * dt
        m.E -= m.E / 2.0 * dt
        m.B = clamp01(m.B); m.M = clamp01(m.M); m.E = min(0.5, max(0.0, m.E))
        m.tepeB = max(m.tepeB, m.B)
        Tact = (0.50 + 0.45 * (1 - D)) if m.kosu else ((0.14 + 0.08 * hareket) if hareket > 0.3 else 0.04)
        if onarim: Tact = max(Tact, 0.30)
        Trec = clamp01(1.15 * (1 - D) * (0.55 + 0.45 * m.B) + 0.30 * m.B * m.M)
        T = max(Tact, Trec) + m.E + 0.12 * S
        if Y: T = max(T, 0.92)
        T = clamp01(max(T, taban))
        tau = 0.8 if T > m.I else 2.0
        m.I += (T - m.I) * (1 - math.exp(-dt / tau))
        topar = m.tepeB >= 0.45 and not m.kosu and not Y
        if m.I >= 0.45 or F >= 0.35 or Y or topar or korkuDurum or S > 0.5: m.Ahedef = 1.0
        elif m.I <= 0.34 and F < 0.20: m.Ahedef = 0.0
        if yakin and m.I < 0.75 and not Y and not korkuDurum: m.Ahedef = 0.0
        ta = 0.8 if m.Ahedef > m.A else 2.5
        m.A += (m.Ahedef - m.A) * (1 - math.exp(-dt / ta))
        return topar

    def rahatlama_hakki(m, saat, D, Y, sonRah, sonIc, vurusVar=False):
        return (m.tepeB >= 0.45 and D >= 0.95 and m.B <= 0.40 and not m.kosu and saat - m.sonKosu >= 1.0 and not Y
                and m.I < 0.45 and saat - sonRah > 20.0 and saat - sonIc > 6.0 and not vurusVar)

    def rahatla(m):
        m.I = min(m.I, 0.25); m.tepeB = 0.0; m.B = max(0.0, m.B - 0.12)


def bpm(I): return 14 + 44 * I


# 14.12 oran karari (OyuncuNefesi.OranKarari ile ayni): en yakin oran (liste sirasinda ilk); hizlanirken beklemez, yavaslarken 0.88 payla doner
def oran_sec(N, secenek, stepInt, P):
    best = min(secenek, key=lambda n: abs(n * stepInt - P))
    esik = 1.0 if best < N else 0.88
    if N not in secenek or abs(best * stepInt - P) < esik * abs(N * stepInt - P): return best
    return N


# NefesTest'in yazdigi oran_karar.csv (N, secenek, a, P, C# karari) satir satir python'la karsilastirilir (float32 sinirinda esitlikler ayrica sayilir)
def oran_karsilastir(yol):
    import struct
    f32 = lambda x: struct.unpack('f', struct.pack('f', x))[0]
    n = fark = sinir = 0
    ornek = []
    for r in csv.DictReader(open(yol, encoding='utf-8-sig')):
        N, a, P, cs = int(r['N']), float(r['a']), float(r['P']), int(r['karar'])
        sec = [int(x) for x in r['secenek'].split(';')]
        py = oran_sec(N, sec, a, P)
        n += 1
        if py != cs:
            # float32'de hata farki 1e-6 icindeyse esik ustu / alti sinir durumu
            hb = min(abs(f32(k * a) - P) for k in sec)
            esitlik = any(abs(abs(k * a - P) - e * abs(N * a - P)) < 2e-6 for k in sec for e in (1.0, 0.88))
            if esitlik: sinir += 1
            else:
                fark += 1
                if len(ornek) < 5: ornek.append((N, sec, a, P, cs, py))
    print('oran karari: %d satir, fark %d, float32 sinir esitligi %d, ornek %s' % (n, fark, sinir, ornek))
    return fark


def genlik_hedef(m, D, Y, topar):
    if Y: return 1.0
    d = clamp01((m.I - 0.06) / 0.86)
    if topar: d += 0.30 * (1 - clamp01((D - 0.35) / 0.45))
    return clamp01(d)


def run(scn, T=40.0, seed=1, kayit=None):
    # kayit (liste) verilirse her karenin model girdisi ve rahatlama bayragi oraya yazilir (N17)
    st = Stamina(); m = Model(); rng = random.Random(seed)
    t = 0.0; G = 0.0
    nextAl = 0.4; onsets = []; events = []; tY = None
    faz = 'Bos'; stepPh = 0.0; stepInt = None; N = 8; sayac = 0; sonRah = -99.0; sonIc = -99.0
    armed = False; rows = []; prevY = False; kare = 0
    while t < T:
        sprintReq, har = scn(t, st)
        kos = sprintReq and not st.Y and st.D > 0 and har > 0.9
        st.step(t, DT, kos)
        if st.Y and not prevY: events.append((t, 'tukenis'))
        if st.Y and tY is None: tY = t
        prevY = st.Y
        girdi = dict(kare=kare, saat=t, dt=DT, D=st.D, Y=st.Y, kosuyor=kos, hareket=har, F=0.0, S=0.0, onarim=False,
                     taban=0.0, yakin=False, korkuDurum=False, dE=0.0, dB=0.0, dM=0.0, rahatla=False)
        topar = m.adim(t, DT, st.D, st.Y, kos, har)
        G += max(-1.2 * DT, min(1.2 * DT, genlik_hedef(m, st.D, st.Y, topar) - G))
        if not armed and m.rahatlama_hakki(t, st.D, st.Y, sonRah, sonIc): armed = True
        adimda = False
        if har > 0.3:
            yk = 1.0 if (st.Y or (tY is not None and t - tY < 5.9)) else 0.0
            fr = (1.95 if kos else 1.45) * (1 - 0.14 * yk)
            stepPh += DT * 2 * fr
            if stepPh >= 1: stepPh -= 1; stepInt = 1 / (2 * fr); adimda = True
        kenet = har > 0.3 and stepInt is not None
        if st.Y: durum = 'Tukenme'
        elif topar: durum = 'Toparlanma'
        elif m.kosu: durum = 'Kosu'
        elif har > 0.3: durum = 'Yuruyus'
        else: durum = 'Sakin'
        I = m.I
        P = 60 / bpm(I)
        if kenet:
            if durum == 'Tukenme': secenek = [3, 4]
            elif durum == 'Yuruyus': secenek = [6, 8]
            else: secenek = [4, 6, 8]
            if adimda:
                sayac += 1
                if faz == 'Al' and sayac >= (1 if N == 3 else 2 if N == 4 else 3):
                    faz = 'Ver'
                    if armed:
                        armed = False; sonRah = t; sonIc = t; m.rahatla(); girdi['rahatla'] = True; events.append((t, 'rahatlama'))
                elif faz in ('Ver', 'Bos') and sayac >= N:
                    N = oran_sec(N, secenek, stepInt, P)
                    sayac = 0; faz = 'Al'; onsets.append((t, 60 / (N * stepInt), N, durum, I, m.A, G, m.B))
        else:
            if t >= nextAl:
                j = {'Tukenme': 0.15, 'Korku': 0.20}.get(durum, 0.08)
                Pc = P * (1 + rng.uniform(-j, j))
                if armed:
                    armed = False; sonRah = t; sonIc = t; m.rahatla(); girdi['rahatla'] = True; events.append((t, 'rahatlama')); Pc = max(Pc, 3.4)
                onsets.append((t, 60 / Pc, 0, durum, I, m.A, G, m.B))
                nextAl = t + Pc; faz = 'Al'
        rows.append((t, st.D, st.Y, m.I, m.B, m.M, m.A, G, durum, m.tepeB, topar))
        if kayit is not None: kayit.append(girdi)
        t += DT; kare += 1
    return dict(st=st, m=m, on=onsets, ev=events, tY=tY, rows=rows)


def at(rows, tt):
    return min(rows, key=lambda r: abs(r[0] - tt))


def sprint_then(mode, start=1.0):
    s = {'d': False}

    def f(t, st):
        if st.Y: s['d'] = True
        if t >= start and not s['d']: return (True, 1.0)
        return (False, 1.0 if mode == 'walk' else 0.0)
    return f


def partial(d):
    return lambda t, st: ((True, 1.0) if 1 <= t < 1 + d else (False, 0.0))


def repeat3():
    s = {'n': 0, 'run': True}

    def f(t, st):
        if t < 1: return (False, 0.0)
        if s['run']:
            if st.Y: s['run'] = False; s['n'] += 1
            return (True, 1.0)
        if st.D >= 0.999 and s['n'] < 3: s['run'] = True; return (True, 1.0)
        return (False, 0.0)
    return f


def hareket_test():  # HareketHisTest esi: 3.8 sn yuru, 3.3 sn kos, dur
    return lambda t, st: ((False, 1.0) if t < 3.8 else (True, 1.0) if t < 7.1 else (False, 0.0))


def win_bpm(r, a, b, t0):
    sel = [o for o in r['on'] if a <= o[0] - t0 < b]
    if len(sel) < 1: return None, 0
    return round(sum(o[1] for o in sel) / len(sel), 1), len(sel)


# ---------------------------------------------------------------- N17
GIRDI_SUTUN = ["kare", "saat", "dt", "D", "Y", "kosuyor", "hareket", "F", "S", "onarim", "taban", "yakin", "korkuDurum",
               "dE", "dB", "dM", "rahatla"]
BEKLENEN_SUTUN = ["kare", "saat", "I", "B", "M", "A", "TepeB", "Toparlanma"]


def bicim(v):
    if isinstance(v, bool): return "1" if v else "0"
    if isinstance(v, int): return str(v)
    # 10 anlamli basamak: tukenme karesindeki 2e-15'lik D artigi da korunur (yoksa o karede harcama sayilmaz)
    return "%.10g" % v


def oku_girdi(yol):
    with open(yol, encoding="utf-8", newline="") as f:
        r = csv.DictReader(f)
        out = []
        for s in r:
            d = {}
            for k in GIRDI_SUTUN:
                if k == "kare": d[k] = int(s[k])
                elif k in ("Y", "kosuyor", "onarim", "yakin", "korkuDurum", "rahatla"): d[k] = s[k] == "1"
                else: d[k] = float(s[k])
            out.append(d)
        return out


def oynat(girdiler):
    # NefesTest'in yapacagi: her karede dE/dB/dM -> Ekle, sonra Adim, rahatla=1 ise Rahatla; sonra degerleri oku
    m = Model(); sonuc = []
    for g in girdiler:
        if g["dE"] != 0 or g["dB"] != 0 or g["dM"] != 0: m.ekle(g["dE"], g["dB"], g["dM"])
        topar = m.adim(g["saat"], g["dt"], g["D"], g["Y"], g["kosuyor"], g["hareket"], g["F"], g["S"], g["onarim"],
                       g["taban"], g["yakin"], g["korkuDurum"])
        if g["rahatla"]: m.rahatla()
        sonuc.append(dict(kare=g["kare"], saat=g["saat"], I=m.I, B=m.B, M=m.M, A=m.A, TepeB=m.tepeB, Toparlanma=topar))
    return sonuc


def oynat_f32(girdiler):
    # C# float hesabina yakin: her islem float32'ye yuvarlanir (sapma tahmini)
    try:
        import numpy as np
    except ImportError:
        return None
    f = np.float32
    I, B, M, E, tep, A, Ah, D0, Y0 = f(0.04), f(0), f(0), f(0), f(0), f(0), f(0), f(1), False
    out = []
    for g in girdiler:
        dt, D = f(g["dt"]), f(g["D"])
        dD = f(D - D0); D0 = D
        harcar = dD < 0 and dD > f(-0.05)
        kosu = g["kosuyor"] or harcar
        if harcar: B = f(B + f(0.075) * (f(0.5) + (f(1) - D)) * dt)
        else:
            tb = f(13) if g["hareket"] > 0.3 else f(10)
            B = f(B - B / (tb * (f(1) + f(0.8) * M)) * dt)
        if g["Y"] and not Y0 and not dD < f(-0.05): B = f(B + f(0.35)); M = f(M + f(0.35))
        Y0 = g["Y"]
        M = f(M - M / f(90) * dt); E = f(E - E / f(2) * dt)
        B = f(min(f(1), max(f(0), B))); M = f(min(f(1), max(f(0), M))); E = f(min(f(0.5), max(f(0), E)))
        tep = max(tep, B)
        h = f(g["hareket"])
        Tact = f(f(0.5) + f(0.45) * (f(1) - D)) if kosu else (f(f(0.14) + f(0.08) * h) if h > 0.3 else f(0.04))
        Trec = f(min(f(1), max(f(0), f(1.15) * (f(1) - D) * (f(0.55) + f(0.45) * B) + f(0.3) * B * M)))
        T = f(max(Tact, Trec) + E)
        if g["Y"]: T = max(T, f(0.92))
        T = f(min(f(1), max(f(0), max(T, f(g["taban"])))))
        tau = f(0.8) if T > I else f(2.0)
        I = f(I + (T - I) * (f(1) - f(np.exp(f(-dt / tau)))))
        topar = tep >= f(0.45) and not kosu and not g["Y"]
        if I >= f(0.45) or g["Y"] or topar: Ah = f(1)
        elif I <= f(0.34): Ah = f(0)
        ta = f(0.8) if Ah > A else f(2.5)
        A = f(A + (Ah - A) * (f(1) - f(np.exp(f(-dt / ta)))))
        if g["rahatla"]: I = min(I, f(0.25)); tep = f(0); B = f(max(f(0), B - f(0.12)))
        out.append((float(I), float(B), float(M), float(A), float(tep)))
    return out


def n17_yaz(klasor):
    kayit = []
    r = run(sprint_then('stand'), 30.0, seed=1, kayit=kayit)
    gy = os.path.join(klasor, "n17_girdi.csv")
    with open(gy, "w", encoding="utf-8", newline="\n") as f:
        f.write(",".join(GIRDI_SUTUN) + "\n")
        for g in kayit: f.write(",".join(bicim(g[k]) for k in GIRDI_SUTUN) + "\n")
    # beklenen degerler yazilan (yuvarlanmis) girdiden yeniden oynatilarak bulunur
    girdiler = oku_girdi(gy)
    son = oynat(girdiler)
    by = os.path.join(klasor, "n17_beklenen.csv")
    with open(by, "w", encoding="utf-8", newline="\n") as f:
        f.write(",".join(BEKLENEN_SUTUN) + "\n")
        for s in son: f.write(",".join(bicim(s[k]) for k in BEKLENEN_SUTUN) + "\n")
    # ozgun kosuyla fark (yuvarlama), float32 sapmasi, belge degerleri
    fark = max(max(abs(a[3] - b["I"]), abs(a[4] - b["B"]), abs(a[5] - b["M"]), abs(a[6] - b["A"]), abs(a[9] - b["TepeB"]))
               for a, b in zip(r['rows'], son))
    print("N17: %d kare yazildi -> %s, %s" % (len(son), gy, by))
    print("  ozgun kosu ile yeniden oynatma farki: %.2e" % fark)
    f32 = oynat_f32(girdiler)
    if f32 is not None:
        s32 = max(max(abs(x[0] - b["I"]), abs(x[1] - b["B"]), abs(x[2] - b["M"]), abs(x[3] - b["A"]), abs(x[4] - b["TepeB"]))
                  for x, b in zip(f32, son))
        print("  float32 sapmasi (C# tahmini): %.2e (esik 2e-3)" % s32)
    tY = r['tY']
    print("  Yorgun kare saati %.4f; belge: I/B/M = 0.861/0.880/0.350 (0 sn), 0.936/0.610/0.332 (4.65), 0.451/0.432/0.317 (9), 0.247/0.361/0.309 (11.25)" % tY)
    for tt in (0.0, 4.65, 9.0, 11.25):
        b = min(son, key=lambda s: abs(s["saat"] - (tY + tt)))
        print("   %5.2f  I %.3f  B %.3f  M %.3f  A %.3f  TepeB %.3f" % (tt, b["I"], b["B"], b["M"], b["A"], b["TepeB"]))
    print("  rahatlama kareleri:", [g["kare"] for g in girdiler if g["rahatla"]])


def ozet():
    print('== bos 30 sn'); r = run(lambda t, s: (False, 0.0), 30)
    print('  bpm 6-30', win_bpm(r, 6, 30, 0)); print('  I', round(r['m'].I, 3))
    print('== yuru 30 sn'); r = run(lambda t, s: (False, 1.0), 30)
    print('  bpm 5-30', win_bpm(r, 5, 30, 0), 'N', sorted(set(o[2] for o in r['on'] if o[0] > 5)), 'I', round(r['m'].I, 3), 'A', round(r['m'].A, 2))
    for mode in ('stand', 'walk'):
        r = run(sprint_then(mode), 50); tY = r['tY']
        print('== kos->%s  tY=%.2f  olaylar' % (mode, tY), [(round(e[0] - tY, 2), e[1]) for e in r['ev']])
        for w in [(-7, -4.5), (-4.5, -2), (-2, 0), (0.5, 4.65), (4.65, 6.5), (6.5, 8), (8, 9.5), (9.5, 11.25), (12, 15), (15, 20), (20, 30)]:
            print('   [%5.2f,%5.2f) bpm' % w, win_bpm(r, w[0], w[1], tY), 'N', sorted(set(o[2] for o in r['on'] if w[0] <= o[0] - tY < w[1])))
        for tt in (0, 2.5, 4.65, 5.65, 7, 8, 9, 10, 11.25, 12, 14, 16, 20):
            row = at(r['rows'], tY + tt)
            print('   t=%5.2f D=%.3f Y=%d I=%.4f B=%.4f M=%.4f A=%.2f G=%.2f %s' % (tt, row[1], row[2], row[3], row[4], row[5], row[6], row[7], row[8]))
    for d in (2.5, 5.0, 6.5):
        r = run(partial(d), 30)
        print('== kismi %.1f sn: olaylar' % d, [(round(e[0] - 1 - d, 2), e[1]) for e in r['ev']], 'tepeB en cok', round(max(x[4] for x in r['rows']), 3))
        for w in [(0, 1), (1, 3), (3, 6), (8, 10), (12, 20)]:
            print('   durduktan sonra [%d,%d) bpm' % w, win_bpm(r, w[0], w[1], 1 + d))
    r = run(repeat3(), 120)
    g = [e[0] for e in r['ev'] if e[1] == 'tukenis']
    print('== 3 kez: tukenis', [round(x, 2) for x in g])
    t3 = g[-1]
    print('   3. sonrasi rahatlama:', [round(e[0] - t3, 2) for e in r['ev'] if e[1] == 'rahatlama' and e[0] > t3])
    print('   3. sonrasi bpm [7,9)', win_bpm(r, 7, 9, t3), ' M', round(at(r['rows'], t3 + 0.05)[5], 3), 'B', round(at(r['rows'], t3 + 0.05)[4], 3))
    r1 = run(sprint_then('stand'), 50)
    print('   tek bpm [7,9)', win_bpm(r1, 7, 9, r1['tY']))
    r = run(hareket_test(), 9.0)
    row = at(r['rows'], 7.1 + 46 / 30.0)
    print('== HareketHisTest esi, durus+46 kare: I=%.3f G=%.3f genlik=%.2f mm (sinir 6)' % (row[3], row[7], 2.5 * (1 + 1.6 * row[7])))
    print('   tohumlara gore rahatlama:', [round([e[0] for e in run(sprint_then("stand"), 40, seed=s)['ev'] if e[1] == 'rahatlama'][0]
                                                - run(sprint_then("stand"), 40, seed=s)['tY'], 2) for s in range(1, 9)])


if __name__ == '__main__':
    argv = sys.argv[1:]
    if argv and argv[0] == '-ozet':
        ozet()
    elif argv and argv[0] == '-oran':
        sys.exit(1 if oran_karsilastir(argv[1]) else 0)
    else:
        n17_yaz(os.path.abspath(argv[0]) if argv else os.path.dirname(os.path.abspath(__file__)))
