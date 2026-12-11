# -*- coding: utf-8 -*-
# Ingilizce adaylari 30.11 canavar zincirinden gecir (canavar_isle8.canavar, eski dosyaya dokunmaz). Ingilizce soz Turkceden uzun:
# siddet 8 / 9 = 7 / 5 dokusu, yavaslatma yok (kukreme kesmesinden once bitsin). Toplu: venv python en_isle.py <cikti> <siddet,..> <aday.wav> ...
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_30_11_boss_ses"))
import canavar_isle8 as C
from ortak import oku

C.SIDDET[8] = dict(C.SIDDET[7], sure=1.0)
C.SIDDET[9] = dict(C.SIDDET[5], sure=1.0)
C.SIDDET[10] = dict(C.SIDDET[7], sure=1.05)

if __name__ == "__main__":
    cikti, siddetler, yollar = sys.argv[1], [int(s) for s in sys.argv[2].split(",")], sys.argv[3:]
    os.makedirs(cikti, exist_ok=True)
    for yol in yollar:
        x, sr = oku(yol)
        for s in siddetler:
            ad = os.path.basename(yol)[:-4] + "__s%d" % s
            y = C.canavar(x, sr, C.SIDDET[s])
            C.S.yaz(os.path.join(cikti, ad + ".wav"), y)
            z = C.S.cene_zarfi(y)
            open(os.path.join(cikti, ad + "_zarf.txt"), "w", encoding="ascii").write(" ".join("%.3f" % v for v in z))
            print("%s: %.2f sn" % (ad, len(y) / C.SR), flush=True)
