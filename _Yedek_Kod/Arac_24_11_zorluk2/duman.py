import random, sim9 as S, tablo_24_11 as T
# hizli duman testi + yeni mekaniklerin etkisi: ORTA Karantina b1.4, hepsi acik / kapali
def oran(h, sev, b, n=40, **kapat):
    for k, v in kapat.items(): getattr(S, k)['acik'] = v
    rnd = random.Random(7); z = 0; pat = 0
    tablo = T.KARANTINA if h == "karantina" else T.SEHIR
    for _ in range(n):
        o = S.Oyun(h, tablo, sev, b, rnd); ok = True
        for wi in range(len(tablo)):
            r, _t = o.dalga(wi)
            if not r: ok = False; break
        z += ok; pat += o.patlayan
    for k in kapat: getattr(S, k)['acik'] = True
    return z / n, pat / n
for sev, b in (("ORTA", 1.2), ("ORTA", 1.4), ("ZOR", 1.6)):
    print(sev, b, "hepsi", oran("karantina", sev, b), "eski(hepsi kapali)", oran("karantina", sev, b, SERSEM=False, PATLAYICI=False, SOK=False),
          "sadece sersem", oran("karantina", sev, b, PATLAYICI=False, SOK=False), "sadece patlayici", oran("karantina", sev, b, SERSEM=False, SOK=False))
