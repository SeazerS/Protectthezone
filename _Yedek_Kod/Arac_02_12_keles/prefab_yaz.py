# -*- coding: utf-8 -*-
# FPS-AK47.prefab: keles his degerleri (tepme: gorsel tepme + FOV / konum vurusu; vurus: zombi savrulmasi). Nisan kalkisi (dikey / yatay /
# toparlanma) DEGISMEZ: denge ayni. Eski degerler Arac_02_12_keles\prefab_once.txt'ye yazilir. python prefab_yaz.py <proje kok> [--geri]
import io, os, re, sys

kok = sys.argv[1]
geri = "--geri" in sys.argv
p = os.path.join(kok, "Assets", "Prefab", "Weapons", "FPS-AK47.prefab")
YENI = {
    "tepme": {"darbe": "0.14", "fovVurus": "0.15", "konumVurus": "0.006", "geri": "0.021", "aci": "1.3", "yanAci": "0.25", "yatma": "0.5",
              "birikimGeri": "0.024", "birikimAci": "1.9"},
    "vurus": {"kafaSavrulma": "11", "olumItmesi": "0.4", "olumSavrulma": "15", "isaretAgirligi": "0.3"},
}
ONCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "prefab_once.txt")
raw = io.open(p, "rb").read()
s = raw.decode("utf-8")
nl = "\r\n" if "\r\n" in s else "\n"
satirlar = s.split(nl)

if geri:
    eski = dict(l.split("=", 1) for l in io.open(ONCE, encoding="utf-8").read().split("\n") if "=" in l)
    YENI = {}
    for k, v in eski.items():
        blok, alan = k.split(".")
        YENI.setdefault(blok, {})[alan] = v

once = {}
blok = None
for i, l in enumerate(satirlar):
    m = re.match(r"^  (\w+):\s*$", l)
    if m:
        blok = m.group(1) if m.group(1) in YENI else None
        continue
    if not l.startswith("    "):
        if re.match(r"^  \S", l):
            blok = None
        continue
    if blok is None:
        continue
    m = re.match(r"^    (\w+): (.*)$", l)
    if m and m.group(1) in YENI[blok]:
        once[blok + "." + m.group(1)] = m.group(2)
        satirlar[i] = "    %s: %s" % (m.group(1), YENI[blok][m.group(1)])

eksik = [b + "." + a for b in YENI for a in YENI[b] if b + "." + a not in once]
assert not eksik, eksik
if not geri and not os.path.exists(ONCE):
    io.open(ONCE, "w", encoding="utf-8").write("\n".join("%s=%s" % kv for kv in once.items()))
io.open(p, "wb").write(nl.join(satirlar).encode("utf-8"))
for k, v in once.items():
    b, a = k.split(".")
    print("%-24s %s -> %s" % (k, v, YENI[b][a]))
