# -*- coding: utf-8 -*-
# FLEURS tr dev ERKEK kayitlarinda en derin ve temiz sesler (boss referansi): perde medyani, perde yayilimi, sessizlik orani, sure.
# python ref_tara8.py <cikti.json>   (venv python)
import csv, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from ortak import REF, TSV, oku, perde_medyani
sys.stdout.reconfigure(encoding="utf-8")

satir = {}
with open(TSV, encoding="utf-8") as f:
    for r in csv.reader(f, delimiter="\t", quoting=csv.QUOTE_NONE):
        if len(r) >= 7: satir[r[1]] = dict(metin=r[2], cins=r[-1])
erkek = [k for k, v in satir.items() if v["cins"] == "MALE" and os.path.exists(os.path.join(REF, k))]
print("erkek kayit:", len(erkek), flush=True)
sonuc = []
for i, k in enumerate(erkek):
    x, sr = oku(os.path.join(REF, k))
    if len(x) < sr * 3: continue
    import parselmouth
    p = parselmouth.Sound(x.astype(np.float64), sampling_frequency=sr).to_pitch(pitch_floor=50, pitch_ceiling=300)
    f = p.selected_array["frequency"]; f = f[f > 0]
    if len(f) < 50: continue
    e = np.convolve(np.abs(x), np.ones(sr // 50) / (sr // 50), mode="same")
    sessiz = float(np.mean(e < 0.04 * e.max()))
    sonuc.append(dict(dosya=k, perde=round(float(np.median(f)), 1), yayilim=round(float(np.std(12 * np.log2(f / np.median(f)))), 2),
                      sessiz=round(sessiz, 2), sure=round(len(x) / sr, 1), metin=satir[k]["metin"][:60]))
    if i % 50 == 0: print(i, flush=True)
sonuc.sort(key=lambda s: s["perde"])
json.dump(sonuc, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
for s in sonuc[:25]:
    print("%-28s perde %6.1f yayilim %4.2f sessiz %4.2f sure %5.1f | %s" % (s["dosya"], s["perde"], s["yayilim"], s["sessiz"], s["sure"], s["metin"]))
