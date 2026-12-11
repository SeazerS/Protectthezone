# -*- coding: utf-8 -*-
# 05.12 fragman 13 (Ingilizce): Arac_03_12_fragman9\TanitimCek9.cs -> TanitimCek13.cs. Oyun artik -dil en ile Ingilizce; cekim betiginin
# kendi bastigi duyurular (sebeke coktu, dalga karti, yanki satirlari, bitis paneli) da Ingilizce olsun. python yama13.py
import io, os
burasi = os.path.dirname(os.path.abspath(__file__))
s = io.open(os.path.join(burasi, "..", "Arac_03_12_fragman9", "TanitimCek9.cs"), encoding="utf-8").read()


def degis(eski, yeni):
    global s
    if s.count(eski) != 1:
        raise SystemExit("bulunamadi (%d): %s" % (s.count(eski), eski[:90]))
    s = s.replace(eski, yeni)


degis("public static class TanitimCek9", "public static class TanitimCek13")
degis('gm.Hud.Duyur("UYARI", "ŞEBEKE ÇÖKTÜ", "Lambalar jeneratöre bağlı · karanlıkta fenerle ara", "", 3.2f, true);',
      'gm.Hud.Duyur("WARNING", "GRID DOWN", "The lights run on the generators · search the dark with your flashlight", "", 3.2f, true);')
degis('gm.Hud.Duyur("DALGA 1 / " + gm.Stages.Length, gm.Stages[0].asamaAdi, "", "<color=#6FE3FF>YANKI PROTOKOLÜ  ·  BU DALGA KAYDEDİLİYOR, SONRAKİNDE YANINDA</color>", 2.6f);',
      'gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 1, gm.Stages.Length), Dil.T(gm.Stages[0].asamaAdi), "", "<color=#6FE3FF>ECHO PROTOCOL  ·  RECORDING THIS WAVE  ·  AT YOUR SIDE NEXT WAVE</color>", 2.6f);')
degis('gm.Hud.Duyur("DALGA 2 / " + gm.Stages.Length, gm.Stages.Length > 1 ? gm.Stages[1].asamaAdi : "DALGA 2", "",\n                "<color=#6FE3FF>YANKI PROTOKOLÜ  ·  " + yp.SonOzet + "</color>", 2.4f);',
      'gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 2, gm.Stages.Length), gm.Stages.Length > 1 ? Dil.T(gm.Stages[1].asamaAdi) : "WAVE 2", "",\n                "<color=#6FE3FF>ECHO PROTOCOL  ·  " + yp.SonOzet + "</color>", 2.4f);')
degis('gm.Hud.Duyur("DALGA 1 / " + gm.Stages.Length, gm.Stages[0].asamaAdi, "",\n                "<color=#FF8A7A>YANKI PROTOKOLÜ  ·  KAYBETTİĞİN DENEME KIRMIZI YANKI OLARAK YANINDA  ·  0:09 KAYIT</color>", 2.2f);',
      'gm.Hud.Duyur(Dil.F("DALGA {0} / {1}", 1, gm.Stages.Length), Dil.T(gm.Stages[0].asamaAdi), "",\n                "<color=#FF8A7A>ECHO PROTOCOL  ·  YOUR LOST ATTEMPT FIGHTS BESIDE YOU AS A RED ECHO  ·  0:09 REC</color>", 2.2f);')
degis('BitisPaneli.Goster(gm, true, 5, 5, 312, 655, 14, "EN İYİ SÜRE", "10:55", false, 82, "YENİ RÜTBE: " + Rutbe.Ad(Rutbe.Simdiki));',
      'BitisPaneli.Goster(gm, true, 5, 5, 312, 655, 14, Dil.T("EN İYİ SÜRE"), "10:55", false, 82, Dil.F("YENİ RÜTBE: {0}", Rutbe.Ad(Rutbe.Simdiki)));')
io.open(os.path.join(burasi, "TanitimCek13.cs"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi TanitimCek13.cs", len(s))
