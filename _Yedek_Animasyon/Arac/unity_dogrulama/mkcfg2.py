"""Gercek (kurulu) controller'larla uc-uca dogrulama isleri.  python mkcfg2.py <json> <frames_dir>"""
import json
import sys

cfg_path, frames = sys.argv[1], sys.argv[2]
AK, PO = "FPS-AK47", "Pompalı"
AKN = ["Game_engine/lowerarm_l.001/hand_l", "Game_engine/lowerarm_r.001/hand_r", "Silah/AK-47"]
PON = ["Game_engine/lowerarm_l.001/hand_l", "Game_engine/lowerarm_r.001/hand_r", "Pompalı"]
f = lambda s: round(round(s * 60) / 60.0, 5)


def job(id_, weapon, nodes, events, duration, shots=()):
    return dict(id=id_, weapon=weapon, nodes=nodes, events=events, duration=duration, shots=list(shots),
                ovFrom=[], ovTo=[], startState="", fov=0)


jobs = [
    job("ak_idle_wired", AK, AKN, [], 9.0),
    job("ak_reload_wired", AK, AKN, [dict(t=f(1.35), play="MermiDegistirme")], 4.6),
    job("po_idle_wired", PO, PON, [], 9.0),
    job("po_fire_wired", PO, PON, [dict(t=f(1.0), play="AtesEt")], 2.4),
    job("po_reload_wired", PO, PON, [dict(t=f(1.0), play="MermiDegistirme")], 4.6),
    # oyuna benzer dizi: art arda iki atis (0.6 sn arayla), sonra sarjor, sonra bosta
    job("po_seq_wired", PO, PON, [dict(t=f(1.0), play="AtesEt"), dict(t=f(1.6), play="AtesEt"), dict(t=f(2.5), play="MermiDegistirme")], 8.0),
    job("ak_seq_wired", AK, AKN, [dict(t=f(1.0), play="MermiDegistirme"), dict(t=f(4.0), play="MermiDegistirme")], 8.0),
]
json.dump(dict(outDir=frames.replace("\\", "/"), width=640, height=360, jobs=jobs, scene="Assets/Scenes/SampleScene.unity"),
          open(cfg_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print([j["id"] for j in jobs])
