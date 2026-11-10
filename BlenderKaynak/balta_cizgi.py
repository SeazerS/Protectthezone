# Kara balta (3. bicim, S2 ekran goruntusune gore): bilezik, onde bilezigin onunden cikip yukari kivrilan ince hilal agiz (ucu geri
# kivrik pence), arkada asagi egik hancer diken, bilezigin ustunden tasan tahta bas, sapin tamami bez sargili. bpy yok: desen
# ureticisi ve Blender modeli ikisi de kullaniyor.
# Unity balta uzayi, metre: koken = sag elin kavradigi nokta, +y sap boyunca kafaya, +z agiz yonu, +-x yanaklar.
# Olcek referanstaki yumruktan okundu (yumruk ~10 cm = ekranin %26'si): bilezik 5.8 cm, el bilezik dibinin 12.5 cm altinda,
# agiz ucu sap eksenine gore ~4 cm onde / 11 cm yukarida (referans noktalarindan geri hesap). Ilk denemede bilezik 9.5 cm'di.
import math

KAFA_TABAN = 0.125                           # bilezigin dibi kavrama noktasinin bu kadar ustunde

# bilezik (sapi saran boru)
BILEZIK_Y = (KAFA_TABAN, KAFA_TABAN + 0.058)
BILEZIK_R = (0.0205, 0.0185)                # z, x yari eksen (dis)
BILEZIK_ORTA = (BILEZIK_Y[0] + BILEZIK_Y[1]) / 2
BILEZIK_BOY = BILEZIK_Y[1] - BILEZIK_Y[0]

# on agiz: dis kenar (bilenmis) bilezigin dibinden one cikar, karin yapip yukari kivrilir, uc geri kivrik; ic kenar bilezigin icinden
# gecip tepesinin onunden cikar, icbukey olarak uca gider (u alt uctan uca). y degerleri bilezik dibine gore.
_K = KAFA_TABAN
AGIZ_DIS_N = [(0.022, _K - 0.003), (0.047, _K + 0.004), (0.070, _K + 0.018), (0.084, _K + 0.043), (0.087, _K + 0.072), (0.081, _K + 0.101),
              (0.065, _K + 0.124), (0.042, _K + 0.142)]
AGIZ_IC_N = [(0.022, _K - 0.003), (0.009, _K + 0.019), (0.007, _K + 0.047), (0.028, _K + 0.061), (0.049, _K + 0.081), (0.058, _K + 0.103),
             (0.053, _K + 0.124), (0.042, _K + 0.142)]
AGIZ_KALIN = 0.0072                          # en kalin yer (bilezigin onu)
AGIZ_BILEY = 0.26                            # dis kenardan bu orana kadar bilenmis bant (v)

# arka diken: duz hancer, ust kenar bilenmis, uc geri ve asagi
DIKEN_UST_N = [(-0.016, _K + 0.047), (-0.043, _K + 0.024), (-0.070, _K - 0.006), (-0.095, _K - 0.043)]
DIKEN_ALT_N = [(-0.016, _K + 0.007), (-0.042, _K - 0.008), (-0.068, _K - 0.024), (-0.095, _K - 0.043)]
DIKEN_KALIN = 0.0077
DIKEN_BILEY = 0.30

# sap
SAP_ALT, SAP_UST = -0.170, BILEZIK_Y[1] + 0.027   # ust uc bilezigin 2.7 cm ustunde (tahta bas), dip yumrugun 17 cm altinda
SARGI = (-0.156, KAFA_TABAN - 0.003)          # acik gri bez sargi: bilezigin dibinden topuza kadar (referansta el bezin ustunde)
KAVRAMA = (-0.060, 0.060)                    # elin tuttugu yer (bilgi icin; ayri deri yok)
TOPUZ = (-0.184, -0.162)

_SAP_KESIT = [(-0.170, 0.0165, 0.0138), (-0.140, 0.0152, 0.0126), (-0.090, 0.0146, 0.0118), (-0.030, 0.0143, 0.0115),
              (0.040, 0.0142, 0.0113), (0.085, 0.0146, 0.0117), (0.110, 0.0155, 0.0127), (BILEZIK_Y[0], 0.0160, 0.0135),
              (BILEZIK_Y[1], 0.0170, 0.0148), (SAP_UST, 0.0170, 0.0148)]

# dovme deseni / desen dokusunun kapladigi yan gorunus bolgesi (z0, z1, y0, y1): kafanin tamami
DESEN_BOLGE = (-0.110, 0.110, _K - 0.050, _K + 0.170)


def _catmull(p, n=200):
    """noktalardan gecen yumusak egri, sonra yay uzunluguna gore esit aralikli n+1 nokta."""
    yogun = []
    q = [p[0]] + list(p) + [p[-1]]
    for i in range(1, len(q) - 2):
        p0, p1, p2, p3 = q[i - 1], q[i], q[i + 1], q[i + 2]
        for k in range(40):
            t = k / 40
            t2, t3 = t * t, t * t * t
            yogun.append(tuple(0.5 * (2 * p1[j] + (-p0[j] + p2[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t2 +
                                      (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * t3) for j in range(2)))
    yogun.append(p[-1])
    uz = [0.0]
    for a, b in zip(yogun[:-1], yogun[1:]):
        uz.append(uz[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    out, j = [], 0
    for i in range(n + 1):
        hedef = uz[-1] * i / n
        while j < len(uz) - 2 and uz[j + 1] < hedef:
            j += 1
        k = (hedef - uz[j]) / max(1e-12, uz[j + 1] - uz[j])
        a, b = yogun[j], yogun[j + 1]
        out.append((a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k))
    return out


_AD = _catmull(AGIZ_DIS_N)
_AI = _catmull(AGIZ_IC_N)
_DU = _catmull(DIKEN_UST_N)
_DA = _catmull(DIKEN_ALT_N)


def _ornek(egri, u):
    u = min(1.0, max(0.0, u)) * (len(egri) - 1)
    i = min(int(u), len(egri) - 2)
    k = u - i
    a, b = egri[i], egri[i + 1]
    return (a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k)


def agiz_dis(u):
    return _ornek(_AD, u)


def agiz_ic(u):
    return _ornek(_AI, u)


def diken_ust(u):
    return _ornek(_DU, u)


def diken_alt(u):
    return _ornek(_DA, u)


def agiz(u, v):
    """u alt uctan ust uca, v dis kenardan (0) ic kenara (1) -> (z, y)"""
    a, b = agiz_dis(u), agiz_ic(u)
    return (a[0] + (b[0] - a[0]) * v, a[1] + (b[1] - a[1]) * v)


def diken(u, v):
    """u kokten uca, v ust (bilenmis) kenardan (0) alt kenara (1)"""
    a, b = diken_ust(u), diken_alt(u)
    return (a[0] + (b[0] - a[0]) * v, a[1] + (b[1] - a[1]) * v)


def agiz_kalinlik(u, v):
    """bilezigin onunde kalin, uca dogru incelir; dis kenarda bilenmis bant."""
    tam = AGIZ_KALIN * (0.30 + 0.70 * math.exp(-((u - 0.22) / 0.30) ** 2))
    return _bilenmis(tam, v, AGIZ_BILEY, 0.0022 * (0.55 + 0.45 * math.exp(-((u - 0.25) / 0.35) ** 2)))


def diken_kalinlik(u, v):
    tam = DIKEN_KALIN * (1.0 - 0.72 * u ** 1.3)
    return _bilenmis(tam, v, DIKEN_BILEY, 0.0022 * (1.0 - 0.5 * u))


def _bilenmis(tam, v, biley, bant):
    if v >= biley:
        k = (v - biley) / (1.0 - biley)
        return bant + (tam - bant) * k ** 0.8
    return 0.0005 + (bant - 0.0005) * (v / biley)


def sap_kesit(y):
    k = _SAP_KESIT
    if y <= k[0][0]:
        return k[0][1], k[0][2]
    for (y0, a0, b0), (y1, a1, b1) in zip(k[:-1], k[1:]):
        if y <= y1:
            t = (y - y0) / (y1 - y0)
            t = t * t * (3 - 2 * t)
            return a0 + (a1 - a0) * t, b0 + (b1 - b0) * t
    return k[-1][1], k[-1][2]


def sap_merkez_z(y):
    """sap hafif kavisli: dip arkaya 7 mm kacar."""
    t = min(1.0, max(0.0, (y - SAP_ALT) / (KAFA_TABAN - SAP_ALT)))
    return -0.007 * (1.0 - t * t * (3 - 2 * t))


def kafa_cevresi(n=64):
    """desen kirpmasi icin yan gorunus cevreleri (z, y): agiz, diken, bilezik."""
    agiz_c = [agiz_dis(i / n) for i in range(n + 1)] + [agiz_ic(1 - i / n) for i in range(1, n)]
    diken_c = [diken_ust(i / n) for i in range(n + 1)] + [diken_alt(1 - i / n) for i in range(1, n)]
    z0, y0, y1 = BILEZIK_R[0], BILEZIK_Y[0], BILEZIK_Y[1]
    bilezik = [(-z0, y0), (z0, y0), (z0, y1), (-z0, y1)]
    return agiz_c, diken_c, bilezik
