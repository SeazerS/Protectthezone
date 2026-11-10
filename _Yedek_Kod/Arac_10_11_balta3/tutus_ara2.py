# 2.png referansindaki tutus (yumruk gorunur): yeni balta geometrisiyle ekran noktalarina en yakin bekleme pozu.
# cikti: C# Anahtar satiri + noktalarin ekran yerleri. kullanim: python -I tutus_ara2.py
import math, sys
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\balta")
sys.path.insert(0, r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\BlenderKaynak")
import poz2 as pz
import balta_cizgi as bc

# yeni geometri (balta uzayi: x yanak, y sap, z agiz)
pz.KAFA = np.array([0.0, bc.BILEZIK_ORTA, 0.0])
pz.NOKTALAR = {"kafa": pz.KAFA,
               "onUc": np.array([0.0, bc.agiz_dis(1.0)[1], bc.agiz_dis(1.0)[0]]),
               "altUc": np.array([0.0, bc.agiz_dis(0.0)[1], bc.agiz_dis(0.0)[0]]),
               "diken": np.array([0.0, bc.diken_ust(1.0)[1], bc.diken_ust(1.0)[0]]),
               "sapUcu": np.array([0.0, bc.SAP_UST, 0.0]),
               "bilezikAlt": np.array([0.0, bc.BILEZIK_Y[0], 0.0]),
               "topuz": np.array([0.0, bc.TOPUZ[0], -0.008])}
print("NOKTALAR:", {k: np.round(v, 3).tolist() for k, v in pz.NOKTALAR.items()})

# 2.png (1377x771) ekran noktalari
HEDEF = {"onUc": (0.613, 0.157), "sapUcu": (0.733, 0.290), "kafa": (0.754, 0.472), "diken": (0.924, 0.590),
         "altUc": (0.724, 0.558), "bilezikAlt": (0.765, 0.578)}
EL = (0.896, 0.891)      # yumruk ortasi: GORUNUR olmali
AGIRLIK = {"onUc": 1.0, "sapUcu": 0.7, "kafa": 1.0, "diken": 1.0, "altUc": 0.5, "bilezikAlt": 0.5}


def rot(yaw, pitch, roll):
    sap = np.array([math.sin(yaw), math.cos(yaw) * math.cos(pitch), math.cos(yaw) * math.sin(pitch)])
    sol = np.array([-1.0, 0.0, 0.0])
    sol = sol - sap * np.dot(sol, sap)
    sol /= np.linalg.norm(sol)
    ikinci = np.cross(sap, sol)
    agiz = sol * math.cos(roll) + ikinci * math.sin(roll)
    return sap, agiz


def puan(par):
    yaw, pitch, roll, sx, sy, z = par
    sap, agiz = rot(yaw, pitch, roll)
    grip, R = pz.kavrama(sx, sy, z, sap, agiz)
    e = 0.0
    for ad, h in HEDEF.items():
        p = pz.ekran(grip + R @ pz.NOKTALAR[ad])
        if p is None:
            return 1e9, None
        e += AGIRLIK[ad] * ((p[0] - h[0]) ** 2 + (p[1] - h[1]) ** 2)
    g = pz.ekran(grip)
    if g is None or grip[2] < 0.30:
        return 1e9, None
    e += 0.8 * ((g[0] - EL[0]) ** 2 + (g[1] - EL[1]) ** 2)     # yumruk yeri (merkez tahmini kaba)
    # derinlik: referansta yumruk ~10 cm = ekranin %26'si -> z ~0.52; yakin cozumler balta buyuk gosteriyor
    e += 1.5 * (grip[2] - 0.52) ** 2
    Rb = R @ pz.TUTUS_R.T
    bilek = grip - Rb @ pz.TUTUS_KONUM
    er = np.linalg.norm(bilek - pz.OMUZ)
    if er > pz.KOL * 0.95:
        e += (er - pz.KOL * 0.95) * 20
    return e, (sap, agiz, grip, er)


PITCH_SINIR = math.radians(8.0)    # referansta agiz yuzeyi kameraya donuk: sap goruntu duzleminde kalsin
_puan = puan


def puan(par):
    # agiz yuzeyi kameraya donuk (roll ~0 = agiz sola), sap goruntu duzleminde
    if abs(par[1]) > PITCH_SINIR or abs(par[0]) > math.radians(30.0) or abs(par[2]) > math.radians(15.0):
        return 1e9, None
    return _puan(par)


en = (1e9, None, None)
for yaw in np.radians(np.arange(-30, 31, 5)):
    for pitch in np.radians(np.arange(-12, 13, 4)):
        for roll in np.radians(np.arange(-60, 61, 10)):
            for z in (0.4, 0.45, 0.5, 0.55, 0.6, 0.7, 0.8):
                e, d = puan((yaw, pitch, roll, HEDEF["kafa"][0], HEDEF["kafa"][1], z))
                if e < en[0]:
                    en = (e, (yaw, pitch, roll, HEDEF["kafa"][0], HEDEF["kafa"][1], z), d)
par = list(en[1])
adim = [math.radians(2), math.radians(2), math.radians(4), 0.005, 0.005, 0.02]
for tur in range(400):
    iyi = False
    for i in range(6):
        for s in (-1, 1):
            q = list(par)
            q[i] += s * adim[i]
            e, d = puan(q)
            if e < en[0]:
                en, par, iyi = (e, q, d), q, True
    if not iyi:
        adim = [a * 0.6 for a in adim]
        if max(adim[:3]) < math.radians(0.1):
            break
e, (yaw, pitch, roll, sx, sy, z), (sap, agiz, grip, er) = en[0], en[1], en[2]
print(f"hata {e:.4f}  yaw {math.degrees(yaw):.1f} pitch {math.degrees(pitch):.1f} roll {math.degrees(roll):.1f}  kafa derinlik {z:.3f}")
print("sap", np.round(sap, 3), "agiz", np.round(agiz, 3), "kavrama", np.round(grip, 3), "bilek erisim", round(er, 3), "kol", round(pz.KOL, 3))
R = pz.look(agiz, sap)
for ad in list(HEDEF) + ["topuz"]:
    p = pz.ekran(grip + R @ pz.NOKTALAR[ad])
    print(f"  {ad:10s} ekran ({p[0]:.3f},{p[1]:.3f})  hedef {HEDEF.get(ad, '-')}")
g = pz.ekran(grip)
print(f"  el         ekran ({g[0]:.3f},{g[1]:.3f})  hedef {EL}   derinlik {grip[2]:.3f}")
print("C#: new Anahtar(0f, " + pz.cs(grip) + ", " + pz.cs(sap) + ", " + pz.cs(agiz) + ", new Vector3(1f, -1f, -0.3f))")
