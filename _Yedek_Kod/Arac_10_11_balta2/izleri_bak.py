# BaltaKollari.cs'teki anahtarlari okuyup yeni kafa geometrisiyle her anahtar arasini ornekler: kameraya cok yakin (z<0.12) ve
# ekranda gorunen nokta var mi, kafa nerede. Kullanim: python izleri_bak.py <BaltaKollari.cs>
import re, sys, math
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\balta")
import poz2 as pz

kod = open(sys.argv[1], encoding="utf-8").read()
v3 = r"new Vector3\(([-\d.]+)f, ([-\d.]+)f, ([-\d.]+)f\)"
bosta = re.search(r"Anahtar Bosta = new Anahtar\(0f, " + v3 + ", " + v3 + ", " + v3, kod)
B = [np.array([float(bosta.group(i)) for i in (k, k + 1, k + 2)]) for k in (1, 4, 7)]


def izler():
    for ad in ("Sagdan", "Soldan", "Ustten", "Sekme"):
        blok = re.search(r"Anahtar\[\] " + ad + r" =\s*\{(.*?)\};", kod, re.S).group(1)
        anahtar = []
        for satir in blok.splitlines():
            s = satir.strip()
            if s.startswith("Bosta,"):
                anahtar.append((0.0, *B))
                continue
            m = re.match(r"new Anahtar\(([\d.]+)f, Bosta\.konum", s)
            if m:
                anahtar.append((float(m.group(1)), *B))
                continue
            m = re.match(r"new Anahtar\(([\d.]+)f, " + v3 + ", " + v3 + ", " + v3, s)
            if m:
                g = [float(x) for x in m.groups()]
                anahtar.append((g[0], np.array(g[1:4]), np.array(g[4:7]), np.array(g[7:10])))
        yield ad, anahtar


for ad, an in izler():
    print("==", ad)
    for (t0, k0, s0, a0), (t1, k1, s1, a1) in zip(an[:-1], an[1:]):
        for u in (0.0, 0.5):
            t = t0 + (t1 - t0) * u
            k = k0 + (k1 - k0) * u
            s = s0 / np.linalg.norm(s0) * (1 - u) + s1 / np.linalg.norm(s1) * u
            a = a0 / np.linalg.norm(a0) * (1 - u) + a1 / np.linalg.norm(a1) * u
            R = pz.look(a, s)
            yakin = []
            for nad, p in pz.NOKTALAR.items():
                w = k + R @ p
                e = pz.ekran(w)
                if w[2] < 0.12 and (e is None or (-0.2 < e[0] < 1.2 and -0.2 < e[1] < 1.2)):
                    yakin.append(f"{nad}(z={w[2]:.2f})")
            kf = pz.ekran(k + R @ pz.NOKTALAR["kafa"])
            ou = pz.ekran(k + R @ pz.NOKTALAR["onUc"])
            print(f"  t={t:.3f} kafa {'(%.2f,%.2f)' % kf if kf else 'arka'} onUc {'(%.2f,%.2f)' % ou if ou else 'arka'} {'YAKIN: ' + ' '.join(yakin) if yakin else ''}")
