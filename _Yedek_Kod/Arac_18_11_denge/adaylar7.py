# Sehir ayar paketlerini dener: her paket icin ORTA'da dalga dalga TEKRAR OYNA gecme orani (dolu cubuk + baslangic kaynaklari) ve
# bastan kosu zafer orani; referans Karantina ORTA (kullanici 3 kez bitirdi). python adaylar7.py [n] [beceriler]
import sys, random, copy
from multiprocessing import Pool
import sim7 as S

def sehir(degisiklik):
    t = copy.deepcopy(S.SEHIR_17)
    for wi, alanlar in degisiklik.items():
        t[wi].update(alanlar)
    return t

D6 = dict(bossOran=1.0, bossCan=0.8, bossHasar=0.75, adet=[8,8,8,7,5,2], mermi=16, kit=30, bomba=22, aralik=3.6, sinir=21)
PAKET2 = {
    "17.11 (simdiki)": {},
    "D": {5: D6},
    "D' surude boss (%80)": {5: dict(D6, bossOran=0.8)},
    "D'' surude boss %85 + can .75": {5: dict(D6, bossOran=0.85, bossCan=0.75)},
    "D3 D + 5. dalga ikmal": {5: D6, 4: dict(mermi=20, kit=36, bomba=30, sinir=20)},
}
PAKET3 = {
    "D boss %100": {5: D6},
    "D90 boss %90": {5: dict(D6, bossOran=0.9)},
    "D90 + 5. dalga ikmal": {5: dict(D6, bossOran=0.9), 4: dict(mermi=20, kit=36, bomba=30, sinir=20)},
    "D85 can .75": {5: dict(D6, bossOran=0.85, bossCan=0.75)},
}
PAKET = {
    "17.11 (simdiki)": {},
    "A boss surudan sonra": {5: dict(bossOran=1.0)},
    "B A + boss cani .8 + yumruk .75": {5: dict(bossOran=1.0, bossCan=0.8, bossHasar=0.75)},
    "C B + 6. dalga 38 zombi / 2 dev": {5: dict(bossOran=1.0, bossCan=0.8, bossHasar=0.75, adet=[8,8,8,7,5,2])},
    "D C + ikmal (mermi 16, kit 30, bomba 22) + aralik 3.6": {5: dict(bossOran=1.0, bossCan=0.8, bossHasar=0.75, adet=[8,8,8,7,5,2], mermi=16, kit=30, bomba=22, aralik=3.6, sinir=21)},
    "E D + 4-5. dalga hafif": {5: dict(bossOran=1.0, bossCan=0.8, bossHasar=0.75, adet=[8,8,8,7,5,2], mermi=16, kit=30, bomba=22, aralik=3.6, sinir=21),
                               4: dict(adet=[8,8,8,6,4,2], sinir=20, aralik=4.0, mermi=20, kit=36, bomba=30),
                               3: dict(adet=[6,7,8,9,3,0], sinir=20, mermi=23, kit=42)},
}

def is_(arg):
    ad, beceri, n, tohum, seviye, paketler = arg
    rnd = random.Random(tohum)
    if ad == "KARANTINA":
        tablo, harita = S.KARANTINA, "karantina"
    else:
        tablo, harita = sehir(paketler[ad]), "sehir"
    tek = [sum(S.dalga_tekrar(harita, tablo, seviye, beceri, wi, rnd)[0] for _ in range(n)) / n for wi in range(len(tablo))]
    zafer = sum(S.kosu(harita, tablo, seviye, beceri, rnd, deneme=3)[0] for _ in range(n)) / n
    tek1 = sum(S.kosu(harita, tablo, seviye, beceri, rnd, deneme=1)[0] for _ in range(n)) / n
    return ad, beceri, seviye, tek, zafer, tek1

if __name__ == "__main__":
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 60
    becs = [float(x) for x in sys.argv[2].split(",")] if len(sys.argv) > 2 else [1.4, 1.8, 2.2]
    seviye = sys.argv[3] if len(sys.argv) > 3 else "ORTA"
    paketler = {"2": PAKET2, "3": PAKET3}.get(sys.argv[4] if len(sys.argv) > 4 else "", PAKET)
    isler = [(ad, b, n, 1000 + i, seviye, paketler) for i, ad in enumerate(["KARANTINA"] + list(paketler)) for b in becs]
    with Pool() as p:
        for ad, b, sv, tek, zafer, tek1 in p.imap(is_, isler):
            print(f"{sv:5s} {ad:40s} beceri {b:.1f}: tekrar gecme " + " ".join(f"{x*100:3.0f}" for x in tek) + f" | zafer (3 deneme) %{zafer*100:4.0f}, tek seferde %{tek1*100:4.0f}", flush=True)

