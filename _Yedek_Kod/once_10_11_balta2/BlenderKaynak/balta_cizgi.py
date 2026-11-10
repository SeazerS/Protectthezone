# Kara balta: kafa profili ve sap olculeri (bpy yok; desen ureticisi ve Blender modeli ikisi de kullaniyor).
# Unity balta uzayi, metre: koken = sag elin kavradigi nokta, +y sap boyunca kafaya, +z agiz yonu, +-x yanaklar.
import math

# goz (sapin girdigi yuva) blogu ve cekic sirti
GOZ = (-0.021, 0.024, 0.372, 0.452)        # z0, z1, y0, y1
GOZ_YARIM = 0.0158                          # x yari kalinlik
SIRT = (-0.052, -0.016, 0.377, 0.447)
SIRT_YARIM = 0.0136

# agiz tarafi (yanak): sol kenar gozun icinde baslar
SOL_Z = 0.017
SOL_Y = (0.375, 0.449)
TOPUK = (0.134, 0.472)                      # agzin ust ucu
SAKAL = (0.113, 0.295)                      # agzin alt ucu (sakal sivrisi)
AGIZ_SISKINLIK = 0.020                      # agiz egrisinin one tasmasi
AGIZ_U = 0.85                               # bu u'dan sonrasi bilenmis agiz (parlak celik)


def ust(s):
    return (SOL_Z + (TOPUK[0] - SOL_Z) * s, SOL_Y[1] + (TOPUK[1] - SOL_Y[1]) * s ** 1.7)


def alt(s):
    # sakalin alt kenari: gozden once yatay gider, sonra dik iner (icbukey boyun)
    return (SOL_Z + (SAKAL[0] - SOL_Z) * s, SOL_Y[0] - (SOL_Y[0] - SAKAL[1]) * s ** 2.1)


def sol(v):
    return (SOL_Z, SOL_Y[0] + (SOL_Y[1] - SOL_Y[0]) * v)


def agiz(v):
    z = SAKAL[0] + (TOPUK[0] - SAKAL[0]) * v + AGIZ_SISKINLIK * math.sin(math.pi * v) ** 0.85
    y = SAKAL[1] + (TOPUK[1] - SAKAL[1]) * v
    return (z, y)


def yanak(u, v):
    """Coons yamasi: u sol kenardan agza, v alttan uste -> (z, y)."""
    b, t, l, e = alt(u), ust(u), sol(v), agiz(v)
    p00, p10, p01, p11 = alt(0.0), alt(1.0), ust(0.0), ust(1.0)
    z = ((1 - v) * b[0] + v * t[0] + (1 - u) * l[0] + u * e[0]
         - ((1 - u) * (1 - v) * p00[0] + u * (1 - v) * p10[0] + (1 - u) * v * p01[0] + u * v * p11[0]))
    y = ((1 - v) * b[1] + v * t[1] + (1 - u) * l[1] + u * e[1]
         - ((1 - u) * (1 - v) * p00[1] + u * (1 - v) * p10[1] + (1 - u) * v * p01[1] + u * v * p11[1]))
    return (z, y)


def kalinlik(u):
    """yanagin toplam kalinligi (x): gozden agza incelir, son %15 bilenmis agiz."""
    if u <= 0.12:
        return 0.027 - (0.027 - 0.022) * (u / 0.12)
    if u <= AGIZ_U:
        k = (u - 0.12) / (AGIZ_U - 0.12)
        return 0.022 - (0.022 - 0.0075) * k ** 1.15
    k = (u - AGIZ_U) / (1.0 - AGIZ_U)
    return 0.0075 - (0.0075 - 0.0007) * k


# ---------------------------------------------------------------- sap
SAP_ALT, SAP_UST = -0.098, 0.456
SARGI = (-0.086, 0.104)
TOPUZ = (-0.116, -0.090)
DIL = (0.286, 0.374)                         # yan demir seritler (sapi gozun altinda saran)

# y: (z yari ekseni, x yari ekseni)
_SAP_KESIT = [(-0.098, 0.0205, 0.0170), (-0.070, 0.0182, 0.0148), (-0.030, 0.0172, 0.0138), (0.050, 0.0168, 0.0132),
              (0.150, 0.0162, 0.0127), (0.280, 0.0160, 0.0125), (0.340, 0.0170, 0.0132), (0.372, 0.0182, 0.0140),
              (0.456, 0.0186, 0.0142)]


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
    """sap hafif kavisli: dip cekic sirti tarafina 1 cm kacar."""
    t = min(1.0, max(0.0, (y + 0.11) / 0.37))
    return -0.010 * (1.0 - t * t * (3 - 2 * t))


def kafa_cevresi(n=64):
    """desen kirpmasi icin kafanin yan gorunus cevresi (z, y) - goz + sirt + yanak birlesimi ayri ayri doner."""
    yanak_cevre = [alt(i / n) for i in range(n + 1)] + [agiz(i / n) for i in range(1, n + 1)] + \
                  [ust(1 - i / n) for i in range(1, n + 1)] + [sol(1 - i / n) for i in range(1, n)]
    z0, z1, y0, y1 = GOZ
    goz = [(z0, y0), (z1, y0), (z1, y1), (z0, y1)]
    s0, s1, t0, t1 = SIRT
    sirt = [(s0, t0), (s1, t0), (s1, t1), (s0, t1)]
    return yanak_cevre, goz, sirt
