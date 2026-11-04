# Dort silahin parametrik modelleri. Butun sayilar Unity KOK uzayinda metre (x sag, y yukari, z ileri; eller / namlu
# olcumleri X:\silah\olcum3\spec.json'dan). Geometri Blender uzayina R() ile ceviriliyor (x, z, y).
import math
from mathutils import Vector, Matrix
import bpy
import bmesh
from silah_lib import (Parca, silindir, tornala, kutu, ekstrude, loft, kesit_dikdortgen, kesit_elips, simit, kure,
                       yol_boyunca, mal_celik, mal_metal_parlak, mal_ahsap, mal_polimer, mal_lastik, mal_pirinc, mal_cam, mal_duz,
                       mal_mavi_celik, mal_altin, mal_eloksal, mal_mercek, mal_ceviz, mal_abanoz, mal_isleme, mal_jewel,
                       mal_nikel, mal_ates_mavisi, mal_renk_sertlestirme, mal_sam)

TAU = math.tau


def R(x, y, z):
    """Unity kok (x,y,z) -> Blender (x, z, y)."""
    return Vector((x, z, y))


def B(sx, sy, sz):
    """Unity boyut (x,y,z) -> Blender (x, z, y)."""
    return (sx, sz, sy)


def rot_x(derece):
    """Unity sag ekseni (x) etrafinda donus = Blender X etrafinda."""
    return Matrix.Rotation(math.radians(derece), 4, "X")


def rot_y(derece):
    """Unity yukari (y) etrafinda = Blender Z etrafinda."""
    return Matrix.Rotation(math.radians(derece), 4, "Z")


def rot_z(derece):
    """Unity ileri (z) etrafinda = Blender Y etrafinda."""
    return Matrix.Rotation(math.radians(derece), 4, "Y")


YUK = Vector((0, 0, 1))    # Blender yukari
ILERI = Vector((0, 1, 0))  # Blender ileri (Unity +z)
SAG = Vector((1, 0, 0))


def dikdortgen_yol(profil_w_h, yol, pah=0.3, n=3, yukari=YUK):
    """yol: Unity noktalari listesi; her noktada (w,h) kesit (metre). Yuvarlak koseli loft."""
    noktalar = [R(*p) for p in yol]
    kesitler = []
    m = len(noktalar)
    for i, p in enumerate(noktalar):
        if i == 0:
            d = noktalar[1] - p
        elif i == m - 1:
            d = p - noktalar[i - 1]
        else:
            d = noktalar[i + 1] - noktalar[i - 1]
        d.normalize()
        w, h = profil_w_h[i] if isinstance(profil_w_h, list) else profil_w_h
        sag = d.cross(yukari).normalized()
        yuk = sag.cross(d).normalized()
        kesitler.append(kesit_dikdortgen(p, sag, yuk, w, h, pah=min(w, h) * pah, n_pah=n))
    return loft(kesitler, True)


def kesit_ust_yuvarlak(merkez, sag, yuk, w, h, r_ust=None, n=8, pah_alt=0.0):
    """alt kenari duz, ustu yarim elips olan kesit (toz kapagi / alici ustu)."""
    r_ust = r_ust if r_ust is not None else w / 2
    pts = []
    # alt-sag'dan baslayip saat yonunun tersine
    pts.append(merkez + sag * (w / 2) - yuk * (h / 2 - pah_alt))
    if pah_alt > 0:
        pts.append(merkez + sag * (w / 2 - pah_alt) - yuk * (h / 2))
        pts.append(merkez - sag * (w / 2 - pah_alt) - yuk * (h / 2))
        pts.append(merkez - sag * (w / 2) - yuk * (h / 2 - pah_alt))
    else:
        pts.append(merkez - sag * (w / 2) - yuk * (h / 2))
    # sol duvar yukari
    pts.append(merkez - sag * (w / 2) + yuk * (h / 2 - r_ust))
    for i in range(1, n):
        a = math.pi * i / n
        pts.append(merkez - sag * (w / 2 * math.cos(a)) + yuk * (h / 2 - r_ust + r_ust * math.sin(a)))
    pts.append(merkez + sag * (w / 2) + yuk * (h / 2 - r_ust))
    return pts


def ust_yuvarlak_yol(profil_w_h_r, yol, n=8, pah_alt=0.0, yukari=YUK):
    noktalar = [R(*p) for p in yol]
    kesitler = []
    m = len(noktalar)
    for i, p in enumerate(noktalar):
        if i == 0:
            d = noktalar[1] - p
        elif i == m - 1:
            d = p - noktalar[i - 1]
        else:
            d = noktalar[i + 1] - noktalar[i - 1]
        d.normalize()
        w, h, r = profil_w_h_r[i] if isinstance(profil_w_h_r, list) else profil_w_h_r
        sag = d.cross(yukari).normalized()
        yuk = sag.cross(d).normalized()
        kesitler.append(kesit_ust_yuvarlak(p, sag, yuk, w, h, r, n, pah_alt))
    return loft(kesitler, True)


def elips_yol(w_h_listesi, yol, seg=16, yukari=YUK):
    noktalar = [R(*p) for p in yol]
    kesitler = []
    m = len(noktalar)
    for i, p in enumerate(noktalar):
        if i == 0:
            d = noktalar[1] - p
        elif i == m - 1:
            d = p - noktalar[i - 1]
        else:
            d = noktalar[i + 1] - noktalar[i - 1]
        d.normalize()
        w, h = w_h_listesi[i]
        sag = d.cross(yukari).normalized()
        yuk = sag.cross(d).normalized()
        kesitler.append(kesit_elips(p, sag, yuk, w, h, seg))
    return loft(kesitler, True)


def boru(a, b, r, seg=24, pah=0.0):
    return silindir(R(*a), R(*b), r, seg, pah=pah)


def koni(a, b, r1, r2, seg=24):
    return silindir(R(*a), R(*b), r1, seg, r2=r2)


def kutu_u(merkez, boyut, pah=0.0, pah_seg=2, donus=None):
    return kutu(R(*merkez), B(*boyut), pah, pah_seg, donus)


def yan_profil(profil_zy, x_merkez, kalinlik, pah=0.0, pah_seg=2):
    """Unity yan profili [(z, y)] x boyunca ekstrude (Blender: profil (y=z_u, z=y_u), kalinlik x)."""
    return ekstrude(profil_zy, kalinlik, "x", R(x_merkez, 0, 0), pah, pah_seg)


def halka_u(merkez, eksen_u, R_, r, seg=24, kesit=10):
    return simit(R(*merkez), R(*eksen_u), R_, r, seg, kesit)


def kure_u(merkez, r, seg=16, halka=10):
    return kure(R(*merkez), r, seg, halka)


def vida(merkez, yon_u, r=0.003, boy=0.002):
    """kucuk yuvarlak basli vida / percin."""
    m = Vector(R(*merkez))
    y = Vector(R(*yon_u)).normalized()
    return silindir(m, m + y * boy, r, 12, r2=r * 0.85)


def oluklu_namlu(x, y, z0, z1, r0, r1, n=6, derinlik=0.0025, gecis=0.025, seg=72):
    """yivli (oluklu) namlu: n oluk, uclarda yumusak gecis. Unity metre."""
    zs = sorted(set([round(z0 + gecis * k / 6, 6) for k in range(7)] + [round(z1 - gecis * k / 6, 6) for k in range(7)] +
                    [round(z0 + (z1 - z0) * k / 6, 6) for k in range(7)]))
    kesitler = []
    for z in zs:
        t = (z - z0) / (z1 - z0)
        r = r0 + (r1 - r0) * t
        e0 = min(1.0, max(0.0, (z - z0) / gecis))
        e1 = min(1.0, max(0.0, (z1 - z) / gecis))
        d = derinlik * (e0 * e0 * (3 - 2 * e0)) * (e1 * e1 * (3 - 2 * e1))
        pts = []
        for j in range(seg):
            a = TAU * j / seg
            oluk = max(0.0, math.cos(n * a)) ** 2
            rr = r - d * oluk
            pts.append(R(x + rr * math.cos(a), y + rr * math.sin(a), z))
        kesitler.append(pts)
    return loft(kesitler, True)


def tirtik(parca, mal, merkez, eksen, yaricap, uzunluk, adet, en, yukseklik):
    """bir eksen etrafinda dizili ince cikintilar (tirtikli halka / kule kapagi)."""
    m = Vector(R(*merkez))
    ax = Vector(R(*eksen)).normalized()
    ref = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((1, 0, 0))
    u = ax.cross(ref).normalized()
    w = ax.cross(u).normalized()
    for i in range(adet):
        a = TAU * i / adet
        radyal = u * math.cos(a) + w * math.sin(a)
        teget = radyal.cross(ax).normalized()
        M = Matrix((teget, radyal, ax)).transposed().to_4x4()
        M.translation = m + radyal * (yaricap + yukseklik * 0.25)
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.scale(bm, vec=(en, yukseklik, uzunluk), verts=bm.verts)
        bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        parca.ekle(bm, mal)


def halka_tup(merkez_xy, z0, z1, r_ic, r_dis, seg=36):
    """ici bos boru (halka kesitli): durbun bilezigi, goz lastigi."""
    x, y = merkez_xy
    return tornala([(r_ic, 0.0), (r_dis, 0.0), (r_dis, 1.0), (r_ic, 1.0), (r_ic, 0.0)], R(x, y, z0), R(x, y, z1), seg, kapali=False)


def uzat(nokta_zy, yon_zy, mesafe):
    """(z, y) noktasini (dz, dy) yonunde mesafe kadar ilerlet."""
    dz, dy = yon_zy
    L = math.hypot(dz, dy)
    return (nokta_zy[0] + dz / L * mesafe, nokta_zy[1] + dy / L * mesafe)


def cizgi_oyuk(bm_parca, parca, mal, merkez, yon_u, uzunluk, r, adet, aralik, yan_u):
    """paralel ince oluklar (namlu yivleri / parmak oluklari) - ince silindirlerle."""
    for i in range(adet):
        o = Vector(R(*merkez)) + Vector(R(*yan_u)).normalized() * ((i - (adet - 1) / 2) * aralik)
        y = Vector(R(*yon_u)).normalized()
        parca.ekle(silindir(o - y * uzunluk / 2, o + y * uzunluk / 2, r, 8), mal)


# ======================================================================= KELES (AK) - altin islemeli, cilali ceviz
def keles():
    x0 = 0.171          # govde merkezi
    yb = 1.503          # namlu ekseni
    mats = [mal_mavi_celik("S_Mavi"),
            mal_isleme("S_IslemeAlici", "keles_alici.png", (0.238, 0.395, 1.452, 1.481)),
            mal_isleme("S_IslemeKapak", "keles_kapak.png", (0.262, 0.405, 1.4905, 1.5145)),
            mal_altin("S_Altin"),
            mal_ceviz("S_Ceviz"),
            mal_ceviz("S_CevizKabza", dama=(0.249, 0.287, 1.33, 1.432, 0.55, 1.38, 0.0017)),
            mal_ceviz("S_CevizKundak", dama=(0.588, 0.738, yb - 0.046, yb - 0.008, 0.0, 0.0, 0.0018)),
            mal_metal_parlak("S_Krom", (0.7, 0.7, 0.72)),
            mal_duz("S_Kara", (0.006, 0.006, 0.006), 0.7, 0.0)]
    govde = Parca("pCube30", mats)
    sarjor = Parca("pCube31", mats)
    surgu = Parca("Surgu", mats)

    # ---- namlu
    govde.ekle(koni((x0, yb, 0.765), (x0, yb, 0.962), 0.0116, 0.0102, 28), "S_Mavi")
    # ---- agiz freni: altin, halka oluklu, icinde karanlik namlu
    zb, L = 0.958, 0.068
    fren = [(0.0, 0.0), (0.0118, 0.0), (0.0118, 0.05), (0.0146, 0.1), (0.0146, 0.28), (0.0134, 0.31), (0.0134, 0.36), (0.0146, 0.39),
            (0.0146, 0.58), (0.0134, 0.61), (0.0134, 0.66), (0.0146, 0.69), (0.0146, 0.93), (0.0128, 1.0), (0.0068, 1.0), (0.0068, 0.8), (0.0, 0.8)]
    govde.ekle(tornala(fren, R(x0, yb, zb), R(x0, yb, zb + L), 32), "S_Altin")
    govde.ekle(silindir(R(x0, yb, zb + 0.8 * L + 0.0004), R(x0, yb, zb + L - 0.0006), 0.0066, 16), "S_Kara")
    # ---- on nisan: blok, kulaklar, altin arpacik ve bilezikler, sungu takozu, temizlik cubugu
    fs = [(0.842, yb - 0.016), (0.893, yb - 0.016), (0.893, yb + 0.012), (0.884, yb + 0.03), (0.852, yb + 0.03), (0.842, yb + 0.014)]
    govde.ekle(yan_profil(fs, x0, 0.024, 0.002, 2), "S_Mavi")
    govde.ekle(kutu_u((x0, yb - 0.022, 0.874), (0.012, 0.012, 0.028), 0.002), "S_Mavi")
    for s in (-1, 1):
        kulak = [(0.856, yb + 0.026), (0.88, yb + 0.026), (0.88, yb + 0.05), (0.875, yb + 0.062), (0.861, yb + 0.062), (0.856, yb + 0.05)]
        govde.ekle(yan_profil(kulak, x0 + s * 0.0105, 0.004, 0.0012), "S_Mavi")
    govde.ekle(boru((x0, yb + 0.028, 0.868), (x0, yb + 0.036, 0.868), 0.0042, 14), "S_Mavi")
    govde.ekle(boru((x0, yb + 0.034, 0.868), (x0, yb + 0.058, 0.868), 0.0016, 10), "S_Altin")
    govde.ekle(halka_u((x0, yb, 0.839), (0, 0, 1), 0.0128, 0.0022, 24, 8), "S_Altin")
    govde.ekle(halka_u((x0, yb, 0.897), (0, 0, 1), 0.0116, 0.002, 24, 8), "S_Altin")
    govde.ekle(boru((x0, yb - 0.0175, 0.776), (x0, yb - 0.0175, 0.894), 0.0024, 12), "S_Krom")
    govde.ekle(boru((x0, yb - 0.0175, 0.894), (x0, yb - 0.0175, 0.902), 0.0033, 12, pah=0.0006), "S_Mavi")
    # ---- gaz blogu + gaz tupu + ust kundak (ceviz)
    gb = [(0.742, yb - 0.014), (0.79, yb - 0.014), (0.79, yb + 0.018), (0.776, yb + 0.046), (0.752, yb + 0.046), (0.742, yb + 0.03)]
    govde.ekle(yan_profil(gb, x0, 0.026, 0.002, 2), "S_Mavi")
    govde.ekle(halka_u((x0, yb, 0.7935), (0, 0, 1), 0.0122, 0.0018, 24, 8), "S_Altin")
    govde.ekle(boru((x0, yb + 0.034, 0.53), (x0, yb + 0.034, 0.75), 0.0088, 24), "S_Mavi")
    govde.ekle(elips_yol([(0.034, 0.027), (0.037, 0.03), (0.037, 0.03), (0.034, 0.027)],
                         [(x0, yb + 0.036, 0.556), (x0, yb + 0.037, 0.6), (x0, yb + 0.037, 0.7), (x0, yb + 0.036, 0.738)], 24), "S_Ceviz")
    govde.ekle(elips_yol([(0.0356, 0.0286), (0.0356, 0.0286)], [(x0, yb + 0.036, 0.7375), (x0, yb + 0.036, 0.741)], 24), "S_Altin")
    govde.ekle(elips_yol([(0.037, 0.031), (0.037, 0.031)], [(x0, yb + 0.035, 0.534), (x0, yb + 0.035, 0.557)], 24), "S_Mavi")
    govde.ekle(kutu_u((x0 + 0.0195, yb + 0.03, 0.545), (0.004, 0.012, 0.016), 0.0015), "S_Mavi")   # gaz tupu kilidi
    # ---- alt kundak: on ucu avuc icin genisler, yanlarinda capraz tirtik (malzemede)
    alt_k = [(0.046, 0.05, yb - 0.024, 0.552), (0.05, 0.054, yb - 0.026, 0.6), (0.052, 0.056, yb - 0.027, 0.68),
             (0.056, 0.06, yb - 0.029, 0.73), (0.054, 0.056, yb - 0.027, 0.757), (0.048, 0.05, yb - 0.025, 0.765)]
    govde.ekle(dikdortgen_yol([(w, h) for w, h, _, _ in alt_k], [(x0, cy, z) for _, _, cy, z in alt_k], 0.3, 3), "S_CevizKundak")
    # kundak bilezikleri (on: altin seritli)
    govde.ekle(dikdortgen_yol([(0.058, 0.064), (0.058, 0.064)], [(x0, yb - 0.026, 0.765), (x0, yb - 0.026, 0.778)], 0.3), "S_Mavi")
    govde.ekle(dikdortgen_yol([(0.0588, 0.0648), (0.0588, 0.0648)], [(x0, yb - 0.026, 0.7695), (x0, yb - 0.026, 0.7728)], 0.3), "S_Altin")
    govde.ekle(dikdortgen_yol([(0.05, 0.056), (0.05, 0.056)], [(x0, yb - 0.025, 0.542), (x0, yb - 0.025, 0.553)], 0.3), "S_Mavi")
    # ---- alt govde (alici): yanlarda altin kakma isleme (malzeme), on / arka baglanti plakalari, altin percinler
    alici = [(0.20, 1.452), (0.206, 1.448), (0.548, 1.448), (0.555, 1.453), (0.555, 1.492), (0.20, 1.492)]
    govde.ekle(yan_profil(alici, x0, 0.042, 0.0015, 2), "S_IslemeAlici")
    for (za, zz) in ((0.20, 0.232), (0.505, 0.555)):
        govde.ekle(kutu_u((x0, 1.4705, (za + zz) / 2), (0.0436, 0.043, zz - za), 0.0012), "S_Mavi")
    for s in (-1, 1):
        for zz in (0.21, 0.224, 0.515, 0.531, 0.546):
            for yy in (1.458, 1.483):
                govde.ekle(vida((x0 + s * 0.0218, yy, zz), (s, 0, 0), 0.0021, 0.0011), "S_Altin")
    govde.ekle(kutu_u((x0, 1.4435, 0.452), (0.046, 0.011, 0.104), 0.0025), "S_Mavi")   # sarjor yuvasi
    govde.ekle(yan_profil([(0.384, 1.444), (0.398, 1.444), (0.398, 1.43), (0.393, 1.419), (0.386, 1.419), (0.382, 1.432)], x0, 0.016, 0.0015), "S_Altin")  # sarjor mandali
    # emniyet kolu (sag, altin) + mili
    sel = [(0.255, 1.4865), (0.262, 1.4985), (0.352, 1.4975), (0.366, 1.4935), (0.37, 1.483), (0.362, 1.4812), (0.352, 1.4882), (0.262, 1.4888)]
    govde.ekle(yan_profil(sel, x0 + 0.0228, 0.0018, 0.0005), "S_Altin")
    govde.ekle(silindir(R(x0 + 0.021, 1.4925, 0.259), R(x0 + 0.0248, 1.4925, 0.259), 0.0045, 20), "S_Altin")
    # ---- toz kapagi: yanlarda altin isleme, arkada nervurler, altin mandal dugmesi
    govde.ekle(ust_yuvarlak_yol([(0.040, 0.046, 0.018), (0.040, 0.046, 0.018), (0.038, 0.042, 0.016)],
                                [(x0, 1.511, 0.212), (x0, 1.511, 0.50), (x0, 1.509, 0.522)], 8, 0.0), "S_IslemeKapak")
    for zr in (0.222, 0.236, 0.25):
        govde.ekle(ust_yuvarlak_yol([(0.0412, 0.0472, 0.0186), (0.0412, 0.0472, 0.0186)], [(x0, 1.5111, zr - 0.0018), (x0, 1.5111, zr + 0.0018)], 8, 0.0), "S_Mavi")
    govde.ekle(kutu_u((x0, 1.4935, 0.205), (0.044, 0.037, 0.012), 0.003), "S_Mavi")
    govde.ekle(boru((x0, 1.5185, 0.192), (x0, 1.5185, 0.2125), 0.0055, 16, pah=0.0012), "S_Altin")
    # bosaltma penceresi (koyu) + icinde parlak surgu tasiyicisi
    govde.ekle(kutu_u((x0 + 0.0196, 1.4995, 0.452), (0.0012, 0.015, 0.075), 0.0004), "S_Kara")
    govde.ekle(kutu_u((x0 + 0.0202, 1.4995, 0.455), (0.0008, 0.009, 0.05), 0.0003), "S_Krom")
    # ---- arka nisan: blok + yaprak + altin surgu + gez
    govde.ekle(kutu_u((x0, 1.546, 0.537), (0.034, 0.028, 0.036), 0.003), "S_Mavi")
    govde.ekle(kutu_u((x0, 1.5615, 0.513), (0.017, 0.0035, 0.046), 0.0008, donus=rot_x(8)), "S_Mavi")
    govde.ekle(kutu_u((x0, 1.5645, 0.516), (0.021, 0.0075, 0.012), 0.0015, donus=rot_x(8)), "S_Altin")
    govde.ekle(kutu_u((x0, 1.5605, 0.492), (0.016, 0.006, 0.004), 0.0008), "S_Mavi")
    # ---- tetik korkulugu + altin tetik
    korkuluk = [(0.33, 1.448), (0.33, 1.398), (0.345, 1.388), (0.405, 1.388), (0.42, 1.4), (0.42, 1.448), (0.412, 1.448), (0.412, 1.405), (0.405, 1.397), (0.345, 1.397), (0.338, 1.405), (0.338, 1.448)]
    govde.ekle(yan_profil(korkuluk, x0, 0.008, 0.0008), "S_Mavi")
    govde.ekle(yan_profil([(0.352, 1.446), (0.36, 1.446), (0.368, 1.425), (0.366, 1.408), (0.36, 1.405), (0.356, 1.418), (0.35, 1.432)], x0, 0.006, 0.0005), "S_Altin")
    # ---- kabza: ceviz, capraz tirtik, altin taban kapagi ve madalyon
    kabza_yol = [(x0, 1.448, 0.305), (x0, 1.41, 0.282), (x0, 1.355, 0.252), (x0, 1.312, 0.229)]
    govde.ekle(dikdortgen_yol([(0.03, 0.046), (0.033, 0.05), (0.036, 0.053), (0.035, 0.05)], kabza_yol, 0.38, 4), "S_CevizKabza")
    yon = (0.229 - 0.252, 1.312 - 1.355)
    a1 = uzat((0.229, 1.312), yon, -0.0008)
    a2 = uzat((0.229, 1.312), yon, 0.0075)
    govde.ekle(dikdortgen_yol([(0.0362, 0.0512), (0.034, 0.047)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.4, 4), "S_Altin")
    for s in (-1, 1):
        govde.ekle(silindir(R(x0 + s * 0.0166, 1.381, 0.2665), R(x0 + s * 0.0182, 1.381, 0.2665), 0.0062, 24), "S_Altin")
    # ---- dipcik: ceviz, karin kavisli, mavi celik dipcik plakasi, altin vidalar ve aski halkasi
    # ust cizgi toz kapagi dugmesinin altinda kalir (1.506), dipcige dogru hafif iner
    dip = [(0.205, 1.477, 0.058, 0.036), (0.14, 1.461, 0.0825, 0.037), (0.06, 1.439, 0.118, 0.039), (-0.02, 1.418, 0.152, 0.041),
           (-0.06, 1.409, 0.166, 0.042), (-0.077, 1.409, 0.166, 0.042)]
    govde.ekle(dikdortgen_yol([(w, h) for _, _, h, w in dip], [(x0, cy, z) for z, cy, _, _ in dip], 0.32, 4), "S_Ceviz")
    govde.ekle(dikdortgen_yol([(0.043, 0.168), (0.043, 0.168)], [(x0, 1.409, -0.0765), (x0, 1.409, -0.0855)], 0.28, 3), "S_Mavi")
    for yy in (1.36, 1.47):
        govde.ekle(vida((x0, yy, -0.0855), (0, 0, -1), 0.0028, 0.0012), "S_Altin")
    govde.ekle(halka_u((x0 - 0.021, 1.43, 0.01), (1, 0, 0), 0.012, 0.0024, 18, 8), "S_Altin")
    # ---- kurma kolu (ayri dugum, atista geri kayar): parlak tasiyici + altin topuz
    surgu.ekle(kutu_u((x0 + 0.0212, 1.5025, 0.468), (0.0035, 0.012, 0.055), 0.001), "S_Krom")
    surgu.ekle(boru((x0 + 0.0228, 1.5025, 0.444), (x0 + 0.0375, 1.5025, 0.444), 0.0052, 14, pah=0.0008), "S_Mavi")
    surgu.ekle(kure_u((x0 + 0.0405, 1.5025, 0.444), 0.0066, 18, 12), "S_Altin")
    # ---- sarjor (egri 30'luk): mavi celik, nervurlu, altin taban plakasi
    yol = [(x0, 1.446, 0.447), (x0, 1.40, 0.452), (x0, 1.35, 0.466), (x0, 1.30, 0.49), (x0, 1.255, 0.52), (x0, 1.226, 0.548)]
    sarjor.ekle(dikdortgen_yol([(0.028, 0.075), (0.029, 0.075), (0.029, 0.075), (0.029, 0.074), (0.029, 0.072), (0.028, 0.07)], yol, 0.18, 2), "S_Mavi")
    for k in range(4):
        t = 0.2 + k * 0.2
        i = int(t * (len(yol) - 1))
        a, b = Vector(yol[i]), Vector(yol[min(i + 1, len(yol) - 1)])
        p = a.lerp(b, t * (len(yol) - 1) - i)
        for s in (-1, 1):
            sarjor.ekle(kutu_u((p.x + s * 0.0145, p.y, p.z), (0.002, 0.012, 0.055), 0.0005), "S_Mavi")
    yon = (0.548 - 0.52, 1.226 - 1.255)
    a1 = uzat((0.548, 1.226), yon, -0.001)
    a2 = uzat((0.548, 1.226), yon, 0.0055)
    sarjor.ekle(dikdortgen_yol([(0.031, 0.074), (0.0295, 0.071)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.25, 2), "S_Altin")
    noktalar = {"Namlu": (x0, yb, zb + L), "Kovan": (x0 + 0.026, 1.4995, 0.452)}
    return {"parcalar": [govde, sarjor, surgu], "malzemeler": mats, "noktalar": noktalar,
            "yeniDugumler": {"Surgu": {"ust": "Silah/AK-47/pCube30", "pivot": (x0 + 0.03, 1.505, 0.44)}}, "bos": [], "doku": 4096,
            "goz": (-0.071, 1.656, -0.263)}


# ======================================================================= MAGNUM - parlak nikel, altin defne isleme, ates mavisi, gul agaci
def oluklu_tambur(x, y, z0, z1, r, n=6, derinlik=0.0042, gecis=0.008, faz=0.0, seg=96):
    """tambur govdesi: n dar ve derin oluk (uclari yuvarlak sonumlu). Unity metre."""
    zs = sorted(set([round(z0 + gecis * k / 6, 6) for k in range(7)] + [round(z1 - gecis * k / 6, 6) for k in range(7)] + [round((z0 + z1) / 2, 6)]))
    kesitler = []
    for z in zs:
        e0 = min(1.0, max(0.0, (z - z0) / gecis))
        e1 = min(1.0, max(0.0, (z1 - z) / gecis))
        d = derinlik * (e0 * e0 * (3 - 2 * e0)) * (e1 * e1 * (3 - 2 * e1))
        pts = []
        for j in range(seg):
            a = TAU * j / seg
            oluk = max(0.0, math.cos(n * (a - faz))) ** 4
            rr = r - d * oluk
            pts.append(R(x + rr * math.cos(a), y + rr * math.sin(a), z))
        kesitler.append(pts)
    return loft(kesitler, True)


def yildiz_plaka(x, y, z, r_dis, r_ic, uc, kalinlik, faz=0.0):
    """tambur arka yuzundeki ejektor yildizi: kok uzayinda z'ye dik ince plaka."""
    profil = []
    for i in range(uc * 2):
        rr = r_dis if i % 2 == 0 else r_ic
        a = TAU * i / (uc * 2) + faz
        profil.append((rr * math.cos(a), rr * math.sin(a)))
    return ekstrude(profil, kalinlik, "y", R(x, y, z), kalinlik * 0.25, 1)


def kenar_yolu(yol_zy, hler, taraf, pay):
    """kabza yolunun on (+1) ya da arka (-1) kenari boyunca noktalar: (z, y) yol, h kesit derinlikleri."""
    sonuc = []
    n = len(yol_zy)
    for i, (z, y) in enumerate(yol_zy):
        a = yol_zy[max(0, i - 1)]
        b = yol_zy[min(n - 1, i + 1)]
        dz, dy = b[0] - a[0], b[1] - a[1]
        L = math.hypot(dz, dy)
        dz, dy = dz / L, dy / L
        # yol yonune dik, ileri (+z) bakan
        nz, ny = -dy, dz
        if nz < 0:
            nz, ny = -nz, -ny
        k = taraf * (hler[i] / 2 - pay)
        sonuc.append((z + nz * k, y + ny * k))
    return sonuc


def magnum():
    x0 = 0.155
    yb = 1.52           # namlu ekseni
    yt, zt = 1.5068, 0.5642   # tambur ekseni / tambur dugum orijini (on yuz)
    mats = [mal_nikel("S_Nikel"),
            mal_isleme("S_IslemeArka", "magnum_madalyon.png", (0.429, 0.482, 1.449, 1.536), taban_turu="nikel"),
            mal_isleme("S_IslemeAlt", "magnum_serit_alt.png", (0.487, 0.574, 1.4425, 1.4665), taban_turu="nikel"),
            mal_isleme("S_IslemeNamlu", "magnum_serit_namlu.png", (0.626, 0.776, yb - 0.0322, yb - 0.0112), taban_turu="nikel"),
            mal_altin("S_Altin"),
            mal_ates_mavisi("S_AtesMavisi"),
            mal_ceviz("S_GulAgaci", acik=(0.13, 0.032, 0.014), koyu=(0.02, 0.005, 0.003), puruz=0.2, figur=0.4, serit_guc=0.75),
            mal_mavi_celik("S_Mavi"),
            mal_metal_parlak("S_Krom", (0.7, 0.7, 0.72)),
            mal_pirinc("S_Pirinc"),
            mal_celik("S_KoyuCelik", (0.06, 0.06, 0.07), 0.4),
            mal_duz("S_Kara", (0.005, 0.005, 0.005), 0.75, 0.0)]
    govde = Parca("mainbody", mats)
    namlu = Parca("barel", mats)
    kabza = Parca("handle", mats)
    horoz = Parca("hammer", mats)
    tetik = Parca("trigger", mats)
    tambur = Parca("chamber", mats)
    yildiz = Parca("popper", mats)
    kol = Parca("slide_open", mats)
    vidalar = Parca("nuts", mats)
    arka_nisan = Parca("aim_back", mats)
    dugme = Parca("button", mats)

    # --- cerceve: arka blok yanlarinda defne celengi madalyonu, alt kayista defne seridi, yuvarlak sirtli ust kemer + altin cizgi
    arka = [(0.425, 1.455), (0.425, 1.49), (0.44, 1.545), (0.47, 1.556), (0.485, 1.556), (0.485, 1.44), (0.47, 1.448), (0.45, 1.44)]
    govde.ekle(yan_profil(arka, x0, 0.034, 0.003, 3), "S_IslemeArka")
    govde.ekle(ust_yuvarlak_yol([(0.026, 0.013, 0.008), (0.026, 0.013, 0.008)], [(x0, 1.5495, 0.478), (x0, 1.5495, 0.582)], 8, 0.0), "S_Nikel")
    govde.ekle(kutu_u((x0, 1.5562, 0.53), (0.0026, 0.0012, 0.092), 0.0004), "S_Altin")
    govde.ekle(kutu_u((x0, 1.455, 0.53), (0.034, 0.03, 0.1), 0.003), "S_IslemeAlt")
    on = [(0.575, 1.44), (0.60, 1.466), (0.612, 1.49), (0.612, 1.54), (0.60, 1.556), (0.575, 1.556)]
    govde.ekle(yan_profil(on, x0, 0.034, 0.003, 3), "S_Nikel")
    govde.ekle(boru((x0, yb, 0.595), (x0, yb, 0.62), 0.017, 32, pah=0.002), "S_Nikel")
    govde.ekle(silindir(R(x0, yb, 0.4846), R(x0, yb, 0.4856), 0.0034, 16), "S_Altin")   # atis pimi yuvasi (tambur acilinca gorunur)
    korkuluk = [(0.46, 1.44), (0.459, 1.418), (0.466, 1.404), (0.48, 1.396), (0.525, 1.396), (0.538, 1.403), (0.546, 1.417), (0.547, 1.44),
                (0.539, 1.44), (0.538, 1.42), (0.532, 1.409), (0.523, 1.404), (0.482, 1.404), (0.472, 1.41), (0.467, 1.421), (0.468, 1.44)]
    govde.ekle(yan_profil(korkuluk, x0, 0.009, 0.0012), "S_Nikel")
    # --- namlu: konik, agzi altin halkali; alt kizak (ejektor kilifi) yanlarinda defne seridi; pencereli havalandirma rayi; altin boncuk
    L = 0.18
    namlu.ekle(tornala([(0.0, 0.0), (0.0145, 0.0), (0.0145, 0.6), (0.0138, 0.94), (0.0128, 0.975), (0.0118, 1.0), (0.0065, 1.0), (0.0065, 0.94), (0.0, 0.94)],
                       R(x0, yb, 0.612), R(x0, yb, 0.612 + L), 32), "S_Nikel")
    namlu.ekle(silindir(R(x0, yb, 0.612 + 0.94 * L + 0.0004), R(x0, yb, 0.612 + L - 0.0006), 0.0063, 16), "S_Kara")
    namlu.ekle(halka_u((x0, yb, 0.612 + L - 0.0005), (0, 0, 1), 0.0093, 0.0011, 28, 6), "S_Altin")
    namlu.ekle(dikdortgen_yol([(0.021, 0.032), (0.021, 0.032), (0.019, 0.028)], [(x0, yb - 0.022, 0.612), (x0, yb - 0.022, 0.73), (x0, yb - 0.021, 0.786)], 0.25), "S_IslemeNamlu")
    namlu.ekle(kutu_u((x0, yb + 0.0198, 0.70), (0.011, 0.0028, 0.176), 0.0008), "S_Nikel")
    for k in range(8):
        z = 0.622 + k * 0.0225
        namlu.ekle(kutu_u((x0, yb + 0.0158, z), (0.0085, 0.006, 0.006), 0.0006), "S_Nikel")
        if k < 7:
            namlu.ekle(kutu_u((x0, yb + 0.0158, z + 0.01125), (0.0072, 0.0055, 0.0165)), "S_Kara")
    namlu.ekle(yan_profil([(0.758, yb + 0.021), (0.789, yb + 0.021), (0.789, yb + 0.033), (0.784, yb + 0.036), (0.776, yb + 0.034)], x0, 0.0036, 0.0005), "S_Nikel")
    namlu.ekle(kure_u((x0, yb + 0.0335, 0.7845), 0.0019, 12, 8), "S_Altin")
    # --- tambur: dar derin oluklar, arka kenarinda altin bilezik, arka / on bos yuvalar (kovanlar ayri dugumlerde)
    tr = 0.0305
    tambur.ekle(tornala([(0.0, 0.0), (0.026, 0.0), (tr, 0.6), (tr, 1.0), (0.0, 1.0)], R(x0, yt, zt - 0.078), R(x0, yt, zt - 0.07), 48), "S_Nikel")
    tambur.ekle(oluklu_tambur(x0, yt, zt - 0.0705, zt - 0.0075, tr, 6, 0.0042, 0.008, TAU / 12), "S_Nikel")
    tambur.ekle(tornala([(0.0, 0.0), (tr, 0.0), (tr, 0.3), (0.026, 1.0), (0.0, 1.0)], R(x0, yt, zt - 0.008), R(x0, yt, zt), 48), "S_Nikel")
    tambur.ekle(halka_u((x0, yt, zt - 0.0738), (0, 0, 1), tr + 0.0001, 0.0009, 72, 6), "S_Altin")
    for k in range(6):
        a = TAU * (k / 6) + TAU / 12
        ck, cky = x0 + 0.0205 * math.cos(a + TAU / 12), yt + 0.0205 * math.sin(a + TAU / 12)
        tambur.ekle(boru((ck, cky, zt - 0.0784), (ck, cky, zt - 0.0779), 0.0054, 18), "S_Kara")   # bos yuva (arka)
        tambur.ekle(boru((ck, cky, zt + 0.0004), (ck, cky, zt - 0.0001), 0.0048, 18), "S_Kara")   # yuva agzi (on)
    tambur.ekle(boru((x0, yt, zt - 0.082), (x0, yt, zt + 0.004), 0.0045, 12), "S_Krom")
    # --- yildiz: ejektor cubugu (nikel) + ates mavisi tirtikli uc + arka yuzde altiköseli yildiz plaka (cubukla birlikte iter)
    yildiz.ekle(boru((x0, yt, zt - 0.005), (x0, yt, zt + 0.13), 0.0042, 14), "S_Nikel")
    yildiz.ekle(boru((x0, yt, zt + 0.128), (x0, yt, zt + 0.145), 0.0055, 16, pah=0.001), "S_AtesMavisi")
    tirtik(yildiz, "S_AtesMavisi", (x0, yt, zt + 0.1365), (0, 0, 1), 0.0055, 0.012, 16, 0.0008, 0.0009)
    yildiz.ekle(yildiz_plaka(x0, yt, zt - 0.0782, 0.0118, 0.0072, 6, 0.0006, TAU / 12), "S_Krom")
    # --- kol (tambur mentesesi)
    kol.ekle(kutu_u((x0 - 0.008, 1.472, 0.581), (0.012, 0.044, 0.012), 0.002), "S_Nikel")
    kol.ekle(boru((x0, yt, zt + 0.003), (x0, yt, zt + 0.022), 0.009, 20, pah=0.001), "S_Nikel")
    # --- horoz: ates mavisi, zarif kavisli; spur ustunde tirtik
    hr = [(0.4303, 1.4731), (0.4443, 1.4731), (0.452, 1.49), (0.4535, 1.508), (0.449, 1.528), (0.44, 1.541), (0.428, 1.548), (0.414, 1.548),
          (0.408, 1.541), (0.416, 1.535), (0.426, 1.53), (0.433, 1.512), (0.432, 1.495), (0.429, 1.484)]
    horoz.ekle(yan_profil(hr, x0, 0.0085, 0.0012), "S_AtesMavisi")
    for zz in (0.4155, 0.4195, 0.4235, 0.4272):
        horoz.ekle(kutu_u((x0, 1.5484, zz), (0.0105, 0.0012, 0.0014), 0.0003), "S_AtesMavisi")
    # --- tetik: altin, genis
    tt = [(0.4986, 1.4607), (0.5066, 1.4607), (0.5095, 1.445), (0.5085, 1.43), (0.5055, 1.418), (0.5005, 1.411), (0.4955, 1.412), (0.4975, 1.425), (0.4985, 1.44)]
    tetik.ekle(yan_profil(tt, x0, 0.0065, 0.0009), "S_Altin")
    # --- arka gez: koyu, iki kanatli centik
    arka_nisan.ekle(kutu_u((x0, 1.5585, 0.458), (0.022, 0.006, 0.016), 0.0015), "S_Mavi")
    for s in (-1, 1):
        arka_nisan.ekle(kutu_u((x0 + s * 0.0062, 1.5635, 0.4525), (0.0068, 0.0055, 0.004), 0.0006), "S_Mavi")
    # --- tambur birakma dugmesi (sol, madalyonun ustunde): ates mavisi, tirtikli
    dugme.ekle(kutu_u((x0 - 0.0185, 1.5395, 0.468), (0.0035, 0.008, 0.018), 0.0015), "S_AtesMavisi")
    for k in range(4):
        dugme.ekle(kutu_u((x0 - 0.0205, 1.5395, 0.4615 + k * 0.0043), (0.0009, 0.0068, 0.0013)), "S_AtesMavisi")
    # --- vidalar: ates mavisi (nikel uzerinde klasik)
    for s in (-1, 1):
        for (zz, yy) in ((0.447, 1.538), (0.585, 1.47), (0.597, 1.528)):
            vidalar.ekle(vida((x0 + s * 0.017, yy, zz), (s, 0, 0), 0.0028, 0.0012), "S_AtesMavisi")
    # --- kabza: gul agaci, on yuzde parmak yuvalari, arkada nikel sirt, altin madalyon, nikel taban + altin kayis halkasi
    yol = [(0.465, 1.455), (0.445, 1.42), (0.418, 1.38), (0.392, 1.34), (0.372, 1.305)]
    hler = [0.032, 0.041, 0.046, 0.047, 0.042]
    wler = [0.03, 0.035, 0.038, 0.039, 0.036]
    # parmak kabartmalari: kesit on yuzde yerel kalinlasir (ayri top yapistirmak diken gibi duruyordu)
    sik_yol, sik_kes = [], []
    N = 28
    for i in range(N + 1):
        t = i / N
        f = t * (len(yol) - 1)
        j = min(int(f), len(yol) - 2)
        u = f - j
        z = yol[j][0] + (yol[j + 1][0] - yol[j][0]) * u
        y = yol[j][1] + (yol[j + 1][1] - yol[j][1]) * u
        h = hler[j] + (hler[j + 1] - hler[j]) * u
        w = wler[j] + (wler[j + 1] - wler[j]) * u
        kabar = sum(0.0034 * math.exp(-((t - tc) / 0.05) ** 2) for tc in (0.36, 0.56, 0.76))
        dz, dy = yol[j + 1][0] - yol[j][0], yol[j + 1][1] - yol[j][1]
        L_ = math.hypot(dz, dy)
        nz, ny = -dy / L_, dz / L_
        if nz < 0:
            nz, ny = -nz, -ny
        sik_yol.append((x0, y + ny * kabar / 2, z + nz * kabar / 2))
        sik_kes.append((w, h + kabar))
    kabza.ekle(dikdortgen_yol(sik_kes, sik_yol, 0.42, 4), "S_GulAgaci")
    arka_kenar = kenar_yolu(yol, hler, -1, 0.0012)
    kabza.ekle(dikdortgen_yol([(0.013, 0.004)] * len(arka_kenar), [(x0, y, z) for z, y in arka_kenar], 0.35, 3), "S_Nikel")
    for s in (-1, 1):
        kabza.ekle(silindir(R(x0 + s * 0.0185, 1.38, 0.418), R(x0 + s * 0.0199, 1.38, 0.418), 0.0075, 28), "S_Altin")
        kabza.ekle(halka_u((x0 + s * 0.0199, 1.38, 0.418), (1, 0, 0), 0.0064, 0.0008, 28, 6), "S_Altin")
    yon = (0.372 - 0.392, 1.305 - 1.34)
    a1, a2 = uzat((0.372, 1.305), yon, -0.0008), uzat((0.372, 1.305), yon, 0.006)
    kabza.ekle(dikdortgen_yol([(0.0365, 0.0425), (0.034, 0.039)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.4, 4), "S_Nikel")
    kabza.ekle(halka_u((x0, a2[1] - 0.0078, a2[0] - 0.002), (1, 0, 0), 0.0058, 0.0013, 20, 8), "S_Altin")
    kabza.ekle(boru((x0, a2[1] + 0.0005, a2[0] - 0.002), (x0, a2[1] - 0.0024, a2[0] - 0.002), 0.0022, 10), "S_Altin")
    noktalar = {"Namlu": (x0, yb, 0.612 + L)}
    # kovan yuvalari (tambur arka yuzu, kok uzayi): Unity'de en yakin 6 kovan dugumune cocuk olarak takilir
    yuvalar = [(x0 + 0.0205 * math.cos(TAU * k / 6 + TAU / 6), yt + 0.0205 * math.sin(TAU * k / 6 + TAU / 6), zt - 0.0805) for k in range(6)]
    kovan = magnum_kovan("MagnumKovan", mats)
    return {"parcalar": [govde, namlu, kabza, horoz, tetik, tambur, yildiz, kol, vidalar, arka_nisan, dugme, kovan], "malzemeler": mats,
            "noktalar": noktalar, "yeniDugumler": {}, "bos": ["aim_front", "flute"],
            "yerel": ["MagnumKovan"], "yerelOlcek": {},  # kovan cocuk dugume takiliyor (dunya olcegi 1): metre kalsin
            "kovanAtama": {"mesh": "MagnumKovan", "dugumler": ["Magnum_Bos_Kovan", "Magnum_Bos_Kovan2", "Magnum_Bos_Kovan3", "Magnum_Bos_Kovan4", "Magnum_Bos_Kovan5", "Magnum_Bos_Kovan6", "Magnum_Bos_Kovan7", "Magnum_Bos_Kovan8", "Magnum_Bos_Kovan9"], "yuvalar": yuvalar},
            "doku": 2048, "goz": (-0.071, 1.656, -0.263)}


def magnum_kovan(ad, mats):
    """revolver kovani, metre: +y boyunca 0..0.03, r 0.0055 (disa aktarirken dugum olcegine bolunur)."""
    p = Parca(ad, mats)
    p.ekle(tornala([(0.0, 0.0), (0.0062, 0.0), (0.0062, 0.05), (0.0055, 0.1), (0.0055, 0.95), (0.0045, 1.0), (0.0, 1.0)], Vector((0, 0, 0)), Vector((0, 0.03, 0)), 16), "S_Pirinc")
    p.ekle(silindir(Vector((0, -0.0003, 0)), Vector((0, 0.0005, 0)), 0.0022, 10), "S_KoyuCelik")  # kapsul
    return p


# ======================================================================= SNIPER - ceviz kundak, altin isleme, oluklu namlu, altin kuleli durbun
def sniper():
    x0 = 0.164
    yb = 1.509          # namlu / surgu ekseni
    mats = [mal_mavi_celik("S_Mavi"),
            mal_isleme("S_IslemeAlici", "sniper_alici.png", (0.30, 0.425, 1.501, 1.524)),
            mal_altin("S_Altin"),
            mal_ceviz("S_Ceviz", acik=(0.16, 0.064, 0.024)),
            mal_ceviz("S_CevizKabza", acik=(0.16, 0.064, 0.024), dama=(0.301, 0.338, 1.345, 1.44, 0.41, 1.39, 0.0017)),
            mal_ceviz("S_CevizKundak", acik=(0.16, 0.064, 0.024), dama=(0.62, 0.82, yb - 0.05, yb - 0.02, 0.0, 0.0, 0.0018)),
            mal_abanoz("S_Abanoz"),
            mal_eloksal("S_Eloksal"),
            mal_lastik("S_Lastik"),
            mal_mercek("S_Mercek"),
            mal_jewel("S_Jewel", x0, yb, 0.0095),
            mal_pirinc("S_Pirinc"),
            mal_metal_parlak("S_Krom", (0.7, 0.7, 0.72)),
            mal_duz("S_Kara", (0.006, 0.006, 0.006), 0.7, 0.0)]
    govde = Parca("rifle.003", mats)
    surgu = Parca("bolt", mats)
    durbun = Parca("scope", mats)
    mermi = Parca("Mermi", mats)
    kovan = Parca("Sniper_Bos_Kovan", mats)

    # ---- namlu: hazne konisi + 6 oluklu agir namlu + uc
    govde.ekle(tornala([(0.0, 0.0), (0.0172, 0.0), (0.0172, 0.4), (0.0138, 1.0), (0.0, 1.0)], R(x0, yb, 0.555), R(x0, yb, 0.625), 32), "S_Mavi")
    govde.ekle(oluklu_namlu(x0, yb, 0.62, 1.165, 0.0138, 0.0124, 6, 0.0026, 0.025), "S_Mavi")
    govde.ekle(koni((x0, yb, 1.16), (x0, yb, 1.226), 0.0124, 0.0121, 32), "S_Mavi")
    # ---- agiz freni: buyuk, altin, iki odali; yan ve ust portlar koyu
    zb, L = 1.222, 0.083
    fren = [(0.0, 0.0), (0.0136, 0.0), (0.0136, 0.04), (0.0172, 0.09), (0.0172, 0.2), (0.0158, 0.23), (0.0158, 0.27), (0.0172, 0.3),
            (0.0172, 0.94), (0.0154, 1.0), (0.007, 1.0), (0.007, 0.8), (0.0, 0.8)]
    govde.ekle(tornala(fren, R(x0, yb, zb), R(x0, yb, zb + L), 36), "S_Altin")
    govde.ekle(silindir(R(x0, yb, zb + 0.8 * L + 0.0004), R(x0, yb, zb + L - 0.0006), 0.0068, 16), "S_Kara")
    for k in range(3):
        zz = zb + 0.04 + k * 0.0155
        for s in (-1, 1):
            govde.ekle(kutu_u((x0 + s * 0.0163, yb, zz), (0.0026, 0.016, 0.0092), 0.0012), "S_Kara")
        govde.ekle(kutu_u((x0, yb + 0.0166, zz), (0.006, 0.0024, 0.0065), 0.001), "S_Kara")
    # ---- alici: silindir, iki yanda altin isleme (malzeme), on somun + altin halka, sag yanda bosaltma penceresi
    govde.ekle(tornala([(0.0, 0.0), (0.0185, 0.0), (0.0195, 0.04), (0.0195, 0.96), (0.0185, 1.0), (0.0, 1.0)], R(x0, yb, 0.295), R(x0, yb, 0.565), 40), "S_IslemeAlici")
    govde.ekle(tornala([(0.0, 0.0), (0.0199, 0.0), (0.0199, 1.0), (0.0, 1.0)], R(x0, yb, 0.562), R(x0, yb, 0.578), 36), "S_Mavi")
    govde.ekle(halka_u((x0, yb, 0.5785), (0, 0, 1), 0.0188, 0.0016, 36, 8), "S_Altin")
    govde.ekle(kutu_u((x0 + 0.0179, yb + 0.004, 0.47), (0.0036, 0.016, 0.078), 0.0012), "S_Kara")
    # durbun tabani + altin vidalar
    govde.ekle(kutu_u((x0, yb + 0.0232, 0.43), (0.019, 0.008, 0.24), 0.0015), "S_Mavi")
    for zz in (0.325, 0.365, 0.495, 0.535):
        govde.ekle(vida((x0, yb + 0.0272, zz), (0, 1, 0), 0.0024, 0.001), "S_Altin")
    # ---- kundak: alici yatagi, on kundak (tirtikli) + altin cizgi + abanoz uc
    govde.ekle(dikdortgen_yol([(0.054, 0.052), (0.056, 0.054), (0.054, 0.052)], [(x0, yb - 0.032, 0.285), (x0, yb - 0.033, 0.42), (x0, yb - 0.034, 0.555)], 0.3), "S_Ceviz")
    on_k = [(0.054, 0.046, yb - 0.035, 0.552), (0.052, 0.046, yb - 0.035, 0.62), (0.05, 0.044, yb - 0.034, 0.75), (0.046, 0.04, yb - 0.032, 0.856)]
    govde.ekle(dikdortgen_yol([(w, h) for w, h, _, _ in on_k], [(x0, cy, z) for _, _, cy, z in on_k], 0.35, 4), "S_CevizKundak")
    govde.ekle(dikdortgen_yol([(0.0466, 0.0406), (0.0466, 0.0406)], [(x0, yb - 0.032, 0.8552), (x0, yb - 0.032, 0.8584)], 0.35, 4), "S_Altin")
    govde.ekle(dikdortgen_yol([(0.046, 0.04), (0.042, 0.036), (0.034, 0.028)], [(x0, yb - 0.032, 0.858), (x0, yb - 0.032, 0.884), (x0, yb - 0.031, 0.893)], 0.4, 4), "S_Abanoz")
    # altin kayis halkalari
    govde.ekle(boru((x0, yb - 0.055, 0.80), (x0, yb - 0.062, 0.80), 0.0032, 12), "S_Altin")
    govde.ekle(halka_u((x0, yb - 0.066, 0.80), (1, 0, 0), 0.006, 0.0014, 18, 6), "S_Altin")
    # ---- kabza: dik, ceviz tirtikli, altin ara cizgi + abanoz kapak
    kabza_yol = [(x0, yb - 0.05, 0.348), (x0, 1.415, 0.332), (x0, 1.37, 0.312), (x0, 1.333, 0.296)]
    govde.ekle(dikdortgen_yol([(0.034, 0.05), (0.036, 0.053), (0.038, 0.054), (0.037, 0.05)], kabza_yol, 0.38, 4), "S_CevizKabza")
    yon = (0.296 - 0.312, 1.333 - 1.37)
    a1, a2, a3 = uzat((0.296, 1.333), yon, -0.0008), uzat((0.296, 1.333), yon, 0.0022), uzat((0.296, 1.333), yon, 0.013)
    govde.ekle(dikdortgen_yol([(0.0376, 0.0506), (0.0376, 0.0506)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.38, 4), "S_Altin")
    govde.ekle(dikdortgen_yol([(0.037, 0.05), (0.032, 0.043)], [(x0, a2[1], a2[0]), (x0, a3[1], a3[0])], 0.42, 4), "S_Abanoz")
    # tetik korkulugu + altin tetik
    korkuluk = [(0.37, yb - 0.055), (0.37, 1.40), (0.385, 1.39), (0.43, 1.39), (0.445, 1.40), (0.445, yb - 0.055), (0.437, yb - 0.055), (0.437, 1.405), (0.43, 1.398), (0.385, 1.398), (0.378, 1.405), (0.378, yb - 0.055)]
    govde.ekle(yan_profil(korkuluk, x0, 0.009, 0.001), "S_Mavi")
    govde.ekle(yan_profil([(0.396, 1.452), (0.404, 1.452), (0.41, 1.43), (0.408, 1.412), (0.402, 1.41), (0.398, 1.425), (0.394, 1.44)], x0, 0.006, 0.0005), "S_Altin")
    # sarjor (kisa kutu) + altin taban
    govde.ekle(kutu_u((x0, yb - 0.068, 0.47), (0.032, 0.03, 0.082), 0.003), "S_Mavi")
    govde.ekle(kutu_u((x0, yb - 0.0835, 0.47), (0.034, 0.004, 0.085), 0.0015), "S_Altin")
    # ---- dipcik: basparmak delikli ceviz. Bilek ust cizgisi surgunun geri yolunun altinda kalir (atista surgu 11.6 cm geri
    # gelir); sirt ondan sonra yukselir (Monte Carlo). Ust kopru alici arkasindan, alt kopru kabza dibinden govdeye.
    dip = [(0.235, 1.409, 0.1655, 0.044), (0.14, 1.408, 0.172, 0.045), (0.06, 1.4195, 0.215, 0.046), (-0.05, 1.418, 0.228, 0.047), (-0.078, 1.418, 0.23, 0.047)]
    govde.ekle(dikdortgen_yol([(w, h) for _, _, h, w in dip], [(x0, cy, z) for z, cy, _, _ in dip], 0.3, 4), "S_Ceviz")
    govde.ekle(dikdortgen_yol([(0.042, 0.044), (0.043, 0.045), (0.044, 0.046)], [(x0, 1.4695, 0.31), (x0, 1.469, 0.27), (x0, 1.469, 0.225)], 0.38, 4), "S_Ceviz")
    govde.ekle(dikdortgen_yol([(0.04, 0.036), (0.042, 0.038)], [(x0, 1.349, 0.30), (x0, 1.348, 0.225)], 0.4, 4), "S_Ceviz")
    # ayarli yanak yastigi: sirtin uzerinde, surgu yolunun gerisinde; altin direkler
    govde.ekle(dikdortgen_yol([(0.034, 0.015), (0.036, 0.016), (0.034, 0.015)], [(x0, 1.5435, 0.052), (x0, 1.5445, 0.0), (x0, 1.5435, -0.062)], 0.45, 3), "S_Ceviz")
    for zz in (0.03, -0.04):
        govde.ekle(boru((x0, 1.528, zz), (x0, 1.537, zz), 0.0032, 14), "S_Altin")
    govde.ekle(dikdortgen_yol([(0.0476, 0.2312), (0.0476, 0.2312)], [(x0, 1.418, -0.0778), (x0, 1.418, -0.0806)], 0.3, 3), "S_Altin")
    govde.ekle(dikdortgen_yol([(0.047, 0.23), (0.046, 0.226)], [(x0, 1.418, -0.0805), (x0, 1.418, -0.098)], 0.3, 3), "S_Lastik")
    govde.ekle(boru((x0, 1.307, 0.05), (x0, 1.30, 0.05), 0.0032, 12), "S_Altin")
    govde.ekle(halka_u((x0, 1.296, 0.05), (1, 0, 0), 0.006, 0.0014, 18, 6), "S_Altin")
    # ---- katlanmis bipod (eloksal) + altin ayar topuzlari
    govde.ekle(kutu_u((x0, yb - 0.062, 0.835), (0.03, 0.014, 0.03), 0.002), "S_Eloksal")
    for s in (-1, 1):
        govde.ekle(boru((x0 + s * 0.013, yb - 0.064, 0.832), (x0 + s * 0.017, yb - 0.06, 0.60), 0.0045, 12), "S_Eloksal")
        govde.ekle(boru((x0 + s * 0.017, yb - 0.06, 0.60), (x0 + s * 0.017, yb - 0.06, 0.588), 0.0056, 12), "S_Lastik")
        govde.ekle(boru((x0 + s * 0.015, yb - 0.062, 0.835), (x0 + s * 0.021, yb - 0.062, 0.835), 0.0042, 16, pah=0.0007), "S_Altin")
    # ---- surgu (dugum): jewel govde, mavi celik arka kapak + altin halka, eloksal kol, abanoz topuz + altin bilezik
    surgu.ekle(tornala([(0.0, 0.0), (0.0085, 0.0), (0.0095, 0.06), (0.0095, 0.94), (0.0085, 1.0), (0.0, 1.0)], R(x0, yb, 0.30), R(x0, yb, 0.53), 28), "S_Jewel")
    surgu.ekle(tornala([(0.0, 0.0), (0.0105, 0.0), (0.0128, 0.25), (0.0128, 0.8), (0.012, 1.0), (0.0, 1.0)], R(x0, yb, 0.268), R(x0, yb, 0.302), 28), "S_Mavi")
    surgu.ekle(halka_u((x0, yb, 0.2965), (0, 0, 1), 0.0128, 0.0011, 28, 6), "S_Altin")
    surgu.ekle(boru((x0, yb + 0.004, 0.262), (x0, yb + 0.004, 0.27), 0.0022, 10), "S_Altin")
    surgu.ekle(elips_yol([(0.011, 0.008), (0.0095, 0.0075), (0.0085, 0.007)], [(x0 + 0.008, yb, 0.385), (x0 + 0.03, yb - 0.007, 0.39), (x0 + 0.044, yb - 0.019, 0.395)], 14), "S_Mavi")
    surgu.ekle(halka_u((x0 + 0.0445, yb - 0.0195, 0.395), (0.6, -0.8, 0.0), 0.0058, 0.0013, 18, 6), "S_Altin")
    surgu.ekle(kure_u((x0 + 0.05, yb - 0.025, 0.396), 0.0098, 18, 12), "S_Abanoz")
    # ---- durbun: eloksal govde, altin bantlar, tirtikli altin buyutme halkasi ve kule kapaklari, kaplamali mercekler
    ys = 1.556
    durbun.ekle(halka_tup((x0, ys), 0.304, 0.32, 0.0158, 0.0205, 36), "S_Lastik")
    durbun.ekle(silindir(R(x0, ys, 0.3135), R(x0, ys, 0.3145), 0.0158, 36), "S_Mercek")
    durbun.ekle(tornala([(0.0, 0.0), (0.0205, 0.0), (0.0214, 0.35), (0.0214, 0.8), (0.019, 0.95), (0.0175, 1.0), (0.0, 1.0)], R(x0, ys, 0.32), R(x0, ys, 0.372), 40), "S_Eloksal")
    durbun.ekle(halka_u((x0, ys, 0.3215), (0, 0, 1), 0.0207, 0.0011, 44, 6), "S_Altin")
    durbun.ekle(tornala([(0.0, 0.0), (0.0176, 0.0), (0.0176, 1.0), (0.0, 1.0)], R(x0, ys, 0.371), R(x0, ys, 0.393), 40), "S_Altin")
    tirtik(durbun, "S_Altin", (x0, ys, 0.382), (0, 0, 1), 0.0176, 0.016, 44, 0.0011, 0.0014)
    durbun.ekle(tornala([(0.0, 0.0), (0.0155, 0.0), (0.0155, 1.0), (0.0, 1.0)], R(x0, ys, 0.392), R(x0, ys, 0.59), 40), "S_Eloksal")
    obj = [(0.0, 0.0), (0.0155, 0.0), (0.0155, 0.05), (0.0262, 0.38), (0.0262, 0.96), (0.0248, 1.0), (0.0228, 1.0), (0.0228, 0.94), (0.0, 0.94)]
    durbun.ekle(tornala(obj, R(x0, ys, 0.585), R(x0, ys, 0.675), 48), "S_Eloksal")
    zm = 0.585 + 0.94 * 0.09
    durbun.ekle(silindir(R(x0, ys, zm + 0.0003), R(x0, ys, zm + 0.0008), 0.0228, 48), "S_Mercek")
    durbun.ekle(halka_u((x0, ys, 0.6195), (0, 0, 1), 0.0263, 0.0012, 52, 6), "S_Altin")
    durbun.ekle(halka_u((x0, ys, 0.6742), (0, 0, 1), 0.0252, 0.0014, 52, 6), "S_Altin")
    # kule yuvasi + kuleler
    durbun.ekle(kutu_u((x0, ys, 0.47), (0.034, 0.034, 0.042), 0.009, 3), "S_Eloksal")
    for eksen in ((0, 1, 0), (1, 0, 0)):
        ex, ey, ez = eksen
        b0 = (x0 + ex * 0.015, ys + ey * 0.015, 0.47)
        b1 = (x0 + ex * 0.025, ys + ey * 0.025, 0.47)
        b2 = (x0 + ex * 0.0345, ys + ey * 0.0345, 0.47)
        durbun.ekle(boru(b0, b1, 0.0105, 28), "S_Eloksal")
        durbun.ekle(boru(b1, b2, 0.0118, 32, pah=0.0012), "S_Altin")
        orta = (x0 + ex * 0.0297, ys + ey * 0.0297, 0.47)
        tirtik(durbun, "S_Altin", orta, eksen, 0.0118, 0.0075, 32, 0.0011, 0.0013)
    durbun.ekle(boru((x0 - 0.015, ys, 0.47), (x0 - 0.026, ys, 0.47), 0.0095, 28, pah=0.001), "S_Eloksal")
    durbun.ekle(halka_u((x0 - 0.0262, ys, 0.47), (1, 0, 0), 0.0092, 0.0011, 28, 6), "S_Altin")
    # bilezikler: eloksal halka + taban, altin vidalar ve somun
    for z in (0.405, 0.555):
        durbun.ekle(halka_tup((x0, ys), z - 0.007, z + 0.007, 0.0155, 0.0192, 40), "S_Eloksal")
        durbun.ekle(kutu_u((x0, 1.5435, z), (0.026, 0.016, 0.014), 0.002), "S_Eloksal")
        for s in (-1, 1):
            durbun.ekle(vida((x0 + s * 0.0188, ys + 0.004, z), (s, 0, 0), 0.0022, 0.0012), "S_Altin")
        durbun.ekle(boru((x0 + 0.013, 1.541, z), (x0 + 0.0172, 1.541, z), 0.0034, 6), "S_Altin")
    # ---- mermi / bos kovan (dugum-yerel, metre; disa aktarirken dugum olcegine bolunur)
    mermi.ekle(tornala([(0.0, 0.0), (0.0063, 0.0), (0.0063, 0.05), (0.0057, 0.08), (0.0057, 0.55), (0.0045, 0.62), (0.0036, 0.68), (0.0033, 0.8), (0.0, 1.0)], Vector((0, 0, 0)), Vector((0, 0.075, 0)), 16), "S_Pirinc")
    mermi.ekle(silindir(Vector((0, 0.045, 0)), Vector((0, 0.075, 0)), 0.0034, 14, r2=0.0008), "S_Krom")
    kovan.ekle(tornala([(0.0, 0.0), (0.0105, 0.0), (0.0105, 0.05), (0.0095, 0.08), (0.0095, 0.8), (0.006, 0.9), (0.006, 1.0), (0.0, 1.0)], Vector((0, 0, 0)), Vector((0, 0.058, 0)), 16), "S_Pirinc")
    noktalar = {"Namlu": (x0, yb, zb + L)}
    return {"parcalar": [govde, surgu, durbun, mermi, kovan], "malzemeler": mats, "noktalar": noktalar, "yeniDugumler": {}, "bos": [],
            "yerel": ["Mermi", "Sniper_Bos_Kovan"], "yerelOlcek": {"Mermi": (0.6, 0.6, 0.6), "Sniper_Bos_Kovan": (0.5, 0.89, 0.5)},
            "doku": 4096, "goz": (-0.071, 1.656, -0.268)}


# ======================================================================= POMPALI (kisa namlulu cift kirma) - renkli sertlestirme, gul isleme, sam isi namlu
def ust_profil(profil_xz, y_merkez, kalinlik, pah=0.0, pah_seg=2):
    """Unity ust gorunus profili [(x, z)] y boyunca ekstrude (ust mandal gibi yatay parcalar)."""
    return ekstrude(profil_xz, kalinlik, "z", R(0, y_merkez, 0), pah, pah_seg)


def pompali():
    xs, xd = 0.1148, 0.1505        # sol / sag namlu eksenleri
    x0 = (xs + xd) / 2
    yb = 1.470
    mats = [mal_renk_sertlestirme("S_Sertlestirme"),
            mal_isleme("S_IslemeYan", "pompali_yan.png", (0.648, 0.742, 1.438, 1.473), taban_turu="sertlestirme"),
            mal_sam("S_Sam"),
            mal_mavi_celik("S_Mavi"),
            mal_altin("S_Altin"),
            mal_ceviz("S_CevizKabza", acik=(0.15, 0.06, 0.022), dama=(0.53, 0.665, 1.425, 1.461, 0.0, 0.0, 0.0026, 0.24, 0.6), dama_turu="pul"),
            mal_ceviz("S_CevizKundak", acik=(0.15, 0.06, 0.022), dama=(0.80, 0.925, yb - 0.038, yb - 0.02, 0.0, 0.0, 0.0026), dama_turu="pul"),
            mal_abanoz("S_Abanoz"),
            mal_pirinc("S_Pirinc"),
            mal_duz("S_Kovan", (0.55, 0.09, 0.05), 0.55),
            mal_celik("S_KoyuCelik", (0.12, 0.12, 0.13), 0.4),
            mal_duz("S_Kara", (0.005, 0.005, 0.005), 0.75, 0.0)]
    govde = Parca("handle_low", mats)
    namlular = Parca("barrel_low", mats)
    horoz_sol = Parca("HorozSol", mats)
    horoz_sag = Parca("HorozSag", mats)

    # --- namlular: sam isi celik, agizlari karanlik; ust sirtta altin kakma cizgi ve altin boncuk
    for x in (xs, xd):
        namlular.ekle(tornala([(0.0, 0.0), (0.0145, 0.0), (0.0145, 0.12), (0.0125, 0.16), (0.0115, 0.95), (0.011, 1.0), (0.0, 1.0)], R(x, yb, 0.746), R(x, yb, 1.069), 32), "S_Sam")
        namlular.ekle(boru((x, yb, 1.0683), (x, yb, 1.0697), 0.0082, 16), "S_Kara")
    namlular.ekle(dikdortgen_yol([(0.014, 0.006), (0.0125, 0.0055)], [(x0, yb + 0.0135, 0.75), (x0, yb + 0.012, 1.065)], 0.3), "S_Mavi")
    namlular.ekle(kutu_u((x0, yb + 0.0168, 0.79), (0.0045, 0.0009, 0.075)), "S_Altin")
    namlular.ekle(kure_u((x0, yb + 0.0172, 1.058), 0.0022, 12, 8), "S_Altin")
    namlular.ekle(dikdortgen_yol([(0.012, 0.012), (0.011, 0.011)], [(x0, yb - 0.008, 0.75), (x0, yb - 0.0075, 1.065)], 0.3), "S_Mavi")
    namlular.ekle(kutu_u((x0, yb - 0.026, 0.765), (0.04, 0.028, 0.045), 0.004), "S_Mavi")   # namlu topugu (alt kolda)
    # --- on kundak: ince ceviz, pul tirtikli; arkada sertlestirilmis demir, onde altin cizgi + abanoz uc + altin itme dugmesi
    namlular.ekle(dikdortgen_yol([(0.036, 0.024), (0.038, 0.026)], [(x0, yb - 0.026, 0.775), (x0, yb - 0.027, 0.795)], 0.35, 3), "S_Sertlestirme")
    on_k = [(0.036, 0.024, yb - 0.027, 0.794), (0.038, 0.026, yb - 0.028, 0.83), (0.038, 0.027, yb - 0.0285, 0.89), (0.034, 0.024, yb - 0.027, 0.94)]
    namlular.ekle(dikdortgen_yol([(w, h) for w, h, _, _ in on_k], [(x0, cy, z) for _, _, cy, z in on_k], 0.4, 4), "S_CevizKundak")
    namlular.ekle(dikdortgen_yol([(0.0342, 0.0242), (0.0342, 0.0242)], [(x0, yb - 0.027, 0.9395), (x0, yb - 0.027, 0.9418)], 0.4, 4), "S_Altin")
    namlular.ekle(dikdortgen_yol([(0.034, 0.024), (0.03, 0.02), (0.022, 0.014)], [(x0, yb - 0.027, 0.9415), (x0, yb - 0.027, 0.958), (x0, yb - 0.026, 0.965)], 0.45, 4), "S_Abanoz")
    namlular.ekle(boru((x0, yb - 0.026, 0.9645), (x0, yb - 0.026, 0.9675), 0.003, 14), "S_Altin")
    # --- govde: namlu arkasi (dik kama) tam boy, alt kol namlularin altinda one uzanir; ustte namlu arkasinda iki "cit" kubbesi
    alici = [(0.688, 1.437), (0.698, 1.432), (0.80, 1.432), (0.805, 1.437), (0.805, 1.4505), (0.745, 1.4505), (0.745, 1.478), (0.738, 1.481), (0.70, 1.481), (0.688, 1.474)]
    govde.ekle(yan_profil(alici, x0, 0.05, 0.003, 3), "S_Sertlestirme")
    for x in (xs, xd):
        govde.ekle(tornala([(0.0, 0.0), (0.006, 0.05), (0.0125, 0.3), (0.0158, 0.65), (0.0168, 1.0), (0.0, 1.0)], R(x, yb, 0.718), R(x, yb, 0.745), 32), "S_Sertlestirme")
        govde.ekle(boru((x, yb + 0.011, 0.7315), (x, yb + 0.0152, 0.7285), 0.0022, 12), "S_Altin")   # atis pimi
    # yan kilit plakalari: altin gul isleme (malzeme), arka kuyrugu kabzaya biner
    yan = [(0.645, 1.452), (0.652, 1.44), (0.665, 1.4365), (0.742, 1.4365), (0.742, 1.4745), (0.70, 1.4745), (0.672, 1.471), (0.655, 1.465)]
    for s in (-1, 1):
        govde.ekle(yan_profil(yan, x0 + s * 0.0256, 0.0022, 0.0005), "S_IslemeYan")
        govde.ekle(vida((x0 + s * 0.0268, 1.4405, 0.738), (s, 0, 0), 0.0018, 0.0008), "S_Altin")
        govde.ekle(vida((x0 + s * 0.0268, 1.462, 0.668), (s, 0, 0), 0.0018, 0.0008), "S_Altin")
    # ust kuyruk + kivrik ust mandal (ucu altin)
    govde.ekle(dikdortgen_yol([(0.024, 0.006), (0.02, 0.006), (0.014, 0.005)], [(x0, 1.4795, 0.712), (x0, 1.477, 0.67), (x0, 1.471, 0.64)], 0.4, 3), "S_Sertlestirme")
    kol_profil = [(x0 - 0.004, 0.728), (x0 + 0.004, 0.728), (x0 + 0.005, 0.70), (x0 + 0.012, 0.684), (x0 + 0.021, 0.676), (x0 + 0.023, 0.682), (x0 + 0.016, 0.692), (x0 + 0.0045, 0.704), (x0 - 0.004, 0.71)]
    govde.ekle(ust_profil(kol_profil, 1.4835, 0.004, 0.0008), "S_Sertlestirme")
    govde.ekle(kure(R(x0 + 0.022, 1.4842, 0.679), 0.0045, 16, 10, (1.0, 1.0, 0.75)), "S_Altin")
    # --- tetik korkulugu (mavi celik, kabza altina uzanan kuyruk) + iki altin tetik
    korkuluk = [(0.645, 1.432), (0.645, 1.395), (0.66, 1.385), (0.715, 1.385), (0.73, 1.4), (0.73, 1.432), (0.722, 1.432), (0.722, 1.405), (0.715, 1.393), (0.66, 1.393), (0.653, 1.4), (0.653, 1.432)]
    govde.ekle(yan_profil(korkuluk, x0, 0.009, 0.001), "S_Mavi")
    govde.ekle(dikdortgen_yol([(0.012, 0.003), (0.01, 0.003)], [(x0, 1.429, 0.65), (x0, 1.417, 0.598)], 0.3, 2), "S_Mavi")
    for z in (0.668, 0.69):
        govde.ekle(yan_profil([(z - 0.004, 1.432), (z + 0.004, 1.432), (z + 0.0065, 1.414), (z + 0.004, 1.401), (z - 0.002, 1.398), (z - 0.004, 1.41)], x0, 0.005, 0.0006), "S_Altin")
    # --- kusbasi kabza: ceviz, pul tirtikli; ucunda altin kapak, altinda altin kayis halkasi, yanlarda altin oval
    kb = [(0.70, 1.462, 0.046, 0.05), (0.655, 1.455, 0.044, 0.05), (0.61, 1.444, 0.042, 0.05), (0.565, 1.432, 0.043, 0.052),
          (0.525, 1.42, 0.045, 0.056), (0.495, 1.41, 0.047, 0.062), (0.476, 1.399, 0.045, 0.064)]
    govde.ekle(dikdortgen_yol([(w, h) for _, _, w, h in kb], [(x0, y, z) for z, y, _, _ in kb], 0.45, 4), "S_CevizKabza")
    yon = (0.476 - 0.495, 1.399 - 1.41)
    a1, a2 = uzat((0.476, 1.399), yon, -0.0008), uzat((0.476, 1.399), yon, 0.0065)
    govde.ekle(dikdortgen_yol([(0.0455, 0.0645), (0.041, 0.057)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.45, 4), "S_Altin")
    govde.ekle(boru((x0, 1.3705, 0.487), (x0, 1.366, 0.487), 0.0022, 10), "S_Altin")
    govde.ekle(halka_u((x0, 1.3605, 0.487), (1, 0, 0), 0.0058, 0.0014, 20, 8), "S_Altin")
    for s in (-1, 1):
        govde.ekle(kure(R(x0 + s * 0.0232, 1.407, 0.503), 0.0075, 20, 10, (0.12, 1.5, 1.0)), "S_Altin")
    # --- dis horozlar (yan kilit plakalarinin disinda; pivot (x0+-0.0286, 1.466, 0.70)): ates edilmis duruşta modellendi, burun
    # cit ustundeki atis pimine iceri uzanir; SilahMekanik kurulu iken 34 derece geri yatirir
    hr = [(0.693, 1.459), (0.707, 1.459), (0.713, 1.468), (0.718, 1.478), (0.725, 1.484), (0.731, 1.487), (0.729, 1.4915), (0.719, 1.4905),
          (0.709, 1.4905), (0.699, 1.496), (0.689, 1.506), (0.679, 1.513), (0.672, 1.5095), (0.678, 1.5), (0.687, 1.488), (0.691, 1.472)]
    for s, parca in ((-1, horoz_sol), (1, horoz_sag)):
        x = x0 + s * 0.0286
        parca.ekle(yan_profil(hr, x, 0.006, 0.0008), "S_Sertlestirme")
        parca.ekle(kutu_u((x0 + s * 0.0233, 1.4885, 0.7255), (0.0106, 0.0042, 0.0058), 0.0012), "S_Sertlestirme")   # iceri burun
        for zz in (0.6795, 0.6825, 0.6855):
            parca.ekle(kutu_u((x, 1.5133 - 0.7 * (zz - 0.679), zz), (0.0068, 0.0011, 0.0011), 0.0003), "S_Sertlestirme")   # spur tirtigi
        parca.ekle(silindir(R(x - s * 0.0031, 1.466, 0.70), R(x + s * 0.0031, 1.466, 0.70), 0.0035, 16), "S_Altin")   # pivot vidasi
    noktalar = {"Namlu": (x0, yb + 0.003, 1.075), "NamluSag": (xd, yb, 1.075), "NamluSol": (xs, yb, 1.075)}
    kovan1 = pompali_kovan("Cylinder (1)", mats)
    kovan2 = pompali_kovan("Cylinder (2)", mats)
    return {"parcalar": [govde, namlular, horoz_sol, horoz_sag, kovan1, kovan2], "malzemeler": mats, "noktalar": noktalar,
            "yeniDugumler": {"HorozSol": {"ust": "Pompalı/model/handle_low", "pivot": (x0 - 0.0286, 1.466, 0.70)},
                             "HorozSag": {"ust": "Pompalı/model/handle_low", "pivot": (x0 + 0.0286, 1.466, 0.70)}}, "bos": [],
            "yerel": ["Cylinder (1)", "Cylinder (2)"], "yerelOlcek": {"Cylinder (1)": (0.0234, 0.0324, 0.0162), "Cylinder (2)": (0.0234, 0.0324, 0.0162)},
            "doku": 4096, "goz": (-0.127, 1.65, -0.097)}


def pompali_kovan(ad, mats):
    """av fisegi, metre: +y boyunca 0..0.065, r 0.0095; pirinc dip + kirmizi govde (disa aktarirken dugum olcegine bolunur)."""
    p = Parca(ad, mats)
    p.ekle(tornala([(0.0, 0.0), (0.0095, 0.0), (0.0095, 0.16), (0.0088, 0.2), (0.0088, 0.95), (0.0075, 1.0), (0.0, 1.0)], Vector((0, 0.0095, 0)), Vector((0, 0.065, 0)), 16), "S_Kovan")
    p.ekle(tornala([(0.0, 0.0), (0.0103, 0.0), (0.0103, 0.3), (0.0097, 0.5), (0.0097, 1.0), (0.0, 1.0)], Vector((0, 0, 0)), Vector((0, 0.011, 0)), 16), "S_Pirinc")
    p.ekle(silindir(Vector((0, -0.0003, 0)), Vector((0, 0.0005, 0)), 0.0028, 10), "S_KoyuCelik")  # kapsul
    return p


SILAHLAR = {"FPS-AK47": keles, "Magnum": magnum, "Sniper": sniper, "Pompalı": pompali}
