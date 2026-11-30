# Toplu metin yamasi: yama dosyasi bloklari
#   @@@ <dosya yolu>
#   <<<
#   eski metin (birebir, tek eslesme sart)
#   ===
#   yeni metin
#   >>>
# Kodlama korunur (BOM varsa BOM'la yazilir), satir sonu CRLF ise eski/yeni CRLF'e cevrilir.
import io, sys, re

def oku(yol):
    ham = io.open(yol, "rb").read()
    bom = ham.startswith(b"\xef\xbb\xbf")
    t = ham.decode("utf-8-sig")
    return t, bom

def yaz(yol, t, bom):
    io.open(yol, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)

yama = io.open(sys.argv[1], encoding="utf-8").read()
bloklar = re.findall(r"@@@ (.+?)\n<<<\n(.*?)\n===\n(.*?)\n?>>>", yama, re.S)
hata = 0
dosyalar = {}
for yol, eski, yeni in bloklar:
    yol = yol.strip()
    if yol not in dosyalar:
        dosyalar[yol] = list(oku(yol))
    t = dosyalar[yol][0]
    # karışık dosyada çoğunluk (tek CRLF satırlı LF dosyaları var)
    crlf = t.count("\r\n") * 2 > t.count("\n")
    e = eski.replace("\r\n", "\n")
    y = yeni.replace("\r\n", "\n")
    if crlf:
        e = e.replace("\n", "\r\n")
        y = y.replace("\n", "\r\n")
    n = t.count(e)
    if n != 1:
        print("HATA", yol, "eslesme", n, ":", eski[:80].replace("\n", " | "))
        hata += 1
        continue
    dosyalar[yol][0] = t.replace(e, y)
if hata:
    print("hic yazilmadi, hata", hata)
    sys.exit(1)
for yol, (t, bom) in dosyalar.items():
    yaz(yol, t, bom)
    print("yazildi", yol)
print("blok", len(bloklar))
