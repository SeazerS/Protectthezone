import json, sys
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\denge11")
import cfg_uret
cfg = cfg_uret.uret(degisim={"balta": {"menzil": 2.0}, "ad_eki": "+m2"}, politikalar=("karma", "baltaci", "sadece"), oyuncular=("orta", "iyi", "elit"))
json.dump(cfg, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
