# beceri taramasi: her beceri icin Karantina ORTA / ZOR ve Sehir ORTA (17.11) kosu sonuclari + dalga dalga "TEKRAR OYNA" gecme orani.
# Kullanicinin kaydi: Karantina ORTA 3 zafer, ZOR 1 zafer; Sehir ORTA en ileri 6. dalga (bitiremedi), Sehir ZOR en ileri 2. dalga.
# python kalibre.py [n] [beceriler virgulle]
import sys, random
from multiprocessing import Pool
import sim7 as S

def is_(arg):
    harita, tablo_ad, seviye, beceri, tohum, n = arg
    tablo = getattr(S, tablo_ad)
    rnd = random.Random(tohum)
    zafer = 0; en = [0] * (len(tablo) + 1)
    for _ in range(n):
        ok, wi, _k = S.kosu(harita, tablo, seviye, beceri, rnd, deneme=3)
        zafer += ok; en[wi] += 1
    tekrar = []
    for wi in range(len(tablo)):
        g = sum(S.dalga_tekrar(harita, tablo, seviye, beceri, wi, rnd)[0] for _ in range(n))
        tekrar.append(g / n)
    return (harita, tablo_ad, seviye, beceri, zafer / n, en, tekrar)

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 60
    becs = [float(x) for x in sys.argv[2].split(",")] if len(sys.argv) > 2 else [0.6, 0.8, 1.0, 1.2, 1.4]
    isler = []
    for b in becs:
        for harita, tablo, sev in (("karantina", "KARANTINA", "ORTA"), ("karantina", "KARANTINA", "ZOR"), ("sehir", "SEHIR_17", "ORTA"), ("sehir", "SEHIR_17", "ZOR")):
            isler.append((harita, tablo, sev, b, hash((harita, sev, b)) & 0xffff, n))
    with Pool() as p:
        for h, t, s, b, z, en, tek in p.imap(is_, isler):
            print(f"beceri {b:.2f} {h:9s} {s:5s}: zafer %{z*100:5.1f} | kalinan dalga {en} | tekrar gecme " + " ".join(f"{x*100:3.0f}" for x in tek), flush=True)
