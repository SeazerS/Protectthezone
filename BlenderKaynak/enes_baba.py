# enes_baba - boss zombi. Model + iskelet + agirlik + dokular + animasyon.
#
# Calistirma (proje kokunden):
#   blender -b -P BlenderKaynak/enes_baba.py -- <proje_koku> [onizleme_klasoru]
#
# Cikti:
#   Assets/Character/EnesBaba/enes_baba.fbx                (model + 7 animasyon)
#   Assets/Character/EnesBaba/Textures/enes_baba_*.png     (Renk / Normal / AO - pisirilmis)
#   BlenderKaynak/enes_baba.blend                          (elle duzenlemek icin)
#
# Tasarim: ~2.7 m boyunda, kambur, iri gogus ve uzun "goril" kollu bir dev.
# Govde TEK PARCA organik mesh (Skin + Subdivision), ustune kaslar yontuluyor.
# Yuzunun alt yarisinda kafaya kayisla bagli, delikli, perctinli demir maske;
# turuncu parlayan gozler; kafada perctinli plaka ve dikisli yara. Uc katmanli
# pasli omuz zirhlari, gogse civilenmis plaka, capraz kayis, tokali kemer,
# keseler, kemerden sarkan kafatasi, yirtik pestamal. Sag kolda halkali sivri
# demir eldiven, sol kolda bandaj + pranga + sarkan zincir. Sirtina saplanmis
# nervurlu demir cubuklar, dikisli yara izleri, pencelere donmus tirnaklar.
#
# Animasyonlar enes_baba_animasyon.py'de.

import bpy
import bmesh
import math
import os
import random
import sys
from mathutils import Vector, Matrix, noise, kdtree
from mathutils.bvhtree import BVHTree

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PROJE = argv[0] if len(argv) > 0 else os.getcwd()
ONIZLEME = argv[1] if len(argv) > 1 else ""

BURASI = os.path.dirname(os.path.abspath(__file__))
FBX_YOLU = os.path.join(PROJE, "Assets", "Character", "EnesBaba", "enes_baba.fbx")
DOKU_KLASORU = os.path.join(PROJE, "Assets", "Character", "EnesBaba", "Textures")
BLEND_YOLU = os.path.join(PROJE, "BlenderKaynak", "enes_baba.blend")
FPS = 30
DOKU_BOYUTU = 2048
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
sahne = bpy.context.scene
sahne.render.fps = FPS

# ================================================================ ISKELET
# (bas, kuyruk, ebeveyn, bagli) - Blender: Z yukari, karakter -Y'ye bakar.
KEMIKLER = {
    "Root":       ((0, 0, 0),          (0, 0, 0.3),          None,         False),
    "Hips":       ((0, 0, 1.05),       (0, 0, 1.25),         "Root",       False),
    "Spine":      ((0, 0, 1.25),       (0, -0.05, 1.55),     "Hips",       True),
    "Chest":      ((0, -0.05, 1.55),   (0, -0.15, 1.95),     "Spine",      True),
    "Neck":       ((0, -0.15, 1.95),   (0, -0.30, 2.10),     "Chest",      True),
    "Head":       ((0, -0.30, 2.10),   (0, -0.36, 2.42),     "Neck",       True),
    "Jaw":        ((0, -0.36, 2.16),   (0, -0.58, 2.08),     "Head",       False),
}
for taraf, s in (("L", 1), ("R", -1)):
    KEMIKLER.update({
        f"Shoulder.{taraf}": ((0.15 * s, -0.12, 1.90), (0.58 * s, -0.10, 1.93), "Chest", False),
        f"UpperArm.{taraf}": ((0.58 * s, -0.10, 1.93), (0.80 * s, -0.14, 1.38), f"Shoulder.{taraf}", True),
        f"Forearm.{taraf}":  ((0.80 * s, -0.14, 1.38), (0.86 * s, -0.28, 0.84), f"UpperArm.{taraf}", True),
        f"Hand.{taraf}":     ((0.86 * s, -0.28, 0.84), (0.88 * s, -0.34, 0.58), f"Forearm.{taraf}", True),
        f"Thigh.{taraf}":    ((0.26 * s, 0.0, 1.05),   (0.30 * s, -0.06, 0.56), "Hips", False),
        f"Shin.{taraf}":     ((0.30 * s, -0.06, 0.56), (0.30 * s, 0.02, 0.12),  f"Thigh.{taraf}", True),
        f"Foot.{taraf}":     ((0.30 * s, 0.02, 0.12),  (0.30 * s, -0.28, 0.03), f"Shin.{taraf}", True),
    })

arm_veri = bpy.data.armatures.new("enes_baba_iskelet")
# Obje adi FBX kok adindan (enes_baba) farkli olmali - yoksa Unity'de
# "enes_baba/enes_baba" diye ic ice ayni isimli iki obje gorunuyor.
arm = bpy.data.objects.new("Iskelet", arm_veri)
sahne.collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for ad, (bas, kuyruk, ebeveyn, bagli) in KEMIKLER.items():
    eb = arm_veri.edit_bones.new(ad)
    eb.head = bas
    eb.tail = kuyruk
    yon = (Vector(kuyruk) - Vector(bas)).normalized()
    # Yerel Z ekseni ileri (-Y) baksin: boylece her kemikte +X donusu
    # "ucu one dogru" demek. Ileri bakan kemiklerde (cene, ayak) Z asagi.
    eb.align_roll(Vector((0, 0, -1)) if abs(yon.y) > 0.7 else Vector((0, -1, 0)))
for ad, (_, _, ebeveyn, bagli) in KEMIKLER.items():
    if ebeveyn:
        eb = arm_veri.edit_bones[ad]
        eb.parent = arm_veri.edit_bones[ebeveyn]
        eb.use_connect = bagli
bpy.ops.object.mode_set(mode="OBJECT")
# Kok kemigi ayaklarin dibinde: agirlik almasin, sadece tasiyici.
arm_veri.bones["Root"].use_deform = False

def kemik_parcasi(ad):
    bas, kuyruk, _, _ = KEMIKLER[ad]
    return Vector(bas), Vector(kuyruk)

def nokta_dogru_uzakligi(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (a + ab * t - p).length

# ================================================================ MALZEMELER
# Her malzeme prosedurel (gurultu, voronoi, girinti...). Bunlar Cycles ile
# tek bir Renk / Normal / AO dokusuna pisiriliyor; Unity bu dokulari kullaniyor.

METAL_KAYNAGI = {}   # malzeme adi -> metaliklik (sayi ya da dugum soketi)

class Agac:
    def __init__(self, mat):
        self.mat = mat
        self.n = mat.node_tree.nodes
        self.l = mat.node_tree.links
        self.p = self.n["Principled BSDF"]

    def d(self, tip, **oz):
        dugum = self.n.new(tip)
        for k, v in oz.items():
            setattr(dugum, k, v)
        return dugum

    def b(self, cikis, giris):
        self.l.new(cikis, giris)

    def koord(self, olcek=(1, 1, 1)):
        tc = self.d("ShaderNodeTexCoord")
        mp = self.d("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = olcek
        self.b(tc.outputs["Object"], mp.inputs["Vector"])
        return mp.outputs["Vector"]

    def gurultu(self, vektor, olcek, detay=4.0, puruz=0.55):
        g = self.d("ShaderNodeTexNoise")
        g.inputs["Scale"].default_value = olcek
        g.inputs["Detail"].default_value = detay
        g.inputs["Roughness"].default_value = puruz
        self.b(vektor, g.inputs["Vector"])
        return g.outputs["Fac"]

    def voronoi(self, vektor, olcek, ozellik="F1"):
        v = self.d("ShaderNodeTexVoronoi", feature=ozellik)
        v.inputs["Scale"].default_value = olcek
        self.b(vektor, v.inputs["Vector"])
        return v.outputs["Distance"]

    def rampa(self, deger, duraklar):
        r = self.d("ShaderNodeValToRGB")
        e = r.color_ramp.elements
        while len(e) > len(duraklar):
            e.remove(e[-1])
        while len(e) < len(duraklar):
            e.new(0.5)
        for el, (konum, renk) in zip(e, duraklar):
            el.position = konum
            el.color = (*renk, 1.0) if len(renk) == 3 else renk
        self.b(deger, r.inputs["Fac"])
        return r.outputs["Color"]

    def karistir(self, fak, a, b, mod="MIX"):
        m = self.d("ShaderNodeMix", data_type="RGBA", blend_type=mod)
        fak_g = [i for i in m.inputs if i.name == "Factor" and i.type == "VALUE"][0]
        a_g = [i for i in m.inputs if i.name == "A" and i.type == "RGBA"][0]
        b_g = [i for i in m.inputs if i.name == "B" and i.type == "RGBA"][0]
        for giris, deger in ((fak_g, fak), (a_g, a), (b_g, b)):
            if isinstance(deger, (int, float)):
                giris.default_value = deger
            elif isinstance(deger, tuple):
                giris.default_value = (*deger, 1.0) if len(deger) == 3 else deger
            else:
                self.b(deger, giris)
        return [o for o in m.outputs if o.type == "RGBA"][0]

    def matematik(self, islem, a, b=0.0, sinirla=False):
        m = self.d("ShaderNodeMath", operation=islem, use_clamp=sinirla)
        for giris, deger in ((m.inputs[0], a), (m.inputs[1], b)):
            if isinstance(deger, (int, float)):
                giris.default_value = deger
            else:
                self.b(deger, giris)
        return m.outputs[0]

    def girinti(self):
        geo = self.d("ShaderNodeNewGeometry")
        return geo.outputs["Pointiness"]

    def yukseklik_z(self):
        return self.eksen("Z")

    def eksen(self, ad, aralik=None):
        """Obje uzayinda X/Y/Z degeri; aralik=(a, b) verilirse 0..1'e eslenir."""
        tc = self.d("ShaderNodeTexCoord")
        ay = self.d("ShaderNodeSeparateXYZ")
        self.b(tc.outputs["Object"], ay.inputs["Vector"])
        if aralik is None:
            return ay.outputs[ad]
        mr = self.d("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = aralik[0]
        mr.inputs["From Max"].default_value = aralik[1]
        self.b(ay.outputs[ad], mr.inputs["Value"])
        return mr.outputs["Result"]

    def bitir(self, renk, puruzluluk, kabartma=None, kuvvet=0.4, mesafe=0.02, metal=0.0):
        self.b(renk, self.p.inputs["Base Color"])
        if isinstance(puruzluluk, float):
            self.p.inputs["Roughness"].default_value = puruzluluk
        else:
            self.b(puruzluluk, self.p.inputs["Roughness"])
        # metal sabit ya da soket olabilir; metal haritasi pisirilirken kullaniliyor
        METAL_KAYNAGI[self.mat.name] = metal
        if isinstance(metal, float):
            self.p.inputs["Metallic"].default_value = metal
        else:
            self.b(metal, self.p.inputs["Metallic"])
        if kabartma is not None:
            bump = self.d("ShaderNodeBump")
            bump.inputs["Strength"].default_value = kuvvet
            bump.inputs["Distance"].default_value = mesafe
            self.b(kabartma, bump.inputs["Height"])
            self.b(bump.outputs["Normal"], self.p.inputs["Normal"])


def yeni_malzeme(ad):
    m = bpy.data.materials.new(ad)
    m.use_nodes = True
    return m, Agac(m)

def mal_deri():
    m, a = yeni_malzeme("EB_Deri")
    k = a.koord()
    # temel: zeytin yesili, lekeli
    leke = a.gurultu(k, 3.0, 6.0)
    renk = a.rampa(leke, [(0.30, (0.050, 0.075, 0.030)), (0.55, (0.105, 0.140, 0.060)), (0.80, (0.150, 0.180, 0.085))])
    # morluklar (mor-gri)
    mor = a.rampa(a.gurultu(k, 1.4, 3.0), [(0.55, (0, 0, 0)), (0.72, (1, 1, 1))])
    renk = a.karistir(mor, renk, (0.085, 0.060, 0.075))
    # damarlar: guclu carpitilmis, ince voronoi kenarlari - sadece gurultu
    # maskesinin acik oldugu yerlerde (yoksa her yer kaplumbaga kabugu gibi hucre oluyor)
    carpik = a.karistir(0.65, k, a.d("ShaderNodeTexNoise").outputs["Color"])
    damar_d = a.voronoi(carpik, 6.0, "DISTANCE_TO_EDGE")
    damar_ham = a.rampa(damar_d, [(0.0, (1, 1, 1)), (0.018, (0, 0, 0))])
    damar_maske = a.rampa(a.gurultu(k, 2.2, 3.0), [(0.52, (0, 0, 0)), (0.64, (1, 1, 1))])
    damar = a.karistir(1.0, damar_ham, damar_maske, "MULTIPLY")
    renk = a.karistir(a.matematik("MULTIPLY", damar, 0.7), renk, (0.030, 0.050, 0.050))
    # girintiler koyu (kir), cikintilar acik
    gir = a.rampa(a.girinti(), [(0.44, (0.35, 0.35, 0.35)), (0.50, (1, 1, 1)), (0.58, (1.35, 1.35, 1.25))])
    renk = a.karistir(1.0, renk, gir, "MULTIPLY")
    # ayaklara dogru camur
    alt = a.rampa(a.yukseklik_z(), [(0.0, (0.35, 0.30, 0.24)), (0.55, (1, 1, 1))])
    renk = a.karistir(1.0, renk, alt, "MULTIPLY")
    # gunes gormeyen gogus/karin daha acik-sarimsi, sirt koyu (hayvan gibi)
    on_arka = a.rampa(a.eksen("Y", (-0.55, 0.45)), [(0.0, (1.20, 1.14, 0.90)), (0.45, (1, 1, 1)), (1.0, (0.70, 0.74, 0.68))])
    renk = a.karistir(1.0, renk, on_arka, "MULTIPLY")
    # eklem/parmak uclarinda kizarik-morumsu tahris
    tahris = a.rampa(a.girinti(), [(0.53, (0, 0, 0)), (0.62, (1, 1, 1))])
    renk = a.karistir(a.matematik("MULTIPLY", tahris, 0.35), renk, (0.20, 0.09, 0.07))
    # kabartma: ince kirisiklik + kabarik damarlar + gozenek
    kir = a.gurultu(k, 38.0, 4.0, 0.6)
    gozenek = a.voronoi(k, 160.0)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", kir, 0.6),
                      a.matematik("MULTIPLY", a.karistir(damar, (0, 0, 0), (1, 1, 1)), 0.5))
    yuk = a.matematik("ADD", yuk, a.matematik("MULTIPLY", gozenek, 0.25))
    # yagli/terli bolgeler daha parlak, girintiler (islak) parlak, geri kalan mat
    puruz = a.rampa(a.gurultu(k, 4.0, 3.0), [(0.35, (0.48, 0.48, 0.48)), (0.7, (0.74, 0.74, 0.74))])
    puruz = a.karistir(a.rampa(a.girinti(), [(0.42, (1, 1, 1)), (0.48, (0, 0, 0))]), puruz, (0.35, 0.35, 0.35))
    a.bitir(renk, puruz, yuk, kuvvet=0.35, mesafe=0.01)
    return m

def mal_pas(ad="EB_Pas", koyu=False):
    m, a = yeni_malzeme(ad)
    k = a.koord()
    g = a.gurultu(k, 5.0, 8.0, 0.65)
    renk = a.rampa(g, [(0.35, (0.070, 0.030, 0.015)), (0.55, (0.240, 0.090, 0.030)),
                       (0.70, (0.380, 0.170, 0.070)), (0.85, (0.300, 0.250, 0.200))])
    cukur = a.voronoi(k, 28.0)
    gir = a.rampa(a.girinti(), [(0.45, (0.4, 0.4, 0.4)), (0.52, (1, 1, 1))])
    renk = a.karistir(1.0, renk, gir, "MULTIPLY")
    if koyu:
        renk = a.karistir(0.5, renk, (0.05, 0.03, 0.02), "MULTIPLY")
    yuk = a.matematik("ADD", g, a.matematik("MULTIPLY", cukur, 0.6))
    # kalin pas tabakasi mat ve metal degil; pasin dokuldugu acik yerler metal
    acik_metal = a.rampa(g, [(0.72, (0, 0, 0)), (0.80, (1, 1, 1))])
    metal = a.matematik("ADD", a.matematik("MULTIPLY", acik_metal, 0.6), 0.15)
    puruz = a.rampa(g, [(0.5, (0.92, 0.92, 0.92)), (0.80, (0.55, 0.55, 0.55))])
    a.bitir(renk, puruz, yuk, kuvvet=0.6, mesafe=0.01, metal=metal)
    return m

def mal_metal(ad="EB_Metal", taban=(0.40, 0.40, 0.42)):
    # Metalik is akisinda taban renk = yansima rengi: demir ~0.55. Daha koyusu
    # (eski 0.2) metal parcalari simsiyah gosteriyordu.
    m, a = yeni_malzeme(ad)
    k = a.koord()
    cizik_k = a.koord((60.0, 2.0, 2.0))
    cizik = a.rampa(a.gurultu(cizik_k, 1.0, 2.0), [(0.62, (0, 0, 0)), (0.66, (1, 1, 1))])
    renk = a.karistir(cizik, taban, (0.70, 0.70, 0.72))
    # kenar asinmasi (parlak) ve girintide pas
    kenar = a.rampa(a.girinti(), [(0.52, (0, 0, 0)), (0.60, (1, 1, 1))])
    renk = a.karistir(kenar, renk, (0.78, 0.77, 0.75))
    pas_m = a.rampa(a.matematik("ADD", a.matematik("MULTIPLY", a.girinti(), -1.0, False), 1.0),
                    [(0.50, (0, 0, 0)), (0.56, (1, 1, 1))])
    pas_g = a.rampa(a.gurultu(k, 9.0, 6.0), [(0.4, (0.12, 0.05, 0.02)), (0.7, (0.32, 0.13, 0.05))])
    renk = a.karistir(a.karistir(pas_m, (0, 0, 0), (1, 1, 1)), renk, pas_g)
    gocuk = a.gurultu(k, 3.0, 2.0)
    yuk = a.matematik("ADD", a.matematik("MULTIPLY", gocuk, 0.8), a.matematik("MULTIPLY", a.karistir(cizik, (0, 0, 0), (1, 1, 1)), -0.15))
    # cizikler ve asinmis kenarlar parlak, pasli girintiler mat ve metal degil
    # asinmis demir: ayna gibi degil, yari mat
    puruz = a.karistir(cizik, (0.52, 0.52, 0.52), (0.32, 0.32, 0.32))
    puruz = a.karistir(kenar, puruz, (0.30, 0.30, 0.30))
    puruz = a.karistir(pas_m, puruz, (0.85, 0.85, 0.85))
    metal = a.matematik("SUBTRACT", 0.95, a.matematik("MULTIPLY", pas_m, 0.8), True)
    a.bitir(renk, puruz, yuk, kuvvet=0.3, mesafe=0.02, metal=metal)
    return m

def mal_kemer():
    m, a = yeni_malzeme("EB_Kemer")
    k = a.koord()
    renk = a.rampa(a.gurultu(k, 6.0, 5.0), [(0.3, (0.060, 0.030, 0.015)), (0.7, (0.170, 0.085, 0.040))])
    kenar = a.rampa(a.girinti(), [(0.52, (0, 0, 0)), (0.62, (1, 1, 1))])
    renk = a.karistir(kenar, renk, (0.30, 0.18, 0.10))
    # ince, seyrek catlaklar (her yer fayans gibi olmasin diye gurultuyle maskeli)
    catlak_ham = a.rampa(a.voronoi(a.karistir(0.5, k, a.d("ShaderNodeTexNoise").outputs["Color"]), 22.0,
                                   "DISTANCE_TO_EDGE"), [(0.0, (0, 0, 0)), (0.012, (1, 1, 1))])
    maske = a.rampa(a.gurultu(k, 3.0), [(0.5, (1, 1, 1)), (0.62, (0, 0, 0))])
    catlak = a.karistir(maske, catlak_ham, (1, 1, 1), "LIGHTEN")
    renk = a.karistir(0.6, renk, catlak, "MULTIPLY")
    # asinmis kenarlar cilali parlak
    puruz = a.karistir(kenar, (0.80, 0.80, 0.80), (0.58, 0.58, 0.58))
    a.bitir(renk, puruz, a.matematik("ADD", a.gurultu(k, 30.0), a.matematik("MULTIPLY", catlak, 0.3)),
            kuvvet=0.35, mesafe=0.01)
    return m

def mal_kumas():
    m, a = yeni_malzeme("EB_Kumas")
    k = a.koord()
    renk = a.rampa(a.gurultu(k, 4.0, 5.0), [(0.3, (0.130, 0.105, 0.070)), (0.7, (0.250, 0.205, 0.140))])
    # kan lekeleri
    kan = a.rampa(a.gurultu(k, 2.5, 6.0, 0.7), [(0.62, (0, 0, 0)), (0.68, (1, 1, 1))])
    renk = a.karistir(kan, renk, (0.140, 0.020, 0.012))
    # alt kenara dogru kir
    alt = a.rampa(a.yukseklik_z(), [(0.05, (0.30, 0.26, 0.20)), (1.05, (1, 1, 1))])
    renk = a.karistir(1.0, renk, alt, "MULTIPLY")
    dalga1 = a.d("ShaderNodeTexWave", wave_type="BANDS", bands_direction="X")
    dalga1.inputs["Scale"].default_value = 260.0
    a.b(k, dalga1.inputs["Vector"])
    dalga2 = a.d("ShaderNodeTexWave", wave_type="BANDS", bands_direction="Z")
    dalga2.inputs["Scale"].default_value = 260.0
    a.b(k, dalga2.inputs["Vector"])
    dokuma = a.matematik("MULTIPLY", a.matematik("MULTIPLY", dalga1.outputs["Fac"], dalga2.outputs["Fac"]), 0.35)
    a.bitir(renk, 0.95, a.matematik("ADD", dokuma, a.gurultu(k, 12.0)), kuvvet=0.18, mesafe=0.005)
    return m

def mal_duz(ad, renk, puruz, isik=None, metal=0.0):
    m, a = yeni_malzeme(ad)
    a.p.inputs["Base Color"].default_value = (*renk, 1.0)
    a.p.inputs["Roughness"].default_value = puruz
    a.p.inputs["Metallic"].default_value = metal
    if isik:
        a.p.inputs["Emission Color"].default_value = (*isik, 1.0)
        a.p.inputs["Emission Strength"].default_value = 6.0
    return m

def mal_dis():
    m, a = yeni_malzeme("EB_Dis")
    k = a.koord()
    sari = a.rampa(a.girinti(), [(0.44, (0.25, 0.18, 0.08)), (0.52, (0.70, 0.62, 0.45)), (0.6, (0.82, 0.78, 0.66))])
    leke = a.rampa(a.gurultu(k, 20.0), [(0.4, (0.8, 0.75, 0.6)), (0.7, (1, 1, 1))])
    a.bitir(a.karistir(1.0, sari, leke, "MULTIPLY"), 0.45, a.gurultu(k, 40.0), kuvvet=0.2, mesafe=0.005)
    return m

def mal_yara():
    m, a = yeni_malzeme("EB_Yara")
    k = a.koord()
    # kurumus kan kabugu: koyu kahve-bordo, ortada az biraz islak kirmizi
    renk = a.rampa(a.gurultu(k, 25.0, 4.0), [(0.3, (0.040, 0.010, 0.006)), (0.6, (0.090, 0.018, 0.010)),
                                             (0.8, (0.150, 0.025, 0.015))])
    # ortasi hala islak (parlak), kenarlari kurumus (mat)
    puruz = a.rampa(a.gurultu(k, 25.0, 4.0), [(0.4, (0.70, 0.70, 0.70)), (0.7, (0.12, 0.12, 0.12))])
    a.bitir(renk, puruz, a.gurultu(k, 30.0), kuvvet=0.6, mesafe=0.01)
    return m

MAL = {
    "deri":   mal_deri(),
    "kemer":  mal_kemer(),
    "metal":  mal_metal(),
    "pas":    mal_pas(),
    "kumas":  mal_kumas(),
    "goz":    mal_duz("EB_Goz", (1.00, 0.45, 0.05), 0.3, (1.0, 0.4, 0.02)),
    "dis":    mal_dis(),
    "zincir": mal_metal("EB_Zincir", (0.46, 0.46, 0.48)),
    "yara":   mal_yara(),
    "iplik":  mal_duz("EB_Iplik", (0.05, 0.035, 0.025), 0.8),
}
MAL_SIRA = list(MAL.keys())

# ================================================================ GOVDE (tek parca)
# Skin modifier: dugumler + yaricaplar -> kesintisiz kalin govde.
# Subdivision ile yumusatilip mesh'e cevriliyor, sonra kaslar yontuluyor.

SKIN_OLCEK = 1.13   # subdivision govdeyi biraz inceltiyor, telafi
DUGUM = {}
KENAR = []

def dg(ad, konum, rx, ry=None):
    DUGUM[ad] = (Vector(konum), (rx * SKIN_OLCEK, (ry if ry else rx) * SKIN_OLCEK))

def zincirle(*adlar):
    for a, b in zip(adlar, adlar[1:]):
        KENAR.append((a, b))

dg("pelvis",    (0, 0.00, 1.02), 0.34, 0.27)
dg("bel",       (0, -0.05, 1.26), 0.38, 0.33)
dg("gogus",     (0, -0.08, 1.56), 0.53, 0.42)
dg("ust_gogus", (0, -0.05, 1.84), 0.55, 0.40)
dg("boyun_kok", (0, -0.12, 2.00), 0.25, 0.22)
dg("boyun",     (0, -0.24, 2.10), 0.175, 0.17)   # kalin, boga boynu
dg("cene",      (0, -0.36, 2.19), 0.17, 0.17)    # genis cene (maskenin altinda)
dg("kafa",      (0, -0.37, 2.30), 0.19, 0.20)
dg("kafa_ust",  (0, -0.35, 2.40), 0.15, 0.15)    # basik, duz kafatasi
zincirle("pelvis", "bel", "gogus", "ust_gogus", "boyun_kok", "boyun", "cene", "kafa", "kafa_ust")

PARMAK_UCLARI = []   # (uc, orta) - pence tirnaklari icin
AYAK_UCLARI = []

for t, s in (("L", 1), ("R", -1)):
    dg(f"kl{t}",     (0.30 * s, -0.08, 1.95), 0.20, 0.18)
    dg(f"om{t}",     (0.56 * s, -0.10, 1.92), 0.20, 0.19)
    dg(f"pazu{t}",   (0.69 * s, -0.12, 1.65), 0.17, 0.17)
    dg(f"dirsek{t}", (0.80 * s, -0.14, 1.38), 0.13, 0.13)
    dg(f"onkol{t}",  (0.84 * s, -0.20, 1.13), 0.15, 0.14)
    dg(f"bilek{t}",  (0.86 * s, -0.27, 0.88), 0.10, 0.10)
    dg(f"avuc{t}",   (0.87 * s, -0.31, 0.76), 0.11, 0.075)
    zincirle("ust_gogus", f"kl{t}", f"om{t}", f"pazu{t}", f"dirsek{t}", f"onkol{t}", f"bilek{t}", f"avuc{t}")
    # dort parmak (hafif kivrik) + basparmak
    # parmaklar arasinda bosluk kalsin diye (eldiven gibi kaynasmasin) daha
    # aralikli ve ince; uzunluklari farkli (orta parmak en uzun)
    for i, (y, uz) in enumerate(((-0.405, 0.92), (-0.343, 1.0), (-0.281, 0.95), (-0.222, 0.82))):
        dg(f"p{t}{i}a", (0.885 * s, y, 0.685), 0.031)
        dg(f"p{t}{i}b", (0.870 * s, y - 0.008, 0.685 - 0.075 * uz), 0.027)
        dg(f"p{t}{i}c", (0.835 * s, y - 0.004, 0.685 - 0.125 * uz), 0.022)
        zincirle(f"avuc{t}", f"p{t}{i}a", f"p{t}{i}b", f"p{t}{i}c")
        PARMAK_UCLARI.append((f"p{t}{i}c", f"p{t}{i}b", f"Hand.{t}"))
    dg(f"bp{t}a", (0.83 * s, -0.39, 0.78), 0.038)
    dg(f"bp{t}b", (0.81 * s, -0.44, 0.72), 0.032)
    dg(f"bp{t}c", (0.80 * s, -0.455, 0.67), 0.026)
    zincirle(f"avuc{t}", f"bp{t}a", f"bp{t}b", f"bp{t}c")
    PARMAK_UCLARI.append((f"bp{t}c", f"bp{t}b", f"Hand.{t}"))

    dg(f"kalca{t}",  (0.24 * s, -0.01, 0.98), 0.21, 0.21)
    dg(f"uyluk{t}",  (0.28 * s, -0.04, 0.78), 0.215, 0.20)
    dg(f"diz{t}",    (0.30 * s, -0.07, 0.56), 0.15, 0.15)
    dg(f"baldir{t}", (0.30 * s, -0.01, 0.37), 0.155, 0.15)
    dg(f"ab{t}",     (0.30 * s, 0.02, 0.14), 0.10, 0.10)
    dg(f"ayak{t}",   (0.30 * s, -0.12, 0.075), 0.11, 0.07)
    dg(f"pk{t}",     (0.30 * s, -0.25, 0.055), 0.105, 0.05)
    zincirle("pelvis", f"kalca{t}", f"uyluk{t}", f"diz{t}", f"baldir{t}", f"ab{t}", f"ayak{t}", f"pk{t}")
    for j, dx in enumerate((-0.055, 0.0, 0.055)):
        dg(f"ap{t}{j}", ((0.30 + dx) * s, -0.33, 0.045), 0.032)
        zincirle(f"pk{t}", f"ap{t}{j}")
        AYAK_UCLARI.append((f"ap{t}{j}", f"pk{t}", f"Foot.{t}"))

adlar = list(DUGUM.keys())
graf = bpy.data.meshes.new("govde_graf")
graf.from_pydata([DUGUM[a][0] for a in adlar], [(adlar.index(a), adlar.index(b)) for a, b in KENAR], [])
graf_obj = bpy.data.objects.new("govde_graf", graf)
sahne.collection.objects.link(graf_obj)
skin = graf_obj.modifiers.new("Skin", "SKIN")
skin.branch_smoothing = 0.4
skin.use_smooth_shade = True
if len(graf.skin_vertices) == 0:
    graf.skin_vertices.new()
for i, a in enumerate(adlar):
    sv = graf.skin_vertices[0].data[i]
    sv.radius = DUGUM[a][1]
    sv.use_root = (a == "pelvis")
alt_bolum = graf_obj.modifiers.new("Subsurf", "SUBSURF")
alt_bolum.levels = 2
alt_bolum.render_levels = 2
bpy.context.view_layer.update()
dg_eval = bpy.context.evaluated_depsgraph_get()
govde_mesh = bpy.data.meshes.new_from_object(graf_obj.evaluated_get(dg_eval))
govde_mesh.name = "enes_baba_govde"
bpy.data.objects.remove(graf_obj)

# ---------------------------------------------------------------- kas yontma

bm = bmesh.new()
bm.from_mesh(govde_mesh)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.normal_update()
NORMAL = {v.index: v.normal.copy() for v in bm.verts}
bm.verts.ensure_lookup_table()

def tumsek(merkez, r, h, olcek=(1, 1, 1)):
    c = Vector(merkez)
    for v in bm.verts:
        d = v.co - c
        d = Vector((d.x / olcek[0], d.y / olcek[1], d.z / olcek[2])).length / r
        if d < 1.0:
            v.co += NORMAL[v.index] * h * (1 - d * d) ** 2

def cizgi(a, b, r, h):
    a, b = Vector(a), Vector(b)
    for v in bm.verts:
        d = nokta_dogru_uzakligi(v.co, a, b) / r
        if d < 1.0:
            v.co += NORMAL[v.index] * h * (1 - d * d) ** 2

def cift(fn, konum, *args, **kw):
    fn((konum[0], konum[1], konum[2]), *args, **kw)
    fn((-konum[0], konum[1], konum[2]), *args, **kw)

def cift_cizgi(a, b, r, h):
    cizgi(a, b, r, h)
    cizgi((-a[0], a[1], a[2]), (-b[0], b[1], b[2]), r, h)

# gogus kaslari + alt kenar oluklari
cift(tumsek, (0.20, -0.46, 1.78), 0.20, 0.045, (1.0, 0.6, 0.7))
cift_cizgi((0.05, -0.50, 1.66), (0.34, -0.42, 1.68), 0.035, -0.014)
# karin kaslari (3 sira) + orta cizgi + yanlar
for z in (1.29, 1.41, 1.53):
    cift(tumsek, (0.085, -0.45, z), 0.06, 0.016)
cizgi((0, -0.48, 1.20), (0, -0.50, 1.62), 0.022, -0.012)
cift(tumsek, (0.30, -0.32, 1.30), 0.12, 0.02)
# trapez, sirt kamburu, kanatlar, omurga olugu
cift(tumsek, (0.20, 0.00, 2.03), 0.20, 0.07)
tumsek((0, 0.24, 1.86), 0.34, 0.08)
cift(tumsek, (0.32, 0.18, 1.60), 0.18, 0.04)
cizgi((0, 0.36, 1.20), (0, 0.38, 1.95), 0.04, -0.025)
# kollar
cift(tumsek, (0.57, -0.12, 1.97), 0.16, 0.04)
cift(tumsek, (0.71, -0.27, 1.66), 0.11, 0.04)
cift(tumsek, (0.68, 0.02, 1.66), 0.11, 0.035)
cift(tumsek, (0.83, -0.26, 1.22), 0.11, 0.03)
cift(tumsek, (0.86, -0.38, 0.73), 0.05, 0.015)   # parmak bogumlari
# bacaklar
cift(tumsek, (0.28, -0.21, 0.84), 0.12, 0.03)
cift(tumsek, (0.30, 0.09, 0.40), 0.10, 0.04)
cift(tumsek, (0.30, -0.18, 0.57), 0.06, 0.015)   # diz kapagi
# YUZ: kas cikintisi (V), goz cukurlari, elmacik, burun, sakaklar
cift(tumsek, (0.075, -0.540, 2.335), 0.068, 0.046, (1.3, 0.8, 0.6))
tumsek((0, -0.560, 2.312), 0.04, 0.025)
tumsek((0, -0.25, 2.33), 0.14, 0.03)            # ense kemigi cikintisi
cift(tumsek, (0.13, -0.27, 2.17), 0.10, 0.03)   # cene kaslari
cift(tumsek, (0.07, -0.548, 2.285), 0.042, -0.03)
cift(tumsek, (0.12, -0.50, 2.22), 0.06, 0.02)
tumsek((0, -0.565, 2.26), 0.045, 0.035, (0.7, 1.0, 1.2))
cift(tumsek, (0.018, -0.588, 2.236), 0.012, -0.012)
cift(tumsek, (0.17, -0.40, 2.32), 0.06, -0.012)
# kafatasinda yumrular + yara olugu
for p in ((0.08, -0.30, 2.46), (-0.10, -0.25, 2.42), (0.03, -0.18, 2.36)):
    tumsek(p, 0.05, 0.015)
KAFA_YARA = ((-0.10, -0.48, 2.42), (0.07, -0.30, 2.49))
cizgi(KAFA_YARA[0], KAFA_YARA[1], 0.016, -0.013)
GOVDE_YARA = ((-0.30, -0.41, 1.66), (-0.06, -0.47, 1.40))
cizgi(GOVDE_YARA[0], GOVDE_YARA[1], 0.016, -0.011)

# ince organik bozulma (tam simetri ve "plastik" gorunum olmasin)
for v in bm.verts:
    n = noise.noise(v.co * 14.0) * 0.006 + noise.noise(v.co * 40.0) * 0.0015
    v.co += NORMAL[v.index] * n

bm.normal_update()
bm.to_mesh(govde_mesh)
govde = bpy.data.objects.new("enes_baba_govde", govde_mesh)
sahne.collection.objects.link(govde)
for poly in govde_mesh.polygons:
    poly.use_smooth = True
govde_mesh.materials.append(MAL["deri"])

# Govde yuzeyi: aksesuarlari tam ustune oturtmak icin
BVH = BVHTree.FromBMesh(bm)
bm.free()

def yapistir(p, ofset=0.0):
    """p'ye en yakin govde yuzey noktasi (+ normal yonunde ofset) ve normal."""
    konum, normal, _, _ = BVH.find_nearest(Vector(p))
    return konum + normal * ofset, normal

def isin(baslangic, yon, ofset=0.0):
    """Disaridan govdeye isin: ilk carptigi yuzey noktasi."""
    konum, normal, _, _ = BVH.ray_cast(Vector(baslangic), Vector(yon).normalized())
    if konum is None:
        return yapistir(baslangic, ofset)
    return konum + normal * ofset, normal

def kesit_yaricapi(merkez, eksen, guvenlik=0.012):
    """Bir uzvun bu noktadaki en kalin yaricapi (bileklik/bandaj icin)."""
    eksen = Vector(eksen).normalized()
    u = eksen.orthogonal().normalized()
    w = eksen.cross(u)
    # Isin uzvun ICINDEN disari atiliyor: ilk carptigi yuzey o uzvun kendisi
    # (disaridan atilsa yandaki govdeye carpabilirdi).
    en_buyuk = 0.0
    for i in range(12):
        a = 2 * math.pi * i / 12
        yon = u * math.cos(a) + w * math.sin(a)
        konum, _, _, _ = BVH.ray_cast(Vector(merkez), yon, 0.45)
        if konum is not None:
            en_buyuk = max(en_buyuk, (konum - Vector(merkez)).length)
    return (en_buyuk if en_buyuk > 0 else 0.12) + guvenlik

# ---------------------------------------------------------------- agirliklar
# Tek parca, kapali govde -> Blender'in otomatik (bone heat) agirliklari.
bpy.ops.object.select_all(action="DESELECT")
govde.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")

# Isi cozumu bulamadigi koseler kalirsa: en yakin kemige ata.
DEFORM = [ad for ad in KEMIKLER if ad != "Root"]
eksik = [v for v in govde_mesh.vertices if sum(g.weight for g in v.groups) < 0.01]
if eksik:
    print("enes_baba: %d agirliksiz kose en yakin kemige atandi" % len(eksik))
    for v in eksik:
        en_yakin = min(DEFORM, key=lambda k: nokta_dogru_uzakligi(v.co, *kemik_parcasi(k)))
        grup = govde.vertex_groups.get(en_yakin) or govde.vertex_groups.new(name=en_yakin)
        grup.add([v.index], 1.0, "REPLACE")

# ================================================================ AKSESUAR YARDIMCILARI

PARCALAR = []  # (bmesh, malzeme_adi, aday_kemikler)

# govde: None = parca sert, kemikler listesine gore agirlik alir. Kemik adlari
# listesi verilirse parca DERIYE yapisir: agirliklar en yakin govde
# koselerinden (yalniz bu kemiklerin payi) kopyalanir. Kemer, kayis, diz bandi
# gibi tene oturan parcalar bu sayede yururken deriye girmez / havada kalmaz.
def ekle(bm, mal, kemikler, organik=0.0, govde=None):
    if organik > 0:
        bm.normal_update()
        for v in bm.verts:
            v.co += v.normal * noise.noise(v.co * 9.0) * organik
    PARCALAR.append((bm, mal, kemikler, govde))

GOVDE_KEMER = ["Hips", "Spine", "Chest", "Thigh.L", "Thigh.R"]

def matris(konum=(0, 0, 0), olcek=(1, 1, 1), donus=(0, 0, 0)):
    return (Matrix.Translation(Vector(konum))
            @ Matrix.Rotation(math.radians(donus[2]), 4, "Z")
            @ Matrix.Rotation(math.radians(donus[1]), 4, "Y")
            @ Matrix.Rotation(math.radians(donus[0]), 4, "X")
            @ Matrix.Diagonal((*olcek, 1)))

def donustur(bm, konum=(0, 0, 0), olcek=(1, 1, 1), donus=(0, 0, 0)):
    bmesh.ops.transform(bm, matrix=matris(konum, olcek, donus), verts=bm.verts)
    return bm

def hizala(yon):
    """+Z eksenini 'yon'a ceviren donus matrisi."""
    return Vector((0, 0, 1)).rotation_difference(Vector(yon).normalized()).to_matrix().to_4x4()

def kure(konum, olcek, seg=16, halka=10, donus=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=halka, radius=1.0)
    return donustur(bm, konum, olcek, donus)

def yuzey_kure(p, olcek, gomme=0.004, seg=12, halka=8):
    """Yuzeye yapisik, normali yonunde basik kure (yara, percin...)."""
    konum, n = yapistir(p, -gomme)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=halka, radius=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(konum) @ hizala(n) @ Matrix.Diagonal((*olcek, 1)), verts=bm.verts)
    return bm

def kutu(konum, olcek, pah=0.25, donus=(0, 0, 0)):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    bmesh.ops.bevel(bm, geom=bm.verts[:] + bm.edges[:], offset=pah, segments=2, profile=0.5, affect="EDGES")
    return donustur(bm, konum, olcek, donus)

def koni(a, b, r1, r2, seg=12, kesit=5, siskinlik=0.0):
    a, b = Vector(a), Vector(b)
    uzunluk = (b - a).length
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r1, radius2=r2, depth=uzunluk)
    if kesit > 0:
        dikey = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 1e-5]
        bmesh.ops.subdivide_edges(bm, edges=dikey, cuts=kesit, use_grid_fill=True)
    if siskinlik:
        for v in bm.verts:
            t = (v.co.z + uzunluk / 2) / uzunluk
            k = 1 + siskinlik * math.sin(math.pi * t)
            v.co.x *= k
            v.co.y *= k
    bmesh.ops.transform(bm, matrix=Matrix.Translation((a + b) / 2) @ hizala(b - a), verts=bm.verts)
    return bm

def civi(nokta, yon, uzunluk, r, seg=8):
    nokta = Vector(nokta)
    return koni(nokta, nokta + Vector(yon).normalized() * uzunluk, r, 0.0015, seg=seg, kesit=1)

def simit(konum, R, r, matris_ek=None, seg=16, kesit=6, olcek=(1, 1, 1)):
    bm = bmesh.new()
    halkalar = []
    for i in range(seg):
        u = 2 * math.pi * i / seg
        halka = []
        for j in range(kesit):
            w = 2 * math.pi * j / kesit
            halka.append(bm.verts.new(((R + r * math.cos(w)) * math.cos(u) * olcek[0],
                                       (R + r * math.cos(w)) * math.sin(u) * olcek[1],
                                       r * math.sin(w) * olcek[2])))
        halkalar.append(halka)
    for i in range(seg):
        for j in range(kesit):
            bm.faces.new((halkalar[i][j], halkalar[(i + 1) % seg][j],
                          halkalar[(i + 1) % seg][(j + 1) % kesit], halkalar[i][(j + 1) % kesit]))
    M = Matrix.Translation(Vector(konum)) @ (matris_ek if matris_ek is not None else Matrix.Identity(4))
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
    return bm

def altigen_civata(konum, normal, r=0.016):
    konum, normal = Vector(konum), Vector(normal).normalized()
    return koni(konum - normal * 0.004, konum + normal * 0.012, r, r * 0.85, seg=6, kesit=0)

def serit(noktalar, normaller, genislik, kalinlik, kapali=False):
    """Yuzey normallerine yatik duran yassi kayis/bandaj."""
    bm = bmesh.new()
    n = len(noktalar)
    halkalar = []
    for i, p in enumerate(noktalar):
        if kapali:
            t = noktalar[(i + 1) % n] - noktalar[i - 1]
        else:
            t = noktalar[min(i + 1, n - 1)] - noktalar[max(i - 1, 0)]
        t.normalize()
        nrm = Vector(normaller[i])
        yan = nrm.cross(t).normalized()
        nrm = t.cross(yan).normalized()
        w, h = genislik / 2, kalinlik / 2
        halkalar.append([bm.verts.new(p + yan * w + nrm * h), bm.verts.new(p - yan * w + nrm * h),
                         bm.verts.new(p - yan * w - nrm * h), bm.verts.new(p + yan * w - nrm * h)])
    son = n if kapali else n - 1
    for i in range(son):
        a, b = halkalar[i], halkalar[(i + 1) % n]
        for j in range(4):
            bm.faces.new((a[j], b[j], b[(j + 1) % 4], a[(j + 1) % 4]))
    if not kapali:
        bm.faces.new(halkalar[0][::-1])
        bm.faces.new(halkalar[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def yuzey_seridi(kaba_noktalar, genislik, kalinlik, kapali=False, ara=3):
    """Kaba noktalari sikilastirip govde yuzeyine yapistirir, sonra serit."""
    kaba = [Vector(p) for p in kaba_noktalar]
    sik = []
    adim = len(kaba) if kapali else len(kaba) - 1
    for i in range(adim):
        a, b = kaba[i], kaba[(i + 1) % len(kaba)]
        for k in range(ara):
            sik.append(a.lerp(b, k / ara))
    if not kapali:
        sik.append(kaba[-1])
    noktalar, normaller = [], []
    for p in sik:
        konum, n = yapistir(p, kalinlik / 2 + 0.004)
        noktalar.append(konum)
        normaller.append(n)
    return serit(noktalar, normaller, genislik, kalinlik, kapali)

def sargi(a, b, tur, genislik, kalinlik, faz=0.0):
    """a->b ekseni etrafinda spiral bandaj."""
    a, b = Vector(a), Vector(b)
    eksen = (b - a).normalized()
    u = eksen.orthogonal().normalized()
    w = eksen.cross(u)
    noktalar, normaller = [], []
    adet = int(tur * 20)
    for i in range(adet + 1):
        t = i / adet
        c = a.lerp(b, t)
        r = kesit_yaricapi(c, eksen, guvenlik=kalinlik / 2 + 0.002)
        aci = 2 * math.pi * tur * t + faz
        yon = u * math.cos(aci) + w * math.sin(aci)
        noktalar.append(c + yon * r)
        normaller.append(yon)
    return serit(noktalar, normaller, genislik, kalinlik)

def kabuk(konum, olcek, M_donus, kalinlik=0.012, kesim=-0.05, seg=20, halka=12):
    """Kubbe sekilli plaka (omuzluk, dizlik): kurenin ust kismi + kalinlik."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=halka, radius=1.0)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < kesim], context="VERTS")
    bmesh.ops.transform(bm, matrix=Matrix.Translation(Vector(konum)) @ M_donus @ Matrix.Diagonal((*olcek, 1)), verts=bm.verts)
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=kalinlik)
    return bm

def egik_plaka(merkez, olcek, bukum, M_donus, pah=0.35, gocuk=0.0):
    """One (-Y) bakan, govdeye sarilacak sekilde X'te bukulmus plaka.
    Donen 'yerlestir(u, v)' plakanin on yuzeyinde (u,v -1..1) bir nokta verir."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=4, use_grid_fill=True)
    # pah birim kup uzayinda (olceklemeden once) - kutu() ile ayni mantik
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.5],
                    offset=pah, segments=2, profile=0.5, affect="EDGES", clamp_overlap=True)
    sx, sy, sz = olcek

    def yerel(x, y, z):
        y2 = y + bukum * (x * sx) ** 2 / max(sy, 1e-4)
        p = Vector((x * sx, y2 * sy, z * sz))
        if gocuk:
            p.y += noise.noise(Vector((x * 3, 7.0, z * 3))) * gocuk
        return p

    for v in bm.verts:
        v.co = yerel(v.co.x, v.co.y, v.co.z)
    M = Matrix.Translation(Vector(merkez)) @ M_donus
    bmesh.ops.transform(bm, matrix=M, verts=bm.verts)

    def yerlestir(u, v, disari=0.004):
        p = M @ yerel(u, -1.0, v)
        n = (M.to_3x3() @ Vector((0, -1, 0))).normalized()
        return p + n * disari, n
    return bm, yerlestir

def zincir(baslangic, yon, adet, boy=0.05, kalinlik=0.009, sarkma=0.0):
    """Birbirine 90 derece donuk gecmeli halkalar."""
    p = Vector(baslangic)
    yon = Vector(yon).normalized()
    parcalar = []
    for i in range(adet):
        y = (yon + Vector((0, 0, -sarkma * i))).normalized()
        M = hizala(y) @ Matrix.Rotation(math.radians(90 * (i % 2)), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X")
        parcalar.append(simit(p + y * boy * 0.5, boy * 0.42, kalinlik, M, seg=12, kesit=5, olcek=(0.62, 1.0, 1.0)))
        p = p + y * boy * 0.78
    return parcalar, p

def dikis(a, b, adet, kemikler):
    """Yara cizgisi boyunca capraz dikisler."""
    a, b = Vector(a), Vector(b)
    for i in range(adet):
        p, n = yapistir(a.lerp(b, (i + 0.5) / adet), 0.002)
        capraz = (b - a).normalized().cross(n).normalized()
        ekle(koni(p - capraz * 0.026, p + capraz * 0.026, 0.0045, 0.0045, seg=6, kesit=0), "iplik", kemikler)

# ================================================================ KAFA AKSESUARLARI

# gozler: yontulmus goz cukurlarina gomulu, kisik
for s in (1, -1):
    gp, gn = isin((0.07 * s, -1.0, 2.285), (0, 1, 0), -0.010)
    ekle(kure(gp, (0.025, 0.016, 0.017), seg=12, halka=8), "goz", ["Head"])
    # alt goz kapagi / torbasi
    ekle(yuzey_kure((0.07 * s, -0.56, 2.262), (0.03, 0.012, 0.006)), "deri", ["Head"])

# demir maske (alt yuz): yuze gore bukulmus, delikli, perctinli
mp, _ = isin((0, -1.0, 2.15), (0, 1, 0))
maske, maske_nokta = egik_plaka(mp + Vector((0, -0.028, 0)), (0.150, 0.026, 0.078), 2.6,
                                Matrix.Rotation(math.radians(-6), 4, "X"), pah=0.3)
ekle(maske, "metal", ["Jaw", "Head"])
for u in (-0.80, -0.40, 0.0, 0.40, 0.80):
    p, n = maske_nokta(u, 0.72)
    ekle(kure(p, (0.011, 0.011, 0.011), seg=8, halka=5), "pas", ["Jaw", "Head"])
    p, n = maske_nokta(u, -0.72)
    ekle(kure(p, (0.011, 0.011, 0.011), seg=8, halka=5), "pas", ["Jaw"])
for u in (-0.45, -0.15, 0.15, 0.45):
    for v in (0.15, -0.25):
        p, n = maske_nokta(u, v, -0.002)
        ekle(koni(p - n * 0.006, p + n * 0.003, 0.011, 0.011, seg=8, kesit=0), "iplik", ["Jaw"])
for s in (1, -1):
    p, n = maske_nokta(0.96 * s, 0.0, 0.0)
    ekle(altigen_civata(p, n), "pas", ["Jaw", "Head"])
    # maskeyi kafaya baglayan kayis: yanaktan kulagin ustunden ense arkasina
    yol = [(0.150 * s, -0.48, 2.17), (0.190 * s, -0.40, 2.19), (0.200 * s, -0.30, 2.21),
           (0.170 * s, -0.20, 2.23), (0.090 * s, -0.16, 2.24), (0.0, -0.15, 2.24)]
    ekle(yuzey_seridi(yol, 0.032, 0.008), "kemer", ["Head"], govde=["Head", "Jaw", "Neck"])
    # maskenin altindan cikan kirik disler ve yanlardan iki buyuk azi
    for i, x in enumerate((0.03, 0.075, 0.11)):
        p, n = maske_nokta(x / 0.15 * s, -0.95, 0.0)
        ekle(civi(p + Vector((0, 0.004, 0.004)), (0.15 * s, -0.25, -1.0), 0.028 - 0.006 * i, 0.010), "dis", ["Jaw"])
    p, n = maske_nokta(0.88 * s, -0.4, 0.0)
    ekle(civi(p, (0.30 * s, -0.45, 1.0), 0.10, 0.020), "dis", ["Jaw"])

# kulak kalintilari (yirtik)
for s in (1, -1):
    kp, kn = isin((1.0 * s, -0.36, 2.28), (-s, 0, 0), 0.006)
    ekle(kure(kp, (0.022, 0.045, 0.06), seg=10, halka=8, donus=(10, 0, 10 * s)), "deri", ["Head"], 0.004)

# kafatasina perctinli plaka + dikisli yara
kp, kn = isin((0.08, -0.32, 3.0), (0, 0, -1), 0.0)
kafa_plaka, kafa_nokta = egik_plaka(kp + kn * 0.006, (0.085, 0.010, 0.10), 3.0,
                                    hizala(kn) @ Matrix.Rotation(math.radians(-90), 4, "X"), pah=0.3, gocuk=0.004)
ekle(kafa_plaka, "pas", ["Head"])
for u, v in ((-0.8, -0.8), (0.8, -0.8), (-0.8, 0.8), (0.8, 0.8), (0.0, 0.85)):
    p, n = kafa_nokta(u, v)
    ekle(kure(p, (0.011, 0.011, 0.008), seg=8, halka=5), "metal", ["Head"])
dikis(KAFA_YARA[0], KAFA_YARA[1], 7, ["Head"])

# ================================================================ GOVDE AKSESUARLARI

# gogse civilenmis, gocuk pasli plaka
gp, gn = isin((0.05, -1.0, 1.70), (0, 1, 0))
gplaka, gnokta = egik_plaka(gp + Vector((0, -0.02, 0)), (0.25, 0.016, 0.17), 1.3,
                            Matrix.Rotation(math.radians(-6), 4, "Z") @ Matrix.Rotation(math.radians(-12), 4, "X"),
                            pah=0.25, gocuk=0.006)
ekle(gplaka, "pas", ["Chest", "Spine"])
for u, v in ((-0.85, 0.8), (0.85, 0.8), (-0.85, -0.8), (0.85, -0.8)):
    p, n = gnokta(u, v)
    ekle(altigen_civata(p, n, 0.014), "metal", ["Chest"])
for i in range(6):                       # pencelerle kazinmis izler
    p, n = gnokta(-0.35 + 0.12 * i, 0.1 + 0.05 * (i % 2), 0.0)
    ekle(koni(p + Vector((0.02, 0, 0.05)), p + Vector((-0.02, 0, -0.05)), 0.004, 0.004, seg=5, kesit=0), "iplik", ["Chest"])

# capraz kayis: sol omuzdan gogus uzerinden sag kalcaya, sirttan geri
kayis = [(0.40, -0.30, 2.03), (0.27, -0.50, 1.86), (0.08, -0.56, 1.66), (-0.13, -0.55, 1.48),
         (-0.31, -0.46, 1.32), (-0.43, -0.28, 1.22), (-0.46, 0.00, 1.24), (-0.34, 0.30, 1.40),
         (-0.06, 0.42, 1.62), (0.20, 0.38, 1.85), (0.38, 0.14, 2.01)]
ekle(yuzey_seridi(kayis, 0.075, 0.012, kapali=True), "kemer", ["Chest", "Spine", "Hips"],
     govde=GOVDE_KEMER + ["Shoulder.L", "Shoulder.R"])
tp, tn = yapistir((-0.22, -0.52, 1.40), 0.018)          # kayis tokasi
ekle(kutu(tp, (0.045, 0.012, 0.035), pah=0.5, donus=(0, 0, 0)), "metal", ["Spine", "Chest"], govde=GOVDE_KEMER)

# kemer: bel cevresi + toka + keseler + kafatasi
bel = [(0.44 * math.cos(a), -0.08 + 0.40 * math.sin(a), 1.17) for a in
       [2 * math.pi * i / 16 for i in range(16)]]
ekle(yuzey_seridi(bel, 0.11, 0.016, kapali=True), "kemer", ["Hips", "Spine"], govde=GOVDE_KEMER)
bp, bn = isin((0, -1.0, 1.17), (0, 1, 0), 0.024)
for dx, dz, sx, sz in ((0, 0.042, 0.07, 0.008), (0, -0.042, 0.07, 0.008), (0.062, 0, 0.008, 0.05), (-0.062, 0, 0.008, 0.05)):
    ekle(kutu(bp + Vector((dx, 0, dz)), (sx, 0.010, sz), pah=0.4), "metal", ["Hips"], govde=GOVDE_KEMER)
ekle(kutu(bp + Vector((0.0, -0.004, 0.0)), (0.006, 0.010, 0.04), pah=0.4), "metal", ["Hips"], govde=GOVDE_KEMER)
for s in (1, -1):
    kp, kn = isin((0.6 * s, -0.25, 1.10), (-s, 0.3, 0), 0.04)
    ekle(kutu(kp, (0.035, 0.065, 0.065), pah=0.35, donus=(0, 0, -20 * s)), "kemer", ["Hips"], 0.004, govde=GOVDE_KEMER)
    ekle(kutu(kp + Vector((0.004 * s, 0, 0.055)), (0.040, 0.070, 0.014), pah=0.4, donus=(0, 0, -20 * s)), "kemer", ["Hips"],
         govde=GOVDE_KEMER)
    ekle(kure(kp + Vector((0.036 * s, -0.01, 0.035)), (0.009, 0.009, 0.009), seg=8, halka=5), "metal", ["Hips"],
         govde=GOVDE_KEMER)
# sag kalcadan sarkan kafatasi ganimeti
ip, _ = isin((-0.6, -0.12, 1.12), (1, 0, 0), 0.02)
kafatasi = ip + Vector((-0.02, -0.03, -0.15))
ekle(koni(ip, kafatasi + Vector((0, 0, 0.05)), 0.006, 0.006, seg=6, kesit=2), "kemer", ["Hips", "Kafatasi"])
ekle(kure(kafatasi, (0.055, 0.065, 0.060), seg=14, halka=10), "dis", ["Kafatasi.2"], 0.003)
for dx in (-0.022, 0.022):
    ekle(kure(kafatasi + Vector((dx, -0.055, 0.008)), (0.016, 0.012, 0.016), seg=8, halka=6), "iplik", ["Kafatasi.2"])
ekle(kure(kafatasi + Vector((0, -0.062, -0.018)), (0.008, 0.006, 0.010), seg=6, halka=4), "iplik", ["Kafatasi.2"])
ekle(kutu(kafatasi + Vector((0, -0.035, -0.055)), (0.035, 0.028, 0.012), pah=0.5), "dis", ["Kafatasi.2"])
# ikincil hareket kemikleri (asagida ekleniyor): ad -> (bas, kuyruk, ebeveyn)
# Kafatasi iki kemik: ip + kafatasinin kendisi (son kemigin yonu FBX'e
# yazilmadigi icin Unity tarafi yonu ebeveyninden cikariyor).
kafatasi_ust = kafatasi + Vector((0, 0, 0.06))
EK_KEMIKLER = {"Kafatasi": (ip.copy(), kafatasi_ust, "Hips"),
               "Kafatasi.2": (kafatasi_ust.copy(), kafatasi + Vector((0, 0, -0.06)), "Kafatasi")}

# yirtik pestamal (on ve arka)
def pestamal(ust, genislik, boy, ileri, tohum):
    rnd = random.Random(tohum)
    nx, nz = 12, 12
    bm = bmesh.new()
    izgara = []
    for j in range(nz + 1):
        sira = []
        for i in range(nx + 1):
            u = i / nx - 0.5
            x = u * genislik
            z = -j / nz * boy
            if j == nz:
                z += rnd.uniform(0.0, 0.09)            # yirtik alt kenar
            kivrim = 0.014 * math.sin(u * 22 + j * 0.25) * (j / nz)
            y = ileri * (abs(z) * 0.18 + kivrim + 0.25 * u * u * genislik)
            sira.append(bm.verts.new(Vector(ust) + Vector((x, y, z))))
        izgara.append(sira)
    for j in range(nz):
        for i in range(nx):
            dortlu = [izgara[j][i], izgara[j][i + 1], izgara[j + 1][i + 1], izgara[j + 1][i]]
            # Tek katli kumasin normali govdeden DISARI baksin (bu sira +Y verir):
            # yoksa Unity'de on parca isigi arkadan alip simsiyah gorunuyor.
            bm.faces.new(dortlu[::-1] if ileri < 0 else dortlu)
    # birkac yirtik delik
    sil = []
    for _ in range(3):
        i, j = rnd.randint(2, nx - 3), rnd.randint(4, nz - 2)
        sil.append(bm.faces[:][j * nx + i])
    bmesh.ops.delete(bm, geom=sil, context="FACES_ONLY")
    # Tek kat: delikli yuzeyde solidify bir koseyi yere kadar uzatiyordu.
    # Unity'de kumas malzemesi iki tarafli cizdiriliyor.
    return bm

for ad, baslangic, yon, genislik, boy, ileri, tohum in (("Pestamal.On", (0, -1.0, 1.12), (0, 1, 0), 0.40, 0.44, -1, 3),
                                                        ("Pestamal.Arka", (0, 1.0, 1.12), (0, -1, 0), 0.48, 0.40, 1, 5)):
    ust, _ = isin(baslangic, yon, 0.02)
    orta = ust + Vector((0, 0.045 * ileri, -boy * 0.48))
    son = ust + Vector((0, 0.085 * ileri, -boy * 0.95))
    EK_KEMIKLER[ad + ".1"] = (ust.copy(), orta, "Hips")
    EK_KEMIKLER[ad + ".2"] = (orta.copy(), son, ad + ".1")
    ekle(pestamal(ust, genislik, boy, ileri, tohum), "kumas", ["Hips", ad + ".1", ad + ".2"])

# sirta saplanmis nervurlu demir cubuklar + cevresinde yaralar
for (x, z, ax, ay, az, uz) in ((0.18, 1.85, 0.30, 0.50, 0.55, 0.55), (-0.13, 1.72, -0.40, 0.45, 0.30, 0.50),
                               (0.02, 2.02, 0.05, 0.40, 0.90, 0.48), (-0.26, 1.95, -0.60, 0.40, 0.60, 0.42)):
    giris, n = isin((x, 1.0, z), (0, -1, 0), -0.03)
    yon = Vector((ax, ay, az)).normalized()
    kirilma = giris + yon * uz * 0.6
    yon2 = (yon + Vector((0.15 * (1 if x > 0 else -1), 0.1, -0.25))).normalized()
    ekle(koni(giris, kirilma, 0.020, 0.019, seg=8, kesit=2), "pas", ["Chest"])
    ekle(koni(kirilma, kirilma + yon2 * uz * 0.4, 0.019, 0.016, seg=8, kesit=1), "pas", ["Chest"])
    for k in range(1, 7):
        nervur_p = giris.lerp(kirilma, k / 7)
        ekle(simit(nervur_p, 0.020, 0.004, hizala(yon), seg=10, kesit=4), "pas", ["Chest"])
    yp, yn = yapistir(giris + n * 0.03, -0.002)
    ekle(simit(yp, 0.032, 0.012, hizala(yn), seg=14, kesit=6, olcek=(1, 1, 0.5)), "yara", ["Chest"])

# govdedeki yara izleri
dikis(GOVDE_YARA[0], GOVDE_YARA[1], 8, ["Chest", "Spine"])
for p, olc, kem in (((0.52, -0.30, 1.98), (0.030, 0.020, 0.005), ["Shoulder.L", "UpperArm.L"]),
                    ((-0.30, -0.25, 0.80), (0.022, 0.034, 0.005), ["Thigh.R"]),
                    ((0.35, 0.25, 1.45), (0.034, 0.020, 0.005), ["Spine", "Chest"])):
    ekle(yuzey_kure(p, olc, 0.003, seg=14, halka=9), "yara", kem, 0.004)

# ================================================================ KOLLAR

for t, s in (("L", 1), ("R", -1)):
    om = DUGUM[f"om{t}"][0]
    ust_kol = [f"Shoulder.{t}", f"UpperArm.{t}"]

    # uc katmanli sivri omuzluk + altinda deri kayis
    katmanlar = (((0.03, 0.0, 0.13), (0.25, 0.25, 0.13), 32), ((0.12, 0.0, 0.03), (0.21, 0.22, 0.11), 55),
                 ((0.17, 0.0, -0.07), (0.17, 0.19, 0.09), 75))
    for i, (ofs, olc, aci) in enumerate(katmanlar):
        merkez = om + Vector((ofs[0] * s, ofs[1], ofs[2]))
        M = Matrix.Rotation(math.radians(aci * s), 4, "Y")
        ekle(kabuk(merkez, olc, M, kalinlik=0.014), "pas" if i == 0 else "metal", ust_kol)
        for j in range(5):                      # kenar perctinleri
            a = math.radians(-60 + 30 * j)
            yerel = Vector((math.cos(a) * 0.82, math.sin(a) * 0.82, 0.35))
            p = merkez + M.to_3x3() @ Vector((yerel.x * olc[0], yerel.y * olc[1], yerel.z * olc[2] + 0.012))
            ekle(kure(p, (0.009, 0.009, 0.009), seg=8, halka=5), "metal", ust_kol)
    ust_merkez = om + Vector((0.03 * s, 0.0, 0.13))
    for i, (dx, dy, uz) in enumerate(((0.0, 0.0, 0.22), (-0.09, 0.10, 0.17), (0.07, -0.11, 0.15), (0.13, 0.04, 0.12))):
        ekle(civi(ust_merkez + Vector((dx * s, dy, 0.10)), (0.45 * s, dy * 0.8, 1), uz, 0.040), "metal", ust_kol)
    ekle(yuzey_seridi([om + Vector((0.05 * s, -0.20, -0.10)), om + Vector((-0.05 * s, -0.22, -0.20)),
                       om + Vector((-0.12 * s, -0.05, -0.26)), om + Vector((-0.05 * s, 0.14, -0.18)),
                       om + Vector((0.05 * s, 0.18, -0.08))], 0.04, 0.008), "kemer", ust_kol + ["Chest"],
         govde=ust_kol + ["Chest"])

    dirsek, bilek = DUGUM[f"dirsek{t}"][0], DUGUM[f"bilek{t}"][0]
    eksen = (bilek - dirsek).normalized()
    if t == "R":
        # sag: uc bantli sivri demir eldiven + yumruk zirhi
        for k, tt in enumerate((0.30, 0.55, 0.80)):
            c = dirsek.lerp(bilek, tt)
            r = kesit_yaricapi(c, eksen, 0.010)
            ekle(koni(c - eksen * 0.045, c + eksen * 0.045, r, r * 0.97, seg=16, kesit=1), "metal", [f"Forearm.{t}"])
            ekle(simit(c - eksen * 0.045, r, 0.008, hizala(eksen), seg=16, kesit=5), "pas", [f"Forearm.{t}"])
            for j in range(4):
                a = 2 * math.pi * j / 4 + k * 0.6
                u = eksen.orthogonal().normalized()
                yon = (u * math.cos(a) + eksen.cross(u) * math.sin(a))
                ekle(civi(c + yon * r, yon, 0.08 - 0.015 * k, 0.025), "metal", [f"Forearm.{t}"])
        avuc = DUGUM[f"avuc{t}"][0]
        ap, an = isin(avuc + Vector((0, -0.6, -0.02)), (0, 1, 0), 0.01)
        ekle(kutu(ap, (0.05, 0.02, 0.06), pah=0.4, donus=(10, 0, 0)), "metal", [f"Hand.{t}"])
        for dz in (-0.03, 0.0, 0.03):
            ekle(civi(ap + Vector((0, -0.015, dz)), (0, -1, 0.1), 0.035, 0.010), "metal", [f"Hand.{t}"])
    else:
        # sol: bandaj + bilekte pranga + sarkan kirik zincir
        ekle(sargi(dirsek.lerp(bilek, 0.12), dirsek.lerp(bilek, 0.80), 5.5, 0.05, 0.006), "kumas", [f"Forearm.{t}"])
        c = dirsek.lerp(bilek, 0.92)
        r = kesit_yaricapi(c, eksen, 0.012)
        ekle(koni(c - eksen * 0.03, c + eksen * 0.03, r + 0.004, r + 0.004, seg=16, kesit=1), "metal", [f"Forearm.{t}", f"Hand.{t}"])
        ekle(altigen_civata(c + Vector((r + 0.006, 0, 0)), (1, 0, 0), 0.012), "pas", [f"Forearm.{t}"])
        z_bas = c + Vector((r * 0.7, -0.03, -0.03))
        halkalar, z_son = zincir(z_bas, (0.25, -0.1, -1.0), 7, 0.055, 0.009, sarkma=0.04)
        z_noktalar = [z_bas.lerp(z_son, k / 3) for k in range(4)]
        for k in range(3):
            EK_KEMIKLER[f"Zincir.{k + 1}"] = (z_noktalar[k], z_noktalar[k + 1], f"Forearm.{t}" if k == 0 else f"Zincir.{k}")
        for h in halkalar:
            ekle(h, "zincir", ["Zincir.1", "Zincir.2", "Zincir.3"])
        # ust kolda da kopmus bir zincir parcasi
        pazu = DUGUM[f"pazu{t}"][0]
        halkalar, _ = zincir(pazu + Vector((0.16, -0.06, 0.05)), (0.3, -0.2, -1.0), 3, 0.05, 0.008)
        for h in halkalar:
            ekle(h, "zincir", [f"UpperArm.{t}"])

    # pence tirnaklari
    for uc, orta, kemik in PARMAK_UCLARI:
        if not uc.startswith(("p" + t, "bp" + t)):
            continue
        a, b = DUGUM[orta][0], DUGUM[uc][0]
        yon = (b - a).normalized()
        ekle(civi(b + yon * 0.005, yon + Vector((0, -0.2, 0)), 0.055, 0.016), "dis", [kemik])

# ================================================================ BACAKLAR

for t, s in (("L", 1), ("R", -1)):
    diz = DUGUM[f"diz{t}"][0]
    dp, dn = isin((diz.x, -1.0, diz.z + 0.01), (0, 1, 0), 0.0)
    ekle(kabuk(dp + Vector((0, 0.03, 0)), (0.11, 0.115, 0.075), Matrix.Rotation(math.radians(90), 4, "X"),
               kalinlik=0.012), "metal", [f"Shin.{t}", f"Thigh.{t}"])
    ekle(civi(dp + Vector((0, -0.05, 0.0)), (0, -1, 0.15), 0.08, 0.026), "pas", [f"Shin.{t}"])
    for dz in (0.07, -0.07):                      # dizlik kayislari
        c = diz + Vector((0, 0.01, dz))
        r = kesit_yaricapi(c, (0, 0, 1), 0.006)
        noktalar = [c + Vector((math.cos(a) * r, math.sin(a) * r * 0.95, 0)) for a in
                    [2 * math.pi * i / 20 for i in range(20)]]
        ekle(serit(noktalar, [(p - c).normalized() for p in noktalar], 0.028, 0.007, kapali=True), "kemer",
             [f"Shin.{t}", f"Thigh.{t}"], govde=[f"Shin.{t}", f"Thigh.{t}"])
    # baldirlarda bandaj
    ab = DUGUM[f"ab{t}"][0]
    ekle(sargi(ab + Vector((0, 0, 0.04)), ab.lerp(DUGUM[f"baldir{t}"][0], 0.9), 4.0, 0.045, 0.006, faz=s),
         "kumas", [f"Shin.{t}", f"Foot.{t}"])
    for uc, orta, kemik in AYAK_UCLARI:
        if not uc.startswith("ap" + t):
            continue
        b = DUGUM[uc][0]
        ekle(civi(b + Vector((0, -0.025, 0.005)), (0, -1, -0.15), 0.04, 0.016), "dis", [kemik])

# ================================================================ IKINCIL HAREKET KEMIKLERI
# Pestamal, zincir ve kafatasi Unity'de SarkacKemikler ile yay fizigiyle
# sallaniyor. Govdenin otomatik agirligindan SONRA ekleniyor ki govdeden pay
# almasinlar; sadece kendi aksesuarlarini tasiyorlar.

bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
for ad, (bas, kuyruk, ebeveyn) in EK_KEMIKLER.items():
    eb = arm_veri.edit_bones.new(ad)
    eb.head = bas
    eb.tail = kuyruk
    yon = (Vector(kuyruk) - Vector(bas)).normalized()
    eb.align_roll(Vector((0, 0, -1)) if abs(yon.y) > 0.7 else Vector((0, -1, 0)))
    eb.parent = arm_veri.edit_bones[ebeveyn]
    bagli = ebeveyn in EK_KEMIKLER and (Vector(EK_KEMIKLER[ebeveyn][1]) - Vector(bas)).length < 1e-4
    eb.use_connect = bagli
    KEMIKLER[ad] = (tuple(bas), tuple(kuyruk), ebeveyn, bagli)
bpy.ops.object.mode_set(mode="OBJECT")
print("enes_baba: ikincil kemikler:", ", ".join(EK_KEMIKLER))

# ================================================================ AKSESUARLARI BIRLESTIR

def zarf_agirligi(p, kemikler):
    ham = []
    for k in kemikler:
        a, b = kemik_parcasi(k)
        ham.append((k, 1.0 / (nokta_dogru_uzakligi(p, a, b) + 0.02) ** 6))
    ham.sort(key=lambda x: -x[1])
    ham = ham[:2]
    toplam = sum(w for _, w in ham)
    return [(k, w / toplam) for k, w in ham if w / toplam > 0.02]

_GOVDE_AGACI = {}

def govde_agirligi(p, izinli):
    """Govdenin p'ye en yakin koselerinin agirliklari (yalniz izinli kemiklerin
    payi, yeniden normallestirilmis). Uygun kose yoksa None."""
    anahtar = frozenset(izinli)
    if anahtar not in _GOVDE_AGACI:
        ad_of = {vg.index: vg.name for vg in govde.vertex_groups}
        noktalar = []
        for v in govde_mesh.vertices:
            tum = sum(g.weight for g in v.groups)
            w = {ad_of[g.group]: g.weight for g in v.groups if ad_of[g.group] in anahtar and g.weight > 0}
            pay = sum(w.values())
            if tum > 0 and pay / tum >= 0.6:      # kol/kafa koselerini ele: bu kemerin parcasi degil
                noktalar.append((v.co.copy(), {k: x / pay for k, x in w.items()}))
        agac = kdtree.KDTree(max(len(noktalar), 1))
        for i, (co, _) in enumerate(noktalar):
            agac.insert(co, i)
        agac.balance()
        _GOVDE_AGACI[anahtar] = (agac, noktalar)
    agac, noktalar = _GOVDE_AGACI[anahtar]
    if not noktalar:
        return None
    toplam = {}
    for _, i, d in agac.find_n(p, 4):
        a = 1.0 / (d + 0.01) ** 2
        for k, x in noktalar[i][1].items():
            toplam[k] = toplam.get(k, 0.0) + a * x
    s = sum(toplam.values())
    sonuc = sorted(((k, w / s) for k, w in toplam.items() if w / s > 0.02), key=lambda x: -x[1])[:4]
    t = sum(w for _, w in sonuc)
    return [(k, w / t) for k, w in sonuc]

aks_mesh = bpy.data.meshes.new("aksesuar")
bm_tum = bmesh.new()
grup_index = {ad: i for i, ad in enumerate(KEMIKLER.keys())}
deform = bm_tum.verts.layers.deform.verify()
for bm, mal, kemikler, govde_kemikleri in PARCALAR:
    bm.normal_update()
    tmp = bpy.data.meshes.new("tmp")
    bm.to_mesh(tmp)
    bm.free()
    harita = {}
    for v in tmp.vertices:
        nv = bm_tum.verts.new(v.co)
        harita[v.index] = nv
        agirliklar = govde_agirligi(Vector(v.co), govde_kemikleri) if govde_kemikleri else None
        for k, w in (agirliklar or zarf_agirligi(Vector(v.co), kemikler)):
            nv[deform][grup_index[k]] = w
    for poly in tmp.polygons:
        try:
            f = bm_tum.faces.new([harita[i] for i in poly.vertices])
        except ValueError:
            continue
        f.material_index = MAL_SIRA.index(mal)
        f.smooth = True
    bpy.data.meshes.remove(tmp)
bm_tum.to_mesh(aks_mesh)
bm_tum.free()
aks = bpy.data.objects.new("aksesuar", aks_mesh)
sahne.collection.objects.link(aks)
for ad in MAL_SIRA:
    aks_mesh.materials.append(MAL[ad])
for ad in KEMIKLER.keys():
    aks.vertex_groups.new(name=ad)
# govdenin malzeme listesini aksesuarla ayni sirada yap (birlestirmede indeksler korunsun)
govde_mesh.materials.clear()
for ad in MAL_SIRA:
    govde_mesh.materials.append(MAL[ad])

bpy.ops.object.select_all(action="DESELECT")
aks.select_set(True)
govde.select_set(True)
bpy.context.view_layer.objects.active = govde
bpy.ops.object.join()
govde = bpy.context.view_layer.objects.active
govde.name = "enes_baba_govde"
mesh = govde.data

# UV - tum karakter tek dokuya
bpy.ops.object.select_all(action="DESELECT")
govde.select_set(True)
bpy.context.view_layer.objects.active = govde
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.003)
bpy.ops.object.mode_set(mode="OBJECT")
print("enes_baba: %d vertex, %d yuz" % (len(mesh.vertices), len(mesh.polygons)))

# ================================================================ DOKU PISIRME (Cycles)

def cihaz_sec():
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
                print("enes_baba: pisirme cihazi", tur)
                return
    except Exception as e:
        print("enes_baba: GPU secilemedi:", e)
    print("enes_baba: pisirme cihazi CPU")

def pisir(ad, tur, renk_uzayi, ornek, **ayar):
    img = bpy.data.images.new(ad, DOKU_BOYUTU, DOKU_BOYUTU, alpha=False, float_buffer=(tur == "NORMAL"))
    img.colorspace_settings.name = renk_uzayi
    for m in mesh.materials:
        nt = m.node_tree
        dugum = nt.nodes.get("pisirme") or nt.nodes.new("ShaderNodeTexImage")
        dugum.name = "pisirme"
        dugum.image = img
        nt.nodes.active = dugum
    sahne.cycles.samples = ornek
    bpy.ops.object.select_all(action="DESELECT")
    govde.select_set(True)
    bpy.context.view_layer.objects.active = govde
    bpy.ops.object.bake(type=tur, margin=8, use_clear=True, **ayar)
    os.makedirs(DOKU_KLASORU, exist_ok=True)
    yol = os.path.join(DOKU_KLASORU, ad + ".png")
    img.filepath_raw = yol
    img.file_format = "PNG"
    img.save()
    print("enes_baba: pisirildi", yol)
    return img

dunya = bpy.data.worlds.new("dunya")
sahne.world = dunya
dunya.light_settings.distance = 0.25    # AO mesafesi
cihaz_sec()

# renk pisirirken metal malzemelerin rengi kaybolmasin (metal=1 -> difuz siyah)
# Metallic bir dugume BAGLIYSA default_value'yu degistirmek ise yaramaz -
# baglanti gecici olarak koparilip sonra geri takiliyor.
eski_metal = {}
for m in mesh.materials:
    p = m.node_tree.nodes.get("Principled BSDF")
    giris = p.inputs["Metallic"]
    bag = giris.links[0].from_socket if giris.is_linked else None
    eski_metal[m.name] = (giris.default_value, bag)
    if bag is not None:
        m.node_tree.links.remove(giris.links[0])
    giris.default_value = 0.0
renk_img = pisir("enes_baba_Renk", "DIFFUSE", "sRGB", 1, pass_filter={"COLOR"})
for m in mesh.materials:
    giris = m.node_tree.nodes["Principled BSDF"].inputs["Metallic"]
    deger, bag = eski_metal[m.name]
    giris.default_value = deger
    if bag is not None:
        m.node_tree.links.new(bag, giris)
normal_img = pisir("enes_baba_Normal", "NORMAL", "Non-Color", 1, normal_space="TANGENT")
ao_img = pisir("enes_baba_AO", "AO", "Non-Color", 48)

# Metalik + puruzsuzluk: Unity URP "metallic map" bicimi (R = metal, A = puruzsuzluk).
# PaslÄ± yerler mat ve metal degil, cizikler parlak, yara islak - tek bir sayi yerine.
puruz_img = pisir("tmp_puruz", "ROUGHNESS", "Non-Color", 1)
yuzey_baglari = {}
for m in mesh.materials:
    nt = m.node_tree
    cikis = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    yuzey_baglari[m.name] = cikis.inputs["Surface"].links[0].from_socket
    isik = nt.nodes.new("ShaderNodeEmission")
    isik.name = "metal_pisirme"
    kaynak = METAL_KAYNAGI.get(m.name, nt.nodes["Principled BSDF"].inputs["Metallic"].default_value)
    if isinstance(kaynak, float):
        isik.inputs["Color"].default_value = (kaynak, kaynak, kaynak, 1)
    else:
        nt.links.new(kaynak, isik.inputs["Color"])
    nt.links.new(isik.outputs["Emission"], cikis.inputs["Surface"])
metal_img = pisir("tmp_metal", "EMIT", "Non-Color", 1)
for m in mesh.materials:
    nt = m.node_tree
    cikis = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    nt.links.new(yuzey_baglari[m.name], cikis.inputs["Surface"])
    nt.nodes.remove(nt.nodes["metal_pisirme"])

import numpy as np
mp = np.array(metal_img.pixels[:], dtype=np.float32).reshape(-1, 4)
rp = np.array(puruz_img.pixels[:], dtype=np.float32).reshape(-1, 4)
birlesik = np.empty_like(mp)
birlesik[:, 0] = birlesik[:, 1] = birlesik[:, 2] = np.clip(mp[:, 0], 0, 1)
birlesik[:, 3] = np.clip(1.0 - rp[:, 0], 0, 1)
mg_img = bpy.data.images.new("enes_baba_MetalPuruz", DOKU_BOYUTU, DOKU_BOYUTU, alpha=True)
mg_img.colorspace_settings.name = "Non-Color"
mg_img.pixels.foreach_set(birlesik.ravel())
mg_img.filepath_raw = os.path.join(DOKU_KLASORU, "enes_baba_MetalPuruz.png")
mg_img.file_format = "PNG"
mg_img.save()
for gecici in ("tmp_puruz", "tmp_metal"):
    yol = os.path.join(DOKU_KLASORU, gecici + ".png")
    if os.path.exists(yol):
        os.remove(yol)
print("enes_baba: metal/puruzsuzluk haritasi birlestirildi")

# ================================================================ ANIMASYONLAR

exec(open(os.path.join(BURASI, "enes_baba_animasyon.py"), encoding="utf-8").read(), globals())

arm.animation_data.action = None
for pb in arm.pose.bones:
    pb.rotation_euler = (0, 0, 0)
    pb.location = (0, 0, 0)

# ================================================================ DISA AKTAR

os.makedirs(os.path.dirname(FBX_YOLU), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
govde.select_set(True)
bpy.context.view_layer.objects.active = arm

# FBX exporter Z-yukari -> Y-yukari donusumunu objelere -90 derece X donusu
# olarak yaziyor; Unity'de iskelet/govde objeleri -90, kok kemigi +90 donuk
# gorunuyordu. Techizati -90 dondurup bunu VERIYE uyguluyor, sonra objeyi
# +90 geri ceviriyoruz: Blender'da gorunus ayni, FBX'te net donus 0.
# (Animasyonlar kemik-yerel uzayda oldugu icin etkilenmez.)
arm.rotation_euler = (math.radians(-90), 0, 0)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
arm.rotation_euler = (math.radians(90), 0, 0)
bpy.context.view_layer.update()

bpy.ops.export_scene.fbx(
    filepath=FBX_YOLU, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
    axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    mesh_smooth_type="FACE", use_armature_deform_only=False, add_leaf_bones=False,
    primary_bone_axis="Y", secondary_bone_axis="X", use_tspace=True,
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, path_mode="AUTO", embed_textures=False)
print("enes_baba: FBX ->", FBX_YOLU)

# ================================================================ ONIZLEME (istege bagli)
# Unity'deki gibi: pisirilmis Renk + Normal + AO dokulariyla Eevee render.

if ONIZLEME:
    os.makedirs(ONIZLEME, exist_ok=True)
    asil = list(mesh.materials)
    for i, m in enumerate(asil):
        om, ag = yeni_malzeme("on_" + m.name)
        t_renk = ag.d("ShaderNodeTexImage", image=renk_img)
        t_ao = ag.d("ShaderNodeTexImage", image=ao_img)
        t_n = ag.d("ShaderNodeTexImage", image=normal_img)
        nm = ag.d("ShaderNodeNormalMap")
        ag.b(t_n.outputs["Color"], nm.inputs["Color"])
        ag.b(nm.outputs["Normal"], ag.p.inputs["Normal"])
        ag.b(ag.karistir(1.0, t_renk.outputs["Color"], t_ao.outputs["Color"], "MULTIPLY"), ag.p.inputs["Base Color"])
        # Unity'deki gibi: metal = R kanali, puruzluluk = 1 - alfa
        t_mg = ag.d("ShaderNodeTexImage", image=mg_img)
        ayir = ag.d("ShaderNodeSeparateColor")
        ag.b(t_mg.outputs["Color"], ayir.inputs["Color"])
        ag.b(ayir.outputs[0], ag.p.inputs["Metallic"])
        ag.b(ag.matematik("SUBTRACT", 1.0, t_mg.outputs["Alpha"]), ag.p.inputs["Roughness"])
        if m.name == "EB_Goz":
            ag.p.inputs["Emission Color"].default_value = (1.0, 0.4, 0.02, 1)
            ag.p.inputs["Emission Strength"].default_value = 8.0
        mesh.materials[i] = om

    zemin_bm = bmesh.new()
    bmesh.ops.create_grid(zemin_bm, x_segments=1, y_segments=1, size=6)
    zemin_m = bpy.data.meshes.new("zemin")
    zemin_bm.to_mesh(zemin_m)
    zemin = bpy.data.objects.new("zemin", zemin_m)
    zemin_m.materials.append(mal_duz("zemin", (0.22, 0.22, 0.22), 0.9))
    sahne.collection.objects.link(zemin)

    gunes = bpy.data.objects.new("gunes", bpy.data.lights.new("gunes", "SUN"))
    gunes.data.energy = 3.2
    gunes.rotation_euler = (math.radians(50), 0, math.radians(-35))
    sahne.collection.objects.link(gunes)
    dolgu = bpy.data.objects.new("dolgu", bpy.data.lights.new("dolgu", "SUN"))
    dolgu.data.energy = 1.2
    dolgu.rotation_euler = (math.radians(65), 0, math.radians(150))
    sahne.collection.objects.link(dolgu)
    dunya.use_nodes = True
    dunya.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.40, 0.48, 1)
    dunya.node_tree.nodes["Background"].inputs[1].default_value = 0.7

    kam = bpy.data.objects.new("kamera", bpy.data.cameras.new("kamera"))
    kam.data.lens = 50
    sahne.collection.objects.link(kam)
    sahne.camera = kam
    try:
        sahne.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        sahne.render.engine = "BLENDER_EEVEE"
    sahne.render.resolution_x = 720
    sahne.render.resolution_y = 900

    def kamera_bak(konum, hedef=(0, -0.1, 1.3)):
        kam.location = konum
        kam.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()

    def render(ad, aksiyon=None, kare=1):
        arm.animation_data.action = bpy.data.actions[aksiyon] if aksiyon else None
        if not aksiyon:
            for pb in arm.pose.bones:
                pb.rotation_euler = (0, 0, 0)
                pb.location = (0, 0, 0)
        sahne.frame_set(kare)
        sahne.render.filepath = os.path.join(ONIZLEME, ad + ".png")
        bpy.ops.render.render(write_still=True)

    ON = (2.6, -5.2, 1.9)
    YAN = (5.6, -1.5, 1.6)
    for ad, aks_ad, kare, kk, hedef in (
            ("01_on_capraz", None, 1, ON, (0, -0.1, 1.3)),
            ("02_yan", None, 1, (5.6, -0.4, 1.6), (0, -0.1, 1.3)),
            ("03_arka", None, 1, (-1.8, 5.2, 2.0), (0, -0.1, 1.3)),
            ("04_kafa", None, 1, (0.9, -1.9, 2.3), (0, -0.4, 2.2)),
            ("05_gogus", None, 1, (-0.6, -2.4, 1.6), (0, -0.2, 1.5)),
            ("06_sol_kol", None, 1, (2.4, -1.6, 1.2), (0.8, -0.2, 1.1)),
            ("07_yurume", "Walk", 10, YAN, (0, -0.1, 1.3)),
            ("08_saldiri", "Attack", 22, YAN, (0, -0.1, 1.2)),
            ("09_kukreme", "Roar", 24, ON, (0, -0.1, 1.4))):
        kamera_bak(kk, hedef)
        render(ad, aks_ad, kare)

    for i, m in enumerate(asil):
        mesh.materials[i] = m
    for o in (zemin, gunes, dolgu, kam):
        bpy.data.objects.remove(o)
    arm.animation_data.action = None

bpy.ops.wm.save_as_mainfile(filepath=BLEND_YOLU)
print("enes_baba: tamam")
