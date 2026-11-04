# govde uzayindaki olcumleri prefab KOK uzayina (metrik, kamera hizali: +Z ileri, +Y yukari, +X sag) cevirir
import json, os, sys, numpy as np

K = sys.argv[1]
J = json.load(open(os.path.join(K, "cerceve.json"), encoding="utf-8-sig"))
out = {}


def M(l): return np.array(l, dtype=float).reshape(4, 4)
def P(m, p): return (m @ np.array([*p, 1.0]))[:3]
def D(m, v): v3 = m[:3, :3] @ np.array(v); return v3 / np.linalg.norm(v3)


def obj_oku(ad):
    vs = []
    for s in open(os.path.join(K, ad), encoding="utf-8"):
        if s.startswith("v "): vs.append([float(x) for x in s.split()[1:4]])
    return np.array(vs)


for ad, s in J.items():
    R = M(s["govdeKokeGore"])   # govde -> kok
    o = {"noktalar": {}, "dugumler": {}, "eski": {}}
    for k, b in s["kemikler"].items():
        o["noktalar"][k] = {"p": P(R, b["p"]).round(5).tolist(), "ileri": D(R, b["ileri"]).round(4).tolist(), "yukari": D(R, b["yukari"]).round(4).tolist(), "sag": D(R, b["sag"]).round(4).tolist()}
    if "namluEfekti" in s: o["noktalar"]["namluEfekti"] = {"p": P(R, s["namluEfekti"]).round(5).tolist()}
    o["kokIleri"] = D(R, s["kokIleri"]).round(4).tolist(); o["kokYukari"] = D(R, s["kokYukari"]).round(4).tolist()
    for py, p in s["parcalar"].items():
        N = R @ M(p["govdeyeGore"])   # dugum -> kok
        o["dugumler"][py] = {"kokeGore": N.round(7).tolist()}
        if "obj" in p:
            V = obj_oku(p["obj"])
            Vk = (R[:3, :3] @ V.T).T + R[:3, 3]
            o["eski"][py] = {"min": Vk.min(0).round(4).tolist(), "max": Vk.max(0).round(4).tolist(), "merkez": Vk.mean(0).round(4).tolist(), "v": len(V)}
    out[ad] = o
    print("=" * 20, ad)
    for k in ("hand_r", "hand_l", "index_03_r", "thumb_03_r", "middle_03_l", "index_03_l", "namluEfekti"):
        if k in o["noktalar"]: print(f"  {k:14s} {o['noktalar'][k]['p']}" + (f"  ileri {o['noktalar'][k]['ileri']} yukari {o['noktalar'][k]['yukari']}" if 'ileri' in o['noktalar'][k] else ""))
    for py, e in o["eski"].items():
        print(f"  eski {py.split('/')[-1]:22s} min {e['min']} max {e['max']}")
    print("  kokIleri", o["kokIleri"], "kokYukari", o["kokYukari"])
json.dump(out, open(os.path.join(K, "spec.json"), "w", encoding="utf-8"), indent=1)
print("yazildi spec.json")
