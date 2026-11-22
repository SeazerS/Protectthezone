import random, sim8 as S, adaylar8 as A
from multiprocessing import Pool
def is_(a):
    ad, sev, b = a
    t = A.uygula(A.PAKETLER[ad]); r = random.Random(77 + int(b * 10))
    n = 80
    tek = [sum(S.dalga_tekrar("sehir", t, sev, b, wi, r)[0] for _ in range(n)) / n for wi in range(6)]
    z = sum(S.kosu("sehir", t, sev, b, r, deneme=3)[0] for _ in range(n)) / n
    return ad, sev, b, tek, z
if __name__ == "__main__":
    isler = [(ad, sev, b) for ad in ("simdiki (18.11)", "N K onarimsiz") for sev in ("ZOR", "KOLAY") for b in (0.8, 1.2, 1.6, 2.0)]
    with Pool() as p:
        for ad, sev, b, tek, z in p.imap(is_, isler):
            print(f"{ad:18s} {sev:5s} beceri {b:.1f}: tekrar " + " ".join(f"{x*100:3.0f}" for x in tek) + f" | zafer %{z*100:.0f}", flush=True)
