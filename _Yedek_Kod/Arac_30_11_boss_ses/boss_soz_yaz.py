# -*- coding: utf-8 -*-
# bossun ekrandaki sozunu (BossZombi.soz, enes_baba.prefab) degistirir; Unity YAML cift tirnak kacislari (\xHH / \uHHHH) ile, BOM / satir sonu korunur.
# python boss_soz_yaz.py "IŞIKLARI BEN SÖNDÜRDÜM... SIRA SENDE."
import io, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import PROJE
P = os.path.join(PROJE, "Assets", "Prefab", "Zombies", "enes_baba.prefab")
metin = sys.argv[1]


def yaml_kacis(s):
    out = []
    for c in s:
        o = ord(c)
        if c == '"': out.append('\\"')
        elif c == "\\": out.append("\\\\")
        elif o < 128: out.append(c)
        elif o < 256: out.append("\\x%02X" % o)
        else: out.append("\\u%04X" % o)
    return '"' + "".join(out) + '"'


raw = io.open(P, "rb").read()
bom = raw.startswith(b"\xef\xbb\xbf")
crlf = b"\r\n" in raw
s = raw.decode("utf-8-sig")
satirlar = s.split("\n")
n = 0
for i, l in enumerate(satirlar):
    if l.strip().startswith("soz: "):
        bosluk = l[: len(l) - len(l.lstrip())]
        satirlar[i] = bosluk + "soz: " + yaml_kacis(metin) + ("\r" if l.endswith("\r") else "")
        n += 1
assert n == 1, n
s2 = "\n".join(satirlar)
io.open(P, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s2.encode("utf-8"))
print("prefab soz:", yaml_kacis(metin), "crlf", crlf)
