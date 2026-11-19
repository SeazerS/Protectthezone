# Silah modelleri icin ortak araclar (Blender 4.x, bpy/bmesh): geometri yardimcilari, malzemeler, UV, pisirme, OBJ yazimi.
# Koordinat: Unity kok uzayi (x sag, y yukari, z ileri) -> Blender (x, z=ileri -> y, y=yukari -> z): B = (ux, uz, uy).
# Her parca ayri obje; Unity'de dugum-yerel uzaya SilahModelKurulum.cs ceviriyor.
import bpy
import bmesh
import math
import os
import json
from mathutils import Vector, Matrix

TAU = math.tau

# 17.11: SADE = True desenleri biraz sadelestirir (ince cizik / leke / ceviz figuru yumusak, tirtik iri aralikli, sam isi ve renk sertlestirme sakin);
# SILAH_DESEN=yogun ortam degiskeniyle 04.11 yogun hali uretilir
SADE = os.environ.get("SILAH_DESEN", "sade") != "yogun"


def U(ux, uy, uz):
    """Unity kok uzayindan Blender'a."""
    return Vector((ux, uz, uy))


def V3(p):
    return p if isinstance(p, Vector) else Vector(p)


# ------------------------------------------------------------------ sahne
def sahne_temizle():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for blok in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.objects):
        for x in list(blok):
            try:
                blok.remove(x)
            except Exception:
                pass


# ------------------------------------------------------------------ geometri (bmesh)
class Parca:
    """Bir Unity dugumune gidecek ag: bmesh gruplari + malzeme indeksleri."""

    def __init__(self, ad, malzemeler):
        self.ad = ad
        self.malzemeler = malzemeler  # [Material] - indeks sirasi
        self.gruplar = []

    def mal(self, ad):
        for i, m in enumerate(self.malzemeler):
            if m.name == ad:
                return i
        raise KeyError(ad)

    def ekle(self, bm2, mal_ad, puruzsuz=True):
        """bm2 geometrisini ekler (bm2 obje() sirasinda tuketilir)."""
        self.gruplar.append((bm2, self.mal(mal_ad), puruzsuz))
        return bm2

    def obje(self, koleksiyon=None, aci=40.0):
        hepsi = bmesh.new()
        for bm, idx, sm in self.gruplar:
            for f in bm.faces:
                f.material_index = idx
                f.smooth = sm
            gecici = bpy.data.meshes.new("gecici")
            bm.to_mesh(gecici)
            hepsi.from_mesh(gecici)
            bpy.data.meshes.remove(gecici)
            bm.free()
        # keskin kenarlar aciya gore: 4.1+ 'da yumusak yuz + keskin kenar = bolunmus normal
        esik = math.cos(math.radians(aci))
        hepsi.normal_update()
        for e in hepsi.edges:
            if len(e.link_faces) == 2:
                f1, f2 = e.link_faces
                if f1.normal.dot(f2.normal) < esik:
                    e.smooth = False
            else:
                e.smooth = False
        me = bpy.data.meshes.new(self.ad)
        hepsi.to_mesh(me)
        hepsi.free()
        me.update()
        for m in self.malzemeler:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.ad, me)
        (koleksiyon or bpy.context.scene.collection).objects.link(ob)
        return ob


def _donustur(bm, M):
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    return bm


def eksen_matrisi(a, b, olcek=1.0):
    """a->b dogrultusunu +Z yapan donusum: yerel z boyunca [0,|b-a|]."""
    a, b = V3(a), V3(b)
    d = b - a
    L = d.length
    q = d.normalized().to_track_quat("Z", "Y")
    return Matrix.Translation(a) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((olcek, olcek, 1.0, 1.0)), L


def silindir(a, b, r, seg=24, r2=None, kapak=True, pah=0.0):
    """a'dan b'ye silindir (r2 verilirse koni). Pah: uclarda kucuk pah (metre)."""
    bm = bmesh.new()
    M, L = eksen_matrisi(a, b)
    r2 = r if r2 is None else r2
    halkalar = []
    zler = [0.0, L]
    rler = [r, r2]
    if pah > 0:
        zler = [0.0, pah, L - pah, L]
        rler = [r - pah, r, r2, r2 - pah]
    for z, rr in zip(zler, rler):
        halkalar.append([bm.verts.new((rr * math.cos(TAU * i / seg), rr * math.sin(TAU * i / seg), z)) for i in range(seg)])
    for h0, h1 in zip(halkalar[:-1], halkalar[1:]):
        for i in range(seg):
            bm.faces.new((h0[i], h0[(i + 1) % seg], h1[(i + 1) % seg], h1[i]))
    if kapak:
        bm.faces.new(list(reversed(halkalar[0])))
        bm.faces.new(halkalar[-1])
    bm.normal_update()
    return _donustur(bm, M)


def tornala(profil, a, b, seg=32, kapali=True):
    """profil: [(r, t)] t 0..1 (a->b boyunca oran) - donel cisim (namlu, tambur, topuz)."""
    bm = bmesh.new()
    M, L = eksen_matrisi(a, b)
    halkalar = []
    for r, t in profil:
        if r <= 1e-6:
            halkalar.append([bm.verts.new((0.0, 0.0, t * L))] * seg)
        else:
            halkalar.append([bm.verts.new((r * math.cos(TAU * i / seg), r * math.sin(TAU * i / seg), t * L)) for i in range(seg)])
    for h0, h1 in zip(halkalar[:-1], halkalar[1:]):
        for i in range(seg):
            vs = [h0[i], h0[(i + 1) % seg], h1[(i + 1) % seg], h1[i]]
            # tekil noktalar (r=0) ucgen olur
            uniq = []
            for v in vs:
                if v not in uniq:
                    uniq.append(v)
            if len(uniq) >= 3:
                try:
                    bm.faces.new(uniq)
                except ValueError:
                    pass
    if kapali:
        if profil[0][0] > 1e-6:
            bm.faces.new(list(reversed(halkalar[0])))
        if profil[-1][0] > 1e-6:
            bm.faces.new(halkalar[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.normal_update()
    return _donustur(bm, M)


def kutu(merkez, boyut, pah=0.0, pah_seg=2, donus=None):
    """eksenlere hizali kutu (pah: kenar yuvarlatma, metre). donus: Matrix (merkez etrafinda)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    sx, sy, sz = boyut
    bmesh.ops.scale(bm, vec=(sx, sy, sz), verts=bm.verts)
    if pah > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(pah, min(sx, sy, sz) * 0.45), segments=pah_seg, profile=0.7, affect="EDGES")
    M = Matrix.Translation(V3(merkez))
    if donus is not None:
        M = M @ donus
    return _donustur(bm, M)


def ekstrude(profil2d, kalinlik, eksen="x", merkez=(0, 0, 0), pah=0.0, pah_seg=2):
    """2B kapali profil (u,v) listesi, 'kalinlik' boyunca ekstrude. eksen 'x': profil (y,z) duzleminde, kalinlik x'te.
    Donusler yerel: eksen=x -> u->y, v->z; eksen=y -> u->x, v->z; eksen=z -> u->x, v->y."""
    bm = bmesh.new()
    n = len(profil2d)
    alt = []
    ust = []
    for (u, v) in profil2d:
        if eksen == "x":
            alt.append(bm.verts.new((-kalinlik / 2, u, v)))
            ust.append(bm.verts.new((kalinlik / 2, u, v)))
        elif eksen == "y":
            alt.append(bm.verts.new((u, -kalinlik / 2, v)))
            ust.append(bm.verts.new((u, kalinlik / 2, v)))
        else:
            alt.append(bm.verts.new((u, v, -kalinlik / 2)))
            ust.append(bm.verts.new((u, v, kalinlik / 2)))
    try:
        bm.faces.new(alt)
        bm.faces.new(list(reversed(ust)))
    except ValueError:
        pass
    for i in range(n):
        bm.faces.new((alt[(i + 1) % n], alt[i], ust[i], ust[(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if pah > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=pah, segments=pah_seg, profile=0.7, affect="EDGES")
    bm.normal_update()
    return _donustur(bm, Matrix.Translation(V3(merkez)))


def loft(kesitler, kapali_uclar=True):
    """kesitler: [[Vector,...], ...] ayni sayida noktali halkalar (dunya koordinati). Aralari dortgenlerle orulur."""
    bm = bmesh.new()
    halkalar = [[bm.verts.new(tuple(p)) for p in k] for k in kesitler]
    n = len(kesitler[0])
    for h0, h1 in zip(halkalar[:-1], halkalar[1:]):
        for i in range(n):
            bm.faces.new((h0[i], h0[(i + 1) % n], h1[(i + 1) % n], h1[i]))
    if kapali_uclar:
        bm.faces.new(list(reversed(halkalar[0])))
        bm.faces.new(halkalar[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    return bm


def kesit_dikdortgen(merkez, sag, yukari, w, h, pah=0.0, n_pah=3):
    """merkez etrafinda, 'sag' ve 'yukari' vektorleriyle dikdortgen halka (pah: kose yuvarlatma)."""
    merkez, sag, yukari = V3(merkez), V3(sag).normalized(), V3(yukari).normalized()
    pts = []
    if pah <= 0:
        for (su, sv) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            pts.append(merkez + sag * (su * w / 2) + yukari * (sv * h / 2))
        return pts
    pah = min(pah, w / 2, h / 2)
    koseler = [(w / 2 - pah, -(h / 2 - pah), 0.0), (w / 2 - pah, h / 2 - pah, 0.25), (-(w / 2 - pah), h / 2 - pah, 0.5), (-(w / 2 - pah), -(h / 2 - pah), 0.75)]
    for (cu, cv, bas) in koseler:
        for k in range(n_pah + 1):
            a = TAU * (bas - 0.25 + 0.25 * k / n_pah)
            pts.append(merkez + sag * (cu + pah * math.cos(a)) + yukari * (cv + pah * math.sin(a)))
    return pts


def kesit_elips(merkez, sag, yukari, w, h, seg=16, faz=0.0):
    merkez, sag, yukari = V3(merkez), V3(sag).normalized(), V3(yukari).normalized()
    return [merkez + sag * (w / 2 * math.cos(TAU * i / seg + faz)) + yukari * (h / 2 * math.sin(TAU * i / seg + faz)) for i in range(seg)]


def simit(merkez, eksen, R, r, seg=24, kesit=10):
    bm = bmesh.new()
    bmesh.ops.create_torus if hasattr(bmesh.ops, "create_torus") else None
    # elle
    halkalar = []
    for i in range(seg):
        a = TAU * i / seg
        c = Vector((R * math.cos(a), R * math.sin(a), 0.0))
        yon = Vector((math.cos(a), math.sin(a), 0.0))
        halkalar.append([bm.verts.new(c + yon * (r * math.cos(TAU * j / kesit)) + Vector((0, 0, r * math.sin(TAU * j / kesit)))) for j in range(kesit)])
    for i in range(seg):
        h0, h1 = halkalar[i], halkalar[(i + 1) % seg]
        for j in range(kesit):
            bm.faces.new((h0[j], h0[(j + 1) % kesit], h1[(j + 1) % kesit], h1[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    q = V3(eksen).normalized().to_track_quat("Z", "Y")
    return _donustur(bm, Matrix.Translation(V3(merkez)) @ q.to_matrix().to_4x4())


def kure(merkez, r, seg=16, halka=10, olcek=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=halka, radius=r)
    bmesh.ops.scale(bm, vec=olcek, verts=bm.verts)
    return _donustur(bm, Matrix.Translation(V3(merkez)))


def yol_boyunca(profil2d, yol_noktalari, yukari=Vector((0, 0, 1)), olcekler=None, kapali=True):
    """2B profili (u,v) bir yol boyunca suruyerek loft (kundak, kabza): her noktada kesit = profil * olcek, yol yonune dik."""
    kesitler = []
    n = len(yol_noktalari)
    for i, p in enumerate(yol_noktalari):
        p = V3(p)
        if i == 0:
            d = V3(yol_noktalari[1]) - p
        elif i == n - 1:
            d = p - V3(yol_noktalari[i - 1])
        else:
            d = V3(yol_noktalari[i + 1]) - V3(yol_noktalari[i - 1])
        d.normalize()
        sag = d.cross(V3(yukari)).normalized()
        yuk = sag.cross(d).normalized()
        s = olcekler[i] if olcekler else (1.0, 1.0)
        kesitler.append([p + sag * (u * s[0]) + yuk * (v * s[1]) for (u, v) in profil2d])
    return loft(kesitler, kapali)


def yumusak_pah(bm, aci=30.0):
    """keskin kenarlari isaretle (auto smooth yerine): burada sadece smooth bayraklari."""
    for f in bm.faces:
        f.smooth = True
    return bm


# ------------------------------------------------------------------ malzemeler (prosedurel, pisirilecek)
class Agac:
    def __init__(self, m):
        self.nt = m.node_tree
        self.n = self.nt.nodes
        self.l = self.nt.links
        self.p = self.n.get("Principled BSDF")

    def d(self, tip, **ayar):
        x = self.n.new(tip)
        for k, v in ayar.items():
            setattr(x, k, v)
        return x

    def b(self, cikis, giris):
        if isinstance(cikis, (int, float)):
            giris.default_value = cikis
        elif isinstance(cikis, tuple):
            giris.default_value = (*cikis, 1.0) if len(cikis) == 3 and hasattr(giris, "default_value") and len(giris.default_value) == 4 else cikis
        else:
            self.l.new(cikis, giris)

    def koord(self, olcek=(1, 1, 1)):
        tk = self.d("ShaderNodeTexCoord")
        mp = self.d("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = olcek
        self.l.new(tk.outputs["Object"], mp.inputs["Vector"])
        return mp.outputs["Vector"]

    def gurultu(self, k, olcek, detay=4.0, puruz=0.5):
        g = self.d("ShaderNodeTexNoise")
        g.inputs["Scale"].default_value = olcek
        g.inputs["Detail"].default_value = detay
        g.inputs["Roughness"].default_value = puruz
        self.l.new(k, g.inputs["Vector"])
        return g.outputs["Fac"]

    def voronoi(self, k, olcek, ozellik="F1"):
        v = self.d("ShaderNodeTexVoronoi")
        v.feature = ozellik
        v.inputs["Scale"].default_value = olcek
        self.l.new(k, v.inputs["Vector"])
        return v.outputs["Distance"]

    def dalga(self, k, olcek, bozulma=0.0, tip="BANDS", yon="X", detay=2.0):
        w = self.d("ShaderNodeTexWave")
        w.wave_type = tip
        if tip == "BANDS":
            w.bands_direction = yon
        w.inputs["Scale"].default_value = olcek
        w.inputs["Distortion"].default_value = bozulma
        w.inputs["Detail"].default_value = detay
        self.l.new(k, w.inputs["Vector"])
        return w.outputs["Fac"]

    def rampa(self, fac, duraklar):
        r = self.d("ShaderNodeValToRGB")
        cr = r.color_ramp
        cr.interpolation = "LINEAR"
        while len(cr.elements) > 1:
            cr.elements.remove(cr.elements[-1])
        cr.elements[0].position = duraklar[0][0]
        cr.elements[0].color = (*duraklar[0][1], 1.0)
        for pos, renk in duraklar[1:]:
            e = cr.elements.new(pos)
            e.color = (*renk, 1.0)
        self.l.new(fac, r.inputs["Fac"])
        return r.outputs["Color"]

    def karistir(self, fac, a, b, tip="MIX"):
        m = self.d("ShaderNodeMix")
        m.data_type = "RGBA"
        m.blend_type = tip
        self.b(fac, m.inputs["Factor"])
        self.b(a, m.inputs[6])
        self.b(b, m.inputs[7])
        return m.outputs[2]

    def matematik(self, op, a, b=None, kirp=True):
        m = self.d("ShaderNodeMath")
        m.operation = op
        m.use_clamp = kirp
        self.b(a, m.inputs[0])
        if b is not None:
            self.b(b, m.inputs[1])
        return m.outputs["Value"]

    def girinti(self):
        g = self.d("ShaderNodeNewGeometry")
        return g.outputs["Pointiness"]

    def bitir(self, renk, puruz, yuk=None, kuvvet=0.3, mesafe=0.01, metal=0.0, taban_normal=None):
        self.b(renk, self.p.inputs["Base Color"])
        self.b(puruz, self.p.inputs["Roughness"])
        self.b(metal, self.p.inputs["Metallic"])
        if yuk is not None:
            bump = self.d("ShaderNodeBump")
            bump.inputs["Strength"].default_value = kuvvet
            bump.inputs["Distance"].default_value = mesafe
            self.b(yuk, bump.inputs["Height"])
            if taban_normal is not None:
                self.l.new(taban_normal, bump.inputs["Normal"])
            self.l.new(bump.outputs["Normal"], self.p.inputs["Normal"])
        elif taban_normal is not None:
            self.l.new(taban_normal, self.p.inputs["Normal"])


def yeni_malzeme(ad):
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    return m, Agac(m)


def mal_celik(ad="S_Celik", taban=(0.045, 0.047, 0.052), asinma=0.6, metal=0.5, mat=0.64):
    """mavilenmis / fosfatli celik: mat (gokyuzunu ayna gibi yansitmasin), ince cizikler, kenarlarda asinmis parlak metal, girintide kir."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((6.0, 400.0, 6.0))
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(0.60, (0, 0, 0)), (0.66, (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 60.0, 5.0), [(0.3, (0.85, 0.85, 0.85)), (0.7, (1.1, 1.1, 1.1))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar = a.rampa(a.girinti(), [(0.55, (0, 0, 0)), (0.62, (1, 1, 1))])
    kenar = a.matematik("MULTIPLY", kenar, asinma)
    renk = a.karistir(kenar, renk, (0.42, 0.41, 0.40))
    renk = a.karistir(a.matematik("MULTIPLY", cizik, 0.3), renk, (0.45, 0.45, 0.45))
    kir = a.rampa(a.matematik("SUBTRACT", 1.0, a.girinti(), True), [(0.52, (0, 0, 0)), (0.58, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.6), renk, (0.05, 0.045, 0.04))
    puruz = a.karistir(kenar, (mat, mat, mat), (mat - 0.2, mat - 0.2, mat - 0.2))
    puruz = a.karistir(cizik, puruz, (mat - 0.15, mat - 0.15, mat - 0.15))
    puruz = a.karistir(a.matematik("MULTIPLY", kir, 0.6), puruz, (0.85, 0.85, 0.85))
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", a.gurultu(k, 90.0, 3.0), 0.3), a.matematik("MULTIPLY", cizik, -0.5))
    # asinmis kenarlar tam metal, kirli girintiler daha az
    metal_deger = a.matematik("MULTIPLY", a.matematik("SUBTRACT", 1.0, a.matematik("MULTIPLY", kir, 0.6), True), metal)
    metal_deger = a.karistir(kenar, metal_deger, (1.0, 1.0, 1.0))
    a.bitir(renk, puruz, yuk, kuvvet=0.12, mesafe=0.002, metal=metal_deger)
    return m


def mal_metal_parlak(ad="S_Krom", taban=(0.62, 0.62, 0.64)):
    m, a = yeni_malzeme(ad)
    k = a.koord((5.0, 300.0, 5.0))
    cizik = a.rampa(a.gurultu(k, 1.0, 2.0), [(0.62, (0, 0, 0)), (0.68, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", cizik, 0.3), taban, (0.85, 0.85, 0.85))
    puruz = a.karistir(cizik, (0.18, 0.18, 0.18), (0.35, 0.35, 0.35))
    a.bitir(renk, puruz, a.matematik("MULTIPLY", cizik, 0.3), kuvvet=0.08, mesafe=0.001, metal=1.0)
    return m


def mal_ahsap(ad="S_Ahsap", acik=(0.30, 0.15, 0.06), koyu=(0.11, 0.05, 0.02), olcek=1.0):
    """ceviz: damarlar (dalga), ince gozenek, kenarlarda cila parlak, girintide koyu."""
    m, a = yeni_malzeme(ad)
    # damar silah boyunca (Blender Y) uzasin: Y'de sikistirilmis koordinat, bantlar X yonunde
    k = a.koord((1.0 * olcek, 0.18 * olcek, 1.0 * olcek))
    damar = a.dalga(k, 9.0, bozulma=2.6, yon="X", detay=3.0)
    damar = a.rampa(damar, [(0.0, koyu), (0.45, acik), (0.7, koyu), (1.0, acik)])
    ince = a.rampa(a.dalga(k, 70.0, bozulma=1.2, yon="X", detay=1.0), [(0.3, (0.85, 0.85, 0.85)), (0.7, (1.1, 1.1, 1.1))])
    renk = a.karistir(1.0, damar, ince, "MULTIPLY")
    kenar = a.rampa(a.girinti(), [(0.56, (0, 0, 0)), (0.64, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.4), renk, (0.6, 0.42, 0.25))
    kir = a.rampa(a.matematik("SUBTRACT", 1.0, a.girinti(), True), [(0.52, (0, 0, 0)), (0.58, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.5), renk, (0.08, 0.04, 0.02))
    puruz = a.rampa(a.gurultu(k, 20.0, 3.0), [(0.3, (0.42, 0.42, 0.42)), (0.7, (0.6, 0.6, 0.6))])
    puruz = a.karistir(kenar, puruz, (0.35, 0.35, 0.35))
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", a.dalga(k, 70.0, bozulma=1.2, yon="X", detay=1.0), 0.5), a.matematik("MULTIPLY", a.gurultu(k, 150.0, 2.0), 0.3))
    a.bitir(renk, puruz, yuk, kuvvet=0.2, mesafe=0.003)
    return m


def mal_polimer(ad="S_Polimer", taban=(0.04, 0.04, 0.045)):
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    tane = a.gurultu(k, 400.0, 2.0)
    kenar = a.rampa(a.girinti(), [(0.57, (0, 0, 0)), (0.66, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.5), taban, (0.2, 0.2, 0.21))
    renk = a.karistir(0.25, renk, a.rampa(tane, [(0.4, (0.8, 0.8, 0.8)), (0.6, (1.2, 1.2, 1.2))]), "MULTIPLY")
    puruz = a.karistir(kenar, (0.62, 0.62, 0.62), (0.45, 0.45, 0.45))
    a.bitir(renk, puruz, a.matematik("MULTIPLY", tane, 0.6), kuvvet=0.25, mesafe=0.0015)
    return m


def mal_lastik(ad="S_Lastik", taban=(0.05, 0.045, 0.045)):
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    doku = a.matematik("MULTIPLY", a.dalga(k, 180.0, yon="X"), a.dalga(k, 180.0, yon="Z"))
    kenar = a.rampa(a.girinti(), [(0.58, (0, 0, 0)), (0.67, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.35), taban, (0.16, 0.15, 0.15))
    a.bitir(renk, 0.85, a.matematik("MULTIPLY", doku, 0.8), kuvvet=0.4, mesafe=0.002)
    return m


def mal_pirinc(ad="S_Pirinc"):
    m, a = yeni_malzeme(ad)
    k = a.koord((4.0, 200.0, 4.0))
    cizik = a.rampa(a.gurultu(k, 1.0, 2.0), [(0.6, (0, 0, 0)), (0.66, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", cizik, 0.3), (0.80, 0.58, 0.22), (0.95, 0.80, 0.45))
    a.bitir(renk, a.karistir(cizik, (0.28, 0.28, 0.28), (0.4, 0.4, 0.4)), a.matematik("MULTIPLY", cizik, 0.3), kuvvet=0.08, mesafe=0.001, metal=1.0)
    return m


def mal_cam(ad="S_Cam"):
    m, a = yeni_malzeme(ad)
    a.p.inputs["Base Color"].default_value = (0.02, 0.03, 0.04, 1)
    a.p.inputs["Roughness"].default_value = 0.05
    a.p.inputs["Metallic"].default_value = 0.6
    return m


def mal_duz(ad, renk, puruz=0.5, metal=0.0):
    m, a = yeni_malzeme(ad)
    a.p.inputs["Base Color"].default_value = (*renk, 1.0)
    a.p.inputs["Roughness"].default_value = puruz
    a.p.inputs["Metallic"].default_value = metal
    return m


# ------------------------------------------------------------------ luks malzemeler (04.11 gece 2. tur)
# Kenar asinmasi Bevel dugumuyle, kir AO dugumuyle (ikisi de Cycles; pisirmede calisir, alcak poligonda Pointiness gibi
# butun yuzu boyamaz). Bevel normali ayrica pisirilen normal haritasina yumusak kenar parlamasi olarak girer.
DESEN_KLASORU = os.path.join(os.path.dirname(os.path.abspath(__file__)), "desen")


def araliga(a, deger, alt, ust, yumusak=True):
    """deger'i [alt, ust] -> [0, 1] (kirpik, istenirse smoothstep)."""
    mr = a.d("ShaderNodeMapRange")
    mr.interpolation_type = "SMOOTHSTEP" if yumusak else "LINEAR"
    mr.clamp = True
    a.b(deger, mr.inputs[0])
    mr.inputs[1].default_value = alt
    mr.inputs[2].default_value = ust
    mr.inputs[3].default_value = 0.0
    mr.inputs[4].default_value = 1.0
    return mr.outputs[0]


def kenar_ve_normal(a, yaricap=0.0012, alt=0.004, ust=0.05, ornek=8):
    """(kenar maskesi 0..1, bevel normali)."""
    bev = a.d("ShaderNodeBevel")
    bev.samples = ornek
    bev.inputs["Radius"].default_value = yaricap
    geo = a.d("ShaderNodeNewGeometry")
    dot = a.d("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    a.l.new(bev.outputs["Normal"], dot.inputs[0])
    a.l.new(geo.outputs["Normal"], dot.inputs[1])
    fark = a.matematik("SUBTRACT", 1.0, dot.outputs["Value"], True)
    return araliga(a, fark, alt, ust), bev.outputs["Normal"]


def oyuk_maskesi(a, mesafe=0.006, alt=0.45, ust=0.95):
    """girinti / birlesim yeri (AO): 1 = kapali kose."""
    ao = a.d("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.only_local = False
    ao.inputs["Distance"].default_value = mesafe
    return a.matematik("SUBTRACT", 1.0, araliga(a, ao.outputs["AO"], alt, ust), True)


def obje_xyz(a):
    tk = a.d("ShaderNodeTexCoord")
    ayir = a.d("ShaderNodeSeparateXYZ")
    a.l.new(tk.outputs["Object"], ayir.inputs[0])
    return ayir.outputs["X"], ayir.outputs["Y"], ayir.outputs["Z"]


def yan_maskesi(a, alt=0.5, ust=0.75):
    """yuzey yana (x ekseni) bakiyorsa 1: yan izdusumlu desenler ust / alt yuzeyde sunmesin."""
    tk = a.d("ShaderNodeTexCoord")
    ayir = a.d("ShaderNodeSeparateXYZ")
    a.l.new(tk.outputs["Normal"], ayir.inputs[0])
    return araliga(a, a.matematik("ABSOLUTE", ayir.outputs["X"], None, False), alt, ust)


def _carp_topla(a, x, carpan, ekle):
    m = a.d("ShaderNodeMath")
    m.operation = "MULTIPLY_ADD"
    a.b(x, m.inputs[0])
    m.inputs[1].default_value = carpan
    m.inputs[2].default_value = ekle
    return m.outputs[0]


def mal_mavi_celik(ad="S_Mavi", taban=(0.014, 0.018, 0.028), asinma=(0.30, 0.31, 0.33), puruz=0.3, metal=0.9, kenar_r=0.0011):
    """mavilenmis celik: koyu mavi-siyah, kenarlarda asinmis parlak celik, birlesimlerde kir, ince cizik."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((8.0, 260.0, 8.0))
    cz = (0.68, 0.72, 0.06) if SADE else (0.63, 0.68, 0.16)   # sadede ince cizikler seyrek ve soluk
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(cz[0], (0, 0, 0)), (cz[1], (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 35.0, 4.0), [(0.3, (0.88, 0.89, 0.93)), (0.7, (1.06, 1.05, 1.04))] if SADE else [(0.3, (0.78, 0.8, 0.88)), (0.7, (1.12, 1.1, 1.08))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, kenar_r)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.85), renk, asinma)
    renk = a.karistir(a.matematik("MULTIPLY", cizik, cz[2]), renk, (0.18, 0.19, 0.21))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.006, 0.005, 0.004))
    p = a.karistir(kenar, (puruz,) * 3, (puruz - 0.12,) * 3)
    p = a.karistir(cizik, p, (puruz + 0.12,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.75,) * 3)
    met = a.karistir(a.matematik("MULTIPLY", kir, 0.7), (metal,) * 3, (0.3,) * 3)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", a.gurultu(k, 140.0, 3.0), 0.15), a.matematik("MULTIPLY", cizik, -0.35), False)
    a.bitir(renk, p, yuk, kuvvet=0.06, mesafe=0.0008, metal=met, taban_normal=bevel)
    return m


def mal_altin(ad="S_Altin", taban=(0.95, 0.66, 0.24), puruz=0.2):
    """cilali altin kaplama: kenarda daha acik, oyukta koyu, ince firca cizigi."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((6.0, 220.0, 6.0))
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(0.64, (0, 0, 0)), (0.7, (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 45.0, 4.0), [(0.3, (0.86, 0.84, 0.8)), (0.7, (1.05, 1.03, 1.0))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0008)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.6), renk, (1.0, 0.84, 0.5))
    kir = oyuk_maskesi(a, 0.005)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.16, 0.09, 0.025))
    p = a.karistir(cizik, (puruz,) * 3, (puruz + 0.12,) * 3)
    p = a.karistir(kenar, p, (puruz - 0.08,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.55,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", cizik, -0.3, False), kuvvet=0.05, mesafe=0.0006, metal=1.0, taban_normal=bevel)
    return m


def mal_eloksal(ad="S_Eloksal", taban=(0.011, 0.011, 0.013), puruz=0.42):
    """siyah eloksal (durbun): mat, kenarda gri aluminyum asinmasi."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    tane = a.gurultu(k, 600.0, 2.0)
    renk = a.karistir(0.2, taban, a.rampa(tane, [(0.4, (0.85, 0.85, 0.85)), (0.6, (1.15, 1.15, 1.15))]), "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.001)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.55), renk, (0.32, 0.32, 0.33))
    kir = oyuk_maskesi(a, 0.005)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.6), renk, (0.004, 0.004, 0.004))
    p = a.karistir(kenar, (puruz,) * 3, (0.3,) * 3)
    met = a.karistir(kenar, (0.35,) * 3, (0.9,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", tane, 0.4, False), kuvvet=0.05, mesafe=0.0005, metal=met, taban_normal=bevel)
    return m


def mal_mercek(ad="S_Mercek", renk=(0.02, 0.06, 0.055)):
    """kaplamali mercek: koyu yesil-mavi, ayna gibi."""
    m, a = yeni_malzeme(ad)
    a.p.inputs["Base Color"].default_value = (*renk, 1.0)
    a.p.inputs["Roughness"].default_value = 0.04
    a.p.inputs["Metallic"].default_value = 0.75
    return m


def _dama(a, u, v, adim, uzama=0.62):
    """capraz tirtik (checkering): (piramit yuksekligi 0..1, oluk maskesi 0..1)."""
    def g(x):
        f = a.matematik("FRACT", x, None, False)
        f = a.matematik("SUBTRACT", f, 0.5, False)
        f = a.matematik("ABSOLUTE", f, None, False)
        return a.matematik("SUBTRACT", 1.0, a.matematik("MULTIPLY", f, 2.0, False), False)
    uu = a.matematik("MULTIPLY", u, uzama / adim, False)
    vv = a.matematik("MULTIPLY", v, 1.0 / adim, False)
    a1 = a.matematik("ADD", uu, vv, False)
    a2 = a.matematik("SUBTRACT", uu, vv, False)
    pir = a.matematik("MINIMUM", g(a1), g(a2), False)
    oluk = a.matematik("SUBTRACT", 1.0, araliga(a, pir, 0.02, 0.22), True)
    return pir, oluk


def _pul(a, u, v, adim):
    """balik pulu tirtik: satir satir kaydirilmis yarim daireler (pompali kabzasi; kelesteki elmastan farkli)."""
    vv = a.matematik("MULTIPLY", v, 1.0 / adim, False)
    satir = a.matematik("FLOOR", vv, None, False)
    kay = a.matematik("MULTIPLY", a.matematik("FRACT", a.matematik("MULTIPLY", satir, 0.5, False), None, False), 1.0, False)
    uu = a.matematik("ADD", a.matematik("MULTIPLY", u, 1.0 / adim, False), kay, False)
    cu = a.matematik("SUBTRACT", a.matematik("FRACT", uu, None, False), 0.5, False)
    cv = a.matematik("FRACT", vv, None, False)
    d = a.matematik("SQRT", a.matematik("ADD", a.matematik("MULTIPLY", cu, cu, False), a.matematik("MULTIPLY", cv, cv, False), False), None, False)
    oluk = a.matematik("SUBTRACT", 1.0, araliga(a, a.matematik("ABSOLUTE", a.matematik("SUBTRACT", d, 0.55, False), None, False), 0.0, 0.07), True)
    tepe = a.matematik("SUBTRACT", 1.0, araliga(a, d, 0.05, 0.6), True)
    return tepe, oluk


def mal_ceviz(ad="S_Ceviz", acik=(0.14, 0.056, 0.021), koyu=(0.03, 0.011, 0.0045), puruz=0.24, dama=None, figur=1.0,
              serit_guc=0.5, dama_turu="dama"):
    """cilali ceviz: yilliklar namlu ekseni etrafinda halka (yan yuzde boyuna damar), genislikleri dalgalanir; alev figuru,
    genis renk lekeleri, gozenek, cila parlakligi. serit_guc: boyuna koyu damar sertligi (gul agacinda yuksek).
    dama = (u0, u1, v0, v1, egim, v_merkez, adim[, egim_v, u_merkez]): u = z_unity - (y_unity - v_merkez) * egim,
    v = y_unity - (z_unity - u_merkez) * egim_v bolgesinde tirtik; dama_turu "dama" (elmas) ya da "pul" (balik pulu)."""
    m, a = yeni_malzeme(ad)
    if SADE:
        # sadede damar daha yumusak, figur ve koyu seritler hafif, tirtik iri aralikli ve alcak kabartmali
        figur *= 0.6
        serit_guc *= 0.6
    k = a.koord((1.0, 0.07, 1.0))
    # halkalari dalgalandir: orta olcekli gurultu vektoru koordinata eklenir (cizgiler duz cetvel gibi durmasin)
    gk = a.koord((1.0, 0.22, 1.0))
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
    olc.inputs["Scale"].default_value = 0.014
    top = a.d("ShaderNodeVectorMath")
    top.operation = "ADD"
    a.l.new(k, top.inputs[0])
    a.l.new(olc.outputs[0], top.inputs[1])
    w = a.d("ShaderNodeTexWave")
    w.wave_type = "RINGS"
    w.rings_direction = "SPHERICAL"
    w.wave_profile = "SAW"
    w.inputs["Scale"].default_value = 34.0 if SADE else 48.0
    w.inputs["Distortion"].default_value = 6.0 if SADE else 9.0
    w.inputs["Detail"].default_value = 2.0 if SADE else 3.0
    w.inputs["Detail Scale"].default_value = 0.15
    w.inputs["Detail Roughness"].default_value = 0.55
    a.l.new(top.outputs[0], w.inputs["Vector"])
    orta = tuple(min(1.0, c * 1.18) for c in acik)
    gec = tuple(0.55 * c1 + 0.45 * c2 for c1, c2 in zip(acik, koyu))
    # erken odun genis ve acik, gec odun dar ve hafif koyu (kontrast dusuk: cizgili kumas gibi durmasin)
    damar = a.rampa(w.outputs["Fac"], [(0.0, acik), (0.6, orta), (0.86, acik), (0.95, gec), (1.0, acik)])
    k2 = a.koord((1.0, 1.0, 1.0))
    alev = a.rampa(a.dalga(k2, 22.0, bozulma=5.0, yon="Y", detay=2.0), [(0.2, (1.0 - 0.12 * figur,) * 3), (0.8, (1.0 + 0.08 * figur,) * 3)])
    renk = a.karistir(1.0, damar, alev, "MULTIPLY")
    # boyuna koyu damar lekeleri (cevizin mineral cizgileri) + genis renk lekeleri
    k4 = a.koord((1.0, 0.08, 1.0))
    serit = a.rampa(a.gurultu(k4, 7.0, 5.0, 0.6), [(0.42, (1.0, 1.0, 1.0)), (0.62, (1.0 - serit_guc, 1.0 - serit_guc * 1.04, 1.0 - serit_guc * 1.08))])
    renk = a.karistir(1.0, renk, serit, "MULTIPLY")
    leke = a.rampa(a.gurultu(k2, 9.0, 3.0), [(0.3, (0.9, 0.91, 0.93)), (0.7, (1.07, 1.04, 1.0))] if SADE else [(0.3, (0.8, 0.82, 0.86)), (0.7, (1.12, 1.06, 1.0))])
    renk = a.karistir(1.0, renk, leke, "MULTIPLY")
    k3 = a.koord((1.0, 0.05, 1.0))
    gozenek = a.rampa(a.gurultu(k3, 900.0, 1.0), [(0.6, (0, 0, 0)), (0.7, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", gozenek, 0.3 if SADE else 0.45), renk, tuple(c * 0.4 for c in koyu))
    kenar, bevel = kenar_ve_normal(a, 0.0015)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.25), renk, tuple(min(1.0, c * 1.5) for c in acik))
    kir = oyuk_maskesi(a, 0.007)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.7), renk, (0.012, 0.005, 0.002))
    p = a.rampa(a.gurultu(k, 25.0, 3.0), [(0.3, (puruz - 0.04,) * 3), (0.7, (puruz + 0.05,) * 3)])
    p = a.karistir(gozenek, p, (puruz + 0.25,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.7,) * 3)
    yuk = a.matematik("MULTIPLY", gozenek, -0.4, False)
    if dama is not None:
        u0, u1, v0, v1, egim, vm, adim = dama[:7]
        if SADE:
            adim *= 1.7   # tirtik 1.7 kat iri aralikli (daha az nokta, daha az goruntu gurultusu)
        X, Y, Z = obje_xyz(a)
        u = a.matematik("SUBTRACT", Y, _carp_topla(a, Z, egim, -vm * egim), False)
        v = Z
        if len(dama) > 7 and dama[7] != 0.0:
            egim_v, um = dama[7], dama[8]
            v = a.matematik("SUBTRACT", Z, _carp_topla(a, Y, egim_v, -um * egim_v), False)
        pir, oluk = _pul(a, u, v, adim) if dama_turu == "pul" else _dama(a, u, v, adim)
        kenar_pay = 0.0025
        bolge = a.matematik("MULTIPLY", araliga(a, u, u0, u0 + kenar_pay), a.matematik("SUBTRACT", 1.0, araliga(a, u, u1 - kenar_pay, u1), True))
        bolge = a.matematik("MULTIPLY", bolge, araliga(a, v, v0, v0 + kenar_pay))
        bolge = a.matematik("MULTIPLY", bolge, a.matematik("SUBTRACT", 1.0, araliga(a, v, v1 - kenar_pay, v1), True))
        bolge = a.matematik("MULTIPLY", bolge, yan_maskesi(a, 0.45, 0.7))
        # bolge kenarinda oyuk cerceve cizgisi
        dis = a.matematik("MULTIPLY", araliga(a, u, u0 - 0.0015, u0 - 0.0005), a.matematik("SUBTRACT", 1.0, araliga(a, u, u1 + 0.0005, u1 + 0.0015), True))
        dis = a.matematik("MULTIPLY", dis, araliga(a, v, v0 - 0.0015, v0 - 0.0005))
        dis = a.matematik("MULTIPLY", dis, a.matematik("SUBTRACT", 1.0, araliga(a, v, v1 + 0.0005, v1 + 0.0015), True))
        dis = a.matematik("MULTIPLY", dis, yan_maskesi(a, 0.45, 0.7))
        cerceve = a.matematik("SUBTRACT", dis, bolge, True)
        oluk_b = a.matematik("MAXIMUM", a.matematik("MULTIPLY", oluk, bolge), cerceve)
        renk = a.karistir(a.matematik("MULTIPLY", oluk_b, 0.6 if SADE else 0.85), renk, tuple(c * 0.25 for c in koyu))
        p = a.karistir(oluk_b, p, (0.62,) * 3)
        yuk = a.matematik("ADD", yuk, a.matematik("SUBTRACT", a.matematik("MULTIPLY", a.matematik("MULTIPLY", pir, bolge), 1.0), a.matematik("MULTIPLY", cerceve, 1.0), False), False)
        a.bitir(renk, p, yuk, kuvvet=0.32 if SADE else 0.5, mesafe=0.0006, taban_normal=bevel)
    else:
        a.bitir(renk, p, yuk, kuvvet=0.15, mesafe=0.0006, taban_normal=bevel)
    return m


def mal_abanoz(ad="S_Abanoz"):
    """abanoz (kundak ucu / kabza kapagi): neredeyse siyah, cok cilali."""
    return mal_ceviz(ad, acik=(0.028, 0.02, 0.016), koyu=(0.006, 0.0045, 0.004), puruz=0.16, figur=0.3)


def _sertlestirme_renk(a, k):
    """renkli sertlestirme (case hardening) lekeleri: koyu mavi, mor, saman sarisi, gri; dumanimsi kivrimlar."""
    n = a.d("ShaderNodeTexNoise")
    n.inputs["Scale"].default_value = 18.0 if SADE else 60.0
    n.inputs["Detail"].default_value = 3.0 if SADE else 8.0
    n.inputs["Roughness"].default_value = 0.5 if SADE else 0.62
    n.inputs["Distortion"].default_value = 1.2 if SADE else 2.5
    a.l.new(k, n.inputs["Vector"])
    if SADE:
        # sakin: koyu mavi celik uzerinde iri, yumusak mor ve saman bulutlari (alti renk yerine uc ton)
        renk = a.rampa(n.outputs["Fac"], [(0.0, (0.02, 0.025, 0.045)), (0.38, (0.02, 0.04, 0.12)), (0.55, (0.07, 0.04, 0.1)), (0.72, (0.2, 0.13, 0.06)), (1.0, (0.03, 0.03, 0.04))])
        leke = a.rampa(a.gurultu(k, 9.0, 3.0), [(0.3, (0.85, 0.85, 0.85)), (0.7, (1.06, 1.06, 1.06))])
        return a.karistir(1.0, renk, leke, "MULTIPLY")
    renk = a.rampa(n.outputs["Fac"], [(0.0, (0.02, 0.025, 0.045)), (0.24, (0.02, 0.045, 0.15)), (0.36, (0.08, 0.03, 0.12)), (0.47, (0.3, 0.18, 0.06)),
                                       (0.56, (0.14, 0.13, 0.12)), (0.67, (0.03, 0.07, 0.17)), (0.8, (0.18, 0.1, 0.05)), (1.0, (0.025, 0.025, 0.03))])
    leke = a.rampa(a.gurultu(k, 9.0, 3.0), [(0.3, (0.72, 0.72, 0.72)), (0.7, (1.12, 1.12, 1.12))])
    return a.karistir(1.0, renk, leke, "MULTIPLY")


def mal_isleme(ad, desen, bolge, taban=(0.014, 0.018, 0.028), altin=(0.95, 0.66, 0.24), taban_turu="mavi"):
    """celik + altin kakma isleme: desen png (R desen, G kesik kenari) yan yuzeye izdusum.
    bolge = (z0, z1, y0, y1) Unity metre; disarisi duz metal. taban_turu: "mavi" (keles, sniper), "nikel" (magnum),
    "sertlestirme" (pompali yan plakalari)."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((8.0, 260.0, 8.0))
    cz = (0.68, 0.72, 0.06) if SADE else (0.63, 0.68, 0.16)
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(cz[0], (0, 0, 0)), (cz[1], (1, 1, 1))])
    kenar, bevel = kenar_ve_normal(a, 0.0011)
    if taban_turu == "nikel":
        leke = a.rampa(a.gurultu(k, 30.0, 4.0), [(0.3, (0.92, 0.92, 0.92)), (0.7, (1.04, 1.04, 1.04))])
        celik = a.karistir(1.0, (0.6, 0.59, 0.56), leke, "MULTIPLY")
        celik = a.karistir(a.matematik("MULTIPLY", kenar, 0.6), celik, (0.78, 0.77, 0.75))
        p_taban, p_kenar, p_cizik, met_taban = 0.16, 0.1, 0.24, 1.0
    elif taban_turu == "sertlestirme":
        celik = _sertlestirme_renk(a, k)
        celik = a.karistir(a.matematik("MULTIPLY", kenar, 0.7), celik, (0.45, 0.44, 0.42))
        p_taban, p_kenar, p_cizik, met_taban = 0.2, 0.14, 0.3, 0.85
    else:
        leke = a.rampa(a.gurultu(k, 35.0, 4.0), [(0.3, (0.88, 0.89, 0.93)), (0.7, (1.06, 1.05, 1.04))] if SADE else [(0.3, (0.78, 0.8, 0.88)), (0.7, (1.12, 1.1, 1.08))])
        celik = a.karistir(1.0, taban, leke, "MULTIPLY")
        celik = a.karistir(a.matematik("MULTIPLY", kenar, 0.85), celik, (0.30, 0.31, 0.33))
        celik = a.karistir(a.matematik("MULTIPLY", cizik, cz[2]), celik, (0.18, 0.19, 0.21))
        p_taban, p_kenar, p_cizik, met_taban = 0.3, 0.18, 0.42, 0.9
    z0, z1, y0, y1 = bolge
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
    yan = yan_maskesi(a, 0.5, 0.75)
    G = a.matematik("MULTIPLY", ayir.outputs[0], yan)
    C = a.matematik("MULTIPLY", ayir.outputs[1], yan)
    altin_r = a.karistir(a.matematik("MULTIPLY", cizik, 0.3), altin, (1.0, 0.84, 0.5))
    renk = a.karistir(G, celik, altin_r)
    renk = a.karistir(a.matematik("MULTIPLY", C, 0.9), renk, (0.004, 0.004, 0.004))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.006, 0.005, 0.004))
    p = a.karistir(kenar, (p_taban,) * 3, (p_kenar,) * 3)
    p = a.karistir(cizik, p, (p_cizik,) * 3)
    p = a.karistir(G, p, (0.2,) * 3)
    p = a.karistir(C, p, (0.6,) * 3)
    met = a.karistir(G, (met_taban,) * 3, (1.0,) * 3)
    met = a.karistir(a.matematik("MULTIPLY", kir, 0.7), met, (0.3,) * 3)
    yuk = a.matematik("SUBTRACT", a.matematik("MULTIPLY", G, 0.35, False), a.matematik("MULTIPLY", C, 0.9, False), False)
    yuk = a.matematik("ADD", yuk, a.matematik("MULTIPLY", cizik, -0.25, False), False)
    a.bitir(renk, p, yuk, kuvvet=0.4, mesafe=0.0004, metal=met, taban_normal=bevel)
    return m


def mal_jewel(ad, eksen_x, eksen_z, yaricap, adim=0.0065):
    """motor tornasi (jeweling) surgu govdesi: ust uste binen dairesel parlak firca izleri. Eksen Blender Y (ileri)."""
    m, a = yeni_malzeme(ad)
    X, Y, Z = obje_xyz(a)
    u = a.matematik("MULTIPLY", Y, 1.0 / adim, False)
    aci = a.matematik("ARCTAN2", a.matematik("SUBTRACT", Z, eksen_z, False), a.matematik("SUBTRACT", X, eksen_x, False), False)
    v = a.matematik("MULTIPLY", aci, yaricap / adim, False)
    cu = a.matematik("SUBTRACT", a.matematik("FRACT", u, None, False), 0.5, False)
    cv = a.matematik("SUBTRACT", a.matematik("FRACT", v, None, False), 0.5, False)
    d = a.matematik("SQRT", a.matematik("ADD", a.matematik("MULTIPLY", cu, cu, False), a.matematik("MULTIPLY", cv, cv, False), False), None, False)
    don = a.matematik("ARCTAN2", cv, cu, False)
    dalga = a.matematik("SINE", a.matematik("ADD", a.matematik("MULTIPLY", d, 48.0, False), don, False), None, False)
    dalga = _carp_topla(a, dalga, 0.5, 0.5)
    renk = a.karistir(dalga, (0.42, 0.42, 0.44), (0.86, 0.86, 0.88))
    kenar, bevel = kenar_ve_normal(a, 0.0008)
    p = a.karistir(dalga, (0.28,) * 3, (0.1,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", dalga, 0.2, False), kuvvet=0.05, mesafe=0.0003, metal=1.0, taban_normal=bevel)
    return m


# ------------------------------------------------------------------ 3. tur: magnum / pompali icin ayni aileden farkli metaller
def mal_nikel(ad="S_Nikel", taban=(0.6, 0.59, 0.56), puruz=0.16):
    """parlak nikel kaplama (magnum): gumus beyazi, ince firca izi, kenarda daha parlak, birlesimde kararmis."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    ciz_k = a.koord((8.0, 300.0, 8.0))
    cizik = a.rampa(a.gurultu(ciz_k, 1.0, 2.0), [(0.6, (0, 0, 0)), (0.66, (1, 1, 1))])
    leke = a.rampa(a.gurultu(k, 30.0, 4.0), [(0.3, (0.92, 0.92, 0.92)), (0.7, (1.04, 1.04, 1.04))])
    renk = a.karistir(1.0, taban, leke, "MULTIPLY")
    kenar, bevel = kenar_ve_normal(a, 0.0009)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.6), renk, (0.78, 0.77, 0.75))
    kir = oyuk_maskesi(a, 0.005)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.07, 0.065, 0.06))
    p = a.karistir(cizik, (puruz,) * 3, (puruz + 0.08,) * 3)
    p = a.karistir(kenar, p, (puruz - 0.06,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.5,) * 3)
    met = a.karistir(a.matematik("MULTIPLY", kir, 0.7), (1.0,) * 3, (0.4,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", cizik, -0.2, False), kuvvet=0.04, mesafe=0.0004, metal=met, taban_normal=bevel)
    return m


def mal_ates_mavisi(ad="S_AtesMavisi"):
    """ates mavisi (isil morartma): koyu tavus mavisi, yer yer mora calar, cok cilali (magnum horozu, vidalari, dugmesi)."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    mor = a.rampa(a.gurultu(k, 22.0, 3.0), [(0.45, (0, 0, 0)), (0.7, (1, 1, 1))])
    renk = a.karistir(mor, (0.016, 0.06, 0.32), (0.06, 0.03, 0.26))
    kenar, bevel = kenar_ve_normal(a, 0.0008)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.55), renk, (0.12, 0.24, 0.55))
    kir = oyuk_maskesi(a, 0.004)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.003, 0.006, 0.025))
    p = a.karistir(kenar, (0.12,) * 3, (0.08,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.5,) * 3)
    a.bitir(renk, p, None, metal=0.9, taban_normal=bevel)
    return m


def mal_renk_sertlestirme(ad="S_Sertlestirme"):
    """renkli sertlestirilmis govde (pompali): mavi / mor / saman / gri lekeler, cilali; kenarda asinmis parlak celik."""
    m, a = yeni_malzeme(ad)
    k = a.koord((1, 1, 1))
    renk = _sertlestirme_renk(a, k)
    kenar, bevel = kenar_ve_normal(a, 0.0011)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.7), renk, (0.45, 0.44, 0.42))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.006, 0.005, 0.004))
    p = a.karistir(kenar, (0.2,) * 3, (0.14,) * 3)
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.7,) * 3)
    met = a.karistir(a.matematik("MULTIPLY", kir, 0.7), (0.85,) * 3, (0.3,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", a.gurultu(k, 150.0, 3.0), 0.15, False), kuvvet=0.05, mesafe=0.0005, metal=met, taban_normal=bevel)
    return m


def mal_sam(ad="S_Sam", aci=55.0):
    """sam isi (damascus) namlu celigi: acik / koyu katmanlar egik ve dalgali bantlar halinde, ince ikinci katman."""
    m, a = yeni_malzeme(ad)
    tk = a.d("ShaderNodeTexCoord")
    mp = a.d("ShaderNodeMapping")
    mp.inputs["Rotation"].default_value = (math.radians(aci), 0.0, 0.0)
    a.l.new(tk.outputs["Object"], mp.inputs["Vector"])
    k = mp.outputs["Vector"]

    def bant(olcek, bozulma, detay_olcek, detay=6.0):
        w = a.d("ShaderNodeTexWave")
        w.wave_type = "BANDS"
        w.bands_direction = "Y"
        w.inputs["Scale"].default_value = olcek
        w.inputs["Distortion"].default_value = bozulma
        w.inputs["Detail"].default_value = detay
        w.inputs["Detail Scale"].default_value = detay_olcek
        w.inputs["Detail Roughness"].default_value = 0.6
        a.l.new(k, w.inputs["Vector"])
        return w.outputs["Fac"]
    # ince ve karisik katmanlar (zebra gibi duzenli bant olmasin), dusuk kontrast: asitle acilmis gri cizgiler koyu zeminde
    if SADE:
        # tek, genis katman ve dusuk kontrast: koyu zeminde soluk gri su damari
        # (ilk sadelestirme oyunda hala zebra gibi cizgiliydi: bant sayisi yari, kontrast ve kabartma cok dusuk)
        desen = _carp_topla(a, bant(26.0, 6.0, 1.0, 1.5), 1.0, 0.0)
        renk = a.rampa(desen, [(0.0, (0.034, 0.034, 0.039)), (0.5, (0.044, 0.044, 0.05)), (1.0, (0.07, 0.07, 0.078))])
    else:
        desen = _carp_topla(a, bant(120.0, 15.0, 1.5), 0.6, 0.0)
        desen = a.matematik("ADD", desen, a.matematik("MULTIPLY", bant(270.0, 9.0, 2.2), 0.4, False), False)
        renk = a.rampa(desen, [(0.0, (0.035, 0.035, 0.04)), (0.48, (0.055, 0.055, 0.06)), (0.62, (0.16, 0.16, 0.17)), (1.0, (0.21, 0.21, 0.22))])
    kenar, bevel = kenar_ve_normal(a, 0.0011)
    renk = a.karistir(a.matematik("MULTIPLY", kenar, 0.6), renk, (0.45, 0.45, 0.46))
    kir = oyuk_maskesi(a, 0.006)
    renk = a.karistir(a.matematik("MULTIPLY", kir, 0.75), renk, (0.006, 0.005, 0.004))
    p = a.rampa(desen, [(0.4, (0.36, 0.36, 0.36)), (0.6, (0.3, 0.3, 0.3))] if SADE else [(0.4, (0.4, 0.4, 0.4)), (0.6, (0.24, 0.24, 0.24))])
    p = a.karistir(a.matematik("MULTIPLY", kir, 0.7), p, (0.7,) * 3)
    a.bitir(renk, p, a.matematik("MULTIPLY", desen, 0.06 if SADE else 0.25, False), kuvvet=0.05, mesafe=0.0004, metal=0.88, taban_normal=bevel)
    return m


# ------------------------------------------------------------------ UV, pisirme, disa aktarma
def uv_ac(objeler, aci=66.0, pay=0.004):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objeler:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objeler[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(aci), island_margin=pay, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.mesh.select_all(action="SELECT")
    # tum parcalar tek atlasa: birlikte paketle
    bpy.ops.uv.select_all(action="SELECT")
    try:
        bpy.ops.uv.pack_islands(margin=pay, rotate=True)
    except Exception as e:
        print("pack_islands:", e)
    bpy.ops.object.mode_set(mode="OBJECT")


def cihaz_sec(sahne):
    sahne.render.engine = "CYCLES"
    sahne.cycles.device = "CPU"
    try:
        tercih = bpy.context.preferences.addons["cycles"].preferences
        for tur in ("OPTIX", "CUDA", "HIP", "ONEAPI"):
            try:
                tercih.compute_device_type = tur
            except TypeError:
                continue
            tercih.get_devices()
            cihazlar = [d for d in tercih.devices if d.type == tur]
            if cihazlar:
                for d in tercih.devices:
                    d.use = d.type == tur
                sahne.cycles.device = "GPU"
                print("silah: pisirme cihazi", tur)
                return
    except Exception as e:
        print("silah: GPU secilemedi:", e)
    print("silah: pisirme cihazi CPU")


def pisir(objeler, malzemeler, ad, tur, renk_uzayi, boyut, klasor, ornek=1, **ayar):
    sahne = bpy.context.scene
    # normal de 8 bit: 16 bit png 4096'da gereksiz buyuk (bevel / AO gurultusu icin ornek sayisi yukarida)
    img = bpy.data.images.new(ad, boyut, boyut, alpha=False, float_buffer=False)
    img.colorspace_settings.name = renk_uzayi
    for m in malzemeler:
        nt = m.node_tree
        dugum = nt.nodes.get("pisirme") or nt.nodes.new("ShaderNodeTexImage")
        dugum.name = "pisirme"
        dugum.image = img
        nt.nodes.active = dugum
    sahne.cycles.samples = ornek
    bpy.ops.object.select_all(action="DESELECT")
    for o in objeler:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objeler[0]
    bpy.ops.object.bake(type=tur, margin=max(8, boyut // 256), use_clear=True, **ayar)
    os.makedirs(klasor, exist_ok=True)
    yol = os.path.join(klasor, ad + ".png")
    img.filepath_raw = yol
    img.file_format = "PNG"
    img.save()
    print("silah: pisirildi", yol)
    return img


def dokulari_pisir(objeler, malzemeler, on_ek, boyut, klasor):
    """Renk (metal etkisi kapali), Normal, MetalPuruz (R metal, A puruzsuzluk) - Unity URP."""
    import numpy as np
    sahne = bpy.context.scene
    cihaz_sec(sahne)
    eski_metal = {}
    for m in malzemeler:
        p = m.node_tree.nodes.get("Principled BSDF")
        giris = p.inputs["Metallic"]
        bag = giris.links[0].from_socket if giris.is_linked else None
        eski_metal[m.name] = (giris.default_value, bag)
        if bag is not None:
            m.node_tree.links.remove(giris.links[0])
        giris.default_value = 0.0
    pisir(objeler, malzemeler, on_ek + "_Renk", "DIFFUSE", "sRGB", boyut, klasor, 32, pass_filter={"COLOR"})
    for m in malzemeler:
        giris = m.node_tree.nodes["Principled BSDF"].inputs["Metallic"]
        deger, bag = eski_metal[m.name]
        giris.default_value = deger
        if bag is not None:
            m.node_tree.links.new(bag, giris)
    pisir(objeler, malzemeler, on_ek + "_Normal", "NORMAL", "Non-Color", boyut, klasor, 16, normal_space="TANGENT")
    puruz_img = pisir(objeler, malzemeler, "tmp_puruz", "ROUGHNESS", "Non-Color", boyut, klasor, 12)
    # metal: emisyon hilesi
    yuzey = {}
    for m in malzemeler:
        nt = m.node_tree
        cikis = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
        yuzey[m.name] = cikis.inputs["Surface"].links[0].from_socket
        isik = nt.nodes.new("ShaderNodeEmission")
        isik.name = "metal_pisirme"
        giris = nt.nodes["Principled BSDF"].inputs["Metallic"]
        if giris.is_linked:
            nt.links.new(giris.links[0].from_socket, isik.inputs["Color"])
        else:
            v = giris.default_value
            isik.inputs["Color"].default_value = (v, v, v, 1)
        nt.links.new(isik.outputs["Emission"], cikis.inputs["Surface"])
    metal_img = pisir(objeler, malzemeler, "tmp_metal", "EMIT", "Non-Color", boyut, klasor, 8)
    for m in malzemeler:
        nt = m.node_tree
        cikis = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
        nt.links.new(yuzey[m.name], cikis.inputs["Surface"])
        nt.nodes.remove(nt.nodes["metal_pisirme"])
    mp = np.array(metal_img.pixels[:], dtype=np.float32).reshape(-1, 4)
    rp = np.array(puruz_img.pixels[:], dtype=np.float32).reshape(-1, 4)
    birlesik = np.empty_like(mp)
    birlesik[:, 0] = birlesik[:, 1] = birlesik[:, 2] = np.clip(mp[:, 0], 0, 1)
    birlesik[:, 3] = np.clip(1.0 - rp[:, 0], 0, 1)
    mg = bpy.data.images.new(on_ek + "_MetalPuruz", boyut, boyut, alpha=True)
    mg.colorspace_settings.name = "Non-Color"
    mg.pixels.foreach_set(birlesik.ravel())
    mg.filepath_raw = os.path.join(klasor, on_ek + "_MetalPuruz.png")
    mg.file_format = "PNG"
    mg.save()
    for gecici in ("tmp_puruz", "tmp_metal"):
        yol = os.path.join(klasor, gecici + ".png")
        if os.path.exists(yol):
            os.remove(yol)


def obj_yaz(ob, yol, olcek=None):
    """Blender koordinatlariyla OBJ (v, vt, vn, f) - eksen cevirisi Unity tarafinda. olcek: dugum-yerel parcalarda metreyi dugum birimine bolen (sx,sy,sz)."""
    dg = bpy.context.evaluated_depsgraph_get()
    ob_ev = ob.evaluated_get(dg)
    me = ob_ev.to_mesh()
    me.calc_loop_triangles()
    try:
        me.calc_normals_split()
    except Exception:
        pass
    uv = me.uv_layers.active.data if me.uv_layers.active else None
    satirlar = ["# silah parcasi " + ob.name]
    s = olcek or (1.0, 1.0, 1.0)
    for v in me.vertices:
        satirlar.append("v %.6f %.6f %.6f" % (v.co.x / s[0], v.co.y / s[1], v.co.z / s[2]))
    # loop basina uv ve normal: f v/vt/vn, vt/vn loop indeksli
    for lp in me.loops:
        t = uv[lp.index].uv if uv else (0.0, 0.0)
        satirlar.append("vt %.6f %.6f" % (t[0], t[1]))
    kose_n = getattr(me, "corner_normals", None)
    for i, lp in enumerate(me.loops):
        n = kose_n[i].vector if kose_n is not None else lp.normal
        n = Vector((n.x * s[0], n.y * s[1], n.z * s[2])).normalized()  # konum 1/s ile olceklenince normal s ile
        satirlar.append("vn %.5f %.5f %.5f" % (n.x, n.y, n.z))
    for tri in me.loop_triangles:
        satirlar.append("f " + " ".join("%d/%d/%d" % (me.loops[l].vertex_index + 1, l + 1, l + 1) for l in tri.loops))
    with open(yol, "w", encoding="utf-8") as f:
        f.write("\n".join(satirlar) + "\n")
    ob_ev.to_mesh_clear()


def onizle(objeler, yol, goz, bakis, fov=55.0, boy=(1280, 720), motor="BLENDER_EEVEE_NEXT"):
    """goz/bakis Blender uzayinda. Basit uc isik."""
    sahne = bpy.context.scene
    for o in list(sahne.objects):
        if o.type in ("CAMERA", "LIGHT"):
            bpy.data.objects.remove(o)
    cam_data = bpy.data.cameras.new("onizleme_kam")
    cam_data.angle = math.radians(fov)
    cam_data.sensor_fit = "VERTICAL"
    cam_data.clip_start = 0.01
    cam = bpy.data.objects.new("onizleme_kam", cam_data)
    sahne.collection.objects.link(cam)
    cam.location = V3(goz)
    yon = (V3(bakis) - V3(goz)).normalized()
    cam.rotation_euler = yon.to_track_quat("-Z", "Y").to_euler()
    sahne.camera = cam
    for ad, konum, guc, renk in (("gunes", (2.0, -1.5, 4.0), 800, (1.0, 0.95, 0.85)), ("dolgu", (-2.5, -1.0, 2.0), 250, (0.7, 0.8, 1.0)), ("arka", (0.0, 3.0, 2.5), 200, (1.0, 1.0, 1.0))):
        ld = bpy.data.lights.new(ad, "POINT")
        ld.energy = guc
        ld.color = renk
        ld.shadow_soft_size = 0.5
        lo = bpy.data.objects.new(ad, ld)
        sahne.collection.objects.link(lo)
        lo.location = konum
    try:
        sahne.render.engine = motor
    except Exception:
        sahne.render.engine = "BLENDER_EEVEE"
    sahne.render.resolution_x, sahne.render.resolution_y = boy
    sahne.render.resolution_percentage = 100
    sahne.render.image_settings.file_format = "PNG"
    sahne.render.filepath = yol
    dunya = bpy.data.worlds.get("dunya") or bpy.data.worlds.new("dunya")
    sahne.world = dunya
    dunya.use_nodes = True
    arka = dunya.node_tree.nodes.get("Background")
    if arka:
        arka.inputs["Color"].default_value = (0.35, 0.38, 0.42, 1)
        arka.inputs["Strength"].default_value = 0.8
    bpy.ops.render.render(write_still=True)
    print("silah: onizleme", yol)
