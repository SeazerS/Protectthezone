# Kara balta modeli (3. bicim): iri bilezikli kafa, onde ince hilal agiz (ucu geri kivrik), arkada duz hancer diken (mavi-gri celik +
# siyah kabile dovmesi, parlak bilenmis kenarlar), bilezigin ustunden tasan tahta bas, sapin tamami acik bez sargi, demir topuz.
# Olculer balta_cizgi.py'de (Unity balta uzayi, metre).
import math
import os
import bmesh
from mathutils import Vector
from silah_lib import (Parca, loft, kesit_elips, kure, yeni_malzeme, kenar_ve_normal, oyuk_maskesi, obje_xyz, yan_maskesi, araliga,
                       _carp_topla, DESEN_KLASORU)
import balta_cizgi as bc

TAU = math.tau
DESEN_BOLGE = bc.DESEN_BOLGE                  # dovme_desen ile ayni bolge


def R(x, y, z):
    return Vector((x, z, y))


# ---------------------------------------------------------------- malzemeler
def _celik_taban(a, taban=(0.105, 0.115, 0.140), puruz=0.36, metal=0.9):
    """koyu mavi-gri celik: hafif firca izi, kenarda acik asinma, oyukta kir."""
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((260.0, 8.0, 8.0))
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(0.62, (0, 0, 0)), (0.68, (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 35.0, 4.0), [(0.3, (0.78, 0.8, 0.84)), (0.7, (1.18, 1.16, 1.12))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0011)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.75), renk, (0.42, 0.43, 0.45))
    renk = a.karistir(a.matematik("MULTIPLY", cizik, 0.25), renk, (0.22, 0.23, 0.25))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.01, 0.01, 0.012))
    p = a.karistir(kenar, (puruz,) * 3, (0.22,) * 3)
    p = a.karistir(cizik, p, (puruz + 0.08,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.8,) * 3)
    met = a.karistir(kenar, (metal,) * 3, (1.0,) * 3)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", a.gurultu(k, 160.0, 3.0), 0.18), a.matematik("MULTIPLY", cizik, -0.3), False)
    return renk, p, met, yuk, bevel


def mal_kara_demir(ad="S_KaraDemir"):
    m, a = yeni_malzeme(ad)
    renk, p, met, yuk, bevel = _celik_taban(a, taban=(0.03, 0.03, 0.034), puruz=0.5, metal=0.8)
    a.bitir(renk, p, yuk, kuvvet=0.06, mesafe=0.0008, metal=met, taban_normal=bevel)
    return m


def mal_dovme(ad="S_Dovme", desen="balta_dovme.png"):
    """koyu celik + siyah kabile dovmesi (desen R, hafif oyuk), dovmenin hemen cevresinde ince parlak cizgi (G)."""
    import bpy
    m, a = yeni_malzeme(ad)
    renk, p, met, yuk, bevel = _celik_taban(a)
    z0, z1, y0, y1 = DESEN_BOLGE
    X, Y, Z = obje_xyz(a)
    u = _carp_topla(a, Y, 1.0 / (z1 - z0), -z0 / (z1 - z0))
    v = _carp_topla(a, Z, 1.0 / (y1 - y0), -y0 / (y1 - y0))
    bir = a.d("ShaderNodeCombineXYZ")
    a.b(u, bir.inputs[0])
    a.b(v, bir.inputs[1])
    tex = a.d("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(DESEN_KLASORU, desen), check_existing=True)
    tex.image.colorspace_settings.name = "Non-Color"
    tex.extension = "CLIP"
    tex.interpolation = "Cubic"
    a.l.new(bir.outputs[0], tex.inputs["Vector"])
    ayir = a.d("ShaderNodeSeparateColor")
    a.l.new(tex.outputs["Color"], ayir.inputs[0])
    yan = yan_maskesi(a, 0.45, 0.7)
    D = a.matematik("MULTIPLY", ayir.outputs[0], yan)
    C = a.matematik("MULTIPLY", ayir.outputs[1], yan)
    # referansta dovme siyah, cevre cizgisi belli belirsiz (ilk bicimde gumus cizgi fazla parliyordu)
    renk = a.karistir(D, renk, (0.006, 0.006, 0.008))
    renk = a.karistir(a.matematik("MULTIPLY", C, 0.35), renk, (0.30, 0.31, 0.34))
    p = a.karistir(D, p, (0.5,) * 3)
    p = a.karistir(C, p, (0.3,) * 3)
    met = a.karistir(D, met, (0.55,) * 3)
    met = a.karistir(C, met, (1.0,) * 3)
    yuk = a.matematik("SUBTRACT", yuk, a.matematik("MULTIPLY", D, 0.45, False), False)
    a.bitir(renk, p, yuk, kuvvet=0.35, mesafe=0.0004, metal=met, taban_normal=bevel)
    return m


def mal_agiz(ad="S_Agiz"):
    """bilenmis kenar: parlak celik, kenar boyunca taslama izleri."""
    m, a = yeni_malzeme(ad)
    tk = a.koord((420.0, 420.0, 6.0))
    taslama = a.gurultu(tk, 1.0, 3.0)
    renk = a.karistir(1.0, (0.62, 0.62, 0.64), a.rampa(taslama, [(0.35, (0.82, 0.82, 0.83)), (0.65, (1.08, 1.08, 1.08))]), "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0006)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.5), renk, (0.84, 0.84, 0.86))
    p = a.rampa(taslama, [(0.35, (0.18, 0.18, 0.18)), (0.65, (0.30, 0.30, 0.30))])
    a.bitir(renk, p, a.matematik("MULTIPLY", taslama, 0.25, False), kuvvet=0.05, mesafe=0.0004, metal=1.0, taban_normal=bevel)
    return m


def mal_sap(ad="S_Sap", acik=(0.060, 0.034, 0.018), koyu=(0.014, 0.008, 0.004), puruz=0.55):
    """koyu, yipranmis tahta: damar sap boyunca (Blender Z), tepe kesitinde lif."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1.0, 1.0, 0.07))
    w = a.d("ShaderNodeTexWave")
    w.wave_type = "RINGS"
    w.rings_direction = "SPHERICAL"
    w.wave_profile = "SAW"
    w.inputs["Scale"].default_value = 70.0
    w.inputs["Distortion"].default_value = 9.0
    w.inputs["Detail"].default_value = 3.0
    w.inputs["Detail Scale"].default_value = 0.15
    a.l.new(k, w.inputs["Vector"])
    damar = a.rampa(w.outputs["Fac"], [(0.0, acik), (0.6, tuple(min(1.0, c * 1.25) for c in acik)), (0.9, koyu), (1.0, acik)])
    k2 = a.koord((1.0, 1.0, 1.0))
    lif = a.rampa(a.gurultu(a.koord((900.0, 900.0, 25.0)), 1.0, 2.0), [(0.35, (0.7, 0.7, 0.7)), (0.65, (1.15, 1.15, 1.15))])
    renk = a.karistir(1.0, damar, lif, "MULTIPLY")
    leke = a.rampa(a.gurultu(k2, 9.0, 3.0), [(0.3, (0.72, 0.74, 0.78)), (0.7, (1.12, 1.06, 1.0))])
    renk = a.karistir(1.0, renk, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0015)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.3), renk, tuple(min(1.0, c * 1.7) for c in acik))
    kir = oyuk_maskesi(a, 0.007)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.008, 0.005, 0.003))
    p = a.karistir(kenar, (puruz,) * 3, (puruz - 0.15,) * 3)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", w.outputs["Fac"], 0.25, False), a.matematik("MULTIPLY", a.gurultu(a.koord((900.0, 900.0, 25.0)), 1.0, 2.0), 0.5, False), False)
    a.bitir(renk, p, yuk, kuvvet=0.3, mesafe=0.0006, taban_normal=bevel)
    return m


def _helis(a, adim, merkez_y):
    X, Y, Z = obje_xyz(a)
    aci = a.matematik("ARCTAN2", a.matematik("SUBTRACT", Y, merkez_y, False), X, False)
    faz = a.matematik("ADD", a.matematik("MULTIPLY", Z, 1.0 / adim, False), a.matematik("MULTIPLY", aci, 1.0 / TAU, False), False)
    return a.matematik("FRACT", faz, None, False)


def mal_bez(ad="S_Bez", adim=0.028):
    """acik gri bez bant sargi (referanstaki kirli sargi bezi): dokuma, genis bantlar ust uste biner, aralarda koyu cizgi, kir."""
    m, a = yeni_malzeme(ad)
    f = _helis(a, adim, bc.sap_merkez_z(0.0))
    kabarik = araliga(a, f, 0.5, 0.97)
    oluk = a.matematik("SUBTRACT", 1.0, araliga(a, f, 0.0, 0.10), True)
    dok = a.matematik("MULTIPLY", a.dalga(a.koord((1, 1, 1)), 900.0, yon="X"), a.dalga(a.koord((1, 1, 1)), 900.0, yon="Z"))
    k = a.koord((1, 1, 1))
    renk = a.karistir(1.0, (0.50, 0.485, 0.46), a.rampa(dok, [(0.0, (0.72, 0.72, 0.72)), (1.0, (1.12, 1.12, 1.12))]), "MULTIPLY")
    kir = a.rampa(a.gurultu(k, 14.0, 5.0, 0.65), [(0.38, (0, 0, 0)), (0.74, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.85), renk, (0.09, 0.08, 0.07))
    # bant kenarlarinda duzensiz koyu cizgi
    yirtik = a.rampa(a.gurultu(a.koord((40.0, 40.0, 160.0)), 1.0, 3.0), [(0.35, (0, 0, 0)), (0.65, (1, 1, 1))])
    oluk = a.matematik("MULTIPLY", oluk, a.karistir(yirtik, (0.55, 0.55, 0.55), (1.0, 1.0, 1.0)))
    renk = a.karistir(oluk, renk, (0.025, 0.025, 0.025))
    p = a.karistir(oluk, (0.9,) * 3, (0.95,) * 3)
    yuk = a.matematik("SUBTRACT", a.matematik("ADD", a.matematik("MULTIPLY", kabarik, 0.7, False), a.matematik("MULTIPLY", dok, 0.3, False), False),
                      a.matematik("MULTIPLY", oluk, 0.9, False), False)
    a.bitir(renk, p, yuk, kuvvet=0.6, mesafe=0.0009)
    return m


def mal_deri(ad="S_Deri", adim=0.0175):
    """siyah deri serit sargi (elin tuttugu yer)."""
    m, a = yeni_malzeme(ad)
    f = _helis(a, adim, bc.sap_merkez_z(0.0))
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
def _levha(nokta, kalin, u0, u1, v0, v1, nu, nv):
    """iki yuzu +-kalinlik/2 olan egri levha dilimi (u, v izgarasi), cevresi kapali."""
    bm = bmesh.new()
    us = [u0 + (u1 - u0) * i / nu for i in range(nu + 1)]
    vs = [v0 + (v1 - v0) * j / nv for j in range(nv + 1)]
    on, ar = {}, {}
    for i, u in enumerate(us):
        for j, v in enumerate(vs):
            z, y = nokta(u, v)
            t = kalin(u, v) / 2
            on[i, j] = bm.verts.new(R(t, y, z))
            ar[i, j] = bm.verts.new(R(-t, y, z))
    for i in range(nu):
        for j in range(nv):
            bm.faces.new((on[i, j], on[i + 1, j], on[i + 1, j + 1], on[i, j + 1]))
            bm.faces.new((ar[i, j + 1], ar[i + 1, j + 1], ar[i + 1, j], ar[i, j]))
        bm.faces.new((on[i, 0], ar[i, 0], ar[i + 1, 0], on[i + 1, 0]))
        bm.faces.new((on[i + 1, nv], ar[i + 1, nv], ar[i, nv], on[i, nv]))
    for j in range(nv):
        bm.faces.new((on[nu, j], ar[nu, j], ar[nu, j + 1], on[nu, j + 1]))
        bm.faces.new((on[0, j + 1], ar[0, j + 1], ar[0, j], on[0, j]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-7)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    return bm


def _elips_loft(halkalar, seg=36):
    kesitler = []
    for (y, zc, az, ax) in halkalar:
        kesitler.append(kesit_elips(R(0.0, y, zc), Vector((1, 0, 0)), Vector((0, 1, 0)), 2 * ax, 2 * az, seg))
    return loft(kesitler, True)


def _sap_halkalari(y0, y1, n, ek=0.0):
    out = []
    for i in range(n + 1):
        y = y0 + (y1 - y0) * i / n
        az, ax = bc.sap_kesit(y)
        out.append((y, bc.sap_merkez_z(y), az + ek, ax + ek))
    return out


def _bilezik_bm():
    y0, y1 = bc.BILEZIK_Y
    rz, rx = bc.BILEZIK_R
    adim = [(y0 - 0.0008, 0.93), (y0 + 0.0012, 1.03), (y0 + 0.004, 1.03), (y0 + 0.0055, 1.0)]
    adim += [(y0 + 0.0055 + (y1 - y0 - 0.011) * i / 8, 1.0) for i in range(1, 8)]
    adim += [(y1 - 0.0055, 1.0), (y1 - 0.004, 1.03), (y1 - 0.0012, 1.03), (y1 + 0.0008, 0.93)]
    return _elips_loft([(y, 0.0, rz * o, rx * o) for y, o in adim], 40)


def balta():
    mats = [mal_dovme(), mal_agiz(), mal_sap(), mal_bez(), mal_deri(), mal_kara_demir()]

    kafa = Parca("Kafa", mats)
    kafa.ekle(_bilezik_bm(), "S_Dovme")
    nu = 56
    kafa.ekle(_levha(bc.agiz, bc.agiz_kalinlik, 0.0, 0.995, bc.AGIZ_BILEY, 1.0, nu, 14), "S_Dovme")
    kafa.ekle(_levha(bc.agiz, bc.agiz_kalinlik, 0.0, 0.995, 0.0, bc.AGIZ_BILEY, nu, 4), "S_Agiz")
    kafa.ekle(_levha(bc.diken, bc.diken_kalinlik, 0.0, 0.995, bc.DIKEN_BILEY, 1.0, 34, 10), "S_Dovme")
    kafa.ekle(_levha(bc.diken, bc.diken_kalinlik, 0.0, 0.995, 0.0, bc.DIKEN_BILEY, 34, 4), "S_Agiz")

    # sap: dipte topuzun icinden baslar, bilezigin ustunden 6 cm cikar, tepesi kabaca yuvarlak
    sap = Parca("Sap", mats)
    halkalar = _sap_halkalari(bc.SAP_ALT, bc.SAP_UST, 52)
    for dy, olc in ((0.003, 0.93), (0.0055, 0.72), (0.0068, 0.35)):
        y, zc, az, ax = halkalar[-1]
        halkalar.append((bc.SAP_UST + dy, zc, az * olc, ax * olc))
    sap.ekle(_elips_loft(halkalar), "S_Sap")

    # sargi bilezigin dibinden topuza kadar tek parca bez (referansta el bezin ustunden tutuyor), ayri deri kavrama yok
    sargi = Parca("Sargi", mats)
    s0, s1 = bc.SARGI
    h = _sap_halkalari(s0, s1, 60, 0.0024)
    h[0] = (h[0][0], h[0][1], h[0][2] - 0.0016, h[0][3] - 0.0016)
    h[-1] = (h[-1][0], h[-1][1], h[-1][2] - 0.0016, h[-1][3] - 0.0016)
    sargi.ekle(_elips_loft(h), "S_Bez")

    demir = Parca("Demir", mats)
    ta, tu = bc.TOPUZ
    profil = [(tu, 1.02), (tu - 0.006, 1.10), (tu - 0.013, 1.12), (tu - 0.019, 1.04), (tu - 0.0215, 0.84), (ta, 0.55)]
    hh = []
    for y, olc in profil:
        az, ax = bc.sap_kesit(bc.SAP_ALT)
        hh.append((y, bc.sap_merkez_z(y), az * olc, ax * olc))
    demir.ekle(_elips_loft(hh), "S_KaraDemir")

    noktalar = {
        "kavrama": (0.0, 0.0, 0.0),
        "agizUst": (0.0, bc.agiz_dis(1.0)[1], bc.agiz_dis(1.0)[0]),
        "agizOrta": (0.0, bc.agiz_dis(0.45)[1], bc.agiz_dis(0.45)[0]),
        "agizAlt": (0.0, bc.agiz_dis(0.0)[1], bc.agiz_dis(0.0)[0]),
        "dikenUc": (0.0, bc.diken_ust(1.0)[1], bc.diken_ust(1.0)[0]),
        "kafaMerkez": (0.0, bc.BILEZIK_ORTA, 0.0),
        "sapUcu": (0.0, bc.SAP_UST, bc.sap_merkez_z(bc.SAP_UST)),
    }
    return {"parcalar": [kafa, sap, sargi, demir], "malzemeler": mats, "noktalar": noktalar, "doku": 2048}
