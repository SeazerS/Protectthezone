# balta poz tasarimi: kafanin ekrandaki yeri + derinlik + sap / agiz yonu -> kavrama noktasi (SilahKoku uzayi), bilek erisimi
# kamera dikey FOV 40, 16:9. Unity sol el: LookRotation(f, u) -> sag = u x f.
import math, sys
import numpy as np

TY = math.tan(math.radians(20.0))
TX = TY * 16 / 9
OMUZ = np.array([0.308, -0.114, 0.300])
KOL = 0.301 + 0.294
TUTUS_KONUM = np.array([-0.1051, -0.0428, -0.0152])
TUTUS_EULER = (27.1, 308.1, 73.2)
KAFA = np.array([0.0, 0.405, 0.045])
NOKTALAR = {"kafa": KAFA, "agiz": np.array([0, 0.38, 0.15]), "sakal": np.array([0, 0.295, 0.113]), "topuk": np.array([0, 0.472, 0.134]),
            "sirt": np.array([0, 0.412, -0.05]), "topuz": np.array([0, -0.11, -0.01])}


def norm(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


def look(f, u):
    f = norm(f)
    r = norm(np.cross(u, f))
    u2 = np.cross(f, r)
    return np.column_stack([r, u2, f])


def eul(x, y, z):
    # Unity Quaternion.Euler: z, sonra x, sonra y (dunya eksenleri) -> R = Ry Rx Rz
    x, y, z = map(math.radians, (x, y, z))
    Rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz


TUTUS_R = eul(*TUTUS_EULER)


def ekran(p):
    if p[2] < 0.03:
        return None
    return (0.5 + 0.5 * (p[0] / p[2]) / TX, 0.5 - 0.5 * (p[1] / p[2]) / TY)


def kavrama(sx, sy, z, sap, agiz):
    """kafa merkezi ekranda (sx, sy) ve z derinlikte -> kavrama noktasi"""
    R = look(agiz, sap)
    x = (sx - 0.5) * 2 * TX * z
    y = (0.5 - sy) * 2 * TY * z
    kafa = np.array([x, y, z])
    return kafa - R @ KAFA, R


def rapor(ad, t, grip, R):
    Rb = R @ TUTUS_R.T
    bilek = grip - Rb @ TUTUS_KONUM
    erisim = np.linalg.norm(bilek - OMUZ)
    s = [f"{ad:8s} t={t:5.3f} kavrama ({grip[0]:+.3f},{grip[1]:+.3f},{grip[2]:+.3f}) bilek erisim {erisim:.3f}{' UZAK' if erisim > KOL * 0.995 else ''}"]
    for k, p in NOKTALAR.items():
        e = ekran(grip + R @ p)
        s.append(f"{k}=" + (f"({e[0]:.2f},{e[1]:.2f})" if e else "arka"))
    eb = ekran(bilek)
    s.append("bilek=" + (f"({eb[0]:.2f},{eb[1]:.2f})" if eb else "arka"))
    print("  ".join(s))


def cs(v):
    return "new Vector3({:.3f}f, {:.3f}f, {:.3f}f)".format(*v)


if __name__ == "__main__":
    import json
    plan = json.load(open(sys.argv[1], encoding="utf-8-sig"))
    for iz, anahtarlar in plan.items():
        print("==", iz)
        satirlar = []
        for a in anahtarlar:
            if "kavrama" in a:
                grip = np.array(a["kavrama"], float)
                R = look(a["agiz"], a["sap"])
            else:
                grip, R = kavrama(a["ekran"][0], a["ekran"][1], a["z"], a["sap"], a["agiz"])
            rapor(iz, a["t"], grip, R)
            satirlar.append((a, grip))
        print("-- C#")
        for a, grip in satirlar:
            ek = []
            if a.get("sol", 0):
                ek.append(f"{a['sol']}f")
            dur = ", dur: true" if a.get("dur") else ""
            print(f"        new Anahtar({a['t']}f, {cs(grip)}, {cs(a['sap'])}, {cs(a['agiz'])}, {cs(a['dirsek'])}{dur}),")
