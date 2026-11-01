# 31.10 kurallariyla varyant karsilastirmasi (Karantina)
import sys, json, copy, io, contextlib
sys.path.insert(0, r"X:\sim3")
import denge_sim3 as S

V6B = json.load(io.open(r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\_Yedek_Kod\Arac_30_10_denge\sim\v6b.json", encoding="utf-8"))
IYILESME = [0.15, 0.15, 0.18, 0.18, 0.20]
TABAN_ZOMBI = copy.deepcopy(S.ZOMBI)


def tablo(zorluk=1.0, dalga=None):
    t = S.varyant(**copy.deepcopy(V6B["dalga"]))
    for i, a in enumerate(t):
        a["iyilesme"] = IYILESME[i]
        a["can"] = round(a["can"] * zorluk, 2)
        a["hasar"] = round(a["hasar"] * zorluk, 2)
    for k, v in (dalga or {}).items():
        t[int(k) - 1].update(v)
    return t


def kur(yanki=0.35, kutu=35.0, devHasar=0.25, devCan=1500, bombaDev=800.0):
    S.ZOMBI.clear(); S.ZOMBI.update(copy.deepcopy(TABAN_ZOMBI))
    S.ZOMBI["Boss"]["can"] = 3000
    S.ZOMBI["Pump"]["hasar"] = devHasar
    S.ZOMBI["Pump"]["can"] = devCan
    S.BOMBA_BOSS = 1000.0
    S.BOMBA_DEV = bombaDev
    S.YANKI_GUC = yanki
    S.HARITA["Karantina"] = dict(S.HARITA["Karantina"], kutuMesafe=kutu)


def dene(ad, n=300, oyuncular=("zayif", "orta", "iyi"), zorluk=1.0, dalga=None, **ayar):
    kur(**ayar)
    t = tablo(zorluk, dalga)
    print("### " + ad, flush=True)
    for o in oyuncular:
        S.degerlendir("Karantina", o, n, tablo=t)
    print(flush=True)


if __name__ == "__main__":
    secim = sys.argv[1]
    n = int(sys.argv[2]) if len(sys.argv) > 2 else 300
    VAR = {
        "kontrol_v6b": dict(yanki=0.0, devHasar=0.25, bombaDev=1e9),
        "simdi_yankisiz": dict(yanki=0.0),
        "simdi": dict(),
        "simdi_kutu60": dict(kutu=60.0),
        "dev15": dict(devHasar=0.15),
        "dev15_kutu60": dict(devHasar=0.15, kutu=60.0),
        "dev18": dict(devHasar=0.18),
        "zorluk90": dict(zorluk=0.9),
        "zorluk90_kutu60": dict(zorluk=0.9, kutu=60.0),
        "dev15_d5pump2": dict(devHasar=0.15, dalga={"5": {"tur": {"Girlscout": 4, "Zgirl": 6, "cop": 6, "War": 6, "Parasite": 4, "Pump": 2}}}),
        "dev15_zorluk95": dict(devHasar=0.15, zorluk=0.95),
    }
    for ad in secim.split(","):
        dene(ad, n, **VAR[ad])
