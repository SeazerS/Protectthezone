# -*- coding: utf-8 -*-
# 03.12: fragman_surum7.py (8. surum motoru) -> fragman_surum9.py; yollar fragman9'a, ffmpeg kalici yere. KURGU blogu ayri yamayla (yama9_kurgu.py).
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
kaynak = os.path.join(burasi, "..", "Arac_30_11_fragman7", "fragman_surum7.py")
hedef = os.path.join(burasi, "fragman_surum9.py")
s = io.open(kaynak, encoding="utf-8").read()


def degis(eski, yeni, say=1):
    global s
    n = s.count(eski)
    if n != say:
        raise SystemExit("bulunamadi (%d): %s" % (n, eski[:90]))
    s = s.replace(eski, yeni)


degis('FF = r"C:\\Users\\saban\\AppData\\Local\\Temp\\claude\\9a57fe988a82ea0e\\f28d9b7a-03aa-4d42-9d6e-42387737441c\\scratchpad\\vid\\imageio_ffmpeg\\binaries\\ffmpeg-win-x86_64-v9.0.2.exe"',
      'FF = r"E:\\ptz_tts\\ffmpeg\\ffmpeg.exe"                 # 03.12: kalici yer (eski oturumun gecici klasoru silinebilir)')
degis('OUT8 = r"E:\\ptz_out\\fragman8"\n', 'OUT8 = r"E:\\ptz_out\\fragman8"\nOUT9 = r"E:\\ptz_out\\fragman9"\n')
degis('KARE = os.path.join(OUT8, "fragman_kare7")', 'KARE = os.path.join(OUT9, "fragman_kare9")')
degis('ESKI_KARE = os.path.join(OUT7, "fragman_kare6")', 'ESKI_KARE = os.path.join(OUT8, "fragman_kare7")         # ornek: ustte 8. surum')
degis('L.save(os.path.join(OUT8, "kontak7.jpg"), quality=82)\n    print("kontak", os.path.join(OUT8, "kontak7.jpg"))',
      'L.save(os.path.join(OUT9, "kontak9.jpg"), quality=82)\n    print("kontak", os.path.join(OUT9, "kontak9.jpg"))')
degis('L.save(os.path.join(OUT8, "ornek7.jpg"), quality=88)\n    print("ornek", os.path.join(OUT8, "ornek7.jpg"))',
      'L.save(os.path.join(OUT9, "ornek9.jpg"), quality=88)\n    print("ornek", os.path.join(OUT9, "ornek9.jpg"))')
degis('sesyol = os.path.join(OUT8, "fragman7_ses.wav")', 'sesyol = os.path.join(OUT9, "fragman9_ses.wav")')
io.open(hedef, "w", encoding="utf-8", newline="\n").write(s)
print("yazildi", hedef)
