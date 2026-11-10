# kafa kavramaya yaklasinca (bilezik ortasi 0.4425 -> yeni) darbe anahtarlarinin KAFA yolu aynen kalsin: kavrama noktasi sap
# boyunca fark kadar kaydirilir, bilek erisimi kontrol edilir. kullanim: python -I anahtar_kaydir.py <BaltaKollari.cs>
import re, sys
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\balta")
sys.path.insert(0, r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\BlenderKaynak")
import poz2 as pz
import balta_cizgi as bc

ESKI_KAFA, YENI_KAFA = 0.4365, bc.BILEZIK_ORTA
FARK = ESKI_KAFA - YENI_KAFA
kod = open(sys.argv[1], encoding="utf-8").read()
v3 = r"new Vector3\(([-\d.]+)f, ([-\d.]+)f, ([-\d.]+)f\)"
sat = re.compile(r"new Anahtar\(([\d.]+)f, " + v3 + ", " + v3 + ", " + v3 + ", " + v3 + r"((?:, [\d.]+f)?)((?:, dur: true)?)\)")


def kaydir(k, s, a):
    R = pz.look(np.array(a), np.array(s))
    yeni = np.array(k) + R[:, 1] * FARK
    Rb = R @ pz.TUTUS_R.T
    bilek = yeni - Rb @ pz.TUTUS_KONUM
    er = np.linalg.norm(bilek - pz.OMUZ)
    eb = pz.ekran(bilek)
    return yeni, er, eb


print(f"kafa {ESKI_KAFA} -> {YENI_KAFA:.4f}, kavrama sap boyunca +{FARK:.4f} m")
for m in sat.finditer(kod):
    g = [float(x) for x in m.groups()[:13]]
    t, k, s, a, d = g[0], g[1:4], g[4:7], g[7:10], g[10:13]
    yeni, er, eb = kaydir(k, s, a)
    uyari = "  !! UZAK" if er > pz.KOL * 0.99 else ""
    ekran = f"({eb[0]:.2f},{eb[1]:.2f})" if eb else "arka"
    print(f"t={t:<5} erisim {er:.3f} bilek ekran {ekran}{uyari}")
    print(f"        new Anahtar({t}f, {pz.cs(yeni)}, {pz.cs(s)}, {pz.cs(a)}, {pz.cs(d)}{m.group(14)}{m.group(15)}),")
