# -*- coding: utf-8 -*-
# SesKutuphanesi.asset'e 02.12 keles alanlarini yazar (sekme dizisinin hemen ardina; alanlar zaten varsa dokunmaz). python kutuphane_yaz.py <proje kok>
import io, os, re, sys
kok = sys.argv[1]
p = os.path.join(kok, "Assets", "Resources", "SesKutuphanesi.asset")
raw = io.open(p, "rb").read()
s = raw.decode("utf-8")
nl = "\r\n" if "\r\n" in s else "\n"
if "kelesMekanik:" in s:
    print("zaten var"); sys.exit(0)
u = os.path.join(kok, "Assets", "Audio", "Uretilen")
def g(ad):
    t = io.open(os.path.join(u, ad + ".wav.meta"), encoding="utf-8").read()
    return re.search(r"guid: ([0-9a-f]{32})", t).group(1)
def ref(ad): return "{fileID: 8300000, guid: %s, type: 3}" % g(ad)
satirlar = ["  kelesMekanik:"] + ["  - " + ref("keles_mekanik_%d" % i) for i in (1, 2, 3)]
satirlar += ["  kelesGovde: " + ref("keles_govde")]
satirlar += ["  kelesKuyruk:"] + ["  - " + ref("keles_kuyruk_%d" % i) for i in (1, 2)]
satirlar += ["  kovanDusme:"] + ["  - " + ref("kovan_%d" % i) for i in (1, 2, 3, 4)]
m = re.search(r"(  sekme:\r?\n(?:  - \{[^\n]*\}\r?\n)+)", s)
assert m, "sekme dizisi bulunamadi"
s = s[:m.end()] + nl.join(satirlar) + nl + s[m.end():]
io.open(p, "wb").write(s.encode("utf-8"))
print("yazildi:", len(satirlar), "satir")
