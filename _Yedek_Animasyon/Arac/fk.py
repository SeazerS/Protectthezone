"""Prefab kemik hiyerarsisi + animasyon egrilerinden ileri kinematik (FK)."""
import math
import re
import numpy as np
import animlib as A
from animlib import hermite


def parse_prefab(path):
    text = open(path, "r", encoding="utf-8").read()
    docs = re.split(r"^--- !u!(\d+) &(-?\d+)", text, flags=re.M)
    gos, trs = {}, {}
    for i in range(1, len(docs), 3):
        typ, fid, body = int(docs[i]), docs[i + 1], docs[i + 2]
        if typ == 1:
            m = re.search(r"^  m_Name: (.*)$", body, re.M)
            gos[fid] = m.group(1).strip()
        elif typ == 4:
            def vec(name):
                m = re.search(r"^  %s: \{(.*)\}" % name, body, re.M)
                d = dict(p.split(": ") for p in m.group(1).split(", "))
                return [float(d[k]) for k in ("x", "y", "z", "w") if k in d]
            gm = re.search(r"^  m_GameObject: \{fileID: (-?\d+)\}", body, re.M)
            if gm is None or gm.group(1) not in gos:
                continue
            go = gm.group(1)
            father = re.search(r"^  m_Father: \{fileID: (-?\d+)\}", body, re.M).group(1)
            trs[fid] = dict(go=go, father=father, rot=vec("m_LocalRotation"),
                            pos=vec("m_LocalPosition"), scale=vec("m_LocalScale"))
    names = {fid: gos[t["go"]] for fid, t in trs.items()}
    root = [fid for fid, t in trs.items() if t["father"] == "0"][0]
    nodes = {}

    def path_of(fid):
        parts = []
        while fid != root and fid in trs:
            parts.append(names[fid])
            fid = trs[fid]["father"]
        return "/".join(reversed(parts))

    for fid, t in trs.items():
        p = path_of(fid)
        nodes[p] = dict(pos=np.array(t["pos"]), rot=np.array(t["rot"]), scale=np.array(t["scale"]),
                        parent=path_of(t["father"]) if t["father"] != root else ("" if t["father"] == root else None))
    nodes[""]["parent"] = None
    return nodes, names[root]


def quat_mat(q):
    x, y, z, w = q
    return np.array([
        [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
        [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
        [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def euler_mat(ex, ey, ez):
    ax, ay, az = [math.radians(v) for v in (ex, ey, ez)]
    cx, sx, cy, sy, cz, sz = math.cos(ax), math.sin(ax), math.cos(ay), math.sin(ay), math.cos(az), math.sin(az)
    rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    return ry @ rx @ rz  # Unity: Z, sonra X, sonra Y


def euler_from_mat(R, ref):
    """Unity (Z,X,Y sirali) euler: R = Ry Rx Rz. ref'e (orijinal euler) en yakin cozum."""
    R = np.asarray(R, float)
    n = np.cbrt(abs(np.linalg.det(R)))
    R = R / n
    sx = max(-1.0, min(1.0, -R[1, 2]))
    x = math.asin(sx)
    if abs(math.cos(x)) > 1e-6:
        y = math.atan2(R[0, 2], R[2, 2])
        z = math.atan2(R[1, 0], R[1, 1])
    else:  # gimbal
        y = math.atan2(-R[2, 0], R[0, 0])
        z = 0.0
    x, y, z = math.degrees(x), math.degrees(y), math.degrees(z)
    best = None
    for cand in ((x, y, z), (180.0 - x, y + 180.0, z + 180.0)):
        c = []
        for v, r in zip(cand, ref):
            c.append(v + 360.0 * round((r - v) / 360.0))
        d = sum(abs(a - b) for a, b in zip(c, ref))
        if best is None or d < best[0]:
            best = (d, c)
    return best[1]


def load_channels(anim_path):
    lines, _ = A.load(anim_path)
    s, e = A.find_section(lines, "m_EditorCurves")
    ch = {}
    for c in A.parse_curves(lines, s, e, scalar=True):
        if c["attribute"] and (c["attribute"].startswith("m_LocalPosition.") or
                               c["attribute"].startswith("localEulerAnglesRaw.")):
            ch[(c["path"], c["attribute"])] = c["keys"]
    stop = [float(l.split(":")[1]) for l in lines if l.strip().startswith("m_StopTime:")][0]
    return ch, stop


class Rig:
    def __init__(self, prefab, anim=None):
        self.nodes, self.root = parse_prefab(prefab)
        self.ch = {}
        if anim:
            self.ch, self.stop = load_channels(anim)
        self.cache = {}

    def local(self, path, t):
        n = self.nodes[path]
        pos = n["pos"].copy()
        for i, a in enumerate("xyz"):
            k = self.ch.get((path, "m_LocalPosition." + a))
            if k:
                pos[i] = hermite(k, t)
        e = [self.ch.get((path, "localEulerAnglesRaw." + a)) for a in "xyz"]
        if any(e):
            q = quat_mat(n["rot"])
            # varsayilan euler'i matristen cikarmak yerine: animasyonlu eksenler euler'den,
            # animasyonsuz eksen yoksa tum euler kanali olmali (bu projede uc eksen birlikte gelir)
            ev = [hermite(k, t) if k else 0.0 for k in e]
            R = euler_mat(*ev)
        else:
            R = quat_mat(n["rot"])
        M = np.eye(4)
        M[:3, :3] = R * n["scale"]
        M[:3, 3] = pos
        return M

    def world(self, path, t):
        key = (path, round(t, 6))
        if key in self.cache:
            return self.cache[key]
        n = self.nodes[path]
        L = self.local(path, t)
        W = L if n["parent"] is None else self.world(n["parent"], t) @ L
        self.cache[key] = W
        return W


def rel(rig, path, ref, t):
    """path dugumunun ref dugumunun yerel uzayindaki donusumu (4x4)."""
    return np.linalg.inv(rig.world(ref, t)) @ rig.world(path, t)
