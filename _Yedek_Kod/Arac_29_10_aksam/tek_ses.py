# ses_uret.py'den tek bir sesi uretir (hepsini yeniden yazmadan). Kullanim: python tek_ses.py <ses_klasoru> <proje_kok>
import sys, os
sys.path.insert(0, sys.argv[1])
sys.argv = [sys.argv[0], sys.argv[2]]
import numpy as np
import ses_uret as s

s.yaz(s.ORTAK, 'silah_degistir', s.silah_degistir(320), 'Silah degistirme')
print(s.RAPOR)
