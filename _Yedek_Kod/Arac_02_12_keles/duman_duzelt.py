# -*- coding: utf-8 -*-
# namlu alevi prefablarindaki "Duman" parcacigi doku sayfasi (UV modulu 2x2) acikti, doku (namlu_duman.png) ise tek bir yumusak bulut:
# her parcacik bulutun keskin kenarli bir ceyregini ciziyordu -> dumanlar KARE goruniyordu (bes silahta da). UV modulu kapatilir.
# python duman_duzelt.py <proje kok> [--geri]
import io, os, re, sys
kok = sys.argv[1]
geri = "--geri" in sys.argv
for ad in ["NamluAlevi", "NamluAlevi_Keles", "NamluAlevi_Magnum", "NamluAlevi_Pompali", "NamluAlevi_Sniper"]:
    p = os.path.join(kok, "Assets", "Resources", "Efektler", ad + ".prefab")
    s = io.open(p, "rb").read().decode("utf-8")
    bloklar = list(re.finditer(r"(?ms)^--- !u!(\d+) &(-?\d+).*?\n(.*?)(?=^--- |\Z)", s))
    goid = None
    for m in bloklar:
        if m.group(1) == "1" and re.search(r"(?m)^  m_Name: Duman\s*$", m.group(3)):
            goid = m.group(2)
    assert goid, ad + ": Duman yok"
    hedef = None
    for m in bloklar:
        if m.group(1) == "198" and ("m_GameObject: {fileID: %s}" % goid) in m.group(3):
            hedef = m
    assert hedef, ad + ": Duman parcacik sistemi yok"
    govde = hedef.group(3)
    eski, yeni = ("enabled: 0", "enabled: 1") if geri else ("enabled: 1", "enabled: 0")
    u = re.search(r"(  UVModule:\r?\n    serializedVersion: \d+\r?\n    )" + eski, govde)
    if not u:
        print("%-20s degismedi (zaten %s)" % (ad, yeni)); continue
    govde2 = govde[:u.start()] + u.group(1) + yeni + govde[u.end():]
    s = s[:hedef.start(3)] + govde2 + s[hedef.end(3):]
    io.open(p, "wb").write(s.encode("utf-8"))
    print("%-20s Duman UV sayfasi %s" % (ad, "acildi" if geri else "kapatildi"))
