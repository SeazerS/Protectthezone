# -*- coding: utf-8 -*-
# fragman_surumN.py'nin kesit listesini (render etmeden) cikarir: etiket, baslangic, sure, kaynak
import sys, io
yol = sys.argv[1]
src = open(yol, encoding="utf-8").read()
kes = src.index("# ------------------------------------------------------------------ kontak sayfasi")
sys.argv = [yol, "x.mp4", "-kontak"]
ns = {"__name__": "__zc__", "__file__": yol}
eski = sys.stdout
sys.stdout = io.StringIO()
try:
    exec(compile(src[:kes], yol, "exec"), ns)
finally:
    cikti = sys.stdout.getvalue()
    sys.stdout = eski
shots = ns["shots"]; FPS = ns["FPS"]
print("toplam %.2f sn, %d kesit" % (ns["sure_toplam"], len(shots)))
for sh in shots:
    k0 = sh["k0"] / FPS
    ad = sh.get("etiket", "") or sh["tip"]
    kay = ""
    if sh["tip"] == "video":
        import os
        kay = os.path.basename(str(sh["src"])) + " " + str(sh["bas"])
    elif sh["tip"] in ("kart", "holo"):
        kay = sh.get("metin", "") + (" / " + sh["ikinci"] if sh.get("ikinci") else "")
    elif sh["tip"] == "resim":
        import os
        kay = os.path.basename(sh["yol"])
    print("%7.2f %5.2f  %-6s %-16s %s" % (k0, sh["n"] / FPS, sh["tip"], ad, kay))
uy = [l for l in cikti.splitlines() if "UYARI" in l or "YOK" in l]
for l in uy:
    print(l)
