"""UI render is listesi.  python mkui.py <json> <cikti_dir> [applyMethod]"""
import json
import sys

cfg_path, outdir = sys.argv[1], sys.argv[2]
apply = sys.argv[3] if len(sys.argv) > 3 else ""
HUD = ["Ammo", "Panel", "AttackBar", "EnemyCountSp", "Crosshair", "Hud"]
texts = [
    dict(path="Panel/Kalan_Mermi", text="24"), dict(path="Panel/Toplam_Mermi", text="120"),
    dict(path="Hud/Health_Panel/Health_Counter", text="100"), dict(path="Hud/Bomb_Panel/Bomb_Counter", text="3"),
    dict(path="EnemyCountSp/EnemyCounter", text="17"), dict(path="EnemyCountSp/Stage", text="2"),
]
fills = [dict(path="AttackBar/Front", value=0.62)]


def st(id_, extra, **kw):
    d = dict(id=id_, on=HUD + extra, off=[], texts=texts, fills=fills, runtimeHud=False, announce="", bossFill=0.0, hover=0, plane=0.3, near=0.05, hideWeapon=False)
    d.update(kw)
    return d


def stats(panel, kills, sure):
    return texts + [dict(path=panel + "/EnemyDeathCounter", text="<color=#8E9BA9>ÖLDÜRÜLEN DÜŞMAN</color><pos=330><color=#EAF0F5><b>%s</b></color>" % kills),
                    dict(path=panel + "/Time", text="<color=#8E9BA9>SÜRE</color><pos=330><color=#EAF0F5><b>%s</b></color>" % sure)]


low = [dict(path="Panel/Kalan_Mermi", text="7"), dict(path="Panel/Toplam_Mermi", text="0"),
       dict(path="Hud/Health_Panel/Health_Counter", text="0"), dict(path="Hud/Bomb_Panel/Bomb_Counter", text="12"),
       dict(path="EnemyCountSp/EnemyCounter", text="143"), dict(path="EnemyCountSp/Stage", text="5 / 5")]
states = [
    st("hud", []),
    st("hud_low", [], texts=low, fills=[dict(path="AttackBar/Front", value=0.18)]),
    st("pause", ["Pause"]),
    st("settings", ["Pause", "Settings"]),
    st("gameover", ["GameOver"], texts=stats("GameOver", 256, "04:37")),
    st("win", ["Win"], texts=stats("Win", 410, "12:05")),
    st("hud_runtime", [], runtimeHud=True, announce="DALGA 2", bossFill=0.6),
]
json.dump(dict(outDir=outdir.replace("\\", "/"), width=1920, height=1080, scene="Assets/Scenes/SampleScene.unity",
               weapon="FPS-AK47", dump=True, states=states, applyMethod=apply), open(cfg_path, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("durumlar:", [s["id"] for s in states])
