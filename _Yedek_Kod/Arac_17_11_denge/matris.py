# dort seviye x dalga matrisi (oran = ikmal / can; yuksek = kolay): python matris.py
import adaylar as a
import butce2 as b

def yaz(baslik, tablo, harita):
    print(baslik)
    for sv in ("KOLAY", "ORTA", "ZOR", "KABUS"):
        r = b.hesapla(tablo, b.Z[sv], harita, False)
        oranlar = " ".join(f"{x['oran']:5.2f}" for x in r)
        canlar = " ".join(f"{x['can']:6.0f}" for x in r)
        print(f"  {sv:6s} oran {oranlar}  | can {canlar}")

yaz("Sehir YENI:", a.ADAYLAR["B"], "sehir")
yaz("Sehir ESKI:", b.SEHIR_ESKI, "sehir")
yaz("Karantina:", b.KARANTINA, "karantina")
