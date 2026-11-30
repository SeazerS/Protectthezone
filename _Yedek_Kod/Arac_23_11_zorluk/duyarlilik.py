# 23.11: hangi zorluk dugmesi son dalgayi duvara ceviriyor? ORTA tabaninda tek tek parametre degistirilir, boss dalgasinin TEKRAR OYNA ile
# gecilme orani olculur (Karantina 5. dalga beceri 1.6, Sehir 6. dalga beceri 1.2 = kullanicinin ORTA'daki yeri).
# python duyarlilik.py [n]
import sys, os, random
from multiprocessing import Pool
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_20_11_denge"))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sim8 as S
import tablo_23_11 as T

DENEMELER = [("taban", None, None),
             ("adet", "adet", 1.15), ("guclu", "guclu", 1.25), ("dogum", "dogum", 0.85), ("azami", "azami", 1.2), ("can", "can", 1.15),
             ("hiz", "hiz", 1.08), ("hasar", "hasar", 1.15), ("kutuMermi", "kutuMermi", 0.85), ("kutuAraligi", "kutuAraligi", 1.2),
             ("kitAraligi", "kitAraligi", 1.3), ("basMermi", "basMermi", 0.85), ("bossCan", "bossCan", 1.25), ("cagri 3/4/5/2", "cagri", [3, 4, 5, 2]),
             ("cagriAraligi 24", "cagriAraligi", 24), ("yanki 0.25", "yanki", 0.25), ("dalgaArasi 16", "dalgaArasi", 16), ("onarim 0.22", "onarim", 0.22),
             ("destek 1.1", "destek", 1.1), ("bossBomba 0.8", "bossBomba", 0.8)]

def is_(arg):
    ad, key, val, n = arg
    S.Z["ORTA"] = dict(S.Z["ORTA"])
    if key: S.Z["ORTA"][key] = val
    rnd = random.Random(1234)
    k = sum(S.dalga_tekrar("karantina", T.KARANTINA, "ORTA", 1.6, 4, rnd)[0] for _ in range(n)) / n
    s = sum(S.dalga_tekrar("sehir", T.SEHIR, "ORTA", 1.2, 5, rnd)[0] for _ in range(n)) / n
    k4 = sum(S.dalga_tekrar("karantina", T.KARANTINA, "ORTA", 1.6, 3, rnd)[0] for _ in range(n)) / n
    return ad, k, s, k4

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 60
    with Pool() as p:
        for ad, k, s, k4 in p.imap(is_, [(a, b, c, n) for a, b, c in DENEMELER]):
            print(f"{ad:16s} Karantina 5.dalga b1.6 %{k*100:4.0f} | Sehir 6.dalga b1.2 %{s*100:4.0f} | Karantina 4.dalga b1.6 %{k4*100:4.0f}", flush=True)
