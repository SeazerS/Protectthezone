import json, sys, copy
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\denge11")
import cfg_uret
tum = None
for carpan in (0.7, 1.0, 1.5, 2.2):
    c = cfg_uret.uret(degisim={"balta": {"menzil": 2.0, "carpan": carpan, "agirlara": True}, "ad_eki": f"+x{carpan}"}, politikalar=("baltaci",), oyuncular=("usta", "elit"))
    if tum is None: tum = c
    else: tum["varyantlar"] += c["varyantlar"]
# baltasiz referans
r = cfg_uret.uret(politikalar=("yok",), oyuncular=("usta", "elit"))
tum["varyantlar"] = r["varyantlar"] + tum["varyantlar"]
json.dump(tum, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
