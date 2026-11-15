# sahne dosyasinda GameManager.Stages dizisini verilen guid'lerle degistirir (Unity acikken Uygula yerine metin yamasi)
# kullanim: stages_yama.py <sahne.unity> <guid1> <guid2> ...
import sys, io, re
yol = sys.argv[1]; guidler = sys.argv[2:]
t = io.open(yol, encoding="utf-8").read()
m = re.search(r"^  Stages:\n((?:  - \{fileID: 11400000, guid: [0-9a-f]+, type: 2\}\n)+)", t, flags=re.M)
if not m:
    print("Stages dizisi bulunamadi"); sys.exit(2)
yeni = "  Stages:\n" + "".join("  - {fileID: 11400000, guid: %s, type: 2}\n" % g for g in guidler)
t = t[:m.start()] + yeni + t[m.end():]
io.open(yol, "w", encoding="utf-8", newline="").write(t)
print(yol.split("\\")[-1], "Stages:", len(guidler), "oge (eski", m.group(1).count("\n"), ")")
