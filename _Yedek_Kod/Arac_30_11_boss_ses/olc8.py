# -*- coding: utf-8 -*-
# adaylari olc: whisper (turbo, ekran karti) yazisi + harf hatasi, log olasilik, sure, konusma suresi, perde medyani -> olcum.json
# python olc8.py <aday klasoru> [--model turbo|medium] [--metin "beklenen metin"] [wav ...]
import glob, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from ortak import Tanima, hata_orani, oku, perde_medyani
sys.stdout.reconfigure(encoding="utf-8")

arg = sys.argv[1:]
model = "turbo"
if "--model" in arg:
    i = arg.index("--model"); model = arg[i + 1]; del arg[i:i + 2]
metin_sabit = None
if "--metin" in arg:
    i = arg.index("--metin"); metin_sabit = arg[i + 1]; del arg[i:i + 2]
klasor = arg[0]
yollar = arg[1:] or sorted(glob.glob(os.path.join(klasor, "*.wav")))
adaylar = {}
ky = os.path.join(klasor, "adaylar.json")
if os.path.exists(ky):
    for a in json.load(open(ky, encoding="utf-8")): adaylar[a["ad"]] = a
tan = Tanima(model)
sonuc = []
for i in range(0, len(yollar), 8):
    parti = yollar[i:i + 8]
    dal = [oku(y) for y in parti]
    for y, (x, sr), (yazi, lp) in zip(parti, dal, tan.yaz(dal)):
        ad = os.path.basename(y)[:-4]
        metin = metin_sabit or (adaylar[ad]["metin"] if ad in adaylar else adaylar[ad.split("__")[0]]["metin"] if ad.split("__")[0] in adaylar else "")
        e = np.convolve(np.abs(x), np.ones(sr // 50) / (sr // 50), mode="same")
        dolu = np.where(e > 0.05 * e.max())[0]
        konusma = (dolu[-1] - dolu[0]) / sr if len(dolu) else 0
        sonuc.append(dict(ad=ad, model=model, yazi=yazi, hata=round(hata_orani(metin, yazi), 3), lp=round(lp, 3), sure=round(len(x) / sr, 2),
                          konusma=round(konusma, 2), perde=round(perde_medyani(x, sr), 1)))
sonuc.sort(key=lambda s: (s["hata"], -s["lp"]))
for s in sonuc:
    print("%-36s hata %.2f lp %6.3f sure %.2f konusma %.2f perde %5.1f | %s" % (s["ad"], s["hata"], s["lp"], s["sure"], s["konusma"], s["perde"], s["yazi"]), flush=True)
cy = os.path.join(klasor, "olcum_%s.json" % model)
eski = json.load(open(cy, encoding="utf-8")) if os.path.exists(cy) else []
eski = [e for e in eski if e["ad"] not in {s["ad"] for s in sonuc}] + sonuc
json.dump(eski, open(cy, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("yazildi", cy, len(eski))
