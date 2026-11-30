# -*- coding: utf-8 -*-
# fragman_surum5.py -> fragman_surum6.py: ~70 sn kisa surum (KURGU blogu kurgu6_blok.py), cikti / kare / ses adlari 6, ses kodu eksik etiketlere dayanikli
import os, sys
burasi = os.path.dirname(os.path.abspath(__file__))
s = open(os.path.join(burasi, "fragman_surum5.py"), "rb").read().decode("utf-8")
crlf = "\r\n" in s
s = s.replace("\r\n", "\n")


def d(eski, yeni):
    global s
    n = s.count(eski)
    if n != 1:
        raise SystemExit("sayi %d: %r" % (n, eski[:90]))
    s = s.replace(eski, yeni)


d('"""FRAGMAN 5. SURUM (26.11 aksam):', '"""FRAGMAN 6. SURUM (27.11): 5. surumun ~70 sn kisa hali (kullanici: "cok uzun geldi; kisa ve oz, etkisi yuksek, anlasilir;\n'
  'vurgu noktalarini unutma"). KURGU blogu kurgu6_blok.py\'den; render_surum6.ps1 -> masaustu Fragman_LinkedIn6.mp4.\nAsagisi 5. surumun aciklamasi:\n'
  'FRAGMAN 5. SURUM (26.11 aksam):')
d('KARE = os.path.join(OUT7, "fragman_kare5")', 'KARE = os.path.join(OUT7, "fragman_kare6")')
d('os.path.join(OUT7, "kontak5.jpg"), quality=82)', 'os.path.join(OUT7, "kontak6.jpg"), quality=82)')
d('print("kontak", os.path.join(OUT7, "kontak5.jpg"))', 'print("kontak", os.path.join(OUT7, "kontak6.jpg"))')
d('os.path.join(OUT7, "ornek5.jpg"), quality=88)', 'os.path.join(OUT7, "ornek6.jpg"), quality=88)')
d('print("ornek", os.path.join(OUT7, "ornek5.jpg"))', 'print("ornek", os.path.join(OUT7, "ornek6.jpg"))')
d('sesyol = os.path.join(OUT7, "fragman5_ses.wav")', 'sesyol = os.path.join(OUT7, "fragman6_ses.wav")')
d('ESKI_KARE = os.path.join(OUT6, "fragman_kare4")', 'ESKI_KARE = os.path.join(OUT7, "fragman_kare5")')
a = s.index("# ================================================================== KURGU")
b = s.index("# ------------------------------------------------------------------ yerlesim")
s = s[:a] + open(os.path.join(burasi, "kurgu6_blok.py"), encoding="utf-8").read().replace("\r\n", "\n").rstrip("\n") + "\n\n\n" + s[b:]
# ses: kisa surumde projektor / kam02 yok
d('for ad, tz, g in (("uzak_inleme_2", T["lamba"] + 0.3, 0.45), ("uzak_siren_1", T["projektor"] + 0.2, 0.3)):',
  'for ad, tz, g in [(a_, T[e_] + o_, g_) for a_, e_, o_, g_ in (("uzak_inleme_2", "lamba", 0.3, 0.45), ("uzak_siren_1", "projektor", 0.2, 0.3)) if e_ in T]:')
d('for ad in ("kam04", "kam02"):\n    sh = etiketler[ad]', 'for ad in [e for e in ("kam04", "kam02") if e in etiketler]:\n    sh = etiketler[ad]')
if crlf:
    s = s.replace("\n", "\r\n")
open(os.path.join(burasi, "fragman_surum6.py"), "wb").write(s.encode("utf-8"))
r = open(os.path.join(burasi, "render_surum5.ps1"), encoding="utf-8").read()
r = r.replace("Fragman 5. surum (Yanki merkezli, 110-140 sn)", "Fragman 6. surum (~70 sn kisa)").replace("Fragman_LinkedIn5.mp4", "Fragman_LinkedIn6.mp4")
r = r.replace("fragman_kare5", "fragman_kare6").replace("fragman_surum5.py", "fragman_surum6.py").replace("parca_$i.", "parca6_$i.").replace("parca_*.err", "parca6_*.err")
open(os.path.join(burasi, "render_surum6.ps1"), "w", encoding="utf-8").write(r)
print("tamam")
