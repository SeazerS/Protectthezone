# -*- coding: utf-8 -*-
# 03.12: fragman_surum9.py'de 8. surumun kesit listesini ("# --- 0) studyo" .. 'SIYAH(0.6, "son")') kurgu9_blok.txt ile degistirir. Bir kez calisir.
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
yol = os.path.join(burasi, "fragman_surum9.py")
s = io.open(yol, encoding="utf-8").read()
bas_i = s.find("# --- 0) studyo\n")
son_m = 'SIYAH(0.6, "son")\n'
son_i = s.find(son_m)
if bas_i < 0 or son_i < 0 or son_i < bas_i:
    raise SystemExit("isaret yok (%d, %d): zaten yamanmis olabilir" % (bas_i, son_i))
blok = io.open(os.path.join(burasi, "kurgu9_blok.txt"), encoding="utf-8").read()
s = s[:bas_i] + blok + s[son_i + len(son_m):]
io.open(yol, "w", encoding="utf-8", newline="\n").write(s)
print("kurgu yamandi", len(blok), "karakter")
