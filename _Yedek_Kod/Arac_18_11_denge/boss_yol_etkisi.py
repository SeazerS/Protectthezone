# 18.11: boss Sehir'de kuzeyin ortasindan (145 m) gelince 6. dalga ne kadar kolaylasti; telafi adaylari
import sys, random, copy
from multiprocessing import Pool
import sim7 as S
import adaylar7 as A
def is_(arg):
    ad, d6, bossYol, b, n, t = arg
    S.HARITA["sehir"]["bossYol"] = bossYol
    tablo = copy.deepcopy(S.SEHIR_17); tablo[5].update(d6)
    r = random.Random(t)
    g = sum(S.dalga_tekrar("sehir", tablo, "ORTA", b, 5, r)[0] for _ in range(n)) / n
    return ad, b, g
if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 150
    D90 = dict(A.D6, bossOran=0.9)
    paket = [("D90 + boss 145 m", D90, 145), ("145 m + can 1.0", dict(D90, bossCan=1.0), 145),
             ("145 m + can 1.0 + %80", dict(D90, bossCan=1.0, bossOran=0.8), 145), ("145 m + can 1.0 + yumruk .9", dict(D90, bossCan=1.0, bossHasar=0.9), 145),
             ("145 m + can 1.1 + yumruk .9", dict(D90, bossCan=1.1, bossHasar=0.9), 145)]
    isler = [(ad, d, y, b, n, 7000 + i * 10 + k) for i, (ad, d, y) in enumerate(paket) for k, b in enumerate([1.6, 1.8, 2.0])]
    with Pool() as p:
        for ad, b, g in p.imap(is_, isler): print(f"{ad:32s} beceri {b:.1f}: 6. dalga tekrar gecme %{g*100:4.0f}", flush=True)

