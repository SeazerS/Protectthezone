import json, sys
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\denge11")
import cfg_uret
ETKI = dict(Girlscout=1.0, Zgirl=1.0, cop=1.0, War=1.0, Parasite=1.0, Pump=0.6, Boss=0.6)
ZB = {"KOLAY": 1.25, "ORTA": 1.0, "ZOR": 0.85}
tum = cfg_uret.uret(politikalar=("yok",), oyuncular=("iyi", "usta", "elit"))
for pol in ("karma", "baltaci", "sadece"):
    c = cfg_uret.uret(degisim={"balta": {"menzil": 2.0, "agirlara": True}, "zombi_etki": ETKI, "zorluk_balta": ZB, "ad_eki": "+son"},
                      politikalar=(pol,), oyuncular=("iyi", "usta", "elit"))
    tum["varyantlar"] += c["varyantlar"]
json.dump(tum, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
