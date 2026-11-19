# aday Sehir tablolari: python adaylar.py [aday_adi] -> dort seviye x 6 dalga butce tablosu
import sys
import butce2 as b
W = b.W

ADAYLAR = {
 # 17.11 ilk taslak
 "A": [
  W([8,5,6,2,0,0], 1.10, .47, 3.4, 1, 14, 30, .90, 60),
  W([4,6,12,4,0,0], 1.18, .50, 3.0, 1, 17, 28, 1.00, 54),
  W([6,12,6,4,2,0], 1.26, .53, 4.2, 2, 19, 26, 1.10, 48),
  W([6,7,8,10,3,0], 1.32, .55, 3.8, 2, 21, 23, 1.25, 40),
  W([8,8,8,7,4,2], 1.40, .57, 3.8, 2, 21, 20, 1.45, 30),
  W([9,9,9,8,5,3], 1.48, .58, 3.4, 2, 23, 18, 1.60, 26, True, 0.8),
 ],
 # B: W2 polis 12 -> 10 (yelek etkisi), W4-W6 yumusatildi, kutu / bomba egri dusuk; bossOran 0.8
 "B": [
  W([8,5,6,2,0,0], 1.10, .47, 3.4, 1, 14, 30, .90, 60),
  W([4,8,10,4,0,0], 1.18, .50, 3.0, 1, 17, 28, 1.00, 54),
  W([6,12,6,4,2,0], 1.26, .53, 4.2, 2, 19, 26, 1.10, 48),
  W([6,7,8,10,3,0], 1.32, .55, 3.8, 2, 21, 24, 1.20, 42),
  W([8,8,8,7,4,2], 1.40, .57, 3.8, 2, 21, 21, 1.40, 32),
  W([9,9,9,8,5,3], 1.48, .58, 3.4, 2, 23, 18, 1.60, 26, True, 0.8),
 ],
}
KARANTINA_ORTA = b.KARANTINA

def karsilastir(ad):
    print("--- ORTA oran: Karantina | Sehir eski | Sehir", ad)
    k = b.hesapla(b.KARANTINA, b.Z["ORTA"], "karantina", False)
    e = b.hesapla(b.SEHIR_ESKI, b.Z["ORTA"], "sehir", False)
    y = b.hesapla(ADAYLAR[ad], b.Z["ORTA"], "sehir", False)
    for i in range(6):
        ks = f"{k[i]['oran']:5.2f} can {k[i]['can']:6.0f}" if i < len(k) else " " * 18
        print(f"  d{i+1}:  K {ks} | eski {e[i]['oran']:5.2f} can {e[i]['can']:6.0f} | yeni {y[i]['oran']:5.2f} can {y[i]['can']:6.0f}")

if __name__ == "__main__":
    ad = sys.argv[1] if len(sys.argv) > 1 else "A"
    for sv in ("KOLAY", "ORTA", "ZOR", "KABUS"):
        b.hesapla(ADAYLAR[ad], b.Z[sv], "sehir", True, f"SEHIR {ad} {sv}")
