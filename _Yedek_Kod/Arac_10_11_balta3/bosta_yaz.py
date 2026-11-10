# tutus_ara2 ciktisindaki "C#: new Anahtar(...)" satirini BaltaKollari.cs'teki Bosta tanimina yazar (satir sonlari korunur).
# kullanim: python -I bosta_yaz.py <fit_cikti.txt> <BaltaKollari.cs>
import re, sys
fit = open(sys.argv[1], encoding="utf-8").read()
m = re.search(r"C#: (new Anahtar\(0f, .*?\)\))\s*$", fit, re.M)
if not m:
    print("fit satiri yok"); sys.exit(1)
yol = sys.argv[2]
kod = open(yol, encoding="utf-8", newline="").read()
yeni, n = re.subn(r"(public static readonly Anahtar Bosta = ).*?;", lambda mm: mm.group(1) + m.group(1) + ";", kod, count=1)
open(yol, "w", encoding="utf-8", newline="").write(yeni)
print("Bosta yazildi" if n else "Bosta satiri bulunamadi", m.group(1))
