# Kara balta (2. bicim): kisa bilezikli savas baltasi; onde genis hilal agiz (alt ucu sapa yakin, ust ucu yukari kivrilip sivrilir),
# arkada asagi egik uzun diken, sap ucu bilezigin ustunden cikar. bpy yok: desen ureticisi ve Blender modeli ikisi de kullaniyor.
# Unity balta uzayi, metre: koken = sag elin kavradigi nokta, +y sap boyunca kafaya, +z agiz yonu, +-x yanaklar.
import math

# bilezik (sapi saran kisa boru)
BILEZIK_Y = (0.405, 0.468)
BILEZIK_R = (0.0255, 0.0225)                # z, x yari eksen (dis)

# on agiz: dis kenar (bilenmis) alt uctan ust uca disbukey; ic kenar alt uctan bilezigin onune cikar, sonra icbukey ust uca
AGIZ_DIS_N = [(0.026, 0.330), (0.062, 0.352), (0.103, 0.410), (0.130, 0.475), (0.150, 0.540), (0.158, 0.600)]
AGIZ_IC_N = [(0.026, 0.330), (0.024, 0.380), (0.024, 0.410), (0.030, 0.462), (0.062, 0.476), (0.100, 0.505),
             (0.131, 0.550), (0.158, 0.600)]
AGIZ_KALIN = 0.0095                          # en kalin yer (bilezigin onu)
AGIZ_BILEY = 0.20                            # dis kenardan bu orana kadar bilenmis bant (v)

# arka diken: ust kenar bilenmis, uc geri ve asagi
DIKEN_UST_N = [(-0.024, 0.462), (-0.070, 0.448), (-0.120, 0.414), (-0.175, 0.330)]
DIKEN_ALT_N = [(-0.024, 0.408), (-0.060, 0.398), (-0.110, 0.375), (-0.175, 0.330)]
DIKEN_KALIN = 0.0105
DIKEN_BILEY = 0.24

# sap
SAP_ALT, SAP_UST = -0.098, 0.528             # ust uc bilezigin 6 cm ustunde (tahta bas)
SARGI = (0.070, 0.372)                       # gri bez sargi (kafanin altindan elin ustune)
KAVRAMA = (-0.086, 0.066)                    # elin tuttugu yer: siyah deri
TOPUZ = (-0.112, -0.090)

_SAP_KESIT = [(-0.098, 0.0198, 0.0165), (-0.070, 0.0180, 0.0148), (-0.030, 0.0172, 0.0138), (0.050, 0.0168, 0.0133),
              (0.150, 0.0165, 0.0130), (0.300, 0.0168, 0.0132), (0.380, 0.0178, 0.0142), (0.405, 0.0186, 0.0150),
              (0.528, 0.0186, 0.0150)]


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
    """bilezigin onunde kalin, iki uca dogru incelir; dis kenarda bilenmis bant."""
    tam = AGIZ_KALIN * (0.32 + 0.68 * math.exp(-((u - 0.30) / 0.28) ** 2))
    return _bilenmis(tam, v, AGIZ_BILEY, 0.0034 * (0.55 + 0.45 * math.exp(-((u - 0.3) / 0.35) ** 2)))


def diken_kalinlik(u, v):
    tam = DIKEN_KALIN * (1.0 - 0.7 * u ** 1.2)
    return _bilenmis(tam, v, DIKEN_BILEY, 0.0034 * (1.0 - 0.5 * u))


def _bilenmis(tam, v, biley, bant):
    if v >= biley:
        k = (v - biley) / (1.0 - biley)
        return bant + (tam - bant) * k ** 0.8
    return 0.0006 + (bant - 0.0006) * (v / biley)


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
    """sap hafif kavisli: dip arkaya 8 mm kacar."""
    t = min(1.0, max(0.0, (y + 0.11) / 0.37))
    return -0.008 * (1.0 - t * t * (3 - 2 * t))


def kafa_cevresi(n=64):
    """desen kirpmasi icin yan gorunus cevreleri (z, y): agiz, diken, bilezik."""
    agiz_c = [agiz_dis(i / n) for i in range(n + 1)] + [agiz_ic(1 - i / n) for i in range(1, n)]
    diken_c = [diken_ust(i / n) for i in range(n + 1)] + [diken_alt(1 - i / n) for i in range(1, n)]
    z0, y0, y1 = BILEZIK_R[0], BILEZIK_Y[0], BILEZIK_Y[1]
    bilezik = [(-z0, y0), (z0, y0), (z0, y1), (-z0, y1)]
    return agiz_c, diken_c, bilezik
