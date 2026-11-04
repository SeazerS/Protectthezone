import os, sys, hashlib

# kopya ile gerçek Assets farkı (içerik MD5): yeni / değişen / kopyada olmayan
kopya, gercek = sys.argv[1], sys.argv[2]


def md5(p):
    h = hashlib.md5()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def tara(kok):
    d = {}
    for a, _, fs in os.walk(kok):
        for f in fs:
            p = os.path.join(a, f)
            d[os.path.relpath(p, kok)] = p
    return d

k, g = tara(kopya), tara(gercek)
yeni = sorted(set(k) - set(g))
yok = sorted(set(g) - set(k))
ortak = sorted(set(k) & set(g))
degisen = [r for r in ortak if os.path.getsize(k[r]) != os.path.getsize(g[r]) or md5(k[r]) != md5(g[r])]
print("YENI", len(yeni))
for r in yeni: print("  +", r)
print("DEGISEN", len(degisen))
for r in degisen: print("  *", r)
print("KOPYADA YOK", len(yok))
for r in yok[:30]: print("  -", r)
