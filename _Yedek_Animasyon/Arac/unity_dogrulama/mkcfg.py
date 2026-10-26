"""Unity dogrulama isleri icin JSON uretir.  python mkcfg.py <cikti_json> <frames_dir>"""
import json
import sys

cfg_path, frames = sys.argv[1], sys.argv[2]
AK = "FPS-AK47"
PO = "Pompalı"
AKN = ["Game_engine/lowerarm_l.001/hand_l", "Game_engine/lowerarm_r.001/hand_r", "Silah/AK-47"]
PON = ["Game_engine/lowerarm_l.001/hand_l", "Game_engine/lowerarm_r.001/hand_r", "Pompalı"]

NEW = {
    "ak": (["NefesAl", "MermiDegistirme"],
           ["Assets/Animasyon/Ak-47/NefesAl_Dogal.anim", "Assets/Animasyon/Ak-47/MermiDegistirme_Gercekci.anim"]),
    "po": (["NefesAl", "AtesEt", "MermiDegistirme"],
           ["Assets/Animasyon/Pompalı/NefesAl_Dogal.anim", "Assets/Animasyon/Pompalı/AtesEt_Gercekci.anim",
            "Assets/Animasyon/Pompalı/MermiDegistirme_Gercekci.anim"]),
}


def job(id_, weapon, nodes, ov, events, duration, shots=(), fov=0):
    j = dict(id=id_, weapon=weapon, nodes=nodes, events=events, duration=duration, shots=list(shots),
             ovFrom=ov[0] if ov else [], ovTo=ov[1] if ov else [], startState="", fov=fov)
    return j


f = lambda sec: round(round(sec * 60) / 60.0, 5)   # 60 fps izgarasina oturt
jobs = []
for tag, ov in (("orig", None), ("new", "ak")):
    o = NEW["ak"] if ov else None
    jobs.append(job("ak_idle_" + tag, AK, AKN, o, [], 9.0, [f(2.0), f(4.0)]))
    # R'ye orijinal nefesin tepe anina yakin basilir (en kotu durum): 1.35 sn
    jobs.append(job("ak_reload_" + tag, AK, AKN, o, [dict(t=f(1.35), play="MermiDegistirme")], 4.6,
                    [f(1.30), f(1.35), f(1.40), f(1.60), f(1.95), f(2.20), f(2.55), f(2.85), f(3.05), f(3.40), f(3.60), f(3.90)]))
for tag, ov in (("orig", None), ("new", "po")):
    o = NEW["po"] if ov else None
    jobs.append(job("po_idle_" + tag, PO, PON, o, [], 9.0, [f(2.0), f(4.0)]))
    jobs.append(job("po_fire_" + tag, PO, PON, o, [dict(t=f(1.0), play="AtesEt")], 2.4,
                    [f(0.95), f(1.0), f(1.033), f(1.067), f(1.1), f(1.15), f(1.2), f(1.3), f(1.4), f(1.6), f(1.8)]))
    jobs.append(job("po_reload_" + tag, PO, PON, o, [dict(t=f(1.0), play="MermiDegistirme")], 4.6,
                    [f(1.0), f(1.3), f(1.6), f(1.9), f(2.2), f(2.5), f(2.8), f(3.1), f(3.4), f(3.7), f(3.9), f(4.1)]))

# Genis aci (FOV 85): kolun/sol elin tamami gorunsun
WIDE = [f(0.95), f(1.0), f(1.03), f(1.2), f(1.5), f(1.9), f(2.3), f(2.7), f(3.1), f(3.5), f(3.9), f(4.2)]
for tag, ov in (("orig", None), ("new", "po")):
    o = NEW["po"] if ov else None
    jobs.append(job("pow_reload_" + tag, PO, PON, o, [dict(t=f(1.0), play="MermiDegistirme")], 4.6, WIDE, fov=85))
    jobs.append(job("pow_fire_" + tag, PO, PON, o, [dict(t=f(1.0), play="AtesEt")], 2.0,
                    [f(0.95), f(1.0), f(1.05), f(1.1), f(1.2), f(1.4)], fov=85))
for tag, ov in (("orig", None), ("new", "ak")):
    o = NEW["ak"] if ov else None
    jobs.append(job("akw_reload_" + tag, AK, AKN, o, [dict(t=f(1.35), play="MermiDegistirme")], 4.6, WIDE, fov=85))

json.dump(dict(outDir=frames.replace("\\", "/"), width=800, height=450, jobs=jobs,
               scene="Assets/Scenes/SampleScene.unity"), open(cfg_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("isler:", [j["id"] for j in jobs])
