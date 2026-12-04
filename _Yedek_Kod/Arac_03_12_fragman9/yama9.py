# -*- coding: utf-8 -*-
# 03.12 fragman 9: KelesTest.cs (TanitimCek8 + keles tetik duzenegi) -> TanitimCek9.cs; his9 modu eklenir.
# python yama9.py  (Arac_02_12_keles\KelesTest.cs'den yeniden uretir)
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
kaynak = os.path.join(burasi, "..", "Arac_02_12_keles", "KelesTest.cs")
hedef = os.path.join(burasi, "TanitimCek9.cs")
plan = os.path.join(burasi, "his9_plan.cs.txt")
s = io.open(kaynak, encoding="utf-8").read()


def degis(eski, yeni, say=1):
    global s
    n = s.count(eski)
    if n != say:
        raise SystemExit("bulunamadi (%d): %s" % (n, eski[:80]))
    s = s.replace(eski, yeni)


degis("public static class KelesTest", "public static class TanitimCek9")
degis('|| mod == "sniper8" || mod == "keles";', '|| mod == "sniper8" || mod == "keles" || mod == "his9";')
degis('if (mod == "keles" && oyunKuruldu) KelesKare();', 'if ((mod == "keles" || mod == "his9") && oyunKuruldu) KelesKare();')
degis('else if (mod == "keles") KelesPlani();', 'else if (mod == "keles") KelesPlani();\n        else if (mod == "his9") His9Plani();')
degis("if (oyunKuruldu) { BakisGuncelle(); SinemaGuncelle();", "if (oyunKuruldu) { RampaGuncelle(); BakisGuncelle(); SinemaGuncelle();")
# his9 plani dosyanin sonundaki kapanistan once
son = s.rstrip().rfind("}")
s = s[:son] + io.open(plan, encoding="utf-8").read() + "}\n"
io.open(hedef, "w", encoding="utf-8", newline="\n").write(s)
print("yazildi", hedef, len(s))
