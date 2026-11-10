# Kara balta modeli: sakalli kafa (siyah celik + gumus dovme, parlak bilenmis agiz), koyu ceviz sap, deri sargi,
# siyah demir topuz / yan seritler / percinler. Olculer balta_cizgi.py'de (Unity balta uzayi, metre).
import math
import os
import bmesh
from mathutils import Vector
from silah_lib import (Parca, loft, kesit_elips, kesit_dikdortgen, kutu, kure, yeni_malzeme, kenar_ve_normal, oyuk_maskesi,
                       obje_xyz, yan_maskesi, araliga, _carp_topla, DESEN_KLASORU)
import balta_cizgi as bc

TAU = math.tau
DESEN_BOLGE = (-0.060, 0.165, 0.270, 0.495)   # dovme_desen.BOLGE ile ayni


def R(x, y, z):
    return Vector((x, z, y))


# ---------------------------------------------------------------- malzemeler
def _kara_taban(a, taban=(0.020, 0.020, 0.022), puruz=0.5, metal=0.8):
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((8.0, 8.0, 260.0))
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(0.63, (0, 0, 0)), (0.68, (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 40.0, 4.0), [(0.3, (0.8, 0.8, 0.82)), (0.7, (1.22, 1.2, 1.17))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0011)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.8), renk, (0.25, 0.25, 0.26))
    renk = a.karistir(a.matematik("MULTIPLY", cizik, 0.2), renk, (0.12, 0.12, 0.13))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.004, 0.004, 0.004))
    p = a.karistir(kenar, (puruz,) * 3, (0.3,) * 3)
    p = a.karistir(cizik, p, (puruz + 0.1,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.8,) * 3)
    met = a.karistir(kenar, (metal,) * 3, (1.0,) * 3)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", a.gurultu(k, 160.0, 3.0), 0.2), a.matematik("MULTIPLY", cizik, -0.3), False)
    return renk, p, met, yuk, bevel, cizik


def mal_kara_demir(ad="S_KaraDemir"):
    """karartilmis celik: mat siyah, kenarda asinmis gri celik, oyukta kir."""
    m, a = yeni_malzeme(ad)
    renk, p, met, yuk, bevel, _ = _kara_taban(a)
    a.bitir(renk, p, yuk, kuvvet=0.06, mesafe=0.0008, metal=met, taban_normal=bevel)
    return m


def mal_dovme(ad="S_Dovme", desen="balta_dovme.png"):
    """kara celik yanak + oyulmus gumus dovme (desen R), oyugun kesik kenari siyah (G), yan izdusum."""
    m, a = yeni_malzeme(ad)
    renk, p, met, yuk, bevel, cizik = _kara_taban(a)
    z0, z1, y0, y1 = DESEN_BOLGE
    X, Y, Z = obje_xyz(a)
    u = _carp_topla(a, Y, 1.0 / (z1 - z0), -z0 / (z1 - z0))
    v = _carp_topla(a, Z, 1.0 / (y1 - y0), -y0 / (y1 - y0))
    bir = a.d("ShaderNodeCombineXYZ")
    a.b(u, bir.inputs[0])
    a.b(v, bir.inputs[1])
    tex = a.d("ShaderNodeTexImage")
    import bpy
    tex.image = bpy.data.images.load(os.path.join(DESEN_KLASORU, desen), check_existing=True)
    tex.image.colorspace_settings.name = "Non-Color"
    tex.extension = "CLIP"
    tex.interpolation = "Cubic"
    a.l.new(bir.outputs[0], tex.inputs["Vector"])
    ayir = a.d("ShaderNodeSeparateColor")
    a.l.new(tex.outputs["Color"], ayir.inputs[0])
    yan = yan_maskesi(a, 0.5, 0.75)
    D = a.matematik("MULTIPLY", ayir.outputs[0], yan)
    C = a.matematik("MULTIPLY", ayir.outputs[1], yan)
    gumus = a.karistir(a.matematik("MULTIPLY", cizik, 0.35), (0.40, 0.41, 0.43), (0.56, 0.57, 0.59))
    renk = a.karistir(D, renk, gumus)
    renk = a.karistir(a.matematik("MULTIPLY", C, 0.9), renk, (0.003, 0.003, 0.003))
    p = a.karistir(D, p, (0.30,) * 3)
    p = a.karistir(C, p, (0.65,) * 3)
    met = a.karistir(D, met, (1.0,) * 3)
    yuk = a.matematik("SUBTRACT", yuk, a.matematik("ADD", a.matematik("MULTIPLY", D, 0.3, False), a.matematik("MULTIPLY", C, 0.9, False), False), False)
    a.bitir(renk, p, yuk, kuvvet=0.4, mesafe=0.0004, metal=met, taban_normal=bevel)
    return m


def mal_agiz(ad="S_Agiz"):
    """bilenmis agiz: parlak celik, agiz boyunca taslama izleri."""
    m, a = yeni_malzeme(ad)
    tk = a.koord((420.0, 420.0, 6.0))
    taslama = a.gurultu(tk, 1.0, 3.0)
    renk = a.karistir(1.0, (0.60, 0.60, 0.62), a.rampa(taslama, [(0.35, (0.82, 0.82, 0.83)), (0.65, (1.08, 1.08, 1.08))]), "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0006)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.5), renk, (0.82, 0.82, 0.84))
    p = a.rampa(taslama, [(0.35, (0.16, 0.16, 0.16)), (0.65, (0.28, 0.28, 0.28))])
    a.bitir(renk, p, a.matematik("MULTIPLY", taslama, 0.25, False), kuvvet=0.05, mesafe=0.0004, metal=1.0, taban_normal=bevel)
    return m


def mal_sap(ad="S_Sap", acik=(0.038, 0.018, 0.0085), koyu=(0.0085, 0.0042, 0.002), puruz=0.42):
    """koyu yagli ceviz, damar sap boyunca (Blender Z)."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1.0, 1.0, 0.07))
    gk = a.koord((1.0, 1.0, 0.22))
    gn = a.d("ShaderNodeTexNoise")
    gn.inputs["Scale"].default_value = 16.0
    gn.inputs["Detail"].default_value = 3.0
    a.l.new(gk, gn.inputs["Vector"])
    ofs = a.d("ShaderNodeVectorMath")
    ofs.operation = "SUBTRACT"
    a.l.new(gn.outputs["Color"], ofs.inputs[0])
    ofs.inputs[1].default_value = (0.5, 0.5, 0.5)
    olc = a.d("ShaderNodeVectorMath")
    olc.operation = "SCALE"
    a.l.new(ofs.outputs[0], olc.inputs[0])
    olc.inputs["Scale"].default_value = 0.012
    top = a.d("ShaderNodeVectorMath")
    top.operation = "ADD"
    a.l.new(k, top.inputs[0])
    a.l.new(olc.outputs[0], top.inputs[1])
    w = a.d("ShaderNodeTexWave")
    w.wave_type = "RINGS"
    w.rings_direction = "SPHERICAL"
    w.wave_profile = "SAW"
    w.inputs["Scale"].default_value = 60.0
    w.inputs["Distortion"].default_value = 8.0
    w.inputs["Detail"].default_value = 3.0
    w.inputs["Detail Scale"].default_value = 0.15
    w.inputs["Detail Roughness"].default_value = 0.55
    a.l.new(top.outputs[0], w.inputs["Vector"])
    orta = tuple(min(1.0, c * 1.2) for c in acik)
    gec = tuple(0.5 * c1 + 0.5 * c2 for c1, c2 in zip(acik, koyu))
    damar = a.rampa(w.outputs["Fac"], [(0.0, acik), (0.6, orta), (0.86, acik), (0.95, gec), (1.0, acik)])
    k2 = a.koord((1.0, 1.0, 1.0))
    leke = a.rampa(a.gurultu(k2, 9.0, 3.0), [(0.3, (0.78, 0.8, 0.84)), (0.7, (1.12, 1.06, 1.0))])
    renk = a.karistir(1.0, damar, leke, "MULTIPLY")
    k3 = a.koord((1.0, 1.0, 0.05))
    gozenek = a.rampa(a.gurultu(k3, 900.0, 1.0), [(0.6, (0, 0, 0)), (0.7, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", gozenek, 0.45), renk, tuple(c * 0.4 for c in koyu))
    kenar, bevel = kenar_ve_normal(a, 0.0015)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.3), renk, tuple(min(1.0, c * 1.6) for c in acik))
    kir = oyuk_maskesi(a, 0.007)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.010, 0.005, 0.002))
    p = a.rampa(a.gurultu(k, 25.0, 3.0), [(0.3, (puruz - 0.05,) * 3), (0.7, (puruz + 0.06,) * 3)])
    p = a.karistir(gozenek, p, (puruz + 0.25,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.75,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", gozenek, -0.4, False), kuvvet=0.15, mesafe=0.0006, taban_normal=bevel)
    return m


def mal_sargi(ad="S_Sargi", adim=0.0175):
    """siyah deri serit sargi: sap etrafinda helis, ust uste binen kenar kabarik, aralar oyuk, tutulan yerler parlak."""
    m, a = yeni_malzeme(ad)
    X, Y, Z = obje_xyz(a)
    yc = bc.sap_merkez_z(0.0)
    aci = a.matematik("ARCTAN2", a.matematik("SUBTRACT", Y, yc, False), X, False)
    faz = a.matematik("ADD", a.matematik("MULTIPLY", Z, 1.0 / adim, False), a.matematik("MULTIPLY", aci, 1.0 / TAU, False), False)
    f = a.matematik("FRACT", faz, None, False)
    kabarik = araliga(a, f, 0.55, 0.97)
    oluk = a.matematik("SUBTRACT", 1.0, araliga(a, f, 0.0, 0.07), True)
    k = a.koord((1, 1, 1))
    tane = a.gurultu(k, 700.0, 2.0)
    renk = a.karistir(0.35, (0.030, 0.026, 0.024), a.rampa(tane, [(0.4, (0.75, 0.75, 0.75)), (0.6, (1.25, 1.25, 1.25))]), "MULTIPLY")
    asinma = a.matematik("MULTIPLY", araliga(a, kabarik, 0.7, 1.0), a.rampa(a.gurultu(k, 30.0, 3.0), [(0.4, (0, 0, 0)), (0.7, (1, 1, 1))]))
    renk = a.karistir(a.matematik("MULTIPLY", asinma, 0.8), renk, (0.075, 0.064, 0.056))
    renk = a.karistir(oluk, renk, (0.005, 0.0045, 0.004))
    p = a.karistir(asinma, (0.62,) * 3, (0.46,) * 3)
    p = a.karistir(oluk, p, (0.85,) * 3)
    yuk = a.matematik("SUBTRACT", a.matematik("ADD", a.matematik("MULTIPLY", kabarik, 0.6, False), a.matematik("MULTIPLY", tane, 0.25, False), False),
                      a.matematik("MULTIPLY", oluk, 0.8, False), False)
    a.bitir(renk, p, yuk, kuvvet=0.5, mesafe=0.0008)
    return m


# ---------------------------------------------------------------- geometri
def _yanak_bm(u0, u1, nu, nv=32):
    """yanak dilimi (u0..u1): iki yuz +-kalinlik/2, cevresi kapali."""
    bm = bmesh.new()
    us = [u0 + (u1 - u0) * i / nu for i in range(nu + 1)]
    vs = [j / nv for j in range(nv + 1)]
    on, ar = {}, {}
    for i, u in enumerate(us):
        t = bc.kalinlik(u) / 2
        for j, v in enumerate(vs):
            z, y = bc.yanak(u, v)
            on[i, j] = bm.verts.new(R(t, y, z))
            ar[i, j] = bm.verts.new(R(-t, y, z))
    n = len(us) - 1
    for i in range(n):
        for j in range(nv):
            bm.faces.new((on[i, j], on[i + 1, j], on[i + 1, j + 1], on[i, j + 1]))
            bm.faces.new((ar[i, j + 1], ar[i + 1, j + 1], ar[i + 1, j], ar[i, j]))
        bm.faces.new((on[i, 0], ar[i, 0], ar[i + 1, 0], on[i + 1, 0]))
        bm.faces.new((on[i + 1, nv], ar[i + 1, nv], ar[i, nv], on[i, nv]))
    for j in range(nv):
        bm.faces.new((on[n, j], ar[n, j], ar[n, j + 1], on[n, j + 1]))
        bm.faces.new((on[0, j + 1], ar[0, j + 1], ar[0, j], on[0, j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    return bm


def _kutu_u(merkez, boyut, pah):
    x, y, z = merkez
    sx, sy, sz = boyut
    return kutu(R(x, y, z), (sx, sz, sy), pah, 3)


def _superelips(merkez, e1, e2, r1, r2, n=4.0, seg=40):
    pts = []
    for i in range(seg):
        a = TAU * i / seg
        c, s = math.cos(a), math.sin(a)
        pts.append(merkez + e1 * (r1 * math.copysign(abs(c) ** (2.0 / n), c)) + e2 * (r2 * math.copysign(abs(s) ** (2.0 / n), s)))
    return pts


def _goz_bm():
    """sap yuvasi: koseleri yuvarlak, uclarda hafif genisleyen (dovulmus kulak) blok."""
    z0, z1, y0, y1 = bc.GOZ
    zc, hz, hx = (z0 + z1) / 2, (z1 - z0) / 2, bc.GOZ_YARIM
    kesitler = []
    adimlar = [(y0 - 0.0005, 0.86), (y0 + 0.0008, 0.975), (y0 + 0.0035, 1.0)]
    adimlar += [(y0 + 0.0035 + (y1 - y0 - 0.007) * i / 10, 1.0) for i in range(1, 10)]
    adimlar += [(y1 - 0.0035, 1.0), (y1 - 0.0008, 0.975), (y1 + 0.0005, 0.86)]
    for y, olc in adimlar:
        k = abs((y - (y0 + y1) / 2) / ((y1 - y0) / 2))
        kulak = 1.0 + 0.055 * min(1.0, k) ** 4
        kesitler.append(_superelips(R(0.0, y, zc), Vector((1, 0, 0)), Vector((0, 1, 0)), hx * olc * kulak, hz * olc * (1.0 + 0.03 * min(1.0, k) ** 4), 4.2))
    return loft(kesitler, True)


def _sirt_bm():
    """cekic sirti: geriye hafif incelir, yuzu kubbe."""
    s0, s1, t0, t1 = bc.SIRT
    yc, hy, hx = (t0 + t1) / 2, (t1 - t0) / 2, bc.SIRT_YARIM
    kesitler = []
    for z, olc, ince in ((s1 + 0.003, 1.0, 1.0), (s1 - 0.008, 1.0, 0.985), (s0 + 0.010, 1.0, 0.95), (s0 + 0.0035, 1.0, 0.94),
                         (s0 + 0.0012, 0.93, 0.94), (s0, 0.80, 0.94)):
        kesitler.append(_superelips(R(0.0, yc, z), Vector((1, 0, 0)), Vector((0, 0, 1)), hx * olc * ince, hy * olc * ince, 4.6))
    return loft(kesitler, True)


def _elips_loft(halkalar, seg=36):
    """halkalar: [(y, z_merkez, z_yari, x_yari)] -> sap boyunca elips kesitli loft."""
    kesitler = []
    for (y, zc, az, ax) in halkalar:
        kesitler.append(kesit_elips(R(0.0, y, zc), Vector((1, 0, 0)), Vector((0, 1, 0)), 2 * ax, 2 * az, seg))
    return loft(kesitler, True)


def _sap_halkalari(y0, y1, n, ek=0.0, uclar=None):
    out = []
    for i in range(n + 1):
        y = y0 + (y1 - y0) * i / n
        az, ax = bc.sap_kesit(y)
        out.append((y, bc.sap_merkez_z(y), az + ek, ax + ek))
    return out


def balta():
    mats = [mal_dovme(), mal_agiz(), mal_sap(), mal_sargi(), mal_kara_demir()]

    kafa = Parca("Kafa", mats)
    kafa.ekle(_goz_bm(), "S_Dovme")
    kafa.ekle(_sirt_bm(), "S_Dovme")
    kafa.ekle(_yanak_bm(0.0, bc.AGIZ_U, 40), "S_Dovme")
    kafa.ekle(_yanak_bm(bc.AGIZ_U, 1.0, 10), "S_Agiz")

    # sap: dipte topuzun icinde baslar, tepede gozun ustune 4 mm cikar, tepe hafif kubbe
    sap = Parca("Sap", mats)
    halkalar = _sap_halkalari(bc.SAP_ALT, bc.SAP_UST, 44)
    for dy, olc in ((0.0022, 0.86), (0.0036, 0.55), (0.0042, 0.18)):
        y, zc, az, ax = halkalar[-1]
        halkalar.append((bc.SAP_UST + dy, zc, az * olc, ax * olc))
    sap.ekle(_elips_loft(halkalar), "S_Sap")
    # tepedeki demir kama
    sap.ekle(_kutu_u((0.0, bc.SAP_UST + 0.0012, 0.0), (0.0018, 0.004, 0.030), 0.0005), "S_KaraDemir")

    sargi = Parca("Sargi", mats)
    s_alt, s_ust = bc.SARGI
    h = _sap_halkalari(s_alt, s_ust, 40, 0.0017)
    h[0] = (h[0][0], h[0][1], h[0][2] - 0.0011, h[0][3] - 0.0011)
    h[-1] = (h[-1][0], h[-1][1], h[-1][2] - 0.0011, h[-1][3] - 0.0011)
    sargi.ekle(_elips_loft(h), "S_Sargi")
    # sargi uclarinda bag halkalari
    for yb in (s_alt - 0.002, s_ust + 0.002):
        hh = []
        for dy, ek in ((-0.0038, 0.0012), (-0.0026, 0.0028), (0.0, 0.0032), (0.0026, 0.0028), (0.0038, 0.0012)):
            az, ax = bc.sap_kesit(yb + dy)
            hh.append((yb + dy, bc.sap_merkez_z(yb + dy), az + ek, ax + ek))
        sargi.ekle(_elips_loft(hh), "S_Sargi")

    demir = Parca("Demir", mats)
    # topuz: genisleyip yuvarlanan dip
    ta, tu = bc.TOPUZ
    profil = [(tu, 1.02), (tu - 0.006, 1.12), (tu - 0.014, 1.16), (tu - 0.021, 1.09), (tu - 0.0245, 0.88), (ta, 0.58)]
    hh = []
    for y, olc in profil:
        az, ax = bc.sap_kesit(bc.SAP_ALT)
        hh.append((y, bc.sap_merkez_z(y), az * olc, ax * olc))
    demir.ekle(_elips_loft(hh), "S_KaraDemir")
    # yan demir seritler: gozun altindan sapi saran, alt ucu sivri
    d0, d1 = bc.DIL
    for taraf in (1, -1):
        kesitler = []
        n = 16
        for i in range(n + 1):
            y = d0 + (d1 - d0) * i / n
            az, ax = bc.sap_kesit(y)
            zc = bc.sap_merkez_z(y)
            gen = 0.0135 * min(1.0, (y - d0) / 0.013 + 0.08)
            kesitler.append(kesit_dikdortgen(R(taraf * (ax + 0.0009), y, zc), Vector((0, 1, 0)), Vector((1, 0, 0)), gen, 0.0018, pah=0.0005, n_pah=2))
        demir.ekle(loft(kesitler, True), "S_KaraDemir")
        for yp in (0.304, 0.344):
            az, ax = bc.sap_kesit(yp)
            demir.ekle(kure(R(taraf * (ax + 0.0018), yp, bc.sap_merkez_z(yp)), 0.0024, 14, 8, (0.55, 1.0, 1.0)), "S_KaraDemir")

    noktalar = {
        "kavrama": (0.0, 0.0, 0.0),
        "agizUst": (0.0, bc.TOPUK[1], bc.TOPUK[0]),
        "agizOrta": (0.0, bc.agiz(0.5)[1], bc.agiz(0.5)[0]),
        "agizAlt": (0.0, bc.SAKAL[1], bc.SAKAL[0]),
        "kafaMerkez": (0.0, 0.405, 0.045),
        "sapDip": (0.0, bc.TOPUZ[0], bc.sap_merkez_z(bc.TOPUZ[0])),
    }
    return {"parcalar": [kafa, sap, sargi, demir], "malzemeler": mats, "noktalar": noktalar, "doku": 2048}
