# -*- coding: utf-8 -*-
# 03.12: 12. surumun birebir Ingilizce metinli kopyasi (itch.io / YouTube icin). Once surum12_yap.py calisir (fragman_surum12.py taze),
# sonra yalniz ekrandaki yazilar ve cikti yollari degisir -> fragman_surum12en.py. Kurgu, ses, sureler 12 ile ayni.
# Oyunun kendi arayuz yazilari (SEBEKE COKTU uyarisi, CELLAT karti, YANKI etiketleri, HUD) cekime gomulu, Turkce kalir.
# 04.12: boss sozu de Ingilizce (Arac_04_12_boss_ses_en; oyunun Resources\BossGirisi sozu Turkce kalir).
import os, io, subprocess, sys
burasi = os.path.dirname(os.path.abspath(__file__))
subprocess.run([sys.executable, os.path.join(burasi, "surum12_yap.py")], check=True)
s = io.open(os.path.join(burasi, "fragman_surum12.py"), encoding="utf-8").read()


def degis(eski, yeni, say=1):
    global s
    n = s.count(eski)
    if n != say:
        raise SystemExit("bulunamadi (%d): %s" % (n, eski[:100]))
    s = s.replace(eski, yeni)


# cikti yollari (ornek: ustte Turkce 12, altta Ingilizce)
degis('KARE = os.path.join(OUT9, "fragman_kare12")', 'KARE = os.path.join(OUT9, "fragman_kare12en")')
degis('ESKI_KARE = os.path.join(OUT9, "fragman_kare11")', 'ESKI_KARE = os.path.join(OUT9, "fragman_kare12")')
degis('os.path.join(OUT9, "kontak12.jpg")', 'os.path.join(OUT9, "kontak12en.jpg")', 2)
degis('os.path.join(OUT9, "ornek12.jpg")', 'os.path.join(OUT9, "ornek12en.jpg")', 2)
degis('sesyol = os.path.join(OUT9, "fragman12_ses.wav")', 'sesyol = os.path.join(OUT9, "fragman12en_ses.wav")')
degis('os.path.join(OUT9, "etiket12.txt")', 'os.path.join(OUT9, "etiket12en.txt")')

# boss sozu Ingilizce: "Quarantine is over... The execution begins." (ayni canavar zinciri, 2. cumle Turkcedeki gibi ~1.3 sn'de)
degis('BOSS_SES = os.path.join(P, "Assets", "Resources", "BossGirisi")',
      'BOSS_SES = os.path.join(P, "Assets", "Resources", "BossGirisi")\nBOSS_SOZ_EN = os.path.join(OUT9, "boss_en")         # Ingilizce soz (oyununki Turkce)')
degis('open(os.path.join(BOSS_SES, "boss_soz_zarf.txt"))', 'open(os.path.join(BOSS_SOZ_EN, "boss_soz_en_zarf.txt"))')
degis('wav(os.path.join(BOSS_SES, "boss_soz.wav"))', 'wav(os.path.join(BOSS_SOZ_EN, "boss_soz_en.wav"))')

# kayit / oynatma / geri sarma ust yazisi
degis('"KAYIT", f1,', '"REC", f1,')
degis('"DALGA 1", f2,', '"WAVE 1", f2,')
degis('"OYNAT", f1,', '"PLAY", f1,')
degis('"DALGA 1 KAYDI  ·  YANKI"', '"WAVE 1 REPLAY  ·  ECHO"')
degis('"GERİ SAR"', '"REWIND"')
# bolunmus ekran etiketleri
degis('"DALGA 1  ·  SEN"', '"WAVE 1  ·  YOU"')
degis('"DALGA 2  ·  YANKIN"', '"WAVE 2  ·  YOUR ECHO"')
# baslik slogani (oyun adi zaten Ingilizce)
degis('"BÖLGEYİ KORU."', '"HOLD THE ZONE."')
# kartlar
degis('HOLO("YANKI PROTOKOLÜ", 1.8, "TEK BAŞINA DEĞİLSİN.",', 'HOLO("ECHO PROTOCOL", 1.8, "YOU ARE NOT ALONE.",')
degis('KART("SON MERMİ.",', 'KART("LAST BULLET.",')
# alt yazilar (zamanlar ve renkler ayni; Yanki = ECHO)
ALT = [
    ('("KARANTİNA BÖLGESİ  ·  03:14", 0.35, SOLUK)', '("QUARANTINE ZONE  ·  03:14", 0.35, SOLUK)'),
    ('("SON JENERATÖRÜ", 0.15, BEYAZ), ("KORU.", 0.55, AMBER)', '("PROTECT THE", 0.15, BEYAZ), ("LAST GENERATOR.", 0.55, AMBER)'),
    ('("HER HAMLEN", 0.3, BEYAZ), ("KAYDEDİLİR.", 0.85, KIRMIZI)', '("EVERY MOVE", 0.3, BEYAZ), ("IS RECORDED.", 0.85, KIRMIZI)'),
    ('("SONRAKİ DALGADA", 0.45, BEYAZ), ("YANINDA SAVAŞIR.", 1.0, MAVI)', '("NEXT WAVE,", 0.45, BEYAZ), ("IT FIGHTS BESIDE YOU.", 1.0, MAVI)'),
    ('("YAKININDA SAVAŞ:", 0.15, BEYAZ), ("YANKIN DAHA SERT VURUR.", 0.5, MAVI)', '("STAY CLOSE:", 0.15, BEYAZ), ("YOUR ECHO HITS HARDER.", 0.5, MAVI)'),
    ('("KAYBETTİĞİN DENEME BİLE", 0.3, BEYAZ), ("GERİ DÖNER.", 0.95, KIRMIZI)', '("EVEN YOUR FAILED RUNS", 0.3, BEYAZ), ("COME BACK.", 0.95, KIRMIZI)'),
    ('("HER SİLAHIN", 0.2, BEYAZ), ("KENDİ HİSSİ VAR.", 0.6, AMBER)', '("EVERY WEAPON", 0.2, BEYAZ), ("HAS ITS OWN FEEL.", 0.6, AMBER)'),
    ('("SAĞ TIK:", 1.0, BEYAZ), ("AĞIR DARBE.", 1.3, AMBER)', '("RIGHT CLICK:", 1.0, BEYAZ), ("HEAVY STRIKE.", 1.3, AMBER)'),
    ('("VARİLİ VUR,", 0.2, BEYAZ), ("HEPSİNİ AL.", 1.2, AMBER)', '("SHOOT THE BARREL,", 0.2, BEYAZ), ("TAKE THEM ALL.", 1.2, AMBER)'),
    ('("BOMBAYI PİŞİR,", 0.15, BEYAZ), ("HAVADA PATLAT.", 1.1, AMBER)', '("COOK THE GRENADE,", 0.15, BEYAZ), ("DETONATE MID-AIR.", 1.1, AMBER)'),
    ('("DÖRT ZORLUK.", 0.2, BEYAZ), ("KÂBUS SENİ BEKLİYOR.", 0.7, KIRMIZI)', '("FOUR DIFFICULTIES.", 0.2, BEYAZ), ("NIGHTMARE AWAITS.", 0.7, KIRMIZI)'),
    ('("BÖLÜM 2:", 0.35, BEYAZ), ("ŞEHİR MERKEZİ.", 0.75, AMBER)', '("CHAPTER 2:", 0.35, BEYAZ), ("DOWNTOWN.", 0.75, AMBER)'),
    ('("KARANTİNA BİTTİ...", 0.36, BEYAZ), ("İNFAZ BAŞLIYOR.", 1.6, KIRMIZI)', '("QUARANTINE IS OVER...", 0.36, BEYAZ), ("THE EXECUTION BEGINS.", 1.45, KIRMIZI)'),   # Ingilizce sozun 2. cumlesi 1.47'de
    ('("TAKVİYE YOK.", 0.3, BEYAZ), ("YANKIN VAR.", 0.9, MAVI)', '("NO BACKUP.", 0.3, BEYAZ), ("ONLY YOUR ECHO.", 0.9, MAVI)'),
    ('("ONLAR DURMUYOR.", 0.2, BEYAZ)', '("THEY NEVER STOP.", 0.2, BEYAZ)'),
]
for eski, yeni in ALT:
    degis(eski, yeni)
# denetim: kesit listesinde Turkce harfli yazi kalmasin
_kurgu = s[s.find("# --- 1) giris"):s.find("# ================================================================== SES")]
_kalan = [l.strip() for l in _kurgu.splitlines() if not l.lstrip().startswith("#") and any(c in l for c in "ÇĞİÖŞÜçğıöşüÂâ")]
if _kalan:
    raise SystemExit("Turkce yazi kaldi:\n  " + "\n  ".join(_kalan))
io.open(os.path.join(burasi, "fragman_surum12en.py"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi fragman_surum12en.py", len(s))
