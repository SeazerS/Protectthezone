# 20.11 Sehir ORTA paketleri (sim8). Kalibrasyon (kalibre8.py): kullanici Sehir'de beceri ~1.0-1.2 gibi oynuyor (ORTA 6. dalgada kaliyor,
# ZOR 2. dalgada), Karantina'da 1.4+ (ORTA'yi 3 kez bitirdi). Hedef: 1.0-1.2'de ORTA bitirilebilir, 1.6+ icin hala zorlayici.
# python adaylar8.py [n] [beceriler] [paket adlari virgulle (bos = hepsi)]
import sys, random, copy
from multiprocessing import Pool
import sim8 as S

def tablo(degisiklik):
    t = copy.deepcopy(S.SEHIR_18)
    for wi, alanlar in degisiklik.items():
        t[wi].update(alanlar)
    return t

# paket: dalga degisiklikleri, harita hasari, dalga arasi onarim (ORTA), kukreme ayari, baslangic/tekrar mermisi carpani
W5 = dict(adet=[8, 8, 7, 6, 3, 2], sinir=19, aralik=4.0, mermi=19, kutu=1.5, kit=34, bomba=28)
W6 = dict(adet=[7, 7, 7, 6, 4, 2], sinir=19, aralik=3.8, mermi=15, kutu=1.7, kit=28, bomba=20, bossCan=0.85, bossHasar=0.65, bossOran=0.85)
W4 = dict(adet=[6, 7, 8, 9, 3, 0], sinir=20, mermi=22, kit=40)
PAKETLER = {
    "simdiki (18.11)": {},
    "A onarim %20": dict(onarim=0.20),
    "B hasar .5": dict(hasar=0.5),
    "C 5-6. dalga hafif": dict(d={4: W5, 5: W6}),
    "D A + C": dict(onarim=0.20, d={4: W5, 5: W6}),
    "E A + B + C": dict(onarim=0.20, hasar=0.5, d={4: W5, 5: W6}),
    "F E + 4. dalga": dict(onarim=0.20, hasar=0.5, d={3: W4, 4: W5, 5: W6}),
    "G D + hasar .53": dict(onarim=0.20, hasar=0.53, d={4: W5, 5: W6}),
    "H D + onarim %25": dict(onarim=0.25, d={4: W5, 5: W6}),
}
W5b = dict(adet=[7, 8, 7, 6, 3, 2], sinir=18, aralik=4.2, mermi=18, kutu=1.6, kit=32, bomba=26)
W6b = dict(adet=[7, 7, 6, 6, 3, 2], sinir=18, aralik=4.0, mermi=14, kutu=1.8, kit=26, bomba=18, bossCan=0.8, bossHasar=0.6, bossOran=0.85)
W4b = dict(adet=[6, 7, 7, 9, 3, 0], sinir=19, aralik=4.0, mermi=22, kutu=1.3, kit=40)
PAKETLER.update({
    "I E + 6. dalga 31": dict(onarim=0.20, hasar=0.5, d={4: W5, 5: W6b}),
    "J I + 5. dalga 33": dict(onarim=0.20, hasar=0.5, d={4: W5b, 5: W6b}),
    "K J + 4. dalga": dict(onarim=0.20, hasar=0.5, d={3: W4b, 4: W5b, 5: W6b}),
    "L K + hasar .45": dict(onarim=0.20, hasar=0.45, d={3: W4b, 4: W5b, 5: W6b}),
    "M K + kukreme yumusak": dict(onarim=0.20, hasar=0.5, kudurHiz=1.25, korku=0.88, d={3: W4b, 4: W5b, 5: W6b}),
    "N K onarimsiz": dict(onarim=0.0, hasar=0.5, d={3: W4b, 4: W5b, 5: W6b}),
    "O K onarim %15": dict(onarim=0.15, hasar=0.5, d={3: W4b, 4: W5b, 5: W6b}),
})

def uygula(p):
    S.HARITA["sehir"]["hasar"] = p.get("hasar", 0.6)
    S.ONARIM_DALGA["ORTA"] = p.get("onarim", 0.0)
    S.KUKREME["kudurHiz"] = p.get("kudurHiz", 1.45)
    S.KUKREME["korkuCarpan"] = p.get("korku", 0.8)
    return tablo(p.get("d", {}))

def is_(arg):
    ad, beceri, n, tohum = arg
    t = uygula(PAKETLER[ad])
    rnd = random.Random(tohum)
    tek = [sum(S.dalga_tekrar("sehir", t, "ORTA", beceri, wi, rnd)[0] for _ in range(n)) / n for wi in range(len(t))]
    zafer = sum(S.kosu("sehir", t, "ORTA", beceri, rnd, deneme=3)[0] for _ in range(n)) / n
    tek1 = sum(S.kosu("sehir", t, "ORTA", beceri, rnd, deneme=1)[0] for _ in range(n)) / n
    return ad, beceri, tek, zafer, tek1

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 80
    becs = [float(x) for x in sys.argv[2].split(",")] if len(sys.argv) > 2 else [0.8, 1.0, 1.2, 1.6]
    secim = [x for x in (sys.argv[3].split(",") if len(sys.argv) > 3 and sys.argv[3] else []) ]
    adlar = [a for a in PAKETLER if not secim or a.split()[0] in secim]
    isler = [(ad, b, n, 3000 + i * 10 + k) for i, ad in enumerate(adlar) for k, b in enumerate(becs)]
    with Pool() as p:
        for ad, b, tek, zafer, tek1 in p.imap(is_, isler):
            print(f"{ad:22s} beceri {b:.1f}: tekrar gecme " + " ".join(f"{x*100:3.0f}" for x in tek) + f" | zafer (3 deneme) %{zafer*100:4.0f}, tek seferde %{tek1*100:4.0f}", flush=True)
