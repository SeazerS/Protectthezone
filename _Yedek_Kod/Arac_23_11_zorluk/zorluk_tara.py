# 23.11 zorluk turu: dort seviye x iki harita x beceri taramasi (sim8 motoru, tablolar gercek varliklardan: tablo_23_11.py).
# python zorluk_tara.py <n> "<beceriler virgulle>" [aday.json] [-h k,s] [-z KOLAY,ORTA,ZOR,KABUS]
#   aday.json: {"ZOR": {"hasar": 1.15, "cagri": [3,4,5,2]}, "KABUS": {...}}  -> sim8.Z ustune yazilir (Zorluk.cs adaylarini denemek icin)
# Cikti satiri: harita seviye beceri | tek seferde zafer % | 3 denemede % | kalinan dalga dagilimi | dalga dalga tekrar gecme %
import sys, os, json, random
from multiprocessing import Pool
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_20_11_denge"))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sim8 as S
import tablo_23_11 as T

def uygula(aday):
    for sev, d in aday.items():
        if sev == "_tablo":
            # {"_tablo": {"karantina": {"4": {"bossCan": 0.9, "sinir": 24}}}}: dalga varligi (Stage_5) adaylari
            for harita, dalgalar in d.items():
                tablo = T.KARANTINA if harita == "karantina" else T.SEHIR
                for wi, alanlar in dalgalar.items():
                    tablo[int(wi)].update(alanlar)
            continue
        for k, v in d.items():
            S.Z[sev][k] = v

def is_(arg):
    harita, seviye, beceri, tohum, n, aday = arg
    uygula(aday)
    tablo = T.KARANTINA if harita == "karantina" else T.SEHIR
    rnd = random.Random(tohum)
    z1 = 0; z3 = 0; en = [0] * (len(tablo) + 1)
    for _ in range(n):
        ok, wi, _k = S.kosu(harita, tablo, seviye, beceri, rnd, deneme=1)
        z1 += ok; en[wi] += 1
    for _ in range(n):
        ok, wi, _k = S.kosu(harita, tablo, seviye, beceri, rnd, deneme=3)
        z3 += ok
    tekrar = []
    for wi in range(len(tablo)):
        g = sum(S.dalga_tekrar(harita, tablo, seviye, beceri, wi, rnd)[0] for _ in range(n))
        tekrar.append(g / n)
    return harita, seviye, beceri, z1 / n, z3 / n, en, tekrar

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 60
    becs = [float(x) for x in sys.argv[2].split(",")] if len(sys.argv) > 2 else [0.6, 0.8, 1.0, 1.2, 1.4, 1.6, 1.8]
    aday = {}
    haritalar = ["karantina", "sehir"]
    seviyeler = ["KOLAY", "ORTA", "ZOR", "KABUS"]
    args = sys.argv[3:]
    i = 0
    while i < len(args):
        if args[i] == "-h": haritalar = [{"k": "karantina", "s": "sehir"}.get(x, x) for x in args[i + 1].split(",")]; i += 2
        elif args[i] == "-z": seviyeler = args[i + 1].split(","); i += 2
        else: aday = json.load(open(args[i], encoding="utf-8-sig")); i += 1
    isler = [(h, sev, b, (hash((h, sev)) + int(b * 100)) & 0xffff, n, aday) for h in haritalar for sev in seviyeler for b in becs]
    sonuc = {}
    with Pool() as p:
        for h, sev, b, z1, z3, en, tek in p.imap_unordered(is_, isler):
            sonuc[(h, sev, b)] = (z1, z3, en, tek)
    for h in haritalar:
        for sev in seviyeler:
            for b in becs:
                z1, z3, en, tek = sonuc[(h, sev, b)]
                print(f"{h:9s} {sev:5s} b{b:.1f} | tek %{z1*100:5.1f} | 3'te %{z3*100:5.1f} | kalinan {en} | tekrar " + " ".join(f"{x*100:3.0f}" for x in tek), flush=True)
