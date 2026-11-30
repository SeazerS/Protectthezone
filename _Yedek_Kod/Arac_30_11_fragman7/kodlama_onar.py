# -*- coding: utf-8 -*-
# PowerShell Get-Content / Set-Content turu UTF-8 dosyayi cp1254 sanip yeniden UTF-8 yazmisti ("BÖLÜM" -> "BÃ–LÃœM"): tersine cevirir.
# python kodlama_onar.py <dosya>
import io, sys
p = sys.argv[1]
s = io.open(p, encoding="utf-8-sig").read()
# .NET cp1254 tanimsiz baytlari (0x80-0x9F) ayni koddaki denetim karakteri olarak okur: geri cevirirken bayt olarak yazilir
b = bytearray()
for c in s:
    try:
        b += c.encode("cp1254")
    except UnicodeEncodeError:
        if 0x80 <= ord(c) <= 0x9F: b.append(ord(c))
        else: print("cevrilemedi:", repr(c)); sys.exit(1)
d = bytes(b).decode("utf-8")
io.open(p, "w", encoding="utf-8", newline="\n").write(d)
print("onarildi; ornek:", [l for l in d.splitlines() if "KART(" in l][:2])
