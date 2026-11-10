# referans goruntudeki tutusa en yakin bekleme pozu: ekran noktalarina gore kaba arama + incelme
import math, sys, itertools
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\balta")
import poz2 as pz

HEDEF = {"onUc": (0.606, 0.156), "sapUcu": (0.719, 0.30), "kafa": (0.752, 0.415), "diken": (0.922, 0.604), "altUc": (0.726, 0.578)}
EL = (0.944, 0.987)


def rot(yaw, pitch, roll):
    # sap yonu: yukari, once one (pitch) sonra yana (yaw) yatir; agiz: sola, sap etrafinda roll
    cy, sy = math.cos(yaw), math.sin(yaw)
    cp, sp = math.cos(pitch), math.sin(pitch)
    sap = np.array([sy * cp, cp * math.cos(0) if False else math.cos(pitch) * math.cos(yaw), math.sin(pitch)])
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
        e += (p[0] - h[0]) ** 2 + (p[1] - h[1]) ** 2
    # el (kavrama) sag alt kosede ya da hemen disinda
    g = pz.ekran(grip)
    if g is None:
        return 1e9, None
    e += 0.3 * ((g[0] - EL[0]) ** 2 + (max(0.0, EL[1] - g[1])) ** 2)
    Rb = R @ pz.TUTUS_R.T
    bilek = grip - Rb @ pz.TUTUS_KONUM
    er = np.linalg.norm(bilek - pz.OMUZ)
    if er > pz.KOL * 0.97:
        e += (er - pz.KOL * 0.97) * 20
    return e, (sap, agiz, grip, er)


en = (1e9, None, None)
for yaw in np.radians(np.arange(-40, 41, 5)):
    for pitch in np.radians(np.arange(-10, 61, 5)):
        for roll in np.radians(np.arange(-40, 41, 10)):
            for z in (0.6, 0.7, 0.8, 0.9):
                e, d = puan((yaw, pitch, roll, 0.752, 0.415, z))
                if e < en[0]:
                    en = (e, (yaw, pitch, roll, 0.752, 0.415, z), d)
par = list(en[1])
adim = [math.radians(2), math.radians(2), math.radians(4), 0.005, 0.005, 0.02]
for tur in range(300):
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
        if max(adim[:3]) < math.radians(0.2):
            break
e, (yaw, pitch, roll, sx, sy, z), (sap, agiz, grip, er) = en[0], en[1], en[2]
print(f"hata {e:.4f}  yaw {math.degrees(yaw):.1f} pitch {math.degrees(pitch):.1f} roll {math.degrees(roll):.1f}  kafa ({sx:.3f},{sy:.3f}) z {z:.3f}")
print("sap", np.round(sap, 3), "agiz", np.round(agiz, 3), "kavrama", np.round(grip, 3), "bilek erisim", round(er, 3))
R = pz.look(agiz, sap)
for ad in list(HEDEF) + ["topuz"]:
    p = pz.ekran(grip + R @ pz.NOKTALAR[ad])
    print(f"  {ad:7s} ekran ({p[0]:.3f},{p[1]:.3f})  hedef {HEDEF.get(ad, '-')}")
g = pz.ekran(grip)
print(f"  el      ekran ({g[0]:.3f},{g[1]:.3f})  hedef {EL}")
