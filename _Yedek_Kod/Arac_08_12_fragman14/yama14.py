# -*- coding: utf-8 -*-
# 08.12 fragman 14: Arac_05_12_fragman13\TanitimCek13.cs -> TanitimCek14.cs (sinif adi). Yeni cekim modlari ek dosyadan
# (TanitimCek14_ek.cs) Run'in plan secimine eklenir. python yama14.py
import io, os
burasi = os.path.dirname(os.path.abspath(__file__))
s = io.open(os.path.join(burasi, "..", "Arac_05_12_fragman13", "TanitimCek13.cs"), encoding="utf-8").read()


def degis(eski, yeni):
    global s
    if s.count(eski) != 1:
        raise SystemExit("bulunamadi (%d): %s" % (s.count(eski), eski[:90]))
    s = s.replace(eski, yeni)


degis("public static class TanitimCek13", "public static partial class TanitimCek14")
ek = os.path.join(burasi, "TanitimCek14_ek.cs")
if os.path.exists(ek):
    # yeni modlar: sahne secimi + plan secimi
    degis('|| mod == "sinema8" || mod == "yanki8" || mod == "boss8" || mod == "his8" || mod == "sniper8" || mod == "keles" || mod == "his9";',
          '|| mod == "sinema8" || mod == "yanki8" || mod == "boss8" || mod == "his8" || mod == "sniper8" || mod == "keles" || mod == "his9"\n'
          '            || mod == "golge_fener" || mod == "bombaci_sersem" || mod == "incele14";')
    degis('string sahne = mod == "sehir6" || mod == "boss8" ? "Assets/Scenes/SampleScene.unity"',
          'string sahne = mod == "sehir6" || mod == "boss8" || mod == "golge_fener" || mod == "bombaci_sersem" || mod == "incele14" ? "Assets/Scenes/SampleScene.unity"')
    degis('        if (mod == "sehir5" || mod == "sehir6") Sehir5Plani();',
          '        if (mod == "sehir5" || mod == "sehir6") Sehir5Plani();\n'
          '        else if (mod == "golge_fener") GolgeFenerPlani();\n'
          '        else if (mod == "bombaci_sersem") BombaciSersemPlani();\n'
          '        else if (mod == "incele14") Incele14Plani();')
    s = s.rstrip() + "\n\n" + io.open(ek, encoding="utf-8").read()
io.open(os.path.join(burasi, "TanitimCek14.cs"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi TanitimCek14.cs", len(s))
