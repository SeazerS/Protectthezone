# iki reg export arasindaki farki yazar; --geri ile degisen anahtarlari eski haline dondurecek .reg uretir
import io
import re
import sys


def oku(yol):
    t = io.open(yol, encoding="utf-16").read()
    d = {}
    for m in re.finditer(r'^"([^"]+)"=(.+)$', t, re.M):
        d[m.group(1)] = m.group(2)
    return d


once, sonra = oku(sys.argv[1]), oku(sys.argv[2])
fark = [(k, once.get(k), sonra.get(k)) for k in sorted(set(once) | set(sonra)) if once.get(k) != sonra.get(k)]
print("anahtar", len(once), len(sonra), "farkli", len(fark))
for k, a, b in fark:
    print(" ", k, a, "->", b)
if len(sys.argv) > 3:
    satirlar = ["Windows Registry Editor Version 5.00", "", r"[HKEY_CURRENT_USER\Software\Unity\UnityEditor\WinterAp\Protect The Zone]"]   # 07.12: sirket adi WinterAp (eskisi DefaultCompany)
    for k, a, b in fark:
        satirlar.append('"%s"=%s' % (k, a if a is not None else "-"))
    io.open(sys.argv[3], "w", encoding="utf-16").write("\r\n".join(satirlar) + "\r\n")
    print("geri alma dosyasi:", sys.argv[3])
