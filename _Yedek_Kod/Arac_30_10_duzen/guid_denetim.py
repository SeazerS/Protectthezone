"""Metin olarak serilestirilmis varliklardaki (sahne, prefab, malzeme, asset...) guid referanslarinin hepsi bir .meta ile
eslesiyor mu? Kullanim: python guid_denetim.py <proje_koku> <cikti.txt>"""
import os, re, sys

kok, cikti = sys.argv[1], sys.argv[2]
A = os.path.join(kok, "Assets")
PK = os.path.join(kok, "Packages")
guidler = set()
ref_dosya = {}
METIN = (".unity", ".prefab", ".mat", ".asset", ".controller", ".anim", ".mask", ".overrideController", ".physicMaterial",
         ".lighting", ".mixer", ".flare", ".playable", ".cubemap", ".renderTexture", ".spriteatlas", ".terrainlayer", ".preset",
         ".inputactions", ".shadergraph", ".shadersubgraph", ".guiskin", ".fontsettings", ".signal", ".brush")
meta_re = re.compile(r"^guid: ([0-9a-f]{32})", re.M)
ref_re = re.compile(r"guid: ([0-9a-f]{32})")

for yol in (A, PK):
    for d, _, dosyalar in os.walk(yol):
        for f in dosyalar:
            if f.endswith(".meta"):
                try:
                    m = meta_re.search(open(os.path.join(d, f), encoding="utf-8", errors="ignore").read(2000))
                    if m:
                        guidler.add(m.group(1))
                except OSError:
                    pass
# paket onbellegi (Library/PackageCache) de guid saglar
pc = os.path.join(kok, "Library", "PackageCache")
if os.path.isdir(pc):
    for d, _, dosyalar in os.walk(pc):
        for f in dosyalar:
            if f.endswith(".meta"):
                try:
                    m = meta_re.search(open(os.path.join(d, f), encoding="utf-8", errors="ignore").read(2000))
                    if m:
                        guidler.add(m.group(1))
                except OSError:
                    pass

eksik = {}
toplam_dosya = 0
for d, _, dosyalar in os.walk(A):
    for f in dosyalar:
        if not f.endswith(METIN):
            continue
        yol = os.path.join(d, f)
        try:
            with open(yol, "rb") as fh:
                bas = fh.read(64)
                if not bas.startswith(b"%YAML"):
                    continue
                metin = bas.decode("utf-8", "ignore") + fh.read().decode("utf-8", "ignore")
        except OSError:
            continue
        toplam_dosya += 1
        for g in set(ref_re.findall(metin)):
            if g in guidler or g == "0" * 32 or g.startswith("0000000000000000"):
                continue
            eksik.setdefault(g, []).append(os.path.relpath(yol, kok).replace("\\", "/"))

satirlar = ["meta guid: %d, taranan metin varlik: %d, eksik guid: %d" % (len(guidler), toplam_dosya, len(eksik))]
for g, dosyalar in sorted(eksik.items(), key=lambda x: x[1][0]):
    satirlar.append("%s  <- %s%s" % (g, dosyalar[0], "  (+%d dosya daha)" % (len(dosyalar) - 1) if len(dosyalar) > 1 else ""))
open(cikti, "w", encoding="utf-8").write("\n".join(satirlar) + "\n")
print(satirlar[0])
