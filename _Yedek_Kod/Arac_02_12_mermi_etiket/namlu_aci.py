# -*- coding: utf-8 -*-
# siluet karelerinde namlunun egimi: sag %32'lik bolgede en ince sutunlarin orta noktalarina dogru uydurur (derece, saat yonu tersi +)
# python namlu_aci.py <siluet klasoru>
import math, os, sys
from PIL import Image
import numpy as np

kl = sys.argv[1]
for ad in ["keles", "pompali", "magnum", "sniper"]:
    m = np.asarray(Image.open(os.path.join(kl, ad + "_maske.png")).convert("L"), dtype=np.float32) / 255.0
    h, w = m.shape
    ys, xs = np.nonzero(m > 0.5)
    x0, x1 = xs.min(), xs.max()
    bas = int(x1 - (x1 - x0) * 0.32)
    kol = []
    for x in range(bas, x1 - 4):
        c = np.nonzero(m[:, x] > 0.5)[0]
        if len(c) == 0:
            continue
        kol.append((x, c.min(), c.max(), c.max() - c.min()))
    kal = np.array([k[3] for k in kol])
    esik = np.percentile(kal, 35) * 1.15
    sec = [k for k in kol if k[3] <= esik]
    X = np.array([k[0] for k in sec], dtype=np.float64)
    Y = np.array([(k[1] + k[2]) / 2.0 for k in sec], dtype=np.float64)
    a, b = np.polyfit(X, Y, 1)
    # goruntu y asagi: egim + ise namlu saga dogru iniyor -> saat yonu tersi dondur
    aci = math.degrees(math.atan(a))
    print("%-8s %dx%d  sutun %d / %d  kalinlik esigi %.0f px  egim %.3f -> donus %.2f derece" % (ad, w, h, len(sec), len(kol), esik, a, aci))
