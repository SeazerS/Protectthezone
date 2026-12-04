# -*- coding: utf-8 -*-
# "takilma" analizi: render edilmis karelerde kesit ici (1) tekrar eden kare (hareket varken fark ~0), (2) tek karelik kararma / parlama
# (komsularina gore luma sicramasi), (3) ani buyuk sicrama (kesme olmayan yerde). python takilma_olc.py <kare klasoru> <cizelge.txt> [cikti.txt]
import os, sys
import numpy as np
from PIL import Image
kare, cizelge = sys.argv[1], sys.argv[2]
cikti = sys.argv[3] if len(sys.argv) > 3 else None
FPS = 30
kesitler = []
for l in open(cizelge, encoding="utf-8"):
    p = l.split()
    if len(p) >= 4 and p[0].replace(".", "").isdigit() and p[1].replace(".", "").isdigit():
        kesitler.append((float(p[0]), float(p[1]), p[2], p[3]))


def oku(i):
    y = os.path.join(kare, "f_%05d.jpg" % i)
    if not os.path.exists(y): return None
    im = Image.open(y).convert("L").resize((240, 135))
    return np.asarray(im, np.float32) / 255.0


satirlar = []
for t0, sure, tip, ad in kesitler:
    if tip in ("siyah", "kart", "holo", "baslik"): continue
    k0, n = int(round(t0 * FPS)), int(round(sure * FPS))
    L, D = [], []
    onceki = None
    for j in range(n):
        a = oku(k0 + j)
        if a is None: L.append(None); D.append(None); continue
        L.append(float(a.mean()))
        D.append(float(np.abs(a - onceki).mean()) if onceki is not None else None)
        onceki = a
    tekrar, kararma, sicrama = [], [], []
    for j in range(1, n):
        d = D[j]
        if d is None: continue
        # tekrar: bu kare oncekiyle ayni, ama komsu farklar hareket gosteriyor
        kom = [D[x] for x in (j - 1, j + 1) if 0 < x < n and D[x] is not None]
        if d < 0.0015 and kom and max(kom) > 0.01: tekrar.append(j)
        # tek karelik kararma / parlama: luma komsularin ortalamasindan %18+ sapiyor, komsular birbirine yakin
        if 1 <= j < n - 1 and L[j - 1] is not None and L[j + 1] is not None:
            ort = (L[j - 1] + L[j + 1]) / 2
            if abs(L[j - 1] - L[j + 1]) < 0.06 * max(ort, 0.02) and abs(L[j] - ort) > 0.18 * max(ort, 0.02) and abs(L[j] - ort) > 0.012:
                kararma.append((j, round(L[j] / max(ort, 1e-6), 2)))
        if d > 0.12: sicrama.append((j, round(d, 3)))
    dler = [x for x in D if x is not None]
    satir = "%6.1f %-14s n=%3d ort_fark %.4f | tekrar %s | tek kare %s | sicrama %s" % (t0, ad, n, float(np.mean(dler)) if dler else 0, tekrar[:8], kararma[:8], sicrama[:6])
    print(satir)
    satirlar.append(satir)
if cikti:
    open(cikti, "w", encoding="utf-8").write("\n".join(satirlar))
